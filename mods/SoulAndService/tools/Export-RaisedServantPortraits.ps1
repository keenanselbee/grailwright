[CmdletBinding()]
param(
    [string]$GameRoot = "G:\Steam\steamapps\common\Tainted Grail FoA",
    [string]$OutputRoot
)

$ErrorActionPreference = "Stop"

$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\..\.."))
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot ".codex-temp\raised-servant-portraits"
}

$gameRootPath = [IO.Path]::GetFullPath($GameRoot)
$outputRootPath = [IO.Path]::GetFullPath($OutputRoot)
$addressablesRoot = Join-Path $gameRootPath "Fall of Avalon_Data\StreamingAssets\aa"
$catalogPath = Join-Path $addressablesRoot "catalog.json"
$locationsBundlePath = Join-Path $addressablesRoot "StandaloneWindows64\templates.locations_assets_all.bundle"
$pythonWrapper = Join-Path $repoRoot "tools\game-inspection\Invoke-UnityPython.ps1"
$pythonScript = Join-Path $PSScriptRoot "Export-RaisedServantPortraits.py"

foreach ($requiredPath in @($catalogPath, $locationsBundlePath, $pythonWrapper, $pythonScript)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Required portrait-export input is missing: $requiredPath"
    }
}

& $pythonWrapper $pythonScript --game-root $gameRootPath --output-root $outputRootPath
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
