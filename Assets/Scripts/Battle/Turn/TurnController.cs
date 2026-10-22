using UnityEngine;

namespace AD3.Battle.Turn
{
    /// <summary>
    /// プレイヤー陣営ターンと敵ターンを交互に進行させる。
    /// 個人の行動管理はPartyTurnControllerへ委譲し、陣営単位の切り替えだけを担当する。
    /// </summary>
    public sealed class TurnController : MonoBehaviour
    {
        private TurnData turnData = new TurnData(TurnSide.Player);
        private PartyTurnController partyTurnController;

        /// <summary>
        /// 現在進行中のターンを取得する。
        /// </summary>
        public TurnSide CurrentTurn => turnData.CurrentTurn;

        /// <summary>
        /// プレイヤー陣営ターン全体を管理するコントローラーを設定する。
        /// </summary>
        public void Initialize(PartyTurnController controller)
        {
            partyTurnController = controller;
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
            var turnName = CurrentTurn == TurnSide.Player ? "プレイヤー陣営ターン" : "敵ターン";

            GUI.Box(new Rect(12f, 12f, 260f, 58f), "ターン");
            GUI.Label(new Rect(22f, 34f, 240f, 18f), $"現在：{turnName}");

            if (CurrentTurn == TurnSide.Enemy && GUI.Button(new Rect(22f, 51f, 240f, 18f), "敵ターンを終了"))
            {
                EndEnemyTurn();
            }
        }
    }
}
