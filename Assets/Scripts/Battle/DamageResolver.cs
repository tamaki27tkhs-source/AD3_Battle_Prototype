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
            var attackContribution = power.AttackScaling > 0f ? attacker.Attack * power.AttackScaling : 0f;
            var damage = power.BasePower + attackContribution - target.EffectiveDefense;
            // 攻撃力の寄与だけを先に丸めず、防御を差し引いた最終値を四捨五入する。
            return Mathf.Max(1, Mathf.FloorToInt(damage + 0.5f));
        }

        public static int ApplyDamage(BattleUnit attacker, BattleUnit target, DamagePower power)
        {
            return target == null ? 0 : target.Health.TakeDamage(CalculateDamage(attacker, target, power));
        }
    }
}
