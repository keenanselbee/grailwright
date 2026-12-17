[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$toolRoot = Split-Path -Parent $PSCommandPath
$modRoot = Split-Path -Parent $toolRoot
$source = Join-Path $modRoot 'src\EquipmentBalance.cs'
$archerySource = Join-Path $modRoot 'src\ArcheryBalance.cs'
$harness = Join-Path $toolRoot 'EquipmentBalanceHarness.cs'
if (!(Test-Path -LiteralPath $source) -or !(Test-Path -LiteralPath $archerySource) -or !(Test-Path -LiteralPath $harness)) { throw 'Equipment balance, archery balance source, or harness is missing.' }
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { throw "The .NET SDK host is missing: $dotnet" }
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('equipment-balance-harness-' + [guid]::NewGuid().ToString('N'))
function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to remove a path outside the equipment-balance scratch root: $resolved" }
}
Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
try {
    Copy-Item -LiteralPath $source -Destination (Join-Path $scratch 'EquipmentBalance.cs')
    Copy-Item -LiteralPath $archerySource -Destination (Join-Path $scratch 'ArcheryBalance.cs')
    Copy-Item -LiteralPath $harness -Destination (Join-Path $scratch 'EquipmentBalanceHarness.cs')
    @'
using SteelAndBone;
EquipmentBalanceHarness.Run();
'@ | Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -NoNewline
    @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
</Project>
'@ | Set-Content -LiteralPath (Join-Path $scratch 'EquipmentBalanceHarness.csproj') -NoNewline
    & $dotnet run --project (Join-Path $scratch 'EquipmentBalanceHarness.csproj') --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Equipment balance executable harness failed with exit code $LASTEXITCODE." }
} finally {
    if (Test-Path -LiteralPath $scratch) { Assert-OwnedScratch $scratch; Remove-Item -LiteralPath $scratch -Force -Recurse }
}
