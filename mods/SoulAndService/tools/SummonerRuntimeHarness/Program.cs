using System;
using System.Linq;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.Combat.Behaviours.Abstracts;
using Awaken.TG.Main.AI.Combat.Behaviours.MagicBehaviours;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Setup;
using Awaken.TG.Main.Templates;
using UnityEngine;
namespace SoulAndService {
    internal static class Program {
        private const string Dryad = "af1ac6847ab7db742bbf7a45f2e3b27c";
        private const string SkeletonMage = "b96fece76ca1ec345b6f2fc0695c3cce";
        private const string Blood = "8a709501a390f4141baa2bc4dcfef4ab";
        private const string BloodChild = "58ac84ea5f44a154ebb486723693f8ed";
        private const string BloodCallback = "fee6b0bd3118a5e41a22a84b93a0f308";
        private const string Wolf = "563a22cd1e62aee44bc418ddeb9913c3";
        private static int Main() {
            try {
                SlotCostsAndWeightedOwnedRoots();
                VanillaModeScopesCapacityAndChildManagementWithoutChangingOwnership();
                NativeOwnerTraversalRejectsUnsafeChains();
                BloodChildCallbackIsolatedOnlyForOwnedBloodRoot();
                RootEndCleansDescendantsButDomainDropPreservesThem();
                SnapshotValidationRejectsMalformedState();
                RealChildrenEnforceCapWithoutNativeBehaviourList();
                PendingRecoveryAndRestoredCooldownBlockSpawns();
                RestoreCompletionAndFailurePaths();
                CaptureDuringPartialRecoveryRetainsLiveState();
                RaisedPersistenceCodecTests.Run();
                Console.WriteLine("Summoner runtime executable regressions passed.");
                return 0;
            }
            catch (Exception error) {
                Console.Error.WriteLine(error);
                return 1;
            }
        }
        private static void Reset() {
            World.Reset();
            World.Services = new Services();
            Hero.Current = new Hero();
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin {
                IsEnabled = true
            };
            Time.time = 100f;
            SummonerPersistenceRuntime.Shutdown();
            EncounterHostRuntime.Recovering = null;
        }
        private static NpcTemplate Template(string guid, NpcType type) {
            return new NpcTemplate {
                GUID = guid, NpcType = type
            };
        }
        private static Location LocationFor(NpcTemplate template, string locationGuid) {
            Location location = new Location {
                Template = new LocationTemplate {
                    GUID = locationGuid
                }
            };
            location.SetNpc(new NpcElement {
                Template = template
            }
            );
            return location;
        }
        private static NpcHeroSummon Root(Hero owner, NpcTemplate template, CharacterLimitedLocationType type = CharacterLimitedLocationType.HeroSummon) {
            Location location = LocationFor(template, "11111111111111111111111111111111");
            NpcHeroSummon root = new NpcHeroSummon {
                ParentModel = location.Element<NpcElement>(), Owner = owner, Type = type
            };
            root.ParentModel.AddElement(root);
            World.Add(root);
            return root;
        }
        private static NpcAISummon Child(NpcElement owner, NpcTemplate template, string locationGuid = Wolf) {
            Location location = LocationFor(template, locationGuid);
            NpcAISummon child = new NpcAISummon(owner, 0f) {
                ParentModel = location.Element<NpcElement>()
            };
            child.ParentModel.AddElement<INpcSummon>(child);
            return child;
        }
        private static void Check(bool condition, string message) {
            if (!condition) throw new InvalidOperationException(message);
        }
        private static object Call(string method, params object[] args) {
            MethodInfo info = typeof(SummonerRuntime).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
            return info.Invoke(null, args);
        }
        private static object CallPersistence(string method, params object[] args) {
            MethodInfo info = typeof(SummonerPersistenceRuntime).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
            return info.Invoke(null, args);
        }
        private static void SlotCostsAndWeightedOwnedRoots() {
            Reset();
            Hero hero = Hero.Current;
            Check(SummonerRuntime.GetSlotCost(Template(Dryad, NpcType.Elite)) == 2, "ordinary native summoner must cost exactly two slots");
            Check(SummonerRuntime.GetSlotCost(Template(SkeletonMage, NpcType.Elite)) == 2, "summoner mage must cost exactly two slots");
            Check(SummonerRuntime.GetSlotCost(Template("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", NpcType.MiniBoss)) == 2, "miniboss must cost exactly two slots");
            Check(SummonerRuntime.GetSlotCost(Template("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", NpcType.Elite)) == 1, "non-summoner must cost one slot");
            Root(hero, Template(Dryad, NpcType.Elite));
            Root(hero, Template(SkeletonMage, NpcType.Elite));
            Root(hero, Template("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", NpcType.MiniBoss));
            Root(hero, Template("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", NpcType.Elite));
            Root(new Hero(), Template(Dryad, NpcType.Elite));
            NpcHeroSummon pet = Root(hero, Template(Dryad, NpcType.Elite), CharacterLimitedLocationType.None);
            NpcHeroSummon discarded = Root(hero, Template(Dryad, NpcType.Elite));
            discarded.Discard();
            Check(SummonerRuntime.GetOccupiedSlots(hero) == 7, "weighted count must include only live roots owned by this hero and exclude pets/foreign/discarded roots");
            Check(!SummonerRuntime.IsRegisteredServant(pet, hero), "pet must not be registered as a servant");
        }
        private static void VanillaModeScopesCapacityAndChildManagementWithoutChangingOwnership() {
            Reset();
            SoulAndServicePlugin.Instance.KeepVanillaSummonsEffective = true;
            NpcHeroSummon ordinary = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            NpcHeroSummon raised = Root(Hero.Current, Template(SkeletonMage, NpcType.Elite));
            raised.RaisedForTest = true;
            NpcAISummon ordinaryChild = Child(ordinary.ParentModel, Template(Wolf, NpcType.Normal));
            NpcAISummon raisedChild = Child(raised.ParentModel, Template(Wolf, NpcType.Normal));
            Check(SummonerRuntime.GetOccupiedSlots(Hero.Current) == 2,
                "vanilla mode must exclude ordinary roots from weighted managed capacity");
            NpcHeroSummon found;
            Check(SummonerRuntime.TryGetOwnedRoot(ordinaryChild.ParentModel, out found)
                && ReferenceEquals(found, ordinary), "unmanaged ordinary descendants must retain broad allied ownership");
            Check((bool)Call("BeforeChildInitialized", ordinaryChild)
                && !ordinaryChild.ParentModel.HasElement<NpcAlly>(),
                "ordinary descendants must retain native child behavior");
            Check((bool)Call("BeforeChildInitialized", raisedChild)
                && raisedChild.ParentModel.HasElement<NpcAlly>(),
                "raised descendants must retain managed child following");
            SoulAndServicePlugin.Instance.KeepVanillaSummonsEffective = false;
            Check(SummonerRuntime.GetOccupiedSlots(Hero.Current) == 4,
                "disabled vanilla mode must retain existing shared weighted capacity");
        }
        private static void NativeOwnerTraversalRejectsUnsafeChains() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            NpcAISummon first = Child(root.ParentModel, Template("cccccccccccccccccccccccccccccccc", NpcType.Elite));
            NpcAISummon nested = Child(first.ParentModel, Template("dddddddddddddddddddddddddddddddd", NpcType.Elite));
            NpcHeroSummon found;
            Check(SummonerRuntime.TryGetServingRoot(nested.ParentModel, out found) && ReferenceEquals(found, root), "nested INpcSummon chain must resolve to hero root");
            nested.ParentModel.IsAlive = false;
            Check(!SummonerRuntime.TryGetServingRoot(nested.ParentModel, out found), "dead child must fail serving attribution");
            nested.ParentModel.IsAlive = true;
            NpcElement cycleA = LocationFor(Template("eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee", NpcType.Elite), Wolf).Element<NpcElement>();
            NpcElement cycleB = LocationFor(Template("ffffffffffffffffffffffffffffffff", NpcType.Elite), Wolf).Element<NpcElement>();
            NpcAISummon a = new NpcAISummon(cycleB, 0f) {
                ParentModel = cycleA
            };
            NpcAISummon b = new NpcAISummon(cycleA, 0f) {
                ParentModel = cycleB
            };
            cycleA.AddElement<INpcSummon>(a);
            cycleB.AddElement<INpcSummon>(b);
            Check(!SummonerRuntime.TryGetOwnedRoot(cycleA, out found), "cyclic owner chain must be bounded and rejected");
            NpcHeroSummon foreign = Root(new Hero(), Template(Dryad, NpcType.Elite));
            NpcAISummon foreignChild = Child(foreign.ParentModel, Template("12121212121212121212121212121212", NpcType.Elite));
            Check(!SummonerRuntime.TryGetOwnedRoot(foreignChild.ParentModel, out found), "foreign faction-like ownership without current hero root must be rejected");
        }
        private static void BloodChildCallbackIsolatedOnlyForOwnedBloodRoot() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Blood, NpcType.MiniBoss));
            NpcAISummon owned = Child(root.ParentModel, Template(BloodChild, NpcType.Trash));
            owned.ParentModel.StoryOnDeath = new StoryBookmark {
                GUID = BloodCallback
            };
            Check((bool)Call("BeforeChildInitialized", owned), "approved blood child should initialize");
            Check(owned.ParentModel.StoryOnDeath == null, "owned exact blood child callback must be suppressed");
            Check(owned.ParentModel.HasElement<NpcAlly>(), "owned dependent child must receive native immediate-parent ally following");
            NpcElement enemyOwner = LocationFor(Template(Blood, NpcType.MiniBoss), Blood).Element<NpcElement>();
            NpcAISummon original = Child(enemyOwner, Template(BloodChild, NpcType.Trash));
            original.ParentModel.StoryOnDeath = new StoryBookmark {
                GUID = BloodCallback
            };
            Check((bool)Call("BeforeChildInitialized", original), "original enemy child should proceed natively");
            Check(original.ParentModel.StoryOnDeath != null, "unowned original child callback must remain intact");
            Check(!original.ParentModel.HasElement<NpcAlly>(), "original enemy child must not be modified by servant follow handling");
        }
        private static void RootEndCleansDescendantsButDomainDropPreservesThem() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            NpcAISummon child = Child(root.ParentModel, Template("13131313131313131313131313131313", NpcType.Trash));
            NpcAISummon nested = Child(child.ParentModel, Template("14141414141414141414141414141414", NpcType.Trash));
            SummonerRuntime.OnRootInitialized(root);
            ModelExtensions.Fire(root.ParentModel);
            Check(child.ParentModel.HasBeenDiscarded && nested.ParentModel.HasBeenDiscarded, "root death must destroy nested descendants");
            Reset();
            root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            child = Child(root.ParentModel, Template("15151515151515151515151515151515", NpcType.Trash));
            Call("BeforeRootDiscarded", root, false);
            Check(child.ParentModel.HasBeenDiscarded, "true root discard must destroy descendants");
            Reset();
            root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            child = Child(root.ParentModel, Template("19191919191919191919191919191919", NpcType.Trash));
            Call("BeforeRootDiscarded", root, true);
            Check(!child.ParentModel.HasBeenDiscarded, "domain drop must preserve descendants for persistence reconciliation");
        }
        private static SummonerChildSnapshot ValidChild() {
            return new SummonerChildSnapshot {
                OwnerIndex = -1, TemplateGuid = Wolf, NpcTemplateGuid = "16161616161616161616161616161616", HealthFraction = 0.5f, Cooldowns = new SummonerCooldownSnapshot[0]
            };
        }
        private static string Json(SummonerSnapshot snapshot) {
            return JsonUtility.ToJson(snapshot);
        }
        private static void SnapshotValidationRejectsMalformedState() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            Child(root.ParentModel, Template("20202020202020202020202020202020", NpcType.Trash), Wolf);
            string captured = SummonerPersistenceRuntime.Capture(root);
            Check(SummonerPersistenceRuntime.IsValid(captured), "actual capture must produce a valid descendant snapshot");
            Check(JsonUtility.FromJson<SummonerSnapshot>(captured).Children.Length == 1, "actual capture must preserve the owned child");
            Check(SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Children = new[] {
                    ValidChild()
                }
                , Cooldowns = new SummonerCooldownSnapshot[0]
            }
            )), "valid descendant snapshot must round-trip");
            SummonerChildSnapshot invalidGuid = ValidChild();
            invalidGuid.TemplateGuid = "not-a-guid";
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Children = new[] {
                    invalidGuid
                }
            }
            )), "invalid child GUID must fail");
            SummonerChildSnapshot invalidTopology = ValidChild();
            invalidTopology.OwnerIndex = 0;
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Children = new[] {
                    invalidTopology
                }
            }
            )), "forward/self owner topology must fail");
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Children = Enumerable.Range(0, 33).Select(_ => ValidChild()).ToArray()
            }
            )), "excessive descendant count must fail");
            SummonerChildSnapshot[] deep = Enumerable.Range(0, 16).Select(index => {
                SummonerChildSnapshot child = ValidChild();
                child.OwnerIndex = index - 1;
                return child;
            }
            ).ToArray();
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Children = deep
            }
            )), "over-depth child topology must fail");
            SummonerChildSnapshot nanHealth = ValidChild();
            nanHealth.HealthFraction = float.NaN;
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Children = new[] {
                    nanHealth
                }
            }
            )), "NaN health must fail");
            SummonerChildSnapshot negativeHealth = ValidChild();
            negativeHealth.HealthFraction = -0.1f;
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Children = new[] {
                    negativeHealth
                }
            }
            )), "negative health must fail");
            SummonerCooldownSnapshot invalidCooldown = new SummonerCooldownSnapshot {
                TemplateGuid = Wolf, Remaining = -1f
            };
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Cooldowns = new[] {
                    invalidCooldown
                }
            }
            )), "negative cooldown must fail");
            invalidCooldown.Remaining = float.NaN;
            Check(!SummonerPersistenceRuntime.IsValid(Json(new SummonerSnapshot {
                Cooldowns = new[] {
                    invalidCooldown
                }
            }
            )), "NaN cooldown must fail");
        }
        private static SummonAllyBehaviour Behaviour(NpcElement owner, string childGuid, int cap) {
            return new SummonAllyBehaviour(childGuid, cap) {
                ParentModel = new BehaviourParent {
                    NpcElement = owner
                }
            };
        }
        private static bool Conditions(SummonAllyBehaviour behaviour) {
            object[] args = {
                behaviour, true
            };
            CallPersistence("AfterSummonConditions", args);
            return (bool)args[1];
        }
        private static void RealChildrenEnforceCapWithoutNativeBehaviourList() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            Child(root.ParentModel, Template("17171717171717171717171717171717", NpcType.Trash), Wolf);
            Child(root.ParentModel, Template("18181818181818181818181818181818", NpcType.Trash), Wolf);
            SummonAllyBehaviour behaviour = Behaviour(root.ParentModel, Wolf, 2);
            Check(!Conditions(behaviour), "persisted live children must enforce cap even without any native spawned-list entry");
        }
        private static SummonerChildSnapshot ChildSnapshot(float health = 0.5f, int ownerIndex = -1) {
            return new SummonerChildSnapshot {
                OwnerIndex = ownerIndex,                TemplateGuid = Wolf,                NpcTemplateGuid = "16161616161616161616161616161616",                HealthFraction = health,                Cooldowns = new SummonerCooldownSnapshot[0]
            };
        }
        private static TemplatesProvider AddChildTemplate(Func<Location> spawn) {
            TemplatesProvider provider = new TemplatesProvider();
            provider.Add(new LocationTemplate {
                GUID = Wolf, Spawn = spawn
            }
            );
            World.Services.Set(provider);
            return provider;
        }
        private static Location SpawnChild(NpcTemplate template, bool npcCompletes = true) {
            Location location = LocationFor(template, Wolf);
            location.Element<NpcElement>().AutoComplete = npcCompletes;
            return location;
        }
        private static void RestoreCompletionAndFailurePaths() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            NpcTemplate expected = Template("16161616161616161616161616161616", NpcType.Trash);
            Location restoredLocation = null;
            AddChildTemplate(() => {
                restoredLocation = SpawnChild(expected);
                return restoredLocation;
            }
            );
            bool failed = false;
            SummonerPersistenceRuntime.Restore(root, Json(new SummonerSnapshot {
                Children = new[] {
                    ChildSnapshot(0.35f)
                }
            }
            ), () => failed = true);
            SummonerPersistenceRuntime.Update();
            NpcAISummon restored = World.All<NpcAISummon>().Single();
            Check(!failed && ReferenceEquals(restored.Owner, root.ParentModel), "valid source-profile child must restore as an NpcAISummon owned by its summoner");
            Check(Math.Abs(restored.ParentModel.Health.Percentage - 0.35f) < 0.001f && restoredLocation.MarkedNotSaved, "restored child must retain saved health and remain transient");
            SummonerPersistenceRuntime.Update();
            Reset();
            root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            failed = false;
            SummonerChildSnapshot disallowed = ChildSnapshot();
            disallowed.TemplateGuid = "22222222222222222222222222222222";
            SummonerPersistenceRuntime.Restore(root, Json(new SummonerSnapshot {
                Children = new[] {
                    disallowed
                }
            }
            ), () => failed = true);
            SummonerPersistenceRuntime.Update();
            Check(failed && !World.All<NpcAISummon>().Any(), "disallowed child must fail recovery before entering service");
            Reset();
            root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            Location mismatchedLocation = null;
            AddChildTemplate(() => {
                mismatchedLocation = SpawnChild(Template("23232323232323232323232323232323", NpcType.Trash));
                return mismatchedLocation;
            }
            );
            failed = false;
            SummonerPersistenceRuntime.Restore(root, Json(new SummonerSnapshot {
                Children = new[] {
                    ChildSnapshot()
                }
            }
            ), () => failed = true);
            SummonerPersistenceRuntime.Update();
            Check(failed && mismatchedLocation.HasBeenDiscarded && !World.All<NpcAISummon>().Any(), "identity mismatch must discard its temporary child before enduring service");
            Reset();
            root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            AddChildTemplate(() => SpawnChild(expected));
            failed = false;
            SummonerPersistenceRuntime.Restore(root, Json(new SummonerSnapshot {
                Children = new[] {
                    ChildSnapshot(), ChildSnapshot(), ChildSnapshot()
                }
            }
            ), () => failed = true);
            SummonerPersistenceRuntime.Update();
            SummonerPersistenceRuntime.Update();
            SummonerPersistenceRuntime.Update();
            Check(failed && World.All<NpcAISummon>().Count() == 2, "recovery must reject children beyond the audited native cap without spawning a third");
            Reset();
            root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            Location pendingLocation = null;
            AddChildTemplate(() => {
                pendingLocation = SpawnChild(expected, npcCompletes: false);
                return pendingLocation;
            }
            );
            SummonerPersistenceRuntime.Restore(root, Json(new SummonerSnapshot {
                Children = new[] {
                    ChildSnapshot()
                }
            }
            ), () => {
            }
            );
            SummonerPersistenceRuntime.Update();
            NpcAISummon pending = World.All<NpcAISummon>().Single();
            root.IsAlive = false;
            pending.ParentModel.CompleteInitialization();
            Check(pendingLocation.HasBeenDiscarded && pending.HasBeenDiscarded, "parent service ending during child initialization must leave no dependent child");
            Reset();
            root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            SummonAllyBehaviour behaviour = Behaviour(root.ParentModel, Wolf, 2);
            string nativeV1 = Json(new SummonerSnapshot {
                Version = 1, Cooldowns = new SummonerCooldownSnapshot[0], Children = new SummonerChildSnapshot[0]
            }
            );
            Check(SummonerPersistenceRuntime.IsValid(nativeV1) && SummonerPersistenceRuntime.IsValid(string.Empty), "empty native v1 and legacy empty descendant states must validate");
            SummonerPersistenceRuntime.Restore(root, string.Empty, () => failed = true);
            Check(Conditions(behaviour), "legacy empty descendant state must not create a pending recovery gate");
        }
        private static void CaptureDuringPartialRecoveryRetainsLiveState() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            NpcTemplate expected = Template("16161616161616161616161616161616", NpcType.Trash);
            AddChildTemplate(() => SpawnChild(expected));
            SummonerChildSnapshot first = ChildSnapshot(0.75f);
            SummonerChildSnapshot descendant = ChildSnapshot(0.5f, ownerIndex: 0);
            SummonerPersistenceRuntime.Restore(root, Json(new SummonerSnapshot {
                Children = new[] {
                    first, descendant
                }
            }
            ), () => {
            }
            );
            SummonerPersistenceRuntime.Update();
            NpcAISummon completed = World.All<NpcAISummon>().Single();
            completed.ParentModel.Health.Percentage = 0.22f;
            SummonerSnapshot captured = JsonUtility.FromJson<SummonerSnapshot>(SummonerPersistenceRuntime.Capture(root));
            Check(captured.Children.Length == 2 && Math.Abs(captured.Children[0].HealthFraction - 0.22f) < 0.001f, "partial-recovery capture must retain the current injured completed child");
            completed.ParentModel.Discard();
            captured = JsonUtility.FromJson<SummonerSnapshot>(SummonerPersistenceRuntime.Capture(root));
            Check(captured.Children.Length == 0, "partial-recovery capture must omit dead completed branches and their dependent descendants");
        }
        private static void PendingRecoveryAndRestoredCooldownBlockSpawns() {
            Reset();
            NpcHeroSummon root = Root(Hero.Current, Template(Dryad, NpcType.Elite));
            SummonAllyBehaviour behaviour = Behaviour(root.ParentModel, Wolf, 2);
            EncounterHostRuntime.Recovering = root.ParentModel;
            Check(!Conditions(behaviour), "native encounter snapshot recovery must deny summoning before cooldowns return");
            object[] spawnArguments = { behaviour, null };
            bool maySpawn = (bool)typeof(SummonerPersistenceRuntime).GetMethod("BeforeSpawnSummon", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, spawnArguments);
            Check(!maySpawn && spawnArguments[1] == null, "encounter recovery must block a direct native spawn too");
            EncounterHostRuntime.Recovering = null;
            Check(Conditions(behaviour), "completed encounter recovery must release normal native spawning");
            string pending = Json(new SummonerSnapshot {
                Children = new[] {
                    ValidChild()
                }
            }
            );
            SummonerPersistenceRuntime.Restore(root, pending, () => {
            }
            );
            Check(!Conditions(behaviour), "pending child recovery must deny native spawn");
            SummonerPersistenceRuntime.Shutdown();
            string cooldown = Json(new SummonerSnapshot {
                Cooldowns = new[] {
                    new SummonerCooldownSnapshot {
                        TemplateGuid = Wolf, Remaining = 20f
                    }
                }
                , Children = new SummonerChildSnapshot[0]
            }
            );
            SummonerPersistenceRuntime.Restore(root, cooldown, () => {
            }
            );
            SummonerPersistenceRuntime.Update();
            Check(!Conditions(behaviour), "restored native cooldown must deny early selection after recovery completes");
        }
    }
}
