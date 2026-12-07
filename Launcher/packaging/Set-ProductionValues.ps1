<#
.SYNOPSIS
Fills in the production values which only exist once the accounts and the keys were created.

.DESCRIPTION
Writes the Cloudflare Pages project, the repository of the launcher releases and the public keys into the four files
which hold them, all marked with MU_SETUP:

  src\MuDynasty.Launcher.App\Composition\LauncherDefaults.cs   Pages project, GitHub account, repository
  src\MuDynasty.Launcher.Core\Security\ProductionKeys.cs       root-1.pub, root-2.pub
  publish\roots.json                                           root-1.pub, root-2.pub
  publish\keys-input.json                                      pub-stable, pub-test, exec

Only public data is read and written. The script refuses anything but .pub files and never opens a private key.
Each value can be given alone. A value which was already filled in with something else is only replaced with
-Replace. Nothing is written unless everything which was given is accepted.

.PARAMETER PublicKeys
The .pub files written by "mud-publish keygen", named root-1.pub, root-2.pub, pub-stable-<year>.pub,
pub-test-<year>.pub and exec-<year>.pub.

.PARAMETER PagesProject
The name of the Cloudflare Pages project, for example mu-dynasty.

.PARAMETER ReleasesRepository
The address of the public repository of the launcher releases, https://github.com/<account>/<repository>.

.PARAMETER Replace
Replaces values which were filled in before, for example after a key was rotated.

.PARAMETER LauncherRoot
The Launcher folder to write into. The default is the one of this script.

.EXAMPLE
.\Set-ProductionValues.ps1 -PagesProject mu-dynasty -ReleasesRepository https://github.com/<account>/mu-dynasty-launcher-releases -PublicKeys E:\root-1.pub, F:\root-2.pub, D:\keys\pub-stable-2026.pub, D:\keys\pub-test-2026.pub, G:\exec-2026.pub
#>
[CmdletBinding()]
param(
    [string[]]$PublicKeys = @(),

    [string]$PagesProject,

    [string]$ReleasesRepository,

    [switch]$Replace,

    [string]$LauncherRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$placeholderStart = '__MU_SETUP_'
if (-not $LauncherRoot) {
    $LauncherRoot = Split-Path -Parent $PSScriptRoot
}

$LauncherRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($LauncherRoot)
$defaultsFile = Join-Path $LauncherRoot 'src\MuDynasty.Launcher.App\Composition\LauncherDefaults.cs'
$productionKeysFile = Join-Path $LauncherRoot 'src\MuDynasty.Launcher.Core\Security\ProductionKeys.cs'
$rootsFile = Join-Path $LauncherRoot 'publish\roots.json'
$keysInputFile = Join-Path $LauncherRoot 'publish\keys-input.json'

$files = @{}
$changes = New-Object System.Collections.Generic.List[string]

function Get-Content-Of {
    param([string]$Path)

    if (-not $files.ContainsKey($Path)) {
        if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
            throw "The file does not exist: $Path"
        }

        $bytes = [IO.File]::ReadAllBytes($Path)
        $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
        $skip = 0
        if ($bom) { $skip = 3 }
        $files[$Path] = @{
            Text    = [Text.Encoding]::UTF8.GetString($bytes, $skip, $bytes.Length - $skip)
            Bom     = $bom
            Changed = $false
        }
    }

    return $files[$Path]
}

# Replaces the group "value" of the only match of a pattern. A value which is neither a placeholder, nor one of
# the shipped defaults, nor the new one was filled in before.
function Set-Field {
    param(
        [string]$Path,
        [string]$Pattern,
        [string]$Value,
        [string]$Name,
        [string]$Default = $null
    )

    $file = Get-Content-Of $Path
    $found = [regex]::Matches($file.Text, $Pattern)
    if ($found.Count -ne 1) {
        throw "Expected exactly one '$Name' in $Path, found $($found.Count)."
    }

    $group = $found[0].Groups['value']
    $current = $group.Value
    if ($current -ceq $Value) {
        return
    }

    $open = $current.StartsWith($placeholderStart, [StringComparison]::Ordinal) -or ($Default -and $current -ceq $Default)
    if (-not $open -and -not $Replace) {
        throw "'$Name' in $Path already holds '$current'. Pass -Replace to change it."
    }

    $file.Text = $file.Text.Substring(0, $group.Index) + $Value + $file.Text.Substring($group.Index + $group.Length)
    $file.Changed = $true
    $changes.Add("$Name = $Value  ($Path)")
}

if ($PagesProject) {
    if ($PagesProject -cnotmatch '^[a-z0-9][a-z0-9-]{0,57}\z') {
        throw "'$PagesProject' is not a Pages project name: lowercase letters, digits and '-'."
    }

    Set-Field $defaultsFile 'public const string PagesProject = "(?<value>[^"]*)";' $PagesProject 'Pages project' 'mu-dynasty'
}

if ($ReleasesRepository) {
    # Case sensitive: ignoring case would let in letters outside of ASCII, which GitHub does not accept.
    $address = '^(?i:https://github\.com)/(?<owner>[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*)/(?<repository>[A-Za-z0-9._-]{1,100}?)(?:\.(?i:git))?/?\z'
    if ($ReleasesRepository -cnotmatch $address -or $Matches['owner'].Length -gt 39) {
        throw "'$ReleasesRepository' is not an address such as https://github.com/<account>/mu-dynasty-launcher-releases."
    }

    # The names which GitHub reserves.
    if ($Matches['repository'] -in '.', '..' -or $Matches['repository'] -match '\.(git|wiki)\z') {
        throw "'$($Matches['repository'])' is not a repository name of GitHub: it cannot be '.' or '..' nor end in '.git' or '.wiki'."
    }

    $owner = $Matches['owner']
    $repository = $Matches['repository']
    Set-Field $defaultsFile 'public const string ReleasesOwner = "(?<value>[^"]*)";' $owner 'GitHub account'
    Set-Field $defaultsFile 'public const string ReleasesRepository = "(?<value>[^"]*)";' $repository 'Releases repository' 'mu-dynasty-launcher-releases'
}

$keys = @{}
foreach ($path in $PublicKeys) {
    $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path)
    if ([IO.Path]::GetExtension($full) -ne '.pub') {
        throw "Only .pub files are read: $full"
    }

    $id = [IO.Path]::GetFileNameWithoutExtension($full)
    if ($id -cnotmatch '^(?<kind>root-1|root-2|pub-stable|pub-test|exec)(?:-[0-9]{4})?\z') {
        throw "'$id.pub' is not one of root-1, root-2, pub-stable-<year>, pub-test-<year> or exec-<year>."
    }

    $kind = $Matches['kind']
    if (($kind -like 'root-*') -ne ($id -ceq $kind)) {
        throw "'$id.pub': the roots have no year and the other keys need one."
    }

    if ($keys.ContainsKey($kind)) {
        throw "Two files for '$kind'."
    }

    if (-not (Test-Path -LiteralPath $full -PathType Leaf) -or (Get-Item -LiteralPath $full).Length -gt 200) {
        throw "Not a public key file: $full"
    }

    $text = [IO.File]::ReadAllText($full).Trim([char]0xFEFF, ' ', "`r", "`n", "`t")
    if ($text -cnotmatch '^[A-Za-z0-9+/]{43}=\z') {
        throw "Not a public key of 32 bytes in base64: $full"
    }

    $keys[$kind] = @{ Id = $id; Value = $text }
}

foreach ($kind in @('root-1', 'root-2')) {
    if (-not $keys.ContainsKey($kind)) {
        continue
    }

    $constant = 'Root' + $kind.Substring($kind.Length - 1)
    Set-Field $productionKeysFile "private const string $constant = `"(?<value>[^`"]*)`";" $keys[$kind].Value "$kind (launcher)"
    Set-Field $rootsFile "`"$kind`"\s*:\s*`"(?<value>[^`"]*)`"" $keys[$kind].Value "$kind (publisher)"
}

foreach ($kind in @('pub-stable', 'pub-test', 'exec')) {
    if (-not $keys.ContainsKey($kind)) {
        continue
    }

    $key = $keys[$kind]
    Set-Field $keysInputFile "`"keyId`"\s*:\s*`"$kind-[0-9]{4}(?:-[a-z0-9]+)?`"\s*,\s*`"publicKey`"\s*:\s*`"(?<value>[^`"]*)`"" $key.Value "$kind public key"

    # The id carries the year of the file; the year of the key which is replaced does not matter.
    $file = Get-Content-Of $keysInputFile
    $renamed = [regex]::Replace($file.Text, "(`"keyId`"\s*:\s*`")$kind-[0-9]{4}(?:-[a-z0-9]+)?(`")", ('${1}' + $key.Id + '${2}'))
    if ($renamed -cne $file.Text) {
        $file.Text = $renamed
        $file.Changed = $true
        $changes.Add("$kind key id = $($key.Id)  ($keysInputFile)")
    }
}

# Five different keys: whoever may use one of them must not be able to use another.
$all = @()
foreach ($pair in @(
        @{ Path = $rootsFile; Pattern = '"root-[12]"\s*:\s*"(?<value>[^"]*)"' },
        @{ Path = $keysInputFile; Pattern = '"publicKey"\s*:\s*"(?<value>[^"]*)"' })) {
    if (Test-Path -LiteralPath $pair.Path) {
        $all += [regex]::Matches((Get-Content-Of $pair.Path).Text, $pair.Pattern) |
            ForEach-Object { $_.Groups['value'].Value } |
            Where-Object { -not $_.StartsWith($placeholderStart, [StringComparison]::Ordinal) }
    }
}

if (@($all).Count -ne @($all | Sort-Object -Unique -CaseSensitive).Count) {
    throw 'The same public key appears twice. The five keys have to be different; nothing was written.'
}

foreach ($path in @($files.Keys)) {
    $file = $files[$path]
    if ($file.Changed) {
        [IO.File]::WriteAllText($path, $file.Text, (New-Object Text.UTF8Encoding($file.Bom)))
    }
}

if ($changes.Count -eq 0) {
    Write-Host 'Nothing to change.'
}
else {
    Write-Host 'Written (public data only):'
    $changes | ForEach-Object { Write-Host "  $_" }
}

$left = @()
foreach ($path in @($defaultsFile, $productionKeysFile, $rootsFile, $keysInputFile)) {
    if (Test-Path -LiteralPath $path) {
        # The two constants which only name the placeholder are not values to fill in.
        $left += Get-Content -LiteralPath $path |
            Where-Object { $_ -match '"__MU_SETUP_[A-Z0-9_]+__"' -and $_ -notmatch 'ReleasesOwnerPlaceholder =' } |
            ForEach-Object { "  $path : $($_.Trim())" }
    }
}

if ($left.Count -gt 0) {
    Write-Warning "Still to fill in (Release builds and publications are refused until then):`n$($left -join "`n")"
}
else {
    Write-Host 'No placeholder is left. Review "git diff", run the tests and commit.'
}
