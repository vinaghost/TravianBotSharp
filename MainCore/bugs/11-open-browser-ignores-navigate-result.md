# 11 - Result of the initial navigation is ignored when opening the browser

**Severity:** Low/Medium
**Status:** ✅ DONE - `OpenBrowserCommand` now checks the result from `browser.Navigate(server)` and returns the failure unchanged. `UpdateLastUsed` runs only after successful navigation, so navigation errors are no longer reported as a successful browser open.

## Location
`MainCore\Shared\Commands\OpenBrowserCommand.cs` lines 37-41

## What happens
```csharp
await browser.Setup(chromeSetting);
await browser.Navigate($"{server}");

UpdateLastUsed(access);
return Result.Ok();
```
`Navigate` returns a `Result` (timeout, net error, proxy failure) but it is discarded.

## Why it is wrong
- A failed navigation (dead proxy, DNS, timeout) is reported as success, the access is marked as
  "last used" and the Login task runs on `about:blank`/an error page, producing a confusing
  "not in-game nor login page" `Stop` instead of the real cause.
- A `Retry` error from navigation is dropped, so the retry pipeline never gets a chance.

## Suggested direction (not applied)
`var result = await browser.Navigate(...); if (result.IsFailed) return result;` and only update
last-used after success.
