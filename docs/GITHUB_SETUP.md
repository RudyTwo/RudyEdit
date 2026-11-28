# Connecting RudyEdit to GitHub

## Owner and repository name

**Repository:** [RudyTwo/RudyEdit](https://github.com/RudyTwo/RudyEdit) on the personal GitHub account. The work account has an unrelated earlier project and must remain untouched. If the work account is chosen, use a new repository name, for example `RudyEdit-Rewrite`.

1. In GitHub select **+ → New repository**, choose the intended account and a unique name.
2. The public repository already exists with an initial README. Upload the prototype on a review branch and open a pull request before merging to `main`.
3. Review [licensing status](LICENSING.md), [SECURITY.md](../SECURITY.md), the sample files, and source code. Do not claim an open-source license until approved.
4. Upload the complete contents of this package to the root of that repository, keeping `.github/workflows` intact.
5. Open the **Actions** tab. Enable Actions if prompted. Run **RudyEdit CI** using **Run workflow** or commit a change.
6. Open the latest workflow run. Download the **Windows** and **Linux** artifacts and the test-report artifacts. They are development builds, not approved releases.
7. Under **Settings → Branches / Rulesets**, protect `main`: require pull requests and the Windows and Linux test jobs before merging, and optionally block force pushes. The exact settings depend on your GitHub plan and repository ruleset permissions.
8. In repository settings enable private vulnerability reporting and GitHub dependency/secret scanning if available.

## Trigger behavior

- Push to `main`: run build/test pipeline.
- Pull request: run checks without publishing a release.
- Manual dispatch: run on demand.
- Nightly: run smoke/regression suite on a schedule using hosted cloud machines.

No personal access token or signing certificate is needed for the initial pipeline. Do not send tokens or passwords through chat. The workflows use `GITHUB_TOKEN` only with `contents: read` permissions.

## Limitations

GitHub does not offer a standard Manjaro desktop hosted runner. Arch Linux container packaging checks pacman-file format, while genuine Manjaro installation and GUI verification must be done separately. Native Windows runner testing is not identical to all Windows 11 desktop configurations.

## Publication

The bootstrap source is intended to be uploaded through the connected GitHub integration. Initial test results are not evidence that the C# project compiles until the GitHub runners execute.
