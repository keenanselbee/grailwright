[CmdletBinding()]
param([string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA')
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
$scratch = Join-Path $repo ('.codex-temp\better-ui-wheel-' + [guid]::NewGuid().ToString('N'))
$project = Join-Path $PSScriptRoot 'BetterUiWheelHarness\BetterUiWheelHarness.csproj'
try {
    & dotnet run --project $project --configuration Release --property:GameRoot="$GameRoot" --property:BaseIntermediateOutputPath="$scratch\obj\" --property:OutputPath="$scratch\bin\"
    if ($LASTEXITCODE -ne 0) { throw 'Better UI wheel executable checks failed.' }
    $resolved = [IO.Path]::GetFullPath($scratch)
    $ownedPrefix = [IO.Path]::GetFullPath((Join-Path $repo '.codex-temp')).TrimEnd('\') + '\'
    if (!$resolved.StartsWith($ownedPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected test output location.' }
    $links = @(Get-ChildItem -LiteralPath $resolved -Recurse -Force | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint })
    if ((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint -or $links.Count) { throw 'Refusing linked test output cleanup.' }
    Remove-Item -LiteralPath $resolved -Recurse -Force
} catch {
    Write-Warning "Retained failed test output: $scratch"
    throw
}
