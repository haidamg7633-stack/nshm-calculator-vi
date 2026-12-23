using System.Text.Json.Serialization;
using NshmCalculator.Shared.Models;
using NshmCalculator.Shared.Models.BaseModel;

namespace NshmCalculator.MudClient.Utilities;

/// <summary>
/// Source-generated JSON serialization context giúp chống IL Trimmer cắt mất metadata
/// khi đóng gói Blazor WebAssembly ở chế độ Release (PublishTrimmed=true).
/// </summary>
[JsonSerializable(typeof(GameData))]
[JsonSerializable(typeof(UpdateLog[]))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal partial class AppJsonContext : JsonSerializerContext
{
}
