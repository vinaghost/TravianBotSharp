namespace MainCore.Infrasturecture.Extensions;

public static class SaveAccountSettingExtension
{
    public static void SaveAccountSetting(this AppDbContext context, AccountId accountId, Dictionary<AccountSettingEnums, int> settings)
    {
        if (settings.Count == 0) return;
        var keys = settings.Keys.ToList();
        var existing = context.AccountsSetting
            .Where(x => x.AccountId == accountId.Value && keys.Contains(x.Setting))
            .ToList();
        foreach (var entry in context.AccountsSetting.Local.Where(x => x.AccountId == accountId.Value && keys.Contains(x.Setting)))
        {
            if (!existing.Contains(entry)) existing.Add(entry);
        }

        foreach (var (key, value) in settings)
        {
            var matches = existing.Where(x => x.Setting == key).ToList();
            if (matches.Count == 0)
                context.AccountsSetting.Add(new AccountSetting { AccountId = accountId.Value, Setting = key, Value = value });
            else
                foreach (var entry in matches) entry.Value = value;
        }

        context.SaveChanges();
    }
}
