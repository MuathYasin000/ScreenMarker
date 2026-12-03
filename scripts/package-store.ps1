[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$IdentityName,
    [Parameter(Mandatory = $true)]
    [string]$Publisher,
    [Parameter(Mandatory = $true)]
    [string]$PublisherDisplayName,
    [Parameter(Mandatory = $true)]
    [version]$PackageVersion,
    [string]$Destination,
    [ValidateNotNullOrEmpty()]
    [string]$AppDisplayName
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($PackageVersion.Build -lt 0 -or $PackageVersion.Revision -ne 0) {
    throw 'Specify a four-part version with a zero revision, such as 1.1.0.0.'
}

if (-not $Destination) {
    $Destination = Join-Path $root 'artifacts\store\ScreenMarker-x64.msix'
}
$Destination = [IO.Path]::GetFullPath($Destination)
if ([IO.Path]::GetExtension($Destination) -ne '.msix') {
    throw 'Destination must have the .msix extension.'
}
if (Test-Path -LiteralPath $Destination) {
    throw 'Use a new destination path for the next package.'
}

$sdkRoot = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\bin'
$makeAppx = Get-ChildItem -LiteralPath $sdkRoot -Directory |
    Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' } |
    Sort-Object { [version]$_.Name } -Descending |
    ForEach-Object { Join-Path $_.FullName 'x64\MakeAppx.exe' } |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1
if (-not $makeAppx) {
    throw 'Install the Windows SDK with MakeAppx.exe.'
}

$buildRoot = Join-Path $root ('artifacts\store\build-' + [guid]::NewGuid().ToString('N'))
$stage = Join-Path $buildRoot 'package'
$logos = Join-Path $stage 'StoreAssets'
$project = Join-Path $root 'src\ScreenMarker.App\ScreenMarker.App.csproj'
$publishArguments = @(
    'publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
    '-p:PublishSingleFile=false', '-p:DebugType=None', '-p:DebugSymbols=false',
    '--artifacts-path', (Join-Path $buildRoot 'dotnet'), '-o', $stage
)
& dotnet @publishArguments
if ($LASTEXITCODE) {
    throw "Publish failed with exit code $LASTEXITCODE."
}

[void][IO.Directory]::CreateDirectory($logos)
Add-Type -AssemblyName System.Drawing
$master = [Drawing.Image]::FromFile((Join-Path $root 'src\ScreenMarker.App\Assets\ScreenMarkerIconMaster.png'))
try {
    foreach ($asset in @(@('StoreLogo.png', 50), @('Square44x44Logo.png', 44), @('Square150x150Logo.png', 150))) {
        $size = $asset[1]
        $image = [Drawing.Bitmap]::new($size, $size)
        try {
            $graphics = [Drawing.Graphics]::FromImage($image)
            try {
                $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.DrawImage($master, 0, 0, $size, $size)
            } finally {
                $graphics.Dispose()
            }
            $image.Save((Join-Path $logos $asset[0]), [Drawing.Imaging.ImageFormat]::Png)
        } finally {
            $image.Dispose()
        }
    }
} finally {
    $master.Dispose()
}

[xml]$manifest = Get-Content -LiteralPath (Join-Path $root 'installer\StoreAppxManifest.xml') -Raw
$manifest.Package.Identity.SetAttribute('Name', $IdentityName)
$manifest.Package.Identity.SetAttribute('Publisher', $Publisher)
$manifest.Package.Identity.SetAttribute('Version', $PackageVersion.ToString())
$manifest.Package.Properties.PublisherDisplayName = $PublisherDisplayName
if ($AppDisplayName) {
    $manifest.Package.Properties.DisplayName = $AppDisplayName
    $manifest.Package.Applications.Application.VisualElements.SetAttribute('DisplayName', $AppDisplayName)
}
$manifest.Save((Join-Path $stage 'AppxManifest.xml'))

[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Destination))
& $makeAppx pack /d $stage /p $Destination /h SHA256
if ($LASTEXITCODE) {
    throw "MakeAppx failed with exit code $LASTEXITCODE."
}

Write-Output "Unsigned package: $Destination"
