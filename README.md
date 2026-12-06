# gugit

gugit is an independently maintained Git GUI client for Windows, macOS, and Linux. It is derived from SourceGit. See the [original project website](https://sourcegit-scm.github.io/) and the [original repository](https://github.com/sourcegit-org/sourcegit).

SourceGit and gugit are distributed under the [MIT license](LICENSE).

## Screenshots

* Dark Theme

  ![Theme Dark](./screenshots/theme_dark.png)

* Light Theme

  ![Theme Light](./screenshots/theme_light.png)

You can also import a local theme file from Preferences.

## Highlights

* Supports Windows/macOS/Linux
* Fast
* English-language interface
* Built-in light/dark themes
* Customize theme
* Visual commit graph
* Supports SSH access with each remote
* GIT commands with GUI
  * Clone/Fetch/Pull/Push...
  * Merge/Rebase/Reset/Revert/Cherry-pick...
  * Amend/Reword/Squash
  * Interactive rebase
  * Branches
  * Remotes
  * Tags
  * Stashes
  * Submodules
  * Worktrees
  * Archive
  * Diff
  * Save as patch/apply
  * File histories
  * Blame
  * Revision Diffs
  * Branch Diff
  * Image Diff - Side-By-Side/Swipe/Blend
* Git command logs
* Search commits
* GitFlow
* Git LFS
* Bisect
* Issue Link
* Workspace
* Custom Action
* Create PR on GitHub/Gitlab/Gitea/Gitee/Bitbucket...
* Using AI to generate commit message
* Built-in conventional commit message helper.

## How to Use

Install Git 2.25.1 or later. Ready-to-use release ZIPs are available for Windows x64 only. GitHub Actions publishes them when a `v*` tag is pushed. Sign in to GitHub with an account that has access to gugit to download the ZIP from [Releases](https://github.com/Garraty/gugit/releases). To update, download a newer release and replace your current build. On macOS and Linux, follow the [build instructions](build/README.md) to build from source.

SourceGit creates a writable `data` folder next to the application on its first normal launch. It stores `preference.json` and the other application configuration files there. Keep `data` when replacing the application files or moving the application. An empty `data` folder starts with the default settings.

| Format | Settings directory |
|--------|--------------------|
| Windows executable or unpacked Linux/macOS build | `data` next to the executable |
| Linux AppImage | `data` next to the `.AppImage` file |
| macOS app bundle | `data` next to the `.app` bundle |

Use a location you can write to. Keep each copy in its own folder if you want separate settings. Downloaded avatars and crash logs use the platform cache directory.

On Windows, use [Git for Windows](https://git-scm.com/download/win). If your Git installation lacks `git-flow`, install [git-flow-next](https://github.com/gittower/git-flow-next/releases) and add it to your `PATH` as `git-flow`.

On macOS, make sure [git-credential-manager](https://github.com/git-ecosystem/git-credential-manager/releases) is installed. After the first launch, run `printf '%s\n' "$PATH" > data/PATH` from the directory containing the `.app` bundle to make your shell's `PATH` available to SourceGit.

On Linux:

* Install `xdg-utils` to open folders in your file manager.
* Make sure [git-credential-manager](https://github.com/git-ecosystem/git-credential-manager/releases) or [git-credential-libsecret](https://pkgs.org/search/?q=git-credential-libsecret) is installed on your Linux.
* Maybe you need to set environment variable `AVALONIA_SCREEN_SCALE_FACTORS`. See https://github.com/AvaloniaUI/Avalonia/wiki/Configuring-X11-per-monitor-DPI.
* If you can NOT type accented characters, such as `ê`, `ó`, try to set the environment variable `AVALONIA_IM_MODULE` to `none`.

## Dashboard and Local Changes

The **Working Copy** row above the commit graph shows separate **UNSTAGED** and **STAGED** file counts. A file with both staged and unstaged edits appears in both counts. Select **Open Local Changes** or press `Ctrl+Space` to open the Local Changes dialog.

In **Local Changes**, select a file from either list to see its diff. Stage the changes you want to include, enter a commit message, and commit from the same dialog.

In Dashboard, select a commit and open the **CHANGES** tab to inspect its diff. To compare branches, click the base branch, then hold `Ctrl` (`⌘` on macOS) and click the second branch. The **CHANGES** tab shows the diff from the base branch to the second branch.

## Commandline arguments

Users can also launcher `SourceGit` from commandline. Usage:

```
<SOURCEGIT_EXEC> <DIR>                       // Open repository in existing `SourceGit` instance or a new one
<SOURCEGIT_EXEC> --history <FILE_OR_DIR>     // Launch `SourceGit` to see the history of a file or dir
<SOURCEGIT_EXEC> --blame <FILE_PATH>         // Launch `SourceGit` to blame a file (HEAD version only) 
```

## OpenAI

This software supports using OpenAI or other AI service that has an OpenAI compatible HTTP API to generate commit message. You need configurate the service in `Preference` window.

For `OpenAI`:

* `Server` must be `https://api.openai.com/v1`

For `OrcaRouter`:

* `Server` should be `https://api.orcarouter.ai/v1`
* `API Key` should be an OrcaRouter API key (prefixed with `sk-orca-`)
* A good starting `Model` is `orcarouter/auto`, which routes each request to the best available model

For `Cheaper Inference`:

* `Server` should be `https://api.cheaperinference.com/v1`
* `API Key` should be a Cheaper Inference API key (prefixed with `ci_live_`)
* A good starting `Model` is `gpt-5.4-mini`

For `Opper`:

* `Server` should be `https://api.opper.ai/v3/compat`
* `API Key` should be an Opper API key, created at https://platform.opper.ai
* A good starting `Model` is `gpt-5.4-mini`

For `API Route`:

* `Server` should be `https://global.api-route.com/v1`
* `API Key` should be your API Route API key
* `Model` can be `gpt-6.1-sol` if it is available to your key; otherwise select an available chat model from the fetched catalog
* See the [API documentation](https://github.com/DennyHo0917/api-route/blob/main/API.md) for authentication and model discovery

For other AI service:

* The `Server` should fill in a URL equivalent to OpenAI's `https://api.openai.com/v1`. For example, when using `Ollama`, it should be `http://localhost:11434/v1` instead of `http://localhost:11434/api/generate`
* The `API Key` is optional that depends on the service

## External Tools

This app supports open repository in external tools listed in the table below.

| Tool                          | Windows | macOS | Linux |
|-------------------------------|---------|-------|-------|
| Visual Studio Code            | YES     | YES   | YES   |
| Visual Studio Code - Insiders | YES     | YES   | YES   |
| VSCodium                      | YES     | YES   | YES   |
| Cursor                        | YES     | YES   | YES   |
| Sublime Text                  | YES     | YES   | YES   |
| Zed                           | YES     | YES   | YES   |
| Visual Studio                 | YES     | NO    | NO    |

> [!NOTE]
> This app will try to find those tools based on some pre-defined or expected locations automatically. If you are using one portable version of these tools, it will not be detected by this app.  
> To solve this problem you can add a file named `external_editors.json` to the `data` directory next to the application and provide the path directly.
>
> User can also exclude some editors by using `external_editors.json`.

The format of `external_editors.json`:
```json
{
    "tools": {
        "Visual Studio Code": "D:\\VSCode\\Code.exe"
    },
    "excludes": [
        "Visual Studio Community 2019"
    ]
}
```

> [!NOTE]
> This app also supports a lot of `JetBrains` IDEs, installing `JetBrains Toolbox` will help this app to find them.

## Conventional Commit Helper

You can define your own conventional commit types (per-repository) by following steps:

1. Create a json file with your own conventional commit type definitions. For example:
```json
[
  {
    "Name": "New Feature",
    "Type": "Feature",
    "Description": "Adding a new feature",
    "PrefillShortDesc": "this is a test"
  },
  {
    "Name": "Bug Fixes",
    "Type": "Fix",
    "Description": "Fixing a bug"
  }
]
```
2. Configure the `Conventional Commit Types` in repository configuration window.  

## Build and contribute

Clone this repository and install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). The required AvaloniaEdit source is included in the repository.

On Windows x64, run `.\build-win-x64.ps1` from the checkout. The script produces `build/SourceGit/SourceGit.exe`. See [build instructions](build/README.md) for other platforms.

For development:

```sh
dotnet build
dotnet run --project src/SourceGit.csproj
```

Open pull requests against `master`.

## Third-Party Components

For detailed license information, see [THIRD-PARTY-LICENSES.md](THIRD-PARTY-LICENSES.md).
