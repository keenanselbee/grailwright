$ErrorActionPreference = "Stop"
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot "src\BloodMagicExpansion.cs") -Raw
$formatter = [regex]::Match(
    $source,
    '(?s)private string FormatBloodEssenceGain\(float award\).+?(?=\r?\n\s*private bool)')
if (!$formatter.Success) { throw 'Missing Blood Essence gain formatter.' }
$harness = @'
using System.Globalization;
using System.Reflection;
public class BloodEssenceFeedbackHarness {
    public float Total;
    public bool ProgressionApi;
    public bool EssenceApi;
    private MethodInfo _deedsOfAvalonRecordBloodMagicProgressionMethod;
    private MethodInfo _deedsOfAvalonRecordBloodMagicEssenceMethod;
    private void ResolveDeedsOfAvalonBridge() {
        _deedsOfAvalonRecordBloodMagicProgressionMethod = ProgressionApi
            ? typeof(object).GetMethod("ToString") : null;
        _deedsOfAvalonRecordBloodMagicEssenceMethod = EssenceApi
            ? typeof(object).GetMethod("ToString") : null;
    }
    private float GetBloodEssence() { return Total; }
    FORMATTER
}
'@
Add-Type -TypeDefinition $harness.Replace('FORMATTER', $formatter.Value.Replace('private string', 'public string'))
$feedback = New-Object BloodEssenceFeedbackHarness
$feedback.Total = 148
if ($feedback.FormatBloodEssenceGain(12) -cne '+12 Blood Essence (148 total)') {
    throw 'Unavailable Deeds integration must show the current total.'
}
$feedback.Total = 160
if ($feedback.FormatBloodEssenceGain(12) -cne '+12 Blood Essence (160 total)') {
    throw 'Each reward must use the latest post-gain total.'
}
foreach ($progressionApi in @($false, $true)) {
    foreach ($essenceApi in @($false, $true)) {
        $feedback.ProgressionApi = $progressionApi
        $feedback.EssenceApi = $essenceApi
        $expected = if ($progressionApi -or $essenceApi) { '+12 Blood Essence' } else { '+12 Blood Essence (160 total)' }
        if ($feedback.FormatBloodEssenceGain(12) -cne $expected) {
            throw 'Either supported Deeds reporting API must suppress the fallback total.'
        }
        foreach ($nonGain in @(0, -12)) {
            if ($feedback.FormatBloodEssenceGain($nonGain) -cne '') {
                throw 'XP-only rewards must not add an Essence segment.'
            }
        }
    }
}
if ($source -notmatch '(?s)TryAwardBloodEssence\(corpseQuality, out essenceReceipt\).*?TryClaimGrailFloatingTextCorpseXp\(.*?essenceReceipt.Award' -or
    !$source.Contains('"+{xp} XP" + essenceSuffix') -or
    !$source.Contains('" XP" + essenceSuffix') -or
    !$source.Contains('string essenceReward = FormatBloodEssenceGain(essenceAwardValue);') -or
    !$source.Contains('"+{xp} XP (Live Drain)"')) {
    throw 'Both corpse XP presentations must use committed Essence feedback while live drain remains XP-only.'
}
Write-Output 'Blood Essence feedback checks passed.'
