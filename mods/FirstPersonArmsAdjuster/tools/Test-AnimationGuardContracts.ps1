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

$toggleSettings = @(
    @('EnableAnimationGuards', 'true', 'Enable Animation Guards'),
    @('EnableDodgeGuard', 'true', 'Enable Dodge Guard'),
    @('EnableSheathingGuard', 'true', 'Enable Sheathing Guard'),
    @('EnableBowDrawGuard', 'true', 'Enable Bow Draw Guard'),
    @('UseSharedGuardTarget', 'true', 'Use Shared Guard Target')
)
foreach ($setting in $toggleSettings) {
    $key = [regex]::Escape($setting[0])
    $defaultValue = [regex]::Escape($setting[1])
    $label = [regex]::Escape($setting[2])
    $displaySection = if ($setting[0] -eq 'UseSharedGuardTarget') {
        'Advanced - Guard Tuning'
    } else {
        'Animation Guards'
    }
    if ($source -notmatch ('(?s)"' + $key + '",\s*' + $defaultValue + '.+?DisplaySection = "' + [regex]::Escape($displaySection) + '".+?DisplayName = "' + $label + '"')) {
        throw "Missing animation-guard toggle: $($setting[0])"
    }
}

if ($source -notmatch '(?s)"MitigateHeldMeleeBodyIntrusion",\s*true,.+?DisplaySection = "Animation Guards".+?DisplayName = "Enable Attack Guards"') {
    throw "The established attack guard must remain compatible while appearing in the consolidated guard section."
}
if ($source -notmatch '(?s)"SharedMoveTowardVanillaPercent",\s*50\.0f,.+?AcceptableValueRange<float>\(0\.0f, 100\.0f\).+?DisplayName = "Shared Move Toward Vanilla \(%\)"') {
    throw "The shared animation-guard target must default to the validated 50 percent target with a 0-100 range."
}
if ($source -notmatch '(?s)"BowDrawMaximumOffsetPercent",\s*33\.0f,.+?AcceptableValueRange<float>\(0\.0f, 100\.0f\).+?DisplayName = "Bow Draw Maximum Offset \(%\)"') {
    throw "Bow draw must default to a dynamic 33 percent ceiling based on BowForwardOffset."
}
if ($source -notmatch '(?s)"FinisherMoveTowardVanillaPercent",\s*50\.0f,.+?AcceptableValueRange<float>\(0\.0f, 100\.0f\).+?DisplayName = "Finisher Move Toward Vanilla \(%\)"') {
    throw "Finishers must default to the validated 50 percent move toward vanilla."
}
if ($source -notmatch '(?s)"FinisherShoulderRetraction",\s*0\.50f,.+?AcceptableValueRange<float>\(0\.0f, 1\.0f\).+?DisplayName = "Finisher Shoulder Retraction \(m\)"') {
    throw "Finisher shoulder retraction must default to 0.50 metres with a 1.00 metre maximum."
}
if ($source -notmatch '(?s)"SprintShoulderRetraction",\s*0\.12f,.+?AcceptableValueRange<float>\(0\.0f, 1\.0f\).+?DisplayName = "Sprint Shoulder Retraction \(m\)"') {
    throw "Sprint shoulder retraction must default to 0.12 metres with the requested timed transition."
}
if ($source -notmatch '(?s)"HideTorsoRendererDuringFinishers",\s*true,.+?DisplayName = "Hide Torso Renderer During Finishers"') {
    throw "Finisher torso-renderer hiding must use the validated enabled default."
}

foreach ($fragment in @(
    'IsAnimationGuardEnabled(',
    '_mitigateHeldMeleeBodyIntrusion);',
    '_enableDodgeGuard)',
    '_enableSheathingGuard)',
    '_enableBowDrawGuard)',
    'TryGetSharedAnimationGuardStrength(',
    'IsExpandedMeleeAttackActive(hero)',
    'HeroStateType.LightAttackInitial',
    'HeroStateType.LightAttackSecond',
    'HeroStateType.HeavyAttackEndAlternate',
    'strongestMoveTowardVanilla = Mathf.Max(',
    'sprintAttackRetainedScale = 1.0f',
    'sheathingRetainedScale = 1.0f',
    'heldCorrection = Vector3.zero;',
    '* sprintAttackRetainedScale',
    '* sheathingRetainedScale'
)) {
    if (-not $source.Contains($fragment)) {
        throw "Missing shared animation-guard behavior: $fragment"
    }
}

if ($source -notmatch 'KillingBlowMasteryExecutionVisualApiTypeName[\s\S]*?GetRawConstantValue\(\),\s*2\)[\s\S]*?tryGetStateMethod == null') {
    throw "First Person Arms Adjuster does not require Killing Blow Mastery execution-visual API v2."
}

foreach ($meleeGuardMethodName in @(
    'IsHeldMeleeAttackActive',
    'IsExpandedMeleeAttackActive'
)) {
    $meleeGuardMethod = [regex]::Match(
        $source,
        ('(?s)private static bool ' + $meleeGuardMethodName + '\(Hero hero\).+?\n        \}\n\n        private static bool'))
    if (-not $meleeGuardMethod.Success -or
        -not $meleeGuardMethod.Value.Contains(
            'HasMeleeGuardEligibleItem(melee)')) {
        throw "$meleeGuardMethodName must reject stale attack states owned by non-melee items."
    }
}

$meleeItemGuard = [regex]::Match(
    $source,
    '(?s)private static bool HasMeleeGuardEligibleItem\(MeleeFSM melee\).+?\n        \}\n\n        private static bool IsExpandedMeleeAttackState')
if (-not $meleeItemGuard.Success) {
    throw "Missing per-FSM melee item ownership guard."
}
foreach ($excludedType in @(
    'EquipmentType.Magic',
    'EquipmentType.MagicTwoHanded',
    'EquipmentType.Bow'
)) {
    if (-not $meleeItemGuard.Value.Contains($excludedType)) {
        throw "The melee item ownership guard must exclude $excludedType."
    }
}

foreach ($fragment in @(
    'KillingBlowMastery.ExecutionVisualApi',
    'UpdateFinisherGuardBlend();',
    '_finisherMoveTowardVanillaPercent.Value',
    '_finisherShoulderRetraction.Value',
    'float dodgeShoulderRetraction =',
    'float finisherShoulderRetraction =',
    'fsm.CurrentStateType == HeroStateType.Finisher',
    'fsm.IsLayerActive',
    'FinisherPostDeathTimeoutSeconds = 4.0f',
    'FinisherStartTimeoutSeconds = 8.0f',
    'FinisherGuardBlendOutSeconds = 0.50f',
    'FinisherPreExitLeadSeconds = 0.50f',
    'bool nativeFinisherActive = guardsEnabled',
    'hero.MovementSystem is FinisherMovement',
    'BeginFinisherSession(',
    'EndFinisherSession(',
    'bool active = _finisherSessionTracked;'
)) {
    if (-not $source.Contains($fragment)) {
        throw "Missing native/Killing Blow Mastery finisher-guard behavior: $fragment"
    }
}

if ($source -notmatch '_finisherGuardBlend\s*\*\s*finisherMoveTowardVanillaStrength') {
    throw "The finisher guard does not apply its configurable move-toward-vanilla target."
}
if ($source -notmatch '(?s)_currentShoulderRetractionMeters\s*=\s*Mathf\.Max\(.+?dodgeShoulderRetraction.+?finisherShoulderRetraction.+?sprintShoulderRetraction') {
    throw "Sprint, finisher, and dodge shoulder retraction do not compose by strongest correction."
}

$finisherUpdateMethod = [regex]::Match(
    $source,
    '(?s)private void UpdateFinisherGuardBlend\(.+?\n        \}\n\n        private void ReportFinisherGuardDecision')
if (-not $finisherUpdateMethod.Success -or
    $finisherUpdateMethod.Value -notmatch '(?s)bool finisherMovementStarted = finisherMovementActive.+?!_finisherMovementActiveLastFrame;' -or
    $finisherUpdateMethod.Value -notmatch '(?s)bool newKillingBlowMasterySequence =.+?sequence != _finisherGuardSequence;' -or
    $finisherUpdateMethod.Value -notmatch '(?s)newKillingBlowMasterySequence.+?_finisherSignalsSuppressedUntilClear.+?finisherMovementStarted' -or
    $finisherUpdateMethod.Value -notmatch '(?s)if \(targetDeathConfirmed.+?_finisherTargetDeathObservedAt =\s*Time\.unscaledTime;' -or
    $finisherUpdateMethod.Value -notmatch '(?s)bool postDeathTimedOut = _finisherSessionTracked.+?>= FinisherPostDeathTimeoutSeconds;' -or
    $finisherUpdateMethod.Value -notmatch '(?s)bool startTimedOut = _finisherSessionTracked.+?>= FinisherStartTimeoutSeconds;' -or
    $finisherUpdateMethod.Value -notmatch '(?s)TryGetActiveFinisherRemainingDuration\(.+?_finisherPreExitBlendStarted = true;' -or
    $finisherUpdateMethod.Value -notmatch '(?s)float target = active && !_finisherPreExitBlendStarted.+?\? 1\.0f.+?: 0\.0f;' -or
    $finisherUpdateMethod.Value -notmatch '(?s)_finisherMovementObserved\s*&& !finisherMovementActive.+?endReason = "FinisherMovement ended";' -or
    $finisherUpdateMethod.Value -notmatch '(?s)!_finisherMovementObserved.+?_finisherNativeStateObserved.+?!nativeFinisherActive.+?!killingBlowMasteryActive.+?endReason = "native Finisher signal ended";' -or
    $finisherUpdateMethod.Value -notmatch '(?s)!_finisherMovementObserved.+?!_finisherNativeStateObserved.+?!killingBlowMasteryActive.+?endReason = "KBM-only lifecycle completed";' -or
    $finisherUpdateMethod.Value -notmatch 'bool active = _finisherSessionTracked;') {
    throw "Finisher sessions must prefer hero movement completion, recover signal-only sessions, suppress stale signals, and retain bounded safety timeouts."
}

$finisherRemainingDurationMethod = [regex]::Match(
    $source,
    '(?s)private static bool TryGetActiveFinisherRemainingDuration\(.+?\n        \}\n\n        private bool')
foreach ($fragment in @(
    'fsm.CurrentStateType != HeroStateType.Finisher',
    'fsm.CurrentAnimatorState.CurrentState',
    '!currentState.IsValid',
    '!currentState.IsPlaying',
    'currentState.RemainingDuration',
    '/ Time.timeScale',
    'candidate <= 0.0f',
    'float.IsNaN(candidate)',
    'float.IsInfinity(candidate)'
)) {
    if (-not $finisherRemainingDurationMethod.Success -or
        -not $finisherRemainingDurationMethod.Value.Contains($fragment)) {
        throw "Early finisher restoration must reject stale animation timing: $fragment"
    }
}

$finisherDiagnosticMethod = [regex]::Match(
    $source,
    '(?s)private void ReportFinisherGuardDecision\(.+?\n        \}\n\n        private static bool IsNativeFinisherStateActive')
foreach ($fragment in @(
    '_finisherGuardDiagnosticSignature',
    'string.Equals(',
    'Finisher guard decision: sequence=',
    ', native=',
    ', kbm=',
    ', movement=',
    ', targetDeath=',
    ', session=',
    ', suppressed=',
    ', deathLatched=',
    ', nativeObserved=',
    ', movementObserved=',
    ', postDeathTimedOut=',
    ', startTimedOut=',
    ', endReason=',
    ', active='
)) {
    if (-not $finisherDiagnosticMethod.Success -or
        -not $finisherDiagnosticMethod.Value.Contains($fragment)) {
        throw "Missing transition-only finisher decision diagnostic: $fragment"
    }
}
if ($source -notmatch '(?s)private void ClearSceneCaches\(\).+?_finisherSessionTracked = false;.+?_finisherSignalsSuppressedUntilClear = false;.+?_finisherMovementObserved = false;.+?_finisherMovementActiveLastFrame = false;.+?_finisherSessionStartedAt = float\.NegativeInfinity;.+?_finisherTargetDeathObservedAt = float\.NegativeInfinity;.+?_finisherGuardDiagnosticSignature = null;') {
    throw "Finisher decision diagnostics must reset with scene-owned guard state."
}

if ($source -match 'HeroStateType\.Finisher[\s\S]*?IsExpandedMeleeAttackState') {
    throw "Finisher guarding must remain independent from ordinary melee-state coverage."
}

$nativeFinisherMethod = [regex]::Match(
    $source,
    '(?s)private static bool IsNativeFinisherStateActive\(Hero hero\).+?\n        \}\n\n        private bool')
if (-not $nativeFinisherMethod.Success -or
    $nativeFinisherMethod.Value -notmatch 'fsm != null\s*&& fsm\.IsLayerActive\s*&& fsm\.CurrentStateType == HeroStateType\.Finisher' -or
    $nativeFinisherMethod.Value.Contains('TimeElapsedNormalized') -or
    $nativeFinisherMethod.Value.Contains('CurrentStateToEnterType')) {
    throw "Native finisher detection must remain a raw active-state fallback and must not trust stale pending or non-advancing normalized animation state."
}

foreach ($key in @(
    'EnableAnimationGuards',
    'EnableDodgeGuard',
    'EnableSheathingGuard',
    'EnableBowDrawGuard',
    'BowDrawMaximumOffsetPercent',
    'SprintShoulderRetraction',
    'UseSharedGuardTarget',
    'SharedMoveTowardVanillaPercent'
)) {
    if ($source -notmatch ('(?s)TryGetCustomizedValue\(.+?"Advanced - Animation Guards",\s*"' + [regex]::Escape($key) + '"')) {
        throw "Animation-guard setting must participate in typed config preservation: $key"
    }
}

foreach ($key in @(
    'FinisherMoveTowardVanillaPercent',
    'FinisherShoulderRetraction',
    'HideTorsoRendererDuringFinishers'
)) {
    if ($source -notmatch ('(?s)TryGetCustomizedValue\(.+?"Finishers",\s*"' + [regex]::Escape($key) + '"')) {
        throw "Finisher setting must participate in typed config preservation: $key"
    }
}

if ($source.Contains('IsUsingTwoHandedMeleeGrip')) {
    throw "Sheathing coverage must no longer be restricted to active two-handed melee grips."
}

$sheathingMethod = [regex]::Match(
    $source,
    '(?s)private static bool TryGetSheathingOffsetBlend\(.+?\n        \}\n\n        private static bool IsSheathingState')
if (-not $sheathingMethod.Success) {
    throw "Missing sheathing offset guard."
}
if ($sheathingMethod.Value -notmatch 'if \(fsm == null \|\| !fsm\.IsLayerActive\)') {
    throw "Inactive animator FSM layers must not keep the sheathing offset guard active."
}
foreach ($diagnosticContract in @(
    'out string sourceSummary',
    'fsm.GetType().FullName',
    'fsm.LayerType',
    'currentState',
    'targetState',
    'normalizedTime',
    'retainedBlend')) {
    if ($sheathingMethod.Value.IndexOf(
            $diagnosticContract,
            [StringComparison]::Ordinal) -lt 0) {
        throw "Missing sheathing-source diagnostic contract: $diagnosticContract"
    }
}

foreach ($diagnosticContract in @(
    'Sheathing guard source changed:',
    'Animation guard offset diagnostic:',
    'configuredLocal=',
    'effectiveLocal=',
    '_sheathingOffsetBlend')) {
    if ($source.IndexOf(
            $diagnosticContract,
            [StringComparison]::Ordinal) -lt 0) {
        throw "Missing animation-guard offset diagnostic contract: $diagnosticContract"
    }
}

foreach ($key in @(
    'MitigateHeldMeleeBodyIntrusion',
    'HeldMeleeOffsetScale',
    'HeldMeleeExtraForwardOffset',
    'HeldMeleeExtraVerticalOffset'
)) {
    if ($source -notmatch ('(?s)Config\.Bind\(\s*"Advanced - Animation Guards",\s*"' + $key + '"')) {
        throw "Animation-guard raw config must be consolidated: $key"
    }
}

if ($source.Contains('Advanced - Melee Guards') -or
    $source.Contains('Advanced - Dodge Guard') -or
    $source.Contains('DodgeMoveTowardVanillaPercent')) {
    throw "Retired split animation-guard sections or dodge offset controls remain."
}

if ($source -notmatch 'private const int ConfigSchemaVersion = 23;') {
    throw "The new validated finisher defaults must advance the schema to 23."
}

Write-Host "First Person Arms Adjuster animation-guard contracts passed."
