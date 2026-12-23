namespace NshmCalculator.Shared.Models.CalculatorModel.KI;

public enum InternalArtTier
{
    None = 0,
    Normal = 1,
    LingYun = 2
}

public enum InternalArtImpactType
{
    Panel = 0,
    InCombatStat = 1,
    InCombatDmgPct = 2,
    InCombatSkillGroup = 3,
    InCombatExtraProc = 4
}

public class InternalArtEffect
{
    public double PanelAttackPct { get; set; }
    public double AttackFlat { get; set; }
    public double BreakDefenseFlat { get; set; }
    public double ElementalAttackFlat { get; set; }
    public double RestraintFlat { get; set; }
    public double CritFlat { get; set; }
    public double CritDmgBonusPct { get; set; }
    public double RestraintPct { get; set; }
    public double PhysDmgBonusPct { get; set; }
    public double EleDmgBonusPct { get; set; }
    public double SkillGroupDmgBonusPct { get; set; }
    public double ExtraProcDpsShare { get; set; }
    public double DefaultUptime { get; set; } = 1.0;
    public bool ExcludesMetalZhouTianCritDmg { get; set; }
    public double CritToRestraintStep { get; set; }
    public double CritToRestraintPerStep { get; set; }
    public double CritToRestraintCap { get; set; }

    /// <summary>True nếu hiệu ứng Khắc Chế Thủ Lĩnh (cả % và điểm chuyển từ Chí Mạng, như Hám Kim Khuyết) cộng thẳng vào bảng nhân vật (Panel)</summary>
    public bool IsPanelRestraint { get; set; }
}

public class InternalArtDefinition
{
    public string Id { get; set; } = string.Empty;
    public string LabelKey { get; set; } = string.Empty;
    public string ElementKey { get; set; } = string.Empty;
    public string SummaryKey { get; set; } = string.Empty;
    public InternalArtImpactType ImpactType { get; set; }
    public bool IsTeamBuff { get; set; }
    public InternalArtEffect Normal { get; set; } = new();
    public InternalArtEffect LingYun { get; set; } = new();
}

public class InternalArtConfig
{
    public string Version { get; set; } = "2.1.2";
    public long InternalVersion { get; set; } = 20261223002;
    public InternalArtDefinition[] InternalArts { get; set; } = [];
}

public class InternalArtSlotSelection
{
    public string? ArtId { get; set; }
    public InternalArtTier Tier { get; set; } = InternalArtTier.Normal;

    public InternalArtSlotSelection Clone() => new()
    {
        ArtId = ArtId,
        Tier = Tier
    };
}

public class InternalArtSetup
{
    /// <summary>% Công Kích trên bảng nhân vật ngoài Phá Phủ (mặc định 11% = 0.11)</summary>
    public double BasePanelAttackPct { get; set; } = 0.11;

    /// <summary>Bậc Chu Thiên Kim hiện tại (0, 1, 2, 3) để xử lý loại trừ ST Chí Mạng của Quán Thiên Khung</summary>
    public int MetalZhouTianTier { get; set; } = 3;

    /// <summary>Tỉ trọng sát thương nhóm kỹ năng khớp nhãn (Diệt Trận / Điểm Danh Lô / Đoạn Kim Qua), mặc định 48.7%</summary>
    public double SkillTagShare { get; set; } = 0.487;

    /// <summary>6 ô Nội Công đang trang bị</summary>
    public List<InternalArtSlotSelection> EquippedSlots { get; set; } = CreateEmptySlots();

    /// <summary>Buff đồng đội Linh Tê (Không / Thường / Linh Vận)</summary>
    public InternalArtTier TeamLingXiTier { get; set; } = InternalArtTier.None;

    public static List<InternalArtSlotSelection> CreateEmptySlots() =>
        Enumerable.Range(0, 6).Select(_ => new InternalArtSlotSelection()).ToList();

    public void EnsureSixSlots()
    {
        EquippedSlots ??= CreateEmptySlots();
        while (EquippedSlots.Count < 6)
        {
            EquippedSlots.Add(new InternalArtSlotSelection());
        }
        if (EquippedSlots.Count > 6)
        {
            EquippedSlots = EquippedSlots.Take(6).ToList();
        }
    }
}

public sealed record CritToRestraintBonusRule(double Step, double PerStep, double Cap, double Uptime);

public class AggregatedInternalArtEffects
{
    public double PanelAttackPct { get; set; }
    public double PanelRestraintPct { get; set; }
    public double AttackFlat { get; set; }
    public double BreakDefenseFlat { get; set; }
    public double ElementalAttackFlat { get; set; }
    public double RestraintFlat { get; set; }
    public double CritFlat { get; set; }
    public double CritDmgBonusPct { get; set; }
    public double RestraintPct { get; set; }
    public double PhysDmgBonusPct { get; set; }
    public double EleDmgBonusPct { get; set; }
    public double SkillDmgBonusPct { get; set; }
    public double ExtraProcGainSum { get; set; }
    public bool ExcludesMetalZhouTianCritDmg { get; set; }
    public List<CritToRestraintBonusRule> PanelCritToRestraintRules { get; } = new();
    public List<CritToRestraintBonusRule> CritToRestraintRules { get; } = new();
}

public class InternalArtRankingRow
{
    public string Id { get; set; } = string.Empty;
    public string LabelKey { get; set; } = string.Empty;
    public string ElementKey { get; set; } = string.Empty;
    public string SummaryKey { get; set; } = string.Empty;
    public InternalArtImpactType ImpactType { get; set; }
    public bool IsTeamBuff { get; set; }
    public double NormalGainPct { get; set; }
    public double LingYunGainPct { get; set; }
    public bool IsEquipped { get; set; }
    public InternalArtTier EquippedTier { get; set; }
}
