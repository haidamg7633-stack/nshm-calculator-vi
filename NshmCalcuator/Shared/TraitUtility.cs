using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

namespace NshmCalculator.Shared;

/// <summary>
/// Lõi tính toán thuần cho hệ thống Nội Tại Lớn (6 phái DPS) và Nội Tại Nhỏ PvE mùa 2.1.2.
/// Đảm bảo:
/// 1. Hoàn nguyên chính xác chỉ số Panel (% và điểm phẳng + chuyển hóa Ngũ Duy) tránh nhân trùng.
/// 2. Không cộng trùng nhóm chuyển hóa Ngũ Duy giữa Nội Tại Lớn và Nội Tại Nhỏ cùng phái.
/// 3. Dùng trực tiếp lõi CalculatorUtility mùa 2.1 (DefenseLimitRate = 0.0, AirShield = 0).
/// </summary>
public static class TraitUtility
{
    private const double DefaultRate1 = 468.0;
    private const double DefaultRate2 = 0.35;

    public static double CalculateJinGuUptime(bool hasWuGouUpgrade)
    {
        double p = hasWuGouUpgrade ? 0.30 : 0.20;
        double miss3 = Math.Pow(1.0 - p, 3);
        return (1.0 - miss3) + (1.1 / 8.0) * p * miss3;
    }

    public static double CalculateReSongExpectedRestraint(bool hasWuGouUpgrade)
    {
        double baseVal = hasWuGouUpgrade ? 180.0 : 150.0;
        // Trung bình có trọng số theo tiến trình HP Boss: 100%->80% (20%), 80%->55% tuyến tính 300->600 (25%), 55%->0% (55%)
        return 0.20 * baseVal + 0.25 * 450.0 + 0.55 * 600.0;
    }

    public static AggregatedTraitEffects AggregateTraits(
        TraitSetup setup,
        EnemyInfo enemy,
        string? majorTraitId,
        IEnumerable<string?> minorTraitIds,
        IReadOnlyDictionary<string, TraitDefinition> catalog,
        bool includeOwnClassAutoPassive = true)
    {
        var agg = new AggregatedTraitEffects();
        int level = Math.Clamp(setup.TraitLevel, 1, 60);
        double agility = Math.Max(setup.Agility, 0);
        double vitality = Math.Max(setup.Vitality, 0);
        double endurance = Math.Max(setup.Endurance, 0);
        string playerClass = setup.PlayerClass ?? "suimeng";
        bool isShenXiang = string.Equals(playerClass, "shenxiang", StringComparison.OrdinalIgnoreCase);
        bool isLongYin = string.Equals(playerClass, "longyin", StringComparison.OrdinalIgnoreCase);
        bool isXueHe = string.Equals(playerClass, "xuehe", StringComparison.OrdinalIgnoreCase);

        var activeIds = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(majorTraitId) && seen.Add(majorTraitId))
        {
            activeIds.Add(majorTraitId);
        }

        foreach (var minorId in minorTraitIds)
        {
            if (!string.IsNullOrWhiteSpace(minorId) && seen.Add(minorId))
            {
                activeIds.Add(minorId);
            }
        }

        // Huyết Hà mặc định luôn kích hoạt Liệt Diễm Thương (nội tại mặc định không thể tháo)
        if (includeOwnClassAutoPassive && isXueHe && seen.Add("minor_lieyanqiang"))
        {
            activeIds.Add("minor_lieyanqiang");
        }

        bool hasJuLing = seen.Contains("major_jiuling") || string.Equals(playerClass, "jiuling", StringComparison.OrdinalIgnoreCase);
        var appliedConversionGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string id in activeIds)
        {
            if (!catalog.TryGetValue(id, out var def))
            {
                continue;
            }

            double u = Math.Clamp(double.IsFinite(def.DefaultUptime) ? def.DefaultUptime : 1.0, 0.0, 1.0);

            // Chỉ số Panel cơ bản
            agg.PanelAttackFlat += def.PanelAttackFlat;
            agg.PanelAttackPct += def.PanelAttackPct;
            agg.PanelBreakDefenseFlat += def.PanelBreakDefenseFlat;
            agg.PanelElementalFlat += def.PanelElementalFlat;
            agg.PanelElementalPct += def.PanelElementalPct;
            agg.PanelRestraintFlat += def.PanelRestraintFlat;
            agg.PanelRestraintPct += def.PanelRestraintPct;
            agg.PanelHitFlat += def.PanelHitFlat;
            agg.PanelHitPct += def.PanelHitPct;
            agg.PanelCritFlat += def.PanelCritFlat;
            agg.PanelCritPct += def.PanelCritPct;
            agg.PanelCritDmgPct += def.PanelCritDmgPct;
            agg.PanelIgnoreEleFlat += def.PanelIgnoreEleFlat;

            // Chỉ số tuyến tính theo cấp Nội Tại
            if (def.LevelAttackSlope != 0)
            {
                agg.PanelAttackFlat += Math.Max(def.LevelAttackSlope * level + def.LevelAttackOffset, 0.0);
            }
            if (def.LevelElementalSlope != 0)
            {
                agg.PanelElementalFlat += Math.Max(def.LevelElementalSlope * level + def.LevelElementalOffset, 0.0);
            }
            if (def.LevelHitSlope != 0)
            {
                agg.PanelHitFlat += Math.Max(def.LevelHitSlope * level + def.LevelHitOffset, 0.0);
            }
            if (def.LevelCritSlope != 0)
            {
                agg.PanelCritFlat += Math.Max(def.LevelCritSlope * level + def.LevelCritOffset, 0.0);
            }

            // Chuyển hóa Ngũ Duy:
            // - Nội Tại Lớn (Major): KHÔNG cộng/trừ chuyển hóa Ngũ Duy vì chỉ số cuối đã nhập sẵn trên bảng nhân vật;
            //   Nội Tại Lớn chỉ đánh giá tính năng thực chiến ngoài chỉ số bảng.
            // - Nội Tại Nhỏ (Minor): chỉ dùng làm giá trị quy đổi tham chiếu để so sánh độ hiệu quả khi đổi nội tại.
            if (def.Category == TraitCategory.Minor)
            {
                bool canApplyConversion = string.IsNullOrEmpty(def.ConversionGroup) || appliedConversionGroups.Add(def.ConversionGroup);
                if (canApplyConversion)
                {
                    agg.PanelHitFlat += def.AgilityToHitRatio * agility;
                    agg.PanelCritFlat += def.AgilityToCritRatio * agility;
                    agg.PanelElementalFlat += def.AgilityToElementalRatio * agility;
                    agg.PanelAttackFlat += def.VitalityToAttackRatio * vitality;
                    agg.PanelBreakDefenseFlat += def.VitalityToBreakDefenseRatio * vitality;
                    agg.PanelAttackFlat += def.EnduranceToAttackRatio * endurance;
                }
            }

            // Chỉ số In-Combat chung
            agg.CombatAttackFlat += def.CombatAttackFlat * u;
            agg.CombatAttackPct += def.CombatAttackPct * u;
            agg.CombatBreakDefenseFlat += def.CombatBreakDefenseFlat * u;
            agg.CombatRestraintFlat += def.CombatRestraintFlat * u;
            agg.CombatRestraintPct += def.CombatRestraintPct * u;
            agg.CombatCritDmgPct += def.CombatCritDmgPct * u;
            agg.CombatIgnoreEleFlat += def.CombatIgnoreEleFlat * u;
            agg.CombatEleDmgBonusPct += def.CombatEleDmgBonusPct * u;
            agg.CombatExtraDpsPct += def.CombatExtraDpsPct * u;

            if (def.ExtraProcDpsShare > 0 && def.ExtraProcDpsShare < 0.99)
            {
                double eff = def.ExtraProcDpsShare * u;
                agg.ExtraProcGainSum += eff / (1.0 - eff);
            }

            // Cơ chế đặc thù từng Nội Tại
            switch (def.SpecialMechanic)
            {
                case "dan_yan":
                    {
                        double danYanUptime = isShenXiang ? (7.0 / 8.0) : (3.0 / 7.0) * (1.0 + (hasJuLing ? 0.25 : 0.0));
                        agg.CombatAttackPct += (0.05 + (isShenXiang ? 0.05 : 0.0)) * danYanUptime;
                        agg.CombatCritDmgPct += 0.10 * danYanUptime;
                        break;
                    }
                case "ju_ling":
                    {
                        if (isShenXiang)
                        {
                            double ffg = 7.0 / 8.0;
                            agg.CombatAttackPct += 0.01 * ffg;
                            agg.CombatCritDmgPct += 0.01 * ffg;
                        }
                        break;
                    }
                case "long_quan":
                    {
                        double lqUptime = isLongYin ? (u * 7.0 / 6.0) : u;
                        agg.CombatBreakDefenseFlat += 0.08 * lqUptime * Math.Max(enemy.Defense, 0);
                        break;
                    }
                case "lie_yan":
                    {
                        double atkBonus = Math.Max(23.0 * level - 79.0, 0.0);
                        agg.CombatAttackFlat += atkBonus * u;
                        agg.CombatExtraDpsPct += 0.05 * 0.5 * u;
                        break;
                    }
                case "qi_xiang":
                    {
                        if (setup.IsZhaiZhaiMenDisciple)
                        {
                            agg.PanelRestraintPct += 0.01;
                        }
                        break;
                    }
                case "jin_gu":
                    {
                        double jgUptime = CalculateJinGuUptime(setup.HasWuGouUpgrade);
                        agg.CombatRestraintFlat += 400.0 * jgUptime;
                        break;
                    }
                case "re_song":
                    {
                        agg.CombatRestraintFlat += CalculateReSongExpectedRestraint(setup.HasWuGouUpgrade);
                        break;
                    }
            }
        }

        return agg;
    }

    /// <summary>
    /// Đánh giá DPS kỳ vọng PvE 2.1.2 cho tổ hợp Nội Tại ứng viên (`candidateMajorId`, `candidateMinorIds`)
    /// trên nền hồ sơ bảng nhân vật hiện tại vốn đang trang bị `setup.MajorTraitId` + `setup.MinorTraitIds`.
    /// </summary>
    public static double EvaluateExpectedDps(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        TraitSetup setup,
        double basePanelAttackPct,
        string? candidateMajorId,
        IEnumerable<string?> candidateMinorIds,
        IReadOnlyDictionary<string, TraitDefinition> catalog,
        double rate1 = DefaultRate1,
        double rate2 = DefaultRate2,
        bool candidateIncludeOwnClassAutoPassive = true)
    {
        setup.EnsureSixSlots();
        var baseline = AggregateTraits(setup, enemy, setup.MajorTraitId, setup.MinorTraitIds, catalog, includeOwnClassAutoPassive: true);
        var candidate = AggregateTraits(setup, enemy, candidateMajorId, candidateMinorIds, catalog, includeOwnClassAutoPassive: candidateIncludeOwnClassAutoPassive);

        double safeBasePanelAtkPct = Math.Max(basePanelAttackPct, -0.5);

        // 1. Hoàn nguyên nền trước khi áp dụng bộ Nội Tại ứng viên (đảm bảo candidate == baseline => 0 sai số)
        double baseAtkMult = Math.Max(1.0 + safeBasePanelAtkPct + baseline.PanelAttackPct, 0.05);
        double rawAttack = Math.Max(baseInfo.BaseAttack / baseAtkMult - baseline.PanelAttackFlat, 0.0);

        double baseCritMult = Math.Max(1.0 + baseline.PanelCritPct, 0.05);
        double rawCrit = Math.Max(baseInfo.BaseCriticalHits / baseCritMult - baseline.PanelCritFlat, 0.0);

        double baseHitMult = Math.Max(1.0 + baseline.PanelHitPct, 0.05);
        double rawHit = Math.Max(baseInfo.BaseHit / baseHitMult - baseline.PanelHitFlat, 0.0);

        double baseEleMult = Math.Max(1.0 + baseline.PanelElementalPct, 0.05);
        double rawEle = Math.Max(baseInfo.BaseElementAttack / baseEleMult - baseline.PanelElementalFlat, 0.0);

        double rawBreakDef = Math.Max(baseInfo.BaseBreakDefense - baseline.PanelBreakDefenseFlat, 0.0);
        double rawRestraint = Math.Max(baseInfo.BaseRestraint - baseline.PanelRestraintFlat, 0.0);
        double rawRestraintPct = baseInfo.BaseRestrainedRate / 100.0 - baseline.PanelRestraintPct;
        double rawCritDmg = (baseInfo.BaseCriticalRate - 100.0) / 100.0 - baseline.PanelCritDmgPct;
        double rawIgnoreEle = Math.Max(baseInfo.BaseIgnoreAntiElement - baseline.PanelIgnoreEleFlat, 0.0);

        // 2. Tính chỉ số thực chiến cho bộ ứng viên
        double candPanelAtkMult = Math.Max(1.0 + safeBasePanelAtkPct + candidate.PanelAttackPct, 0.05);
        double candFinalAtkMult = Math.Max(candPanelAtkMult + candidate.CombatAttackPct, 0.05);
        double effectiveAttack = (rawAttack + candidate.PanelAttackFlat + candidate.CombatAttackFlat) * candFinalAtkMult;

        double candHitMult = Math.Max(1.0 + candidate.PanelHitPct, 0.05);
        double effectiveHit = (rawHit + candidate.PanelHitFlat) * candHitMult;

        // Cơ chế đặc biệt Huyền Cơ Đại Đặc Chất (Lâm Cơ Chế Biến): Chính Xác dư trên Đỡ Đòn mục tiêu (tối đa 250) x 2.4 -> Phá Phòng
        bool candidateHasLinJi = string.Equals(candidateMajorId, "major_xuanji", StringComparison.OrdinalIgnoreCase);
        double linJiBreakDef = candidateHasLinJi
            ? 2.4 * Math.Clamp(effectiveHit - Math.Max(enemy.Block, 0), 0.0, 250.0)
            : 0.0;

        double candCritMult = Math.Max(1.0 + candidate.PanelCritPct, 0.05);
        double effectiveCrit = (rawCrit + candidate.PanelCritFlat) * candCritMult;

        double candEleMult = Math.Max(1.0 + candidate.PanelElementalPct, 0.05);
        double effectiveEle = (rawEle + candidate.PanelElementalFlat) * candEleMult;

        double effectiveBreakDef = rawBreakDef + candidate.PanelBreakDefenseFlat + candidate.CombatBreakDefenseFlat + linJiBreakDef;
        double effectiveRestraint = rawRestraint + candidate.PanelRestraintFlat + candidate.CombatRestraintFlat;
        double effectiveRestraintPct = rawRestraintPct + candidate.PanelRestraintPct + candidate.CombatRestraintPct;
        double effectiveCritDmg = Math.Max(rawCritDmg + candidate.PanelCritDmgPct + candidate.CombatCritDmgPct, 0.0);
        double effectiveIgnoreEle = rawIgnoreEle + candidate.PanelIgnoreEleFlat + candidate.CombatIgnoreEleFlat;

        double baseDamage = CalculatorUtility.CalculateBaseDamageWithStreamBonuses(
            (int)Math.Round(Math.Max(effectiveAttack, 0.0)),
            (int)Math.Round(Math.Max(effectiveRestraint, 0.0)),
            (int)Math.Round(Math.Max(effectiveEle, 0.0)),
            (int)Math.Round(Math.Max(effectiveBreakDef, 0.0)),
            rate1,
            rate2,
            0,
            (int)Math.Round(Math.Max(effectiveIgnoreEle, 0.0)),
            enemy,
            physDmgBonusPct: 0.0,
            eleDmgBonusPct: candidate.CombatEleDmgBonusPct);

        double nonCritDamage = CalculatorUtility.CalculateNonCriticalDamage(baseDamage, effectiveRestraintPct);
        double expectedDamage = CalculatorUtility.CalculateCriticalDamage(
            nonCritDamage,
            (int)Math.Round(Math.Max(effectiveHit, 0.0)),
            effectiveCritDmg,
            (int)Math.Round(Math.Max(effectiveCrit, 0.0)),
            baseInfo.BaseZtCriticalHitsRate / 100.0,
            enemy,
            out _);

        return expectedDamage * (1.0 + candidate.CombatExtraDpsPct) * (1.0 + candidate.ExtraProcGainSum);
    }

    /// <summary>
    /// So sánh % DPS thay đổi giữa bộ Nội Tại hiện tại và bộ ứng viên.
    /// </summary>
    public static double CompareTraitSets(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        TraitSetup setup,
        double basePanelAttackPct,
        string? candidateMajorId,
        IEnumerable<string?> candidateMinorIds,
        IReadOnlyDictionary<string, TraitDefinition> catalog)
    {
        double dpsA = EvaluateExpectedDps(baseInfo, enemy, setup, basePanelAttackPct, setup.MajorTraitId, setup.MinorTraitIds, catalog);
        if (dpsA <= 0) return 0.0;
        double dpsB = EvaluateExpectedDps(baseInfo, enemy, setup, basePanelAttackPct, candidateMajorId, candidateMinorIds, catalog);
        return (dpsB - dpsA) / dpsA;
    }

    /// <summary>
    /// Xếp hạng hiệu quả biên (% DPS) cho 6 Nội Tại Lớn (so với không mang Nội Tại Lớn)
    /// và toàn bộ Nội Tại Nhỏ PvE 2.1.2 (so với tháo ra / lắp thêm).
    /// </summary>
    public static (List<TraitRankingRow> MajorRanking, List<TraitRankingRow> MinorRanking) EvaluateAllTraitsRanking(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        TraitSetup setup,
        double basePanelAttackPct,
        IReadOnlyList<TraitDefinition> catalogList)
    {
        setup.EnsureSixSlots();
        var catalog = catalogList.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);

        var majorRows = new List<TraitRankingRow>();
        var minorRows = new List<TraitRankingRow>();

        double dpsNoMajor = EvaluateExpectedDps(baseInfo, enemy, setup, basePanelAttackPct, null, setup.MinorTraitIds, catalog);

        foreach (var def in catalogList)
        {
            if (def.Category == TraitCategory.Major)
            {
                double dpsWithMajor = EvaluateExpectedDps(baseInfo, enemy, setup, basePanelAttackPct, def.Id, setup.MinorTraitIds, catalog);
                majorRows.Add(new TraitRankingRow
                {
                    Id = def.Id,
                    LabelKey = def.LabelKey,
                    SourceKey = def.SourceKey,
                    SummaryKey = def.SummaryKey,
                    Category = TraitCategory.Major,
                    IsPanelReference = false,
                    GainPct = dpsNoMajor > 0 ? (dpsWithMajor - dpsNoMajor) / dpsNoMajor : 0.0,
                    IsEquipped = string.Equals(setup.MajorTraitId, def.Id, StringComparison.OrdinalIgnoreCase)
                });
            }
            else
            {
                bool isXueHeLocked = string.Equals(setup.PlayerClass, "xuehe", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(def.Id, "minor_lieyanqiang", StringComparison.OrdinalIgnoreCase);
                bool isEquipped = isXueHeLocked || setup.MinorTraitIds.Any(id => string.Equals(id, def.Id, StringComparison.OrdinalIgnoreCase));

                var withoutMinor = setup.MinorTraitIds
                    .Where(id => !string.Equals(id, def.Id, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var withMinor = new List<string?>(withoutMinor) { def.Id };

                double dpsWithout = EvaluateExpectedDps(
                    baseInfo, enemy, setup, basePanelAttackPct, setup.MajorTraitId, withoutMinor, catalog,
                    candidateIncludeOwnClassAutoPassive: !isXueHeLocked);
                double dpsWith = EvaluateExpectedDps(baseInfo, enemy, setup, basePanelAttackPct, setup.MajorTraitId, withMinor, catalog);

                minorRows.Add(new TraitRankingRow
                {
                    Id = def.Id,
                    LabelKey = def.LabelKey,
                    SourceKey = def.SourceKey,
                    SummaryKey = def.SummaryKey,
                    Category = TraitCategory.Minor,
                    IsPanelReference = def.IsPanel,
                    GainPct = dpsWithout > 0 ? (dpsWith - dpsWithout) / dpsWithout : 0.0,
                    IsEquipped = isEquipped
                });
            }
        }

        majorRows.Sort((a, b) => b.GainPct.CompareTo(a.GainPct));
        minorRows.Sort((a, b) => b.GainPct.CompareTo(a.GainPct));
        return (majorRows, minorRows);
    }
}
