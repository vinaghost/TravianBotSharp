# 20 - NPC overflow check never validates crop against the granary

**Severity:** Medium

## Location
`MainCore\Features\NPC\NPCCommand.cs` lines 87-105 (`CheckOverflow`)

## What happens
```csharp
for (var i = 0; i < 3; i++)
{
	if (values[i] > storage.Warehouse) { ... return StorageLimit.Error; }
}
```
Only the first three values (wood, clay, iron) are compared, and only against `Warehouse`. The 4th value
(crop) is never compared against `Granary`.

## Why it is wrong
When the NPC distribution puts more crop than the granary can store, the game wastes/cuts the
excess (resources are lost, gold is spent) while `AutoNPCOverflow` is off and the check is meant to
prevent exactly that. The loop bound `3` also hard-codes the resource count.

## Suggested direction (not applied)
Also check `values[3] > storage.Granary` and return `StorageLimit.Error`.
