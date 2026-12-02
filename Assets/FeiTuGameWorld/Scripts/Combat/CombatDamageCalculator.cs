using BoxSouls;
using UnityEngine;

namespace FeiTuGameWorld.Combat
{
    /// <summary>
    /// 《废土中的正义》轻魂类统一伤害计算器。
    /// 绕开 BoxSouls.AttackDefenceTools.GetDamage 中的 Min(0, ...) 历史笔误，
    /// 确保攻击、防御与穿透（impale）按正确数学关系生效，且至少造成 1 点保底伤害、绝不出现负伤害回血。
    /// </summary>
    public static class CombatDamageCalculator
    {
        public static int CalculateDamage(CharacterStats attackerStats, CharacterStats defenderStats)
        {
            if (attackerStats == null || defenderStats == null)
            {
                return 0;
            }

            int baseAttackAfterDefence = Mathf.Max(0, attackerStats.attack - defenderStats.defence);
            int totalDamage = baseAttackAfterDefence + Mathf.Max(0, attackerStats.impale);
            return Mathf.Max(1, totalDamage);
        }
    }
}
