# Release procedure (planned)

1. Merge changes to `main` through reviewed PRs after test checks pass.
2. Inspect Windows and Linux Actions run logs, JUnit files, installers, checksums and failures.
3. Perform real Windows 11 and Manjaro GUI/installer tests; record exact OS and package build IDs.
4. Verify no critical/high-priority defects, unexpected document changes or regressions.
5. Review licenses, dependencies, privacy and installer provenance.
6. Tag a tested version, attach installer artifacts and publish release notes **manually**.

A failed test does not stop creation of diagnostic build artifacts, but **must prevent release approval**. Do not label a ZIP or setup EXE production-ready solely because CI succeeded. Automated publication remains disabled until the release process is reliable.
