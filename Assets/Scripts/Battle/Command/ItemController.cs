using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ITEMが選択された後の処理状態を管理する。
    /// アイテム選択や効果の処理は、この段階では実装しない。
    /// </summary>
    public sealed class ItemController
    {
        /// <summary>
        /// ITEMの確認用処理を開始する。
        /// </summary>
        public void Execute(CommandData command)
        {
            command.BeginExecution();
            Debug.Log("ITEMを実行中です。");
        }

        /// <summary>
        /// ITEMの確認用処理を完了する。
        /// </summary>
        public void Finish(CommandData command)
        {
            command.Finish();
            Debug.Log("ITEMが完了しました。");
        }
    }
}
