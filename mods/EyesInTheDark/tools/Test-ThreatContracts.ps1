$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$source = Get-Content -LiteralPath (Join-Path $modRoot "src\ThreatState.cs") -Raw
$tests = @'
namespace EyesInTheDark
{
    public static class ThreatContractHarness
    {
        public static void Run()
        {
            TestTimescaleInvariantPassiveThreat();
            TestWatcherMultiplierAndRelief();
            TestLoadReconstructionAndGrace();
            TestProtectedAndInteriorDecay();
            TestInteriorExitGraceAndDawnReset();
            TestSuppressedProgressDoesNotCatchUp();
            TestStages();
            TestCorpseDrainThreatScaling();
            TestDiagnosticThreatOverride();
            TestSourceThrottlesAndRepeatProtection();
        }

        private static void TestWatcherMultiplierAndRelief()
        {
            ThreatState state = SeedTenThreat();
            ThreatFrame frame = NightFrame(0.6f, true, false, 1f);
            frame.PassiveGainMultiplier = 2f;
            state.Advance(frame, Tuning());
            EnsureNear(state.Value, 17.5f, 0.001f, "watcher doubles only newly accrued passive threat");
            frame = NightFrame(0.7f, true, false, 1f);
            state.Advance(frame, Tuning());
            EnsureNear(state.Value, 20f, 0.001f, "departure restores ordinary gain without rewriting threat");
            state.Reduce(7f, ThreatChangeCause.StalkerKilled);
            EnsureNear(state.Value, 13f, 0.001f, "early watcher relief is accepted once when requested");
            frame = NightFrame(0.7f, true, true, 30f);
            frame.PassiveGainMultiplier = 2f;
            state.Advance(frame, Tuning());
            EnsureNear(state.Value, 11f, 0.001f, "protection decay is not multiplied");
            state = new ThreatState();
            frame = NightFrame(0.5f, true, false, 1f);
            frame.PassiveGainMultiplier = 2f;
            state.Advance(frame, Tuning());
            EnsureNear(state.Value, 4f, 0.001f, "load reconstruction is not multiplied");
            state.SetDiagnosticOverride(true, 75f);
            state.Reduce(10f, ThreatChangeCause.StalkerKilled);
            EnsureNear(state.Value, 75f, 0.001f, "diagnostic override blocks early relief");
        }

        private static void TestTimescaleInvariantPassiveThreat()
        {
            float atOne = SimulateFullNight(1.0f);
            float atHalf = SimulateFullNight(0.5f);
            float atQuarter = SimulateFullNight(0.25f);
            float atTenth = SimulateFullNight(0.1f);
            EnsureNear(atOne, 25f, 0.01f, "vanilla-timescale passive baseline");
            EnsureNear(atHalf, atOne, 0.01f, "0.5 timescale passive baseline");
            EnsureNear(atQuarter, atOne, 0.01f, "0.25 timescale passive baseline");
            EnsureNear(atTenth, atOne, 0.01f, "0.1 timescale passive baseline");
        }

        private static float SimulateFullNight(float worldTimescale)
        {
            ThreatState state = new ThreatState();
            ThreatTuning tuning = Tuning();
            tuning.LoadReconstructionAtDawn = 0f;
            tuning.GraceSeconds = 0f;
            state.Advance(NightFrame(0f, true, false, 0f), tuning);

            int steps = (int)System.Math.Round(100f / worldTimescale);
            for (int index = 1; index <= steps; index++)
            {
                float progress = (float)index / steps;
                state.Advance(
                    NightFrame(progress, true, false, 0.2f),
                    tuning);
            }
            return state.Value;
        }

        private static void TestLoadReconstructionAndGrace()
        {
            ThreatState state = new ThreatState();
            ThreatUpdateResult result = state.Advance(
                NightFrame(0.5f, true, false, 0.2f),
                Tuning());
            Ensure(result.Cause == ThreatChangeCause.LoadReconstruction, "load should reconstruct threat");
            EnsureNear(state.Value, 4f, 0.001f, "midnight reconstruction");
            EnsureNear(state.GraceRemainingSeconds, 15f, 0.001f, "load grace");
            Ensure(!state.CanAcceptActivity, "activity must be blocked during load grace");

            state.Advance(NightFrame(0.5f, true, false, 15f), Tuning());
            Ensure(state.CanAcceptActivity, "activity should resume after active-time grace");
        }

        private static void TestProtectedAndInteriorDecay()
        {
            ThreatState protectedState = SeedTenThreat();
            protectedState.Advance(NightFrame(0.5f, true, true, 30f), Tuning());
            EnsureNear(protectedState.Value, 10.5f, 0.001f, "protected outdoor decay");
            Ensure(!protectedState.CanAcceptActivity, "protected activity must be rejected");

            ThreatState interiorState = SeedTenThreat();
            interiorState.Advance(NightFrame(0.5f, false, false, 60f), Tuning());
            EnsureNear(interiorState.Value, 11.5f, 0.001f, "interior active-real-time decay");
            Ensure(!interiorState.CanAcceptActivity, "interior activity must be rejected");
        }

        private static ThreatState SeedTenThreat()
        {
            ThreatState state = new ThreatState();
            ThreatTuning tuning = Tuning();
            tuning.LoadReconstructionAtDawn = 0f;
            tuning.GraceSeconds = 0f;
            state.Advance(NightFrame(0f, true, false, 0f), tuning);
            state.Advance(NightFrame(0.5f, true, false, 1f), tuning);
            EnsureNear(state.Value, 12.5f, 0.001f, "seed threat");
            return state;
        }

        private static void TestInteriorExitGraceAndDawnReset()
        {
            ThreatState state = SeedTenThreat();
            state.Advance(NightFrame(0.5f, false, false, 1f), Tuning());
            state.Advance(NightFrame(0.5f, true, false, 1f), Tuning());
            Ensure(state.GraceRemainingSeconds > 13.9f, "leaving an interior should start grace");
            Ensure(!state.CanAcceptActivity, "interior-exit grace should suppress activity");

            ThreatFrame dawn = new ThreatFrame
            {
                IsKnownDaylight = true,
                CanAdvanceActiveTime = true,
                ActiveSeconds = 1f
            };
            ThreatUpdateResult result = state.Advance(dawn, Tuning());
            Ensure(result.Cause == ThreatChangeCause.DawnReset, "dawn reset cause");
            Ensure(state.Value == 0f, "dawn should reset threat");
            Ensure(state.Stage == ThreatStage.Unnoticed, "dawn should reset stage");
            Ensure(state.GraceRemainingSeconds == 0f, "dawn should reset grace");
        }

        private static void TestStages()
        {
            Ensure(ThreatState.GetStage(0f) == ThreatStage.Unnoticed, "zero stage");
            Ensure(ThreatState.GetStage(24.9f) == ThreatStage.Unnoticed, "unnoticed upper bound");
            Ensure(ThreatState.GetStage(25f) == ThreatStage.Watched, "watched lower bound");
            Ensure(ThreatState.GetStage(50f) == ThreatStage.Hunted, "hunted lower bound");
            Ensure(ThreatState.GetStage(75f) == ThreatStage.Marked, "marked lower bound");
            Ensure(ThreatState.GetStage(100f) == ThreatStage.Marked, "marked upper bound");
        }

        private static void TestCorpseDrainThreatScaling()
        {
            EnsureNear(ThreatState.CalculateCorpseDrainThreat(8f, 0f), 4f, 0.001f,
                "zero-quality corpse drain threat");
            EnsureNear(ThreatState.CalculateCorpseDrainThreat(8f, 0.5f), 8f, 0.001f,
                "average-quality corpse drain threat");
            EnsureNear(ThreatState.CalculateCorpseDrainThreat(8f, 1f), 12f, 0.001f,
                "maximum-quality corpse drain threat");
            EnsureNear(ThreatState.CalculateCorpseDrainThreat(8f, -1f), 4f, 0.001f,
                "corpse quality lower clamp");
            EnsureNear(ThreatState.CalculateCorpseDrainThreat(8f, 2f), 12f, 0.001f,
                "corpse quality upper clamp");
            EnsureNear(ThreatState.CalculateCorpseDrainThreat(8f, float.NaN), 0f, 0.001f,
                "invalid corpse quality rejection");
        }

        private static void TestSuppressedProgressDoesNotCatchUp()
        {
            ThreatState state = SeedTenThreat();
            ThreatFrame suppressed = NightFrame(0.5f, true, false, 0f);
            suppressed.IsValidWyrdNight = false;
            suppressed.CanAdvanceActiveTime = false;
            state.Advance(suppressed, Tuning());
            state.Advance(NightFrame(0.8f, true, false, 0.2f), Tuning());
            EnsureNear(state.Value, 12.5f, 0.001f, "transition progress must not add catch-up threat");
        }

        private static void TestDiagnosticThreatOverride()
        {
            ThreatState state = SeedTenThreat();
            ThreatUpdateResult forced = state.SetDiagnosticOverride(true, 72f);
            Ensure(forced.Cause == ThreatChangeCause.DiagnosticOverride,
                "override cause");
            EnsureNear(state.Value, 72f, 0.001f, "forced threat");
            Ensure(state.DiagnosticOverrideActive, "override active state");

            state.Advance(NightFrame(0.8f, true, true, 60f), Tuning());
            EnsureNear(state.Value, 72f, 0.001f,
                "natural gain and decay are suppressed by override");
            state.AddActivity(20f, ThreatChangeCause.Combat);
            state.Reduce(20f, ThreatChangeCause.OfficialHunterKilled);
            EnsureNear(state.Value, 72f, 0.001f,
                "activity and relief are suppressed by override");

            state.SetDiagnosticOverride(true, 1000f);
            EnsureNear(state.Value, 100f, 0.001f, "override upper clamp");
            state.SetDiagnosticOverride(false, 0f);
            Ensure(!state.DiagnosticOverrideActive, "override disabled state");

            ThreatFrame dawn = new ThreatFrame
            {
                IsKnownDaylight = true,
                CanAdvanceActiveTime = true,
                ActiveSeconds = 1f
            };
            state.Advance(dawn, Tuning());
            EnsureNear(state.Value, 0f, 0.001f, "dawn still resets override threat");
        }

        private static void TestSourceThrottlesAndRepeatProtection()
        {
            ThreatActivityLimiter limiter = new ThreatActivityLimiter();
            EnsureNear(limiter.AdvanceMovement(true, 14.9f, 4f),
                4f * 14.9f / 60f, 0.001f,
                "short sustained movement earns proportional credit");
            EnsureNear(limiter.AdvanceMovement(true, 0.1f, 4f),
                4f * 0.1f / 60f, 0.001f,
                "movement remains proportional on each active tick");
            Ensure(limiter.AdvanceMovement(false, 0.1f, 4f) == 0f,
                "stopped movement earns no credit");
            EnsureNear(limiter.AdvanceMovement(true, 10f, 4f),
                4f * 10f / 60f, 0.001f,
                "movement interruption preserves earlier earned credit without a new cliff");

            Ensure(limiter.RecordCombat(1f, "dealt:npc", 10d), "first combat event");
            Ensure(!limiter.RecordCombat(1f, "dealt:npc", 10.05d), "immediate duplicate combat event");
            Ensure(limiter.RecordCombat(1f, "dealt:other", 10.1d), "different combat event");
            Ensure(limiter.FlushCombat(11.49d, 2f, 1.5f) == 0f, "combat should wait for its configured response window");
            EnsureNear(limiter.FlushCombat(11.5d, 2f, 1.5f), 2f, 0.001f, "combat window cap");

            Ensure(limiter.RecordAcquisition(0.75f, "item-a", 20d), "first acquisition");
            Ensure(!limiter.RecordAcquisition(0.75f, "item-a", 21d), "same item cannot farm acquisition threat");
            Ensure(limiter.RecordAcquisition(0.75f, "item-b", 21d), "second unique acquisition");
            Ensure(limiter.RecordAcquisition(0.75f, "item-c", 22d), "third unique acquisition");
            Ensure(limiter.RecordAcquisition(0.75f, "item-d", 23d), "fourth unique acquisition");
            Ensure(limiter.RecordAcquisition(0.75f, "item-e", 24d), "fifth unique acquisition");
            EnsureNear(limiter.FlushAcquisition(25d, 3f), 3f, 0.001f, "bulk acquisition cap");

            Ensure(limiter.RecordWyrdKill("wyrd-a"), "first Wyrd kill");
            Ensure(!limiter.RecordWyrdKill("wyrd-a"), "same Wyrd kill cannot repeat");
            Ensure(limiter.RecordWyrdKill("wyrd-b"), "different Wyrd kill");
        }

        private static ThreatFrame NightFrame(
            float progress,
            bool outdoor,
            bool protectedArea,
            float activeSeconds)
        {
            return new ThreatFrame
            {
                IsKnownDaylight = false,
                IsValidWyrdNight = true,
                IsOutdoor = outdoor,
                IsProtected = protectedArea,
                CanAdvanceActiveTime = true,
                NightProgress = progress,
                PassiveGainMultiplier = 1f,
                ActiveSeconds = activeSeconds
            };
        }

        private static ThreatTuning Tuning()
        {
            return new ThreatTuning
            {
                PassiveThreatPerNight = 25f,
                ProtectedDecayPerMinute = 4f,
                InteriorDecayPerMinute = 1f,
                LoadReconstructionAtDawn = 8f,
                GraceSeconds = 15f
            };
        }

        private static void EnsureNear(float actual, float expected, float tolerance, string message)
        {
            Ensure(System.Math.Abs(actual - expected) <= tolerance, message + ": expected=" + expected + ", actual=" + actual);
        }

        private static void Ensure(bool condition, string message)
        {
            if (!condition)
            {
                throw new System.InvalidOperationException(message);
            }
        }
    }
}
'@

Add-Type -TypeDefinition ($source + [Environment]::NewLine + $tests) -Language CSharp
[EyesInTheDark.ThreatContractHarness]::Run()

$meterSource = Get-Content -LiteralPath (Join-Path $modRoot "src\ThreatMeter.cs") -Raw
if (!$meterSource.Contains("typeof(VCHeroBars)") -or
    !$meterSource.Contains('"barsImage"') -or
    $meterSource.Contains("VCHeroHealthBar") -or
    $meterSource.Contains("VCHeroManaBar") -or
    $meterSource.Contains("VCHeroStaminaBar")) {
    throw "The standalone Wyrd Threat meter must anchor from the combined native resource bars without removed controller types."
}
if (!$meterSource.Contains("_sourceBars.GetWorldCorners(_resourceCorners)") -or
    !$meterSource.Contains("ThreatMeterArtwork.ManaHeight * ThreatMeterArtwork.HeightScale") -or
    !$meterSource.Contains("_artwork.MaximumX - _artwork.MinimumX") -or
    !$meterSource.Contains("ThreatMeterArtwork.HorizontalAlignment") -or
    !$meterSource.Contains("ThreatMeterArtwork.CenterY(_artwork, placeBelowResourceBars)")) {
    throw "The standalone Wyrd Threat meter must use native mana dimensions and occupied resource-row bounds for above/below placement."
}
if (!$meterSource.Contains("TryMirrorVisuals(") -or
    !$meterSource.Contains("mirrorHorizontally ? -1f : 1f") -or
    !$meterSource.Contains("mirrorVertically ? -1f : 1f")) {
    throw "The Wyrd Threat meter must use horizontally and vertically mirrored artwork."
}

$pluginSource = Get-Content -LiteralPath (Join-Path $modRoot "src\EyesInTheDark.cs") -Raw
if (!$pluginSource.Contains("public static class EyesInTheDarkHudApi") -or
    !$pluginSource.Contains("RequestBelowVanillaBars(") -or
    !$pluginSource.Contains("_placeMeterBelowResourceBars")) {
    throw "The versioned Eyes-owned meter placement contract is incomplete."
}
if (!$pluginSource.Contains('PluginName = "Eyes in the Dark";')) {
    throw "The BepInEx and config title must be Eyes in the Dark."
}
foreach ($required in @(
    'ICharacter.Events.OnAttackStart',
    'ICharacter.Events.HitEnvironment',
    '_environmentImpactSeenThisAttack',
    'maximum * 0.5f',
    'CombatResponseSeconds',
    '"environment:" + ModelId(data.Item)')) {
    if (!$pluginSource.Contains($required)) {
        throw "Confirmed environment-impact threat is missing: $required"
    }
}
foreach ($required in @(
    'ICharacter.Events.OnFiredProjectile',
    'ICharacter.Events.CastingEnded',
    'QueueRangedActionThreat(',
    'sourceWeapon.IsMagic',
    '"ranged-action:" + ModelId(item)',
    'maximum * 0.25f')) {
    if (!$pluginSource.Contains($required)) {
        throw "Confirmed ranged or spell-use threat is missing: $required"
    }
}
$attackStart = $pluginSource.IndexOf(
    'private void OnAttackStarted(',
    [StringComparison]::Ordinal)
$environmentHit = $pluginSource.IndexOf(
    'private void OnEnvironmentHit(',
    $attackStart,
    [StringComparison]::Ordinal)
if ($attackStart -lt 0 -or $environmentHit -le $attackStart -or
    $pluginSource.Substring($attackStart, $environmentHit - $attackStart).Contains('RecordCombat(')) {
    throw "Melee attack start must not add threat before a confirmed hit."
}
foreach ($required in @(
    'PurpleThreatMeterColor',
    'OrangeThreatMeterColor',
    'PurpleThreatMeterRedColor',
    'OrangeThreatMeterRedColor',
    'PurpleThreatMeterBrightness',
    'OrangeThreatMeterBrightness',
    'PurpleThreatMeterColorShift',
    'OrangeThreatMeterColorShift',
    'MinimumThreatMeterBrightnessScale',
    'MaximumThreatMeterBrightnessScale',
    'CurrentThreatMeterRedColor()',
    'CurrentThreatMeterColorShift()',
    'DefaultMinimumThreatMeterBrightnessScale = 0.8f;',
    'DefaultMaximumThreatMeterBrightnessScale = 1.2f;',
    'DefaultThreatMeterColorShift = 0.8f;',
    'CurrentThreatMeterBrightness()',
    'ThreatMeterController.DefaultPurpleColorText',
    'ThreatMeterController.DefaultOrangeColorText',
    '"EnableThreatOverride"',
    '"ThreatOverrideValue"',
    'SetDiagnosticOverride(')) {
    if (!$pluginSource.Contains($required)) {
        throw "Configurable threat-meter color is missing: $required"
    }
}
$meterUpdateStart = $pluginSource.IndexOf(
    '_meter.Update(',
    [StringComparison]::Ordinal)
$meterUpdateEnd = $pluginSource.IndexOf(
    'catch (Exception exception)',
    $meterUpdateStart,
    [StringComparison]::Ordinal)
if ($meterUpdateStart -lt 0 -or $meterUpdateEnd -le $meterUpdateStart -or
    $pluginSource.Substring(
        $meterUpdateStart,
        $meterUpdateEnd - $meterUpdateStart).Contains(
            'WyrdVisualResponseEnabled()')) {
    throw "Threat-meter response must not depend on the world visual master toggle."
}
foreach ($required in @(
    'public const string DefaultPurpleColorText = "#1F003F";',
    'public const string DefaultOrangeColorText = "#3F1F00";',
    'public const string DefaultPurpleRedColorText = "#320000";',
    'public const string DefaultOrangeRedColorText = "#320000";',
    'ColorUtility.TryParseHtmlString(',
    'Mathf.Max(0f, brightness)',
    'BrightnessScale = 3.0f;',
    'WyrdVisualMath.ShiftTowardRed(')) {
    if (!$meterSource.Contains($required)) {
        throw "Threat-meter color application is missing: $required"
    }
}
foreach ($required in @(
    '"TG/Canvas/ProgressBar/HeroBars"',
    '"_SampleTexture2D_323d3133fabf499c9a149ff366cd9cb6_Texture_1_Texture2D"',
    '"_SampleTexture2D_1f7956f3552c4197b32cf3b4b75672a3_Texture_1_Texture2D"',
    'nativeMaterial.GetVector("_MPBounds")',
    'CopyNativeTexturePixels(foreground)',
    'CopyNativeTexturePixels(background)',
    'ThreatMeterArtwork.Create(',
    'CreateMeterImage("Threat Background", _ownedBackgroundSprite)',
    'CreateMeterImage("Threat Glow", _ownedNeutralSprite)',
    'CreateMeterImage("Threat Fill", _ownedNeutralSprite)',
    '_bar.type = Image.Type.Filled;',
    '_glow.type = Image.Type.Filled;',
    'image.sprite = sprite;',
    'UnityEngine.Object.Destroy(_ownedNeutralSprite);',
    'UnityEngine.Object.Destroy(_ownedNeutralTexture);',
    'UnityEngine.Object.Destroy(_ownedBackgroundSprite);',
    'UnityEngine.Object.Destroy(_ownedBackgroundTexture);',
    'RenderTexture.active = previousTarget;',
    'GL.sRGBWrite = previousSrgbWrite;',
    'RenderTexture.ReleaseTemporary(temporary);',
    'UnityEngine.Object.Destroy(readable);',
    'AnimatedBarColorId',
    'Color.white')) {
    if (!$meterSource.Contains($required)) {
        throw "Threat-meter owned neutral artwork or cleanup is missing: $required"
    }
}
if ($meterSource.Contains('NeutralBarSpriteName') -or $meterSource.Contains('SetPixel(0, 0, Color.white)')) {
    throw "Threat-meter artwork must not fall back to an unshaped one-pixel rectangle."
}

foreach ($required in @(
    '_bars = new[] { _bar, _glow };',
    'CreateMeterImage("Threat Shimmer", _ownedNeutralSprite)',
    '_animation.type = Image.Type.Filled;',
    '_animation.fillMethod = Image.FillMethod.Horizontal;',
    '_animation.material = material;',
    '_animation.color = new Color(1f, 1f, 1f, 0.35f);',
    '_animation.enabled = hasAnimation;',
    'Color linear = color.linear;',
    'linear.a = 1f;',
    '_ownedAnimationMaterials[index].SetColor(AnimatedBarColorId, linear);',
    'ownedMaterial.SetFloat("_Min", 0f);',
    'UpdateFill(percent, visible);',
    '_bar.fillAmount = visible ? percent : 0f;',
    '_glow.fillAmount = _bar.fillAmount;',
    '_glowDelayRemaining = 0.5f;',
    'Time.unscaledDeltaTime',
    '_glow.fillAmount = Mathf.Max(_bar.fillAmount, _glow.fillAmount);',
    '_animation.fillAmount = _bar.fillAmount;',
    'UnityEngine.Object.Destroy(material);',
    '_ownedAnimationMaterials.Clear();',
    '_animation = null;',
    '_glowDelayRemaining = 0f;')) {
    if (!$meterSource.Contains($required)) {
        throw "Threat-meter stable fill, private shimmer tint, or lifetime tracking is missing: $required"
    }
}
if ($meterSource -match '(?:_bar|_glow|image)\.material\s*=' -or
    $meterSource -match '_animation\.color\s*=\s*(?:color|_appliedColor)' -or
    $meterSource.Contains('ownedMaterial.SetFloat("_Min", 0.5f);')) {
    throw "Threat-meter base fill and glow must use default UI while private shimmer receives hue once."
}

Write-Host "Eyes in the Dark threat, source, timescale, and meter-placement contracts passed."
