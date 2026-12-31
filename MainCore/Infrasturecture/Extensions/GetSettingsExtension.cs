namespace MainCore.Infrasturecture.Extensions
{
    public static class GetSettingsExtension
    {
        public static readonly Func<AppDbContext, int, VillageSettingEnums, int> ByNameVillageSettingQuery =
           EF.CompileQuery((AppDbContext context, int villageId, VillageSettingEnums setting) =>
               context.VillagesSetting
                   .Where(x => x.VillageId == villageId)
                   .Where(x => x.Setting == setting)
                   .Select(x => x.Value)
                   .FirstOrDefault());

        public static readonly Func<AppDbContext, int, VillageSettingEnums, bool> ByNameVillageSettingBooleanQuery =
            EF.CompileQuery((AppDbContext context, int villageId, VillageSettingEnums setting) =>
                context.VillagesSetting
                    .Where(x => x.VillageId == villageId)
                    .Where(x => x.Setting == setting)
                    .Select(x => x.Value != 0)
                    .FirstOrDefault());

        public static readonly Func<AppDbContext, int, AccountSettingEnums, int> ByNameAccountSettingQuery =
            EF.CompileQuery((AppDbContext context, int accountId, AccountSettingEnums setting) =>
                context.AccountsSetting
                    .Where(x => x.AccountId == accountId)
                    .Where(x => x.Setting == setting)
                    .Select(x => x.Value)
                    .FirstOrDefault());

        public static readonly Func<AppDbContext, int, AccountSettingEnums, bool> ByNameAccountSettingBooleanQuery =
            EF.CompileQuery((AppDbContext context, int accountId, AccountSettingEnums setting) =>
                context.AccountsSetting
                    .Where(x => x.AccountId == accountId)
                    .Where(x => x.Setting == setting)
                    .Select(x => x.Value != 0)
                    .FirstOrDefault());

        public static int ByName(this AppDbContext context, VillageId villageId, VillageSettingEnums setting)
        {
            var settingValue = ByNameVillageSettingQuery(context, villageId.Value, setting);
            return settingValue;
        }

        private static int GetRangeSetting<T>(IReadOnlyDictionary<T, int> values, IReadOnlyDictionary<T, int> defaults, T setting, string owner) where T : notnull
        {
            if (values.TryGetValue(setting, out var value)) return value;
            if (!defaults.TryGetValue(setting, out var defaultValue))
                throw new InvalidOperationException($"Missing setting {setting} for {owner}, and no default is defined.");

            Serilog.Log.Warning("Missing setting {Setting} for {Owner}; using default {DefaultValue}.", setting, owner, defaultValue);
            return defaultValue;
        }

        private static int RandomInRange(int min, int max, int multiplier, string description)
        {
            if (multiplier <= 0) throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, "Range multiplier must be positive.");
            if (min > max) throw new InvalidOperationException($"Invalid range for {description}: minimum {min} exceeds maximum {max}.");

            var scaledMin = (long)min * multiplier;
            var scaledMax = (long)max * multiplier;
            if (scaledMin < int.MinValue || scaledMax > int.MaxValue)
                throw new OverflowException($"Scaled range for {description} exceeds Int32 limits.");

            return (int)Random.Shared.NextInt64(scaledMin, scaledMax + 1);
        }

        extension(AppDbContext context)
        {
            public int ByName(VillageId villageId, VillageSettingEnums settingMin, VillageSettingEnums settingMax, int multiplier = 1)
            {
                var settingValues = context.VillagesSetting
                    .Where(x => x.VillageId == villageId.Value && (x.Setting == settingMin || x.Setting == settingMax))
                    .ToDictionary(x => x.Setting, x => x.Value);

                var min = GetRangeSetting(settingValues, AppDbContext.VillageDefaultSettings, settingMin, $"village {villageId}");
                var max = GetRangeSetting(settingValues, AppDbContext.VillageDefaultSettings, settingMax, $"village {villageId}");
                return RandomInRange(min, max, multiplier, $"village {villageId}: {settingMin}/{settingMax}");
            }

            public int ByName(AccountId accountId, AccountSettingEnums setting)
            {
                var settingValue = ByNameAccountSettingQuery(context, accountId.Value, setting);
                return settingValue;
            }

            public int ByName(AccountId accountId, AccountSettingEnums settingMin, AccountSettingEnums settingMax, int multiplier = 1)
            {
                var settingValues = context.AccountsSetting
                    .Where(x => x.AccountId == accountId.Value && (x.Setting == settingMin || x.Setting == settingMax))
                    .ToDictionary(x => x.Setting, x => x.Value);

                var min = GetRangeSetting(settingValues, AppDbContext.AccountDefaultSettings, settingMin, $"account {accountId}");
                var max = GetRangeSetting(settingValues, AppDbContext.AccountDefaultSettings, settingMax, $"account {accountId}");
                return RandomInRange(min, max, multiplier, $"account {accountId}: {settingMin}/{settingMax}");
            }

            public Dictionary<VillageSettingEnums, int> ByName(VillageId villageId, List<VillageSettingEnums> settings)
            {
                var settingValues = context.VillagesSetting
                       .Where(x => x.VillageId == villageId.Value)
                       .Where(x => settings.Contains(x.Setting))
                       .ToDictionary(x => x.Setting, x => x.Value);
                return settingValues;
            }

            public bool BooleanByName(VillageId villageId, VillageSettingEnums setting)
            {
                var settingValue = ByNameVillageSettingBooleanQuery(context, villageId.Value, setting);
                return settingValue;
            }

            public bool BooleanByName(AccountId accountId, AccountSettingEnums setting)
            {
                var settingValue = ByNameAccountSettingBooleanQuery(context, accountId.Value, setting);
                return settingValue;
            }
        }
    }
}