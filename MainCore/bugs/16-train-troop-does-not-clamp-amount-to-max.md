# 16 - Train troop ignores the available maximum when "train when low resource" is on

**Severity:** Medium
**Status:** ✅ DONE - training is limited to the available maximum when partial training is enabled; the input and completion log use the same adjusted amount. A zero maximum retains the missing-resource behavior, while a negative parse sentinel is logged and stops the task rather than submitting an invalid amount or silently rescheduling. Broader parser validation remains tracked in bug 17.

## Location
`MainCore\Features\TrainTroop\TrainTroopCommand.cs` lines 16-30

## What happens
```csharp
var maxAmount = await GetMaxAmount(troop);
if (maxAmount == 0) return MissingResource.Error;
if (amount > maxAmount && !trainWhenLowResource) return MissingResource.Error;
...
result = await browser.Input(GetInputBox(troop), $"{amount}");
```
When `trainWhenLowResource` is true and `amount > maxAmount`, the code does not fail, but it also does
not reduce the amount: it types the requested `amount` anyway.

## Why it is wrong
The option clearly means "train as many as possible when resources are short". Typing more than the
max results in the game rejecting/clamping the input (or the train button being disabled), so the
click times out and the task ends in `Retry` -> account paused, and the log says
"Train {Amount} ... is done".
Additionally `GetMaxAmount` (see `ParseInt`, bug 17) returns -1 for empty text and `-1 != 0` means
the check for "no resources" is skipped.

## Suggested direction (not applied)
Use `Math.Min(amount, maxAmount)` when `trainWhenLowResource` is true, treat `maxAmount <= 0` as
missing resource, and log the amount actually trained.
