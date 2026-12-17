[CmdletBinding()]
param([string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA')

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'FoodDurationFormattingHarness.cs') -Raw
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
    'private sealed class ItemDescriptionPatchState',
    'private sealed class FoodDurationTokenState',
    'private static void RestoreFoodDescriptionScope(',
    'private static void RestoreFoodDurationToken(',
    'private static class FoodDurationTokenPatch',
    'private static class ItemDescriptionPatch',
    'private sealed class ParryStaminaPatchState',
    'private sealed class TenacityParryTweak',
    'private void ApplyTenacityParry(',
    'private static void RestoreTenacityParry(',
    'private static class TenacityParryPatch'
)
$harness = $harness.Replace('// PRODUCTION_METHODS', (($signatures | ForEach-Object { Get-ProductionBlock $_ }) -join "`n"))
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('food-duration-parry-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch {
    $resolved = [IO.Path]::GetFullPath($scratch)
    if (-not $resolved.StartsWith($scratchRoot.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Scratch outside owned root: $resolved" }
    if (Test-Path -LiteralPath $scratch) {
        $reparse = @(Get-Item -LiteralPath $scratch; Get-ChildItem -LiteralPath $scratch -Recurse -Force) | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }
        if ($reparse) { throw 'Refusing to remove scratch containing reparse points.' }
    }
}
Assert-OwnedScratch
New-Item -ItemType Directory -Path $scratch | Out-Null
$success = $false
try {
    Set-Content -LiteralPath (Join-Path $scratch 'Harness.cs') -Value $harness -Encoding UTF8
    'public static class Program { public static void Main() { SteelAndBone.SteelAndBonePlugin.Run(); } }' |
        Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Encoding UTF8
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net48</TargetFramework><LangVersion>latest</LangVersion><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
  <ItemGroup>
    <Reference Include="0Harmony"><HintPath>$GameRoot/BepInEx/core/0Harmony.dll</HintPath></Reference>
    <None Include="$GameRoot/BepInEx/core/*.dll" Link="%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $scratch 'Harness.csproj') -Encoding UTF8
    & 'C:\Program Files\dotnet\dotnet.exe' run --project (Join-Path $scratch 'Harness.csproj') --configuration Release
    if ($LASTEXITCODE -ne 0) { throw "Food duration/parry Harmony harness failed: $LASTEXITCODE" }
    $success = $true
} finally {
    if ($success) { Assert-OwnedScratch; Remove-Item -LiteralPath $scratch -Recurse -Force }
    else { Write-Warning "Retained failed harness for diagnosis: $scratch" }
}
