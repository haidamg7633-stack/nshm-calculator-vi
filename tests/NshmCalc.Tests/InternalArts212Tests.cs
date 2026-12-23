using System.Text.Json;
using System.Text.RegularExpressions;
using NshmCalculator.Shared;
using NshmCalculator.Shared.Localization;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;
using Xunit;

namespace NshmCalc.Tests;

public class InternalArts212Tests
{
    private static readonly Regex ChineseCharRegex = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);

    private static string GetRepoRoot() => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static InternalArtConfig LoadConfig()
    {
        string path = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "internalArts_212.json");
        var cfg = JsonSerializer.Deserialize<InternalArtConfig>(File.ReadAllText(path));
        Assert.NotNull(cfg);
        return cfg!;
    }

    private static EnemyInfo LoadHeroDummy()
    {
        string path = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "gameData.json");
        var data = JsonSerializer.Deserialize<GameData>(File.ReadAllText(path))!;
        return data.EnemyData["2.1英雄团本木桩"];
    }

    private static AttributeCalculateInfo CreateSuiMengBase() => new()
    {
        BaseAttack = 11500,
        BaseRestraint = 12200,
        BaseElementAttack = 2800,
        BaseBreakDefense = 7200,
        BaseIgnoreAntiElement = 1900,
        BaseHit = 3388,
        BaseCriticalHits = 4816,
        BaseCriticalRate = 175,
        BaseRestrainedRate = 42,
        BaseZtCriticalHitsRate = 5,
        BaseBreakAirShield = 0
    };

    [Fact]
    public void InternalArtsConfig_HasExact16ApprovedArts_ZeroExcluded2223Arts_AndFullVietnameseLocalization()
    {
        string cfgPath = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "internalArts_212.json");
        string viPath = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "Localization", "vi_VN.json");

        string raw = File.ReadAllText(cfgPath);
        Assert.DoesNotMatch(ChineseCharRegex, raw);

        var cfg = LoadConfig();
        Assert.Equal("2.1.2", cfg.Version);
        Assert.Equal(16, cfg.InternalArts.Length);

        var ids = cfg.InternalArts.Select(a => a.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.Contains("hanjinque", ids);
        // Xác nhận 0 viên mùa 2.2/2.3 bị loại
        string[] excludedIds = ["qindanhuo", "lankuangfeng", "cuifengdi", "hanhaimen", "wangjingchuan", "junsheng", "zhanyanjue", "zhuofengjingyu"];
        foreach (string ex in excludedIds)
        {
            Assert.DoesNotContain(ex, ids);
        }

        // Xác nhận toàn bộ key tồn tại trong vi_VN.json không chứa chữ Trung
        var loc = LocalizationService.LoadFromJson(File.ReadAllText(viPath));
        foreach (var art in cfg.InternalArts)
        {
            foreach (string key in new[] { art.LabelKey, art.ElementKey, art.SummaryKey })
            {
                Assert.True(loc.ContainsKey(key), $"Thiếu key bản dịch: {key}");
                string vi = loc.T(key);
                Assert.False(string.IsNullOrWhiteSpace(vi));
                Assert.DoesNotMatch(ChineseCharRegex, vi);
            }
        }
    }

    [Fact]
    public void InternalArtUtility_EmptySlots_MatchesStandardCalculatorUtilityExactly()
    {
        var cfg = LoadConfig();
        var catalog = cfg.InternalArts.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase();
        var dummy = LoadHeroDummy();
        var setup = new InternalArtSetup();

        double dpsWithUtility = InternalArtUtility.EvaluateExpectedDps(
            baseInfo, dummy, setup, setup.EquippedSlots, InternalArtTier.None, catalog);

        double baseDmg = CalculatorUtility.CalculateBaseDamage(
            baseInfo.BaseAttack, baseInfo.BaseRestraint, baseInfo.BaseElementAttack,
            baseInfo.BaseBreakDefense, 468.0, 0.35, 0, baseInfo.BaseIgnoreAntiElement, dummy);
        double nonCrit = CalculatorUtility.CalculateNonCriticalDamage(baseDmg, baseInfo.BaseRestrainedRate / 100.0);
        double expectedDirect = CalculatorUtility.CalculateCriticalDamage(
            nonCrit, baseInfo.BaseHit, (baseInfo.BaseCriticalRate - 100.0) / 100.0,
            baseInfo.BaseCriticalHits, baseInfo.BaseZtCriticalHitsRate / 100.0, dummy, out _);

        Assert.Equal(expectedDirect, dpsWithUtility, precision: 6);
    }

    [Fact]
    public void InternalArtUtility_HandlesPoFuUnscaling_GuanTianQiongExclusion_SkillShare_AndLingYunSuperiority()
    {
        var cfg = LoadConfig();
        var catalog = cfg.InternalArts.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase();
        var dummy = LoadHeroDummy();

        // 1. Nhật Nguyệt Lưỡng Nghi (+5% / +7.5% độc lập với Khắc Chế%) -> tăng đúng 5.0% và 7.5%
        var setupEmpty = new InternalArtSetup();
        var ranking = InternalArtUtility.EvaluateAllInternalArtsRanking(baseInfo, dummy, setupEmpty, cfg.InternalArts);
        Assert.Equal(16, ranking.Count);

        var riyue = ranking.Single(r => r.Id == "riyue_liangyi");
        Assert.Equal(0.05, riyue.NormalGainPct, precision: 5);
        Assert.Equal(0.075, riyue.LingYunGainPct, precision: 5);

        // 2. Diệt Trận (+12% / +15% * SkillTagShare 0.487)
        var miezhen = ranking.Single(r => r.Id == "miezhen");
        Assert.Equal(0.12 * 0.487, miezhen.NormalGainPct, precision: 5);
        Assert.Equal(0.15 * 0.487, miezhen.LingYunGainPct, precision: 5);

        // 3. Tiêu Can Qua: Linh Vận (+8%) > Thường (+6.4%) (đã vá lỗi đảo của bản gốc)
        var xiaogange = ranking.Single(r => r.Id == "xiaogange");
        Assert.True(xiaogange.LingYunGainPct > xiaogange.NormalGainPct);

        // 4. Phá Phủ: khi đang mang Phá Phủ thường (+8%) trong bảng, tháo ra phải giảm DPS chứ không nhân trùng
        var setupWithPoFu = new InternalArtSetup
        {
            BasePanelAttackPct = 0.11,
            EquippedSlots =
            [
                new InternalArtSlotSelection { ArtId = "pofu", Tier = InternalArtTier.Normal },
                new(), new(), new(), new(), new()
            ]
        };
        double deltaRemovePoFu = InternalArtUtility.CompareSlotSets(
            baseInfo, dummy, setupWithPoFu, InternalArtSetup.CreateEmptySlots(), InternalArtTier.None, catalog);
        Assert.True(deltaRemovePoFu < -0.02, $"Tháo Phá Phủ phải giảm DPS rõ rệt, thực tế: {deltaRemovePoFu:P2}");

        // 5. Quán Thiên Khung: ở 3 Kim bị trừ 10% ST CM nên hiệu quả thấp hơn ở 0 Kim
        var setup0Metal = new InternalArtSetup { MetalZhouTianTier = 0 };
        var setup3Metal = new InternalArtSetup { MetalZhouTianTier = 3 };
        var gtq0 = InternalArtUtility.EvaluateAllInternalArtsRanking(baseInfo, dummy, setup0Metal, cfg.InternalArts)
            .Single(r => r.Id == "guantianqiong");
        var gtq3 = InternalArtUtility.EvaluateAllInternalArtsRanking(baseInfo, dummy, setup3Metal, cfg.InternalArts)
            .Single(r => r.Id == "guantianqiong");
        Assert.True(gtq0.NormalGainPct > gtq3.NormalGainPct);

        // 6. Mọi viên (trừ Quán Thiên Khung ở 3 Kim có thể thấp hơn 0) đều cho Linh Vận > Bản Thường
        foreach (var row in ranking)
        {
            Assert.True(row.LingYunGainPct >= row.NormalGainPct, $"{row.Id}: Linh Vận phải >= Bản Thường");
        }
    }

    [Fact]
    public void HanJinQue_ScalesCritToRestraintWithExactStepAndCap_ForNormalAndLingYun()
    {
        // Kiểm tra hàm chuyển hóa Chí Mạng -> Khắc Chế Thủ Lĩnh của Hám Kim Khuyết
        // Thường: mỗi 200 Chí Mạng +40 điểm, tối đa 600 điểm
        Assert.Equal(480.0, InternalArtUtility.CalculateCritToRestraintBonus(2500, 200, 40, 600), precision: 6);
        Assert.Equal(600.0, InternalArtUtility.CalculateCritToRestraintBonus(3000, 200, 40, 600), precision: 6);
        Assert.Equal(600.0, InternalArtUtility.CalculateCritToRestraintBonus(5000, 200, 40, 600), precision: 6);

        // Linh Vận: mỗi 100 Chí Mạng +25 điểm, tối đa 750 điểm
        Assert.Equal(625.0, InternalArtUtility.CalculateCritToRestraintBonus(2500, 100, 25, 750), precision: 6);
        Assert.Equal(750.0, InternalArtUtility.CalculateCritToRestraintBonus(3000, 100, 25, 750), precision: 6);
        Assert.Equal(750.0, InternalArtUtility.CalculateCritToRestraintBonus(5000, 100, 25, 750), precision: 6);

        var cfg = LoadConfig();
        var catalog = cfg.InternalArts.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var dummy = LoadHeroDummy();
        var setup = new InternalArtSetup { MetalZhouTianTier = 0 };

        // Đối chiếu end-to-end với Crit thấp (2500 -> chưa chạm trần)
        var lowCritBase = CreateSuiMengBase();
        lowCritBase.BaseCriticalHits = 2500;
        double dpsNormalLow = InternalArtUtility.EvaluateExpectedDps(
            lowCritBase, dummy, setup,
            [new InternalArtSlotSelection { ArtId = "hanjinque", Tier = InternalArtTier.Normal }],
            InternalArtTier.None, catalog);

        double expectedBaseDmgLow = CalculatorUtility.CalculateBaseDamage(
            lowCritBase.BaseAttack, lowCritBase.BaseRestraint + 480, lowCritBase.BaseElementAttack,
            lowCritBase.BaseBreakDefense, 468.0, 0.35, 0, lowCritBase.BaseIgnoreAntiElement, dummy);
        double expectedNonCritLow = CalculatorUtility.CalculateNonCriticalDamage(
            expectedBaseDmgLow, (lowCritBase.BaseRestrainedRate + 2.0) / 100.0);
        double expectedDpsLow = CalculatorUtility.CalculateCriticalDamage(
            expectedNonCritLow, lowCritBase.BaseHit, (lowCritBase.BaseCriticalRate - 100.0) / 100.0,
            lowCritBase.BaseCriticalHits, lowCritBase.BaseZtCriticalHitsRate / 100.0, dummy, out _);

        Assert.Equal(expectedDpsLow, dpsNormalLow, precision: 6);

        // Đối chiếu end-to-end với Crit cao (4816 -> chạm trần 750 ở Linh Vận)
        var highCritBase = CreateSuiMengBase();
        double dpsLingYunHigh = InternalArtUtility.EvaluateExpectedDps(
            highCritBase, dummy, setup,
            [new InternalArtSlotSelection { ArtId = "hanjinque", Tier = InternalArtTier.LingYun }],
            InternalArtTier.None, catalog);

        double expectedBaseDmgHigh = CalculatorUtility.CalculateBaseDamage(
            highCritBase.BaseAttack, highCritBase.BaseRestraint + 750, highCritBase.BaseElementAttack,
            highCritBase.BaseBreakDefense, 468.0, 0.35, 0, highCritBase.BaseIgnoreAntiElement, dummy);
        double expectedNonCritHigh = CalculatorUtility.CalculateNonCriticalDamage(
            expectedBaseDmgHigh, (highCritBase.BaseRestrainedRate + 2.5) / 100.0);
        double expectedDpsHigh = CalculatorUtility.CalculateCriticalDamage(
            expectedNonCritHigh, highCritBase.BaseHit, (highCritBase.BaseCriticalRate - 100.0) / 100.0,
            highCritBase.BaseCriticalHits, highCritBase.BaseZtCriticalHitsRate / 100.0, dummy, out _);

        Assert.Equal(expectedDpsHigh, dpsLingYunHigh, precision: 6);
    }
}
