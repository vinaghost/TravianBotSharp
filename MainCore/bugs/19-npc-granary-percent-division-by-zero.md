# 19 - NPC granary percent divides by a possibly zero/negative capacity

**Severity:** Medium
**Status:** ✅ DONE - both live and stored NPC checks use a shared guarded percentage calculation. Missing storage, negative crop and non-positive granary capacity are logged and do not trigger NPC. Valid percentages retain values above 100 and are capped at `int.MaxValue` to avoid overflow. Regression tests cover invalid capacity, missing SQLite rows, thresholds and numeric extremes.

## Location
- `MainCore\Features\NPC\CheckNPCCommand.cs` line 21
- `MainCore\Shared\Tasks\TaskSettingExtension.cs` lines 38-44 (`IsNPCEnable`)

## What happens
```csharp
var granaryPercent = (int)(storage.Crop * 100f / storage.Granary);          // CheckNPCCommand
...Select(x => x.Crop * 100f / x.Granary).FirstOrDefault();                 // IsNPCEnable
```
`Granary` can be `0` (storage row not filled yet) or `-1` (parse failure, bug 17).

## Why it is wrong
- In C#, `Crop * 100f / 0` is `+Infinity`/`NaN`; `(int)Infinity` is unspecified (`int.MinValue` on
  most platforms), so the percent comparison is random.
- In the SQLite translation `x / 0` yields `NULL`, which cannot be materialised into the non-nullable
  `float` projection and throws `InvalidOperationException` or returns `0` through
  `FirstOrDefault()` (also returns 0 when the village has no storage row), so NPC enable decisions are
  wrong and an NPC task can be created or skipped incorrectly.
- With `Granary = -1` the percent is negative, which never triggers NPC.

## Suggested direction (not applied)
Guard `Granary <= 0`, handle the "no row" case explicitly, and clamp the percent.
