using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// Defines the playable battle area and creates a visible tile for each cell.
    /// </summary>
    public sealed class BattleGrid : MonoBehaviour
    {
        [SerializeField] private int columns = 5;
        [SerializeField] private int rows = 5;
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private float cellGap = 0.06f;
        [SerializeField] private Color cellColor = new Color(0.22f, 0.31f, 0.42f, 1f);
        [SerializeField] private Color alternateCellColor = new Color(0.28f, 0.39f, 0.51f, 1f);

        public int Columns => columns;
        public int Rows => rows;

        public void BuildVisuals()
        {
            ClearVisuals();

            for (var column = 0; column < columns; column++)
            {
                for (var row = 0; row < rows; row++)
                {
                    var cell = new GameObject($"Cell ({column}, {row})");
                    cell.transform.SetParent(transform, false);
                    cell.transform.localPosition = GetLocalPosition(new GridCoordinate(column, row));
                    cell.transform.localScale = Vector3.one * (cellSize - cellGap);

                    var renderer = cell.AddComponent<SpriteRenderer>();
                    renderer.sprite = CreateSquareSprite();
                    renderer.color = (column + row) % 2 == 0 ? cellColor : alternateCellColor;
                    renderer.sortingOrder = 0;
                }
            }
        }

        public bool Contains(GridCoordinate coordinate)
        {
            return coordinate.Column >= 0 && coordinate.Column < columns
                && coordinate.Row >= 0 && coordinate.Row < rows;
        }

        public Vector3 GetWorldPosition(GridCoordinate coordinate)
        {
            if (!Contains(coordinate))
            {
                throw new System.ArgumentOutOfRangeException(nameof(coordinate), "The coordinate must be inside the battle grid.");
            }

            return transform.TransformPoint(GetLocalPosition(coordinate));
        }

        private Vector3 GetLocalPosition(GridCoordinate coordinate)
        {
            var originX = -(columns - 1) * cellSize * 0.5f;
            var originY = -(rows - 1) * cellSize * 0.5f;
            return new Vector3(originX + coordinate.Column * cellSize, originY + coordinate.Row * cellSize, 0f);
        }

        private static Sprite CreateSquareSprite()
        {
            return Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        private void ClearVisuals()
        {
            for (var index = transform.childCount - 1; index >= 0; index--)
            {
                var child = transform.GetChild(index).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }
    }
}
