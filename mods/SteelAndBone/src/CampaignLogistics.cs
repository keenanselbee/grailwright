using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Crafting.Fireplace;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.CharacterSheet.Items;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Weapons;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Locations.Shops;
using Awaken.TG.Main.Locations.Containers;
using Awaken.TG.Main.UI.Popup;
using Awaken.TG.MVC;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private ConfigEntry<float> _buyPriceMultiplier;
        private ConfigEntry<float> _sellPriceMultiplier;
        private ConfigEntry<float> _foodWeightMultiplier;
        private ConfigEntry<float> _potionWeightMultiplier;
        private ConfigEntry<float> _arrowWeightMultiplier;
        private ConfigEntry<float> _equipmentRequirementMultiplier;
        private ConfigEntry<bool> _disableBonfireStashAccess;
        private Hero _logisticsHero;
        private bool _logisticsEnabled;
        private float _logisticsRequirements = float.NaN;
        private float _logisticsFoodWeight = float.NaN;
        private float _logisticsPotionWeight = float.NaN;
        private float _logisticsArrowWeight = float.NaN;
        private static readonly MethodInfo RequirementCacheRefresh =
            AccessTools.Method(typeof(ItemStatsRequirements), "CacheUpdateRequired");
        private static readonly MethodInfo WeightDisplayRefresh =
            AccessTools.Method(typeof(VCHeroWeight), "Refresh");
        private sealed class RequirementFactorState
        {
            internal float Multiplier = float.NaN;
        }
        private static readonly ConditionalWeakTable<ItemStatsRequirements, RequirementFactorState>
            RequirementFactors = new ConditionalWeakTable<ItemStatsRequirements, RequirementFactorState>();

        private void BindCampaignLogistics()
        {
            _buyPriceMultiplier = Config.Bind(
                "Preset Values", "BuyPriceMultiplier", 1.05f,
                ConfigUi("Multiply prices paid by the hero, including buyback. Native minimum unit price and merchant rules remain. Changing this value manually selects Custom.", "Preset - Advanced Logistics", "Buy Price Multiplier", 16, 0, new AcceptableValueRange<float>(1.0f, 5.0f)));

            _sellPriceMultiplier = Config.Bind(
                "Preset Values", "SellPriceMultiplier", 0.95f,
                ConfigUi("Multiply prices received by the hero. Minimum unit price is one coin. Changing this value manually selects Custom.", "Preset - Advanced Logistics", "Sell Price Multiplier", 16, 10, new AcceptableValueRange<float>(0.01f, 1.0f)));

            _foodWeightMultiplier = Config.Bind(
                "Preset Values", "FoodWeightMultiplier", 1.0f,
                ConfigUi("Multiply food and dish weight. A 500 percent increase is 6.0. Weightless items remain weightless. Changing this value manually selects Custom.", "Preset - Advanced Logistics", "Food Weight Multiplier", 16, 20, new AcceptableValueRange<float>(1.0f, 10.0f)));

            _potionWeightMultiplier = Config.Bind(
                "Preset Values", "PotionWeightMultiplier", 2.0f,
                ConfigUi("Multiply potion weight. A 500 percent increase is 6.0. Weightless items remain weightless. Changing this value manually selects Custom.", "Preset - Advanced Logistics", "Potion Weight Multiplier", 16, 30, new AcceptableValueRange<float>(1.0f, 10.0f)));

            _arrowWeightMultiplier = Config.Bind(
                "Preset Values", "ArrowWeightMultiplier", 1.0f,
                ConfigUi("Multiply arrow weight. A 200 percent increase is 3.0. Weightless items remain weightless. Changing this value manually selects Custom.", "Preset - Advanced Logistics", "Arrow Weight Multiplier", 16, 40, new AcceptableValueRange<float>(1.0f, 10.0f)));

            _equipmentRequirementMultiplier = Config.Bind(
                "Preset Values", "EquipmentRequirementMultiplier", 1.0f,
                ConfigUi("Multiply positive equipment attribute requirements and round each up. Zero requirements stay zero. Native penalties and requirement-dependent equipment passives still apply; 5 becomes 8 at 1.50. Changing this value manually selects Custom.", "Preset - Advanced Logistics", "Equipment Requirement Multiplier", 16, 50, new AcceptableValueRange<float>(1.0f, 3.0f)));
            _disableBonfireStashAccess = Config.Bind(
                "Preset Values", "DisableBonfireStashAccess", false,
                ConfigUi("Disable the fireplace/bonfire stash action only. Storage chests and other access routes remain available. Changing this value manually selects Custom.", "Preset - Advanced Logistics", "Disable Bonfire Stash Access", 16, 60));
        }

        private void PatchCampaignLogistics()
        {
            PatchOptionalPostfix(AccessTools.PropertyGetter(typeof(Item), nameof(Item.Weight)),
                typeof(CampaignItemWeightPatch), nameof(CampaignItemWeightPatch.Postfix),
                "Item.Weight", "Custom food, potion and arrow weights");
            PatchOptionalPostfix(AccessTools.PropertyGetter(typeof(ContainerUI), nameof(ContainerUI.CurrentWeight)),
                typeof(CampaignContainerWeightPatch), nameof(CampaignContainerWeightPatch.Postfix),
                "ContainerUI.CurrentWeight", "Custom container weight totals");
            PatchOptionalPostfix(AccessTools.PropertyGetter(typeof(Stat), nameof(Stat.ModifiedValue)),
                typeof(CampaignRequirementsPatch), nameof(CampaignRequirementsPatch.Postfix),
                "Stat.ModifiedValue", "Custom equipment requirements");
            PatchOptionalPrefix(AccessTools.Method(typeof(ItemStatsRequirements), "GetMissingPoints"),
                typeof(CampaignRequirementCachePatch), nameof(CampaignRequirementCachePatch.Prefix),
                "ItemStatsRequirements.GetMissingPoints", "live Custom requirement previews");
            PatchOptionalPrefix(AccessTools.Method(typeof(TradeUtils), nameof(TradeUtils.Price)),
                typeof(CampaignTradePricePatch), nameof(CampaignTradePricePatch.Prefix),
                "TradeUtils.Price", "Custom buying and selling prices");
            PatchOptionalPrefix(AccessTools.Method(typeof(FireplaceUI), nameof(FireplaceUI.OpenHeroStorage)),
                typeof(CampaignBonfireStashPatch), nameof(CampaignBonfireStashPatch.Prefix),
                "FireplaceUI.OpenHeroStorage", "Custom bonfire stash restriction");
            PatchOptionalPostfix(AccessTools.Method(typeof(VCHeroWeight), "OnAttach"),
                typeof(CampaignWeightDisplayPatch), nameof(CampaignWeightDisplayPatch.Postfix),
                "VCHeroWeight.OnAttach", "live Custom inventory weight display");
        }

        private void RefreshCampaignLogistics()
        {
            Hero hero = Hero.Current;
            if (hero == null || hero.HasBeenDiscarded || hero.HeroItems == null)
            {
                _logisticsHero = null;
                return;
            }
            bool active = DifficultyModifiersAreEnabled();
            float requirements = active ? _equipmentRequirementMultiplier.Value : 1.0f;
            float food = active ? _foodWeightMultiplier.Value : 1.0f;
            float potion = active ? _potionWeightMultiplier.Value : 1.0f;
            float arrow = active ? _arrowWeightMultiplier.Value : 1.0f;
            bool ownerChanged = !ReferenceEquals(hero, _logisticsHero) || active != _logisticsEnabled;
            bool requirementsChanged = ownerChanged || requirements != _logisticsRequirements;
            bool weightChanged = ownerChanged || food != _logisticsFoodWeight
                || potion != _logisticsPotionWeight || arrow != _logisticsArrowWeight;
            _logisticsHero = hero;
            _logisticsEnabled = active;
            _logisticsRequirements = requirements;
            _logisticsFoodWeight = food;
            _logisticsPotionWeight = potion;
            _logisticsArrowWeight = arrow;
            if (requirementsChanged && RequirementCacheRefresh != null)
            {
                foreach (Item item in hero.HeroItems.Items)
                {
                    ItemStatsRequirements stats = item.StatsRequirements;
                    if (stats != null)
                        RequirementCacheRefresh.Invoke(stats, new object[] { null });
                }
            }
            if (weightChanged)
            {
                hero.HeroItems.TriggerChange();
                foreach (ContainerUI container in World.All<ContainerUI>())
                    if (!container.HasBeenDiscarded) container.TriggerChange();
            }
        }

        private float CampaignWeightMultiplier(ItemTemplate template, bool isPotion)
        {
            if (template == null) return 1.0f;
            if (isPotion) return _potionWeightMultiplier.Value;
            if (template.IsPlainFood || template.IsDish) return _foodWeightMultiplier.Value;
            return template.IsArrow ? _arrowWeightMultiplier.Value : 1.0f;
        }

        private static class CampaignItemWeightPatch
        {
            public static void Postfix(Item __instance, ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (__result <= 0.0f || __instance?.Template == null
                    || plugin == null || !plugin.DifficultyModifiersAreEnabled()) return;
                __result *= plugin.CampaignWeightMultiplier(__instance.Template, __instance.IsPotion);
            }
        }

        private static class CampaignContainerWeightPatch
        {
            public static void Postfix(ContainerUI __instance, ref float __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin.DifficultyModifiersAreEnabled()) return;
                // Native totals use template weights, including loot not yet spawned as Items.
                // Add only our delta; keep native visibility, quantities and stat-reduction semantics.
                foreach (var data in __instance.SpawningDataItems)
                {
                    ItemTemplate template = data?.ItemTemplate;
                    if (template != null && template.Weight > 0.0f)
                        __result += template.Weight * data.quantity
                            * (plugin.CampaignWeightMultiplier(template, template.IsPotion && !template.IsBuffApplier) - 1.0f);
                }
                if (__instance.Inventory == null) return;
                foreach (Item item in __instance.Inventory.AllItemsVisibleOnUI())
                    if (item.Template.Weight > 0.0f)
                        __result += item.Template.Weight * item.Quantity
                            * (plugin.CampaignWeightMultiplier(item.Template, item.IsPotion) - 1.0f);
            }
        }

        private static class CampaignWeightDisplayPatch
        {
            public static void Postfix(VCHeroWeight __instance)
            {
                if (Hero.Current?.HeroItems == null || WeightDisplayRefresh == null) return;
                ModelExtensions.ListenTo(Hero.Current.HeroItems, Model.Events.AfterChanged,
                    () => WeightDisplayRefresh.Invoke(__instance, null), __instance);
            }
        }

        private static class CampaignRequirementsPatch
        {
            public static void Postfix(Stat __instance, ref float __result)
            {
                if (__result <= 0.0f || !(__instance.Type is ItemRequirementStatType)
                    || !(__instance.Owner is Item)) return;
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin.DifficultyModifiersAreEnabled()) return;
                float multiplier = plugin._equipmentRequirementMultiplier.Value;
                if (!ApproximatelyNeutral(multiplier)) __result = Mathf.Ceil(__result * multiplier);
            }
        }

        private static class CampaignRequirementCachePatch
        {
            public static void Prefix(ItemStatsRequirements __instance, ref bool ____cacheUpdateRequired)
            {
                SteelAndBonePlugin plugin = Instance;
                float multiplier = plugin != null && plugin.DifficultyModifiersAreEnabled()
                    ? plugin._equipmentRequirementMultiplier.Value : 1.0f;
                RequirementFactorState state = RequirementFactors.GetValue(__instance, _ => new RequirementFactorState());
                if (state.Multiplier == multiplier) return;
                state.Multiplier = multiplier;
                // Invalidate lazily for shop/storage previews as well as hero inventory.
                // Equipped-item lifecycle notifications are handled by the explicit refresh above.
                ____cacheUpdateRequired = true;
            }
        }

        internal static int ScaleTradePrice(int unitPrice, int count, float multiplier)
        {
            double unit = Math.Max(1.0, Math.Round(unitPrice * (double)multiplier, MidpointRounding.ToEven));
            return (int)Math.Min(int.MaxValue, unit * count);
        }

        private static class CampaignTradePricePatch
        {
            public static bool Prefix(IMerchant seller, IMerchant buyer, Item item, int count, ref int __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin.DifficultyModifiersAreEnabled()
                    || Hero.Current == null || count <= 0 || seller == null || buyer == null || item == null)
                    return true;
                float multiplier = ReferenceEquals(buyer, Hero.Current) ? plugin._buyPriceMultiplier.Value
                    : ReferenceEquals(seller, Hero.Current) ? plugin._sellPriceMultiplier.Value : 1.0f;
                if (ApproximatelyNeutral(multiplier)) return true;
                // Both displayed price/affordability and the native transaction use this entry point.
                // Scale one unit before quantity so splitting a stack never changes its unit price.
                int unitPrice = seller.SellPriceProviderFor(item).SellPrice(buyer, item);
                __result = ScaleTradePrice(unitPrice, count, multiplier);
                return false;
            }
        }

        private static class CampaignBonfireStashPatch
        {
            public static bool Prefix(FireplaceUI __instance, ref Model __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin.DifficultyModifiersAreEnabled()
                    || !plugin._disableBonfireStashAccess.Value) return true;
                // Return a real overlay model to the native fireplace view, whose close callback
                // restores its visibility. Direct storage/chest actions remain untouched.
                __instance.UpdateUiVisibility(false);
                __result = PopupUI.SpawnNoChoicePopup(typeof(VSmallPopupUI),
                    "Bonfire stash access is disabled by your Custom settings. Use a storage chest or disable this restriction.",
                    "Bonfire Stash");
                return false;
            }
        }
    }
}
