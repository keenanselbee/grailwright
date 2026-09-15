$ErrorActionPreference = "Stop"
$modRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $PSScriptRoot "SummonerRuntimeHarness\SummonerRuntimeHarness.csproj"
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$scratch = Join-Path $repoRoot '.codex-temp\summoner-runtime-harness'
$generatedCodec = Join-Path $scratch 'RaisedPersistenceCodec.cs'
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
try {
    $source = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulSalvageRuntime.cs') -Raw
    & (Join-Path $PSScriptRoot 'SummonerRuntimeHarness\Get-RaisedPersistenceCodec.ps1') -Source $source |
        Set-Content -LiteralPath $generatedCodec -Encoding UTF8
    & dotnet run --project $project --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "Summoner runtime executable regressions failed."
    }
}
finally {
    if (Test-Path -LiteralPath $generatedCodec) {
        Remove-Item -LiteralPath $generatedCodec
    }
}
