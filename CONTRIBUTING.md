# Contributing to RudyEdit

RudyEdit is early-stage. Bug reports and targeted patches are welcome. Please submit changes via a pull request rather than directly to the protected main branch.

1. Open or link an issue describing the behavior, expected result and platform.
2. Make a focused change with a regression test demonstrating it.
3. Run the core C# suite: `dotnet run --project tests/RudyVim.Core.Tests -c Release`.
4. Run structural and integration checks: `python3 -m unittest discover -s tests -p 'test_*.py'`.
5. Include manual Windows 11 or Manjaro observations if the change affects the GUI, input, file safety or installers.

GitHub Actions creates build outputs and test reports. A green CI run does not mean the GUI was manually verified. For outside contributors, do not submit personal configuration files, tokens, signing keys, copyrighted test fixtures, or third-party code without confirmed compatible licensing.

See [docs/TESTING.md](docs/TESTING.md) and [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md).
