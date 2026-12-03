# Run from a SourceGit checkout with the .NET SDK installed.
# Produces one self-contained executable at build/SourceGit/SourceGit.exe.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = $PSScriptRoot
$project = Join-Path $repoRoot 'src/SourceGit.csproj'

if (-not (Test-Path -LiteralPath $project -PathType Leaf)) {
    throw 'Place build-win-x64.ps1 in the root of your SourceGit checkout.'
}

$dependency = Join-Path $repoRoot 'depends/AvaloniaEdit/src/AvaloniaEdit.TextMate/AvaloniaEdit.TextMate.csproj'
if (-not (Test-Path -LiteralPath $dependency -PathType Leaf)) {
    & git -C $repoRoot submodule update --init --recursive
    if ($LASTEXITCODE -ne 0) {
        throw "Git could not initialize the AvaloniaEdit submodule (exit code $LASTEXITCODE)."
    }
}

$releaseDirectory = Join-Path $repoRoot 'build/SourceGit'
$releaseFile = Join-Path $releaseDirectory 'SourceGit.exe'
$stagingRoot = [IO.Directory]::CreateDirectory((Join-Path $repoRoot 'src/bin')).FullName
$staging = [IO.Directory]::CreateDirectory((Join-Path $stagingRoot "release-$([Guid]::NewGuid())")).FullName
$publishDirectory = Join-Path $staging 'SourceGit'
$artifactsDirectory = Join-Path $staging 'artifacts'
$stagedFile = Join-Path $publishDirectory 'SourceGit.exe'

Push-Location -LiteralPath $repoRoot
try {
    & dotnet publish $project -c Release -r win-x64 --self-contained `
        -p:DisableAOT=true -p:DebugType=None -p:DebugSymbols=false `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        --artifacts-path $artifactsDirectory -o $publishDirectory
    if ($LASTEXITCODE -ne 0) {
        throw "SourceGit publish failed (exit code $LASTEXITCODE)."
    }
    $publishedFiles = @(Get-ChildItem -LiteralPath $publishDirectory -File -Force -Recurse)
    if ($publishedFiles.Count -ne 1 -or $publishedFiles[0].FullName -ne $stagedFile) {
        throw 'Expected exactly one file, SourceGit.exe, in the publish directory.'
    }

    [void][IO.Directory]::CreateDirectory($releaseDirectory)
    if ([IO.File]::Exists($releaseFile)) {
        [IO.File]::Replace($stagedFile, $releaseFile, [NullString]::Value)
    } else {
        [IO.File]::Move($stagedFile, $releaseFile)
    }
    Write-Output $releaseFile
} finally {
    Pop-Location
    $resolvedStaging = (Resolve-Path -LiteralPath $staging).ProviderPath
    if ([IO.Path]::GetDirectoryName($resolvedStaging) -eq $stagingRoot) {
        Remove-Item -LiteralPath $resolvedStaging -Recurse -Force -ErrorAction Continue
    }
}
