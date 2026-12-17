[CmdletBinding()]
param([string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$workRoot = Join-Path $repoRoot '.codex-temp\deeds-save-completion'
$uniTaskPath = Join-Path $GameRoot 'Fall of Avalon_Data\Managed\UniTask.dll'
if (!(Test-Path -LiteralPath $uniTaskPath)) { throw "Missing game UniTask assembly: $uniTaskPath" }
New-Item -ItemType Directory -Path $workRoot -Force | Out-Null
foreach ($sourcePath in @('src\SavePublicationState.cs', 'src\SaveCompletionAwaiter.cs', 'tools\SaveCompletionHarness.cs')) {
    Copy-Item -LiteralPath (Join-Path $modRoot $sourcePath) -Destination $workRoot
}
$escapedUniTask = [Security.SecurityElement]::Escape($uniTaskPath)
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup><Reference Include="UniTask"><HintPath>$escapedUniTask</HintPath></Reference></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $workRoot 'SaveCompletion.csproj') -Encoding UTF8
& dotnet run --project (Join-Path $workRoot 'SaveCompletion.csproj')
if ($LASTEXITCODE -ne 0) { throw "Save completion harness failed with exit code $LASTEXITCODE." }
