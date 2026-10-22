using System;
using System.Collections.Generic;
using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// 第5段階のコマンド選択と実行を分離して管理する。
    /// PlanningではPlannedActionを通知し、Executionでは保存済みの行動を各Controllerへ委譲する。
    /// </summary>
    public sealed class CommandController : MonoBehaviour
    {
        private const string TempoUpSkillName = "テンポアップ";
        private const float CommandPanelWidth = 220f;
        private const float CommandPanelMargin = 12f;
        private const float CommandPanelPadding = 12f;

        [SerializeField, Min(0.01f)]
        private float enemyMoveInterval = 0.45f;

        private readonly ActionController actionController = new ActionController();
        private readonly AdvanceController advanceController = new AdvanceController();
        private readonly GuardController guardController = new GuardController();
        private readonly ItemController itemController = new ItemController();

        private PartyMember planningActor;
        private IReadOnlyList<PartyMember> planningTargets;
        private PlanningStage planningStage;
        private PlannedAction executingAction;
        private Action<PlannedAction> executionCompleted;
        private CommandData currentCommand;

        private static float CommandPanelLeft => Screen.width - CommandPanelWidth - CommandPanelMargin;

        private static float CommandPanelContentLeft => CommandPanelLeft + CommandPanelPadding;

        /// <summary>
        /// Planning中のADVANCE選択段階を表す。
        /// </summary>
        private enum PlanningStage
        {
            None,
            Command,
            Advance,
            Desire,
            Skill,
            Target
        }

        /// <summary>
        /// Planningで1人分の行動が確定した時に通知する。
        /// </summary>
        public event Action<PlannedAction> PlannedActionSelected;

        /// <summary>
        /// Execution中のコマンドデータを取得する。Planning中とReview中はnullになる。
        /// </summary>
        public CommandData CurrentCommand => currentCommand;

        /// <summary>
        /// 検証用にInspectorから調整できる、敵の1セル移動ごとの最短時間を取得する。
        /// 将来は機動力に基づく値へ置き換えることを想定している。
        /// </summary>
        public float EnemyMoveInterval => enemyMoveInterval;

        /// <summary>
        /// ACTIONで共通利用する敵ユニットを設定する。
        /// </summary>
        public void Initialize(BattleUnit enemyUnit)
        {
            actionController.Initialize(enemyUnit);
        }

        /// <summary>
        /// 指定メンバーのPlanningを開始する。
        /// この時点ではユニットの交代やコマンド効果を発生させない。
        /// </summary>
        public void BeginPlanning(PartyMember actor, IReadOnlyList<PartyMember> targets)
        {
            planningActor = actor;
            planningTargets = targets;
            planningStage = PlanningStage.Command;
            currentCommand = null;
            planningActor.GridMovement.SetMovementInputEnabled(false);
        }

        /// <summary>
        /// Reviewへ移るために、Planning用の一時参照を解除する。
        /// </summary>
        public void EndPlanning()
        {
            planningActor = null;
            planningTargets = null;
            planningStage = PlanningStage.None;
        }

        /// <summary>
        /// Reviewで確定済みの予定行動を実行する。
        /// 終了時の通知先はPartyTurnControllerが設定する。
        /// </summary>
        public void ExecutePlannedAction(PlannedAction plannedAction, Action<PlannedAction> onCompleted)
        {
            executingAction = plannedAction;
            executionCompleted = onCompleted;
            currentCommand = new CommandData(plannedAction.CommandType);

            switch (plannedAction.CommandType)
            {
                case CommandType.Action:
                    plannedAction.Actor.GridMovement.SetMoveIntervalMultiplier(
                        plannedAction.Actor.TempoUpMoveIntervalMultiplier);
                    actionController.Execute(currentCommand, plannedAction.Actor, enemyMoveInterval);
                    break;
                case CommandType.Advance:
                    ExecuteAdvance(plannedAction);
                    break;
                case CommandType.Guard:
                    guardController.Execute(currentCommand);
                    break;
                case CommandType.Item:
                    itemController.Execute(currentCommand);
                    break;
            }
        }

        private void ExecuteAdvance(PlannedAction plannedAction)
        {
            currentCommand.BeginExecution();

            if (plannedAction.SkillName == TempoUpSkillName)
            {
                advanceController.ExecuteTempoUp(plannedAction.Target, currentCommand);
            }
            else if (plannedAction.Actor.DenebState != null)
            {
                advanceController.TransformDeneb(plannedAction.Actor, currentCommand);
            }
            else
            {
                currentCommand.Finish();
            }

            if (currentCommand.State == CommandState.Finished)
            {
                NotifyExecutionCompleted();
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
                case CommandType.Guard:
                    guardController.Finish(currentCommand);
                    break;
                case CommandType.Item:
                    itemController.Finish(currentCommand);
                    break;
                case CommandType.Advance:
                    return;
            }

            if (currentCommand.State == CommandState.Finished)
            {
                NotifyExecutionCompleted();
            }
        }

        private void NotifyExecutionCompleted()
        {
            var completedAction = executingAction;
            var onCompleted = executionCompleted;

            if (completedAction.CommandType == CommandType.Action)
            {
                completedAction.Actor.GridMovement.SetMoveIntervalMultiplier(1f);
            }

            currentCommand = null;
            executingAction = null;
            executionCompleted = null;
            onCompleted?.Invoke(completedAction);
        }

        private void Update()
        {
            actionController.UpdateAction(enemyMoveInterval);
        }

        private void SelectBasicCommand(CommandType type)
        {
            SubmitPlannedAction(new PlannedAction(planningActor, type));
        }

        private void SubmitDenebTransformation()
        {
            SubmitPlannedAction(new PlannedAction(
                planningActor,
                CommandType.Advance,
                planningActor.AdvanceName,
                planningActor.DesireName,
                null,
                null));
        }

        private void SubmitTempoUp(PartyMember target)
        {
            SubmitPlannedAction(new PlannedAction(
                planningActor,
                CommandType.Advance,
                planningActor.AdvanceName,
                planningActor.DesireName,
                planningActor.SupportSkillName,
                target));
        }

        private void SubmitPlannedAction(PlannedAction plannedAction)
        {
            planningStage = PlanningStage.None;
            PlannedActionSelected?.Invoke(plannedAction);
        }

        // PlanningとExecutionの内容を確認するための最小限のUIを表示する。
        private void OnGUI()
        {
            if (planningActor != null)
            {
                DrawPlanning();
                return;
            }

            if (currentCommand != null && executingAction != null)
            {
                DrawExecution();
            }
        }

        private void DrawPlanning()
        {
            GUI.Box(new Rect(CommandPanelLeft, 12f, CommandPanelWidth, 208f), "コマンド計画");
            GUI.Label(new Rect(CommandPanelContentLeft, 36f, 196f, 18f), $"Planning中：{planningActor.DisplayName}");

            switch (planningStage)
            {
                case PlanningStage.Command:
                    DrawBasicCommandSelection();
                    break;
                case PlanningStage.Advance:
                    DrawAdvanceSelection();
                    break;
                case PlanningStage.Desire:
                    DrawDesireSelection();
                    break;
                case PlanningStage.Skill:
                    DrawSkillSelection();
                    break;
                case PlanningStage.Target:
                    DrawTargetSelection();
                    break;
            }
        }

        private void DrawBasicCommandSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "コマンドを選択");

            if (GUI.Button(new Rect(CommandPanelContentLeft, 80f, 93f, 22f), "ADVANCE"))
            {
                planningStage = PlanningStage.Advance;
            }

            if (GUI.Button(new Rect(CommandPanelContentLeft + 103f, 80f, 93f, 22f), "ACTION"))
            {
                SelectBasicCommand(CommandType.Action);
            }

            if (GUI.Button(new Rect(CommandPanelContentLeft, 110f, 93f, 22f), "GUARD"))
            {
                SelectBasicCommand(CommandType.Guard);
            }

            if (GUI.Button(new Rect(CommandPanelContentLeft + 103f, 110f, 93f, 22f), "ITEM"))
            {
                SelectBasicCommand(CommandType.Item);
            }
        }

        private void DrawAdvanceSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "ADVANCEを選択");
            if (GUI.Button(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), planningActor.AdvanceName))
            {
                planningStage = PlanningStage.Desire;
            }

            DrawBackToCommandButton();
        }

        private void DrawDesireSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), $"{planningActor.AdvanceName}：DESIREを選択");
            if (GUI.Button(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), planningActor.DesireName))
            {
                planningStage = PlanningStage.Skill;
            }

            DrawBackToCommandButton();
        }

        private void DrawSkillSelection()
        {
            if (planningActor.DenebState != null)
            {
                if (planningActor.DenebState.IsTransformed)
                {
                    GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "デネブ：変身中");
                    DrawBackToCommandButton();
                    return;
                }

                GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "デネブ：変身を計画");
                if (GUI.Button(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), "変身"))
                {
                    SubmitDenebTransformation();
                }

                DrawBackToCommandButton();
                return;
            }

            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "SKILLを選択");
            if (GUI.Button(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), planningActor.SupportSkillName))
            {
                planningStage = PlanningStage.Target;
            }

            DrawBackToCommandButton();
        }

        private void DrawTargetSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "テンポアップの対象を選択");
            for (var index = 0; index < planningTargets.Count; index++)
            {
                var target = planningTargets[index];
                if (GUI.Button(new Rect(CommandPanelContentLeft, 80f + index * 28f, 196f, 22f), target.DisplayName))
                {
                    SubmitTempoUp(target);
                }
            }

            DrawBackToCommandButton();
        }

        private void DrawBackToCommandButton()
        {
            if (GUI.Button(new Rect(CommandPanelContentLeft, 170f, 196f, 20f), "コマンド選択へ戻る"))
            {
                planningStage = PlanningStage.Command;
            }
        }

        private void DrawExecution()
        {
            GUI.Box(new Rect(CommandPanelLeft, 12f, CommandPanelWidth, 150f), "コマンド実行");
            GUI.Label(new Rect(CommandPanelContentLeft, 36f, 196f, 18f), executingAction.GetDisplayText());
            GUI.Label(new Rect(CommandPanelContentLeft, 56f, 196f, 18f), $"状態：{currentCommand.State}");

            if (currentCommand.Type == CommandType.Action && executingAction.Actor.DenebState != null
                && executingAction.Actor.DenebState.IsTransformed)
            {
                GUI.Label(new Rect(CommandPanelContentLeft, 76f, 196f, 18f), GetDashStatusText(executingAction.Actor.DenebState));
            }

            if (currentCommand.State == CommandState.Executing
                && GUI.Button(new Rect(CommandPanelContentLeft, 108f, 196f, 22f), "コマンド処理を終了"))
            {
                FinishCurrentCommand();
            }
        }

        private static string GetDashStatusText(DenebAdvanceState state)
        {
            var statusText = $"突進：{state.CurrentDashCharges} / {state.MaxDashCharges}";
            return state.IsDashRecharging ? $"{statusText}（回復中）" : statusText;
        }
    }
}
