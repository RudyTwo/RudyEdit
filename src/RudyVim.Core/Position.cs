namespace RudyVim.Core;

public readonly record struct Position(int Row, int Column) : IComparable<Position>
{
    public int CompareTo(Position other)
    {
        var rowComparison = Row.CompareTo(other.Row);
        return rowComparison != 0 ? rowComparison : Column.CompareTo(other.Column);
    }
}
