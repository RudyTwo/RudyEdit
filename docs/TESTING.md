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

## Automated test schedule and change detection

- **Every pull request:** The regular CI workflow compiles RudyEdit, runs project checks and core tests on Windows and Ubuntu, and attempts development packaging.
- **Substantive code changes:** The extended workflow runs automatically on pull requests that change `src/`, `tests/`, `scripts/`, `build/`, `packaging/`, or GitHub workflow definitions. No manual label is needed.
- **Nightly:** Once this workflow is merged into the default `main` branch, GitHub schedules the extended suite every day at **07:15 UTC** (approximately **2:15 AM EST / 3:15 AM EDT** in Ontario). GitHub schedules are best-effort and can start late.
- **On demand:** After the workflow exists on `main`, use **Actions → RudyEdit Nightly and Major-Change Tests → Run workflow** to run the extended suite when needed.
- **Reports:** Upload artifacts even when a test fails, retaining diagnostic reports for 30 days. A red test blocks release approval; it does not automatically delete diagnostic packages.

Current extended checks: Windows and Ubuntu C# compilation, the existing editor-core regression suite, Python project checks, and a Linux graphical-process startup smoke test under Xvfb. These are a baseline, **not** exhaustive Neovim compatibility, realistic GUI interaction, Manjaro desktop installation, or overnight soak tests. Add those as dedicated scenarios in future versions and evaluate their reliability before using them as release gates.

Until the initial pull request is merged, scheduled runs of this workflow are **not active** on `main`. Pull request runs still validate the proposed workflow.
