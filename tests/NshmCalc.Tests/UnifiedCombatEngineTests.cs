using System.Text.Json;
using NshmCalculator.Shared;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;
using Xunit;

namespace NshmCalc.Tests;

public class UnifiedCombatEngineTests
{
    private static string GetRepoRoot() => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static InternalArtConfig LoadIaConfig() =>
        JsonSerializer.Deserialize<InternalArtConfig>(
            File.ReadAllText(Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "internalArts_212.json")))!;

    private static TraitConfig LoadTraitConfig() =>
        JsonSerializer.Deserialize<TraitConfig>(
            File.ReadAllText(Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "traits_212.json")))!;

    private static EnemyInfo LoadHeroDummy()
    {
        var data = JsonSerializer.Deserialize<GameData>(
            File.ReadAllText(Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "gameData.json")))!;
        return data.EnemyData["2.1英雄团本木桩"];
    }

    private static AttributeCalculateInfo CreateSuiMengBase() => new()
    {
        BaseAttack = 11500,
        BaseRestraint = 12200,
        BaseElementAttack = 2800,
        BaseBreakDefense = 7200,
        BaseIgnoreAntiElement = 2900,
        BaseHit = 3388,
        BaseCriticalHits = 4816,
        BaseCriticalRate = 175,
        BaseRestrainedRate = 42,
        BaseZtCriticalHitsRate = 5,
        BaseBreakAirShield = 0
    };

    [Fact]
    public void Defaults_StartWithAllEmptyTraitSlots_ToAvoidUnintendedUnscaling()
    {
        var setup = new TraitSetup();
        Assert.Null(setup.MajorTraitId);
        Assert.Equal(6, setup.MinorTraitIds.Count);
        Assert.All(setup.MinorTraitIds, id => Assert.Null(id));
    }

    [Fact]
    public void HanJinQue_IsPanelEffect_UnscalesCleanlyWhenRemoved_ZeroDoubleCounting()
    {
        var iaCfg = LoadIaConfig();
        var trCfg = LoadTraitConfig();
        var iaCat = iaCfg.InternalArts.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var trCat = trCfg.Traits.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase();
        var dummy = LoadHeroDummy();

        var iaSetup = new InternalArtSetup
        {
            MetalZhouTianTier = 3,
            EquippedSlots =
            [
                new InternalArtSlotSelection { ArtId = "hanjinque", Tier = InternalArtTier.LingYun },
                new(), new(), new(), new(), new()
            ]
        };
        var trSetup = new TraitSetup();

        // Giữ nguyên bộ đang mang -> không cộng trùng (EffectiveRestraint == BaseRestraint, EffectiveRestraintPct == 42%)
        var current = UnifiedCombatEngine.EvaluateCurrent(baseInfo, dummy, iaSetup, trSetup, iaCat, trCat);
        Assert.Equal(baseInfo.BaseRestraint, current.EffectiveRestraint, precision: 4);
        Assert.Equal(0.42, current.EffectiveRestraintPct, precision: 6);

        // Tháo Hám Kim Khuyết (Linh Vận) -> trừ đúng 750 Khắc Chế và -2.5% Khắc Chế
        var swapRemove = UnifiedCombatEngine.CompareInternalArtSwap(
            baseInfo, dummy, iaSetup, trSetup,
            InternalArtSetup.CreateEmptySlots(), InternalArtTier.None, iaCat, trCat);
        Assert.Equal(-750.0, swapRemove.RestraintDelta, precision: 4);
        Assert.Equal(-0.025, swapRemove.RestraintPctDelta, precision: 6);
        Assert.True(swapRemove.DeltaPct < 0);
    }

    [Fact]
    public void UnifiedEngine_CrossLinksPoFuAndJianXin_AndAppliesCombatElementalCap()
    {
        var iaCfg = LoadIaConfig();
        var trCfg = LoadTraitConfig();
        var iaCat = iaCfg.InternalArts.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var trCat = trCfg.Traits.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase(); // BaseIgnoreAntiElement = 2900 (Hero dummy cap = 3039)
        var dummy = LoadHeroDummy();

        var iaSetup = new InternalArtSetup
        {
            BasePanelAttackPct = 0.11,
            MetalZhouTianTier = 3,
            EquippedSlots =
            [
                new InternalArtSlotSelection { ArtId = "pofu", Tier = InternalArtTier.Normal }, // +8% Công bảng
                new(), new(), new(), new(), new()
            ]
        };
        var trSetup = new TraitSetup
        {
            PlayerClass = "suimeng",
            MajorTraitId = "major_suimeng", // +80 Xuyên Kháng thực chiến
            MinorTraitIds = ["minor_jianxin", "minor_zhejing", null, null, null, null], // Kiếm Tâm (+3% Công bảng) + Chiết Kinh (+180 Xuyên Kháng)
            TraitLevel = 31
        };

        var snap = UnifiedCombatEngine.EvaluateCurrent(baseInfo, dummy, iaSetup, trSetup, iaCat, trCat);

        // 1. Hoàn nguyên chuẩn cả Phá Phủ (+8%) + Kiếm Tâm (+3%) => EffectiveAttack == BaseAttack (0 cộng trùng)
        Assert.Equal(baseInfo.BaseAttack, snap.EffectiveAttack, precision: 4);

        // 2. Xuyên Kháng thực chiến = 2900 + 80 (Thực Tàn Nguyệt) + 180 (Chiết Kinh) = 3160 >= 3039 => Đạt trần 100% Xuyên Kháng!
        Assert.Equal(3160.0, snap.EffectiveIgnoreEle, precision: 4);
        Assert.Equal(1.0, snap.ElementalPenetration, precision: 6);

        // 3. Kiểm tra Nhất Tuyến Khiên Lv31 mức cao nhất (+6% Công + 30 Công)
        var yxqSwap = UnifiedCombatEngine.CompareTraitSwap(
            baseInfo, dummy, iaSetup, trSetup,
            trSetup.MajorTraitId, ["minor_jianxin", "minor_zhejing", "minor_yixianqian", null, null, null],
            iaCat, trCat);
        Assert.True(yxqSwap.AttackDelta > 500, $"Nhất Tuyến Khiên (+6% + 30) phải tăng >500 Công Kích, thực tế: {yxqSwap.AttackDelta}");
        Assert.True(yxqSwap.DeltaPct > 0.01);
    }

    [Fact]
    public void GuanTianQiong_At3Metal_ComparesCorrectlyAgainstMetalZhouTianCritDmgBaseline()
    {
        var iaCfg = LoadIaConfig();
        var trCfg = LoadTraitConfig();
        var iaCat = iaCfg.InternalArts.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var trCat = trCfg.Traits.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var baseInfo = CreateSuiMengBase();
        var dummy = LoadHeroDummy();

        var iaSetup = new InternalArtSetup { MetalZhouTianTier = 3 };
        var trSetup = new TraitSetup();

        // Không mang Quán Thiên Khung ở 3 Kim -> EffectiveCritDmgPct = (175-100)% + 10% (3 Kim) = 85%
        var snapNoGtq = UnifiedCombatEngine.EvaluateCurrent(baseInfo, dummy, iaSetup, trSetup, iaCat, trCat);
        Assert.Equal(0.85, snapNoGtq.EffectiveCritDmgPct, precision: 6);

        // Lắp Quán Thiên Khung ở 3 Kim -> tắt 10% 3 Kim, cộng 6% Quán Thiên Khung -> 81% (chênh lệch đúng -4% ST CM)
        var swapGtq = UnifiedCombatEngine.CompareInternalArtSwap(
            baseInfo, dummy, iaSetup, trSetup,
            [new InternalArtSlotSelection { ArtId = "guantianqiong", Tier = InternalArtTier.Normal }],
            InternalArtTier.None, iaCat, trCat);
        Assert.Equal(-0.04, swapGtq.CritDmgPctDelta, precision: 6);
        Assert.Equal(320.0, swapGtq.CritDelta, precision: 4);
    }
}
