using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ACTION中の移動受付、接触時の確認用HIT、敵の検証用移動を管理する。
    /// 実行するパーティメンバーはExecution時に受け取り、Planning時にはグリッドへ影響を与えない。
    /// </summary>
    public sealed class ActionController
    {
        private BattleUnit playerUnit;
        private PlayerGridMovement playerGridMovement;
        private BattleUnit enemyUnit;
        private EnemyActionMovement enemyActionMovement;
        private DenebAdvanceState denebState;
        private bool isActionActive;
        private bool isTouchingEnemy;
        private bool isDashing;
        private int hitCount;
        private float nextEnemyMoveTime;

        /// <summary>
        /// ACTIONで共通利用する敵ユニットを設定する。
        /// プレイヤー側の対象は、実行する予定行動ごとに設定する。
        /// </summary>
        public void Initialize(BattleUnit enemy)
        {
            enemyUnit = enemy;
        }

        /// <summary>
        /// 指定メンバーのACTIONを開始し、グリッド移動入力を受け付ける。
        /// </summary>
        public void Execute(CommandData command, PartyMember actor, float enemyMoveInterval)
        {
            playerUnit = actor.BattleUnit;
            playerGridMovement = actor.GridMovement;
            denebState = actor.DenebState;
            enemyActionMovement = new EnemyActionMovement(playerUnit, enemyUnit);

            // 変身から続くACTIONでは、同じ予定行動のExecuting状態を引き継ぐ。
            if (command.State == CommandState.Waiting)
            {
                command.BeginExecution();
            }
            isActionActive = true;
            isTouchingEnemy = IsTouchingEnemy();
            isDashing = false;
            hitCount = 0;
            nextEnemyMoveTime = Time.time + enemyMoveInterval;
            enemyActionMovement.ResetMovementCycle();
            playerGridMovement.SetInitialFacingTowards(enemyUnit.GridPosition);
            playerGridMovement.Moved += HandlePlayerMoved;
            playerGridMovement.SetMovementInputEnabled(true);
            Debug.Log($"{actor.DisplayName}のACTIONを開始しました。");
        }

        /// <summary>
        /// ACTIONを終了し、実行メンバーの移動入力と移動成功の通知を停止する。
        /// </summary>
        public void Finish(CommandData command)
        {
            isActionActive = false;
            nextEnemyMoveTime = 0f;
            isTouchingEnemy = false;
            isDashing = false;
            hitCount = 0;
            playerGridMovement.Moved -= HandlePlayerMoved;
            playerGridMovement.SetMovementInputEnabled(false);
            command.Finish();
            Debug.Log("ACTIONが完了しました。");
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

            TryStartDash();

            if (Time.time >= nextEnemyMoveTime)
            {
                enemyActionMovement.MoveOnce();
                nextEnemyMoveTime = Time.time + enemyMoveInterval;
                isTouchingEnemy = IsTouchingEnemy();
            }
        }

        private void HandlePlayerMoved()
        {
            if (!isActionActive || isDashing)
            {
                return;
            }

            if (IsTouchingEnemy() && !isTouchingEnemy)
            {
                hitCount++;
                Debug.Log($"HIT! 回数: {hitCount}");
            }

            // 接触状態を記録して、同じセルに留まっている間の連続HITを防ぐ。
            isTouchingEnemy = IsTouchingEnemy();
        }

        private void TryStartDash()
        {
            if (denebState == null || !denebState.IsDashAvailable || !Input.GetKeyDown(KeyCode.Return))
            {
                return;
            }

            var firstTargetPosition = playerUnit.GridPosition.Offset(
                playerGridMovement.FacingDirection.Column,
                playerGridMovement.FacingDirection.Row);

            // グリッド外へ出る突進ではストックを消費しない。
            if (!playerUnit.Grid.Contains(firstTargetPosition) || !denebState.TryConsumeDashCharge())
            {
                return;
            }

            isDashing = true;
            var didHitDuringDash = false;

            for (var step = 0; step < denebState.DashDistance; step++)
            {
                var targetPosition = playerUnit.GridPosition.Offset(
                    playerGridMovement.FacingDirection.Column,
                    playerGridMovement.FacingDirection.Row);

                if (!playerUnit.TryMoveTo(targetPosition))
                {
                    break;
                }

                if (!didHitDuringDash && IsTouchingEnemy())
                {
                    didHitDuringDash = true;
                    hitCount++;
                    Debug.Log($"突進HIT! 回数: {hitCount}");
                }
            }

            isDashing = false;
            isTouchingEnemy = IsTouchingEnemy();
        }

        private bool IsTouchingEnemy()
        {
            return playerUnit.GridPosition.Equals(enemyUnit.GridPosition);
        }
    }
}
