[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [string] $Runtime = 'win-x64',
    [int] $SmokeTimeoutSeconds = 15,
    [switch] $SkipBuild,
    [switch] $SkipTests,
    [switch] $SkipPublish,
    [switch] $SkipInstaller
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$publishPath = Get-RepoPath 'artifacts' 'publish' $Runtime
$installerPath = Get-RepoPath 'artifacts' 'installer'
$logsPath = Get-RepoPath 'artifacts' 'logs'
New-Item -ItemType Directory -Force -Path $logsPath | Out-Null

if (-not $SkipBuild) {
    & (Get-RepoPath 'scripts' 'restore.ps1')
    & (Get-RepoPath 'scripts' 'build.ps1') -Configuration $Configuration -NoRestore
}

if (-not $SkipTests) {
    & (Get-RepoPath 'scripts' 'test.ps1') -Configuration $Configuration -NoBuild
}

if (-not $SkipPublish) {
    & (Get-RepoPath 'scripts' 'publish-portable.ps1') -Configuration $Configuration -Runtime $Runtime -OutputPath $publishPath -SkipRestore | Out-Host
}

$executablePath = Join-Path $publishPath 'ScreenMarker.exe'
if (-not (Test-Path -LiteralPath $executablePath -PathType Leaf)) {
    throw "Release verification could not find the portable executable: $executablePath"
}

$settingsFiles = @(Get-ChildItem -LiteralPath $publishPath -Recurse -File -Filter 'settings.json')
if ($settingsFiles.Count -gt 0) {
    throw "Mutable settings files must not be embedded in the portable output: $($settingsFiles.FullName -join ', ')"
}

$versionInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($executablePath)
if ($versionInfo.ProductName -ne 'ScreenMarker') {
    throw "Unexpected product metadata on published executable: '$($versionInfo.ProductName)'"
}

if ([string]::IsNullOrWhiteSpace($versionInfo.FileVersion)) {
    throw 'Published executable is missing file-version metadata.'
}

$process = Start-Process -FilePath $executablePath -ArgumentList '--smoke-test' -PassThru -WindowStyle Hidden
try {
    if (-not $process.WaitForExit($SmokeTimeoutSeconds * 1000)) {
        $process.Kill($true)
        throw "Published executable smoke test did not exit within $SmokeTimeoutSeconds seconds."
    }

    if ($process.ExitCode -ne 0) {
        throw "Published executable smoke test failed with exit code $($process.ExitCode)."
    }
}
finally {
    $process.Dispose()
}

$installerSummary = $null
if (-not $SkipInstaller) {
    & (Get-RepoPath 'scripts' 'package-installer.ps1') -PublishPath $publishPath -OutputPath $installerPath -Version (Get-ScreenMarkerVersion) | Out-Host
    $installerSummaryPath = Join-Path $installerPath 'installer-summary.json'
    if (Test-Path -LiteralPath $installerSummaryPath -PathType Leaf) {
        $installerSummary = Get-Content -LiteralPath $installerSummaryPath -Raw | ConvertFrom-Json
    }
}

$summary = [pscustomobject]@{
    Status = 'Passed'
    Runtime = $Runtime
    Configuration = $Configuration
    PublishPath = $publishPath
    ExecutablePath = $executablePath
    FileVersion = $versionInfo.FileVersion
    ProductVersion = $versionInfo.ProductVersion
    InstallerStatus = if ($null -ne $installerSummary) { $installerSummary.Status } else { 'NotRun' }
    InstallerPath = if ($null -ne $installerSummary) { $installerSummary.InstallerPath } else { $null }
}

$summaryPath = Join-Path $logsPath 'release-verification.json'
$summary | ConvertTo-Json | Set-Content -LiteralPath $summaryPath -Encoding UTF8
$summary | ConvertTo-Json
