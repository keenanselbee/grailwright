namespace SteelAndBone
{
    internal static class ProgressionCrimeHarness
    {
        internal static void Run()
        {
            TestIndependentExperienceSources();
            TestPercentExperienceReasons();
            TestExperienceGatesAndOverlapState();
            TestCrimeBountyCategories();
            TestCrimeBountyPresetValues();
            TestCrimeBountyConstructorSnapshot();
        }

        private static void TestIndependentExperienceSources()
        {
            SteelAndBonePlugin plugin = NewPlugin();
            plugin.SetExperienceMultipliers(0.50f, 0.60f, 0.70f, 0.80f, 0.90f);

            int kill = 5;
            plugin.ApplyKillExperience(ref kill);
            Equal(2, kill, "kill experience uses its own multiplier and floors");
            kill = 1;
            plugin.ApplyKillExperience(ref kill);
            Equal(1, kill, "positive kill experience never drops below one");

            float quest = 10.0f;
            plugin.ApplyQuestExperience(ref quest);
            Equal(6.0f, quest, "quest experience uses its own multiplier");
            float practice = 10.0f;
            plugin.ApplyProficiencyExperience(ref practice);
            Equal(9.0f, practice, "proficiency practice uses its own multiplier");

            int zeroKill = 0;
            plugin.ApplyKillExperience(ref zeroKill);
            Equal(0, zeroKill, "zero kill experience stays zero");
            int negativeKill = -3;
            plugin.ApplyKillExperience(ref negativeKill);
            Equal(-3, negativeKill, "negative kill experience stays unchanged");
            float zeroQuest = 0.0f;
            plugin.ApplyQuestExperience(ref zeroQuest);
            Equal(0.0f, zeroQuest, "zero quest experience stays zero");
            float negativePractice = -2.0f;
            plugin.ApplyProficiencyExperience(ref negativePractice);
            Equal(-2.0f, negativePractice, "negative practice experience stays unchanged");
        }

        private static void TestPercentExperienceReasons()
        {
            SteelAndBonePlugin plugin = NewPlugin();
            plugin.SetExperienceMultipliers(0.90f, 0.90f, 0.50f, 0.80f, 0.90f);

            float exploration = 10.0f;
            plugin.ApplyPercentExperience(ChangeReason.Exploration, ref exploration);
            Equal(5.0f, exploration, "exploration percent reward uses exploration multiplier");
            float proficiencyLevel = 10.0f;
            plugin.ApplyPercentExperience(ChangeReason.Proficiency, ref proficiencyLevel);
            Equal(8.0f, proficiencyLevel, "proficiency-level reward uses its own multiplier");

            foreach (ChangeReason reason in new[] { ChangeReason.Quest, ChangeReason.Crafting, ChangeReason.Forceful })
            {
                float value = 10.0f;
                plugin.ApplyPercentExperience(reason, ref value);
                Equal(10.0f, value, reason + " percent reward remains native");
            }
            float zero = 0.0f;
            plugin.ApplyPercentExperience(ChangeReason.Exploration, ref zero);
            Equal(0.0f, zero, "zero percent reward stays zero");
            float negative = -1.0f;
            plugin.ApplyPercentExperience(ChangeReason.Proficiency, ref negative);
            Equal(-1.0f, negative, "negative percent reward stays unchanged");
        }

        private static void TestExperienceGatesAndOverlapState()
        {
            SteelAndBonePlugin plugin = NewPlugin();
            plugin.SetExperienceMultipliers(0.90f, 0.90f, 0.90f, 0.90f, 0.90f);
            True(plugin.ExperienceModifierIsEffective(plugin.KillToggle, plugin.KillMultiplier),
                "active kill XP overlap remains active when player damage pressure is neutral");

            plugin.SetMaster(false);
            float value = 10.0f;
            plugin.ApplyQuestExperience(ref value);
            Equal(10.0f, value, "master-disabled experience remains native");
            False(plugin.ExperienceModifierIsEffective(plugin.KillToggle, plugin.KillMultiplier),
                "master-disabled experience overlap is silent");

            plugin.SetMaster(true);
            plugin.KillToggle.Value = false;
            int kill = 10;
            plugin.ApplyKillExperience(ref kill);
            Equal(10, kill, "per-source disabled kill experience remains native");
            False(plugin.ExperienceModifierIsEffective(plugin.KillToggle, plugin.KillMultiplier),
                "per-source disabled experience overlap is silent");

            plugin.KillToggle.Value = true;
            plugin.KillMultiplier.Value = 1.0f;
            False(plugin.ExperienceModifierIsEffective(plugin.KillToggle, plugin.KillMultiplier),
                "neutral experience multiplier overlap is silent");

            plugin.KillMultiplier.Value = 0.90f;
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            kill = 10;
            plugin.ApplyKillExperience(ref kill);
            Equal(10, kill, "borrowed hero receives native kill experience");
            False(plugin.ExperienceModifierIsEffective(plugin.KillToggle, plugin.KillMultiplier),
                "borrowed hero experience overlap is silent");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
        }

        private static void TestCrimeBountyCategories()
        {
            SteelAndBonePlugin plugin = NewPlugin();
            plugin.SetCrimeMultipliers(2.0f, 1.5f);
            foreach (SimpleCrimeType type in new[] { SimpleCrimeType.Combat, SimpleCrimeType.Murder })
            {
                float value = 100.0f;
                plugin.ApplyCrimeBounty(type, ref value);
                Equal(200.0f, value, type + " uses the violent fine multiplier");
            }
            foreach (SimpleCrimeType type in new[] {
                SimpleCrimeType.Theft, SimpleCrimeType.Pickpocket, SimpleCrimeType.Trespassing, SimpleCrimeType.Lockpicking })
            {
                float value = 100.0f;
                plugin.ApplyCrimeBounty(type, ref value);
                Equal(150.0f, value, type + " uses the nonviolent fine multiplier");
            }
            foreach (SimpleCrimeType type in new[] { SimpleCrimeType.Custom, SimpleCrimeType.None })
            {
                float value = 100.0f;
                plugin.ApplyCrimeBounty(type, ref value);
                Equal(100.0f, value, type + " remains native");
            }
            float zero = 0.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Combat, ref zero);
            Equal(0.0f, zero, "zero bounty stays zero");
            float negative = -10.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Theft, ref negative);
            Equal(-10.0f, negative, "negative bounty stays unchanged");

            plugin.CrimeToggle.Value = false;
            float disabled = 100.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Murder, ref disabled);
            Equal(100.0f, disabled, "disabled crime setting preserves native bounty");
            plugin.CrimeToggle.Value = true;
            plugin.SetMaster(false);
            float masterDisabled = 100.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Lockpicking, ref masterDisabled);
            Equal(100.0f, masterDisabled, "master-disabled crime setting preserves native bounty");
            plugin.SetMaster(true);
            plugin.SetPluginEnabled(false);
            float pluginDisabled = 100.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Theft, ref pluginDisabled);
            Equal(100.0f, pluginDisabled, "plugin-disabled crime setting preserves native bounty");
            plugin.SetPluginEnabled(true);
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            float borrowed = 100.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Combat, ref borrowed);
            Equal(100.0f, borrowed, "borrowed hero preserves native crime bounty");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
        }

        private static void TestCrimeBountyPresetValues()
        {
            SteelAndBonePlugin plugin = NewPlugin();
            foreach (float[] preset in new[] {
                new[] { 1.50f, 1.25f }, new[] { 2.00f, 1.50f }, new[] { 2.50f, 1.75f } })
            {
                plugin.SetCrimeMultipliers(preset[0], preset[1]);
                float violent = 100.0f;
                plugin.ApplyCrimeBounty(SimpleCrimeType.Combat, ref violent);
                Equal(100.0f * preset[0], violent, "violent preset multiplier");
                float nonviolent = 100.0f;
                plugin.ApplyCrimeBounty(SimpleCrimeType.Theft, ref nonviolent);
                Equal(100.0f * preset[1], nonviolent, "nonviolent preset multiplier");
            }
            plugin.SetCrimeMultipliers(1.0f, 1.0f);
            float customViolent = 100.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Murder, ref customViolent);
            Equal(100.0f, customViolent, "custom neutral violent multiplier is native");
            float customNonviolent = 100.0f;
            plugin.ApplyCrimeBounty(SimpleCrimeType.Pickpocket, ref customNonviolent);
            Equal(100.0f, customNonviolent, "custom neutral nonviolent multiplier is native");
        }

        private static void TestCrimeBountyConstructorSnapshot()
        {
            SteelAndBonePlugin plugin = NewPlugin();
            float ordinaryMultiplier = 1.0f;
            SteelAndBonePlugin.CrimeBountyPatch.Postfix(
                new OrdinaryCrimeSource(), new Crime(new CrimeArchetype(SimpleCrimeType.Combat)), ref ordinaryMultiplier);
            Equal(2.0f, ordinaryMultiplier, "ordinary constructor snapshots violent bounty multiplier");

            float scriptedMultiplier = 1.0f;
            SteelAndBonePlugin.CrimeBountyPatch.Postfix(
                new FakeCrimeSource(), new Crime(new CrimeArchetype(SimpleCrimeType.Theft)), ref scriptedMultiplier);
            Equal(1.0f, scriptedMultiplier, "scripted fake source preserves native ordinary bounty");

            float overriddenCategoryMultiplier = 1.0f;
            SteelAndBonePlugin.CrimeBountyPatch.Postfix(
                new OrdinaryCrimeSource(), new Crime(new CrimeArchetype(SimpleCrimeType.Lockpicking)), ref overriddenCategoryMultiplier);
            Equal(1.5f, overriddenCategoryMultiplier, "postfix uses the native overridden archetype category");

            float customMultiplier = 1.0f;
            SteelAndBonePlugin.CrimeBountyPatch.Postfix(
                new OrdinaryCrimeSource(), new Crime(new CrimeArchetype(SimpleCrimeType.Custom)), ref customMultiplier);
            Equal(1.0f, customMultiplier, "custom constructor bounty remains native");

            float capturedMultiplier = 1.0f;
            SteelAndBonePlugin.CrimeBountyPatch.Postfix(
                new OrdinaryCrimeSource(), new Crime(new CrimeArchetype(SimpleCrimeType.Combat)), ref capturedMultiplier);
            plugin.SetCrimeMultipliers(2.5f, 1.75f);
            float deferredReport = 100.0f * capturedMultiplier;
            Equal(200.0f, deferredReport, "deferred native report uses the constructor snapshot exactly once after config changes");
        }

        private static SteelAndBonePlugin NewPlugin()
        {
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            plugin.InitializeHarnessSettings();
            SteelAndBonePlugin.Instance = plugin;
            return plugin;
        }

        private static void Equal(int expected, int actual, string label)
        {
            if (expected != actual) throw new System.InvalidOperationException(label + ": expected " + expected + ", actual " + actual + ".");
        }

        private static void Equal(float expected, float actual, string label)
        {
            if (System.Math.Abs(expected - actual) > 0.0001f) {
                throw new System.InvalidOperationException(label + ": expected " + expected + ", actual " + actual + ".");
            }
        }

        private static void True(bool value, string label)
        {
            if (!value) throw new System.InvalidOperationException(label + ": expected true.");
        }

        private static void False(bool value, string label)
        {
            if (value) throw new System.InvalidOperationException(label + ": expected false.");
        }
    }
}
