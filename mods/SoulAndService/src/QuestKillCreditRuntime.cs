using System;
using System.Collections.Generic;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Stories.Quests;
using Awaken.TG.Main.Stories.Quests.Objectives.Trackers;
using HarmonyLib;

namespace SoulAndService
{
    internal static class QuestKillCreditRuntime
    {
        private static readonly MethodInfo OnHeroKilledSomething =
            AccessTools.Method(typeof(KillTracker), "OnHeroKilledSomething");
        private static bool _unavailable;

        internal static void Patch(Harmony harmony)
        {
            if (OnHeroKilledSomething == null)
            {
                throw new MissingMethodException(typeof(KillTracker).FullName, "OnHeroKilledSomething");
            }
            harmony.Patch(AccessTools.Method(typeof(HealthElement), "OnDeathEvents")
                    ?? throw new MissingMethodException(typeof(HealthElement).FullName, "OnDeathEvents"),
                prefix: new HarmonyMethod(typeof(QuestKillCreditRuntime), nameof(BeforeDeathEvents)));
        }

        private static void BeforeDeathEvents(DamageOutcome outcome)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || !plugin.IsEnabled || _unavailable || outcome.Damage == null)
            {
                return;
            }
            NpcElement attacker = outcome.AttackerPure as NpcElement;
            NpcHeroSummon root;
            if (attacker == null || attacker.HasElement<NpcHeroSummon>()
                || !SummonerRuntime.TryGetServingRoot(attacker, out root)
                || !(outcome.TargetPure is NpcElement))
            {
                return;
            }
            try
            {
                // Run at the native death-event boundary, not on damage/rank credit.
                // Native hero summons already emit the event and are excluded above.
                // Snapshot because objective transitions can discard trackers.
                List<KillTracker> trackers = new List<KillTracker>();
                foreach (KillTracker tracker in World.All<KillTracker>())
                {
                    trackers.Add(tracker);
                }
                foreach (KillTracker tracker in trackers)
                {
                    Quest quest = tracker.ParentModel == null ? null : tracker.ParentModel.ParentModel;
                    if (tracker.HasBeenDiscarded || quest == null || !tracker.CanBeCompleted
                        || quest.State != QuestState.Active || quest.Template == null
                        || quest.Template.GUID != "3497cc087a79de74691247bc5ae58797")
                    {
                        continue;
                    }
                    string objective = tracker.ParentModel.Guid;
                    if (objective != "c4375b7f-317b-4330-a164-40d9f8da80d7"
                        && objective != "fe79e1e8-3291-431e-b4c3-e39fb659c699")
                    {
                        continue;
                    }
                    // Native victim/weapon matching and objective failure semantics
                    // stay authoritative. Do not rebroadcast a global summon kill.
                    OnHeroKilledSomething.Invoke(tracker, new object[] { outcome });
                }
            }
            catch (Exception exception)
            {
                _unavailable = true;
                plugin.LogWarning("Dependent-summon quest kill credit disabled: " + exception.Message);
            }
        }
    }
}
