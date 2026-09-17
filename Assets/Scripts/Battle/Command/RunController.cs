using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// RUNが選択された後の処理状態を管理する。
    /// 戦闘終了や逃走条件の判定は、この段階では実装しない。
    /// </summary>
    public sealed class RunController
    {
        /// <summary>
        /// RUNの確認用処理を開始する。
        /// </summary>
        public void Execute(CommandData command)
        {
            command.BeginExecution();
            Debug.Log("RUNを実行中です。");
        }

        /// <summary>
        /// RUNの確認用処理を完了する。
        /// </summary>
        public void Finish(CommandData command)
        {
            command.Finish();
            Debug.Log("RUNが完了しました。");
        }
    }
}
