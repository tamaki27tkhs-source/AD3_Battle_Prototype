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
