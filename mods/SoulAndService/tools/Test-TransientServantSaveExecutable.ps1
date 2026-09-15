$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$core = 'G:\Steam\steamapps\common\Tainted Grail FoA\BepInEx\core'
$harmony = Join-Path $core '0Harmony.dll'
$references = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$compiler = 'C:\Program Files\dotnet\sdk\10.0.400\Roslyn\bincore\csc.dll'
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('transient-servant-save-harness-' + [Guid]::NewGuid().ToString('N'))))
foreach ($path in @($harmony, $references, $compiler)) {
    if (!(Test-Path -LiteralPath $path)) {
        throw "Required real-Harmony harness input is unavailable: $path"
    }
}

$scratchPrefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if (!$scratch.StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to create or remove a scratch path outside the repository .codex-temp directory: $scratch"
}
if (Test-Path -LiteralPath $scratch) {
    throw "Refusing to reuse an existing scratch directory: $scratch"
}

New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $output = Join-Path $scratch 'TransientServantSaveHarness.exe'
    $arguments = @(
        $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
        "/out:$output", "/r:$references\mscorlib.dll", "/r:$references\System.dll",
        "/r:$references\System.Core.dll", "/r:$harmony",
        (Join-Path $PSScriptRoot 'TransientServantSaveHarness\NativeTestDoubles.cs'),
        (Join-Path $modRoot 'src\TransientServantSaveRuntime.cs'),
        (Join-Path $PSScriptRoot 'TransientServantSaveHarness\Program.cs')
    )
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) {
        throw 'Transient servant save fixture compilation failed.'
    }
    # Harmony 2.9's game build loads MonoMod runtime dependencies beside it.
    Copy-Item (Join-Path $core '*.dll') $scratch -Force
    & $output
    if ($LASTEXITCODE -ne 0) {
        throw 'Transient servant save executable regressions failed.'
    }
}
finally {
    if ((Test-Path -LiteralPath $scratch) -and
        [IO.Path]::GetFullPath($scratch).StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $scratch -Force -Recurse -ErrorAction SilentlyContinue
    }
}
Write-Host 'Transient servant save fixture passed with the real Harmony patch; it does not replace a live-game save-load test.'
