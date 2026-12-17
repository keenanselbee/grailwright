param(
    [switch]$NegativeControl,
    [switch]$NativeSignatures
)

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$core = 'G:\Steam\steamapps\common\Tainted Grail FoA\BepInEx\core'
$harmony = Join-Path $core '0Harmony.dll'
$references = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$compiler = 'C:\Program Files\dotnet\sdk\10.0.400\Roslyn\bincore\csc.dll'
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('transient-servant-save-harness-' + [Guid]::NewGuid().ToString('N'))))
$manifest = Get-Content -LiteralPath (Join-Path $modRoot 'mod.json') -Raw | ConvertFrom-Json
$salvage = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulSalvageRuntime.cs') -Raw
if (@($manifest.sourceFiles | Where-Object { $_ -eq 'src/OrdinarySummonSaveRuntime.cs' }).Count -ne 1 -or
    !$salvage.Contains('OrdinarySummonSaveRuntime.Patch(harmony);')) {
    throw 'Ordinary summon save policy is missing production compilation or Harmony wiring.'
}
$memoryCallback = [regex]::Match($salvage,
    '(?s)private static void BeforeGameplayMemorySerialize\(.*?(?=\r?\n        (?:private|internal) static)')
if (!$memoryCallback.Success -or !$memoryCallback.Value.Contains('SaveOrdinarySummonInvestments();')) {
    throw 'GameplayMemory serialization must flush live ordinary investments before writing saved facts.'
}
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
$succeeded = $false
$priorNegativeControl = $env:SAS_SAVE_NEGATIVE_CONTROL
try {
    $output = Join-Path $scratch 'TransientServantSaveHarness.exe'
    $arguments = @(
        $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
        "/out:$output", "/r:$references\mscorlib.dll", "/r:$references\System.dll",
        "/r:$references\System.Core.dll", "/r:$harmony",
        (Join-Path $PSScriptRoot 'TransientServantSaveHarness\NativeTestDoubles.cs'),
        (Join-Path $modRoot 'src\TransientServantSaveRuntime.cs'),
        (Join-Path $modRoot 'src\OrdinarySummonSaveRuntime.cs'),
        (Join-Path $PSScriptRoot 'TransientServantSaveHarness\OrdinarySummonSaveTests.cs'),
        (Join-Path $PSScriptRoot 'TransientServantSaveHarness\Program.cs')
    )
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) {
        throw 'Transient servant save fixture compilation failed.'
    }
    # Harmony 2.9's game build loads MonoMod runtime dependencies beside it.
    Copy-Item (Join-Path $core '*.dll') $scratch -Force
    if ($NativeSignatures) {
        & (Join-Path $PSScriptRoot 'TransientServantSaveHarness\Test-NativeSaveSignature.ps1') -ScratchRoot $scratch
    }
    $env:SAS_SAVE_NEGATIVE_CONTROL = if ($NegativeControl) { '1' } else { '0' }
    $previousErrorAction = $ErrorActionPreference
    try {
        # Expected failing controls write their diagnostic to stderr. Windows
        # PowerShell must collect it instead of turning it into a script error.
        $ErrorActionPreference = 'Continue'
        $execution = & $output 2>&1
        $resultCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorAction
    }
    if ($NegativeControl) {
        if ($resultCode -eq 0 -or ($execution -join "`n") -notmatch 'excluded ordinary graph retained') {
            throw "The unpatched negative control did not fail the ordinary Off exclusion contract: $($execution -join "`n")"
        }
        Write-Host 'Negative control correctly rejected the old ordinary-save bypass (Persistent Servants Off leaked its graph).'
    }
    else {
        $execution | ForEach-Object { Write-Host $_ }
        if ($resultCode -ne 0) {
            throw 'Transient servant save executable regressions failed.'
        }
    }
    $succeeded = $true
}
finally {
    $env:SAS_SAVE_NEGATIVE_CONTROL = $priorNegativeControl
    if ($succeeded -and (Test-Path -LiteralPath $scratch) -and
        [IO.Path]::GetFullPath($scratch).StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        $entries = @(Get-Item -LiteralPath $scratch) + @(Get-ChildItem -LiteralPath $scratch -Recurse -Force)
        if (@($entries | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count) {
            throw "Refusing cleanup of a harness directory containing a reparse point: $scratch"
        }
        Remove-Item -LiteralPath $scratch -Force -Recurse
    }
    elseif (!$succeeded) {
        Write-Warning "Retained failed ordinary/transient save harness output: $scratch"
    }
}
if (!$NegativeControl) {
    Write-Host 'Transient and ordinary summon save fixtures passed with real Harmony; native disk save-load remains unverified.'
}
