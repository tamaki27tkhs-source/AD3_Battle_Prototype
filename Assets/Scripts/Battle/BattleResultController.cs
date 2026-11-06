using System.Collections.Generic;
using AD3.Battle.Command;
using AD3.Battle.Party;
using AD3.Battle.Turn;
using UnityEngine;

namespace AD3.Battle
{
    /// <summary>
    /// ダメージ適用後の勝敗と、グリッド上の戦闘不能に伴う出撃者選択を扱う。
    /// 攻撃側が同一イベントのダメージをすべて適用してから呼ぶことで、同時全滅も敗北にできる。
    /// </summary>
    public sealed class BattleResultController : MonoBehaviour
    {
        public enum BattleResult { Ongoing, Victory, Defeat }

        private PartyController party;
        private BattleUnit enemy;
        private TurnController turns;
        private PartyTurnController partyTurns;
        private EnemyTurnController enemyTurns;
        private CommandController commands;

        public BattleResult Result { get; private set; }
        public bool IsBattleOver => Result != BattleResult.Ongoing;
        public bool IsSelectingReplacement { get; private set; }

        public void Initialize(PartyController partyController, BattleUnit enemyUnit, TurnController turnController,
            PartyTurnController partyTurnController, EnemyTurnController enemyTurnController, CommandController commandController)
        {
            party = partyController;
            enemy = enemyUnit;
            turns = turnController;
            partyTurns = partyTurnController;
            enemyTurns = enemyTurnController;
            commands = commandController;
        }

        /// <summary>勝敗を通常の完了通知より先に確定し、KO後の処理継続を防ぐ。</summary>
        public bool ResolveAfterDamage()
        {
            if (IsBattleOver || IsSelectingReplacement) return false;

            var hasSurvivor = false;
            foreach (var member in party.Members)
                hasSurvivor |= !member.BattleUnit.Health.IsKnockedOut;

            if (!hasSurvivor || enemy.Health.IsKnockedOut)
            {
                // 両陣営が全滅した場合も、味方の生存判定を優先して敗北とする。
                Result = !hasSurvivor ? BattleResult.Defeat : BattleResult.Victory;
                turns.StopBattle();
                partyTurns.StopTurn();
                StopRealtimeActions();
                foreach (var member in party.Members)
                    if (member.DenebState != null) member.DenebState.enabled = false;
                Debug.Log(Result == BattleResult.Victory ? "勝利" : "敗北");
                return false;
            }

            if (party.ActiveGridMember.BattleUnit.Health.IsKnockedOut)
            {
                IsSelectingReplacement = true;
                StopRealtimeActions();
                Debug.Log("グリッド上のメンバーがKO。次の出撃者を選択してください。");
                return false;
            }

            return true;
        }

        private void StopRealtimeActions()
        {
            // 通常完了のコールバックを出さず、選択待ちや戦闘終了を飛び越えないようにする。
            enemyTurns.CancelTurn();
            commands.StopProcessing();
            foreach (var member in party.Members)
            {
                member.GridMovement.SetMovementInputEnabled(false);
                member.GridMovement.SetMoveIntervalMultiplier(1f);
            }
            enemy.Grid.ClearAttackRange();
        }

        /// <summary>プレイヤーが選んだ生存者へ、KO位置をそのまま引き継ぐ。</summary>
        public void SelectReplacement(PartyMember member)
        {
            if (!IsSelectingReplacement || IsBattleOver || member == null
                || member.BattleUnit.Health.IsKnockedOut) return;

            var belongsToParty = false;
            foreach (var candidate in party.Members) belongsToParty |= candidate == member;
            if (!belongsToParty) return;

            var position = party.ActiveGridMember.BattleUnit.GridPosition;
            if (enemy.GridPosition.Equals(position))
            {
                var candidates = new List<GridCoordinate>();
                var offsets = new[] { new GridCoordinate(0, 1), new GridCoordinate(0, -1),
                    new GridCoordinate(-1, 0), new GridCoordinate(1, 0) };
                foreach (var offset in offsets)
                {
                    var target = position.Offset(offset.Column, offset.Row);
                    if (enemy.Grid.Contains(target)) candidates.Add(target);
                }
                if (candidates.Count > 0)
                    enemy.TryMoveTo(candidates[Random.Range(0, candidates.Count)]);
                else
                    // 退避先がない特殊なグリッドでも、再試行せず安全に現位置へ留める。
                    Debug.LogWarning("Enemyの退避先がないため、同一セルのまま交代します。");
            }

            party.PrepareMemberForAction(member);
            IsSelectingReplacement = false;
            turns.EndEnemyTurn();
        }

        private void OnGUI()
        {
            if (IsBattleOver)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 100f, 12f, 200f, 44f),
                    Result == BattleResult.Victory ? "勝利" : "敗北");
                return;
            }
            if (!IsSelectingReplacement) return;

            var left = Screen.width - 232f;
            GUI.Box(new Rect(left, 12f, 220f, 42f + party.Members.Count * 30f), "次の出撃者を選択");
            var row = 0;
            foreach (var member in party.Members)
            {
                if (member.BattleUnit.Health.IsKnockedOut) continue;
                if (GUI.Button(new Rect(left + 12f, 40f + row++ * 30f, 196f, 24f), member.DisplayName))
                {
                    SelectReplacement(member);
                    return;
                }
            }
        }
    }
}
