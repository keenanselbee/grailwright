using System;
using System.IO;
using BepInEx;
using UnityEngine;

namespace GrailFloatingText
{
    public sealed partial class GrailFloatingTextPlugin
    {
        private OnceEventLedger _onceEvents;
        private OnceEventLedger.Candidate _activeOnceCandidate;
        private NotificationEntry _activeOnceNotification;
        private NotificationView _onceRenderView;
        private bool _onceRendered;

        private OnceEventLedger OnceEvents
        {
            get
            {
                if (_onceEvents == null)
                    _onceEvents = new OnceEventLedger(Path.Combine(Paths.ConfigPath, PluginGuid + ".shown-lessons.txt"));
                return _onceEvents;
            }
        }

        internal string GetOnceEventState(string source, string lesson, int revision)
        {
            return OnceEvents.State(source, lesson, revision, Time.unscaledTime);
        }

        internal bool TryShowOnceEvent(string source, string lesson, int revision, string text, string icon)
        {
            if (!CanPresentOnceSource(source)) return false;
            return OnceEvents.Enqueue(source, lesson, revision, text, icon, Time.unscaledTime);
        }

        internal bool ResetOnceEvents(string source)
        {
            if (!OnceEvents.ResetSource(source)) return false;
            if (_activeOnceCandidate != null && _activeOnceCandidate.Source == source) ClearActiveOnceEvent();
            return true;
        }

        internal bool CancelOnceEvents(string source)
        {
            if (!OnceEventLedger.ValidId(source)) return false;
            OnceEvents.CancelPending(source);
            if (_activeOnceCandidate != null && _activeOnceCandidate.Source == source) ClearActiveOnceEvent();
            return true;
        }

        private bool CanPresentOnceSource(string source)
        {
            return OnceEventLedger.ValidId(source) && _enabled != null && _enabled.Value
                && _globalOpacity != null && _globalOpacity.Value > 0.001f
                && IsCategoryEnabled("Combat") && IsSourceEnabled(GetSourceSettings(source));
        }

        private void ClearActiveOnceEvent()
        {
            if (_activeOnceNotification != null) _notifications.Remove(_activeOnceNotification);
            _activeOnceNotification = null;
            _activeOnceCandidate = null;
            _onceRenderView = null;
            _onceRendered = false;
        }

        private void AdvanceOnceEvents(float now)
        {
            _onceRenderView = null;
            if (_activeOnceNotification != null)
            {
                bool expired = !_onceRendered && !OnceEvents.Contains(_activeOnceCandidate, now);
                if (expired || !_notifications.Contains(_activeOnceNotification)) ClearActiveOnceEvent();
                else return;
            }
            if (!IsGameLoadedReadyForNotifications()) return;
            // Existing rewards and system notices get the readable space first.
            foreach (NotificationEntry entry in _notifications) if (entry.PriorityValue > ResolvePriorityValue("Low")) return;
            OnceEventLedger.Candidate candidate = OnceEvents.Next(now);
            if (candidate == null || !CanPresentOnceSource(candidate.Source)) return;
            string eventId = "combat-lesson." + candidate.Key.Split('|')[1];
            string collapseKey = "once-event." + candidate.Key;
            if (!TryShowCore(candidate.Source, eventId, candidate.Text, "Discovery", "Combat", "Low",
                collapseKey, candidate.Icon, GetDurationBucketSeconds(DurationBucket.Long), -1.0f, 1.0f)) return;
            NotificationEntry notification = FindCollapsibleEntry(candidate.Source, collapseKey);
            if (notification == null || !_notifications.Contains(notification)) return;
            _activeOnceCandidate = candidate;
            _activeOnceNotification = notification;
            _onceRendered = false;
        }

        private bool CanRenderOnceEvent(NotificationEntry entry)
        {
            if (!ReferenceEquals(entry, _activeOnceNotification)) return true;
            return _activeOnceCandidate != null && CanPresentOnceSource(_activeOnceCandidate.Source)
                && IsGameLoadedReadyForNotifications()
                && (_onceRendered || OnceEvents.Contains(_activeOnceCandidate, Time.unscaledTime));
        }

        private void OnOnceEventsRender()
        {
            if (_onceRendered || _activeOnceNotification == null || _onceRenderView == null
                || !CanRenderOnceEvent(_activeOnceNotification)
                || !_notifications.Contains(_activeOnceNotification)
                || !_onceRenderView.Root.gameObject.activeInHierarchy
                || _onceRenderView.Text == null || _onceRenderView.Text.font == null
                || _onceRenderView.Text.color.a <= 0.001f) return;
            _onceRendered = true;
            _activeOnceNotification.StartTime = Time.unscaledTime;
            if (!OnceEvents.MarkShown(_activeOnceCandidate, Time.unscaledTime))
                Logger.LogWarning("Combat lesson history could not be saved; new lessons are paused to preserve learned history.");
        }
    }
}
