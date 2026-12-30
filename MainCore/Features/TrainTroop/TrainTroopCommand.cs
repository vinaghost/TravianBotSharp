namespace MainCore.Features.TrainTroop;

[Handler]
public sealed partial class TrainTroopCommand(ILogger logger)
{
    public sealed record Command(IChromeBrowser Browser, TroopEnums Troop, int Amount, bool TrainWhenLowResource) : ICommand
    {
        public string Name => $"{nameof(TrainTroopCommand).Humanize()} [{Description}]";
        private string Description => $"Train {Amount} {Troop}";
    }

    private async ValueTask<Result> HandleAsync(Command command)
    {
        var (browser, troop, amount, trainWhenLowResource) = command;

        var maxAmount = await browser.CurrentPage.GetMaxAmount(troop);
        if (maxAmount < 0)
        {
            logger.Error("Cannot determine the maximum trainable amount for {Troop}", troop);
            return Stop.Error;
        }

        if (maxAmount == 0)
        {
            logger.Warning("Cannot train {Troop} because of missing resources", troop);
            return MissingResource.Error;
        }

        if (amount > maxAmount && !trainWhenLowResource)
        {
            logger.Warning("Cannot train {Amount} {Troop} because of missing resources", amount, troop);
            return MissingResource.Error;
        }

        amount = Math.Min(amount, maxAmount);
        Result result;
        result = await browser.Input(browser.CurrentPage.GetInputBox(troop), $"{amount}");
        if (result.IsFailed) return result;

        result = await browser.Click(browser.CurrentPage.GetTrainButton());
        if (result.IsFailed) return result;

        logger.Information("Train {Amount} {Troop} is done.", amount, troop);
        return Result.Ok();
    }
}