namespace ServantHostilityHarness
{
    public sealed class NpcAI
    {
        public bool Working = true;
    }
}

namespace Awaken.TG.Main.Character
{
    public interface ICharacter
    {
    }
}

namespace Awaken.TG.Main.Heroes
{
    public sealed class Hero : Awaken.TG.Main.Character.ICharacter
    {
        public static Hero Current;
    }
}

namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    public class NpcHeroSummon
    {
    }

    public sealed class NpcHeroPetAlly : NpcHeroSummon
    {
    }
}

namespace Awaken.TG.Main.Fights.NPCs
{
    public sealed class NpcElement : Awaken.TG.Main.Character.ICharacter
    {
        public bool HasBeenDiscarded;
        public bool IsAlive = true;
        public bool IsUnconscious;
        public bool HasCompletelyInitialized = true;
        public bool HasPerception = true;
        public bool IsHeroSummon;
        public ServantHostilityHarness.NpcAI NpcAI = new ServantHostilityHarness.NpcAI();
        public bool HostileToHero;
        public bool AllowCombatHostility = true;
        public int CombatHostilityApplications;
        public Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon ServingRoot;

        public bool IsHostileToHero()
        {
            return HostileToHero;
        }

        public void ApplyCombatHostility(Awaken.TG.Main.Heroes.Hero hero)
        {
            CombatHostilityApplications++;
            if (AllowCombatHostility)
            {
                HostileToHero = true;
            }
        }
    }
}

namespace Awaken.TG.Main.AI
{
    public sealed class TargetOverrideElement
    {
        public Awaken.TG.Main.Character.ICharacter GetTarget(
            Awaken.TG.Main.Character.ICharacter owner)
        {
            return null;
        }
    }
}

namespace Awaken.TG.Main.Fights.Factions
{
    public static class WithFactionUtils
    {
        public static bool WantToFight(
            Awaken.TG.Main.Fights.NPCs.NpcElement actor,
            Awaken.TG.Main.Fights.NPCs.NpcElement target)
        {
            return false;
        }
    }
}

namespace HarmonyLib
{
    public sealed class Harmony
    {
        public void Patch(object method, HarmonyMethod postfix = null)
        {
        }
    }

    public sealed class HarmonyMethod
    {
        public HarmonyMethod(System.Type type, string name)
        {
        }
    }

    public static class AccessTools
    {
        public static System.Reflection.MethodInfo Method(
            System.Type type,
            string name,
            System.Type[] arguments)
        {
            return type.GetMethod(name, arguments);
        }
    }
}

namespace SoulAndService
{
    internal sealed class SoulAndServicePlugin
    {
        internal static SoulAndServicePlugin Instance;
        internal bool IsEnabled;
    }

    internal static class SummonerRuntime
    {
        internal static bool TryGetServingRoot(
            Awaken.TG.Main.Fights.NPCs.NpcElement npc,
            out Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon root)
        {
            root = npc == null ? null : npc.ServingRoot;
            return root != null
                && !(root is Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroPetAlly);
        }
    }
}

namespace ServantHostilityHarness
{
    internal sealed class OtherCharacter : Awaken.TG.Main.Character.ICharacter
    {
    }

    public static class Program
    {
        private static readonly System.Reflection.MethodInfo AfterWantToFight =
            typeof(SoulAndService.ServantHostilityRuntime).GetMethod(
                "AfterWantToFight",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        private static readonly System.Reflection.MethodInfo AfterGetOverrideTarget =
            typeof(SoulAndService.ServantHostilityRuntime).GetMethod(
                "AfterGetOverrideTarget",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        public static void Run()
        {
            ProtectedPairDirections();
            NativeHostilityAndOverrideBoundaries();
            DisabledAndMissingPluginPreserveNativeResults();
            CommandValidationHasNoMutation();
        }

        private static void Reset(bool enabled = true)
        {
            Awaken.TG.Main.Heroes.Hero.Current = new Awaken.TG.Main.Heroes.Hero();
            SoulAndService.SoulAndServicePlugin.Instance = new SoulAndService.SoulAndServicePlugin {
                IsEnabled = enabled
            };
        }

        private static Awaken.TG.Main.Fights.NPCs.NpcElement Npc(
            bool hostile = false,
            Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon root = null)
        {
            return new Awaken.TG.Main.Fights.NPCs.NpcElement {
                HostileToHero = hostile,
                ServingRoot = root
            };
        }

        private static void ProtectedPairDirections()
        {
            Reset();
            var root = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon();
            var servant = Npc(false, root);
            var child = Npc(false, root);
            var neutral = Npc();
            Check(!Want(servant, child, true), "owned root and child must never attack each other");
            Check(!Want(servant, neutral, true), "owned actor must not attack neutral NPC");
            Check(!Want(neutral, servant, true), "neutral NPC must not attack owned actor");
            Check(!Want(child, servant, true), "owned child and root direction must be symmetric");
            Check(!Want(servant, neutral, false), "protected native false must remain false");
            var petRoot = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroPetAlly();
            var pet = Npc(true, petRoot);
            pet.IsHeroSummon = true;
            Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon ignoredRoot;
            Check(!SoulAndService.SummonerRuntime.TryGetServingRoot(pet, out ignoredRoot),
                "native pets must remain outside the owned-servant resolver");
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(
                    Awaken.TG.Main.Heroes.Hero.Current, pet),
                "native pets must not be attack-command targets");
        }

        private static void NativeHostilityAndOverrideBoundaries()
        {
            Reset();
            var root = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon();
            var servant = Npc(false, root);
            var hostile = Npc(true);
            var unrelatedA = Npc();
            var unrelatedB = Npc();
            Check(Want(servant, hostile, true), "hostile target must preserve native attack decision");
            Check(!Want(unrelatedA, unrelatedB, false), "unrelated native false must remain false");
            Check(Want(unrelatedA, unrelatedB, true), "unrelated native true must remain true");
            var neutral = Npc();
            Check(Override(servant, neutral) == null, "friendly override target must be cleared");
            neutral.HostileToHero = true;
            Check(Override(servant, neutral) == neutral,
                "override suppression must restore when the target becomes hostile");
            neutral.HostileToHero = false;
            Check(Override(servant, neutral) == null,
                "override suppression must return when native hostility is cleared");
            Check(Override(unrelatedA, unrelatedB) == unrelatedB, "unrelated override must remain intact");
            var other = new OtherCharacter();
            Check(Override(other, unrelatedB) == unrelatedB, "non-NPC override owner must remain intact");
            Check(Override(servant, other) == other, "non-NPC override target must remain intact");
        }

        private static void DisabledAndMissingPluginPreserveNativeResults()
        {
            Reset(false);
            var servant = Npc(false, new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon());
            var neutral = Npc();
            Check(Want(servant, neutral, true), "disabled plugin must not filter native hostility");
            Check(Override(servant, neutral) == neutral, "disabled plugin must not filter overrides");
            SoulAndService.SoulAndServicePlugin.Instance = null;
            Check(Want(servant, neutral, true), "missing plugin must not filter native hostility");
            Check(Override(servant, neutral) == neutral, "missing plugin must not filter overrides");
        }

        private static void CommandValidationHasNoMutation()
        {
            Reset();
            var friendly = Npc();
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(
                Awaken.TG.Main.Heroes.Hero.Current, friendly),
                "friendly or neutral NPCs must not offer attack commands");
            var valid = Npc(true);
            Check(SoulAndService.ServantHostilityRuntime.CanOrderAttack(
                Awaken.TG.Main.Heroes.Hero.Current, valid), "hostile NPC must be orderable");
            Check(valid.CombatHostilityApplications == 0 && valid.HostileToHero,
                "hover validation must not mutate hostility state");
            valid.HostileToHero = false;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(
                    Awaken.TG.Main.Heroes.Hero.Current, valid),
                "command revalidation must reject a target that became friendly after selection");
            Check(valid.CombatHostilityApplications == 0 && !valid.HostileToHero,
                "revalidation must not restore hostility or mutate the target");
            valid.HostileToHero = true;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(
                new Awaken.TG.Main.Heroes.Hero(), valid), "foreign hero must fail command validation");
            valid.HasBeenDiscarded = true;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(
                Awaken.TG.Main.Heroes.Hero.Current, valid), "discarded target must fail command validation");
            valid.HasBeenDiscarded = false;
            valid.IsAlive = false;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "dead target must fail command validation");
            valid.IsAlive = true;
            valid.IsUnconscious = true;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "unconscious target must fail command validation");
            valid.IsUnconscious = false;
            valid.HasCompletelyInitialized = false;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "unready target must fail command validation");
            valid.HasCompletelyInitialized = true;
            valid.HasPerception = false;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "target without perception must fail command validation");
            valid.HasPerception = true;
            valid.NpcAI = null;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "target without AI must fail command validation");
            valid.NpcAI = new NpcAI { Working = false };
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "inactive AI must fail command validation");
            valid.NpcAI.Working = true;
            valid.IsHeroSummon = true;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "owned root must fail command validation");
            valid.IsHeroSummon = false;
            valid.ServingRoot = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon();
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "owned child must fail command validation");
            valid.ServingRoot = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroPetAlly();
            valid.IsHeroSummon = true;
            Check(!SoulAndService.ServantHostilityRuntime.CanOrderAttack(Awaken.TG.Main.Heroes.Hero.Current, valid), "native pet must fail command validation even when resolver excludes it");
            Check(valid.CombatHostilityApplications == 0 && valid.HostileToHero,
                "every rejected hover validation must remain side-effect free");
        }

        private static bool Want(
            Awaken.TG.Main.Fights.NPCs.NpcElement actor,
            Awaken.TG.Main.Fights.NPCs.NpcElement target,
            bool nativeResult)
        {
            object[] args = { actor, target, nativeResult };
            AfterWantToFight.Invoke(null, args);
            return (bool)args[2];
        }

        private static Awaken.TG.Main.Character.ICharacter Override(
            Awaken.TG.Main.Character.ICharacter owner,
            Awaken.TG.Main.Character.ICharacter target)
        {
            object[] args = { owner, target };
            AfterGetOverrideTarget.Invoke(null, args);
            return (Awaken.TG.Main.Character.ICharacter)args[1];
        }

        private static void Check(bool value, string message)
        {
            if (!value)
            {
                throw new System.InvalidOperationException(message);
            }
        }
    }
}
