[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\BloodMagicExpansion.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CorpseSourceHarness.cs') -Raw

function Get-CodeBlock([string]$Name) {
    $matches = [regex]::Matches($source, ('(?m)^        (?:private|internal) (?:static )?[\w<>]+ ' + $Name + '\('))
    if ($matches.Count -ne 1) { throw "Expected one production method: $Name" }
    $start = $matches[0].Index
    $opening = $source.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $source.Length) {
        if ($source[$position] -eq '{') { $depth++ }
        if ($source[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated production method: $Name" }
    return $source.Substring($start, $position - $start)
}

$methods = @(
    'HandleCorpseConstructed', 'CanReuseStateForCorpse',
    'UpdateCorpseStateFromSource', 'TryGetCorpseState',
    'TryResolveSoulAndServiceSourceState', 'RegisterCorpseAlias') |
    ForEach-Object { Get-CodeBlock $_ }
Add-Type -TypeDefinition $harness.Replace('// PRODUCTION_METHODS', ($methods -join "`n"))
[BloodMagicExpansion.CorpseSourceHarness]::Run()
Write-Output 'Blood Magic corpse victim identity and servant-source regressions passed.'
