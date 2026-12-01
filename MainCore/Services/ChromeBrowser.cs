using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace MainCore.Services;

public class ChromeSetting
{
    public required string ProfilePath { get; set; }
    public required string UserAgent { get; set; }
    public string? ProxyHost { get; set; }
    public int ProxyPort { get; set; }
    public string? ProxyUsername { get; set; }
    public string? ProxyPassword { get; set; }
    public bool IsHeadless { get; set; }
}

public sealed class ChromeBrowser(IDbContextFactory<AppDbContext> contextFactory) : IChromeBrowser
{
    private IPlaywright? _playwright;
    private IBrowserContext? _browser;
    private IPage? _mainPage;
    private IReadOnlyDictionary<string, int> _buildingNames = new Dictionary<string, int>();

    public IPage CurrentPage => _mainPage ?? throw new InvalidOperationException("Main page is not initialized.");

    public IReadOnlyDictionary<string, int> BuildingNames => _buildingNames;

    public string CurrentUrl => _mainPage?.Url ?? "";

    public ILogger Logger { get; set; } = null!;

    public bool IsInitialized => _playwright is not null && _browser is not null && _mainPage is not null;
    public bool IsHeadless { get; private set; }

    public AccountId AccountId { get; private set; }

    public void SetAccountId(AccountId accountId)
    {
        AccountId = accountId;
    }

    public async Task DelayClick()
    {
        using var context = contextFactory.CreateDbContext();
        var delay = context.ByName(AccountId, AccountSettingEnums.ClickDelayMin, AccountSettingEnums.ClickDelayMax);
        await Task.Delay(delay);
    }

    public async Task Setup(ChromeSetting setting)
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchPersistentContextAsync(GetPathUserData(setting), new()
        {
            Channel = "chrome",
            Headless = setting.IsHeadless,
            Proxy = string.IsNullOrEmpty(setting.ProxyHost) ? null : new()
            {
                Server = $"{setting.ProxyHost}:{setting.ProxyPort}",
                Username = setting.ProxyUsername,
                Password = setting.ProxyPassword
            },
            ViewportSize = ViewportSize.NoViewport,
            UserAgent = string.IsNullOrEmpty(setting.UserAgent) ? null : setting.UserAgent,
            Args =
            [
                "--ignore-certificate-errors",
                "--no-default-browser-check",
                "--no-first-run",
                "--ash-no-nudges",
                "--mute-audio",
                "--disable-gpu",
                "--disable-search-engine-choice-screen",
                "--webrtc-ip-handling-policy=disable_non_proxied_udp",
                "--force-webrtc-ip-handling-policy",
            ],
        });
        _browser.Response += OnBrowserResponse;
        IsHeadless = setting.IsHeadless;
        _mainPage = await _browser.NewPageAsync();

        var firstPage = _browser.Pages.Count > 1 ? _browser.Pages[0] : null;
        if (firstPage != null && firstPage.Url == "about:blank")
        {
            await firstPage.CloseAsync();
        }
    }

    private async void OnBrowserResponse(object? sender, IResponse response)
    {
        // 304 (revalidated cache hit) is not Ok in Playwright, so only skip error statuses
        if (response.Status >= 400 || !response.Url.Contains("/allgemein.json", StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            var raw = await response.JsonAsync<Dictionary<string, string>>();
            if (raw is null) return;

            var names = new Dictionary<string, int>();
            foreach (var (key, value) in raw)
            {
                if (key.StartsWith("gid", StringComparison.Ordinal) && int.TryParse(key.AsSpan(3), out var gid) && !string.IsNullOrWhiteSpace(value))
                    names[value.Trim()] = gid;
            }
            _buildingNames = names;
        }
        catch (Exception ex)
        {
            Logger?.Warning(ex, "Reading building names from [{Url}] failed.", response.Url);
        }
    }

    private static string GetPathUserData(ChromeSetting setting)
    {
        var pathUserData = Path.Combine(AppContext.BaseDirectory, "Data", "Cache", setting.ProfilePath);
        if (!Directory.Exists(pathUserData)) Directory.CreateDirectory(pathUserData);
        pathUserData = Path.Combine(pathUserData, string.IsNullOrEmpty(setting.ProxyHost) ? "default" : setting.ProxyHost);
        return pathUserData;
    }

    public async Task Shutdown()
    {
        var mainPage = _mainPage;
        var browser = _browser;
        var playwright = _playwright;
        _mainPage = null;
        _browser = null;
        _playwright = null;

        if (mainPage is not null)
        {
            try
            {
                await mainPage.CloseAsync();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error closing browser page during shutdown: {Message}", ex.Message);
            }
        }

        if (browser is not null)
        {
            try
            {
                await browser.CloseAsync();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error closing browser context during shutdown: {Message}", ex.Message);
            }
        }

        if (playwright is not null)
        {
            try
            {
                playwright.Dispose();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error disposing Playwright during shutdown: {Message}", ex.Message);
            }
        }
    }

    public async Task<string> Screenshot()
    {
        if (_mainPage is null)
        {
            Logger.Error("Screenshot failed: main page is null");
            return "";
        }

        var screenshot = await _mainPage.ScreenshotAsync();
        if (screenshot is null)
        {
            Logger.Error("Screenshot failed: screenshot is null");
            return "";
        }

        var fileName = Path.Combine(AppContext.BaseDirectory, "Screenshots", $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png");
        Directory.CreateDirectory(Path.GetDirectoryName(fileName)!);
        await File.WriteAllBytesAsync(fileName, screenshot ?? [], CancellationToken.None);
        return fileName;
    }

    public async Task<Result> Refresh()
    {
        if (_mainPage is null)
        {
            Logger.Error("Refresh failed: main page is null");
            return Stop.Error;
        }
        await _mainPage.ReloadAsync();
        return Result.Ok();
    }

    public async Task<Result> Navigate(string url)
    {
        if (_mainPage is null)
        {
            Logger.Error("Navigate failed: main page is null");
            return Stop.Error;
        }

        try
        {
            await _mainPage.GotoAsync(url);
            return Result.Ok();
        }
        catch (TimeoutException ex)
        {
            Logger.Error(ex, "Navigating to URL [{Url}] timed out.", url);
            return Retry.Error;
        }
    }

    public async Task<Result> Click(ILocator locator, [CallerArgumentExpression(nameof(locator))] string? expression = null)
    {
        if (_mainPage is null)
        {
            Logger.Error("Click failed: main page is null");
            return Stop.Error;
        }
        try
        {
            await locator.ClickAsync();
            await DelayClick();
            return Result.Ok();
        }
        catch (TimeoutException ex)
        {
            Logger.Error(ex, "Clicking locator [{Expression}] timed out.", expression);
            return Retry.Error;
        }
    }

    public async Task<Result> Input(ILocator locator, string content, [CallerArgumentExpression(nameof(locator))] string? expression = null)
    {
        if (_mainPage is null)
        {
            Logger.Error("Input failed: main page is null");
            return Stop.Error;
        }
        try
        {
            await locator.FillAsync(content);
            await DelayClick();
            return Result.Ok();
        }
        catch (TimeoutException ex)
        {
            Logger.Error(ex, "Inputting into locator [{Expression}] timed out.", expression);
            return Retry.Error;
        }
    }

    public async Task<Result> ExecuteJsScript(string javascript)
    {
        if (_mainPage is null)
        {
            Logger.Error("ExecuteJsScript failed: main page is null");
            return Stop.Error;
        }
        await _mainPage.EvaluateAsync(javascript);
        await DelayClick();
        return Result.Ok();
    }

    public async Task<Result> Wait(ILocator locator, [CallerArgumentExpression(nameof(locator))] string? expression = null)
    {
        if (_mainPage is null)
        {
            Logger.Error("Wait failed: main page is null");
            return Stop.Error;
        }
        try
        {
            const int timeout = 10_000; // 10 seconds in milliseconds
            await locator.WaitForAsync(new() { Timeout = timeout });
            return Result.Ok();
        }
        catch (TimeoutException ex)
        {
            Logger.Error(ex, "Waiting for locator [{Expression}] timed out.", expression);
            return Retry.Error;
        }
    }

    public async Task<Result> Wait(ILocator locator, string condition, [CallerArgumentExpression(nameof(locator))] string? expression = null)
    {
        if (_mainPage is null)
        {
            Logger.Error("Wait failed: main page is null");
            return Stop.Error;
        }
        try
        {
            await locator.WaitForFunctionAsync(condition);
            return Result.Ok();
        }
        catch (TimeoutException ex)
        {
            Logger.Error(ex, "Waiting for locator [{Expression}] timed out.", expression);
            return Retry.Error;
        }
    }

    public async Task<Result> WaitPageChanged(string url)
    {
        if (_mainPage is null)
        {
            Logger.Error("WaitPageChanged failed: main page is null");
            return Stop.Error;
        }

        try
        {
            const int timeout = 180_000; // 3 minutes in milliseconds
            await _mainPage.WaitForURLAsync(new Regex(url, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)), new() { Timeout = timeout });
            await _mainPage.WaitForLoadStateAsync();
            await _mainPage.GetServerTime().WaitForAsync(new() { Timeout = timeout });
            return Result.Ok();
        }
        catch (TimeoutException ex)
        {
            string actualUrl = _mainPage.Url;
            Logger.Error(ex, "Navigation or page load failed. Expected URL: [{Url}]. Current URL: [{ActualUrl}]", url, actualUrl);
            return Retry.Error;
        }
    }
}