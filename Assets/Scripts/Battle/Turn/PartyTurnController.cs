using System;
using System.Collections.Generic;
using System.Linq;
using AD3.Battle.Command;
using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Turn
{
    /// <summary>
    /// 第5段階のプレイヤー陣営ターンを、Planning・Review・Executionの単位で進行する。
    /// 個々のコマンド完了では敵ターンへ進めず、全パーティメンバーの予定行動完了後にTurnControllerへ通知する。
    /// </summary>
    public sealed class PartyTurnController : MonoBehaviour
    {
        /// <summary>
        /// パーティ全体の行動計画と実行の進行状態を表す。
        /// </summary>
        public enum PartyTurnState
        {
            Planning,
            Review,
            Executing,
            Completed
        }

        private readonly List<PlannedAction> plannedActions = new List<PlannedAction>();
        private TurnController turnController;
        private PartyController partyController;
        private CommandController commandController;
        private PartyMember raphael;
        private int planningMemberIndex;
        private int executingActionIndex;
        private bool isStopped;

        /// <summary>勝敗成立後は、保存済み計画や遅延した完了通知を進行させない。</summary>
        public void StopTurn()
        {
            isStopped = true;
            CurrentState = PartyTurnState.Completed;
        }

        /// <summary>
        /// 現在のパーティターンの進行状態を取得する。
        /// </summary>
        public PartyTurnState CurrentState { get; private set; }

        /// <summary>
        /// Reviewで確認する予定行動の一覧を取得する。
        /// </summary>
        public IReadOnlyList<PlannedAction> PlannedActions => plannedActions;

        /// <summary>
        /// Planning中のメンバーを取得する。Review以降はnullになる。
        /// </summary>
        public PartyMember PlanningMember => CurrentState == PartyTurnState.Planning
            ? partyController.Members[planningMemberIndex]
            : null;

        /// <summary>
        /// Execution中のメンバーを取得する。Planning・Review中はnullになる。
        /// </summary>
        public PartyMember ExecutingMember => CurrentState == PartyTurnState.Executing
            ? plannedActions[executingActionIndex].Actor
            : null;

        /// <summary>
        /// 陣営ターン、パーティ、コマンド選択・実行を接続する。
        /// </summary>
        public void Initialize(TurnController controller, PartyController party, CommandController commands,
            PartyMember raphaelMember = null)
        {
            turnController = controller;
            partyController = party;
            commandController = commands;
            raphael = raphaelMember;
            commandController.PlannedActionSelected += HandlePlannedActionSelected;
        }

        private void OnDestroy()
        {
            if (commandController != null)
            {
                commandController.PlannedActionSelected -= HandlePlannedActionSelected;
            }
        }

        /// <summary>
        /// 新しいプレイヤーターンのPlanningを開始する。
        /// </summary>
        public void BeginPlayerTurn()
        {
            if (isStopped) return;
            plannedActions.Clear();
            planningMemberIndex = 0;
            executingActionIndex = 0;
            CurrentState = PartyTurnState.Planning;
            BeginPlanningForCurrentMember();
            Debug.Log("パーティの行動計画を開始しました。");
        }

        private void BeginPlanningForCurrentMember()
        {
            // KOメンバーには計画枠を作らず、生存者のみを編成順で選択する。
            while (planningMemberIndex < partyController.Members.Count
                && partyController.Members[planningMemberIndex].BattleUnit.Health.IsKnockedOut)
                planningMemberIndex++;
            if (planningMemberIndex >= partyController.Members.Count)
            {
                CurrentState = PartyTurnState.Review;
                commandController.EndPlanning();
                return;
            }
            commandController.BeginPlanning(partyController.Members[planningMemberIndex], partyController.Members);
        }

        /// <summary>盤外メンバーも含め、敵ターン終了時に各自のGUARDを解除する。</summary>
        internal void ClearPartyGuards()
        {
            foreach (var member in partyController.Members)
                member.BattleUnit.SetGuarding(false);
        }

        /// <summary>敵ターンから戻った直後にだけ、生存するラファエルの固有能力を判定する。</summary>
        internal void ApplyTurnStartHealing()
        {
            var members = partyController.Members;
            if (raphael == null || raphael.BattleUnit.Health.IsKnockedOut || !members.Contains(raphael)) return;

            foreach (var member in members)
            {
                var health = member.BattleUnit.Health;
                // 整数HPでは最大HPの半分を切り捨てて比較しても、50%以下の境界は変わらない。
                if (health.IsKnockedOut || health.CurrentHP > health.MaxHP / 2) continue;

                var healed = health.Heal(Mathf.FloorToInt(health.MaxHP * 0.1f + 0.5f));
                if (healed > 0)
                    Debug.Log($"ラファエル：{member.DisplayName}のHPを{healed}回復しました。");
            }
        }

        private void HandlePlannedActionSelected(PlannedAction plannedAction)
        {
            if (isStopped || CurrentState != PartyTurnState.Planning || plannedAction.Actor != PlanningMember
                || plannedAction.Actor.BattleUnit.Health.IsKnockedOut)
            {
                return;
            }

            plannedActions.Add(plannedAction);
            planningMemberIndex++;

            if (planningMemberIndex < partyController.Members.Count)
            {
                BeginPlanningForCurrentMember();
                return;
            }

            CurrentState = PartyTurnState.Review;
            commandController.EndPlanning();
            Debug.Log("全員分の行動計画を確認中です。");
        }

        private void StartExecution()
        {
            if (CurrentState != PartyTurnState.Review)
            {
                return;
            }

            executingActionIndex = 0;
            CurrentState = PartyTurnState.Executing;
            BeginCurrentPlannedAction();
        }

        private void ResetPlanning()
        {
            if (CurrentState != PartyTurnState.Review)
            {
                return;
            }

            plannedActions.Clear();
            planningMemberIndex = 0;
            CurrentState = PartyTurnState.Planning;
            BeginPlanningForCurrentMember();
        }

        private void BeginCurrentPlannedAction()
        {
            // 計画後のKOも実行直前に確認する。スキップではバフ残数を消費しない。
            while (executingActionIndex < plannedActions.Count
                && plannedActions[executingActionIndex].Actor.BattleUnit.Health.IsKnockedOut)
                executingActionIndex++;
            if (executingActionIndex >= plannedActions.Count)
            {
                CurrentState = PartyTurnState.Completed;
                Debug.Log("生存メンバーの予定行動が完了しました。");
                turnController.EndPlayerTurn();
                return;
            }
            var plannedAction = plannedActions[executingActionIndex];
            if (plannedAction.CommandType == CommandType.Action
                || (plannedAction.CommandType == CommandType.Advance
                    && plannedAction.Actor.DenebState != null
                    && !plannedAction.Actor.DenebState.IsTransformed))
            {
                partyController.PrepareMemberForAction(plannedAction.Actor);
            }

            commandController.ExecutePlannedAction(plannedAction, HandlePlannedActionCompleted);
        }

        private void HandlePlannedActionCompleted(PlannedAction plannedAction)
        {
            if (isStopped || CurrentState != PartyTurnState.Executing
                || plannedAction != plannedActions[executingActionIndex])
            {
                return;
            }

            plannedAction.Actor.ConsumeTempoUpAction();
            executingActionIndex++;

            if (executingActionIndex < plannedActions.Count)
            {
                BeginCurrentPlannedAction();
                return;
            }

            CurrentState = PartyTurnState.Completed;
            Debug.Log("パーティ全員の予定行動が完了しました。");
            turnController.EndPlayerTurn();
        }

        // 第5段階の計画状況・実行対象・テンポアップ残数を確認するための最小表示を行う。
        private void OnGUI()
        {
            if (isStopped || turnController == null || turnController.CurrentTurn != TurnSide.Player)
            {
                return;
            }

            var rowStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            var rowTexts = new string[partyController.Members.Count];
            var rowHeights = new float[rowTexts.Length];
            var footerTop = 160f;
            for (var index = 0; index < partyController.Members.Count; index++)
            {
                var member = partyController.Members[index];
                var plan = plannedActions.Find(action => action.Actor == member);
                var planText = member.BattleUnit.Health.IsKnockedOut ? $"{member.DisplayName}：KO（行動不可）"
                    : plan != null ? plan.GetDisplayText() : $"{member.DisplayName}：未決定";
                rowTexts[index] = $"{index + 1}. {planText} / テンポ：{member.RemainingTempoUpActions}";
                rowHeights[index] = Mathf.Max(20f, rowStyle.CalcHeight(new GUIContent(rowTexts[index]), 240f));
                footerTop += rowHeights[index] + 2f;
            }

            var panelHeight = footerTop - 78f + (CurrentState == PartyTurnState.Review ? 38f : 12f);
            GUI.Box(new Rect(12f, 78f, 260f, panelHeight), $"パーティ：{GetStateName(CurrentState)}");

            if (CurrentState == PartyTurnState.Planning)
            {
                GUI.Label(new Rect(22f, 101f, 240f, 18f), $"Planning中：{PlanningMember.DisplayName}");
            }
            else if (CurrentState == PartyTurnState.Review)
            {
                GUI.Label(new Rect(22f, 101f, 240f, 18f), "Review：予定行動を確認");
            }
            else if (CurrentState == PartyTurnState.Executing)
            {
                GUI.Label(new Rect(22f, 101f, 240f, 18f), $"Execution中：{ExecutingMember.DisplayName}");
            }

            GUI.Label(new Rect(22f, 120f, 240f, 18f), $"グリッド上：{partyController.ActiveGridMember.DisplayName}");
            GUI.Label(new Rect(22f, 140f, 240f, 18f), "行動順 / 計画");

            var rowTop = 160f;
            for (var index = 0; index < rowTexts.Length; index++)
            {
                GUI.Label(new Rect(22f, rowTop, 240f, rowHeights[index]), rowTexts[index], rowStyle);
                rowTop += rowHeights[index] + 2f;
            }

            if (CurrentState == PartyTurnState.Review)
            {
                if (GUI.Button(new Rect(22f, footerTop + 4f, 112f, 20f), "やり直す"))
                {
                    ResetPlanning();
                }

                if (GUI.Button(new Rect(144f, footerTop + 4f, 112f, 20f), "実行開始"))
                {
                    StartExecution();
                }
            }
        }

        private static string GetStateName(PartyTurnState state)
        {
            return state switch
            {
                PartyTurnState.Planning => "Planning",
                PartyTurnState.Review => "Review",
                PartyTurnState.Executing => "Execution",
                PartyTurnState.Completed => "Completed",
                _ => state.ToString()
            };
        }
    }
}
