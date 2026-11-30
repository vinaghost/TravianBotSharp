# 10 - Game-assigned IDs are used as primary keys across all accounts/servers

**Severity:** Medium

## Location
- `MainCore\Features\Update\UpdateAccountInfoCommand.cs` lines 104-117 (`Village.Id = dto.Id`)
- `MainCore\Features\Update\UpdateFarmlistCommand.cs` lines 53-62 (`Farm.Id = x.Id.Value`)

## What happens
`Village.Id` is the in-game `data-did` and `Farm.Id` is the in-game farm list id. These are used as the
primary key of the shared SQLite tables, while the database holds accounts for many servers/accounts.

## Why it is wrong
Travian ids are only unique per game world. Two accounts on different servers (or the same id on
two worlds) can have the same village id/farm list id. `context.SaveChanges()` then throws a unique
constraint violation (or, worse, the lookup `Where(x => x.AccountId == ... && dtoIds.Contains(x.Id))`
hides the conflict and the insert fails) and the update command throws, killing the task. All the
child tables (`Buildings`, `Jobs`, `Storage`, settings) keyed by `VillageId` are also shared.

## Suggested direction (not applied)
Use a surrogate key (auto-increment) and store the game id in a separate column with a composite unique
index `(AccountId, GameId)`.
