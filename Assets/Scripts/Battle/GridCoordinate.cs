using System;

namespace AD3.Battle
{
    /// <summary>
    /// 戦闘グリッド上のマス座標を表す。
    /// </summary>
    [Serializable]
    public readonly struct GridCoordinate : IEquatable<GridCoordinate>
    {
        public int Column { get; }
        public int Row { get; }

        /// <summary>
        /// 列と行を指定してセル座標を作成する。
        /// </summary>
        public GridCoordinate(int column, int row)
        {
            Column = column;
            Row = row;
        }

        /// <summary>
        /// 現在の座標を基準に、指定したセル数だけ移動した座標を返す。
        /// 範囲内かどうかの判定はグリッド側で行う。
        /// </summary>
        public GridCoordinate Offset(int columnOffset, int rowOffset)
        {
            return new GridCoordinate(Column + columnOffset, Row + rowOffset);
        }

        /// <summary>
        /// 列と行がともに一致するかを判定する。
        /// </summary>
        public bool Equals(GridCoordinate other)
        {
            return Column == other.Column && Row == other.Row;
        }

        /// <summary>
        /// オブジェクトとして渡された座標との一致を判定する。
        /// </summary>
        public override bool Equals(object obj)
        {
            return obj is GridCoordinate other && Equals(other);
        }

        /// <summary>
        /// 座標をコレクションのキーとして扱えるようにハッシュ値を生成する。
        /// </summary>
        public override int GetHashCode()
        {
            return HashCode.Combine(Column, Row);
        }
    }
}
