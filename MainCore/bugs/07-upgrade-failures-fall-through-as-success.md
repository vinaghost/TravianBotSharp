# 07 - Unhandled `UpgradeError` types fall through and the bot continues as if the step succeeded

**Severity:** Medium
**Status:** ✅ DONE - both failed-command branches now return `Result.Fail(errors)` when the `UpgradeError`
was not explicitly handled. `toBuildPageCommand` failures can no longer fall through to resource handling,
and `handleResourceCommand` failures can no longer proceed to the upgrade command. The original errors
are preserved for `TimerManager`'s fallback handling (bug 05).

## Location
`MainCore\Features\UpgradeBuilding\UpgradeBuildingTask.cs`
- lines 65-128 (`toBuildPageCommand` failure handling)
- lines 130-152 (`handleResourceCommand` failure handling)

## What happens
1. After `toBuildPageCommand` fails with `UpgradeError`s, only `BuildingComplete`, `BuildingNotExist`
   and `BuildingInQueue` are handled. Any other `UpgradeError` type leaves the `if (isFailed)` block
   and the code carries on to `handleResourceCommand` as if the page had been opened.
2. After `handleResourceCommand` fails, only `LackOfFreeCrop`, `StorageLimit` and `MissingResource`
   are handled. Any other `UpgradeError` falls out of the block, then `LogBuildingInfo` and
   `handleUpgradeCommand` are executed.

## Why it is wrong
The upgrade is attempted on a page/state that the previous command reported as failed. Depending on
the page this clicks nothing (timeout -> `Retry`), or the wrong button. The failure reason is lost
and it ends up as a retry/pause with a misleading message.

## Suggested direction (not applied)
Add a final fallback (`return Result.Fail(errors)` / `Stop.Error`) after the known cases in both
blocks.
