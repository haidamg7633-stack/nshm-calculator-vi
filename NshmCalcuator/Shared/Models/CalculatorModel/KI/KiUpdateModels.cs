using System.Text.Json.Serialization;
using NshmCalculator.Shared.Models.PageModel;

namespace NshmCalculator.Shared.Models.CalculatorModel.KI;

/// <summary>
/// Một dòng thuộc tính trong Máy Tính Nâng Cấp Dòng Phụ Nội Công (Bản 2.1.2).
/// </summary>
public class KiUpdateAttribute
{
    public string Key { get; set; } = string.Empty;

    public string LabelKey { get; set; } = string.Empty;

    public double MaxValue { get; set; }

    public double MinValue { get; set; }

    public double MaxRate { get; set; }

    public double? InputValue { get; set; }

    public bool IsPercentInput { get; set; }

    public bool IsDirectAdd { get; set; }

    public KiUpdateAttribute Clone() => new()
    {
        Key = Key,
        LabelKey = LabelKey,
        MaxValue = MaxValue,
        MinValue = MinValue,
        MaxRate = MaxRate,
        InputValue = InputValue,
        IsPercentInput = IsPercentInput,
        IsDirectAdd = IsDirectAdd
    };
}

public class KiUpdateConfig
{
    public string Version { get; set; } = "2.1.2";

    public long InternalVersion { get; set; } = 20261223001;

    public KiUpdateAttribute[] AttributeArray { get; set; } = [];
}

public class KiUpdateRecord
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Remark { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Dictionary<string, double> InputValues { get; set; } = new();

    [JsonIgnore]
    public double TotalRate { get; set; }
}

public class KiUpdatePageModel
{
    public long ConfigVersion { get; set; }

    public List<KiUpdateAttribute> AttributeList { get; set; } = new();

    public List<KiUpdateRecord> Records { get; set; } = new();
}

public class KiUpdateItemResult
{
    public string Key { get; set; } = string.Empty;

    public string LabelKey { get; set; } = string.Empty;

    public double InputValue { get; set; }

    public double GainRatePct { get; set; }

    public double ShareOfTotalPct { get; set; }
}

public class KiUpdateCalculationResult
{
    public double TotalRatePct { get; set; }

    public List<KiUpdateItemResult> Items { get; set; } = new();
}

/// <summary>
/// Gói sao lưu cấu hình cục bộ (.json) cho Cài Đặt (Xuất / Nhập an toàn).
/// </summary>
public class BackupBundle
{
    public int SchemaVersion { get; set; } = 1;

    public string SeasonTag { get; set; } = "2.1.2";

    public string ExportedAt { get; set; } = string.Empty;

    public bool AutoRedirect { get; set; }

    public bool DenseMode { get; set; }

    public AttributePageModel? AttributePageModel { get; set; }

    public KiUpdatePageModel? KiUpdatePageModel { get; set; }
}
