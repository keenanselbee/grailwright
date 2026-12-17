[CmdletBinding()]
param(
    [string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA',
    [switch]$KeepScratch
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$runRoot = Join-Path $repoRoot ('.codex-temp\lighting-parent-contracts-' + [Guid]::NewGuid().ToString('N'))
$managed = Join-Path $GameRoot 'Fall of Avalon_Data\Managed'
$core = Join-Path $GameRoot 'BepInEx\core'
$mono = Join-Path $GameRoot 'MonoBleedingEdge\EmbedRuntime\mono-2.0-bdwgc.dll'
$monoConfig = Join-Path $GameRoot 'MonoBleedingEdge\etc'
$dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
$compiler = Get-ChildItem -LiteralPath (Join-Path $env:ProgramFiles 'dotnet\sdk') -Directory |
    Sort-Object { [version]$_.Name } -Descending |
    ForEach-Object { Join-Path $_.FullName 'Roslyn\bincore\csc.dll' } |
    Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
if (-not $compiler) { throw 'A .NET SDK Roslyn compiler is required.' }

function Compile-Harness {
    param([string]$Output, [string]$Target, [string[]]$Sources, [string[]]$References = @())
    $arguments = @($compiler, '/nologo', '/noconfig', '/nostdlib+', '/langversion:7.3', "/target:$Target", "/out:$Output")
    foreach ($name in @('mscorlib.dll', 'System.dll', 'System.Core.dll', 'netstandard.dll')) {
        $arguments += '/reference:' + (Join-Path $managed $name)
    }
    foreach ($reference in $References) { $arguments += '/reference:' + $reference }
    & $dotnet @arguments @Sources
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $Output" }
}

function Run-MonoHarness {
    param([string]$Executable, [string[]]$Arguments = @())
    & (Join-Path $runRoot 'MonoHarnessHost.exe') $mono $managed $monoConfig $Executable @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Mono harness failed: $Executable" }
}

New-Item -ItemType Directory -Path $runRoot | Out-Null
$success = $false
try {
    $fixture = Join-Path $runRoot 'fixture'
    $legacy = Join-Path $runRoot 'legacy'
    $loader = Join-Path $runRoot 'loader'
    New-Item -ItemType Directory -Path $fixture, $legacy, $loader, (Join-Path $loader 'BepInEx\core') | Out-Null
    $hostCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $hostCompiler /nologo /platform:x64 /target:exe "/out:$runRoot\MonoHarnessHost.exe" (Join-Path $PSScriptRoot 'MonoHarnessHost.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Mono embedding host compilation failed.' }
    $references = @('BepInEx.dll', '0Harmony.dll', 'Mono.Cecil.dll') | ForEach-Object { Join-Path $core $_ }
    $coreFiles = Get-ChildItem -LiteralPath $core -Filter '*.dll'
    foreach ($destination in @($fixture, $loader, (Join-Path $loader 'BepInEx\core'))) {
        $coreFiles | Copy-Item -Destination $destination
    }
    Compile-Harness -Output (Join-Path $legacy 'UnityEngine.CoreModule.dll') -Target library -Sources (Join-Path $PSScriptRoot 'fixtures\OldSceneApi.cs')
    Compile-Harness -Output (Join-Path $fixture 'Parent.dll') -Target library -Sources (Join-Path $PSScriptRoot 'fixtures\Parent.cs') `
        -References @((Join-Path $legacy 'UnityEngine.CoreModule.dll'), (Join-Path $core 'BepInEx.dll'))
    Compile-Harness -Output (Join-Path $fixture 'UnityEngine.CoreModule.dll') -Target library -Sources (Join-Path $PSScriptRoot 'fixtures\NewSceneApi.cs')
    Compile-Harness -Output (Join-Path $fixture 'RewriterHarness.exe') -Target exe `
        -Sources @((Join-Path $modRoot 'src\SceneHandleRewriter.cs'), (Join-Path $PSScriptRoot 'RewriterHarness.cs')) -References (Join-Path $core 'Mono.Cecil.dll')
    Run-MonoHarness (Join-Path $fixture 'RewriterHarness.exe') @((Join-Path $fixture 'Parent.dll'), (Join-Path $fixture 'UnityEngine.CoreModule.dll'))

    $production = Join-Path $loader 'GrailwrightLightingCompatibility.dll'
    Compile-Harness -Output $production -Target library -Sources @((Join-Path $modRoot 'src\LightingCompatibilityPatcher.cs'), (Join-Path $modRoot 'src\SceneHandleRewriter.cs')) -References $references
    Compile-Harness -Output (Join-Path $loader 'LoaderHookHarness.exe') -Target exe -Sources (Join-Path $PSScriptRoot 'LoaderHookHarness.cs') -References ($references + $production)
    Run-MonoHarness (Join-Path $loader 'LoaderHookHarness.exe') @($loader, $managed)
    Compile-Harness -Output (Join-Path $loader 'StartupGateHarness.exe') -Target exe -Sources (Join-Path $PSScriptRoot 'StartupGateHarness.cs') -References ($references + $production)
    Run-MonoHarness (Join-Path $loader 'StartupGateHarness.exe') @($loader, $managed, 'supported')
    Run-MonoHarness (Join-Path $loader 'StartupGateHarness.exe') @($loader, $legacy, 'legacy-int')
    Run-MonoHarness (Join-Path $loader 'StartupGateHarness.exe') @($loader, $fixture, 'unreviewed-runtime')
    $nativeFixed = Join-Path $runRoot 'native-fixed'
    $unknown = Join-Path $runRoot 'unknown'
    New-Item -ItemType Directory -Path $nativeFixed, $unknown | Out-Null
    Compile-Harness -Output (Join-Path $nativeFixed 'TGContactShadows.dll') -Target library -Sources (Join-Path $PSScriptRoot 'fixtures\NativeFixedParent.cs') -References (Join-Path $core 'BepInEx.dll')
    Compile-Harness -Output (Join-Path $unknown 'TGContactShadows.dll') -Target library -Sources (Join-Path $PSScriptRoot 'fixtures\UnreviewedParent.cs') `
        -References @((Join-Path $core 'BepInEx.dll'), (Join-Path $legacy 'UnityEngine.CoreModule.dll'))
    Compile-Harness -Output (Join-Path $loader 'ParentSelectionHarness.exe') -Target exe -Sources (Join-Path $PSScriptRoot 'ParentSelectionHarness.cs') -References ($references + $production)
    Run-MonoHarness (Join-Path $loader 'ParentSelectionHarness.exe') @((Join-Path $nativeFixed 'TGContactShadows.dll'), 'native-fixed')
    Run-MonoHarness (Join-Path $loader 'ParentSelectionHarness.exe') @((Join-Path $unknown 'TGContactShadows.dll'), 'unknown')
    Compile-Harness -Output (Join-Path $loader 'ActualParentHarness.exe') -Target exe `
        -Sources @((Join-Path $PSScriptRoot 'ActualParentHarness.cs'), (Join-Path $repoRoot 'tools\shared\LightingParentBinding.cs')) `
        -References ($references + $production + @((Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll')))
    # Find the installed parent directory without modifying or copying vendor inputs.
    $parent = Get-ChildItem -LiteralPath (Join-Path $GameRoot 'BepInEx\plugins') -Recurse -Filter 'TGContactShadows.dll' | Select-Object -First 1
    if (-not $parent) { throw 'The reviewed installed parents are required for the real-parent inspection harness.' }
    $parentRoot = Split-Path -Parent $parent.Directory.FullName
    Run-MonoHarness (Join-Path $loader 'ActualParentHarness.exe') @($managed, $parentRoot, 'original')
    Run-MonoHarness (Join-Path $loader 'ActualParentHarness.exe') @($managed, $parentRoot)
    $success = $true
    Write-Output 'Parent scene compatibility contracts passed. Unity native-call warnings are expected in the isolated host; no gameplay was run.'
}
finally {
    if ($success -and -not $KeepScratch) {
        $resolved = [IO.Path]::GetFullPath($runRoot)
        $ownedParent = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp')) + [IO.Path]::DirectorySeparatorChar
        if (-not $resolved.StartsWith($ownedParent, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe cleanup path.' }
        if (@(Get-Item -LiteralPath $resolved; Get-ChildItem -LiteralPath $resolved -Recurse -Force) | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }) {
            throw 'Cleanup refused a reparse point.'
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    } else {
        Write-Warning "Retained harness evidence: $runRoot"
    }
}
