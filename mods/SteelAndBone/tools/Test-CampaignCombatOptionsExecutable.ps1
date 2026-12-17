[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CampaignCombatOptionsHarness.cs') -Raw
$gateMethods = [regex]::Matches($source, 'private bool DifficultyModifiersAreEnabled\(\)\s*\{[^}]+\}')
if ($gateMethods.Count -ne 1) { throw 'Expected production difficulty gate method.' }
$harness = $harness.Replace('// PRODUCTION_GATE_METHODS', $gateMethods[0].Value)
$main = Get-Content -LiteralPath (Join-Path $modRoot 'src\SteelAndBone.cs') -Raw
if ([regex]::Matches($main, 'ApplyOwnedSummonDamageOptions\(typedDamage, ref damageModifier\);').Count -ne 1) {
    throw 'Expected exactly one summon-options call in the production health-damage pipeline.'
}
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { throw "The .NET SDK host is missing: $dotnet" }
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('campaign-combat-options-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to remove a path outside the campaign-combat-options scratch root: $resolved" }
}
Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
try {
    foreach ($productionFile in @('CampaignCombatOptions.cs', 'SummonOwnership.cs')) {
        Copy-Item -LiteralPath (Join-Path $modRoot ('src\' + $productionFile)) -Destination (Join-Path $scratch $productionFile)
    }
    Set-Content -LiteralPath (Join-Path $scratch 'CampaignCombatOptionsHarness.cs') -Value $harness -Encoding utf8
    'SteelAndBone.CampaignCombatOptionsHarness.Run();' | Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Encoding utf8
    @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
</Project>
'@ | Set-Content -LiteralPath (Join-Path $scratch 'CampaignCombatOptionsHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'CampaignCombatOptionsHarness.csproj') --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Campaign combat options executable harness failed with exit code $LASTEXITCODE." }
} finally {
    if (Test-Path -LiteralPath $scratch) { Assert-OwnedScratch $scratch; Remove-Item -LiteralPath $scratch -Force -Recurse }
}
