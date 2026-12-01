# 06 - Prerequisite-in-queue reschedule never happens (stale error list)

**Severity:** High
**Status:** ✅ DONE - `UpgradeBuildingTask` now filters `errors` (the `CheckPrerequisite` result) for
`UpgradeErrorNextExecute` (line 95), so a prerequisite that is still in the construction queue
reschedules the task for its completion time instead of pausing the account with `Stop.Error`.

The description below is the original report (line numbers refer to the old code).

## Location
`MainCore\Features\UpgradeBuilding\UpgradeBuildingTask.cs` lines 65-102 (stale list used at line 94)

## What happens
Inside the `BuildingNotExist` branch:
```csharp
(_, isFailed, errors) = CheckPrerequisite(task.VillageId, plan);
if (isFailed)
{
	var nextExecuteErrors = upgradeErrors.OfType<UpgradeErrorNextExecute>().ToList();   // <-- upgradeErrors
	...
	return Stop.Error;
}
```
`CheckPrerequisite` returns its errors into `errors`, but the code filters `upgradeErrors`, which is the
list that came from `toBuildPageCommand` at line 68 (it contains only `BuildingNotExist`).

## Why it is wrong
`UpgradeErrorNextExecute(PrerequisiteInQueue, completeTime)` produced by `CheckPrerequisite` is
ignored, so the "wait until prerequisite finishes" `ReSchedule` is dead code. A prerequisite that is
simply in the construction queue pauses the whole account with `Stop.Error` instead of rescheduling
the task for the completion time.

## Suggested direction (not applied)
Use `errors.OfType<UpgradeErrorNextExecute>()` after `CheckPrerequisite`.
