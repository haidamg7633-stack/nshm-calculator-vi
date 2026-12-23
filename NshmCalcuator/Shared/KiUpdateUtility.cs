using System.Text;
using System.Text.Json;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

namespace NshmCalculator.Shared;

/// <summary>
/// Tiện ích thuần tính hiệu quả nâng cấp dòng phụ Nội Công 2.1.2 và kiểm tra hợp lệ gói sao lưu JSON.
/// </summary>
public static class KiUpdateUtility
{
    public const int CurrentBackupSchemaVersion = 1;
    public const int MaxBackupBytes = 512 * 1024;

    public static double CalculateItemRate(KiUpdateAttribute attr, double? overrideInput = null)
    {
        double? val = overrideInput ?? attr.InputValue;
        if (!val.HasValue || !double.IsFinite(val.Value) || val.Value == 0.0)
        {
            return 0.0;
        }

        if (attr.IsDirectAdd)
        {
            return val.Value;
        }

        if (!double.IsFinite(attr.MaxValue) || attr.MaxValue <= 0.0 || !double.IsFinite(attr.MaxRate))
        {
            return 0.0;
        }

        return (val.Value / attr.MaxValue) * attr.MaxRate;
    }

    public static KiUpdateCalculationResult Calculate(IEnumerable<KiUpdateAttribute> attributes)
    {
        var items = new List<KiUpdateItemResult>();
        double total = 0.0;

        foreach (var attr in attributes)
        {
            double? val = attr.InputValue;
            if (!val.HasValue || !double.IsFinite(val.Value) || val.Value == 0.0)
            {
                continue;
            }

            double gain = CalculateItemRate(attr);
            total += gain;
            items.Add(new KiUpdateItemResult
            {
                Key = attr.Key,
                LabelKey = attr.LabelKey,
                InputValue = val.Value,
                GainRatePct = gain
            });
        }

        if (Math.Abs(total) > 1e-9)
        {
            foreach (var item in items)
            {
                item.ShareOfTotalPct = (item.GainRatePct / total) * 100.0;
            }
        }

        items.Sort((a, b) => b.GainRatePct.CompareTo(a.GainRatePct));

        return new KiUpdateCalculationResult
        {
            TotalRatePct = total,
            Items = items
        };
    }

    public static double RecalculateRecordTotalRate(
        KiUpdateRecord record,
        IEnumerable<KiUpdateAttribute> currentAttributes)
    {
        double total = 0.0;
        var attrMap = currentAttributes.ToDictionary(a => a.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var (key, val) in record.InputValues)
        {
            if (!double.IsFinite(val)) continue;
            if (attrMap.TryGetValue(key, out var attr))
            {
                total += CalculateItemRate(attr, val);
            }
        }

        record.TotalRate = total;
        return total;
    }

    public static (bool Ok, BackupBundle? Bundle, List<string> Errors) ValidateAndParseBackupJson(
        string? rawJson,
        JsonSerializerOptions? options = null)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            errors.Add("Tệp sao lưu trống.");
            return (false, null, errors);
        }

        if (Encoding.UTF8.GetByteCount(rawJson) > MaxBackupBytes)
        {
            errors.Add("Tệp sao lưu vượt quá giới hạn dung lượng 512 KB.");
            return (false, null, errors);
        }

        BackupBundle? bundle;
        try
        {
            bundle = options != null
                ? JsonSerializer.Deserialize<BackupBundle>(rawJson, options)
                : JsonSerializer.Deserialize<BackupBundle>(rawJson);
        }
        catch (JsonException)
        {
            errors.Add("Tệp không đúng định dạng JSON hợp lệ.");
            return (false, null, errors);
        }

        if (bundle == null)
        {
            errors.Add("Không thể đọc nội dung sao lưu.");
            return (false, null, errors);
        }

        if (bundle.SchemaVersion != CurrentBackupSchemaVersion)
        {
            errors.Add($"Phiên bản sao lưu không hợp lệ (nhận được v{bundle.SchemaVersion}, cần v{CurrentBackupSchemaVersion}).");
        }

        if (bundle.AttributePageModel == null && bundle.KiUpdatePageModel == null)
        {
            errors.Add("Tệp sao lưu không chứa dữ liệu hồ sơ nào.");
        }

        if (bundle.AttributePageModel != null)
        {
            var info = bundle.AttributePageModel.PageCalculateInfo;
            if (info != null)
            {
                if (info.BaseAttack < 0 || info.BaseHit < 0 || info.BaseCriticalHits < 0 || info.BaseBreakDefense < 0)
                {
                    errors.Add("Hồ sơ PvE chứa chỉ số cơ bản âm không hợp lệ.");
                }
                // Khóa chuẩn PvE 2.1: Khiên Khí / Phá Khiên = 0
                info.BaseBreakAirShield = 0;
                info.IncreaseBreakAirShield = 0;
            }

            if (bundle.AttributePageModel.PageEnemyInfo != null)
            {
                bundle.AttributePageModel.PageEnemyInfo.AirShield = 0;
            }
        }

        if (bundle.KiUpdatePageModel != null)
        {
            foreach (var attr in bundle.KiUpdatePageModel.AttributeList)
            {
                if (string.IsNullOrWhiteSpace(attr.Key))
                {
                    errors.Add("Thiếu mã thuộc tính trong danh sách Nội Công.");
                    break;
                }
                if (!double.IsFinite(attr.MaxValue) || attr.MaxValue < 0 || !double.IsFinite(attr.MaxRate))
                {
                    errors.Add($"Tham số thuộc tính '{attr.Key}' không hợp lệ.");
                    break;
                }
            }
        }

        return errors.Count == 0 ? (true, bundle, errors) : (false, null, errors);
    }
}
