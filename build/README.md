# Build gugit

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and clone the repository. AvaloniaEdit is included in the checkout.

On Windows x64, run `.\build-win-x64.ps1` from the repository root to produce `build/SourceGit/SourceGit.exe`.

To publish for a specific platform, run the following command from the repository root. Replace the runtime and output directory for your platform.

```sh
dotnet publish src/SourceGit.csproj -c Release -r win-x64 -o publish
```

The CI build supports `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `osx-x64`, and `osx-arm64`. The scripts under [scripts](scripts) package the published binaries in GitHub Actions.

For localization changes, use the [Localization Check workflow](https://github.com/Garraty/gugit/actions/workflows/localization-check.yml) to generate the updated locale files and translation report. Download the `localization` artifact and include the generated changes in the pull request.
