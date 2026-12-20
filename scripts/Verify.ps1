#Requires -Version 7.0
[CmdletBinding()]
param([string]$OriginalDir)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot
if (!$env:BEPINEX_DIR) { throw 'Set BEPINEX_DIR first. See README.md.' }
function Assert-SetEqual([string]$Label, $Expected, $Actual) {
    $diff = @(Compare-Object -CaseSensitive @($Expected | Sort-Object -CaseSensitive) @($Actual | Sort-Object -CaseSensitive))
    if ($diff.Count) { throw "$Label differs: $($diff | Select-Object -First 5 | Out-String)" }
    Write-Host "PASS $Label ($(@($Actual).Count))"
}
function Get-ResourceList($Module) {
    foreach ($resource in $Module.Resources) {
        $stream = $resource.GetResourceStream()
        try { "$($resource.Name) $((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash)" }
        finally { $stream.Dispose() }
    }
}
function Get-EntryList($Module) {
    foreach ($type in $Module.Types) {
        foreach ($attr in $type.CustomAttributes) {
            if ($attr.AttributeType.Name -in 'BepInPlugin','BepInDependency') {
                $values = @()
                $arguments = @($attr.ConstructorArguments | Where-Object { $null -ne $_ })
                if ($arguments.Count -gt 0) {
                    $values = @($arguments | ForEach-Object { $_.Value })
                } elseif ($attr.GetBlob().Length -gt 2) {
                    # Some enum-argument attribute constructors surface as zero ConstructorArguments in this
                    # Cecil build even though the blob is valid; keep the raw blob so the entry still prints.
                    $values = @('blob:' + [BitConverter]::ToString($attr.GetBlob()))
                }
                "$($type.FullName) $($attr.AttributeType.Name) $($values -join '|')"
            }
        }
    }
}
function Get-NamedTypes($Module) {
    $Module.GetTypes() | Where-Object { $_.FullName -notmatch '[<>]' }
}
function Get-NamedMethods($Types) {
    foreach ($type in $Types) {
        foreach ($method in $type.Methods) {
            if ($method.Name -notmatch '[<>]') { $method.FullName }
        }
    }
}
function Get-Imports($Types) {
    foreach ($type in $Types) {
        foreach ($method in $type.Methods) {
            if ($method.IsPInvokeImpl) {
                $info = $method.PInvokeInfo
                "$($method.FullName) $($info.Module.Name) $($info.EntryPoint) $($info.Attributes)"
            }
        }
    }
}
Push-Location $root
try {
    dotnet build NativeSpectator.sln -c Release -p:NuGetAudit=false --nologo
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet run --project tests/ReplayChecks -c Release --no-build
    if ($LASTEXITCODE) { throw 'Replay checks failed.' }
    Add-Type -Path (Join-Path $env:BEPINEX_DIR 'core/Mono.Cecil.dll')
    $file = (Resolve-Path 'src/NativeSpectator/bin/Release/net6.0/NativeSpectator.dll').Path
    $built = [Mono.Cecil.ModuleDefinition]::ReadModule($file)
    try {
        $embedded = foreach ($asset in Get-ChildItem src/NativeSpectator/Embedded -File) {
            $key = if ($asset.Name -ceq 'NVorbis.dll') { 'NativeSpectator.Dependencies.NVorbis.dll' } else { $asset.Name }
            "$key $((Get-FileHash -LiteralPath $asset.FullName).Hash)"
        }
        Assert-SetEqual 'embedded bytes' $embedded (Get-ResourceList $built)
        $entries = @(Get-EntryList $built)
        $entries | Write-Host
        if (@($entries -match ' BepInPlugin ').Count -ne 2) { throw 'Expected two BepInEx plugins.' }
        if (@($entries | Where-Object { $_ -like '*BepInDependency blob:*' -and $_ -like '*01-00-00-00-00-00' }).Count -ne 1) { throw 'Expected HawCore as a hard dependency.' }
        if (@($entries -match 'BepInDependency NAinfini.ForgeCore').Count -ne 0) { throw 'ForgeCore must not be a hard dependency.' }
        if ($OriginalDir) {
            # Optional: strict comparison only for the recovered 0.4.2 baseline.
            $expectedPaths = foreach ($line in Get-Content docs/original.sha256) {
                $sha, $relative = $line -split '  ', 2
                if ((Get-FileHash -LiteralPath (Join-Path $OriginalDir $relative)).Hash -ne $sha) { throw "Original differs: $relative" }
                if ($relative -eq 'plugins/NativeSpectator/NativeSpectator.dll') { continue }
                $copy = if ($relative -eq 'README.md') { 'docs/original-README.md' } else { "package/$relative" }
                if ((Get-FileHash -LiteralPath $copy).Hash -ne $sha) { throw "Copy differs: $copy" }
                if ($relative -ne 'README.md') { $relative }
            }
            $base = (Resolve-Path package).Path
            Assert-SetEqual 'package assets' $expectedPaths @(Get-ChildItem package -Recurse -File | ForEach-Object { [IO.Path]::GetRelativePath($base, $_.FullName).Replace('\','/') })
            $original = [Mono.Cecil.ModuleDefinition]::ReadModule((Resolve-Path (Join-Path $OriginalDir 'plugins/NativeSpectator/NativeSpectator.dll')).Path)
            try {
                if ($original.Assembly.FullName -cne $built.Assembly.FullName) { throw 'Assembly identity changed.' }
                Assert-SetEqual 'original resources' (Get-ResourceList $original) (Get-ResourceList $built)
                Assert-SetEqual 'entry attributes' (Get-EntryList $original) $entries
                Assert-SetEqual 'assembly references' $original.AssemblyReferences.FullName $built.AssemblyReferences.FullName
                $before = @(Get-NamedTypes $original)
                $after = @(Get-NamedTypes $built)
                Assert-SetEqual 'named types' $before.FullName $after.FullName
                Assert-SetEqual 'named method signatures' (Get-NamedMethods $before) (Get-NamedMethods $after)
                Assert-SetEqual 'P/Invoke bindings' (Get-Imports $before) (Get-Imports $after)
            } finally { $original.Dispose() }
        }
    } finally { $built.Dispose() }
    Write-Host "DLL SHA256 $((Get-FileHash -LiteralPath $file).Hash)"
} finally { Pop-Location }
