"""Static structure checks only; these are NOT C# compilation or runtime tests."""
import pathlib
import re
import unittest
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parents[1]

def read(rel):
    return (ROOT / rel).read_text(encoding="utf-8")

class ProjectTests(unittest.TestCase):
    def test_core_csproj_xml(self):
        ET.fromstring(read("src/RudyVim.Core/RudyVim.Core.csproj"))
    def test_desktop_csproj_xml(self):
        ET.fromstring(read("src/RudyVim.Desktop/RudyVim.Desktop.csproj"))
    def test_tests_csproj_xml(self):
        ET.fromstring(read("tests/RudyVim.Core.Tests/RudyVim.Core.Tests.csproj"))
    def test_targets_net10(self):
        for p in ("src/RudyVim.Core/RudyVim.Core.csproj","src/RudyVim.Desktop/RudyVim.Desktop.csproj","tests/RudyVim.Core.Tests/RudyVim.Core.Tests.csproj"):
            self.assertIn("net10.0", read(p))
    def test_gui_is_windows_gui_subsystem(self):
        self.assertIn("<OutputType>WinExe</OutputType>", read("src/RudyVim.Desktop/RudyVim.Desktop.csproj"))
    def test_avalonia_references(self):
        x = read("src/RudyVim.Desktop/RudyVim.Desktop.csproj")
        for pkg in ("Avalonia.Desktop", "Avalonia.Themes.Fluent"):
            self.assertIn(pkg, x)
    def test_engine_independent_of_neovim(self):
        for p in (ROOT/"src/RudyVim.Core").glob("*.cs"):
            s = p.read_text(encoding="utf-8")
            self.assertNotIn('Process.Start("nvim"', s)
            self.assertNotIn("using Avalonia", s)
    def test_editor_modes(self):
        e = read("src/RudyVim.Core/EditorEngine.cs")
        for m in ("Normal", "Insert", "Visual", "Command", "Search"):
            self.assertRegex(e, r"\b"+m+r"\b")
    def test_write_save_quit_commands(self):
        e = read("src/RudyVim.Core/EditorEngine.cs")
        for t in ('"w"', '"wq"', '"q!"', '"e "', '"set number"'):
            self.assertIn(t, e)
    def test_core_undo_redo(self):
        b = read("src/RudyVim.Core/DocumentBuffer.cs")
        for t in ("public bool Undo()", "public bool Redo()", "public void InsertText", "public void DeleteRange", "public void MarkSaved"):
            self.assertIn(t, b)
    def test_normal_mode_motions(self):
        e = read("src/RudyVim.Core/EditorEngine.cs")
        for c in ("'h'", "'j'", "'k'", "'l'", "'G'", "'w'", "'b'"):
            self.assertIn(c, e)
    def test_file_picker_and_save(self):
        s = read("src/RudyVim.Desktop/MainWindow.cs")
        for t in ("OpenFilePickerAsync", "SaveFilePickerAsync", "WriteAllTextAsync", "ReadAllTextAsync"):
            self.assertIn(t, s)
    def test_no_terminal_in_desktop(self):
        s = read("packaging/manjaro/rudyvim.desktop")
        self.assertIn("Terminal=false", s)
    def test_pacman_package(self):
        s = read("packaging/manjaro/PKGBUILD")
        self.assertIn("pkgname=rudyvim-csharp", s)
        self.assertIn("/opt/rudyvim", s)
    def test_inno_installer(self):
        s = read("packaging/windows/RudyVim.iss")
        self.assertIn("[Setup]", s)
        self.assertIn("[Files]", s)
        self.assertIn("RudyVim.exe", s)
    def test_publish_windows_selfcontained(self):
        s = read("build/Build-Windows.ps1")
        self.assertIn("win-x64", s)
        self.assertIn("PublishSingleFile=true", s)
        self.assertIn("--self-contained true", s)
    def test_publish_linux_selfcontained(self):
        s = read("build/build-manjaro.sh")
        self.assertIn("linux-x64", s)
        self.assertIn("--self-contained true", s)
    def test_no_binary_claim(self):
        self.assertFalse((ROOT/"dist/windows-x64/RudyVim.exe").exists())
        self.assertFalse((ROOT/"dist/linux-x64/RudyVim").exists())
    def test_cross_platform_ci_present(self):
        s = read(".github/workflows/ci.yml")
        self.assertIn("windows-latest", s)
        self.assertIn("ubuntu-latest", s)
    def test_core_tests_present(self):
        s = read("tests/RudyVim.Core.Tests/Program.cs")
        self.assertGreaterEqual(s.count('("'), 40)
    def test_shell_shebang(self):
        for p in ("build/build-manjaro.sh", "packaging/manjaro/rudyvim"):
            self.assertTrue(read(p).startswith("#!"),p)
    def test_line_ending_preservation(self):
        self.assertIn("_lineEnding", read("src/RudyVim.Desktop/MainWindow.cs"))
    def test_existing_install_not_overwritten(self):
        self.assertIn("rudyvim-csharp", read("packaging/manjaro/PKGBUILD"))
    def test_no_python_runtime_required(self):
        self.assertNotIn("python", read("src/RudyVim.Desktop/Program.cs").lower())

if __name__ == '__main__':
    unittest.main(verbosity=2)
