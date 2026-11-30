# 03 - Per-account task list is a plain `List<T>` shared across threads

**Severity:** High
**Status:** ✅ DONE - fixed in `AccountSchedulerActor` / `TaskManager` / `TimerManager`:
- The task list is now private to `AccountSchedulerActor` and every read/write goes through one lock.
- `GetTasks()` returns a copy (snapshot). `TaskManager.GetTaskList` and `TimerManager.Execute`
  enumerate snapshots, so "Collection was modified" can no longer happen.
- The check-then-add logic of `TaskManager.Add` moved into `AccountSchedulerActor.Add`, so duplicate
  detection and insertion are atomic (behaviour of the old logic is unchanged).

The description below is the original report (line numbers refer to the old code).

## Location
- `MainCore\Services\AccountSchedulerActor.cs` line 8 (`public List<BaseTask> Tasks { get; } = [];`)
- `MainCore\Services\TimerManager.cs` line 94 (`actor.Tasks.OrderBy(...).ToList()`)
- `MainCore\Services\TaskManager.cs` lines 10-14, 33-60 (`GetTaskList`, `Add`, `Find`, `Remove`)

## What happens
`Tasks` is mutated by the timer loop (remove/reschedule), by task handlers (`taskManager.Add`), by
the UI (add/remove/clear/pause) and by RxQueue subscribers, all on different thread-pool threads.
`List<T>` is not thread-safe, and `TaskManager.GetTaskList` hands the raw list out to callers.

## Why it is wrong
- `InvalidOperationException: Collection was modified` while enumerating (`OrderBy`, `OfType`,
  `Find`) is possible at any time.
- Concurrent `Add`/`Remove` can corrupt the list or produce duplicate tasks (`Add` does
  check-then-add: `existingTask` check and `Tasks.Add` are not atomic).
- An exception in `TimerManager.Execute` kills the account loop (see bug 02).

## Suggested direction (not applied)
Guard every access to `Tasks` with a lock inside `AccountSchedulerActor` (or use a thread-safe
collection) and return snapshots (copies) from `TaskManager.GetTaskList` instead of the live list.
