using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Shared.Enums;
using MainCore.Shared.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MainCore.Test.Parsers;

public class NpcGranaryTests
{
    [Theory]
    [InlineData(0L, 100L, 0)]
    [InlineData(94L, 100L, 94)]
    [InlineData(95L, 100L, 95)]
    [InlineData(999L, 1000L, 99)]
    [InlineData(150L, 100L, 150)]
    [InlineData(long.MaxValue, 1L, int.MaxValue)]
    public void TryGetGranaryPercent_HandlesValidAmounts(long crop, long granary, int expected)
    {
        TaskSettingExtension.TryGetGranaryPercent(crop, granary, out var percent).ShouldBeTrue();
        percent.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0L, 0L)]
    [InlineData(100L, 0L)]
    [InlineData(100L, -1L)]
    [InlineData(-1L, 100L)]
    public void TryGetGranaryPercent_RejectsInvalidAmounts(long crop, long granary)
    {
        TaskSettingExtension.TryGetGranaryPercent(crop, granary, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(0L, 0L, false)]
    [InlineData(100L, 0L, false)]
    [InlineData(100L, -1L, false)]
    [InlineData(-1L, 100L, false)]
    [InlineData(94L, 100L, false)]
    [InlineData(95L, 100L, true)]
    [InlineData(150L, 100L, true)]
    public void IsNpcEnable_UsesValidStoredCapacity(long? crop, long? granary, bool expected)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        context.Accounts.Add(new Account { Id = 1, Username = "player", Server = "server" });
        context.Villages.Add(new Village { Id = 2, AccountId = 1, Name = "village" });
        context.SaveChanges();
        context.AccountsInfo.Add(new AccountInfo { AccountId = 1, Gold = 3 });
        context.VillagesSetting.AddRange(
            new VillageSetting { VillageId = 2, Setting = VillageSettingEnums.AutoNPCEnable, Value = 1 },
            new VillageSetting { VillageId = 2, Setting = VillageSettingEnums.AutoNPCGranaryPercent, Value = 95 });
        if (crop.HasValue && granary.HasValue)
        {
            context.Storages.Add(new Storage { VillageId = 2, Crop = crop.Value, Granary = granary.Value });
        }
        context.SaveChanges();

        context.IsNPCEnable(new AccountId(1), new VillageId(2)).ShouldBe(expected);
    }
}
