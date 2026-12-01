# 13 - Browser shutdown stops cleaning up after the first failure and leaves a half-closed state

**Severity:** Medium
**Status:** ✅ DONE - shutdown now detaches all handles from the browser object first, then attempts page close, browser-context close and Playwright disposal independently. A failure at one step is logged and does not prevent later cleanup; subsequent callers also see the instance as uninitialized.

## Location
`MainCore\Services\ChromeBrowser.cs` lines 120-144 (`Shutdown`)
(related: `MainCore\Services\ChromeManager.cs` lines 36-45)

## What happens
All three steps (close page, close browser/context, dispose playwright) are in one `try`. If
`_mainPage.CloseAsync()` throws (page already closed/crashed, browser killed by the user), the
`catch` only logs.

## Why it is wrong
- `_browser.CloseAsync()` and `_playwright.Dispose()` are never reached: the Chrome process and the
  Playwright driver process leak, and the profile directory stays locked, so the next
  `Setup` for the same profile can fail.
- `_mainPage`, `_browser`, `_playwright` are not nulled when the exception happens, so the browser
  object looks alive and later calls use disposed/closed handles.
- `ChromeManager.Shutdown` removes the browser from the dictionary first, so a failed shutdown can
  never be retried.

## Suggested direction (not applied)
Run each step in its own `try/catch`/`finally`, always null the fields, and keep going.
