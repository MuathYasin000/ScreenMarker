[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$arguments = @('test', 'ScreenMarker.sln', '-c', $Configuration)
if ($NoBuild) {
    $arguments += '--no-build'
}

Push-Location (Get-RepositoryRoot)
try {
    Invoke-NativeCommand 'dotnet' $arguments
}
finally {
    Pop-Location
}
