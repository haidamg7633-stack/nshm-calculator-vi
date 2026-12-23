using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.CalculatorModel;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

namespace NshmCalculator.Shared;

/// <summary>
/// Lõi tính toán thuần cho hệ thống chọn 6 viên Nội Công PvE 2.1.2 (kèm Linh Vận & Linh Tê đồng đội).
/// Tách rõ: chỉ số Panel (hoàn nguyên % Công bảng cho Phá Phủ), tăng thương độc lập (Nhật Nguyệt / Liêu Dã),
/// tăng thương theo tỉ trọng kỹ năng nhãn (Diệt Trận / Điểm Danh Lô / Đoạn Kim Qua),
/// loại trừ ST Chí Mạng Chu Thiên Kim của Quán Thiên Khung và proc sát thương phụ SH / (1 - SH).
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
            agg.RestraintPct += fx.RestraintPct * u;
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
                agg.CritToRestraintRules.Add(new CritToRestraintBonusRule(
                    fx.CritToRestraintStep,
                    fx.CritToRestraintPerStep,
                    fx.CritToRestraintCap,
                    u));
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
                continue; // Chống cộng trùng 2 viên giống nhau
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

    /// <summary>
    /// Tính kỳ vọng sát thương PvE 2.1.2 cho một tổ hợp `candidateSlots` trên nền hồ sơ nhân vật hiện tại (`baseInfo`)
    /// vốn đang mang `setup.EquippedSlots` (để hoàn nguyên chính xác `%` Công bảng của Phá Phủ).
    /// </summary>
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
        var baselineAgg = AggregateSlots(setup.EquippedSlots, setup.TeamLingXiTier, setup.SkillTagShare, catalog);
        var candidateAgg = AggregateSlots(candidateSlots, candidateTeamLingXiTier, setup.SkillTagShare, catalog);

        double basePanelPct = Math.Max(setup.BasePanelAttackPct, -0.9);
        double currentPanelMult = Math.Max(1.0 + basePanelPct + baselineAgg.PanelAttackPct, 0.05);
        double candidatePanelMult = Math.Max(1.0 + basePanelPct + candidateAgg.PanelAttackPct, 0.05);

        // Hoàn nguyên Công Kích nền trước khi đổi trạng thái Phá Phủ (tránh nhân trùng)
        double unscaledAttack = baseInfo.BaseAttack / currentPanelMult;
        double effectiveAttack = unscaledAttack * candidatePanelMult + candidateAgg.AttackFlat * candidatePanelMult;

        int attackInt = (int)Math.Round(Math.Max(effectiveAttack, 0.0));
        int eleInt = (int)Math.Round(Math.Max(baseInfo.BaseElementAttack + candidateAgg.ElementalAttackFlat, 0.0));
        int breakDefInt = (int)Math.Round(Math.Max(baseInfo.BaseBreakDefense + candidateAgg.BreakDefenseFlat, 0.0));
        int critInt = (int)Math.Round(Math.Max(baseInfo.BaseCriticalHits + candidateAgg.CritFlat, 0.0));

        double critToRestraintFlat = 0.0;
        foreach (var rule in candidateAgg.CritToRestraintRules)
        {
            critToRestraintFlat += CalculateCritToRestraintBonus(critInt, rule.Step, rule.PerStep, rule.Cap) * rule.Uptime;
        }
        int restraintInt = (int)Math.Round(Math.Max(baseInfo.BaseRestraint + candidateAgg.RestraintFlat + critToRestraintFlat, 0.0));

        double baseDamage = CalculatorUtility.CalculateBaseDamageWithStreamBonuses(
            attackInt,
            restraintInt,
            eleInt,
            breakDefInt,
            rate1,
            rate2,
            0,
            baseInfo.BaseIgnoreAntiElement,
            enemy,
            candidateAgg.PhysDmgBonusPct,
            candidateAgg.EleDmgBonusPct);

        double totalRestraintPct = baseInfo.BaseRestrainedRate / 100.0 + candidateAgg.RestraintPct;
        double nonCritDamage = CalculatorUtility.CalculateNonCriticalDamageWithSkillBonus(
            baseDamage,
            totalRestraintPct,
            candidateAgg.SkillDmgBonusPct);

        // Xử lý loại trừ Sát Thương Chí Mạng Chu Thiên Kim khi mang Quán Thiên Khung
        double ztCritDmgPenalty = candidateAgg.ExcludesMetalZhouTianCritDmg
            ? GetMetalZhouTianCritDmgBonus(setup.MetalZhouTianTier)
            : 0.0;
        double critSubRate = Math.Max(
            (baseInfo.BaseCriticalRate - 100.0) / 100.0 + candidateAgg.CritDmgBonusPct - ztCritDmgPenalty,
            0.0);

        double expectedDamage = CalculatorUtility.CalculateCriticalDamage(
            nonCritDamage,
            baseInfo.BaseHit,
            critSubRate,
            critInt,
            baseInfo.BaseZtCriticalHitsRate / 100.0,
            enemy,
            out _);

        return expectedDamage * (1.0 + candidateAgg.ExtraProcGainSum);
    }

    /// <summary>
    /// So sánh % DPS thay đổi khi đổi từ bộ Nội Công hiện tại sang bộ Nội Công mới (hoặc thay 1 viên).
    /// </summary>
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

    /// <summary>
    /// Xếp hạng hiệu quả biên (% DPS) của từng viên trong 15 viên Nội Công 2.1.2 (Bản Thường & Linh Vận):
    /// - Nếu viên chưa trang bị: đo mức tăng khi lắp thêm viên đó vào bộ hiện tại.
    /// - Nếu viên đang trang bị: đo mức tăng của viên đó so với khi tháo ra.
    /// </summary>
    public static List<InternalArtRankingRow> EvaluateAllInternalArtsRanking(
        AttributeCalculateInfo baseInfo,
        EnemyInfo enemy,
        InternalArtSetup setup,
        IReadOnlyList<InternalArtDefinition> catalogList)
    {
        setup.EnsureSixSlots();
        var catalog = catalogList.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var rows = new List<InternalArtRankingRow>(catalogList.Count);

        foreach (var def in catalogList)
        {
            if (def.IsTeamBuff)
            {
                double baseWithout = EvaluateExpectedDps(baseInfo, enemy, setup, setup.EquippedSlots, InternalArtTier.None, catalog);
                double withNormal = EvaluateExpectedDps(baseInfo, enemy, setup, setup.EquippedSlots, InternalArtTier.Normal, catalog);
                double withLingYun = EvaluateExpectedDps(baseInfo, enemy, setup, setup.EquippedSlots, InternalArtTier.LingYun, catalog);

                rows.Add(new InternalArtRankingRow
                {
                    Id = def.Id,
                    LabelKey = def.LabelKey,
                    ElementKey = def.ElementKey,
                    SummaryKey = def.SummaryKey,
                    ImpactType = def.ImpactType,
                    IsTeamBuff = true,
                    NormalGainPct = baseWithout > 0 ? (withNormal - baseWithout) / baseWithout : 0.0,
                    LingYunGainPct = baseWithout > 0 ? (withLingYun - baseWithout) / baseWithout : 0.0,
                    IsEquipped = setup.TeamLingXiTier != InternalArtTier.None,
                    EquippedTier = setup.TeamLingXiTier
                });
                continue;
            }

            var equippedSlot = setup.EquippedSlots.FirstOrDefault(s =>
                string.Equals(s.ArtId, def.Id, StringComparison.OrdinalIgnoreCase) && s.Tier != InternalArtTier.None);

            var withoutArt = setup.EquippedSlots
                .Where(s => !string.Equals(s.ArtId, def.Id, StringComparison.OrdinalIgnoreCase))
                .Select(s => s.Clone())
                .ToList();

            var withNormalSlots = withoutArt.Select(s => s.Clone()).ToList();
            withNormalSlots.Add(new InternalArtSlotSelection { ArtId = def.Id, Tier = InternalArtTier.Normal });

            var withLingYunSlots = withoutArt.Select(s => s.Clone()).ToList();
            withLingYunSlots.Add(new InternalArtSlotSelection { ArtId = def.Id, Tier = InternalArtTier.LingYun });

            double dpsWithout = EvaluateExpectedDps(baseInfo, enemy, setup, withoutArt, setup.TeamLingXiTier, catalog);
            double dpsNormal = EvaluateExpectedDps(baseInfo, enemy, setup, withNormalSlots, setup.TeamLingXiTier, catalog);
            double dpsLingYun = EvaluateExpectedDps(baseInfo, enemy, setup, withLingYunSlots, setup.TeamLingXiTier, catalog);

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
}
