using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ACTIONが選択された後の処理状態を管理する。
    /// 攻撃や正式な移動処理は、この段階では実装しない。
    /// </summary>
    public sealed class ActionController
    {
        /// <summary>
        /// ACTIONの確認用処理を開始する。
        /// </summary>
        public void Execute(CommandData command)
        {
            command.BeginExecution();
            Debug.Log("ACTIONを実行中です。");
        }

        /// <summary>
        /// ACTIONの確認用処理を完了する。
        /// </summary>
        public void Finish(CommandData command)
        {
            command.Finish();
            Debug.Log("ACTIONが完了しました。");
        }
    }
}
