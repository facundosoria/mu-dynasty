[CmdletBinding()]
param(
    [switch] $NoBuild,
    [ValidateRange(0, 300)]
    [int] $WaitSeconds = 120
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$composeDirectory = Join-Path $repositoryRoot 'OpenMU\deploy\all-in-one'
$secretsPath = Join-Path $composeDirectory '.env.mucontrol'

& (Join-Path $PSScriptRoot 'Initialize-MuControl.ps1') -Quiet

$arguments = @(
    'compose'
    '--env-file'
    $secretsPath
    'up'
    '--detach'
)

if (-not $NoBuild) {
    $arguments += '--build'
}

$arguments += @('database', 'openmu-startup', 'mu-control', 'nginx-80')

Push-Location $composeDirectory
try {
    & docker @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "docker compose failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}

$healthUrl = 'http://127.0.0.1:8082/api/v1/health'
if ($WaitSeconds -eq 0) {
    Write-Host 'MuControl is starting at http://127.0.0.1:8082/'
    return
}

$deadline = [DateTimeOffset]::UtcNow.AddSeconds($WaitSeconds)
while ([DateTimeOffset]::UtcNow -lt $deadline) {
    try {
        $health = Invoke-RestMethod -Uri $healthUrl -Method Get -TimeoutSec 3
        if ($health.runtime.available -eq $true) {
            Write-Host "MuControl is ready at http://127.0.0.1:8082/ (status: $($health.status))."
            return
        }
    }
    catch {
        # The service may still be starting. Retry until the deadline.
    }

    Start-Sleep -Seconds 2
}

throw "MuControl did not become ready within $WaitSeconds seconds. Inspect: docker compose logs mu-control openmu-startup"
