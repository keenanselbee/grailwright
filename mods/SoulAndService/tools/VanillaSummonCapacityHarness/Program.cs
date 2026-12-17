using System;
using System.Collections.Generic;
using System.Linq;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Heroes;
using HarmonyLib;

namespace SoulAndService
{
    internal static class Program
    {
        private static CharacterLimitedLocations _registry;
        private static int _cases;

        private static int Main(string[] args)
        {
            try
            {
                if (args.Length > 1)
                {
                    throw new InvalidOperationException("Unexpected harness arguments: " + string.Join(" | ", args));
                }
                if (args.Length == 1)
                {
                    NativeSignatureProbe.Run(args[0]);
                }
                VanillaSummonCapacityRuntime.Patch(new Harmony());
                OrdinaryReplacementProtectsBothPoolsAndReleasesMana();
                PhysicalGrowthCannotReverseOrdinaryVictimOrder();
                NativeResizeOrderingAndShrinkExcludeRaisedAndPets();
                RestoredOverflowSurvivesAndBlocksNewAdmission();
                ZeroLimitAndDirectSpawnsCannotEvictOldHosts();
                InitialAttachAndFailedAttachRestoreTheirScope();
                DisabledModeRetainsNativeBehavior();
                WrappedStorageAndNaturalRemovalKeepOrder();
                HeroChangesCannotReusePriorPoolOrder();
                ExistingWrappedRegistrySeedsNativeOrder();
                LiveFeatureDisableRetainsLatchedCapacitySafety();
                Console.WriteLine("Vanilla summon capacity executable regressions passed (" + _cases + " scenarios).");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static void Reset(int nativeLimit, bool enabled = true)
        {
            VanillaSummonCapacityRuntime.Shutdown();
            World.Clear();
            Hero.Current = new Hero();
            Hero.Current.HeroStats.SummonLimit.ModifiedInt = nativeLimit;
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin
            {
                IsEnabled = true,
                KeepVanillaSummonsEffective = enabled
            };
            _registry = new CharacterLimitedLocations();
            World.Registry = _registry;
            VanillaSummonCapacityRuntime.Update();
            _cases++;
        }

        private static NpcHeroSummon Spawn(string id, bool managed = false, bool restored = false,
            string item = null, float mana = 0.0f, bool register = true)
        {
            NpcHeroSummon summon = new NpcHeroSummon(Hero.Current, id, managed, item ?? id, mana);
            World.Add(summon);
            if (restored)
            {
                summon.Restore();
            }
            else
            {
                summon.Initialize();
            }
            if (register)
            {
                _registry.Register(summon);
            }
            return summon;
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Alive(params NpcHeroSummon[] summons)
        {
            Check(summons.All(summon => !summon.HasBeenDiscarded), "An existing host member was unexpectedly destroyed.");
        }

        private static void OrdinaryReplacementProtectsBothPoolsAndReleasesMana()
        {
            Reset(2);
            NpcHeroSummon first = Spawn("first", mana: 13.0f);
            NpcHeroSummon raised = Spawn("raised", managed: true);
            NpcHeroSummon second = Spawn("second", mana: 17.0f);
            Check(!_registry.CanCast("first", 1), "Native same-item rejection was overridden.");
            Check(_registry.CanCast("third", 1), "A different item must permit full-pool replacement.");
            int notifications = _registry.Notifications.Count;
            NpcHeroSummon third = Spawn("third", mana: 19.0f);
            Check(first.DestroyCalls == 1 && first.HasBeenDiscarded, "Native oldest ordinary replacement was lost.");
            Alive(raised, second, third);
            Check(Hero.Current.ReservedMana == 36.0f, "Replacement did not release only the victim's Mana reservation.");
            Check(_registry.Notifications.Count == notifications + 1 && _registry.Notifications.Last() == 3,
                "Replacement must publish one final native registration count, without intermediate unregister notifications.");
            second.Destroy();
            Check(_registry.Notifications.Last() == 2, "Natural destruction lost native unregister notification.");
            Alive(raised, third);
        }

        private static void PhysicalGrowthCannotReverseOrdinaryVictimOrder()
        {
            Reset(2);
            NpcHeroSummon first = Spawn("first");
            NpcHeroSummon second = Spawn("second");
            List<NpcHeroSummon> raised = new List<NpcHeroSummon>();
            for (int index = 0; index < 7; index++)
            {
                raised.Add(Spawn("raised" + index, managed: true));
            }
            VanillaSummonCapacityRuntime.Update();
            NpcHeroSummon third = Spawn("third");
            Check(first.HasBeenDiscarded && !second.HasBeenDiscarded,
                "Physical growth changed ordinary native replacement order.");
            Alive(raised.ToArray());
            NpcHeroSummon fourth = Spawn("fourth");
            Check(second.HasBeenDiscarded, "A second ordinary replacement did not consume the next logical native slot.");
            Alive(third, fourth);
        }

        private static void NativeResizeOrderingAndShrinkExcludeRaisedAndPets()
        {
            Reset(3);
            NpcHeroPetAlly pet = new NpcHeroPetAlly(Hero.Current, "pet");
            World.Add(pet);
            pet.Initialize();
            _registry.Register(pet);
            NpcHeroSummon first = Spawn("first");
            NpcHeroSummon raised = Spawn("raised", managed: true);
            NpcHeroSummon second = Spawn("second");
            NpcHeroSummon third = Spawn("third");
            _registry.ChangeLimit(4);
            NpcHeroSummon fourth = Spawn("fourth");
            Spawn("fifth");
            Check(third.HasBeenDiscarded && !first.HasBeenDiscarded,
                "Native capacity growth must reverse the ordinary logical ring, matching native resize.");
            _registry.ChangeLimit(1);
            Check(first.HasBeenDiscarded && second.HasBeenDiscarded && fourth.HasBeenDiscarded,
                "Native shrink did not discard only the ordinary excess.");
            Alive(pet, raised);
            Check(_registry.Members.Count(summon => summon.Type == CharacterLimitedLocationType.HeroSummon
                && !summon.Managed) == 1, "Native shrink retained the wrong ordinary count.");
            Check(Hero.Current.HeroStats.SummonLimit.ModifiedInt == 1, "Physical growth changed the hero stat.");
        }

        private static void RestoredOverflowSurvivesAndBlocksNewAdmission()
        {
            Reset(1);
            NpcHeroSummon first = Spawn("first", restored: true);
            NpcHeroSummon second = Spawn("second", restored: true);
            NpcHeroSummon raised = Spawn("raised", managed: true, restored: true);
            Alive(first, second, raised);
            Check(!_registry.CanCast("different", 1), "Restored ordinary overflow must block new casts.");
            NpcHeroSummon rejected = Spawn("direct-spawn");
            Check(!_registry.Members.Contains(rejected), "Direct overflow bypass entered the registry.");
            VanillaSummonCapacityRuntime.Update();
            Check(rejected.HasBeenDiscarded && rejected.DestroyCalls == 1,
                "Direct overflow bypass was not rejected once.");
            Alive(first, second, raised);
            first.Destroy();
            Check(_registry.CanCast("different", 1), "Natural attrition did not reopen native replacement admission.");
            Spawn("replacement");
            Check(second.HasBeenDiscarded, "Replacement after overflow attrition selected the wrong ordinary member.");
            Alive(raised);
        }

        private static void ZeroLimitAndDirectSpawnsCannotEvictOldHosts()
        {
            Reset(0);
            NpcHeroSummon raised = Spawn("raised", managed: true);
            Check(!_registry.CanCast("new", 1), "Native limit zero must reject an ordinary cast safely.");
            NpcHeroSummon old = Spawn("old", restored: true);
            NpcHeroSummon bypass = Spawn("bypass", mana: 11.0f);
            VanillaSummonCapacityRuntime.Update();
            Alive(raised, old);
            Check(bypass.HasBeenDiscarded && Hero.Current.ReservedMana == 0.0f,
                "Zero-limit bypass left a summon or Mana reservation behind.");
            _registry.ChangeLimit(1);
            Check(_registry.CanCast("new", 1), "Increasing native limit did not enable ordinary replacement.");
            _registry.ChangeLimit(0);
            Check(old.HasBeenDiscarded, "An explicit later native shrink to zero must remove the ordinary member.");
            Alive(raised);
        }

        private static void InitialAttachAndFailedAttachRestoreTheirScope()
        {
            Reset(1);
            NpcHeroSummon first = Spawn("first", register: false);
            NpcHeroSummon second = Spawn("second", register: false);
            _registry.Attach(new[] { first, second });
            Alive(first, second);
            Check(!_registry.CanCast("third", 1), "Initial bulk registration silently culled an old expanded host.");
            try
            {
                _registry.Attach(new NpcHeroSummon[0], fail: true);
            }
            catch (InvalidOperationException)
            {
            }
            first.Destroy();
            Spawn("replacement");
            Check(second.HasBeenDiscarded, "An attach exception left restoration protection active for subsequent casts.");
        }

        private static void DisabledModeRetainsNativeBehavior()
        {
            Reset(1, enabled: false);
            NpcHeroSummon raised = Spawn("raised", managed: true);
            NpcHeroSummon ordinary = Spawn("ordinary");
            Check(raised.HasBeenDiscarded && !ordinary.HasBeenDiscarded,
                "Disabled adapter changed native mixed-registry behavior.");
            Check(!_registry.CanCast("ordinary", 1), "Disabled adapter altered native item admission.");
        }

        private static void WrappedStorageAndNaturalRemovalKeepOrder()
        {
            Reset(3);
            NpcHeroSummon first = Spawn("first");
            NpcHeroSummon second = Spawn("second");
            NpcHeroSummon third = Spawn("third");
            NpcHeroSummon raised = Spawn("raised", managed: true);
            _registry.WrapStorage(2);
            second.Destroy();
            Spawn("fourth");
            Spawn("fifth");
            Check(first.HasBeenDiscarded && !third.HasBeenDiscarded,
                "Wrapped physical storage or middle removal corrupted ordinary order.");
            Alive(raised);
        }

        private static void HeroChangesCannotReusePriorPoolOrder()
        {
            Reset(1);
            NpcHeroSummon old = Spawn("prior-hero");
            Hero.Current = new Hero();
            Hero.Current.HeroStats.SummonLimit.ModifiedInt = 1;
            VanillaSummonCapacityRuntime.Update();
            NpcHeroSummon current = Spawn("current");
            Spawn("replacement");
            Check(current.HasBeenDiscarded && !old.HasBeenDiscarded,
                "A new hero reused another hero's ordinary pool.");
        }

        private static void ExistingWrappedRegistrySeedsNativeOrder()
        {
            Reset(2, enabled: false);
            NpcHeroSummon first = Spawn("first");
            NpcHeroSummon second = Spawn("second");
            _registry.WrapStorage(1);
            SoulAndServicePlugin.Instance.KeepVanillaSummonsEffective = true;
            Spawn("replacement");
            Check(first.HasBeenDiscarded && !second.HasBeenDiscarded,
                "Attaching to existing wrapped storage did not seed native ordinary order.");
        }

        private static void LiveFeatureDisableRetainsLatchedCapacitySafety()
        {
            Reset(1);
            NpcHeroSummon raised = Spawn("raised", managed: true);
            NpcHeroSummon ordinary = Spawn("ordinary");
            SoulAndServicePlugin.Instance.IsEnabled = false;
            NpcHeroSummon replacement = Spawn("replacement");
            Check(ordinary.HasBeenDiscarded && !raised.HasBeenDiscarded,
                "Disabling the live feature must retain latched ordinary-only capacity safety.");
            Alive(replacement);
        }
    }
}
