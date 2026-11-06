using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ACTION中の移動受付、接触HIT、敵の検証用移動を管理する。
    /// 実行するパーティメンバーはExecution時に受け取り、Planning時にはグリッドへ影響を与えない。
    /// </summary>
    public sealed class ActionController
    {
        private BattleUnit playerUnit;
        private PlayerGridMovement playerGridMovement;
        private BattleUnit enemyUnit;
        private EnemyActionMovement enemyActionMovement;
        private readonly DenebDashController dash = new DenebDashController();
        private bool isActionActive;
        private bool isEnemyAction;
        private bool isTouchingEnemy;
        private int hitCount;
        private float nextEnemyMoveTime;
        private BattleResultController battleResult;
        private int playerContactDamage;
        private int enemyContactDamage;
        private int dashDamage;

        /// <summary>
        /// ACTIONで共通利用する敵ユニットを設定する。
        /// プレイヤー側の対象は、実行する予定行動ごとに設定する。
        /// </summary>
        public void Initialize(BattleUnit enemy)
        {
            enemyUnit = enemy;
        }

        /// <summary>正式な計算式を持ち込まず、HIT種別ごとの検証値と適用後の判定先を設定する。</summary>
        public void ConfigureDamage(BattleResultController result, int playerDamage, int enemyDamage, int denebDashDamage)
        {
            battleResult = result;
            playerContactDamage = playerDamage;
            enemyContactDamage = enemyDamage;
            dashDamage = denebDashDamage;
        }

        /// <summary>
        /// 指定メンバーのACTIONを開始し、グリッド移動入力を受け付ける。
        /// </summary>
        public void Execute(CommandData command, PartyMember actor, float enemyMoveInterval)
        {
            BeginAction(command, actor, enemyMoveInterval, false);
        }

        /// <summary>
        /// グリッド上の味方を交代させず、敵が追い、味方が逃げる検証用ACTIONを開始する。
        /// 入力・移動間隔・接触状態の初期化と終了処理はPlayer ACTIONと共用する。
        /// </summary>
        public void ExecuteEnemy(CommandData command, PartyMember target, float enemyMoveInterval)
        {
            BeginAction(command, target, enemyMoveInterval, true);
        }

        private void BeginAction(CommandData command, PartyMember actor, float enemyMoveInterval, bool enemyAction)
        {
            playerUnit = actor.BattleUnit;
            playerGridMovement = actor.GridMovement;
            enemyActionMovement = new EnemyActionMovement(playerUnit, enemyUnit);

            // 変身から続くACTIONでは、同じ予定行動のExecuting状態を引き継ぐ。
            if (command.State == CommandState.Waiting)
            {
                command.BeginExecution();
            }
            isActionActive = true;
            isEnemyAction = enemyAction;
            isTouchingEnemy = IsTouchingEnemy();
            hitCount = 0;
            nextEnemyMoveTime = Time.time + enemyMoveInterval;
            enemyActionMovement.ResetMovementCycle();
            playerGridMovement.SetInitialFacingTowards(enemyUnit.GridPosition);
            playerGridMovement.Moved += HandlePlayerMoved;
            playerGridMovement.SetMovementInputEnabled(true);
            dash.Begin(actor, enemyUnit, dashDamage, battleResult, HandleDashStep);
            Debug.Log(isEnemyAction
                ? $"Enemy ACTIONを開始しました。追跡対象：{actor.DisplayName}"
                : $"{actor.DisplayName}のACTIONを開始しました。");
        }

        /// <summary>
        /// ACTIONを終了し、実行メンバーの移動入力と移動成功の通知を停止する。
        /// </summary>
        public void Finish(CommandData command)
        {
            Stop();
            command.Finish();
        }

        /// <summary>勝敗・KO・シーン終了による中断では、予定行動の完了を通知しない。</summary>
        public void Stop()
        {
            isActionActive = false;
            nextEnemyMoveTime = 0f;
            isTouchingEnemy = false;
            hitCount = 0;
            if (playerGridMovement != null)
            {
                playerGridMovement.Moved -= HandlePlayerMoved;
                playerGridMovement.SetMovementInputEnabled(false);
            }
            dash.Stop();
            isEnemyAction = false;
        }

        /// <summary>
        /// ACTION中の敵移動タイマーを更新する。
        /// 敵の移動先選択とは分離し、プレイヤー入力に依存せず敵が移動するために使用する。
        /// </summary>
        public void UpdateAction(float enemyMoveInterval)
        {
            if (!isActionActive)
            {
                return;
            }

            dash.UpdateInput();

            // 突進による撃破でStopが同期的に呼ばれる場合、残りの敵移動を行わない。
            if (!isActionActive) return;

            if (Time.time >= nextEnemyMoveTime)
            {
                if (isEnemyAction)
                {
                    enemyActionMovement.MoveTowardsPlayer();
                    CheckContact();
                    if (!isActionActive) return;
                }
                else
                {
                    enemyActionMovement.MoveOnce();
                    isTouchingEnemy = IsTouchingEnemy();
                }
                nextEnemyMoveTime = Time.time + enemyMoveInterval;
            }
        }

        private void HandlePlayerMoved()
        {
            if (!isActionActive)
            {
                return;
            }

            CheckContact();
        }

        // 両側の移動後に同じ接触状態を更新し、同一セルの継続と再接触を区別する。
        private void CheckContact()
        {
            if (ApplyContactDamage()) battleResult?.ResolveAfterDamage();
        }

        private bool ApplyContactDamage()
        {
            var wasTouching = isTouchingEnemy;
            isTouchingEnemy = IsTouchingEnemy();
            if (isTouchingEnemy && !wasTouching)
            {
                hitCount++;
                Debug.Log(isEnemyAction ? $"Enemy HIT! 回数: {hitCount}" : $"HIT! 回数: {hitCount}");
                DamageResolver.ApplyDamage(isEnemyAction ? playerUnit : enemyUnit,
                    isEnemyAction ? enemyContactDamage : playerContactDamage);
                return true;
            }
            return false;
        }

        private void HandleDashStep(GridCoordinate origin)
        {
            // 味方ACTIONでは通常攻撃を重ねないが、次の通常移動に備えて接触状態は更新する。
            if (isEnemyAction) ApplyContactDamage();
            else isTouchingEnemy = IsTouchingEnemy();
        }

        /// <summary>
        /// 通常移動と向きの更新が終わった後、現時点で使用可能な突進の範囲を表示する。
        /// ストック切れなどで発動できない場合は青色予告を解除する。
        /// </summary>
        public void UpdateAttackRange()
        {
            dash.UpdatePreview();
        }

        private bool IsTouchingEnemy()
        {
            return playerUnit.GridPosition.Equals(enemyUnit.GridPosition);
        }
    }
}
