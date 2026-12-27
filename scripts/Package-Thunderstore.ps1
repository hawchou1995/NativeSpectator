#Requires -Version 7.0
<#
.SYNOPSIS
Builds NativeSpectator with its shared foundation provided solely by HawCore.
.DESCRIPTION
The replay plugin has no private core, direct external ForgeCore dependency, or shared core assets.
Only builds a local zip; never installs into a profile or uploads anything.
#>
[CmdletBinding()]
param(
    [string]$BepInExDir = $env:BEPINEX_DIR,
    [string]$HawCoreDll = $env:HAWCORE_DLL,
    [string]$OutDir = '',
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot

if (!$BepInExDir -or !(Test-Path (Join-Path $BepInExDir 'core/BepInEx.Unity.IL2CPP.dll'))) {
    throw 'Pass -BepInExDir or set BEPINEX_DIR to a profile BepInEx directory with core and interop.'
}
$BepInExDir = (Resolve-Path $BepInExDir).Path
if (!(Test-Path (Join-Path $BepInExDir 'interop/Modules-ASM.dll'))) {
    throw "Interop assemblies missing under $BepInExDir/interop. Launch the modded profile once first."
}
if (!$HawCoreDll -or !(Test-Path -LiteralPath $HawCoreDll -PathType Leaf)) { throw 'Pass -HawCoreDll (HawCore 1.2.3 or later).' }
$HawCoreDll = (Resolve-Path -LiteralPath $HawCoreDll).Path
if (!$OutDir) { $OutDir = Join-Path $root 'artifacts/release' }
$null = New-Item -ItemType Directory -Force -Path $OutDir

$manifest = Get-Content (Join-Path $root 'Thunderstore/manifest.json') -Raw | ConvertFrom-Json
if (@($manifest.dependencies | Where-Object { $_ -match 'ForgeCore' }).Count -ne 0) {
    throw "Thunderstore/manifest.json must not declare any ForgeCore dependency: $($manifest.dependencies -join ', ')"
}
if (@($manifest.dependencies | Where-Object { $_ -like 'HawChow-HawCore-*' }).Count -ne 1) {
    throw 'Thunderstore/manifest.json must declare exactly one HawCore dependency.'
}
$zipPath = Join-Path (Resolve-Path $OutDir).Path "NativeSpectator-$($manifest.version_number)-thunderstore.zip"
if (Test-Path $zipPath) {
    if (!$Force) { throw "Output zip already exists (pass -Force to overwrite or choose another -OutDir): $zipPath" }
    Remove-Item -LiteralPath $zipPath -Force
}

$work = Join-Path ([IO.Path]::GetTempPath()) ('ns-pkg-' + [Guid]::NewGuid().ToString('N'))
$buildOut = Join-Path $work 'build'
$stage = Join-Path $work 'stage'
$pluginDir = Join-Path $stage 'BepInEx/plugins/NativeSpectator'
try {
    $null = New-Item -ItemType Directory -Force -Path $buildOut, $pluginDir
    dotnet build (Join-Path $root 'src/NativeSpectator/NativeSpectator.csproj') -c Release --nologo `
        -p:NuGetAudit=false -p:BEPINEX_DIR="$BepInExDir" -p:HAWCORE_DLL="$HawCoreDll" -o $buildOut
    if ($LASTEXITCODE) { throw 'Integrated NativeSpectator build failed.' }

    $builtDll = Join-Path $buildOut 'NativeSpectator.dll'
    Add-Type -Path (Join-Path $BepInExDir 'core/Mono.Cecil.dll')
    $module = [Mono.Cecil.ModuleDefinition]::ReadModule($builtDll)
    try {
        if ($module.Assembly.Name.Name -cne 'NativeSpectator') { throw "Expected integrated assembly NativeSpectator, got $($module.Assembly.Name.Name)" }
        if (@($module.AssemblyReferences | Where-Object { $_.Name -in 'ForgeCore', 'GTFO-API', 'NVorbis' }).Count -ne 0) { throw 'Built DLL directly references a foundation dependency.' }
        $pluginTypes = @($module.Types | Where-Object { $_.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'BepInPlugin' } })
        if ($pluginTypes.Count -ne 1 -or $pluginTypes[0].FullName -ne 'ForgeReplay.Plugin') {
            throw 'DLL must contain exactly one replay plugin.'
        }
        $replayType = $module.GetType('ForgeReplay.Plugin')
        $depGuids = @($replayType.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'BepInDependency' } | ForEach-Object {
            $b = $_.GetBlob(); [Text.Encoding]::UTF8.GetString($b, 3, [int]$b[2])
        })
        if ($depGuids.Count -ne 1 -or $depGuids[0] -ne 'HawChow.HawCore') {
            throw "ForgeReplay must depend solely on HawCore: $($depGuids -join ', ')"
        }
        $replayVer = [string]($replayType.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'BepInPlugin' }).ConstructorArguments[2].Value
        if ($replayVer -cne [string]$manifest.version_number) { throw "ForgeReplay version $replayVer != manifest version $($manifest.version_number)" }
    } finally { $module.Dispose() }

    Add-Type -AssemblyName System.Reflection.Metadata
    $fs = [System.IO.File]::OpenRead($builtDll)
    try {
        $pe = [System.Reflection.PortableExecutable.PEReader]::new($fs)
        try {
            foreach ($e in $pe.ReadDebugDirectory()) {
                if ($e.Type -eq 'EmbeddedPortablePdb') { throw 'Built DLL embeds a portable PDB.' }
                if ($e.Type -eq 'CodeView') {
                    $cvPath = $pe.ReadCodeViewDebugDirectoryData($e).Path
                    if ($cvPath -notlike '/_/*' -or $cvPath -match '^[A-Za-z]:') { throw "CodeView PDB path is not remapped to a non-private path: $cvPath" }
                }
            }
        } finally { $pe.Dispose() }
    } finally { $fs.Dispose() }

    foreach ($asset in 'rating.forge', 'ForgeReplay-LICENSE.txt', 'ForgeReplay-NOTICE.txt') {
        Copy-Item -LiteralPath (Join-Path $root ('package/plugins/NativeSpectator/' + $asset)) -Destination $pluginDir
    }
    Copy-Item -LiteralPath $builtDll -Destination (Join-Path $pluginDir 'NativeSpectator.dll') -Force
    if (@(Get-ChildItem -LiteralPath $pluginDir -Recurse -File -Filter '*.dll').Count -ne 1) {
        throw "Staged plugin folder must contain exactly one DLL (NativeSpectator.dll), found nested or stale DLLs."
    }
    foreach ($doc in 'manifest.json', 'README.md', 'CHANGELOG.md', 'icon.png') {
        $src = Join-Path $root "Thunderstore/$doc"
        if (Test-Path $src) { Copy-Item -LiteralPath $src -Destination (Join-Path $stage $doc) -Force }
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    Write-Host "Packed $zipPath"
    Write-Host "SHA256 $((Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash)"
} finally {
    if (Test-Path $work) { Remove-Item -LiteralPath $work -Recurse -Force }
}
