namespace SteelAndBone
{
    internal static class CombatBalanceHarness
    {
        internal static void Run()
        {
            TestEliteClamp();
            TestTenacityWeaknessStrength();
            TestNativePartSubtypeResolution();
            TestHumanoidTables();
            TestArmorSkipAndDamping();
            TestWeightedComposition();
            TestFixedMatchups();
            TestCatalog();
        }

        private static void TestEliteClamp()
        {
            SteelAndBonePlugin plugin = NewPlugin(1.0f, 0.50f, 0.20f);
            TargetClassification elite = new TargetClassification { IsEliteClass = true };
            TargetClassification ordinary = new TargetClassification();

            Equal(1.025f, plugin.ApplyEliteRuleClamp(1.05f, elite), "elite preserves a smaller positive tier distinction");
            Equal(1.075f, plugin.ApplyEliteRuleClamp(1.15f, elite), "elite preserves a larger positive tier distinction");
            Equal(1.15f, plugin.ApplyEliteRuleClamp(1.15f, ordinary), "ordinary weakness remains unchanged");

            plugin.SetEliteSettings(true, 0.50f, 0.80f);
            Equal(0.80f, plugin.ApplyEliteRuleClamp(0.50f, elite), "elite resistance uses the configured floor");
            Equal(0.50f, plugin.ApplyEliteRuleClamp(0.50f, ordinary), "resistance floor does not alter ordinary targets");
            plugin.SetEliteSettings(false, 0.50f, 0.80f);
            Equal(1.20f, plugin.ApplyEliteRuleClamp(1.20f, elite), "disabled elite clamp changes no custom weakness");
        }

        private static void TestTenacityWeaknessStrength()
        {
            SteelAndBonePlugin plugin = NewPlugin(1.0f, 0.50f, 0.20f);
            Damage weakSpot = new Damage { WeakSpotHit = true, HasResolvedEffectiveness = true,
                ResolvedEffectiveness = 1.20f, HasNativeEffectiveness = true, NativeEffectiveness = 1.20f };
            Equal(1.00f, plugin.GetTenacityWeaknessStrength(weakSpot), "weak spot has full non-stacking relief");

            Equal(0.00f, plugin.GetTenacityWeaknessStrength(new Damage { HasResolvedEffectiveness = true,
                ResolvedEffectiveness = 1.00f, HasNativeEffectiveness = true, NativeEffectiveness = 1.20f }),
                "resolved neutral result remains authoritative over native weakness");
            Equal(0.00f, plugin.GetTenacityWeaknessStrength(new Damage { HasResolvedEffectiveness = true,
                ResolvedEffectiveness = 0.80f, HasNativeEffectiveness = true, NativeEffectiveness = 1.20f }),
                "resolved resistance remains authoritative over native weakness");
            Equal(0.05f, Strength(plugin, 1.01f), "one-percent advantage");
            Equal(0.25f, Strength(plugin, 1.05f), "five-percent advantage");
            Equal(0.50f, Strength(plugin, 1.10f), "ten-percent advantage");
            Equal(1.00f, Strength(plugin, 1.20f), "twenty-percent advantage");
            Equal(0.50f, plugin.GetTenacityWeaknessStrength(new Damage { HasNativeEffectiveness = true,
                NativeEffectiveness = 1.10f }), "native result is used only when no resolved result exists");
        }

        private static void TestNativePartSubtypeResolution()
        {
            DamageClassification slashHint = new DamageClassification { PhysicalTypeHint = "sword", IsSlashing = true };
            Equal(DamageSubType.Slashing, SteelAndBonePlugin.ResolveNativePartSubtype(DamageSubType.Slashing, slashHint),
                "explicit subtype remains authoritative");
            Equal(DamageSubType.Slashing, SteelAndBonePlugin.ResolveNativePartSubtype(DamageSubType.GenericPhysical, slashHint),
                "generic physical resolves slashing hint");
            Equal(DamageSubType.Piercing, SteelAndBonePlugin.ResolveNativePartSubtype(DamageSubType.GenericPhysical,
                new DamageClassification { PhysicalTypeHint = "spear", IsPiercing = true }), "generic physical resolves piercing hint");
            Equal(DamageSubType.Bludgeoning, SteelAndBonePlugin.ResolveNativePartSubtype(DamageSubType.GenericPhysical,
                new DamageClassification { PhysicalTypeHint = "mace", IsBludgeoning = true }), "generic physical resolves blunt hint");
            Equal(DamageSubType.GenericPhysical, SteelAndBonePlugin.ResolveNativePartSubtype(DamageSubType.GenericPhysical,
                new DamageClassification { PhysicalTypeHint = "pick", IsMiningToolCombatHit = true, IsBludgeoning = true }),
                "mining hit retains generic physical subtype");
            Equal(DamageSubType.GenericPhysical, SteelAndBonePlugin.ResolveNativePartSubtype(DamageSubType.GenericPhysical,
                new DamageClassification { PhysicalTypeHint = "unknown" }), "unknown generic hit remains generic");
        }

        private static void TestHumanoidTables()
        {
            string[] rows = {
                "Arrow|Exposed|1,1,1|1,1,1", "Arrow|Light|1,1,1|1,1,1", "Arrow|Medium|1,1,1|1,1,1", "Arrow|Heavy|.8625,.75,.6625|.8625,.75,.6625",
                "Pierce|Exposed|1.0275,1.05,1.0675|1.01375,1.025,1.03375", "Pierce|Light|1.0275,1.05,1.0675|1.01375,1.025,1.03375", "Pierce|Medium|1.0275,1.05,1.0675|1.01375,1.025,1.03375", "Pierce|Heavy|1,1,1|1,1,1",
                "Slash|Exposed|1.0825,1.15,1.2025|1.04125,1.075,1.10125", "Slash|Light|1.044,1.08,1.108|1.022,1.04,1.054", "Slash|Medium|.9725,.95,.9325|.9725,.95,.9325", "Slash|Heavy|.9175,.85,.7975|.9175,.85,.7975",
                "Blunt|Exposed|1,1,1|1,1,1", "Blunt|Light|1,1,1|1,1,1", "Blunt|Medium|1,1,1|1,1,1", "Blunt|Heavy|1.0275,1.05,1.0675|1.01375,1.025,1.03375",
                "Physical|Exposed|1,1,1|1,1,1", "Physical|Light|.989,.98,.973|.989,.98,.973", "Physical|Medium|.967,.94,.919|.967,.94,.919", "Physical|Heavy|.934,.88,.838|.934,.88,.838"
            };
            float[] intensities = { 0.55f, 1.00f, 1.35f };
            foreach (string row in rows)
            {
                string[] parts = row.Split('|');
                float[] ordinaryExpected = ParseValues(parts[2]);
                float[] eliteExpected = ParseValues(parts[3]);
                EnemyArmorTier tier = (EnemyArmorTier)System.Enum.Parse(typeof(EnemyArmorTier), parts[1]);
                for (int i = 0; i < intensities.Length; i++)
                {
                    Equal(ordinaryExpected[i], ResolveHumanoid(parts[0], tier, false, intensities[i]),
                        "ordinary " + parts[0] + " " + parts[1] + " preset " + intensities[i]);
                    Equal(eliteExpected[i], ResolveHumanoid(parts[0], tier, true, intensities[i]),
                        "elite " + parts[0] + " " + parts[1] + " preset " + intensities[i]);
                }
            }
        }

        private static void TestArmorSkipAndDamping()
        {
            SteelAndBonePlugin plugin = NewPlugin(1.0f, 0.50f, 0.20f);
            TargetClassification target = Humanoid(EnemyArmorTier.Heavy, false);
            DamageClassification slash = new DamageClassification { IsSlashing = true };
            DamageRuleMatch match;
            bool skipped;
            Check(!plugin.TryResolveArmorTierPhysicalRule(target, slash, new Damage { SkipNative = true }, DamageTag.None,
                out match, out skipped) && skipped, "native subtype skip prevents a custom armor overlay");
            Check(plugin.TryResolveArmorTierPhysicalRule(target, slash, new Damage { DampedMultiplier = 0.90f }, DamageTag.None,
                out match, out skipped), "damped custom armor rule resolves");
            Equal(0.90f, match.Multiplier, "armor damping result is retained by the production resolver");
            Equal(0.90f, match.PresetMultiplier, "damped value is exposed as the selected custom result");
        }

        private static void TestCatalog()
        {
            HashSet<string> ids = new HashSet<string>(System.StringComparer.Ordinal);
            HashSet<string> icons = new HashSet<string>(System.StringComparer.Ordinal) {
                "combat", "one_handed_sword", "one_handed_axe", "one_handed_spear", "one_handed_blunt", "archery",
                "magic_fire", "magic_cold", "magic_electric", "magic_poison", "magic_wet", "magic_blood", "necro", "wyrd"
            };
            foreach (CombatLesson lesson in CombatLessonCatalog.Lessons)
            {
                Check(lesson != null && IsValidId(lesson.Id), "catalog has an invalid lesson id");
                Check(ids.Add(lesson.Id), "catalog has a duplicate lesson id: " + lesson.Id);
                Check(icons.Contains(lesson.Icon), "catalog lesson has an unknown icon: " + lesson.Id);
            }

            CombatLesson resistance = FindLesson("bone-slash");
            Check(CombatLessonCatalog.Matches(resistance, "Bone", "Slash", 0.80f), "ordinary resistance matches its direction");
            Check(!CombatLessonCatalog.Matches(resistance, "Bone", "Slash", 1.00f), "ordinary resistance accepts neutral");
            Check(!CombatLessonCatalog.Matches(resistance, "Bone", "Slash", 1.20f), "ordinary resistance accepts reversed weakness");
            Check(!CombatLessonCatalog.Matches(resistance, "Bone", "Slash", 0.00f), "ordinary resistance accepts immunity");

            CombatLesson immunity = FindLesson("flamegobbler-fire");
            Check(CombatLessonCatalog.Matches(immunity, "Flamegobbler", "Fire", 0.00f), "true immunity does not match zero");
            Check(!CombatLessonCatalog.Matches(immunity, "Flamegobbler", "Fire", 0.10f), "true immunity accepts partial resistance");
            Check(!CombatLessonCatalog.Matches(immunity, "Flamegobbler", "Fire", 1.00f), "true immunity accepts neutral");
        }

        private static void TestWeightedComposition()
        {
            float[] strengths = { 0.00f, 0.35f, 0.70f };
            foreach (float strength in strengths)
            {
                SteelAndBonePlugin plugin = NewWeightedPlugin(strength);
                Damage physical = DamageWithParts(new DamageTypeDataPart(DamageSubType.Slashing, 1.0f, 1.0f));
                physical.DamageReceivedMultiplierData.Set(DamageSubType.Slashing, 1.33f);
                float modifier = 1.33f;
                Check(plugin.TryApplyWeightedDamageComposition(null, new DamageClassification(), physical, ref modifier),
                    "physical native composition did not resolve");
                Equal(1.33f, modifier, "physical native weakness changed at strength " + strength);
                Equal(1.33f, plugin.LastFeedbackMultiplier, "physical native feedback changed at strength " + strength);
            }

            SteelAndBonePlugin magical = NewWeightedPlugin(0.35f);
            Damage fire = DamageWithParts(new DamageTypeDataPart(DamageSubType.Fire, 1.0f, 1.0f));
            fire.DamageReceivedMultiplierData.Set(DamageSubType.Fire, 1.33f);
            float fireModifier = 1.33f;
            Check(magical.TryApplyWeightedDamageComposition(null, new DamageClassification(), fire, ref fireModifier), "magical composition did not resolve");
            Equal(1.4455f, fireModifier, "magical native weakness did not amplify");

            SteelAndBonePlugin inferred = NewWeightedPlugin(0.70f);
            Damage inferredDamage = DamageWithParts(new DamageTypeDataPart(DamageSubType.GenericPhysical, 1.0f, 0.50f));
            inferredDamage.DamageReceivedMultiplierData.Set(DamageSubType.GenericPhysical, 0.50f);
            // The native query returns the complete subtype response, including its umbrella.
            inferredDamage.DamageReceivedMultiplierData.Set(DamageSubType.Slashing, 0.50f * 1.33f);
            DamageClassification slashHint = new DamageClassification { PhysicalTypeHint = "sword", IsSlashing = true };
            float inferredModifier = 0.50f;
            Check(inferred.TryApplyWeightedDamageComposition(null, slashHint, inferredDamage, ref inferredModifier), "inferred generic composition did not resolve");
            Equal(0.665f, inferredModifier, "inferred physical subtype lost its native umbrella resistance");
            Damage explicitUmbrella = DamageWithParts(new DamageTypeDataPart(DamageSubType.Slashing, 1.0f, 0.665f));
            explicitUmbrella.DamageReceivedMultiplierData.Set(DamageSubType.Slashing, 0.665f);
            float explicitUmbrellaModifier = 0.665f;
            Check(inferred.TryApplyWeightedDamageComposition(null, slashHint, explicitUmbrella, ref explicitUmbrellaModifier), "explicit umbrella composition did not resolve");
            Equal(explicitUmbrellaModifier, inferredModifier, "explicit and inferred subtype results differ with an umbrella resistance");

            SteelAndBonePlugin zeroPlugin = NewWeightedPlugin(0.70f);
            Damage inferredZero = DamageWithParts(new DamageTypeDataPart(DamageSubType.GenericPhysical, 1.0f, 0.50f));
            inferredZero.DamageReceivedMultiplierData.Set(DamageSubType.GenericPhysical, 0.50f);
            inferredZero.DamageReceivedMultiplierData.Set(DamageSubType.Slashing, 0.00f);
            float inferredZeroModifier = 0.50f;
            Check(zeroPlugin.TryApplyWeightedDamageComposition(null, slashHint, inferredZero, ref inferredZeroModifier), "zero inferred subtype composition did not resolve");
            Equal(0.00f, inferredZeroModifier, "zero inferred subtype was resurrected");

            Damage nativeZero = DamageWithParts(new DamageTypeDataPart(DamageSubType.GenericPhysical, 1.0f, 0.00f));
            nativeZero.DamageReceivedMultiplierData.Set(DamageSubType.GenericPhysical, 0.00f);
            nativeZero.DamageReceivedMultiplierData.Set(DamageSubType.Slashing, 1.33f);
            float nativeZeroModifier = 0.00f;
            Check(zeroPlugin.TryApplyWeightedDamageComposition(null, slashHint, nativeZero, ref nativeZeroModifier), "zero native composition did not resolve");
            Equal(0.00f, nativeZeroModifier, "zero native subtype was resurrected");

            Damage unknown = DamageWithParts(new DamageTypeDataPart(DamageSubType.GenericPhysical, 1.0f, 0.50f));
            unknown.DamageReceivedMultiplierData.Set(DamageSubType.GenericPhysical, 0.50f);
            float unknownModifier = 0.50f;
            Check(zeroPlugin.TryApplyWeightedDamageComposition(null, new DamageClassification { PhysicalTypeHint = "unknown" }, unknown, ref unknownModifier),
                "unknown generic composition did not resolve");
            Equal(0.50f, unknownModifier, "unknown generic subtype changed");

            SteelAndBonePlugin mixed = NewWeightedPlugin(0.35f);
            Damage mixedDamage = DamageWithParts(
                new DamageTypeDataPart(DamageSubType.Bludgeoning, 0.50f, 1.33f),
                new DamageTypeDataPart(DamageSubType.Fire, 0.50f, 0.50f));
            mixedDamage.DamageReceivedMultiplierData.Set(DamageSubType.Bludgeoning, 1.33f);
            mixedDamage.DamageReceivedMultiplierData.Set(DamageSubType.Fire, 0.50f);
            float mixedModifier = 1.00f;
            Check(mixed.TryApplyWeightedDamageComposition(null, new DamageClassification(), mixedDamage, ref mixedModifier), "mixed composition did not resolve");
            Equal(0.9043716f, mixedModifier, "mixed composition was not weighted by post-native shares");
            Equal(1.00f, mixedDamage.DamageTypeData.Parts[0].TotalDamageMultiplier + mixedDamage.DamageTypeData.Parts[1].TotalDamageMultiplier,
                "mixed composition did not normalize adjusted shares");

            SteelAndBonePlugin resistance = NewWeightedPlugin(0.35f);
            Damage resistedFire = DamageWithParts(new DamageTypeDataPart(DamageSubType.Fire, 1.0f, 0.50f));
            resistedFire.DamageReceivedMultiplierData.Set(DamageSubType.Fire, 0.50f);
            float resistedModifier = 0.50f;
            Check(resistance.TryApplyWeightedDamageComposition(null, new DamageClassification(), resistedFire, ref resistedModifier),
                "native resistance composition did not resolve");
            Equal(0.325f, resistedModifier, "native resistance was applied more than once");

            SteelAndBonePlugin immune = NewWeightedPlugin(0.70f);
            Damage immuneFire = DamageWithParts(new DamageTypeDataPart(DamageSubType.Fire, 1.0f, 0.00f));
            immuneFire.DamageReceivedMultiplierData.Set(DamageSubType.Fire, 0.00f);
            float immuneModifier = 0.00f;
            Check(immune.TryApplyWeightedDamageComposition(null, new DamageClassification(), immuneFire, ref immuneModifier),
                "fully immune composition did not complete");
            Equal(0.00f, immuneModifier, "fully immune damage changed");
            Equal(0.00f, immune.LastFeedbackMultiplier, "fully immune feedback was not zero");
        }

        private static void TestFixedMatchups()
        {
            SteelAndBonePlugin plugin = NewWeightedPlugin(0.70f);
            plugin.SetFixedMatchups(true, 0.50f, 1.25f);
            Damage mixed = DamageWithParts(
                new DamageTypeDataPart(DamageSubType.Fire, 0.50f, 0.10f),
                new DamageTypeDataPart(DamageSubType.Cold, 0.50f, 0.60f));
            mixed.DamageReceivedMultiplierData.Set(DamageSubType.Fire, 0.20f);
            mixed.DamageReceivedMultiplierData.Set(DamageSubType.Cold, 1.20f);
            float modifier = 0.70f;
            Check(plugin.TryApplyWeightedDamageComposition(null, new DamageClassification(), mixed, ref modifier), "fixed mixed composition");
            Equal(0.875f, modifier, "fixed native reactions replaced exactly once");
            Equal(0.875f, plugin.LastFeedbackMultiplier, "fixed mixed feedback agrees");
            Equal(1.25f, plugin.LastLessonMultiplier, "fixed lesson receives final component");
            Equal(2.0f / 7.0f, mixed.DamageTypeData.Parts[0].TotalDamageMultiplier, "fixed resisted share");
            Equal(5.0f / 7.0f, mixed.DamageTypeData.Parts[1].TotalDamageMultiplier, "fixed weakness share");
            Equal(0.0f, Strength(plugin, plugin.LastFeedbackMultiplier), "mixed resistance grants no Tenacity relief");

            Damage custom = DamageWithParts(new DamageTypeDataPart(DamageSubType.Slashing, 1.0f, 1.0f));
            custom.CustomMultipliers[DamageTag.Slashing] = 0.25f;
            float customModifier = 0.30f; // Existing general difficulty is independent.
            plugin.TryApplyWeightedDamageComposition(null, new DamageClassification(), custom, ref customModifier);
            Equal(0.15f, customModifier, "fixed custom resistance preserves general difficulty");
            Equal(0.50f, plugin.LastFeedbackMultiplier, "custom resistance feedback excludes difficulty");

            plugin.SetFixedMatchups(true, 0.50f, 1.50f);
            Damage weak = DamageWithParts(new DamageTypeDataPart(DamageSubType.Slashing, 1.0f, 1.0f));
            weak.CustomMultipliers[DamageTag.Slashing] = 1.05f; // Already elite-clamped.
            float weakModifier = 1.0f;
            plugin.TryApplyWeightedDamageComposition(null, new DamageClassification(), weak, ref weakModifier);
            Equal(1.50f, weakModifier, "fixed weakness follows elite limit resolution");
            Equal(1.50f, plugin.LastFeedbackMultiplier, "weakness feedback");
            Equal(1.0f, Strength(plugin, plugin.LastFeedbackMultiplier), "fixed weakness grants bounded Tenacity relief");

            Damage immune = DamageWithParts(
                new DamageTypeDataPart(DamageSubType.Fire, 0.50f, 0.0f),
                new DamageTypeDataPart(DamageSubType.Cold, 0.50f, 0.50f));
            immune.DamageReceivedMultiplierData.Set(DamageSubType.Fire, 0.0f);
            immune.CustomMultipliers[DamageTag.Fire] = 2.0f;
            float immuneModifier = 0.50f;
            plugin.TryApplyWeightedDamageComposition(null, new DamageClassification(), immune, ref immuneModifier);
            Equal(0.50f, immuneModifier, "fixed mode preserves immunity and neutral sibling");
            Equal(0.0f, immune.DamageTypeData.Parts[0].TotalDamageMultiplier, "fixed mode never revives immune component");
            Equal(0.50f, plugin.LastFeedbackMultiplier, "immune mixed feedback");
            Equal(1.0f, plugin.ResolveFixedMatchup(1.0f), "neutral stays neutral");
            Equal(0.0f, plugin.ResolveFixedMatchup(0.0f), "immunity stays zero");

            plugin.SetFixedMatchups(false, 0.50f, 1.50f);
            Equal(0.25f, plugin.ResolveFixedMatchup(0.25f), "disabled preserves authored resistance");
            Equal(1.05f, plugin.ResolveFixedMatchup(1.05f), "disabled preserves authored weakness");
        }

        private static float Strength(SteelAndBonePlugin plugin, float multiplier)
        {
            return plugin.GetTenacityWeaknessStrength(new Damage { HasResolvedEffectiveness = true,
                ResolvedEffectiveness = multiplier, HasNativeEffectiveness = true, NativeEffectiveness = 1.20f });
        }

        private static float ResolveHumanoid(string kind, EnemyArmorTier tier, bool elite, float intensity)
        {
            SteelAndBonePlugin plugin = NewPlugin(intensity, 0.50f, 0.20f);
            TargetClassification target = Humanoid(tier, elite);
            DamageRuleMatch match;
            if (kind == "Arrow")
            {
                Check(plugin.TryResolveArrowMaterialRule(target, new Damage(), out match), "arrow row did not resolve");
            }
            else
            {
                DamageClassification damage = new DamageClassification();
                if (kind == "Slash") damage.IsSlashing = true;
                else if (kind == "Pierce") damage.IsPiercing = true;
                else if (kind == "Blunt") damage.IsBludgeoning = true;
                else damage.IsGenericPhysical = true;
                bool skipped;
                Check(plugin.TryResolveArmorTierPhysicalRule(target, damage, new Damage(), DamageTag.None, out match, out skipped),
                    "physical row did not resolve");
            }
            return match.Multiplier;
        }

        private static TargetClassification Humanoid(EnemyArmorTier tier, bool elite)
        {
            return new TargetClassification {
                IsFlesh = true, IsHumanoidFlesh = true, IsEliteClass = elite,
                ArmorProfile = new EnemyArmorProfile { Tier = tier, Material = EnemyArmorMaterial.Metal, Evidence = "harness" }
            };
        }

        private static SteelAndBonePlugin NewPlugin(float intensity, float retention, float resistanceFloor)
        {
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            plugin.SetEliteSettings(true, retention, resistanceFloor);
            plugin.SetMaterialIntensity(intensity);
            return plugin;
        }

        private static SteelAndBonePlugin NewWeightedPlugin(float strength)
        {
            SteelAndBonePlugin plugin = NewPlugin(1.00f, 0.50f, 0.20f);
            plugin.SetNativeAmplification(true, strength);
            return plugin;
        }

        private static Damage DamageWithParts(params DamageTypeDataPart[] parts)
        {
            return new Damage { DamageTypeData = new DamageTypeData { Parts = new DamageParts(parts) },
                DamageReceivedMultiplierData = new DamageReceivedMultiplierData() };
        }

        private static float[] ParseValues(string text)
        {
            string[] values = text.Split(',');
            float[] parsed = new float[values.Length];
            for (int i = 0; i < values.Length; i++) parsed[i] = float.Parse(values[i], System.Globalization.CultureInfo.InvariantCulture);
            return parsed;
        }

        private static CombatLesson FindLesson(string id)
        {
            foreach (CombatLesson lesson in CombatLessonCatalog.Lessons) if (lesson.Id == id) return lesson;
            throw new System.InvalidOperationException("Missing catalog lesson: " + id);
        }

        private static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 120) return false;
            foreach (char c in id) if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.')) return false;
            return true;
        }

        private static void Equal(float expected, float actual, string scenario)
        {
            if (System.Math.Abs(expected - actual) > 0.0002f)
                throw new System.InvalidOperationException(scenario + ": expected " + expected + ", got " + actual + ".");
        }

        private static void Equal(DamageSubType expected, DamageSubType actual, string scenario)
        {
            if (expected != actual) throw new System.InvalidOperationException(scenario + ": expected " + expected + ", got " + actual + ".");
        }

        private static void Check(bool condition, string scenario)
        {
            if (!condition) throw new System.InvalidOperationException("Combat balance test failed: " + scenario + ".");
        }
    }
}
