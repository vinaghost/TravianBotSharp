using MainCore.Features.Update;
using MainCore.Shared.Enums;
using Serilog;

namespace MainCore.Test.Parsers;

public class ConstructionQueueTests(PlaywrightFixture fixture) : ParserTestBase(fixture)
{
    [Theory]
    [InlineData("", -1)]
    [InlineData("invalid", -1)]
    [InlineData("0", 0)]
    [InlineData("2147483648", -1)]
    [InlineData("9999999999999999999999999999999999999", -1)]
    [InlineData("120", 120)]
    public async Task Parser_HandlesUnknownNamesTimersAndDuplicateSlots(string timer, int expectedDuration)
    {
        await using var context = await CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync($"""
            <div id="questmasterButton">ready</div>
            <div class="village2" id="villageContent">
              <div class="buildingSlot" data-aid="22" data-gid="15"><a data-level="3"></a></div>
              <div class="buildingSlot" data-aid="40" data-gid="31"><a data-level="1"></a></div>
              <div class="buildingSlot" data-aid="40" data-gid="31"><a data-level="1"></a></div>
            </div>
            <ul class="buildingList"><li><span class="name">Unrecognized</span><span class="lvl">2</span><span class="timer" value="{timer}"></span></li></ul>
            """);
        var before = DateTime.Now;
        var data = await page.GetBuildingData(new Dictionary<string, int>(), Substitute.For<ILogger>());

        data.Buildings.Select(x => x.Location).ShouldBe(new[] { 22, 40 });
        var queue = data.Queue.Single();
        queue.Type.ShouldBe(BuildingEnums.Unknown);
        queue.DurationSeconds.ShouldBe(expectedDuration);
        if (expectedDuration > 0)
            queue.CompleteTime.ShouldBeInRange(before.AddSeconds(expectedDuration), DateTime.Now.AddSeconds(expectedDuration));
        else
            queue.CompleteTime.ShouldBe(default);
    }
}
