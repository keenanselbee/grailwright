[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = 'C:\Repositories\Modding\Grailwright'
$modRoot = Join-Path $root 'mods\GrailFloatingText'
$sourceRoot = Join-Path $modRoot 'src'
$ledger = Join-Path $sourceRoot 'OnceEventLedger.cs'
$onceEvents = Join-Path $sourceRoot 'OnceEvents.cs'
$main = Join-Path $sourceRoot 'GrailFloatingText.cs'
$harness = Join-Path $modRoot 'tools\OnceEventsPresentationHarness.cs'
foreach ($path in @($ledger, $onceEvents, $main, $harness)) { if (-not (Test-Path -LiteralPath $path)) { throw "Missing input: $path" } }

function Require-Text([string] $text, [string] $needle, [string] $description) {
    if ($text.IndexOf($needle, [StringComparison]::Ordinal) -lt 0) { throw "Source wiring check failed: $description" }
}
function Method-Block([string] $text, [string] $signature) {
    $start = $text.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Method not found: $signature" }
    $open = $text.IndexOf('{', $start)
    $depth = 0
    for ($i = $open; $i -lt $text.Length; $i++) {
        if ($text[$i] -eq '{') { $depth++ }
        elseif ($text[$i] -eq '}') { $depth--; if ($depth -eq 0) { return $text.Substring($start, $i - $start + 1) } }
    }
    throw "Unclosed method: $signature"
}

$mainText = Get-Content -LiteralPath $main -Raw
$onceText = Get-Content -LiteralPath $onceEvents -Raw
$late = Method-Block $mainText 'private void LateUpdate()'
$pruneAt = $late.IndexOf('PruneExpired(now);', [StringComparison]::Ordinal)
$advanceAt = $late.IndexOf('AdvanceOnceEvents(now);', [StringComparison]::Ordinal)
if ($pruneAt -lt 0 -or $advanceAt -le $pruneAt) { throw 'Source wiring check failed: LateUpdate must advance once events after expiry pruning.' }
Require-Text $mainText 'Canvas.willRenderCanvases += OnOnceEventsRender;' 'render callback subscription'
Require-Text $mainText 'Canvas.willRenderCanvases -= OnOnceEventsRender;' 'render callback unsubscription'
$renderGate = Method-Block $onceText 'private bool CanRenderOnceEvent(NotificationEntry entry)'
foreach ($needle in @('CanPresentOnceSource(_activeOnceCandidate.Source)', 'IsGameLoadedReadyForNotifications()', 'OnceEvents.Contains(_activeOnceCandidate, Time.unscaledTime)')) { Require-Text $renderGate $needle "CanRenderOnceEvent gate: $needle" }
$updateAt = $mainText.IndexOf('UpdateNotificationView(', [StringComparison]::Ordinal)
$assignAt = $mainText.IndexOf('if (ReferenceEquals(entry, _activeOnceNotification)) _onceRenderView = view;', [StringComparison]::Ordinal)
if ($updateAt -lt 0 -or $assignAt -le $updateAt) { throw 'Source wiring check failed: once render view must be assigned after UpdateNotificationView.' }

$token = [Guid]::NewGuid().ToString('N')
$scratch = Join-Path $root ('.codex-temp\once-events-presentation-harness-' + $token)
try {
    New-Item -ItemType Directory -Path $scratch -Force | Out-Null
    $project = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup></Project>'
    Set-Content -LiteralPath (Join-Path $scratch 'Harness.csproj') -Value $project -Encoding utf8
    Copy-Item -LiteralPath $ledger -Destination (Join-Path $scratch 'OnceEventLedger.cs')
    Copy-Item -LiteralPath $onceEvents -Destination (Join-Path $scratch 'OnceEvents.cs')
    Copy-Item -LiteralPath $harness -Destination (Join-Path $scratch 'OnceEventsPresentationHarness.cs')
    $doubles = @'
using System;
using System.Collections.Generic;

namespace BepInEx
{
    public static class Paths { public static string ConfigPath; }
}

namespace UnityEngine
{
    public static class Time { public static float unscaledTime; }
    public sealed class GameObject { public bool activeInHierarchy; public GameObject gameObject { get { return this; } } }
}

namespace GrailFloatingText
{
    internal sealed class Setting<T> { internal T Value; internal Setting(T value) { Value = value; } }
    internal sealed class SourceSettings { internal bool Enabled; }
    internal sealed class HarnessLogger { internal void LogWarning(string message) { } }
    internal enum DurationBucket { Long }
    internal sealed class TextDisplay
    {
        internal object font;
        internal Color color;
    }
    internal struct Color { internal float a; internal Color(float alpha) { a = alpha; } }
    internal sealed class NotificationView
    {
        internal UnityEngine.GameObject Root = new UnityEngine.GameObject();
        internal TextDisplay Text;
    }
    internal sealed class NotificationEntry
    {
        internal string Source;
        internal string CollapseKey;
        internal int PriorityValue;
        internal float StartTime;
    }

    public sealed partial class GrailFloatingTextPlugin
    {
        internal const string PluginGuid = "gft-once-events-harness";
        private Setting<bool> _enabled = new Setting<bool>(true);
        private Setting<float> _globalOpacity = new Setting<float>(1.0f);
        private readonly List<NotificationEntry> _notifications = new List<NotificationEntry>();
        internal readonly HarnessLogger Logger = new HarnessLogger();
        private bool _categoryEnabled = true;
        private bool _sourceEnabled = true;
        private bool _ready = true;
        private bool _tryShow = true;

        private bool IsCategoryEnabled(string category) { return _categoryEnabled; }
        private SourceSettings GetSourceSettings(string source) { return new SourceSettings { Enabled = _sourceEnabled }; }
        private bool IsSourceEnabled(SourceSettings source) { return source != null && source.Enabled; }
        private bool IsGameLoadedReadyForNotifications() { return _ready; }
        private int ResolvePriorityValue(string priority) { return priority == "Low" ? 10 : 20; }
        private float GetDurationBucketSeconds(DurationBucket bucket) { return 4.0f; }
        private bool TryShowCore(string source, string eventId, string text, string style, string category,
            string priority, string collapseKey, string icon, float duration, float offset, float scale)
        {
            if (!_tryShow) return false;
            _notifications.Add(new NotificationEntry { Source = source, CollapseKey = collapseKey, PriorityValue = ResolvePriorityValue(priority) });
            return true;
        }
        private NotificationEntry FindCollapsibleEntry(string source, string collapseKey)
        {
            for (int i = _notifications.Count - 1; i >= 0; i--)
                if (_notifications[i].Source == source && _notifications[i].CollapseKey == collapseKey) return _notifications[i];
            return null;
        }

        internal void HarnessConfigure(bool enabled, float opacity, bool category, bool source, bool ready)
        {
            _enabled.Value = enabled; _globalOpacity.Value = opacity; _categoryEnabled = category; _sourceEnabled = source; _ready = ready;
        }
        internal void HarnessAdvance(float now) { UnityEngine.Time.unscaledTime = now; AdvanceOnceEvents(now); }
        internal void HarnessRender(float now) { UnityEngine.Time.unscaledTime = now; OnOnceEventsRender(); }
        internal void HarnessSetRenderedView(bool active, bool hasFont, float alpha)
        {
            _onceRenderView = new NotificationView { Text = new TextDisplay { font = hasFont ? new object() : null, color = new Color(alpha) } };
            _onceRenderView.Root.activeInHierarchy = active;
        }
        internal void HarnessEvictActiveNotification() { if (_activeOnceNotification != null) _notifications.Remove(_activeOnceNotification); }
        internal void HarnessAddHigherPriorityNotification() { _notifications.Add(new NotificationEntry { Source = "higher", CollapseKey = "higher", PriorityValue = 11 }); }
        internal void HarnessClearNotifications() { _notifications.Clear(); }
        internal bool HarnessHasActive { get { return _activeOnceNotification != null; } }
        internal int HarnessActiveCount { get { return _activeOnceNotification == null ? 0 : 1; } }
        internal string HarnessActiveSource { get { return _activeOnceCandidate == null ? null : _activeOnceCandidate.Source; } }
    }
}
'@
    Set-Content -LiteralPath (Join-Path $scratch 'Doubles.cs') -Value $doubles -Encoding utf8
    dotnet run --project (Join-Path $scratch 'Harness.csproj') --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "Once-events presentation harness failed with exit code $LASTEXITCODE" }
}
finally {
    if (Test-Path -LiteralPath $scratch) {
        $resolved = [IO.Path]::GetFullPath($scratch)
        $expectedPrefix = [IO.Path]::GetFullPath((Join-Path $root '.codex-temp\once-events-presentation-harness-'))
        if (-not $resolved.StartsWith($expectedPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing cleanup outside harness scratch: $resolved" }
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
}
