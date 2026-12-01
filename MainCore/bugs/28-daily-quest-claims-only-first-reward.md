# 28 - Daily quest claim clicks only the first reward and fails when none is present

**Severity:** Low/Medium
**Status:** ✅ DONE - The command handles zero rewards, claims the initially available rewards across refreshes, propagates refresh failures, and stops with Retry if the count does not decrease. Tests cover these paths.

## Location
- `MainCore\Features\ClaimDailyQuest\ClaimRewardCommand.cs` lines 15-23
- `MainCore\Features\ClaimDailyQuest\Parsers.cs` lines 21-25

## What happens
```csharp
var collectButtons = browser.CurrentPage.GetDailyQuestCollectButton();
var result = await browser.Click(collectButtons.First);
```
Only the first achieved reward is clicked, then the claim button and a page refresh.

## Why it is wrong
- If several reward tiers are achieved at once, only one is collected per run; the task finishes with
  `Result.Ok()` and the indicator remains, so the claim is delayed until the next cycle.
- If the locator matches nothing (the indicator can be shown for a different reason or the DOM
  changed), `Click(First)` waits for the full timeout and returns a failure -> `Retry` -> account pause
  instead of just finishing.
- The result of `browser.Refresh()` is ignored (line 23).

## Suggested direction (not applied)
Check `CountAsync()`, loop over the achieved rewards, and propagate the `Refresh` result.
