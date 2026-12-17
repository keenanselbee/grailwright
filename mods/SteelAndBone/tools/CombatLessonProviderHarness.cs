using System;
using System.Collections.Generic;
using System.Reflection;

#pragma warning disable 0649, 0169, 0414

namespace BepInEx
{
    public sealed class PluginInfo { public object Instance; }
}
namespace BepInEx.Bootstrap
{
    public static class Chainloader { public static readonly Registry PluginInfos = new Registry(); }
    public sealed class Registry : Dictionary<string, BepInEx.PluginInfo>
    {
        public int Reads;
        public new bool TryGetValue(string key, out BepInEx.PluginInfo info)
        {
            Reads++;
            return base.TryGetValue(key, out info);
        }
    }
}
namespace Grailwright.Shared
{
    public static class BorrowedHeroContext { public static bool IsActive; }
}
namespace GrailFloatingText
{
    public sealed class Provider { }
    public static class NotificationApi
    {
        public static bool Supported = true;
        public static bool FailDelivery;
        public static int SupportCalls, StateCalls, ShowCalls;
        public static bool SupportsFeature(string feature) { SupportCalls++; return Supported && feature == "OnceEvents"; }
        public static string GetOnceEventState(string source, string lesson, int revision)
        {
            StateCalls++;
            if (FailDelivery) throw new InvalidOperationException("Temporary delivery failure");
            return "Unseen";
        }
        public static bool ResetOnceEvents(string source) { return true; }
        public static bool CancelOnceEvents(string source) { return true; }
        public static bool TryShowOnceEvent(string source, string lesson, int revision, string text, string icon)
        {
            ShowCalls++;
            return true;
        }
    }
}
namespace SteelAndBone
{
    internal sealed class ConfigEntry<T> { internal T Value; internal ConfigEntry(T value) { Value = value; } }
    internal static class Time { internal static float unscaledTime; }
    internal sealed class Hero { internal static Hero Current = new Hero(); }
    internal enum StatusAddType { None, Added }
    internal sealed class StatusTemplate
    {
        internal bool IsPositive, IsAbstract;
        internal bool CanBeApplied = true;
        internal string GUID = "immune-status";
        internal bool InheritsFrom(StatusTemplate other) { return GUID == other.GUID; }
    }
    internal sealed class StatusSourceInfo { internal object GetSourceCharacter; }
    internal sealed class TemplateReference
    {
        internal StatusTemplate Template;
        internal string GUID { get { return Template.GUID; } }
        internal T Get<T>() where T : class { return Template as T; }
    }
    internal sealed class StatusStats { internal readonly List<TemplateReference> InvulnerableToStatuses = new List<TemplateReference>(); }
    internal sealed class NpcElement
    {
        internal bool HasBeenDiscarded, IsSummonOrAlly;
        internal readonly StatusStats StatusStats = new StatusStats();
    }
    internal sealed class CharacterStatuses
    {
        internal object ParentModel;
        internal struct AddResult { internal StatusAddType type; }
    }
    internal sealed class CombatLesson
    {
        internal const int Revision = 1;
        internal string Id, Text, Icon;
        internal int Direction, Priority;
        internal object Targets;
    }
    internal sealed class PendingDamageFeedback { internal float Multiplier; internal List<CombatLesson> Lessons; }
    internal sealed class SteelAndBonePlugin
    {
        internal const string PluginGuid = "ks.tgfoa.steel-and-bone";
        internal static SteelAndBonePlugin Instance;
        internal ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
        // PRODUCTION_FIELDS
        // PRODUCTION_METHODS
        // PRODUCTION_STATUS_PATCH
        private static CombatLesson TechniqueLesson(string id, string text, string icon)
        {
            return new CombatLesson { Id = id, Text = text, Icon = icon };
        }
    }
    public static class CombatLessonProviderHarness
    {
        private const string ProviderGuid = "ks.tgfoa.grail-floating-text";
        private static void Check(bool condition, string description)
        {
            if (!condition) throw new Exception(description);
        }
        public static void Run()
        {
            var registry = BepInEx.Bootstrap.Chainloader.PluginInfos;
            var plugin = new SteelAndBonePlugin { _showCombatLessons = new ConfigEntry<bool>(true) };
            SteelAndBonePlugin.Instance = plugin;
            Check(!plugin.TryBindLessonProvider(), "Absent GFT must be optional.");
            Time.unscaledTime = 30.0f;
            Check(!plugin.TryBindLessonProvider(), "Absent GFT must remain cheap after the old retry interval.");
            registry[ProviderGuid] = new BepInEx.PluginInfo { Instance = new object() };
            Check(!plugin.TryBindLessonProvider(), "A registered provider without its API must be inactive.");
            registry[ProviderGuid].Instance = new GrailFloatingText.Provider();
            GrailFloatingText.NotificationApi.Supported = false;
            Check(!plugin.TryBindLessonProvider(), "An older provider must be inactive.");
            int supports = GrailFloatingText.NotificationApi.SupportCalls;
            Time.unscaledTime += 30.0f;
            Check(!plugin.TryBindLessonProvider() && GrailFloatingText.NotificationApi.SupportCalls == supports,
                "Unsupported providers must not be probed again on later hits.");
            GrailFloatingText.NotificationApi.Supported = true;
            registry[ProviderGuid].Instance = new GrailFloatingText.Provider();
            Check(plugin.TryBindLessonProvider(), "A late or replaced compatible provider must bind.");
            supports = GrailFloatingText.NotificationApi.SupportCalls;
            Check(plugin.TryBindLessonProvider() && GrailFloatingText.NotificationApi.SupportCalls == supports,
                "Successful binding must reuse delegates.");
            var feedback = new PendingDamageFeedback { Multiplier = 1.0f, Lessons = new List<CombatLesson> {
                new CombatLesson { Id = "test", Text = "Test", Icon = "combat" } } };
            plugin.ShowResolvedCombatLesson(feedback, true, false);
            Check(GrailFloatingText.NotificationApi.ShowCalls == 1, "Compatible providers must receive lessons.");
            GrailFloatingText.NotificationApi.FailDelivery = true;
            plugin.ShowResolvedCombatLesson(feedback, true, false);
            int stateCalls = GrailFloatingText.NotificationApi.StateCalls;
            plugin.ShowResolvedCombatLesson(feedback, true, false);
            Check(GrailFloatingText.NotificationApi.StateCalls == stateCalls, "Delivery failures must respect the cooldown.");
            GrailFloatingText.NotificationApi.FailDelivery = false;
            Time.unscaledTime += 11.0f;
            plugin.ShowResolvedCombatLesson(feedback, true, false);
            Check(GrailFloatingText.NotificationApi.ShowCalls == 2, "Transient delivery failures must recover.");
            registry.Clear();
            Check(!plugin.TryBindLessonProvider() && plugin._showLesson == null, "Removed providers must release old delegates.");

            var npc = new NpcElement();
            var template = new StatusTemplate();
            npc.StatusStats.InvulnerableToStatuses.Add(new TemplateReference { Template = template });
            var statuses = new CharacterStatuses { ParentModel = npc };
            var source = new StatusSourceInfo { GetSourceCharacter = Hero.Current };
            var result = new CharacterStatuses.AddResult { type = StatusAddType.None };
            int reads = registry.Reads;
            template.IsPositive = true;
            SteelAndBonePlugin.StatusImmunityLessonPatch.Postfix(statuses, template, source, result);
            template.IsPositive = false;
            result.type = StatusAddType.Added;
            SteelAndBonePlugin.StatusImmunityLessonPatch.Postfix(statuses, template, source, result);
            result.type = StatusAddType.None;
            source.GetSourceCharacter = new object();
            SteelAndBonePlugin.StatusImmunityLessonPatch.Postfix(statuses, template, source, result);
            source.GetSourceCharacter = Hero.Current;
            npc.IsSummonOrAlly = true;
            SteelAndBonePlugin.StatusImmunityLessonPatch.Postfix(statuses, template, source, result);
            Check(registry.Reads == reads, "Irrelevant statuses must not probe the optional provider.");
            npc.IsSummonOrAlly = false;
            registry[ProviderGuid] = new BepInEx.PluginInfo { Instance = new GrailFloatingText.Provider() };
            SteelAndBonePlugin.StatusImmunityLessonPatch.Postfix(statuses, template, source, result);
            Check(GrailFloatingText.NotificationApi.ShowCalls == 3, "Confirmed player-caused immunity must still teach.");
            plugin._showCombatLessons.Value = false;
            reads = registry.Reads;
            SteelAndBonePlugin.StatusImmunityLessonPatch.Postfix(statuses, template, source, result);
            Check(registry.Reads == reads, "Disabled lessons must not probe the provider.");
        }
    }
}
