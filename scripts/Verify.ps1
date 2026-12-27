#Requires -Version 7.0
[CmdletBinding()]
param([string]$BepInExDir = $env:BEPINEX_DIR, [string]$HawCoreDll = $env:HAWCORE_DLL)
$ErrorActionPreference = 'Stop'
if (!$BepInExDir -or !$HawCoreDll) { throw 'Pass BepInExDir and HawCoreDll (1.2.0+).' }
$root = Split-Path $PSScriptRoot
Push-Location $root
try {
    dotnet run --project tests/ReplayChecks -c Release -p:NuGetAudit=false
    if ($LASTEXITCODE) { throw 'Replay regression failed.' }
    $out = Join-Path ([IO.Path]::GetTempPath()) ('replay-verify-' + [Guid]::NewGuid().ToString('N'))
    & (Join-Path $PSScriptRoot 'Package-Thunderstore.ps1') -BepInExDir $BepInExDir -HawCoreDll $HawCoreDll -OutDir $out
    Write-Host 'PASS Replay regression and build/package metadata. Run Verify-CoreCoexistence.ps1 for external ForgeCore and upgrade checks.'
} finally { Pop-Location }
