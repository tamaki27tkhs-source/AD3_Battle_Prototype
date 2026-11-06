using System.Collections.Generic;
using UnityEngine;

// バトル関連のクラスをまとめる名前空間。
namespace AD3.Battle
{
    /// <summary>
    /// 戦闘中にユニットが存在・移動できるグリッドの範囲と見た目を管理する。
    /// 初期プロトタイプでは5×5のグリッドを生成する。
    /// </summary>
    public sealed class BattleGrid : MonoBehaviour
    {
        // グリッドの大きさと、セルを視認しやすくするための表示設定。
        [SerializeField] private int columns = 5;
        [SerializeField] private int rows = 5;
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private float cellGap = 0.06f;

        // 隣接するセルを見分けやすくするために交互に使用する色。
        [SerializeField] private Color cellColor = new Color(0.22f, 0.31f, 0.42f, 1f);
        [SerializeField] private Color alternateCellColor = new Color(0.28f, 0.39f, 0.51f, 1f);

        // デネブ突進とEnemyの水砲で、攻撃の発生側を区別する検証用の色。
        [SerializeField] private Color allyAttackRangeColor = new Color(0.25f, 0.9f, 1f, 1f);
        [SerializeField] private Color enemyAttackRangeColor = new Color(1f, 0.25f, 0.25f, 1f);

        private SpriteRenderer[,] cellRenderers;
        private SpriteRenderer[,] halfRenderers;
        private Sprite squareSprite;
        private Sprite halfSprite;
        private Texture2D halfTexture;
        private readonly HashSet<GridCoordinate> allyRange = new HashSet<GridCoordinate>();
        private readonly HashSet<GridCoordinate> enemyRange = new HashSet<GridCoordinate>();

        /// <summary>
        /// グリッドの横方向のセル数を取得する。
        /// </summary>
        public int Columns => columns;

        /// <summary>
        /// グリッドの縦方向のセル数を取得する。
        /// </summary>
        public int Rows => rows;

        /// <summary>
        /// 現在のグリッド設定をもとに、各セルを視覚的に確認できるオブジェクトとして生成する。
        /// </summary>
        public void BuildVisuals()
        {
            ClearVisuals();
            if (squareSprite == null) squareSprite = CreateSquareSprite();
            if (halfSprite == null) CreateHalfSprite();
            cellRenderers = new SpriteRenderer[columns, rows];
            halfRenderers = new SpriteRenderer[columns, rows];

            // 座標と見た目が一対一に対応するよう、すべてのセルを個別に生成する。
            for (var column = 0; column < columns; column++)
            {
                for (var row = 0; row < rows; row++)
                {
                    var cell = new GameObject($"Cell ({column}, {row})");
                    cell.transform.SetParent(transform, false);
                    cell.transform.localPosition = GetLocalPosition(new GridCoordinate(column, row));
                    cell.transform.localScale = Vector3.one * (cellSize - cellGap);

                    var renderer = cell.AddComponent<SpriteRenderer>();
                    renderer.sprite = squareSprite;
                    renderer.sortingOrder = 0;
                    cellRenderers[column, row] = renderer;

                    // 重複時だけ赤地の左上半分に青を重ね、ユニットより奥に描く。
                    var half = new GameObject("Range Half");
                    half.transform.SetParent(cell.transform, false);
                    var halfRenderer = half.AddComponent<SpriteRenderer>();
                    halfRenderer.sprite = halfSprite;
                    halfRenderer.color = allyAttackRangeColor;
                    halfRenderers[column, row] = halfRenderer;
                }
            }
            RefreshAttackRanges();
        }

        /// <summary>
        /// 行動側から受け取った判定予定セルを表示する。範囲の計算やHIT処理は行動側が担当する。
        /// </summary>
        public void ShowAttackRange(IReadOnlyList<GridCoordinate> coordinates, bool isEnemyAttack)
        {
            var range = isEnemyAttack ? enemyRange : allyRange;
            range.Clear();
            foreach (var coordinate in coordinates)
            {
                if (Contains(coordinate)) range.Add(coordinate);
            }
            RefreshAttackRanges();
        }

        /// <summary>指定側の予告だけを解除し、もう一方の範囲は残す。</summary>
        public void ClearAttackRange(bool isEnemyAttack)
        {
            var range = isEnemyAttack ? enemyRange : allyRange;
            if (range.Count == 0) return;
            range.Clear();
            RefreshAttackRanges();
        }

        /// <summary>
        /// 行動終了や範囲変更時に、セルを通常表示へ戻す。
        /// </summary>
        public void ClearAttackRange()
        {
            allyRange.Clear();
            enemyRange.Clear();
            RefreshAttackRanges();
        }

        private void RefreshAttackRanges()
        {
            if (cellRenderers == null)
            {
                return;
            }

            for (var column = 0; column < cellRenderers.GetLength(0); column++)
            {
                for (var row = 0; row < cellRenderers.GetLength(1); row++)
                {
                    var renderer = cellRenderers[column, row];
                    if (renderer == null) continue;
                    var coordinate = new GridCoordinate(column, row);
                    var isAlly = allyRange.Contains(coordinate);
                    var isEnemy = enemyRange.Contains(coordinate);
                    var isOverlap = isAlly && isEnemy;
                    renderer.sortingOrder = isOverlap ? -1 : 0;
                    renderer.color = isEnemy ? enemyAttackRangeColor : isAlly ? allyAttackRangeColor
                        : (column + row) % 2 == 0 ? cellColor : alternateCellColor;
                    halfRenderers[column, row].enabled = isOverlap;
                }
            }
        }

        /// <summary>
        /// 指定した座標が、ユニットを配置・移動できるグリッド内にあるかを判定する。
        /// </summary>
        public bool Contains(GridCoordinate coordinate)
        {
            return coordinate.Column >= 0 && coordinate.Column < columns
                && coordinate.Row >= 0 && coordinate.Row < rows;
        }

        /// <summary>
        /// グリッド座標をシーン上のワールド座標へ変換する。
        /// グリッド外の座標をユニットへ適用しないため、範囲外の場合は例外を送出する。
        /// </summary>
        public Vector3 GetWorldPosition(GridCoordinate coordinate)
        {
            if (!Contains(coordinate))
            {
                throw new System.ArgumentOutOfRangeException(nameof(coordinate), "The coordinate must be inside the battle grid.");
            }

            return transform.TransformPoint(GetLocalPosition(coordinate));
        }

        // グリッドの中心がローカル座標の原点になるようにセルの位置を計算する。
        private Vector3 GetLocalPosition(GridCoordinate coordinate)
        {
            var originX = -(columns - 1) * cellSize * 0.5f;
            var originY = -(rows - 1) * cellSize * 0.5f;
            return new Vector3(originX + coordinate.Column * cellSize, originY + coordinate.Row * cellSize, 0f);
        }

        // セルとユニットの簡易表示に利用する、1×1の白いスプライトを生成する。
        private static Sprite CreateSquareSprite()
        {
            return Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        // 透明な右下から赤地を見せる。マスクは全セルで共有し、向きの変更時に作り直さない。
        private void CreateHalfSprite()
        {
            const int size = 64;
            halfTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (var row = 0; row < size; row++)
            for (var column = 0; column < size; column++)
                pixels[row * size + column] = new Color32(255, 255, 255,
                    (byte)(row > column ? 255 : row == column ? 128 : 0));
            halfTexture.SetPixels32(pixels);
            halfTexture.Apply();
            halfSprite = Sprite.Create(halfTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                size, 0, SpriteMeshType.FullRect);
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                Destroy(squareSprite);
                Destroy(halfSprite);
                Destroy(halfTexture);
            }
            else
            {
                DestroyImmediate(squareSprite);
                DestroyImmediate(halfSprite);
                DestroyImmediate(halfTexture);
            }
        }

        // 再生成時に古いセルが残らないよう、生成済みの子オブジェクトを削除する。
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
