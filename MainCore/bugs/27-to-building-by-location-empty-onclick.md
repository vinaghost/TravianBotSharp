# 27 - Navigating to a building by location throws on empty/ambiguous slots

**Severity:** Low/Medium
**Status:** ✅ DONE - Navigation validates a unique slot and its first SVG path, and logs and returns Retry for missing paths or blank scripts. Multiple paths in one slot remain supported.

## Location
`MainCore\Features\Navigate\ToBuildingByLocationCommand.cs` lines 24-33

## What happens
For locations >= 19 the command reads the `onclick` attribute of the building slot and executes it:
```csharp
var javascript = await building.GetAttributeAsync("onclick");
var decodedJs = HttpUtility.HtmlDecode(javascript ?? "");
result = await browser.ExecuteJsScript(decodedJs);
```

## Why it is wrong
- If the slot has no `onclick` (empty slot, different markup, page not yet rendered) the script is
  `""`; executing an empty script is a no-op or throws depending on the implementation, and then
  `Wait(GetBuildPanel())` times out. The root cause (missing attribute) is hidden behind a timeout and
  `Retry`.
- `GetAttributeAsync` on a locator with more than one match throws a strict-mode violation, and with
  zero matches waits for the full default timeout.

## Suggested direction (not applied)
Fail fast with a descriptive error when `onclick` is null/empty, and ensure the locator is unique.
