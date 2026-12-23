using System.ComponentModel.DataAnnotations;

namespace NshmCalculator.Shared.Models.BaseModel
{
    /// <summary>
    /// 玩家基础面板
    /// </summary>
    public class PlayerBaseInfo
    {
        #region 玩家基础数值

        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseAttack { get; set; }

        /// <summary>
        /// 玩家基础克制
        /// </summary>
        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseRestraint { get; set; }

        /// <summary>
        /// 玩家基础属性（元素）攻击
        /// </summary>
        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseElementAttack { get; set; }

        /// <summary>
        /// 玩家基础破防
        /// </summary>
        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseBreakDefense { get; set; }

        /// <summary>
        /// 玩家基础命中
        /// </summary>
        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseHit { get; set; }

        /// <summary>
        /// 玩家基础会心
        /// </summary>
        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseCriticalHits { get; set; }

        /// <summary>
        /// 玩家基础会伤率
        /// </summary>
        [Required]
        [Range(0, 1000, ErrorMessage = "Vui lòng nhập % Sát Thương Chí Mạng trong khoảng 0.0 - 1000.0")]
        public double BaseCriticalRate { get; set; }

        /// <summary>
        /// 玩家周天会心率
        /// </summary>
        [Required]
        [Range(0, 100, ErrorMessage = "Vui lòng nhập % Chí Mạng Chu Thiên trong khoảng 0.0 - 100.0")]
        public double BaseZtCriticalHitsRate { get; set; }
        
        /// <summary>
        /// 玩家基础破盾
        /// </summary>
        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseBreakAirShield { get; set; }

        /// <summary>
        /// 玩家基础忽视元素抗
        /// </summary>
        [Required]
        [Range(0, 100000, ErrorMessage = "Vui lòng nhập số nguyên từ 0 đến 100000")]
        public int BaseIgnoreAntiElement { get; set; }

        #endregion

        /// <summary>
        /// 结果（百分比增伤）
        /// </summary>
        public double Result { get; set; }

        /// <summary>
        /// 实际命中率
        /// </summary>
        public double HitRate { get; set; }
    }
}