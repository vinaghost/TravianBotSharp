using System.Web;

namespace MainCore.Features.Navigate;

[Handler]
public static partial class ToBuildingByLocationCommand
{
    public sealed record Command(IChromeBrowser Browser, int Location) : ICommand
    {
        public string Name => $"{nameof(ToBuildingByLocationCommand)} [{Description}]";
        private string Description => $"{Location}";
    }

    private static async ValueTask<Result> HandleAsync(Command command)
    {
        var (browser, location) = command;
        Result result;
        if (location < 19)
        {
            var field = browser.CurrentPage.GetFieldButton(location);
            result = await browser.Click(field);
            if (result.IsFailed) return result;
        }
        else
        {
            var building = browser.CurrentPage.GetBuildingButton(location);
            var count = await building.CountAsync();
            if (count != 1)
            {
                browser.Logger.Warning("Cannot navigate to building at location {Location}: found {Count} matching slots.", location, count);
                return Retry.Error;
            }

            var paths = building.Locator("svg path");
            if (await paths.CountAsync() == 0)
            {
                browser.Logger.Warning("Cannot navigate to building at location {Location}: no SVG path found.", location);
                return Retry.Error;
            }

            var javascript = await paths.First.GetAttributeAsync("onclick");
            var decodedJs = HttpUtility.HtmlDecode(javascript ?? "");
            if (string.IsNullOrWhiteSpace(decodedJs))
            {
                browser.Logger.Warning("Cannot navigate to building at location {Location}: onclick is missing.", location);
                return Retry.Error;
            }

            result = await browser.ExecuteJsScript(decodedJs);
            if (result.IsFailed) return result;
        }

        result = await browser.Wait(browser.CurrentPage.GetBuildPanel());
        if (result.IsFailed) return result;
        return Result.Ok();
    }
}