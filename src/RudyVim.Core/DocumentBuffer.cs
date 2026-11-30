using System.Globalization;

namespace RudyVim.Core;

/// <summary>
/// Pure C# text-buffer implementation. It does not invoke Neovim, Vimscript or Lua.
/// Columns remain UTF-16 offsets for interoperability, but cursor movement and character deletion
/// respect Unicode text-element (grapheme-cluster) boundaries.
/// </summary>
public sealed class DocumentBuffer
{
    private sealed record Frame(string Text, int Row, int Column);
    private readonly Stack<Frame> _undo = new();
    private readonly Stack<Frame> _redo = new();
    private List<string> _lines;
    private int _row;
    private int _column;
    private string _savedText;

    public DocumentBuffer(string text = "")
    {
        _lines = ToLines(text);
        _savedText = Text;
    }

    private static List<string> ToLines(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n').Split('\n').ToList();

    public IReadOnlyList<string> Lines => _lines;
    public int LineCount => _lines.Count;
    public int Row => _row;
    public int Column => _column;
    public Position Cursor => new(_row, _column);
    public string Text => string.Join("\n", _lines);
    public bool IsDirty => Text != _savedText;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public string CurrentLine => _lines[_row];

    public void MarkSaved() => _savedText = Text;

    public void MoveTo(int row, int column)
    {
        _row = Math.Clamp(row, 0, _lines.Count - 1);
        var line = _lines[_row];
        _column = BoundaryAtOrBefore(line, Math.Clamp(column, 0, line.Length));
    }

    /// <summary>
    /// Moves vertically by line, then horizontally by Unicode text elements.
    /// The public column remains a UTF-16 string offset, never the middle of a surrogate pair.
    /// </summary>
    public void MoveBy(int rows, int columns)
    {
        MoveTo(_row + rows, _column);
        if (columns == 0) return;
        var line = _lines[_row];
        var starts = StringInfo.ParseCombiningCharacters(line);
        var index = _column == line.Length ? starts.Length : Array.BinarySearch(starts, _column);
        if (index < 0) index = Math.Max(0, ~index - 1);
        var target = (int)Math.Clamp((long)index + columns, 0, starts.Length);
        _column = target == starts.Length ? line.Length : starts[target];
    }

    private static int BoundaryAtOrBefore(string line, int column)
    {
        if (column <= 0 || column >= line.Length) return Math.Clamp(column, 0, line.Length);
        var starts = StringInfo.ParseCombiningCharacters(line);
        var index = Array.BinarySearch(starts, column);
        return index >= 0 ? column : starts[Math.Max(0, ~index - 1)];
    }

    private static int NextBoundary(string line, int column)
    {
        if (column >= line.Length) return line.Length;
        var starts = StringInfo.ParseCombiningCharacters(line);
        var index = Array.BinarySearch(starts, column);
        var next = index >= 0 ? index + 1 : ~index;
        return next < starts.Length ? starts[next] : line.Length;
    }

    private static int PreviousBoundary(string line, int column)
    {
        if (column <= 0) return 0;
        var starts = StringInfo.ParseCombiningCharacters(line);
        var index = Array.BinarySearch(starts, column);
        var previous = index >= 0 ? index - 1 : ~index - 1;
        return previous >= 0 ? starts[previous] : 0;
    }

    public void MoveWordForward()
    {
        var row = _row;
        var col = _column;
        while (row < _lines.Count)
        {
            var line = _lines[row];
            if (col < line.Length)
            {
                var currentIsWord = IsWord(line[col]);
                while (col < line.Length && IsWord(line[col]) == currentIsWord) col++;
                while (col < line.Length && !IsWord(line[col])) col++;
                if (col < line.Length) { MoveTo(row, col); return; }
            }
            row++;
            col = 0;
            if (row < _lines.Count && _lines[row].Length > 0) { MoveTo(row, 0); return; }
        }
        MoveTo(_lines.Count - 1, _lines[^1].Length);
    }

    public void MoveWordBackward()
    {
        var row = _row;
        var col = _column;
        while (row >= 0)
        {
            var line = _lines[row];
            col = Math.Min(col, line.Length);
            if (col > 0)
            {
                col--;
                while (col > 0 && !IsWord(line[col])) col--;
                while (col > 0 && IsWord(line[col - 1])) col--;
                MoveTo(row, col);
                return;
            }
            row--;
            if (row >= 0) col = _lines[row].Length;
        }
        MoveTo(0, 0);
    }

    private static bool IsWord(char ch) => char.IsLetterOrDigit(ch) || ch == '_';

    private void RecordChange()
    {
        _undo.Push(new Frame(Text, _row, _column));
        _redo.Clear();
    }

    public void InsertText(string text)
    {
        if (text.Length == 0) return;
        RecordChange();
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var elements = StringInfo.GetTextElementEnumerator(normalized);
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            if (element == "\n")
            {
                var line = _lines[_row];
                _lines[_row] = line[.._column];
                _lines.Insert(_row + 1, line[_column..]);
                _row++;
                _column = 0;
            }
            else
            {
                _lines[_row] = _lines[_row].Insert(_column, element);
                _column += element.Length;
            }
        }
        // An inserted combining mark can merge with a neighboring grapheme.
        // Keep the caret on a valid boundary without moving it backwards.
        if (BoundaryAtOrBefore(_lines[_row], _column) != _column)
            _column = NextBoundary(_lines[_row], _column);
    }

    public void Backspace()
    {
        if (_row == 0 && _column == 0) return;
        RecordChange();
        if (_column > 0)
        {
            var start = PreviousBoundary(_lines[_row], _column);
            _lines[_row] = _lines[_row].Remove(start, _column - start);
            _column = start;        }
        else
        {
            var lastLength = _lines[_row - 1].Length;
            _lines[_row - 1] += _lines[_row];
            _lines.RemoveAt(_row);
            _row--;
            _column = lastLength;
        }
    }

    public void DeleteCharacter()
    {
        if (_column < _lines[_row].Length)
        {
            RecordChange();
            var end = NextBoundary(_lines[_row], _column);
            _lines[_row] = _lines[_row].Remove(_column, end - _column);        }
        else if (_row + 1 < _lines.Count)
        {
            RecordChange();
            _lines[_row] += _lines[_row + 1];
            _lines.RemoveAt(_row + 1);
        }
    }

    public void DeleteLine()
    {
        RecordChange();
        if (_lines.Count == 1) _lines[0] = "";
        else _lines.RemoveAt(_row);
        MoveTo(_row, 0);
    }

    public void InsertLineBelow()
    {
        RecordChange();
        _lines.Insert(_row + 1, "");
        MoveTo(_row + 1, 0);
    }

    public void InsertLineAbove()
    {
        RecordChange();
        _lines.Insert(_row, "");
        MoveTo(_row, 0);
    }

    public void PutLineAfter(string line)
    {
        RecordChange();
        _lines.Insert(_row + 1, line);
        MoveTo(_row + 1, 0);
    }

    public void JoinNextLine()
    {
        if (_row >= _lines.Count - 1) return;
        RecordChange();
        var split = _lines[_row].Length;
        _lines[_row] += (_lines[_row].Length == 0 ? "" : " ") + _lines[_row + 1].TrimStart();
        _lines.RemoveAt(_row + 1);
        MoveTo(_row, split);
    }

    public string GetRange(Position first, Position second, bool inclusive = true)
    {
        var a = first.CompareTo(second) <= 0 ? first : second;
        var b = first.CompareTo(second) <= 0 ? second : first;
        var text = Text;
        var start = OffsetOf(a);
        var end = Math.Max(start, RangeEndOffset(b, inclusive));
        return text[start..end];
    }

    public void DeleteRange(Position first, Position second)
    {
        var a = first.CompareTo(second) <= 0 ? first : second;
        var b = first.CompareTo(second) <= 0 ? second : first;
        var text = Text;
        var start = OffsetOf(a);
        var end = Math.Max(start, RangeEndOffset(b, true));
        if (end <= start) return;
        RecordChange();
        _lines = ToLines(text.Remove(start, end - start));
        MoveTo(a.Row, a.Column);
    }

    /// <summary>Offset after the selected character, treating a text element as indivisible.</summary>
    private int RangeEndOffset(Position p, bool inclusive)
    {
        var row = Math.Clamp(p.Row, 0, _lines.Count - 1);
        var line = _lines[row];
        var column = BoundaryAtOrBefore(line, Math.Clamp(p.Column, 0, line.Length));
        var offset = OffsetOf(new Position(row, column));
        if (!inclusive) return offset;
        if (column < line.Length) return offset + NextBoundary(line, column) - column;
        return offset + (row < _lines.Count - 1 ? 1 : 0);
    }

    public int OffsetOf(Position p)
    {
        var row = Math.Clamp(p.Row, 0, _lines.Count - 1);
        var offset = 0;
        for (var i = 0; i < row; i++) offset += _lines[i].Length + 1;
        var column = Math.Clamp(p.Column, 0, _lines[row].Length);
        return offset + BoundaryAtOrBefore(_lines[row], column);
    }

    public bool Undo()
    {
        if (!_undo.TryPop(out var frame)) return false;
        _redo.Push(new Frame(Text, _row, _column));
        Restore(frame);
        return true;
    }

    public bool Redo()
    {
        if (!_redo.TryPop(out var frame)) return false;
        _undo.Push(new Frame(Text, _row, _column));
        Restore(frame);
        return true;
    }

    private void Restore(Frame frame)
    {
        _lines = ToLines(frame.Text);
        MoveTo(frame.Row, frame.Column);
    }
}
