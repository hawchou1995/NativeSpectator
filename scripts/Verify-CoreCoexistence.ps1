#Requires -Version 7.0
<#
.SYNOPSIS
Offline regression for the HawCore-hosted replay package against real external ForgeCore 1.2.1 and 1.2.2.

.DESCRIPTION
Checks: original ReplayChecks, integrated dependencies (HawCore only, no ForgeCore hard/soft dep),
standalone run with no external core, coexistence with external 1.2.1/1.2.2 in both registration
orders (real HostSync.Install), Hooks.Resolve non-interference with external ForgeCore, Thunderstore
zip/manifest/asset layout, and BepInEx ModifyLoadOrder upgrade/dedup/order scenarios.

Read-only with respect to the given profiles. All outputs go under -OutDir (or a fresh temp folder).
Never starts GTFO, never installs into a real profile, and never deletes or overwrites real files.
Package-manager (Gale/r2modman) update execution itself is NOT exercised here.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Bep121Dir,
    [Parameter(Mandatory = $true)][string]$Bep122Dir,
    [Parameter(Mandatory = $true)][string]$HawCoreDll,
    [string]$OutDir = ''
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot
$Bep121Dir = (Resolve-Path $Bep121Dir).Path
$Bep122Dir = (Resolve-Path $Bep122Dir).Path
$HawCoreDll = (Resolve-Path -LiteralPath $HawCoreDll).Path
$env:HAW_CANDIDATE = $HawCoreDll
$env:HAWCORE_DLL = $HawCoreDll
if (!$OutDir) { $OutDir = Join-Path ([IO.Path]::GetTempPath()) ('ns-integ-check-' + [Guid]::NewGuid().ToString('N')) }
$null = New-Item -ItemType Directory -Force -Path $OutDir
$OutDir = (Resolve-Path $OutDir).Path

$manifestVersion = (Get-Content (Join-Path $root 'Thunderstore/manifest.json') -Raw | ConvertFrom-Json).version_number
if ($manifestVersion -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid manifest version_number: $manifestVersion" }

Push-Location $root
try {
    Write-Host "== 1. Original offline ReplayChecks (recording policy, format, keybind mirror, chunks) =="
    dotnet run --project tests/ReplayChecks -c Release --nologo -p:NuGetAudit=false
    if ($LASTEXITCODE) { throw 'ReplayChecks failed.' }

    Write-Host "== 2. Integrated build and standalone (no external ForgeCore loadable) =="
    $integratedOut = Join-Path $OutDir 'integrated'
    $harnessOut = Join-Path $OutDir 'harness'
    dotnet build src/NativeSpectator/NativeSpectator.csproj -c Release --nologo -p:NuGetAudit=false -p:BEPINEX_DIR="$Bep122Dir" -p:HAWCORE_DLL="$HawCoreDll" -o $integratedOut
    if ($LASTEXITCODE) { throw 'Integrated build failed.' }
    dotnet build tests/CoreCoexistenceChecks/CoreCoexistenceChecks.csproj -c Release --nologo -p:NuGetAudit=false -p:BEPINEX_DIR="$Bep121Dir" -o $harnessOut
    if ($LASTEXITCODE) { throw 'Harness build failed.' }

    $runner = Join-Path $harnessOut 'CoreCoexistenceChecks.dll'
    function Invoke-Case([string[]]$Arguments) {
        & dotnet $runner @Arguments
        if ($LASTEXITCODE) { throw "Case failed: $($Arguments -join ' ')" }
    }
    $integratedDll = Join-Path $integratedOut 'NativeSpectator.dll'
    Invoke-Case @('standalone', $Bep121Dir, $integratedDll, $manifestVersion)
    Invoke-Case @('standalone', $Bep122Dir, $integratedDll, $manifestVersion)

    Write-Host "== 3. Coexistence with external ForgeCore 1.2.1/1.2.2 in both registration orders + Hooks.Resolve =="
    Invoke-Case @('coexist', $Bep121Dir, $integratedDll, '1.2.1.0', 'external-first', $manifestVersion)
    Invoke-Case @('coexist', $Bep121Dir, $integratedDll, '1.2.1.0', 'embedded-first', $manifestVersion)
    Invoke-Case @('coexist', $Bep122Dir, $integratedDll, '1.2.2.0', 'external-first', $manifestVersion)
    Invoke-Case @('coexist', $Bep122Dir, $integratedDll, '1.2.2.0', 'embedded-first', $manifestVersion)
    Invoke-Case @('hooks-resolve', $Bep122Dir, $integratedDll)

    Write-Host "== 4. Default integrated Thunderstore package and zip checks =="
    & (Join-Path $root 'scripts/Package-Thunderstore.ps1') -BepInExDir $Bep122Dir -HawCoreDll $HawCoreDll -OutDir (Join-Path $OutDir 'release') -Force
    $zipPath = Join-Path $OutDir "release/NativeSpectator-$manifestVersion-thunderstore.zip"
    Invoke-Case @('check-zip', $zipPath, $root, $Bep121Dir, $manifestVersion)

    Write-Host "== 5. Scratch upgrade, leftover and BepInEx ModifyLoadOrder scenarios =="
    $oldIntegratedZip = Join-Path $root 'artifacts/NativeSpectator-1.1.3-thunderstore.zip'
    $oldCompatZip = Join-Path $root 'artifacts/ForgeCore121/NativeSpectator.Replay-1.1.3.zip'
    $hawDll = $HawCoreDll
    $extDll122 = Join-Path $Bep122Dir 'plugins/NAinfini-ForgeCore/ForgeCore/ForgeCore.dll'
    foreach ($f in @($oldIntegratedZip, $oldCompatZip, $hawDll, $extDll122)) { if (!(Test-Path $f)) { throw "Missing test input: $f" } }

    $scenRoot = Join-Path $OutDir ('upgrade-scenarios-' + [Guid]::NewGuid().ToString('N'))
    function New-Scenario([string]$Name) {
        $dir = Join-Path $scenRoot $Name
        Expand-Archive -LiteralPath $zipPath -DestinationPath $dir -Force
        return $dir
    }
    function Add-HawCore([string]$ScenarioDir) {
        $dest = Join-Path $ScenarioDir 'BepInEx/plugins/HawChow-HawCore/HawCore/HawCore.dll'
        $null = New-Item -ItemType Directory -Force -Path (Split-Path $dest)
        Copy-Item -LiteralPath $hawDll -Destination $dest -Force
        $api = Join-Path $Bep122Dir 'plugins/GTFOModding-GTFO_API/GTFO-API.dll'
        $apiDest = Join-Path $ScenarioDir 'BepInEx/plugins/GTFOModding-GTFO_API/GTFO-API.dll'
        $null = New-Item -ItemType Directory -Force -Path (Split-Path $apiDest)
        Copy-Item -LiteralPath $api -Destination $apiDest -Force
    }

    # A. Clean install with HawCore present.
    $sClean = New-Scenario 'clean'
    Add-HawCore $sClean
    Invoke-Case @('chainloader', $Bep122Dir, (Join-Path $sClean 'BepInEx'), 'clean', $root, $manifestVersion)

    # B. Manual overwrite of published 1.1.3 integrated zip.
    $sOver = Join-Path $scenRoot 'overwrite113'
    Expand-Archive -LiteralPath $oldIntegratedZip -DestinationPath $sOver -Force
    $oldDllPath = Join-Path $sOver 'BepInEx/plugins/NativeSpectator/NativeSpectator.dll'
    $oldSha = (Get-FileHash $oldDllPath -Algorithm SHA256).Hash
    Expand-Archive -LiteralPath $zipPath -DestinationPath $sOver -Force
    $newSha = (Get-FileHash $oldDllPath -Algorithm SHA256).Hash
    if ($oldSha -eq $newSha) { throw 'Overwrite 1.1.3 did not replace old integrated NativeSpectator.dll' }
    Add-HawCore $sOver
    Invoke-Case @('chainloader', $Bep122Dir, (Join-Path $sOver 'BepInEx'), 'overwrite113', $root, $manifestVersion)

    # C. Coexistence with external ForgeCore 1.2.2 on simulated plugin disk (Survival-style dependency layout).
    $sExt = New-Scenario 'with-external'
    Add-HawCore $sExt
    $extDest = Join-Path $sExt 'BepInEx/plugins/NAinfini-ForgeCore/ForgeCore/ForgeCore.dll'
    $null = New-Item -ItemType Directory -Force -Path (Split-Path $extDest)
    Copy-Item -LiteralPath $extDll122 -Destination $extDest -Force
    Invoke-Case @('chainloader', $Bep122Dir, (Join-Path $sExt 'BepInEx'), 'with-external', $root, $manifestVersion)

    # D. Old integrated copy left at Survival's extra subfolder while new version installed alongside it.
    $sSurv = New-Scenario 'survival-leftover'
    Add-HawCore $sSurv
    $oldUnpack = Join-Path $scenRoot '_old113-unpack'
    Expand-Archive -LiteralPath $oldIntegratedZip -DestinationPath $oldUnpack -Force
    $survLeft = Join-Path $sSurv 'BepInEx/plugins/HawChow-NativeSpectator/NativeSpectator/NativeSpectator.dll'
    $null = New-Item -ItemType Directory -Force -Path (Split-Path $survLeft)
    Copy-Item -LiteralPath (Join-Path $oldUnpack 'BepInEx/plugins/NativeSpectator/NativeSpectator.dll') -Destination $survLeft -Force
    Invoke-Case @('chainloader', $Bep122Dir, (Join-Path $sSurv 'BepInEx'), 'survival-leftover', $root, $manifestVersion)
    Invoke-Case @('chainloader', $Bep122Dir, (Join-Path $sSurv 'BepInEx'), 'survival-leftover-reversed', $root, $manifestVersion)

    # E. Old TOA manual compat DLL left at NativeSpectator.Replay while new integrated zip installed.
    $sToa = New-Scenario 'toa-leftover'
    Add-HawCore $sToa
    Expand-Archive -LiteralPath $oldCompatZip -DestinationPath $sToa -Force
    Invoke-Case @('chainloader', $Bep122Dir, (Join-Path $sToa 'BepInEx'), 'toa-leftover', $root, $manifestVersion)

    Write-Host "ALL INTEGRATED COEXISTENCE CHECKS PASSED. Evidence under $OutDir"
} finally { Pop-Location }
