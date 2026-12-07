<#
.SYNOPSIS
Creates the five production keys of the launcher with "mud-publish keygen" and fills in their public halves.

.DESCRIPTION
To be run by the owner of the project, in a console of their own. No agent runs it with real keys.

  root-1, root-2         sign keys.json; offline drives kept apart from the publishing computer
  pub-stable-<year>      signs the stable channel; publishing computer
  pub-test-<year>        signs the test channel; publishing computer
  exec-<year>            signs programs and the launcher; a drive connected only while publishing

Every private key is an encrypted PKCS#8 file written straight into the chosen folder; its password (at least 12
characters, a different one for each key) is typed twice. This script never reads, prints, logs or copies a private
key. Afterwards Set-ProductionValues.ps1 writes the five public keys into the repository.

.PARAMETER PublishingFolder
Where pub-stable and pub-test go, on the publishing computer, for example D:\keys.

.PARAMETER ExecFolder
Where exec goes: the publishing drive, for example G:\.

.PARAMETER Root1Folder
Where root-1 goes: an offline drive, for example E:\.

.PARAMETER Root2Folder
Where root-2 goes: preferably a second offline drive kept in another place, for example F:\.

.PARAMETER Year
The year in the ids of the publishing keys. The default is the current one.

.PARAMETER Resume
Keeps the keys which an interrupted run already created and creates the missing ones.

.PARAMETER SkipValues
Does not write the public keys into the repository.

.PARAMETER Rehearsal
For rehearsals with keys which are thrown away: allows folders on one drive and the password in MUD_KEY_PASSWORD.
Their public keys never reach a repository: pass -SkipValues, or a -LauncherRoot outside of any git repository.

.PARAMETER PublisherDll
A built mud-publish.dll to use. Without it the publisher is built in Release.

.PARAMETER LauncherRoot
The Launcher folder to write the public keys into. The default is the one of this script.

.EXAMPLE
.\Launcher\packaging\New-ProductionKeys.ps1 -PublishingFolder D:\keys -ExecFolder G:\ -Root1Folder E:\ -Root2Folder F:\ -Year 2026
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$PublishingFolder,
    [Parameter(Mandatory = $true)][string]$ExecFolder,
    [Parameter(Mandatory = $true)][string]$Root1Folder,
    [Parameter(Mandatory = $true)][string]$Root2Folder,
    [ValidateRange(2026, 2999)][int]$Year = (Get-Date).Year,
    [switch]$Resume,
    [switch]$SkipValues,
    [switch]$Rehearsal,
    [string]$PublisherDll,
    [string]$LauncherRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$passwordVariable = 'MUD_KEY_PASSWORD'
$attempts = 3
$sourceRoot = Split-Path -Parent $PSScriptRoot
if (-not $LauncherRoot) {
    $LauncherRoot = $sourceRoot
}

function Resolve-Folder {
    param([string]$Path)

    $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
    return $full.TrimEnd('\') + '\'
}

if (-not $Rehearsal -and [Environment]::GetEnvironmentVariable($passwordVariable)) {
    throw "$passwordVariable is set. Production passwords are typed: remove the variable and run again."
}

$publishing = Resolve-Folder $PublishingFolder
$exec = Resolve-Folder $ExecFolder
$root1 = Resolve-Folder $Root1Folder
$root2 = Resolve-Folder $Root2Folder
$LauncherRoot = (Resolve-Folder $LauncherRoot).TrimEnd('\')

# Any folder below a git working tree counts, whichever checkout it is.
function Test-GitWorkingTree {
    param([string]$Folder)

    $probe = $Folder.TrimEnd('\')
    while ($probe) {
        if (Test-Path -LiteralPath (Join-Path ($probe + '\') '.git')) {
            return $true
        }

        $probe = Split-Path -Parent $probe
    }

    return $false
}

# The public keys of a rehearsal would pass every check and could be committed and built into a launcher.
if ($Rehearsal -and -not $SkipValues) {
    $ownRepository = (Split-Path -Parent $sourceRoot).TrimEnd('\') + '\'
    if (($LauncherRoot + '\').StartsWith($ownRepository, [StringComparison]::OrdinalIgnoreCase) -or (Test-GitWorkingTree $LauncherRoot)) {
        throw 'A rehearsal never writes its throw-away keys into a repository: add -SkipValues, or pass a -LauncherRoot outside of it.'
    }
}

$repositories = @((Split-Path -Parent $sourceRoot), $LauncherRoot) | ForEach-Object { $_.TrimEnd('\') + '\' }
foreach ($folder in @($publishing, $exec, $root1, $root2)) {
    if (Test-GitWorkingTree $folder) {
        throw "A key folder cannot be inside a git repository: $folder"
    }

    foreach ($repository in $repositories) {
        if ($folder.StartsWith($repository, [StringComparison]::OrdinalIgnoreCase)) {
            throw "A key folder cannot be inside the repository: $folder"
        }
    }

    if (-not (Test-Path -LiteralPath ([IO.Path]::GetPathRoot($folder)))) {
        throw "The drive of this folder is not connected: $folder"
    }
}

function Get-Drive {
    param([string]$Folder)

    return [IO.Path]::GetPathRoot($Folder).ToUpperInvariant()
}

if (-not $Rehearsal) {
    if ((Get-Drive $exec) -eq (Get-Drive $publishing)) {
        throw 'The exec key needs a drive of its own, apart from the publishing keys: a stolen computer must not give both.'
    }

    foreach ($root in @($root1, $root2)) {
        if ((Get-Drive $root) -eq (Get-Drive $publishing) -or (Get-Drive $root) -eq (Get-Drive $exec)) {
            throw "A root key never goes to the publishing computer nor to the drive of the exec key: $root"
        }
    }

    if ((Get-Drive $root1) -eq (Get-Drive $root2)) {
        Write-Warning 'Both roots are on one drive. Keep a second copy of them somewhere else (another drive or paper).'
    }

    foreach ($folder in @($exec, $root1, $root2) | Select-Object -Unique) {
        $type = $null
        try { $type = (New-Object IO.DriveInfo (Get-Drive $folder)).DriveType } catch { $type = $null }
        if ($type -ne [IO.DriveType]::Removable) {
            Write-Warning "$folder is not on a removable drive. It has to be a drive which can be unplugged."
        }
    }
}

$keys = @(
    @{ Id = "pub-stable-$Year"; Folder = $publishing },
    @{ Id = "pub-test-$Year"; Folder = $publishing },
    @{ Id = "exec-$Year"; Folder = $exec },
    @{ Id = 'root-1'; Folder = $root1 },
    @{ Id = 'root-2'; Folder = $root2 })

# Everything is checked before the first password is asked. No existing key is ever replaced.
foreach ($key in $keys) {
    $key.Private = $key.Folder + $key.Id + '.p8'
    $key.Public = $key.Folder + $key.Id + '.pub'
    $hasPrivate = Test-Path -LiteralPath $key.Private
    $hasPublic = Test-Path -LiteralPath $key.Public
    $key.Exists = $hasPrivate -and $hasPublic
    if (($hasPrivate -or $hasPublic) -and -not ($Resume -and $key.Exists)) {
        $hint = 'Pass -Resume to keep the keys of an interrupted run.'
        if ($hasPrivate -ne $hasPublic) {
            $hint = 'Only one of its two files exists: move it away by hand and run again with -Resume.'
        }

        throw "The key '$($key.Id)' exists already in $($key.Folder). $hint"
    }
}

if (-not $PublisherDll) {
    $project = Join-Path $sourceRoot 'src\MuDynasty.Launcher.Publisher\MuDynasty.Launcher.Publisher.csproj'
    & dotnet build $project -c Release --nologo -v quiet | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw 'The publisher does not build.'
    }

    $PublisherDll = Join-Path $sourceRoot 'src\MuDynasty.Launcher.Publisher\bin\Release\net10.0\mud-publish.dll'
}

if (-not (Test-Path -LiteralPath $PublisherDll -PathType Leaf)) {
    throw "The publisher was not found: $PublisherDll"
}

foreach ($key in $keys) {
    if ($key.Exists) {
        Write-Host "Kept: $($key.Id) in $($key.Folder)"
        continue
    }

    Write-Host ''
    Write-Host "=== $($key.Id) -> $($key.Folder) (new password, at least 12 characters, typed twice) ==="
    for ($attempt = 1; ; $attempt++) {
        & dotnet $PublisherDll keygen --out $key.Private --key-id $key.Id | Out-Host
        if ($LASTEXITCODE -eq 0) {
            break
        }

        if ($attempt -ge $attempts -or (Test-Path -LiteralPath $key.Private)) {
            throw "The key '$($key.Id)' was not created. Run the same command again with -Resume."
        }

        Write-Warning 'Try again.'
    }
}

Write-Host ''
if (-not $SkipValues) {
    & (Join-Path $PSScriptRoot 'Set-ProductionValues.ps1') -LauncherRoot $LauncherRoot -PublicKeys @($keys | ForEach-Object { $_.Public })
}

$dll = 'dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release --'
Write-Host ''
Write-Host 'Next steps:'
Write-Host "  1. Copy each .p8 to a second place (never the repository, a chat or a cloud folder). Passwords apart."
Write-Host '  2. Review Launcher/publish/keys-input.json (dates) and sign keys.json with one ROOT, from the repository:'
Write-Host "       $dll keys --root-key `"$($root1)root-1.p8`" --root-key-id root-1 --store Launcher/dist"
$offline = "root-1 ($(Get-Drive $root1)), root-2 ($(Get-Drive $root2)) and, until you publish, exec-$Year ($(Get-Drive $exec))"
Write-Host "  3. Unplug every offline drive now: $offline. The roots are stored away; they are not used to publish."
Write-Host "  4. Connect the exec drive ($(Get-Drive $exec)) only while publishing and unplug it right after."
