# RudyVim C# Rewrite 0.1.0

**Development milestone:** a fresh C# modal text editor with an Avalonia desktop GUI.

This project is **not Neovim**, a drop-in Neovim replacement, or a port of its C engine. It is an independently written proof of concept intended to grow into a Neovim-inspired desktop editor. **It does not launch `nvim`**, Neovim-Qt, or a terminal emulator.

## Implemented features (not yet runtime-verified)

- Pure C# `DocumentBuffer`: insert text, lines, delete, split/join lines, cursor positioning, undo/redo, dirty state, selection ranges, CRLF normalization.
- Pure C# `EditorEngine`: Normal, Insert, Visual, Search and Command modes.
- Normal-mode motions: `h j k l`, `0`, `$`, `w`, `b`, `gg`, `G`.
- Editing: `i a I A o O`, `x`, `dd`, `yy`, `p`, `J`, `u`, visual `v`, `d`, `y`.
- Commands: `:w`, `:q`, `:q!`, `:wq`, `:e file`, `:new`, `:set number`, `:set nonumber`, `:undo`, `:redo`, `:help`, `:version`.
- `/term` search (case-insensitive; first match after cursor; wraps).
- Rudy's Insert-mode `ii` exit mapping. **Unlike Neovim, this initial implementation has no mapping timeout**: consecutive `ii` will always exit Insert mode.
- Graphical window: Catppuccin-inspired colors, file/folder explorer, toolbar, line numbers, visible cursor indicator, save/open dialogs, status bar and built-in help window.
- `Ctrl+S` Save, `Ctrl+O` Open, `Ctrl+Z` Undo, `Ctrl+R` Redo, `Ctrl+Q` Quit, `Space` then `e` to toggle explorer (while the editor surface is focused).
- UTF-8 file reads/writes and preservation of LF vs CRLF on open/save. No arbitrary binary-file support.

### Important current limitations

This is a basic editor, not a complete Neovim rewrite. No Vimscript/Lua plugin compatibility, Neovim RPC/API, LSP, tree-sitter, macros, advanced registers, block visual mode, tabs/buffers, splits, diff mode, terminal emulation, syntax highlighting, replace mode, persistent config, or complex keymap timing yet. Text positions are UTF-16 code-unit based, not grapheme-cluster aware. Rendering rebuilds visible lines each edit and has not been optimized for huge files. The explorer uses folder navigation and an **Open selected** action rather than a full NvimTree-style tree view. Normal-mode command counts are not implemented. Integration and native GUI tests remain outstanding.

## Requirements

- **Build:** .NET 10 SDK and internet access to restore Avalonia NuGet packages.
- **Windows 11:** .NET desktop compilation via Windows SDK/.NET SDK; optional Inno Setup 6 for Setup EXE.
- **Manjaro Linux:** .NET 10 SDK, `base-devel`/`makepkg`, X11 or supported Wayland/X11 desktop and Avalonia native libraries.
- **Run:** published builds use `--self-contained true`, so an installed .NET runtime is not required. Linux still needs desktop-native system libraries.

## Run from source

```sh
dotnet run --project src/RudyVim.Desktop
```

Optionally pass an existing file path after `--`:

```sh
dotnet run --project src/RudyVim.Desktop -- examples/Welcome.txt
```

## Core C# regression tests

```sh
dotnet run --project tests/RudyVim.Core.Tests -c Release
```

Tests use only the .NET SDK, no xUnit/NUnit download. They exercise core buffer behavior and Vim-mode commands. They do **not** automate clicks on the actual GUI. Test results must be collected on a machine with .NET 10 installed.

## Windows build and installer

In PowerShell:

```powershell
.\build\Build-Windows.ps1
```

This runs the C# tests, publishes a Windows x64 **GUI WinExe** self-contained build to `dist/windows-x64`, and generates `dist/installers/RudyVim-CSharp-0.1-Windows-Setup.exe` if Inno Setup 6 is installed. With no Inno Setup, a portable `RudyVim.exe` is still produced. The EXE does not open a terminal window.

## Manjaro Linux native package

```bash
sudo pacman -S --needed dotnet-sdk base-devel fontconfig libx11 libice libsm libxext libxrender
./build/build-manjaro.sh
sudo pacman -U dist/installers/rudyvim-csharp-0.1.0-1-x86_64.pkg.tar.zst
```

The shell script runs tests, publishes a self-contained Linux x64 GUI executable, then uses `makepkg` to create the pacman package. The installed launcher is `rudyvim` and the `.desktop` file has `Terminal=false`.

If you build on a platform without `makepkg`, the script can still publish Linux binaries but cannot assemble the pacman package.

## GitHub Actions

`.github/workflows/build.yml` compiles on Windows and Ubuntu runners. The Linux runner also packages a native pacman installer inside an Arch Linux Docker container. This workflow is included but has not been executed or published to a repository.

## Project layout

- `src/RudyVim.Core/`: independent C# editing engine
- `src/RudyVim.Desktop/`: Avalonia GUI
- `tests/RudyVim.Core.Tests/`: executable C# regression suite
- `tests/test_project_structure.py`: Python build/source sanity checks
- `build/`: Windows/Manjaro publish scripts
- `packaging/windows/`: Inno Setup definition
- `packaging/manjaro/`: PKGBUILD, launcher, .desktop entry

## Verification note

**This development environment does not contain the .NET SDK, Inno Setup, or makepkg, and internet is unavailable.** The C# code, native GUI, and installers therefore **could not be compiled or executed here**. Passing project structure tests does not prove the C# build succeeds. Build and runtime testing must be done on a .NET 10-capable Windows or Manjaro machine, or through the supplied GitHub Actions workflow.

The project does not modify your existing RudyVim, Neovim, or LazyVim installation. It deliberately uses the distinct package name `rudyvim-csharp` and application title `RudyVim C# Rewrite` during this prototype phase.
