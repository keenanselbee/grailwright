using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Awaken.TG.Main.Crafting.Fireplace;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Weapons;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Locations.Shops;
using Awaken.TG.Main.Locations.Containers;
using Awaken.TG.Main.UI.Popup;
using Awaken.TG.MVC;
using BepInEx.Configuration;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        public static SteelAndBonePlugin Instance;
        internal ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
        internal ConfigEntry<bool> _difficultyModifiersEnabled = new ConfigEntry<bool>(true);
        private ConfigFile Config = new ConfigFile();
        private static object ConfigUi(params object[] values) { return new object(); }
        private void PatchOptionalPostfix(params object[] values) { }
        private void PatchOptionalPrefix(params object[] values) { }

        // PRODUCTION_GATE_METHODS

        internal void Initialize() { BindCampaignLogistics(); }
        internal void Configure(float food = 1f, float potion = 1f, float arrow = 1f,
            float requirements = 1f, float buy = 1f, float sell = 1f, bool stash = false)
        {
            _foodWeightMultiplier.Value = food;
            _potionWeightMultiplier.Value = potion;
            _arrowWeightMultiplier.Value = arrow;
            _equipmentRequirementMultiplier.Value = requirements;
            _buyPriceMultiplier.Value = buy;
            _sellPriceMultiplier.Value = sell;
            _disableBonfireStashAccess.Value = stash;
        }
        internal void Refresh() { RefreshCampaignLogistics(); }
        internal static void CheckRequirementCache(ItemStatsRequirements requirements, ref bool dirty)
        { CampaignRequirementCachePatch.Prefix(requirements, ref dirty); }
        internal static void AttachWeightView(Awaken.TG.Main.Heroes.CharacterSheet.Items.VCHeroWeight view)
        { CampaignWeightDisplayPatch.Postfix(view); }
        internal static float Weight(Item item, float result) { CampaignItemWeightPatch.Postfix(item, ref result); return result; }
        internal static float ContainerWeight(ContainerUI container, float result)
        { CampaignContainerWeightPatch.Postfix(container, ref result); return result; }
        internal static float Requirement(Stat stat, float result) { CampaignRequirementsPatch.Postfix(stat, ref result); return result; }
        internal static bool Price(IMerchant seller, IMerchant buyer, Item item, int count, ref int result)
        { return CampaignTradePricePatch.Prefix(seller, buyer, item, count, ref result); }
        internal static bool Stash(FireplaceUI fireplace, ref Model result)
        { return CampaignBonfireStashPatch.Prefix(fireplace, ref result); }
    }

    public static class CampaignLogisticsHarness
    {
        public static void Run()
        {
            TestBoundDefaults();
            TestWeightsAndRequirements();
            TestContainerWeights();
            TestContainerRefresh();
            TestTradePrices();
            TestStash();
            TestRefresh();
            TestLazyRequirementCache();
            TestDelayedInventoryReadiness();
            Console.WriteLine("Steel and Bone campaign logistics executable regressions passed.");
        }
        private static SteelAndBonePlugin Setup(bool neutral = true)
        {
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            Hero.Current = new Hero();
            var plugin = new SteelAndBonePlugin();
            plugin.Initialize();
            if (neutral) plugin.Configure();
            SteelAndBonePlugin.Instance = plugin;
            PopupUI.Reset();
            ModelExtensions.Reset();
            World.Models.Clear();
            return plugin;
        }
        private static void TestBoundDefaults()
        {
            Setup(neutral: false);
            Equal(4f, SteelAndBonePlugin.Weight(new Item { IsPotion = true }, 2f), "Hardened doubles potion weight");
            foreach (Item item in new[] {
                new Item { Template = new ItemTemplate { IsPlainFood = true } },
                new Item { IsArrow = true }, new Item() })
                Equal(2f, SteelAndBonePlugin.Weight(item, 2f), "Hardened retains other native weights");
            var shop = new Merchant { UnitPrice = 100 };
            Hero.Current.UnitPrice = 100;
            int result = 0;
            True(!SteelAndBonePlugin.Price(shop, Hero.Current, new Item(), 1, ref result), "Hardened buy price active");
            Equal(105, result, "Hardened buy multiplier is 1.05");
            True(!SteelAndBonePlugin.Price(Hero.Current, shop, new Item(), 1, ref result), "Hardened sell price active");
            Equal(95, result, "Hardened sell multiplier is 0.95");
            AssertNativeStash("Hardened retains bonfire storage");
        }
        private static void TestWeightsAndRequirements()
        {
            var plugin = Setup();
            var food = new Item { Template = new ItemTemplate { IsPlainFood = true } };
            var dish = new Item { Template = new ItemTemplate { IsDish = true } };
            var potion = new Item { IsPotion = true };
            var arrow = new Item { IsArrow = true };
            var plain = new Item();
            foreach (Item item in new[] { food, dish, potion, arrow, plain })
                Equal(2f, SteelAndBonePlugin.Weight(item, 2f), "neutral fixture preserves weight");
            var requirement = new Stat { Owner = plain, Type = new ItemRequirementStatType(), BaseValue = 5f };
            Equal(5.2f, SteelAndBonePlugin.Requirement(requirement, 5.2f), "neutral requirement preserves fractional value");
            plugin.Configure(food: 6f, potion: 4f, arrow: 3f, requirements: 1.5f);
            Equal(12f, SteelAndBonePlugin.Weight(food, 2f), "plain food eligible");
            Equal(12f, SteelAndBonePlugin.Weight(dish, 2f), "dish eligible");
            Equal(8f, SteelAndBonePlugin.Weight(potion, 2f), "potion eligible");
            Equal(6f, SteelAndBonePlugin.Weight(arrow, 2f), "arrow eligible");
            Equal(2f, SteelAndBonePlugin.Weight(plain, 2f), "unrelated item ineligible");
            Equal(2f, SteelAndBonePlugin.Weight(null, 2f), "missing item untouched");
            Equal(2f, SteelAndBonePlugin.Weight(new Item { Template = null, IsPotion = true }, 2f), "missing template untouched");
            Equal(8f, SteelAndBonePlugin.Weight(new Item { Template = new ItemTemplate { IsPotion = true, IsArrow = true, IsPlainFood = true } }, 2f), "potion category wins without double scaling");
            Equal(12f, SteelAndBonePlugin.Weight(new Item { Template = new ItemTemplate { IsArrow = true, IsDish = true } }, 2f), "food category wins without double scaling");
            foreach (float value in new[] { -2f, 0f })
                foreach (Item item in new[] { food, dish, potion, arrow })
                    Equal(value, SteelAndBonePlugin.Weight(item, value), "nonpositive weight unchanged");
            Equal(8f, SteelAndBonePlugin.Requirement(requirement, 5f), "five rounds up to eight");
            Equal(9f, SteelAndBonePlugin.Requirement(requirement, 6f), "six becomes nine");
            Equal(0f, SteelAndBonePlugin.Requirement(requirement, 0f), "zero requirement remains zero");
            Equal(-1f, SteelAndBonePlugin.Requirement(requirement, -1f), "negative requirement untouched");
            Equal(5f, SteelAndBonePlugin.Requirement(new Stat { Owner = plain, Type = new object() }, 5f), "wrong stat type untouched");
            Equal(5f, SteelAndBonePlugin.Requirement(new Stat { Owner = Hero.Current, Type = requirement.Type }, 5f), "wrong stat owner untouched");
            Equal(5f, SteelAndBonePlugin.Requirement(new Stat { Owner = null, Type = requirement.Type }, 5f), "missing stat owner untouched");
            Equal(5f, requirement.BaseValue, "requirement backing value never written");
            foreach (ConfigEntry<bool> gate in new[] { plugin._enabled, plugin._difficultyModifiersEnabled })
            {
                gate.Value = false;
                Equal(2f, SteelAndBonePlugin.Weight(food, 2f), "disabled weight unchanged");
                Equal(5f, SteelAndBonePlugin.Requirement(requirement, 5f), "disabled requirement unchanged");
                gate.Value = true;
            }
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            Equal(2f, SteelAndBonePlugin.Weight(food, 2f), "borrowed weight unchanged");
            Equal(5f, SteelAndBonePlugin.Requirement(requirement, 5f), "borrowed requirement unchanged");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            SteelAndBonePlugin.Instance = null;
            Equal(2f, SteelAndBonePlugin.Weight(food, 2f), "missing plugin weight unchanged");
            Equal(5f, SteelAndBonePlugin.Requirement(requirement, 5f), "missing plugin requirement unchanged");
        }
        private static void TestContainerWeights()
        {
            var plugin = Setup();
            var container = new ContainerUI { Inventory = new Inventory() };
            container.SpawningDataItems.AddRange(new[] {
                new ItemSpawningDataRuntime { ItemTemplate = new ItemTemplate { IsPlainFood = true, Weight = 2f }, quantity = 3 },
                new ItemSpawningDataRuntime { ItemTemplate = new ItemTemplate { IsPotion = true, Weight = 3f }, quantity = 2 },
                new ItemSpawningDataRuntime { ItemTemplate = new ItemTemplate { IsArrow = true, Weight = 0.5f }, quantity = 4 },
                new ItemSpawningDataRuntime { ItemTemplate = new ItemTemplate { Weight = 7f }, quantity = 1 },
                new ItemSpawningDataRuntime { ItemTemplate = new ItemTemplate { IsPotion = true, IsBuffApplier = true, Weight = 5f }, quantity = 2 },
                new ItemSpawningDataRuntime { ItemTemplate = new ItemTemplate { IsDish = true, Weight = 1f }, quantity = 2 },
                new ItemSpawningDataRuntime { ItemTemplate = new ItemTemplate { IsPotion = true, Weight = 0f }, quantity = 100 },
                new ItemSpawningDataRuntime { ItemTemplate = null, quantity = 50 },
                null });
            var reducedFood = new Item { Template = new ItemTemplate { IsPlainFood = true, Weight = 4f }, Quantity = 2, ResolvedWeight = 1f };
            var oil = new Item { Template = new ItemTemplate { IsPotion = true, IsBuffApplier = true, Weight = 3f } };
            container.Inventory.Items.AddRange(new[] {
                reducedFood,
                new Item { Template = new ItemTemplate { IsPotion = true, Weight = 2f }, Quantity = 3 },
                new Item { Template = new ItemTemplate { IsArrow = true, Weight = 0.25f }, Quantity = 8 },
                new Item { Template = new ItemTemplate { Weight = 9f } },
                oil,
                new Item { Template = new ItemTemplate { IsDish = true, Weight = 2f } },
                new Item { Template = new ItemTemplate { IsArrow = true, Weight = 0f }, Quantity = 100 },
                new Item { Template = new ItemTemplate { IsPotion = true, Weight = 100f }, HiddenOnUI = true, Quantity = 20 } });
            Equal(63f, container.CurrentWeight, "native mixed container total uses template weight and visible inventory");
            Equal(63f, SteelAndBonePlugin.ContainerWeight(container, container.CurrentWeight), "neutral mixed container stays native");
            plugin.Configure(food: 6f, potion: 4f, arrow: 3f);
            Equal(197f, SteelAndBonePlugin.ContainerWeight(container, container.CurrentWeight), "mixed spawned and unspawned stacks scale exact eligible categories and quantities once");
            Equal(6f, SteelAndBonePlugin.Weight(reducedFood, reducedFood.Weight), "item weight retains native per-item stat reduction before scaling");
            Equal(3f, SteelAndBonePlugin.Weight(oil, oil.Weight), "native buff-applier potion exclusion matches spawned container classification");
            Equal(63f, container.CurrentWeight, "container postfix does not mutate templates or native total");
            Equal(4f, reducedFood.Template.Weight, "template weight remains unchanged");
            Equal(1f, reducedFood.Weight, "resolved item weight remains unchanged");
            Equal(207f, SteelAndBonePlugin.ContainerWeight(container, container.CurrentWeight + 10f), "postfix adds only delta and preserves other native result contributions");
            foreach (Action disable in new Action[] {
                () => plugin._enabled.Value = false,
                () => plugin._difficultyModifiersEnabled.Value = false,
                () => Grailwright.Shared.BorrowedHeroContext.IsActive = true,
                () => SteelAndBonePlugin.Instance = null })
            {
                disable();
                Equal(63f, SteelAndBonePlugin.ContainerWeight(container, container.CurrentWeight), "disabled borrowed or missing plugin keeps container native");
                plugin._enabled.Value = true;
                plugin._difficultyModifiersEnabled.Value = true;
                Grailwright.Shared.BorrowedHeroContext.IsActive = false;
                SteelAndBonePlugin.Instance = plugin;
            }
            container.Inventory = null;
            Equal(95f, SteelAndBonePlugin.ContainerWeight(container, container.CurrentWeight), "unspawned-only container supports absent inventory");
            container.SpawningDataItems.Clear();
            Equal(0f, SteelAndBonePlugin.ContainerWeight(container, container.CurrentWeight), "empty container remains weightless");
        }
        private static void TestContainerRefresh()
        {
            var plugin = Setup();
            var first = new ContainerUI();
            var second = new ContainerUI();
            var discarded = new ContainerUI { HasBeenDiscarded = true };
            World.Models.AddRange(new object[] { first, second, discarded, new Model() });
            int notifications = 0;
            ModelExtensions.ListenTo(first, Model.Events.AfterChanged, () => notifications++, first);
            plugin.Refresh();
            Equal(1, first.ChangeEvents, "initial refresh notifies first open container");
            Equal(1, second.ChangeEvents, "initial refresh notifies every open container");
            Equal(0, discarded.ChangeEvents, "discarded container is not notified");
            plugin.Refresh();
            Equal(1, first.ChangeEvents, "stable settings do not redraw containers");
            plugin.Configure(requirements: 1.5f);
            plugin.Refresh();
            Equal(1, first.ChangeEvents, "requirements-only change does not redraw containers");
            plugin.Configure(food: 6f);
            plugin.Refresh();
            Equal(2, first.ChangeEvents, "food factor change redraws open container");
            plugin.Configure(food: 6f, potion: 4f);
            plugin.Refresh();
            Equal(3, first.ChangeEvents, "potion factor change redraws open container");
            plugin.Configure(food: 6f, potion: 4f, arrow: 3f);
            plugin.Refresh();
            Equal(4, first.ChangeEvents, "arrow factor change redraws open container");
            plugin._difficultyModifiersEnabled.Value = false;
            plugin.Refresh();
            Equal(5, first.ChangeEvents, "disable restores open container display");
            plugin._difficultyModifiersEnabled.Value = true;
            plugin.Refresh();
            Equal(6, first.ChangeEvents, "reenable refreshes open container display");
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            plugin.Refresh();
            Equal(7, first.ChangeEvents, "borrowed transition restores open container display");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            plugin.Refresh();
            Equal(8, first.ChangeEvents, "return from borrowed refreshes open container display");
            Equal(8, second.ChangeEvents, "all live containers receive each relevant transition");
            Equal(8, notifications, "container changes dispatch native model change event");
            Equal(0, discarded.ChangeEvents, "discarded container remains untouched throughout transitions");
        }
        private static void TestTradePrices()
        {
            var plugin = Setup();
            var shop = new Merchant { UnitPrice = 7 };
            var other = new Merchant { UnitPrice = 11 };
            var item = new Item();
            Hero.Current.UnitPrice = 5;
            int result = 123;
            True(SteelAndBonePlugin.Price(shop, Hero.Current, item, 3, ref result), "neutral buy passes through native");
            Equal(123, result, "neutral buy preserves result placeholder");
            Equal(0, shop.ProviderRequests, "neutral buy does not evaluate provider");
            plugin.Configure(buy: 1.3f, sell: 0.4f);
            True(!SteelAndBonePlugin.Price(shop, Hero.Current, item, 3, ref result), "hero buy overrides native");
            Equal(27, result, "hero buy uses seller unit price times quantity");
            True(ReferenceEquals(shop.LastBuyer, Hero.Current) && ReferenceEquals(shop.LastItem, item), "native provider receives exact buyer and item");
            int single = 0;
            SteelAndBonePlugin.Price(shop, Hero.Current, item, 1, ref single);
            Equal(single * 3, result, "stack splitting preserves buy unit price");
            True(!SteelAndBonePlugin.Price(Hero.Current, shop, item, 3, ref result), "hero sell overrides native");
            Equal(6, result, "hero sell uses sell multiplier");
            SteelAndBonePlugin.Price(Hero.Current, shop, item, 1, ref single);
            Equal(single * 3, result, "stack splitting preserves sell unit price");
            Equal(2, SteelAndBonePlugin.ScaleTradePrice(5, 1, 0.5f), "midpoint rounds to even below");
            Equal(4, SteelAndBonePlugin.ScaleTradePrice(7, 1, 0.5f), "midpoint rounds to even above");
            Equal(3, SteelAndBonePlugin.ScaleTradePrice(0, 3, 0.4f), "zero native price retains minimum one per unit");
            Equal(3, SteelAndBonePlugin.ScaleTradePrice(1, 3, 0.01f), "small scaled price retains minimum one per unit");
            Equal(int.MaxValue, SteelAndBonePlugin.ScaleTradePrice(int.MaxValue, int.MaxValue, 5f), "overflow saturates total at int maximum");
            Equal(int.MaxValue, SteelAndBonePlugin.ScaleTradePrice(int.MaxValue, 1, 1f), "exact int maximum remains valid");
            foreach (Action disable in new Action[] {
                () => plugin._enabled.Value = false,
                () => plugin._difficultyModifiersEnabled.Value = false,
                () => Grailwright.Shared.BorrowedHeroContext.IsActive = true,
                () => SteelAndBonePlugin.Instance = null })
            {
                disable();
                AssertNativePrice(shop, Hero.Current, item, 3, "disabled/borrowed/missing plugin trade");
                plugin._enabled.Value = true;
                plugin._difficultyModifiersEnabled.Value = true;
                Grailwright.Shared.BorrowedHeroContext.IsActive = false;
                SteelAndBonePlugin.Instance = plugin;
            }
            AssertNativePrice(shop, other, item, 3, "unrelated merchant transaction");
            AssertNativePrice(shop, Hero.Current, item, 0, "zero quantity");
            AssertNativePrice(shop, Hero.Current, item, -1, "negative quantity");
            AssertNativePrice(null, Hero.Current, item, 3, "missing seller");
            AssertNativePrice(shop, null, item, 3, "missing buyer");
            AssertNativePrice(shop, Hero.Current, null, 3, "missing item");
            Hero hero = Hero.Current;
            Hero.Current = null;
            AssertNativePrice(shop, hero, item, 3, "missing current hero");
        }
        private static void AssertNativePrice(IMerchant seller, IMerchant buyer, Item item, int count, string message)
        {
            int result = 123;
            True(SteelAndBonePlugin.Price(seller, buyer, item, count, ref result), message + " passes through");
            Equal(123, result, message + " preserves result");
        }
        private static void TestStash()
        {
            var plugin = Setup();
            AssertNativeStash("default allows native stash");
            plugin.Configure(stash: true);
            var fireplace = new FireplaceUI();
            Model result = null;
            True(!SteelAndBonePlugin.Stash(fireplace, ref result), "custom restriction suppresses native storage action");
            True(!fireplace.UiVisible && fireplace.VisibilityCalls == 1, "restricted action hides fireplace for native overlay lifecycle");
            True(result != null && ReferenceEquals(result, PopupUI.LastPopup), "restriction returns actual spawned popup model");
            True(PopupUI.LastView == typeof(VSmallPopupUI), "restriction uses native small popup view");
            True(PopupUI.LastMessage.Contains("storage chest") && PopupUI.LastTitle == "Bonfire Stash", "popup explains restriction and alternate access");
            Equal(1, PopupUI.Calls, "exactly one popup created");
            foreach (Action disable in new Action[] {
                () => plugin._enabled.Value = false,
                () => plugin._difficultyModifiersEnabled.Value = false,
                () => Grailwright.Shared.BorrowedHeroContext.IsActive = true,
                () => SteelAndBonePlugin.Instance = null })
            {
                disable();
                AssertNativeStash("disabled/borrowed/missing plugin stash");
                plugin._enabled.Value = true;
                plugin._difficultyModifiersEnabled.Value = true;
                Grailwright.Shared.BorrowedHeroContext.IsActive = false;
                SteelAndBonePlugin.Instance = plugin;
            }
        }
        private static void AssertNativeStash(string message)
        {
            PopupUI.Reset();
            var fireplace = new FireplaceUI();
            var sentinel = new Model();
            Model result = sentinel;
            True(SteelAndBonePlugin.Stash(fireplace, ref result), message);
            True(ReferenceEquals(sentinel, result) && fireplace.UiVisible && fireplace.VisibilityCalls == 0, message + " leaves result and visibility native");
            Equal(0, PopupUI.Calls, message + " creates no popup");
        }
        private static void TestRefresh()
        {
            var plugin = Setup();
            var requirements = new ItemStatsRequirements();
            Hero hero = Hero.Current;
            var view = new Awaken.TG.Main.Heroes.CharacterSheet.Items.VCHeroWeight();
            SteelAndBonePlugin.AttachWeightView(view);
            True(ReferenceEquals(ModelExtensions.LastSource, hero.HeroItems)
                && ReferenceEquals(ModelExtensions.LastEvent, Model.Events.AfterChanged)
                && ReferenceEquals(ModelExtensions.LastOwner, view), "weight listener uses exact inventory event and native view lifetime owner");
            hero.HeroItems.Items.Add(new Item { StatsRequirements = requirements });
            hero.HeroItems.Items.Add(new Item());
            plugin.Refresh();
            Equal(1, requirements.Refreshes, "initial requirements invalidation");
            True(requirements.LastArgument == null, "native cache callback receives null stat argument");
            Equal(1, hero.HeroItems.ChangeEvents, "initial weight notification");
            Equal(1, view.Refreshes, "inventory change invokes native weight view refresh");
            plugin.Refresh();
            Equal(1, requirements.Refreshes, "unchanged requirements do not re-invalidate");
            Equal(1, hero.HeroItems.ChangeEvents, "unchanged weights do not notify");
            Equal(1, view.Refreshes, "stable refresh does not redraw weight view");
            plugin.Configure(requirements: 1.5f);
            plugin.Refresh();
            Equal(2, requirements.Refreshes, "changed requirement invalidates cache");
            Equal(1, hero.HeroItems.ChangeEvents, "requirements alone do not trigger weight event");
            plugin.Configure(requirements: 1.5f, food: 6f);
            plugin.Refresh();
            Equal(2, requirements.Refreshes, "weight alone leaves requirement cache stable");
            Equal(2, hero.HeroItems.ChangeEvents, "weight change uses inventory native change event");
            Equal(2, view.Refreshes, "changed setting refreshes open weight display");
            plugin._difficultyModifiersEnabled.Value = false;
            plugin.Refresh();
            Equal(3, requirements.Refreshes, "disable refreshes native requirement cache");
            Equal(3, hero.HeroItems.ChangeEvents, "disable refreshes native weight");
            Equal(3, view.Refreshes, "disable refreshes native weight display");
            plugin._difficultyModifiersEnabled.Value = true;
            plugin.Refresh();
            Equal(4, requirements.Refreshes, "reenable refreshes requirements");
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            plugin.Refresh();
            Equal(5, requirements.Refreshes, "borrowed transition restores native requirements");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            plugin.Refresh();
            Equal(6, requirements.Refreshes, "return from borrowed refreshes requirements");
            var newRequirements = new ItemStatsRequirements();
            Hero.Current = new Hero();
            Hero.Current.HeroItems.Items.Add(new Item { StatsRequirements = newRequirements });
            plugin.Refresh();
            Equal(1, newRequirements.Refreshes, "new hero refreshes its own cache");
            Equal(6, requirements.Refreshes, "new hero leaves old inventory untouched");
            Hero.Current = null;
            plugin.Refresh();
            ModelExtensions.Reset();
            SteelAndBonePlugin.AttachWeightView(view);
            True(ModelExtensions.LastSource == null, "missing current hero adds no weight listener");
            Hero.Current = new Hero { HeroItems = null };
            SteelAndBonePlugin.AttachWeightView(view);
            True(ModelExtensions.LastSource == null, "missing inventory adds no weight listener");
            Hero.Current = null;
        }
        private static void Equal(float expected, float actual, string message)
        {
            if (float.IsNaN(actual) || Math.Abs(expected - actual) > 0.0001f)
                throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual);
        }
        private static void TestLazyRequirementCache()
        {
            var plugin = Setup();
            var shopRequirements = new ItemStatsRequirements();
            bool dirty = false;
            SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
            True(dirty, "first non-inventory cache read invalidates unknown factor");
            dirty = false;
            SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
            True(!dirty, "stable factor does not repeatedly invalidate cache");
            dirty = true;
            SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
            True(dirty, "stable factor preserves native invalidation");
            plugin.Configure(requirements: 1.5f);
            dirty = false;
            SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
            True(dirty, "live requirement factor invalidates non-inventory cache");
            dirty = false;
            SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
            True(!dirty, "changed factor stabilizes after first read");
            foreach (Action disable in new Action[] {
                () => plugin._enabled.Value = false,
                () => plugin._difficultyModifiersEnabled.Value = false,
                () => Grailwright.Shared.BorrowedHeroContext.IsActive = true,
                () => SteelAndBonePlugin.Instance = null })
            {
                disable();
                dirty = false;
                SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
                True(dirty, "disabled or borrowed transition invalidates to native factor");
                dirty = false;
                SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
                True(!dirty, "stable disabled or borrowed factor does not re-invalidate");
                plugin._enabled.Value = true;
                plugin._difficultyModifiersEnabled.Value = true;
                Grailwright.Shared.BorrowedHeroContext.IsActive = false;
                SteelAndBonePlugin.Instance = plugin;
                SteelAndBonePlugin.CheckRequirementCache(shopRequirements, ref dirty);
                True(dirty, "return to Custom factor invalidates again");
            }
            var storageRequirements = new ItemStatsRequirements();
            dirty = false;
            SteelAndBonePlugin.CheckRequirementCache(storageRequirements, ref dirty);
            True(dirty, "different item has independent factor snapshot");
            Equal(0, shopRequirements.Refreshes, "lazy invalidation does not invoke equipped passive lifecycle callback");
            Equal(0, Hero.Current.HeroItems.Items.Count, "cache coverage requires no hero inventory membership");
        }
        private static void TestDelayedInventoryReadiness()
        {
            var plugin = Setup();
            Hero hero = Hero.Current;
            hero.HeroItems = null;
            plugin.Configure(requirements: 1.5f, food: 6f);
            plugin.Refresh();
            var requirements = new ItemStatsRequirements();
            hero.HeroItems = new HeroItems();
            hero.HeroItems.Items.Add(new Item { StatsRequirements = requirements });
            plugin.Refresh();
            Equal(1, requirements.Refreshes, "delayed inventory readiness still refreshes requirements");
            Equal(1, hero.HeroItems.ChangeEvents, "delayed inventory readiness still refreshes weight");
            HeroItems inventory = hero.HeroItems;
            hero.HeroItems = null;
            plugin.Refresh();
            hero.HeroItems = inventory;
            plugin.Refresh();
            Equal(2, requirements.Refreshes, "inventory readiness loss resets owner snapshot");
            Equal(2, inventory.ChangeEvents, "restored inventory receives weight notification");
            hero.HasBeenDiscarded = true;
            plugin.Refresh();
            Equal(2, requirements.Refreshes, "discarded hero cannot refresh inventory");
        }
        private static void Equal(int expected, int actual, string message)
        { if (expected != actual) throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual); }
        private static void True(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}

namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T> { public T Value; public ConfigEntry(T value) { Value = value; } }
    public sealed class AcceptableValueRange<T> { public AcceptableValueRange(T minimum, T maximum) { } }
    public sealed class ConfigFile { public ConfigEntry<T> Bind<T>(string section, string key, T value, object description) { return new ConfigEntry<T>(value); } }
}
namespace HarmonyLib
{
    public static class AccessTools
    {
        public static MethodInfo Method(Type type, string name) { return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance); }
        public static MethodInfo PropertyGetter(Type type, string name) { return type.GetProperty(name).GetMethod; }
    }
}
namespace UnityEngine { public static class Mathf { public static float Ceil(float value) { return (float)Math.Ceiling(value); } } }
namespace Grailwright.Shared { internal static class BorrowedHeroContext { internal static bool IsActive; } }
namespace Awaken.TG.Main.Character { internal sealed class NamespaceMarker { } }
namespace Awaken.TG.MVC
{
    public static class World
    {
        public static readonly List<object> Models = new List<object>();
        public static IEnumerable<T> All<T>() { return Models.OfType<T>(); }
    }
    public class Model { public static class Events { public static readonly object AfterChanged = new object(); } }
    public static class ModelExtensions
    {
        public static object LastSource;
        public static object LastEvent;
        public static object LastOwner;
        private static readonly List<Tuple<object, object, Action>> Listeners = new List<Tuple<object, object, Action>>();
        public static void ListenTo(object source, object eventType, Action callback, object owner)
        { LastSource = source; LastEvent = eventType; LastOwner = owner; Listeners.Add(Tuple.Create(source, eventType, callback)); }
        public static void Raise(object source, object eventType)
        { foreach (var listener in Listeners) if (ReferenceEquals(listener.Item1, source) && ReferenceEquals(listener.Item2, eventType)) listener.Item3(); }
        public static void Reset() { LastSource = null; LastEvent = null; LastOwner = null; Listeners.Clear(); }
    }
}
namespace Awaken.TG.Main.Heroes.CharacterSheet.Items
{
    public sealed class VCHeroWeight
    {
        public int Refreshes;
        private void Refresh() { Refreshes++; }
        private void OnAttach() { }
    }
}
namespace Awaken.TG.Main.General.StatTypes { public sealed class ItemRequirementStatType { } }
namespace Awaken.TG.Main.Heroes.Stats
{
    public sealed class Stat { public object Owner; public object Type; public float BaseValue; public float ModifiedValue => BaseValue; }
}
namespace Awaken.TG.Main.Heroes.Items
{
    public sealed class ItemTemplate { public bool IsPlainFood; public bool IsDish; public bool IsPotion; public bool IsArrow; public bool IsBuffApplier; public float Weight; }
    public sealed class Item
    {
        public ItemTemplate Template = new ItemTemplate();
        public bool IsPotion { get => Template != null && Template.IsPotion && !Template.IsBuffApplier; set { if (Template != null) Template.IsPotion = value; } }
        public bool IsArrow { get => Template != null && Template.IsArrow; set { if (Template != null) Template.IsArrow = value; } }
        public int Quantity = 1;
        public bool HiddenOnUI;
        public float? ResolvedWeight;
        public ItemStatsRequirements StatsRequirements;
        public float Weight => HiddenOnUI ? 0f : ResolvedWeight ?? Template.Weight;
    }
    public sealed class HeroItems
    {
        public List<Item> Items = new List<Item>();
        public int ChangeEvents;
        public void TriggerChange() { ChangeEvents++; ModelExtensions.Raise(this, Model.Events.AfterChanged); }
    }
}
namespace Awaken.TG.Main.Locations.Containers
{
    public sealed class ItemSpawningDataRuntime { public ItemTemplate ItemTemplate; public int quantity; }
    public sealed class Inventory
    {
        public readonly List<Item> Items = new List<Item>();
        public IEnumerable<Item> AllItemsVisibleOnUI() { return Items.Where(item => !item.HiddenOnUI); }
    }
    public sealed class ContainerUI
    {
        public readonly List<ItemSpawningDataRuntime> SpawningDataItems = new List<ItemSpawningDataRuntime>();
        public Inventory Inventory;
        public bool HasBeenDiscarded;
        public int ChangeEvents;
        // Match native ContainerUI.CurrentWeight: template weights, nullable spawning data,
        // inventory visibility filtering, and quantities; do not call Item.Weight here.
        public float CurrentWeight => SpawningDataItems.Sum(data => (data?.ItemTemplate?.Weight * (float?)data?.quantity).GetValueOrDefault())
            + (Inventory?.AllItemsVisibleOnUI().Sum(item => item.Template.Weight * item.Quantity) ?? 0f);
        public void TriggerChange() { ChangeEvents++; ModelExtensions.Raise(this, Model.Events.AfterChanged); }
    }
}
namespace Awaken.TG.Main.Heroes.Items.Weapons
{
    public sealed class ItemStatsRequirements
    {
        public int Refreshes;
        public Stat LastArgument;
        private void CacheUpdateRequired(Stat stat) { Refreshes++; LastArgument = stat; }
    }
}
namespace Awaken.TG.Main.Locations.Shops
{
    public interface IPriceProvider { int SellPrice(IMerchant buyer, Item item); }
    public interface IMerchant { IPriceProvider SellPriceProviderFor(Item item); }
    public class Merchant : IMerchant, IPriceProvider
    {
        public int UnitPrice;
        public int ProviderRequests;
        public IMerchant LastBuyer;
        public Item LastItem;
        public IPriceProvider SellPriceProviderFor(Item item) { ProviderRequests++; LastItem = item; return this; }
        public int SellPrice(IMerchant buyer, Item item) { LastBuyer = buyer; LastItem = item; return UnitPrice; }
    }
    public static class TradeUtils { public static int Price(IMerchant seller, IMerchant buyer, Item item, int count = 1) { return seller.SellPriceProviderFor(item).SellPrice(buyer, item) * count; } }
}
namespace Awaken.TG.Main.Heroes
{
    public sealed class Hero : Merchant
    {
        public static Hero Current;
        public bool HasBeenDiscarded;
        public HeroItems HeroItems = new HeroItems();
    }
}
namespace Awaken.TG.Main.Crafting.Fireplace
{
    public sealed class FireplaceUI
    {
        public bool UiVisible = true;
        public int VisibilityCalls;
        public void UpdateUiVisibility(bool visible) { UiVisible = visible; VisibilityCalls++; }
        public Model OpenHeroStorage() { return new Model(); }
    }
}
namespace Awaken.TG.Main.UI.Popup
{
    public sealed class VSmallPopupUI { }
    public static class PopupUI
    {
        public static Model LastPopup;
        public static Type LastView;
        public static string LastMessage;
        public static string LastTitle;
        public static int Calls;
        public static Model SpawnNoChoicePopup(Type view, string message, string title)
        { Calls++; LastView = view; LastMessage = message; LastTitle = title; return LastPopup = new Model(); }
        public static void Reset() { LastPopup = null; LastView = null; LastMessage = null; LastTitle = null; Calls = 0; }
    }
}
