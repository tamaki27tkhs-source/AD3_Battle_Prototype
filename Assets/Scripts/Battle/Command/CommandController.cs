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
        private readonly ActionController actionController = new ActionController();
        private readonly AdvanceController advanceController = new AdvanceController();
        private readonly ItemController itemController = new ItemController();
        private readonly RunController runController = new RunController();

        private TurnController turnController;
        private PlayerGridMovement playerGridMovement;
        private CommandData currentCommand;

        /// <summary>
        /// 選択中のコマンドデータを取得する。選択前はnullになる。
        /// </summary>
        public CommandData CurrentCommand => currentCommand;

        /// <summary>
        /// コマンド完了を通知するターン管理と、移動入力を制御するプレイヤーを設定する。
        /// </summary>
        public void Initialize(TurnController controller, PlayerGridMovement movement)
        {
            turnController = controller;
            playerGridMovement = movement;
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
        /// コマンド処理の仕様に応じて、プレイヤーのグリッド移動入力を制御する。
        /// 各コマンドが移動可能にする具体的なタイミングは、この段階では定義しない。
        /// </summary>
        public void SetMovementInputEnabled(bool isEnabled)
        {
            playerGridMovement.SetMovementInputEnabled(isEnabled);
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
                    actionController.Execute(currentCommand);
                    break;
                case CommandType.Advance:
                    advanceController.Execute(currentCommand);
                    break;
                case CommandType.Item:
                    itemController.Execute(currentCommand);
                    break;
                case CommandType.Run:
                    runController.Execute(currentCommand);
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
                    advanceController.Finish(currentCommand);
                    break;
                case CommandType.Item:
                    itemController.Finish(currentCommand);
                    break;
                case CommandType.Run:
                    runController.Finish(currentCommand);
                    break;
            }

            if (currentCommand.State == CommandState.Finished)
            {
                turnController.EndPlayerTurn();
            }
        }

        // 第3段階の構造確認に必要な範囲で、選択中コマンドと状態を表示する。
        private void OnGUI()
        {
            if (turnController == null || turnController.CurrentTurn != TurnSide.Player)
            {
                return;
            }

            GUI.Box(new Rect(16f, 104f, 250f, 176f), "コマンド確認");

            if (currentCommand == null)
            {
                GUI.Label(new Rect(30f, 128f, 220f, 20f), "状態：Waiting");
                DrawCommandButtons();
                return;
            }

            GUI.Label(new Rect(30f, 132f, 220f, 24f), $"選択：{GetCommandName(currentCommand.Type)}");
            GUI.Label(new Rect(30f, 156f, 220f, 24f), $"状態：{currentCommand.State}");

            if (currentCommand.State == CommandState.Executing
                && GUI.Button(new Rect(30f, 190f, 220f, 24f), "コマンド処理を終了"))
            {
                FinishCurrentCommand();
            }
        }

        private void DrawCommandButtons()
        {
            if (GUI.Button(new Rect(30f, 152f, 105f, 24f), "ACTION"))
            {
                SelectCommand(CommandType.Action);
            }

            if (GUI.Button(new Rect(145f, 152f, 105f, 24f), "ADVANCE"))
            {
                SelectCommand(CommandType.Advance);
            }

            if (GUI.Button(new Rect(30f, 186f, 105f, 24f), "ITEM"))
            {
                SelectCommand(CommandType.Item);
            }

            if (GUI.Button(new Rect(145f, 186f, 105f, 24f), "RUN"))
            {
                SelectCommand(CommandType.Run);
            }
        }

        private static string GetCommandName(CommandType type)
        {
            return type.ToString().ToUpperInvariant();
        }
    }
}
