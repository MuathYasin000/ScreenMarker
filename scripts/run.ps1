[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [string[]] $AppArguments = @('--smoke-test'),
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$arguments = @(
    'run',
    '--project',
    (Get-RepoPath 'src' 'ScreenMarker.App' 'ScreenMarker.App.csproj'),
    '-c',
    $Configuration)

if ($NoBuild) {
    $arguments += '--no-build'
}

$arguments += '--'
$arguments += $AppArguments

Push-Location (Get-RepositoryRoot)
try {
    Invoke-NativeCommand 'dotnet' $arguments
}
finally {
    Pop-Location
}
