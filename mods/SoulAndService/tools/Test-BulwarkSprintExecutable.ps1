$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$runtimePath = Join-Path $modRoot 'src\SummonRuntime.cs'
$runtime = Get-Content -LiteralPath $runtimePath -Raw

function Get-PrivateStaticMethod {
    param(
        [string] $Source,
        [string] $Signature
    )

    $start = $Source.IndexOf($Signature, [StringComparison]::Ordinal)
    if ($start -lt 0) {
        throw "Could not find '$Signature' in SummonRuntime."
    }

    $openBrace = $Source.IndexOf('{', $start)
    $depth = 0
    for ($index = $openBrace; $index -lt $Source.Length; $index++) {
        if ($Source[$index] -eq '{') {
            $depth++
        } elseif ($Source[$index] -eq '}') {
            $depth--
            if ($depth -eq 0) {
                return $Source.Substring($start, $index - $start + 1)
            }
        }
    }

    throw "Could not find the end of '$Signature' in SummonRuntime."
}

foreach ($required in @(
    'typeof(HumanoidMovementBase)',
    '"ResolveSprintingState"',
    'new[] { typeof(float), typeof(Vector2) }',
    'nameof(BeforeResolveHeroSprintingState)',
    'ref bool ____isSprintToggled',
    'TrackHeroSprintingState(__instance, false)',
    'Delegate.CreateDelegate(',
    'RequireMethod(typeof(HumanoidMovementBase), "TrackSprintingState")')) {
    if (!$runtime.Contains($required)) {
        throw "Bulwark sprint native binding is missing: $required"
    }
}

$getFormationHost = Get-PrivateStaticMethod -Source $runtime -Signature 'private static NpcHeroSummon[] GetFormationHost('
$isOwnedSummon = Get-PrivateStaticMethod -Source $runtime -Signature 'private static bool IsOwnedSummon('
$shouldSuppress = Get-PrivateStaticMethod -Source $runtime -Signature 'private static bool ShouldSuppressBulwarkSprint('
$isSprintHeld = Get-PrivateStaticMethod -Source $runtime -Signature 'private static bool IsSprintActionHeld('
$beforeResolve = Get-PrivateStaticMethod -Source $runtime -Signature 'private static bool BeforeResolveHeroSprintingState('

$source = @"
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.MovementSystems;
using Awaken.TG.Main.Utility;
using UnityEngine;

namespace BepInEx.Configuration {
    public sealed class ConfigEntry<T> {
        public T Value;
        public ConfigEntry(T value) { Value = value; }
    }
}

namespace UnityEngine {
    public static class Time {
        public static float unscaledTime;
    }
}

namespace Awaken.TG.Main.Utility {
    public static class KeyBindings {
        public static class Gameplay {
            public const string Sprint = "Sprint";
        }
    }
}

namespace Awaken.TG.Main.Heroes {
    public sealed class Hero {
        public static Hero Current;
        public bool Managed = true;
        public bool HasBeenDiscarded;
        public bool IsAlive = true;
        public VHeroController VHeroController;
    }

    public sealed class VHeroController {
        public PlayerInput Input;
    }

    public sealed class PlayerInput {
        public bool SprintHeld;
        public bool GetButtonHeld(string binding) {
            return binding == Awaken.TG.Main.Utility.KeyBindings.Gameplay.Sprint && SprintHeld;
        }
    }
}

namespace Awaken.TG.Main.Heroes.MovementSystems {
    public sealed class HumanoidMovementBase {
        public Awaken.TG.Main.Heroes.Hero ParentModel;
        public bool IsSprinting;
        public int SprintStateNotifications;

        private void TrackSprintingState(bool sprinting) {
            if (IsSprinting != sprinting) {
                IsSprinting = sprinting;
                SprintStateNotifications++;
            }
        }
    }
}

namespace Awaken.TG.Main.Fights.NPCs {
    public sealed class NpcElement {
        public bool Managed = true;
        public bool HasBeenDiscarded;
        public bool IsAlive = true;
    }
}

namespace Awaken.TG.Main.AI.SummonsAndAllies {
    public class NpcHeroSummon {
        public bool Managed = true;
        public bool HasBeenDiscarded;
        public Awaken.TG.Main.Fights.NPCs.NpcElement ParentModel;
        public Awaken.TG.Main.Heroes.Hero Ally;
        public string ID;
    }

    public sealed class NpcHeroPetAlly : NpcHeroSummon {
    }
}

namespace SoulAndService {
    internal static class ServantScopeRuntime {
        internal static bool IsManagedSummon(NpcHeroSummon summon) { return summon != null && summon.Managed; }
    }
    internal enum SummonBehavior { Guard, Hunt, Bulwark }
    internal enum TargetCommandModifierMode { Sprint, None }

    internal sealed class SoulAndServicePlugin {
        internal static SoulAndServicePlugin Instance;
        internal bool IsEnabled;
        internal ConfigEntry<bool> BulwarkAdvanceEnabled;
        internal ConfigEntry<TargetCommandModifierMode> TargetCommandModifier;
    }

    internal static class SoulProgressionRuntime {
        internal static SummonBehavior Behavior;
        internal static SummonBehavior GetSummonBehavior() { return Behavior; }
    }

    internal static class World {
        internal static readonly List<NpcHeroSummon> Summons = new List<NpcHeroSummon>();
        internal static IEnumerable<T> All<T>() where T : class {
            return Summons.Cast<T>();
        }
    }

    internal static class SummonFormationCoordinator {
        internal static void Synchronize(Hero hero, NpcHeroSummon[] summons) {
        }
    }

    internal static class SummonRuntime {
        private const float FormationHostFallbackRefreshSeconds = 0.5f;
        private static Hero _formationHostCacheHero;
        private static float _formationHostCacheExpiresAt;
        private static NpcHeroSummon[] _formationHostCache = new NpcHeroSummon[0];
        private static readonly List<NpcHeroSummon> FormationHostBuildBuffer = new List<NpcHeroSummon>();
        private static readonly Action<HumanoidMovementBase, bool> TrackHeroSprintingState =
            (Action<HumanoidMovementBase, bool>)Delegate.CreateDelegate(
                typeof(Action<HumanoidMovementBase, bool>),
                typeof(HumanoidMovementBase).GetMethod(
                    "TrackSprintingState",
                    BindingFlags.Instance | BindingFlags.NonPublic));

        private sealed class FormationHostIdComparer : IComparer<NpcHeroSummon> {
            internal static readonly FormationHostIdComparer Instance = new FormationHostIdComparer();
            public int Compare(NpcHeroSummon left, NpcHeroSummon right) {
                return string.Compare(left == null ? null : left.ID, right == null ? null : right.ID, StringComparison.Ordinal);
            }
        }

        internal static void ResetForTest() {
            _formationHostCacheHero = null;
            _formationHostCacheExpiresAt = 0f;
            _formationHostCache = new NpcHeroSummon[0];
            FormationHostBuildBuffer.Clear();
            World.Summons.Clear();
        }

$getFormationHost

$isOwnedSummon

$shouldSuppress

$isSprintHeld

$beforeResolve

        internal static bool TestShouldSuppress(Hero hero) { return ShouldSuppressBulwarkSprint(hero); }
        internal static bool TestIsOwned(NpcHeroSummon summon, Hero hero) { return IsOwnedSummon(summon, hero); }
        internal static bool TestSprintHeld(Hero hero) { return IsSprintActionHeld(hero); }
        internal static bool TestBeforeResolve(HumanoidMovementBase movement, ref bool sprintToggled) {
            return BeforeResolveHeroSprintingState(movement, ref sprintToggled);
        }
    }
}

namespace BulwarkSprintHarness {
    using Awaken.TG.Main.AI.SummonsAndAllies;
    using Awaken.TG.Main.Fights.NPCs;
    using Awaken.TG.Main.Heroes;
    using Awaken.TG.Main.Heroes.MovementSystems;
    using SoulAndService;
    using UnityEngine;

    public static class Program {
        public static void Run() {
            ActiveBulwarkSuppressesNativeSprintWithoutConsumingInput();
            NativePathIsPreservedOutsideTheExactGate();
            AllOwnershipAndHeroGuardsRejectSuppression();
            StaleMembershipIsRevalidatedBeforeSuppression();
        }

        private static Hero Reset() {
            SummonRuntime.ResetForTest();
            Time.unscaledTime = 0f;
            var hero = new Hero {
                VHeroController = new VHeroController { Input = new PlayerInput { SprintHeld = true } }
            };
            Hero.Current = hero;
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin {
                IsEnabled = true,
                BulwarkAdvanceEnabled = new BepInEx.Configuration.ConfigEntry<bool>(true),
                TargetCommandModifier = new BepInEx.Configuration.ConfigEntry<TargetCommandModifierMode>(TargetCommandModifierMode.Sprint)
            };
            SoulProgressionRuntime.Behavior = SummonBehavior.Bulwark;
            return hero;
        }

        private static NpcHeroSummon Owned(Hero hero) {
            var summon = new NpcHeroSummon {
                ID = "owned",
                Ally = hero,
                ParentModel = new NpcElement()
            };
            World.Summons.Add(summon);
            return summon;
        }

        private static void ActiveBulwarkSuppressesNativeSprintWithoutConsumingInput() {
            Hero hero = Reset();
            Owned(hero);
            var movement = new HumanoidMovementBase { ParentModel = hero, IsSprinting = true };
            bool toggled = true;
            Check(!SummonRuntime.TestBeforeResolve(movement, ref toggled), "active Bulwark must skip native sprint resolution");
            Check(!toggled, "active Bulwark must clear a latched native sprint toggle");
            Check(!movement.IsSprinting && movement.SprintStateNotifications == 1,
                "active Bulwark must stop an existing native sprint through its tracker");
            Check(SummonRuntime.TestSprintHeld(hero), "Bulwark must leave raw Sprint input available to commands");
        }

        private static void NativePathIsPreservedOutsideTheExactGate() {
            Hero hero = Reset();
            var movement = new HumanoidMovementBase { ParentModel = hero, IsSprinting = true };
            bool toggled = true;
            Check(SummonRuntime.TestBeforeResolve(movement, ref toggled), "no living servant must preserve native sprint resolution");
            Check(toggled && movement.IsSprinting && movement.SprintStateNotifications == 0,
                "native denial path must not clear toggle or sprint state");

            Owned(hero);
            SoulProgressionRuntime.Behavior = SummonBehavior.Guard;
            Check(SummonRuntime.TestBeforeResolve(movement, ref toggled), "Guard must preserve native sprint resolution");
            SoulProgressionRuntime.Behavior = SummonBehavior.Hunt;
            Check(SummonRuntime.TestBeforeResolve(movement, ref toggled), "Hunt must preserve native sprint resolution");
            SoulProgressionRuntime.Behavior = SummonBehavior.Bulwark;
            SoulAndServicePlugin.Instance.BulwarkAdvanceEnabled.Value = false;
            Check(SummonRuntime.TestBeforeResolve(movement, ref toggled), "disabled Bulwark Advance must preserve native sprint resolution");
            SoulAndServicePlugin.Instance.BulwarkAdvanceEnabled.Value = true;
            SoulAndServicePlugin.Instance.TargetCommandModifier.Value = TargetCommandModifierMode.None;
            Check(SummonRuntime.TestBeforeResolve(movement, ref toggled), "modifier None must preserve native sprint resolution");
        }

        private static void AllOwnershipAndHeroGuardsRejectSuppression() {
            Hero hero = Reset();
            var movement = new HumanoidMovementBase { ParentModel = hero, IsSprinting = true };
            NpcHeroSummon owned = Owned(hero);
            Check(SummonRuntime.TestIsOwned(owned, hero), "live owned servant must be recognized");

            SoulAndServicePlugin.Instance.IsEnabled = false;
            bool toggled = true;
            Check(SummonRuntime.TestBeforeResolve(movement, ref toggled), "disabled or borrowed-hero-disabled plugin must preserve native sprint");
            SoulAndServicePlugin.Instance.IsEnabled = true;
            Hero.Current = new Hero();
            Check(!SummonRuntime.TestShouldSuppress(hero), "noncurrent hero must not suppress sprint");
            Hero.Current = hero;
            hero.HasBeenDiscarded = true;
            Check(!SummonRuntime.TestShouldSuppress(hero), "discarded hero must not suppress sprint");
            hero.HasBeenDiscarded = false;
            hero.IsAlive = false;
            Check(!SummonRuntime.TestShouldSuppress(hero), "dead hero must not suppress sprint");
            hero.IsAlive = true;

            SummonRuntime.ResetForTest();
            var foreign = new NpcHeroSummon { Ally = new Hero(), ParentModel = new NpcElement() };
            World.Summons.Add(foreign);
            Check(!SummonRuntime.TestIsOwned(foreign, hero) && !SummonRuntime.TestShouldSuppress(hero),
                "nonowned servant must not suppress sprint");
            SummonRuntime.ResetForTest();
            World.Summons.Add(new NpcHeroPetAlly { Ally = hero, ParentModel = new NpcElement() });
            Check(!SummonRuntime.TestShouldSuppress(hero), "pet-only membership must not suppress sprint");
            Check(!SummonRuntime.TestShouldSuppress(null), "null hero must not suppress sprint");
        }

        private static void StaleMembershipIsRevalidatedBeforeSuppression() {
            Hero hero = Reset();
            NpcHeroSummon owned = Owned(hero);
            Check(SummonRuntime.TestShouldSuppress(hero), "live owned servant must activate Bulwark suppression");
            owned.ParentModel.IsAlive = false;
            Check(!SummonRuntime.TestIsOwned(owned, hero), "dead cached servant must no longer be owned");
            Check(!SummonRuntime.TestShouldSuppress(hero),
                "stale formation cache must be revalidated before Bulwark suppression");

            hero = Reset();
            owned = Owned(hero);
            Check(SummonRuntime.TestShouldSuppress(hero), "fresh owned servant must rebuild the formation cache");
            owned.HasBeenDiscarded = true;
            Check(!SummonRuntime.TestIsOwned(owned, hero), "discarded cached servant must no longer be owned");
            Check(!SummonRuntime.TestShouldSuppress(hero),
                "discarded servant retained by the cache must not suppress sprint");

            hero = Reset();
            owned = Owned(hero);
            Check(SummonRuntime.TestShouldSuppress(hero), "fresh owned servant must activate Bulwark suppression");
            owned.ParentModel.HasBeenDiscarded = true;
            Check(!SummonRuntime.TestIsOwned(owned, hero), "discarded cached parent must no longer be owned");
            Check(!SummonRuntime.TestShouldSuppress(hero),
                "discarded servant parent retained by the cache must not suppress sprint");
        }

        private static void Check(bool value, string message) {
            if (!value) throw new InvalidOperationException(message);
        }
    }
}
"@

Add-Type -TypeDefinition $source
[BulwarkSprintHarness.Program]::Run()
Write-Output 'Bulwark sprint executable regressions passed.'
