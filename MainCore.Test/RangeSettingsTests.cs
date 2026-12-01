using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Infrasturecture.Extensions;
using MainCore.Shared.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MainCore.Test;

public sealed class RangeSettingsTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _context;
    private readonly AccountId _account = new(1);
    private readonly VillageId _village = new(2);

    public RangeSettingsTests()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
        _context.Accounts.Add(new Account { Id = 1, Username = "player", Server = "server" });
        _context.Villages.Add(new Village { Id = 2, AccountId = 1, Name = "village" });
        _context.SaveChanges();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_IncludesBothEndpoints(bool village)
    {
        SetRange(village, 1, 2);
        var values = Enumerable.Range(0, 256).Select(_ => Read(village)).ToArray();
        values.ShouldAllBe(value => value >= 1 && value <= 2);
        values.ShouldContain(1);
        values.ShouldContain(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_SupportsEqualEndpointsAndMaximumInteger(bool village)
    {
        SetRange(village, int.MaxValue, int.MaxValue);
        Read(village).ShouldBe(int.MaxValue);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_AppliesMultiplierAndRejectsOverflow(bool village)
    {
        SetRange(village, 2, 2);
        Read(village, 60).ShouldBe(120);
        Should.Throw<OverflowException>(() => Read(village, int.MaxValue));
        Should.Throw<ArgumentOutOfRangeException>(() => Read(village, 0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_RejectsReversedEndpoints(bool village)
    {
        SetRange(village, 10, 5);
        Should.Throw<InvalidOperationException>(() => Read(village));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_UsesDefaultsWhenBothSettingsAreMissing(bool village)
    {
        var value = Read(village);
        value.ShouldBeInRange(village ? 45 : 1000, village ? 75 : 1500);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_UsesDefaultForMissingMinimum(bool village)
    {
        if (village)
            SetVillage(VillageSettingEnums.AutoRefreshMax, AppDbContext.VillageDefaultSettings[VillageSettingEnums.AutoRefreshMin]);
        else
            SetAccount(AccountSettingEnums.TaskDelayMax, AppDbContext.AccountDefaultSettings[AccountSettingEnums.TaskDelayMin]);
        Read(village).ShouldBe(village ? 45 : 1000);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_UsesDefaultForMissingMaximum(bool village)
    {
        if (village)
            SetVillage(VillageSettingEnums.AutoRefreshMin, AppDbContext.VillageDefaultSettings[VillageSettingEnums.AutoRefreshMax]);
        else
            SetAccount(AccountSettingEnums.TaskDelayMin, AppDbContext.AccountDefaultSettings[AccountSettingEnums.TaskDelayMax]);
        Read(village).ShouldBe(village ? 75 : 1500);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Range_RejectsDefaultWhenItConflictsWithConfiguredEndpoint(bool village)
    {
        if (village) SetVillage(VillageSettingEnums.AutoRefreshMin, 76);
        else SetAccount(AccountSettingEnums.TaskDelayMin, 1501);
        Should.Throw<InvalidOperationException>(() => Read(village));
    }

    private int Read(bool village, int multiplier = 1) => village
        ? _context.ByName(_village, VillageSettingEnums.AutoRefreshMin, VillageSettingEnums.AutoRefreshMax, multiplier)
        : _context.ByName(_account, AccountSettingEnums.TaskDelayMin, AccountSettingEnums.TaskDelayMax, multiplier);

    private void SetRange(bool village, int min, int max)
    {
        if (village)
        {
            SetVillage(VillageSettingEnums.AutoRefreshMin, min);
            SetVillage(VillageSettingEnums.AutoRefreshMax, max);
        }
        else
        {
            SetAccount(AccountSettingEnums.TaskDelayMin, min);
            SetAccount(AccountSettingEnums.TaskDelayMax, max);
        }
    }

    private void SetVillage(VillageSettingEnums setting, int value)
    {
        _context.VillagesSetting.Add(new VillageSetting { VillageId = _village.Value, Setting = setting, Value = value });
        _context.SaveChanges();
    }

    private void SetAccount(AccountSettingEnums setting, int value)
    {
        _context.AccountsSetting.Add(new AccountSetting { AccountId = _account.Value, Setting = setting, Value = value });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
