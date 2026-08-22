using System;

namespace AD3.Battle
{
    /// <summary>
    /// An integer cell coordinate on a battle grid.
    /// </summary>
    [Serializable]
    public readonly struct GridCoordinate : IEquatable<GridCoordinate>
    {
        public int Column { get; }
        public int Row { get; }

        public GridCoordinate(int column, int row)
        {
            Column = column;
            Row = row;
        }

        public GridCoordinate Offset(int columnOffset, int rowOffset)
        {
            return new GridCoordinate(Column + columnOffset, Row + rowOffset);
        }

        public bool Equals(GridCoordinate other)
        {
            return Column == other.Column && Row == other.Row;
        }

        public override bool Equals(object obj)
        {
            return obj is GridCoordinate other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Column, Row);
        }
    }
}
