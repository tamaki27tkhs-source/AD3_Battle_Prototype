using System;
using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// ユニットごとに共有するHP状態。攻撃判定や勝敗判断から独立して扱う。
    /// </summary>
    [Serializable]
    public sealed class BattleHealth
    {
        // 正式バランスではなく、HPを含む戦闘ループの検証用初期値。
        [SerializeField, Min(1)] private int maxHP = 100;
        private int currentHP;

        public int MaxHP => Mathf.Max(1, maxHP);
        public int CurrentHP => Mathf.Clamp(currentHP, 0, MaxHP);
        public bool IsKnockedOut => CurrentHP == 0;

        internal void Initialize(int startingMaxHP)
        {
            maxHP = Mathf.Max(1, startingMaxHP);
            Reset();
        }

        /// <summary>戦闘開始時にだけ満タンへ戻す。交代やターン変更では呼ばない。</summary>
        public void Reset()
        {
            currentHP = MaxHP;
        }

        /// <summary>負のダメージによる意図しない回復と、HPの負数表示を防ぐ。</summary>
        public int TakeDamage(int damage)
        {
            var before = CurrentHP;
            currentHP = before - Mathf.Clamp(damage, 0, before);
            return before - currentHP;
        }

        /// <summary>生存中のHPだけを回復し、実際に増えた量を返す。蘇生には使わない。</summary>
        internal int Heal(int amount)
        {
            var before = CurrentHP;
            if (before == 0) return 0;

            currentHP = before + Mathf.Clamp(amount, 0, MaxHP - before);
            return currentHP - before;
        }
    }
}
