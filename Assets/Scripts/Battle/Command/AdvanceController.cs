using UnityEngine;

namespace AD3.Battle.Command
{
    /// <summary>
    /// ADVANCE内の選択段階と、デネブの変身処理を管理する。
    /// 他のアドバンスの能力や切り替えシステムは、このプロトタイプでは扱わない。
    /// </summary>
    public sealed class AdvanceController
    {
        private static readonly AdvanceStatusData NoActiveAdvance = new AdvanceStatusData();
        private static readonly AdvanceStatusData DenebAdvance = new AdvanceStatusData("はくちょう", "デネブ", "変身");

        /// <summary>
        /// ADVANCE内で現在表示する選択段階を表す。
        /// </summary>
        public enum SelectionStage
        {
            Root,
            Cygnus
        }

        private DenebAdvanceState denebState;
        private PlayerGridMovement playerGridMovement;

        /// <summary>
        /// 現在選択中のADVANCE階層を取得する。
        /// </summary>
        public SelectionStage CurrentStage { get; private set; }

        /// <summary>
        /// デネブが変身中かを取得する。
        /// </summary>
        public bool IsDenebTransformed => denebState.IsTransformed;

        /// <summary>
        /// 現在使用中のアドバンスを、共通UI表示用のデータとして取得する。
        /// </summary>
        public AdvanceStatusData CurrentAdvanceStatus => IsDenebTransformed ? DenebAdvance : NoActiveAdvance;

        /// <summary>
        /// デネブの状態と移動性能を反映する対象を設定する。
        /// </summary>
        public void Initialize(DenebAdvanceState state, PlayerGridMovement movement)
        {
            denebState = state;
            playerGridMovement = movement;
        }

        /// <summary>
        /// ADVANCE選択を開始し、最初の階層を表示する。
        /// </summary>
        public void Execute(CommandData command)
        {
            command.BeginExecution();
            CurrentStage = SelectionStage.Root;
            Debug.Log("ADVANCEを選択中です。");
        }

        /// <summary>
        /// はくちょうの選択階層へ進む。
        /// </summary>
        public void SelectCygnus()
        {
            CurrentStage = SelectionStage.Cygnus;
        }

        /// <summary>
        /// デネブへ変身し、変身コマンドを完了する。
        /// </summary>
        public void TransformDeneb(CommandData command)
        {
            denebState.Transform();
            playerGridMovement.SetMoveIntervalOverride(denebState.TransformedMoveInterval);
            command.Finish();
            Debug.Log("デネブへ変身しました。");
        }

        /// <summary>
        /// ADVANCE選択を取り消し、使用中のアドバンスを変えずにコマンド選択へ戻す準備をする。
        /// </summary>
        public void CancelSelection(CommandData command)
        {
            command.Finish();
            Debug.Log("ADVANCE選択を取り消しました。");
        }
    }
}
