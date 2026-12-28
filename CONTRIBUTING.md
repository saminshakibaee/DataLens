# Contributing to DataLens

For a bug report, include the Windows version, steps to reproduce, expected result and actual result. Use a small fictional dataset. Remove private names, paths and customer information from screenshots and reports.

1. Make changes in [src/DataLens](src/DataLens/). For a calculation change, add a small example with a known answer to [SmokeTests.cs](tests/SmokeTests.cs).
2. Follow the [build and test guide](docs/technical-guide.md). Run `./build.ps1 -RunTests`, review the generated screenshots and verify the exported files.
3. Keep the application offline and avoid adding new runtime dependencies. Explain any changes to the statistical assumptions.
4. Submit a focused pull request with your test results. Keep generated binaries and personal datasets out of the source tree.
