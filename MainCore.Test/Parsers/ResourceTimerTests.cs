using MainCore.Features.UpgradeBuilding;
using MainCore.Shared.Enums;
using Serilog;

namespace MainCore.Test.Parsers;

public class ResourceTimerTests(PlaywrightFixture fixture) : ParserTestBase(fixture)
{
    [Theory]
    [InlineData("1", 1)]
    [InlineData("3600", 3600)]
    [InlineData("2147483647", 2147483647)]
    public async Task PositiveTimer_UsesExactDuration(string value, int expectedSeconds)
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync($"<div id='build' class='gid1'><div class='upgradeBuilding'><div id='contract'><div class='errorMessage'><span class='timer' value='{value}'></span></div></div></div></div>");

        var delay = await page.GetTimeWhenEnoughResource(BuildingEnums.Woodcutter, Substitute.For<ILogger>());

        delay.ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("invalid")]
    [InlineData("2147483648")]
    public async Task MissingOrInvalidTimer_UsesFiveMinuteFallback(string? value)
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        var attribute = value is null ? "" : $" value='{value}'";
        await page.SetContentAsync($"<div id='build' class='gid1'><div class='upgradeBuilding'><div id='contract'><div class='errorMessage'><span class='timer'{attribute}></span></div></div></div></div>");
        var logger = Substitute.For<ILogger>();

        var delay = await page.GetTimeWhenEnoughResource(BuildingEnums.Woodcutter, logger);

        delay.ShouldBe(TimeSpan.FromMinutes(5));
        logger.Received(1).Warning("Resource timer for {Building} is missing or invalid ({TimerValue}); retrying in {Delay}.", BuildingEnums.Woodcutter, value, TimeSpan.FromMinutes(5));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<div id='build' class='gid1'><div class='upgradeBuilding'></div></div>")]
    public async Task MissingTimerElement_UsesFiveMinuteFallback(string html)
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync(html);

        var delay = await page.GetTimeWhenEnoughResource(BuildingEnums.Woodcutter, Substitute.For<ILogger>());

        delay.ShouldBe(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task EmptySite_UsesTimerFromSelectedBuildingPanel()
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        var building = BuildingEnums.Woodcutter;
        await page.SetContentAsync($"<div id='build' class='gid0'><div id='contract_building999'><div class='upgradeBuilding'><div id='contract'><div class='errorMessage'><span class='timer' value='10'></span></div></div></div></div><div id='contract_building{(int)building}'><div class='upgradeBuilding'><div id='contract'><div class='errorMessage'><span class='timer' value='120'></span></div></div></div></div></div>");

        var delay = await page.GetTimeWhenEnoughResource(building, Substitute.For<ILogger>());

        delay.ShouldBe(TimeSpan.FromSeconds(120));
    }
}
