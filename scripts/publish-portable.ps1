[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [string] $Runtime = 'win-x64',
    [string] $OutputPath,
    [switch] $SkipRestore
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Get-RepoPath 'artifacts' 'publish' $Runtime
}

$OutputPath = [System.IO.Path]::GetFullPath($OutputPath)
Remove-DirectoryInsideRepository $OutputPath
New-Item -ItemType Directory -Force -Path $OutputPath | Out-Null

$arguments = @(
    'publish',
    (Get-RepoPath 'src' 'ScreenMarker.App' 'ScreenMarker.App.csproj'),
    '-c',
    $Configuration,
    '-r',
    $Runtime,
    '--self-contained',
    'true',
    '-p:PublishSingleFile=true',
    '-p:DebugType=None',
    '-p:DebugSymbols=false',
    '-p:PublishReadyToRun=false',
    '-o',
    $OutputPath)

if ($SkipRestore) {
    $arguments += '--no-restore'
}

Push-Location (Get-RepositoryRoot)
try {
    Invoke-NativeCommand 'dotnet' $arguments
}
finally {
    Pop-Location
}

$executablePath = Join-Path $OutputPath 'ScreenMarker.exe'
if (-not (Test-Path -LiteralPath $executablePath -PathType Leaf)) {
    throw "Portable publish did not produce the expected executable: $executablePath"
}

[pscustomobject]@{
    Runtime = $Runtime
    Configuration = $Configuration
    OutputPath = $OutputPath
    ExecutablePath = $executablePath
    Version = Get-ScreenMarkerVersion
} | ConvertTo-Json | Write-Output
