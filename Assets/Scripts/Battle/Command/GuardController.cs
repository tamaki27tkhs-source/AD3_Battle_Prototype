using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// GUARDが選択された後の確認用状態を管理する。
    /// ダメージ軽減や防御力計算は、敵攻撃を実装する段階まで扱わない。
    /// </summary>
    public sealed class GuardController
    {
        /// <summary>
        /// GUARDの確認用処理を開始する。
        /// </summary>
        public void Execute(CommandData command)
        {
            command.BeginExecution();
            Debug.Log("GUARDを実行中です。");
        }

        /// <summary>
        /// GUARDの確認用処理を完了する。
        /// </summary>
        public void Finish(CommandData command)
        {
            command.Finish();
            Debug.Log("GUARDが完了しました。");
        }
    }
}
