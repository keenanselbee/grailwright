[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CampaignLogisticsHarness.cs') -Raw
$gateMethods = [regex]::Matches($source, 'private bool DifficultyModifiersAreEnabled\(\)\s*\{[^}]+\}|private bool DifficultyModifierIsEnabled\(ConfigEntry<bool> setting\)\s*\{[^}]+\}|private static bool ApproximatelyNeutral\(float value\)\s*\{[^}]+\}')
if ($gateMethods.Count -ne 3) { throw 'Expected three production gate/neutral methods.' }
$tolerance = [regex]::Matches($source, 'private const float NeutralTolerance\s*=\s*[^;]+;')
if ($tolerance.Count -ne 1) { throw 'Expected production NeutralTolerance constant.' }
$harness = $harness.Replace('// PRODUCTION_GATE_METHODS', ($tolerance[0].Value + "`n" + (($gateMethods | ForEach-Object { $_.Value }) -join "`n")))
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { throw "The .NET SDK host is missing: $dotnet" }
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('campaign-logistics-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to remove a path outside the campaign-logistics scratch root: $resolved" }
}
Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
try {
    Copy-Item -LiteralPath (Join-Path $modRoot 'src\CampaignLogistics.cs') -Destination (Join-Path $scratch 'CampaignLogistics.cs')
    Set-Content -LiteralPath (Join-Path $scratch 'CampaignLogisticsHarness.cs') -Value $harness -Encoding utf8
    'SteelAndBone.CampaignLogisticsHarness.Run();' | Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Encoding utf8
    @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
</Project>
'@ | Set-Content -LiteralPath (Join-Path $scratch 'CampaignLogisticsHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'CampaignLogisticsHarness.csproj') --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Campaign logistics executable harness failed with exit code $LASTEXITCODE." }
} finally {
    if (Test-Path -LiteralPath $scratch) { Assert-OwnedScratch $scratch; Remove-Item -LiteralPath $scratch -Force -Recurse }
}
