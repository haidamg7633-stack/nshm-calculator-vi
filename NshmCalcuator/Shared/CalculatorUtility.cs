using NshmCalculator.Shared.Models.BaseModel;
using NshmCalculator.Shared.Models.BaseModel.Enums;
using NshmCalculator.Shared.Models.CalculatorModel.KI;

namespace NshmCalculator.Shared;

public static class CalculatorUtility
{
    #region 2.1 主属性转化常数

    /// <summary>
    /// 1点气海/力量转换平均攻击（最小/最大攻 5:7 比例 → 14/3 ≈ 4.6667）
    /// </summary>
    public const double StrengthToAverageAttack = 14.0 / 3.0;

    /// <summary>
    /// 1点气海/力量转换破防
    /// </summary>
    public const double StrengthToBreakDefense = 2.0;

    /// <summary>
    /// 1点身法转换命中（5/6 ≈ 0.8333）
    /// </summary>
    public const double LightnessToHit = 5.0 / 6.0;

    /// <summary>
    /// 1点身法转换格挡（5/6 ≈ 0.8333，防御属性）
    /// </summary>
    public const double LightnessToBlock = 5.0 / 6.0;

    /// <summary>
    /// 1点身法转换会心
    /// </summary>
    public const double LightnessToCriticalHits = 1.6;

    /// <summary>
    /// 碎梦被动：1点身法额外转换会心（可选）
    /// </summary>
    public const double SuiMengLightnessExtraCrit = 0.6;

    /// <summary>
    /// 2.1 PvE 锁定防御穿透上限偏移为 0.0（满破防即 100% 穿透）
    /// </summary>
    public const double Pve21DefenseLimitRate = 0.0;

    #endregion

    /// <summary>
    /// 分离玩家/敌方基础面板后的计算增伤率方法
    /// </summary>
    /// <param name="baseInfo">玩家基础面板属性，必要参数</param>
    /// <param name="enemyInfo">敌方基础面板属性</param>
    /// <param name="attack">新增攻击</param>
    /// <param name="breakDefense">新增破防</param>
    /// <param name="elementAttack">新增元素攻击</param>
    /// <param name="restraint">新增首领克制数值</param>
    /// <param name="hit">新增命中</param>
    /// <param name="criticalHits">新增会心数值</param>
    /// <param name="criticalRate">新增会伤率</param>
    /// <param name="fixHitMode">命中限制模式</param>
    /// <param name="version">算法版本</param>
    /// <returns>返回元组，分别为提升百分比和命中率</returns>
    public static (double, double) CalculateIncreaseRate(PlayerBaseInfo baseInfo, EnemyInfo enemyInfo,
        double attack = 0, int breakDefense = 0, int elementAttack = 0, double restraint = 0, double hit = 0,
        double criticalHits = 0, double criticalRate = 0, bool fixHitMode = false,
        HitCalculateVersion version = HitCalculateVersion.Version13)
    {
        (double, double) rate = (0, 0); //分别为提升百分比和命中率

        int defenseSubBase = Math.Max(enemyInfo.Defense - baseInfo.BaseBreakDefense, 0); //由于破防超过防御部分无收益，故对破防数值进行预计算
        int defenseSubFull = Math.Max(enemyInfo.Defense - baseInfo.BaseBreakDefense - breakDefense, 0);

        double remainAirShield = CalculateRemainAirShield(baseInfo.BaseBreakAirShield, enemyInfo.AirShield);

        double critDiffBase = baseInfo.BaseCriticalHits - enemyInfo.AntiCriticalHits;
        double b1Denom = critDiffBase + 940.0;
        double b1 = b1Denom <= 0
            ? Math.Clamp(baseInfo.BaseZtCriticalHitsRate * 1.0 / 100.0, 0.0, 1.0)
            : Math.Clamp((115.0 * critDiffBase + 90.0) / b1Denom / 100.0 + baseInfo.BaseZtCriticalHitsRate * 1.0 / 100.0, 0.0, 1.0); //暴击百分比

        double b2 = CalculateHitRate(baseInfo.BaseHit, enemyInfo.Block, version, fixHitMode); //命中值

        double critDiffNew = critDiffBase + criticalHits;
        double b3Denom = critDiffNew + 940.0;
        double b3 = b3Denom <= 0
            ? Math.Clamp(baseInfo.BaseZtCriticalHitsRate * 1.0 / 100.0, 0.0, 1.0)
            : Math.Clamp((115.0 * critDiffNew + 90.0) / b3Denom / 100.0 + baseInfo.BaseZtCriticalHitsRate * 1.0 / 100.0, 0.0, 1.0); //新增后暴击百分比

        double b4 = CalculateHitRate(baseInfo.BaseHit + hit, enemyInfo.Block, version, fixHitMode); //新增后命中值
        double b5 = b4 - b2; //新增命中百分比

        double baseCritFactor = b2 * (1.0 + b1 * (baseInfo.BaseCriticalRate * 1.0 / 100.0 - 1.0)) + 0.5 - b2 / 2.0;
        double b6 = baseCritFactor <= 0
            ? 0.0
            : (b2 * (1.0 + b3 * (baseInfo.BaseCriticalRate * 1.0 / 100.0 - 1.0)) + 0.5 - b2 / 2.0) / baseCritFactor - 1.0; //暴击提升率

        double b7Denom = 2.0 * b2 * b1 * (baseInfo.BaseCriticalRate * 1.0 / 100.0 - 1.0) + b2 + 1.0;
        double b7 = b7Denom <= 0
            ? 0.0
            : (2.0 * b5 * b1 * (baseInfo.BaseCriticalRate * 1.0 / 100.0 - 1.0) + b5) / b7Denom; //中间值

        double b9 = (baseInfo.BaseAttack + baseInfo.BaseRestraint - remainAirShield - enemyInfo.AntiRestraint + 920.0) *
            2860.0 / (2860.0 + defenseSubBase) + baseInfo.BaseElementAttack - enemyInfo.AntiElementAttack; //等效元素攻击

        double b10 = b9 <= 0
            ? 0.0
            : ((attack + restraint) * 2860.0 / (2860.0 + defenseSubBase) + elementAttack) / b9; //新增攻击率

        double b12 = b9 <= 0
            ? 0.0
            : ((baseInfo.BaseAttack + baseInfo.BaseRestraint - remainAirShield - enemyInfo.AntiRestraint + 920.0) *
               2860.0 / (2860.0 + defenseSubFull) + baseInfo.BaseElementAttack - enemyInfo.AntiElementAttack) / b9 - 1.0; //破防收益率

        double b13 = baseCritFactor <= 0
            ? 0.0
            : (b2 * (1.0 + b1 * (baseInfo.BaseCriticalRate * 1.0 / 100.0 + criticalRate * 1.0 / 100.0 - 1.0)) + 0.5 - b2 / 2.0) / baseCritFactor - 1.0; //会伤收益率

        rate.Item1 = (b6 + 1.0) * (b7 + 1.0) * (1.0 + b10) * (1.0 + b12) * (1.0 + b13) - 1.0;
        rate.Item2 = fixHitMode ? Math.Clamp(b4, 0.0, 1.0) : Math.Max(b4, 0.0);

        return rate;
    }

    /// <summary>
    /// 计算每点提升的收益
    /// </summary>
    /// <param name="baseInfo">玩家面板</param>
    /// <param name="enemyInfo">敌方数据</param>
    /// <param name="deliveryData">投放数据，目前为定值</param>
    /// <param name="version">算法版本</param>
    /// <param name="includeSuiMengExtraCrit">是否计入碎梦身法额外 +0.6 会心被动</param>
    /// <returns>攻击克制,属性攻击,破防,命中,会心,会伤,气海,身法</returns>
    public static KiEarningRate CalculatePerGains(PlayerBaseInfo baseInfo, EnemyInfo enemyInfo,
        DeliveryData deliveryData, HitCalculateVersion version = HitCalculateVersion.Version11,
        bool includeSuiMengExtraCrit = false)
    {
        KiEarningRate rate = new KiEarningRate
        {
            AttackAndRestraint =
                CalculateIncreaseRate(baseInfo, enemyInfo, attack: deliveryData.Attack + deliveryData.Restraint).Item1 /
                (deliveryData.Attack + deliveryData.Restraint),
            ElementAttack =
                CalculateIncreaseRate(baseInfo, enemyInfo, elementAttack: deliveryData.ElementAttack).Item1 /
                deliveryData.ElementAttack,
            BreakDefense = CalculateIncreaseRate(baseInfo, enemyInfo, breakDefense: deliveryData.BreakDefense).Item1 /
                           deliveryData.BreakDefense,
            Hit = CalculateIncreaseRate(baseInfo, enemyInfo, hit: deliveryData.Hit, fixHitMode: true, version: version)
                      .Item1 /
                  deliveryData.Hit,
            CriticalHits =
                CalculateIncreaseRate(baseInfo, enemyInfo, criticalHits: deliveryData.CriticalHits, version: version)
                    .Item1 /
                deliveryData.CriticalHits,
            CriticalRate = CalculateIncreaseRate(baseInfo, enemyInfo, criticalRate: deliveryData.CriticalRate).Item1 /
                           deliveryData.CriticalRate
        };

        double lightnessCritCoe = LightnessToCriticalHits + (includeSuiMengExtraCrit ? SuiMengLightnessExtraCrit : 0.0);
        rate.Strength = rate.AttackAndRestraint * StrengthToAverageAttack + rate.BreakDefense * StrengthToBreakDefense;
        rate.Lightness = rate.Hit * LightnessToHit + rate.CriticalHits * lightnessCritCoe;

        return rate;
    }

    /// <summary>
    /// 获取无首领加成的伤害（1.x 旧版兼容）
    /// </summary>
    public static double CalculateBaseDamage(int attackOfPlayer, int restraintNum, int elementAttackOfPlayer,
        int breakDefenseOfPlayer, int defenseOfMonster, int resistOfMonster, double rate1, double rate2,
        int breakAirShieldOfPlayer = 0, int airShieldOfMonster = 0, bool airShieldEnable = false,
        int enemyAntiElement = 0)
    {
        double remainAirShield =
            airShieldEnable ? CalculateRemainAirShield(breakAirShieldOfPlayer, airShieldOfMonster) : 0.0;
        int safeAntiElement = Math.Max(enemyAntiElement, 0);
        double resistanceRemission = safeAntiElement * 1.0 / (safeAntiElement + 530.0); //敌方元素抗性减免
        int remainDefense = Math.Max(defenseOfMonster - breakDefenseOfPlayer, 0);

        double defenseRemission = remainDefense * 1.0 / (remainDefense + 2860.0); //防御减免

        double baseDamage =
            ((rate1 + rate2 * (attackOfPlayer - remainAirShield + restraintNum - resistOfMonster)) *
                (1.0 - defenseRemission) + rate2 * elementAttackOfPlayer * (1.0 - resistanceRemission)); //无首领克制加成的伤害

        return baseDamage;
    }

    /// <summary>
    /// 获取无首领加成的伤害（2.1 PvE 适用）
    /// </summary>
    public static double CalculateBaseDamage(int attack, int restraintNum, int elementAttack, int breakDefense,
        double rate1, double rate2, int breakAirShield, int ignoreAntiElement, EnemyInfo enemyInfo)
    {
        return CalculateBaseDamageWithStreamBonuses(
            attack, restraintNum, elementAttack, breakDefense,
            rate1, rate2, breakAirShield, ignoreAntiElement, enemyInfo,
            physDmgBonusPct: 0.0, eleDmgBonusPct: 0.0);
    }

    /// <summary>
    /// Tính sát thương cơ sở 2 luồng PvE 2.1 có hỗ trợ hệ số tăng thương độc lập theo từng luồng
    /// (Nội/Ngoại & Nguyên Tố, dùng cho Nội Công như Nhật Nguyệt Lưỡng Nghi, Liêu Dã).
    /// </summary>
    public static double CalculateBaseDamageWithStreamBonuses(
        int attack, int restraintNum, int elementAttack, int breakDefense,
        double rate1, double rate2, int breakAirShield, int ignoreAntiElement, EnemyInfo enemyInfo,
        double physDmgBonusPct, double eleDmgBonusPct)
    {
        double remainAirShield = CalculateRemainAirShield(breakAirShield, enemyInfo.AirShield);
        double elementPenetration = CalculateElementalPenetration(ignoreAntiElement, enemyInfo.AntiElementAttack, enemyInfo.AntiElementCoe);
        double defensePenetration = CalculateDefensePenetration(breakDefense, enemyInfo.Defense, enemyInfo.DefenseCoe);

        double effectiveAttack = Math.Max(attack, 0) - remainAirShield + Math.Max(restraintNum, 0) - Math.Max(enemyInfo.AntiRestraint, 0);
        double physicalDamage = Math.Max(rate1 + rate2 * effectiveAttack, 0.0) * defensePenetration * Math.Max(1.0 + physDmgBonusPct, 0.0);
        double elementalDamage = Math.Max(elementAttack, 0) * rate2 * elementPenetration * Math.Max(1.0 + eleDmgBonusPct, 0.0);
        double baseDamage = physicalDamage + elementalDamage;

        return Math.Max(baseDamage, 0.0);
    }

    /// <summary>获取未会心伤害</summary>
    /// <param name="baseDamage">无首领克制的伤害</param>
    /// <param name="restrainedRate">首领克制百分比</param>
    public static double CalculateNonCriticalDamage(double baseDamage, double restrainedRate)
    {
        return CalculateNonCriticalDamageWithSkillBonus(baseDamage, restrainedRate, skillDmgBonusPct: 0.0);
    }

    /// <summary>
    /// Tính sát thương không Chí Mạng có nhân độc lập hệ số Tăng Thương Kỹ Năng (cho Diệt Trận / Điểm Danh Lô / Đoạn Kim Qua).
    /// </summary>
    public static double CalculateNonCriticalDamageWithSkillBonus(double baseDamage, double restrainedRate, double skillDmgBonusPct)
    {
        return Math.Max(baseDamage, 0.0) * Math.Max(1.0 + restrainedRate, 0.0) * Math.Max(1.0 + skillDmgBonusPct, 0.0);
    }

    /// <summary>
    /// 获取会心伤害（1.x 旧版兼容）
    /// </summary>
    public static double CalculateCriticalDamage(double nonCriticalDamage, int hitNum, int blockOfMonster,
        double criticalSubRate, int criticalHit, int criticalDefenseOfMonster, double extraCriticalRate,
        out double calCriticalRate, HitCalculateVersion version = HitCalculateVersion.Version11)
    {
        double hitRateOfPlayer = Math.Clamp(CalculateHitRate(hitNum, blockOfMonster, version, true), 0.0, 1.0); //玩家对敌方命中率

        int remainCritical = criticalHit - criticalDefenseOfMonster; //剩余会心
        double denominator = remainCritical + 940.0;
        double criticalRate = denominator <= 0
            ? Math.Clamp(extraCriticalRate, 0.0, 1.0)
            : Math.Clamp((115.0 * remainCritical + 90.0) / denominator / 100.0 + extraCriticalRate, 0.0, 1.0); //会心率
        calCriticalRate = criticalRate;
        double criticalDamage = nonCriticalDamage * hitRateOfPlayer * (1.0 + criticalSubRate * criticalRate) +
                                0.5 * nonCriticalDamage * (1.0 - hitRateOfPlayer); //会心伤害【未计算技能倍数】

        return criticalDamage;
    }

    /// <summary>
    /// 2.1 PvE 通用的会心伤害期望计算方法
    /// </summary>
    public static double CalculateCriticalDamage(double nonCriticalDamage, int hitNum, double criticalSubRate,
        int criticalHit, double extraCriticalRate, EnemyInfo enemy, out double calCriticalRate)
    {
        double hitRateOfPlayer = CalculateHitRate(hitNum, enemy.Block, enemy.FullHitCoe); //玩家对敌方命中率 [0, 1]
        double criticalRate = CalculateCriticalRate(criticalHit, extraCriticalRate, enemy); //命中时实际会心率 [0, 1]
        calCriticalRate = criticalRate;

        double safeNonCrit = Math.Max(nonCriticalDamage, 0.0);
        double safeCritSubRate = Math.Max(criticalSubRate, 0.0);
        double criticalDamage = safeNonCrit * hitRateOfPlayer * (1.0 + safeCritSubRate * criticalRate) +
                                0.5 * safeNonCrit * (1.0 - hitRateOfPlayer); //会心伤害【未计算技能倍数】

        return Math.Max(criticalDamage, 0.0);
    }

    /// <summary>
    /// 计算纯会心期望伤害（满命中基准，用于独立评估会心收益）
    /// </summary>
    public static double CalculateCriticalDamageWithNonHit(double nonCriticalDamage, double criticalHit, double subCriticalDamageRate,
        double oldCriticalHit, double extraCriticalRate, EnemyInfo enemy)
    {
        double safeNonCrit = Math.Max(nonCriticalDamage, 0.0);
        double safeSubCritRate = Math.Max(subCriticalDamageRate, 0.0);
        double newCriticalHitRate = CalculateCriticalRate(criticalHit, extraCriticalRate * 1.0 / 100.0, enemy);

        return safeNonCrit * (1.0 + safeSubCritRate * newCriticalHitRate);
    }

    #region 特定数值计算方法

    /// <summary>
    /// 2.1 PvE 防御减免率（锁定 DefenseLimitRate = 0.0）
    /// </summary>
    public static double CalculateDefenseRemission(int breakDefense, int targetDefense, int defenseCoe)
    {
        int safeBreak = Math.Max(breakDefense, 0);
        int safeDefense = Math.Max(targetDefense, 0);
        int remainDefense = Math.Max(safeDefense - safeBreak, 0);
        if (remainDefense == 0)
        {
            return Pve21DefenseLimitRate;
        }

        double denominator = remainDefense + Math.Max(defenseCoe, 0);
        if (denominator <= 0)
        {
            return 0.0;
        }

        return Math.Clamp(remainDefense * 1.0 / denominator + Pve21DefenseLimitRate, 0.0, 1.0);
    }

    /// <summary>
    /// 2.1 PvE 防御穿透率（1 - 防御减免率；满破防时严格等于 1.0）
    /// </summary>
    public static double CalculateDefensePenetration(int breakDefense, int targetDefense, int defenseCoe)
    {
        return Math.Clamp(1.0 - CalculateDefenseRemission(breakDefense, targetDefense, defenseCoe), 0.0, 1.0);
    }

    /// <summary>
    /// 2.1 PvE 元素抗性减免率（先截断剩余元素抗 >= 0，杜绝除 0 与符号翻转）
    /// </summary>
    public static double CalculateElementalResistanceRemission(int ignoreAntiElement, int targetAntiElement, int antiElementCoe)
    {
        int safeIgnore = Math.Max(ignoreAntiElement, 0);
        int safeAntiElement = Math.Max(targetAntiElement, 0);
        int remainAntiElement = Math.Max(safeAntiElement - safeIgnore, 0);
        if (remainAntiElement == 0)
        {
            return 0.0;
        }

        double denominator = remainAntiElement + Math.Max(antiElementCoe, 0);
        if (denominator <= 0)
        {
            return 0.0;
        }

        return Math.Clamp(remainAntiElement * 1.0 / denominator, 0.0, 1.0);
    }

    /// <summary>
    /// 2.1 PvE 元素穿透率（1 - 元素抗性减免率；满忽视时严格等于 1.0）
    /// </summary>
    public static double CalculateElementalPenetration(int ignoreAntiElement, int targetAntiElement, int antiElementCoe)
    {
        return Math.Clamp(1.0 - CalculateElementalResistanceRemission(ignoreAntiElement, targetAntiElement, antiElementCoe), 0.0, 1.0);
    }

    /// <summary>
    /// 2.1 PvE 命中时会心率（CritRateOnHit），严格限幅 [0, 1]
    /// </summary>
    public static double CalculateCriticalRate(double criticalHit, double extraCriticalRate, EnemyInfo enemy)
    {
        double safeCrit = Math.Max(criticalHit, 0.0);
        int safeAntiCrit = Math.Max(enemy.AntiCriticalHits, 0);
        double remainCritical = Math.Max(safeCrit - safeAntiCrit, 0.0);
        double denominator = remainCritical + Math.Max(enemy.CriticalHitRightCoe, 0);
        double baseRate = denominator <= 0
            ? 0.0
            : Math.Max((115.0 * remainCritical - enemy.CriticalHitLeftCoe) / denominator / 100.0, 0.0);

        return Math.Clamp(baseRate + extraCriticalRate, 0.0, 1.0);
    }

    /// <summary>
    /// 2.1 PvE 综合会心率（CritRateOverall = HitRate * CritRateOnHit），严格限幅 [0, 1]
    /// </summary>
    public static double CalculateOverallCriticalRate(double hit, double criticalHit, double extraCriticalRate, EnemyInfo enemy)
    {
        double hitRate = CalculateHitRate(hit, enemy.Block, enemy.FullHitCoe);
        double critRateOnHit = CalculateCriticalRate(criticalHit, extraCriticalRate, enemy);
        return Math.Clamp(hitRate * critRateOnHit, 0.0, 1.0);
    }

    /// <summary>
    /// 计算命中率（1.x 旧版兼容）
    /// </summary>
    public static double CalculateHitRate(double fullHit, int block, HitCalculateVersion versionEnum, bool fixMode)
    {
        double safeHit = Math.Max(fullHit, 0.0);
        int safeBlock = Math.Max(block, 0);
        double rate = 0.0;
        switch (versionEnum)
        {
            case HitCalculateVersion.Version11:
                rate = (95.0 + 143.0 * safeHit / (safeHit + 713.0) - 143.0 * safeBlock / (safeBlock + 713.0)) / 100.0;
                break;
            case HitCalculateVersion.Version13:
                double denom = safeHit - safeBlock + 3640.0;
                rate = denom <= 0 ? 0.0 : (95.0 + 141.9 * (safeHit - safeBlock) / denom) / 100.0;
                break;
        }

        return fixMode ? Math.Clamp(rate, 0.0, 1.0) : Math.Max(rate, 0.0);
    }

    /// <summary>
    /// 2.1 PvE 通用命中率计算方法，防护分母 <= 0 并严格限幅 [0, 1]
    /// </summary>
    public static double CalculateHitRate(double hit, int block, int hitCoe)
    {
        double safeHit = Math.Max(hit, 0.0);
        int safeBlock = Math.Max(block, 0);
        int safeHitCoe = Math.Max(hitCoe, 0);
        double delta = safeHit - safeBlock;
        double denominator = delta + safeHitCoe;
        if (denominator <= 0)
        {
            return 0.0;
        }

        double rate = (95.0 + 143.0 * delta / denominator) / 100.0;
        return Math.Clamp(rate, 0.0, 1.0);
    }

    /// <summary>
    /// 剩余气盾计算方法（敌方气盾 <= 0 时直接返回 0，不扣除任何攻击）
    /// </summary>
    public static double CalculateRemainAirShield(int breakAirShieldOfPlayer, int airShieldOfMonster)
    {
        if (airShieldOfMonster <= 0)
        {
            return 0.0;
        }

        int safeBreak = Math.Max(breakAirShieldOfPlayer, 0);
        return safeBreak >= airShieldOfMonster
            ? 0.0
            : safeBreak * 1.0 <= airShieldOfMonster * 1.0 / 3.0
                ? airShieldOfMonster - 2.0 * safeBreak
                : 0.5 * (airShieldOfMonster - safeBreak);
    }

    #endregion
}
