[CmdletBinding()]
param(
    [string]$CurrentParentDll,
    [string]$LegacyParentDll,
    [string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA'
)
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'BetterUiFoodOverlayHarness.cs') -Raw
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
    'private sealed class SkillVariableSnapshot',
    'private sealed class FoodSkillOverrideState',
    'private FoodSkillOverrideState ApplyFoodSkillOverrides(Item item, Hero hero)',
    'private static List<SkillVariable> CloneSkillVariables(List<SkillVariable> variables)',
    'private static void RestoreFoodSkillOverrides(FoodSkillOverrideState state)',
    'private ValueTuple<string, Color> BuildBetterUiFoodOverlay(',
    'private void ReportBetterUiFoodOverlayFailure(Exception exception)',
    'private static class BetterUiEffectCollectorPatch',
    'private static class BetterUiConsumableEffectPatch'
)
$harness = $harness.Replace('// PRODUCTION_FOOD_METHODS', (($signatures | ForEach-Object { Get-ProductionBlock $_ }) -join "`n"))
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('better-ui-food-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch {
    $resolved = [IO.Path]::GetFullPath($scratch)
    if (-not $resolved.StartsWith($scratchRoot.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Scratch outside owned root: $resolved" }
    if (Test-Path -LiteralPath $scratch) {
        $reparse = @(Get-Item -LiteralPath $scratch; Get-ChildItem -LiteralPath $scratch -Recurse -Force) | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }
        if ($reparse) { throw 'Refusing to remove scratch containing reparse points.' }
    }
}
Assert-OwnedScratch
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
$success = $false
try {
    Set-Content -LiteralPath (Join-Path $scratch 'Harness.cs') -Value $harness -Encoding UTF8
    Copy-Item -LiteralPath (Join-Path $modRoot 'src\BetterUiFoodOverlayAdapter.cs') -Destination $scratch
    @'
if (args.Length == 0) { SteelAndBone.SteelAndBonePlugin.Run(); }
else { SteelAndBone.SteelAndBonePlugin.ValidateBindings(args[0], args[1], args[2], bool.Parse(args[3])); }
'@ | Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Encoding UTF8
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFrameworks>net48;net8.0</TargetFrameworks><LangVersion>latest</LangVersion><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
  <ItemGroup>
    <Reference Include="0Harmony"><HintPath>$GameRoot/BepInEx/core/0Harmony.dll</HintPath></Reference>
    <None Include="$GameRoot/BepInEx/core/*.dll" Link="%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $scratch 'Harness.csproj') -Encoding UTF8
    $dotnet = 'C:\Program Files\dotnet\dotnet.exe'
    & $dotnet run --project (Join-Path $scratch 'Harness.csproj') --framework net48 --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "Food behavior harness failed: $LASTEXITCODE" }
    $managed = Join-Path $GameRoot 'Fall of Avalon_Data\Managed'
    $core = Join-Path $GameRoot 'BepInEx\core'
    if ($CurrentParentDll -or $LegacyParentDll) {
        # Current game assemblies use default interface methods that .NET Framework
        # cannot load. Probe metadata on .NET 8 without executing vendor methods.
        & $dotnet build (Join-Path $scratch 'Harness.csproj') --framework net8.0 --configuration Release --nologo --verbosity quiet
        if ($LASTEXITCODE -ne 0) { throw 'Actual parent reflection harness failed to compile.' }
    }
    foreach ($binding in @(@($CurrentParentDll, 'True'), @($LegacyParentDll, 'False'))) {
        if ([string]::IsNullOrWhiteSpace($binding[0])) { continue }
        if (-not (Test-Path -LiteralPath $binding[0] -PathType Leaf)) { throw "Parent DLL missing: $($binding[0])" }
        & $dotnet (Join-Path $scratch 'bin\Release\net8.0\Harness.dll') $binding[0] $managed $core $binding[1]
        if ($LASTEXITCODE -ne 0) { throw "Actual parent binding failed: $($binding[0])" }
        Get-FileHash -LiteralPath $binding[0] -Algorithm SHA256 | ForEach-Object { Write-Output ("Parent SHA256: " + $_.Hash) }
    }
    $success = $true
} finally {
    if ($success) { Assert-OwnedScratch; Remove-Item -LiteralPath $scratch -Recurse -Force }
    else { Write-Warning "Retained failed harness for diagnosis: $scratch" }
}
