namespace AD3.Battle.Command
{
    /// <summary>
    /// 現在使用しているアドバンスを、共通の表示形式で表すためのデータを保持する。
    /// 各アドバンス固有の能力処理を持たせず、UI表示に必要な情報だけに限定する。
    /// </summary>
    public sealed class AdvanceStatusData
    {
        /// <summary>
        /// 使用中のアドバンスがない状態を表す表示データを作成する。
        /// </summary>
        public AdvanceStatusData()
        {
            IsActive = false;
        }

        /// <summary>
        /// 使用中のアドバンスを表す表示データを作成する。
        /// </summary>
        public AdvanceStatusData(string constellationName, string starName, string type)
        {
            IsActive = true;
            ConstellationName = constellationName;
            StarName = starName;
            Type = type;
        }

        /// <summary>
        /// アドバンスを使用中かを取得する。
        /// </summary>
        public bool IsActive { get; }

        /// <summary>
        /// 使用中アドバンスの星座名を取得する。
        /// 未使用時はnullになる。
        /// </summary>
        public string ConstellationName { get; }

        /// <summary>
        /// 使用中アドバンスの恒星名を取得する。
        /// 未使用時はnullになる。
        /// </summary>
        public string StarName { get; }

        /// <summary>
        /// 使用中アドバンスの現在のタイプを取得する。
        /// 未使用時はnullになる。
        /// </summary>
        public string Type { get; }

        /// <summary>
        /// UIで共通利用する、現在のアドバンス状態の表示文字列を取得する。
        /// </summary>
        public string DisplayText => IsActive
            ? $"使用アドバンス：{ConstellationName} / {StarName}（{Type}）"
            : "使用アドバンス：なし";
    }
}
