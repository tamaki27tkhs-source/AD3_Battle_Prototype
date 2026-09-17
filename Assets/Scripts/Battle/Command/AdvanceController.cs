using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ADVANCEが選択された後の処理状態を管理する。
    /// アドバンス能力の内容は、この段階では実装しない。
    /// </summary>
    public sealed class AdvanceController
    {
        /// <summary>
        /// ADVANCEの確認用処理を開始する。
        /// </summary>
        public void Execute(CommandData command)
        {
            command.BeginExecution();
            Debug.Log("ADVANCEを実行中です。");
        }

        /// <summary>
        /// ADVANCEの確認用処理を完了する。
        /// </summary>
        public void Finish(CommandData command)
        {
            command.Finish();
            Debug.Log("ADVANCEが完了しました。");
        }
    }
}
