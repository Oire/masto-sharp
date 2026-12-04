#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Runs the live suite against the servers scripts/Start-LiveServers.ps1 started.

.DESCRIPTION
    Loads .env.live and runs `dotnet test --filter Category=Live` once per server, with
    MASTOSHARP_LIVE_SERVER set to that server's address, and MASTOSHARP_LIVE_WRITE=1 and
    MASTOSHARP_LIVE_ADMIN=1, since both servers are throwaway. Exits with 1 when a run failed.

.PARAMETER Server
    GoToSocial, Mastodon, or All (the default).
#>
[CmdletBinding()]
param(
    [ValidateSet('All', 'GoToSocial', 'Mastodon')]
    [string] $Server = 'All'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$envFile = Join-Path $root '.env.live'
$project = Join-Path $root 'tests/MastoSharp.Tests/MastoSharp.Tests.csproj'

if (-not (Test-Path $envFile)) {
    throw '.env.live is missing: run scripts/Start-LiveServers.ps1 first.'
}

foreach ($line in Get-Content $envFile) {
    if ($line -match '^\s*([A-Za-z_][A-Za-z0-9_]*)=(.*)$') {
        [Environment]::SetEnvironmentVariable($Matches[1], $Matches[2])
    }
}

$servers = [ordered]@{
    'GoToSocial' = $env:MASTOSHARP_LIVE_GOTOSOCIAL
    'Mastodon' = $env:MASTOSHARP_LIVE_MASTODON
}

if ($Server -ne 'All') {
    $servers = [ordered]@{ $Server = $servers[$Server] }
}

dotnet build $project
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$env:MASTOSHARP_LIVE_WRITE = '1'
$env:MASTOSHARP_LIVE_ADMIN = '1'
$failed = @()

foreach ($entry in $servers.GetEnumerator()) {
    if (-not $entry.Value) {
        throw "The address of $($entry.Key) is not in .env.live."
    }

    Write-Host ''
    Write-Host "=== The live suite against $($entry.Key) ($($entry.Value)) ==="
    $env:MASTOSHARP_LIVE_SERVER = $entry.Value
    dotnet test $project --no-build --filter Category=Live --logger 'console;verbosity=normal'

    if ($LASTEXITCODE -ne 0) {
        $failed += $entry.Key
    }
}

if ($failed.Count -gt 0) {
    Write-Host ''
    Write-Host "The live suite failed against: $($failed -join ', ')."
    exit 1
}

Write-Host ''
Write-Host 'The live suite passed.'
