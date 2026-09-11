$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (
    Join-Path $modRoot "src\MainMenuMusic.cs") -Raw
$readme = Get-Content -LiteralPath (Join-Path $modRoot "README.txt") -Raw
$nexus = Get-Content -LiteralPath (
    Join-Path $modRoot "nexus-full-desc.txt") -Raw

foreach ($required in @(
    'private const string MusicBusPath = "bus:/MUSIC";',
    'FMOD.GUID.Parse("f18e7580-428d-4dbd-b752-449d06c34bb7")',
    'RuntimeManager.StudioSystem.getBusByID(',
    'RuntimeManager.StudioSystem.getBus(',
    'musicBus.lockChannelGroup()',
    'RESULT.ERR_ALREADY_LOCKED',
    'private bool _ownsMusicBusLock;',
    'musicBus.getChannelGroup(out musicChannelGroup)',
    'RuntimeManager.CoreSystem.playSound(',
    'RetryApplyIfNeeded(',
    'allReady && IsLayerSetPlaying(_layers)',
    'ReleaseMusicBus();')) {
    if (!$source.Contains($required)) {
        throw "Main Menu Music mixer routing is missing: $required"
    }
}

if ($source.Contains('getMasterChannelGroup(')) {
    throw "Main Menu Music must not bypass the game's Music mixer through the Core master channel group."
}
if ($source.IndexOf('musicBus.getChannelGroup(', [StringComparison]::Ordinal) -gt
    $source.IndexOf('musicBus.lockChannelGroup()', [StringComparison]::Ordinal)) {
    throw "Main Menu Music must reuse an available Music group before attempting to lock the bus."
}
if ($source -notmatch '(?s)private IEnumerator RetryApply\(.+?EnsureCustomMusicPlaying\(false\);.+?if \(allReady && IsLayerSetPlaying\(_layers\)\)') {
    throw "Main Menu Music must keep retrying while its Music mixer route is not ready."
}

foreach ($document in @($readme, $nexus)) {
    if ($document -notmatch 'Master and\s+Music volume controls') {
        throw "Main Menu Music documentation must describe Master and Music mixer control."
    }
}

$audioFiles = @(
    Get-ChildItem -LiteralPath (Join-Path $modRoot "audio") -File |
        Where-Object { $_.Extension -eq ".ksaudio" })
$customFile = Join-Path $modRoot "main_menu_music.wav"
if ($audioFiles.Count -ne 3 -or !(Test-Path -LiteralPath $customFile -PathType Leaf)) {
    throw "Expected three layered .ksaudio files and the custom main_menu_music.wav file."
}

Write-Host "Main Menu Music GUID-first Music-bus routing contract passed: 4 replacement audio files."
