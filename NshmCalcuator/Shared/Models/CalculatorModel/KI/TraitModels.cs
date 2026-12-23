namespace NshmCalculator.Shared.Models.CalculatorModel.KI;

public enum TraitCategory
{
    Major = 0,
    Minor = 1
}

public class TraitDefinition
{
    public string Id { get; set; } = string.Empty;
    public string LabelKey { get; set; } = string.Empty;
    public string SourceKey { get; set; } = string.Empty;
    public string SummaryKey { get; set; } = string.Empty;
    public TraitCategory Category { get; set; }
    public string? OwnerClass { get; set; }

    /// <summary>True nếu là Nội Tại Nhỏ độc quyền chỉ môn phái OwnerClass mới mang được</summary>
    public bool ClassExclusive { get; set; }

    /// <summary>True nếu nội tại đang tạm khóa chờ xác thực cơ chế (không cho chọn và không đưa vào tính toán/xếp hạng)</summary>
    public bool IsLocked { get; set; }

    /// <summary>Mức độ xác thực số liệu: "verified_vng" | "upstream_ref" | "needs_confirm"</summary>
    public string VerificationLevel { get; set; } = "upstream_ref";

    /// <summary>
    /// Nhóm loại trừ trùng lặp chuyển hóa Ngũ Duy giữa Nội Tại Lớn và Nội Tại Nhỏ cùng phái
    /// (ví dụ Thực Tàn Nguyệt & Cô Hồng Ảnh cùng nhóm "suimeng_conv").
    /// </summary>
    public string? ConversionGroup { get; set; }

    /// <summary>True nếu chỉ số cơ bản đã hiển thị sẵn trên bảng nhân vật khi đang trang bị (phải hoàn nguyên khi so sánh)</summary>
    public bool IsPanel { get; set; }

    // --- Chỉ số cố định hoặc cộng vào bảng (Panel) ---
    public double PanelAttackFlat { get; set; }
    public double PanelAttackPct { get; set; }
    public double PanelBreakDefenseFlat { get; set; }
    public double PanelElementalFlat { get; set; }
    public double PanelElementalPct { get; set; }
    public double PanelRestraintFlat { get; set; }
    public double PanelRestraintPct { get; set; }
    public double PanelHitFlat { get; set; }
    public double PanelHitPct { get; set; }
    public double PanelCritFlat { get; set; }
    public double PanelCritPct { get; set; }
    public double PanelCritDmgPct { get; set; }
    public double PanelIgnoreEleFlat { get; set; }

    // --- Hệ số tuyến tính theo cấp Nội Tại (Level * Slope + Offset) ---
    public double LevelAttackSlope { get; set; }
    public double LevelAttackOffset { get; set; }
    public double LevelElementalSlope { get; set; }
    public double LevelElementalOffset { get; set; }
    public double LevelHitSlope { get; set; }
    public double LevelHitOffset { get; set; }
    public double LevelCritSlope { get; set; }
    public double LevelCritOffset { get; set; }

    // --- Hệ số chuyển hóa Ngũ Duy (Panel) ---
    public double AgilityToHitRatio { get; set; }
    public double AgilityToCritRatio { get; set; }
    public double AgilityToElementalRatio { get; set; }
    public double VitalityToAttackRatio { get; set; }
    public double VitalityToBreakDefenseRatio { get; set; }
    public double EnduranceToAttackRatio { get; set; }

    // --- Chỉ số kích hoạt trong chiến đấu (In-Combat) ---
    public double CombatAttackFlat { get; set; }
    public double CombatAttackPct { get; set; }
    public double CombatBreakDefenseFlat { get; set; }
    public double CombatRestraintFlat { get; set; }
    public double CombatRestraintPct { get; set; }
    public double CombatCritDmgPct { get; set; }
    public double CombatIgnoreEleFlat { get; set; }
    public double CombatEleDmgBonusPct { get; set; }
    public double CombatExtraDpsPct { get; set; }
    public double ExtraProcDpsShare { get; set; }
    public double DefaultUptime { get; set; } = 1.0;

    /// <summary>Cờ logic đặc thù (ví dụ: dan_yan, long_quan, lin_ji, lie_yan, jin_gu, re_song, qi_xiang, ju_ling)</summary>
    public string? SpecialMechanic { get; set; }
}

public class TraitConfig
{
    public string Version { get; set; } = "2.1.2";
    public long InternalVersion { get; set; } = 20261223003;
    public TraitDefinition[] Traits { get; set; } = [];
}

public class TraitSetup
{
    /// <summary>Môn phái hiện tại (suimeng, shenxiang, longyin, xuanji, jiuling, xuehe, tieyi, suwen)</summary>
    public string PlayerClass { get; set; } = "suimeng";

    /// <summary>Nội Tại Lớn (Đại Đặc Chất) đang mang (mặc định để trống để tránh trừ nhầm khi người dùng mới chưa cấu hình)</summary>
    public string? MajorTraitId { get; set; }

    /// <summary>6 ô Nội Tại Nhỏ đang mang (mặc định để trống hết)</summary>
    public List<string?> MinorTraitIds { get; set; } = CreateDefaultMinorSlots();

    /// <summary>Cấp kỹ năng / Nội Tại (mặc định 31 chuẩn 2.1.2 VNG)</summary>
    public int TraitLevel { get; set; } = 31;

    /// <summary>Thân Pháp trên bảng nhân vật (dùng cho Đại/Tiểu Nội Tại Thần Tương, Toái Mộng, Huyền Cơ)</summary>
    public int Agility { get; set; } = 600;

    /// <summary>Căn Cốt trên bảng nhân vật (dùng cho Đại/Tiểu Nội Tại Huyết Hà, Long Ngâm)</summary>
    public int Vitality { get; set; } = 300;

    /// <summary>Sức Bền trên bảng nhân vật (dùng cho Đại/Tiểu Nội Tại Cửu Linh)</summary>
    public int Endurance { get; set; } = 350;

    /// <summary>Đã mở Tiến Cấp Vô Câu (ảnh hưởng Kim Cổ Bác Đồ 30% & Rẽ Sóng Cưỡi Gió +20% cơ bản)</summary>
    public bool HasWuGouUpgrade { get; set; } = true;

    /// <summary>Là đệ tử Trạch Trạch Môn (Kỳ Tưởng Thiên Khai tăng thêm +1% Khắc Chế Thủ Lĩnh)</summary>
    public bool IsZhaiZhaiMenDisciple { get; set; }

    public static List<string?> CreateDefaultMinorSlots() =>
        [null, null, null, null, null, null];

    public void EnsureSixSlots()
    {
        MinorTraitIds ??= CreateDefaultMinorSlots();
        while (MinorTraitIds.Count < 6)
        {
            MinorTraitIds.Add(null);
        }
        if (MinorTraitIds.Count > 6)
        {
            MinorTraitIds = MinorTraitIds.Take(6).ToList();
        }
    }
}

public class AggregatedTraitEffects
{
    public double PanelAttackFlat { get; set; }
    public double PanelAttackPct { get; set; }
    public double PanelBreakDefenseFlat { get; set; }
    public double PanelElementalFlat { get; set; }
    public double PanelElementalPct { get; set; }
    public double PanelRestraintFlat { get; set; }
    public double PanelRestraintPct { get; set; }
    public double PanelHitFlat { get; set; }
    public double PanelHitPct { get; set; }
    public double PanelCritFlat { get; set; }
    public double PanelCritPct { get; set; }
    public double PanelCritDmgPct { get; set; }
    public double PanelIgnoreEleFlat { get; set; }

    public double CombatAttackFlat { get; set; }
    public double CombatAttackPct { get; set; }
    public double CombatBreakDefenseFlat { get; set; }
    public double CombatRestraintFlat { get; set; }
    public double CombatRestraintPct { get; set; }
    public double CombatCritDmgPct { get; set; }
    public double CombatIgnoreEleFlat { get; set; }
    public double CombatEleDmgBonusPct { get; set; }
    public double CombatExtraDpsPct { get; set; }
    public double ExtraProcGainSum { get; set; }
}

public class TraitRankingRow
{
    public string Id { get; set; } = string.Empty;
    public string LabelKey { get; set; } = string.Empty;
    public string SourceKey { get; set; } = string.Empty;
    public string SummaryKey { get; set; } = string.Empty;
    public TraitCategory Category { get; set; }
    public bool IsPanelReference { get; set; }
    public string VerificationLevel { get; set; } = "upstream_ref";
    public double GainPct { get; set; }
    public double DeltaVsEquippedPct { get; set; }
    public bool IsEquipped { get; set; }
}

public class TraitSwapDetail
{
    public double BeforeDps { get; set; }
    public double AfterDps { get; set; }
    public double DeltaPct { get; set; }
    public double AttackDelta { get; set; }
    public double BreakDefenseDelta { get; set; }
    public double ElementalDelta { get; set; }
    public double RestraintDelta { get; set; }
    public double RestraintPctDelta { get; set; }
    public double HitDelta { get; set; }
    public double CritDelta { get; set; }
    public double CritDmgPctDelta { get; set; }
    public double IgnoreEleDelta { get; set; }
    public double CombatExtraDpsPctDelta { get; set; }
}
