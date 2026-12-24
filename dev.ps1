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
    [ValidateSet('help', 'doctor', 'build', 'test', 'run', 'smoke', 'check', 'clean', 'textures', 'bench', 'levels', 'edit')]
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

function Invoke-Build {
    # Builds with warnings as errors. Shader warnings are caught here too: the content builder prints them
    # as "W:" lines and still reports success, so the build's own count says 0.
    param(
        # Compile every shader afresh. The content builder only prints a shader's warnings on the build that
        # really compiles it, so without this a warning shows once and is then hidden by the cache.
        [switch]$FreshShaders
    )

    if ($FreshShaders) {
        $shaderCache = Join-Path $Root 'src/SilverSight.Engine/Content/obj'
        if (Test-Path $shaderCache) { Remove-Item -Recurse -Force -Confirm:$false $shaderCache }
    }

    $arguments = @('build', $Solution, '-c', $Configuration, '--nologo', '-p:TreatWarningsAsErrors=true')
    Write-Host "> dotnet $($arguments -join ' ')" -ForegroundColor DarkGray
    $lines = @(& dotnet @arguments)
    $buildExit = $LASTEXITCODE
    $lines | ForEach-Object { Write-Host $_ }
    if ($buildExit -ne 0) {
        Write-Host "FAILED (exit code $buildExit)" -ForegroundColor Red
        exit $buildExit
    }

    $shaderWarnings = @($lines | Where-Object { $_ -match '^\s*W:\s' } | Select-Object -Unique)
    if ($shaderWarnings.Count -gt 0) {
        Write-Host "FAILED: $($shaderWarnings.Count) shader warning(s). Warnings are errors, in shaders too:" -ForegroundColor Red
        $shaderWarnings | ForEach-Object { Write-Host $_ -ForegroundColor Red }
        exit 1
    }
}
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
        'edit' {
            # The level designer: .\dev.ps1 edit cellar opens or starts assets/levels/custom/cellar.json;
            # with no name it opens the rig to look at.
            Invoke-DotNet (@('run', '--project', $App, '-c', $Configuration, '--no-launch-profile', '--', '--edit') + $GameArguments)
        }
        'smoke' { Invoke-Build; Invoke-Smoke }
        'check' { Invoke-Build -FreshShaders; Invoke-Test; Invoke-Smoke; Write-Host 'ALL GREEN' -ForegroundColor Green }
        'bench' {
            # Measures frame times from the rig's widest views, everyone on it, in a Release build with the
            # frame rate unlimited. Opens a window for about half a minute and writes artifacts/bench.txt.
            $BenchTxt = Join-Path $Root 'artifacts/bench.txt'
            Invoke-DotNet @('build', $Solution, '-c', 'Release', '--nologo', '-v', 'q')
            Invoke-DotNet (@('run', '--project', $App, '-c', 'Release', '--no-build', '--no-launch-profile', '--', '--bench', $BenchTxt, '--bay', 'all', '--time', '8') + $GameArguments)
        }
        'levels' {
            # Rewrites assets/levels from the C# builders, which are the source until the designer takes over.
            # A test fails when the file and the builder differ: this is how they are brought back into step.
            Invoke-Build
            Invoke-DotNet @('run', '--project', $App, '-c', $Configuration, '--no-build', '--no-launch-profile', '--', '--dump-levels', (Join-Path $Root 'assets/levels'))
        }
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
            Write-Host '  edit     the level designer: edit <name> opens or starts a level; edit alone opens the rig'
            Write-Host '  smoke    build, run for a moment, save artifacts/smoke.png'
            Write-Host '  check    build + test + smoke: run before every commit'
            Write-Host '  levels   rewrite assets/levels from the C# builders'
            Write-Host '  bench    measure frame times on the whole rig (Release); writes artifacts/bench.txt'
            Write-Host '  clean    remove build output'
            Write-Host '  textures redraw the generated textures and their contact sheet (custom ones are never touched)'
        }
    }
}
finally {
    Pop-Location
}
