# 22 - Random delay settings: exclusive upper bound, swallowed misconfiguration, and tight loops

**Severity:** Medium
**Status:** ✅ DONE - account and village ranges now include both scaled endpoints, including `int.MaxValue`. Missing settings use their corresponding documented defaults and emit a warning. Reversed ranges, non-positive multipliers, and scaled values outside the `int` range are rejected explicitly; existing values are no longer silently swapped. Regression tests exercise both owners using SQLite.

## Location
`MainCore\Infrasturecture\Extensions\GetSettingsExtension.cs`
- lines 53-62 (village `ByName(min, max, multiplier)`)
- lines 79-89 (account `ByName(min, max, multiplier)`)

## What happens
1. `Random.Shared.Next(min * multiplier, max * multiplier)` has an **exclusive** upper bound. The
   configured max is never produced, and if `min == max` the result is always `min`.
2. If either row is missing (`settingValues.Count != 2`) the village version returns `0`, the account
   version returns `1000`.
3. `min * multiplier` can overflow `int` for large settings.
4. `settingValues.Min()/Max()` is used, so swapped min/max values in the UI are silently accepted.

## Why it is wrong
- A `0` delay for a village setting (train amount, reschedule time, update interval) turns into a
  task that reschedules itself "now" forever (tight loop) or a train amount of 0.
- `1000` for an account setting means 1000 ms/min depending on usage, an unpredictable default that
  differs from the stored defaults (for example task delay) and from the village behaviour.
- The documented range in the UI includes the max value.

## Suggested direction (not applied)
Use `Next(min, max + 1)`, fall back to the default value for the setting when a row is missing (and
log), and validate overflow.
