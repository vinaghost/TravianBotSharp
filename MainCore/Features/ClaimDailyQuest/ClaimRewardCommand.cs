namespace MainCore.Features.ClaimDailyQuest;

[Handler]
public sealed partial class ClaimRewardCommand(OpenDailQuestPanelCommand.Handler openPanel)
{
    public sealed record Command(IChromeBrowser Browser) : ICommand
    {
        public string Name => nameof(ClaimRewardCommand).Humanize();
    }

    private async ValueTask<Result> HandleAsync(Command command, CancellationToken cancellationToken)
    {
        var browser = command.Browser;
        var collectButtons = browser.CurrentPage.GetDailyQuestCollectButton();
        var count = await collectButtons.CountAsync();
        if (count == 0) return Result.Ok();

        for (var index = 0; index < count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentCount = await collectButtons.CountAsync();
            if (currentCount == 0) break;

            var result = await browser.Click(collectButtons.First);
            if (result.IsFailed) return result;

            result = await browser.Click(browser.CurrentPage.GetDailyQuestClaimButton());
            if (result.IsFailed) return result;

            result = await browser.Refresh();
            if (result.IsFailed) return result;

            if (index + 1 < count)
            {
                result = await openPanel.HandleAsync(new(browser), cancellationToken);
                if (result.IsFailed) return result;
                var remaining = await collectButtons.CountAsync();
                if (remaining >= currentCount)
                {
                    browser.Logger.Warning("Daily quest reward count did not decrease after claiming; stopping to avoid duplicate claims.");
                    return Retry.Error;
                }
            }
        }

        return Result.Ok();
    }
}