# 24 - `AddJob(toTop)` / job removal are non-atomic and clear the caller's change tracker

**Severity:** Medium
**Status:** ✅ DONE - SQLite transactions serialize add, delete, move, swap and import ordering changes. Unrelated tracked changes are retained; pending edits to affected jobs are rejected explicitly, and tracked positions are synchronized after bulk shifts. Tests cover ordering, rollback and tracked changes.

## Location
`MainCore\Infrasturecture\Extensions\JobExtension.cs` lines 41-55 and 85-95

## What happens
For `toTop` the code runs `ExecuteUpdate(Position + 1)` (immediate SQL), then
`context.ChangeTracker.Clear()`, then inserts the new job at position 0 in a separate step. Job removal
does the same with `Position - 1`.

## Why it is wrong
- `ChangeTracker.Clear()` detaches every entity the caller loaded or modified on the same context
  before calling `AddJob`; pending (unsaved) changes are silently discarded.
- The shift and the insert are separate operations without a transaction. If the insert fails (or the
  process stops) the positions are shifted and there is a hole at position 0; concurrent callers
  (UI adding a job while `GetBuildPlanCommand` adds a generated job via `AddJob(..., true)`) can both read
  the same max position and insert duplicate positions, which changes the build order.

## Suggested direction (not applied)
Wrap shift + insert in a transaction, avoid clearing the tracker (or document it), and serialize job
modifications per village.
