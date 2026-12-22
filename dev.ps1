<#
.SYNOPSIS
    One entry point for building, testing and running SilverSight.
.EXAMPLE
    .\dev.ps1 check
    Builds with warnings as errors, runs the tests, then a smoke run.
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet('help', 'doctor', 'build', 'test', 'run', 'smoke', 'check', 'clean', 'textures')]
    [string]$Command = 'help',

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    # Anything after the command is handed to the game by 'run': .\dev.ps1 run -- --bay ambush
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$GameArguments = @()
)

$ErrorActionPreference = 'Stop'
$Root = $PSScriptRoot
$Solution = Join-Path $Root 'SilverSight.sln'
$App = Join-Path $Root 'src/SilverSight/SilverSight.csproj'
$SmokePng = Join-Path $Root 'artifacts/smoke.png'

function Invoke-DotNet {
    # Runs dotnet and stops the script if it fails.
    param([string[]]$Arguments)
    Write-Host "> dotnet $($Arguments -join ' ')" -ForegroundColor DarkGray
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        Write-Host "FAILED (exit code $LASTEXITCODE)" -ForegroundColor Red
        exit $LASTEXITCODE
    }
}

function Invoke-Build { Invoke-DotNet @('build', $Solution, '-c', $Configuration, '--nologo', '-p:TreatWarningsAsErrors=true') }
function Invoke-Test { Invoke-DotNet @('test', $Solution, '-c', $Configuration, '--nologo', '--no-build') }

function Invoke-Smoke {
    # Remove the old picture first, so a stale one can't look like a pass.
    if (Test-Path $SmokePng) { Remove-Item $SmokePng }
    Invoke-DotNet @('run', '--project', $App, '-c', $Configuration, '--no-build', '--no-launch-profile', '--', '--smoke', $SmokePng)
    if (-not (Test-Path $SmokePng)) {
        Write-Host 'FAILED: the smoke run saved no picture' -ForegroundColor Red
        exit 1
    }
}

Push-Location $Root
try {
    switch ($Command) {
        'doctor' {
            foreach ($tool in 'dotnet', 'git', 'claude') {
                $found = Get-Command $tool -ErrorAction SilentlyContinue
                if ($found) { Write-Host "$tool : $($found.Source)" }
                else { Write-Host "$tool : not on PATH" -ForegroundColor Yellow }
            }
            Invoke-DotNet @('--list-sdks')
            Invoke-DotNet @('--list-runtimes')
        }
        'build' { Invoke-Build }
        'test' { Invoke-Build; Invoke-Test }
        'run' { Invoke-DotNet (@('run', '--project', $App, '-c', $Configuration, '--no-launch-profile', '--') + $GameArguments) }
        'smoke' { Invoke-Build; Invoke-Smoke }
        'check' { Invoke-Build; Invoke-Test; Invoke-Smoke; Write-Host 'ALL GREEN' -ForegroundColor Green }
        'clean' { Invoke-DotNet @('clean', $Solution, '-c', $Configuration, '--nologo') }
        'textures' {
            # Redraws assets/textures/generated and artifacts/textures_contact.png. Never touches assets/textures/custom.
            Invoke-DotNet @('run', '--project', (Join-Path $Root 'tools/SilverSight.TextureGen/SilverSight.TextureGen.csproj'), '-c', $Configuration)
        }
        default {
            Write-Host 'Usage: .\dev.ps1 <command> [-Configuration Release]'
            Write-Host '  doctor   show which tools and SDKs are installed'
            Write-Host '  build    build, warnings as errors'
            Write-Host '  test     build and run the tests'
            Write-Host '  run      play the game; arguments after -- go to it, e.g. run -- --bay ambush'
            Write-Host '  smoke    build, run for a moment, save artifacts/smoke.png'
            Write-Host '  check    build + test + smoke: run before every commit'
            Write-Host '  clean    remove build output'
            Write-Host '  textures redraw the generated textures and their contact sheet (custom ones are never touched)'
        }
    }
}
finally {
    Pop-Location
}
