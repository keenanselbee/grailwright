[CmdletBinding()]
param(
    [string] $GameRoot
)

Set-StrictMode -Version Latest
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
$sdk = & 'C:\Program Files\dotnet\dotnet.exe' --list-sdks |
    ForEach-Object {
        if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)') {
            [Version]$Matches[1]
        }
    } |
    Sort-Object -Descending |
    Select-Object -First 1
if ($null -eq $sdk) {
    throw 'No .NET SDK was found for the executable fixture.'
}
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
foreach ($path in @($harmony, $framework, $compiler)) {
    if (!(Test-Path -LiteralPath $path)) {
        throw "Required watcher-runtime harness input is unavailable: $path"
    }
}

$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath(
    (Join-Path $scratchRoot ('watcher-runtime-harness-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd(
    [IO.Path]::DirectorySeparatorChar,
    [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing scratch path outside repository .codex-temp.'
}

New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $out = Join-Path $scratch 'WatcherRuntimeHarness.exe'
    $harness = Join-Path $PSScriptRoot 'WatcherRuntimeHarness'
    $existingHarness = Join-Path $PSScriptRoot 'EncounterRuntimeHarness'
    $baseDoubles = Join-Path $scratch 'EncounterNativeDoubles.cs'
    $baseSource = Get-Content -LiteralPath (
        Join-Path $existingHarness 'NativeTestDoubles.cs') -Raw
    foreach ($type in @(
        'struct Vector3',
        'struct Bounds',
        'class Component',
        'class Transform',
        'class Camera',
        'class Model',
        'class Location',
        'class Template',
        'class VHeroController',
        'class Hero',
        'class NpcElement',
        'class NpcAI')) {
        $baseSource = $baseSource.Replace("public $type", "public partial $type")
    }
    $baseSource = $baseSource.Replace(
        'public static class World',
        'public static partial class World')
    $baseSource = $baseSource.Replace(
        'public static class Mathf',
        'public static partial class Mathf')
    $baseSource = $baseSource.Replace(
        'public class Damage',
        'public partial class Damage')
    $pluginStart = $baseSource.IndexOf(
        '    public sealed partial class EyesInTheDarkPlugin')
    if ($pluginStart -lt 0) {
        throw 'The reusable native doubles no longer contain their plugin fixture.'
    }
    # The watcher fixture provides a purpose-built plugin partial below. Retain
    # the preceding native doubles but remove the unrelated encounter plugin.
    $baseSource = $baseSource.Substring(0, $pluginStart) + "}`r`n"
    [IO.File]::WriteAllText($baseDoubles, $baseSource)
    $args = @(
        $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
        "/out:$out", "/r:$framework\mscorlib.dll", "/r:$framework\System.dll",
        "/r:$framework\System.Core.dll", "/r:$harmony",
        $baseDoubles,
        (Join-Path $harness 'WatcherNativeDoubles.cs'),
        (Join-Path $harness 'WatcherGameplayPluginDoubles.cs'),
        (Join-Path $modRoot 'src\AmbientStalkerDirector.cs'),
        (Join-Path $modRoot 'src\HunterCatalog.cs'),
        (Join-Path $modRoot 'src\ThreatState.cs'),
        (Join-Path $modRoot 'src\TransientEncounterRuntime.cs'),
        (Join-Path $modRoot 'src\EncounterDepartureRuntime.cs'),
        (Join-Path $modRoot 'src\SummonOwnership.cs'),
        (Join-Path $modRoot 'src\AmbientStalkerRuntime.cs'),
        (Join-Path $modRoot 'src\FirstHunterRuntime.cs'),
        (Join-Path $modRoot 'src\WatcherGameplay.cs'),
        (Join-Path $harness 'Program.cs')
    )
    & 'C:\Program Files\dotnet\dotnet.exe' @args
    if ($LASTEXITCODE -ne 0) {
        throw 'Watcher runtime fixture compilation failed.'
    }
    Copy-Item (Join-Path $core '*.dll') $scratch -Force
    & $out
    if ($LASTEXITCODE -ne 0) {
        throw 'Watcher runtime executable regressions failed.'
    }

    $pluginSource = Get-Content -LiteralPath (Join-Path $modRoot 'src\EyesInTheDark.cs') -Raw
    $onKillStart = $pluginSource.IndexOf('        private void OnKill(')
    $onKillEnd = $pluginSource.IndexOf("`n        private ", $onKillStart + 1)
    if ($onKillStart -lt 0 -or $onKillEnd -lt 0) {
        throw 'Could not locate the OnKill orchestration block.'
    }
    $onKill = $pluginSource.Substring($onKillStart, $onKillEnd - $onKillStart)
    $record = $onKill.IndexOf('_activity.RecordWyrdKill(')
    $confirm = $onKill.IndexOf('_stalkerRuntime.ConfirmKilled(')
    $relief = $onKill.IndexOf('ApplyEarlyWatcherKillRelief();')
    $ambientEvents = $onKill.IndexOf('HandleAmbientStalkerRuntimeEvents();')
    $return = $onKill.IndexOf('return;', $ambientEvents)
    if ($record -lt 0 -or $confirm -le $record -or $relief -le $confirm `
        -or $ambientEvents -le $relief -or $return -le $ambientEvents) {
        throw 'Early watcher kill must record once, resolve its exact runtime, apply relief, and return before generic kill handling.'
    }

    $advanceStart = $pluginSource.IndexOf('        private void AdvanceHunt(')
    $advanceEnd = $pluginSource.IndexOf("`n        private ", $advanceStart + 1)
    if ($advanceStart -lt 0 -or $advanceEnd -lt 0) {
        throw 'Could not locate the encounter orchestration block.'
    }
    $advance = $pluginSource.Substring($advanceStart, $advanceEnd - $advanceStart)
    $beforePromotion = $advance.IndexOf('HandleHunterRuntimeEvents(context.SceneName);')
    $promotion = $advance.IndexOf('TryPromoteWatcher(context, transient);')
    $tick = $advance.IndexOf('_hunterRuntime.Tick(')
    $afterTick = $advance.IndexOf('HandleHunterRuntimeEvents(context.SceneName);', $tick)
    if ($beforePromotion -lt 0 -or $promotion -le $beforePromotion -or $tick -le $promotion `
        -or $afterTick -le $tick) {
        throw 'Hunter events must be drained before watcher promotion and after hunter ticking.'
    }

    $watcherGameplay = Get-Content -LiteralPath (Join-Path $modRoot 'src\WatcherGameplay.cs') -Raw
    $admissionStart = $watcherGameplay.IndexOf('delegate')
    $admissionEnd = $watcherGameplay.IndexOf('});', $admissionStart)
    if ($admissionStart -lt 0 -or $admissionEnd -lt 0) {
        throw 'Could not locate the watcher promotion admission callback.'
    }
    $admission = $watcherGameplay.Substring($admissionStart, $admissionEnd - $admissionStart)
    $admit = $admission.IndexOf('CanAdmitEncounter(current)')
    $budget = $admission.IndexOf('_pacing.RemainingBudget >= plan.DangerCost')
    $threshold = $admission.IndexOf('_stalkerRuntime.WantsToLeadHunt(_threat.Value)')
    if ($admit -lt 0 -or $budget -le $admit -or $threshold -le $budget) {
        throw 'Watcher promotion admission must recheck encounter admission, budget, and the full aggression threshold.'
    }
} finally {
    if ((Test-Path -LiteralPath $scratch) -and
        $scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $scratch -Force -Recurse -ErrorAction SilentlyContinue
    }
}

Write-Host 'Watcher runtime fixture passed with native doubles; it does not replace live-game encounter tests.'
