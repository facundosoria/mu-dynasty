<#
.SYNOPSIS
Publishes the launcher and packs it with Velopack: installer and update packages.

.DESCRIPTION
Publishes MuDynasty.Launcher.App self-contained for win-x64, as a folder (never a single file), and runs
"vpk pack" on it. Prints the SHA-256 of the full update package, which "mud-publish" takes as
--launcher-package-sha256, and the SHA-256 of the installer for the download page.

Release packages are the ones for players. A Debug package is for tests: it accepts --dev-server, --dev-key
and --dev-feed, has its own package id and keeps its data in "MU Dynasty Dev". A Release package is refused while a
MU_SETUP value (account of the releases, root keys) is missing; see Set-ProductionValues.ps1.

.PARAMETER Version
The version of the launcher, three numbers such as 1.0.1. The assembly and the package get the same one,
so that "minLauncherVersion" compares what was published.

.PARAMETER OutputDirectory
Where the packages go, outside of the repository. To offer an update from a local feed, pack the next
version into the same folder.

.PARAMETER Configuration
Release (default) or Debug.

.PARAMETER SignParameters
Optional parameters of signtool.exe, for example '/fd sha256 /tr <timestamp url> /td sha256 /a'. vpk then
signs the launcher, Update.exe and the installer. Without a certificate (the current state, decision L4)
leave it empty: nothing is signed and the script does not fail. When a certificate exists, its publisher
also has to be pinned in the launcher.

.PARAMETER ReleaseNotes
An optional Markdown file with the notes of this version.

.EXAMPLE
.\Pack-Launcher.ps1 -Version 1.0.0 -OutputDirectory D:\Releases\launcher
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})$')]
    [string]$Version,

    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory,

    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release',

    [string]$SignParameters,

    [string]$ReleaseNotes
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$mainExecutable = 'MuDynasty.Launcher.App.exe'
$packId = 'MuDynastyLauncher'
$packTitle = 'MU Dynasty'
if ($Configuration -eq 'Debug') {
    $packId += 'Dev'
    $packTitle += ' (dev)'
}

$launcherRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $launcherRoot 'src\MuDynasty.Launcher.App\MuDynasty.Launcher.App.csproj'
$icon = Join-Path $PSScriptRoot 'launcher.ico'

# Relative paths are those of the caller, not of the folder which vpk runs in.
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$repositoryRoot = Split-Path -Parent $launcherRoot
if (($output.TrimEnd('\') + '\').StartsWith($repositoryRoot.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw "The output folder has to be outside of the repository: $output"
}

# The values which only exist once the accounts and the keys were created (MU_SETUP).
function Get-Constant {
    param([string]$Path, [string]$Name)

    $found = [regex]::Matches((Get-Content -LiteralPath $Path -Raw), "const string $Name = `"(?<value>[^`"]*)`";")
    if ($found.Count -ne 1) {
        throw "Expected exactly one constant '$Name' in $Path."
    }

    return $found[0].Groups['value'].Value
}

$defaults = Join-Path $launcherRoot 'src\MuDynasty.Launcher.App\Composition\LauncherDefaults.cs'
$productionKeys = Join-Path $launcherRoot 'src\MuDynasty.Launcher.Core\Security\ProductionKeys.cs'
$owner = Get-Constant $defaults 'ReleasesOwner'
$repository = Get-Constant $defaults 'ReleasesRepository'
$feed = "https://github.com/$owner/$repository/"
if ($Configuration -eq 'Release') {
    $missing = @()
    if ($owner -cnotmatch '^[A-Za-z0-9]+(-[A-Za-z0-9]+)*\z' -or $owner.Length -gt 39) {
        $missing += 'LauncherDefaults.ReleasesOwner'
    }

    if ($repository -cnotmatch '^[A-Za-z0-9._-]{1,100}\z' -or $repository -in '.', '..' -or $repository -match '\.(git|wiki)\z') {
        $missing += 'LauncherDefaults.ReleasesRepository'
    }

    foreach ($root in 'Root1', 'Root2') {
        if ((Get-Constant $productionKeys $root).StartsWith('__MU_SETUP_', [StringComparison]::Ordinal)) {
            $missing += "ProductionKeys.$root"
        }
    }

    if ($missing.Count -gt 0) {
        throw "A Release package cannot be packed while values are missing or wrong: $($missing -join ', '). Run Set-ProductionValues.ps1 (docs\puesta-en-marcha.md)."
    }
}
else {
    $feed = 'https://github.com/<owner>/<repository>/'
}

$notes = $null
if ($ReleaseNotes) {
    $notes = (Resolve-Path -LiteralPath $ReleaseNotes).ProviderPath
}

function Invoke-Dotnet {
    param([string[]]$Arguments)

    & dotnet @Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments[0]) failed with exit code $LASTEXITCODE."
    }
}

New-Item -ItemType Directory -Force -Path $output | Out-Null
$publish = Join-Path ([IO.Path]::GetTempPath()) ('mud-launcher-publish-' + [Guid]::NewGuid().ToString('N'))

# The tool manifest in packaging\.config is found from this folder.
Push-Location -LiteralPath $PSScriptRoot
try {
    Invoke-Dotnet @('tool', 'restore')
    Invoke-Dotnet @(
        'publish', $project,
        '-c', $Configuration,
        '-r', 'win-x64',
        '--self-contained', 'true',
        '-p:PublishSingleFile=false',
        "-p:Version=$Version",
        '-o', $publish)

    $pack = @(
        'tool', 'run', 'vpk', '--', '--skip-updates', '--legacyConsole', 'pack',
        '--packId', $packId,
        '--packVersion', $Version,
        '--packDir', $publish,
        '--mainExe', $mainExecutable,
        '--packTitle', $packTitle,
        '--packAuthors', 'MU Dynasty',
        '--runtime', 'win-x64',
        '--channel', 'win',
        '--icon', $icon,
        '--shortcuts', 'Desktop,StartMenuRoot',
        # Only full packages: the launcher accepts exactly the bytes which the signed manifest names.
        '--delta', 'None',
        '--noPortable',
        '--outputDir', $output)
    if ($notes) {
        $pack += @('--releaseNotes', $notes)
    }

    if ($SignParameters) {
        $pack += @('--signParams', $SignParameters)
    }

    Invoke-Dotnet $pack
}
finally {
    Pop-Location
    if (Test-Path -LiteralPath $publish) {
        Remove-Item -LiteralPath $publish -Recurse -Force
    }
}

$package = Join-Path $output "$packId-$Version-full.nupkg"
if (-not (Test-Path -LiteralPath $package)) {
    throw "vpk did not write the expected package: $package"
}

$packageHash = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash.ToLowerInvariant()
$setup = Get-ChildItem -LiteralPath $output -Filter "$packId-*Setup.exe" | Select-Object -First 1

if (-not $SignParameters) {
    Write-Warning 'The packages are not signed (no certificate, decision L4). Windows warns players about the installer.'
}

Write-Host ''
Write-Host "Version:              $Version ($Configuration)"
Write-Host "Output:               $output"
Write-Host "Full package:         $package"
Write-Host "Package SHA-256:      $packageHash"
if ($setup) {
    Write-Host "Installer:            $($setup.FullName)"
    Write-Host "Installer SHA-256:    $((Get-FileHash -LiteralPath $setup.FullName -Algorithm SHA256).Hash.ToLowerInvariant())"
}

Write-Host ''
Write-Host "mud-publish publish ... --launcher-version $Version --launcher-feed $feed --launcher-package-sha256 $packageHash"
Write-Host "Older installed launchers update by themselves. Add --min-launcher-version $Version only if they must not play before."

# For scripts and tests.
[pscustomobject]@{
    Version       = $Version
    Package       = $package
    PackageSha256 = $packageHash
}
