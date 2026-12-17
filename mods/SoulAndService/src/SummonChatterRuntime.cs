using System;
using System.Collections.Generic;
using Awaken.TG.Main.AI.Barks;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Stories;
using Awaken.TG.MVC;
using HarmonyLib;
using UnityEngine;

namespace SoulAndService
{
    public enum SummonChatterMode
    {
        Normal,
        Reduced,
        Off
    }

    internal static class SummonChatterRuntime
    {
        private const float ReducedIntervalSeconds = 20.0f;
        private static readonly List<Story> ActiveBarks = new List<Story>();
        private static Hero _hero;
        private static float _lastTime;
        private static float _nextBarkTime = float.NegativeInfinity;
        private static int _pendingBarks;

        internal static void Patch(Harmony harmony)
        {
            var method = AccessTools.Method(typeof(BarkElement), "Bark",
                new[] { typeof(string), typeof(BarkElement.BarkType), typeof(bool),
                    typeof(Story).MakeByRefType(), typeof(float?) });
            if (method == null)
            {
                throw new MissingMethodException(typeof(BarkElement).FullName, "Bark");
            }
            harmony.Patch(method,
                prefix: new HarmonyMethod(typeof(SummonChatterRuntime), nameof(BeforeBark)),
                postfix: new HarmonyMethod(typeof(SummonChatterRuntime), nameof(AfterBark)),
                finalizer: new HarmonyMethod(typeof(SummonChatterRuntime), nameof(FinishBark)));
        }

        internal static void Update()
        {
            float now = Time.time;
            if (!ReferenceEquals(_hero, Hero.Current) || now < _lastTime)
            {
                Shutdown();
                _hero = Hero.Current;
            }
            _lastTime = now;
            for (int i = ActiveBarks.Count - 1; i >= 0; i--)
            {
                if (ActiveBarks[i].WasDiscarded)
                {
                    ActiveBarks.RemoveAt(i);
                }
            }
        }

        private static bool BeforeBark(BarkElement __instance, ref Story story,
            ref bool __result, out bool __state)
        {
            __state = false;
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            var npc = __instance.ParentModel;
            var summon = npc == null ? null : npc.TryGetElement<NpcHeroSummon>();
            if (plugin == null || !plugin.enabled || !plugin.FeatureEnabled.Value
                || Hero.Current == null || summon == null || summon is NpcHeroPetAlly
                || !ReferenceEquals(summon.Ally, Hero.Current)
                || !ServantScopeRuntime.IsManagedSummon(summon))
            {
                return true;
            }

            Update();
            SummonChatterMode mode = plugin.SummonChatter.Value;
            if (mode == SummonChatterMode.Off
                || (mode == SummonChatterMode.Reduced
                    && (_pendingBarks > 0 || ActiveBarks.Count > 0
                        || Time.time < _nextBarkTime)))
            {
                story = null;
                __result = false;
                return false;
            }

            // Reserve admission before native story startup, which can call back into barks.
            _pendingBarks++;
            __state = true;
            return true;
        }

        private static void AfterBark(bool __result, Story story, bool __state)
        {
            if (__state && __result && story != null && !story.WasDiscarded)
            {
                ActiveBarks.Add(story);
                _nextBarkTime = Time.time + ReducedIntervalSeconds;
            }
        }

        private static void FinishBark(bool __state)
        {
            // Finalizers also release admission when another patch or native startup throws.
            if (__state && _pendingBarks > 0)
            {
                _pendingBarks--;
            }
        }

        internal static void Shutdown()
        {
            ActiveBarks.Clear();
            _hero = null;
            _lastTime = 0.0f;
            _nextBarkTime = float.NegativeInfinity;
            _pendingBarks = 0;
        }
    }
}
