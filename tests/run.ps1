<#
.SYNOPSIS
Runs the tests on a computer without Docker. The servers they need are started on another machine over SSH and removed at the end.
.PARAMETER Server
A machine with Docker, the way ssh knows it.
.PARAMETER Filter
Only the tests with this in their name, for example LoginTests.
.EXAMPLE
tests/run.ps1 me@192.168.1.10
.EXAMPLE
tests/run.ps1 me@192.168.1.10 -Filter LoginTests
#>
param(
    [Parameter(Mandatory)] [string] $Server,
    [string] $Filter
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$tunnel = $null
$open = { try { [Net.Sockets.TcpClient]::new('127.0.0.1', 15432).Dispose(); $true } catch { $false } }
if (& $open) { throw 'Something on this computer uses port 15432 already, probably another run of the tests.' }

# Whoever finishes first would remove the servers under the other.
$running = ssh $Server 'docker ps --quiet --filter label=com.docker.compose.project=garagebuddy-tests'
if ($LASTEXITCODE -ne 0) { throw "There is no connection to $Server, or no Docker on it." }
if ($running) { throw "Tests are running on $Server already. If they were interrupted, remove their servers: ssh $Server docker rm --force --volumes $running" }

try {
    Get-Content "$PSScriptRoot/compose.servers.yaml" -Raw | ssh $Server 'docker compose -f - up --detach --wait --quiet-pull'
    if ($LASTEXITCODE -ne 0) { throw "The servers did not start on $Server." }

    $ports = 15432, 11433, 11025, 18025
    $window = if ($env:OS -eq 'Windows_NT') { @{ WindowStyle = 'Hidden' } } else { @{} }
    $tunnel = Start-Process ssh -PassThru @window -ArgumentList (@('-N', '-o', 'ExitOnForwardFailure=yes') + $ports.ForEach({ "-L ${_}:127.0.0.1:$_" }) + $Server)
    for ($i = 0; $i -lt 40 -and -not $tunnel.HasExited -and -not (& $open); $i++) { Start-Sleep -Milliseconds 250 }
    if ($tunnel.HasExited -or -not (& $open)) { throw "The tunnel to $Server did not open. Is one of the ports $ports taken?" }

    $env:GARAGEBUDDY_TEST_POSTGRESQL = 'Host=127.0.0.1;Port=15432;Username=postgres;Password=Only-for-tests-1'
    $env:GARAGEBUDDY_TEST_SQLSERVER = 'Server=127.0.0.1,11433;User Id=sa;Password=Only-for-tests-1;TrustServerCertificate=true'
    $env:GARAGEBUDDY_TEST_MAIL = '127.0.0.1:11025:18025'

    $arguments = @('test', "$root/GarageBuddy.slnx")
    if ($Filter) { $arguments += '--filter', "FullyQualifiedName~$Filter" }
    dotnet @arguments
    $result = $LASTEXITCODE
}
finally {
    Remove-Item Env:GARAGEBUDDY_TEST_* -ErrorAction SilentlyContinue
    if ($tunnel -and -not $tunnel.HasExited) { $tunnel.Kill() }
    Get-Content "$PSScriptRoot/compose.servers.yaml" -Raw | ssh $Server 'docker compose --progress quiet -f - down --volumes'
}

exit $result
