using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

namespace NshmCalculator.Shared;

/// <summary>
/// Lõi tính toán thuần cho hệ thống chọn 6 viên Nội Công PvE 2.1.2 (kèm Linh Vận & Linh Tê đồng đội).
/// - Hỗ trợ hoàn nguyên chỉ số Panel cho cả Phá Phủ (% Công bảng) và Hám Kim Khuyết (% & điểm Khắc Chế bảng).
/// - Chu Thiên Kim (+7.5% ở 2 Kim / +10% ở 3 Kim ST Chí Mạng) cộng đúng vào nền thực chiến khi không mang Quán Thiên Khung,
///   và tắt về 0 khi mang Quán Thiên Khung.
/// </summary>
public static class InternalArtUtility
{
    private const double DefaultRate1 = 468.0;
    private const double DefaultRate2 = 0.35;

    public static double GetMetalZhouTianCritDmgBonus(int metalTier) => metalTier switch
    {
        2 => 0.075,
        3 => 0.10,
        _ => 0.0
    };

    public static double GetMetalZhouTianCritRatePct(int metalTier) => metalTier switch
    {
        1 => 3.0,
        2 => 4.0,
        3 => 5.0,
        _ => 0.0
    };

    public static double CalculateCritToRestraintBonus(double effectiveCrit, double step, double perStep, double cap)
    {
        if (step <= 0 || perStep <= 0 || cap <= 0 || effectiveCrit <= 0)
        {
            return 0.0;
        }

        double steps = Math.Floor(effectiveCrit / step);
        return Math.Min(steps * perStep, cap);
    }

    public static AggregatedInternalArtEffects AggregateSlots(
        IEnumerable<InternalArtSlotSelection> slots,
        InternalArtTier teamLingXiTier,
        double skillTagShare,
        IReadOnlyDictionary<string, InternalArtDefinition> catalog)
    {
        var agg = new AggregatedInternalArtEffects();
        double safeShare = Math.Clamp(double.IsFinite(skillTagShare) ? skillTagShare : 0.487, 0.0, 1.0);
        var appliedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void ApplyEffect(InternalArtEffect fx)
        {
            double u = Math.Clamp(double.IsFinite(fx.DefaultUptime) ? fx.DefaultUptime : 1.0, 0.0, 1.0);
            agg.PanelAttackPct += fx.PanelAttackPct * u;
            agg.AttackFlat += fx.AttackFlat * u;
            agg.BreakDefenseFlat += fx.BreakDefenseFlat * u;
            agg.ElementalAttackFlat += fx.ElementalAttackFlat * u;
            agg.RestraintFlat += fx.RestraintFlat * u;
            agg.CritFlat += fx.CritFlat * u;
            agg.CritDmgBonusPct += fx.CritDmgBonusPct * u;

            if (fx.IsPanelRestraint)
            {
                agg.PanelRestraintPct += fx.RestraintPct * u;
            }
            else
            {
                agg.RestraintPct += fx.RestraintPct * u;
            }

            agg.PhysDmgBonusPct += fx.PhysDmgBonusPct * u;
            agg.EleDmgBonusPct += fx.EleDmgBonusPct * u;
            agg.SkillDmgBonusPct += fx.SkillGroupDmgBonusPct * safeShare * u;

            if (fx.ExtraProcDpsShare > 0 && fx.ExtraProcDpsShare < 0.99)
            {
                double effShare = fx.ExtraProcDpsShare * u;
                agg.ExtraProcGainSum += effShare / (1.0 - effShare);
            }

            if (fx.ExcludesMetalZhouTianCritDmg)
            {
                agg.ExcludesMetalZhouTianCritDmg = true;
            }

            if (fx.CritToRestraintStep > 0 && fx.CritToRestraintPerStep > 0 && fx.CritToRestraintCap > 0)
            {
                var rule = new CritToRestraintBonusRule(
                    fx.CritToRestraintStep,
                    fx.CritToRestraintPerStep,
                    fx.CritToRestraintCap,
                    u);
                if (fx.IsPanelRestraint)
                {
                    agg.PanelCritToRestraintRules.Add(rule);
                }
                else
                {
                    agg.CritToRestraintRules.Add(rule);
                }
            }
        }

        foreach (var slot in slots)
        {
            if (string.IsNullOrWhiteSpace(slot.ArtId) || slot.Tier == InternalArtTier.None)
            {
                continue;
            }
            if (!appliedIds.Add(slot.ArtId))
            {
                continue;
            }
            if (!catalog.TryGetValue(slot.ArtId, out var def) || def.IsTeamBuff)
            {
                continue;
            }

            var fx = slot.Tier == InternalArtTier.LingYun ? def.LingYun : def.Normal;
            ApplyEffect(fx);
        }

        if (teamLingXiTier != InternalArtTier.None && catalog.TryGetValue("lingxi", out var lingXi))
        {
            ApplyEffect(teamLingXiTier == InternalArtTier.LingYun ? lingXi.LingYun : lingXi.Normal);
        }

        return agg;
    }

    public static double EvaluateExpectedDps(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        InternalArtSetup setup,
        IEnumerable<InternalArtSlotSelection> candidateSlots,
        InternalArtTier candidateTeamLingXiTier,
        IReadOnlyDictionary<string, InternalArtDefinition> catalog,
        double rate1 = DefaultRate1,
        double rate2 = DefaultRate2)
    {
        return UnifiedCombatEngine.Evaluate(
            baseInfo,
            enemy,
            setup,
            baselineTraitSetup: null,
            candidateSlots,
            candidateTeamLingXiTier,
            candidateMajorTraitId: null,
            candidateMinorTraitIds: null,
            catalog,
            traitCatalog: null,
            includeDeltaInputs: false,
            applyMetalZhouTianCritDmg: setup.EquippedSlots.Any(s => !string.IsNullOrWhiteSpace(s.ArtId)) || candidateSlots.Any(s => !string.IsNullOrWhiteSpace(s.ArtId)),
            rate1: rate1,
            rate2: rate2).ExpectedDps;
    }

    public static double CompareSlotSets(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        InternalArtSetup setup,
        IEnumerable<InternalArtSlotSelection> candidateSlots,
        InternalArtTier candidateTeamLingXiTier,
        IReadOnlyDictionary<string, InternalArtDefinition> catalog)
    {
        double dpsA = EvaluateExpectedDps(baseInfo, enemy, setup, setup.EquippedSlots, setup.TeamLingXiTier, catalog);
        if (dpsA <= 0) return 0.0;
        double dpsB = EvaluateExpectedDps(baseInfo, enemy, setup, candidateSlots, candidateTeamLingXiTier, catalog);
        return (dpsB - dpsA) / dpsA;
    }

    public static List<InternalArtRankingRow> EvaluateAllInternalArtsRanking(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        InternalArtSetup setup,
        IReadOnlyList<InternalArtDefinition> catalogList)
    {
        return UnifiedCombatEngine.EvaluateInternalArtsRanking(
            baseInfo,
            enemy,
            setup,
            traitSetup: null,
            catalogList,
            traitCatalogList: null,
            includeDeltaInputs: false);
    }
}
