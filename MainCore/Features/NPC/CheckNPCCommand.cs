using MainCore.Features.Update;

namespace MainCore.Features.NPC;

[Handler]
public sealed partial class CheckNPCCommand(
    IDbContextFactory<AppDbContext> contextFactory,
    ILogger logger)
{
    public sealed record Command(IChromeBrowser Browser, VillageId VillageId) : ICommand
    {
        public string Name => nameof(CheckNPCCommand).Humanize();
    }

    private async ValueTask<bool> HandleAsync(Command command)
    {
        var browser = command.Browser;

        var storage = await UpdateStorageCommand.GetData(browser.CurrentPage);

        if (!TaskSettingExtension.TryGetGranaryPercent(storage.Crop, storage.Granary, out var granaryPercent))
        {
            logger.Warning("Cannot check NPC eligibility for village {VillageId}: invalid crop {Crop} or granary capacity {Granary}.", command.VillageId, storage.Crop, storage.Granary);
            return false;
        }

        using var context = contextFactory.CreateDbContext();
        var autoNPCGranaryPercent = context.ByName(command.VillageId, VillageSettingEnums.AutoNPCGranaryPercent);

        if (granaryPercent < autoNPCGranaryPercent)
        {
            logger.Information("NPC resources not available. Granary percent is too low: {GranaryPercent} < {AutoNPCGranaryPercent}",
                granaryPercent, autoNPCGranaryPercent);
            return false;
        }

        return true;
    }
}