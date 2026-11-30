# 04 - `StopCurrentTask` races with `Execute` cleanup and can wait forever

**Severity:** Medium

## Location
- `MainCore\Services\TaskManager.cs` lines 16-31
- `MainCore\Services\TimerManager.cs` lines 99-101, 139-145

> Note: bug 02's fix guarantees `Stage` is reset to `Waiting` even on exceptions, which removes the
> "never exits" case below. The cancel/dispose race and the missing timeout remain.

## What happens
```csharp
var cts = actor.CancellationTokenSource;
if (cts is not null) await cts.CancelAsync();

do { currentTask = GetCurrentTask(accountId); if (currentTask is null) break; await Task.Delay(500); }
while (currentTask.Stage != StageEnums.Waiting);
```
`Execute` disposes `cts` and sets `actor.CancellationTokenSource = null` (lines 132-133) concurrently.

## Why it is wrong
- `cts.CancelAsync()` can hit an already disposed source -> `ObjectDisposedException` thrown to the
  UI caller.
- `Execute` sets `task.Stage = Executing` (line 104) **before** the cts is available to the pause
  path in some interleavings: pause finds `cts == null`, skips cancel, then waits for a task that
  keeps running until it finishes on its own (could be minutes of retries/delays).
- The `Stage` is only reset to `Waiting` when `Execute` reaches line 127; with bug 02 (exception
  before cleanup) the loop never exits.
- No timeout on the wait loop.

## Suggested direction (not applied)
Make cancel + state transitions atomic (lock or a single owner), tolerate a disposed cts, and add a
bounded wait.
