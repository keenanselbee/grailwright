using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Statuses;
using Awaken.TG.Main.Templates;
using Awaken.TG.Main.Skills;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SteelAndBone
{
    public sealed partial class SteelAndBonePlugin
    {
        private ConfigEntry<bool> _showCombatLessons;
        private ConfigEntry<bool> _resetCombatLessons;
        private Func<string, string, int, string> _lessonState;
        private Func<string, string, int, string, string, bool> _showLesson;
        private Func<string, bool> _resetLessons;
        private Func<string, bool> _cancelLessons;
        private object _lessonProvider;
        private bool _lessonProviderUnavailable;
        private float _nextLessonProbe;

        private void BindCombatLessons()
        {
            _showCombatLessons = Config.Bind("Feedback", "ShowCombatLessons", true,
                ConfigUi("Show brief, contextual combat lessons once through Grail Floating Text. Independent of damage numbers and diagnostics. Learned lessons are shared across saves and characters in this local GFT configuration.", "Feedback", "Combat Lessons", 30, 80));
            _resetCombatLessons = Config.Bind("Feedback", "ResetCombatLessons", false,
                ConfigUi("One-shot action: forget Steel and Bone lessons in Grail Floating Text so they can be learned again. Other mods' learned events are preserved.", "Feedback", "Reset Learned Combat Lessons", 30, 81));
            _resetCombatLessons.Value = false;
            _showCombatLessons.SettingChanged += OnCombatLessonSettingChanged;
            _enabled.SettingChanged += OnCombatLessonSettingChanged;
            _resetCombatLessons.SettingChanged += delegate
            {
                if (!_resetCombatLessons.Value) return;
                _resetCombatLessons.Value = false;
                if (!TryBindLessonProvider() || !_resetLessons(PluginGuid))
                    Logger.LogWarning("Combat lessons could not be reset. A compatible Grail Floating Text provider with writable lesson history is required.");
            };
        }

        private void OnCombatLessonSettingChanged(object sender, EventArgs args)
        {
            if (_showCombatLessons.Value && _enabled.Value) return;
            try { if (TryBindLessonProvider()) _cancelLessons(PluginGuid); }
            catch { _showLesson = null; }
        }

        private bool TryBindLessonProvider()
        {
            BepInEx.PluginInfo info;
            object provider = BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(
                "ks.tgfoa.grail-floating-text", out info) && info != null ? info.Instance : null;
            if (!ReferenceEquals(_lessonProvider, provider))
            {
                _lessonProvider = provider;
                _lessonProviderUnavailable = false;
                _lessonState = null;
                _resetLessons = null;
                _cancelLessons = null;
                _showLesson = null;
                _nextLessonProbe = 0.0f;
            }
            if (provider == null || _lessonProviderUnavailable) return false;
            if (_showLesson != null) return true;
            if (Time.unscaledTime < _nextLessonProbe) return false;
            _nextLessonProbe = Time.unscaledTime + 10.0f;
            // Cache unsupported providers too. Runtime delivery failures may retry this
            // provider after the existing cooldown, without scanning other assemblies.
            _lessonProviderUnavailable = true;
            try
            {
                Type api = provider.GetType().Assembly.GetType("GrailFloatingText.NotificationApi", false);
                MethodInfo supports = api == null ? null : api.GetMethod("SupportsFeature",
                    BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                if (supports == null || supports.ReturnType != typeof(bool)
                    || !(bool)supports.Invoke(null, new object[] { "OnceEvents" })) return false;
                _lessonState = (Func<string, string, int, string>)Delegate.CreateDelegate(typeof(Func<string, string, int, string>), api.GetMethod("GetOnceEventState"));
                _resetLessons = (Func<string, bool>)Delegate.CreateDelegate(typeof(Func<string, bool>), api.GetMethod("ResetOnceEvents"));
                _cancelLessons = (Func<string, bool>)Delegate.CreateDelegate(typeof(Func<string, bool>), api.GetMethod("CancelOnceEvents"));
                _showLesson = (Func<string, string, int, string, string, bool>)Delegate.CreateDelegate(typeof(Func<string, string, int, string, string, bool>), api.GetMethod("TryShowOnceEvent"));
                _lessonProviderUnavailable = false;
                return true;
            }
            catch { _showLesson = null; return false; }
        }

        private bool CombatLessonsEnabled()
        {
            return !Grailwright.Shared.BorrowedHeroContext.IsActive && _showCombatLessons != null && _showCombatLessons.Value && TryBindLessonProvider();
        }

        private void PatchStatusImmunityLessons()
        {
            try
            {
                MethodInfo original = AccessTools.Method(typeof(CharacterStatuses), "AddStatus");
                if (original == null) return;
                _harmony.Patch(original, postfix: new HarmonyMethod(typeof(StatusImmunityLessonPatch), "Postfix"));
            }
            catch (Exception exception) { Logger.LogWarning("Status-immunity lessons are unavailable: " + exception.GetBaseException().Message); }
        }

        private static class StatusImmunityLessonPatch
        {
            private static void Postfix(CharacterStatuses __instance, StatusTemplate __0,
                StatusSourceInfo __1, CharacterStatuses.AddResult __result)
            {
                SteelAndBonePlugin plugin = Instance;
                try
                {
                    if (plugin == null || plugin._enabled == null || !plugin._enabled.Value
                        || __instance == null || __0 == null || __1 == null
                        || Hero.Current == null
                        || __0.IsPositive || !__0.CanBeApplied || __result.type != StatusAddType.None
                        || !ReferenceEquals(__1.GetSourceCharacter, Hero.Current)) return;
                    NpcElement target = __instance.ParentModel as NpcElement;
                    if (target == null || target.HasBeenDiscarded || target.IsSummonOrAlly
                        || !plugin.CombatLessonsEnabled()) return;
                    foreach (TemplateReference reference in target.StatusStats.InvulnerableToStatuses)
                    {
                        StatusTemplate immuneTo = reference.Get<StatusTemplate>();
                        if (immuneTo != null && (immuneTo.IsAbstract ? __0.InheritsFrom(immuneTo)
                            : string.Equals(reference.GUID, __0.GUID, StringComparison.InvariantCulture)))
                        {
                            plugin.ShowResolvedCombatLesson(new PendingDamageFeedback {
                                Multiplier = 1.0f, Lessons = new List<CombatLesson> {
                                    TechniqueLesson("status-immunity", "This foe is immune to the status you just attempted. Status immunity is separate from damage resistance.", "status")
                                } }, true, false);
                            return;
                        }
                    }
                }
                catch { /* A teaching failure must never change native status application. */ }
            }
        }

        private static void AddLesson(List<CombatLesson> lessons, CombatLesson lesson)
        {
            foreach (CombatLesson existing in lessons) if (existing.Id == lesson.Id) return;
            lessons.Add(lesson);
        }

        private void CollectPartLessons(List<CombatLesson> lessons, TargetClassification target,
            DamageClassification part, DamageRuleMatch match, bool matched, float multiplier)
        {
            if (lessons == null || target == null || part == null) return;
            string kind = part.IsArrow && part.HasAny(PhysicalDamageTags) ? "Arrow"
                : part.IsBloodMagic ? "Blood" : part.IsNecrotic ? "Necrotic"
                : part.IsBleed ? "Bleed" : part.IsPoison ? "Poison" : part.IsWyrdness ? "Wyrd"
                : part.IsFire ? "Fire" : part.IsCold ? "Cold" : part.IsElectric ? "Electric"
                : part.IsWet ? "Wet" : part.IsSlashing ? "Slash" : part.IsPiercing ? "Pierce"
                : part.IsBludgeoning ? "Blunt" : part.IsGenericPhysical ? "Physical" : "Magic";
            string targetLabel = matched ? match.TargetLabel : NativeLessonTarget(target, part);
            string normalizedTarget = targetLabel;
            if (targetLabel.StartsWith("Light ", StringComparison.Ordinal)) normalizedTarget = "Light Armor";
            if (targetLabel.StartsWith("Medium ", StringComparison.Ordinal)) normalizedTarget = "Medium Armor";
            if (targetLabel.StartsWith("Heavy ", StringComparison.Ordinal)) normalizedTarget = "Heavy Armor";
            if (targetLabel == "Infected Flesh") normalizedTarget = "Infected";
            if (targetLabel == "Sea Flesh") normalizedTarget = "Sea";
            if (matched && match.DamageLabel.IndexOf("Axe", StringComparison.OrdinalIgnoreCase) >= 0) kind = "Axe";
            if (matched && match.DamageLabel == "Pommel (Blunt)")
            {
                kind = "Blunt";
                if (multiplier > 1.001f) AddLesson(lessons, TechniqueLesson("pommel-impact", "Pommel strikes can exploit a body's blunt-impact weakness.", "one_handed_blunt"));
            }
            foreach (CombatLesson lesson in CombatLessonCatalog.Lessons)
                if (CombatLessonCatalog.Matches(lesson, normalizedTarget, kind, multiplier)) AddLesson(lessons, lesson);

            if ((_fixedMatchupsEnabled == null || !_fixedMatchupsEnabled.Value)
                && matched && match.DamageLabel.IndexOf("Heavy", StringComparison.OrdinalIgnoreCase) >= 0)
                AddLesson(lessons, TechniqueLesson("heavy-material-breach", "Heavy attacks soften some physical material resistance. They do not bypass armor or native immunity.", CombatLessonCatalog.IconFor(kind)));
            if (matched && match.DamageLabel.IndexOf("Area", StringComparison.OrdinalIgnoreCase) >= 0 && multiplier > 1.001f)
                AddLesson(lessons, TechniqueLesson("area-swarm", "Area attacks have an advantage against swarms.", "combat"));
            if (matched && match.Priority == 110 && part.IsDirectSpell && multiplier > 1.001f)
            {
                EnemyArmorMaterial material = GetOrdinaryHumanoidArmorMaterial(target);
                if (GetSpellArmorMaterialBonus(part, material) > 0.0f)
                    AddLesson(lessons, TechniqueLesson("spell-" + material.ToString().ToLowerInvariant() + "-" + kind.ToLowerInvariant(),
                        kind + " spells gain an advantage against " + material.ToString().ToLowerInvariant() + " armor.", CombatLessonCatalog.IconFor(kind)));
                else AddLesson(lessons, TechniqueLesson("spell-armor", "Some direct spells gain an armor matchup bonus. Numerical armor can still reduce the final damage.", "magic"));
            }
        }

        private string NativeLessonTarget(TargetClassification target, DamageClassification part)
        {
            if (target.IsFlamegobbler) return "Flamegobbler";
            if (target.IsCrystalBody && part.IsCold) return "Crystal";
            if (target.IsWyrdSlime) return "Wyrd Slime";
            if ((target.ExactTargets & ExactTarget.BloodAbomination) != ExactTarget.None) return "Blood Abomination";
            // These are the same exact identities used by combat rules, not display-name guesses.
            foreach (ExactDamageRule rule in ExactDamageRules)
                if ((target.ExactTargets & rule.Target) != ExactTarget.None && part.HasAny(rule.DamageTags)) return rule.TargetLabel;
            if (target.IsConfirmedSkeleton || target.HasBoneBody) return "Bone";
            if (target.HasStoneBody && part.HasAny(PhysicalDamageTags)) return "Stone";
            if (target.IsConstruct) return "Construct";
            if (target.IsDrownedZombie) return "Drowned";
            if (target.IsInfectedFlesh) return "Infected";
            if (target.IsSeaFlesh) return "Sea";
            if (target.IsSpirit) return "Spirit";
            if (target.IsFlora) return "Flora";
            if (target.IsFleshUndead) return "Undead";
            return "";
        }

        private static CombatLesson TechniqueLesson(string id, string text, string icon)
        {
            return new CombatLesson { Id = id, Text = text, Icon = icon, Priority = 60 };
        }

        private void RememberTenacityLesson(Damage damage, float strength)
        {
            if (damage == null || strength <= 0.0001f || !CombatLessonsEnabled()) return;
            PendingDamageFeedback feedback;
            if (!_pendingDamageFeedback.TryGetValue(RuntimeHelpers.GetHashCode(damage), out feedback))
            {
                RememberDamageFeedback(damage, 1.0f, "", "");
                if (!_pendingDamageFeedback.TryGetValue(RuntimeHelpers.GetHashCode(damage), out feedback)) return;
            }
            if (feedback.Lessons == null) feedback.Lessons = new List<CombatLesson>();
            AddLesson(feedback.Lessons, damage.WeakSpotHit
                ? TechniqueLesson("weakspot-tenacity", "Weak-spot hits halve direct-hit Tenacity. Material weakness does not stack extra relief on top.", "critical")
                : TechniqueLesson("material-tenacity", "Material advantages reduce direct-hit Tenacity, up to half at a 20% advantage.", "combat"));
        }

        private void ShowResolvedCombatLesson(PendingDamageFeedback feedback, bool playerAttack, bool damageOverTime)
        {
            if (!playerAttack || feedback == null || feedback.Lessons == null || !CombatLessonsEnabled()) return;
            try
            {
                CombatLesson best = null;
                foreach (CombatLesson lesson in feedback.Lessons)
                {
                    if (lesson.Direction > 0 && feedback.Multiplier <= 1.001f) continue;
                    if (_lessonState(PluginGuid, lesson.Id, CombatLesson.Revision) != "Unseen") continue;
                    if (best == null || LessonPriority(lesson) > LessonPriority(best)) best = lesson;
                }
                if (best != null) _showLesson(PluginGuid, best.Id, CombatLesson.Revision, best.Text, best.Icon);
            }
            catch { _showLesson = null; _nextLessonProbe = Time.unscaledTime + 10.0f; }
        }

        private static int LessonPriority(CombatLesson lesson)
        {
            return lesson.Priority + (lesson.Direction < 0 ? 50 : lesson.Direction == 0 && lesson.Targets != null ? 100 : 0);
        }
    }
}
