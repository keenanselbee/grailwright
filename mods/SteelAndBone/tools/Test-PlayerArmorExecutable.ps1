[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$production = Get-Content -LiteralPath (Join-Path $modRoot 'src\PlayerArmor.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'PlayerArmorHarness.cs') -Raw
$difficulty = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$gateMethods = [regex]::Matches($difficulty, 'private bool DifficultyModifiersAreEnabled\(\)\s*\{[^}]+\}|private bool DifficultyModifierIsEnabled\(ConfigEntry<bool> setting\)\s*\{[^}]+\}')
if ($gateMethods.Count -ne 2) { throw 'Expected both production difficulty gate methods.' }
$harness = $harness.Replace('// PRODUCTION_GATE_METHODS', (($gateMethods | ForEach-Object { $_.Value }) -join "`n"))
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { throw "The .NET SDK host is missing: $dotnet" }

# Compile the current authored PlayerArmor.cs verbatim with minimal native/Unity/Harmony doubles.
# The installed Harmony assembly cannot initialize under the .NET 8 test host; its tested instruction surface is modeled narrowly here.
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('player-armor-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove a path outside the PlayerArmor scratch root: $resolved"
    }
}
Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $harnessBody = [regex]::Replace($harness, '^(?:using [^;]+;\s*)+', '')
    Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Value ("using System.Linq;`n" + $production + "`n" + $harnessBody + "`npublic static class Program { public static void Main() { SteelAndBone.PlayerArmorHarness.Run(); } }") -Encoding utf8
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $scratch 'PlayerArmorHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'PlayerArmorHarness.csproj') --nologo
    if ($LASTEXITCODE -ne 0) { throw "PlayerArmor harness failed with exit code $LASTEXITCODE." }
}
finally {
    if (Test-Path -LiteralPath $scratch) {
        Assert-OwnedScratch $scratch
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
}

function Assert-Contract([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}

$mod = Get-Content -LiteralPath (Join-Path $modRoot 'mod.json') -Raw | ConvertFrom-Json
$main = Get-Content -LiteralPath (Join-Path $modRoot 'src\SteelAndBone.cs') -Raw
$difficulty = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$matrix = Get-Content -LiteralPath (Join-Path $modRoot 'docs\TEST-MATRIX.md') -Raw
$binding = '_modifyPlayerArmorCurve\s*=\s*Config\.Bind\s*\(\s*"Difficulty - Player",\s*"ModifyPlayerArmorCurve",\s*true,\s*ConfigUi\([\s\S]*?"Player Armor Diminishing Returns",\s*60,\s*85\)\);'
Assert-Contract ($mod.sourceFiles -contains 'src/PlayerArmor.cs') 'mod.json does not compile PlayerArmor.cs.'
$project = Get-Content -LiteralPath (Join-Path $modRoot 'src\SteelAndBone.csproj') -Raw
Assert-Contract ($project.Contains('<Compile Include="PlayerArmor.cs" />')) 'The authored project does not compile PlayerArmor.cs.'
Assert-Contract ($difficulty.Contains('PatchPlayerArmor();')) 'PatchDifficultyOverhaul does not invoke PatchPlayerArmor.'
Assert-Contract ($difficulty.Contains('ShutdownPlayerArmor();') -and $difficulty.Contains('RefreshPlayerArmorDisplay();')) 'Player armor shutdown or periodic display refresh is not wired.'
Assert-Contract ([regex]::IsMatch($difficulty, $binding)) 'ModifyPlayerArmorCurve does not retain its exact default-true UI binding.'
Assert-Contract ($difficulty.Contains('"ModifyArmorTierProtection"') -and $main.Contains('RestorePreservedSetting(profile, _modifyArmorTierProtection, ref restoredCount, ref clampedCount);')) 'Armor tier toggle is missing its binding or typed recovery.'
Assert-Contract ($production.Contains('_playerArmorHarmony.Patch(totalArmor, postfix:') -and $production.Contains('typeof(PlayerPhysicalArmorPatch)')) 'Physical tier hook is not owned by the fail-closed player armor feature.'
Assert-Contract ($main.Contains('ConfigSchemaVersion = 36') -and $main.Contains('ConfigPreviousSettingsRecovery.Bind(') -and $main.Contains('RestorePreservedSetting(profile, _modifyPlayerArmorCurve, ref restoredCount, ref clampedCount);')) 'Current schema or normal typed armor-settings recovery is missing.'
Assert-Contract ($matrix.Contains('SAB-SMOKE-ARMOR-01') -and $matrix.Contains('SAB-SMOKE-ARMOR-UI-01') -and $matrix.Contains('SAB-SMOKE-ARMOR-BALANCE-01')) 'Required player-armor smoke rows are missing.'
Write-Output 'Steel and Bone PlayerArmor executable and integration regressions passed.'
