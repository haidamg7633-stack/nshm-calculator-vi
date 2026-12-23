using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor;
using MudBlazor.Services;
using NshmCalculator.MudClient.Utilities;
using NshmCalculator.Shared.Models;
using System.Net.Http.Headers;
using System.Text.Json;
using NshmCalculator.MudClient;
using NshmCalculator.Shared.Localization;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var client = new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
};
client.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue
{
    NoCache = true
};
builder.Services.AddScoped(sp => client);
builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.TopCenter;

    config.SnackbarConfiguration.PreventDuplicates = false;
    config.SnackbarConfiguration.NewestOnTop = true;
    config.SnackbarConfiguration.ShowCloseIcon = true;
    config.SnackbarConfiguration.VisibleStateDuration = 5000;
    config.SnackbarConfiguration.HideTransitionDuration = 300;
    config.SnackbarConfiguration.ShowTransitionDuration = 300;
    config.SnackbarConfiguration.SnackbarVariant = Variant.Filled;
});
builder.Services.AddBlazoredLocalStorage();

#region InitConfig

UpdateLog[] updateLogs = new UpdateLog[] { };
Dictionary<string, string> tipsDictionary = new Dictionary<string, string>();
GameData gameData = new GameData();
KiUpdateConfig kiUpdateConfig = new KiUpdateConfig();
InternalArtConfig internalArtConfig = new InternalArtConfig();
TraitConfig traitConfig = new TraitConfig();
ILocalizationService localizationService = new LocalizationService();

long timeTicks = DateTime.Now.Ticks;

try
{
    var viJson = await client.GetStringAsync(ConstText.LocalizationPath + $"?t={timeTicks}");
    localizationService = LocalizationService.LoadFromJson(viJson);
}
catch (Exception ex)
{
    Console.WriteLine("Localization load fallback: " + ex.Message);
}

var gameConfigJson = await client.GetStringAsync(ConstText.GameConfigPath + $"?t={timeTicks}");
if (!string.IsNullOrEmpty(gameConfigJson))
{
    gameData = JsonSerializer.Deserialize(gameConfigJson, AppJsonContext.Default.GameData) ?? new GameData();
}

var newJson = await client.GetStringAsync(ConstText.UpdateLogPath + $"?t={timeTicks}");
if (!string.IsNullOrEmpty(newJson))
{
    var logs = JsonSerializer.Deserialize(newJson, AppJsonContext.Default.UpdateLogArray);
    if (logs is { Length: > 0 })
    {
        updateLogs = logs;
    }
}

var tipsJson = await client.GetStringAsync(ConstText.TipsJsonPath + $"?t={timeTicks}");
if (!string.IsNullOrEmpty(tipsJson))
{
    var dic = JsonSerializer.Deserialize(tipsJson, AppJsonContext.Default.DictionaryStringString);
    if (dic != null)
    {
        tipsDictionary = dic;
    }
}

try
{
    var kiUpdateJson = await client.GetStringAsync(ConstText.KiUpdateConfigPath + $"?t={timeTicks}");
    if (!string.IsNullOrEmpty(kiUpdateJson))
    {
        kiUpdateConfig = JsonSerializer.Deserialize(kiUpdateJson, AppJsonContext.Default.KiUpdateConfig) ?? new KiUpdateConfig();
    }
}
catch (Exception ex)
{
    Console.WriteLine("KiUpdate config load fallback: " + ex.Message);
}


try
{
    var internalArtsJson = await client.GetStringAsync(ConstText.InternalArtsConfigPath + $"?t={timeTicks}");
    if (!string.IsNullOrEmpty(internalArtsJson))
    {
        internalArtConfig = JsonSerializer.Deserialize(internalArtsJson, AppJsonContext.Default.InternalArtConfig) ?? new InternalArtConfig();
    }
}
catch (Exception ex)
{
    Console.WriteLine("InternalArts config load fallback: " + ex.Message);
}


try
{
    var traitsJson = await client.GetStringAsync(ConstText.TraitsConfigPath + $"?t={timeTicks}");
    if (!string.IsNullOrEmpty(traitsJson))
    {
        traitConfig = JsonSerializer.Deserialize(traitsJson, AppJsonContext.Default.TraitConfig) ?? new TraitConfig();
    }
}
catch (Exception ex)
{
    Console.WriteLine("Traits config load fallback: " + ex.Message);
}


builder.Services.AddSingleton(updateLogs);
builder.Services.AddSingleton(tipsDictionary);
builder.Services.AddSingleton(gameData);
builder.Services.AddSingleton(kiUpdateConfig);
builder.Services.AddSingleton(internalArtConfig);
builder.Services.AddSingleton(traitConfig);
builder.Services.AddSingleton(localizationService);
builder.Services.AddSingleton<UiThemeState>();
/*后面如果动态配置项多了考虑直接做一个大类*/

#endregion

await builder.Build().RunAsync();