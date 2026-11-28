# RudyEdit

An open-source, cross-platform editor in development. The long-term goal is to combine modal editing and Neovim-like commands with a graphical code editor, portable rich-text documents and hierarchical notes.

**Current status: early, unverified C# proof of concept (0.1).** The existing source project is still named `RudyVim` internally. It is **not** Neovim-compatible yet, and its initial Avalonia GUI has not been proven to compile or run on Windows or Manjaro. Its first build through GitHub Actions will establish the real baseline.

## Roadmap

| Major version | Scope |
| --- | --- |
| 1.0 | Custom C# editing core, modal commands and keyboard navigation in a GUI |
| 2.0 | Workspace/file-tree navigation and full mouse interactions |
| 3.0 | Portable rich-text/RTF editing and proofing |
| 4.0 | Hierarchical notes, tags, search and notebook experience |

See [ROADMAP.md](ROADMAP.md) and [project status](docs/PROJECT_STATUS.md). **The Neovim-equivalent 1.0 scope is an ambitious long-term target, not a current capability.**

## Build and test

Requires the .NET 10 SDK and network access to restore Avalonia dependencies.

```bash
dotnet run --project tests/RudyVim.Core.Tests -c Release
dotnet run --project src/RudyVim.Desktop
```

Run the portable test-report generator:

```bash
python3 scripts/run_core_tests.py --results-dir test-results
```

Build for Windows 11 with `build/Build-Windows.ps1`; build for Manjaro from a Manjaro machine with `build/build-manjaro.sh`. GitHub Actions builds and tests the code on hosted Windows and Ubuntu runners, and assembles a pacman-format package in an Arch Linux container. That Arch package is **not a substitute for a real Manjaro desktop test**.

The project uses a custom C# editing core, not an embedded Neovim executable. Existing Neovim and VS Code extensions do not yet run in this application.

## Automated builds

GitHub Actions [CI workflow](.github/workflows/ci.yml) runs on pushes, pull requests and manual dispatch. The workflow:

- Builds and tests C# on Windows and Ubuntu independently.
- Generates a JSON report, JUnit XML, console log and human-readable test report.
- Produces a Windows self-contained GUI publish folder and, when Inno Setup is available, a Setup EXE.
- Produces a Linux self-contained publish and Arch/Manjaro-oriented pacman installer.
- Uploads diagnostic and installable build **artifacts**; it does **not publish a production release automatically**.

Nightly smoke and regression checks are defined in [nightly.yml](.github/workflows/nightly.yml). Consult [GitHub setup](docs/GITHUB_SETUP.md), [testing policy](docs/TESTING.md), and [release process](docs/RELEASE_PROCESS.md).

## Project contributions

See [CONTRIBUTING.md](CONTRIBUTING.md), [SECURITY.md](SECURITY.md), and [licensing status](docs/LICENSING.md).

**License decision pending:** The initial prototype is publicly visible for collaboration and testing, but is not yet distributed under an approved open-source license. See [licensing status](docs/LICENSING.md). Third-party source translated or reused from Neovim, Joplin, VS Code or other projects must undergo license review, rather than assuming that open source means unrestricted copying.
