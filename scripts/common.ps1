Set-StrictMode -Version Latest

$script:RepositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))

function Get-RepositoryRoot {
    return $script:RepositoryRoot
}

function Get-RepoPath {
    param(
        [Parameter(ValueFromRemainingArguments = $true)]
        [string[]] $Path
    )

    if ($Path.Count -eq 0) {
        return $script:RepositoryRoot
    }

    return [System.IO.Path]::GetFullPath(
        [System.IO.Path]::Combine([string[]](@($script:RepositoryRoot) + $Path)))
}

function Invoke-NativeCommand {
    param(
        [Parameter(Mandatory = $true)]
        [string] $FilePath,

        [string[]] $Arguments = @()
    )

    & $FilePath @Arguments
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        throw "Command failed with exit code ${exitCode}: $FilePath $($Arguments -join ' ')"
    }
}

function Remove-DirectoryInsideRepository {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path
    )

    $root = [System.IO.Path]::GetFullPath($script:RepositoryRoot).TrimEnd('\', '/')
    $target = [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    $comparison = [System.StringComparison]::OrdinalIgnoreCase

    if (-not $target.StartsWith($root + [System.IO.Path]::DirectorySeparatorChar, $comparison)) {
        throw "Refusing to remove a directory outside the repository: $target"
    }

    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
}

function Get-ScreenMarkerVersion {
    $projectPath = Get-RepoPath 'src' 'ScreenMarker.App' 'ScreenMarker.App.csproj'
    [xml] $project = Get-Content -LiteralPath $projectPath -Raw
    $version = $project.Project.PropertyGroup |
        ForEach-Object { $_.Version } |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
        Select-Object -First 1

    if ([string]::IsNullOrWhiteSpace($version)) {
        throw "ScreenMarker.App.csproj does not define a Version property."
    }

    return [string] $version
}
