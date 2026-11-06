using AD3.Battle.Command;
using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Turn
{
    /// <summary>
    /// 敵ターンの行動通知・開始・完了を管理する。
    /// Inspectorで検証対象を選択できるが、行動選択AIは持たせない。
    /// </summary>
    public sealed class EnemyTurnController : MonoBehaviour
    {
        public enum PrototypeAction { WaterCannon, Action }

        [SerializeField] private PrototypeAction prototypeAction = PrototypeAction.WaterCannon;
        [SerializeField, Min(0f)]
        private float actionNoticeDuration = 0.8f;

        private TurnController turnController;
        private PartyController partyController;
        private WaterCannonController waterCannonController;
        private CommandController commandController;
        private PrototypeAction currentAction;
        private bool isTurnActive;
        private bool isActionPending;
        private float actionStartTime;

        /// <summary>
        /// 陣営進行、現在のグリッドメンバー、敵行動の実行先を接続する。
        /// </summary>
        public void Initialize(TurnController turns, PartyController party, WaterCannonController waterCannon,
            CommandController commands)
        {
            turnController = turns;
            partyController = party;
            waterCannonController = waterCannon;
            commandController = commands;
        }

        /// <summary>
        /// 確認入力を要求しない行動通知から、検証用の敵ターンを開始する。
        /// </summary>
        public void BeginEnemyTurn()
        {
            if (isTurnActive)
            {
                return;
            }

            isTurnActive = true;
            currentAction = prototypeAction;
            isActionPending = true;
            actionStartTime = Time.time + actionNoticeDuration;
            Debug.Log(currentAction == PrototypeAction.Action ? "敵のACTION！" : "敵のADVANCE使用！ 海蛇座 / アルファルド / 水砲");
        }

        private void Update()
        {
            if (!isActionPending || Time.time < actionStartTime)
            {
                return;
            }

            isActionPending = false;
            if (currentAction == PrototypeAction.Action)
                commandController.ExecuteEnemyAction(partyController.ActiveGridMember, HandleActionCompleted);
            else
                waterCannonController.Execute(partyController.ActiveGridMember, commandController.EnemyContactDamage,
                    commandController.DenebDashDamage, HandleActionCompleted);
        }

        /// <summary>KO・勝敗による中断では、次のPlanningを自動開始しない。</summary>
        public void CancelTurn()
        {
            var cancelEnemyAction = isTurnActive && currentAction == PrototypeAction.Action;
            isTurnActive = false;
            isActionPending = false;
            actionStartTime = 0f;
            waterCannonController?.StopAttack();
            if (cancelEnemyAction) commandController?.StopProcessing();
        }

        private void OnDisable()
        {
            CancelTurn();
        }

        private void HandleActionCompleted()
        {
            if (!isTurnActive)
            {
                return;
            }

            isTurnActive = false;
            isActionPending = false;
            actionStartTime = 0f;
            turnController.EndEnemyTurn();
        }

        // 行動通知と攻撃範囲予告を区別し、既存の小さな通知領域を再利用する。
        private void OnGUI()
        {
            if (!isActionPending)
            {
                return;
            }

            GUI.Box(new Rect(12f, 78f, 260f, 74f), "行動通知");
            GUI.Label(new Rect(22f, 100f, 240f, 18f), currentAction == PrototypeAction.Action ? "敵のACTION！" : "敵のADVANCE使用！");
            if (currentAction == PrototypeAction.WaterCannon)
                GUI.Label(new Rect(22f, 122f, 240f, 18f), "海蛇座 / アルファルド / 水砲");
        }
    }
}
