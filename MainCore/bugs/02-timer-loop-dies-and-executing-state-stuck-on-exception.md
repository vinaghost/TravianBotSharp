# 02 - An unexpected exception kills the account loop permanently and leaves "executing" state stuck

**Severity:** High
**Status:** ✅ DONE - fixed in `TimerManager`:
- `Execute` resets `IsExecuting`, `Stage`, the cts and the `ResilienceContext` in `finally`, even if
  something throws before/after the pipeline.
- Screenshots go through a safe helper, so a closed page can't abort result handling.
- The `Start` loop catches unexpected exceptions, logs them, pauses the account and keeps running
  (with a 1 s back-off), and removes its own `_loops` entry in `finally`.
- The loop reads the cts token once, because `Shutdown` disposes the source.

The description below is the original report (line numbers refer to the old code).

## Location
- `MainCore\Services\TimerManager.cs` lines 100-133 (`Execute` state setup/cleanup)
- `MainCore\Services\TimerManager.cs` lines 207-238 (`Start` loop)

## What happens
1. `Execute` sets `actor.IsExecuting = true`, creates a `CancellationTokenSource` and sets
   `task.Stage = Executing` (lines 100-105). The cleanup (lines 127-133) is not in a `try/finally`.
   Anything that throws between the two (for example `_chromeManager.Get`, `scope` creation, or
   `browser.Screenshot()` at lines 145/160 when the page is already closed) skips the cleanup.
2. The loop in `Start` only has `catch (OperationCanceledException) when (...)`. Any other exception
   leaves the `while` loop and the `Task.Run` ends. The cleanup that removes the entry from `_loops`
   (lines 233-236) is **after** the loop and is skipped when an exception escapes.

## Why it is wrong
- `IsExecuting`/`Stage = Executing` stay set forever, so the UI shows a running task and
  `TaskManager.StopCurrentTask` waits on it.
- The dead loop is still registered in `_loops`, so the next `Start(accountId)` fails at
  `_loops.TryAdd` (line 212) and returns silently. The account can never run again until the app is
  restarted.
- `cts` is never disposed in that path.

## Suggested direction (not applied)
- Wrap the execution part of `Execute` in `try/finally` that always resets state.
- Catch general exceptions in the loop (log, pause the account) and put the `_loops` removal in a
  `finally`.
