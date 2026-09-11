$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (
    Join-Path $modRoot "src\SlideAudioRuntime.cs") -Raw

foreach ($required in @(
    'private const float InitializationRetrySeconds = 0.25f;',
    'private bool TryResolveSfxChannelGroup()',
    'if (!TryResolveSfxChannelGroup())',
    'BusGroup.SFX.TryGetBus(out sfxBus)',
    'sfxBus.getChannelGroup(out sfxGroup)',
    'sfxBus.lockChannelGroup()',
    'RESULT.ERR_ALREADY_LOCKED',
    'private bool _ownsSfxBusLock;',
    '_nextInitializationAttemptAt = now + InitializationRetrySeconds;',
    'slide audio is waiting and will keep retrying.')) {
    if (!$source.Contains($required)) {
        throw "Better Movement slide-audio routing is missing: $required"
    }
}

foreach ($forbidden in @(
    'getMasterChannelGroup(')) {
    if ($source.Contains($forbidden)) {
        throw "Better Movement slide audio must remain retryable and SFX-only: $forbidden"
    }
}

$resolveIndex = $source.IndexOf('if (!TryResolveSfxChannelGroup())')
$loadIndex = $source.IndexOf('LoadSurfaceAudio();')
$initializedIndex = $source.IndexOf('_initialized = true;')
if ($resolveIndex -lt 0 -or $loadIndex -le $resolveIndex -or $initializedIndex -le $loadIndex) {
    throw "Better Movement must resolve SFX before loading audio and marking initialization complete."
}
if ($source.IndexOf('sfxBus.getChannelGroup(out sfxGroup)', [StringComparison]::Ordinal) -gt
    $source.IndexOf('sfxBus.lockChannelGroup()', [StringComparison]::Ordinal)) {
    throw "Better Movement must reuse an available SFX group before attempting to lock the bus."
}

Write-Host "Better Movement retryable SFX-only slide-audio routing contract passed."
