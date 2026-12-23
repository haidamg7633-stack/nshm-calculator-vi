using System.Text.Json;
using System.Text.RegularExpressions;
using NshmCalculator.Shared;
using NshmCalculator.Shared.Localization;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;
using NshmCalculator.Shared.Models.PageModel;
using Xunit;

namespace NshmCalc.Tests;

public class KiUpdateAndBackupTests
{
    private static readonly Regex ChineseCharRegex = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);

    private static string GetRepoRoot() => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Fact]
    public void ConfigKiUpdate_LoadsCleanly_AndEveryLabelKeyExistsInVietnameseLocalization()
    {
        string cfgPath = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "config_KiUpdate.json");
        string viPath = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "Localization", "vi_VN.json");

        Assert.True(File.Exists(cfgPath));
        string cfgRaw = File.ReadAllText(cfgPath);
        Assert.DoesNotMatch(ChineseCharRegex, cfgRaw);

        var config = JsonSerializer.Deserialize<KiUpdateConfig>(cfgRaw);
        Assert.NotNull(config);
        Assert.Equal("2.1.2", config!.Version);
        Assert.NotEmpty(config.AttributeArray);

        var loc = LocalizationService.LoadFromJson(File.ReadAllText(viPath));
        foreach (var attr in config.AttributeArray)
        {
            Assert.True(loc.ContainsKey(attr.LabelKey), $"Thiếu key bản dịch: {attr.LabelKey}");
            string vi = loc.T(attr.LabelKey);
            Assert.False(string.IsNullOrWhiteSpace(vi));
            Assert.DoesNotMatch(ChineseCharRegex, vi);
        }
    }

    [Fact]
    public void KiUpdateUtility_CalculatesProportionalGainDirectAddAndRecordRecalculationAccurately()
    {
        var attrs = new List<KiUpdateAttribute>
        {
            new() { Key = "attack", LabelKey = "kiUpdate.attr.attack", MaxValue = 179, MaxRate = 1.35, InputValue = 179 },
            new() { Key = "breakDefense", LabelKey = "kiUpdate.attr.breakDefense", MaxValue = 262, MaxRate = 1.25, InputValue = 131 },
            new() { Key = "lingYun", LabelKey = "kiUpdate.attr.lingYun", MaxValue = 0, MaxRate = 0, InputValue = 1.5, IsDirectAdd = true }
        };

        var result = KiUpdateUtility.Calculate(attrs);

        // 179/179*1.35 = 1.35; 131/262*1.25 = 0.625; lingYun direct = 1.50 => total = 3.475
        Assert.Equal(3.475, result.TotalRatePct, precision: 6);
        Assert.Equal(3, result.Items.Count);
        Assert.Equal("lingYun", result.Items[0].Key);
        Assert.Equal(100.0, result.Items.Sum(i => i.ShareOfTotalPct), precision: 6);

        // Kiểm tra bảo vệ MaxValue = 0 (không phải IsDirectAdd) không trả NaN/Infinity
        var zeroMaxAttr = new KiUpdateAttribute { Key = "bad", MaxValue = 0, MaxRate = 1.0, InputValue = 50, IsDirectAdd = false };
        Assert.Equal(0.0, KiUpdateUtility.CalculateItemRate(zeroMaxAttr));

        // Kiểm tra RecalculateRecordTotalRate tự động cập nhật khi đổi MaxRate
        var rec = new KiUpdateRecord
        {
            Id = 1,
            Title = "Phá Phủ +25",
            InputValues = new Dictionary<string, double> { ["attack"] = 179, ["lingYun"] = 1.5 }
        };
        double rateBefore = KiUpdateUtility.RecalculateRecordTotalRate(rec, attrs);
        Assert.Equal(2.85, rateBefore, precision: 6);

        attrs[0].MaxRate = 2.0;
        double rateAfter = KiUpdateUtility.RecalculateRecordTotalRate(rec, attrs);
        Assert.Equal(3.5, rateAfter, precision: 6);
    }

    [Fact]
    public void ValidateAndParseBackupJson_RejectsInvalidAndSanitizesAirShieldToZero()
    {
        // Chặn JSON hỏng & trống
        Assert.False(KiUpdateUtility.ValidateAndParseBackupJson("").Ok);
        Assert.False(KiUpdateUtility.ValidateAndParseBackupJson("{broken").Ok);

        // Chặn sai schemaVersion
        string wrongSchema = JsonSerializer.Serialize(new BackupBundle
        {
            SchemaVersion = 99,
            AttributePageModel = new AttributePageModel()
        });
        Assert.False(KiUpdateUtility.ValidateAndParseBackupJson(wrongSchema).Ok);

        // Chấp nhận gói hợp lệ và tự khóa AirShield / BreakAirShield về 0
        var attrModel = new AttributePageModel
        {
            PageEnemyInfo = new EnemyInfo { AirShield = 1800 }
        };
        attrModel.PageCalculateInfo.BaseAttack = 12345;
        attrModel.PageCalculateInfo.BaseBreakAirShield = 900;
        attrModel.PageCalculateInfo.IncreaseBreakAirShield = 200;

        string validJson = JsonSerializer.Serialize(new BackupBundle
        {
            SchemaVersion = KiUpdateUtility.CurrentBackupSchemaVersion,
            SeasonTag = "2.1.2",
            ExportedAt = "2026-12-23T10:00:00Z",
            DenseMode = true,
            AutoRedirect = true,
            AttributePageModel = attrModel
        });

        var (ok, bundle, errors) = KiUpdateUtility.ValidateAndParseBackupJson(validJson);
        Assert.True(ok, string.Join("; ", errors));
        Assert.NotNull(bundle);
        Assert.True(bundle!.DenseMode);
        Assert.Equal(12345, bundle.AttributePageModel!.PageCalculateInfo.BaseAttack);
        Assert.Equal(0, bundle.AttributePageModel.PageCalculateInfo.BaseBreakAirShield);
        Assert.Equal(0, bundle.AttributePageModel.PageCalculateInfo.IncreaseBreakAirShield);
        Assert.Equal(0, bundle.AttributePageModel.PageEnemyInfo.AirShield);
    }
}
