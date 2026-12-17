using System;
using Awaken.TG.Main.Locations;
using Awaken.Utility;
using HarmonyLib;

namespace SoulAndService
{
    internal static class SummonNameRuntime
    {
        private const string GreenKnightTemplateGuid = "0bc2551e1e3df0c43a781bba29d2c330";
        private const string GreenKnightNameKey = "npc_GreenKnight";
        private static bool _reportedCorrection;

        internal static void Patch(Harmony harmony)
        {
            var getter = AccessTools.PropertyGetter(typeof(Location), "DisplayName");
            if (getter == null)
            {
                throw new MissingMethodException(typeof(Location).FullName, "get_DisplayName");
            }
            harmony.Patch(getter, postfix: new HarmonyMethod(
                typeof(SummonNameRuntime), nameof(AfterGetDisplayName)));
        }

        internal static void Shutdown()
        {
            _reportedCorrection = false;
        }

        private static void AfterGetDisplayName(Location __instance, ref string __result)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || !plugin.IsEnabled || plugin.KeepVanillaSummonsEffective
                || __instance == null
                || __instance.Template == null
                || !string.Equals(__instance.Template.GUID, GreenKnightTemplateGuid,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Preserve real translations and explicit names. Never humanize every
            // NPC identifier or alter the distinct story Green Knight template.
            string nativeName = __result == null ? string.Empty : __result.Trim();
            if (nativeName.Length != 0
                && !string.Equals(nativeName, "The_Green_Knight", StringComparison.Ordinal)
                && !string.Equals(nativeName, "Spec_Summon_GreenKnight", StringComparison.Ordinal)
                && !string.Equals(nativeName, "Summon_GreenKnight", StringComparison.Ordinal))
            {
                return;
            }

            string translatedName;
            try
            {
                translatedName = LocalizationHelper.Translate(GreenKnightNameKey);
            }
            catch
            {
                // Name reads can precede localization readiness. Do not cache the
                // fallback: the next read must retry the active language.
                translatedName = null;
            }
            __result = string.IsNullOrWhiteSpace(translatedName)
                ? "Sir Bertilak"
                : translatedName.Trim();
            if (!_reportedCorrection)
            {
                _reportedCorrection = true;
                plugin.LogDiagnostic("Summon name corrected: template=" + GreenKnightTemplateGuid
                    + "; native=" + nativeName.Replace("\r", " ").Replace("\n", " ")
                    + "; localization=" + GreenKnightNameKey + "; resolved=" + __result + ".");
            }
        }
    }
}
