using AD3.Battle.Turn;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// プレイヤーターン中のコマンド選択、実行、完了通知を管理する。
    /// 各コマンド固有の処理は対応するControllerへ委譲する。
    /// </summary>
    public sealed class CommandController : MonoBehaviour
    {
        [SerializeField, Min(0.01f)]
        private float enemyMoveInterval = 0.45f;

        private readonly ActionController actionController = new ActionController();
        private readonly AdvanceController advanceController = new AdvanceController();
        private readonly GuardController guardController = new GuardController();
        private readonly ItemController itemController = new ItemController();

        private TurnController turnController;
        private PlayerGridMovement playerGridMovement;
        private DenebAdvanceState denebState;
        private CommandData currentCommand;

        /// <summary>
        /// 選択中のコマンドデータを取得する。選択前はnullになる。
        /// </summary>
        public CommandData CurrentCommand => currentCommand;

        /// <summary>
        /// 検証用にInspectorから調整できる、敵の1セル移動ごとの最短時間を取得する。
        /// 将来は機動力に基づく値へ置き換えることを想定している。
        /// </summary>
        public float EnemyMoveInterval => enemyMoveInterval;

        /// <summary>
        /// コマンド完了を通知するターン管理と、ACTIONで利用するユニット参照を設定する。
        /// </summary>
        public void Initialize(
            TurnController controller,
            PlayerGridMovement movement,
            BattleUnit playerUnit,
            BattleUnit enemyUnit,
            DenebAdvanceState state)
        {
            turnController = controller;
            playerGridMovement = movement;
            denebState = state;
            actionController.Initialize(movement, playerUnit, enemyUnit, state);
            advanceController.Initialize(state, movement);
        }

        /// <summary>
        /// 新しいプレイヤーターンでコマンド選択を受け付ける状態に戻す。
        /// コマンド選択中はグリッド移動を受け付けない。
        /// </summary>
        public void BeginSelection()
        {
            currentCommand = null;
            SetMovementInputEnabled(false);
        }

        /// <summary>
        /// コマンド選択中は常にプレイヤーのグリッド移動入力を停止する。
        /// ACTION中の入力許可はActionControllerが管理する。
        /// </summary>
        public void SetMovementInputEnabled(bool isEnabled)
        {
            playerGridMovement.SetMovementInputEnabled(isEnabled);
        }

        private void Update()
        {
            actionController.UpdateAction(enemyMoveInterval);
        }

        private void SelectCommand(CommandType type)
        {
            if (currentCommand != null)
            {
                return;
            }

            currentCommand = new CommandData(type);
            Debug.Log($"{GetCommandName(type)}は選択待ちです。");
            ExecuteCurrentCommand();
        }

        private void ExecuteCurrentCommand()
        {
            switch (currentCommand.Type)
            {
                case CommandType.Action:
                    actionController.Execute(currentCommand, enemyMoveInterval);
                    break;
                case CommandType.Advance:
                    advanceController.Execute(currentCommand);
                    break;
                case CommandType.Guard:
                    guardController.Execute(currentCommand);
                    break;
                case CommandType.Item:
                    itemController.Execute(currentCommand);
                    break;
            }
        }

        private void FinishCurrentCommand()
        {
            if (currentCommand == null || currentCommand.State != CommandState.Executing)
            {
                return;
            }

            switch (currentCommand.Type)
            {
                case CommandType.Action:
                    actionController.Finish(currentCommand);
                    break;
                case CommandType.Advance:
                    return;
                case CommandType.Guard:
                    guardController.Finish(currentCommand);
                    break;
                case CommandType.Item:
                    itemController.Finish(currentCommand);
                    break;
            }

            if (currentCommand.State == CommandState.Finished)
            {
                turnController.EndPlayerTurn();
            }
        }

        // プロトタイプの選択・状態・突進可否を確認するための最小限の表示を行う。
        private void OnGUI()
        {
            if (turnController == null || turnController.CurrentTurn != TurnSide.Player)
            {
                return;
            }

            GUI.Box(new Rect(16f, 104f, 250f, 210f), "コマンド確認");

            if (currentCommand == null)
            {
                GUI.Label(new Rect(30f, 128f, 220f, 20f), "状態：Waiting");
                GUI.Label(new Rect(30f, 150f, 220f, 20f), advanceController.CurrentAdvanceStatus.DisplayText);
                DrawCommandButtons();
                return;
            }

            GUI.Label(new Rect(30f, 132f, 220f, 24f), $"選択：{GetCommandName(currentCommand.Type)}");
            GUI.Label(new Rect(30f, 156f, 220f, 24f), $"状態：{currentCommand.State}");

            if (currentCommand.Type == CommandType.Advance)
            {
                DrawAdvanceSelection();
                return;
            }

            if (currentCommand.Type == CommandType.Action && denebState.IsTransformed)
            {
                GUI.Label(new Rect(30f, 180f, 220f, 20f), GetDashStatusText());
            }

            if (currentCommand.State == CommandState.Executing
                && GUI.Button(new Rect(30f, 218f, 220f, 24f), "コマンド処理を終了"))
            {
                FinishCurrentCommand();
            }
        }

        private void DrawCommandButtons()
        {
            if (GUI.Button(new Rect(30f, 178f, 105f, 24f), "ADVANCE"))
            {
                SelectCommand(CommandType.Advance);
            }

            if (GUI.Button(new Rect(145f, 178f, 105f, 24f), "ACTION"))
            {
                SelectCommand(CommandType.Action);
            }

            if (GUI.Button(new Rect(30f, 212f, 105f, 24f), "GUARD"))
            {
                SelectCommand(CommandType.Guard);
            }

            if (GUI.Button(new Rect(145f, 212f, 105f, 24f), "ITEM"))
            {
                SelectCommand(CommandType.Item);
            }
        }

        private void DrawAdvanceSelection()
        {
            if (advanceController.CurrentStage == AdvanceController.SelectionStage.Root)
            {
                GUI.Label(new Rect(30f, 180f, 220f, 20f), "ADVANCEを選択");
                if (GUI.Button(new Rect(30f, 208f, 220f, 24f), "はくちょう"))
                {
                    advanceController.SelectCygnus();
                }

                return;
            }

            GUI.Label(new Rect(30f, 180f, 220f, 20f), "はくちょう");

            if (!advanceController.IsDenebTransformed)
            {
                if (GUI.Button(new Rect(30f, 208f, 220f, 24f), "デネブ"))
                {
                    advanceController.TransformDeneb(currentCommand);
                    turnController.EndPlayerTurn();
                }

                return;
            }

            GUI.Label(new Rect(30f, 208f, 220f, 20f), "デネブ：変身中");
            if (GUI.Button(new Rect(30f, 234f, 220f, 24f), "戻る"))
            {
                advanceController.CancelSelection(currentCommand);
                BeginSelection();
            }
        }

        private static string GetCommandName(CommandType type)
        {
            return type.ToString().ToUpperInvariant();
        }

        private string GetDashStatusText()
        {
            var statusText = $"突進：{denebState.CurrentDashCharges} / {denebState.MaxDashCharges}";
            return denebState.IsDashRecharging ? $"{statusText}（回復中）" : statusText;
        }
    }
}
