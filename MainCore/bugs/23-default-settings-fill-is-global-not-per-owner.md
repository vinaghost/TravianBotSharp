# 23 - Default setting filling is computed globally, not per account/village

**Severity:** Medium
**Status:** ✅ DONE - startup fills missing settings separately for each account and village without overwriting existing values. The per-village initializer also respects existing and pending settings. Village and account setting saves update existing rows or insert missing rows, including both account-settings UI surfaces. SQLite tests cover per-owner repair, repeated initialization, preserved values and saves.

## Location
- `MainCore\Infrasturecture\AppDbContext.cs` lines 55-100 (`GetMissingAccountSettings`, `FillAccountSettings`)
- `MainCore\Infrasturecture\AppDbContext.cs` lines 149-195 (`GetMissingVillageSettings`, `FillVillageSettings`)
- `MainCore\Infrasturecture\Extensions\SaveVillageSettingExtension.cs` line 15 (`ExecuteUpdate`)

## What happens
`GetMissing*Settings` selects `Distinct()` setting ids from the **whole** table and subtracts them from
the default list. A setting is "missing" only when **no** account/village has it. `Fill*Settings` then
adds the missing settings to **every** account/village.

## Why it is wrong
- If one account already has `SettingX` (for example because the app was upgraded and a new
  account was created), a second older account that lacks it is never filled. `ByName` for that
  account then returns the fallback (`0`/`1000`, bug 22) or `FirstOrDefault` defaults.
- If a setting is missing for only some accounts, filling "all" accounts would insert duplicates for
  those that have it (violating a unique index, if one exists).
- `SaveVillageSetting` uses `ExecuteUpdate`, which silently updates 0 rows when the setting row does
  not exist, so the user's change is lost without an error.

## Suggested direction (not applied)
Compute the missing set per account/village (`GroupBy` or left join) and insert only the missing
pairs; use upsert semantics when saving.
