using System;
using UnityEngine;

namespace AD3.Battle
{
    /// <summary>攻撃ごとに固定威力とAttackの参照率を設定する。</summary>
    [Serializable]
    public struct DamagePower
    {
        [SerializeField, Min(0)] private int basePower;
        [SerializeField, Range(0f, 1f)] private float attackScaling;

        public int BasePower => basePower;
        public float AttackScaling => Mathf.Clamp01(attackScaling);

        public DamagePower(int basePower, float attackScaling)
        {
            this.basePower = basePower;
            this.attackScaling = attackScaling;
        }
    }

    /// <summary>
    /// HITが確定した対象へのダメージを計算・適用する。勝敗判定やターン進行は担当しない。
    /// 同一イベントで複数対象へ適用する場合も、呼び出し側が全適用後に勝敗を判定できる。
    /// </summary>
    public static class DamageResolver
    {
        public static int CalculateDamage(BattleUnit attacker, BattleUnit target, DamagePower power)
        {
            return CalculateFinalDamage(attacker, target, power, 1f);
        }

        private static int CalculateFinalDamage(BattleUnit attacker, BattleUnit target, DamagePower power, float multiplier)
        {
            var attackContribution = power.AttackScaling > 0f ? attacker.Attack * power.AttackScaling : 0f;
            var adjustedDamage = (power.BasePower + attackContribution - target.EffectiveDefense) * multiplier;
            // 防御と固有補正を反映し終えてから、一度だけ切り捨てと最低1の保証を行う。
            return Mathf.Max(1, Mathf.FloorToInt(adjustedDamage));
        }

        public static int ApplyDamage(BattleUnit attacker, BattleUnit target, DamagePower power)
        {
            return target == null ? 0 : ApplyFinalDamage(target, CalculateDamage(attacker, target, power));
        }

        /// <summary>接触専用の固有能力補正を、ダメージの整数化前に適用する。</summary>
        internal static int ApplyContactDamage(BattleUnit attacker, BattleUnit target, DamagePower power)
        {
            if (target == null) return 0;

            var damage = CalculateFinalDamage(attacker, target, power, attacker.ContactDamageMultiplier);
            return ApplyFinalDamage(target, damage, "接触 / ");
        }

        private static int ApplyFinalDamage(BattleUnit target, int damage, string label = "")
        {
            var appliedDamage = target.Health.TakeDamage(damage);
            // 残りHPで減少量が制限された場合も、確定したダメージと区別して確認できるようにする。
            Debug.Log($"{label}Final Damage：{damage}（HP減少：{appliedDamage}）");
            return appliedDamage;
        }
    }
}
