"""Regression guards for file explorer keyboard activation.

These tests validate the wiring and focus behavior in source. They do not
replace manual or automated desktop interaction tests on Windows/Manjaro.
"""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
MAIN = (ROOT / "src/RudyVim.Desktop/MainWindow.cs").read_text(encoding="utf-8")

class ExplorerKeyboardRegressionTests(unittest.TestCase):
    def test_double_tap_is_wired_to_list(self):
        self.assertIn("_fileList.DoubleTapped += FileListOnDoubleTapped;", MAIN)

    def test_double_tap_handler_uses_pointer_target(self):
        begin = MAIN.index("private async void FileListOnDoubleTapped(")
        end = MAIN.index("private async Task OpenSelectedAsync(", begin)
        handler = MAIN[begin:end]
        self.assertIn("(e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)", handler)
        self.assertIn("if (item is null) return;", handler)
        self.assertIn("_fileList.IndexFromContainer(item)", handler)
        self.assertIn("if (index < 0 || index >= _entries.Count) return;", handler)
        self.assertIn("_fileList.SelectedIndex = index;", handler)
        self.assertIn("await OpenSelectedAsync();", handler)

    def test_double_tap_does_not_activate_blank_area(self):
        begin = MAIN.index("private async void FileListOnDoubleTapped(")
        end = MAIN.index("private async Task OpenSelectedAsync(", begin)
        handler = MAIN[begin:end]
        self.assertLess(handler.index("if (item is null) return;"), handler.index("await OpenSelectedAsync();"))
        self.assertLess(handler.index("if (index < 0 || index >= _entries.Count) return;"),
                        handler.index("await OpenSelectedAsync();"))

    def test_double_tap_uses_shared_open_selected_routine(self):
        self.assertIn('MakeButton("Open selected", () => _ = OpenSelectedAsync())', MAIN)
        self.assertIn("await OpenSelectedAsync();", MAIN)

    def test_double_tap_documented_in_help(self):
        self.assertIn("or double-click a file or folder to open it.", MAIN)

    def test_enter_wired_to_list_in_tunnel(self):
        self.assertIn(
            "_fileList.AddHandler(InputElement.KeyDownEvent, FileListOnKeyDown, RoutingStrategies.Tunnel);",
            MAIN
        )

    def test_enter_only_with_no_modifiers(self):
        self.assertRegex(
            MAIN,
            r"private async void FileListOnKeyDown\(object\? sender, KeyEventArgs e\)"
        )
        self.assertIn("if (e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None) return;", MAIN)
        self.assertIn("e.Handled = true;", MAIN)

    def test_keyboard_uses_same_open_logic_as_button(self):
        self.assertIn('MakeButton("Open selected", () => _ = OpenSelectedAsync())', MAIN)
        # Scope the assertion to the actual Enter handler, not the whole file.
        # Avoid fragile regex escaping of C# punctuation.
        handler_start = MAIN.index("private async void FileListOnKeyDown(")
        handler_end = MAIN.index("private async Task OpenSelectedAsync(", handler_start)
        handler_body = MAIN[handler_start:handler_end]
        self.assertIn("await OpenSelectedAsync();", handler_body)

    def test_directory_navigation_stays_in_explorer(self):
        self.assertTrue(re.search(
            r"if \(item.IsDirectory\)\s*\{.*?"
            r"RefreshExplorer\(\);.*?"
            r"_fileList.SelectedIndex = _entries.Count > 0 \? 0 : -1;.*?"
            r"_fileList.Focus\(\);\s*return;",
            MAIN, re.S
        ))

    def test_file_open_focuses_editor(self):
        self.assertTrue(re.search(
            r"await OpenFileAsync\(item.Path\);\s*_inputSurface.Focus\(\);", MAIN
        ))

    def test_empty_list_selection_is_safe(self):
        self.assertIn(
            "if (_fileList.SelectedIndex < 0 || _fileList.SelectedIndex >= _entries.Count) return;",
            MAIN
        )

    def test_help_documents_enter_behavior(self):
        self.assertIn("File explorer: select with mouse or Up/Down arrows; press Enter", MAIN)
        self.assertIn("or double-click a file or folder to open it.", MAIN)

if __name__ == "__main__":
    unittest.main(verbosity=2)
