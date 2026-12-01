using System.Text.Json;
using FluentResults;
using MainCore;
using MainCore.Features.NPC;
using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Services;
using MainCore.Shared.Enums;
using MainCore.Shared.Errors;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Serilog;

namespace MainCore.Test.Parsers;

public class NpcOverflowTests
{
    [Theory]
    [InlineData(20, 20, 20, 81, false, true)]
    [InlineData(20, 20, 20, 80, false, false)]
    [InlineData(20, 20, 20, 79, false, false)]
    [InlineData(101, 20, 20, 20, false, true)]
    [InlineData(20, 101, 20, 20, false, true)]
    [InlineData(20, 20, 101, 20, false, true)]
    [InlineData(100, 100, 100, 80, false, false)]
    [InlineData(101, 20, 20, 81, true, false)]
    public async Task Handle_RespectsStorageLimits(int wood, int clay, int iron, int crop, bool allowOverflow, bool exceedsLimit)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using (var context = new AppDbContext(options))
        {
            context.Database.EnsureCreated();
            context.Accounts.Add(new Account { Id = 1, Username = "player", Server = "server" });
            context.Villages.Add(new Village { Id = 2, AccountId = 1, Name = "village" });
            context.SaveChanges();
            context.VillagesSetting.AddRange(
                new VillageSetting { VillageId = 2, Setting = VillageSettingEnums.AutoNPCWood, Value = wood },
                new VillageSetting { VillageId = 2, Setting = VillageSettingEnums.AutoNPCClay, Value = clay },
                new VillageSetting { VillageId = 2, Setting = VillageSettingEnums.AutoNPCIron, Value = iron },
                new VillageSetting { VillageId = 2, Setting = VillageSettingEnums.AutoNPCCrop, Value = crop },
                new VillageSetting { VillageId = 2, Setting = VillageSettingEnums.AutoNPCOverflow, Value = allowOverflow ? 1 : 0 });
            context.SaveChanges();
        }

        var factory = Substitute.For<IDbContextFactory<AppDbContext>>();
        factory.CreateDbContext().Returns(_ => new AppDbContext(options));
        var logger = Substitute.For<ILogger>();
        var services = new ServiceCollection();
        services.AddSingleton(factory);
        services.AddSingleton(logger);
        services.AddMainCoreHandlers();
        using var provider = services.BuildServiceProvider();
        var handler = provider.GetRequiredService<NPCCommand.Handler>();

        var page = Substitute.For<IPage>();
        var sum = Substitute.For<ILocator>();
        sum.InnerTextAsync(Arg.Any<LocatorInnerTextOptions?>()).Returns((wood + clay + iron + crop).ToString());
        page.Locator("#sum", Arg.Any<PageLocatorOptions?>()).Returns(sum);
        var inputs = Substitute.For<ILocator>();
        inputs.CountAsync().Returns(4);
        inputs.Nth(Arg.Any<int>()).Returns(inputs);
        page.Locator(".exchangeResources #npc tbody td.sel input", Arg.Any<PageLocatorOptions?>()).Returns(inputs);
        var button = Substitute.For<ILocator>();
        page.Locator(".exchangeResources p#submitText button.gold", Arg.Any<PageLocatorOptions?>()).Returns(button);
        page.Locator("#npc_market_button", Arg.Any<PageLocatorOptions?>()).Returns(button);
        var data = JsonSerializer.SerializeToElement(new
        {
            WoodText = "1", ClayText = "1", IronText = "1", CropText = "1", FreeCropText = "1",
            WarehouseText = "100", GranaryText = "80"
        });
        page.EvaluateAsync<JsonElement>(Arg.Any<string>(), Arg.Any<object?>()).Returns(Task.FromResult(data));
        var browser = Substitute.For<IChromeBrowser>();
        browser.CurrentPage.Returns(page);
        browser.Input(Arg.Any<ILocator>(), Arg.Any<string>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));
        browser.Click(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));

        var result = await handler.HandleAsync(new NPCCommand.Command(browser, new VillageId(2)), CancellationToken.None);

        result.IsFailed.ShouldBe(exceedsLimit);
        if (exceedsLimit)
        {
            result.HasError<StorageLimit>().ShouldBeTrue();
            await browser.DidNotReceiveWithAnyArgs().Input(default!, default!, default);
            await browser.DidNotReceiveWithAnyArgs().Click(default!, default);
        }
        else
        {
            await browser.Received(4).Input(Arg.Any<ILocator>(), Arg.Any<string>(), Arg.Any<string?>());
            await browser.Received(2).Click(button, Arg.Any<string?>());
        }
    }
}
