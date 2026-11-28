using RudyVim.Core;

var tests = new List<(string Name, Action Run)>
{
    ("empty document has one line", () => Equal(1, new DocumentBuffer().LineCount)),
    ("empty document is clean", () => True(!new DocumentBuffer().IsDirty)),
    ("normalizes CRLF", () => Equal("a\nb", new DocumentBuffer("a\r\nb").Text)),
    ("normalizes CR", () => Equal("a\nb", new DocumentBuffer("a\rb").Text)),
    ("preserves trailing line", () => Equal(2, new DocumentBuffer("a\n").LineCount)),
    ("insertion moves caret", () => { var b = new DocumentBuffer(); b.InsertText("hi"); Equal(new Position(0, 2), b.Cursor); }),
    ("insertion between characters", () => { var b = new DocumentBuffer("ac"); b.MoveTo(0,1); b.InsertText("b"); Equal("abc", b.Text); }),
    ("insertion newline splits line", () => { var b = new DocumentBuffer("abcd"); b.MoveTo(0,2); b.InsertText("\n"); Equal("ab\ncd", b.Text); }),
    ("insert multiline", () => { var b = new DocumentBuffer(); b.InsertText("one\ntwo\nthree"); Equal(3, b.LineCount); }),
    ("backspace character", () => { var b = new DocumentBuffer("abc"); b.MoveTo(0,2); b.Backspace(); Equal("ac", b.Text); }),
    ("backspace joins lines", () => { var b = new DocumentBuffer("a\nb"); b.MoveTo(1,0); b.Backspace(); Equal("ab", b.Text); Equal(new Position(0,1), b.Cursor); }),
    ("backspace at beginning no-op", () => { var b = new DocumentBuffer("abc"); b.Backspace(); Equal("abc", b.Text); True(!b.CanUndo); }),
    ("delete character", () => { var b = new DocumentBuffer("abc"); b.MoveTo(0,1); b.DeleteCharacter(); Equal("ac", b.Text); }),
    ("delete at EOL joins lines", () => { var b = new DocumentBuffer("a\nb"); b.MoveTo(0,1); b.DeleteCharacter(); Equal("ab", b.Text); }),
    ("delete line from document", () => { var b = new DocumentBuffer("a\nb\nc"); b.MoveTo(1,0); b.DeleteLine(); Equal("a\nc", b.Text); }),
    ("delete only line leaves one", () => { var b = new DocumentBuffer("a"); b.DeleteLine(); Equal("", b.Text); Equal(1,b.LineCount); }),
    ("insert below", () => { var b = new DocumentBuffer("a\nb"); b.InsertLineBelow(); Equal("a\n\nb", b.Text); }),
    ("insert above", () => { var b = new DocumentBuffer("a\nb"); b.MoveTo(1,0); b.InsertLineAbove(); Equal("a\n\nb", b.Text); }),
    ("put line after", () => { var b = new DocumentBuffer("a\nc"); b.PutLineAfter("b"); Equal("a\nb\nc", b.Text); }),
    ("join lines", () => { var b = new DocumentBuffer("a\nb"); b.JoinNextLine(); Equal("a b", b.Text); }),
    ("undo and redo", () => { var b = new DocumentBuffer(); b.InsertText("a"); True(b.Undo()); Equal("",b.Text); True(b.Redo()); Equal("a",b.Text); }),
    ("redo clears after edit", () => { var b = new DocumentBuffer(); b.InsertText("a"); b.Undo(); b.InsertText("b"); True(!b.CanRedo); }),
    ("mark saved resets dirty", () => { var b = new DocumentBuffer(); b.InsertText("a"); True(b.IsDirty); b.MarkSaved(); True(!b.IsDirty); }),
    ("moving clamps to bounds", () => { var b = new DocumentBuffer("abc\nx"); b.MoveTo(100,100); Equal(new Position(1,1),b.Cursor); }),
    ("word forward", () => { var b = new DocumentBuffer("hello world"); b.MoveWordForward(); Equal(6,b.Column); }),
    ("word backward", () => { var b = new DocumentBuffer("hello world"); b.MoveTo(0,7); b.MoveWordBackward(); Equal(6,b.Column); }),
    ("offset across lines", () => { var b = new DocumentBuffer("abc\ndef"); Equal(5,b.OffsetOf(new Position(1,1))); }),
    ("range extraction", () => { var b = new DocumentBuffer("abcdef"); Equal("bcd",b.GetRange(new Position(0,1),new Position(0,3))); }),
    ("delete range", () => { var b = new DocumentBuffer("abcdef"); b.DeleteRange(new Position(0,1),new Position(0,3)); Equal("aef",b.Text); }),
    ("normal mode startup", () => Equal(EditorMode.Normal,new EditorEngine().Mode)),
    ("i switches to insert", () => { var e = new EditorEngine(); e.InputText("i"); Equal(EditorMode.Insert,e.Mode); }),
    ("escape returns to normal", () => { var e = new EditorEngine(); e.InputText("i"); e.InputSpecial(SpecialKey.Escape); Equal(EditorMode.Normal,e.Mode); }),
    ("insert typing", () => { var e = new EditorEngine(); e.InputText("i"); e.InputText("hello"); Equal("hello",e.Buffer.Text); }),
    ("ii exits insert and deletes first i", () => { var e = new EditorEngine(); e.InputText("i"); e.InputText("ii"); Equal(EditorMode.Normal,e.Mode); Equal("",e.Buffer.Text); }),
    ("normal h navigation", () => { var e = new EditorEngine(new DocumentBuffer("hello")); e.Buffer.MoveTo(0,3); e.InputText("h"); Equal(2,e.Buffer.Column); }),
    ("normal j navigation", () => { var e = new EditorEngine(new DocumentBuffer("a\nb")); e.InputText("j"); Equal(1,e.Buffer.Row); }),
    ("gg move to first line", () => { var e = new EditorEngine(new DocumentBuffer("a\nb")); e.InputText("Ggg"); Equal(0,e.Buffer.Row); }),
    ("G moves to last", () => { var e = new EditorEngine(new DocumentBuffer("a\nb")); e.InputText("G"); Equal(1,e.Buffer.Row); }),
    ("x deletes in normal", () => { var e = new EditorEngine(new DocumentBuffer("abc")); e.InputText("x"); Equal("bc",e.Buffer.Text); }),
    ("dd deletes a line", () => { var e = new EditorEngine(new DocumentBuffer("a\nb")); e.InputText("dd"); Equal("b",e.Buffer.Text); }),
    ("yy and p paste line", () => { var e = new EditorEngine(new DocumentBuffer("a")); e.InputText("yyp"); Equal("a\na",e.Buffer.Text); }),
    ("o inserts new row", () => { var e = new EditorEngine(new DocumentBuffer("a")); e.InputText("o"); Equal("a\n",e.Buffer.Text); Equal(EditorMode.Insert,e.Mode); }),
    ("visual delete", () => { var e = new EditorEngine(new DocumentBuffer("abcd")); e.InputText("vld"); Equal("cd",e.Buffer.Text); }),
    ("search finds next match", () => { var e = new EditorEngine(new DocumentBuffer("abc abc")); e.InputText("/abc"); e.InputSpecial(SpecialKey.Enter); Equal(4,e.Buffer.Column); }),
    ("w command returns save action", () => { var e = new EditorEngine(); e.InputText(":w"); Equal(EditorActionKind.Save,e.InputSpecial(SpecialKey.Enter).Kind); }),
    ("wq command returns save+quit", () => { var e = new EditorEngine(); e.InputText(":wq"); Equal(EditorActionKind.SaveAndQuit,e.InputSpecial(SpecialKey.Enter).Kind); }),
    ("q refuses unsaved changes", () => { var e = new EditorEngine(); e.InputText("i"); e.InputText("x"); e.InputSpecial(SpecialKey.Escape); e.InputText(":q"); Equal(EditorActionKind.None,e.InputSpecial(SpecialKey.Enter).Kind); }),
    ("q! allows exit", () => { var e = new EditorEngine(); e.InputText(":q!"); Equal(EditorActionKind.Quit,e.InputSpecial(SpecialKey.Enter).Kind); }),
    ("e command returns open action", () => { var e = new EditorEngine(); e.InputText(":e file.txt"); var a = e.InputSpecial(SpecialKey.Enter); Equal(EditorActionKind.Open,a.Kind); Equal("file.txt",a.Argument); }),
    ("set nonumber hides number", () => { var e = new EditorEngine(); e.InputText(":set nonumber"); e.InputSpecial(SpecialKey.Enter); True(!e.ShowLineNumbers); }),
    ("set number enables number", () => { var e = new EditorEngine(); e.InputText(":set nonumber"); e.InputSpecial(SpecialKey.Enter); e.InputText(":set number"); e.InputSpecial(SpecialKey.Enter); True(e.ShowLineNumbers); }),
    ("help command requests help", () => { var e = new EditorEngine(); e.InputText(":help"); Equal(EditorActionKind.ShowHelp,e.InputSpecial(SpecialKey.Enter).Kind); }),
    ("unsupported commands report honestly", () => { var e = new EditorEngine(); e.InputText(":LspStart"); e.InputSpecial(SpecialKey.Enter); True(e.LastMessage.Contains("Not supported",StringComparison.Ordinal)); }),
    ("emoji moves as one text element", () => { var b = new DocumentBuffer("😀x"); b.MoveBy(0,1); Equal(2,b.Column); b.MoveBy(0,1); Equal(3,b.Column); b.MoveBy(0,-1); Equal(2,b.Column); b.MoveBy(0,-1); Equal(0,b.Column); }),
    ("combining mark moves as one text element", () => { var b = new DocumentBuffer("e\u0301x"); b.MoveBy(0,1); Equal(2,b.Column); b.MoveBy(0,-1); Equal(0,b.Column); }),
    ("move to middle of surrogate pair snaps safely", () => { var b = new DocumentBuffer("😀x"); b.MoveTo(0,1); Equal(0,b.Column); b.MoveTo(0,2); Equal(2,b.Column); }),
    ("move to middle of combined character snaps safely", () => { var b = new DocumentBuffer("e\u0301x"); b.MoveTo(0,1); Equal(0,b.Column); }),
    ("backspace removes entire emoji", () => { var b = new DocumentBuffer("a😀z"); b.MoveTo(0,3); b.Backspace(); Equal("az",b.Text); Equal(1,b.Column); }),
    ("backspace removes base and combining mark", () => { var b = new DocumentBuffer("e\u0301x"); b.MoveTo(0,2); b.Backspace(); Equal("x",b.Text); Equal(0,b.Column); }),
    ("delete removes entire emoji", () => { var b = new DocumentBuffer("😀x"); b.DeleteCharacter(); Equal("x",b.Text); Equal(0,b.Column); }),
    ("delete removes combined character", () => { var b = new DocumentBuffer("e\u0301x"); b.DeleteCharacter(); Equal("x",b.Text); }),
    ("unicode insertion and undo", () => { var b = new DocumentBuffer(); b.InsertText("😀"); Equal("😀",b.Text); Equal(2,b.Column); True(b.Undo()); Equal("",b.Text); True(b.Redo()); Equal("😀",b.Text); }),
    ("combined character insertion and undo", () => { var b = new DocumentBuffer(); b.InsertText("e\u0301"); Equal(2,b.Column); b.Undo(); Equal("",b.Text); }),
    ("unicode range includes whole emoji", () => { var b = new DocumentBuffer("😀x"); Equal("😀",b.GetRange(new Position(0,0),new Position(0,0))); }),
    ("unicode range clamps interior position", () => { var b = new DocumentBuffer("😀x"); Equal("😀",b.GetRange(new Position(0,1),new Position(0,1))); }),
    ("unicode deletion preserves adjacent text", () => { var b = new DocumentBuffer("a😀b"); b.DeleteRange(new Position(0,1),new Position(0,1)); Equal("ab",b.Text); }),
    ("unicode offset snaps to safe boundary", () => { var b = new DocumentBuffer("😀x"); Equal(0,b.OffsetOf(new Position(0,1))); Equal(2,b.OffsetOf(new Position(0,2))); }),
    ("unicode editor input is one undo step", () => { var e = new EditorEngine(); e.InputText("i😀"); Equal("😀",e.Buffer.Text); Equal(2,e.Buffer.Column); e.Undo(); Equal("",e.Buffer.Text); }),
    ("combined editor input is one undo step", () => { var e = new EditorEngine(); e.InputText("ie\u0301"); Equal("e\u0301",e.Buffer.Text); e.Undo(); Equal("",e.Buffer.Text); }),
    ("unicode editing preserves ii mapping", () => { var e = new EditorEngine(); e.InputText("i😀ii"); Equal(EditorMode.Normal,e.Mode); Equal("😀",e.Buffer.Text); }),
    ("visual delete includes whole emoji", () => { var e = new EditorEngine(new DocumentBuffer("😀x")); e.InputText("vd"); Equal("x",e.Buffer.Text); }),
    ("unicode preserves saved state through undo redo", () => { var b = new DocumentBuffer("😀"); b.MarkSaved(); b.MoveTo(0,2); b.InsertText("x"); True(b.IsDirty); b.Undo(); True(!b.IsDirty); b.Redo(); True(b.IsDirty); }),
    ("grapheme movement on a second line", () => { var b = new DocumentBuffer("a\n😀b"); b.MoveTo(1,0); b.MoveBy(0,1); Equal(new Position(1,2),b.Cursor); b.MoveBy(-1,0); Equal(new Position(0,1),b.Cursor); }),
    ("ascii editing regression", () => { var b = new DocumentBuffer("abc"); b.MoveTo(0,2); b.Backspace(); Equal("ac",b.Text); b.DeleteCharacter(); Equal("a",b.Text); }),
};

var failures = 0;
foreach (var test in tests)
{
    try { test.Run(); Console.WriteLine($"PASS {test.Name}"); }
    catch (Exception exception) { failures++; Console.Error.WriteLine($"FAIL {test.Name}: {exception.Message}"); }
}
Console.WriteLine($"\nSUMMARY tests={tests.Count} passed={tests.Count - failures} failed={failures}");
return failures == 0 ? 0 : 1;

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected <{expected}> but got <{actual}>");
}
static void True(bool condition)
{
    if (!condition) throw new InvalidOperationException("Expected true");
}
