# RudyEdit project status

- **Scope:** custom C# engine + Avalonia GUI, with long-term Neovim command compatibility, code editor, RTF, and hierarchical notebook modes.
- **Current starting point:** previously created `RudyVim` C# 0.1 proof of concept, provided to this repository bootstrap without claiming verified native compilation.
- **Implemented in source:** document buffer, basic editing modes and commands, prototype Avalonia desktop interface, build scripts and a custom regression runner.
- **Not implemented:** full Neovim compatibility, Lua/Vimscript/VS Code plugin compatibility, LSP, Tree-sitter, RTF, notebooks, advanced config and XML keymaps.
- **CI verified:** Windows and Ubuntu C# builds, core tests, installer packaging jobs, and a Linux Xvfb process-startup smoke check passed on the initial GitHub Actions baseline. **Still not verified:** native Windows 11/Manjaro interactive desktop behavior, installers executed on real target desktops.

**Initial release gate:** CI executes on Windows and Linux; all defined core tests pass; installers are generated; manual GUI launch/open/save/close passes on real Windows 11 and Manjaro systems. A passing CI build alone is not sufficient for calling 1.0 ready.

**Known risks:** UI automation on hosted runners is limited, Arch Linux container packaging is not equivalent to Manjaro QA, Avalonia native dependencies must be tested on each target, public contributions need code/third-party license reviews.

## Milestone 0.2: Unicode safety (in progress)

- C# document cursor columns remain UTF-16 offsets, but horizontal movement, insertion, deletion and visual ranges now respect Unicode text-element boundaries.
- Added targeted regression cases covering surrogate-pair emoji, combining marks, undo/redo, selection and the existing `ii` mapping.
- **Limitations:** Unicode-aware word motions, bidirectional display, IME composition, tab-display widths, long-line performance and Neovim command parity require further work. Do not describe this as completed 1.0 or full Unicode editing support.
- The Milestone 0.2 changes should remain on a development pull request until Windows and Linux CI checks pass, followed by manual GUI acceptance tests.

## Manjaro QA: explorer Enter key (PR #2)

- User validation: all previously suggested core/manual checks passed on Manjaro except the explorer required clicking **Open selected** instead of Enter.
- Update: wire the explorer ListBox Enter key to the existing open-selected path; preserve list focus after entering a directory and return to editor on file open.
- Source regression guards and a manual acceptance checklist added. Native Manjaro and Windows revalidation of the change is still pending.

## File manager double-click input (PR #2)

- Windows 11 and Manjaro 0.2 beta installed and core manual checks passed per user report; missing double-click activation reported on both platforms.
- Fix: use Avalonia `DoubleTapped`, resolve the clicked `ListBoxItem`, and forward to the shared file/folder open function. Empty-space double clicks are ignored.
- Expanded source-level regression coverage and manual acceptance cases. Real Windows 11/Manjaro double-click testing of the new build remains **pending**.
