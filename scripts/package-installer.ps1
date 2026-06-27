[CmdletBinding()]
param(
    [string] $PublishPath,
    [string] $OutputPath,
    [string] $Version,
    [switch] $RequireInstallerTool
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

if ([string]::IsNullOrWhiteSpace($PublishPath)) {
    $PublishPath = Get-RepoPath 'artifacts' 'publish' 'win-x64'
}

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Get-RepoPath 'artifacts' 'installer'
}

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = Get-ScreenMarkerVersion
}

$PublishPath = [System.IO.Path]::GetFullPath($PublishPath)
$OutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$executablePath = Join-Path $PublishPath 'ScreenMarker.exe'

if (-not (Test-Path -LiteralPath $executablePath -PathType Leaf)) {
    throw "Published executable was not found. Run scripts/publish-portable.ps1 first: $executablePath"
}

New-Item -ItemType Directory -Force -Path $OutputPath | Out-Null

$wix = Get-Command 'wix' -ErrorAction SilentlyContinue
$summaryPath = Join-Path $OutputPath 'installer-summary.json'

if ($null -eq $wix) {
    $message = @(
        'WiX Toolset command-line tooling was not found in PATH.',
        'Install WiX v4 or later and re-run scripts/package-installer.ps1 to build the installer.',
        'The portable executable remains available under artifacts/publish/win-x64.'
    ) -join [Environment]::NewLine
    $prerequisitePath = Join-Path $OutputPath 'installer-prerequisite.txt'
    Set-Content -LiteralPath $prerequisitePath -Value $message -Encoding UTF8

    [pscustomobject]@{
        Status = 'Skipped'
        Reason = 'WiX Toolset command-line tooling was not found in PATH.'
        PrerequisiteReport = $prerequisitePath
        InstallerPath = $null
    } | ConvertTo-Json | Set-Content -LiteralPath $summaryPath -Encoding UTF8

    Write-Warning $message
    if ($RequireInstallerTool) {
        throw $message
    }

    Get-Content -LiteralPath $summaryPath -Raw
    return
}

$installerPath = Join-Path $OutputPath "ScreenMarker-$Version-x64.msi"
if (Test-Path -LiteralPath $installerPath) {
    Remove-Item -LiteralPath $installerPath -Force
}

Invoke-NativeCommand $wix.Source @(
    'build',
    (Get-RepoPath 'installer' 'ScreenMarker.wxs'),
    '-arch',
    'x64',
    '-d',
    "PublishDir=$PublishPath",
    '-d',
    "ProductVersion=$Version",
    '-out',
    $installerPath)

if (-not (Test-Path -LiteralPath $installerPath -PathType Leaf)) {
    throw "WiX completed without producing the expected installer: $installerPath"
}

[pscustomobject]@{
    Status = 'Built'
    Reason = $null
    PrerequisiteReport = $null
    InstallerPath = $installerPath
} | ConvertTo-Json | Set-Content -LiteralPath $summaryPath -Encoding UTF8

Get-Content -LiteralPath $summaryPath -Raw
