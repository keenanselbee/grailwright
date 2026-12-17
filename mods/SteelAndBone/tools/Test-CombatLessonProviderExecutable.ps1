[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\CombatLessons.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CombatLessonProviderHarness.cs') -Raw

function Get-CodeBlock([string]$Pattern) {
    $matches = [regex]::Matches($source, $Pattern)
    if ($matches.Count -ne 1) { throw "Expected exactly one production block: $Pattern" }
    $start = $matches[0].Index
    $opening = $source.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $source.Length) {
        if ($source[$position] -eq '{') { $depth++ }
        if ($source[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated production block: $Pattern" }
    return $source.Substring($start, $position - $start).Replace('private ', 'internal ')
}

$fieldsStart = $source.IndexOf('        private ConfigEntry<bool> _showCombatLessons;')
$fieldsEnd = $source.IndexOf('        private void BindCombatLessons()')
if ($fieldsStart -lt 0 -or $fieldsEnd -le $fieldsStart) { throw 'Could not locate lesson provider fields.' }
$fields = $source.Substring($fieldsStart, $fieldsEnd - $fieldsStart).Replace('private ', 'internal ')
$methods = @('TryBindLessonProvider', 'CombatLessonsEnabled', 'ShowResolvedCombatLesson', 'LessonPriority') |
    ForEach-Object { Get-CodeBlock ('private (?:static )?[\w<>]+\s+' + $_ + '\s*\(') }
$statusPatch = Get-CodeBlock 'private static class StatusImmunityLessonPatch'
$harness = $harness.Replace('// PRODUCTION_FIELDS', $fields).
    Replace('// PRODUCTION_METHODS', ($methods -join "`n")).
    Replace('// PRODUCTION_STATUS_PATCH', $statusPatch)
Add-Type -TypeDefinition $harness
[SteelAndBone.CombatLessonProviderHarness]::Run()
Write-Output 'Steel and Bone combat lesson provider and status eligibility regressions passed.'
