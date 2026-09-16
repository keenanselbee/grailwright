[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$productionPath = Join-Path $modRoot 'src\EncounterBalance.cs'
$borrowedPath = Join-Path $modRoot '..\..\tools\shared\BorrowedHeroContext.cs'
$harnessPath = Join-Path $PSScriptRoot 'EncounterBalanceHarness.cs'
$production = Get-Content -LiteralPath $productionPath -Raw
$borrowed = Get-Content -LiteralPath $borrowedPath -Raw
if ($borrowed.Contains('TypeByName') -or $borrowed.Contains('.GetTypes(')) {
    throw 'Borrowed-hero notifications must not scan loaded types, including when the provider is absent.'
}
$harness = Get-Content -LiteralPath $harnessPath -Raw
$difficulty = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
if ($production.Contains('PENDING_')) { throw 'EncounterBalance constants are not finalized.' }
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { throw "The .NET SDK host is missing: $dotnet" }

# Compile the current authored encounter and borrowed-hero sources verbatim, with only narrow native doubles.
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('encounter-balance-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to remove a path outside the encounter scratch root: $resolved" }
}
function Get-MethodBlock([string]$Source, [string]$Name) {
    $match = [regex]::Match($Source, '(?m)^\s*private\s+(?:static\s+)?(?:bool|void)\s+' + [regex]::Escape($Name) + '\s*\(')
    if (-not $match.Success) { throw "Could not locate production method $Name." }
    $open = $Source.IndexOf('{', $match.Index)
    if ($open -lt 0) { throw "Could not find opening brace for $Name." }
    $depth = 0
    for ($index = $open; $index -lt $Source.Length; $index++) {
        if ($Source[$index] -eq '{') { $depth++ }
        elseif ($Source[$index] -eq '}') {
            $depth--
            if ($depth -eq 0) { return $Source.Substring($match.Index, $index - $match.Index + 1) }
        }
    }
    throw "Could not find closing brace for $Name."
}
Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $withoutUsings = { param([string]$text) [regex]::Replace($text, '(?m)^using [^;]+;\s*', '') }
    $headers = @"
using System;
using System.Collections.Generic;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Statuses;
using Awaken.TG.Main.Skills;
using Grailwright.Shared;
using HarmonyLib;
using UnityEngine;
"@
    $tenacityMethods = @('DifficultyModifiersAreEnabled', 'ApplyTenacityHealthDamage', 'ApplyTenacityStaminaDamage', 'TryGetTenacity', 'TenacityEnabled') | ForEach-Object { Get-MethodBlock $difficulty $_ }
    $harness = $harness.Replace('// TENACITY_METHODS', ($tenacityMethods -join "`n"))
    $secondConsumer = $borrowed.Replace('namespace Grailwright.Shared', 'namespace Grailwright.SecondConsumer')
    $program = $headers + (& $withoutUsings $production) + "`n" + (& $withoutUsings $borrowed) + "`n" + (& $withoutUsings $secondConsumer) + "`n" + (& $withoutUsings $harness) + "`npublic static class Program { public static void Main() { SteelAndBone.EncounterBalanceHarness.Run(); } }"
    Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Value $program -Encoding utf8
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $scratch 'EncounterBalanceHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'EncounterBalanceHarness.csproj') --nologo
    if ($LASTEXITCODE -ne 0) { throw "EncounterBalance executable harness failed with exit code $LASTEXITCODE." }
}
finally {
    if (Test-Path -LiteralPath $scratch) { Assert-OwnedScratch $scratch; Remove-Item -LiteralPath $scratch -Recurse -Force }
}
Write-Output 'Steel and Bone EncounterBalance executable regressions passed.'
