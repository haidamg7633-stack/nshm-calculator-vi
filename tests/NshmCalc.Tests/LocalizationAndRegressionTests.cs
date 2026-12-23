using System.Text.Json;
using System.Text.RegularExpressions;
using NshmCalculator.Shared;
using NshmCalculator.Shared.Localization;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;
using Xunit;

namespace NshmCalc.Tests;

public class LocalizationAndRegressionTests
{
    private static readonly Regex ChineseCharRegex = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);

    private static readonly string[] ForbiddenLegacyTerms =
    [
        "Khí Thuẫn",
        "Phá Thuẫn",
        "Lực Lượng",
        "Hội Tâm",
        "Hội Thương"
    ];

    private static string GetRepoRoot() => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static LocalizationService LoadViLocalization()
    {
        string path = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "Localization", "vi_VN.json");
        Assert.True(File.Exists(path), $"Không tìm thấy vi_VN.json tại {path}");
        return LocalizationService.LoadFromJson(File.ReadAllText(path));
    }

    private static GameData LoadGameData()
    {
        string path = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "gameData.json");
        var data = JsonSerializer.Deserialize<GameData>(File.ReadAllText(path));
        Assert.NotNull(data);
        return data!;
    }

    [Fact]
    public void LocalizationService_LoadsAllExpectedSections_AndCoversAllActivePveDataKeys()
    {
        var loc = LoadViLocalization();
        var gameData = LoadGameData();

        string[] expectedSections =
        [
            "glossaryCore", "stats", "classes", "dummies", "ui",
            "skills", "internalArts", "uniqueGears", "forgingEffects",
            "traits", "buffs", "descriptions"
        ];

        foreach (string section in expectedSections)
        {
            Assert.True(loc.Sections.ContainsKey(section), $"Thiếu nhóm '{section}' trong vi_VN.json");
            Assert.NotEmpty(loc.Sections[section]);
        }

        // Mọi cọc gỗ 2.1 trong gameData.json phải có bản dịch tiếng Việt khác rỗng và khác chuỗi gốc CN
        foreach (string enemyKey in gameData.EnemyData.Keys)
        {
            Assert.True(loc.ContainsKey(enemyKey), $"Thiếu bản dịch cọc gỗ: {enemyKey}");
            string vi = loc.T(enemyKey);
            Assert.False(string.IsNullOrWhiteSpace(vi));
            Assert.False(ChineseCharRegex.IsMatch(vi), $"Bản dịch cọc gỗ còn chữ Trung: {vi}");
        }

        // Mọi chỉ số ImproveScore trong gameData.json phải có bản dịch tiếng Việt
        foreach (var improve in gameData.ImproveScore)
        {
            Assert.True(loc.ContainsKey(improve.Name), $"Thiếu bản dịch ImproveScore: {improve.Name}");
            string vi = loc.T(improve.Name);
            Assert.False(string.IsNullOrWhiteSpace(vi));
            Assert.False(ChineseCharRegex.IsMatch(vi), $"Bản dịch chỉ số còn chữ Trung: {vi}");
        }

        // Fallback an toàn không throw exception
        Assert.Equal("unknown_key_123", loc.T("unknown_key_123"));
        Assert.Equal(string.Empty, loc.T(null));
    }

    [Fact]
    public void LocalizationService_SupportsAccentedUnaccentedAndOriginalSearch()
    {
        var loc = LoadViLocalization();

        Assert.True(loc.MatchesSearch("2.1英雄团本木桩", "Cọc Anh Hùng"));
        Assert.True(loc.MatchesSearch("2.1英雄团本木桩", "coc anh hung"));
        Assert.True(loc.MatchesSearch("2.1英雄团本木桩", "英雄团本"));

        Assert.True(loc.MatchesSearch("会心", "Chí Mạng"));
        Assert.True(loc.MatchesSearch("会心", "chi mang"));
        Assert.True(loc.MatchesSearch("会心", "会心"));

        Assert.True(loc.MatchesSearch("碎梦", "toai mong"));
        Assert.False(loc.MatchesSearch("碎梦", "huyet ha"));
    }

    [Fact]
    public void LocalizationValues_AndActiveRazorPages_ContainZeroChineseAndZeroForbiddenTerms()
    {
        var loc = LoadViLocalization();

        // 1. Quét toàn bộ VALUE của vi_VN.json
        foreach (var (key, value) in loc.AllEntries)
        {
            Assert.False(string.IsNullOrWhiteSpace(value), $"Key '{key}' có giá trị rỗng.");
            Assert.False(ChineseCharRegex.IsMatch(value), $"Giá trị của key '{key}' còn sót chữ Trung: {value}");

            foreach (string forbidden in ForbiddenLegacyTerms)
            {
                Assert.DoesNotContain(forbidden, value, StringComparison.OrdinalIgnoreCase);
            }
        }

        // 2. Quét toàn bộ file .razor đang hoạt động trong MudClient
        string mudClientDir = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient");
        var razorFiles = Directory.GetFiles(mudClientDir, "*.razor", SearchOption.AllDirectories);
        Assert.NotEmpty(razorFiles);

        foreach (string file in razorFiles)
        {
            string content = File.ReadAllText(file);
            Assert.False(ChineseCharRegex.IsMatch(content), $"Tệp Razor còn sót ký tự Trung: {Path.GetFileName(file)}");

            foreach (string forbidden in ForbiddenLegacyTerms)
            {
                Assert.DoesNotContain(forbidden, content, StringComparison.OrdinalIgnoreCase);
            }
        }

        // 3. Quét tipsContent.json, updatelog.json, index.html, ConstText.cs
        string[] extraUiFiles =
        [
            Path.Combine(mudClientDir, "wwwroot", "data", "tipsContent.json"),
            Path.Combine(mudClientDir, "wwwroot", "data", "updatelog.json"),
            Path.Combine(mudClientDir, "wwwroot", "index.html"),
            Path.Combine(mudClientDir, "Utilities", "ConstText.cs")
        ];

        foreach (string file in extraUiFiles)
        {
            string content = File.ReadAllText(file);
            Assert.False(ChineseCharRegex.IsMatch(content), $"Tệp UI còn sót ký tự Trung: {Path.GetFileName(file)}");
            foreach (string forbidden in ForbiddenLegacyTerms)
            {
                Assert.DoesNotContain(forbidden, content, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void CSharpLogicKeys_ImproveScoreAndKiInfoMatching_RemainIntactAfterLocalization()
    {
        var gameData = LoadGameData();
        var loc = LoadViLocalization();

        Assert.Equal(9, gameData.ImproveScore.Length);

        var player = new PlayerBaseInfo
        {
            BaseAttack = 10000,
            BaseRestraint = 11000,
            BaseElementAttack = 2500,
            BaseBreakDefense = 5000,
            BaseHit = 2700,
            BaseCriticalHits = 4200,
            BaseCriticalRate = 165,
            BaseZtCriticalHitsRate = 5
        };
        var dummy = gameData.EnemyData["2.1普通团本木桩"];
        var baseRate = CalculatorUtility.CalculatePerGains(player, dummy, new DeliveryData(), includeSuiMengExtraCrit: true);

        foreach (BaseAttributeImprove improve in gameData.ImproveScore)
        {
            var ki = new KIInfo(improve);
            // Xác nhận khóa logic CN vẫn khớp 100% với KIInfo._nameDic (không rơi vào nhánh "Temp")
            Assert.Equal(improve.Name, ki.Name);
            Assert.NotEqual("Temp", ki.Name);

            string localizedSummary = ki.GetLocalizedSummary(loc.T);
            Assert.False(ChineseCharRegex.IsMatch(localizedSummary), $"Summary Nội Công còn chữ Trung: {localizedSummary}");
            Assert.NotEqual(loc.T("无数值"), localizedSummary);

            double gain = ki.IncreaseStrength * baseRate.Strength
                        + ki.IncreaseLightness * baseRate.Lightness
                        + ((ki.IncreaseStamina + ki.IncreaseVitality) * 1.65 + ki.IncreaseFullAttack + ki.IncreaseHalfAttack * 0.5 + ki.IncreaseRestraint) * baseRate.AttackAndRestraint
                        + ki.IncreaseBreakDefense * baseRate.BreakDefense
                        + ki.IncreaseElementAttack * baseRate.ElementAttack
                        + ki.IncreaseCriticalHits * baseRate.CriticalHits
                        + ki.IncreaseHit * baseRate.Hit;

            Assert.True(gain > 0.0, $"Khóa logic '{improve.Name}' không kích hoạt hiệu quả tính toán.");
        }
    }

    [Fact]
    public void SuiMeng21_RepresentativeBuildDeltas_ActivateExpectedDpsGains()
    {
        var gameData = LoadGameData();
        var heroDummy = gameData.EnemyData["2.1英雄团本木桩"];
        const double rate1 = 468.0;
        const double rate2 = 0.35;

        // Nền Toái Mộng 2.1 đánh Cọc Anh Hùng 2.1
        int baseAtk = 10500, baseRes = 11500, baseEle = 2600, baseBreakDef = 6500, baseIgnoreEle = 1500;
        int baseHit = 3388, baseCrit = 4816;
        double baseCritSub = (175.0 - 100.0) / 100.0;
        double baseResRate = 0.42;

        double baseDmg = CalculatorUtility.CalculateBaseDamage(baseAtk, baseRes, baseEle, baseBreakDef, rate1, rate2, 0, baseIgnoreEle, heroDummy);
        double baseNonCrit = CalculatorUtility.CalculateNonCriticalDamage(baseDmg, baseResRate);
        double baseExpected = CalculatorUtility.CalculateCriticalDamage(baseNonCrit, baseHit, baseCritSub, baseCrit, 0.0, heroDummy, out double baseCritRate);

        // Tổ hợp 1: Chu Thiên 3 Kim (+5% Chí Mạng) + Nội Công cộng 20 Thân Pháp (Toái Mộng: +5/6 Chính Xác, +2.2 Chí Mạng mỗi điểm)
        int combo1Hit = baseHit + (int)Math.Round(20 * CalculatorUtility.LightnessToHit);
        int combo1Crit = baseCrit + (int)Math.Round(20 * (CalculatorUtility.LightnessToCriticalHits + CalculatorUtility.SuiMengLightnessExtraCrit));
        double combo1Expected = CalculatorUtility.CalculateCriticalDamage(baseNonCrit, combo1Hit, baseCritSub, combo1Crit, 0.05, heroDummy, out double combo1CritRate);
        Assert.True(combo1CritRate > baseCritRate + 0.05, "Tổ hợp 3 Kim + Thân Pháp Toái Mộng phải tăng Chí Mạng > 5%.");
        Assert.True(combo1Expected > baseExpected, "Tổ hợp 1 phải tăng DPS kỳ vọng.");

        // Tổ hợp 2: Độc Trân / Đặc Kỹ tăng Xuyên Kháng Nguyên Tố (+800) & Công Nguyên Tố (+450)
        double combo2BaseDmg = CalculatorUtility.CalculateBaseDamage(baseAtk, baseRes, baseEle + 450, baseBreakDef, rate1, rate2, 0, baseIgnoreEle + 800, heroDummy);
        double combo2Expected = CalculatorUtility.CalculateCriticalDamage(
            CalculatorUtility.CalculateNonCriticalDamage(combo2BaseDmg, baseResRate),
            baseHit, baseCritSub, baseCrit, 0.0, heroDummy, out _);
        Assert.True(combo2BaseDmg > baseDmg);
        Assert.True(combo2Expected > baseExpected, "Tổ hợp Xuyên Kháng + Công Nguyên Tố phải tăng DPS kỳ vọng.");

        // Tổ hợp 3: Độc Trân / Đặc Kỹ tăng Phá Phòng (+1500), Công Kích (+400) & Sát Thương Chí Mạng (+8%)
        double combo3BaseDmg = CalculatorUtility.CalculateBaseDamage(baseAtk + 400, baseRes, baseEle, baseBreakDef + 1500, rate1, rate2, 0, baseIgnoreEle, heroDummy);
        double combo3Expected = CalculatorUtility.CalculateCriticalDamage(
            CalculatorUtility.CalculateNonCriticalDamage(combo3BaseDmg, baseResRate),
            baseHit, baseCritSub + 0.08, baseCrit, 0.0, heroDummy, out _);
        Assert.True(combo3BaseDmg > baseDmg);
        Assert.True(combo3Expected > baseExpected, "Tổ hợp Phá Phòng + Công Kích + Sát Thương Chí Mạng phải tăng DPS kỳ vọng.");
    }
}
