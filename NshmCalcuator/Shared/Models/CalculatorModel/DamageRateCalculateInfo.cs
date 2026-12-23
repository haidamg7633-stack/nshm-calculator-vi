using System.ComponentModel.DataAnnotations;
using NshmCalculator.Shared.Models.BaseModel;

namespace NshmCalculator.Shared.Models.CalculatorModel;

/// <summary>
/// 增伤计算器计算数值
/// </summary>
public class DamageRateCalculateInfo : PlayerBaseInfo
{
    #region 新增数值

    /// <summary>
    /// 新增攻击力
    /// </summary>
    [Required]
    [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
    public int IncreaseAttack { get; set; }

    /// <summary>
    /// 新增克制
    /// </summary>
    [Required]
    [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
    public int IncreaseRestraint { get; set; }

    /// <summary>
    /// 新增属性攻击
    /// </summary>
    [Required]
    [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
    public int IncreaseElementAttack { get; set; }

    /// <summary>
    /// 新增破防
    /// </summary>
    [Required]
    [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
    public int IncreaseBreakDefense { get; set; }

    /// <summary>
    /// 新增命中
    /// </summary>
    [Required]
    [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
    public int IncreaseHit { get; set; }

    /// <summary>
    /// 新增会心
    /// </summary>
    [Required]
    [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
    public int IncreaseCriticalHits { get; set; }
    
    /// <summary>
    /// 新增气盾
    /// </summary>
    [Required]
    [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
    public int IncreaseBreakAirShield { get; set; }

    /// <summary>
    /// 新增会伤率
    /// </summary>
    [Required]
    [Range(0, 10, ErrorMessage = "Vui lòng nhập % Sát Thương Chí Mạng cộng thêm trong khoảng 0.0 - 10.0")]
    public double IncreaseCriticalRate { get; set; }

    #endregion

    public EnemyInfo? EnemyInfo { get; set; }

    public DateTime? CalculateTime { get; set; }

    public DamageRateCalculateInfo()
    {
        BaseAttack = 2500;
        BaseRestraint = 1000;
        BaseElementAttack = 1000;
        BaseBreakDefense = 1000;
        BaseHit = 500;
        BaseCriticalHits = 888;
        BaseCriticalRate = 188;
    }
}