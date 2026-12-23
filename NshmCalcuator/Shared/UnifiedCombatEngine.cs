using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

namespace NshmCalculator.Shared;

public sealed class UnifiedCombatSnapshot
{
    public double ExpectedDps { get; init; }
    public double NonCritDamage { get; init; }
    public double BaseDamage { get; init; }
    public double HitRate { get; init; }
    public double DefensePenetration { get; init; }
    public double ElementalPenetration { get; init; }
    public double CritRateOnHit { get; init; }
    public double CritRateOverall { get; init; }

    public double EffectiveAttack { get; init; }
    public double EffectiveBreakDefense { get; init; }
    public double EffectiveElemental { get; init; }
    public double EffectiveRestraint { get; init; }
    public double EffectiveRestraintPct { get; init; }
    public double EffectiveHit { get; init; }
    public double EffectiveCrit { get; init; }
    public double EffectiveCritDmgPct { get; init; }
    public double EffectiveIgnoreEle { get; init; }
    public double CombatExtraMultiplierPct { get; init; }

    public double BonusBreakDefenseInCombat { get; init; }
    public double BonusIgnoreEleInCombat { get; init; }
    public double BonusCritInCombat { get; init; }
    public double BonusCritDmgInCombat { get; init; }
    public bool HasActiveCombatBuffs { get; init; }
}

/// <summary>
/// Lõi trạng thái thực chiến hợp nhất (Unified Combat Engine) cho PvE 2.1.2:
/// Hợp nhất Mục 2 (Bảng), Mục 3 (Delta Đổi Đồ), Mục 4 (6 Ô Nội Công + Chu Thiên Kim + Linh Tê)
/// và Mục 5 (Hệ Phái + 1 Nội Tại Lớn + 6 Nội Tại Nhỏ) vào đúng 1 đường tính toán duy nhất.
/// Đảm bảo:
/// 1. Hoàn nguyên đồng thời toàn bộ Panel từ cả Nội Công (Phá Phủ, Hám Kim Khuyết) lẫn Nội Tại (Kiếm Tâm, Đao Ý, Ốc Xu, Kỳ Tưởng...).
/// 2. Chu Thiên Kim (2 Kim +7.5% / 3 Kim +10% ST CM) cộng đúng nền thực chiến khi không mang Quán Thiên Khung và tắt về 0 khi mang Quán Thiên Khung.
/// 3. Nội Tại Lớn chỉ tính tính năng thực chiến ngoài bảng; Nội Tại Nhỏ độc quyền chỉ hoạt động cho đúng phái sở hữu; Nội Tại bị khóa (IsLocked) bị loại bỏ hoàn toàn.
/// 4. Dùng 100% lõi CalculatorUtility mùa 2.1 (DefenseLimitRate = 0.0, AirShield = 0).
/// </summary>
public static class UnifiedCombatEngine
{
    public const double DefaultRate1 = 468.0;
    public const double DefaultRate2 = 0.35;

    public static UnifiedCombatSnapshot Evaluate(
        AttributeCalculateInfo info,
        EnemyInfo enemy,
        InternalArtSetup? baselineIaSetup,
        TraitSetup? baselineTraitSetup,
        IEnumerable<InternalArtSlotSelection>? candidateIaSlots,
        InternalArtTier candidateTeamLingXi,
        string? candidateMajorTraitId,
        IEnumerable<string?>? candidateMinorTraitIds,
        IReadOnlyDictionary<string, InternalArtDefinition>? iaCatalog,
        IReadOnlyDictionary<string, TraitDefinition>? traitCatalog,
        bool includeDeltaInputs = true,
        bool applyMetalZhouTianCritDmg = true,
        bool candidateIncludeOwnClassAutoPassive = true,
        double rate1 = DefaultRate1,
        double rate2 = DefaultRate2)
    {
        int panelAttack = Math.Max(info.BaseAttack + (includeDeltaInputs ? info.IncreaseAttack : 0), 0);
        int panelRestraint = Math.Max(info.BaseRestraint + (includeDeltaInputs ? info.IncreaseRestraint : 0), 0);
        int panelElemental = Math.Max(info.BaseElementAttack + (includeDeltaInputs ? info.IncreaseElementAttack : 0), 0);
        int panelBreakDef = Math.Max(info.BaseBreakDefense + (includeDeltaInputs ? info.IncreaseBreakDefense : 0), 0);
        int panelIgnoreEle = Math.Max(info.BaseIgnoreAntiElement + (includeDeltaInputs ? info.IncreaseIgnoreAntiElement : 0), 0);
        int panelHit = Math.Max(info.BaseHit + (includeDeltaInputs ? info.IncreaseHit : 0), 0);
        int panelCrit = Math.Max(info.BaseCriticalHits + (includeDeltaInputs ? info.IncreaseCriticalHits : 0), 0);
        double panelCritRate = info.BaseCriticalRate + (includeDeltaInputs ? info.IncreaseCriticalRate : 0);
        double panelZtCritRate = info.BaseZtCriticalHitsRate + (includeDeltaInputs ? info.IncreaseZtCriticalHitsRate : 0);
        double panelRestrainedRate = info.BaseRestrainedRate + (includeDeltaInputs ? info.IncreaseRestrainedRate : 0);

        double skillShare = baselineIaSetup?.SkillTagShare ?? 0.487;
        double safeBasePanelAtkPct = Math.Max(baselineIaSetup?.BasePanelAttackPct ?? 0.11, -0.5);
        int metalTier = baselineIaSetup?.MetalZhouTianTier ?? 0;

        var baseIa = (baselineIaSetup != null && iaCatalog != null && iaCatalog.Count > 0)
            ? InternalArtUtility.AggregateSlots(baselineIaSetup.EquippedSlots, baselineIaSetup.TeamLingXiTier, skillShare, iaCatalog)
            : new AggregatedInternalArtEffects();

        var candIa = (candidateIaSlots != null && iaCatalog != null && iaCatalog.Count > 0)
            ? InternalArtUtility.AggregateSlots(candidateIaSlots, candidateTeamLingXi, skillShare, iaCatalog)
            : new AggregatedInternalArtEffects();

        var baseTr = (baselineTraitSetup != null && traitCatalog != null && traitCatalog.Count > 0)
            ? TraitUtility.AggregateTraits(baselineTraitSetup, enemy, baselineTraitSetup.MajorTraitId, baselineTraitSetup.MinorTraitIds, traitCatalog, includeOwnClassAutoPassive: true)
            : new AggregatedTraitEffects();

        var candTr = (baselineTraitSetup != null && traitCatalog != null && traitCatalog.Count > 0)
            ? TraitUtility.AggregateTraits(baselineTraitSetup, enemy, candidateMajorTraitId, candidateMinorTraitIds ?? Array.Empty<string?>(), traitCatalog, includeOwnClassAutoPassive: candidateIncludeOwnClassAutoPassive)
            : new AggregatedTraitEffects();

        // 1. Hoàn nguyên đồng thời toàn bộ Panel từ cả Mục 4 (Phá Phủ, Hám Kim Khuyết) và Mục 5 (Nội Tại Panel)
        double baseAtkMult = Math.Max(1.0 + safeBasePanelAtkPct + baseIa.PanelAttackPct + baseTr.PanelAttackPct, 0.05);
        double rawAttack = Math.Max(panelAttack / baseAtkMult - baseTr.PanelAttackFlat, 0.0);

        double baseCritMult = Math.Max(1.0 + baseTr.PanelCritPct, 0.05);
        double rawCrit = Math.Max(panelCrit / baseCritMult - baseTr.PanelCritFlat, 0.0);

        double baseHitMult = Math.Max(1.0 + baseTr.PanelHitPct, 0.05);
        double rawHit = Math.Max(panelHit / baseHitMult - baseTr.PanelHitFlat, 0.0);

        double baseEleMult = Math.Max(1.0 + baseTr.PanelElementalPct, 0.05);
        double rawEle = Math.Max(panelElemental / baseEleMult - baseTr.PanelElementalFlat, 0.0);

        double rawBreakDef = Math.Max(panelBreakDef - baseTr.PanelBreakDefenseFlat, 0.0);

        double baseIaPanelCritToRestraint = 0.0;
        foreach (var rule in baseIa.PanelCritToRestraintRules)
        {
            baseIaPanelCritToRestraint += InternalArtUtility.CalculateCritToRestraintBonus(panelCrit, rule.Step, rule.PerStep, rule.Cap) * rule.Uptime;
        }
        double rawRestraint = Math.Max(panelRestraint - baseTr.PanelRestraintFlat - baseIaPanelCritToRestraint, 0.0);
        double rawRestraintPct = Math.Max(panelRestrainedRate / 100.0 - baseTr.PanelRestraintPct - baseIa.PanelRestraintPct, 0.0);
        double rawCritDmg = Math.Max((panelCritRate - 100.0) / 100.0 - baseTr.PanelCritDmgPct, 0.0);
        double rawIgnoreEle = Math.Max(panelIgnoreEle - baseTr.PanelIgnoreEleFlat, 0.0);

        // 2. Áp dụng Panel + Thực Chiến của Candidate (hợp nhất Mục 4 & Mục 5)
        double candPanelAtkMult = Math.Max(1.0 + safeBasePanelAtkPct + candIa.PanelAttackPct + candTr.PanelAttackPct, 0.05);
        double candFinalAtkMult = Math.Max(candPanelAtkMult + candTr.CombatAttackPct, 0.05);
        double effectiveAttack = (rawAttack + candTr.PanelAttackFlat + candIa.AttackFlat + candTr.CombatAttackFlat) * candFinalAtkMult;

        double candHitMult = Math.Max(1.0 + candTr.PanelHitPct, 0.05);
        double effectiveHit = (rawHit + candTr.PanelHitFlat) * candHitMult;

        bool candidateHasLinJi = string.Equals(candidateMajorTraitId, "major_xuanji", StringComparison.OrdinalIgnoreCase);
        double linJiBreakDef = candidateHasLinJi
            ? 2.4 * Math.Clamp(effectiveHit - Math.Max(enemy.Block, 0), 0.0, 250.0)
            : 0.0;

        double candCritMult = Math.Max(1.0 + candTr.PanelCritPct, 0.05);
        double effectivePanelCrit = (rawCrit + candTr.PanelCritFlat) * candCritMult;
        double effectiveCombatCrit = effectivePanelCrit + candIa.CritFlat;

        double candIaPanelCritToRestraint = 0.0;
        foreach (var rule in candIa.PanelCritToRestraintRules)
        {
            candIaPanelCritToRestraint += InternalArtUtility.CalculateCritToRestraintBonus(effectivePanelCrit, rule.Step, rule.PerStep, rule.Cap) * rule.Uptime;
        }
        double candIaCombatCritToRestraint = 0.0;
        foreach (var rule in candIa.CritToRestraintRules)
        {
            candIaCombatCritToRestraint += InternalArtUtility.CalculateCritToRestraintBonus(effectiveCombatCrit, rule.Step, rule.PerStep, rule.Cap) * rule.Uptime;
        }

        double effectiveRestraint = rawRestraint + candTr.PanelRestraintFlat + candIaPanelCritToRestraint
            + candIa.RestraintFlat + candIaCombatCritToRestraint + candTr.CombatRestraintFlat;
        double effectiveRestraintPct = rawRestraintPct + candTr.PanelRestraintPct + candIa.PanelRestraintPct
            + candIa.RestraintPct + candTr.CombatRestraintPct;

        double candEleMult = Math.Max(1.0 + candTr.PanelElementalPct, 0.05);
        double effectiveEle = (rawEle + candTr.PanelElementalFlat) * candEleMult + candIa.ElementalAttackFlat;

        double bonusBreakDefCombat = candIa.BreakDefenseFlat + candTr.CombatBreakDefenseFlat + linJiBreakDef;
        double effectiveBreakDef = rawBreakDef + candTr.PanelBreakDefenseFlat + bonusBreakDefCombat;

        double bonusIgnoreEleCombat = candTr.CombatIgnoreEleFlat;
        double effectiveIgnoreEle = rawIgnoreEle + candTr.PanelIgnoreEleFlat + bonusIgnoreEleCombat;

        double metalZtCritDmg = (applyMetalZhouTianCritDmg && !candIa.ExcludesMetalZhouTianCritDmg)
            ? InternalArtUtility.GetMetalZhouTianCritDmgBonus(metalTier)
            : 0.0;
        double bonusCritDmgCombat = candIa.CritDmgBonusPct + candTr.CombatCritDmgPct + metalZtCritDmg;
        double effectiveCritDmg = Math.Max(rawCritDmg + candTr.PanelCritDmgPct + bonusCritDmgCombat, 0.0);

        int attackInt = (int)Math.Round(Math.Max(effectiveAttack, 0.0));
        int restraintInt = (int)Math.Round(Math.Max(effectiveRestraint, 0.0));
        int eleInt = (int)Math.Round(Math.Max(effectiveEle, 0.0));
        int breakDefInt = (int)Math.Round(Math.Max(effectiveBreakDef, 0.0));
        int ignoreEleInt = (int)Math.Round(Math.Max(effectiveIgnoreEle, 0.0));
        int hitInt = (int)Math.Round(Math.Max(effectiveHit, 0.0));
        int critInt = (int)Math.Round(Math.Max(effectiveCombatCrit, 0.0));

        double baseDamage = CalculatorUtility.CalculateBaseDamageWithStreamBonuses(
            attackInt,
            restraintInt,
            eleInt,
            breakDefInt,
            rate1,
            rate2,
            0,
            ignoreEleInt,
            enemy,
            physDmgBonusPct: candIa.PhysDmgBonusPct,
            eleDmgBonusPct: candIa.EleDmgBonusPct + candTr.CombatEleDmgBonusPct);

        double nonCritDamage = CalculatorUtility.CalculateNonCriticalDamageWithSkillBonus(
            baseDamage,
            effectiveRestraintPct,
            candIa.SkillDmgBonusPct);

        double expectedDamage = CalculatorUtility.CalculateCriticalDamage(
            nonCritDamage,
            hitInt,
            effectiveCritDmg,
            critInt,
            panelZtCritRate / 100.0,
            enemy,
            out double critOnHit);

        double totalExtraMult = (1.0 + candTr.CombatExtraDpsPct) * (1.0 + candIa.ExtraProcGainSum + candTr.ExtraProcGainSum);
        double totalDps = expectedDamage * totalExtraMult;

        double hitRate = CalculatorUtility.CalculateHitRate(hitInt, enemy.Block, enemy.FullHitCoe);
        double defPen = CalculatorUtility.CalculateDefensePenetration(breakDefInt, enemy.Defense, enemy.DefenseCoe);
        double elePen = CalculatorUtility.CalculateElementalPenetration(ignoreEleInt, enemy.AntiElementAttack, enemy.AntiElementCoe);
        double critOverall = Math.Clamp(hitRate * critOnHit, 0.0, 1.0);

        bool hasCombatBuffs = Math.Abs(bonusBreakDefCombat) > 1e-6
            || Math.Abs(bonusIgnoreEleCombat) > 1e-6
            || Math.Abs(candIa.CritFlat) > 1e-6
            || Math.Abs(candIa.CritDmgBonusPct) > 1e-6
            || Math.Abs(candTr.CombatCritDmgPct) > 1e-6
            || Math.Abs(candIa.PhysDmgBonusPct) > 1e-6
            || Math.Abs(candIa.EleDmgBonusPct) > 1e-6
            || Math.Abs(candTr.CombatEleDmgBonusPct) > 1e-6
            || Math.Abs(candIa.SkillDmgBonusPct) > 1e-6
            || Math.Abs(candIa.RestraintFlat) > 1e-6
            || Math.Abs(candIa.RestraintPct) > 1e-6
            || Math.Abs(candTr.CombatRestraintFlat) > 1e-6
            || Math.Abs(candTr.CombatRestraintPct) > 1e-6
            || Math.Abs(candTr.CombatAttackFlat) > 1e-6
            || Math.Abs(candTr.CombatAttackPct) > 1e-6
            || Math.Abs(candIa.ExtraProcGainSum) > 1e-6
            || Math.Abs(candTr.CombatExtraDpsPct) > 1e-6;

        return new UnifiedCombatSnapshot
        {
            ExpectedDps = totalDps,
            NonCritDamage = nonCritDamage,
            BaseDamage = baseDamage,
            HitRate = hitRate,
            DefensePenetration = defPen,
            ElementalPenetration = elePen,
            CritRateOnHit = critOnHit,
            CritRateOverall = critOverall,
            EffectiveAttack = effectiveAttack,
            EffectiveBreakDefense = effectiveBreakDef,
            EffectiveElemental = effectiveEle,
            EffectiveRestraint = effectiveRestraint,
            EffectiveRestraintPct = effectiveRestraintPct,
            EffectiveHit = effectiveHit,
            EffectiveCrit = effectiveCombatCrit,
            EffectiveCritDmgPct = effectiveCritDmg,
            EffectiveIgnoreEle = effectiveIgnoreEle,
            CombatExtraMultiplierPct = totalExtraMult - 1.0,
            BonusBreakDefenseInCombat = bonusBreakDefCombat,
            BonusIgnoreEleInCombat = bonusIgnoreEleCombat,
            BonusCritInCombat = candIa.CritFlat,
            BonusCritDmgInCombat = bonusCritDmgCombat,
            HasActiveCombatBuffs = hasCombatBuffs
        };
    }

    public static UnifiedCombatSnapshot EvaluateCurrent(
        AttributeCalculateInfo info,
        EnemyInfo enemy,
        InternalArtSetup? iaSetup,
        TraitSetup? traitSetup,
        IReadOnlyDictionary<string, InternalArtDefinition>? iaCatalog,
        IReadOnlyDictionary<string, TraitDefinition>? traitCatalog,
        bool includeDeltaInputs = true)
    {
        iaSetup?.EnsureSixSlots();
        traitSetup?.EnsureSixSlots();
        return Evaluate(
            info,
            enemy,
            iaSetup,
            traitSetup,
            iaSetup?.EquippedSlots,
            iaSetup?.TeamLingXiTier ?? InternalArtTier.None,
            traitSetup?.MajorTraitId,
            traitSetup?.MinorTraitIds,
            iaCatalog,
            traitCatalog,
            includeDeltaInputs: includeDeltaInputs,
            applyMetalZhouTianCritDmg: true);
    }

    public static TraitSwapDetail CompareSnapshots(UnifiedCombatSnapshot before, UnifiedCombatSnapshot after)
    {
        double deltaPct = before.ExpectedDps > 0
            ? (after.ExpectedDps - before.ExpectedDps) / before.ExpectedDps
            : 0.0;

        return new TraitSwapDetail
        {
            BeforeDps = before.ExpectedDps,
            AfterDps = after.ExpectedDps,
            DeltaPct = deltaPct,
            AttackDelta = after.EffectiveAttack - before.EffectiveAttack,
            BreakDefenseDelta = after.EffectiveBreakDefense - before.EffectiveBreakDefense,
            ElementalDelta = after.EffectiveElemental - before.EffectiveElemental,
            RestraintDelta = after.EffectiveRestraint - before.EffectiveRestraint,
            RestraintPctDelta = after.EffectiveRestraintPct - before.EffectiveRestraintPct,
            HitDelta = after.EffectiveHit - before.EffectiveHit,
            CritDelta = after.EffectiveCrit - before.EffectiveCrit,
            CritDmgPctDelta = after.EffectiveCritDmgPct - before.EffectiveCritDmgPct,
            IgnoreEleDelta = after.EffectiveIgnoreEle - before.EffectiveIgnoreEle,
            CombatExtraDpsPctDelta = after.CombatExtraMultiplierPct - before.CombatExtraMultiplierPct
        };
    }

    public static TraitSwapDetail CompareInternalArtSwap(
        AttributeCalculateInfo info,
        EnemyInfo enemy,
        InternalArtSetup iaSetup,
        TraitSetup? traitSetup,
        IEnumerable<InternalArtSlotSelection> candidateSlots,
        InternalArtTier candidateTeamLingXi,
        IReadOnlyDictionary<string, InternalArtDefinition> iaCatalog,
        IReadOnlyDictionary<string, TraitDefinition>? traitCatalog,
        bool includeDeltaInputs = true)
    {
        var snapBefore = EvaluateCurrent(info, enemy, iaSetup, traitSetup, iaCatalog, traitCatalog, includeDeltaInputs);
        var snapAfter = Evaluate(
            info, enemy, iaSetup, traitSetup,
            candidateSlots, candidateTeamLingXi,
            traitSetup?.MajorTraitId, traitSetup?.MinorTraitIds,
            iaCatalog, traitCatalog,
            includeDeltaInputs: includeDeltaInputs,
            applyMetalZhouTianCritDmg: true);
        return CompareSnapshots(snapBefore, snapAfter);
    }

    public static TraitSwapDetail CompareTraitSwap(
        AttributeCalculateInfo info,
        EnemyInfo enemy,
        InternalArtSetup? iaSetup,
        TraitSetup traitSetup,
        string? candidateMajorId,
        IEnumerable<string?> candidateMinorIds,
        IReadOnlyDictionary<string, InternalArtDefinition>? iaCatalog,
        IReadOnlyDictionary<string, TraitDefinition> traitCatalog,
        bool includeDeltaInputs = true)
    {
        var snapBefore = EvaluateCurrent(info, enemy, iaSetup, traitSetup, iaCatalog, traitCatalog, includeDeltaInputs);
        var snapAfter = Evaluate(
            info, enemy, iaSetup, traitSetup,
            iaSetup?.EquippedSlots, iaSetup?.TeamLingXiTier ?? InternalArtTier.None,
            candidateMajorId, candidateMinorIds,
            iaCatalog, traitCatalog,
            includeDeltaInputs: includeDeltaInputs,
            applyMetalZhouTianCritDmg: true);
        return CompareSnapshots(snapBefore, snapAfter);
    }

    public static List<InternalArtRankingRow> EvaluateInternalArtsRanking(
        AttributeCalculateInfo info,
        EnemyInfo enemy,
        InternalArtSetup iaSetup,
        TraitSetup? traitSetup,
        IReadOnlyList<InternalArtDefinition> iaCatalogList,
        IReadOnlyList<TraitDefinition>? traitCatalogList,
        bool includeDeltaInputs = true)
    {
        iaSetup.EnsureSixSlots();
        traitSetup?.EnsureSixSlots();
        var iaCatalog = iaCatalogList.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var traitCatalog = traitCatalogList?.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var rows = new List<InternalArtRankingRow>(iaCatalogList.Count);

        foreach (var def in iaCatalogList)
        {
            if (def.IsTeamBuff)
            {
                double dpsNone = Evaluate(info, enemy, iaSetup, traitSetup, iaSetup.EquippedSlots, InternalArtTier.None, traitSetup?.MajorTraitId, traitSetup?.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;
                double dpsNorm = Evaluate(info, enemy, iaSetup, traitSetup, iaSetup.EquippedSlots, InternalArtTier.Normal, traitSetup?.MajorTraitId, traitSetup?.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;
                double dpsLy = Evaluate(info, enemy, iaSetup, traitSetup, iaSetup.EquippedSlots, InternalArtTier.LingYun, traitSetup?.MajorTraitId, traitSetup?.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;

                rows.Add(new InternalArtRankingRow
                {
                    Id = def.Id,
                    LabelKey = def.LabelKey,
                    ElementKey = def.ElementKey,
                    SummaryKey = def.SummaryKey,
                    ImpactType = def.ImpactType,
                    IsTeamBuff = true,
                    NormalGainPct = dpsNone > 0 ? (dpsNorm - dpsNone) / dpsNone : 0.0,
                    LingYunGainPct = dpsNone > 0 ? (dpsLy - dpsNone) / dpsNone : 0.0,
                    IsEquipped = iaSetup.TeamLingXiTier != InternalArtTier.None,
                    EquippedTier = iaSetup.TeamLingXiTier
                });
                continue;
            }

            var equippedSlot = iaSetup.EquippedSlots.FirstOrDefault(s =>
                string.Equals(s.ArtId, def.Id, StringComparison.OrdinalIgnoreCase) && s.Tier != InternalArtTier.None);

            var withoutArt = iaSetup.EquippedSlots
                .Where(s => !string.Equals(s.ArtId, def.Id, StringComparison.OrdinalIgnoreCase))
                .Select(s => s.Clone())
                .ToList();

            var withNormal = withoutArt.Select(s => s.Clone()).ToList();
            withNormal.Add(new InternalArtSlotSelection { ArtId = def.Id, Tier = InternalArtTier.Normal });

            var withLingYun = withoutArt.Select(s => s.Clone()).ToList();
            withLingYun.Add(new InternalArtSlotSelection { ArtId = def.Id, Tier = InternalArtTier.LingYun });

            double dpsWithout = Evaluate(info, enemy, iaSetup, traitSetup, withoutArt, iaSetup.TeamLingXiTier, traitSetup?.MajorTraitId, traitSetup?.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;
            double dpsNormal = Evaluate(info, enemy, iaSetup, traitSetup, withNormal, iaSetup.TeamLingXiTier, traitSetup?.MajorTraitId, traitSetup?.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;
            double dpsLingYun = Evaluate(info, enemy, iaSetup, traitSetup, withLingYun, iaSetup.TeamLingXiTier, traitSetup?.MajorTraitId, traitSetup?.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;

            rows.Add(new InternalArtRankingRow
            {
                Id = def.Id,
                LabelKey = def.LabelKey,
                ElementKey = def.ElementKey,
                SummaryKey = def.SummaryKey,
                ImpactType = def.ImpactType,
                IsTeamBuff = false,
                NormalGainPct = dpsWithout > 0 ? (dpsNormal - dpsWithout) / dpsWithout : 0.0,
                LingYunGainPct = dpsWithout > 0 ? (dpsLingYun - dpsWithout) / dpsWithout : 0.0,
                IsEquipped = equippedSlot != null,
                EquippedTier = equippedSlot?.Tier ?? InternalArtTier.None
            });
        }

        rows.Sort((a, b) => b.NormalGainPct.CompareTo(a.NormalGainPct));
        return rows;
    }

    public static (List<TraitRankingRow> MajorRanking, List<TraitRankingRow> MinorRanking) EvaluateTraitsRanking(
        AttributeCalculateInfo info,
        EnemyInfo enemy,
        InternalArtSetup? iaSetup,
        TraitSetup traitSetup,
        IReadOnlyList<InternalArtDefinition>? iaCatalogList,
        IReadOnlyList<TraitDefinition> traitCatalogList,
        bool includeDeltaInputs = true)
    {
        iaSetup?.EnsureSixSlots();
        traitSetup.EnsureSixSlots();
        var iaCatalog = iaCatalogList?.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var traitCatalog = traitCatalogList.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);

        var majorRows = new List<TraitRankingRow>();
        var minorRows = new List<TraitRankingRow>();

        double dpsCurrent = EvaluateCurrent(info, enemy, iaSetup, traitSetup, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;
        double dpsNoMajor = Evaluate(info, enemy, iaSetup, traitSetup, iaSetup?.EquippedSlots, iaSetup?.TeamLingXiTier ?? InternalArtTier.None, null, traitSetup.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;

        foreach (var def in traitCatalogList)
        {
            if (def.IsLocked)
            {
                continue;
            }

            if (def.Category == TraitCategory.Major)
            {
                double dpsWithMajor = Evaluate(info, enemy, iaSetup, traitSetup, iaSetup?.EquippedSlots, iaSetup?.TeamLingXiTier ?? InternalArtTier.None, def.Id, traitSetup.MinorTraitIds, iaCatalog, traitCatalog, includeDeltaInputs).ExpectedDps;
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
                    IsEquipped = string.Equals(traitSetup.MajorTraitId, def.Id, StringComparison.OrdinalIgnoreCase)
                });
            }
            else
            {
                if (!TraitUtility.IsTraitAvailableForClass(def, traitSetup.PlayerClass))
                {
                    continue;
                }

                bool isXueHeLocked = string.Equals(traitSetup.PlayerClass, "xuehe", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(def.Id, "minor_lieyanqiang", StringComparison.OrdinalIgnoreCase);
                bool isEquipped = isXueHeLocked || traitSetup.MinorTraitIds.Any(id => string.Equals(id, def.Id, StringComparison.OrdinalIgnoreCase));

                var withoutMinor = traitSetup.MinorTraitIds
                    .Where(id => !string.Equals(id, def.Id, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var withMinor = new List<string?>(withoutMinor) { def.Id };

                double dpsWithout = Evaluate(
                    info, enemy, iaSetup, traitSetup,
                    iaSetup?.EquippedSlots, iaSetup?.TeamLingXiTier ?? InternalArtTier.None,
                    traitSetup.MajorTraitId, withoutMinor,
                    iaCatalog, traitCatalog,
                    includeDeltaInputs: includeDeltaInputs,
                    candidateIncludeOwnClassAutoPassive: !isXueHeLocked).ExpectedDps;

                double dpsWith = Evaluate(
                    info, enemy, iaSetup, traitSetup,
                    iaSetup?.EquippedSlots, iaSetup?.TeamLingXiTier ?? InternalArtTier.None,
                    traitSetup.MajorTraitId, withMinor,
                    iaCatalog, traitCatalog,
                    includeDeltaInputs: includeDeltaInputs).ExpectedDps;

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
