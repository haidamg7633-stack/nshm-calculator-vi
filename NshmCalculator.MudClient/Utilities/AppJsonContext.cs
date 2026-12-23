using System.Text.Json.Serialization;
using NshmCalculator.Shared.Models;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;
using NshmCalculator.Shared.Models.PageModel;

namespace NshmCalculator.MudClient.Utilities;

/// <summary>
/// Source-generated JSON serialization context giúp chống IL Trimmer cắt mất metadata
/// khi đóng gói Blazor WebAssembly ở chế độ Release (PublishTrimmed=true).
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(GameData))]
[JsonSerializable(typeof(UpdateLog[]))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(KiUpdateConfig))]
[JsonSerializable(typeof(KiUpdatePageModel))]
[JsonSerializable(typeof(InternalArtConfig))]
[JsonSerializable(typeof(InternalArtSetup))]
[JsonSerializable(typeof(TraitConfig))]
[JsonSerializable(typeof(TraitSetup))]
[JsonSerializable(typeof(AttributePageModel))]
[JsonSerializable(typeof(BackupBundle))]
internal partial class AppJsonContext : JsonSerializerContext
{
}
