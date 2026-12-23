using System.ComponentModel.DataAnnotations;
using NshmCalculator.Shared.Models.BaseModel;

namespace NshmCalculator.Shared.Models.CalculatorModel;

public class AttributeCalculateInfo : PlayerBaseInfo
{
    #region 玩家基础属性

    /// <summary>
    /// 克制百分比
    /// </summary>
    [Required]
    [Range(0, 100, ErrorMessage = "Vui lòng nhập % Khắc Chế trong khoảng 0.0 - 100.0")]
    public double BaseRestrainedRate { get; set; }

    #endregion

    #region 新增数值

    /// <summary>
    /// 新增攻击力
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseAttack { get; set; }

    /// <summary>
    /// 新增破防
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseBreakDefense { get; set; }

    /// <summary>
    /// 新增元素攻击
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseElementAttack { get; set; }

    /// <summary>
    /// 新增克制
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseRestraint { get; set; }

    /// <summary>
    /// 新增命中
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseHit { get; set; }

    /// <summary>
    /// 新增会心
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseCriticalHits { get; set; }

    /// <summary>
    /// 新增会伤率
    /// </summary>
    [Required]
    [Range(-100, 1000, ErrorMessage = "Vui lòng nhập % Sát Thương Chí Mạng cộng thêm trong khoảng -100.0 - 1000.0")]
    public double IncreaseCriticalRate { get; set; }

    /// <summary>
    /// 新增克制百分比
    /// </summary>
    [Required]
    [Range(-100, 100, ErrorMessage = "Vui lòng nhập % Khắc Chế cộng thêm trong khoảng -100.0 - 100.0")]
    public double IncreaseRestrainedRate { get; set; }


    /// <summary>
    /// 新增破盾值
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseBreakAirShield { get; set; }

    /// <summary>
    /// 新增忽视元素抗
    /// </summary>
    [Required]
    [Range(-100000, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ -100000 đến 100000")]
    public int IncreaseIgnoreAntiElement { get; set; }

    /// <summary>
    /// 玩家周天会心率
    /// </summary>
    [Required]
    [Range(-100, 100, ErrorMessage = "Vui lòng nhập % Chí Mạng Chu Thiên cộng thêm trong khoảng -100.0 - 100.0")]
    public double IncreaseZtCriticalHitsRate { get; set; }

    #endregion

    #region 计算结果

    /// <summary>
    /// 无首领加成的基础伤害
    /// </summary>
    public double BaseDamageFunValue { get; set; }

    /// <summary>
    /// 未会心伤害
    /// </summary>
    public double NonCriticalDamageFunValue { get; set; }

    /// <summary>
    /// 包含命中的伤害期望
    /// </summary>
    public double CriticalDamageFunValue { get; set; }

    /// <summary>
    /// 实际会心率
    /// </summary>
    public double CalCriticalRate { get; set; }

    /// <summary>
    /// 伤害期望提升百分比
    /// </summary>
    public double ImprovePercent { get; set; }

    /// <summary>
    /// 上次计算时间
    /// </summary>
    public DateTime? LastCalTime { get; set; }

    #endregion

    public AttributeCalculateInfo()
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