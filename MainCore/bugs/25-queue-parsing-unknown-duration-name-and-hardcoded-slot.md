# 25 - Construction queue parsing: unknown timers/names break the queue state

**Severity:** Medium

## Location
- `MainCore\Features\Update\Parsers.cs` lines ~238-239, 257-266 (queue duration and name mapping)
- `MainCore\Features\Update\Parsers.cs` line 204 (`if (i === 22) return;`)
- `MainCore\Features\Update\UpdateBuildingCommand.cs` lines 95-102 (queue expiry) and 70 (`DistinctBy`/`ToDictionary`)

## What happens
1. If the queue item has no timer `value` (or it is not numeric), `DurationSeconds = -1` and
   `CompleteTime` stays at its default `DateTime.MinValue` (line 260 is skipped).
2. `UpdateBuildingCommand` removes queue rows with `CompleteTime < now` (line 100). A row with
   `MinValue` is treated as already finished at the next update and deleted, even though the game
   still shows it in the queue; `ConstructionQueueFull` errors built from `MinValue` reschedule in the
   past (immediate re-run loop, see bug 05).
3. If the building name is not in `BuildingNames` (names are only learned from a network response, and
   start empty), the whole update throws `InvalidOperationException("Unknown building name in queue")`
   (line 264), so the building/queue update fails for the entire village.
4. In dorf2, slot index 22 is skipped by position (`i === 22`) instead of by identity. If the DOM order
   changes (event/extra slot) a real building is dropped.

## Suggested direction (not applied)
Use a sane fallback for unknown durations (e.g. keep the previous value or skip the item), tolerate
unknown names (log and skip), and skip slot 22 by its `data-aid`/class.
