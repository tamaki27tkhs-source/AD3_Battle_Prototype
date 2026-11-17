using AD3.Battle.Command;
using AD3.Battle.Party;
using AD3.Battle.Turn;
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
            if (Object.FindAnyObjectByType<BattleGrid>() != null)
            {
                return;
            }

            var battleRoot = new GameObject("Battle Prototype");
            var grid = battleRoot.AddComponent<BattleGrid>();
            grid.BuildVisuals();

            var michael = CreateUnit("Michael", grid, new GridCoordinate(0, 0), new Color(0.22f, 0.72f, 1f, 1f), true);
            var raphael = CreateUnit("Raphael", grid, new GridCoordinate(0, 0), new Color(0.72f, 0.42f, 1f, 1f), true);
            var enemy = CreateUnit("Sea Serpent", grid, new GridCoordinate(4, 4), new Color(1f, 0.31f, 0.31f, 1f), false);
            // キャラクター差の検証用。正式バランスではない。
            michael.GetComponent<BattleUnit>().InitializePrototypeStats(maxHP: 120, baseAttack: 14, baseDefense: 13, baseMobility: 12);
            raphael.GetComponent<BattleUnit>().InitializePrototypeStats(maxHP: 100, baseAttack: 9, baseDefense: 10, baseMobility: 15);
            enemy.GetComponent<BattleUnit>().InitializePrototypeStats(maxHP: 150, baseAttack: 15, baseDefense: 10, baseMobility: 12);
            var denebState = michael.AddComponent<DenebAdvanceState>();

            var michaelMember = michael.AddComponent<PartyMember>();
            michaelMember.Initialize(
                "ミカエル",
                "はくちょう座",
                "デネブ",
                null,
                michael.GetComponent<BattleUnit>(),
                michael.GetComponent<PlayerGridMovement>(),
                denebState);

            var raphaelMember = raphael.AddComponent<PartyMember>();
            raphaelMember.Initialize(
                "ラファエル",
                "こと座",
                "ベガ",
                "テンポアップ",
                raphael.GetComponent<BattleUnit>(),
                raphael.GetComponent<PlayerGridMovement>(),
                null);

            // 基礎ステータスやADVANCEとは別に、固有能力の持ち主を指定する。
            michaelMember.BattleUnit.ContactDamageMultiplier = 1.5f;

            // 第5段階の検証用として、編成順はラファエル、ミカエル、初期グリッドメンバーはミカエルに設定する。
            var partyController = battleRoot.AddComponent<PartyController>();
            partyController.Initialize(new[] { raphaelMember, michaelMember }, michaelMember);

            // 陣営ターン、パーティ進行、コマンド選択を接続し、Planningから開始できるようにする。
            var commandController = battleRoot.AddComponent<CommandController>();
            var turnController = battleRoot.AddComponent<TurnController>();
            var partyTurnController = battleRoot.AddComponent<PartyTurnController>();
            var enemyTurnController = battleRoot.AddComponent<EnemyTurnController>();
            var waterCannonController = enemy.AddComponent<WaterCannonController>();
            var resultController = battleRoot.AddComponent<BattleResultController>();
            var hudController = battleRoot.AddComponent<BattleHUDController>();
            commandController.Initialize(enemy.GetComponent<BattleUnit>());
            commandController.SetBattleResultController(resultController);
            waterCannonController.Initialize(enemy.GetComponent<BattleUnit>());
            waterCannonController.SetBattleResultController(resultController);
            partyTurnController.Initialize(turnController, partyController, commandController, raphaelMember);
            enemyTurnController.Initialize(turnController, partyController, waterCannonController, commandController);
            turnController.Initialize(partyTurnController, enemyTurnController);
            resultController.Initialize(partyController, enemy.GetComponent<BattleUnit>(), turnController,
                partyTurnController, enemyTurnController, commandController);
            hudController.Initialize(partyController, enemy.GetComponent<BattleUnit>(), commandController);
        }

        private static GameObject CreateUnit(string unitName, BattleGrid grid, GridCoordinate startPosition, Color color, bool isControllable)
        {
            var unit = new GameObject(unitName);
            var renderer = unit.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            renderer.color = color;
            renderer.sortingOrder = 1;
            unit.transform.localScale = Vector3.one * 0.55f;

            var battleUnit = unit.AddComponent<BattleUnit>();
            battleUnit.PlaceOnGrid(grid, startPosition);

            if (isControllable)
            {
                unit.AddComponent<PlayerGridMovement>();
                CreateDirectionIndicator(unit.transform);
            }

            return unit;
        }

        private static void CreateDirectionIndicator(Transform playerTransform)
        {
            var indicator = new GameObject("Direction Indicator");
            indicator.transform.SetParent(playerTransform, false);
            indicator.transform.localPosition = Vector3.right * 0.33f;
            indicator.transform.localScale = new Vector3(0.18f, 0.32f, 1f);

            var renderer = indicator.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            renderer.color = Color.white;
            renderer.sortingOrder = 2;
        }
    }
}
