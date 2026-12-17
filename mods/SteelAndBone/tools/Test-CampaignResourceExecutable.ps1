[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CampaignResourceHarness.cs') -Raw

function Get-ProductionBlock([string]$Signature) {
    $matches = [regex]::Matches($source, [regex]::Escape($Signature))
    if ($matches.Count -ne 1) { throw "Expected one production block: $Signature" }
    $start = $matches[0].Index
    $open = $source.IndexOf('{', $start)
    $depth = 0
    for ($i = $open; $i -lt $source.Length; $i++) {
        if ($source[$i] -eq '{') { $depth++ }
        elseif ($source[$i] -eq '}') {
            $depth--
            if ($depth -eq 0) { return $source.Substring($start, $i - $start + 1) }
        }
    }
    throw "Unclosed production block: $Signature"
}

$signatures = @(
    'private bool DifficultyModifiersAreEnabled()',
    'private bool DifficultyModifierIsEnabled(ConfigEntry<bool> setting)',
    'private static bool ApproximatelyNeutral(float value)',
    'private void ApplyCombatManaRegeneration(Hero hero, ref float regeneration)',
    'private static class CampaignHeroStatPatch',
    'private static class CombatManaRegenerationPatch',
    'private static class PredictedCombatManaRegenerationPatch'
)
$blocks = @($signatures | ForEach-Object { Get-ProductionBlock $_ })
$tolerance = [regex]::Matches($source, 'private const float NeutralTolerance\s*=\s*[^;]+;')
if ($tolerance.Count -ne 1) { throw 'Expected production NeutralTolerance constant.' }
$harness = $harness.Replace('// PRODUCTION_RESOURCE_METHODS', ($tolerance[0].Value + "`n" + ($blocks -join "`n")))
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { throw "The .NET SDK host is missing: $dotnet" }
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('campaign-resource-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to remove a path outside the campaign-resource scratch root: $resolved" }
}
Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
try {
    Set-Content -LiteralPath (Join-Path $scratch 'CampaignResourceHarness.cs') -Value $harness -Encoding utf8
    'SteelAndBone.CampaignResourceHarness.Run();' | Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Encoding utf8
    @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
</Project>
'@ | Set-Content -LiteralPath (Join-Path $scratch 'CampaignResourceHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'CampaignResourceHarness.csproj') --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Campaign resource executable harness failed with exit code $LASTEXITCODE." }
} finally {
    if (Test-Path -LiteralPath $scratch) { Assert-OwnedScratch $scratch; Remove-Item -LiteralPath $scratch -Force -Recurse }
}
