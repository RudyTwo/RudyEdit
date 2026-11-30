using System.Globalization;

namespace RudyVim.Core;

public enum EditorMode { Normal, Insert, Visual, Command, Search }
public enum SpecialKey { Escape, Enter, Backspace, Delete, Left, Right, Up, Down, Home, End, Tab, PageUp, PageDown }
public enum EditorActionKind { None, Save, SaveAndQuit, Quit, Open, New, ShowHelp }
public readonly record struct EditorAction(EditorActionKind Kind, string? Argument = null)
{
    public static EditorAction None => new(EditorActionKind.None);
}

/// <summary>
/// A deliberately small, independently written modal editing engine.
/// This is not a port of Neovim and does not claim Vim compatibility.
/// </summary>
public sealed class EditorEngine
{
    private char? _pendingNormal;
    private string _yankedLine = "";
    private string _yankedText = "";
    private Position _visualAnchor;
    private bool _justInsertedI;

    public EditorEngine(DocumentBuffer? buffer = null) => Buffer = buffer ?? new DocumentBuffer();

    public DocumentBuffer Buffer { get; private set; }
    public EditorMode Mode { get; private set; } = EditorMode.Normal;
    public string CommandText { get; private set; } = "";
    public string LastMessage { get; private set; } = "RudyVim C# preview. Press i to insert, :help for help.";
    public string SearchTerm { get; private set; } = "";
    public bool ShowLineNumbers { get; private set; } = true;
    public Position? VisualAnchor => Mode == EditorMode.Visual ? _visualAnchor : null;

    public void LoadText(string text)
    {
        Buffer = new DocumentBuffer(text);
        Mode = EditorMode.Normal;
        _pendingNormal = null;
        LastMessage = "Document opened";
    }

    public void Report(string message) => LastMessage = message;

    public EditorAction InputText(string text)
    {
        // Avalonia TextInput may deliver a whole emoji or composed character at once.
        // Never split such an element into surrogate code units before editing.
        var elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            if (element.Length == 1 && char.IsControl(element[0]) && element[0] is not '\t' and not '\n') continue;
            switch (Mode)
            {
                case EditorMode.Insert:
                    // Mimics Rudy's 'ii' exit mapping (no timeout in this prototype).
                    if (element == "i" && _justInsertedI)
                    {
                        Buffer.Backspace();
                        Mode = EditorMode.Normal;
                        _justInsertedI = false;
                        break;
                    }
                    Buffer.InsertText(element);
                    _justInsertedI = element == "i";
                    break;
                case EditorMode.Command:
                case EditorMode.Search:
                    CommandText += element;
                    break;
                case EditorMode.Normal:
                case EditorMode.Visual:
                    // Vim commands in this prototype are individual ASCII keys.
                    if (element.Length == 1) HandleNormalChar(element[0]);
                    break;
            }
        }
        return EditorAction.None;
    }

    public EditorAction InputSpecial(SpecialKey key)
    {
        if (key == SpecialKey.Escape)
        {
            Mode = EditorMode.Normal;
            CommandText = "";
            _justInsertedI = false;
            _pendingNormal = null;
            return EditorAction.None;
        }
        if (Mode is EditorMode.Command or EditorMode.Search)
        {
            if (key == SpecialKey.Backspace)
            {
                if (CommandText.Length > 0) CommandText = CommandText[..^1];
                else Mode = EditorMode.Normal;
            }
            else if (key == SpecialKey.Enter)
            {
                var entered = CommandText;
                var commandMode = Mode;
                CommandText = "";
                Mode = EditorMode.Normal;
                return commandMode == EditorMode.Search ? RunSearch(entered) : RunCommand(entered);
            }
            return EditorAction.None;
        }
        if (Mode == EditorMode.Insert)
        {
            _justInsertedI = false;
            switch (key)
            {
                case SpecialKey.Enter: Buffer.InsertText("\n"); return EditorAction.None;
                case SpecialKey.Tab: Buffer.InsertText("\t"); return EditorAction.None;
                case SpecialKey.Backspace: Buffer.Backspace(); return EditorAction.None;
                case SpecialKey.Delete: Buffer.DeleteCharacter(); return EditorAction.None;
            }
        }
        switch (key)
        {
            case SpecialKey.Left: Buffer.MoveBy(0, -1); break;
            case SpecialKey.Right: Buffer.MoveBy(0, 1); break;
            case SpecialKey.Up: Buffer.MoveBy(-1, 0); break;
            case SpecialKey.Down: Buffer.MoveBy(1, 0); break;
            case SpecialKey.Home: Buffer.MoveTo(Buffer.Row, 0); break;
            case SpecialKey.End: Buffer.MoveTo(Buffer.Row, Buffer.CurrentLine.Length); break;
            case SpecialKey.PageUp: Buffer.MoveBy(-20, 0); break;
            case SpecialKey.PageDown: Buffer.MoveBy(20, 0); break;
        }
        return EditorAction.None;
    }

    public void Undo() => Report(Buffer.Undo() ? "Undo" : "Nothing to undo");
    public void Redo() => Report(Buffer.Redo() ? "Redo" : "Nothing to redo");

    private void HandleNormalChar(char key)
    {
        if (Mode == EditorMode.Visual)
        {
            if (key == 'v') { Mode = EditorMode.Normal; return; }
            if (key == 'y')
            {
                _yankedText = Buffer.GetRange(_visualAnchor, Buffer.Cursor);
                Mode = EditorMode.Normal;
                Report("Yanked selection");
                return;
            }
            if (key == 'd')
            {
                Buffer.DeleteRange(_visualAnchor, Buffer.Cursor);
                Mode = EditorMode.Normal;
                Report("Deleted selection");
                return;
            }
            if (key is ':' or '/') { Mode = EditorMode.Normal; }
        }
        if (_pendingNormal == 'd')
        {
            _pendingNormal = null;
            if (key == 'd') { _yankedLine = Buffer.CurrentLine; Buffer.DeleteLine(); return; }
        }
        else if (_pendingNormal == 'y')
        {
            _pendingNormal = null;
            if (key == 'y') { _yankedLine = Buffer.CurrentLine; Report("Yanked line"); return; }
        }
        else if (_pendingNormal == 'g')
        {
            _pendingNormal = null;
            if (key == 'g') { Buffer.MoveTo(0, 0); return; }
        }
        if ((key is 'd' or 'y' or 'g') && Mode == EditorMode.Normal)
        {
            _pendingNormal = key;
            return;
        }
        switch (key)
        {
            case 'h': Buffer.MoveBy(0, -1); break;
            case 'j': Buffer.MoveBy(1, 0); break;
            case 'k': Buffer.MoveBy(-1, 0); break;
            case 'l': Buffer.MoveBy(0, 1); break;
            case 'w': Buffer.MoveWordForward(); break;
            case 'b': Buffer.MoveWordBackward(); break;
            case '0': Buffer.MoveTo(Buffer.Row, 0); break;
            case '$': Buffer.MoveTo(Buffer.Row, Buffer.CurrentLine.Length); break;
            case 'G': Buffer.MoveTo(Buffer.LineCount - 1, 0); break;
            case 'i' when Mode == EditorMode.Normal: Mode = EditorMode.Insert; _justInsertedI = false; break;
            case 'a' when Mode == EditorMode.Normal: Buffer.MoveBy(0, 1); Mode = EditorMode.Insert; break;
            case 'I' when Mode == EditorMode.Normal: Buffer.MoveTo(Buffer.Row, 0); Mode = EditorMode.Insert; break;
            case 'A' when Mode == EditorMode.Normal: Buffer.MoveTo(Buffer.Row, Buffer.CurrentLine.Length); Mode = EditorMode.Insert; break;
            case 'o' when Mode == EditorMode.Normal: Buffer.InsertLineBelow(); Mode = EditorMode.Insert; break;
            case 'O' when Mode == EditorMode.Normal: Buffer.InsertLineAbove(); Mode = EditorMode.Insert; break;
            case 'x' when Mode == EditorMode.Normal: Buffer.DeleteCharacter(); break;
            case 'J' when Mode == EditorMode.Normal: Buffer.JoinNextLine(); break;
            case 'p' when Mode == EditorMode.Normal:
                if (_yankedLine.Length > 0) Buffer.PutLineAfter(_yankedLine);
                else if (_yankedText.Length > 0) Buffer.InsertText(_yankedText);
                break;
            case 'u' when Mode == EditorMode.Normal: Undo(); break;
            case 'v' when Mode == EditorMode.Normal: _visualAnchor = Buffer.Cursor; Mode = EditorMode.Visual; break;
            case ':' when Mode == EditorMode.Normal: Mode = EditorMode.Command; CommandText = ""; break;
            case '/' when Mode == EditorMode.Normal: Mode = EditorMode.Search; CommandText = ""; break;
        }
    }

    private EditorAction RunSearch(string term)
    {
        SearchTerm = term;
        if (term.Length == 0) return EditorAction.None;
        for (var i = Buffer.Row; i < Buffer.LineCount + Buffer.Row; i++)
        {
            var row = i % Buffer.LineCount;
            var start = row == Buffer.Row ? Math.Min(Buffer.Column + 1, Buffer.Lines[row].Length) : 0;
            var index = Buffer.Lines[row].IndexOf(term, start, StringComparison.OrdinalIgnoreCase);
            if (index >= 0) { Buffer.MoveTo(row, index); Report($"Found: {term}"); return EditorAction.None; }
        }
        Report($"Pattern not found: {term}");
        return EditorAction.None;
    }

    private EditorAction RunCommand(string raw)
    {
        var command = raw.Trim();
        if (command is "w" or "write") return new(EditorActionKind.Save);
        if (command is "wq" or "x") return new(EditorActionKind.SaveAndQuit);
        if (command is "q!" or "quit!") return new(EditorActionKind.Quit);
        if (command is "q" or "quit")
        {
            if (Buffer.IsDirty) { Report("Unsaved changes. Use :w or :q!."); return EditorAction.None; }
            return new(EditorActionKind.Quit);
        }
        if (command == "e" || command == "edit") return new(EditorActionKind.Open);
        if (command.StartsWith("e ", StringComparison.Ordinal))
            return new(EditorActionKind.Open, command[2..].Trim());
        if (command is "new" or "enew") return new(EditorActionKind.New);
        if (command is "u" or "undo") { Undo(); return EditorAction.None; }
        if (command == "redo") { Redo(); return EditorAction.None; }
        if (command == "set number") { ShowLineNumbers = true; Report("Line numbers enabled"); return EditorAction.None; }
        if (command == "set nonumber") { ShowLineNumbers = false; Report("Line numbers disabled"); return EditorAction.None; }
        if (command is "help" or "h") return new(EditorActionKind.ShowHelp);
        if (command == "version") { Report("RudyVim C# Rewrite 0.1, independent editor prototype"); return EditorAction.None; }
        Report($"Not supported in milestone 0.1: :{command}");
        return EditorAction.None;
    }
}
