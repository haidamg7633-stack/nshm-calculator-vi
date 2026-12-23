using System.Text.Json;
using System.Text.RegularExpressions;
using NshmCalculator.Shared;
using NshmCalculator.Shared.Localization;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;
using Xunit;

namespace NshmCalc.Tests;

public class Traits212Tests
{
    private static readonly Regex ChineseCharRegex = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);

    private static string GetRepoRoot() => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static TraitConfig LoadConfig()
    {
        string path = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "traits_212.json");
        var cfg = JsonSerializer.Deserialize<TraitConfig>(File.ReadAllText(path));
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
    public void TraitsConfig_Has6MajorAnd18MinorTraits_ZeroChineseChars_AndFullVietnameseLocalization()
    {
        string cfgPath = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "traits_212.json");
        string viPath = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "Localization", "vi_VN.json");

        string raw = File.ReadAllText(cfgPath);
        Assert.DoesNotMatch(ChineseCharRegex, raw);

        var cfg = LoadConfig();
        Assert.Equal("2.1.2", cfg.Version);
        Assert.Equal(6, cfg.Traits.Count(t => t.Category == TraitCategory.Major));
        Assert.Equal(18, cfg.Traits.Count(t => t.Category == TraitCategory.Minor));

        var loc = LocalizationService.LoadFromJson(File.ReadAllText(viPath));
        foreach (var trait in cfg.Traits)
        {
            foreach (string key in new[] { trait.LabelKey, trait.SourceKey, trait.SummaryKey })
            {
                Assert.True(loc.ContainsKey(key), $"Thiếu key bản dịch: {key}");
                string vi = loc.T(key);
                Assert.False(string.IsNullOrWhiteSpace(vi));
                Assert.DoesNotMatch(ChineseCharRegex, vi);
            }
        }
    }

    [Fact]
    public void TraitUtility_EmptySetup_MatchesStandardCalculatorUtilityExactly()
    {
        var cfg = LoadConfig();
        var catalog = cfg.Traits.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase();
        var dummy = LoadHeroDummy();
        var setup = new TraitSetup
        {
            PlayerClass = "suimeng",
            MajorTraitId = null,
            MinorTraitIds = [null, null, null, null, null, null]
        };

        double dpsViaTrait = TraitUtility.EvaluateExpectedDps(
            baseInfo, dummy, setup, 0.11, null, setup.MinorTraitIds, catalog);

        double baseDmg = CalculatorUtility.CalculateBaseDamage(
            baseInfo.BaseAttack, baseInfo.BaseRestraint, baseInfo.BaseElementAttack,
            baseInfo.BaseBreakDefense, 468.0, 0.35, 0, baseInfo.BaseIgnoreAntiElement, dummy);
        double nonCrit = CalculatorUtility.CalculateNonCriticalDamage(baseDmg, baseInfo.BaseRestrainedRate / 100.0);
        double expectedDirect = CalculatorUtility.CalculateCriticalDamage(
            nonCrit, baseInfo.BaseHit, (baseInfo.BaseCriticalRate - 100.0) / 100.0,
            baseInfo.BaseCriticalHits, baseInfo.BaseZtCriticalHitsRate / 100.0, dummy, out _);

        Assert.Equal(expectedDirect, dpsViaTrait, precision: 6);
    }

    [Fact]
    public void TraitUtility_PanelTraitsUnscaleWithZeroDrift_WhenCandidateEqualsBaseline()
    {
        var cfg = LoadConfig();
        var catalog = cfg.Traits.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase();
        var dummy = LoadHeroDummy();
        var setup = new TraitSetup
        {
            PlayerClass = "suimeng",
            MajorTraitId = "major_suimeng",
            MinorTraitIds = ["minor_daoyi", "minor_woshu", "minor_jianxin", "minor_xiangtiange", "minor_cuihungu", "minor_qixiang"],
            TraitLevel = 31,
            Agility = 650,
            Vitality = 320,
            Endurance = 380,
            IsZhaiZhaiMenDisciple = true
        };

        // Đổi sang chính bộ đang mang phải có chênh lệch đúng bằng 0.0
        double selfDelta = TraitUtility.CompareTraitSets(
            baseInfo, dummy, setup, 0.11, setup.MajorTraitId, setup.MinorTraitIds, catalog);
        Assert.Equal(0.0, selfDelta, precision: 8);
    }

    [Fact]
    public void UserUploadedTraits_MatchExactVng212NumbersAndMechanics()
    {
        var cfg = LoadConfig();
        var catalog = cfg.Traits.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase();
        var dummy = LoadHeroDummy();

        // 1. Kim Cổ Bác Đồ: 8s roll, 25.1s duration -> p=20% => 50.208%, p=30% (Vô Câu) => 67.114875%
        Assert.Equal(0.50208, TraitUtility.CalculateJinGuUptime(false), precision: 5);
        Assert.Equal(0.67114875, TraitUtility.CalculateJinGuUptime(true), precision: 6);

        // 2. Rẽ Sóng Cưỡi Gió: 150 (Vô Câu 180) cơ bản, 300 (80%) -> 600 (55%)
        Assert.Equal(472.5, TraitUtility.CalculateReSongExpectedRestraint(false), precision: 5);
        Assert.Equal(478.5, TraitUtility.CalculateReSongExpectedRestraint(true), precision: 5);

        // 3. Chiết Kinh Hóa Chủy (+180 Xuyên Kháng Nguyên Tố)
        var emptySetup = new TraitSetup
        {
            PlayerClass = "suimeng",
            MajorTraitId = null,
            MinorTraitIds = [null, null, null, null, null, null]
        };
        double dpsZheJing = TraitUtility.EvaluateExpectedDps(
            baseInfo, dummy, emptySetup, 0.11, null, ["minor_zhejing"], catalog);
        double directBaseZheJing = CalculatorUtility.CalculateBaseDamage(
            baseInfo.BaseAttack, baseInfo.BaseRestraint, baseInfo.BaseElementAttack,
            baseInfo.BaseBreakDefense, 468.0, 0.35, 0, baseInfo.BaseIgnoreAntiElement + 180, dummy);
        double directDpsZheJing = CalculatorUtility.CalculateCriticalDamage(
            CalculatorUtility.CalculateNonCriticalDamage(directBaseZheJing, baseInfo.BaseRestrainedRate / 100.0),
            baseInfo.BaseHit, (baseInfo.BaseCriticalRate - 100.0) / 100.0,
            baseInfo.BaseCriticalHits, baseInfo.BaseZtCriticalHitsRate / 100.0, dummy, out _);
        Assert.Equal(directDpsZheJing, dpsZheJing, precision: 5);

        // 4. Thanh Long Tá Kiếm (+210 Khắc Chế Thủ Lĩnh)
        double dpsThanhLong = TraitUtility.EvaluateExpectedDps(
            baseInfo, dummy, emptySetup, 0.11, null, ["minor_thanhlong"], catalog);
        double directBaseThanhLong = CalculatorUtility.CalculateBaseDamage(
            baseInfo.BaseAttack, baseInfo.BaseRestraint + 210, baseInfo.BaseElementAttack,
            baseInfo.BaseBreakDefense, 468.0, 0.35, 0, baseInfo.BaseIgnoreAntiElement, dummy);
        double directDpsThanhLong = CalculatorUtility.CalculateCriticalDamage(
            CalculatorUtility.CalculateNonCriticalDamage(directBaseThanhLong, baseInfo.BaseRestrainedRate / 100.0),
            baseInfo.BaseHit, (baseInfo.BaseCriticalRate - 100.0) / 100.0,
            baseInfo.BaseCriticalHits, baseInfo.BaseZtCriticalHitsRate / 100.0, dummy, out _);
        Assert.Equal(directDpsThanhLong, dpsThanhLong, precision: 5);

        // 5. Kỳ Tưởng Thiên Khai (+800 + 1%, và +2% nếu Đệ tử Trạch Trạch Môn)
        var nonDiscipleSetup = new TraitSetup { PlayerClass = "suimeng", MajorTraitId = null, MinorTraitIds = [null, null, null, null, null, null], IsZhaiZhaiMenDisciple = false };
        var discipleSetup = new TraitSetup { PlayerClass = "suimeng", MajorTraitId = null, MinorTraitIds = [null, null, null, null, null, null], IsZhaiZhaiMenDisciple = true };
        double dpsQiNonDisciple = TraitUtility.EvaluateExpectedDps(baseInfo, dummy, nonDiscipleSetup, 0.11, null, ["minor_qixiang"], catalog);
        double dpsQiDisciple = TraitUtility.EvaluateExpectedDps(baseInfo, dummy, discipleSetup, 0.11, null, ["minor_qixiang"], catalog);
        Assert.True(dpsQiDisciple > dpsQiNonDisciple, "Đệ tử Trạch Trạch Môn phải nhận thêm +1% Khắc Chế Boss từ Kỳ Tưởng Thiên Khai");

        // 6. Nội Tại Lớn CHỈ tính tính năng thực chiến ngoài chỉ số bảng (không cộng/trừ chuyển hóa Ngũ Duy)
        var aggMajorSuiMeng = TraitUtility.AggregateTraits(emptySetup, dummy, "major_suimeng", [], catalog);
        Assert.Equal(0.0, aggMajorSuiMeng.PanelCritFlat, precision: 6);
        Assert.Equal(80.0, aggMajorSuiMeng.CombatIgnoreEleFlat, precision: 6);
        Assert.Equal(0.10, aggMajorSuiMeng.CombatEleDmgBonusPct, precision: 6);

        // Huyết Thuẫn không có tính năng tăng sát thương ngoài bảng -> GainPct = 0.0
        var (majors, minors) = TraitUtility.EvaluateAllTraitsRanking(baseInfo, dummy, emptySetup, 0.11, cfg.Traits);
        Assert.Equal(6, majors.Count);
        // Toái Mộng thấy 11 nội tại chung chưa khóa + 1 nội tại độc quyền bản phái (Cô Hồng Ảnh) = 12 (Rẽ Sóng tạm khóa)
        Assert.Equal(12, minors.Count);
        Assert.Contains(minors, m => m.Id == "minor_guhongying");
        Assert.DoesNotContain(minors, m => m.Id == "minor_resong");
        Assert.DoesNotContain(minors, m => m.Id == "minor_jiangu");
        Assert.DoesNotContain(minors, m => m.Id == "minor_miaoyin");
        Assert.DoesNotContain(minors, m => m.Id == "minor_cangqiao");
        Assert.DoesNotContain(minors, m => m.Id == "minor_jianguling");
        Assert.DoesNotContain(minors, m => m.Id == "minor_xuepo");

        // Kiểm tra lọc môn phái cho Huyết Hà: thấy Kiên Cốt Linh Căn, không thấy Cô Hồng Ảnh & Rẽ Sóng;
        // Liệt Diễm Thương là mặc định nên không xuất hiện trong dropdown 6 ô tùy chọn
        var xueHeSetup = new TraitSetup { PlayerClass = "xuehe", MajorTraitId = "major_xuehe", MinorTraitIds = [null, null, null, null, null, null] };
        var (_, xueHeMinors) = TraitUtility.EvaluateAllTraitsRanking(baseInfo, dummy, xueHeSetup, 0.11, cfg.Traits);
        Assert.Equal(12, xueHeMinors.Count);
        Assert.Contains(xueHeMinors, m => m.Id == "minor_jiangu");
        Assert.DoesNotContain(xueHeMinors, m => m.Id == "minor_guhongying");
        Assert.DoesNotContain(TraitUtility.GetAvailableMinorTraits(cfg.Traits, "xuehe"), t => t.Id == "minor_lieyanqiang");

        var xueHeMajor = majors.Single(m => m.Id == "major_xuehe");
        Assert.Equal(0.0, xueHeMajor.GainPct, precision: 6);

        var suiMengMajor = majors.Single(m => m.Id == "major_suimeng");
        var shenXiangMajor = majors.Single(m => m.Id == "major_shenxiang");
        var longYinMajor = majors.Single(m => m.Id == "major_longyin");
        var xuanJiMajor = majors.Single(m => m.Id == "major_xuanji");
        Assert.True(suiMengMajor.GainPct > 0);
        Assert.True(shenXiangMajor.GainPct > 0);
        Assert.True(longYinMajor.GainPct > 0);
        Assert.True(xuanJiMajor.GainPct > 0);

        // Phân tách rõ Nội Tại Nhỏ Thực chiến (IsPanelReference=false) vs Tham chiếu bảng (IsPanelReference=true)
        Assert.False(minors.Single(m => m.Id == "minor_zhejing").IsPanelReference);
        Assert.False(minors.Single(m => m.Id == "minor_jingubotu").IsPanelReference);
        Assert.False(minors.Single(m => m.Id == "minor_lieyanqiang").IsPanelReference);
        Assert.False(minors.Single(m => m.Id == "minor_yixianqian").IsPanelReference);
        Assert.True(minors.Single(m => m.Id == "minor_daoyi").IsPanelReference);
        Assert.True(minors.Single(m => m.Id == "minor_qixiang").IsPanelReference);
        Assert.True(minors.Single(m => m.Id == "minor_thanhlong").IsPanelReference);
        Assert.All(minors, m => Assert.True(double.IsFinite(m.GainPct) && m.GainPct > 0, $"{m.Id} phải có GainPct > 0"));

        // 7. Kiểm tra cơ chế So Sánh Đổi 1-1 chi tiết (Case 1 đang mang Kỳ Tưởng Thiên Khai -> Case 2 tháo Kỳ Tưởng lắp Chiết Kinh)
        var swapBaseSetup = new TraitSetup
        {
            PlayerClass = "suimeng",
            MajorTraitId = "major_suimeng",
            MinorTraitIds = ["minor_qixiang", null, null, null, null, null],
            IsZhaiZhaiMenDisciple = false
        };
        var swapDetail = TraitUtility.CompareTraitSetsDetailed(
            baseInfo, dummy, swapBaseSetup, 0.11, "major_suimeng", ["minor_zhejing", null, null, null, null, null], catalog);
        Assert.Equal(-800.0, swapDetail.RestraintDelta, precision: 4);
        Assert.Equal(-0.01, swapDetail.RestraintPctDelta, precision: 6);
        Assert.Equal(180.0, swapDetail.IgnoreEleDelta, precision: 4);
    }
}
