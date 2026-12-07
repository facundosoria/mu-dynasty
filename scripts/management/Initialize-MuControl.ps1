[CmdletBinding()]
param(
    [switch] $Force,
    [switch] $Quiet
)

$ErrorActionPreference = 'Stop'

function New-UrlSafeSecret {
    $bytes = New-Object byte[] 32
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $generator.GetBytes($bytes)
    }
    finally {
        $generator.Dispose()
    }

    return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$secretsPath = Join-Path $repositoryRoot 'OpenMU\deploy\all-in-one\.env.mucontrol'

if ((Test-Path -LiteralPath $secretsPath) -and -not $Force) {
    $utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
    $existingContents = [System.IO.File]::ReadAllText($secretsPath)
    $missingSecretNames = [System.Collections.Generic.List[string]]::new()
    foreach ($secretName in @(
        'OPENMU_MANAGEMENT_TOKEN',
        'MUCONTROL_OPERATOR_TOKEN',
        'MUCONTROL_IDEMPOTENCY_HMAC_KEY'
    )) {
        $secretPattern = '(?m)^{0}=.+' -f [regex]::Escape($secretName)
        if ($existingContents -notmatch $secretPattern) {
            [void]$missingSecretNames.Add($secretName)
        }
    }

    if ($missingSecretNames.Count -gt 0) {
        $separator = if ($existingContents.Length -eq 0 -or $existingContents.EndsWith("`n") -or $existingContents.EndsWith("`r")) {
            ''
        }
        else {
            [Environment]::NewLine
        }
        $missingSecrets = foreach ($secretName in $missingSecretNames) {
            "$secretName=$(New-UrlSafeSecret)"
        }
        [System.IO.File]::AppendAllText(
            $secretsPath,
            "${separator}$($missingSecrets -join [Environment]::NewLine)$([Environment]::NewLine)",
            $utf8WithoutBom)
        if (-not $Quiet) {
            Write-Host "Added missing MuControl secrets to $secretsPath"
        }
    }

    if (-not $Quiet) {
        Write-Host "MuControl secrets already exist at $secretsPath"
        Write-Host 'Use -Force only when you intentionally want to rotate all three secrets.'
    }

    return
}

$runtimeToken = New-UrlSafeSecret
$operatorToken = New-UrlSafeSecret
$idempotencyHmacKey = New-UrlSafeSecret
$contents = @(
    '# Generated locally by scripts/management/Initialize-MuControl.ps1.'
    '# This file is ignored by Git. Never commit or share these values.'
    "OPENMU_MANAGEMENT_TOKEN=$runtimeToken"
    "MUCONTROL_OPERATOR_TOKEN=$operatorToken"
    "MUCONTROL_IDEMPOTENCY_HMAC_KEY=$idempotencyHmacKey"
)

$utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllLines($secretsPath, $contents, $utf8WithoutBom)

if (-not $Quiet) {
    Write-Host "Created local MuControl secrets at $secretsPath"
    Write-Host 'To configure the browser, open this ignored file locally and copy MUCONTROL_OPERATOR_TOKEN into the Settings screen.'
    Write-Host 'Do not paste the token into chat, logs, screenshots, or source files.'
}
