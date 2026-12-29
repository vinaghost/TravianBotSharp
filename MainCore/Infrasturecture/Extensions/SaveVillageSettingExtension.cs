namespace MainCore.Infrasturecture.Extensions
{
    public static class SaveVillageSettingExtension
    {
        extension(AppDbContext context)
        {
            public void SaveVillageSetting(VillageId villageId, Dictionary<VillageSettingEnums, int> settings)
            {
                if (settings.Count == 0) return;
                var keys = settings.Keys.ToList();
                var existing = context.VillagesSetting
                    .Where(x => x.VillageId == villageId.Value && keys.Contains(x.Setting))
                    .ToList();
                foreach (var entry in context.VillagesSetting.Local.Where(x => x.VillageId == villageId.Value && keys.Contains(x.Setting)))
                {
                    if (!existing.Contains(entry)) existing.Add(entry);
                }

                foreach (var (key, value) in settings)
                {
                    var matches = existing.Where(x => x.Setting == key).ToList();
                    if (matches.Count == 0)
                        context.VillagesSetting.Add(new VillageSetting { VillageId = villageId.Value, Setting = key, Value = value });
                    else
                        foreach (var entry in matches) entry.Value = value;
                }

                context.SaveChanges();
            }
        }
    }
}