$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src\EyesInTheDark.cs') -Raw
$hunter = Get-Content -LiteralPath (Join-Path $modRoot 'src\FirstHunterRuntime.cs') -Raw
$stalker = Get-Content -LiteralPath (Join-Path $modRoot 'src\AmbientStalkerRuntime.cs') -Raw

# Runtime behavior is covered by the executable departure fixture. These checks
# protect the game-bound orchestration paths that the native doubles omit.
$dawn = [regex]::Match($plugin, '(?s)if \(update.Cause == ThreatChangeCause.DawnReset\)\s*\{(.*?)_pacing.Reset\(\);').Groups[1].Value
if (!$dawn.Contains('_hunterRuntime.RetireAtDawn();') -or !$dawn.Contains('_stalkerRuntime.RetireAtDawn();') -or $dawn.Contains('ResetHuntRuntime(') -or $dawn.Contains('ResolveHunt(')) {
    throw 'Dawn must transfer surviving encounters to safe departure rather than force-discard them.'
}
$advance = [regex]::Match($plugin, '(?s)private void AdvanceHunt\((.*?)private void AdvanceAmbientStalker\(').Groups[1].Value
if ($advance.Contains('|| !_pacing.IsInitialized)') -or !$advance.Contains('_departures.Tick(') -or !$advance.Contains('EncounterLaneBusy = _stalkerRuntime.IsBusy || _departures.IsBusy')) {
    throw 'Departure must tick after dawn resets the budget and continue occupying the encounter lane.'
}
$placement = [regex]::Match($plugin, '(?s)private void RequestOfficialHunterPlacement\((.*?)HunterSelectionResult selection').Groups[1].Value
if (!$placement.Contains('!CanAdmitEncounter(context)') -or !$placement.Contains('_departures.IsBusy')) {
    throw 'All official placement paths, including interrupted rest, must recheck time and surviving ownership.'
}
foreach ($source in @($hunter, $stalker)) {
    if (!$source.Contains('_departures.Track(')) { throw 'Resolved runtimes must retain living companions and descendants.' }
}
$reset = [regex]::Match($plugin, '(?s)private void ResetHuntRuntime\((.*?)private void ObserveContextTransition').Groups[1].Value
if (!$reset.Contains('_departures.Cancel();')) { throw 'Forced load/disable/borrowed lifecycle reset must clean departing actors.' }
Write-Host 'Dawn lifecycle orchestration contracts passed; native combat/navigation acceptance remains separate.'
