# 15 - Adventure parsing: empty list is unreachable and durations over 23:59:59 fail

**Severity:** Medium
**Status:** ✅ DONE - adventure rows are read without waiting on the first row, so an empty table returns an empty list and the existing `Skip` path is reachable. Both timer paths now parse `hours:minutes:seconds` with checked tick arithmetic, supporting hours above 23 and reporting malformed/out-of-range values clearly. A missing timer element is detected before reading it; a missing duration cell no longer becomes a misleading zero-duration adventure.

## Location
- `MainCore\Features\StartAdventure\Parser.cs` lines 7-14, 38-41, 66
- `MainCore\Features\StartAdventure\ExploreAdeventureCommand.cs` lines 16-21

## What happens
1. `GetAdventureInfo` calls `await rowsLocator.First.WaitForAsync();` before reading the rows. If the
   table has no rows, this waits for the default timeout and throws `TimeoutException`.
   `ExploreAdeventureCommand` has `if (adventures.Count == 0) return Skip.Error;`, which is therefore
   unreachable; the exception propagates and pauses the account.
2. `GetAdventureDuration` calls `timer.InnerTextAsync()` which also times out if the timer element
   is missing.
3. `TimeSpan.Parse("HH:mm:ss")` (lines 12 and 66) treats the first number as **hours only up to 23**
   for the `hh:mm:ss` form; `"25:30:00"` is parsed as invalid/overflow (`TimeSpan.Parse` accepts
   `d.hh:mm:ss` or `h:mm:ss` with hours up to 23 only), so long adventure timers throw
   `OverflowException`/`FormatException`.

## Why it is wrong
A normal situation (no adventures available) turns into an exception and a paused bot instead of a
clean `Skip`. A long adventure timer crashes parsing the same way.

## Suggested direction (not applied)
Check `CountAsync()` first, avoid `WaitForAsync` on a possibly empty set, and parse the timer by
splitting `h:m:s` manually into total seconds.
