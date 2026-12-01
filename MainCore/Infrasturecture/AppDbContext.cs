using System.Collections.Immutable;

using StronglyTypedIds;

[assembly: StronglyTypedIdDefaults(backingType: StronglyTypedIdBackingType.Int, converters: StronglyTypedIdConverter.None)]

namespace MainCore.Infrasturecture
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        #region table

        public DbSet<Account> Accounts { get; set; }
        public DbSet<AccountInfo> AccountsInfo { get; set; }
        public DbSet<Access> Accesses { get; set; }
        public DbSet<AccountSetting> AccountsSetting { get; set; }
        public DbSet<HeroItem> HeroItems { get; set; }
        public DbSet<Village> Villages { get; set; }
        public DbSet<Building> Buildings { get; set; }
        public DbSet<QueueBuilding> QueueBuildings { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<Storage> Storages { get; set; }
        public DbSet<VillageSetting> VillagesSetting { get; set; }
        public DbSet<Farm> FarmLists { get; set; }

        #endregion table

        #region account setting

        public static readonly ImmutableDictionary<AccountSettingEnums, int> AccountDefaultSettings = new Dictionary<AccountSettingEnums, int>
        {
            {AccountSettingEnums.ClickDelayMin, 500 },
            {AccountSettingEnums.ClickDelayMax, 900 },
            {AccountSettingEnums.TaskDelayMin, 1000 },
            {AccountSettingEnums.TaskDelayMax, 1500 },
            {AccountSettingEnums.EnableAutoLoadVillageBuilding, 1 },
            {AccountSettingEnums.UseStartAllButton, 0 },
            {AccountSettingEnums.FarmIntervalMin, 540 },
            {AccountSettingEnums.FarmIntervalMax, 660 },
            {AccountSettingEnums.Tribe, 0 },
            {AccountSettingEnums.SleepTimeMin, 480 },
            {AccountSettingEnums.SleepTimeMax, 600 },
            {AccountSettingEnums.WorkTimeMin, 600 },
            {AccountSettingEnums.WorkTimeMax, 720 },
            {AccountSettingEnums.HeadlessChrome, 0 },
            {AccountSettingEnums.EnableAutoStartAdventure, 0 },
            {AccountSettingEnums.EnableAutoClaimDailyQuest, 0 },
            {AccountSettingEnums.EnableAutoSetHeroPoint, 0 },
        }.ToImmutableDictionary();

        public void FillAccountSettings()
        {
            var ids = Accounts.Select(x => x.Id).ToList();
            var existing = AccountsSetting.AsNoTracking()
                .Select(x => new { x.AccountId, x.Setting })
                .AsEnumerable().Select(x => (x.AccountId, x.Setting)).ToHashSet();
            foreach (var setting in AccountsSetting.Local)
                existing.Add((setting.AccountId, setting.Setting));

            foreach (var id in ids)
            {
                foreach (var (setting, value) in AccountDefaultSettings)
                {
                    if (existing.Add((id, setting)))
                        AccountsSetting.Add(new AccountSetting { AccountId = id, Setting = setting, Value = value });
                }
            }

            SaveChanges();
        }

        #endregion account setting

        #region village setting

        public static readonly ImmutableDictionary<VillageSettingEnums, int> VillageDefaultSettings = new Dictionary<VillageSettingEnums, int>
        {
            {VillageSettingEnums.UseHeroResourceForBuilding, 0 },
            {VillageSettingEnums.ApplyRomanQueueLogicWhenBuilding, 0 },
            {VillageSettingEnums.UseSpecialUpgrade, 0 },
            {VillageSettingEnums.CompleteImmediately, 0 },
            {VillageSettingEnums.Tribe, 0 },
            {VillageSettingEnums.TrainTroopEnable, 0 },
            {VillageSettingEnums.TrainTroopRepeatTimeMin, 120 },
            {VillageSettingEnums.TrainTroopRepeatTimeMax, 180 },
            {VillageSettingEnums.TrainWhenLowResource, 0 },
            {VillageSettingEnums.BarrackTroop, 0 },
            {VillageSettingEnums.BarrackAmountMin, 1 },
            {VillageSettingEnums.BarrackAmountMax, 10 },
            {VillageSettingEnums.StableTroop, 0 },
            {VillageSettingEnums.StableAmountMin, 1 },
            {VillageSettingEnums.StableAmountMax, 10 },
            {VillageSettingEnums.GreatBarrackTroop, 0 },
            {VillageSettingEnums.GreatBarrackAmountMin, 1 },
            {VillageSettingEnums.GreatBarrackAmountMax, 10 },
            {VillageSettingEnums.GreatStableTroop, 0 },
            {VillageSettingEnums.GreatStableAmountMin, 1 },
            {VillageSettingEnums.GreatStableAmountMax, 10 },
            {VillageSettingEnums.WorkshopTroop, 0 },
            {VillageSettingEnums.WorkshopAmountMin, 1 },
            {VillageSettingEnums.WorkshopAmountMax, 10 },

            {VillageSettingEnums.AutoNPCEnable, 0 },
            {VillageSettingEnums.AutoNPCOverflow, 0 },
            {VillageSettingEnums.AutoNPCGranaryPercent, 95 },
            {VillageSettingEnums.AutoNPCWood, 1 },
            {VillageSettingEnums.AutoNPCClay, 1 },
            {VillageSettingEnums.AutoNPCIron, 1 },
            {VillageSettingEnums.AutoNPCCrop, 0 },

            {VillageSettingEnums.AutoRefreshEnable, 0 },
            {VillageSettingEnums.AutoRefreshMin, 45 },
            {VillageSettingEnums.AutoRefreshMax, 75 },

            {VillageSettingEnums.AutoClaimQuestEnable, 0 },
            {VillageSettingEnums.CompleteImmediatelyTime, 20 },
        }.ToImmutableDictionary();

        public void FillVillageSettings()
        {
            var ids = Villages.Select(x => x.Id).ToList();
            var existing = VillagesSetting.AsNoTracking()
                .Select(x => new { x.VillageId, x.Setting })
                .AsEnumerable().Select(x => (x.VillageId, x.Setting)).ToHashSet();
            foreach (var setting in VillagesSetting.Local)
                existing.Add((setting.VillageId, setting.Setting));

            foreach (var id in ids)
            {
                foreach (var (setting, value) in VillageDefaultSettings)
                {
                    if (existing.Add((id, setting)))
                        VillagesSetting.Add(new VillageSetting { VillageId = id, Setting = setting, Value = value });
                }
            }

            SaveChanges();
        }

        public void FillVillageSettings(AccountId accountId, VillageId villageId)
        {
            var settings = new List<VillageSetting>();
            var existing = VillagesSetting.AsNoTracking()
                .Where(x => x.VillageId == villageId.Value)
                .Select(x => x.Setting).ToHashSet();
            foreach (var setting in VillagesSetting.Local.Where(x => x.VillageId == villageId.Value))
                existing.Add(setting.Setting);

            foreach (var (setting, value) in VillageDefaultSettings)
            {
                if (!existing.Add(setting)) continue;
                if (setting == VillageSettingEnums.Tribe)
                {
                    var tribe = AccountsSetting
                        .Where(x => x.AccountId == accountId.Value)
                        .Where(x => x.Setting == AccountSettingEnums.Tribe)
                        .Select(x => x.Value)
                        .FirstOrDefault();

                    settings.Add(new VillageSetting
                    {
                        VillageId = villageId.Value,
                        Setting = setting,
                        Value = tribe,
                    });
                    continue;
                }
                settings.Add(new VillageSetting
                {
                    VillageId = villageId.Value,
                    Setting = setting,
                    Value = value,
                });
            }

            AddRange(settings);
        }

        #endregion village setting
    }
}