using System;
using System.Collections.Generic;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.Combat.Behaviours.Abstracts;
using Awaken.TG.Main.AI.Combat.Behaviours.MagicBehaviours;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes.Statuses.Duration;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Setup;
using Awaken.TG.Main.Templates;
using HarmonyLib;
using UnityEngine;

namespace SoulAndService
{
    [Serializable]
    internal sealed class SummonerSnapshot
    {
        public int Version = 1;
        public SummonerCooldownSnapshot[] Cooldowns = new SummonerCooldownSnapshot[0];
        public SummonerChildSnapshot[] Children = new SummonerChildSnapshot[0];
    }

    [Serializable]
    internal sealed class SummonerCooldownSnapshot
    {
        public string TemplateGuid;
        public float Remaining;
    }

    [Serializable]
    internal sealed class SummonerChildSnapshot
    {
        public int OwnerIndex = -1;
        public string TemplateGuid;
        public string NpcTemplateGuid;
        public float HealthFraction;
        public SummonerCooldownSnapshot[] Cooldowns = new SummonerCooldownSnapshot[0];
    }

    internal static class SummonerPersistenceRuntime
    {
        private sealed class Recovery
        {
            internal NpcHeroSummon Root;
            internal SummonerSnapshot Snapshot;
            internal Action Failed;
            internal readonly List<NpcElement> Restored = new List<NpcElement>();
            internal bool Waiting;
            internal bool Started;
            internal float StartedAt;
        }

        private static readonly Dictionary<NpcHeroSummon, Recovery> Recoveries =
            new Dictionary<NpcHeroSummon, Recovery>();
        private static readonly Dictionary<NpcElement, Dictionary<string, float>> CooldownDeadlines =
            new Dictionary<NpcElement, Dictionary<string, float>>();
        private static readonly FieldInfo AllyTemplateField =
            AccessTools.Field(typeof(SummonAllyBehaviour), "allyToSpawn");
        private static readonly FieldInfo AllyCapField =
            AccessTools.Field(typeof(SummonAllyBehaviour), "maxAlliesSpawned");
        private static float _nextCleanup;

        // Audited alternate weapon profiles may not be active when a copy first
        // loads. These exact relationships allow its existing children to return.
        private static readonly Dictionary<string, string> ReviewedChildren =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "af1ac6847ab7db742bbf7a45f2e3b27c", "563a22cd1e62aee44bc418ddeb9913c3" },
                { "4449b06bc34b95c48a329caeb9e9ac2a", "e55d3955713239a4293c9345bfed3831" },
                { "26cd6f9800dfba240b348211b862039a", "1335f2fa315e5cc4cb95f8f324d68ddc" },
                { "2295bffda1277d74fa5633143cce3d23", "563a22cd1e62aee44bc418ddeb9913c3" },
                { "b96fece76ca1ec345b6f2fc0695c3cce", "a784f7280f4be9947a3de1f6ef5ae9c9" },
                { "b0933c463c64c58409c7fdb8ca73706f", "560b1076391307948b338acf33d85a1a" },
                { "8c9f2039c1cdcb341b288e67631a8b1b", "90a2f4f64017919489c1f767767f9c7b" },
                { "8e0622644ed62f542856d76a0e49284a", "90a2f4f64017919489c1f767767f9c7b" },
                { "9c11e5fefd143df498ca8a630541b0e7", "a420b7846d0637747a4e25ff61400c59" },
                { "d7245fe80db33d54fa766b2dd36b27d7", "a420b7846d0637747a4e25ff61400c59" },
                { "8a709501a390f4141baa2bc4dcfef4ab", "b4d6d0cdf7a39724db316ab86a965e71" },
                { "afe81c0ae17b3f2488f11872c71722cc", "b4d6d0cdf7a39724db316ab86a965e71" },
                { "7f2a43cfb3a24424386e9f5e4ec951de", "46d8572945a39cb4dacf2a791a04b3b0" }
            };

        internal static void Patch(Harmony harmony)
        {
            if (AllyTemplateField == null || AllyCapField == null)
            {
                throw new MissingFieldException("Native summon profile fields could not be resolved.");
            }
            harmony.Patch(AccessTools.DeclaredMethod(typeof(SummonAllyBehaviour), "UseConditionsEnsured"),
                postfix: new HarmonyMethod(typeof(SummonerPersistenceRuntime), nameof(AfterSummonConditions)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(SummonAllyBehaviour), "SpawnSummon"),
                prefix: new HarmonyMethod(typeof(SummonerPersistenceRuntime), nameof(BeforeSpawnSummon)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(SummonAllyBehaviour), "InitializeAlly"),
                prefix: new HarmonyMethod(typeof(SummonerPersistenceRuntime), nameof(BeforeInitializeAlly)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(EnemyBehaviourBase), "ApplyCooldown"),
                postfix: new HarmonyMethod(typeof(SummonerPersistenceRuntime), nameof(AfterApplyCooldown)));
        }

        private static string GetChildTemplate(SummonAllyBehaviour behaviour)
        {
            TemplateReference reference = AllyTemplateField.GetValue(behaviour) as TemplateReference;
            return reference == null ? string.Empty : reference.GUID;
        }

        private static void BeforeInitializeAlly(SummonAllyBehaviour __instance, Location ally)
        {
            NpcHeroSummon root;
            if (ally != null && SummonerRuntime.TryGetServingRoot(__instance.ParentModel.NpcElement, out root)
                && ServantScopeRuntime.IsManagedSummon(root)
                && root.ParentModel.ParentModel.MarkedNotSaved)
            {
                TransientServantSaveRuntime.MarkDependent(ally, root.ParentModel.ParentModel);
            }
        }

        private static void AfterApplyCooldown(EnemyBehaviourBase __instance)
        {
            SummonAllyBehaviour behaviour = __instance as SummonAllyBehaviour;
            NpcHeroSummon root;
            if (behaviour != null && SummonerRuntime.TryGetServingRoot(behaviour.ParentModel.NpcElement, out root)
                && ServantScopeRuntime.IsManagedSummon(root))
            {
                RememberCooldown(behaviour);
            }
        }

        private static void RememberCooldown(SummonAllyBehaviour behaviour)
        {
            EnemyBehaviourCooldown cooldown = behaviour.TryGetElement<EnemyBehaviourCooldown>();
            TimeDuration duration = cooldown == null ? null : cooldown.Duration as TimeDuration;
            if (duration == null || duration.IsInfinite)
            {
                return;
            }
            NpcElement owner = behaviour.ParentModel.NpcElement;
            Dictionary<string, float> deadlines;
            if (!CooldownDeadlines.TryGetValue(owner, out deadlines))
            {
                deadlines = new Dictionary<string, float>(StringComparer.Ordinal);
                CooldownDeadlines[owner] = deadlines;
            }
            deadlines[GetChildTemplate(behaviour)] = Time.time + Math.Max(0.0f, duration.TimeLeft);
        }

        private static void AfterSummonConditions(SummonAllyBehaviour __instance, ref bool __result)
        {
            if (EncounterHostRuntime.IsRecoveringNpc(__instance.ParentModel.NpcElement))
            {
                __result = false;
                return;
            }
            NpcHeroSummon root;
            if (SoulAndServicePlugin.Instance == null || !SoulAndServicePlugin.Instance.IsEnabled
                || !__result || !SummonerRuntime.TryGetServingRoot(__instance.ParentModel.NpcElement, out root)
                || !ServantScopeRuntime.IsManagedSummon(root))
            {
                return;
            }
            __result = !Recoveries.ContainsKey(root) && CanSpawnChild(__instance);
        }

        private static bool BeforeSpawnSummon(SummonAllyBehaviour __instance, ref Location __result)
        {
            NpcElement owner = __instance.ParentModel.NpcElement;
            if (EncounterHostRuntime.IsRecoveringNpc(owner))
            {
                __result = null;
                return false;
            }
            NpcHeroSummon root;
            if (SoulAndServicePlugin.Instance == null || !SoulAndServicePlugin.Instance.IsEnabled
                || !SummonerRuntime.TryGetOwnedRoot(owner, out root)
                || !ServantScopeRuntime.IsManagedSummon(root))
            {
                return true;
            }
            if (!owner.IsAlive || !root.IsAlive || root.HasBeenDiscarded
                || Recoveries.ContainsKey(root) || CountChildren(owner, GetChildTemplate(__instance))
                    >= (float)AllyCapField.GetValue(__instance))
            {
                __result = null;
                return false;
            }
            return true;
        }

        private static bool CanSpawnChild(SummonAllyBehaviour behaviour)
        {
            NpcElement owner = behaviour.ParentModel.NpcElement;
            string template = GetChildTemplate(behaviour);
            Dictionary<string, float> deadlines;
            float deadline;
            if (CooldownDeadlines.TryGetValue(owner, out deadlines)
                && deadlines.TryGetValue(template, out deadline) && Time.time < deadline)
            {
                return false;
            }
            return CountChildren(owner, template) < (float)AllyCapField.GetValue(behaviour);
        }

        private static int CountChildren(NpcElement owner, string template)
        {
            int count = 0;
            foreach (NpcAISummon child in World.All<NpcAISummon>())
            {
                if (!child.HasBeenDiscarded && child.IsAlive && ReferenceEquals(child.Owner, owner)
                    && child.ParentModel.ParentModel.Template != null
                    && child.ParentModel.ParentModel.Template.GUID == template)
                {
                    count++;
                }
            }
            return count;
        }

        internal static string Capture(NpcHeroSummon root)
        {
            Recovery pending;
            if (Recoveries.TryGetValue(root, out pending))
            {
                return CaptureRecovery(pending);
            }
            SummonerSnapshot snapshot = new SummonerSnapshot { Cooldowns = CaptureCooldowns(root.ParentModel) };
            List<NpcElement> owners = new List<NpcElement> { root.ParentModel };
            List<SummonerChildSnapshot> children = new List<SummonerChildSnapshot>();
            for (int parent = 0; parent < owners.Count; parent++)
            {
                foreach (NpcAISummon child in World.All<NpcAISummon>())
                {
                    if (child.HasBeenDiscarded || !child.IsAlive || !ReferenceEquals(child.Owner, owners[parent]))
                    {
                        continue;
                    }
                    NpcElement npc = child.ParentModel;
                    Location location = npc.ParentModel;
                    if (children.Count >= 32 || owners.Contains(npc) || location.Template == null
                        || npc.Template == null || npc.Health == null)
                    {
                        throw new InvalidOperationException("Dependent summon snapshot is incomplete or exceeds its ancestry bound.");
                    }
                    children.Add(new SummonerChildSnapshot
                    {
                        OwnerIndex = parent - 1,
                        TemplateGuid = location.Template.GUID,
                        NpcTemplateGuid = npc.Template.GUID,
                        HealthFraction = Mathf.Clamp01(npc.Health.Percentage),
                        Cooldowns = CaptureCooldowns(npc)
                    });
                    owners.Add(npc);
                }
            }
            snapshot.Children = children.ToArray();
            return JsonUtility.ToJson(snapshot);
        }

        private static string CaptureRecovery(Recovery pending)
        {
            SummonerSnapshot snapshot = new SummonerSnapshot
            {
                Cooldowns = pending.Started ? CaptureCooldowns(pending.Root.ParentModel) : pending.Snapshot.Cooldowns
            };
            List<SummonerChildSnapshot> children = new List<SummonerChildSnapshot>();
            Dictionary<int, int> indices = new Dictionary<int, int>();
            for (int index = 0; index < pending.Snapshot.Children.Length; index++)
            {
                SummonerChildSnapshot original = pending.Snapshot.Children[index];
                int parent = -1;
                if (original.OwnerIndex >= 0 && !indices.TryGetValue(original.OwnerIndex, out parent))
                {
                    continue;
                }
                NpcElement restored = index < pending.Restored.Count ? pending.Restored[index] : null;
                if (restored != null && (restored.HasBeenDiscarded || !restored.IsAlive))
                {
                    continue;
                }
                indices[index] = children.Count;
                children.Add(new SummonerChildSnapshot
                {
                    OwnerIndex = parent,
                    TemplateGuid = original.TemplateGuid,
                    NpcTemplateGuid = original.NpcTemplateGuid,
                    HealthFraction = restored == null ? original.HealthFraction : Mathf.Clamp01(restored.Health.Percentage),
                    Cooldowns = restored == null ? original.Cooldowns : CaptureCooldowns(restored)
                });
            }
            snapshot.Children = children.ToArray();
            return JsonUtility.ToJson(snapshot);
        }

        internal static bool HasPendingRecovery(NpcHeroSummon root)
        {
            return Recoveries.ContainsKey(root);
        }

        internal static SummonerCooldownSnapshot[] CaptureCooldowns(NpcElement owner)
        {
            foreach (SummonAllyBehaviour behaviour in World.All<SummonAllyBehaviour>())
            {
                if (!behaviour.HasBeenDiscarded && behaviour.ParentModel.NpcElement == owner)
                {
                    RememberCooldown(behaviour);
                }
            }
            List<SummonerCooldownSnapshot> result = new List<SummonerCooldownSnapshot>();
            Dictionary<string, float> deadlines;
            if (CooldownDeadlines.TryGetValue(owner, out deadlines))
            {
                foreach (KeyValuePair<string, float> entry in deadlines)
                {
                    float remaining = Math.Max(0.0f, entry.Value - Time.time);
                    if (remaining > 0.0f)
                    {
                        result.Add(new SummonerCooldownSnapshot { TemplateGuid = entry.Key, Remaining = remaining });
                    }
                }
            }
            return result.ToArray();
        }

        internal static bool IsValid(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return true; // Earlier snapshots have no descendant state.
            }
            if (json.Length > 16384)
            {
                return false;
            }
            try
            {
                SummonerSnapshot snapshot = JsonUtility.FromJson<SummonerSnapshot>(json);
                if (snapshot == null || snapshot.Version != 1 || snapshot.Children == null
                    || snapshot.Children.Length > 32 || !ValidCooldowns(snapshot.Cooldowns))
                {
                    return false;
                }
                for (int index = 0; index < snapshot.Children.Length; index++)
                {
                    SummonerChildSnapshot child = snapshot.Children[index];
                    if (child == null || child.OwnerIndex < -1 || child.OwnerIndex >= index
                        || !ValidGuid(child.TemplateGuid) || !ValidGuid(child.NpcTemplateGuid)
                        || !Finite(child.HealthFraction) || child.HealthFraction <= 0.0f
                        || child.HealthFraction > 1.0f || !ValidCooldowns(child.Cooldowns))
                    {
                        return false;
                    }
                    int depth = 1;
                    for (int parent = child.OwnerIndex; parent >= 0; parent = snapshot.Children[parent].OwnerIndex)
                    {
                        if (++depth >= 16)
                        {
                            return false;
                        }
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool ValidGuid(string value)
        {
            Guid parsed;
            return value != null && value.Length == 32 && Guid.TryParseExact(value, "N", out parsed);
        }

        private static bool ValidCooldowns(SummonerCooldownSnapshot[] values)
        {
            if (values == null || values.Length > 16)
            {
                return false;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (SummonerCooldownSnapshot value in values)
            {
                if (value == null || !ValidGuid(value.TemplateGuid) || !seen.Add(value.TemplateGuid)
                    || !Finite(value.Remaining) || value.Remaining < 0.0f || value.Remaining > 3600.0f)
                {
                    return false;
                }
            }
            return true;
        }

        internal static void Restore(NpcHeroSummon root, string json, Action failed)
        {
            if (string.IsNullOrEmpty(json))
            {
                return;
            }
            if (!IsValid(json))
            {
                throw new InvalidOperationException("Dependent summon snapshot is invalid.");
            }
            Recoveries[root] = new Recovery
            {
                Root = root, Snapshot = JsonUtility.FromJson<SummonerSnapshot>(json),
                Failed = failed, StartedAt = Time.time
            };
        }

        private static bool AllowsChild(NpcElement owner, string guid)
        {
            string reviewed;
            if (owner.Template != null && ReviewedChildren.TryGetValue(owner.Template.GUID, out reviewed)
                && reviewed == guid)
            {
                return true;
            }
            foreach (SummonAllyBehaviour behaviour in World.All<SummonAllyBehaviour>())
            {
                if (!behaviour.HasBeenDiscarded && behaviour.ParentModel.NpcElement == owner
                    && GetChildTemplate(behaviour) == guid)
                {
                    return true;
                }
            }
            return false;
        }

        private static int GetChildLimit(NpcElement owner, string guid)
        {
            int limit = 0;
            foreach (SummonAllyBehaviour behaviour in World.All<SummonAllyBehaviour>())
            {
                if (!behaviour.HasBeenDiscarded && behaviour.ParentModel.NpcElement == owner
                    && GetChildTemplate(behaviour) == guid)
                {
                    limit = Math.Max(limit, Mathf.CeilToInt((float)AllyCapField.GetValue(behaviour)));
                }
            }
            if (limit > 0)
            {
                return limit;
            }
            string reviewed;
            if (owner.Template == null || !ReviewedChildren.TryGetValue(owner.Template.GUID, out reviewed)
                || reviewed != guid)
            {
                return 0;
            }
            switch (owner.Template.GUID)
            {
                case "2295bffda1277d74fa5633143cce3d23": // Banshee
                case "9c11e5fefd143df498ca8a630541b0e7": // Fallow
                case "d7245fe80db33d54fa766b2dd36b27d7": // Ylvren
                    return 1;
                case "b96fece76ca1ec345b6f2fc0695c3cce": // Skeleton Mage
                case "b0933c463c64c58409c7fdb8ca73706f": // Tidewraith
                    return 3;
                default:
                    return 2;
            }
        }

        internal static void RestoreCooldowns(NpcElement owner, SummonerCooldownSnapshot[] values)
        {
            Dictionary<string, float> deadlines = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (SummonerCooldownSnapshot value in values)
            {
                if (!AllowsChild(owner, value.TemplateGuid))
                {
                    throw new InvalidOperationException("Saved summoning cooldown does not belong to its owner.");
                }
                deadlines[value.TemplateGuid] = Time.time + value.Remaining;
            }
            CooldownDeadlines[owner] = deadlines;
        }

        internal static void Update()
        {
            List<Recovery> pending = new List<Recovery>(Recoveries.Values);
            foreach (Recovery recovery in pending)
            {
                if (recovery.Root.HasBeenDiscarded || !recovery.Root.IsAlive)
                {
                    Recoveries.Remove(recovery.Root);
                    continue;
                }
                try
                {
                    if (Time.time - recovery.StartedAt > 30.0f)
                    {
                        throw new InvalidOperationException("Dependent summon recovery did not finish initializing.");
                    }
                    if (recovery.Waiting || !recovery.Root.ParentModel.HasCompletelyInitialized)
                    {
                        continue;
                    }
                    if (!recovery.Started)
                    {
                        RestoreCooldowns(recovery.Root.ParentModel, recovery.Snapshot.Cooldowns);
                        recovery.Started = true;
                    }
                    if (recovery.Restored.Count == recovery.Snapshot.Children.Length)
                    {
                        Recoveries.Remove(recovery.Root);
                        continue;
                    }
                    RestoreNextChild(recovery);
                }
                catch (Exception exception)
                {
                    Recoveries.Remove(recovery.Root);
                    SoulAndServicePlugin.Instance?.LogWarning("Dependent summon recovery failed: " + exception.Message);
                    recovery.Failed();
                }
            }
            if (Time.time >= _nextCleanup)
            {
                _nextCleanup = Time.time + 2.0f;
                foreach (NpcElement owner in new List<NpcElement>(CooldownDeadlines.Keys))
                {
                    if (owner.HasBeenDiscarded)
                    {
                        CooldownDeadlines.Remove(owner);
                    }
                }
            }
        }

        private static void RestoreNextChild(Recovery recovery)
        {
            SummonerChildSnapshot saved = recovery.Snapshot.Children[recovery.Restored.Count];
            NpcElement owner = saved.OwnerIndex < 0 ? recovery.Root.ParentModel : recovery.Restored[saved.OwnerIndex];
            if (!AllowsChild(owner, saved.TemplateGuid))
            {
                throw new InvalidOperationException("Saved child template does not belong to its summoner.");
            }
            if (CountChildren(owner, saved.TemplateGuid) >= GetChildLimit(owner, saved.TemplateGuid))
            {
                throw new InvalidOperationException("Saved children exceed their summoner's native limit.");
            }
            TemplatesProvider templates = World.Services.TryGet<TemplatesProvider>();
            LocationTemplate template = templates == null ? null : templates.Get<LocationTemplate>(saved.TemplateGuid);
            if (template == null)
            {
                throw new InvalidOperationException("Saved dependent summon template is unavailable.");
            }
            Location location = template.SpawnLocation(owner.Coords, owner.Rotation);
            TransientServantSaveRuntime.MarkDependent(location, owner.ParentModel);
            NpcElement npc = location.Element<NpcElement>();
            if (npc.Template == null || npc.Template.GUID != saved.NpcTemplateGuid)
            {
                location.Discard();
                throw new InvalidOperationException("Saved dependent summon identity does not match its template.");
            }
            recovery.Waiting = true;
            npc.AddElement(new NpcAISummon(owner, 0.0f));
            location.AfterFullyInitialized(delegate
            {
                try
                {
                    if (!Recoveries.ContainsKey(recovery.Root) || !recovery.Root.IsAlive || !owner.IsAlive)
                    {
                        location.Discard();
                        return;
                    }
                    RepetitiveNpcUtils.Check(npc);
                    npc.OverrideFaction(owner.GetFactionTemplateForSummon(), FactionOverrideContext.Summon);
                    npc.OnCompletelyInitialized(delegate
                    {
                        try
                        {
                            if (!Recoveries.ContainsKey(recovery.Root) || !recovery.Root.IsAlive || !owner.IsAlive)
                            {
                                location.Discard();
                                return;
                            }
                            npc.Health.SetTo(npc.Health.UpperLimit * saved.HealthFraction);
                            RestoreCooldowns(npc, saved.Cooldowns);
                            recovery.Restored.Add(npc);
                            recovery.Waiting = false;
                        }
                        catch (Exception exception)
                        {
                            FailRecovery(recovery, location, exception);
                        }
                    });
                }
                catch (Exception exception)
                {
                    FailRecovery(recovery, location, exception);
                }
            });
        }

        private static void FailRecovery(Recovery recovery, Location child, Exception exception)
        {
            if (!child.HasBeenDiscarded)
            {
                child.Discard();
            }
            if (Recoveries.Remove(recovery.Root))
            {
                SoulAndServicePlugin.Instance?.LogWarning("Dependent summon initialization failed: " + exception.Message);
                recovery.Failed();
            }
        }

        internal static void Shutdown()
        {
            Recoveries.Clear();
            CooldownDeadlines.Clear();
            _nextCleanup = 0.0f;
        }
    }
}
