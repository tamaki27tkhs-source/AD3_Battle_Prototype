using AD3.Battle.Command;
using UnityEngine;

namespace AD3.Battle.Turn
{
    /// <summary>
    /// プレイヤーターンと敵ターンを交互に進行させる。
    /// プレイヤーターンではCommandControllerへ選択を委譲し、コマンド完了後に敵ターンへ進める。
    /// </summary>
    public sealed class TurnController : MonoBehaviour
    {
        private TurnData turnData = new TurnData(TurnSide.Player);
        private CommandController commandController;

        /// <summary>
        /// 現在進行中のターンを取得する。
        /// </summary>
        public TurnSide CurrentTurn => turnData.CurrentTurn;

        /// <summary>
        /// プレイヤーターンで使用するコマンド管理を設定する。
        /// </summary>
        public void Initialize(CommandController controller)
        {
            commandController = controller;
        }

        private void Start()
        {
            BeginPlayerTurn();
        }

        /// <summary>
        /// 完了したプレイヤーコマンドから通知を受け、敵ターンへ進める。
        /// </summary>
        public void EndPlayerTurn()
        {
            if (CurrentTurn != TurnSide.Player)
            {
                return;
            }

            BeginEnemyTurn();
        }

        private void BeginPlayerTurn()
        {
            turnData.SetCurrentTurn(TurnSide.Player);
            commandController.BeginSelection();
            Debug.Log("プレイヤーターンを開始しました。");
        }

        private void BeginEnemyTurn()
        {
            turnData.SetCurrentTurn(TurnSide.Enemy);
            Debug.Log("敵ターンを開始しました。");
        }

        // 敵AIが未実装のため、確認用UIから敵ターンを終了して次のプレイヤーターンへ進める。
        private void EndEnemyTurn()
        {
            if (CurrentTurn != TurnSide.Enemy)
            {
                return;
            }

            BeginPlayerTurn();
        }

        // コマンド選択UIと独立して、現在のターンと敵ターン終了操作を確認できるようにする。
        private void OnGUI()
        {
            var turnName = CurrentTurn == TurnSide.Player ? "プレイヤーターン" : "敵ターン";

            GUI.Box(new Rect(16f, 16f, 250f, 78f), "ターン確認");
            GUI.Label(new Rect(30f, 42f, 220f, 24f), $"現在：{turnName}");

            if (CurrentTurn == TurnSide.Enemy && GUI.Button(new Rect(30f, 66f, 220f, 22f), "敵ターンを終了"))
            {
                EndEnemyTurn();
            }
        }
    }
}
