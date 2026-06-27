[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

Push-Location (Get-RepositoryRoot)
try {
    Invoke-NativeCommand 'dotnet' @('restore', 'ScreenMarker.sln')
}
finally {
    Pop-Location
}
