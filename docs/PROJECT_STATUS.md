# RudyEdit project status

- **Scope:** custom C# engine + Avalonia GUI, with long-term Neovim command compatibility, code editor, RTF, and hierarchical notebook modes.
- **Current starting point:** previously created `RudyVim` C# 0.1 proof of concept, provided to this repository bootstrap without claiming verified native compilation.
- **Implemented in source:** document buffer, basic editing modes and commands, prototype Avalonia desktop interface, build scripts and a custom regression runner.
- **Not implemented:** full Neovim compatibility, Lua/Vimscript/VS Code plugin compatibility, LSP, Tree-sitter, RTF, notebooks, advanced config and XML keymaps.
- **Not yet verified:** C# build and C# tests in GitHub Actions, actual GUI startup, installer execution, Manjaro desktop behavior.

**Initial release gate:** CI executes on Windows and Linux; all defined core tests pass; installers are generated; manual GUI launch/open/save/close passes on real Windows 11 and Manjaro systems. A passing CI build alone is not sufficient for calling 1.0 ready.

**Known risks:** UI automation on hosted runners is limited, Arch Linux container packaging is not equivalent to Manjaro QA, Avalonia native dependencies must be tested on each target, public contributions need code/third-party license reviews.
