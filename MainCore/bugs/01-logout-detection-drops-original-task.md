# 01 - Logout detection permanently drops the original task

**Severity:** High
**Status:** ✅ DONE - fixed in main (merged). `AccountTaskBehavior` now returns
`ReSchedule.Error(request.ExecuteAt.AddSeconds(1))` instead of `Skip.Error`, so the task stays queued
and runs after the `LoginTask`. The description below is the original report.

## Location
- `MainCore\Shared\Behaviors\AccountTaskBehavior.cs` lines 48-54
- `MainCore\Services\TimerManager.cs` lines 164-167 (`Skip` handling)

## What happens
When the behavior detects the account is logged out, it adds a `LoginTask` (first), bumps
`request.ExecuteAt` by 1 second and returns `Skip.Error`:

```csharp
taskManager.Add<LoginTask.Task>(new(accountId), first: true);
request.ExecuteAt = request.ExecuteAt.AddSeconds(1);
return (TResponse)Skip.Error;
```

`TimerManager.Execute` treats `Skip` as "remove the task" (`_taskManager.Remove(accountId, task)`).

## Why it is wrong
The intent of the code is clearly "log in, then run this task again" (the `ExecuteAt` bump is there
for that reason), but `Skip` deletes the task. After re-login the original task
(UpgradeBuilding, UpdateVillage, TrainTroop, NPC, ...) is gone and is only recreated if something
else happens to re-add it. The `ExecuteAt` assignment has no effect because the task is removed.

## What can go wrong
- Villages stop building/training after a session expires until some other flow re-adds the task.
- Silent loss of scheduled work with only an information log line.

## Suggested direction (not applied)
Return `ReSchedule.Error(DateTime.Now.AddSeconds(1))` (or similar) instead of `Skip.Error` so the
task stays in the list and runs after the `LoginTask`.
