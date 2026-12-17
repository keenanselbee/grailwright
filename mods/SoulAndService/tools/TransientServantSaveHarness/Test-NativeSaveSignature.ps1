param([Parameter(Mandatory = $true)][string]$ScratchRoot)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'NativeSaveSignatureProbe\NativeSaveSignatureProbe.csproj'
& dotnet run --project $project --configuration Release `
    "-p:BaseIntermediateOutputPath=$ScratchRoot\signature-obj\" `
    "-p:BaseOutputPath=$ScratchRoot\signature-bin\" -- `
    'G:\Steam\steamapps\common\Tainted Grail FoA\Fall of Avalon_Data\Managed\TG.Main.dll'
if ($LASTEXITCODE -ne 0) {
    throw 'Installed SaveSystem.Serialize metadata verification failed.'
}
