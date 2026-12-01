# 21 - `Remove<T>()` / `Remove<T>(villageId)` do not notify the UI

**Severity:** Low
**Status:** ✅ DONE - both generic removal overloads enqueue `TasksModified` after successfully removing a task, outside the actor lock. Removing a nonexistent task does not emit a notification. Tests exercise account and village removals through `TaskManager` and the notification queue.

## Location
`MainCore\Services\AccountSchedulerActor.cs` lines 41-55

## What happens
`Remove(BaseTask)` (line 35) and `Clear()` enqueue `TasksModified`, but the two generic overloads only
call `Tasks.Remove(task)`.

## Why it is wrong
After removing a task by type (for example when a setting is turned off), the task list shown in the
UI is not refreshed until another change happens, so the user sees a task that no longer exists
(and can try to act on it).

## Suggested direction (not applied)
Enqueue `new TasksModified(accountId)` in both overloads after a successful remove.
