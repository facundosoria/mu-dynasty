<#
.SYNOPSIS
Prueba de humo del compose de la Etapa A.

.DESCRIPTION
Levanta compose.mock.yaml, espera /healthz, pide la portada y /registro, verifica los
encabezados (una sola vez cada uno) y que solo nginx publique un puerto, con los contenedores
sin root y de solo lectura. No baja el compose salvo con -Down.

.EXAMPLE
.\smoke.ps1
.\smoke.ps1 -NoBuild -Down
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = 'http://localhost:8080',
    [int]$TimeoutSeconds = 180,
    [switch]$NoBuild,
    [switch]$Down
)

# Docker writes its progress to stderr; with 'Stop', Windows PowerShell 5.1 would abort when a
# caller redirects it. Every native call checks its exit code instead.
$ErrorActionPreference = 'Continue'
Set-StrictMode -Version 1.0
$compose = Join-Path $PSScriptRoot 'compose.mock.yaml'
$failures = New-Object System.Collections.Generic.List[string]
# Windows PowerShell has an alias `curl` for something else; PowerShell on Linux has no .exe.
$onWindows = $env:OS -eq 'Windows_NT'
$curl = if ($onWindows) { 'curl.exe' } else { 'curl' }
$discard = if ($onWindows) { 'NUL' } else { '/dev/null' }

function Assert-Smoke {
    param([bool]$Condition, [string]$Message)
    if ($Condition) { Write-Host "  ok    $Message" }
    else {
        Write-Host "  FALLA $Message"
        $script:failures.Add($Message)
    }
}

function Get-ResponseHeaders {
    param([string]$Url)
    # curl keeps repeated headers apart; Invoke-WebRequest joins them.
    $lines = & $curl --silent --show-error --max-time 15 --dump-header - --output $discard $Url
    if ($LASTEXITCODE -ne 0) { throw "curl falló con $Url" }
    $headers = @{}
    foreach ($line in $lines) {
        if ($line -match '^HTTP/\S+\s+(\d+)') { $headers[':status'] = @($Matches[1]) }
        elseif ($line -match '^([^:]+):\s*(.*)$') {
            $name = $Matches[1].ToLowerInvariant()
            $headers[$name] = @($headers[$name]) + $Matches[2].Trim() | Where-Object { $null -ne $_ }
        }
    }
    return $headers
}

$upArguments = @('compose', '-f', $compose, 'up', '--detach', '--wait', '--wait-timeout', $TimeoutSeconds)
if (-not $NoBuild) { $upArguments += '--build' }
& docker @upArguments
if ($LASTEXITCODE -ne 0) { throw 'El compose no levantó.' }

try {
    Write-Host 'Salud'
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $health = ''
    while ($health -ne 'ok' -and (Get-Date) -lt $deadline) {
        $health = & $curl --silent --max-time 5 "$BaseUrl/healthz"
        if ($health -ne 'ok') { Start-Sleep -Seconds 2 }
    }
    Assert-Smoke ($health -eq 'ok') '/healthz responde ok'

    $expected = [ordered]@{
        'x-content-type-options'       = 'nosniff'
        'x-frame-options'              = 'DENY'
        'referrer-policy'              = 'strict-origin-when-cross-origin'
        'permissions-policy'           = 'accelerometer=(), autoplay=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=(), browsing-topics=()'
        'cross-origin-opener-policy'   = 'same-origin'
        'cross-origin-resource-policy' = 'same-origin'
        'x-dns-prefetch-control'       = 'off'
        'reporting-endpoints'          = 'csp="/csp-report"'
        'cache-control'                = 'private, no-cache'
        'server'                       = 'nginx'
    }
    $nonces = @()
    foreach ($path in '/', '/', '/registro', '/wiki') {
        Write-Host "Encabezados de $path"
        $headers = Get-ResponseHeaders "$BaseUrl$path"
        Assert-Smoke (@($headers[':status'])[0] -eq '200') 'responde 200'
        foreach ($name in $expected.Keys) {
            $values = @($headers[$name])
            Assert-Smoke ($values.Count -eq 1 -and $values[0] -ceq $expected[$name]) "$name, una vez y con su valor"
        }
        $policy = @($headers['content-security-policy'])
        Assert-Smoke ($policy.Count -eq 1) 'una sola Content-Security-Policy'
        Assert-Smoke ($policy[0] -notmatch 'unsafe-inline|unsafe-eval') 'sin unsafe-inline ni unsafe-eval'
        if ($policy[0] -match "'nonce-([^']+)'") { $nonces += $Matches[1] }
        $turnstile = $policy[0] -match 'challenges\.cloudflare\.com'
        Assert-Smoke ($turnstile -eq ($path -eq '/registro')) 'Turnstile solo en /registro'
        foreach ($name in 'x-powered-by', 'set-cookie', 'strict-transport-security') {
            Assert-Smoke (-not $headers.ContainsKey($name)) "sin $name"
        }
    }
    Assert-Smoke (@($nonces | Select-Object -Unique).Count -eq 4) 'un nonce distinto en cada pedido'

    $home_ = (& $curl --silent --max-time 15 "$BaseUrl/") -join "`n"
    Assert-Smoke ($home_ -match '<h1[^>]*class="hero-title') 'la portada llega renderizada'
    Assert-Smoke ($home_ -notmatch 'MU_NONCE_PLACEHOLDER') 'la portada no lleva el marcador'

    Write-Host 'Contenedores'
    $ids = @(& docker compose -f $compose ps --quiet)
    Assert-Smoke ($ids.Count -eq 3) 'hay tres contenedores'
    foreach ($id in $ids) {
        $info = (& docker inspect $id | ConvertFrom-Json)[0]
        $service = $info.Config.Labels.'com.docker.compose.service'
        $published = @($info.HostConfig.PortBindings.PSObject.Properties | Where-Object { $_.Value })
        if ($service -eq 'nginx') { Assert-Smoke ($published.Count -eq 1) 'nginx publica un puerto' }
        else { Assert-Smoke ($published.Count -eq 0) "$service no publica puertos" }
        Assert-Smoke ($info.Config.User -and $info.Config.User -notmatch '^(0|root)(:|$)') "$service corre sin root ($($info.Config.User))"
        Assert-Smoke ($info.HostConfig.ReadonlyRootfs) "$service tiene el sistema de archivos en solo lectura"
        Assert-Smoke ($info.HostConfig.CapDrop -contains 'ALL') "$service sin capacidades"
        Assert-Smoke ($info.HostConfig.SecurityOpt -contains 'no-new-privileges:true') "$service con no-new-privileges"
        Assert-Smoke ($info.HostConfig.Memory -gt 0 -and $info.HostConfig.NanoCpus -gt 0) "$service con límites de memoria y CPU"
    }
}
finally {
    if ($Down) { & docker compose -f $compose down }
}

if ($failures.Count -gt 0) {
    Write-Host "`n$($failures.Count) comprobaciones fallaron."
    exit 1
}
Write-Host "`nHumo en verde."
