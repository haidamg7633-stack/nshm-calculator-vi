using System.Text.Json;
using NshmCalculator.Shared;
using NshmCalculator.Shared.Models.BaseModel;
using Xunit;
using Xunit.Abstractions;

namespace NshmCalc.Tests;

public class Pve21FormulaVerificationTests
{
    private readonly ITestOutputHelper _output;

    private static EnemyInfo CreateNormalDummy21() => new()
    {
        Defense = 12017,
        Block = 2540,
        AntiRestraint = 13900,
        AntiCriticalHits = 2315,
        AntiElementAttack = 2377,
        AirShield = 0,
        FullHitCoe = 6045,
        CriticalHitLeftCoe = 1275,
        CriticalHitRightCoe = 1540,
        AntiElementCoe = 2266,
        DefenseCoe = 10743
    };

    private static EnemyInfo CreateHeroDummy21() => new()
    {
        Defense = 15635,
        Block = 3303,
        AntiRestraint = 16900,
        AntiCriticalHits = 3030,
        AntiElementAttack = 3039,
        AirShield = 0,
        FullHitCoe = 7828,
        CriticalHitLeftCoe = 1230,
        CriticalHitRightCoe = 1988,
        AntiElementCoe = 2605,
        DefenseCoe = 13902
    };

    public Pve21FormulaVerificationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    #region 1. Đối chiếu 2 ca test cọc gỗ thực tế 2.1.2

    [Fact]
    public void Case1_NormalDummy21_HitAndCritRates_MatchRealGameData()
    {
        var dummy = CreateNormalDummy21();

        double hitRate = CalculatorUtility.CalculateHitRate(2746, dummy.Block, dummy.FullHitCoe);
        double critRateOnHit = CalculatorUtility.CalculateCriticalRate(5035, 0.0, dummy);
        double critRateOverall = CalculatorUtility.CalculateOverallCriticalRate(2746, 5035, 0.0, dummy);

        // Kiểm tra thêm hàm CalculateCriticalDamage trả về out calCriticalRate nhất quán
        _ = CalculatorUtility.CalculateCriticalDamage(1000.0, 2746, 0.65, 5035, 0.0, dummy, out double outCritRate);

        _output.WriteLine($"Case 1 (2.1 Normal Dummy): HitRate={hitRate:P4}, CritOnHit={critRateOnHit:P4}, CritOverall={critRateOverall:P4}");

        Assert.InRange(Math.Abs(hitRate - 0.9971), 0.0, 0.0001);
        Assert.InRange(Math.Abs(critRateOnHit - 0.7313), 0.0, 0.0001);
        Assert.InRange(Math.Abs(critRateOverall - 0.7292), 0.0, 0.0001);
        Assert.Equal(critRateOnHit, outCritRate, precision: 10);
    }

    [Fact]
    public void Case2_HeroDummy21_HitAndCritRates_MatchRealGameData()
    {
        var dummy = CreateHeroDummy21();

        double hitRate = CalculatorUtility.CalculateHitRate(3388, dummy.Block, dummy.FullHitCoe);
        double critRateOnHit = CalculatorUtility.CalculateCriticalRate(4816, 0.0, dummy);
        double critRateOverall = CalculatorUtility.CalculateOverallCriticalRate(3388, 4816, 0.0, dummy);

        _ = CalculatorUtility.CalculateCriticalDamage(1000.0, 3388, 0.65, 4816, 0.0, dummy, out double outCritRate);

        _output.WriteLine($"Case 2 (2.1 Hero Dummy): HitRate={hitRate:P4}, CritOnHit={critRateOnHit:P4}, CritOverall={critRateOverall:P4}");

        Assert.InRange(Math.Abs(hitRate - 0.9654), 0.0, 0.0001);
        Assert.InRange(Math.Abs(critRateOnHit - 0.5410), 0.0, 0.0001);
        Assert.InRange(Math.Abs(critRateOverall - 0.5222), 0.0, 0.0001);
        Assert.Equal(critRateOnHit, outCritRate, precision: 10);
    }

    #endregion

    #region 2. Kiểm tra cọc gỗ PvE 2.1 sạch Khiên Khí & sạch dữ liệu 2.2

    [Fact]
    public void GameDataJson_ContainsOnlyPure21PveDummies_WithZeroAirShield()
    {
        string jsonPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "NshmCalculator.MudClient", "wwwroot", "data", "gameData.json"));

        Assert.True(File.Exists(jsonPath), $"Không tìm thấy tệp dữ liệu tại: {jsonPath}");

        string json = File.ReadAllText(jsonPath);
        var gameData = JsonSerializer.Deserialize<GameData>(json);
        Assert.NotNull(gameData);
        Assert.Equal(2, gameData!.EnemyData.Count);
        Assert.True(gameData.EnemyData.ContainsKey("2.1普通团本木桩"));
        Assert.True(gameData.EnemyData.ContainsKey("2.1英雄团本木桩"));
        Assert.DoesNotContain(gameData.EnemyData.Keys, k => k.Contains("2.2"));

        foreach (var (name, dummy) in gameData.EnemyData)
        {
            Assert.Equal(0, dummy.AirShield);
            Assert.Equal(0.0, dummy.DefenseLimitRate);
            Assert.Equal(0.0, CalculatorUtility.CalculateRemainAirShield(0, dummy.AirShield));

            double dmgWithZeroBreak = CalculatorUtility.CalculateBaseDamage(
                attack: 10000, restraintNum: 11000, elementAttack: 2500, breakDefense: 5000,
                rate1: 468, rate2: 0.35, breakAirShield: 0, ignoreAntiElement: 1300, enemyInfo: dummy);

            double dmgWith1800Break = CalculatorUtility.CalculateBaseDamage(
                attack: 10000, restraintNum: 11000, elementAttack: 2500, breakDefense: 5000,
                rate1: 468, rate2: 0.35, breakAirShield: 1800, ignoreAntiElement: 1300, enemyInfo: dummy);

            // Kiểm tra không bị lỗi + DefenseCoe (sát thương phải dương rõ rệt) và không bị trừ 1800 công kích
            Assert.True(dmgWithZeroBreak > 1000.0, $"{name} baseDamage quá thấp: {dmgWithZeroBreak}");
            Assert.Equal(dmgWithZeroBreak, dmgWith1800Break, precision: 10);

            // Kiểm tra đối chiếu trực tiếp công thức sát thương không bị trừ 1800
            double expectedDefPen = 1.0 - (dummy.Defense - 5000.0) / (dummy.Defense - 5000.0 + dummy.DefenseCoe);
            double expectedElePen = 1.0 - (dummy.AntiElementAttack - 1300.0) / (dummy.AntiElementAttack - 1300.0 + dummy.AntiElementCoe);
            double expectedBaseDamage = (468.0 + 0.35 * (10000.0 + 11000.0 - dummy.AntiRestraint)) * expectedDefPen
                                      + 0.35 * 2500.0 * expectedElePen;

            Assert.Equal(expectedBaseDamage, dmgWithZeroBreak, precision: 6);
            _output.WriteLine($"{name}: AirShield={dummy.AirShield}, BaseDamage={dmgWithZeroBreak:F4}");
        }
    }

    #endregion

    #region 3. Kiểm tra chạm trần cứng (Hard Caps)

    [Fact]
    public void HardCaps_HitBreakDefenseIgnoreElement_ReachExactOne()
    {
        var normal = CreateNormalDummy21();
        var hero = CreateHeroDummy21();

        // Hit hard caps
        Assert.Equal(1.0, CalculatorUtility.CalculateHitRate(2760, normal.Block, normal.FullHitCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateHitRate(5000, normal.Block, normal.FullHitCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateHitRate(3587, hero.Block, hero.FullHitCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateHitRate(6000, hero.Block, hero.FullHitCoe));

        // BreakDefense hard caps (PvE 2.1 defenseLimitRate = 0.0)
        Assert.Equal(1.0, CalculatorUtility.CalculateDefensePenetration(12017, normal.Defense, normal.DefenseCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateDefensePenetration(20000, normal.Defense, normal.DefenseCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateDefensePenetration(15635, hero.Defense, hero.DefenseCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateDefensePenetration(25000, hero.Defense, hero.DefenseCoe));

        // IgnoreEleRes hard caps
        Assert.Equal(1.0, CalculatorUtility.CalculateElementalPenetration(2377, normal.AntiElementAttack, normal.AntiElementCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateElementalPenetration(5000, normal.AntiElementAttack, normal.AntiElementCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateElementalPenetration(3039, hero.AntiElementAttack, hero.AntiElementCoe));
        Assert.Equal(1.0, CalculatorUtility.CalculateElementalPenetration(6000, hero.AntiElementAttack, hero.AntiElementCoe));
    }

    #endregion

    #region 4. Kiểm tra chống sập biên (Edge Cases) & Quy đổi thuộc tính chính

    [Fact]
    public void EdgeCase_IgnoreElementEqualsTargetPlusConst_ReturnsExactOne_NotNaN()
    {
        var normal = CreateNormalDummy21();
        var hero = CreateHeroDummy21();

        int normalExactZeroDenom = normal.AntiElementAttack + normal.AntiElementCoe;
        int heroExactZeroDenom = hero.AntiElementAttack + hero.AntiElementCoe;

        double normalElePen = CalculatorUtility.CalculateElementalPenetration(normalExactZeroDenom, normal.AntiElementAttack, normal.AntiElementCoe);
        double heroElePen = CalculatorUtility.CalculateElementalPenetration(heroExactZeroDenom, hero.AntiElementAttack, hero.AntiElementCoe);
        double overNormalElePen = CalculatorUtility.CalculateElementalPenetration(normalExactZeroDenom + 5000, normal.AntiElementAttack, normal.AntiElementCoe);

        Assert.Equal(1.0, normalElePen);
        Assert.Equal(1.0, heroElePen);
        Assert.Equal(1.0, overNormalElePen);

        double dmg = CalculatorUtility.CalculateBaseDamage(
            10000, 11000, 2500, 5000, 468, 0.35, 0, normalExactZeroDenom, normal);
        Assert.False(double.IsNaN(dmg));
        Assert.False(double.IsInfinity(dmg));
        Assert.True(dmg > 0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5000)]
    [InlineData(999999)]
    public void EdgeCases_ZeroNegativeAndExtremeStats_NeverProduceNaNOrOutOfBounds(int statValue)
    {
        var dummy = CreateNormalDummy21();

        double hitRate = CalculatorUtility.CalculateHitRate(statValue, dummy.Block, dummy.FullHitCoe);
        double critOnHit = CalculatorUtility.CalculateCriticalRate(statValue, statValue == -5000 ? -1.0 : (statValue == 999999 ? 5.0 : 0.0), dummy);
        double critOverall = CalculatorUtility.CalculateOverallCriticalRate(statValue, statValue, 0.0, dummy);
        double defPen = CalculatorUtility.CalculateDefensePenetration(statValue, dummy.Defense, dummy.DefenseCoe);
        double elePen = CalculatorUtility.CalculateElementalPenetration(statValue, dummy.AntiElementAttack, dummy.AntiElementCoe);
        double remainShield = CalculatorUtility.CalculateRemainAirShield(statValue, dummy.AirShield);
        double baseDmg = CalculatorUtility.CalculateBaseDamage(statValue, statValue, statValue, statValue, 468, 0.35, statValue, statValue, dummy);
        double nonCritDmg = CalculatorUtility.CalculateNonCriticalDamage(baseDmg, statValue / 100.0);
        double critDmg = CalculatorUtility.CalculateCriticalDamage(nonCritDmg, statValue, (statValue - 100.0) / 100.0, statValue, 0.0, dummy, out double outCrit);

        double[] rates = [hitRate, critOnHit, critOverall, outCrit, defPen, elePen];
        foreach (double r in rates)
        {
            Assert.False(double.IsNaN(r));
            Assert.False(double.IsInfinity(r));
            Assert.InRange(r, 0.0, 1.0);
        }

        double[] values = [remainShield, baseDmg, nonCritDmg, critDmg];
        foreach (double v in values)
        {
            Assert.False(double.IsNaN(v));
            Assert.False(double.IsInfinity(v));
            Assert.True(v >= 0.0);
        }
    }

    [Fact]
    public void EdgeCase_HitDenominatorZeroOrNegative_ReturnsZero()
    {
        // delta + hitCoe == 0 => hit = 0, block = 6045, hitCoe = 6045
        double rateZeroDenom = CalculatorUtility.CalculateHitRate(0, 6045, 6045);
        // delta + hitCoe < 0 => hit = 0, block = 7000, hitCoe = 6045
        double rateNegDenom = CalculatorUtility.CalculateHitRate(0, 7000, 6045);

        Assert.Equal(0.0, rateZeroDenom);
        Assert.Equal(0.0, rateNegDenom);
    }

    [Fact]
    public void PrimaryAttributeConversionConstants_MatchSeason21Spec()
    {
        Assert.Equal(14.0 / 3.0, CalculatorUtility.StrengthToAverageAttack, precision: 12);
        Assert.Equal(2.0, CalculatorUtility.StrengthToBreakDefense, precision: 12);
        Assert.Equal(5.0 / 6.0, CalculatorUtility.LightnessToHit, precision: 12);
        Assert.Equal(5.0 / 6.0, CalculatorUtility.LightnessToBlock, precision: 12);
        Assert.Equal(1.6, CalculatorUtility.LightnessToCriticalHits, precision: 12);
        Assert.Equal(0.6, CalculatorUtility.SuiMengLightnessExtraCrit, precision: 12);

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
        var dummy = CreateNormalDummy21();
        var delivery = new DeliveryData();

        var normalRate = CalculatorUtility.CalculatePerGains(player, dummy, delivery, includeSuiMengExtraCrit: false);
        var suiMengRate = CalculatorUtility.CalculatePerGains(player, dummy, delivery, includeSuiMengExtraCrit: true);

        Assert.Equal(
            normalRate.AttackAndRestraint * (14.0 / 3.0) + normalRate.BreakDefense * 2.0,
            normalRate.Strength,
            precision: 12);
        Assert.Equal(
            normalRate.Hit * (5.0 / 6.0) + normalRate.CriticalHits * 1.6,
            normalRate.Lightness,
            precision: 12);
        Assert.Equal(
            normalRate.Hit * (5.0 / 6.0) + normalRate.CriticalHits * 2.2,
            suiMengRate.Lightness,
            precision: 12);
    }

    #endregion
}
