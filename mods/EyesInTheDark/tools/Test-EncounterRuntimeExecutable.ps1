[CmdletBinding()]
param(
    [string]$GameRoot
)

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$gameRoot = if (![string]::IsNullOrWhiteSpace($GameRoot)) {
    $GameRoot
} elseif (![string]::IsNullOrWhiteSpace($env:TAINTED_GRAIL_FOA_DIR)) {
    $env:TAINTED_GRAIL_FOA_DIR
} else {
    'G:\Steam\steamapps\common\Tainted Grail FoA'
}
$core = Join-Path $gameRoot 'BepInEx\core'
$harmony = Join-Path $core '0Harmony.dll'
$framework = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$sdk = & 'C:\Program Files\dotnet\dotnet.exe' --list-sdks | ForEach-Object { if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)') { [Version]$Matches[1] } } | Sort-Object -Descending | Select-Object -First 1
if ($null -eq $sdk) { throw 'No .NET SDK was found for the executable fixture.' }
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
foreach ($path in @($harmony, $framework, $compiler)) { if (!(Test-Path -LiteralPath $path)) { throw "Required real-Harmony harness input is unavailable: $path" } }
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('encounter-runtime-harness-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing scratch path outside repository .codex-temp.' }
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
 $out = Join-Path $scratch 'EncounterRuntimeHarness.exe'
 $sasRoot = Join-Path $repoRoot 'mods\SoulAndService'
 $args = @(
  $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
  "/out:$out", "/r:$framework\mscorlib.dll", "/r:$framework\System.dll",
  "/r:$framework\System.Core.dll", "/r:$harmony",
  (Join-Path $PSScriptRoot 'EncounterRuntimeHarness\NativeTestDoubles.cs'),
  (Join-Path $modRoot 'src\TransientEncounterRuntime.cs'),
  (Join-Path $modRoot 'src\EncounterDepartureRuntime.cs'),
  (Join-Path $modRoot 'src\SummonOwnership.cs'),
  (Join-Path $modRoot 'src\GuardAwarenessCoordinator.cs'),
  (Join-Path $modRoot 'src\BorrowedHeroRuntime.cs'),
  (Join-Path $modRoot 'src\EncounterInterop.cs'),
  (Join-Path $sasRoot 'src\TransientServantSaveRuntime.cs'),
  (Join-Path $sasRoot 'src\EyesEncounterCompatibility.cs'),
  (Join-Path $PSScriptRoot 'EncounterRuntimeHarness\Program.cs')
 )
 & 'C:\Program Files\dotnet\dotnet.exe' @args; if($LASTEXITCODE -ne 0){throw 'Encounter runtime fixture compilation failed.'}
 Copy-Item (Join-Path $core '*.dll') $scratch -Force
 $env:EITD_HARNESS_REPO = $repoRoot
 & $out; if($LASTEXITCODE -ne 0){throw 'Encounter runtime executable regressions failed.'}
} finally { if((Test-Path -LiteralPath $scratch) -and $scratch.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase)){Remove-Item -LiteralPath $scratch -Force -Recurse -ErrorAction SilentlyContinue} }
Write-Host 'Encounter runtime fixture passed with real Harmony patches; it does not replace native-game/save-load tests.'
