using System;
using System.Collections.Generic;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Statuses;
using Awaken.TG.Main.Skills;
using HarmonyLib;
using UnityEngine;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private const string PoisonRingTemplateGuid = "0229a18fa3f54c64092b10831807f911";
        private const string PoisonRingGraphGuid = "3cc098a10aab6374aaa50c8404c77996";
        private const string FrozenTemplateGuid = "ce04dd082f5464144b47788c07584172";
        private readonly Dictionary<Status, NpcElement> _playerFreezes = new Dictionary<Status, NpcElement>();
        private readonly Dictionary<NpcElement, float> _freezeRecovery = new Dictionary<NpcElement, float>();

        private void EnterBorrowedHero(Hero hero)
        {
            RemoveDifficultyStatTweaks(hero);
            RefreshCampaignLogistics();
            RefreshEquipmentBalance();
            RemoveAllEnemySightRangeTweaks();
            RemoveAllEnemyMovementSpeedTweaks();
            ClearPotionPoisoningBuckets(hero);
            if (_activePotionPoisoningDrainStatus != null && !_activePotionPoisoningDrainStatus.HasBeenDiscarded)
                _activePotionPoisoningDrainStatus.Discard();
            _activePotionPoisoningDrainStatus = null;
            _activePotionPoisoningDrainHero = null;
            _activePotionPoisoningDrainBuckets = PotionPoisoningBucket.None;
            _pendingPotionPoisoningPenaltyBuckets = PotionPoisoningBucket.None;
            _potionPoisoningHealthDrainRemaining = 0.0f;
            _potionPoisoningManaDrainRemaining = 0.0f;
            _potionPoisoningStaminaDrainRemaining = 0.0f;
            _pendingDamageFeedback.Clear();
            _playerFreezes.Clear();
            _freezeRecovery.Clear();
            try { if (TryBindLessonProvider()) _cancelLessons(PluginGuid); }
            catch { _showLesson = null; }
            RefreshPlayerArmorDisplay();
        }

        private void LeaveBorrowedHero()
        {
            ReapplyDifficultyStatTweaks();
            RefreshCampaignLogistics();
            RefreshEquipmentBalance();
            RefreshEnemyRuntimeTweaks();
            RefreshPlayerArmorDisplay();
        }

        private void PatchEncounterBalance()
        {
            _harmony.Patch(AccessTools.Method(typeof(Skill), "GetVariable", new[] { typeof(string), typeof(ICharacter) }),
                postfix: new HarmonyMethod(typeof(PoisonRingVariablePatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(CharacterStatuses), "AddStatus"),
                prefix: new HarmonyMethod(typeof(FreezeApplicationPatch), "Prefix"),
                postfix: new HarmonyMethod(typeof(FreezeApplicationPatch), "Postfix"));
            _harmony.Patch(AccessTools.DeclaredMethod(typeof(Status), "OnDiscard"),
                prefix: new HarmonyMethod(typeof(FreezeEndedPatch), "Prefix"));
        }

        private static class PoisonRingVariablePatch
        {
            private static void Postfix(Skill __instance, string __0, ref float? __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin.ItemTweaksAreEnabled()
                    || (__0 != "BonusDamageMultiplier" && __0 != "BonusDamageGain" && __0 != "BonusDamageCalculated")
                    || __instance.Graph == null || __instance.Graph.GUID != PoisonRingGraphGuid) return;
                Item item = __instance.SourceItem;
                if (item?.Template == null || item.Template.GUID != PoisonRingTemplateGuid) return;
                // Query the instance rather than mutating the graph shared by other equipment.
                __result = __0 == "BonusDamageGain" ? 0.0f : 0.50f;
            }
        }

        private bool IsProtectedPlayerFreeze(CharacterStatuses statuses, StatusTemplate template, StatusSourceInfo source)
        {
            if (!DifficultyModifiersAreEnabled() || template == null || template.GUID != FrozenTemplateGuid) return false;
            Hero hero = Hero.Current;
            ICharacter dealer = source?.GetSourceCharacter;
            if (hero == null || (!ReferenceEquals(dealer, hero) && !SummonOwnership.IsHeroOwned(dealer as NpcElement, hero))) return false;
            NpcElement target = statuses?.ParentModel as NpcElement;
            return target != null && !target.HasBeenDiscarded && target.IsAlive && !target.IsSummonOrAlly
                && target.Template != null && (target.Template.NpcType == NpcType.Elite
                    || target.Template.NpcType == NpcType.MiniBoss || target.Template.NpcType == NpcType.Boss);
        }

        private void UpdateFreezeRecovery()
        {
            if (Hero.Current == null || !DifficultyModifiersAreEnabled())
            {
                _playerFreezes.Clear();
                _freezeRecovery.Clear();
                return;
            }
            if (_playerFreezes.Count > 0)
                foreach (Status status in new List<Status>(_playerFreezes.Keys))
                    if (status.HasBeenDiscarded || _playerFreezes[status].HasBeenDiscarded || !_playerFreezes[status].IsAlive)
                        _playerFreezes.Remove(status);
            if (_freezeRecovery.Count > 0)
                foreach (NpcElement target in new List<NpcElement>(_freezeRecovery.Keys))
                    if (target.HasBeenDiscarded || !target.IsAlive || Time.unscaledTime >= _freezeRecovery[target])
                        _freezeRecovery.Remove(target);
        }

        private static class FreezeApplicationPatch
        {
            private static bool Prefix(CharacterStatuses __instance, StatusTemplate __0, StatusSourceInfo __1,
                ref CharacterStatuses.AddResult __result, out bool __state)
            {
                __state = false;
                SteelAndBonePlugin plugin = Instance;
                // Native Replace discards the old status before returning the replacement.
                // Remember the existing player freeze even when the new source is scripted.
                if (plugin != null && __0?.GUID == FrozenTemplateGuid)
                    foreach (Status status in __instance.AllStatuses)
                        if (!status.HasBeenDiscarded && plugin._playerFreezes.ContainsKey(status)) __state = true;
                if (plugin == null || !plugin.IsProtectedPlayerFreeze(__instance, __0, __1)) return true;
                NpcElement target = (NpcElement)__instance.ParentModel;
                float until;
                bool blocked = plugin._freezeRecovery.TryGetValue(target, out until) && Time.unscaledTime < until;
                foreach (Status status in __instance.AllStatuses)
                    if (!status.HasBeenDiscarded && status.Template?.GUID == FrozenTemplateGuid) blocked = true;
                if (!blocked) return true;
                __result = new CharacterStatuses.AddResult { type = StatusAddType.None };
                return false;
            }

            private static void Postfix(CharacterStatuses __instance, StatusTemplate __0, StatusSourceInfo __1,
                CharacterStatuses.AddResult __result, bool __state)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || __result.newStatus == null || __result.newStatus.HasBeenDiscarded
                    || (!__state && !plugin.IsProtectedPlayerFreeze(__instance, __0, __1))) return;
                NpcElement target = (NpcElement)__instance.ParentModel;
                plugin._playerFreezes[__result.newStatus] = target;
                // Replacement is continuous freezing, so any discard timer starts over
                // when this replacement ends rather than while the target is still frozen.
                plugin._freezeRecovery.Remove(target);
            }
        }

        private static class FreezeEndedPatch
        {
            private static void Prefix(Status __instance, bool fromDomainDrop)
            {
                SteelAndBonePlugin plugin = Instance;
                NpcElement target;
                if (plugin == null || !plugin._playerFreezes.TryGetValue(__instance, out target)) return;
                plugin._playerFreezes.Remove(__instance);
                if (!fromDomainDrop && !target.HasBeenDiscarded && target.IsAlive)
                    plugin._freezeRecovery[target] = Time.unscaledTime + 3.0f;
            }
        }
    }
}
