using AD3.Battle.Command;
using AD3.Battle.Party;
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
        private PartyController partyController;
        private CommandController commandController;

        // 行動前の通知を読むための検証用待ち時間。ACTION自体の制限時間ではない。
        [SerializeField, Min(0f)]
        private float enemyActionNoticeDuration = 0.8f;

        private bool isEnemyActionPending;
        private float enemyActionStartTime;

        /// <summary>
        /// 現在進行中のターンを取得する。
        /// </summary>
        public TurnSide CurrentTurn => turnData.CurrentTurn;

        /// <summary>
        /// 味方の行動計画と、敵ターンに使うグリッドメンバー・コマンド実行を接続する。
        /// </summary>
        public void Initialize(PartyTurnController controller, PartyController party, CommandController commands)
        {
            partyTurnController = controller;
            partyController = party;
            commandController = commands;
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
            isEnemyActionPending = false;
            enemyActionStartTime = 0f;
            turnData.SetCurrentTurn(TurnSide.Player);
            partyTurnController.BeginPlayerTurn();
            Debug.Log("プレイヤー陣営ターンを開始しました。");
        }

        private void BeginEnemyTurn()
        {
            turnData.SetCurrentTurn(TurnSide.Enemy);
            isEnemyActionPending = true;
            enemyActionStartTime = Time.time + enemyActionNoticeDuration;
            Debug.Log("敵ターンを開始しました。");
            Debug.Log("敵のACTION！");
        }

        private void Update()
        {
            if (!isEnemyActionPending || Time.time < enemyActionStartTime)
            {
                return;
            }

            isEnemyActionPending = false;
            // 交代やPlannedActionを作らず、最後にACTIONしたグリッド上メンバーをそのまま操作対象にする。
            commandController.ExecuteEnemyAction(partyController.ActiveGridMember, EndEnemyTurn);
        }

        // Enemy ACTIONも既存の「コマンド処理を終了」でFinishedとなった後、次の味方計画へ戻る。
        private void EndEnemyTurn()
        {
            if (CurrentTurn != TurnSide.Enemy)
            {
                return;
            }

            BeginPlayerTurn();
        }

        // 行動通知は確認入力を要求せず、通知終了後にEnemy ACTIONを自動開始する。
        private void OnGUI()
        {
            var turnName = CurrentTurn == TurnSide.Player ? "プレイヤー陣営ターン" : "敵ターン";

            GUI.Box(new Rect(12f, 12f, 260f, 58f), "ターン");
            GUI.Label(new Rect(22f, 34f, 240f, 18f), $"現在：{turnName}");

            if (isEnemyActionPending)
            {
                GUI.Box(new Rect(12f, 78f, 260f, 48f), "行動通知");
                GUI.Label(new Rect(22f, 100f, 240f, 18f), "敵のACTION！");
            }
        }
    }
}
