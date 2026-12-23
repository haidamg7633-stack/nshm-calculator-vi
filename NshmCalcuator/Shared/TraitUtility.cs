using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

namespace NshmCalculator.Shared;

/// <summary>
/// Lõi tính toán thuần cho hệ thống Nội Tại Lớn (6 phái DPS) và Nội Tại Nhỏ PvE mùa 2.1.2.
/// Nguyên tắc bất biến:
/// 1. Bảng chỉ số Mục 2 là trạng thái Panel khi đang mang Bộ Hiện Tại (Baseline).
/// 2. Nội Tại Nhỏ độc quyền bản phái (Cô Hồng Ảnh, Kiên Cốt Linh Căn, Diệu Âm Nhập Thần, Tàng Xảo, Kiếm Cốt Lăng, Tuyết Phách)
///    chỉ khả dụng và hiển thị cho đúng môn phái sở hữu.
/// 3. Nội Tại Lớn CHỈ đánh giá tính năng thực chiến ngoài chỉ số bảng (không cộng/trừ chuyển hóa Ngũ Duy đã nằm trên bảng).
/// 4. So sánh đổi 1-1: trừ (hoàn nguyên) phần chỉ số/hiệu ứng của nội tại bị tháo và cộng đúng phần của nội tại mới lắp,
///    đồng thời liên kết trực tiếp % Công bảng từ Phá Phủ (Mục 4) để tránh sai số hoàn nguyên.
/// </summary>
public static class TraitUtility
{
    private const double DefaultRate1 = 468.0;
    private const double DefaultRate2 = 0.35;

    private readonly record struct EvaluatedCombatSnapshot(
        double ExpectedDps,
        double Attack,
        double BreakDefense,
        double Elemental,
        double Restraint,
        double RestraintPct,
        double Hit,
        double Crit,
        double CritDmgPct,
        double IgnoreEle,
        double CombatExtraDpsPct);

    public static bool IsTraitAvailableForClass(TraitDefinition def, string? playerClass)
    {
        if (def.IsLocked)
        {
            return false;
        }

        if (!def.ClassExclusive)
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(playerClass)
            && string.Equals(def.OwnerClass, playerClass, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsMinorTraitSelectableInSlot(TraitDefinition def, string? playerClass)
    {
        if (def.Category != TraitCategory.Minor || !IsTraitAvailableForClass(def, playerClass))
        {
            return false;
        }

        // Huyết Hà có Liệt Diễm Thương là nội tại mặc định cố định -> không cho lắp trùng vào 6 ô tùy chọn
        if (string.Equals(playerClass, "xuehe", StringComparison.OrdinalIgnoreCase)
            && string.Equals(def.Id, "minor_lieyanqiang", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }

    public static IEnumerable<TraitDefinition> GetAvailableMinorTraits(
        IEnumerable<TraitDefinition> catalogList,
        string? playerClass) =>
        catalogList.Where(t => IsMinorTraitSelectableInSlot(t, playerClass));

    public static double CalculateJinGuUptime(bool hasWuGouUpgrade)
    {
        double p = hasWuGouUpgrade ? 0.30 : 0.20;
        double miss3 = Math.Pow(1.0 - p, 3);
        return (1.0 - miss3) + (1.1 / 8.0) * p * miss3;
    }

    public static double CalculateReSongExpectedRestraint(bool hasWuGouUpgrade)
    {
        double baseVal = hasWuGouUpgrade ? 180.0 : 150.0;
        // Ước lượng tạm theo 3 mốc (cần xác nhận điều kiện kích hoạt % 80/55 từ tab mô tả game VNG)
        return 0.20 * baseVal + 0.25 * 450.0 + 0.55 * 600.0;
    }

    /// <summary>
    /// Tính tổng % Công bảng nền đang có sẵn trên bảng Mục 2 (gồm BasePanelAttackPct + Phá Phủ nếu đang lắp ở Mục 4)
    /// để liên kết chặt chẽ giữa Mục 4 (Nội Công) và Mục 5 (Nội Tại) khi hoàn nguyên Công Kích.
    /// </summary>
    public static double GetEffectiveBasePanelAttackPct(
        InternalArtSetup? internalArtSetup,
        IReadOnlyDictionary<string, InternalArtDefinition>? internalArtCatalog)
    {
        double basePct = internalArtSetup?.BasePanelAttackPct ?? 0.11;
        if (internalArtSetup == null || internalArtCatalog == null || internalArtCatalog.Count == 0)
        {
            return basePct;
        }

        var iaAgg = InternalArtUtility.AggregateSlots(
            internalArtSetup.EquippedSlots,
            internalArtSetup.TeamLingXiTier,
            internalArtSetup.SkillTagShare,
            internalArtCatalog);

        return basePct + iaAgg.PanelAttackPct;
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
            if (string.IsNullOrWhiteSpace(minorId) || !seen.Add(minorId))
            {
                continue;
            }

            if (catalog.TryGetValue(minorId, out var minorDef) && IsTraitAvailableForClass(minorDef, playerClass))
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
            // - Nội Tại Lớn (Major): KHÔNG cộng/trừ chuyển hóa Ngũ Duy vì chỉ số cuối đã nằm sẵn trên bảng Mục 2.
            // - Nội Tại Nhỏ độc quyền phái (Minor): áp dụng chính xác để tháo/lắp/đổi 1-1 cho đúng môn phái sở hữu.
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

    private static EvaluatedCombatSnapshot EvaluateSnapshot(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        TraitSetup setup,
        double basePanelAttackPct,
        string? candidateMajorId,
        IEnumerable<string?> candidateMinorIds,
        IReadOnlyDictionary<string, TraitDefinition> catalog,
        double rate1,
        double rate2,
        bool candidateIncludeOwnClassAutoPassive)
    {
        setup.EnsureSixSlots();
        var baseline = AggregateTraits(setup, enemy, setup.MajorTraitId, setup.MinorTraitIds, catalog, includeOwnClassAutoPassive: true);
        var candidate = AggregateTraits(setup, enemy, candidateMajorId, candidateMinorIds, catalog, includeOwnClassAutoPassive: candidateIncludeOwnClassAutoPassive);

        double safeBasePanelAtkPct = Math.Max(basePanelAttackPct, -0.5);

        // 1. Hoàn nguyên nền bảng Mục 2 về trạng thái chưa có Panel Traits của Baseline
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
        double rawRestraintPct = Math.Max(baseInfo.BaseRestrainedRate / 100.0 - baseline.PanelRestraintPct, 0.0);
        double rawCritDmg = Math.Max((baseInfo.BaseCriticalRate - 100.0) / 100.0 - baseline.PanelCritDmgPct, 0.0);
        double rawIgnoreEle = Math.Max(baseInfo.BaseIgnoreAntiElement - baseline.PanelIgnoreEleFlat, 0.0);

        // 2. Áp dụng Panel Traits + In-Combat Traits của Candidate
        double candPanelAtkMult = Math.Max(1.0 + safeBasePanelAtkPct + candidate.PanelAttackPct, 0.05);
        double candFinalAtkMult = Math.Max(candPanelAtkMult + candidate.CombatAttackPct, 0.05);
        double effectiveAttack = (rawAttack + candidate.PanelAttackFlat + candidate.CombatAttackFlat) * candFinalAtkMult;

        double candHitMult = Math.Max(1.0 + candidate.PanelHitPct, 0.05);
        double effectiveHit = (rawHit + candidate.PanelHitFlat) * candHitMult;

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

        double totalDps = expectedDamage * (1.0 + candidate.CombatExtraDpsPct) * (1.0 + candidate.ExtraProcGainSum);

        return new EvaluatedCombatSnapshot(
            totalDps,
            effectiveAttack,
            effectiveBreakDef,
            effectiveEle,
            effectiveRestraint,
            effectiveRestraintPct,
            effectiveHit,
            effectiveCrit,
            effectiveCritDmg,
            effectiveIgnoreEle,
            candidate.CombatExtraDpsPct + candidate.ExtraProcGainSum);
    }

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
        return EvaluateSnapshot(
            baseInfo, enemy, setup, basePanelAttackPct, candidateMajorId, candidateMinorIds,
            catalog, rate1, rate2, candidateIncludeOwnClassAutoPassive).ExpectedDps;
    }

    public static double CompareTraitSets(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        TraitSetup setup,
        double basePanelAttackPct,
        string? candidateMajorId,
        IEnumerable<string?> candidateMinorIds,
        IReadOnlyDictionary<string, TraitDefinition> catalog)
    {
        return CompareTraitSetsDetailed(
            baseInfo, enemy, setup, basePanelAttackPct, candidateMajorId, candidateMinorIds, catalog).DeltaPct;
    }

    /// <summary>
    /// So sánh chi tiết bộ Nội Tại hiện tại (Case 1) vs bộ Nội Tại ứng viên sau khi tháo/lắp (Case 2),
    /// trả về chênh lệch % DPS kèm đúng mức tăng/giảm của từng chỉ số thực chiến.
    /// </summary>
    public static TraitSwapDetail CompareTraitSetsDetailed(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        TraitSetup setup,
        double basePanelAttackPct,
        string? candidateMajorId,
        IEnumerable<string?> candidateMinorIds,
        IReadOnlyDictionary<string, TraitDefinition> catalog)
    {
        var snapBefore = EvaluateSnapshot(
            baseInfo, enemy, setup, basePanelAttackPct, setup.MajorTraitId, setup.MinorTraitIds,
            catalog, DefaultRate1, DefaultRate2, candidateIncludeOwnClassAutoPassive: true);

        var snapAfter = EvaluateSnapshot(
            baseInfo, enemy, setup, basePanelAttackPct, candidateMajorId, candidateMinorIds,
            catalog, DefaultRate1, DefaultRate2, candidateIncludeOwnClassAutoPassive: true);

        double deltaPct = snapBefore.ExpectedDps > 0
            ? (snapAfter.ExpectedDps - snapBefore.ExpectedDps) / snapBefore.ExpectedDps
            : 0.0;

        return new TraitSwapDetail
        {
            BeforeDps = snapBefore.ExpectedDps,
            AfterDps = snapAfter.ExpectedDps,
            DeltaPct = deltaPct,
            AttackDelta = snapAfter.Attack - snapBefore.Attack,
            BreakDefenseDelta = snapAfter.BreakDefense - snapBefore.BreakDefense,
            ElementalDelta = snapAfter.Elemental - snapBefore.Elemental,
            RestraintDelta = snapAfter.Restraint - snapBefore.Restraint,
            RestraintPctDelta = snapAfter.RestraintPct - snapBefore.RestraintPct,
            HitDelta = snapAfter.Hit - snapBefore.Hit,
            CritDelta = snapAfter.Crit - snapBefore.Crit,
            CritDmgPctDelta = snapAfter.CritDmgPct - snapBefore.CritDmgPct,
            IgnoreEleDelta = snapAfter.IgnoreEle - snapBefore.IgnoreEle,
            CombatExtraDpsPctDelta = snapAfter.CombatExtraDpsPct - snapBefore.CombatExtraDpsPct
        };
    }

    /// <summary>
    /// Xếp hạng hiệu quả biên (% DPS) cho 6 Nội Tại Lớn (kèm % chênh lệch so với Nội Tại Lớn đang mang)
    /// và danh sách Nội Tại Nhỏ ĐÃ LỌC THEO MÔN PHÁI ĐANG CHƠI.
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

        double dpsCurrent = EvaluateExpectedDps(baseInfo, enemy, setup, basePanelAttackPct, setup.MajorTraitId, setup.MinorTraitIds, catalog);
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
                    VerificationLevel = def.VerificationLevel,
                    GainPct = dpsNoMajor > 0 ? (dpsWithMajor - dpsNoMajor) / dpsNoMajor : 0.0,
                    DeltaVsEquippedPct = dpsCurrent > 0 ? (dpsWithMajor - dpsCurrent) / dpsCurrent : 0.0,
                    IsEquipped = string.Equals(setup.MajorTraitId, def.Id, StringComparison.OrdinalIgnoreCase)
                });
            }
            else
            {
                // Chỉ hiển thị Nội Tại Nhỏ hợp lệ với môn phái đang chọn (lọc nội tại bị khóa và độc quyền phái khác)
                if (!IsTraitAvailableForClass(def, setup.PlayerClass))
                {
                    continue;
                }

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
                    VerificationLevel = def.VerificationLevel,
                    GainPct = dpsWithout > 0 ? (dpsWith - dpsWithout) / dpsWithout : 0.0,
                    DeltaVsEquippedPct = 0.0,
                    IsEquipped = isEquipped
                });
            }
        }

        majorRows.Sort((a, b) => b.GainPct.CompareTo(a.GainPct));
        minorRows.Sort((a, b) => b.GainPct.CompareTo(a.GainPct));
        return (majorRows, minorRows);
    }
}
