using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ACTION中の移動受付、接触時の確認用HIT、敵の検証用移動を管理する。
    /// 敵の移動ルールはEnemyActionMovementへ委譲し、ACTION固有の開始・終了処理に集中させる。
    /// </summary>
    public sealed class ActionController
    {
        private PlayerGridMovement playerGridMovement;
        private BattleUnit playerUnit;
        private BattleUnit enemyUnit;
        private EnemyActionMovement enemyActionMovement;
        private DenebAdvanceState denebState;
        private bool isActionActive;
        private bool isTouchingEnemy;
        private bool isDashing;
        private int hitCount;
        private float nextEnemyMoveTime;

        /// <summary>
        /// ACTIONで利用するプレイヤー入力と、接触・敵移動の対象ユニットを設定する。
        /// </summary>
        public void Initialize(PlayerGridMovement movement, BattleUnit player, BattleUnit enemy, DenebAdvanceState state)
        {
            playerGridMovement = movement;
            playerUnit = player;
            enemyUnit = enemy;
            denebState = state;
            enemyActionMovement = new EnemyActionMovement(playerUnit, enemyUnit);
        }

        /// <summary>
        /// ACTIONを開始し、プレイヤーのグリッド移動入力を受け付ける。
        /// </summary>
        public void Execute(CommandData command, float enemyMoveInterval)
        {
            command.BeginExecution();
            isActionActive = true;
            isTouchingEnemy = IsTouchingEnemy();
            isDashing = false;
            hitCount = 0;
            nextEnemyMoveTime = Time.time + enemyMoveInterval;
            enemyActionMovement.ResetMovementCycle();
            playerGridMovement.SetInitialFacingTowards(enemyUnit.GridPosition);
            playerGridMovement.Moved += HandlePlayerMoved;
            playerGridMovement.SetMovementInputEnabled(true);
            Debug.Log("ACTIONを開始しました。");
        }

        /// <summary>
        /// ACTIONを終了し、移動入力と移動成功の通知を停止する。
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
            if (!denebState.IsDashAvailable || !Input.GetKeyDown(KeyCode.Return))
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
