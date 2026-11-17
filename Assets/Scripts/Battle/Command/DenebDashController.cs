using System;
using System.Collections.Generic;
using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// リアルタイム操作中の突進入力・経路と、通過時の味方側接触を扱う。敵側接触の効果は各行動側に任せる。
    /// </summary>
    internal sealed class DenebDashController
    {
        private readonly List<GridCoordinate> dashPath = new List<GridCoordinate>();
        private PartyMember actor;
        private BattleUnit enemy;
        private DamagePower contactPower;
        private Action<GridCoordinate> applyBodyContact;
        private BattleResultController battleResult;

        private bool CanDash => actor != null && actor.GridMovement.IsMovementInputEnabled
            && actor.DenebState != null && actor.DenebState.IsDashAvailable
            && !actor.BattleUnit.Health.IsKnockedOut && !enemy.Health.IsKnockedOut;

        public void Begin(PartyMember member, BattleUnit enemyUnit, DamagePower power,
            BattleResultController result, Action<GridCoordinate> bodyContact)
        {
            actor = member;
            enemy = enemyUnit;
            contactPower = power;
            battleResult = result;
            applyBodyContact = bodyContact;
            UpdatePreview();
        }

        public void Stop()
        {
            if (actor != null && actor.BattleUnit != null && actor.BattleUnit.Grid != null)
                actor.BattleUnit.Grid.ClearAttackRange(false);
            actor = null;
            applyBodyContact = null;
            dashPath.Clear();
        }

        public void UpdateInput()
        {
            if (CanDash && Input.GetKeyDown(KeyCode.Return)) ExecuteDash();
        }

        private void ExecuteDash()
        {
            if (!CanDash) return;
            CalculateDashPath();
            if (dashPath.Count == 0 || !actor.DenebState.TryConsumeDashCharge()) return;

            var player = actor.BattleUnit;
            var didHit = false;
            for (var index = 0; index < dashPath.Count; index++)
            {
                var origin = player.GridPosition;
                var destination = dashPath[index];
                if (!player.TryMoveTo(destination)) break;

                var overlapsEnemy = destination.Equals(enemy.GridPosition);
                if (overlapsEnemy && !didHit)
                {
                    didHit = true;
                    DamageResolver.ApplyContactDamage(player, enemy, contactPower);
                    Debug.Log("突進経路上で接触HIT!");
                }

                // 通常接触側は効果だけを適用する。同じセルで双方の効果が揃ってから勝敗を確定する。
                applyBodyContact?.Invoke(origin);
                if (overlapsEnemy && battleResult != null && !battleResult.ResolveAfterDamage()) return;

                // 水砲中に押し戻されたら、元の経路の続きへ飛ばない。
                if (!player.GridPosition.Equals(destination)) break;
            }
        }

        public void UpdatePreview()
        {
            if (actor == null) return;
            if (!CanDash)
            {
                actor.BattleUnit.Grid.ClearAttackRange(false);
                return;
            }

            CalculateDashPath();
            actor.BattleUnit.Grid.ShowAttackRange(dashPath, false);
        }

        // 青色予告と実行で同じ経路計算を使う。接触・KOによる中断は実行時に判定する。
        private void CalculateDashPath()
        {
            dashPath.Clear();
            var player = actor.BattleUnit;
            var position = player.GridPosition;
            var direction = actor.GridMovement.FacingDirection;
            for (var step = 0; step < actor.DenebState.DashDistance; step++)
            {
                position = position.Offset(direction.Column, direction.Row);
                if (!player.Grid.Contains(position)) break;
                dashPath.Add(position);
            }
        }
    }
}
