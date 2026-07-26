# Contributing to Home Bar

Thank you for helping improve Home Bar. Contributions can include bug reports,
testing, documentation, design feedback, and code.

## Before you start

- Search existing issues and discussions before opening a new report.
- Use the bug-report form for reproducible faults.
- Use the feature-request form for new ideas.
- Do not include passwords, API keys, private file paths, or other sensitive data.
- Report security concerns privately as described in [SECURITY.md](SECURITY.md).

## Development setup

Home Bar targets Windows 11 and requires the .NET 8 SDK.

```powershell
git clone https://github.com/crowsley/homebar.git
cd homebar
dotnet build HomeBar.sln
```

To create the same self-contained Windows build used by releases:

```powershell
dotnet publish src/HomeBar/HomeBar.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Making a change

1. Fork the repository and create a focused branch.
2. Keep the change limited to one bug, feature, or documentation improvement.
3. Follow the existing C# and XAML style.
4. Do not commit build output, installers, user settings, logs, or local shortcuts.
5. Run the build and the relevant items in [the testing checklist](docs/TESTING.md).
6. Open a pull request and complete its checklist.

Release maintainers must also follow the
[Windows signing and safety guide](SIGNING.md). Never commit private keys,
certificate files, signing passwords, or cloud-signing credentials.

## Pull-request expectations

- Explain the problem and the user impact.
- Describe the chosen solution and important trade-offs.
- Include screenshots for visual changes.
- State which Windows version, display scale, and monitor arrangement were tested.
- Link the related issue when one exists.
- Keep unrelated formatting or refactoring out of the pull request.

By contributing, you agree that your contribution is provided under the
repository's [MIT licence](LICENSE) and that you will follow the
[Code of Conduct](CODE_OF_CONDUCT.md).
