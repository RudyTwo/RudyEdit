# RudyVim C# Rewrite: Incremental development roadmap

## 0.1: Editor engine + native-feeling GUI (this milestone)
Basic modal text editing, file operations, explorer panel, C# test harness, Windows and Manjaro publishing definitions.

## 0.2: Input fidelity and stability
- Character/grapheme-aware cursor positions and deletion; tab-aware display width.
- Expand Vim count prefixes, text objects and operators (e.g. 3dw, ciw, di(), f/F/t/T).
- Fix editor focus/IME edge cases, minimize layout redraw and add window scrolling tests.
- Dedicated confirmation dialogs and autosave/crash recovery.

## 0.3: UI navigation
- Full collapsible tree explorer, multiple buffers/tabs, split panes.
- Keyboard shortcut preferences stored as TOML/JSON or similar; no keymap guessing.
- Themes, syntax coloring, command palette, recent files and search across project.

## 0.4: Language intelligence
- LSP client for diagnostics, completion, hover and go-to-definition.
- Tree-sitter syntax highlighting/parsing and symbol navigation.
- Configurable external formatters and language tools.

## 0.5+: Advanced Vim behavior and compatibility
- Macros, registers, command history, dot-repeat, advanced motions, search and substitution.
- Decide whether to provide a Lua host and Neovim-compatible API shim. Full Neovim plugin compatibility would require a substantial compatibility layer; it is not guaranteed.

## Testing milestones
Each release should run pure C# unit tests, GUI automation on both target desktops, publish smoke tests, installation/uninstallation, version-upgrade tests, and saved-file integrity checks. Avoid declaring success based solely on static checks.
