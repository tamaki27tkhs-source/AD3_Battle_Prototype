namespace AD3.Battle.Command
{
    /// <summary>
    /// プレイヤーターンで選択できる基本コマンドを識別する。
    /// </summary>
    public enum CommandType
    {
        Advance,
        Action,
        Guard,
        Item
    }

    /// <summary>
    /// 選択されたコマンドの処理段階を表す。
    /// </summary>
    public enum CommandState
    {
        Waiting,
        Executing,
        Finished
    }

    /// <summary>
    /// 選択されたコマンドの種類と処理状態だけを保持する。
    /// コマンド固有の効果や能力値は持たせない。
    /// </summary>
    public sealed class CommandData
    {
        /// <summary>
        /// 選択されたコマンドの種類を取得する。
        /// </summary>
        public CommandType Type { get; }

        /// <summary>
        /// コマンドの現在の処理状態を取得する。
        /// </summary>
        public CommandState State { get; private set; }

        /// <summary>
        /// 指定したコマンドを選択待ちの状態で作成する。
        /// </summary>
        public CommandData(CommandType type)
        {
            Type = type;
            State = CommandState.Waiting;
        }

        /// <summary>
        /// コマンド固有の処理を開始したことを記録する。
        /// </summary>
        public void BeginExecution()
        {
            State = CommandState.Executing;
        }

        /// <summary>
        /// コマンド固有の処理が完了したことを記録する。
        /// </summary>
        public void Finish()
        {
            State = CommandState.Finished;
        }
    }
}
