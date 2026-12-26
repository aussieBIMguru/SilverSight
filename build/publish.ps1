<#
.SYNOPSIS
    Builds a SilverSight release: the tests, the self-contained game, the installer
    artifacts\release\SilverSight-Setup-<version>.exe and its SHA-256.

.DESCRIPTION
    Run from anywhere, or double-click publish.bat at the root. Stops at the first failure:
      1. Reads the version from Directory.Build.props (<Version>).
      2. Runs the tests in Release.
      3. Publishes the game self-contained for win-x64 to artifacts\release\app, and checks that its textures,
         voices, shaders and licences came with it.
      4. Signs SilverSight.exe (-Sign; off unless asked for).
      5. Compiles installer\SilverSight.iss with Inno Setup 6, signs the setup (-Sign) and writes its SHA-256.
    Only artifacts\release is emptied first: the rest of artifacts holds stills and measurements worth keeping.

.PARAMETER SkipTests
    Skip the tests (not for a real release).

.PARAMETER Sign
    Sign SilverSight.exe and the setup with signtool (needs -CertThumbprint and signtool on PATH).

.PARAMETER InnoCompiler
    Full path to ISCC.exe if Inno Setup 6 isn't in one of its usual folders.
#>
param(
    [switch] $SkipTests,
    [switch] $Sign,
    [string] $CertThumbprint = '',
    [string] $InnoCompiler = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$release = Join-Path $root 'artifacts\release'
$app = Join-Path $release 'app'

function Write-Step([string] $text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Assert-Exit([string] $what) { if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)." } }

# ---- 1. Version
[xml] $props = Get-Content (Join-Path $root 'Directory.Build.props')
$version = ($props.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "The version '$version' in Directory.Build.props isn't major.minor.patch." }
Write-Step "SilverSight $version"
if (Test-Path $release) { Remove-Item $release -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Path $release | Out-Null

Push-Location $root
try {
    # The shader compiler is a local tool.
    dotnet tool restore
    Assert-Exit 'Restoring the shader compiler'

    # ---- 2. Tests
    if (-not $SkipTests) {
        Write-Step 'Tests (about five minutes)'
        dotnet test (Join-Path $root 'SilverSight.sln') -c Release --nologo
        Assert-Exit 'The tests'
    }

    # ---- 3. The game, with its own .NET, so players need to install nothing else
    Write-Step 'The game (self-contained, win-x64)'
    dotnet publish (Join-Path $root 'src\SilverSight\SilverSight.csproj') -c Release -r win-x64 --self-contained true `
        -p:PublishTrimmed=false -p:PublishSingleFile=false -p:DebugType=none -o $app --nologo
    Assert-Exit 'Publishing the game'
}
finally {
    Pop-Location
}

Get-ChildItem $app -Include *.pdb, *.xml -Recurse | Remove-Item -Force -Confirm:$false

# .NET goes out with the game, so its licence and notices do too: from the very packages that were published.
$packages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
$runtime = Get-Content (Join-Path $app 'SilverSight.runtimeconfig.json') -Raw | ConvertFrom-Json
foreach ($framework in $runtime.runtimeOptions.includedFrameworks) {
    $folder = Join-Path $packages "$($framework.name.ToLowerInvariant()).runtime.win-x64\$($framework.version)"
    $texts = @(Get-ChildItem $folder -File | Where-Object { $_.Name -match '^(LICENSE|THIRD-PARTY-NOTICES)' })
    if ($texts.Count -eq 0) { throw "No licence was found in $folder." }
    foreach ($text in $texts) {
        Copy-Item $text.FullName (Join-Path $app "licenses\$($framework.name)-$($text.BaseName).txt")
    }
}

foreach ($needed in 'SilverSight.exe', 'SilverSight.Sim.dll', 'cimgui.dll', 'Content\Shaders\World.xnb', 'LICENSE',
                    'THIRD-PARTY-NOTICES.md', 'licenses\MonoGame.txt', 'licenses\Microsoft.NETCore.App-LICENSE.txt') {
    if (-not (Test-Path (Join-Path $app $needed))) { throw "The published game lacks $needed." }
}
foreach ($kind in @('assets\textures\generated', '*.png'), @('assets\voices', '*.wav'), @('assets\photos', '*.png'), @('assets\levels', '*.json')) {
    $here = @(Get-ChildItem (Join-Path $root $kind[0]) -Filter $kind[1]).Count
    $there = @(Get-ChildItem (Join-Path $app $kind[0]) -Filter $kind[1] -ErrorAction SilentlyContinue).Count
    if ($there -ne $here) { throw "The published game has $there of $here files in $($kind[0])." }
}

# ---- 4. Signing (off unless asked for)
function Add-Signature([string] $file) {
    if (-not $Sign) { return }
    if (-not $CertThumbprint) { throw '-Sign needs -CertThumbprint.' }
    & signtool sign /sha1 $CertThumbprint /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 $file
    Assert-Exit 'signtool'
}
Add-Signature (Join-Path $app 'SilverSight.exe')

# ---- 5. The installer
Write-Step 'Installer'
if (-not $InnoCompiler) {
    $InnoCompiler = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
                      "$env:LocalAppData\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $InnoCompiler) {
    $onPath = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($onPath) { $InnoCompiler = $onPath.Source }
}
if (-not $InnoCompiler) { throw 'Inno Setup 6 (ISCC.exe) was not found: install it from https://jrsoftware.org/isinfo.php or pass -InnoCompiler.' }
& $InnoCompiler /Qp "/DAppVersion=$version" "/O$release" (Join-Path $root 'installer\SilverSight.iss')
Assert-Exit 'Inno Setup'

$setupName = "SilverSight-Setup-$version.exe"
$setup = Join-Path $release $setupName
Add-Signature $setup
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $setupName" | Set-Content (Join-Path $release "$setupName.sha256") -Encoding ascii
Write-Step "Done: $setup"
Write-Host ("{0:0.0} MB, SHA-256 {1}" -f ((Get-Item $setup).Length / 1MB), $hash)
