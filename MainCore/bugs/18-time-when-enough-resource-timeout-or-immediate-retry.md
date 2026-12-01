# 18 - `GetTimeWhenEnoughResource` throws/misbehaves when the timer is missing

**Severity:** Medium
**Status:** ✅ DONE - the optional timer is read without waiting on absent locators. A valid positive number of seconds is used as-is; missing, zero, negative, malformed or out-of-range values produce a warning and a five-minute retry. Browser-backed regression tests cover both building-page layouts and timer failures.

## Location
- `MainCore\Features\UpgradeBuilding\Parsers.cs` lines 74-80
- Caller: `MainCore\Features\UpgradeBuilding\UpgradeBuildingTask.cs` lines 146-150

## What happens
```csharp
var node = panel.Locator("#contract div.errorMessage span.timer");
var timeValue = await node.GetAttributeAsync("value");
return TimeSpan.FromSeconds(int.Parse(timeValue ?? "0"));
```
`GetAttributeAsync` on a locator that matches nothing waits for the default timeout (30 s) and
throws `TimeoutException` (for example when production is 0 and the game shows no timer). If the
attribute is missing the code returns `TimeSpan.Zero`.

## Why it is wrong
- Throwing makes the task fail with an unexpected exception -> account paused, rather than a
  reschedule.
- `TimeSpan.Zero` makes `ReSchedule.Error(DateTime.Now)` run the task again immediately with the
  same missing resources: a tight loop of page loads until the timer shows.
- `int.Parse` crashes on any non-numeric value.

## Suggested direction (not applied)
Check `CountAsync()` first, use `int.TryParse`, and fall back to a sensible minimum delay
(for example a few minutes) when no timer is available.
