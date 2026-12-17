[CmdletBinding()]
param([switch]$RequireUnityAudio, [switch]$BypassStartupReadiness)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw -LiteralPath (Join-Path $modRoot 'src\KillingBlowMastery.cs')

function Get-ProductionBlock([string]$Pattern) {
    $matches = [regex]::Matches($source, $Pattern)
    if ($matches.Count -ne 1) { throw "Expected one production block: $Pattern" }
    $start = $matches[0].Index
    $opening = $source.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $source.Length) {
        if ($source[$position] -eq '{') { $depth++ }
        if ($source[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated production block: $Pattern" }
    return $source.Substring($start, $position - $start)
}

# Compile the current production load, selection, playback, and cleanup methods
# against deterministic native doubles. Unity's audio subsystem is unavailable.
$blocks = @('RewardSoundFile', 'RewardSoundClip', 'RewardSoundSelection') |
    ForEach-Object { Get-ProductionBlock ('private sealed class ' + $_ + '\b') }
foreach ($name in @('IsRewardAudioReady', 'LoadRewardSounds', 'LoadRewardSound', 'CountRewardSoundClips',
        'TryGetFmodRewardSound', 'PickRewardSound', 'PickRewardSoundClip',
        'RememberRewardSoundSelection', 'WasRewardSoundRecentlyPlayed',
        'GetRecentSoundMemory', 'PlayAwardSound', 'TryPlayFmodRewardSound',
        'ReleaseFmodRewardSounds', 'TryGetRewardSfxChannelGroup', 'ReleaseRewardSfxBus')) {
    $block = Get-ProductionBlock ('private [\w<>\[\]]+ ' + $name + '\(')
    if ($BypassStartupReadiness -and $name -eq 'IsRewardAudioReady') {
        $block = 'private bool IsRewardAudioReady() { return !_rewardAudioStopping; }'
    }
    if ($RequireUnityAudio -and $name -eq 'PlayAwardSound') {
        # Model the old Unity-readiness prerequisite in memory. Playback tests
        # must reject it, without changing production source or native settings.
        $block = $block.Replace('if (selection == null)', 'if (selection == null || UnityAudioDisabled)')
    }
    $blocks += $block
}
$pitch = [regex]::Matches($source, 'private float GetRandomPitchMultiplier\(')
if ($pitch.Count -ne 2) { throw 'Expected the two production pitch overloads.' }
$blocks += Get-ProductionBlock 'private float GetRandomPitchMultiplier\(\)'
$blocks += Get-ProductionBlock 'private float GetRandomPitchMultiplier\(\s*float'
$fields = [regex]::Matches($source,
    '(?m)^        private (?:readonly )?[^;\r\n]*(?:_rewardSoundClipsByPool|_fmodSoundsByPath|_rewardSfxBus|_rewardSfxChannelGroup|_rewardOwnsSfxBusLock|_recentRewardSoundPathsByPool|_random =|_lastRewardSoundTime)[^;\r\n]*;') |
    ForEach-Object { $_.Value }
if ($fields.Count -ne 8) { throw "Expected eight production audio fields; found $($fields.Count)." }
$harness = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'RewardAudioHarness.cs')
$code = @"
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using FMODUnity;
using AudioFixture;
using BusGroup = AudioFixture.BusGroup;
using Time = AudioFixture.Time;
namespace KillingBlowMastery {
internal partial class RewardAudioRuntime {
private bool _rewardAudioStopping;
$($fields -join "`n")
$($blocks -join "`n")
}}
$harness
"@
Add-Type -TypeDefinition $code -Language CSharp
[KillingBlowMastery.RewardAudioTests]::Run()
