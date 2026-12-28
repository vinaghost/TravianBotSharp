using FluentResults;
using MainCore;
using MainCore.Features.ClaimDailyQuest;
using MainCore.Features.Navigate;
using MainCore.Features.UpgradeBuilding;
using MainCore.Services;
using MainCore.Shared.Dtos;
using MainCore.Shared.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Serilog;

namespace MainCore.Test;

public sealed class CommandRegressionTests
{
    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<ILogger>());
        services.AddMainCoreHandlers();
        return services.BuildServiceProvider();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task BuildingNavigation_RejectsMissingOrAmbiguousSlots(int count)
    {
        using var provider = CreateProvider();
        var browser = Substitute.For<IChromeBrowser>();
        var page = Substitute.For<IPage>();
        var slot = Substitute.For<ILocator>();
        browser.CurrentPage.Returns(page);
        browser.Logger.Returns(Substitute.For<ILogger>());
        page.Locator(".village2 div.buildingSlot.a22", Arg.Any<PageLocatorOptions?>()).Returns(slot);
        slot.CountAsync().Returns(count);

        var result = await provider.GetRequiredService<ToBuildingByLocationCommand.Handler>().HandleAsync(new(browser, 22), CancellationToken.None);

        result.IsFailed.ShouldBeTrue();
        await browser.DidNotReceiveWithAnyArgs().ExecuteJsScript(default!);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("   ", false)]
    [InlineData("window.open('build.php')", true)]
    public async Task BuildingNavigation_ValidatesFirstPathAndAllowsMultiplePaths(string? script, bool succeeds)
    {
        using var provider = CreateProvider();
        var browser = Substitute.For<IChromeBrowser>();
        var page = Substitute.For<IPage>();
        var slot = Substitute.For<ILocator>();
        var paths = Substitute.For<ILocator>();
        var first = Substitute.For<ILocator>();
        browser.CurrentPage.Returns(page);
        browser.Logger.Returns(Substitute.For<ILogger>());
        page.Locator(".village2 div.buildingSlot.a22", Arg.Any<PageLocatorOptions?>()).Returns(slot);
        slot.CountAsync().Returns(1);
        slot.Locator("svg path", Arg.Any<LocatorLocatorOptions?>()).Returns(paths);
        paths.CountAsync().Returns(2);
        paths.First.Returns(first);
        first.GetAttributeAsync("onclick", Arg.Any<LocatorGetAttributeOptions?>()).Returns(script);
        browser.ExecuteJsScript(Arg.Any<string>()).Returns(Task.FromResult(Result.Ok()));
        browser.Wait(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));

        var result = await provider.GetRequiredService<ToBuildingByLocationCommand.Handler>().HandleAsync(new(browser, 22), CancellationToken.None);

        result.IsSuccess.ShouldBe(succeeds);
        if (succeeds) await browser.Received(1).ExecuteJsScript(script!);
        else await browser.DidNotReceiveWithAnyArgs().ExecuteJsScript(default!);
    }

    [Fact]
    public async Task DailyRewards_ClaimsAllInitialRewardsAndPropagatesRefreshFailures()
    {
        using var provider = CreateProvider();
        var browser = Substitute.For<IChromeBrowser>();
        var page = Substitute.For<IPage>();
        var collect = Substitute.For<ILocator>();
        var other = Substitute.For<ILocator>();
        browser.CurrentPage.Returns(page);
        browser.Logger.Returns(Substitute.For<ILogger>());
        page.Locator(Arg.Any<string>(), Arg.Any<PageLocatorOptions?>()).Returns(other);
        page.Locator("#dailyQuests .screen.active .dailyProgress div.reward:has(div.rewardImage.achieved) svg.above #innerCircle path", Arg.Any<PageLocatorOptions?>()).Returns(collect);
        collect.First.Returns(other);
        collect.CountAsync().Returns(2, 2, 1, 1);
        browser.Click(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));
        browser.Wait(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));
        browser.Refresh().Returns(Task.FromResult(Result.Ok()), Task.FromResult(Result.Fail("refresh failed")));

        var result = await provider.GetRequiredService<ClaimRewardCommand.Handler>().HandleAsync(new(browser), CancellationToken.None);

        result.IsFailed.ShouldBeTrue();
        result.Errors.Single().Message.ShouldBe("refresh failed");
        await browser.Received(2).Refresh();
    }

    [Theory]
    [InlineData(0, 0, true, 0)]
    [InlineData(2, 1, true, 2)]
    [InlineData(2, 2, false, 1)]
    public async Task DailyRewards_HandlesEmptyProgressAndNoProgress(int count, int remaining, bool succeeds, int refreshes)
    {
        using var provider = CreateProvider();
        var browser = Substitute.For<IChromeBrowser>();
        var page = Substitute.For<IPage>();
        var collect = Substitute.For<ILocator>();
        var other = Substitute.For<ILocator>();
        browser.CurrentPage.Returns(page);
        browser.Logger.Returns(Substitute.For<ILogger>());
        page.Locator(Arg.Any<string>(), Arg.Any<PageLocatorOptions?>()).Returns(other);
        page.Locator("#dailyQuests .screen.active .dailyProgress div.reward:has(div.rewardImage.achieved) svg.above #innerCircle path", Arg.Any<PageLocatorOptions?>()).Returns(collect);
        collect.First.Returns(other);
        collect.CountAsync().Returns(count, count, remaining, remaining);
        browser.Click(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));
        browser.Wait(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));
        browser.Refresh().Returns(Task.FromResult(Result.Ok()));

        var result = await provider.GetRequiredService<ClaimRewardCommand.Handler>().HandleAsync(new(browser), CancellationToken.None);

        result.IsSuccess.ShouldBe(succeeds);
        await browser.Received(refreshes).Refresh();
    }

    [Fact]
    public async Task SpecialUpgrade_FirstDelayObservesCancellation()
    {
        using var provider = CreateProvider();
        var browser = Substitute.For<IChromeBrowser>();
        var page = Substitute.For<IPage>();
        var locator = Substitute.For<ILocator>();
        browser.CurrentPage.Returns(page);
        page.Locator(Arg.Any<string>(), Arg.Any<PageLocatorOptions?>()).Returns(locator);
        locator.GetAttributeAsync(Arg.Any<string>(), Arg.Any<LocatorGetAttributeOptions?>()).Returns((string?)null);
        browser.Click(Arg.Any<ILocator>(), Arg.Any<string?>()).Returns(Task.FromResult(Result.Ok()));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Should.ThrowAsync<OperationCanceledException>(async () => await provider.GetRequiredService<UpgradeCommand.Handler>().HandleAsync(new(browser, new NormalBuildPlan(BuildingEnums.MainBuilding, 26, 2), true), cancellation.Token));
    }
}
