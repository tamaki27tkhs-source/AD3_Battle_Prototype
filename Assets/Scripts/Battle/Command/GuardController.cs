using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// GUARDの予定行動を実行し、本人にだけ敵ターン終了までの防御状態を付与する。
    /// </summary>
    public sealed class GuardController
    {
        /// <summary>
        /// 防御を付与して予定行動を完了する。解除はターン進行側が担当する。
        /// </summary>
        public void Execute(CommandData command, BattleUnit unit)
        {
            command.BeginExecution();
            unit.SetGuarding(true);
            command.Finish();
            Debug.Log("GUARD：敵ターン終了まで防御力が2倍になります。");
        }
    }
}
