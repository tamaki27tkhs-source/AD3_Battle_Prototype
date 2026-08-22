using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// Keeps a battle participant aligned to one valid grid cell.
    /// </summary>
    public sealed class BattleUnit : MonoBehaviour
    {
        public BattleGrid Grid { get; private set; }
        public GridCoordinate GridPosition { get; private set; }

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
