using AD3.Battle.Party;
using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ADVANCEの実行時処理を管理する。
    /// 第5段階では、Planningで保存済みの選択内容を受け取り、デネブ変身またはベガの支援を実行する。
    /// </summary>
    public sealed class AdvanceController
    {
        private static readonly AdvanceStatusData NoActiveAdvance = new AdvanceStatusData();
        private static readonly AdvanceStatusData DenebAdvance = new AdvanceStatusData("はくちょう", "デネブ", "変身");

        /// <summary>
        /// 指定メンバーの現在使用中ADVANCEを、共通UI表示用のデータとして取得する。
        /// </summary>
        public AdvanceStatusData GetCurrentAdvanceStatus(PartyMember member)
        {
            return member.DenebState != null && member.DenebState.IsTransformed
                ? DenebAdvance
                : NoActiveAdvance;
        }

        /// <summary>
        /// デネブへ変身し、変身後の移動間隔を対象メンバーへ反映する。
        /// </summary>
        public void TransformDeneb(PartyMember actor, CommandData command)
        {
            if (actor.DenebState == null)
            {
                Debug.LogWarning("デネブ状態を持たないメンバーに変身処理が要求されました。");
                command.Finish();
                return;
            }

            actor.DenebState.Transform();
            actor.GridMovement.SetMoveIntervalOverride(actor.DenebState.TransformedMoveInterval);
            command.Finish();
            Debug.Log("デネブへ変身しました。");
        }

        /// <summary>
        /// ベガのテンポアップを対象メンバーへ適用する。
        /// 残り行動数の消費は、PartyTurnControllerが対象の実際の行動完了時に行う。
        /// </summary>
        public void ExecuteTempoUp(PartyMember target, CommandData command)
        {
            if (target == null)
            {
                Debug.LogWarning("テンポアップの対象が指定されていません。");
                command.Finish();
                return;
            }

            target.ApplyTempoUp();
            command.Finish();
            Debug.Log($"{target.DisplayName}へテンポアップを適用しました。");
        }
    }
}
