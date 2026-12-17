param([switch]$VerifyRegressionSensitivity)
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src/SoulSalvageRuntime.cs') -Raw
if (!$source.Contains('nameof(FinalizeCastingEnded)')) {
    throw 'Native casting exception cleanup must be wired into the production Harmony patch.'
}
function Get-MethodBlock([string]$name) {
    $matchesFound = [regex]::Matches($source, '(?:private|internal) static [\w<>]+\s+' + $name + '\s*\(')
    if ($matchesFound.Count -ne 1) { throw "Expected one production method: $name" }
    $start = $matchesFound[0].Index
    $position = $source.IndexOf('{', $start)
    $depth = 0
    do {
        if ($source[$position] -eq '{') { $depth++ }
        if ($source[$position] -eq '}') { $depth-- }
        $position++
    } while ($depth -gt 0 -and $position -lt $source.Length)
    if ($depth -ne 0) { throw "Unterminated production method: $name" }
    return $source.Substring($start, $position - $start)
}
$methods = @('BeforeSummonRestore', 'HasRaisedProvenance', 'OnSummonInitialized',
    'BeforeGetManaExpended', 'BeforeDestroySummon', 'BeforeDestroyHeavyTarget',
    'BeforeKillHeavyTarget', 'BeginSoulRendCast', 'BeforeCastingEnded',
    'BeforeCastingCanceled', 'AfterCastingEnded', 'FinalizeCastingEnded',
    'ClearLightCastState', 'GetFinalServantHarvestRewards', 'SaveOrdinarySummonInvestments') | ForEach-Object { Get-MethodBlock $_ }
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'VanillaSummonEconomyHarness.cs') -Raw
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '../..'))
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('vanilla-summon-economy-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) -or
    ((Get-Item -LiteralPath $scratchRoot).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw 'Unsafe economy fixture scratch directory.'
}
$sdkVersion = (& dotnet --version).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot resolve the active .NET SDK.' }
$dotnetRoot = Split-Path -Parent (Get-Command dotnet).Source
$compiler = Join-Path $dotnetRoot "sdk\$sdkVersion\Roslyn\bincore\csc.dll"
$references = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
if (!(Test-Path -LiteralPath $compiler) -or !(Test-Path -LiteralPath $references)) {
    throw 'The active SDK compiler or .NET Framework reference assemblies are unavailable.'
}
New-Item -ItemType Directory -Path $scratch | Out-Null
$generated = Join-Path $scratch 'VanillaSummonEconomyHarness.cs'
$output = Join-Path $scratch 'VanillaSummonEconomyHarness.exe'
[IO.File]::WriteAllText($generated, $harness.Replace('/* PRODUCTION METHODS */', ($methods -join "`n")))
& dotnet $compiler /nologo /noconfig /nostdlib /langversion:7.3 /target:exe "/out:$output" "/r:$references\mscorlib.dll" "/r:$references\System.dll" "/r:$references\System.Core.dll" $generated
if ($LASTEXITCODE -ne 0) { throw "Economy fixture compilation failed; retained for diagnosis at $scratch. Reproduce with this script." }
& $output
if ($LASTEXITCODE -ne 0) { throw "Economy fixture failed; retained for diagnosis at $scratch. Reproduce with this script." }
if ($VerifyRegressionSensitivity) {
    $changed = 0
    $oldMethods = foreach ($method in $methods) {
        if ($method.Contains('if (_nativeSoulRendDispatch)')) {
            $changed++
            $method.Replace('if (_nativeSoulRendDispatch)', 'if (_lightCastActive || _heavyCastActive)')
        }
        else { $method }
    }
    if ($changed -ne 4) { throw 'Expected exactly four native interception hooks for the regression sensitivity check.' }
    [IO.File]::WriteAllText($generated, $harness.Replace('/* PRODUCTION METHODS */', ($oldMethods -join "`n")))
    & dotnet $compiler /nologo /noconfig /nostdlib /langversion:7.3 /target:exe "/out:$output" "/r:$references\mscorlib.dll" "/r:$references\System.dll" "/r:$references\System.Core.dll" $generated
    if ($LASTEXITCODE -ne 0) { throw "Regression sensitivity fixture did not compile; retained at $scratch." }
    $oldResult = & $output
    if ($LASTEXITCODE -eq 0 -or $oldResult -notcontains 'ordinary activity during charge must not consume the pending cast') {
        throw "Old charge-wide behavior did not fail for the intended regression; retained at $scratch. Output: $oldResult"
    }
    $global:LASTEXITCODE = 0
    Write-Output 'Regression sensitivity confirmed: the old charge-wide handling fails the intended pending-cast assertion.'
}
$entries = @((Get-Item -LiteralPath $scratch)) + @(Get-ChildItem -LiteralPath $scratch -Force -Recurse)
if (@($entries | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -ne 0 -or
    !([IO.Path]::GetFullPath($scratch).StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase))) {
    throw "Refusing unsafe fixture cleanup: $scratch"
}
Remove-Item -LiteralPath $scratch -Force -Recurse
Write-Output 'Vanilla summon economy executable regressions passed; native save/load and spell-graph acceptance remain separate.'
