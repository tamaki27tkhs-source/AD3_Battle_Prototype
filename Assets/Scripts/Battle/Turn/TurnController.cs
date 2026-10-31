using UnityEngine;

namespace AD3.Battle.Turn
{
    /// <summary>
    /// プレイヤー陣営ターンと敵ターンを交互に進行させる。
    /// 味方の行動はPartyTurnController、敵の行動はEnemyTurnControllerへ委譲する。
    /// </summary>
    public sealed class TurnController : MonoBehaviour
    {
        private TurnData turnData = new TurnData(TurnSide.Player);
        private PartyTurnController partyTurnController;
        private EnemyTurnController enemyTurnController;

        /// <summary>
        /// 現在進行中のターンを取得する。
        /// </summary>
        public TurnSide CurrentTurn => turnData.CurrentTurn;

        /// <summary>
        /// 陣営ごとの進行を担当するコントローラーを設定する。
        /// </summary>
        public void Initialize(PartyTurnController controller, EnemyTurnController enemyController)
        {
            partyTurnController = controller;
            enemyTurnController = enemyController;
        }

        private void Start()
        {
            BeginPlayerTurn();
        }

        /// <summary>
        /// パーティ全員の予定行動完了を受け、敵ターンへ進める。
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
            partyTurnController.BeginPlayerTurn();
            Debug.Log("プレイヤー陣営ターンを開始しました。");
        }

        private void BeginEnemyTurn()
        {
            turnData.SetCurrentTurn(TurnSide.Enemy);
            Debug.Log("敵ターンを開始しました。");
            enemyTurnController.BeginEnemyTurn();
        }

        /// <summary>
        /// 敵行動の完了通知を受け、次の味方の行動計画へ進める。
        /// </summary>
        public void EndEnemyTurn()
        {
            if (CurrentTurn != TurnSide.Enemy)
            {
                return;
            }

            BeginPlayerTurn();
        }

        // 陣営ターンの表示だけを担当し、敵の行動通知はEnemyTurnController側で表示する。
        private void OnGUI()
        {
            var turnName = CurrentTurn == TurnSide.Player ? "プレイヤー陣営ターン" : "敵ターン";

            GUI.Box(new Rect(12f, 12f, 260f, 58f), "ターン");
            GUI.Label(new Rect(22f, 34f, 240f, 18f), $"現在：{turnName}");
        }
    }
}
