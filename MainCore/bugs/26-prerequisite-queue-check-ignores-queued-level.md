# 26 - Prerequisite queue check ignores the queued level and logs the wrong value

**Severity:** Low/Medium
**Status:** ✅ DONE - Only queued levels meeting the prerequisite are considered, with the earliest qualifying completion selected; the multiple-building log reports the queued level. SQLite tests cover insufficient and qualifying levels.

## Location
`MainCore\Features\UpgradeBuilding\UpgradeBuildingTask.cs`
- lines 208-228 (prerequisite loop)
- lines 255-259 (multiple-building rule log, log call at line 257)

## What happens
- For a missing prerequisite the code picks any queue entry of that type
  (`MinBy(CompleteTime)`) and reports `PrerequisiteInQueue` with its complete time, without checking
  that the queued level is `>= prereq.Level`.
- In the "need one building at max level" branch the second log message prints
  `highestExistingBuilding.Level` where the queue level should be (it logs the old level as "in
  progress to {Level}").

## Why it is wrong
- Example: Barracks needs Main Building 3, queue has Main Building level 2: the task is rescheduled for
  when level 2 completes, then fails again, repeats once per level and wastes time/logs instead of
  waiting for the right entry (the entry with level `>= prereq.Level`).
- `MinBy` selects the earliest, not the one that satisfies the requirement.
- Misleading logs make diagnosing build stalls hard.

## Suggested direction (not applied)
Filter queue entries by `x.Level >= prereq.Level`, choose the earliest of those, and print
`highestLevelInQueue.Level` in the log.
