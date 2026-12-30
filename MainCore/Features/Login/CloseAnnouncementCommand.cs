namespace MainCore.Features.Login;

[Handler]
public static partial class CloseAnnouncementCommand
{
    public sealed record Command(IChromeBrowser Browser) : ICommand
    {
        public string Name => nameof(CloseAnnouncementCommand).Humanize();
    }

    private static async ValueTask<Result> HandleAsync(Command command)
    {
        var browser = command.Browser;
        Result result;

        var constructionPlansButton = browser.CurrentPage.GetConstructionPlansButton();
        if (await constructionPlansButton.CountAsync() > 0)
        {
            result = await browser.Click(constructionPlansButton);
            if (result.IsFailed) return result;
        }

        var winterAnnouncementButton = browser.CurrentPage.GetWinterAnnouncementButton();
        if (await winterAnnouncementButton.CountAsync() > 0)
        {
            result = await browser.Click(winterAnnouncementButton);
            if (result.IsFailed) return result;
        }

        return Result.Ok();
    }
}