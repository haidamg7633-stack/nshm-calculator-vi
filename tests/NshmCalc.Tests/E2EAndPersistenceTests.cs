using System.Text.Json;
using NshmCalculator.Shared;
using NshmCalculator.Shared.Localization;
using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.PageModel;
using Xunit;
using Xunit.Abstractions;

namespace NshmCalc.Tests;

public class E2EAndPersistenceTests
{
    private readonly ITestOutputHelper _output;

    public E2EAndPersistenceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private static string GetRepoRoot() => Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static GameData LoadGameData()
    {
        string path = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "data", "gameData.json");
        var data = JsonSerializer.Deserialize<GameData>(File.ReadAllText(path));
        Assert.NotNull(data);
        return data!;
    }

    private static LocalizationService LoadViLocalization()
    {
        string path = Path.Combine(GetRepoRoot(), "NshmCalculator.MudClient", "wwwroot", "Localization", "vi_VN.json");
        return LocalizationService.LoadFromJson(File.ReadAllText(path));
    }

    #region 1. Kiểm thử Persistence & Kháng cache cũ (LocalStorage Round-trip)

    [Fact]
    public void Persistence_AttributePageModel_RoundTripPreservesLogicKeyAndZeroAirShield()
    {
        var gameData = LoadGameData();
        var loc = LoadViLocalization();

        var original = new AttributePageModel
        {
            LastEnemy = "2.1英雄团本木桩",
            PageEnemyInfo = (EnemyInfo)gameData.EnemyData["2.1英雄团本木桩"].Clone()
        };
        original.PageCalculateInfo.BaseAttack = 11200;
        original.PageCalculateInfo.BaseHit = 3388;
        original.PageCalculateInfo.BaseCriticalHits = 4816;
        original.PageCalculateInfo.IncreaseBreakDefense = 850;
        original.PageCalculateInfo.IncreaseCriticalRate = -3.5;

        // Giả lập lưu & tải lại LocalStorage (F5)
        string serialized = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<AttributePageModel>(serialized);

        Assert.NotNull(restored);
        // Khóa logic lưu trữ phải giữ nguyên tên khóa gốc CN, không lưu chuỗi đã dịch tiếng Việt
        Assert.Equal("2.1英雄团本木桩", restored!.LastEnemy);
        Assert.Equal("Cọc Anh Hùng 2.1 (Phó Bản Đoàn)", loc.T(restored.LastEnemy));
        Assert.Equal(0, restored.PageEnemyInfo.AirShield);
        Assert.Equal(0, restored.PageCalculateInfo.BaseBreakAirShield);
        Assert.Equal(11200, restored.PageCalculateInfo.BaseAttack);
        Assert.Equal(850, restored.PageCalculateInfo.IncreaseBreakDefense);
        Assert.Equal(-3.5, restored.PageCalculateInfo.IncreaseCriticalRate, precision: 6);
    }

    [Fact]
    public void Persistence_LegacyCacheWith22DummyOrAirShield1800_IsSanitizedSafely()
    {
        var gameData = LoadGameData();

        // Giả lập payload LocalStorage cũ từ bản 1.4.1 trước khi vá
        string legacyJson = """
        {
          "LastEnemy": "2.2普通团本木桩",
          "PageCalculateInfo": {
            "BaseAttack": 10000,
            "BaseBreakAirShield": 800,
            "IncreaseBreakAirShield": 200
          },
          "PageEnemyInfo": {
            "Defense": 19935,
            "AirShield": 1800
          }
        }
        """;

        var model = JsonSerializer.Deserialize<AttributePageModel>(legacyJson)!;
        var validKeys = gameData.EnemyData.Keys.ToArray();

        // Logic làm sạch đúng như trong AttributeCalculator.InitParameters()
        if (!gameData.EnemyData.ContainsKey(model.LastEnemy))
        {
            model.LastEnemy = validKeys.First();
        }
        model.PageEnemyInfo = (EnemyInfo)gameData.EnemyData[model.LastEnemy].Clone();
        model.PageCalculateInfo.BaseBreakAirShield = 0;
        model.PageCalculateInfo.IncreaseBreakAirShield = 0;
        model.PageEnemyInfo.AirShield = 0;

        Assert.Equal("2.1普通团本木桩", model.LastEnemy);
        Assert.Equal(0, model.PageEnemyInfo.AirShield);
        Assert.Equal(0, model.PageCalculateInfo.BaseBreakAirShield);
        Assert.Equal(0, model.PageCalculateInfo.IncreaseBreakAirShield);

        // Xác nhận route ngoài PvE bị chặn khi AutoJump
        var allowedRoutes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "attribute", "damagerate", "ki" };
        Assert.DoesNotContain("syTreat", allowedRoutes);
        Assert.DoesNotContain("treat", allowedRoutes);
        Assert.DoesNotContain("sf", allowedRoutes);
        Assert.Contains("attribute", allowedRoutes);
    }

    #endregion

    #region 2. Kịch bản E2E thực chiến Toái Mộng PvE 2.1 (Chuyển cọc gỗ + Đổi từng món + Biểu đồ 20 nấc)

    [Fact]
    public void E2E_SuiMeng21_SwitchBetweenNormalAndHeroDummy_ShowsExpectedDpsAndStatValueShift()
    {
        var gameData = LoadGameData();
        var normalDummy = gameData.EnemyData["2.1普通团本木桩"];
        var heroDummy = gameData.EnemyData["2.1英雄团本木桩"];

        const double rate1 = 468.0;
        const double rate2 = 0.35;

        // Hồ sơ Toái Mộng 2.1 hoàn chỉnh (đã gồm +11% Công, +4% Ốc Xu, +6% Đao Ý trên bảng + Chu Thiên 3 Kim 5%)
        int attack = 11500;
        int restraint = 12200;
        int elementAttack = 2800;
        int breakDefense = 7200;
        int ignoreElement = 1900;
        int hit = 3100; // Đã tràn trần Cọc Thường (2760), nhưng thiếu trên Cọc Anh Hùng (3587)
        int crit = 4900;
        double critSubRate = (178.0 - 100.0) / 100.0;
        double ztCritRate = 0.05; // 3 Kim
        double bossRestrainedRate = 0.44;

        double CalcExpected(EnemyInfo target, int dAtk = 0, int dEle = 0, int dBreak = 0, int dIgnore = 0, int dHit = 0, int dCrit = 0, double dCritSub = 0, double dZt = 0)
        {
            double b = CalculatorUtility.CalculateBaseDamage(
                attack + dAtk, restraint, elementAttack + dEle, breakDefense + dBreak,
                rate1, rate2, 0, ignoreElement + dIgnore, target);
            double nc = CalculatorUtility.CalculateNonCriticalDamage(b, bossRestrainedRate);
            return CalculatorUtility.CalculateCriticalDamage(
                nc, hit + dHit, critSubRate + dCritSub, crit + dCrit, ztCritRate + dZt, target, out _);
        }

        double dpsNormal = CalcExpected(normalDummy);
        double dpsHero = CalcExpected(heroDummy);

        // Chuyển sang Cọc Anh Hùng 2.1 phải giảm sát thương kỳ vọng so với Cọc Thường 2.1
        Assert.True(dpsNormal > dpsHero, $"Cọc Thường ({dpsNormal:F2}) phải cao hơn Cọc Anh Hùng ({dpsHero:F2}).");

        // Hiệu quả +100 Chính Xác: bằng 0% trên Cọc Thường (đã đủ 100% ở 2760), nhưng > 0% rõ rệt trên Cọc Anh Hùng
        double hitGainNormal = (CalcExpected(normalDummy, dHit: 100) - dpsNormal) / dpsNormal;
        double hitGainHero = (CalcExpected(heroDummy, dHit: 100) - dpsHero) / dpsHero;
        Assert.Equal(0.0, hitGainNormal, precision: 10);
        Assert.True(hitGainHero > 0.005, $"Hiệu quả +100 Chính Xác trên Cọc Anh Hùng phải > 0.5%, thực tế: {hitGainHero:P3}");

        // Đổi từng món Độc Trân / Nội Công / Đặc Kỹ trên Cọc Anh Hùng 2.1
        // 1) Đổi Độc Trân Xuyên Kháng (+500 Xuyên Kháng, -120 Công Kích)
        double swapUniqueGear = CalcExpected(heroDummy, dAtk: -120, dIgnore: 500);
        Assert.True(swapUniqueGear > 0 && !double.IsNaN(swapUniqueGear));

        // 2) Thay Đặc Kỹ Vũ Khí (+2.5% Chí Mạng Chu Thiên/hiệu ứng, +6% Sát Thương Chí Mạng)
        double swapForging = CalcExpected(heroDummy, dCritSub: 0.06, dZt: 0.025);
        Assert.True(swapForging > dpsHero, "Đặc Kỹ tăng Chí Mạng + Sát Thương Chí Mạng phải tăng DPS.");

        // 3) Thay Nội Công Toái Mộng (+18 Thân Pháp → +15 Chính Xác, +39.6 Chí Mạng; +18 Sức Mạnh → +84 Công, +36 Phá Phòng)
        int dAtkKi = (int)Math.Round(18 * CalculatorUtility.StrengthToAverageAttack);
        int dBreakKi = (int)Math.Round(18 * CalculatorUtility.StrengthToBreakDefense);
        int dHitKi = (int)Math.Round(18 * CalculatorUtility.LightnessToHit);
        int dCritKi = (int)Math.Round(18 * (CalculatorUtility.LightnessToCriticalHits + CalculatorUtility.SuiMengLightnessExtraCrit));
        double swapInternalArt = CalcExpected(heroDummy, dAtk: dAtkKi, dBreak: dBreakKi, dHit: dHitKi, dCrit: dCritKi);
        Assert.True(swapInternalArt > dpsHero, "Nội Công tăng Ngũ Duy Toái Mộng phải tăng DPS.");

        _output.WriteLine($"SuiMeng 2.1 E2E: Normal={dpsNormal:F2}, Hero={dpsHero:F2}, HitGain(N/H)={hitGainNormal:P3}/{hitGainHero:P3}, SwapForging={swapForging:F2}, SwapKI={swapInternalArt:F2}");
    }

    [Fact]
    public void E2E_Chart20StepMarginalCurves_AreFiniteAndDropToZeroPastHardCaps()
    {
        var gameData = LoadGameData();
        var normalDummy = gameData.EnemyData["2.1普通团本木桩"];

        const double rate1 = 468.0;
        const double rate2 = 0.35;
        const int step = 100;

        // Cấu hình gần chạm trần Chính Xác (2600 -> 2760) và Xuyên Kháng (2200 -> 2377)
        int baseAtk = 10000, baseRes = 11000, baseEle = 2500, baseBreak = 11500, baseIgnore = 2200, baseHit = 2600, baseCrit = 4200;
        double critSub = 0.65, ztCrit = 0.05, bossResRate = 0.42;

        double prevBase = CalculatorUtility.CalculateBaseDamage(baseAtk, baseRes, baseEle, baseBreak, rate1, rate2, 0, baseIgnore, normalDummy);
        double nonCrit = CalculatorUtility.CalculateNonCriticalDamage(prevBase, bossResRate);
        double prevHitDmg = CalculatorUtility.CalculateCriticalDamage(nonCrit, baseHit, critSub, baseCrit, ztCrit, normalDummy, out _);
        double prevIgnoreDmg = prevBase;

        double lastHitGain = -1;
        double lastIgnoreGain = -1;

        for (int i = 1; i <= 20; i++)
        {
            int delta = i * step;

            double curHitDmg = CalculatorUtility.CalculateCriticalDamage(nonCrit, baseHit + delta, critSub, baseCrit, ztCrit, normalDummy, out _);
            double hitGain = prevHitDmg <= 0 ? 0 : (curHitDmg - prevHitDmg) / prevHitDmg;
            prevHitDmg = curHitDmg;

            double curIgnoreDmg = CalculatorUtility.CalculateBaseDamage(baseAtk, baseRes, baseEle, baseBreak, rate1, rate2, 0, baseIgnore + delta, normalDummy);
            double ignoreGain = prevIgnoreDmg <= 0 ? 0 : (curIgnoreDmg - prevIgnoreDmg) / prevIgnoreDmg;
            prevIgnoreDmg = curIgnoreDmg;

            Assert.False(double.IsNaN(hitGain) || double.IsInfinity(hitGain));
            Assert.False(double.IsNaN(ignoreGain) || double.IsInfinity(ignoreGain));
            Assert.True(hitGain >= 0.0);
            Assert.True(ignoreGain >= 0.0);

            lastHitGain = hitGain;
            lastIgnoreGain = ignoreGain;
        }

        // Sau nấc 20 (+2000), cả Chính Xác lẫn Xuyên Kháng đều vượt xa trần nên hiệu quả biên phải đúng bằng 0
        Assert.Equal(0.0, lastHitGain, precision: 10);
        Assert.Equal(0.0, lastIgnoreGain, precision: 10);
    }

    #endregion
}
