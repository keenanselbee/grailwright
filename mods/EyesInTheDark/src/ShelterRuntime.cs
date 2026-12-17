using System;
using System.Collections.Generic;
using System.Reflection;
using Awaken.TG.Assets;
using Awaken.TG.Graphics.Scene;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.MVC.UI.Universal;
using Awaken.TG.Main.Crafting.Fireplace;
using Awaken.TG.Main.Fights;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.General.Configs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items.Attachments;
using Awaken.TG.Main.Heroes.Resting;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Actions;
using Awaken.TG.Main.Locations.Attachments.Elements;
using Awaken.TG.Main.Locations.Setup;
using Awaken.TG.Main.Scenes;
using Awaken.TG.Main.Scenes.SceneConstructors;
using Awaken.TG.Main.Timing;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Pathfinding;
using UnityEngine;

namespace EyesInTheDark
{
    public sealed partial class EyesInTheDarkPlugin
    {
        private const string PortableCampItemGuid = "7ac0674f2987ae84ba88b5895d7fc11a";
        private const string PortableCampLocationGuid = "24ca35bcbb7064b4785b92da79015c9b";
        private static readonly FieldInfo ShelterPortalTarget =
            AccessTools.Field(typeof(Portal), "_targetScene");
        private static readonly FieldInfo ShelterCampTalkData =
            AccessTools.Field(typeof(WyrdRepellingFireplaceUI), "_talkData");
        private static readonly FieldInfo ShelterRecallControl =
            AccessTools.Field(typeof(VWyrdRepellingFireplaceUI), "recallPet");
        private static readonly MethodInfo ShelterRecallSetActive =
            ShelterRecallControl == null ? null
                : AccessTools.Method(ShelterRecallControl.FieldType, "SetActive", new[] { typeof(bool) });

        private ConfigEntry<bool> _indoorCamping;
        private ConfigEntry<bool> _localRestDanger;
        private ConfigEntry<bool> _combatDoorEscape;
        private ConfigEntry<float> _localRestChance;
        private ConfigEntry<float> _localRestRadius;
        private bool _shelterReady;
        private bool _shelterRestHooksReady;
        private RestPopupUI _shelterRestPopup;
        private ShelterWake _shelterWake;

        private sealed class ShelterWake
        {
            internal Hero Hero;
            internal WeakReference Enemy;
            internal string SceneGuid;
            internal long StartMinute;
            internal float Hours;
            internal bool Committed;
            internal float Age;
            internal float StableSeconds;
        }

        private void BindShelterConfig()
        {
            _indoorCamping = Config.Bind("Rest and Refuge", "IndoorCamping", true,
                UiDescription("Allow the ordinary portable bonfire in reviewed interiors and dungeons. Native placement, combat, upgrades and saving rules still apply. Companion conversation and pet recall stay outdoors. Disable Interior Bonfire when using this feature.",
                    "Rest and Refuge", "Indoor Camping", 13, 10));
            _localRestDanger = Config.Bind("Rest and Refuge", "LocalRestDanger", true,
                UiDescription("Existing nearby hostile inhabitants can interrupt indoor rest. Requires a clear direct walking route and visibility; does not spawn enemies. Clearing the area removes this added danger until enemies return. Independent of the outdoor gameplay preset.",
                    "Rest and Refuge", "Nearby Enemies Can Interrupt Rest", 13, 20));
            _localRestChance = Config.Bind("Rest and Refuge", "LocalRestChancePerHour", 20f,
                UiDescription("Interruption chance per game hour for each eligible nearby enemy, counting at most four. Fixed game-time checks prevent opening or splitting rest from giving a fresh roll. Native interruptions still apply.",
                    "Rest and Refuge", "Chance per Enemy per Hour (%)", 13, 30,
                    new AcceptableValueRange<float>(0f, 100f)));
            _localRestRadius = Config.Bind("Rest and Refuge", "LocalRestRadius", 35f,
                UiDescription("Maximum distance in metres for nearby indoor enemies. Walls, closed doors, separate floors and missing navigation still exclude an enemy even within this distance.",
                    "Rest and Refuge", "Nearby Enemy Distance", 13, 40,
                    new AcceptableValueRange<float>(10f, 60f)));
            _combatDoorEscape = Config.Bind("Rest and Refuge", "CombatDoorEscape", true,
                UiDescription("Allow ordinary doors between reviewed outdoor regions and interiors during combat. Locks, item requirements and story portal overrides remain authoritative. Does not enable fast travel or end combat.",
                    "Rest and Refuge", "Escape Through Ordinary Doors", 13, 50));
        }

        private void PatchShelter()
        {
            try
            {
                if (!_shelterRestHooksReady || ShelterPortalTarget == null || ShelterCampTalkData == null
                    || ShelterRecallControl == null || ShelterRecallSetActive == null)
                    throw new MissingMemberException("indoor camping metadata changed");
                PatchShelterMethod(AccessTools.PropertyGetter(typeof(ItemPlaceLocation), "SceneRequirementFulfilled"),
                    null, nameof(ShelterPatch.AfterPlacementScene));
                PatchShelterMethod(AccessTools.PropertyGetter(typeof(TravelAction), "DisableInCombat"),
                    null, nameof(ShelterPatch.AfterDisableInCombat));
                PatchShelterMethod(AccessTools.Method(typeof(WyrdRepellingFireplaceUI), "SpawnForedweller", new[] { typeof(Vector3) }),
                    nameof(ShelterPatch.BeforeCampCompanion), null);
                PatchShelterMethod(AccessTools.Method(typeof(WyrdRepellingFireplaceUI), "RecallPet", Type.EmptyTypes),
                    nameof(ShelterPatch.BeforeCampCompanion), null);
                PatchShelterMethod(AccessTools.Method(typeof(VWyrdRepellingFireplaceUI), "RefreshActions", Type.EmptyTypes),
                    null, nameof(ShelterPatch.AfterCampActions));
                // Cap BEFORE the native query: its spawner checks have side effects.
                PatchShelterMethod(AccessTools.Method(typeof(GameRealTime), "WillSkipTimeBeInterrupted",
                    new[] { typeof(float), typeof(bool), typeof(float).MakeByRefType() }),
                    nameof(ShelterPatch.BeforeInterruptionQuery), nameof(ShelterPatch.AfterInterruptionQuery));
                MethodInfo rest = AccessTools.Method(typeof(RestPopupUI), "Rest", Type.EmptyTypes);
                if (rest == null) throw new MissingMethodException("RestPopupUI.Rest");
                _harmony.Patch(rest, finalizer: new HarmonyMethod(typeof(ShelterPatch), nameof(ShelterPatch.FinishRest)));
                _shelterReady = true;
                if (Chainloader.PluginInfos.ContainsKey("SkyKDG.InteriorBonfire"))
                    Logger.LogWarning("Interior Bonfire overlaps Indoor Camping. Disable one indoor-camping feature; both mods' native restrictions cannot be guaranteed together.");
            }
            catch (Exception exception)
            {
                _shelterReady = false;
                Logger.LogError("Rest and refuge hooks unavailable; added shelter features disabled: "
                    + exception.GetBaseException().Message);
            }
        }

        private void PatchShelterMethod(MethodInfo target, string prefix, string postfix)
        {
            if (target == null) throw new MissingMethodException("rest and refuge native target");
            _harmony.Patch(target,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(ShelterPatch), prefix),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(ShelterPatch), postfix));
        }

        private bool ShelterEnabled()
        {
            return _shelterReady && IsFeatureEnabled()
                && !Grailwright.Shared.BorrowedHeroContext.IsActive;
        }

        private static bool TryShelterLocation(SceneReference scene, out ShelterLocation location)
        {
            location = null;
            if (scene == null || CommonReferences.Get == null) return false;
            SceneConfig config = CommonReferences.Get.SceneConfigs.GetSceneConfig(scene);
            return config != null && ShelterCatalog.TryGet(config.GUID, config.sceneName,
                config.openWorld, config.allowWyrdNight, config.additive, config.prologue, out location);
        }

        private bool TryCurrentShelter(out ShelterLocation location)
        {
            location = null;
            if (!ShelterEnabled()) return false;
            RuntimeContext context = SampleContext();
            NightObservation observation = context.Observation;
            if (!observation.HasPlayableHero || observation.AtTitleScreen || observation.IsLoading
                || observation.IsTransitioning || observation.IsTraveling || !observation.SceneInitialized)
                return false;
            SceneService scenes = World.Services.TryGet<SceneService>();
            return scenes != null && TryShelterLocation(scenes.ActiveSceneRef, out location);
        }

        private bool IsIndoorPortableCamp(WyrdRepellingFireplaceUI camp)
        {
            if (camp == null || camp.HasBeenDiscarded || !ShelterEnabled()) return false;
            var data = (WyrdRepellingFireplaceUI.TalkData)ShelterCampTalkData.GetValue(camp);
            var location = data.fireplaceLocation;
            ShelterLocation shelter;
            return location != null && !location.HasBeenDiscarded
                && location.Initializer is RuntimeLocationInitializer
                && location.Template != null && location.Template.GUID == PortableCampLocationGuid
                && TryCurrentShelter(out shelter) && shelter.IsIndoor
                && location.CurrentDomain == Domain.CurrentScene();
        }

        private void PrepareShelterRest(RestPopupUI popup)
        {
            ResetShelterRest();
            ShelterLocation location;
            if (popup == null || !_localRestDanger.Value || !TryCurrentShelter(out location)
                || !location.IsIndoor) return;
            Hero hero = Hero.Current;
            GameRealTime time = World.Any<GameRealTime>();
            if (hero == null || !hero.IsAlive || hero.IsInCombat() || time == null
                || popup.HourValueChange <= 0 || popup.HourValueChange > 24) return;
            int count = 0;
            NpcElement selected = null;
            // Cheap filtering first; bound navigation work to the closest 32 actors.
            var candidates = new List<NpcElement>();
            foreach (NpcElement npc in World.All<NpcElement>())
                if (IsShelterEnemy(npc, hero, true)) candidates.Add(npc);
            candidates.Sort((left, right) => (left.Coords - hero.Coords).sqrMagnitude
                .CompareTo((right.Coords - hero.Coords).sqrMagnitude));
            for (int i = 0; i < Math.Min(32, candidates.Count); i++)
            {
                NpcElement npc = candidates[i];
                if (!HasDirectShelterRoute(npc, hero)) continue;
                if (selected == null) selected = npc;
                if (++count == ShelterRestPolicy.MaximumContributors) break;
            }
            long minute = time.WeatherTime.Date.Ticks / TimeSpan.TicksPerMinute;
            int interruptMinutes;
            LogDiagnostic("Indoor rest: " + location.Name + "; eligible nearby enemies=" + count
                + "; candidate scan=" + candidates.Count + "; requested hours=" + popup.HourValueChange);
            if (!ShelterRestPolicy.TryFindInterruption(location.Guid, minute, popup.HourValueChange * 60,
                count, _localRestChance.Value, out interruptMinutes)) return;
            _shelterRestPopup = popup;
            _shelterWake = new ShelterWake
            {
                Hero = hero,
                Enemy = new WeakReference(selected),
                SceneGuid = location.Guid,
                StartMinute = minute,
                // Native SkipWeatherTime floors hours * 60; avoid floating point underflow.
                Hours = Math.Min(popup.HourValueChange, (interruptMinutes + 0.001f) / 60f)
            };
        }

        private bool IsShelterEnemy(NpcElement npc, Hero hero, bool planning)
        {
            if (npc == null || npc.HasBeenDiscarded || !npc.HasCompletelyInitialized
                || !npc.IsOnSceneWithDomain(Domain.CurrentScene()) || !npc.IsAlive || npc.IsDying
                || npc.IsUnique || npc.StoryOnDeath != null || npc.IsSummonOrAlly || !npc.IsHostileToHero()
                || npc.ParentModel == null || npc.ParentModel.HasBeenDiscarded
                || npc.ParentModel.HasElement<GameplayUniqueLocation>()
                || npc.ParentModel.HasElement<DialogueAction>()
                || !npc.WantToFight(hero) || !npc.CanEnterCombat(false)
                || npc.NpcAI == null || !npc.NpcAI.Working || npc.NpcAI.InCombat
                || npc.NpcAI.InReturningToSpawn
                || (npc.NpcPresence != null && (!npc.NpcPresence.Available || !npc.NpcPresence.Attached))
                || npc.Movement == null || npc.Movement.Controller == null
                || !npc.Movement.Controller.enabled) return false;
            Vector3 delta = npc.Coords - hero.Coords;
            if (delta.sqrMagnitude > _localRestRadius.Value * _localRestRadius.Value
                || Math.Abs(delta.y) > 4f) return false;
            foreach (Invisibility invisibility in hero.Elements<Invisibility>())
            {
                if (planning && invisibility is HeroFireplaceInvisibility) continue;
                if (invisibility.BlocksPerception(npc)) return false;
            }
            return true;
        }

        private static bool HasDirectShelterRoute(NpcElement npc, Hero hero)
        {
            if (AstarPath.active == null || npc.NpcAI.CanSee(hero.AIEntity, throughAI: false) == VisibleState.Covered)
                return false;
            NNInfo start = AstarPath.active.GetNearest(npc.Coords, NNConstraint.Walkable);
            NNInfo end = AstarPath.active.GetNearest(hero.Coords, NNConstraint.Walkable);
            if (start.node == null || end.node == null || !start.node.Walkable || !end.node.Walkable
                || start.node.GraphIndex != end.node.GraphIndex || start.node.Area != end.node.Area
                || (start.position - npc.Coords).sqrMagnitude > 2.25f
                || (end.position - hero.Coords).sqrMagnitude > 2.25f) return false;
            var graph = AstarPath.active.data.graphs[start.node.GraphIndex] as IRaycastableGraph;
            // Connected nodes alone can be on opposite sides of a locked door or a long detour.
            return graph != null && !graph.Linecast(start.position, end.position);
        }

        private void ResetShelterRest()
        {
            _shelterRestPopup = null;
            _shelterWake = null;
        }

        private void TickShelterRest()
        {
            ShelterWake wake = _shelterWake;
            if (wake == null || !wake.Committed) return;
            try
            {
                Hero hero = Hero.Current;
                SceneService scenes = World.Services.TryGet<SceneService>();
                ShelterLocation location;
                if (!ShelterEnabled() || !_localRestDanger.Value || hero != wake.Hero
                    || hero == null || !hero.IsAlive || hero.HasBeenDiscarded
                    || scenes == null || !TryShelterLocation(scenes.ActiveSceneRef, out location)
                    || location.Guid != wake.SceneGuid)
                {
                    ResetShelterRest();
                    return;
                }
                NightObservation observation = SampleContext().Observation;
                if (observation.IsLoading || observation.AtTitleScreen)
                {
                    ResetShelterRest();
                    return;
                }
                if (Time.timeScale <= 0f) return;
                wake.Age += Time.unscaledDeltaTime;
                if (wake.Age > 15f || hero.IsInCombat())
                {
                    ResetShelterRest();
                    return;
                }
                GameRealTime time = World.Any<GameRealTime>();
                if (observation.IsResting || observation.IsTransitioning || observation.IsTraveling
                    || !observation.SceneInitialized || IsLiveModel(World.Any<FireplaceUI>())
                    || IsLiveModel(World.Any<MapInteractabilityBlocker>()) || time == null
                    || time.WeatherTime.Date.Ticks / TimeSpan.TicksPerMinute
                        < wake.StartMinute + (int)(wake.Hours * 60f))
                {
                    wake.StableSeconds = 0f;
                    return;
                }
                wake.StableSeconds += Time.unscaledDeltaTime;
                if (wake.StableSeconds < 0.35f) return;
                NpcElement npc = wake.Enemy.Target as NpcElement;
                ResetShelterRest();
                if (!IsShelterEnemy(npc, hero, false) || !HasDirectShelterRoute(npc, hero))
                {
                    LogDiagnostic("Indoor rest wake cancelled: the original inhabitant is no longer eligible or reachable.");
                    return;
                }
                npc.NpcAI.EnterCombatWith(hero, false);
                LogDiagnostic("Indoor rest wake: existing inhabitant combat=" + npc.NpcAI.InCombat
                    + "; target is hero=" + (npc.GetCurrentTarget() == hero));
            }
            catch (Exception exception)
            {
                ResetShelterRest();
                Logger.LogWarning("Indoor rest wake cancelled: " + exception.GetBaseException().Message);
            }
        }

        private static class ShelterPatch
        {
            internal static void AfterPlacementScene(ItemPlaceLocation __instance, ref bool __result)
            {
                if (__result || Instance == null) return;
                try
                {
                    ShelterLocation location;
                    if (Instance._indoorCamping.Value && __instance.ParentModel.Owner == Hero.Current
                        && __instance.ParentModel.Template.GUID == PortableCampItemGuid
                        && Instance.TryCurrentShelter(out location) && location.IsIndoor) __result = true;
                }
                catch (Exception exception) { Instance.LogDiagnostic("Indoor placement left native: " + exception.Message); }
            }

            internal static void AfterDisableInCombat(TravelAction __instance, ref bool __result)
            {
                if (!__result || Instance == null) return;
                try
                {
                    ShelterLocation source, destination;
                    Portal portal = __instance.ParentModel;
                    if (!Instance._combatDoorEscape.Value || portal == null || portal.HasBeenDiscarded
                        || !portal.IsFrom || portal.IsHiddenFromUI
                        || !Instance.TryCurrentShelter(out source)
                        || portal.ParentModel.CurrentDomain != Domain.CurrentScene()) return;
                    foreach (IPortalOverride special in portal.Elements<IPortalOverride>()) return;
                    if (TryShelterLocation(ShelterPortalTarget.GetValue(portal) as SceneReference, out destination)
                        && source.IsIndoor != destination.IsIndoor) __result = false;
                }
                catch (Exception exception) { Instance.LogDiagnostic("Combat door left native: " + exception.Message); }
            }

            internal static bool BeforeCampCompanion(WyrdRepellingFireplaceUI __instance)
            {
                try { return Instance == null || !Instance.IsIndoorPortableCamp(__instance); }
                catch { return true; }
            }

            internal static void AfterCampActions(VWyrdRepellingFireplaceUI __instance)
            {
                try
                {
                    if (Instance != null && Instance.IsIndoorPortableCamp(__instance.Target as WyrdRepellingFireplaceUI))
                        ShelterRecallSetActive.Invoke(ShelterRecallControl.GetValue(__instance), new object[] { false });
                }
                catch (Exception exception) { Instance?.LogDiagnostic("Indoor camp controls: " + exception.Message); }
            }

            internal static void BeforeInterruptionQuery(ref float skipTimeInHours, out ShelterWake __state)
            {
                __state = null;
                EyesInTheDarkPlugin plugin = Instance;
                ShelterWake wake = plugin?._shelterWake;
                if (wake == null || plugin._shelterRestPopup == null || wake.Committed
                    || !plugin.ShelterEnabled() || !plugin._localRestDanger.Value
                    || float.IsNaN(skipTimeInHours) || float.IsInfinity(skipTimeInHours)
                    || skipTimeInHours < wake.Hours) return;
                __state = wake;
                skipTimeInHours = wake.Hours;
            }

            internal static void AfterInterruptionQuery(ShelterWake __state,
                ref float skipTimeInHoursTillInterrupt, ref bool __result)
            {
                // Any native interruption inside the capped horizon owns the wake.
                if (__state == null || __result || Instance == null
                    || Instance._shelterWake != __state) return;
                skipTimeInHoursTillInterrupt = __state.Hours;
                __result = true;
                __state.Committed = true;
            }

            internal static void FinishRest(Exception __exception)
            {
                if (Instance == null) return;
                Instance._shelterRestPopup = null;
                if (__exception != null || Instance._shelterWake == null || !Instance._shelterWake.Committed)
                    Instance.ResetShelterRest();
            }
        }
    }
}
