using System.Collections.Generic;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// Player ACTION中の逃走先と、Enemy ACTION中の追跡先を選ぶ。
    /// 移動タイミングを持たず、敵がどこへ移動するかだけを決定する。
    /// </summary>
    public sealed class EnemyActionMovement
    {
        private readonly BattleUnit playerUnit;
        private readonly BattleUnit enemyUnit;
        private int normalMoveCount;
        private int normalMovesBeforeRandom;

        /// <summary>
        /// 追跡対象のプレイヤーと、移動する敵を設定する。
        /// </summary>
        public EnemyActionMovement(BattleUnit player, BattleUnit enemy)
        {
            playerUnit = player;
            enemyUnit = enemy;
            ResetMovementCycle();
        }

        /// <summary>
        /// ACTION用の通常逃走またはランダム移動を1回実行する。
        /// </summary>
        public void MoveOnce()
        {
            if (normalMoveCount >= normalMovesBeforeRandom)
            {
                MoveRandomly();
                ResetMovementCycle();
                return;
            }

            MoveAwayFromPlayer();
            normalMoveCount++;
        }

        /// <summary>
        /// Enemy ACTIONでは味方セルも候補に含め、最短のマンハッタン距離になる隣接セルへ進む。
        /// 逃走用のランダム行動サイクルは追跡には使用しない。
        /// </summary>
        public void MoveTowardsPlayer()
        {
            var candidates = GetAdjacentPositions(true);
            if (candidates.Count == 0)
            {
                return;
            }

            var nearestCandidates = new List<GridCoordinate>();
            var nearestDistance = int.MaxValue;
            foreach (var candidate in candidates)
            {
                var distance = GetManhattanDistance(candidate, playerUnit.GridPosition);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestCandidates.Clear();
                    nearestCandidates.Add(candidate);
                }
                else if (distance == nearestDistance)
                {
                    nearestCandidates.Add(candidate);
                }
            }

            enemyUnit.TryMoveTo(nearestCandidates[Random.Range(0, nearestCandidates.Count)]);
        }

        private void MoveAwayFromPlayer()
        {
            var candidates = GetAdjacentPositions();
            if (candidates.Count == 0)
            {
                return;
            }

            var furthestCandidates = new List<GridCoordinate>();
            var furthestDistance = int.MinValue;

            foreach (var candidate in candidates)
            {
                var distance = GetManhattanDistance(candidate, playerUnit.GridPosition);
                if (distance > furthestDistance)
                {
                    furthestDistance = distance;
                    furthestCandidates.Clear();
                    furthestCandidates.Add(candidate);
                }
                else if (distance == furthestDistance)
                {
                    furthestCandidates.Add(candidate);
                }
            }

            enemyUnit.TryMoveTo(furthestCandidates[Random.Range(0, furthestCandidates.Count)]);
        }

        private void MoveRandomly()
        {
            var candidates = GetAdjacentPositions();
            if (candidates.Count == 0)
            {
                return;
            }

            enemyUnit.TryMoveTo(candidates[Random.Range(0, candidates.Count)]);
        }

        private List<GridCoordinate> GetAdjacentPositions(bool includePlayerCell = false)
        {
            var candidates = new List<GridCoordinate>();
            var grid = enemyUnit.Grid;
            var enemyPosition = enemyUnit.GridPosition;
            var offsets = new[]
            {
                new GridCoordinate(0, 1),
                new GridCoordinate(0, -1),
                new GridCoordinate(-1, 0),
                new GridCoordinate(1, 0),
            };

            foreach (var offset in offsets)
            {
                var candidate = enemyPosition.Offset(offset.Column, offset.Row);
                if (!grid.Contains(candidate))
                {
                    continue;
                }

                // Player ACTIONの逃走では接触を避け、Enemy ACTIONの追跡では接触を許可する。
                if (!includePlayerCell && candidate.Equals(playerUnit.GridPosition))
                {
                    continue;
                }

                candidates.Add(candidate);
            }

            return candidates;
        }

        private static int GetManhattanDistance(GridCoordinate first, GridCoordinate second)
        {
            return Mathf.Abs(first.Column - second.Column) + Mathf.Abs(first.Row - second.Row);
        }

        /// <summary>
        /// ACTION開始時に通常逃走とランダム移動の検証サイクルを初期化する。
        /// </summary>
        public void ResetMovementCycle()
        {
            normalMoveCount = 0;
            normalMovesBeforeRandom = Random.Range(2, 5);
        }
    }
}
