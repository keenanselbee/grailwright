[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw -LiteralPath (Join-Path $modRoot "src\BloodMagicExpansion.cs")

foreach ($required in @(
    'BusGroup.SFX.TryGetBus(out sfxBus)',
    'sfxBus.lockChannelGroup()',
    'FMOD.RESULT.ERR_ALREADY_LOCKED',
    'private bool _corpseLeechOwnsSfxBusLock;',
    'sfxBus.getChannelGroup(',
    'RuntimeManager.CoreSystem.playSound(sound, channelGroup, true, out channel)',
    'private bool TryGetCorpseLeechSfxChannelGroup(',
    'private void ReleaseCorpseLeechSfxBus()',
    '_corpseLeechSfxBus.unlockChannelGroup()',
    'ReleaseCorpseLeechSfxBus();')) {
    if ($source.IndexOf($required, [StringComparison]::Ordinal) -lt 0) {
        throw "Missing corpse leech SFX routing contract: $required"
    }
}

if ($source.IndexOf('getMasterChannelGroup(', [StringComparison]::Ordinal) -ge 0) {
    throw 'Corpse leech playback must not use FMOD Core master routing.'
}
if ($source.IndexOf('sfxBus.getChannelGroup(', [StringComparison]::Ordinal) -gt
    $source.IndexOf('sfxBus.lockChannelGroup()', [StringComparison]::Ordinal)) {
    throw 'Corpse leech audio must reuse an available SFX group before attempting to lock the bus.'
}

Write-Output 'Blood Magic Expansion corpse leech audio routing contracts passed.'
