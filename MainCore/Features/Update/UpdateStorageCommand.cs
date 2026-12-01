using System.Text.Json;

using MainCore.Features.NPC;

namespace MainCore.Features.Update;

[Handler]
public sealed partial class UpdateStorageCommand(
    IDbContextFactory<AppDbContext> contextFactory,
    TaskManager taskManager)
{
    public sealed record Command(IChromeBrowser Browser, VillageId VillageId) : IVillageBrowserCommand
    {
        public string Name => "";
    }

    private async ValueTask HandleAsync(Command command)
    {
        var (browser, accountId, villageId) = command;

        var dto = await GetData(browser.CurrentPage);
        UpdateStorage(villageId, dto);
        TriggerNpcTask(accountId, villageId);
    }

    private void TriggerNpcTask(AccountId accountId, VillageId villageId)
    {
        if (taskManager.IsExist<NPCTask.Task>(accountId, villageId)) return;
        using var context = contextFactory.CreateDbContext();
        if (!context.IsNPCEnable(accountId, villageId)) return;
        taskManager.Add(new NPCTask.Task(accountId, villageId), true);
    }

    private void UpdateStorage(VillageId villageId, StorageDto dto)
    {
        using var context = contextFactory.CreateDbContext();
        var dbStorage = context.Storages
            .FirstOrDefault(x => x.VillageId == villageId.Value);

        if (dbStorage is null)
        {
            var storage = new Storage
            {
                VillageId = villageId.Value,
                Wood = dto.Wood,
                Clay = dto.Clay,
                Iron = dto.Iron,
                Crop = dto.Crop,
                FreeCrop = dto.FreeCrop,
                Warehouse = dto.Warehouse,
                Granary = dto.Granary
            };
            context.Add(storage);
        }
        else
        {
            dbStorage.Wood = dto.Wood;
            dbStorage.Clay = dto.Clay;
            dbStorage.Iron = dto.Iron;
            dbStorage.Crop = dto.Crop;
            dbStorage.FreeCrop = dto.FreeCrop;
            dbStorage.Warehouse = dto.Warehouse;
            dbStorage.Granary = dto.Granary;
        }

        context.SaveChanges();
    }

    public record struct RawStorageDto(string? WoodText, string? ClayText, string? IronText, string? CropText, string? FreeCropText, string? WarehouseText, string? GranaryText);

    public static async Task<StorageDto> GetData(IPage page)
    {
        // 1. Instantly pull all raw text payloads out of the browser DOM at the exact same moment
        var jsonResult = await page.EvaluateAsync<JsonElement>(@"() => {
                const getRawText = (selector) => {
                    const el = document.querySelector(selector);
                    return el ? (el.innerText || el.textContent).trim() : '';
                };

                return {
                    WoodText: getRawText('#l1'),
                    ClayText: getRawText('#l2'),
                    IronText: getRawText('#l3'),
                    CropText: getRawText('#l4'),
                    FreeCropText: getRawText('#stockBarFreeCrop'),
                    WarehouseText: getRawText('#stockBar div.warehouse div.capacity div.value'),
                    GranaryText: getRawText('#stockBar div.granary div.capacity div.value')
                };
            }");

        var text = jsonResult.GetRawText();
        var raw = JsonSerializer.Deserialize<RawStorageDto>(text);

        static long ProcessValue(string? rawValue, string field, bool allowNegative = false)
        {
            if (rawValue.TryParseLong(out var value) && (allowNegative || value >= 0)) return value;
            throw new FormatException($"Invalid or missing {field} value in storage data: '{rawValue}'.");
        }

        return new StorageDto
        {
            Wood = ProcessValue(raw.WoodText, nameof(StorageDto.Wood)),
            Clay = ProcessValue(raw.ClayText, nameof(StorageDto.Clay)),
            Iron = ProcessValue(raw.IronText, nameof(StorageDto.Iron)),
            Crop = ProcessValue(raw.CropText, nameof(StorageDto.Crop)),
            FreeCrop = ProcessValue(raw.FreeCropText, nameof(StorageDto.FreeCrop), allowNegative: true),
            Warehouse = ProcessValue(raw.WarehouseText, nameof(StorageDto.Warehouse)),
            Granary = ProcessValue(raw.GranaryText, nameof(StorageDto.Granary))
        };
    }
}