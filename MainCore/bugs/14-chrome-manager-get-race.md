# 14 - `ChromeManager.Get` check-then-add race returns an unregistered browser

**Severity:** Low/Medium
**Status:** ✅ DONE - the dictionary now stores `Lazy<IChromeBrowser>` entries and `Get` returns the winning entry's `.Value`. Concurrent calls may allocate temporary `Lazy` wrappers, but only the registered wrapper initializes a browser, so all callers use the same tracked instance. Shutdown unwraps and closes that registered browser.

## Location
`MainCore\Services\ChromeManager.cs` lines 12-28

## What happens
```csharp
if (_dictionary.TryGetValue(accountId, out var browser)) return browser;
browser = new ChromeBrowser(contextFactory);
...
_dictionary.TryAdd(accountId, browser);   // result ignored
return browser;
```

## Why it is wrong
Two threads (timer loop and UI, for example) calling `Get` for the same account at the same time
both create a `ChromeBrowser`. `TryAdd` succeeds for one and fails for the other, but the loser
still returns **its own** instance. That instance is never tracked, so `Shutdown` never closes it
and two browsers may be opened for one account/profile. State (page, building names) is split
between two objects.

## Suggested direction (not applied)
Use `_dictionary.GetOrAdd(accountId, id => Create(id))` and return the stored instance.
