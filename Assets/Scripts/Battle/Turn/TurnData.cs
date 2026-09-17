namespace AD3.Battle.Turn
{
    /// <summary>
    /// 戦闘進行で現在行動する陣営を表す。
    /// </summary>
    public enum TurnSide
    {
        Player,
        Enemy
    }

    /// <summary>
    /// 現在のターンに関する状態だけを保持する。
    /// ターンを進める判断はTurnControllerが担う。
    /// </summary>
    public sealed class TurnData
    {
        /// <summary>
        /// 現在行動中の陣営を取得する。
        /// </summary>
        public TurnSide CurrentTurn { get; private set; }

        /// <summary>
        /// 戦闘開始時の行動側を指定してターンデータを作成する。
        /// </summary>
        public TurnData(TurnSide initialTurn)
        {
            CurrentTurn = initialTurn;
        }

        /// <summary>
        /// TurnControllerが決定した次の行動側を記録する。
        /// </summary>
        internal void SetCurrentTurn(TurnSide turn)
        {
            CurrentTurn = turn;
        }
    }
}
