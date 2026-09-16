using System;
using System.Reflection;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace SoulAndService
{
    internal static class EyesEncounterCompatibility
    {
        private const string PluginGuid = "ks.tgfoa.eyes-in-the-dark";
        private static object _provider;
        private static Func<object, bool> _isPassiveStalker;

        internal static void Patch(Harmony harmony)
        {
            // One exact native targeting boundary covers autonomous selection,
            // retained targets, native fallback and dependent summons. Explicit
            // orders remain valid without rewriting anybody's faction.
            MethodInfo method = AccessTools.Method(typeof(WithFactionUtils), "WantToFight",
                new[] { typeof(NpcElement), typeof(NpcElement) });
            if (method == null)
                throw new MissingMethodException("Native summon targeting boundary changed.");
            harmony.Patch(method, postfix: new HarmonyMethod(
                typeof(EyesEncounterCompatibility), nameof(AfterWantToFight)));
        }

        private static void AfterWantToFight(NpcElement __0, NpcElement __1, ref bool __result)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            NpcHeroSummon root;
            if (__result && plugin != null && plugin.IsEnabled
                && SummonerRuntime.TryGetServingRoot(__0, out root)
                && !SummonRuntime.HasExplicitTarget(root, __1)
                && IsPassiveStalker(__1))
                __result = false;
        }

        internal static bool IsPassiveStalker(object target)
        {
            BepInEx.PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(PluginGuid, out info)
                || info == null || info.Instance == null)
            {
                Shutdown();
                return false;
            }
            if (!ReferenceEquals(_provider, info.Instance))
            {
                _provider = info.Instance;
                _isPassiveStalker = null;
                try
                {
                    Type api = info.Instance.GetType().Assembly.GetType(
                        "EyesInTheDark.EyesInTheDarkEncounterApi", false);
                    PropertyInfo version = api?.GetProperty("ContractVersion", BindingFlags.Public | BindingFlags.Static);
                    MethodInfo query = api?.GetMethod("IsPassiveStalker", BindingFlags.Public | BindingFlags.Static,
                        null, new[] { typeof(object) }, null);
                    if (version != null && version.PropertyType == typeof(int)
                        && (int)version.GetValue(null, null) == 1 && query != null
                        && query.ReturnType == typeof(bool))
                        _isPassiveStalker = (Func<object, bool>)Delegate.CreateDelegate(typeof(Func<object, bool>), query);
                }
                catch (Exception exception) { Disable(exception); }
            }
            try { return _isPassiveStalker != null && _isPassiveStalker(target); }
            catch (Exception exception)
            {
                Disable(exception);
                return false;
            }
        }

        private static void Disable(Exception exception)
        {
            _isPassiveStalker = null;
            SoulAndServicePlugin.Instance?.LogWarning(
                "Optional Eyes encounter targeting is unavailable: " + exception.GetBaseException().Message);
        }

        internal static void Shutdown()
        {
            _provider = null;
            _isPassiveStalker = null;
        }
    }
}
