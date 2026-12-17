using System;
using System.Linq;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Heroes.Thievery;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Actions;
using Awaken.TG.Main.Locations.Attachments.Elements;
using UnityEngine;

namespace SoulAndService
{
    internal static partial class SoulSalvageRuntime
    {
        internal sealed class EncounterServantState
        {
            internal readonly string SummonId;
            private readonly NpcHeroSummon _originalSummon;
            private readonly ReanimationRecord _reanimation;
            private readonly OrdinarySummonInvestment _investment;
            private readonly float _originalMaximumHealth;
            private readonly float _damageDealt;
            private readonly int _rank;
            private readonly float _empowermentMultiplier;
            private readonly float _healthFraction;
            private bool _detached;
            private NpcHeroSummon _restoredSummon;
            private bool _completed;

            internal EncounterServantState(NpcHeroSummon summon)
            {
                if (summon == null || summon.HasBeenDiscarded
                    || summon.ParentModel == null
                    || summon.ParentModel.HasBeenDiscarded
                    || summon.ParentModel.ParentModel == null
                    || summon.ParentModel.Health == null)
                {
                    throw new InvalidOperationException(
                        "Only a live servant can be preserved for an encounter.");
                }
                _originalSummon = summon;
                SummonId = ((Model)summon).ID;
                Reanimations.TryGetValue(SummonId, out _reanimation);
                OrdinarySummonInvestments.TryGetValue(SummonId, out _investment);
                if (_reanimation != null && !_reanimation.ServiceInitialized)
                {
                    throw new InvalidOperationException(
                        "A raised servant must finish initialization before an encounter.");
                }
                SoulforgedRuntime.GetPersistenceState(summon,
                    out _originalMaximumHealth, out _damageDealt, out _rank);
                _empowermentMultiplier = SummonRuntime
                    .GetEmpowermentCombatMultiplier(SummonId);
                _healthFraction = Mathf.Clamp01(summon.ParentModel.Health.Percentage);
            }

            internal void Detach()
            {
                if (_detached)
                {
                    return;
                }
                if (_originalSummon.HasBeenDiscarded
                    || _originalSummon.ParentModel == null
                    || _originalSummon.ParentModel.HasBeenDiscarded)
                {
                    throw new InvalidOperationException(
                        "The servant ended service while its encounter snapshot was prepared.");
                }
                ReanimationRecord reanimation;
                Reanimations.TryGetValue(SummonId, out reanimation);
                if (!ReferenceEquals(reanimation, _reanimation))
                {
                    throw new InvalidOperationException(
                        "The raised servant changed while its encounter snapshot was prepared.");
                }
                OrdinarySummonInvestment investment;
                OrdinarySummonInvestments.TryGetValue(SummonId, out investment);
                if (!ReferenceEquals(investment, _investment))
                {
                    throw new InvalidOperationException(
                        "The servant investment changed while its encounter snapshot was prepared.");
                }
                // Domain-drop disposal must not end service or refund the held investment.
                Reanimations.Remove(SummonId);
                OrdinarySummonInvestments.Remove(SummonId);
                PendingLegacyRaisedRestores.Remove(_originalSummon);
                _detached = true;
            }

            internal void RestoreBeforeInit(NpcHeroSummon summon)
            {
                if (!_detached || summon == null
                    || !string.Equals(((Model)summon).ID, SummonId,
                        StringComparison.Ordinal)
                    || summon.ParentModel == null
                    || summon.ParentModel.ParentModel == null)
                {
                    throw new InvalidOperationException(
                        "The restored servant must match its detached encounter identity.");
                }
                if (ReferenceEquals(_restoredSummon, summon))
                {
                    return;
                }
                NpcElement npc = summon.ParentModel;
                Location location = npc.ParentModel;
                if (_reanimation != null)
                {
                    _reanimation.RaisedNpc = npc;
                    _reanimation.RaisedLocation = location;
                    _reanimation.QualityHealthTweak = null;
                    _reanimation.ServiceInitialized = false;
                    _reanimation.LastSafeCoords = location.Coords;
                    _reanimation.LastSafeRotation = location.Rotation;
                    if (_reanimation.SourceCorpse == null
                        || _reanimation.SourceCorpse.HasBeenDiscarded)
                    {
                        _reanimation.SourceCorpse = World.All<Location>()
                            .FirstOrDefault(source => source != null
                                && !source.HasBeenDiscarded
                                && string.Equals(((Model)source).ID,
                                    _reanimation.SourceId, StringComparison.Ordinal));
                    }
                    if (_reanimation.SourceCorpse != null)
                    {
                        _reanimation.SourceCorpse.SetInteractability(
                            LocationInteractability.Hidden);
                    }
                    Reanimations[SummonId] = _reanimation;
                    TransientServantSaveRuntime.Mark(location);
                    RestoringOrderRuntime.ObserveServant(summon, _reanimation.SourceId);
                }
                if (_investment != null)
                {
                    OrdinarySummonInvestments[SummonId] = _investment;
                }
                SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
                SetSummonSavedState(summon, plugin != null
                    && plugin.PersistentServants != null
                    && plugin.PersistentServants.Value);
                _restoredSummon = summon;
                _completed = false;
            }

            internal void CompleteRestore(NpcHeroSummon summon)
            {
                if (!ReferenceEquals(_restoredSummon, summon)
                    || summon == null || summon.HasBeenDiscarded
                    || summon.ParentModel == null
                    || summon.ParentModel.HasBeenDiscarded)
                {
                    throw new InvalidOperationException(
                        "The encounter servant disappeared before restoration completed.");
                }
                if (_completed)
                {
                    return;
                }
                NpcElement npc = summon.ParentModel;
                if (_reanimation != null)
                {
                    Location location = npc.ParentModel;
                    location.RemoveElementsOfType<AliveLocationDeathReward>();
                    location.RemoveElementsOfType<SearchAction>();
                    location.RemoveElementsOfType<PickpocketAction>();
                    npc.AddMarkerElement<PreventExpRewardMarker>();
                    npc.RemoveElementsOfType<NpcHealthRegeneration>();
                    float multiplier = _reanimation.IsMiniboss
                        ? 0.50f
                        : SoulProgressionRuntime.GetQualityHealthMultiplier(
                            _reanimation.QualityTier);
                    if (_reanimation.QualityHealthTweak == null
                        && npc.AliveStats != null
                        && npc.AliveStats.MaxHealth != null
                        && Math.Abs(multiplier - 1.0f) > 0.0001f)
                    {
                        _reanimation.QualityHealthTweak = StatTweak.Multi(
                            npc.AliveStats.MaxHealth, multiplier, null, npc);
                        ((Model)_reanimation.QualityHealthTweak).MarkedNotSaved = true;
                    }
                }
                SoulforgedRuntime.RestorePersistenceState(summon,
                    _originalMaximumHealth, _damageDealt, _rank,
                    _empowermentMultiplier);
                if (npc.Health != null)
                {
                    npc.Health.SetToFull();
                    if (_healthFraction < 1.0f)
                    {
                        npc.Health.DecreaseBy(
                            npc.Health.ModifiedValue * (1.0f - _healthFraction));
                    }
                }
                if (_reanimation != null)
                {
                    _reanimation.ServiceInitialized = true;
                    EnsureRaisedServantPortrait(npc);
                    ReanimationGlyphRuntime.Attach(SummonId, npc);
                    SavePersistentReanimation(SummonId, _reanimation);
                }
                else if (_investment != null)
                {
                    SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
                    if (plugin != null && plugin.PersistentServants != null
                        && plugin.PersistentServants.Value)
                    {
                        SaveOrdinarySummonInvestment(SummonId, _investment);
                    }
                }
                _completed = true;
            }
        }

        internal static EncounterServantState CaptureEncounterState(NpcHeroSummon summon)
        {
            return new EncounterServantState(summon);
        }

        internal static void DetachEncounterState(EncounterServantState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }
            state.Detach();
        }

        internal static void RestoreEncounterStateBeforeInit(
            NpcHeroSummon summon, EncounterServantState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }
            state.RestoreBeforeInit(summon);
        }

        internal static void CompleteEncounterStateRestore(
            NpcHeroSummon summon, EncounterServantState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }
            state.CompleteRestore(summon);
        }
    }
}
