[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [switch] $NoRestore
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$arguments = @('build', 'ScreenMarker.sln', '-c', $Configuration)
if ($NoRestore) {
    $arguments += '--no-restore'
}

Push-Location (Get-RepositoryRoot)
try {
    Invoke-NativeCommand 'dotnet' $arguments
}
finally {
    Pop-Location
}
