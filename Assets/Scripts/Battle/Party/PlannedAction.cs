using AD3.Battle.Command;

namespace AD3.Battle.Party
{
    /// <summary>
    /// Planningで確定した1人分の行動を保持する軽量なデータ。
    /// 実際の処理はExecution時にCommandControllerへ委譲する。
    /// </summary>
    public sealed class PlannedAction
    {
        /// <summary>
        /// この行動を実行するパーティメンバーを取得する。
        /// </summary>
        public PartyMember Actor { get; }

        /// <summary>
        /// 選択した基本コマンドを取得する。
        /// </summary>
        public CommandType CommandType { get; }

        /// <summary>
        /// ADVANCE行動で選択したADVANCE名を取得する。
        /// 基本コマンドではnullになる。
        /// </summary>
        public string AdvanceName { get; }

        /// <summary>
        /// ADVANCE行動で選択したDESIRE名を取得する。
        /// 基本コマンドではnullになる。
        /// </summary>
        public string DesireName { get; }

        /// <summary>
        /// ADVANCE行動で選択したSKILL名を取得する。
        /// SKILLを伴わない変身選択などではnullになる。
        /// </summary>
        public string SkillName { get; }

        /// <summary>
        /// 支援などの対象メンバーを取得する。
        /// 対象を取らない行動ではnullになる。
        /// </summary>
        public PartyMember Target { get; }

        /// <summary>
        /// 基本コマンド用の予定行動を作成する。
        /// </summary>
        public PlannedAction(PartyMember actor, CommandType commandType)
            : this(actor, commandType, null, null, null, null)
        {
        }

        /// <summary>
        /// ADVANCEの選択内容と対象を含む予定行動を作成する。
        /// </summary>
        public PlannedAction(
            PartyMember actor,
            CommandType commandType,
            string advanceName,
            string desireName,
            string skillName,
            PartyMember target)
        {
            Actor = actor;
            CommandType = commandType;
            AdvanceName = advanceName;
            DesireName = desireName;
            SkillName = skillName;
            Target = target;
        }

        /// <summary>
        /// Reviewで選択内容を確認するための簡易表示を作成する。
        /// </summary>
        public string GetDisplayText()
        {
            var commandText = CommandType.ToString().ToUpperInvariant();
            if (string.IsNullOrEmpty(AdvanceName))
            {
                return $"{Actor.DisplayName}：{commandText}";
            }

            var advanceText = $"{AdvanceName} / {DesireName}";
            if (!string.IsNullOrEmpty(SkillName))
            {
                advanceText += $" / {SkillName}";
            }

            if (Target != null)
            {
                advanceText += $" → {Target.DisplayName}";
            }

            return $"{Actor.DisplayName}：{commandText}（{advanceText}）";
        }
    }
}
