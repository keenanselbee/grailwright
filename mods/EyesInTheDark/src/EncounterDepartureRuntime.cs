using System;
using System.Collections.Generic;
using Awaken.TG.Main.Fights;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Locations;
using BepInEx.Logging;
using UnityEngine;

namespace EyesInTheDark
{
    // Resolved encounters can still contain fighting companions or descendants.
    // Keep exact ownership until the whole living tree is safe to remove.
    internal sealed class EncounterDepartureRuntime
    {
        private sealed class Departure
        {
            internal Location Root;
            internal float SafeSeconds;
        }

        private readonly List<Departure> _departures = new List<Departure>();
        private readonly ManualLogSource _log;

        internal bool IsBusy { get { return _departures.Count > 0; } }

        internal EncounterDepartureRuntime(ManualLogSource log)
        {
            _log = log;
        }

        internal void Track(Location root)
        {
            if (!TransientEncounterRuntime.IsOwned(root))
                return;
            foreach (Departure departure in _departures)
                if (ReferenceEquals(departure.Root, root))
                    return;
            _departures.Add(new Departure { Root = root });
        }

        internal void Tick(Hero hero, float activeSeconds)
        {
            if (activeSeconds <= 0f || float.IsNaN(activeSeconds) || float.IsInfinity(activeSeconds))
                return;
            for (int index = _departures.Count - 1; index >= 0; index--)
            {
                Departure departure = _departures[index];
                bool alive = false;
                bool known = TransientEncounterRuntime.VisitOwnedTree(departure.Root, location =>
                {
                    if (location.HasBeenDiscarded)
                        return true;
                    NpcElement npc = location.TryGetElement<NpcElement>();
                    alive |= npc == null || (!npc.HasBeenDiscarded && npc.IsAlive && !npc.IsDying);
                    return true;
                });
                if (known && !alive)
                {
                    _departures.RemoveAt(index);
                    continue;
                }
                departure.SafeSeconds = CanDepart(departure.Root, hero, 25f)
                    ? departure.SafeSeconds + activeSeconds : 0f;
                if (departure.SafeSeconds < 10f)
                    continue;
                if (DiscardLiving(departure.Root))
                    _departures.RemoveAt(index);
                else
                    departure.SafeSeconds = 0f;
            }
        }

        // The caller has already observed ten continuous safe active seconds.
        // Recheck safety and retain tracked ownership on incomplete cleanup.
        internal bool TryCompleteSafeDeparture(Location root, Hero hero)
        {
            if (!CanDepart(root, hero, 25f) || !DiscardLiving(root))
                return false;
            _departures.RemoveAll(departure => ReferenceEquals(departure.Root, root));
            return true;
        }

        internal static bool CanDepart(Location root, Hero hero, float minimumDistance)
        {
            try
            {
                if (hero == null || hero.HasBeenDiscarded || hero.VHeroController == null
                    || hero.VHeroController.MainCamera == null)
                    return false;
                Camera camera = hero.VHeroController.MainCamera;
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
                return TransientEncounterRuntime.VisitOwnedTree(root, location =>
                {
                    if (location.HasBeenDiscarded)
                        return true;
                    NpcElement npc = location.TryGetElement<NpcElement>();
                    if (npc == null)
                        return false;
                    if (npc.HasBeenDiscarded || !npc.IsAlive || npc.IsDying)
                        return true;
                    // Any native engagement counts, including summons and guards.
                    if (npc.NpcAI == null || npc.NpcAI.InCombat || npc.GetCurrentTarget() != null
                        || Vector3.Distance(hero.Coords, location.Coords) < minimumDistance
                        || location.MainView == null)
                        return false;
                    Renderer[] renderers = location.MainView.transform.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0)
                        return false;
                    bool boundsKnown = false;
                    foreach (Renderer renderer in renderers)
                    {
                        if (renderer == null)
                            continue;
                        boundsKnown = true;
                        if (GeometryUtility.TestPlanesAABB(planes, renderer.bounds))
                            return false;
                    }
                    return boundsKnown;
                });
            }
            catch
            {
                // Camera and native view teardown can race a poll. Retain ownership.
                return false;
            }
        }

        internal void Cancel()
        {
            foreach (Departure departure in _departures)
                DiscardLiving(departure.Root);
            _departures.Clear();
        }

        private bool DiscardLiving(Location root)
        {
            List<Location> locations = new List<Location>();
            if (!TransientEncounterRuntime.VisitOwnedTree(root, location =>
                { locations.Add(location); return true; }))
                return false;
            bool complete = true;
            // Children first; one failed discard must not skip the other actors.
            for (int index = locations.Count - 1; index >= 0; index--)
            {
                try
                {
                    Location location = locations[index];
                    if (!location.HasBeenDiscarded)
                    {
                        NpcElement npc = location.TryGetElement<NpcElement>();
                        if (npc == null || (!npc.HasBeenDiscarded && npc.IsAlive && !npc.IsDying))
                            location.Discard();
                    }
                }
                catch (Exception exception)
                {
                    _log.LogWarning("Could not retire an Eyes-owned encounter: " + exception.GetBaseException().Message);
                    complete = false;
                }
            }
            return complete;
        }
    }
}
