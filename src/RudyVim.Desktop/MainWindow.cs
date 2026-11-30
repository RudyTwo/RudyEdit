using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using RudyVim.Core;

namespace RudyVim.Desktop;

public sealed class MainWindow : Window
{
    private static readonly IBrush BackgroundBrush = new SolidColorBrush(Color.Parse("#1e1e2e"));
    private static readonly IBrush PanelBrush = new SolidColorBrush(Color.Parse("#181825"));
    private static readonly IBrush TextBrush = new SolidColorBrush(Color.Parse("#cdd6f4"));
    private static readonly IBrush SubtleBrush = new SolidColorBrush(Color.Parse("#9399b2"));
    private static readonly IBrush AccentBrush = new SolidColorBrush(Color.Parse("#89b4fa"));

    private readonly EditorEngine _engine = new();
    private readonly Border _inputSurface;
    private readonly StackPanel _lineStack;
    private readonly ScrollViewer _editorScroll;
    private readonly TextBlock _status;
    private readonly TextBlock _message;
    private readonly TextBlock _command;
    private readonly ListBox _fileList;
    private readonly Border _explorer;
    private readonly Grid _workspace;
    private readonly List<FileItem> _entries = new();
    private string _directory = Environment.CurrentDirectory;
    private string? _filePath;
    private string _lineEnding = Environment.NewLine;
    private bool _forceClose;
    private bool _leaderPending;

    public MainWindow(string[]? args)
    {
        Title = "RudyVim | C# Rewrite 0.1";
        Width = 1220;
        Height = 780;
        MinWidth = 730;
        MinHeight = 450;
        Background = BackgroundBrush;
        Foreground = TextBrush;

        var root = new Grid { RowDefinitions = new RowDefinitions("44,*,29,29") };
        Content = root;

        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Background = PanelBrush,
            Spacing = 4,
            Margin = new Thickness(8, 5)
        };
        toolbar.Children.Add(MakeButton("New", () => NewDocument()));
        toolbar.Children.Add(MakeButton("Open", () => _ = OpenDocumentDialogAsync()));
        toolbar.Children.Add(MakeButton("Save", () => _ = SaveDocumentAsync(false)));
        toolbar.Children.Add(MakeButton("Save As", () => _ = SaveDocumentAsync(true)));
        toolbar.Children.Add(MakeButton("Undo", () => { _engine.Undo(); Refresh(); }));
        toolbar.Children.Add(MakeButton("Redo", () => { _engine.Redo(); Refresh(); }));
        toolbar.Children.Add(MakeButton("Explorer", ToggleExplorer));
        toolbar.Children.Add(MakeButton("Help", () => _ = ShowHelpAsync()));
        root.Children.Add(toolbar);
        Grid.SetRow(toolbar, 0);

        _workspace = new Grid { ColumnDefinitions = new ColumnDefinitions("250,*") };
        Grid.SetRow(_workspace, 1);
        root.Children.Add(_workspace);

        var explorerHeader = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 3,
            Margin = new Thickness(5)
        };
        explorerHeader.Children.Add(MakeButton("Up", () =>
        {
            var parent = Directory.GetParent(_directory);
            if (parent != null) { _directory = parent.FullName; RefreshExplorer(); }
        }));
        explorerHeader.Children.Add(MakeButton("Open selected", () => _ = OpenSelectedAsync()));
        explorerHeader.Children.Add(MakeButton("Refresh", RefreshExplorer));

        _fileList = new ListBox
        {
            Background = PanelBrush,
            Foreground = TextBrush,
            FontSize = 13,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        // Handle Enter before a focused ListBoxItem can consume it.
        // Arrow keys retain Avalonia's standard list navigation behavior.
        _fileList.AddHandler(InputElement.KeyDownEvent, FileListOnKeyDown, RoutingStrategies.Tunnel);
        // Mouse, touch, and pen gestures activate only the item actually double-tapped.
        _fileList.DoubleTapped += FileListOnDoubleTapped;
        var explorerContent = new DockPanel();
        DockPanel.SetDock(explorerHeader, Dock.Top);
        explorerContent.Children.Add(explorerHeader);
        explorerContent.Children.Add(_fileList);
        _explorer = new Border
        {
            Background = PanelBrush,
            BorderBrush = new SolidColorBrush(Color.Parse("#45475a")),
            BorderThickness = new Thickness(0, 0, 1, 0),
            Child = explorerContent
        };
        _workspace.Children.Add(_explorer);
        Grid.SetColumn(_explorer, 0);

        _lineStack = new StackPanel { Spacing = 0 };
        _editorScroll = new ScrollViewer
        {
            Background = BackgroundBrush,
            Content = _lineStack,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        _inputSurface = new Border
        {
            Background = BackgroundBrush,
            Focusable = true,
            Child = _editorScroll
        };
        _inputSurface.KeyDown += InputSurfaceOnKeyDown;
        _inputSurface.TextInput += InputSurfaceOnTextInput;
        _inputSurface.PointerPressed += (_, _) => _inputSurface.Focus();
        _workspace.Children.Add(_inputSurface);
        Grid.SetColumn(_inputSurface, 1);

        var statusGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("220,*,135"),
            Background = AccentBrush
        };
        _status = new TextBlock { FontWeight = FontWeight.Bold, Foreground = PanelBrush, Margin = new Thickness(9, 5, 4, 3) };
        statusGrid.Children.Add(_status);
        _message = new TextBlock { Foreground = PanelBrush, Margin = new Thickness(6, 5, 4, 3), TextTrimming = TextTrimming.CharacterEllipsis };
        Grid.SetColumn(_message, 1);
        statusGrid.Children.Add(_message);
        _command = new TextBlock { Foreground = PanelBrush, Margin = new Thickness(4, 5, 8, 3), HorizontalAlignment = HorizontalAlignment.Right };
        Grid.SetColumn(_command, 2);
        statusGrid.Children.Add(_command);
        Grid.SetRow(statusGrid, 2);
        root.Children.Add(statusGrid);

        var commandBar = new TextBlock
        {
            Text = "NORMAL  i Insert   Esc Normal   : Commands   / Search   Ctrl+S Save   Space+E Explorer",
            Foreground = SubtleBrush,
            Margin = new Thickness(12, 4)
        };
        Grid.SetRow(commandBar, 3);
        root.Children.Add(commandBar);

        Opened += async (_, _) =>
        {
            RefreshExplorer();
            if (args is { Length: > 0 } && File.Exists(args[0])) await OpenFileAsync(args[0]);
            Refresh();
            _inputSurface.Focus();
        };
        Closing += (_, e) =>
        {
            if (!_forceClose && _engine.Buffer.IsDirty)
            {
                e.Cancel = true;
                _engine.Report("Unsaved changes. Save first, or use :q! to exit.");
                Refresh();
            }
        };
    }

    private static Button MakeButton(string title, Action action)
    {
        var button = new Button
        {
            Content = title,
            Padding = new Thickness(9, 4),
            MinWidth = 0,
            FontSize = 12
        };
        button.Click += (_, _) => action();
        return button;
    }

    private void ToggleExplorer()
    {
        _explorer.IsVisible = !_explorer.IsVisible;
        _workspace.ColumnDefinitions[0].Width = new GridLength(_explorer.IsVisible ? 250 : 0);
        _inputSurface.Focus();
    }

    private void RefreshExplorer()
    {
        _entries.Clear();
        try
        {
            foreach (var path in Directory.EnumerateDirectories(_directory).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                _entries.Add(new FileItem(path, true));
            foreach (var path in Directory.EnumerateFiles(_directory).Where(x => !x.EndsWith("~", StringComparison.Ordinal)).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                _entries.Add(new FileItem(path, false));
            _fileList.ItemsSource = null;
            _fileList.ItemsSource = _entries.Select(x => x.Display).ToList();
            _engine.Report($"Explorer: {_directory}");
        }
        catch (Exception error)
        {
            _engine.Report($"Cannot list folder: {error.Message}");
        }
        Refresh();
    }

    private async void FileListOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None) return;
        e.Handled = true;
        // Match the existing Open selected button for files and directories.
        await OpenSelectedAsync();
    }

    private async void FileListOnDoubleTapped(object? sender, TappedEventArgs e)
    {
        // Do not open the previously selected item if the user double-clicks empty space.
        var item = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
        if (item is null) return;
        var index = _fileList.IndexFromContainer(item);
        if (index < 0 || index >= _entries.Count) return;

        // The pointer target is authoritative, rather than SelectedIndex from a previous click.
        _fileList.SelectedIndex = index;
        e.Handled = true;
        await OpenSelectedAsync();
    }

    private async Task OpenSelectedAsync()
    {
        if (_fileList.SelectedIndex < 0 || _fileList.SelectedIndex >= _entries.Count) return;
        var item = _entries[_fileList.SelectedIndex];
        if (item.IsDirectory)
        {
            _directory = item.Path;
            RefreshExplorer();
            // Keep keyboard navigation inside the explorer after entering a folder.
            _fileList.SelectedIndex = _entries.Count > 0 ? 0 : -1;
            _fileList.Focus();
            return;
        }

        await OpenFileAsync(item.Path);
        _inputSurface.Focus();
    }

    private void NewDocument()
    {
        if (_engine.Buffer.IsDirty) { _engine.Report("Save changes before creating a new file."); Refresh(); return; }
        _engine.LoadText("");
        _filePath = null;
        Title = "RudyVim | Untitled";
        Refresh();
        _inputSurface.Focus();
    }

    private async Task OpenDocumentDialogAsync()
    {
        if (_engine.Buffer.IsDirty) { _engine.Report("Save changes before opening another file."); Refresh(); return; }
        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Open file", AllowMultiple = false });
        var file = picked.FirstOrDefault();
        if (file != null) await OpenFileAsync(file.Path.LocalPath);
        _inputSurface.Focus();
    }

    private async Task OpenFileAsync(string path)
    {
        if (_engine.Buffer.IsDirty) { _engine.Report("Save changes before opening another file."); Refresh(); return; }
        try
        {
            var text = await File.ReadAllTextAsync(path);
            _lineEnding = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            _engine.LoadText(text);
            _filePath = Path.GetFullPath(path);
            _directory = Path.GetDirectoryName(_filePath) ?? _directory;
            Title = $"RudyVim | {Path.GetFileName(_filePath)}";
            RefreshExplorer();
        }
        catch (Exception error) { _engine.Report($"Open failed: {error.Message}"); }
        Refresh();
    }

    private async Task<bool> SaveDocumentAsync(bool saveAs)
    {
        var target = saveAs ? null : _filePath;
        if (target == null)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save file",
                SuggestedFileName = _filePath == null ? "untitled.txt" : Path.GetFileName(_filePath)
            });
            if (file == null) return false;
            target = file.Path.LocalPath;
        }
        try
        {
            var text = _engine.Buffer.Text.Replace("\n", _lineEnding, StringComparison.Ordinal);
            await File.WriteAllTextAsync(target, text, new UTF8Encoding(false));
            _filePath = target;
            _engine.Buffer.MarkSaved();
            _engine.Report($"Saved {Path.GetFileName(target)}");
            Title = $"RudyVim | {Path.GetFileName(target)}";
            RefreshExplorer();
            Refresh();
            return true;
        }
        catch (Exception error) { _engine.Report($"Save failed: {error.Message}"); Refresh(); return false; }
    }

    private async void InputSurfaceOnKeyDown(object? sender, KeyEventArgs e)
    {
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (ctrl)
        {
            switch (e.Key)
            {
                case Key.S: e.Handled = true; await SaveDocumentAsync(false); return;
                case Key.O: e.Handled = true; await OpenDocumentDialogAsync(); return;
                case Key.Z: e.Handled = true; _engine.Undo(); Refresh(); return;
                case Key.R: e.Handled = true; _engine.Redo(); Refresh(); return;
                case Key.Q: e.Handled = true; if (!_engine.Buffer.IsDirty) { _forceClose = true; Close(); } else { _engine.Report("Unsaved changes: :w then :q or :q!"); Refresh(); } return;
            }
        }
        SpecialKey? key = e.Key switch
        {
            Key.Escape => SpecialKey.Escape,
            Key.Enter => SpecialKey.Enter,
            Key.Back => SpecialKey.Backspace,
            Key.Delete => SpecialKey.Delete,
            Key.Left => SpecialKey.Left,
            Key.Right => SpecialKey.Right,
            Key.Up => SpecialKey.Up,
            Key.Down => SpecialKey.Down,
            Key.Home => SpecialKey.Home,
            Key.End => SpecialKey.End,
            Key.Tab => SpecialKey.Tab,
            Key.PageUp => SpecialKey.PageUp,
            Key.PageDown => SpecialKey.PageDown,
            _ => null
        };
        if (key != null)
        {
            if (key == SpecialKey.Escape) _leaderPending = false;
            e.Handled = true;
            var action = _engine.InputSpecial(key.Value);
            await ApplyActionAsync(action);
            Refresh();
        }
    }

    private void InputSurfaceOnTextInput(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text)) return;
        e.Handled = true;
        if (_engine.Mode == EditorMode.Normal && e.Text == " ")
        {
            _leaderPending = true;
            return;
        }
        if (_leaderPending)
        {
            _leaderPending = false;
            if (_engine.Mode == EditorMode.Normal && e.Text == "e")
            {
                ToggleExplorer();
                return;
            }
        }
        if (e.Text == "\u001b") _engine.InputSpecial(SpecialKey.Escape);
        else _engine.InputText(e.Text);
        Refresh();
    }

    private async Task ApplyActionAsync(EditorAction action)
    {
        switch (action.Kind)
        {
            case EditorActionKind.Save:
                await SaveDocumentAsync(false); break;
            case EditorActionKind.SaveAndQuit:
                if (await SaveDocumentAsync(false)) { _forceClose = true; Close(); }
                break;
            case EditorActionKind.Quit:
                _forceClose = true; Close(); break;
            case EditorActionKind.Open:
                if (string.IsNullOrWhiteSpace(action.Argument)) await OpenDocumentDialogAsync();
                else await OpenFileAsync(action.Argument);
                break;
            case EditorActionKind.New:
                NewDocument(); break;
            case EditorActionKind.ShowHelp:
                await ShowHelpAsync(); break;
        }
    }

    private async Task ShowHelpAsync()
    {
        var help = new Window
        {
            Title = "RudyVim C# 0.1 | Help",
            Width = 640,
            Height = 530,
            Background = BackgroundBrush,
            Content = new ScrollViewer
            {
                Content = new TextBlock
                {
                    Text = HelpText,
                    Foreground = TextBrush,
                    FontFamily = new FontFamily("Consolas, monospace"),
                    Margin = new Thickness(22),
                    TextWrapping = TextWrapping.Wrap
                }
            }
        };
        await help.ShowDialog(this);
        _inputSurface.Focus();
    }

    private const string HelpText = """
        RudyVim C# Rewrite 0.1: independent early editor

        Normal mode: h j k l, 0, $, w, b, gg, G
        Insert mode: i, a, I, A, o, O; Esc returns to Normal
        Rudy's shortcut: type ii to exit Insert mode (experimental)
        Editing: x delete character, dd delete line, yy yank line,
                 p paste line, J join lines, u undo, v visual selection,
                 d delete visual selection, y yank visual selection
        Find: /text Enter
        Command mode: :w, :q, :q!, :wq, :e file, :new, :set number,
                      :set nonumber, :undo, :redo, :help, :version
        Ctrl+S Save, Ctrl+O Open, Ctrl+Z Undo, Ctrl+R Redo, Ctrl+Q Quit

        Limitations: this is not full Neovim. No Vimscript, Lua plugins,
        LSP, tree-sitter, macros, buffers/tabs, registers, split panes,
        syntax coloring or Neovim API yet. Columns use UTF-16 offsets;
        text-element deletion and movement are protected, but complex
        IME behavior and Unicode word motions still need work.

        File explorer: select with mouse or Up/Down arrows; press Enter
        or double-click a file or folder to open it. 'Open selected' is optional.
        """;

    private void Refresh()
    {
        _lineStack.Children.Clear();
        var activeRow = _engine.Buffer.Row;
        var visual = _engine.VisualAnchor;
        var start = visual == null ? activeRow : Math.Min(activeRow, visual.Value.Row);
        var end = visual == null ? activeRow : Math.Max(activeRow, visual.Value.Row);
        for (var row = 0; row < _engine.Buffer.LineCount; row++)
        {
            var text = _engine.Buffer.Lines[row];
            if (row == activeRow)
            {
                var cursor = Math.Clamp(_engine.Buffer.Column, 0, text.Length);
                text = text.Insert(cursor, "▏");
            }
            var number = _engine.ShowLineNumbers ? $"{row + 1,4}  " : "";
            var line = new TextBlock
            {
                Text = number + text,
                FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
                FontSize = 15,
                Foreground = row == activeRow ? AccentBrush : TextBrush,
                MinHeight = 23,
                Margin = new Thickness(9, 1)
            };
            _lineStack.Children.Add(new Border
            {
                Child = line,
                Background = row >= start && row <= end ? new SolidColorBrush(Color.Parse("#313244")) : BackgroundBrush
            });
        }
        _status.Text = $"{_engine.Mode.ToString().ToUpperInvariant(),-7}  {(_engine.Buffer.IsDirty ? "[+]" : "[saved]")}";
        _message.Text = _engine.LastMessage;
        _command.Text = $"{_engine.Buffer.Row + 1}:{_engine.Buffer.Column + 1}  {_engine.Buffer.LineCount} lines";
        if (_engine.Mode is EditorMode.Command or EditorMode.Search)
            _message.Text = (_engine.Mode == EditorMode.Command ? ":" : "/") + _engine.CommandText;
        var y = activeRow * 24.5;
        var viewportHeight = _editorScroll.Bounds.Height;
        if (viewportHeight > 0 && (y < _editorScroll.Offset.Y || y > _editorScroll.Offset.Y + viewportHeight - 32))
            _editorScroll.Offset = new Vector(_editorScroll.Offset.X, Math.Max(0, y - viewportHeight / 2));
    }

    private sealed record FileItem(string Path, bool IsDirectory)
    {
        public string Display => (IsDirectory ? "📁  " : "📄  ") + System.IO.Path.GetFileName(Path);
    }
}
