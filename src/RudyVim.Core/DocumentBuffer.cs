namespace RudyVim.Core;

/// <summary>
/// Pure C# text-buffer implementation. It does not invoke Neovim, Vimscript or Lua.
/// Cursor columns are UTF-16 offsets in this first milestone, not grapheme clusters.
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
        _column = Math.Clamp(column, 0, _lines[_row].Length);
    }

    public void MoveBy(int rows, int columns) => MoveTo(_row + rows, _column + columns);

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
        foreach (var ch in text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n'))
        {
            if (ch == '\n')
            {
                var line = _lines[_row];
                _lines[_row] = line[.._column];
                _lines.Insert(_row + 1, line[_column..]);
                _row++;
                _column = 0;
            }
            else
            {
                _lines[_row] = _lines[_row].Insert(_column, ch.ToString());
                _column++;
            }
        }
    }

    public void Backspace()
    {
        if (_row == 0 && _column == 0) return;
        RecordChange();
        if (_column > 0)
        {
            _lines[_row] = _lines[_row].Remove(_column - 1, 1);
            _column--;
        }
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
            _lines[_row] = _lines[_row].Remove(_column, 1);
        }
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
        var end = Math.Min(text.Length, OffsetOf(b) + (inclusive ? 1 : 0));
        return text[start..end];
    }

    public void DeleteRange(Position first, Position second)
    {
        var a = first.CompareTo(second) <= 0 ? first : second;
        var b = first.CompareTo(second) <= 0 ? second : first;
        var text = Text;
        var start = OffsetOf(a);
        var end = Math.Min(text.Length, OffsetOf(b) + 1);
        if (end <= start) return;
        RecordChange();
        _lines = ToLines(text.Remove(start, end - start));
        MoveTo(a.Row, a.Column);
    }

    public int OffsetOf(Position p)
    {
        var row = Math.Clamp(p.Row, 0, _lines.Count - 1);
        var offset = 0;
        for (var i = 0; i < row; i++) offset += _lines[i].Length + 1;
        return offset + Math.Clamp(p.Column, 0, _lines[row].Length);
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
