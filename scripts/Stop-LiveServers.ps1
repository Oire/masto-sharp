#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Stops the live suite's servers and removes their volumes, .env.live and the copied root
    certificate.

.DESCRIPTION
    The counterpart of scripts/Start-LiveServers.ps1. Nothing of a run survives it: every account,
    post and secret was made for that run only.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = Split-Path -Parent $PSScriptRoot
$envFile = Join-Path $root '.env.live'

Push-Location $root

try {
    # Compose needs the env file to exist, even to stop.
    if (-not (Test-Path $envFile)) {
        New-Item -ItemType File -Path $envFile | Out-Null
    }

    docker compose -f (Join-Path $root 'docker-compose.test.yml') --env-file $envFile down --volumes --remove-orphans

    Remove-Item -Force $envFile
    Remove-Item -Recurse -Force (Join-Path $root '.live') -ErrorAction SilentlyContinue
    Write-Host 'The live servers are stopped and their volumes removed.'
} finally {
    Pop-Location
}
