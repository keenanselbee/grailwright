[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$sourceRepoRoot = Split-Path -Parent $PSScriptRoot

function Assert-VdbContract {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) {
        throw "Vortex Development Bridge contract failed: $Message"
    }
}

function Assert-VdbThrows {
    param([scriptblock] $Action, [string] $ExpectedMessage, [string] $Message)
    try {
        & $Action
    }
    catch {
        if ($_.Exception.Message -like "*$ExpectedMessage*") {
            return
        }
        throw "$Message Actual error: $($_.Exception.Message)"
    }
    throw "$Message No error was raised."
}

$sourceConfig = [IO.File]::ReadAllText((Join-Path $sourceRepoRoot 'vdb.json')) | ConvertFrom-Json
$sourceManifestFiles = @(Get-ChildItem -LiteralPath (Join-Path $sourceRepoRoot 'mods') -Recurse -File -Filter 'mod.json')
foreach ($manifestFile in $sourceManifestFiles) {
    $catalogManifest = [IO.File]::ReadAllText($manifestFile.FullName) | ConvertFrom-Json
    $catalogMatches = @($sourceConfig.packages | Where-Object {
        [string]$_.id -eq ([string]$catalogManifest.id).ToLowerInvariant()
    })
    Assert-VdbContract ($catalogMatches.Count -eq 1) "vdb.json does not contain exactly one package for '$($catalogManifest.id)'."
    Assert-VdbContract ([string]$catalogMatches[0].displayName -eq [string]$catalogManifest.displayName) "vdb.json display name drifted for '$($catalogManifest.id)'."
    Assert-VdbContract (-not [string]::IsNullOrWhiteSpace([string]$catalogMatches[0].logicalFileName)) "vdb.json has no canonical logical filename for '$($catalogManifest.id)'."
    Assert-VdbContract ([string]$catalogMatches[0].logicalFileName -notlike 'vdb:*') "vdb.json uses a private VDB identity as the logical filename for '$($catalogManifest.id)'."
    Assert-VdbContract ([string]$catalogMatches[0].activation -eq 'stage-only') "'$($catalogManifest.id)' is not explicitly stage-only."
}
Assert-VdbContract (@($sourceConfig.packages).Count -eq $sourceManifestFiles.Count) 'vdb.json contains missing or orphaned packages.'

$scratchParent = Join-Path $sourceRepoRoot '.codex-temp'
New-Item -ItemType Directory -Path $scratchParent -Force | Out-Null
$scratchRoot = Join-Path $scratchParent ('vdb-contract-' + [guid]::NewGuid().ToString('N'))
$originalBridgeEnvironment = $env:VORTEX_DEVELOPMENT_BRIDGE_ROOT
try {
    $fixtureRepo = Join-Path $scratchRoot 'repo'
    $fixtureTools = Join-Path $fixtureRepo 'tools'
    $fixtureMod = Join-Path $fixtureRepo 'mods\BattlecryVoiceTuner'
    $fixtureSecondMod = Join-Path $fixtureRepo 'mods\NoPlayerLight'
    $fixtureBridgeTool = Join-Path $scratchRoot 'bridge-tool'
    $fixtureBridgeState = Join-Path $scratchRoot 'bridge-state'
    $packageRoot = Join-Path $scratchRoot 'package\BattlecryVoiceTuner'
    $secondPackageRoot = Join-Path $scratchRoot 'package\NoPlayerLight'
    $archivePath = Join-Path $scratchRoot 'Battlecry Voice Tuner 1.4.6.zip'
    $secondArchivePath = Join-Path $scratchRoot 'No Player Light 1.0.0.zip'

    New-Item -ItemType Directory -Path $fixtureTools, $fixtureMod, $fixtureSecondMod, $packageRoot, $secondPackageRoot, $fixtureBridgeState -Force | Out-Null
    foreach ($scriptName in @(
        'VortexDevelopmentBridge.ps1',
        'VortexFinish.ps1',
        'VortexStageVersion.ps1',
        'Stage-VortexMod.ps1',
        'Stage-VortexBatch.ps1',
        'Lock-Operation.ps1',
        'Update-VortexStagedModGrouping.ps1'
    )) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $scriptName) -Destination $fixtureTools
    }

    @'
{
  "id": "BattlecryVoiceTuner",
  "displayName": "Battlecry Voice Tuner",
  "packageName": "BattlecryVoiceTuner",
  "version": "1.4.6",
  "dll": "BattlecryVoiceTuner.dll"
}
'@ | Set-Content -LiteralPath (Join-Path $fixtureMod 'mod.json') -Encoding UTF8
    @'
{
  "id": "NoPlayerLight",
  "displayName": "No Player Light",
  "packageName": "NoPlayerLight",
  "version": "1.0.0",
  "dll": "NoPlayerLight.dll"
}
'@ | Set-Content -LiteralPath (Join-Path $fixtureSecondMod 'mod.json') -Encoding UTF8
    @'
{
  "schemaVersion": 1,
  "id": "grailwright",
  "gameId": "taintedgrailthefallofavalon",
  "packages": [
    {
      "id": "battlecryvoicetuner",
      "displayName": "Battlecry Voice Tuner",
      "logicalFileName": "Battlecry Voice Tuner",
      "installation": "prepared-directory",
      "modType": "",
      "activation": "stage-only"
    },
    {
      "id": "noplayerlight",
      "displayName": "No Player Light",
      "logicalFileName": "No Player Light",
      "installation": "prepared-directory",
      "modType": "",
      "activation": "stage-only"
    }
  ]
}
'@ | Set-Content -LiteralPath (Join-Path $fixtureRepo 'vdb.json') -Encoding UTF8

    $clientRoot = Join-Path $fixtureBridgeTool 'dist\fixture-run\extension\client'
    New-Item -ItemType Directory -Path $clientRoot -Force | Out-Null
    '{ "name": "vortex-development-bridge" }' | Set-Content -LiteralPath (Join-Path $fixtureBridgeTool 'package.json') -Encoding UTF8
    ('{ "version": "fixture", "run": "REPLACE_RUN_ROOT" }').Replace('REPLACE_RUN_ROOT', (Join-Path $fixtureBridgeTool 'dist\fixture-run').Replace('\', '\\')) |
        Set-Content -LiteralPath (Join-Path $fixtureBridgeTool 'dist\latest.json') -Encoding UTF8
    @'
const fs = require('fs');
const path = require('path');
const args = process.argv.slice(2);
const operation = args[0];
const value = flag => { const i = args.indexOf(flag); return i >= 0 ? args[i + 1] : ''; };
const bridge = value('--bridge');
const request = (id, operation, packageId) => {
  fs.mkdirSync(path.join(bridge, 'requests'), { recursive: true });
  const hasProfile = args.includes('--profile');
  if (operation === 'finish' || operation === 'finish-batch') fs.writeFileSync(path.join(bridge, 'last-finish.json'), JSON.stringify({ hasProfile, profileId: value('--profile') }));
  fs.writeFileSync(path.join(bridge, 'requests', id + '.json'), JSON.stringify({ operation, projectId: 'grailwright', packageId, payload: { hasProfile, profileId: hasProfile ? value('--profile') : null } }, null, 2));
};
if (operation === 'register') {
  const config = JSON.parse(fs.readFileSync(value('--config'), 'utf8').replace(/^\uFEFF/, ''));
  console.log(JSON.stringify({ project: config.id, packages: config.packages, configHash: 'fixture' }));
} else if (operation === 'reconcile') {
  request('reconcile-1', 'reconcile', value('--package'));
  console.log(JSON.stringify({ id: 'reconcile-1', status: 'pending' }));
} else if (operation === 'stage') {
  request('stage-1', 'stage', value('--package'));
  console.log(JSON.stringify({ id: 'stage-1', buildId: 'fixture-build', status: 'pending' }));
} else if (operation === 'doctor') {
  const extensionCapabilities = process.env.FIXTURE_LEGACY_EXTENSION ? ['durable-finish-v2'] : ['profile-finish-v3'];
  console.log(JSON.stringify(process.env.FIXTURE_OFFLINE ? { protocolVersion: 3, clientCapabilities: ['profile-finish-v3'], vortex: { status: 'unavailable' } } : { protocolVersion: 3, clientCapabilities: ['profile-finish-v3'], vortex: { observedAt: new Date().toISOString(), activeGameId: 'taintedgrailthefallofavalon', activeProfileId: 'fixture-profile', capabilities: extensionCapabilities } }));
} else if (operation === 'finish') {
  request('finish-1', 'finish', value('--package'));
  console.log(JSON.stringify({ id: 'finish-1', buildId: 'fixture-build', status: 'queued', protocolVersion: 3, builds: [{ packageId: value('--package'), buildId: 'fixture-build', version: value('--version') }] }));
} else if (operation === 'finish-batch') {
  const builds = JSON.parse(fs.readFileSync(value('--builds'), 'utf8').replace(/^\uFEFF/, ''));
  request('finish-batch-1', 'finish-batch', '');
  console.log(JSON.stringify({ id: 'finish-batch-1', status: 'queued', protocolVersion: 3, builds: builds.map(build => ({ packageId: build.packageId, buildId: 'fixture-build', version: build.version })) }));
} else if (operation === 'promote') {
  request('promote-1', 'promote', value('--package'));
  console.log(JSON.stringify({ id: 'promote-1', buildId: value('--build'), status: 'queued' }));
} else if (operation === 'wait') {
  if (process.env.FIXTURE_WAIT === 'completed') {
    const lastFinishPath = path.join(bridge, 'last-finish.json');
    const lastFinish = fs.existsSync(lastFinishPath) ? JSON.parse(fs.readFileSync(lastFinishPath, 'utf8')) : { hasProfile: false, profileId: '' };
    const profiles = lastFinish.hasProfile
      ? [{ profileId: lastFinish.profileId, enabled: true, activation: 'completed', deployment: 'completed', verification: [{ deployed: 'matches' }] }]
      : [{ profileId: 'fixture-profile', enabled: true, activation: 'completed', deployment: 'completed', verification: [{ deployed: 'matches' }] }, { profileId: 'inactive-enabled-profile', enabled: true, activation: 'pending', deployment: 'pending', verification: [] }, { profileId: 'disabled-selection-profile', enabled: false, activation: 'completed', deployment: 'not-requested', verification: [] }];
    console.log(JSON.stringify({ status: 'completed', result: { staging: 'completed', activation: lastFinish.hasProfile ? 'completed' : 'pending', deployment: lastFinish.hasProfile ? 'completed' : 'pending', profiles, builds: [{ packageId: 'battlecryvoicetuner', buildId: 'fixture-build', stagedId: 'fixture-staged', staging: 'completed', activation: 'completed' }], verification: [] }}));
  }
  else if (process.env.FIXTURE_WAIT === 'failed') console.log(JSON.stringify({ status: 'failed', error: 'fixture failure' }));
  else if (process.env.FIXTURE_WAIT === 'differences') { console.log(JSON.stringify({ status: 'completed', result: { staging: 'completed', deployment: 'completed', builds: [{ packageId: 'battlecryvoicetuner', buildId: 'fixture-build', stagedId: 'fixture-staged', staging: 'completed' }], verification: [{ deployed: 'differences' }] }})); process.exitCode = 3; }
  else if (process.env.FIXTURE_WAIT === 'empty') console.log(JSON.stringify({ status: 'completed', result: { builds: [] } }));
  else console.log(JSON.stringify({ status: 'pending', waiting: true }));
} else {
  console.error('unsupported fixture operation: ' + operation);
  process.exit(1);
}
'@ | Set-Content -LiteralPath (Join-Path $clientRoot 'vdb.cjs') -Encoding UTF8
    @{ toolRoot = [IO.Path]::GetFullPath($fixtureBridgeTool); deploymentProfileId = 'saved-profile-that-must-be-ignored' } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $fixtureRepo 'vdb.local.json') -Encoding UTF8
    $env:VORTEX_DEVELOPMENT_BRIDGE_ROOT = [IO.Path]::GetFullPath($fixtureBridgeTool)

    $manifest = [IO.File]::ReadAllText((Join-Path $fixtureMod 'mod.json')) | ConvertFrom-Json
    $config = [IO.File]::ReadAllText((Join-Path $fixtureRepo 'vdb.json')) | ConvertFrom-Json
    $catalogMatches = @($config.packages | Where-Object { [string]$_.id -eq ([string]$manifest.id).ToLowerInvariant() })
    Assert-VdbContract ($catalogMatches.Count -eq 1) 'fixture catalog does not contain exactly one package.'
    Assert-VdbContract ([string]$catalogMatches[0].displayName -eq [string]$manifest.displayName) 'fixture catalog display name drifted.'
    Assert-VdbContract ([string]$catalogMatches[0].logicalFileName -eq 'Battlecry Voice Tuner') 'fixture catalog logical filename drifted.'
    Assert-VdbContract ([string]$catalogMatches[0].activation -eq 'stage-only') 'fixture package is not stage-only.'

    $repair = & (Join-Path $fixtureTools 'Update-VortexStagedModGrouping.ps1') `
        -Mod BattlecryVoiceTuner `
        -Repair `
        -VortexDevelopmentBridgeRoot $fixtureBridgeState `
        -AcknowledgementWaitSeconds 0 |
        Select-Object -Last 1
    Assert-VdbContract ($repair.RepairStatus -eq 'pending') 'guarded grouping repair did not remain pending without a Vortex consumer.'
    $repairRequest = [IO.File]::ReadAllText((Join-Path $fixtureBridgeState "requests\$($repair.RepairRequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ($repairRequest.operation -eq 'reconcile') 'grouping repair used the wrong VDB operation.'
    Assert-VdbContract ($repairRequest.projectId -eq 'grailwright' -and $repairRequest.packageId -eq 'battlecryvoicetuner') 'grouping repair lost its exact VDB ownership scope.'

    Set-Content -LiteralPath (Join-Path $packageRoot 'BattlecryVoiceTuner.dll') -Value 'fixture' -Encoding UTF8
    Set-Content -LiteralPath (Join-Path $packageRoot 'README.txt') -Value 'fixture' -Encoding UTF8
    Compress-Archive -LiteralPath $packageRoot -DestinationPath $archivePath
    Set-Content -LiteralPath (Join-Path $secondPackageRoot 'NoPlayerLight.dll') -Value 'fixture' -Encoding UTF8
    Set-Content -LiteralPath (Join-Path $secondPackageRoot 'README.txt') -Value 'fixture' -Encoding UTF8
    Compress-Archive -LiteralPath $secondPackageRoot -DestinationPath $secondArchivePath

    $stage = & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') `
        -ModRoot $fixtureMod `
        -PackageArchive $archivePath `
        -VortexDevelopmentBridgeRoot $fixtureBridgeState `
        -AcknowledgementWaitSeconds 0 |
        Select-Object -Last 1
    Assert-VdbContract ($stage.Status -eq 'pending') 'stage without a consumer must remain pending.'
    Assert-VdbContract ($stage.ActivationStatus -eq 'pending') 'a pending stage must not claim activation.'
    Assert-VdbContract ($stage.DeploymentStatus -eq 'pending') 'default finish did not retain pending deployment state.'
    $stageReceiptPath = [string]$stage.StageReceiptPath
    Assert-VdbContract (Test-Path -LiteralPath $stageReceiptPath -PathType Leaf) 'stage receipt was not retained.'
    Assert-VdbContract ($stageReceiptPath.StartsWith((Join-Path $fixtureRepo '.vdb\stage-receipts'), [StringComparison]::OrdinalIgnoreCase)) 'stage receipt escaped fixture-local durable state.'

    $request = [IO.File]::ReadAllText((Join-Path $fixtureBridgeState "requests\$($stage.RequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ($request.operation -eq 'finish') 'default finalization did not use the durable finish operation.'
    Assert-VdbContract ($request.projectId -eq 'grailwright' -and $request.packageId -eq 'battlecryvoicetuner') 'stage request lost stable package identity.'
    Assert-VdbContract (-not [bool]$request.payload.hasProfile -and $null -eq $request.payload.profileId) 'default finalization selected a saved or active profile instead of all registered profiles.'
    Assert-VdbContract (-not (Test-Path -LiteralPath (Join-Path $fixtureBridgeState 'grouping-requests'))) 'legacy grouping queue was written.'

    $env:FIXTURE_OFFLINE = '1'
    . (Join-Path $fixtureTools 'VortexDevelopmentBridge.ps1')
    . (Join-Path $fixtureTools 'VortexFinish.ps1')
    $offline = Get-VortexFinishCapabilities -RepoRoot $fixtureRepo -BridgeRoot $fixtureBridgeState
    Assert-VdbContract ($null -ne $offline -and $null -ne $offline.Snapshot) 'offline doctor shape was not accepted.'
    Remove-Item Env:\FIXTURE_OFFLINE

    $env:FIXTURE_LEGACY_EXTENSION = '1'
    Assert-VdbThrows { Get-VortexFinishCapabilities -RepoRoot $fixtureRepo -BridgeRoot $fixtureBridgeState | Out-Null } 'profile-finish-v3' 'fresh extension capability was not required.'
    Remove-Item Env:\FIXTURE_LEGACY_EXTENSION

    $stageOnly = & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') -ModRoot $fixtureMod -PackageArchive $archivePath -StageOnly -VortexProfileId 'must-not-be-used' -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Select-Object -Last 1
    $stageOnlyRequest = [IO.File]::ReadAllText((Join-Path $fixtureBridgeState "requests\$($stageOnly.RequestId).json")) | ConvertFrom-Json
    Assert-VdbContract (-not [bool]$stageOnlyRequest.payload.hasProfile -and $null -eq $stageOnlyRequest.payload.profileId) 'stage-only selected a deployment profile.'
    Assert-VdbContract ($stageOnly.ProfileScope -eq 'stage-only') 'stage-only result lost its deployment scope.'

    $env:FIXTURE_WAIT = 'completed'
    $completed = & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') -ModRoot $fixtureMod -PackageArchive $archivePath -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Select-Object -Last 1
    Assert-VdbContract ($completed.StagedId -eq 'fixture-staged' -and $completed.DeploymentStatus -eq 'pending') 'all-profile result did not retain the inactive enabled profile as pending.'
    Assert-VdbContract ($completed.ProfileScope -eq 'all' -and @($completed.Profiles).Count -eq 3 -and [string]$completed.Profiles[1].deployment -eq 'pending' -and (@($completed.Profiles | Where-Object { [string]$_.profileId -eq 'disabled-selection-profile' })).Count -eq 1) 'all-profile result did not surface enabled, inactive, and disabled profile status.'
    $completedReceipt = [IO.File]::ReadAllText([string]$completed.StageReceiptPath) | ConvertFrom-Json
    Assert-VdbContract ($completedReceipt.profileScope -eq 'all' -and @($completedReceipt.profiles).Count -eq 3 -and $completedReceipt.deployment -eq 'pending') 'all-profile receipt did not retain profile outcomes and scope.'

    $explicit = & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') -ModRoot $fixtureMod -PackageArchive $archivePath -VortexProfileId 'explicit-profile' -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Select-Object -Last 1
    $explicitRequest = [IO.File]::ReadAllText((Join-Path $fixtureBridgeState "requests\$($explicit.RequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ([bool]$explicitRequest.payload.hasProfile -and $explicitRequest.payload.profileId -eq 'explicit-profile') 'explicit profile scope was not passed to VDB.'
    Assert-VdbContract ($explicit.ProfileScope -eq 'profile' -and $explicit.DeploymentStatus -eq 'completed' -and @($explicit.Profiles).Count -eq 1) 'explicit profile completion did not surface its actual deployment outcome.'
    $explicitReceipt = [IO.File]::ReadAllText([string]$explicit.StageReceiptPath) | ConvertFrom-Json
    Assert-VdbContract ($explicitReceipt.profileScope -eq 'profile' -and $explicitReceipt.profileId -eq 'explicit-profile' -and @($explicitReceipt.profiles).Count -eq 1) 'explicit-profile receipt did not retain scope and outcome.'

    $batch = & (Join-Path $fixtureTools 'Stage-VortexBatch.ps1') -Items @(
        [pscustomobject]@{ ModRoot = $fixtureMod; PackageArchive = $archivePath },
        [pscustomobject]@{ ModRoot = $fixtureSecondMod; PackageArchive = $secondArchivePath }
    ) -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Select-Object -Last 1
    $batchRequest = [IO.File]::ReadAllText((Join-Path $fixtureBridgeState "requests\$($batch.RequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ($batchRequest.operation -eq 'finish-batch' -and -not [bool]$batchRequest.payload.hasProfile -and $batch.ProfileScope -eq 'all') 'default finish-batch did not retain all-profile scope.'
    Assert-VdbContract (@($batch.Profiles).Count -eq 3 -and $batch.DeploymentStatus -eq 'pending') 'finish-batch did not surface all-profile pending deployment.'
    $env:FIXTURE_WAIT = 'failed'
    Assert-VdbThrows { & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') -ModRoot $fixtureMod -PackageArchive $archivePath -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Out-Null } 'fixture failure' 'failed finish did not surface its receipt error.'
    $failedReceipt = [IO.File]::ReadAllText($stageReceiptPath) | ConvertFrom-Json
    Assert-VdbContract ($failedReceipt.buildId -eq 'fixture-build' -and $failedReceipt.archiveSha256 -and $failedReceipt.status -eq 'failed') 'failed finish lost exact queued archive/build provenance.'
    $env:FIXTURE_WAIT = 'differences'
    Assert-VdbThrows { & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') -ModRoot $fixtureMod -PackageArchive $archivePath -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Out-Null } 'live files differ' 'verification differences were not reported.'
    Remove-Item Env:\FIXTURE_WAIT

    $beforeBadBatch = @(Get-ChildItem -LiteralPath (Join-Path $fixtureBridgeState 'requests') -File).Count
    Assert-VdbThrows { & (Join-Path $fixtureTools 'Stage-VortexBatch.ps1') -Items @([pscustomobject]@{ ModRoot = $fixtureMod; PackageArchive = $archivePath }, [pscustomobject]@{ ModRoot = (Join-Path $scratchRoot 'missing'); PackageArchive = $archivePath }) -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Out-Null } 'Could not find' 'batch accepted a request before every package prepared.'
    Assert-VdbContract (@(Get-ChildItem -LiteralPath (Join-Path $fixtureBridgeState 'requests') -File).Count -eq $beforeBadBatch) 'invalid later batch item queued a finish request.'

    $requestCountBeforeMismatch = @(Get-ChildItem -LiteralPath (Join-Path $fixtureBridgeState 'requests') -File).Count
    Set-Content -LiteralPath (Join-Path $packageRoot 'BattlecryVoiceTuner.dll') -Value 'changed fixture' -Encoding UTF8
    Remove-Item -LiteralPath $archivePath -Force
    Compress-Archive -LiteralPath $packageRoot -DestinationPath $archivePath
    Assert-VdbThrows {
        & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') `
            -ModRoot $fixtureMod `
            -PackageArchive $archivePath `
            -VortexDevelopmentBridgeRoot $fixtureBridgeState `
            -AcknowledgementWaitSeconds 0 | Out-Null
    } 'Bump the mod version' 'wrapper staging must reject changed bytes for a reserved version before VDB queueing.'
    $requestCountAfterMismatch = @(Get-ChildItem -LiteralPath (Join-Path $fixtureBridgeState 'requests') -File).Count
    Assert-VdbContract ($requestCountAfterMismatch -eq $requestCountBeforeMismatch) 'changed staged bytes reached VDB register or stage after reservation rejection.'

    . (Join-Path $fixtureTools 'VortexDevelopmentBridge.ps1')
    $archive = Get-Item -LiteralPath $stage.ZipPath
    $sha256 = (Get-FileHash -LiteralPath $archive.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $md5 = (Get-FileHash -LiteralPath $archive.FullName -Algorithm MD5).Hash.ToLowerInvariant()
    $releaseReceipt = [pscustomobject]@{
        packageName = 'BattlecryVoiceTuner'; version = '1.4.6'
        nexus = [pscustomobject]@{ gameDomain = 'taintedgrailthefallofavalon'; gameScopedModId = '252'; fileGroupId = '7733376'; v3VersionId = 'fixture-version'; vortexFileId = '1598' }
        archive = [pscustomobject]@{ md5 = $md5; sha256 = $sha256; sizeBytes = [int64]$archive.Length }
    }
    $promotion = Queue-VortexDevelopmentBridgePromotion -RepoRoot $fixtureRepo -Manifest $manifest -Receipt $releaseReceipt -ArchivePath $archive.FullName -BridgeRoot $fixtureBridgeState
    Assert-VdbContract ($promotion.Status -eq 'queued') 'a schema-3 completed staging checkpoint was not eligible for promotion.'

    $proofReceipt = [IO.File]::ReadAllText($stageReceiptPath) | ConvertFrom-Json
    foreach ($terminalStatus in @('completed', 'cancelled', 'superseded')) {
        $proofReceipt.staging = 'pending'
        $proofReceipt.status = $terminalStatus
        Write-VortexDevelopmentBridgeJsonAtomic -Path $stageReceiptPath -Value $proofReceipt
        $env:FIXTURE_WAIT = 'empty'
        Assert-VdbThrows { Queue-VortexDevelopmentBridgePromotion -RepoRoot $fixtureRepo -Manifest $manifest -Receipt $releaseReceipt -ArchivePath $archive.FullName -BridgeRoot $fixtureBridgeState -StageAcknowledgementWaitSeconds 0 | Out-Null } 'not verified for this package' "schema-3 $terminalStatus receipt accepted an empty build result."
    }
    Remove-Item Env:\FIXTURE_WAIT
    $proofReceipt.staging = 'completed'
    $proofReceipt.status = 'pending'
    $proofReceipt.deployment = 'pending'
    Write-VortexDevelopmentBridgeJsonAtomic -Path $stageReceiptPath -Value $proofReceipt
    $promotion = Queue-VortexDevelopmentBridgePromotion -RepoRoot $fixtureRepo -Manifest $manifest -Receipt $releaseReceipt -ArchivePath $archive.FullName -BridgeRoot $fixtureBridgeState
    Assert-VdbContract ($promotion.Status -eq 'queued') 'staged build pending deployment was not eligible for promotion.'

    $completedReceipt = [IO.File]::ReadAllText($stageReceiptPath) | ConvertFrom-Json
    $completedReceipt.status = 'completed'
    Write-VortexDevelopmentBridgeJsonAtomic -Path $stageReceiptPath -Value $completedReceipt
    $promotion = Queue-VortexDevelopmentBridgePromotion -RepoRoot $fixtureRepo -Manifest $manifest -Receipt $releaseReceipt -ArchivePath $archive.FullName -BridgeRoot $fixtureBridgeState
    Assert-VdbContract ($promotion.Status -eq 'queued') 'completed exact stage was not queued for VDB promotion.'
    Assert-VdbContract ($promotion.BuildId -eq $stage.BuildId) 'promotion did not retain the exact staged build identity.'
    $promotionRequest = [IO.File]::ReadAllText((Join-Path $fixtureBridgeState "requests\$($promotion.RequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ($promotionRequest.operation -eq 'promote') 'promotion request used the wrong operation.'

    Remove-Item -LiteralPath (Join-Path $fixtureBridgeState 'requests\promote-1.json') -Force -ErrorAction SilentlyContinue
    $env:FIXTURE_OFFLINE = '1'
    try {
        Remove-Item Env:\FIXTURE_WAIT -ErrorAction SilentlyContinue
        $offlineStage = & (Join-Path $fixtureTools 'Stage-VortexMod.ps1') -ModRoot $fixtureMod -PackageArchive $archive.FullName -VortexDevelopmentBridgeRoot $fixtureBridgeState -AcknowledgementWaitSeconds 0 | Select-Object -Last 1
    }
    finally {
        Remove-Item Env:\FIXTURE_OFFLINE -ErrorAction SilentlyContinue
    }
    $offlineReceipt = [IO.File]::ReadAllText([string]$offlineStage.StageReceiptPath) | ConvertFrom-Json
    $offlineRequest = [IO.File]::ReadAllText((Join-Path $fixtureBridgeState "requests\$($offlineStage.RequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ($offlineStage.Status -eq 'pending' -and $offlineReceipt.staging -eq 'pending' `
        -and $offlineReceipt.archiveSha256 -eq $sha256 -and $offlineReceipt.requestId -eq $offlineStage.RequestId `
        -and $offlineRequest.operation -eq 'finish') 'offline pending finish did not retain its exact archive and request.'
    $pendingPromotion = Queue-VortexDevelopmentBridgePromotion -RepoRoot $fixtureRepo -Manifest $manifest -Receipt $releaseReceipt -ArchivePath $archive.FullName -BridgeRoot $fixtureBridgeState -StageAcknowledgementWaitSeconds 0
    Assert-VdbContract ($pendingPromotion.Status -eq 'pending-stage' -and $pendingPromotion.RequestId -eq $offlineStage.RequestId `
        -and -not (Test-Path -LiteralPath (Join-Path $fixtureBridgeState 'requests\promote-1.json'))) 'pending offline staging queued a promotion instead of retaining the stage request.'
    $env:FIXTURE_WAIT = 'completed'
    try {
        $resumedPromotion = Queue-VortexDevelopmentBridgePromotion -RepoRoot $fixtureRepo -Manifest $manifest -Receipt $releaseReceipt -ArchivePath $archive.FullName -BridgeRoot $fixtureBridgeState -StageAcknowledgementWaitSeconds 0
    }
    finally {
        Remove-Item Env:\FIXTURE_WAIT -ErrorAction SilentlyContinue
    }
    $resumedReceipt = [IO.File]::ReadAllText([string]$offlineStage.StageReceiptPath) | ConvertFrom-Json
    Assert-VdbContract ($resumedPromotion.Status -eq 'queued' -and $resumedPromotion.BuildId -eq $offlineStage.BuildId `
        -and $resumedReceipt.staging -eq 'completed') 'the retained offline stage did not later complete and queue promotion from the same release receipt.'

    $releaseReceipt.nexus.vortexFileId = ''
    $pending = Queue-VortexDevelopmentBridgePromotion -RepoRoot $fixtureRepo -Manifest $manifest -Receipt $releaseReceipt -ArchivePath $archive.FullName -BridgeRoot $fixtureBridgeState
    Assert-VdbContract ($pending.Status -eq 'pending-vortex-file-id') 'unresolved Vortex file identity did not fail closed.'

    $legacyReceiptPath = Join-Path $fixtureRepo ".codex-temp\vdb-stage-receipts\battlecryvoicetuner\1.4.6-$($stage.BuildId).json"
    New-Item -ItemType Directory -Path (Split-Path -Parent $legacyReceiptPath) -Force | Out-Null
    Copy-Item -LiteralPath $stageReceiptPath -Destination $legacyReceiptPath
    Remove-Item -LiteralPath $stageReceiptPath -Force
    $legacyReceipt = Find-VortexDevelopmentBridgeStageReceipt -RepoRoot $fixtureRepo -PackageId 'battlecryvoicetuner' -Version '1.4.6' -ArchiveSha256 $sha256
    Assert-VdbContract ($null -ne $legacyReceipt -and [string]$legacyReceipt.buildId -eq [string]$stage.BuildId) 'legacy scratch receipt fallback was lost.'

    Assert-VdbContract (-not (Test-Path -LiteralPath (Join-Path $sourceRepoRoot '.vdb\stage-receipts\battlecryvoicetuner\1.4.6-fixture-build.json'))) 'bridge fixture touched the real repository receipt directory.'
    Write-Host 'Vortex Development Bridge contracts passed.'
}
finally {
    if ($null -eq $originalBridgeEnvironment) {
        Remove-Item Env:\VORTEX_DEVELOPMENT_BRIDGE_ROOT -ErrorAction SilentlyContinue
    }
    else {
        $env:VORTEX_DEVELOPMENT_BRIDGE_ROOT = $originalBridgeEnvironment
    }
    if (Test-Path -LiteralPath $scratchRoot) {
        $scratchPrefix = [IO.Path]::GetFullPath($scratchParent).TrimEnd('\') + '\'
        $resolvedScratchRoot = [IO.Path]::GetFullPath($scratchRoot)
        if (-not $resolvedScratchRoot.StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to remove VDB fixture outside .codex-temp: $resolvedScratchRoot"
        }
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
}
