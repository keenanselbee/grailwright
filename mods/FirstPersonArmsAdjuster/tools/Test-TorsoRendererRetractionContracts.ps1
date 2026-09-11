[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $modRoot "src\FirstPersonArmsAdjuster.cs"
if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
    throw "Missing source file: $sourcePath"
}

$source = Get-Content -LiteralPath $sourcePath -Raw

if ($source.Contains('RendererIsolationTarget') -or
    $source.Contains('Renderer Isolation Target')) {
    throw "The completed renderer-isolation selector must not remain in runtime source."
}

if ($source -notmatch '(?s)"TorsoRendererRetractionPercent",\s*50\.0f,.+?AcceptableValueRange<float>\(0\.0f, 400\.0f\).+?DisplaySection = "Advanced - Armor Retraction".+?DisplayName = "Torso Renderer Retraction \(%\)"') {
    throw "Torso renderer retraction must expose a live 0-400 percent control defaulting to the validated 50 percent."
}

if ($source -notmatch '(?s)TryGetCustomizedValue\(.+?"Advanced - Retraction Profile",\s*"TorsoRendererRetractionPercent"' -or
    $source -notmatch '(?s)RestorePreservedFloat\(\s*_hasPendingTorsoRendererRetractionPercent,\s*_torsoRendererRetractionPercent' -or
    $source -notmatch '_hasPendingTorsoRendererRetractionPercent = false;') {
    throw "Torso renderer retraction must participate in typed config preservation and cleanup."
}

$findMethod = [regex]::Match(
    $source,
    '(?s)private static KandraRenderer FindTorsoRenderer\(.+?^        }',
    [System.Text.RegularExpressions.RegexOptions]::Multiline
).Value
if ($findMethod -notmatch 'mesh\.name\.IndexOf' -or
    $findMethod -notmatch 'material\.name\.IndexOf' -or
    $findMethod -notmatch '"Torso"' -or
    $findMethod -notmatch 'clothOrdinal == 2' -or
    $findMethod -notmatch 'return cloth2Fallback;') {
    throw "Torso ownership must prefer semantic mesh/material matching and retain Cloth2 as the compatibility fallback."
}

foreach ($fragment in @(
    'UpdateTorsoRendererRetractionRig();',
    'target.enabled = false;',
    'KandraRendererManager.IsInvalidId(',
    'rigObject.SetActive(false);',
    'rigObject.AddComponent<KandraRig>()',
    '(Transform[])originalRig.bones.Clone()',
    '(ushort[])originalRig.boneParents.Clone()',
    '(FixedString64Bytes[])originalRig.boneNames.Clone()',
    'rigObject.SetActive(true);',
    'renderer.rendererData.rig = dedicatedRig;',
    'RendererRetraction = rendererRetraction',
    'Translations = translations',
    'renderer == _torsoRetractionRenderer',
    'torsoRendererBones=',
    'torsoRendererMatched='
)) {
    if (-not $source.Contains($fragment)) {
        throw "Missing torso-renderer retraction contract: $fragment"
    }
}

if ([regex]::Matches($source, 'new OffsetKandraBonesJob').Count -ne 1) {
    throw "Torso renderer retraction must reuse the single existing Kandra bone job."
}
if ($source -match 'AddComponent<KandraRenderer>' -or
    $source -match 'new Camera\(') {
    throw "Torso renderer retraction must not add another renderer or camera."
}

if ($source -notmatch '(?s)"HideTorsoRendererDuringFinishers",\s*true,.+?DisplaySection = "Finishers".+?DisplayName = "Hide Torso Renderer During Finishers"' -or
    $source -notmatch '(?s)TryGetCustomizedValue\(.+?"Finishers",\s*"HideTorsoRendererDuringFinishers"' -or
    $source -notmatch '(?s)TryRestore\(\s*_hideTorsoRendererDuringFinishers,\s*_pendingHideTorsoRendererDuringFinishers') {
    throw "Finisher torso hiding must be enabled by default and participate in typed preservation."
}
if ($source -notmatch '(?s)"FinisherTorsoEmphasisPercent",\s*100\.0f,.+?AcceptableValueRange<float>\(0\.0f, 200\.0f\).+?DisplaySection = "Finishers".+?DisplayName = "Finisher Torso Emphasis \(%\)"' -or
    $source -notmatch '(?s)TryGetCustomizedValue\(.+?"Finishers",\s*"FinisherTorsoEmphasisPercent"' -or
    $source -notmatch '(?s)RestorePreservedFloat\(\s*_hasPendingFinisherTorsoEmphasisPercent,\s*_finisherTorsoEmphasisPercent') {
    throw "Finisher torso emphasis must default to 100 percent and participate in typed preservation."
}

$finisherVisibilityMethod = [regex]::Match(
    $source,
    '(?s)private void UpdateFinisherTorsoRendererVisibility\(.+?^        }',
    [System.Text.RegularExpressions.RegexOptions]::Multiline
).Value
foreach ($fragment in @(
    '_finisherGuardActive',
    '_finisherGuardBlend > 0.001f',
    'RefreshKandraRigs(bodyData);',
    '_torsoRetractionRenderer',
    'FindTorsoRenderer(_cachedKandraRenderers)',
    'target == _pendingTorsoRetractionRenderer',
    '_finisherHiddenTorsoRendererWasEnabled = target.enabled;',
    'target.enabled = false;',
    'RestoreFinisherTorsoRendererVisibility();'
)) {
    if (-not $finisherVisibilityMethod.Contains($fragment)) {
        throw "Missing finisher torso-visibility ownership contract: $fragment"
    }
}
if ($finisherVisibilityMethod -notmatch '(?s)\(_finisherGuardActive\s*\|\| _finisherGuardBlend > 0\.001f\)') {
    throw "Finisher torso hiding must remain owned through the complete offset-restoration blend."
}

$finisherRestoreMethod = [regex]::Match(
    $source,
    '(?s)private void RestoreFinisherTorsoRendererVisibility\(.+?^        }',
    [System.Text.RegularExpressions.RegexOptions]::Multiline
).Value
if ($finisherRestoreMethod -notmatch '(?s)rendererWasEnabled.+?!renderer\.enabled.+?renderer\.enabled = true;' -or
    $source -notmatch '(?s)private void ClearSceneCaches\(\).+?RestoreFinisherTorsoRendererVisibility\(\);.+?CancelPendingTorsoRendererRigSwap\(\);') {
    throw "Finisher torso hiding must restore only FPAA-owned enabled state before scene caches clear."
}

if ($source.Contains('HideTorsoRendererDuringSprint') -or
    $source.Contains('UpdateGuardTorsoRendererVisibility')) {
    throw "Removed sprint torso-hiding configuration or generic visibility ownership remains."
}

foreach ($fragment in @(
    'rig == _torsoRetractionDedicatedRig',
    'useFinisherTorsoProfile',
    '* (1.0f - finisherProfileBlend)',
    'FinisherProfileBlend = useFinisherTorsoProfile',
    'FinisherProfileScale = finisherProfileScale',
    'finisherTorsoProfileBones='
)) {
    if (-not $source.Contains($fragment)) {
        throw "Missing finisher torso-profile ownership contract: $fragment"
    }
}

Write-Host "First Person Arms Adjuster torso-renderer retraction contracts passed."
