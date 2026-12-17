$script:VortexDevelopmentBridgeProtocolVersion = 1

function Get-VortexDevelopmentBridgeRoot {
    param([string]$RepoRoot)

    $root = $env:VORTEX_DEVELOPMENT_BRIDGE_ROOT
    if ([string]::IsNullOrWhiteSpace($root)) {
        $configPath = Join-Path $RepoRoot 'vdb.local.json'
        if (-not (Test-Path -LiteralPath $configPath -PathType Leaf)) {
            throw 'Configure vdb.local.json toolRoot or VORTEX_DEVELOPMENT_BRIDGE_ROOT. See the Vortex Development Bridge README.'
        }
        $root = [string](([System.IO.File]::ReadAllText($configPath) | ConvertFrom-Json).toolRoot)
    }
    if (-not [System.IO.Path]::IsPathRooted($root)) {
        throw 'Vortex Development Bridge toolRoot must be absolute.'
    }
    $root = [System.IO.Path]::GetFullPath($root)
    $packagePath = Join-Path $root 'package.json'
    if (-not (Test-Path -LiteralPath $packagePath -PathType Leaf)) {
        throw "Vortex Development Bridge package.json was not found under '$root'."
    }
    $package = [System.IO.File]::ReadAllText($packagePath) | ConvertFrom-Json
    if ([string]$package.name -ne 'vortex-development-bridge') {
        throw 'Configured toolRoot is not Vortex Development Bridge.'
    }
    return $root
}

function Get-VortexDevelopmentBridgeClient {
    param([string]$RepoRoot)

    $toolRoot = Get-VortexDevelopmentBridgeRoot -RepoRoot $RepoRoot
    $latestPath = Join-Path $toolRoot 'dist\latest.json'
    if (-not (Test-Path -LiteralPath $latestPath -PathType Leaf)) {
        throw 'Vortex Development Bridge has no verified dist/latest.json. Run its documented build first.'
    }
    $latest = [System.IO.File]::ReadAllText($latestPath) | ConvertFrom-Json
    if ([string]::IsNullOrWhiteSpace([string]$latest.run) -or
        [string]::IsNullOrWhiteSpace([string]$latest.version)) {
        throw 'Vortex Development Bridge latest build receipt is incomplete.'
    }
    $runRoot = [System.IO.Path]::GetFullPath([string]$latest.run)
    $toolPrefix = $toolRoot.TrimEnd('\') + '\'
    if (-not $runRoot.StartsWith($toolPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'Vortex Development Bridge latest build is outside its configured toolRoot.'
    }
    $clientPath = Join-Path $runRoot 'extension\client\vdb.cjs'
    if (-not (Test-Path -LiteralPath $clientPath -PathType Leaf)) {
        throw "Vortex Development Bridge client was not found: $clientPath"
    }
    return [pscustomobject]@{
        ToolRoot = $toolRoot
        RunRoot = $runRoot
        ClientPath = $clientPath
        Version = [string]$latest.version
    }
}

function Invoke-VortexDevelopmentBridge {
    param(
        [string]$RepoRoot,
        [string[]]$Arguments,
        [string]$BridgeRoot = '',
        [int[]]$AcceptedExitCodes = @(0)
    )

    $client = Get-VortexDevelopmentBridgeClient -RepoRoot $RepoRoot
    $commandArguments = New-Object 'System.Collections.Generic.List[string]'
    foreach ($argument in $Arguments) {
        $commandArguments.Add($argument)
    }
    if (-not [string]::IsNullOrWhiteSpace($BridgeRoot)) {
        $commandArguments.Add('--bridge')
        $commandArguments.Add([System.IO.Path]::GetFullPath($BridgeRoot))
    }
    $commandArguments.Add('--json')

    $output = & node $client.ClientPath @commandArguments
    $exitCode = $LASTEXITCODE
    if ($exitCode -notin $AcceptedExitCodes) {
        $message = ($output -join "`n").Trim()
        if ([string]::IsNullOrWhiteSpace($message)) {
            $message = "client exited with code $exitCode"
        }
        throw "Vortex Development Bridge failed: $message"
    }
    try {
        $result = (($output -join "`n") | ConvertFrom-Json)
    }
    catch {
        throw "Vortex Development Bridge returned invalid JSON: $($output -join "`n")"
    }
    return [pscustomobject]@{
        ClientVersion = $client.Version
        ExitCode = $exitCode
        Result = $result
    }
}

function Get-VortexDevelopmentBridgePackage {
    param([string]$RepoRoot, [object]$Manifest)

    $configPath = Join-Path $RepoRoot 'vdb.json'
    if (-not (Test-Path -LiteralPath $configPath -PathType Leaf)) {
        throw "Missing Vortex Development Bridge project configuration: $configPath"
    }
    $config = [System.IO.File]::ReadAllText($configPath) | ConvertFrom-Json
    if ([int]$config.schemaVersion -ne $script:VortexDevelopmentBridgeProtocolVersion -or
        [string]$config.id -ne 'grailwright' -or
        [string]$config.gameId -ne 'taintedgrailthefallofavalon') {
        throw 'Grailwright vdb.json has an unsupported project identity or schema.'
    }
    $packageId = ([string]$Manifest.id).ToLowerInvariant()
    $matches = @($config.packages | Where-Object { [string]$_.id -eq $packageId })
    if ($matches.Count -ne 1) {
        throw "vdb.json must contain exactly one package '$packageId' for manifest '$($Manifest.id)'."
    }
    $package = $matches[0]
    if ([string]$package.displayName -ne [string]$Manifest.displayName) {
        throw "vdb.json displayName for '$packageId' does not match mod.json."
    }
    if (-not ($package.PSObject.Properties.Name -contains 'logicalFileName') -or
        [string]::IsNullOrWhiteSpace([string]$package.logicalFileName) -or
        [string]$package.logicalFileName -like 'vdb:*') {
        throw "Grailwright package '$packageId' must declare a canonical non-VDB logicalFileName."
    }
    if ([string]$package.installation -ne 'prepared-directory' -or
        [string]$package.activation -ne 'stage-only') {
        throw "Grailwright package '$packageId' must use prepared-directory and stage-only."
    }
    $expectedType = ''
    if ($Manifest.PSObject.Properties.Name -contains 'deploymentType') {
        if ([string]$Manifest.deploymentType -ne 'bepinex-patcher') {
            throw "Unsupported deploymentType for '$packageId'."
        }
        $expectedType = 'bepinex-patcher'
    }
    if (-not ($package.PSObject.Properties.Name -contains 'modType') -or [string]$package.modType -ne $expectedType) {
        throw "Grailwright package '$packageId' modType must match its manifest deploymentType ('$expectedType'; empty means BepInEx plugins)."
    }
    return [pscustomobject]@{
        ConfigPath = $configPath
        Config = $config
        Package = $package
        PackageId = $packageId
    }
}

function Write-VortexDevelopmentBridgeJsonAtomic {
    param([string]$Path, [object]$Value)

    $directory = Split-Path -Parent $Path
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $temporary = Join-Path $directory ([System.IO.Path]::GetFileName($Path) + '.' + [guid]::NewGuid().ToString('N') + '.tmp')
    try {
        $Value | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $temporary -Encoding UTF8
        Move-Item -LiteralPath $temporary -Destination $Path -Force
    }
    finally {
        if (Test-Path -LiteralPath $temporary) {
            Remove-Item -LiteralPath $temporary -Force
        }
    }
}

function Get-VortexDevelopmentBridgeStageReceiptPath {
    param([string]$RepoRoot, [string]$PackageId, [string]$Version, [string]$BuildId)
    return Join-Path $RepoRoot ".vdb\stage-receipts\$PackageId\$Version-$BuildId.json"
}

function Find-VortexDevelopmentBridgeStageReceipt {
    param([string]$RepoRoot, [string]$PackageId, [string]$Version, [string]$ArchiveSha256)

    $matchesByBuild = @{}
    $roots = @(
        (Join-Path $RepoRoot ".vdb\stage-receipts\$PackageId"),
        (Join-Path $RepoRoot ".codex-temp\vdb-stage-receipts\$PackageId")
    )
    foreach ($root in $roots) {
        if (-not (Test-Path -LiteralPath $root -PathType Container)) {
            continue
        }
        foreach ($file in @(Get-ChildItem -LiteralPath $root -File -Filter "$Version-*.json")) {
            try {
                $receipt = [System.IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json
                if ([string]$receipt.archiveSha256 -eq $ArchiveSha256 -and
                    [string]$receipt.packageId -eq $PackageId -and
                    [string]$receipt.version -eq $Version -and
                    -not $matchesByBuild.ContainsKey([string]$receipt.buildId)) {
                    $matchesByBuild[[string]$receipt.buildId] = $receipt
                }
            }
            catch {
            }
        }
    }
    $matches = @($matchesByBuild.Values)
    if ($matches.Count -gt 1) {
        throw "Multiple Vortex Development Bridge stage receipts match '$PackageId' $Version and the exact archive."
    }
    return $(if ($matches.Count -eq 1) { $matches[0] } else { $null })
}

function Queue-VortexDevelopmentBridgePromotion {
    param(
        [string]$RepoRoot,
        [object]$Manifest,
        [object]$Receipt,
        [string]$ArchivePath,
        [string]$BridgeRoot = '',
        [ValidateRange(0, 60)][int]$StageAcknowledgementWaitSeconds = 0
    )

    $package = Get-VortexDevelopmentBridgePackage -RepoRoot $RepoRoot -Manifest $Manifest
    $archive = Get-Item -LiteralPath ([System.IO.Path]::GetFullPath($ArchivePath))
    $archiveSha256 = (Get-FileHash -LiteralPath $archive.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($archiveSha256 -ne [string]$Receipt.archive.sha256) {
        throw 'Published archive SHA-256 does not match the immutable Grailwright receipt.'
    }
    if ([string]::IsNullOrWhiteSpace([string]$Receipt.nexus.vortexFileId)) {
        return [pscustomobject]@{ Status = 'pending-vortex-file-id'; RequestId = ''; RequestPath = ''; BuildId = '' }
    }
    $stageReceipt = Find-VortexDevelopmentBridgeStageReceipt -RepoRoot $RepoRoot -PackageId $package.PackageId -Version ([string]$Receipt.version) -ArchiveSha256 $archiveSha256
    if ($null -eq $stageReceipt) {
        return [pscustomobject]@{ Status = 'not-staged'; RequestId = ''; RequestPath = ''; BuildId = '' }
    }
    $finishReceipt = ($stageReceipt.PSObject.Properties.Name -contains 'schemaVersion') -and [int]$stageReceipt.schemaVersion -in @(2, 3)
    $stageCompleted = if ($finishReceipt) {
        ($stageReceipt.PSObject.Properties.Name -contains 'staging') -and [string]$stageReceipt.staging -eq 'completed'
    } else { [string]$stageReceipt.status -eq 'completed' }
    if (-not $stageCompleted) {
        if ([string]::IsNullOrWhiteSpace([string]$stageReceipt.requestId)) {
            return [pscustomobject]@{ Status = 'pending-stage'; RequestId = ''; RequestPath = ''; BuildId = [string]$stageReceipt.buildId }
        }
        $stageResult = Invoke-VortexDevelopmentBridge `
            -RepoRoot $RepoRoot `
            -BridgeRoot $BridgeRoot `
            -AcceptedExitCodes @(0, 1, 2, 3) `
            -Arguments @('wait', '--request', [string]$stageReceipt.requestId, '--seconds', [string]$StageAcknowledgementWaitSeconds)
        $stageStatus = [string]$stageResult.Result.status
        $finishResult = if ($stageResult.Result.PSObject.Properties.Name -contains 'result') { $stageResult.Result.result } else { $null }
        $finishBuilds = if ($null -ne $finishResult -and $finishResult.PSObject.Properties.Name -contains 'builds') { @($finishResult.builds) } else { @() }
        $finishBuild = @($finishBuilds | Where-Object { [string]$_.packageId -eq $package.PackageId -and [string]$_.buildId -eq [string]$stageReceipt.buildId }) | Select-Object -First 1
        $stageCompleted = if ($finishReceipt) {
            $null -ne $finishBuild -and ($finishBuild.PSObject.Properties.Name -contains 'staging') -and [string]$finishBuild.staging -eq 'completed'
        } else { $stageStatus -eq 'completed' }
        if (-not $stageCompleted) {
            if ($stageStatus -in @('failed', 'expired', 'interrupted', 'cancelled', 'superseded', 'completed')) {
                throw "Vortex Development Bridge stage was not verified for this package (finish status: $stageStatus). Inspect the exact build before promotion."
            }
            return [pscustomobject]@{ Status = 'pending-stage'; RequestId = [string]$stageReceipt.requestId; RequestPath = ''; BuildId = [string]$stageReceipt.buildId }
        }
        $stageReceipt | Add-Member -NotePropertyName staging -NotePropertyValue 'completed' -Force
        if (-not $finishReceipt) { $stageReceipt.status = 'completed' }
        Write-VortexDevelopmentBridgeJsonAtomic `
            -Path (Get-VortexDevelopmentBridgeStageReceiptPath -RepoRoot $RepoRoot -PackageId $package.PackageId -Version ([string]$Receipt.version) -BuildId ([string]$stageReceipt.buildId)) `
            -Value $stageReceipt
    }

    Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $BridgeRoot -Arguments @('register', '--config', $package.ConfigPath) | Out-Null
    $runRoot = Join-Path $RepoRoot ('.codex-temp\vdb-promotion-requests\' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $runRoot -Force | Out-Null
    $releasePath = Join-Path $runRoot 'release.json'
    Write-VortexDevelopmentBridgeJsonAtomic -Path $releasePath -Value ([pscustomobject]@{
        archive = $archive.FullName
        sha256 = $archiveSha256
        md5 = [string]$Receipt.archive.md5
        size = [int64]$Receipt.archive.sizeBytes
        version = [string]$Receipt.version
        versionId = [string]$Receipt.nexus.v3VersionId
        gameDomain = [string]$Receipt.nexus.gameDomain
        gameScopedModId = [string]$Receipt.nexus.gameScopedModId
        groupId = [string]$Receipt.nexus.fileGroupId
        gameScopedFileId = [string]$Receipt.nexus.vortexFileId
    })
    $queued = Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $BridgeRoot -Arguments @(
        'promote', '--project', 'grailwright', '--package', $package.PackageId,
        '--build', [string]$stageReceipt.buildId, '--receipt', $releasePath)
    return [pscustomobject]@{
        Status = [string]$queued.Result.status
        RequestId = [string]$queued.Result.id
        RequestPath = $releasePath
        BuildId = [string]$stageReceipt.buildId
    }
}
