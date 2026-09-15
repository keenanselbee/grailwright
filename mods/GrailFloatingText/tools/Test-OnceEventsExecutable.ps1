[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$productionPath = Join-Path $modRoot 'src\OnceEventLedger.cs'
$harnessPath = Join-Path $PSScriptRoot 'OnceEventLedgerHarness.cs'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'

if (-not (Test-Path -LiteralPath $productionPath -PathType Leaf)) {
    throw "Missing production ledger source: $productionPath"
}
if (-not (Test-Path -LiteralPath $harnessPath -PathType Leaf)) {
    throw "Missing ledger harness: $harnessPath"
}
if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    throw "The .NET SDK host is missing: $dotnet"
}

$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('once-event-ledger-harness-' + [guid]::NewGuid().ToString('N'))

function Assert-OwnedScratch([string]$Path) {
    $resolved = [IO.Path]::GetFullPath($Path)
    $prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove a path outside the OnceEventLedger scratch root: $resolved"
    }
}

Assert-OwnedScratch $scratch
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $production = Get-Content -LiteralPath $productionPath -Raw
    $harness = Get-Content -LiteralPath $harnessPath -Raw
    $harnessBody = [regex]::Replace($harness, '^(?:using [^;]+;\s*)+', '')
    $program = @"
public static class Program
{
    public static void Main()
    {
        GrailFloatingText.OnceEventLedgerHarness.Run(@"$scratch");
    }
}
"@
    Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Value ($production + "`n" + $harnessBody + "`n" + $program) -Encoding utf8
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $scratch 'OnceEventLedgerHarness.csproj') -Encoding utf8

    & $dotnet run --project (Join-Path $scratch 'OnceEventLedgerHarness.csproj') --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "OnceEventLedger harness failed with exit code $LASTEXITCODE."
    }
}
finally {
    if (Test-Path -LiteralPath $scratch) {
        Assert-OwnedScratch $scratch
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
}

Write-Output 'Grail Floating Text OnceEventLedger executable regressions passed.'
