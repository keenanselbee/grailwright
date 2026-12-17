using System;
using System.Collections.Generic;
using System.Globalization;

namespace Grailwright.Shared
{
    public enum CorpseQualityThreatClass { Ordinary, Boss }
}

namespace BloodMagicExpansion
{
    // Small model doubles; registration and source-property handling are extracted
    // unchanged from production. No game runtime or installed files are touched.
    public class Source
    {
        public string DisplayName { get; set; }
        public float Xp { get; set; }
        public float Health { get; set; }
        public int Tier { get; set; }
        public float Level { get; set; }
        public bool XpRewardAllowed { get; set; }
        public Source(string name, bool allowed, float xp, float health, int tier)
        {
            DisplayName = name; XpRewardAllowed = allowed;
            Xp = xp; Health = health; Tier = tier; Level = tier;
        }
    }

    public class Location : Source
    {
        public Corpse Body;
        public Location(string name, bool allowed, float xp, float health, int tier)
            : base(name, allowed, xp, health, tier) { }
        public T TryGetElement<T>() where T : class { return Body as T; }
    }

    public class Corpse
    {
        public Location ParentModel { get; set; }
    }

    public class CorpseSourceHarness
    {
        private sealed class Setting { public bool Value = true; }
        private sealed class Logger { public void LogInfo(string message) { } }
        private sealed class CorpseState
        {
            public object TargetObject, Corpse;
            public float TargetKillXp, TargetMaxHealth, TargetExpLevel;
            public int NativeTier, DebugId;
            public bool HasNativeTier, HasTargetThreatClass, HasTargetExpLevel;
            public bool Disabled, Exhausted;
            public string LastRejectReason, DisplayName;
            public Grailwright.Shared.CorpseQualityThreatClass TargetThreatClass;
            public readonly List<object> Sources = new List<object>();
            public readonly List<object> Positions = new List<object>();
        }

        private readonly Setting _enabled = new Setting();
        private readonly Setting _requireTargetXpRewardAllowedWhenPresent = new Setting();
        private readonly Logger Log = new Logger();
        private readonly Dictionary<object, CorpseState> _corpseStates = new Dictionary<object, CorpseState>();
        private readonly Dictionary<object, CorpseState> _corpseRaycastCache = new Dictionary<object, CorpseState>();
        private int nextId;

        // PRODUCTION_METHODS

        private CorpseState CreateCorpseState() { return new CorpseState { DebugId = ++nextId }; }
        private void TouchCorpseState(CorpseState state) { }
        private bool DiagnosticsEnabled() { return false; }
        private string DescribeCorpse(CorpseState state) { return state.DisplayName; }
        private float ResolveCorpseEffectiveKillXp(CorpseState state) { return state.TargetKillXp; }
        private void StoreCorpseEffectiveKillXp(CorpseState state, object source) { }
        private float TryReadExpReward(object source) { return source is Source ? ((Source)source).Xp : 0; }
        private float TryGetMaxHealth(object source) { return source is Source ? ((Source)source).Health : 0; }
        private float TryReadExpLevel(object source) { return source is Source ? ((Source)source).Level : -1; }
        private string GetDisplayName(object source) { return source is Source ? ((Source)source).DisplayName : null; }
        private bool TryReadNativeTier(object source, out int tier)
        {
            tier = source is Source ? ((Source)source).Tier : 0;
            return source is Source;
        }
        private bool TryReadCorpseThreatClass(object source, out Grailwright.Shared.CorpseQualityThreatClass threat)
        {
            threat = Grailwright.Shared.CorpseQualityThreatClass.Ordinary;
            return source is Source;
        }
        private bool GetBoolProperty(object source, string name, bool fallback, out bool found)
        {
            found = source is Source && name == "XpRewardAllowed";
            return found ? ((Source)source).XpRewardAllowed : fallback;
        }
        private object GetOptionalPropertyValue(object source, string name)
        {
            var property = source == null ? null : source.GetType().GetProperty(name);
            return property == null ? null : property.GetValue(source, null);
        }
        private void AddObjectSearchText(CorpseState state, object source)
        {
            if (source != null) { state.Sources.Add(source); }
        }
        private void UpdateCorpsePositionFromSource(CorpseState state, object source)
        {
            if (source != null) { state.Positions.Add(source); }
        }
        private void RegisterCorpseAliases(object source, CorpseState state)
        {
            RegisterCorpseAlias(source, state);
        }
        private bool TryResolveCorpseStateFromObject(object source, int depth,
            out CorpseState state, bool includeInactive = false)
        {
            return TryGetCorpseState(source, out state);
        }
        private static void Check(bool value, string scenario)
        {
            if (!value) { throw new Exception(scenario); }
        }

        public static void Run()
        {
            // Player, living NPC, raised flesh servant and bloodless summon kills
            // must describe the same victim and leave the killer unaliased.
            foreach (Source killer in new[] {
                new Source("Hero", true, 0, 800, 9),
                new Source("Bandit", true, 300, 600, 8),
                new Source("Raised Bandit", false, 300, 600, 8),
                new Source("Skeleton", false, 300, 600, 8) })
            {
                var plugin = new CorpseSourceHarness();
                var victim = new Source("Wolf", true, 10, 30, 1);
                var corpse = new Corpse();
                plugin.HandleCorpseConstructed(corpse, new object[] { victim, killer });
                CorpseState state = plugin._corpseStates[corpse];
                Check(!state.Disabled, "Killer disabled eligible victim: " + killer.DisplayName);
                Check(state.TargetKillXp == 10 && state.TargetMaxHealth == 30
                    && state.NativeTier == 1 && state.DisplayName == "Wolf",
                    "Killer contaminated victim rewards, quality or name");
                Check(!state.Sources.Contains(killer) && !state.Positions.Contains(killer),
                    "Killer contaminated blood filter or position");
                Check(!plugin._corpseStates.ContainsKey(killer), "Killer became a corpse alias");

                var second = new Corpse();
                plugin.HandleCorpseConstructed(second,
                    new object[] { new Source("Deer", true, 4, 12, 0), killer });
                Check(!ReferenceEquals(state, plugin._corpseStates[second]), "Repeated kills share corpse state");
                Check(plugin._corpseStates[second].TargetKillXp == 4, "Repeated kill reused first reward");
            }

            var guarded = new CorpseSourceHarness();
            var protectedBody = new Corpse();
            guarded.HandleCorpseConstructed(protectedBody, new object[] {
                new Source("Protected victim", false, 10, 30, 1),
                new Source("Hero", true, 0, 100, 1) });
            Check(guarded._corpseStates[protectedBody].Disabled, "Victim XP safeguard was bypassed");
            guarded.HandleCorpseConstructed(null, null);
            guarded.HandleCorpseConstructed(new Corpse(), new object[0]);

            var servantPlugin = new CorpseSourceHarness();
            var servant = new Source("Skeleton servant", false, 999, 999, 9);
            var sourceLocation = new Location("Original wolf", true, 10, 30, 1);
            sourceLocation.Body = new Corpse { ParentModel = sourceLocation };
            CorpseState sourceState;
            Check(servantPlugin.TryResolveSoulAndServiceSourceState(sourceLocation,
                sourceLocation.Body, servant, out sourceState), "Source body fallback failed");
            Check(!sourceState.Disabled && sourceState.TargetKillXp == 10
                && !sourceState.Sources.Contains(servant), "Servant contaminated its original body");

            // No Corpse element: explicit live-servant alias is allowed, but its
            // boosted metadata and no-XP marker must still be ignored.
            var missingBody = new Location("Original deer", true, 4, 12, 0);
            Check(servantPlugin.TryResolveSoulAndServiceSourceState(missingBody,
                null, servant, out sourceState), "Location-only source fallback failed");
            Check(!sourceState.Disabled && sourceState.TargetKillXp == 4
                && sourceState.DisplayName == "Original deer" && !sourceState.Sources.Contains(servant),
                "Location-only fallback used servant metadata");
            var restricted = new Location("Protected source", false, 5, 20, 1);
            servantPlugin.TryResolveSoulAndServiceSourceState(restricted, null, servant, out sourceState);
            Check(sourceState.Disabled, "Fallback cleared a source's existing restriction");
            sourceState.Exhausted = true;
            CorpseState existing;
            servantPlugin.TryResolveSoulAndServiceSourceState(restricted, null, servant, out existing);
            Check(ReferenceEquals(existing, sourceState) && existing.Exhausted,
                "Fallback reset an already-drained source");
        }
    }
}
