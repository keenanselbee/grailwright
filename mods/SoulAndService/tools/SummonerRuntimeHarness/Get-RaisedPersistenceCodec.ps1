param([Parameter(Mandatory = $true)][string]$Source)
$ErrorActionPreference = "Stop"

# Compile the production codec in isolation, without copying its binary layout
# into a second writer. These selected blocks contain no braces in literals.
function Get-CSharpBlock([string]$Text, [string]$Pattern) {
    $matchesFound = [regex]::Matches($Text, $Pattern)
    if ($matchesFound.Count -ne 1) { throw "Expected one codec block: $Pattern" }
    $start = $matchesFound[0].Index
    $opening = $Text.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $Text.Length) {
        if ($Text[$position] -eq '{') { $depth++ }
        if ($Text[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated codec block: $Pattern" }
    return $Text.Substring($start, $position - $start)
}

$snapshot = Get-CSharpBlock $Source 'public sealed class RaisedPersistenceSnapshot\b'
$constants = [regex]::Matches($Source,
    'private const (?:int|string) (?:RaisedPersistence\w+|HighSoulPoolPortions)\s*=\s*[^;]+;') |
    ForEach-Object { $_.Value }
$methods = @(
    'SerializeRaisedPersistencePayload', 'DeserializeRaisedPersistencePayload',
    'WriteRaisedPersistenceString', 'ReadRaisedPersistenceString',
    'AreEquivalentRaisedPersistenceSnapshots', 'IsValidRaisedPersistenceSnapshot',
    'IsPersistedInteractability', 'IsFinite'
) | ForEach-Object {
    (Get-CSharpBlock $Source ("private static [\w\[\]]+\s+" + $_ + '\s*\(')).Replace(
        'private static ', 'public static ')
}
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..\..'))
$qualitySource = Get-Content -LiteralPath (Join-Path $repoRoot 'tools\shared\CorpseQualityBuckets.cs') -Raw
$qualityEnum = Get-CSharpBlock $qualitySource 'public enum CorpseQualityTier\b'
@"
using System;
using System.IO;
using System.Text;
namespace Grailwright.Shared { $qualityEnum }
namespace SoulAndService {
$snapshot
public static class RaisedPersistenceCodecUnderTest {
$($constants -join "`n")
$($methods -join "`n")
}
}
"@
