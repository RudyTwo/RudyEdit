# RudyEdit testing strategy

Testing is a first-class development requirement. The initial pipeline checks the independently implemented editing core, source structure, platform-specific builds and package composition.

| Layer | Run on | Release criterion |
| --- | --- | --- |
| Static structure and security hygiene | Windows/Linux CI | No failures |
| C# engine regression tests | Windows/Linux CI | No failures, report artifacts present |
| Windows GUI compile/publish | Windows CI | Executable and installer generated |
| Linux GUI compile/publish | Ubuntu CI | Linux binary and archive generated |
| Arch-style pacman installer | Arch container on Ubuntu CI | Pacman archive generated and validated |
| Headless GUI startup smoke | Ubuntu with Xvfb | Process starts and stays alive during smoke interval |
| Windows 11 + Manjaro real desktop | Human QA or dedicated runner | Open/edit/save/reopen/close, shortcuts, mouse, no data loss |

Headless smoke does not verify the visible UI is correct, and CI test counts should not be equated with feature coverage. Future milestones should add deterministic differential tests against reference Neovim, fuzzing/property-based text-buffer tests, encoding/RTF corpus tests, LSP integration, accessibility and long-duration soak tests.

The `scripts/run_core_tests.py` wrapper runs the existing .NET test executable and exports `junit.xml`, `results.json`, `report.txt` and `console.log`. Its output is machine-readable even though the initial .NET tests use a custom runner instead of xUnit. If the suite fails or produces no recognizable test lines, CI fails.

**Never test using personal documents**. Store reproducible fixtures with no confidential data and redact sensitive paths in published logs.
