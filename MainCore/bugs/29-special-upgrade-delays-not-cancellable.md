# 29 - Special upgrade waits are not cancellable (pause can take 35+ seconds)

**Severity:** Low
**Status:** ✅ DONE - The task cancellation token is passed through the special-upgrade and retry flows and all three fixed delays. Playwright operations still use their own timeouts.

## Location
`MainCore\Features\UpgradeBuilding\HandleUpgradeCommand.cs` lines 46, 88, 100 (`Task.Delay(5_000)`,
`Task.Delay(10_000)`, `Task.Delay(20_000)`)

## What happens
The special (ad) upgrade flow awaits `Task.Delay` with fixed 5 s, 10 s and 20 s delays and without a
`CancellationToken`. The command does not take the token that `UpgradeBuildingTask` receives.

## Why it is wrong
Pressing "Pause" calls `StopCurrentTask`, which cancels the token and waits for the task to reach
`Waiting` (bug 04). During the ad flow the cancel is not observed for up to 35 s (plus Playwright
timeouts), and a second pause attempt or app shutdown appears to hang.
It also blocks `TimerManager.Shutdown`.

## Suggested direction (not applied)
Pass the cancellation token into `HandleUpgradeCommand` and use `Task.Delay(ms, token)`.
