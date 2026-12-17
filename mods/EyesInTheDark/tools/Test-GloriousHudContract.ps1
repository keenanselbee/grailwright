$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$eyesSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\EyesInTheDark.cs") -Raw
$gloriousSource = Get-Content -LiteralPath (
    Join-Path $repoRoot "mods\GloriousUI\src\GloriousUI.cs") -Raw
$meterSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\ThreatMeter.cs") -Raw

foreach ($required in @(
    "public static class EyesInTheDarkHudApi",
    "ContractVersion",
    "RequestBelowVanillaBars(",
    '"ks.tgfoa.glorious-ui"',
    "_placeMeterBelowResourceBars")) {
    if (!$eyesSource.Contains($required)) {
        throw "Eyes in the Dark is missing HUD ownership contract token: $required"
    }
}

foreach ($required in @(
    "private const float StandaloneMeterBaselineOffsetX = 0.0f;",
    "private const float StandaloneMeterBaselineOffsetY = 0.0f;",
    "if (!_placeMeterBelowResourceBars)",
    "meterOffsetX += StandaloneMeterBaselineOffsetX;",
    "meterOffsetY += StandaloneMeterBaselineOffsetY;")) {
    if (!$eyesSource.Contains($required)) {
        throw "Eyes in the Dark is missing standalone meter-baseline token: $required"
    }
}

foreach ($setting in @("MeterOffsetX", "MeterOffsetY")) {
    if ($eyesSource -notmatch ('"' + $setting + '",\s*0f,')) {
        throw "Eyes in the Dark meter adjustment no longer defaults to zero: $setting"
    }
}

if ($eyesSource -notmatch '"AdjustSummonUiForThreatMeter",\s*true,') {
    throw "Eyes in the Dark summon UI adjustment no longer defaults to enabled."
}

if (!$eyesSource.Contains('private const float DefaultSummonUiExtraOffsetY = -10f;') -or
    $eyesSource -notmatch '"SummonUiExtraOffsetY",\s*DefaultSummonUiExtraOffsetY,') {
    throw "Eyes in the Dark summon UI fine-tuning offset no longer defaults to -10."
}

foreach ($required in @(
    '_adjustSummonUiForThreatMeter == null',
    '|| _adjustSummonUiForThreatMeter.Value',
    'ValueOrDefault(',
    '_summonUiExtraOffsetY,',
    'DefaultSummonUiExtraOffsetY')) {
    if (!$eyesSource.Contains($required)) {
        throw "Eyes in the Dark is missing summon UI configuration wiring: $required"
    }
}

foreach ($required in @(
    '[BepInDependency("ks.tgfoa.eyes-in-the-dark"',
    '"EyesInTheDark.EyesInTheDarkHudApi"',
    '"RequestBelowVanillaBars"',
    "ResolveEyesInTheDarkIntegration();",
    "UpdateEyesInTheDarkPlacementRequest();",
    "ReleaseEyesInTheDarkPlacementRequest();")) {
    if (!$gloriousSource.Contains($required)) {
        throw "Glorious UI is missing Eyes placement-bridge token: $required"
    }
}

foreach ($retired in @(
    '[BepInDependency("kane.tgfoa.wyrd-hunt"',
    '"ShowWyrdHuntScentBar",',
    "ResolveWyrdHuntIntegration();",
    "UpdateWyrdHuntScentBar();",
    "PatchWyrdHuntMeterVisibility();",
    "WyrdHuntHudApi",
    "_wyrdHuntScentBarRoot",
    "TryMirrorWyrdHuntScentBarVisuals(")) {
    if ($gloriousSource.Contains($retired)) {
        throw "Glorious UI still activates retired Wyrd Hunt meter behavior: $retired"
    }
}

foreach ($required in @(
    '"The optional Wyrd Threat meter failed and was disabled; threat and encounters remain active:',
    '"The optional Wyrd boundary presentation failed and was disabled; threat and encounters remain active:',
    '_meter.Release();',
    '_meter = null;',
    '_boundary.Release();',
    '_boundary = null;',
    '_hasParsedBoundaryColor',
    '_parsedBoundaryColorText')) {
    if (!$eyesSource.Contains($required)) {
        throw "Eyes in the Dark is missing optional-presentation hardening token: $required"
    }
}

foreach ($required in @(
    '_lastExactThreatValue',
    'rounded != _lastExactThreatValue')) {
    if (!$meterSource.Contains($required)) {
        throw "Eyes in the Dark meter still lacks its exact-text allocation guard: $required"
    }
}

foreach ($required in @(
    '_heroHud.HeroSummonsParent as RectTransform',
    'bool shouldAdjust = visible',
    '&& !placeBelowResourceBars',
    '&& adjustSummonUiForThreatMeter',
    'ResourceBarRowHeightInSummonParentLocal(',
    'ThreatMeterArtwork.ManaHeight + _artwork.TopGap',
    'summonParent.parent',
    'summonLayoutParent.InverseTransformVector(worldSpacing)',
    'Vector2.up * (rowHeight',
    'Reference1440pOffsetInLocalUnits(',
    'private const float ReferenceScreenHeight = 1440f;',
    'target.GetComponentInParent<Canvas>()',
    'rootCanvas.scaleFactor',
    'Mathf.Max(Screen.height, 1)',
    '/ ReferenceScreenHeight',
    '/ canvasScale',
    'RestoreSummonUiPosition();',
    '_summonBaselinePosition',
    '_lastAppliedSummonPosition',
    'if (_summonParent != null',
    '_summonParent.anchoredPosition = _summonBaselinePosition;',
    '_hasSummonPositionSnapshot = false;')) {
    if (!$meterSource.Contains($required)) {
        throw "Eyes in the Dark is missing summon UI placement contract token: $required"
    }
}

foreach ($removed in @(
    'TryPreserveTextureScrollDirection',
    'GetComponentsInChildren<TextureScroller>(true)',
    '_ownedScrollerMaterials')) {
    if ($meterSource.Contains($removed)) {
        throw "Eyes in the Dark retains ineffective mirrored texture-scroll code: $removed"
    }
}

foreach ($required in @(
    'Shader.PropertyToID("_Speed")',
    '"Shader Graphs/VFX_UI"',
    'PreserveShaderAnimationDirection(',
    'new Material(sourceMaterial)',
    'speed.x = mirrorHorizontally',
    'speed.y = mirrorVertically',
    '_ownedAnimationMaterials.Add(ownedMaterial)',
    '_ownedAnimationMaterials.Clear()')) {
    if (!$meterSource.Contains($required)) {
        throw "Eyes in the Dark is missing mirrored shader-animation correction token: $required"
    }
}

if ($meterSource.Contains('sourceMaterial.SetVector(')) {
    throw "Eyes in the Dark modifies a shared source material while correcting mirrored animation."
}

foreach ($required in @(
    '_artwork.MinimumX + _artwork.MaximumX',
    '_artwork.MaximumX - _artwork.MinimumX',
    'ThreatMeterArtwork.CenterY(_artwork, placeBelowResourceBars)',
    'ThreatMeterArtwork.ManaHeight * ThreatMeterArtwork.HeightScale',
    'CreateMeterImage("Threat Background", _ownedBackgroundSprite)',
    'CreateMeterImage("Threat Glow", _ownedNeutralSprite)',
    'UnityEngine.Object.Destroy(_ownedBackgroundSprite);',
    'UnityEngine.Object.Destroy(_ownedBackgroundTexture);')) {
    if (!$meterSource.Contains($required)) {
        throw "Eyes in the Dark is missing native-shaped meter geometry or owned-artwork lifetime token: $required"
    }
}

Write-Host "Eyes in the Dark ownership and Glorious placement contracts passed."
