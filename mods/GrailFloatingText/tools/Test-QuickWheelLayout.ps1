[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\QuickWheelPanel.cs') -Raw
$start = $source.IndexOf('            float scale = state.Scale;', [StringComparison]::Ordinal)
$end = $source.IndexOf('            LayoutPanelBackground(', $start, [StringComparison]::Ordinal)
if ($start -lt 0 -or $end -le $start) {
    throw 'Could not locate the authored quick-wheel layout calculation.'
}
$calculation = $source.Substring($start, $end - $start)

# Execute the production layout arithmetic with lightweight UI-state substitutes.
# Unity rendering itself remains an in-game check.
$harness = @'
using System;
public static class QuickWheelLayoutFixture
{
    private sealed class State
    {
        public float Scale = 1, PanelColumnWidth = 190, ColumnGap = 30;
        public float PanelBackgroundPadding = 16, RightOffset = 0, TopOffset = 0;
        public string[] LeftResourceTexts, LeftTexts, RightTexts;
        public int LeftSummaryRowCount;
        public string LeftTitle, LeftSubtitle, RightTitle, RightSubtitle;
    }
    private struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 one { get { return new Vector2(1, 1); } }
    }
    private sealed class Node
    {
        public bool Active;
        public Vector2 anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta;
        public Node gameObject { get { return this; } }
        public void SetActive(bool active) { Active = active; }
    }
    private sealed class View
    {
        public Node Root = new Node(), LeftBackground = new Node(), RightBackground = new Node();
    }
    public static float[] Measure(int leftRows, int rightRows, int resources, int summary,
        string leftTitle, string leftSubtitle, string rightTitle, string rightSubtitle)
    {
        var state = new State {
            LeftTexts = new string[leftRows], RightTexts = new string[rightRows],
            LeftResourceTexts = new string[resources], LeftSummaryRowCount = summary,
            LeftTitle = leftTitle, LeftSubtitle = leftSubtitle,
            RightTitle = rightTitle, RightSubtitle = rightSubtitle
        };
        var view = new View();
__CALCULATION__
        return new float[] { view.Root.sizeDelta.x, view.Root.sizeDelta.y, rightX,
            view.Root.Active ? 1 : 0, view.LeftBackground.Active ? 1 : 0,
            view.RightBackground.Active ? 1 : 0, resourceLineAfterRowCount,
            leftContentTop, leftSectionGap };
    }
}
'@
Add-Type -TypeDefinition $harness.Replace('__CALCULATION__', $calculation) -WarningAction SilentlyContinue

function Assert-Layout {
    param([string]$Name, [float[]]$Actual, [float[]]$Expected)
    if ($Actual.Length -ne $Expected.Length) { throw "$Name returned an unexpected result shape." }
    for ($index = 0; $index -lt $Expected.Length; $index++) {
        if ([Math]::Abs($Actual[$index] - $Expected[$index]) -gt 0.001) {
            throw "$Name failed at measurement ${index}: expected $($Expected[$index]), got $($Actual[$index])."
        }
    }
}

Assert-Layout 'Two columns' ([QuickWheelLayoutFixture]::Measure(3, 2, 3, 2, 'Hero', 'Level', 'Foes', 'Total')) @(410, 168, 220, 1, 1, 1, 1, 53, 6)
Assert-Layout 'Left only' ([QuickWheelLayoutFixture]::Measure(2, 0, 0, 0, 'Hero', '', '', '')) @(190, 90, 220, 1, 1, 0, -1, 29, 0)
Assert-Layout 'Right only' ([QuickWheelLayoutFixture]::Measure(0, 2, 0, 0, '', '', 'Foes', 'Total')) @(190, 114, 0, 1, 0, 1, -1, 0, 0)
Assert-Layout 'All hidden' ([QuickWheelLayoutFixture]::Measure(0, 0, 0, 0, '', '', '', '')) @(190, 0, 0, 0, 0, 0, -1, 0, 0)
Assert-Layout 'Resources only' ([QuickWheelLayoutFixture]::Measure(0, 0, 1, 0, '', '', '', '')) @(190, 37, 220, 1, 1, 0, 0, 0, 0)
Assert-Layout 'Resources before ordinary rows' ([QuickWheelLayoutFixture]::Measure(2, 0, 2, 0, '', '', '', '')) @(190, 91, 220, 1, 1, 0, 0, 0, 6)
Assert-Layout 'Summary before resources' ([QuickWheelLayoutFixture]::Measure(2, 0, 2, 1, '', '', '', '')) @(190, 91, 220, 1, 1, 0, 1, 0, 6)
Assert-Layout 'Subtitle without title' ([QuickWheelLayoutFixture]::Measure(0, 0, 0, 0, '', 'XP', '', '')) @(190, 37, 220, 1, 1, 0, -1, 24, 0)

Write-Output 'Quick-wheel layout runtime checks passed: eight column, heading, and resource scenarios.'
