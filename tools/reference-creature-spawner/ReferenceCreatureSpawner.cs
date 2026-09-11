using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Fights.NPCs.Presences;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Interactions;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Actions;
using Awaken.TG.Main.Locations.Actions.Attachments;
using Awaken.TG.Main.Locations.Attachments.Attachment;
using Awaken.TG.Main.Locations.Attachments.Elements;
using Awaken.TG.Main.Locations.Setup;
using Awaken.TG.Main.Locations.Shops;
using Awaken.TG.Main.Templates;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly: AssemblyVersion("0.2.8.0")]
[assembly: AssemblyFileVersion("0.2.8.0")]
[assembly: AssemblyInformationalVersion("0.2.8")]

namespace Grailwright.ReferenceCreatureSpawner
{
    internal enum ReferenceCreature
    {
        CuanachtEliteOgre,
        HornsEldritchReaver,
        ChangeOfHeartFaeMonster,
        ForlornRootambusher,
        StrongerRootambusher,
        StrongerRootambusherStoryVariant,
        Tibby,
        MerlinFireGolem,
        MerlinIceGolem,
        MerlinLightningGolem,
        MerlinPoisonGolem,
        DrownedKnightMale,
        DrownedKnightFemale,
        HeraldOfFear,
        BeastsBastard
    }

    internal enum IconReferenceSubject
    {
        BeholderDps,
        Bullrat,
        Snail,
        SlugholderDps,
        SlugholderMage,
        SlugholderRoller,
        ForedwellerWarrior,
        SkeletonArcher,
        SkeletonTwoHanded,
        SkeletonElite,
        RedDeathTwoHanded,
        RedDeathFrantic,
        RedDeathShield,
        DarkPriestessCaster,
        DarkPriestessMelee,
        PoisonedWarriorOneHanded,
        PoisonedWarriorTwoHanded,
        DementedMiner,
        OutcastArcher,
        OutlawSpearAndShield,
        DerangedBattlemage,
        DisgracedKnight
    }

    internal enum ReferenceSpawnerAction
    {
        None,
        SpawnSelected,
        SpawnSelectedIconReference,
        SpawnSavedIconLifecycleTest,
        RotateLeft45Degrees,
        RotateRight45Degrees,
        DespawnCurrent,
        AuditCurrentTestSubject,
        AuditTrackedTestSubject,
        AuditLoadedMinibosses,
        AuditLoadedEnemyCounts,
        ForgetMissingPersistentSubject
    }

    internal sealed class ReferenceDefinition
    {
        internal ReferenceDefinition(
            string displayName,
            string locationTemplateGuid,
            string npcTemplateGuid)
        {
            DisplayName = displayName;
            LocationTemplateGuid = locationTemplateGuid;
            NpcTemplateGuid = npcTemplateGuid;
        }

        internal string DisplayName { get; private set; }
        internal string LocationTemplateGuid { get; private set; }
        internal string NpcTemplateGuid { get; private set; }
    }

    internal sealed class ReferenceNameAction : AbstractLocationAction
    {
        private readonly string _label;

        internal ReferenceNameAction(string displayName)
        {
            _label = displayName + " (reference)";
        }

        public override ushort TypeForSerialization => 0;
        public override string DefaultActionName => _label;
        protected override InteractRunType RunInteraction => InteractRunType.DontRun;
        protected override InfoFrame ActionFrameInternal => new InfoFrame(_label, true);

        protected override void OnStart(Hero hero, IInteractableWithHero interactable)
        {
            FinishInteraction(hero, interactable);
        }
    }

    internal sealed class LoadedEnemyCount
    {
        internal string DisplayName;
        internal string TemplateGuid;
        internal NpcType NpcType;
        internal int Total;
        internal int Living;
        internal int Corpses;
        internal int Dummies;
        internal int Hostile;
        internal int NonHostile;
        internal int UnknownHostility;
        internal int Saved;
        internal int Unsaved;
    }

    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class ReferenceCreatureSpawnerPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "ks.tgfoa.reference-creature-spawner";
        public const string PluginName = "Reference Creature Spawner";
        public const string PluginVersion = "0.2.8";

        private const int ConfigSchemaVersion = 6;
        private const int ConfigRecoveryBaselineSchema = 2;
        private static readonly Grailwright.Shared.ConfigRecoveryKeepCurrentDefaultRule[]
            ConfigRecoveryKeepCurrentDefaultRules =
                new Grailwright.Shared.ConfigRecoveryKeepCurrentDefaultRule[0];
        private static readonly ConfigDefinition[] ConfigRecoveryPermanentExclusions =
        {
            new ConfigDefinition("Actions", "Action"),
            new ConfigDefinition("Internal", "PersistentSubjectId"),
            new ConfigDefinition("Internal", "PersistentSubjectTemplateGuid"),
            new ConfigDefinition("Internal", "TrackedUsesDiagnosticBridge")
        };
        private const string DiagnosticHostileFactionNpcTemplateGuid =
            "8ae71a8c2d8cd094489cd0f3bef79b43";

        private static readonly Dictionary<ReferenceCreature, ReferenceDefinition>
            Definitions = new Dictionary<ReferenceCreature, ReferenceDefinition>
            {
                {
                    ReferenceCreature.CuanachtEliteOgre,
                    new ReferenceDefinition(
                        "Cuanacht Elite Ogre",
                        "132f9d933953c1e4583bed72160c454e",
                        "ac9330736104895449a94ed80309fc45")
                },
                {
                    ReferenceCreature.HornsEldritchReaver,
                    new ReferenceDefinition(
                        "Horns of the South Eldritch Reaver",
                        "1a908808bd049814faf7c9eceaf2e27c",
                        "700f1027ba90b464581e5b49f3208e2d")
                },
                {
                    ReferenceCreature.ChangeOfHeartFaeMonster,
                    new ReferenceDefinition(
                        "Change of Heart Fae Monster",
                        "addd2d4c61704e84e8b69c41fa643ca0",
                        "9220824b875fcec438769c4c0d58e77c")
                },
                {
                    ReferenceCreature.ForlornRootambusher,
                    new ReferenceDefinition(
                        "Forlorn Rootambusher",
                        "0f8d6e3f022775d4aa134923e916c9f3",
                        "12ef9ba53b049af499d0b743a9141e07")
                },
                {
                    ReferenceCreature.StrongerRootambusher,
                    new ReferenceDefinition(
                        "Stronger Rootambusher",
                        "65c6d0c87ec5c3141afd2a26e99e9672",
                        "61f291a7f98df8d46816af23bad76acb")
                },
                {
                    ReferenceCreature.StrongerRootambusherStoryVariant,
                    new ReferenceDefinition(
                        "Stronger Rootambusher (story variant)",
                        "ec1e1b31b311c704790b2e791d763b9e",
                        "61f291a7f98df8d46816af23bad76acb")
                },
                {
                    ReferenceCreature.Tibby,
                    new ReferenceDefinition(
                        "Tibby",
                        "6f294eff0adbaf2498bdaf4605117014",
                        "53043da3f5163ac44ac2b2283ceabeb9")
                },
                {
                    ReferenceCreature.MerlinFireGolem,
                    new ReferenceDefinition(
                        "Merlin Fire Golem",
                        "09210ca9f3934d440906a5432b52752b",
                        "81599521c97a7f84592b338f743cb49d")
                },
                {
                    ReferenceCreature.MerlinIceGolem,
                    new ReferenceDefinition(
                        "Merlin Ice Golem",
                        "10c533d7d1211d5429b670ca726de525",
                        "4ac50927d38ade84eb1c1d7acc2ee1f0")
                },
                {
                    ReferenceCreature.MerlinLightningGolem,
                    new ReferenceDefinition(
                        "Merlin Lightning Golem",
                        "6603629791e3d5b428ffb017a005ac6b",
                        "22def49c0a7df6f4cb29835d3cd8dafc")
                },
                {
                    ReferenceCreature.MerlinPoisonGolem,
                    new ReferenceDefinition(
                        "Merlin Poison Golem",
                        "af4462f718ecbda4cb6981814c4a472f",
                        "f8ac21b096f2fc94f82b337ccf04acfb")
                },
                {
                    ReferenceCreature.DrownedKnightMale,
                    new ReferenceDefinition(
                        "Drowned Knight (male miniboss)",
                        "65fbc81a75c69a24498db5348f0645bf",
                        "047c5028d57a6244e8b65ef839c90961")
                },
                {
                    ReferenceCreature.DrownedKnightFemale,
                    new ReferenceDefinition(
                        "Drowned Knight (female miniboss)",
                        "f9b513f706c442745b22cb7d28e45746",
                        "a2ab5d1f3714248488c82c2601be4485")
                },
                {
                    ReferenceCreature.HeraldOfFear,
                    new ReferenceDefinition(
                        "Herald of Fear",
                        "c0cb2ab09911b604a9df21f94bbfa7b9",
                        "3756f86fde1e5e6468b09ac83dc509a4")
                },
                {
                    ReferenceCreature.BeastsBastard,
                    new ReferenceDefinition(
                        "The Beast's Bastard",
                        "662d8ba2b7e53194286928bbebc56456",
                        "dde7bff2db17cab46b07ef1e2e35683f")
                }
            };

        private static readonly Dictionary<IconReferenceSubject, ReferenceDefinition>
            IconReferenceDefinitions =
                new Dictionary<IconReferenceSubject, ReferenceDefinition>
            {
                {
                    IconReferenceSubject.BeholderDps,
                    new ReferenceDefinition(
                        "Beholder DPS",
                        "7c562c0b717cecf4e97af73d16fab39b",
                        "c867d14ad473bf349854b706e8d6de0e")
                },
                {
                    IconReferenceSubject.Bullrat,
                    new ReferenceDefinition(
                        "Bullrat",
                        "dc69c95f2c2930841aab6b7cfe48b4d5",
                        "5e49757dad7da5d4cb96975485080153")
                },
                {
                    IconReferenceSubject.Snail,
                    new ReferenceDefinition(
                        "Snail",
                        "628a85d819d288345817018982f15730",
                        "2f2e8a8a7bf0e8b42805ef25f2eb5959")
                },
                {
                    IconReferenceSubject.SlugholderDps,
                    new ReferenceDefinition(
                        "Slugholder DPS",
                        "34eb71ba84ad2b84c9ae740bce906653",
                        "c5a99932c6c8b3a49b97ee7a51936a07")
                },
                {
                    IconReferenceSubject.SlugholderMage,
                    new ReferenceDefinition(
                        "Slugholder Mage",
                        "ec0a2c2cae1fa934199180b17300b0f6",
                        "e2caab6669a9c13429f7d713e043ae58")
                },
                {
                    IconReferenceSubject.SlugholderRoller,
                    new ReferenceDefinition(
                        "Slugholder Roller",
                        "bf233ae73ace2d54ca8d79a17e89d5ea",
                        "8d5ad6cde8fea094cb7fc314fcc58b0e")
                },
                {
                    IconReferenceSubject.ForedwellerWarrior,
                    new ReferenceDefinition(
                        "Foredweller Warrior",
                        "7fe4fd0638714cf4491a4bda6322d1a3",
                        "6c604fbcafa1119448d858d9564c0dce")
                },
                {
                    IconReferenceSubject.SkeletonArcher,
                    new ReferenceDefinition(
                        "Skeleton Archer",
                        "9c9ddc7d102f50f4f95132d23f7670fb",
                        "9311070e59aae6149a9cd5e5d052b869")
                },
                {
                    IconReferenceSubject.SkeletonTwoHanded,
                    new ReferenceDefinition(
                        "Skeleton Two-Handed",
                        "6af0ddfc613f7e44a81d40e2979f514b",
                        "e7021bfaa5a523649926cd2dd24def8a")
                },
                {
                    IconReferenceSubject.SkeletonElite,
                    new ReferenceDefinition(
                        "Skeleton Elite",
                        "6c39d9e11b351764f86d6ddf3ff64bf3",
                        "8e32870876742e44b99b44b4a5d1ad18")
                },
                {
                    IconReferenceSubject.RedDeathTwoHanded,
                    new ReferenceDefinition(
                        "Red Death Two-Handed",
                        "26b3f00f48f70d24c9f3e18952974539",
                        "85876fb14defadf46aa064f7a69dbe0b")
                },
                {
                    IconReferenceSubject.RedDeathFrantic,
                    new ReferenceDefinition(
                        "Red Death Frantic",
                        "bbd614f24b3b2084680024ccd05aa887",
                        "f322cff6199ccfd40a4ac33874e11798")
                },
                {
                    IconReferenceSubject.RedDeathShield,
                    new ReferenceDefinition(
                        "Red Death Shield",
                        "b0bcba092fde07e4e98d776d7beb91c5",
                        "07fe7488c09c83347be8acd132ed518a")
                },
                {
                    IconReferenceSubject.DarkPriestessCaster,
                    new ReferenceDefinition(
                        "Dark Priestess Caster",
                        "b357f28d0d6dac44297bdaedd342fa15",
                        "8c9f2039c1cdcb341b288e67631a8b1b")
                },
                {
                    IconReferenceSubject.DarkPriestessMelee,
                    new ReferenceDefinition(
                        "Dark Priestess Melee",
                        "ec93dcc5223faf1449f6824445bc0205",
                        "292ef7539082b75419e69fe55e170a54")
                },
                {
                    IconReferenceSubject.PoisonedWarriorOneHanded,
                    new ReferenceDefinition(
                        "Poisoned Warrior One-Handed",
                        "7bc82c676fa0e9745baf00f3c251de2b",
                        "5418d3d659ee8f7419110de0eabd18b8")
                },
                {
                    IconReferenceSubject.PoisonedWarriorTwoHanded,
                    new ReferenceDefinition(
                        "Poisoned Warrior Two-Handed",
                        "a3d3e96ec0e8eb0478ac59db4989bf47",
                        "b0dfb29a5c3533d468a20925cc91c71e")
                },
                {
                    IconReferenceSubject.DementedMiner,
                    new ReferenceDefinition(
                        "Demented Miner",
                        "8faf19eaa15b59941b53ee1a768e13aa",
                        "a9dec108664042841b7b965040f9f8f4")
                },
                {
                    IconReferenceSubject.OutcastArcher,
                    new ReferenceDefinition(
                        "Outcast Archer",
                        "a42fd11d19d8de64c95a40002410ef4f",
                        "c76debeb6f3f0b141a400c886b85b07f")
                },
                {
                    IconReferenceSubject.OutlawSpearAndShield,
                    new ReferenceDefinition(
                        "Outlaw Spear and Shield",
                        "d25c05b988c561a4f9492cc21d17974b",
                        "f95d93b2e0e51e942933542cb8728e97")
                },
                {
                    IconReferenceSubject.DerangedBattlemage,
                    new ReferenceDefinition(
                        "Deranged Battlemage",
                        "048e1518ca11dea46902c0df48bbc27c",
                        "b14aa81065cd7314bab4ae8add5871fb")
                },
                {
                    IconReferenceSubject.DisgracedKnight,
                    new ReferenceDefinition(
                        "Disgraced Knight",
                        "ecaebf529944057499ca2baf8ea4a86f",
                        "134ab60622c76b943979a069d55a91f7")
                }
            };

        private ConfigEntry<ReferenceCreature> _selectedCreature;
        private ConfigEntry<IconReferenceSubject> _iconReferenceSubject;
        private ConfigEntry<float> _spawnDistance;
        private ConfigEntry<bool> _nonHostile;
        private ConfigEntry<bool> _forceHostileForLifecycleTest;
        private ConfigEntry<bool> _saveLifecycleSource;
        private ConfigEntry<bool> _trackedUsesDiagnosticBridge;
        private ConfigEntry<bool> _freezeAi;
        private ConfigEntry<bool> _showNameInteraction;
        private ConfigEntry<bool> _diagnosticReanimationTest;
        private ConfigEntry<bool> _persistReanimationTestSubject;
        private ConfigEntry<string> _persistentSubjectId;
        private ConfigEntry<string> _persistentSubjectTemplateGuid;
        private ConfigEntry<ReferenceSpawnerAction> _action;
        private ConfigEntry<bool> _diagnostics;

        private static ReferenceCreatureSpawnerPlugin _activeInstance;
        private Location _currentReference;
        private string _currentDisplayName = string.Empty;
        private bool _currentReferenceIsReanimationTest;
        private bool _currentReferenceIsPersistentTest;

        public static bool IsDiagnosticReanimationTarget(Location location)
        {
            ReferenceCreatureSpawnerPlugin instance = _activeInstance;
            return instance != null
                && location != null
                && ((instance._currentReferenceIsReanimationTest
                        && ReferenceEquals(instance._currentReference, location))
                    || (instance.IsTrackedSavedSubject(location)
                        && instance._trackedUsesDiagnosticBridge.Value));
        }

        public static bool IsPersistentDiagnosticReanimationTarget(
            Location location)
        {
            ReferenceCreatureSpawnerPlugin instance = _activeInstance;
            return instance != null
                && location != null
                && instance.IsTrackedSavedSubject(location)
                && instance._trackedUsesDiagnosticBridge.Value;
        }

        private void Awake()
        {
            _activeInstance = this;
            var previousSettings = PrepareConfigSchema();
            Config.Bind(
                "Internal",
                "ConfigSchemaVersion",
                ConfigSchemaVersion,
                new ConfigDescription(
                    "Internal configuration schema marker.",
                    null,
                    new BrowsableAttribute(false)));
            _selectedCreature = Config.Bind(
                "Reference",
                "TestSubject",
                ReferenceCreature.CuanachtEliteOgre,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Focused list of miniboss and special-enemy subjects whose corpse, eligibility, or persistence behavior still needs controlled testing.",
                    "Miniboss Tests", "Miniboss Test Subject", 10, 0));
            _iconReferenceSubject = Config.Bind(
                "Icon References",
                "PhotoSubject",
                IconReferenceSubject.BeholderDps,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Ordinary enemy and equipment-role subjects that still need consistent in-game reference photographs for raised-servant icon work.",
                    "Icon References", "Photo Subject", 15, 0));
            _spawnDistance = Config.Bind(
                "Reference",
                "SpawnDistance",
                5.0f,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Distance in metres in front of the hero. Spawn on level, open ground for the cleanest result.",
                    "Reference", "Spawn Distance", 10, 20,
                    new AcceptableValueRange<float>(2.0f, 15.0f)));
            _nonHostile = Config.Bind(
                "Safety",
                "NonHostile",
                true,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Override the reference creature to the hero's summon faction so it does not attack the hero.",
                    "Safety", "Non-Hostile", 20, 0));
            _forceHostileForLifecycleTest = Config.Bind(
                "Safety", "ForceHostileForLifecycleTest", false,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Force a known hostile faction WITHOUT enabling the S&S eligibility bypass. Overrides Non-Hostile for miniboss and saved icon lifecycle tests only. Synthetic hostility is not evidence that the authentic encounter is hostile.",
                    "Safety", "Force Hostile for Lifecycle Test", 20, 5));
            _saveLifecycleSource = Config.Bind(
                "Safety", "SaveLifecycleSource", false,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Save the miniboss test actor without enabling the diagnostic bridge. Use an untouched disposable baseline. Leave off to verify S&S itself retains a fresh runtime corpse.",
                    "Safety", "Save Lifecycle Source", 20, 45));
            _trackedUsesDiagnosticBridge = Config.Bind(
                "Internal", "TrackedUsesDiagnosticBridge", true,
                new ConfigDescription("Tracked actor uses the diagnostic bridge rather than production eligibility.",
                    null, new BrowsableAttribute(false)));
            _freezeAi = Config.Bind(
                "Safety",
                "FreezeAI",
                true,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Stop combat, perception, and AI updates after the creature finishes initializing.",
                    "Safety", "Freeze AI", 20, 10));
            _showNameInteraction = Config.Bind(
                "Safety",
                "ShowNameInteraction",
                true,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Make the creature interactable with a harmless action labelled with its reference name.",
                    "Safety", "Show Name Interaction", 20, 20));
            _diagnosticReanimationTest = Config.Bind(
                "Safety",
                "DiagnosticReanimationTest",
                false,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Mark the next spawned subject as a Soul and Service reanimation-test target. It remains hostile so its corpse qualifies, while Freeze AI can keep it motionless. Use only in a disposable save.",
                    "Safety", "Diagnostic Reanimation Test", 20, 30));
            _persistReanimationTestSubject = Config.Bind(
                "Safety",
                "PersistReanimationTestSubject",
                false,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "When Diagnostic Reanimation Test is enabled, save the spawned subject and let Soul and Service exercise its real persistent-servant surrogate path. This is specifically for save/reload, corpse-restoration, and permanent-remains testing on a disposable save.",
                    "Safety", "Persist Reanimation Test Subject", 20, 40));
            _persistentSubjectId = Config.Bind(
                "Internal",
                "PersistentSubjectId",
                string.Empty,
                new ConfigDescription(
                    "Internal tracked persistent diagnostic subject ID.",
                    null,
                    new BrowsableAttribute(false)));
            _persistentSubjectTemplateGuid = Config.Bind(
                "Internal",
                "PersistentSubjectTemplateGuid",
                string.Empty,
                new ConfigDescription(
                    "Internal tracked persistent diagnostic subject template.",
                    null,
                    new BrowsableAttribute(false)));
            _action = Config.Bind(
                "Actions",
                "Action",
                ReferenceSpawnerAction.None,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "One-shot action. SpawnSelected uses the Miniboss Test Subject. SpawnSelectedIconReference creates an unsaved photograph actor. SpawnSavedIconLifecycleTest uses the Photo Subject but saves it WITHOUT an eligibility bypass. Rotation turns only the visual by 45 degrees. Returns to None automatically.",
                    "Actions", "Action", 30, 0));
            _diagnostics = Config.Bind(
                "Diagnostics",
                "Diagnostics",
                true,
                Grailwright.Shared.ConfigUiDescription.Create(
                    "Log template resolution, spawning, neutralization, rotation, and cleanup.",
                    "Diagnostics", "Diagnostics",
                    Grailwright.Shared.ConfigUiDescription.DiagnosticsSectionOrder, 0));

            if (_action.Value != ReferenceSpawnerAction.None)
            {
                _action.Value = ReferenceSpawnerAction.None;
            }

            RestoreCustomized(previousSettings, _selectedCreature);
            RestoreCustomized(previousSettings, _iconReferenceSubject);
            RestoreCustomized(previousSettings, _spawnDistance);
            RestoreCustomized(previousSettings, _nonHostile);
            RestoreCustomized(previousSettings, _forceHostileForLifecycleTest);
            RestoreCustomized(previousSettings, _saveLifecycleSource);
            RestoreCustomized(previousSettings, _freezeAi);
            RestoreCustomized(previousSettings, _showNameInteraction);
            RestoreCustomized(previousSettings, _diagnosticReanimationTest);
            RestoreCustomized(previousSettings, _persistReanimationTestSubject);
            RestoreCustomized(previousSettings, _diagnostics);
            Grailwright.Shared.ConfigPreviousSettingsRecovery.Bind(
                Config,
                Logger,
                PluginName,
                ConfigSchemaVersion,
                ConfigRecoveryBaselineSchema,
                ConfigRecoveryKeepCurrentDefaultRules,
                ConfigRecoveryPermanentExclusions);
            Config.Save();
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded.");
        }

        private Grailwright.Shared.ConfigRecoveryCustomizationProfile PrepareConfigSchema()
        {
            string path = Config.ConfigFilePath;
            if (!File.Exists(path))
                return null;
            int schema = 0;
            foreach (string line in File.ReadAllLines(path))
            {
                string text = line.Trim();
                if (text.StartsWith("ConfigSchemaVersion =", StringComparison.Ordinal))
                {
                    int.TryParse(text.Substring(text.IndexOf('=') + 1).Trim(), out schema);
                    break;
                }
            }
            if (schema == ConfigSchemaVersion)
                return null;
            var profile = Grailwright.Shared.ConfigPreviousSettingsRecovery.ReadCustomizationProfile(
                path, schema, ConfigSchemaVersion,
                ConfigRecoveryKeepCurrentDefaultRules, ConfigRecoveryPermanentExclusions);
            string backup = path + ".pre-schema-" + schema.ToString(CultureInfo.InvariantCulture)
                + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + ".bak";
            File.Copy(path, backup, false);
            try
            {
                File.WriteAllText(path, string.Empty);
                Config.Clear();
                Config.Reload();
            }
            catch
            {
                File.Copy(backup, path, true);
                Config.Clear();
                Config.Reload();
                throw;
            }
            Logger.LogInfo("Reset photo roster/config schema; previous config backed up to " + backup
                + ". Saved test tracking is not imported; use the original disposable save branch.");
            return profile;
        }

        private static void RestoreCustomized<T>(
            Grailwright.Shared.ConfigRecoveryCustomizationProfile profile, ConfigEntry<T> entry)
        {
            if (profile == null)
                return;
            T value;
            bool clamped;
            if (profile.TryGetCustomizedValue(entry.Definition.Section, entry.Definition.Key, out value))
                Grailwright.Shared.ConfigPreviousSettingsRecovery.TryRestore(entry, value, out clamped);
        }

        private void Update()
        {
            if (_action == null || _action.Value == ReferenceSpawnerAction.None)
            {
                return;
            }

            ReferenceSpawnerAction requested = _action.Value;
            _action.Value = ReferenceSpawnerAction.None;
            Config.Save();

            try
            {
                switch (requested)
                {
                    case ReferenceSpawnerAction.SpawnSelected:
                        SpawnSelectedReference(false);
                        break;
                    case ReferenceSpawnerAction.SpawnSelectedIconReference:
                        SpawnSelectedReference(true);
                        break;
                    case ReferenceSpawnerAction.SpawnSavedIconLifecycleTest:
                        SpawnSelectedReference(true, true);
                        break;
                    case ReferenceSpawnerAction.RotateLeft45Degrees:
                        RotateCurrent(-45.0f);
                        break;
                    case ReferenceSpawnerAction.RotateRight45Degrees:
                        RotateCurrent(45.0f);
                        break;
                    case ReferenceSpawnerAction.DespawnCurrent:
                        DespawnCurrent("config action");
                        break;
                    case ReferenceSpawnerAction.AuditCurrentTestSubject:
                        AuditCurrentTestSubject();
                        break;
                    case ReferenceSpawnerAction.AuditTrackedTestSubject:
                        AuditTrackedTestSubject();
                        break;
                    case ReferenceSpawnerAction.AuditLoadedMinibosses:
                        AuditLoadedMinibosses();
                        break;
                    case ReferenceSpawnerAction.AuditLoadedEnemyCounts:
                        AuditLoadedEnemyCounts();
                        break;
                    case ReferenceSpawnerAction.ForgetMissingPersistentSubject:
                        ForgetMissingPersistentSubject();
                        break;
                }
            }
            catch (Exception exception)
            {
                Logger.LogError("Reference action failed: " + exception);
            }
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            ReleaseOrDespawnCurrent("plugin shutdown");
            if (ReferenceEquals(_activeInstance, this))
            {
                _activeInstance = null;
            }
        }

        private void OnActiveSceneChanged(Scene previous, Scene current)
        {
            ReleaseOrDespawnCurrent("scene change");
        }

        private void ReleaseOrDespawnCurrent(string reason)
        {
            if (_currentReferenceIsPersistentTest
                || IsTrackedSavedSubject(_currentReference)
                || (_currentReference != null
                    && !_currentReference.HasBeenDiscarded
                    && !((Model)_currentReference).IsNotSaved)
                || (_persistentSubjectId != null
                    && !string.IsNullOrEmpty(_persistentSubjectId.Value)))
            {
                string displayName = _currentDisplayName;
                _currentReference = null;
                _currentDisplayName = string.Empty;
                _currentReferenceIsReanimationTest = false;
                _currentReferenceIsPersistentTest = false;
                LogDiagnostic(
                    "Released saved test subject " + displayName
                    + " during " + reason
                    + "; the saved model was not discarded.");
                return;
            }
            DespawnCurrent(reason);
        }

        private void SpawnSelectedReference(bool iconReference, bool savedLifecycle = false)
        {
            Hero hero = Hero.Current;
            if (hero == null)
            {
                Logger.LogWarning("Cannot spawn a reference creature before the hero is available.");
                return;
            }

            ReferenceDefinition definition;
            if (!TryResolveDefinition(iconReference, out definition))
            {
                return;
            }

            TemplatesProvider templates = World.Services == null
                ? null
                : World.Services.TryGet<TemplatesProvider>();
            if (templates == null || !templates.AllLoaded)
            {
                Logger.LogWarning("Cannot spawn a reference creature before game templates finish loading.");
                return;
            }

            LocationTemplate template = templates.Get<LocationTemplate>(
                definition.LocationTemplateGuid);
            if (template == null)
            {
                Logger.LogWarning(
                    "LocationTemplate was not found: "
                    + definition.LocationTemplateGuid + ".");
                return;
            }
            RepetitiveNpcAttachment attachment =
                template.GetComponent<RepetitiveNpcAttachment>();
            if (attachment == null)
            {
                Logger.LogWarning(
                    "Rejected non-repetitive or non-NPC LocationTemplate: "
                    + definition.LocationTemplateGuid + ".");
                return;
            }
            string actualNpcTemplateGuid = attachment.NpcTemplate == null
                ? null
                : attachment.NpcTemplate.GUID;
            if (!string.Equals(
                    actualNpcTemplateGuid,
                    definition.NpcTemplateGuid,
                    StringComparison.OrdinalIgnoreCase))
            {
                Logger.LogWarning(
                    "Rejected mismatched LocationTemplate "
                    + definition.LocationTemplateGuid
                    + ": expected NpcTemplate "
                    + definition.NpcTemplateGuid
                    + " but resolved "
                    + (actualNpcTemplateGuid ?? "<null>") + ".");
                return;
            }

            string displayName = definition.DisplayName;

            bool reanimationTest = !iconReference
                && _diagnosticReanimationTest.Value;
            savedLifecycle = savedLifecycle
                || (!iconReference && !reanimationTest && _saveLifecycleSource.Value);
            bool persistentTest = savedLifecycle
                || (reanimationTest && _persistReanimationTestSubject.Value);
            bool forceHostile = reanimationTest
                || (_forceHostileForLifecycleTest.Value && (!iconReference || savedLifecycle));
            if (!string.IsNullOrEmpty(_persistentSubjectId.Value)
                && !TryReacquirePersistentSubject())
            {
                Logger.LogWarning(
                    "A persistent test subject is tracked but not loaded. Return to its saved area and use Despawn Current before spawning a replacement.");
                return;
            }
            bool releaseManagedSavedSource = _currentReference != null
                && !_currentReference.HasBeenDiscarded
                && !_currentReferenceIsReanimationTest
                && (!IsTrackedSavedSubject(_currentReference)
                    || _currentReference.Interactability != LocationInteractability.Hidden)
                && !((Model)_currentReference).IsNotSaved;
            if (releaseManagedSavedSource)
            {
                LogDiagnostic(
                    "Released saved managed source " + _currentDisplayName
                    + " during replacement spawn; the canonical model was not discarded.");
                if (IsTrackedSavedSubject(_currentReference))
                    ClearPersistentSubjectTracking();
                _currentReference = null;
                _currentDisplayName = string.Empty;
                _currentReferenceIsReanimationTest = false;
                _currentReferenceIsPersistentTest = false;
            }
            else
            {
                if (_currentReferenceIsReanimationTest
                    && _currentReference != null
                    && !_currentReference.HasBeenDiscarded
                    && _currentReference.Interactability
                        == LocationInteractability.Hidden)
                {
                    Logger.LogWarning(
                        "End or dismiss the current diagnostic servant before replacing its hidden source corpse.");
                    return;
                }
                if (!DespawnCurrent("replacement spawn"))
                    return;
            }

            Vector3 forward = hero.Rotation * Vector3.forward;
            forward.y = 0.0f;
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }
            forward.Normalize();

            Vector3 spawnPosition = hero.Coords + forward * _spawnDistance.Value;
            RaycastHit hit;
            if (Physics.Raycast(
                    spawnPosition + Vector3.up * 8.0f,
                    Vector3.down,
                    out hit,
                    24.0f,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                spawnPosition = hit.point;
            }

            Vector3 lookDirection = hero.Coords - spawnPosition;
            lookDirection.y = 0.0f;
            Quaternion rotation = lookDirection.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(lookDirection.normalized, Vector3.up)
                : hero.Rotation;

            Location spawned = template.SpawnLocation(spawnPosition, rotation);
            if (spawned == null)
            {
                Logger.LogWarning("The selected LocationTemplate returned no spawned location.");
                return;
            }

            ((Model)spawned).MarkedNotSaved = !persistentTest;
            _currentReference = spawned;
            _currentReferenceIsReanimationTest = reanimationTest;
            _currentReferenceIsPersistentTest = persistentTest;
            if (persistentTest)
            {
                _trackedUsesDiagnosticBridge.Value = reanimationTest;
                _persistentSubjectId.Value = ((Model)spawned).ID;
                _persistentSubjectTemplateGuid.Value =
                    definition.LocationTemplateGuid;
                Config.Save();
            }
            string spawnedDisplayName = savedLifecycle
                ? displayName + " [saved lifecycle; no bypass]"
                : iconReference
                ? displayName + " [icon reference]"
                : reanimationTest
                    ? displayName + (persistentTest
                        ? " [persistent reanimation test]"
                        : " [temporary reanimation test]")
                    : displayName;
            _currentDisplayName = spawnedDisplayName;
            spawned.AfterFullyInitialized(delegate
            {
                ConfigureSpawnedReference(
                    spawned,
                    hero,
                    spawnedDisplayName,
                    reanimationTest,
                    persistentTest,
                    forceHostile);
            });
            LogDiagnostic(
                "Spawned " + spawnedDisplayName
                + " from LocationTemplate " + definition.LocationTemplateGuid
                + "; npcTemplate=" + definition.NpcTemplateGuid
                + "; diagnosticReanimationTest=" + reanimationTest
                + "; iconReference=" + iconReference
                + "; persistent=" + persistentTest
                + "; modelId=" + ((Model)spawned).ID + ".");
        }

        private bool TryResolveDefinition(
            bool iconReference,
            out ReferenceDefinition definition)
        {
            definition = null;
            if (iconReference
                && IconReferenceDefinitions.TryGetValue(
                    _iconReferenceSubject.Value,
                    out definition))
            {
                return true;
            }
            if (!iconReference
                && Definitions.TryGetValue(
                    _selectedCreature.Value,
                    out definition))
            {
                return true;
            }
            Logger.LogWarning(
                iconReference
                    ? "The selected icon-reference subject has no template mapping."
                    : "The selected miniboss test subject has no template mapping.");
            return false;
        }

        private void ConfigureSpawnedReference(
            Location spawned,
            Hero hero,
            string displayName,
            bool reanimationTest,
            bool persistentTest,
            bool forceHostile)
        {
            if (spawned == null || spawned.HasBeenDiscarded)
            {
                return;
            }

            NpcElement npc = spawned.TryGetElement<NpcElement>();
            if (npc == null)
            {
                Logger.LogWarning("Spawned reference had no NPC element and was discarded.");
                spawned.Discard();
                if (persistentTest)
                {
                    ClearPersistentSubjectTracking();
                }
                if (_currentReference == spawned)
                {
                    _currentReference = null;
                }
                return;
            }

            if (forceHostile)
            {
                TryApplyDiagnosticHostileFaction(npc, hero);
            }
            else if (_nonHostile.Value && hero != null)
            {
                npc.OverrideFaction(
                    hero.GetFactionTemplateForSummon(),
                    FactionOverrideContext.Summon);
            }

            npc.OnCompletelyInitialized(delegate(NpcElement initializedNpc)
            {
                if (spawned.HasBeenDiscarded)
                {
                    return;
                }

                if (forceHostile)
                {
                    TryApplyDiagnosticHostileFaction(initializedNpc, hero);
                }
                else if (_nonHostile.Value && hero != null)
                {
                    initializedNpc.OverrideFaction(
                        hero.GetFactionTemplateForSummon(),
                        FactionOverrideContext.Summon);
                }
                if (initializedNpc.NpcAI != null)
                {
                    initializedNpc.NpcAI.ExitCombat(
                        force: true,
                        exitToIdle: true,
                        canBeVictorious: false);
                    if (_freezeAi.Value)
                    {
                        initializedNpc.NpcAI.SetActivePerceptionUpdate(false);
                        initializedNpc.NpcAI.Working = false;
                    }
                }

                if (_showNameInteraction.Value)
                {
                    ReferenceNameAction nameAction = spawned.AddElement(
                        new ReferenceNameAction(displayName));
                    ((Model)nameAction).MarkedNotSaved = true;
                    spawned.SetInteractability(LocationInteractability.Active);
                }

                LogDiagnostic(
                    "Configured " + displayName
                    + ": nonHostile=" + (_nonHostile.Value && !forceHostile)
                    + ", freezeAI=" + _freezeAi.Value
                    + ", nameInteraction=" + _showNameInteraction.Value
                    + ", diagnosticReanimationTest=" + reanimationTest
                    + ", forcedHostile=" + forceHostile
                    + ", hostileToHero=" + (hero != null
                        && initializedNpc.IsHostileTo(hero))
                    + ", persistent=" + persistentTest + ".");
            });
        }

        private bool TryApplyDiagnosticHostileFaction(
            NpcElement npc,
            Hero hero)
        {
            if (npc == null || hero == null)
            {
                return false;
            }

            TemplatesProvider templates = World.Services == null
                ? null
                : World.Services.TryGet<TemplatesProvider>();
            NpcTemplate hostileReference = templates == null
                || !templates.AllLoaded
                    ? null
                    : templates.Get<NpcTemplate>(
                        DiagnosticHostileFactionNpcTemplateGuid);
            if (hostileReference == null || hostileReference.Faction == null)
            {
                Logger.LogWarning(
                    "Could not resolve the diagnostic hostile faction; the test subject retained its native faction.");
                return false;
            }

            npc.OverrideFaction(
                hostileReference.Faction,
                FactionOverrideContext.Default);
            if (!npc.IsHostileTo(hero))
            {
                Logger.LogWarning(
                    "The diagnostic hostile-faction override was applied, but the test subject is still not hostile to the hero.");
                return false;
            }
            return true;
        }

        private bool IsTrackedSavedSubject(Location location)
        {
            if (location == null
                || location.HasBeenDiscarded
                || _persistentSubjectId == null
                || _persistentSubjectTemplateGuid == null
                || string.IsNullOrEmpty(_persistentSubjectId.Value)
                || string.IsNullOrEmpty(_persistentSubjectTemplateGuid.Value)
                || !string.Equals(
                    ((Model)location).ID,
                    _persistentSubjectId.Value,
                    StringComparison.Ordinal))
            {
                return false;
            }
            return location.Template != null
                && string.Equals(
                    location.Template.GUID,
                    _persistentSubjectTemplateGuid.Value,
                    StringComparison.Ordinal);
        }

        private bool TryReacquirePersistentSubject()
        {
            if (IsTrackedSavedSubject(_currentReference))
            {
                _currentReferenceIsReanimationTest = _trackedUsesDiagnosticBridge.Value;
                _currentReferenceIsPersistentTest = true;
                return true;
            }
            if (_persistentSubjectId == null
                || string.IsNullOrEmpty(_persistentSubjectId.Value))
            {
                return false;
            }
            Location tracked = World.All<Location>().FirstOrDefault(
                IsTrackedSavedSubject);
            if (tracked == null)
            {
                return false;
            }
            _currentReference = tracked;
            _currentReferenceIsReanimationTest = _trackedUsesDiagnosticBridge.Value;
            _currentReferenceIsPersistentTest = true;
            ReferenceDefinition definition = Definitions.Values.Concat(IconReferenceDefinitions.Values).FirstOrDefault(
                candidate => string.Equals(
                    candidate.LocationTemplateGuid,
                    _persistentSubjectTemplateGuid.Value,
                    StringComparison.Ordinal));
            _currentDisplayName = definition == null
                ? "Persistent Test Subject"
                : definition.DisplayName + (_trackedUsesDiagnosticBridge.Value
                    ? " [persistent reanimation test]" : " [saved lifecycle; no bypass]");
            LogDiagnostic(
                "Reacquired persistent test subject " + _currentDisplayName
                + "; modelId=" + ((Model)tracked).ID + ".");
            return true;
        }

        private void ClearPersistentSubjectTracking()
        {
            if (_persistentSubjectId == null
                || _persistentSubjectTemplateGuid == null)
            {
                return;
            }
            _persistentSubjectId.Value = string.Empty;
            _persistentSubjectTemplateGuid.Value = string.Empty;
            Config.Save();
        }

        private void ForgetMissingPersistentSubject()
        {
            if (_persistentSubjectId == null
                || string.IsNullOrEmpty(_persistentSubjectId.Value))
            {
                Logger.LogWarning(
                    "There is no persistent diagnostic subject tracking to forget.");
                return;
            }
            if (TryReacquirePersistentSubject())
            {
                Logger.LogWarning(
                    "The tracked persistent test subject is loaded. Use Despawn Current so the subject is removed before its tracking is cleared.");
                return;
            }

            string trackedId = _persistentSubjectId.Value;
            string trackedTemplate = _persistentSubjectTemplateGuid == null
                ? string.Empty
                : _persistentSubjectTemplateGuid.Value;
            _currentReference = null;
            _currentDisplayName = string.Empty;
            _currentReferenceIsReanimationTest = false;
            _currentReferenceIsPersistentTest = false;
            ClearPersistentSubjectTracking();
            Logger.LogInfo(
                "Forgot missing persistent test subject tracking; modelId="
                + trackedId
                + "; locationTemplate=" + trackedTemplate
                + ". No loaded game model was discarded.");
        }

        private void RotateCurrent(float degrees)
        {
            if ((_currentReference == null
                    || _currentReference.HasBeenDiscarded)
                && !TryReacquirePersistentSubject())
            {
                _currentReference = null;
                Logger.LogWarning("There is no active reference creature to rotate.");
                return;
            }
            if (_currentReference.ViewParent == null)
            {
                Logger.LogWarning("The active reference creature's visual is not loaded yet.");
                return;
            }

            _currentReference.ViewParent.transform.Rotate(
                0.0f,
                degrees,
                0.0f,
                Space.World);
            LogDiagnostic(
                "Rotated " + _currentDisplayName + " by " + degrees + " degrees.");
        }

        private bool DespawnCurrent(string reason)
        {
            if ((_currentReference == null
                    || _currentReference.HasBeenDiscarded)
                && !TryReacquirePersistentSubject()
                && _persistentSubjectId != null
                && !string.IsNullOrEmpty(_persistentSubjectId.Value))
            {
                Logger.LogWarning(
                    "The tracked persistent test subject is not loaded and was not discarded. Return to its saved area before using Despawn Current.");
                return false;
            }
            Location reference = _currentReference;
            if ((string.Equals(reason, "config action", StringComparison.Ordinal)
                    || string.Equals(reason, "replacement spawn", StringComparison.Ordinal))
                && reference != null
                && !reference.HasBeenDiscarded
                && reference.Interactability == LocationInteractability.Hidden
                && (_currentReferenceIsReanimationTest
                    || !((Model)reference).IsNotSaved))
            {
                Logger.LogWarning(
                    "The source corpse is serving. End or dismiss its servant before despawning it.");
                return false;
            }
            _currentReference = null;
            string displayName = _currentDisplayName;
            _currentDisplayName = string.Empty;
            _currentReferenceIsReanimationTest = false;
            bool persistentTest = _currentReferenceIsPersistentTest
                || IsTrackedSavedSubject(reference);
            _currentReferenceIsPersistentTest = false;
            if (reference == null || reference.HasBeenDiscarded)
            {
                return true;
            }

            reference.Discard();
            if (persistentTest)
            {
                ClearPersistentSubjectTracking();
            }
            LogDiagnostic("Despawned " + displayName + " during " + reason + ".");
            return true;
        }

        private void AuditTrackedTestSubject()
        {
            string trackedId = _persistentSubjectId == null
                ? string.Empty
                : _persistentSubjectId.Value;
            string trackedTemplate = _persistentSubjectTemplateGuid == null
                ? string.Empty
                : _persistentSubjectTemplateGuid.Value;
            bool loaded = TryReacquirePersistentSubject();
            Location subject = loaded ? _currentReference : null;
            NpcElement npc = subject == null
                ? null
                : subject.TryGetElement<NpcElement>();
            Logger.LogInfo(
                "PERSISTENCE_TEST"
                + " | diagnosticBridge=" + _trackedUsesDiagnosticBridge.Value
                + " | tracked=" + !string.IsNullOrEmpty(trackedId)
                + " | loaded=" + loaded
                + " | modelId=" + trackedId
                + " | locationTemplate=" + trackedTemplate
                + " | discarded=" + (subject != null && subject.HasBeenDiscarded)
                + " | notSaved=" + (subject != null && ((Model)subject).IsNotSaved)
                + " | living=" + (npc != null && npc.IsAlive)
                + " | corpse=" + (subject != null
                    && subject.TryGetElement<Corpse>() != null)
                + " | dummy=" + (subject != null
                    && subject.TryGetElement<NpcDummy>() != null)
                + " | interactability=" + (subject == null
                    ? "<missing>"
                    : subject.Interactability.ToString())
                + " | domain=" + (subject == null
                    || subject.CurrentDomain == null
                        ? "<missing>"
                        : subject.CurrentDomain.ToString()));
        }

        private void AuditCurrentTestSubject()
        {
            Location subject = _currentReference;
            if ((subject == null || subject.HasBeenDiscarded)
                && !TryReacquirePersistentSubject())
            {
                Logger.LogWarning(
                    "No current or tracked persistent test subject is loaded.");
                return;
            }
            subject = _currentReference;
            if (subject == null || subject.HasBeenDiscarded)
            {
                Logger.LogWarning(
                    "The current test subject is no longer available.");
                return;
            }

            NpcTemplate npcTemplate = NpcTemplate.FromNpcOrDummy(subject);
            NpcElement npc = subject.TryGetElement<NpcElement>();
            Corpse corpse = subject.TryGetElement<Corpse>();
            NpcDummy dummy = subject.TryGetElement<NpcDummy>();
            Hero hero = Hero.Current;
            bool? hostile = null;
            if (hero != null && npc != null)
            {
                hostile = npc.IsHostileTo(hero);
            }
            else if (hero != null && corpse != null && corpse.Faction != null)
            {
                hostile = corpse.Faction.IsHostileTo(hero.Faction);
            }

            LocationSpec spec = subject.Spec;
            NpcAttachment attachment = spec == null
                ? null
                : spec.GetComponent<NpcAttachment>();
            if (attachment == null && subject.Template != null)
            {
                attachment = subject.Template.GetComponent<NpcAttachment>();
            }
            bool storyOnDeath = attachment != null
                && attachment.StoryOnDeath != null
                && attachment.StoryOnDeath.IsSet;
            string state = corpse != null
                ? "corpse"
                : npc != null
                    ? "living"
                    : dummy != null
                        ? "dummy"
                        : "no-npc-state";

            Logger.LogInfo(
                "REFERENCE_TEST"
                + " | displayName=" + _currentDisplayName
                + " | npcName=" + (npcTemplate == null
                    ? "none"
                    : npcTemplate.name)
                + " | npcGuid=" + (npcTemplate == null
                    ? "none"
                    : npcTemplate.GUID)
                + " | npcType=" + (npcTemplate == null
                    ? "none"
                    : npcTemplate.NpcType.ToString())
                + " | modelId=" + ((Model)subject).ID
                + " | state=" + state
                + " | alive=" + (npc != null && npc.IsAlive)
                + " | hostile=" + (hostile.HasValue
                    ? hostile.Value.ToString()
                    : "unknown")
                + " | notSaved=" + ((Model)subject).IsNotSaved
                + " | diagnostic=" + _currentReferenceIsReanimationTest
                + " | persistent=" + (_currentReferenceIsPersistentTest
                    || IsTrackedSavedSubject(subject))
                + " | initializer=" + (subject.Initializer == null
                    ? "none"
                    : subject.Initializer.GetType().Name)
                + " | locationTemplate=" + (subject.Template == null
                    ? "none"
                    : subject.Template.GUID)
                + " | attachment=" + (attachment == null
                    ? "none"
                    : attachment.GetType().Name)
                + " | storyOnDeath=" + storyOnDeath
                + " | interactability=" + subject.Interactability
                + " | domain=" + (subject.CurrentDomain == null
                    ? "none"
                    : subject.CurrentDomain.ToString()));
        }

        private void AuditLoadedMinibosses()
        {
            int count = 0;
            foreach (Location location in World.All<Location>())
            {
                if (location == null || location.HasBeenDiscarded)
                {
                    continue;
                }

                NpcTemplate npcTemplate = NpcTemplate.FromNpcOrDummy(location);
                if (npcTemplate == null || npcTemplate.NpcType != NpcType.MiniBoss)
                {
                    continue;
                }

                count++;
                NpcElement npc = location.TryGetElement<NpcElement>();
                NpcDummy dummy = location.TryGetElement<NpcDummy>();
                LocationSpec spec = location.Spec;
                NpcAttachment attachment = spec == null
                    ? null
                    : spec.GetComponent<NpcAttachment>();
                if (attachment == null && location.Template != null)
                {
                    attachment = location.Template.GetComponent<NpcAttachment>();
                }

                bool storyOnDeath = attachment != null
                    && attachment.StoryOnDeath != null
                    && attachment.StoryOnDeath.IsSet;
                bool protectedAttachment = spec != null
                    && (spec.GetComponent<NpcPresenceAttachment>() != null
                        || spec.GetComponent<ShopAttachment>() != null
                        || spec.GetComponent<DialogueAttachment>() != null
                        || spec.GetComponent<TemporaryDeathAttachment>() != null
                        || spec.GetComponent<KillPreventionAttachment>() != null
                        || spec.GetComponent<NpcKillOnSpawnAttachment>() != null);
                bool protectedElement = location.HasElement<GameplayUniqueLocation>()
                    || location.HasElement<NpcPresence>()
                    || location.HasElement<Shop>()
                    || location.HasElement<DialogueAction>();
                bool uniqueNpc = npc != null
                    && (npc.IsUnique
                        || npc.StoryOnDeath != null
                        || npc.NpcPresence != null);
                bool structurallyEligible = attachment is RepetitiveNpcAttachment
                    && !storyOnDeath
                    && !protectedAttachment
                    && !protectedElement
                    && !uniqueNpc;

                string initializer = location.Initializer == null
                    ? "none"
                    : location.Initializer.GetType().Name;
                string locationTemplate = location.Template == null
                    ? "none"
                    : location.Template.GUID;
                string state = location.TryGetElement<Corpse>() != null
                    ? "corpse"
                    : npc != null
                        ? "living"
                        : dummy != null
                            ? "dummy"
                            : "no-npc-state";
                Logger.LogInfo(
                    "MINIBOSS_AUDIT"
                    + " | name=" + npcTemplate.name
                    + " | npcGuid=" + npcTemplate.GUID
                    + " | locationId=" + ((Model)location).ID
                    + " | state=" + state
                    + " | initializer=" + initializer
                    + " | notSaved=" + ((Model)location).IsNotSaved
                    + " | locationTemplate=" + locationTemplate
                    + " | attachment=" + (attachment == null
                        ? "none"
                        : attachment.GetType().Name)
                    + " | storyOnDeath=" + storyOnDeath
                    + " | protectedAttachment=" + protectedAttachment
                    + " | protectedElement=" + protectedElement
                    + " | uniqueNpc=" + uniqueNpc
                    + " | structurallyEligible=" + structurallyEligible);
            }

            Logger.LogInfo(
                "MINIBOSS_AUDIT_SUMMARY | loaded=" + count
                + " | scene=" + SceneManager.GetActiveScene().name);
        }

        private void AuditLoadedEnemyCounts()
        {
            Hero hero = Hero.Current;
            Dictionary<string, LoadedEnemyCount> counts =
                new Dictionary<string, LoadedEnemyCount>(StringComparer.Ordinal);
            foreach (Location location in World.All<Location>())
            {
                if (location == null || location.HasBeenDiscarded)
                {
                    continue;
                }

                NpcTemplate npcTemplate = NpcTemplate.FromNpcOrDummy(location);
                if (npcTemplate == null
                    || npcTemplate.IsSummon
                    || (npcTemplate.NpcType != NpcType.Critter
                        && npcTemplate.NpcType != NpcType.Trash
                        && npcTemplate.NpcType != NpcType.Normal
                        && npcTemplate.NpcType != NpcType.Elite
                        && npcTemplate.NpcType != NpcType.MiniBoss
                        && npcTemplate.NpcType != NpcType.Boss))
                {
                    continue;
                }

                string guid = npcTemplate.GUID ?? string.Empty;
                if (string.IsNullOrEmpty(guid))
                {
                    continue;
                }
                LoadedEnemyCount count;
                if (!counts.TryGetValue(guid, out count))
                {
                    count = new LoadedEnemyCount
                    {
                        DisplayName = npcTemplate.name,
                        TemplateGuid = guid,
                        NpcType = npcTemplate.NpcType
                    };
                    counts.Add(guid, count);
                }

                count.Total++;
                NpcElement npc = location.TryGetElement<NpcElement>();
                Corpse corpse = location.TryGetElement<Corpse>();
                NpcDummy dummy = location.TryGetElement<NpcDummy>();
                if (corpse != null)
                {
                    count.Corpses++;
                }
                else if (npc != null)
                {
                    count.Living++;
                }
                else if (dummy != null)
                {
                    count.Dummies++;
                }

                bool? hostile = null;
                if (hero != null && npc != null)
                {
                    hostile = npc.IsHostileTo(hero);
                }
                else if (hero != null && corpse != null && corpse.Faction != null)
                {
                    hostile = corpse.Faction.IsHostileTo(hero.Faction);
                }
                if (!hostile.HasValue)
                {
                    count.UnknownHostility++;
                }
                else if (hostile.Value)
                {
                    count.Hostile++;
                }
                else
                {
                    count.NonHostile++;
                }

                if (((Model)location).IsNotSaved)
                {
                    count.Unsaved++;
                }
                else
                {
                    count.Saved++;
                }
            }

            foreach (LoadedEnemyCount count in counts.Values
                         .OrderByDescending(value => value.Total)
                         .ThenBy(value => value.DisplayName, StringComparer.Ordinal))
            {
                Logger.LogInfo(
                    "ENEMY_CENSUS"
                    + " | name=" + count.DisplayName
                    + " | npcGuid=" + count.TemplateGuid
                    + " | npcType=" + count.NpcType
                    + " | total=" + count.Total
                    + " | living=" + count.Living
                    + " | corpses=" + count.Corpses
                    + " | dummies=" + count.Dummies
                    + " | hostile=" + count.Hostile
                    + " | nonHostile=" + count.NonHostile
                    + " | unknownHostility=" + count.UnknownHostility
                    + " | saved=" + count.Saved
                    + " | unsaved=" + count.Unsaved);
            }
            Logger.LogInfo(
                "ENEMY_CENSUS_SUMMARY"
                + " | templates=" + counts.Count
                + " | locations=" + counts.Values.Sum(value => value.Total)
                + " | hostile=" + counts.Values.Sum(value => value.Hostile)
                + " | scene=" + SceneManager.GetActiveScene().name);
        }

        private void LogDiagnostic(string message)
        {
            if (_diagnostics != null && _diagnostics.Value)
            {
                Logger.LogInfo(message);
            }
        }
    }
}
