namespace AD3.Battle
{
    /// <summary>
    /// HITが確定した対象へ固定ダメージを適用する。勝敗判定やターン進行は担当しない。
    /// 同一イベントで複数対象へ適用する場合も、呼び出し側が全適用後に勝敗を判定できる。
    /// </summary>
    public static class DamageResolver
    {
        public static int ApplyDamage(BattleUnit target, int damage)
        {
            return target == null ? 0 : target.Health.TakeDamage(damage);
        }
    }
}
