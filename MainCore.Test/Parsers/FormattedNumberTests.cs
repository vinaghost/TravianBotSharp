using System.Text.Json;
using MainCore.Features.Update;
using MainCore.Shared;
using Microsoft.Playwright;

namespace MainCore.Test.Parsers;

public class FormattedNumberTests
{
    [Theory]
    [InlineData("-1", -1L)]
    [InlineData("−1", -1L)]
    [InlineData("0", 0L)]
    [InlineData("(1,234)", 1234L)]
    [InlineData("1.234.567", 1234567L)]
    [InlineData("1&#160;234", 1234L)]
    [InlineData("9'223'372'036'854'775'807", long.MaxValue)]
    [InlineData("-9223372036854775808", long.MinValue)]
    public void TryParseLong_ParsesValidValues(string text, long expected)
    {
        text.TryParseLong(out var actual).ShouldBeTrue();
        actual.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-")]
    [InlineData("10-20")]
    [InlineData("1-")]
    [InlineData("1,23")]
    [InlineData("not available")]
    [InlineData("9223372036854775808")]
    public void TryParseLong_RejectsInvalidValues(string? text)
    {
        text.TryParseLong(out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("2147483647", true, int.MaxValue)]
    [InlineData("-2147483648", true, int.MinValue)]
    [InlineData("2147483648", false, 0)]
    [InlineData("-2147483649", false, 0)]
    public void TryParseInt_ChecksIntegerRange(string text, bool success, int expected)
    {
        text.TryParseInt(out var actual).ShouldBe(success);
        actual.ShouldBe(expected);
    }

    [Fact]
    public async Task GetData_PreservesNegativeFreeCrop()
    {
        var page = CreateStoragePage("-1", "1,000");
        var storage = await UpdateStorageCommand.GetData(page);
        storage.FreeCrop.ShouldBe(-1L);
        storage.Warehouse.ShouldBe(1000L);
    }

    [Theory]
    [InlineData("")]
    [InlineData("10-20")]
    [InlineData("-1")]
    public async Task GetData_RejectsInvalidWarehouse(string warehouse)
    {
        var page = CreateStoragePage("-1", warehouse);
        var error = await Should.ThrowAsync<FormatException>(() => UpdateStorageCommand.GetData(page));
        error.Message.ShouldContain("Warehouse");
    }

    private static IPage CreateStoragePage(string freeCrop, string warehouse)
    {
        var page = Substitute.For<IPage>();
        var data = JsonSerializer.SerializeToElement(new
        {
            WoodText = "1", ClayText = "2", IronText = "3", CropText = "4",
            FreeCropText = freeCrop, WarehouseText = warehouse, GranaryText = "1000"
        });
        page.EvaluateAsync<JsonElement>(Arg.Any<string>(), Arg.Any<object?>()).Returns(Task.FromResult(data));
        return page;
    }
}
