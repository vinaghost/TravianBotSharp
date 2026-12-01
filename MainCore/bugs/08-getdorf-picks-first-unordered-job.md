# 08 - `GetDorf` chooses the page from an unordered first job, not from the job that will actually be built

**Severity:** Medium
**Status:** ✅ DONE - `UpgradeBuildingTask` now navigates to both dorf 1 and dorf 2 and refreshes building/queue data on each before asking `GetBuildPlanCommand` to choose a plan. This avoids relying on an unordered first job and ensures data is current even when Plus/Roman queue logic selects a different job. The unused `GetDorf` helper was removed.

## Location
`MainCore\Features\UpgradeBuilding\UpgradeBuildingTask.cs` lines 328-348 (used at line 34)
(compare with `GetBuildPlanCommand.cs` lines 37-47, 85-99, 122-140)

## What happens
`GetDorf` loads the build jobs with no `OrderBy(x => x.Position)` and uses `jobs[0]` to decide whether
to open dorf1 or dorf2.
`GetBuildPlanCommand` however orders by `Position` and, when the queue is not empty, may pick a job
that is **not** the first one (Plus account, Roman queue logic: `GetJob` / `GetJobBasedOnRomanLogic`).

## Why it is wrong
- Without ordering, `jobs[0]` is whatever the DB returns, not necessarily the top job.
- Even with ordering, the selected job can live on the other dorf, so the bot opens the wrong dorf,
  `UpdateBuildingCommand` refreshes only that dorf, and the chosen plan is evaluated on stale data
  for the other one (`Buildings`/`IsUnderConstruction` out of date).
- This can lead to wrong `IsPlanDone` decisions and repeated `BuildingComplete -> continue` loops.

## Suggested direction (not applied)
Order by `Position`, and decide the dorf from the job that `GetBuildPlanCommand` returns (open the
page after the plan is known, or refresh both dorfs).
