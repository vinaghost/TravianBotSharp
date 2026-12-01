# 09 - Village sync deletes every village missing from the parsed sidebar

**Severity:** Medium
**Status:** ✅ DONE - village sync no longer deletes database rows that are absent from the parsed list. The parser provides no completeness signal, so absence is not sufficient evidence that a village was removed. This prevents partial parses from cascading deletion of buildings, jobs, settings, storage and queues, and avoids leaving tasks pointing at deleted villages. Trade-off: genuinely removed villages are retained until a reliable full-list signal is available.

## Location
`MainCore\Features\Update\UpdateAccountInfoCommand.cs` lines 41-45, 76-84

## What happens
`UpdateVillageList` runs
```csharp
context.Villages.Where(x => x.AccountId == accountId.Value && !dtoIds.Contains(x.Id)).ExecuteDelete();
```
whenever at least one village was parsed (`villageDtos.Count > 0`).

## Why it is wrong
- A partially rendered sidebar (page still loading, a single-village render, a transient DOM
  change) returns a subset and every other village is deleted from the database. Foreign-key cascade
  removes its buildings, jobs, settings, storage and queue, i.e. the user's build plans are lost.
- `ExecuteDelete` bypasses EF tracking and `TaskManager` is not told: tasks for deleted villages
  stay in the task list. They will later fail with a village-switch timeout (`Retry`) and pause the
  account on every resume.

## Suggested direction (not applied)
Only delete after a full, validated parse (or after N consecutive confirmations), and remove the tasks
of deleted villages from `TaskManager` and notify the UI.
