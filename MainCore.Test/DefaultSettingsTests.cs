using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Infrasturecture.Extensions;
using MainCore.Shared.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MainCore.Test;

public sealed class DefaultSettingsTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _context;

    public DefaultSettingsTests()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
        _context.Accounts.AddRange(new Account { Id = 1, Username = "a", Server = "s" }, new Account { Id = 2, Username = "b", Server = "s" });
        _context.SaveChanges();
        _context.Villages.AddRange(new Village { Id = 10, AccountId = 1, Name = "a" }, new Village { Id = 20, AccountId = 2, Name = "b" });
        _context.SaveChanges();
    }

    [Fact]
    public void FillDefaults_FillsEachOwnerWithoutOverwritingOrDuplicating()
    {
        _context.AccountsSetting.Add(new AccountSetting { AccountId = 1, Setting = AccountSettingEnums.TaskDelayMin, Value = 77 });
        _context.VillagesSetting.Add(new VillageSetting { VillageId = 10, Setting = VillageSettingEnums.AutoRefreshMin, Value = 99 });
        _context.SaveChanges();

        _context.FillAccountSettings();
        _context.FillVillageSettings();
        _context.FillAccountSettings();
        _context.FillVillageSettings();

        foreach (var id in new[] { 1, 2 })
        {
            var rows = _context.AccountsSetting.Where(x => x.AccountId == id).ToList();
            rows.Count.ShouldBe(AppDbContext.AccountDefaultSettings.Count);
            foreach (var (key, value) in AppDbContext.AccountDefaultSettings)
                rows.Single(x => x.Setting == key).Value.ShouldBe(id == 1 && key == AccountSettingEnums.TaskDelayMin ? 77 : value);
        }
        foreach (var id in new[] { 10, 20 })
        {
            var rows = _context.VillagesSetting.Where(x => x.VillageId == id).ToList();
            rows.Count.ShouldBe(AppDbContext.VillageDefaultSettings.Count);
            foreach (var (key, value) in AppDbContext.VillageDefaultSettings)
                rows.Single(x => x.Setting == key).Value.ShouldBe(id == 10 && key == VillageSettingEnums.AutoRefreshMin ? 99 : value);
        }
    }

    [Fact]
    public void FillVillageSettings_PreservesExistingAndPendingRowsAndUsesAccountTribe()
    {
        _context.AccountsSetting.Add(new AccountSetting { AccountId = 1, Setting = AccountSettingEnums.Tribe, Value = 3 });
        _context.VillagesSetting.Add(new VillageSetting { VillageId = 10, Setting = VillageSettingEnums.AutoRefreshMin, Value = 42 });
        _context.SaveChanges();
        _context.FillVillageSettings(new AccountId(1), new VillageId(10));
        _context.FillVillageSettings(new AccountId(1), new VillageId(10));
        _context.SaveChanges();
        var rows = _context.VillagesSetting.Where(x => x.VillageId == 10).ToList();
        rows.Count.ShouldBe(AppDbContext.VillageDefaultSettings.Count);
        rows.Single(x => x.Setting == VillageSettingEnums.Tribe).Value.ShouldBe(3);
        rows.Single(x => x.Setting == VillageSettingEnums.AutoRefreshMin).Value.ShouldBe(42);
    }

    [Fact]
    public void SaveSettings_UpdatesExistingAndInsertsMissingForEachOwner()
    {
        _context.AccountsSetting.Add(new AccountSetting { AccountId = 1, Setting = AccountSettingEnums.TaskDelayMin, Value = 1 });
        _context.VillagesSetting.Add(new VillageSetting { VillageId = 10, Setting = VillageSettingEnums.AutoRefreshMin, Value = 1 });
        _context.SaveChanges();
        _context.SaveAccountSetting(new AccountId(1), new() { [AccountSettingEnums.TaskDelayMin] = 4, [AccountSettingEnums.TaskDelayMax] = 8 });
        _context.SaveVillageSetting(new VillageId(10), new() { [VillageSettingEnums.AutoRefreshMin] = 12, [VillageSettingEnums.AutoRefreshMax] = 24 });
        _context.ChangeTracker.Clear();
        _context.AccountsSetting.Single(x => x.AccountId == 1 && x.Setting == AccountSettingEnums.TaskDelayMin).Value.ShouldBe(4);
        _context.AccountsSetting.Single(x => x.AccountId == 1 && x.Setting == AccountSettingEnums.TaskDelayMax).Value.ShouldBe(8);
        _context.VillagesSetting.Single(x => x.VillageId == 10 && x.Setting == VillageSettingEnums.AutoRefreshMin).Value.ShouldBe(12);
        _context.VillagesSetting.Single(x => x.VillageId == 10 && x.Setting == VillageSettingEnums.AutoRefreshMax).Value.ShouldBe(24);
        _context.AccountsSetting.Count(x => x.AccountId == 2).ShouldBe(0);
        _context.VillagesSetting.Count(x => x.VillageId == 20).ShouldBe(0);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
