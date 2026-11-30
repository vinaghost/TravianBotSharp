# 17 - `ParseInt`/`ParseLong` return -1 for "no value" and throw on malformed numbers

**Severity:** Medium

## Location
- `MainCore\Shared\Parsers.cs` lines 57-81
- Consumers, for example `MainCore\Features\Update\UpdateStorageCommand.cs` lines 95-110

## What happens
- `Normalized` keeps every digit **and every `-`/`−`** in the text. A value such as `"10-20"`, `"-"`
  or `"1-"` produces a string that `int.Parse`/`long.Parse` rejects with `FormatException`.
- Empty/no-digit text returns `-1`. `-1` is also a legitimate value (for example negative free
  crop is displayed as `-1`), so callers cannot tell "missing" from "real".

## Why it is wrong
`UpdateStorageCommand.GetData` runs a JS snippet that returns `''` for any element not yet in the DOM,
then stores the `-1` into `Storage` (Warehouse/Granary/resources) without validation. Downstream:
- NPC percent checks divide by `Granary` (bug 19), `CheckOverflow` compares with `Warehouse = -1`,
- `StorageLimit`/`MissingResource` decisions use bogus data.
Parsing exceptions also bubble up into tasks as unexpected exceptions (pause).

## Suggested direction (not applied)
Make the parsers `TryParse`-style (nullable or `Result`), keep only a leading sign, and make callers
skip updating on missing values.
