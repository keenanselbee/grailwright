$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$runtime = Get-Content -LiteralPath (
    Join-Path $modRoot "src\SlideAudioRuntime.cs") -Raw
$route = Get-Content -LiteralPath (
    Join-Path $modRoot "src\SlideSfxRoute.cs") -Raw

foreach ($required in @(
    'private const float InitializationRetrySeconds = 0.25f;',
    'private readonly SlideSfxRoute _sfxRoute = new SlideSfxRoute();',
    'private bool TryResolveSfxChannelGroup()',
    'if (!TryResolveSfxChannelGroup())',
    '_nextRouteAttemptAt = ready ? 0f : Time.unscaledTime + InitializationRetrySeconds;',
    'slide audio is waiting and will keep retrying.')) {
    if (!$runtime.Contains($required)) {
        throw "Better Movement slide-audio routing is missing: $required"
    }
}

foreach ($required in @(
    'internal sealed class SlideSfxRoute : IDisposable',
    'RESULT lockResult = bus.lockChannelGroup();',
    'RESULT.ERR_ALREADY_LOCKED',
    'bus.getChannelGroup(out current)',
    'current.getVolume(out volume)',
    'private bool _ownsLock;')) {
    if (!$route.Contains($required)) {
        throw "Better Movement slide SFX route is missing: $required"
    }
}

foreach ($forbidden in @(
    'getMasterChannelGroup(')) {
    if ($runtime.Contains($forbidden) -or $route.Contains($forbidden)) {
        throw "Better Movement slide audio must remain retryable and SFX-only: $forbidden"
    }
}

foreach ($forbidden in @('flushCommands(', 'CoreSystem.update(')) {
    if ($route.Contains($forbidden)) {
        throw "Better Movement slide SFX route must not block waiting for FMOD: $forbidden"
    }
}

$resolveIndex = $runtime.IndexOf('if (!TryResolveSfxChannelGroup())')
$loadIndex = $runtime.IndexOf('LoadSurfaceAudio();')
$initializedIndex = $runtime.IndexOf('_initialized = true;')
if ($resolveIndex -lt 0 -or $loadIndex -le $resolveIndex -or $initializedIndex -le $loadIndex) {
    throw "Better Movement must resolve SFX before loading audio and marking initialization complete."
}

$lockIndex = $route.IndexOf('bus.lockChannelGroup()', [StringComparison]::Ordinal)
$groupIndex = $route.IndexOf('bus.getChannelGroup(out current)', [StringComparison]::Ordinal)
if ($lockIndex -lt 0 -or $groupIndex -le $lockIndex) {
    throw 'Better Movement must lock the SFX bus before obtaining its channel group.'
}

$methodIndex = $runtime.IndexOf('private bool TryPlaySound(', [StringComparison]::Ordinal)
$playIndex = $runtime.IndexOf('RuntimeManager.CoreSystem.playSound(', [StringComparison]::Ordinal)
$routeValidationIndex = $runtime.IndexOf('if (!TryResolveSfxChannelGroup())', $methodIndex, [StringComparison]::Ordinal)
if ($methodIndex -lt 0 -or $playIndex -lt 0 -or $routeValidationIndex -le $methodIndex -or $routeValidationIndex -ge $playIndex) {
    throw 'Better Movement must validate the SFX route before CoreSystem.playSound.'
}

Write-Host "Better Movement lock-first retryable SFX-only slide-audio routing contract passed."
