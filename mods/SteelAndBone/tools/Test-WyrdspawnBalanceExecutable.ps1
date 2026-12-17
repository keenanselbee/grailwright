[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$scratchRoot = Join-Path $repositoryRoot '.codex-temp'
$scratch = Join-Path $scratchRoot ('wyrdspawn-balance-' + [guid]::NewGuid().ToString('N'))
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) { throw "The .NET SDK host is missing: $dotnet" }

function Assert-OwnedScratch {
    $resolved = [IO.Path]::GetFullPath($scratch)
    $prefix = [IO.Path]::GetFullPath($scratchRoot).TrimEnd('\') + '\'
    if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Scratch path escapes its owned root: $resolved"
    }
    foreach ($entry in @((Get-Item -LiteralPath $scratchRoot -Force)) + @(Get-Item -LiteralPath $scratch -Force) + @(Get-ChildItem -LiteralPath $scratch -Force -Recurse)) {
        if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Scratch contains a reparse point: $($entry.FullName)" }
    }
}

New-Item -ItemType Directory -Path $scratch | Out-Null
Assert-OwnedScratch
$passed = $false
try {
    Copy-Item -LiteralPath (Join-Path $modRoot 'src\WyrdspawnBalance.cs') -Destination $scratch
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'WyrdspawnBalanceHarness.cs') -Destination $scratch
    'public static class Program { public static void Main() { SteelAndBone.SteelAndBonePlugin.RunWyrdspawnTests(); } }' |
        Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Encoding utf8
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup></Project>' |
        Set-Content -LiteralPath (Join-Path $scratch 'WyrdspawnBalanceHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'WyrdspawnBalanceHarness.csproj') --nologo
    if ($LASTEXITCODE -ne 0) { throw "Wyrdspawn balance harness failed with exit code $LASTEXITCODE." }
    $passed = $true
}
finally {
    if ($passed) {
        Assert-OwnedScratch
        Remove-Item -LiteralPath $scratch -Recurse -Force
        if (Test-Path -LiteralPath $scratch) { throw "Successful harness scratch cleanup failed: $scratch" }
    }
    else { Write-Warning "Failed Wyrdspawn balance harness retained at $scratch" }
}
