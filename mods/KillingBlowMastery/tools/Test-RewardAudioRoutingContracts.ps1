[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw -LiteralPath (Join-Path $modRoot "src\KillingBlowMastery.cs")

foreach ($required in @(
    'BusGroup.SFX.TryGetBus(out sfxBus)',
    'sfxBus.lockChannelGroup()',
    'FMOD.RESULT.ERR_ALREADY_LOCKED',
    'private bool _rewardOwnsSfxBusLock;',
    'sfxBus.getChannelGroup(',
    'RuntimeManager.CoreSystem.playSound(sound, channelGroup, true, out channel)',
    'private bool TryGetRewardSfxChannelGroup(',
    'private void ReleaseRewardSfxBus()',
    '_rewardSfxBus.unlockChannelGroup()',
    'ReleaseRewardSfxBus();',
    'Skipped reward sound because the game''s FMOD SFX bus was unavailable.')) {
    if ($source.IndexOf($required, [StringComparison]::Ordinal) -lt 0) {
        throw "Missing reward SFX routing contract: $required"
    }
}

foreach ($forbidden in @('getMasterChannelGroup(', 'AudioSource', 'PlayUnityRewardSound', 'EnsureRewardAudioSource')) {
    if ($source.IndexOf($forbidden, [StringComparison]::Ordinal) -ge 0) {
        throw "Reward audio must not bypass the game SFX bus: $forbidden"
    }
}

if ($source.IndexOf('sfxBus.getChannelGroup(', [StringComparison]::Ordinal) -gt
    $source.IndexOf('sfxBus.lockChannelGroup()', [StringComparison]::Ordinal)) {
    throw 'Reward audio must reuse an available SFX group before attempting to lock the bus.'
}

if ($source -notmatch '(?s)private void OnDestroy\(\)\s*\{\s*_rewardAudioStopping = true;.*?ReleaseFmodRewardSounds\(\);') {
    throw 'Shutdown must cancel pending audio work before releasing native sounds.'
}

Write-Output 'Killing Blow Mastery reward audio routing and shutdown contracts passed.'
