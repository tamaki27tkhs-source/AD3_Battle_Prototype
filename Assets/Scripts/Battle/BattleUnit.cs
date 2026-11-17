using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// 戦闘参加者のグリッド座標とシーン上の位置を同期する。
    /// ユニットがグリッド外に配置・移動されることを防ぐ。
    /// </summary>
    public sealed class BattleUnit : MonoBehaviour
    {
        [SerializeField] private BattleHealth health = new BattleHealth();
        [SerializeField, Min(0)] private int attack = 10;
        [SerializeField, Min(0)] private int defense = 10;
        [SerializeField, Min(1)] private int mobility = 10;
        private bool isGuarding;

        public int Attack => Mathf.Max(0, attack);
        public int Defense => Mathf.Max(0, defense);
        public int Mobility => Mathf.Max(1, mobility);
        public bool IsGuarding => isGuarding && !Health.IsKnockedOut;
        public int EffectiveDefense => IsGuarding ? Defense * 2 : Defense;

        /// <summary>天使固有能力による接触専用の倍率。基礎AttackやADVANCEの威力には影響しない。</summary>
        internal float ContactDamageMultiplier { get; set; } = 1f;

        /// <summary>通常グリッド移動の基礎間隔。能力補正はこのクランプの後で適用する。</summary>
        public float BaseMoveInterval => Mathf.Clamp(0.30f * (10f / Mobility), 0.18f, 0.45f);

        /// <summary>初期編成を作るときだけ仮ステータスと満タンのHPを設定する。</summary>
        internal void InitializePrototypeStats(int maxHP, int baseAttack, int baseDefense, int baseMobility)
        {
            attack = baseAttack;
            defense = baseDefense;
            mobility = baseMobility;
            isGuarding = false;
            health.Initialize(maxHP);
        }

        /// <summary>防御は本人にだけ適用し、重ねても倍率を増やさない。</summary>
        internal void SetGuarding(bool active)
        {
            isGuarding = active && !Health.IsKnockedOut;
        }

        /// <summary>交代やターンをまたいでも、このユニットに保持されるHPを取得する。</summary>
        public BattleHealth Health => health;

        private void Awake()
        {
            health.Reset();
        }

        /// <summary>
        /// このユニットが配置されているグリッドを取得する。
        /// </summary>
        public BattleGrid Grid { get; private set; }

        /// <summary>
        /// このユニットが現在存在するセル座標を取得する。
        /// </summary>
        public GridCoordinate GridPosition { get; private set; }

        /// <summary>
        /// 指定したグリッド内のセルへユニットを初期配置する。
        /// </summary>
        public void PlaceOnGrid(BattleGrid grid, GridCoordinate coordinate)
        {
            if (grid == null)
            {
                throw new System.ArgumentNullException(nameof(grid));
            }

            if (!grid.Contains(coordinate))
            {
                throw new System.ArgumentOutOfRangeException(nameof(coordinate), "Units can only be placed inside the battle grid.");
            }

            Grid = grid;
            GridPosition = coordinate;
            transform.position = grid.GetWorldPosition(coordinate);
        }

        /// <summary>
        /// 指定したセルへの移動を試みる。
        /// グリッド外の場合は位置を変更せず、falseを返す。
        /// </summary>
        public bool TryMoveTo(GridCoordinate coordinate)
        {
            if (Grid == null || !Grid.Contains(coordinate))
            {
                return false;
            }

            GridPosition = coordinate;
            transform.position = Grid.GetWorldPosition(coordinate);
            return true;
        }
    }
}
