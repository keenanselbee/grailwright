$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$manifest = Get-Content -LiteralPath (Join-Path $modRoot 'mod.json') -Raw | ConvertFrom-Json
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulAndService.cs') -Raw
$summons = Get-Content -LiteralPath (Join-Path $modRoot 'src\SummonRuntime.cs') -Raw
$adapter = Get-Content -LiteralPath (Join-Path $modRoot 'src\VanillaSummonCapacityRuntime.cs') -Raw
$project = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'VanillaSummonCapacityHarness\VanillaSummonCapacityHarness.csproj') -Raw

if (@($manifest.sourceFiles | Where-Object { $_ -eq 'src/VanillaSummonCapacityRuntime.cs' }).Count -ne 1) {
    throw 'The mixed-pool capacity adapter must compile exactly once in the production manifest.'
}
foreach ($entry in @('Patch', 'Update', 'Shutdown')) {
    if ($plugin -notmatch ('VanillaSummonCapacityRuntime\.' + $entry + '\(')) {
        throw "Production lifecycle is missing the capacity adapter's $entry call."
    }
}
foreach ($method in @('BeforeAddLimitedLocation', 'BeforeLimitedLocationLimitChanged',
    'AfterGetSummonLimit', 'AfterNativeSummonCreated', 'AfterCanSpawnSummon')) {
    $body = [regex]::Match($summons,
        '(?s)private static (?:void|bool|int) ' + $method + '\b.*?\r?\n        \}')
    if (!$body.Success -or $body.Value -notmatch '(?s)KeepVanillaSummonsEffective\)\s*(?:\{\s*)?return;') {
        throw "The existing shared-pool hook $method must yield to the vanilla-mode adapter."
    }
}
if ($adapter -match 'HeroStats\.SummonLimit\s*=' -or $adapter -match '(?:LocationsField|OldestField|EmptyField)\.SetValue\(') {
    throw 'Capacity adaptation must preserve the hero stat and use native registry mutation methods.'
}
if (!$project.Contains('src\VanillaSummonCapacityRuntime.cs')) {
    throw 'The executable capacity harness must compile the production adapter.'
}
Write-Host 'Vanilla summon capacity integration contracts passed.'
