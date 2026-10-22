using AD3.Battle.Command;
using UnityEngine;

namespace AD3.Battle.Party
{
    /// <summary>
    /// 第5段階のパーティを構成する1人分の戦闘参照と、個人に継続する検証用状態を保持する。
    /// グリッド外のメンバーも有効な座標を保持し、必要なACTION時だけ表示・操作対象へ切り替える。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PartyMember : MonoBehaviour
    {
        private const int TempoUpActionCount = 2;
        private const float TempoUpIntervalMultiplier = 0.8f;

        private SpriteRenderer[] visualRenderers;
        private int remainingTempoUpActions;

        /// <summary>
        /// 簡易UIと予定行動表示に使用するメンバー名を取得する。
        /// </summary>
        public string DisplayName { get; private set; }

        /// <summary>
        /// このメンバーのグリッド上の位置を管理するユニットを取得する。
        /// </summary>
        public BattleUnit BattleUnit { get; private set; }

        /// <summary>
        /// ACTION中の入力と移動間隔を管理するコンポーネントを取得する。
        /// </summary>
        public PlayerGridMovement GridMovement { get; private set; }

        /// <summary>
        /// このメンバーが使用するADVANCE名を取得する。
        /// </summary>
        public string AdvanceName { get; private set; }

        /// <summary>
        /// このメンバーが使用するDESIRE名を取得する。
        /// </summary>
        public string DesireName { get; private set; }

        /// <summary>
        /// 第5段階で選択できる支援SKILL名を取得する。
        /// 支援SKILLを持たない場合はnullになる。
        /// </summary>
        public string SupportSkillName { get; private set; }

        /// <summary>
        /// デネブ変身を持つメンバーの専用状態を取得する。
        /// 持たないメンバーではnullになる。
        /// </summary>
        public DenebAdvanceState DenebState { get; private set; }

        /// <summary>
        /// 現在グリッド上の操作・表示対象かを取得する。
        /// </summary>
        public bool IsOnGrid { get; private set; }

        /// <summary>
        /// テンポアップの残り行動数を取得する。
        /// </summary>
        public int RemainingTempoUpActions => remainingTempoUpActions;

        /// <summary>
        /// テンポアップ中のACTIONに適用する移動間隔倍率を取得する。
        /// </summary>
        public float TempoUpMoveIntervalMultiplier => remainingTempoUpActions > 0
            ? TempoUpIntervalMultiplier
            : 1f;

        /// <summary>
        /// Bootstrapから、プロトタイプで必要なメンバー情報を設定する。
        /// </summary>
        public void Initialize(
            string displayName,
            string advanceName,
            string desireName,
            string supportSkillName,
            BattleUnit battleUnit,
            PlayerGridMovement gridMovement,
            DenebAdvanceState denebState)
        {
            DisplayName = displayName;
            AdvanceName = advanceName;
            DesireName = desireName;
            SupportSkillName = supportSkillName;
            BattleUnit = battleUnit;
            GridMovement = gridMovement;
            DenebState = denebState;
            visualRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        /// <summary>
        /// ACTIONによる交代時に、メンバーの表示と移動入力をグリッド上か盤外かへ切り替える。
        /// </summary>
        public void SetGridPresence(bool isOnGrid)
        {
            IsOnGrid = isOnGrid;
            GridMovement.SetMovementInputEnabled(false);

            foreach (var renderer in visualRenderers)
            {
                renderer.enabled = isOnGrid;
            }
        }

        /// <summary>
        /// ベガのテンポアップを受け、次の2回の行動を数える状態へ更新する。
        /// </summary>
        public void ApplyTempoUp()
        {
            remainingTempoUpActions = TempoUpActionCount;
        }

        /// <summary>
        /// このメンバーの予定行動が完了した後、テンポアップの残り行動数を1減らす。
        /// </summary>
        public void ConsumeTempoUpAction()
        {
            if (remainingTempoUpActions <= 0)
            {
                return;
            }

            remainingTempoUpActions--;
        }
    }
}
