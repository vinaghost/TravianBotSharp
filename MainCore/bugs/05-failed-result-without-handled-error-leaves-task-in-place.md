# 05 - Failed results that are not Stop/Retry/Skip/ReSchedule/Cancel re-run the task immediately

**Severity:** Medium

## Location
`MainCore\Services\TimerManager.cs` lines 166-187

## What happens
```csharp
if (result.IsFailed)
{
	if (Stop || Retry)      { ... Pause }
	else if (Skip)          { Remove }
	else if (ReSchedule)    { task.ExecuteAt = ... }
	else if (Cancel)        { Pause }
	// anything else: nothing happens
}
```
Other error types (for example `MissingResource`, `StorageLimit`, `UpgradeError`, `Result.Fail(errors)`
built from them, or any `FluentResults` error from a command) fall through.

## Why it is wrong
The task stays in the list with the same `ExecuteAt` (already in the past), so the loop runs it again
after only `TaskDelay` - an endless fast re-execution loop that hammers the game server, with no
pause and no user-visible failure.

## Suggested direction (not applied)
Add a final `else` branch that treats unknown failures as `Stop` (pause the account, screenshot, log)
or at least reschedules the task.
