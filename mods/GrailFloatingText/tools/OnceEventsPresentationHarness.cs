using System;
using System.Collections.Generic;
using System.IO;
using GrailFloatingText;
using UnityEngine;

internal static class OnceEventsPresentationHarness
{
    private const string SourceA = "source-a";
    private const string SourceB = "source-b";

    private static void Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "gft-once-events-presentation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            BepInEx.Paths.ConfigPath = root;
            PendingOnlyUntilRender(root);
            RenderGatesNeverConsume(root);
            ExpiryCancelAndResetPreserveAppropriateHistory(root);
            PriorityIntervalAndSingleActive(root);
            Console.WriteLine("Once-events presentation harness passed.");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static GrailFloatingTextPlugin NewPlugin(string root)
    {
        Directory.CreateDirectory(root);
        BepInEx.Paths.ConfigPath = root;
        GrailFloatingTextPlugin plugin = new GrailFloatingTextPlugin();
        plugin.HarnessConfigure(true, 1.0f, true, true, true);
        return plugin;
    }

    private static void PendingOnlyUntilRender(string root)
    {
        GrailFloatingTextPlugin plugin = NewPlugin(root);
        Assert(plugin.TryShowOnceEvent(SourceA, "first", 1, "First lesson", "sword"), "enqueue succeeds");
        AssertEqual("Pending", plugin.GetOnceEventState(SourceA, "first", 1), "enqueue starts pending");
        plugin.HarnessAdvance(0.0f);
        Assert(plugin.HarnessHasActive, "notification created");
        AssertEqual("Pending", plugin.GetOnceEventState(SourceA, "first", 1), "creating a notification does not consume receipt");
        plugin.HarnessSetRenderedView(true, true, 1.0f);
        plugin.HarnessRender(0.0f);
        AssertEqual("Shown", plugin.GetOnceEventState(SourceA, "first", 1), "eligible render consumes receipt");
    }

    private static void RenderGatesNeverConsume(string root)
    {
        AssertGate(root, "alpha zero", delegate(GrailFloatingTextPlugin p) { p.HarnessSetRenderedView(true, true, 0.0f); });
        AssertGate(root, "font missing", delegate(GrailFloatingTextPlugin p) { p.HarnessSetRenderedView(true, false, 1.0f); });
        AssertGate(root, "inactive view", delegate(GrailFloatingTextPlugin p) { p.HarnessSetRenderedView(false, true, 1.0f); });
        AssertPendingGate(root, "focus loading not ready", delegate(GrailFloatingTextPlugin p) { p.HarnessConfigure(true, 1.0f, true, true, false); });
        AssertPendingGate(root, "category disabled", delegate(GrailFloatingTextPlugin p) { p.HarnessConfigure(true, 1.0f, false, true, true); });
        AssertPendingGate(root, "source disabled", delegate(GrailFloatingTextPlugin p) { p.HarnessConfigure(true, 1.0f, true, false, true); });
        AssertPendingGate(root, "global opacity zero", delegate(GrailFloatingTextPlugin p) { p.HarnessConfigure(true, 0.0f, true, true, true); });

        GrailFloatingTextPlugin evicted = NewPlugin(root);
        Enqueue(evicted, "evicted");
        evicted.HarnessAdvance(0.0f);
        evicted.HarnessSetRenderedView(true, true, 1.0f);
        evicted.HarnessEvictActiveNotification();
        evicted.HarnessRender(0.0f);
        AssertEqual("Pending", evicted.GetOnceEventState(SourceA, "evicted", 1), "evicted notification never consumes receipt");
    }

    private static void AssertGate(string root, string name, Action<GrailFloatingTextPlugin> gate)
    {
        GrailFloatingTextPlugin plugin = NewPlugin(Path.Combine(root, name.Replace(' ', '-')));
        Enqueue(plugin, "gate");
        plugin.HarnessAdvance(0.0f);
        gate(plugin);
        plugin.HarnessRender(0.0f);
        AssertEqual("Pending", plugin.GetOnceEventState(SourceA, "gate", 1), name + " never consumes receipt");
    }

    private static void AssertPendingGate(string root, string name, Action<GrailFloatingTextPlugin> gate)
    {
        GrailFloatingTextPlugin plugin = NewPlugin(Path.Combine(root, name.Replace(' ', '-')));
        Enqueue(plugin, "pending");
        gate(plugin);
        plugin.HarnessAdvance(0.0f);
        plugin.HarnessSetRenderedView(true, true, 1.0f);
        plugin.HarnessRender(0.0f);
        Assert(!plugin.HarnessHasActive, name + " blocks notification creation");
        AssertEqual("Pending", plugin.GetOnceEventState(SourceA, "pending", 1), name + " never consumes receipt");
    }

    private static void ExpiryCancelAndResetPreserveAppropriateHistory(string root)
    {
        GrailFloatingTextPlugin expiry = NewPlugin(Path.Combine(root, "expiry"));
        Enqueue(expiry, "expires");
        expiry.HarnessAdvance(30.0f);
        Assert(!expiry.HarnessHasActive, "30 second pending candidate expires before presentation");
        AssertEqual("Unseen", expiry.GetOnceEventState(SourceA, "expires", 1), "expiry never consumes receipt");

        GrailFloatingTextPlugin plugin = NewPlugin(Path.Combine(root, "history"));
        Show(plugin, SourceA, "shown-a", 0.0f);
        Show(plugin, SourceB, "shown-b", 10.0f);
        Assert(plugin.TryShowOnceEvent(SourceA, "pending-a", 1, "Pending a", "sword"), "enqueue pending source A");
        Assert(plugin.CancelOnceEvents(SourceA), "cancel source A succeeds");
        AssertEqual("Shown", plugin.GetOnceEventState(SourceA, "shown-a", 1), "cancel preserves shown receipt");
        AssertEqual("Unseen", plugin.GetOnceEventState(SourceA, "pending-a", 1), "cancel removes pending source only");
        AssertEqual("Shown", plugin.GetOnceEventState(SourceB, "shown-b", 1), "cancel preserves other source receipt");
        Assert(plugin.ResetOnceEvents(SourceA), "reset source A succeeds");
        AssertEqual("Unseen", plugin.GetOnceEventState(SourceA, "shown-a", 1), "reset removes source history");
        AssertEqual("Shown", plugin.GetOnceEventState(SourceB, "shown-b", 1), "reset preserves other source history");
    }

    private static void PriorityIntervalAndSingleActive(string root)
    {
        GrailFloatingTextPlugin priority = NewPlugin(Path.Combine(root, "priority"));
        Enqueue(priority, "deferred");
        priority.HarnessAddHigherPriorityNotification();
        priority.HarnessAdvance(0.0f);
        Assert(!priority.HarnessHasActive, "higher priority notification defers once event");
        AssertEqual("Pending", priority.GetOnceEventState(SourceA, "deferred", 1), "priority deferral retains candidate");
        priority.HarnessClearNotifications();
        priority.HarnessAdvance(0.0f);
        Assert(priority.HarnessHasActive, "candidate starts after higher priority clears");

        GrailFloatingTextPlugin interval = NewPlugin(Path.Combine(root, "interval"));
        Show(interval, SourceA, "first-a", 0.0f);
        Assert(interval.TryShowOnceEvent(SourceA, "second-a", 1, "Second a", "sword"), "enqueue second A");
        Assert(interval.TryShowOnceEvent(SourceB, "first-b", 1, "First b", "sword"), "enqueue B");
        interval.HarnessAdvance(0.0f);
        Assert(interval.HarnessHasActive && interval.HarnessActiveSource == SourceB, "per-source ten-second interval defers A but permits B");
        interval.HarnessAdvance(0.0f);
        AssertEqual(1, interval.HarnessActiveCount, "only one once notification is active");
        interval.HarnessSetRenderedView(true, true, 1.0f);
        interval.HarnessRender(0.0f);
        interval.HarnessEvictActiveNotification();
        interval.HarnessAdvance(10.0f);
        Assert(interval.HarnessHasActive && interval.HarnessActiveSource == SourceA, "A can start after ten-second interval");
    }

    private static void Enqueue(GrailFloatingTextPlugin plugin, string lesson)
    {
        Assert(plugin.TryShowOnceEvent(SourceA, lesson, 1, "Lesson " + lesson, "sword"), "enqueue " + lesson);
    }

    private static void Show(GrailFloatingTextPlugin plugin, string source, string lesson, float time)
    {
        Assert(plugin.TryShowOnceEvent(source, lesson, 1, "Lesson " + lesson, "sword"), "enqueue shown lesson");
        plugin.HarnessAdvance(time);
        plugin.HarnessSetRenderedView(true, true, 1.0f);
        plugin.HarnessRender(time);
        plugin.HarnessEvictActiveNotification();
        AssertEqual("Shown", plugin.GetOnceEventState(source, lesson, 1), "receipt shown");
    }

    private static void Assert(bool value, string message)
    {
        if (!value) throw new InvalidOperationException("Assertion failed: " + message);
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException("Assertion failed: " + message + "; expected=" + expected + "; actual=" + actual);
    }
}
