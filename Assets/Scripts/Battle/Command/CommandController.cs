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

        // 全員共通のACTION時間と、攻撃種別ごとの仮ダメージ。正式バランスではない。
        [SerializeField, Min(0.01f)] private float actionDuration = 5f;
        [SerializeField, Min(0)] private int playerContactDamage = 10;
        [SerializeField, Min(0)] private int enemyContactDamage = 10;
        [SerializeField, Min(0)] private int denebDashDamage = 15;

        private BattleResultController battleResult;

        /// <summary>HP表示用UIからも同じACTION残時間を参照する。</summary>
        public ActionTimer ActionTimer { get; } = new ActionTimer();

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
        private bool isActionRunning;
        private bool isEnemyActionRunning;
        private PartyMember actionActor;
        private Action enemyActionCompleted;
        private string hoveredSelectionInfo;
        private string focusedSelectionInfo;
        private string lastSelectionInfo;
        private bool useKeyboardFocusInfo;
        private Vector2 selectionInfoScroll;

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
        /// 味方のExecutionまたはEnemy ACTIONのコマンドデータを取得する。Planning中とReview中はnullになる。
        /// </summary>
        public CommandData CurrentCommand => currentCommand;

        /// <summary>
        /// 検証用にInspectorから調整できる、敵の1セル移動ごとの最短時間を取得する。
        /// 将来は機動力に基づく値へ置き換えることを想定している。
        /// </summary>
        public float EnemyMoveInterval => enemyMoveInterval;

        /// <summary>Enemy ACTIONと水砲中の本体接触で共用する仮ダメージ。</summary>
        internal int EnemyContactDamage => enemyContactDamage;

        /// <summary>
        /// ACTIONで共通利用する敵ユニットを設定する。
        /// </summary>
        public void Initialize(BattleUnit enemyUnit)
        {
            actionController.Initialize(enemyUnit);
        }

        public void SetBattleResultController(BattleResultController result)
        {
            battleResult = result;
        }

        /// <summary>
        /// 指定メンバーのPlanningを開始する。
        /// この時点ではユニットの交代やコマンド効果を発生させない。
        /// </summary>
        public void BeginPlanning(PartyMember actor, IReadOnlyList<PartyMember> targets)
        {
            if (actor.BattleUnit.Health.IsKnockedOut || IsBattleBlocked()) return;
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
            if (IsBattleBlocked() || plannedAction.Actor.BattleUnit.Health.IsKnockedOut) return;
            executingAction = plannedAction;
            executionCompleted = onCompleted;
            currentCommand = new CommandData(plannedAction.CommandType);
            isActionRunning = false;

            switch (plannedAction.CommandType)
            {
                case CommandType.Action:
                    BeginAction(plannedAction.Actor);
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

        /// <summary>
        /// Enemy ACTIONを開始する。味方の予定行動は作成せず、完了をTurnControllerへ返す。
        /// </summary>
        public void ExecuteEnemyAction(PartyMember target, Action onCompleted)
        {
            if (IsBattleBlocked() || target.BattleUnit.Health.IsKnockedOut) return;
            executingAction = null;
            executionCompleted = null;
            enemyActionCompleted = onCompleted;
            currentCommand = new CommandData(CommandType.Action);
            BeginAction(target, true);
        }

        // デネブ変身後も同じPlannedAction内でACTIONを続け、終了時だけ完了通知を送る。
        // Enemy ACTIONでも同じ入力・速度設定を使うが、味方の予定行動完了には数えない。
        private void BeginAction(PartyMember actor, bool enemyAction = false)
        {
            actionController.ConfigureDamage(battleResult, playerContactDamage, enemyContactDamage, denebDashDamage);
            ActionTimer.Start(actionDuration);
            isActionRunning = true;
            isEnemyActionRunning = enemyAction;
            actionActor = actor;
            actor.GridMovement.SetMoveIntervalMultiplier(actor.TempoUpMoveIntervalMultiplier);
            if (isEnemyActionRunning)
            {
                actionController.ExecuteEnemy(currentCommand, actor, enemyMoveInterval);
            }
            else
            {
                actionController.Execute(currentCommand, actor, enemyMoveInterval);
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
                advanceController.TransformDeneb(plannedAction.Actor);
                BeginAction(plannedAction.Actor);
                return;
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

            if (isActionRunning)
            {
                actionController.Finish(currentCommand);
            }
            else
            {
                switch (currentCommand.Type)
                {
                    case CommandType.Guard:
                        guardController.Finish(currentCommand);
                        break;
                    case CommandType.Item:
                        itemController.Finish(currentCommand);
                        break;
                    case CommandType.Advance:
                        return;
                }
            }

            if (currentCommand.State == CommandState.Finished)
            {
                NotifyExecutionCompleted();
            }
        }

        private void NotifyExecutionCompleted()
        {
            ActionTimer.Stop();
            var completedAction = executingAction;
            var onCompleted = executionCompleted;
            var onEnemyCompleted = enemyActionCompleted;

            if (isActionRunning)
            {
                actionActor.GridMovement.SetMoveIntervalMultiplier(1f);
            }

            currentCommand = null;
            executingAction = null;
            executionCompleted = null;
            enemyActionCompleted = null;
            actionActor = null;
            isActionRunning = false;
            isEnemyActionRunning = false;
            onCompleted?.Invoke(completedAction);
            onEnemyCompleted?.Invoke();
        }

        private void Update()
        {
            if (IsBattleBlocked()) return;
            if (ActionTimer.Tick(Time.deltaTime))
            {
                FinishCurrentCommand();
                return;
            }
            actionController.UpdateAction(enemyMoveInterval);
        }

        private bool IsBattleBlocked()
        {
            return battleResult != null && (battleResult.IsBattleOver || battleResult.IsSelectingReplacement);
        }

        /// <summary>勝敗やKO時は通常完了と区別して、次の行動を始めずに中断する。</summary>
        public void StopProcessing()
        {
            ActionTimer.Stop();
            actionController.Stop();
            if (actionActor != null) actionActor.GridMovement.SetMoveIntervalMultiplier(1f);
            currentCommand?.Finish();
            currentCommand = null;
            executingAction = null;
            executionCompleted = null;
            enemyActionCompleted = null;
            actionActor = null;
            isActionRunning = false;
            isEnemyActionRunning = false;
            EndPlanning();
        }

        private void OnDisable()
        {
            StopProcessing();
        }

        private void LateUpdate()
        {
            actionController.UpdateAttackRange();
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
            if (IsBattleBlocked() || plannedAction.Actor.BattleUnit.Health.IsKnockedOut) return;
            planningStage = PlanningStage.None;
            PlannedActionSelected?.Invoke(plannedAction);
        }

        // PlanningとExecutionの内容を確認するための最小限のUIを表示する。
        private void OnGUI()
        {
            if (IsBattleBlocked()) return;
            if (planningActor != null)
            {
                DrawPlanning();
                return;
            }

            if (currentCommand != null && (executingAction != null || isEnemyActionRunning))
            {
                DrawExecution();
            }
        }

        private void DrawPlanning()
        {
            GUI.Box(new Rect(CommandPanelLeft, 12f, CommandPanelWidth, 208f), "コマンド計画");
            GUI.Label(new Rect(CommandPanelContentLeft, 36f, 196f, 18f), $"Planning中：{planningActor.DisplayName}");
            if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseDown)
            {
                useKeyboardFocusInfo = false;
            }

            hoveredSelectionInfo = null;
            focusedSelectionInfo = null;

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

            HandlePlanningFocusNavigation();
            var selectionInfo = useKeyboardFocusInfo
                ? focusedSelectionInfo ?? hoveredSelectionInfo
                : hoveredSelectionInfo ?? focusedSelectionInfo;
            DrawSelectionInfo(selectionInfo ?? "項目にカーソルを合わせるか、Tabキーで選択してください。");
        }

        private void DrawBasicCommandSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "コマンドを選択");

            if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 80f, 93f, 22f), "ADVANCE", "command-advance",
                    "ADVANCE\nキャラクターの能力を選択します。\n次：ADVANCE / DESIRE / SKILLの選択へ。"))
            {
                planningStage = PlanningStage.Advance;
            }

            if (DrawPlanningButton(new Rect(CommandPanelContentLeft + 103f, 80f, 93f, 22f), "ACTION", "command-action",
                    "ACTION\n実行時：グリッド上で移動し、敵との新規接触でHIT。\n計画確定後：次のメンバーの選択へ。"))
            {
                SelectBasicCommand(CommandType.Action);
            }

            if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 110f, 93f, 22f), "GUARD", "command-guard",
                    "GUARD\n実行時：確認用の仮処理。\n正式なダメージ軽減は未実装です。"))
            {
                SelectBasicCommand(CommandType.Guard);
            }

            if (DrawPlanningButton(new Rect(CommandPanelContentLeft + 103f, 110f, 93f, 22f), "ITEM", "command-item",
                    "ITEM\n実行時：確認用の仮処理。\nアイテムの選択・効果は未実装です。"))
            {
                SelectBasicCommand(CommandType.Item);
            }
        }

        private void DrawAdvanceSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "ADVANCEを選択");
            var advanceInfo = $"ADVANCE：{planningActor.AdvanceName}\nDESIRE：{planningActor.DesireName}\n次：DESIREの選択へ。";
            if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), planningActor.AdvanceName,
                    "advance", advanceInfo))
            {
                planningStage = PlanningStage.Desire;
            }

            DrawBackToCommandButton();
        }

        private void DrawDesireSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), $"{planningActor.AdvanceName}：DESIREを選択");
            var desireInfo = planningActor.DenebState != null
                ? "DESIRE：デネブ\nADVANCE：はくちょう座 / 変身\n効果：変身して機動力上昇。未変身から発動すると、そのままACTIONへ移行。変身はターンをまたいで維持。変身中はSKILL『突進』を使用可能。\n次：変身の選択へ。"
                : $"DESIRE：{planningActor.DesireName}\nADVANCE：{planningActor.AdvanceName} / 道具\n次：SKILLの選択へ。";
            if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), planningActor.DesireName,
                    "desire", desireInfo))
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
                if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), "変身", "skill-transform",
                        "デネブ：変身\n実行時：デネブ形態へ変身し、同じ行動の中でACTIONを開始。機動力が上昇し、突進を使用可能。変身はターンをまたいで維持。\nACTION終了時に予定行動が完了します。"))
                {
                    SubmitDenebTransformation();
                }

                DrawBackToCommandButton();
                return;
            }

            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "SKILLを選択");
            if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 80f, 196f, 22f), planningActor.SupportSkillName,
                    "skill-support", "SKILL：テンポアップ\nDESIRE：ベガ\n対象：味方1人。移動間隔を短縮し、デネブの速度上昇と併用可能。対象の次の2回の完了行動が持続基準。\n次：対象の選択へ。"))
            {
                planningStage = PlanningStage.Target;
            }

            DrawBackToCommandButton();
        }

        private void DrawTargetSelection()
        {
            GUI.Label(new Rect(CommandPanelContentLeft, 57f, 196f, 18f), "テンポアップの対象を選択");
            var targets = planningTargets;
            for (var index = 0; index < targets.Count; index++)
            {
                var target = targets[index];
                if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 80f + index * 28f, 196f, 22f),
                        target.DisplayName, $"target-{index}",
                        $"テンポアップ\n対象：{target.DisplayName}\n実行時：対象の移動間隔を短縮し、次の2回の完了行動を数えます。\n確定後：次のメンバーの計画へ。"))
                {
                    SubmitTempoUp(target);
                    return;
                }
            }

            DrawBackToCommandButton();
        }

        private void DrawBackToCommandButton()
        {
            if (DrawPlanningButton(new Rect(CommandPanelContentLeft, 170f, 196f, 20f),
                    "コマンド選択へ戻る", "back", "選択を確定せず、メインコマンドへ戻ります。"))
            {
                planningStage = PlanningStage.Command;
            }
        }

        // ボタンの名前を選択情報と結び付け、マウスとキーボードの両方から同じ説明を参照する。
        private bool DrawPlanningButton(Rect rect, string label, string controlName, string info)
        {
            GUI.SetNextControlName(controlName);
            var clicked = GUI.Button(rect, label);

            if (rect.Contains(Event.current.mousePosition))
            {
                hoveredSelectionInfo = info;
            }

            if (GUI.GetNameOfFocusedControl() == controlName)
            {
                focusedSelectionInfo = info;
            }

            return clicked;
        }

        private void HandlePlanningFocusNavigation()
        {
            if (Event.current.type != EventType.KeyDown)
            {
                return;
            }

            var forward = Event.current.keyCode == KeyCode.Tab && !Event.current.shift
                || Event.current.keyCode == KeyCode.DownArrow
                || Event.current.keyCode == KeyCode.RightArrow;
            var backward = Event.current.keyCode == KeyCode.Tab && Event.current.shift
                || Event.current.keyCode == KeyCode.UpArrow
                || Event.current.keyCode == KeyCode.LeftArrow;

            if (!forward && !backward)
            {
                return;
            }

            var controlNames = GetPlanningControlNames();
            var currentIndex = Array.IndexOf(controlNames, GUI.GetNameOfFocusedControl());
            var nextIndex = currentIndex < 0
                ? forward ? 0 : controlNames.Length - 1
                : forward
                    ? (currentIndex + 1) % controlNames.Length
                    : (currentIndex + controlNames.Length - 1) % controlNames.Length;
            GUI.FocusControl(controlNames[nextIndex]);
            useKeyboardFocusInfo = true;
            Event.current.Use();
        }

        private string[] GetPlanningControlNames()
        {
            switch (planningStage)
            {
                case PlanningStage.Command:
                    return new[] { "command-advance", "command-action", "command-guard", "command-item" };
                case PlanningStage.Advance:
                    return new[] { "advance", "back" };
                case PlanningStage.Desire:
                    return new[] { "desire", "back" };
                case PlanningStage.Skill:
                    return planningActor.DenebState != null && planningActor.DenebState.IsTransformed
                        ? new[] { "back" }
                        : new[] { planningActor.DenebState != null ? "skill-transform" : "skill-support", "back" };
                case PlanningStage.Target:
                    var names = new string[planningTargets.Count + 1];
                    for (var index = 0; index < planningTargets.Count; index++)
                    {
                        names[index] = $"target-{index}";
                    }

                    names[planningTargets.Count] = "back";
                    return names;
                default:
                    return new[] { "back" };
            }
        }

        private void DrawSelectionInfo(string info)
        {
            // 画面下のHP領域を避け、選択情報は既存のスクロールで確認する。
            var panelHeight = Mathf.Max(90f, Mathf.Min(250f, Screen.height - 326f));
            GUI.Box(new Rect(CommandPanelLeft, 226f, CommandPanelWidth, panelHeight), "選択情報");

            if (lastSelectionInfo != info)
            {
                selectionInfoScroll = Vector2.zero;
                lastSelectionInfo = info;
            }

            var style = new GUIStyle(GUI.skin.label) { wordWrap = true };
            var content = new GUIContent(info);
            var contentHeight = Mathf.Max(panelHeight - 34f, style.CalcHeight(content, 180f) + 8f);
            selectionInfoScroll = GUI.BeginScrollView(
                new Rect(CommandPanelContentLeft, 250f, 196f, panelHeight - 34f),
                selectionInfoScroll,
                new Rect(0f, 0f, 180f, contentHeight));
            GUI.Label(new Rect(0f, 0f, 180f, contentHeight), content, style);
            GUI.EndScrollView();
        }

        private void DrawExecution()
        {
            GUI.Box(new Rect(CommandPanelLeft, 12f, CommandPanelWidth, 190f),
                isEnemyActionRunning ? "Enemy ACTION" : "コマンド実行");
            var actionText = isEnemyActionRunning
                ? $"敵が追跡中\n操作：{actionActor.DisplayName}（WASD）"
                : executingAction.GetDisplayText();
            if (!isEnemyActionRunning && isActionRunning && executingAction.CommandType == CommandType.Advance)
            {
                actionText += " → ACTION中";
            }

            GUI.Label(new Rect(CommandPanelContentLeft, 36f, 196f, 58f), actionText,
                new GUIStyle(GUI.skin.label) { wordWrap = true });
            GUI.Label(new Rect(CommandPanelContentLeft, 97f, 196f, 18f), $"状態：{currentCommand.State}");

            if (!isEnemyActionRunning && isActionRunning && executingAction.Actor.DenebState != null
                && executingAction.Actor.DenebState.IsTransformed)
            {
                GUI.Label(new Rect(CommandPanelContentLeft, 118f, 196f, 18f), GetDashStatusText(executingAction.Actor.DenebState));
            }

            // ACTIONは時間切れで完了する。手動終了は未実装コマンドの確認用にのみ残す。
            if (!isActionRunning && currentCommand.State == CommandState.Executing
                && GUI.Button(new Rect(CommandPanelContentLeft, 150f, 196f, 22f), "コマンド処理を終了"))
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
