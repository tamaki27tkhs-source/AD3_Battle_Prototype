using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// サンプルシーンの開始時に、確認用の最小バトルプロトタイプを生成する。
    /// シーンを直接編集せずに、グリッドと初期ユニットの表示を確認できるようにする。
    /// </summary>
    public static class BattlePrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreatePrototype()
        {
            if (Object.FindFirstObjectByType<BattleGrid>() != null)
            {
                return;
            }

            var battleRoot = new GameObject("Battle Prototype");
            var grid = battleRoot.AddComponent<BattleGrid>();
            grid.BuildVisuals();

            CreateUnit("Player", grid, new GridCoordinate(0, 0), new Color(0.22f, 0.72f, 1f, 1f), true);
            CreateUnit("Enemy", grid, new GridCoordinate(4, 4), new Color(1f, 0.31f, 0.31f, 1f), false);

            // 第2段階のターン進行を、既存のグリッドとユニットに追加する。
            battleRoot.AddComponent<BattleTurnController>();
        }

        private static void CreateUnit(string unitName, BattleGrid grid, GridCoordinate startPosition, Color color, bool isPlayer)
        {
            var unit = new GameObject(unitName);
            var renderer = unit.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            renderer.color = color;
            renderer.sortingOrder = 1;
            unit.transform.localScale = Vector3.one * 0.55f;

            var battleUnit = unit.AddComponent<BattleUnit>();
            battleUnit.PlaceOnGrid(grid, startPosition);

            if (isPlayer)
            {
                unit.AddComponent<PlayerGridMovement>();
            }
        }
    }
}
