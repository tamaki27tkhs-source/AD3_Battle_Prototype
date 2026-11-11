using AD3.Battle.Command;
using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle
{
    /// <summary>既存コマンド表示と分離し、画面下の左右にHP、中央にACTION残時間を示す仮UI。</summary>
    public sealed class BattleHUDController : MonoBehaviour
    {
        private PartyController party;
        private BattleUnit enemy;
        private CommandController commands;

        public void Initialize(PartyController partyController, BattleUnit enemyUnit, CommandController commandController)
        {
            party = partyController;
            enemy = enemyUnit;
            commands = commandController;
        }

        private void OnGUI()
        {
            if (party == null) return;
            var height = 30f + party.Members.Count * 22f;
            var top = Screen.height - height - 12f;
            GUI.Box(new Rect(12f, top, 260f, height), "Party HP");
            for (var i = 0; i < party.Members.Count; i++)
            {
                var member = party.Members[i];
                var marker = member == party.ActiveGridMember ? "▶ " : "";
                var guard = member.BattleUnit.IsGuarding ? " GUARD" : "";
                GUI.Label(new Rect(22f, top + 24f + i * 22f, 240f, 22f),
                    marker + GetHealthText(member.DisplayName, member.BattleUnit.Health) + guard);
            }
            GUI.Box(new Rect(Screen.width - 232f, top, 220f, 54f), "Enemy HP");
            GUI.Label(new Rect(Screen.width - 222f, top + 24f, 200f, 22f), GetHealthText("シーサーペント", enemy.Health));

            var timer = commands.ActionTimer;
            if (!timer.IsRunning) return;
            var left = Screen.width * 0.5f - 100f;
            GUI.Label(new Rect(left, Screen.height - 58f, 200f, 22f), $"ACTION 残り {timer.RemainingTime:F1}秒");
            GUI.Box(new Rect(left, Screen.height - 32f, 200f, 18f), "");
            var previousColor = GUI.color;
            GUI.color = Color.cyan;
            GUI.DrawTexture(new Rect(left + 2f, Screen.height - 30f, 196f * timer.NormalizedRemaining, 14f), Texture2D.whiteTexture);
            GUI.color = previousColor;
        }

        private static string GetHealthText(string name, BattleHealth health)
        {
            return $"{name} {health.CurrentHP} / {health.MaxHP}" + (health.IsKnockedOut ? " KO" : "");
        }
    }
}
