Set-StrictMode -Version Latest

function Get-VortexFinishValue {
    param([object]$Object, [string]$Name)
    if ($null -ne $Object -and $Object.PSObject.Properties.Name -contains $Name) { return $Object.$Name }
    return $null
}

function Get-VortexFinishProfiles {
    param([object]$Result)
    return @((Get-VortexFinishValue $Result 'profiles') | Where-Object { $null -ne $_ })
}

function Test-VortexFinishFreshSnapshot {
    param([object]$Snapshot)
    $text = [string](Get-VortexFinishValue $Snapshot 'observedAt')
    if ([string]::IsNullOrWhiteSpace($text)) { return $false }
    try {
        $age = (Get-Date).ToUniversalTime() - ([datetime]::Parse($text)).ToUniversalTime()
        return $age.TotalSeconds -ge 0 -and $age.TotalSeconds -le 20
    } catch { return $false }
}

function Get-VortexFinishCapabilities {
    param([string]$RepoRoot, [string]$BridgeRoot = '')

    $doctor = Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $BridgeRoot -Arguments @('doctor')
    $result = $doctor.Result
    $clientCapabilities = @()
    if ($result.PSObject.Properties.Name -contains 'clientCapabilities') { $clientCapabilities += @($result.clientCapabilities) }
    if ($result.PSObject.Properties.Name -contains 'capabilities') { $clientCapabilities += @($result.capabilities) }
    if ([int](Get-VortexFinishValue $result 'protocolVersion') -ne 3 -or $clientCapabilities -notcontains 'profile-finish-v3') {
        throw 'The configured Vortex Development Bridge client does not support profile-finish-v3. Build and configure the current VDB client before final staging.'
    }
    $snapshot = Get-VortexFinishValue $result 'vortex'
    if (Test-VortexFinishFreshSnapshot $snapshot) {
            $extensionCapabilities = @()
            if ($snapshot.PSObject.Properties.Name -contains 'capabilities') { $extensionCapabilities += @($snapshot.capabilities) }
            if ($result.PSObject.Properties.Name -contains 'extensionCapabilities') { $extensionCapabilities += @($result.extensionCapabilities) }
            if ($extensionCapabilities -notcontains 'profile-finish-v3') {
                throw 'Vortex is running an older Development Bridge extension. Install the current VDB extension before final staging; do not queue a profile-finish-v3 request for the old consumer.'
            }
    }
    return [pscustomobject]@{ ClientVersion = [string]$doctor.ClientVersion; Doctor = $result; Snapshot = $snapshot }
}

function New-VortexFinishStageReceipt {
    param([string]$RepoRoot, [object]$Item, [object]$Queued, [string]$ClientVersion, [string]$Status, [object]$Result, [string]$ProfileId, [switch]$StageOnly)

    $path = Get-VortexDevelopmentBridgeStageReceiptPath -RepoRoot $RepoRoot -PackageId $Item.Package.PackageId -Version $Item.Version -BuildId $Item.BuildId
    $build = @((Get-VortexFinishValue $Result 'builds') | Where-Object {
        $null -ne $_ -and [string](Get-VortexFinishValue $_ 'packageId') -eq $Item.Package.PackageId -and [string](Get-VortexFinishValue $_ 'buildId') -eq $Item.BuildId
    }) | Select-Object -First 1
    Write-VortexDevelopmentBridgeJsonAtomic -Path $path -Value ([pscustomobject]@{
        schemaVersion = 3; projectId = 'grailwright'; packageId = $Item.Package.PackageId; version = $Item.Version
        buildId = $Item.BuildId; requestId = [string]$Queued.Result.id; archivePath = $Item.ArchivePath
        archiveSha256 = $Item.ArchiveSha256; clientVersion = $ClientVersion; status = $Status
        profileScope = $(if ($StageOnly) { 'stage-only' } elseif ([string]::IsNullOrWhiteSpace($ProfileId)) { 'all' } else { 'profile' })
        profileId = $ProfileId
        profiles = @(Get-VortexFinishProfiles -Result $Result)
        staging = $(if ($null -ne $build -and [string](Get-VortexFinishValue $build 'staging') -eq 'completed') { 'completed' } else { 'pending' })
        activation = $(if ($null -ne $Result) { [string](Get-VortexFinishValue $Result 'activation') } else { 'pending' })
        deployment = $(if ($StageOnly) { 'not-requested' } elseif ($null -ne $Result) { [string](Get-VortexFinishValue $Result 'deployment') } else { 'pending' })
        recordedAt = (Get-Date).ToUniversalTime().ToString('o')
    })
    return $path
}

function Invoke-VortexFinishQueue {
    param(
        [string]$RepoRoot, [object[]]$Items, [string]$VortexProfileId = '', [switch]$StageOnly,
        [string]$BridgeRoot = '', [ValidateRange(0, 60)][int]$AcknowledgementWaitSeconds = 15
    )
    if ($Items.Count -eq 0) { throw 'Finish requires at least one prepared package.' }
    $capabilities = Get-VortexFinishCapabilities -RepoRoot $RepoRoot -BridgeRoot $BridgeRoot
    $profileId = if ($StageOnly) { '' } else { $VortexProfileId }
    $configPath = $Items[0].Package.ConfigPath
    Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $BridgeRoot -Arguments @('register', '--config', $configPath) | Out-Null
    $selectionPath = ''
    if ($Items.Count -eq 1) {
        $item = $Items[0]
        $args = @('finish', '--project', 'grailwright', '--package', $item.Package.PackageId, '--artifact', $item.ArtifactPath, '--version', $item.Version)
        if (-not [string]::IsNullOrWhiteSpace($profileId)) { $args += @('--profile', $profileId) }
        if ($StageOnly) { $args += '--stage-only' }
    } else {
        $selectionPath = Join-Path $RepoRoot ('.codex-temp\\vdb-finish-selections\\' + [guid]::NewGuid().ToString('N') + '.json')
        Write-VortexDevelopmentBridgeJsonAtomic -Path $selectionPath -Value @($Items | ForEach-Object { [pscustomobject]@{ packageId = $_.Package.PackageId; artifact = $_.ArtifactPath; version = $_.Version } })
        $args = @('finish-batch', '--project', 'grailwright', '--builds', $selectionPath)
        if (-not [string]::IsNullOrWhiteSpace($profileId)) { $args += @('--profile', $profileId) }
        if ($StageOnly) { $args += '--stage-only' }
    }
    $queued = Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $BridgeRoot -Arguments $args
    if (-not [string]::IsNullOrWhiteSpace($selectionPath) -and (Test-Path -LiteralPath $selectionPath)) {
        $selectionPrefix = [IO.Path]::GetFullPath((Join-Path $RepoRoot '.codex-temp\vdb-finish-selections')).TrimEnd('\') + '\'
        if ([IO.Path]::GetFullPath($selectionPath).StartsWith($selectionPrefix, [StringComparison]::OrdinalIgnoreCase)) { Remove-Item -LiteralPath $selectionPath -Force }
    }
    foreach ($item in $Items) {
        $match = @((Get-VortexFinishValue $queued.Result 'builds') | Where-Object { [string]$_.packageId -eq $item.Package.PackageId }) | Select-Object -First 1
        $item.BuildId = if ($null -ne $match) { [string]$match.buildId } else { [string](Get-VortexFinishValue $queued.Result 'buildId') }
        if ([string]::IsNullOrWhiteSpace($item.BuildId)) { throw "Vortex Development Bridge did not return a build identity for '$($item.Package.PackageId)'." }
        $item.StageReceiptPath = New-VortexFinishStageReceipt -RepoRoot $RepoRoot -Item $item -Queued $queued -ClientVersion $capabilities.ClientVersion -Status 'queued' -Result $null -ProfileId $profileId -StageOnly:$StageOnly
    }
    $waited = Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $BridgeRoot -AcceptedExitCodes @(0, 1, 2, 3) -Arguments @('wait', '--request', [string]$queued.Result.id, '--seconds', [string]$AcknowledgementWaitSeconds)
    $status = [string]$waited.Result.status
    $result = if ($waited.Result.PSObject.Properties.Name -contains 'result') { $waited.Result.result } else { $null }
    foreach ($item in $Items) {
        $item.StageReceiptPath = New-VortexFinishStageReceipt -RepoRoot $RepoRoot -Item $item -Queued $queued -ClientVersion $capabilities.ClientVersion -Status $status -Result $result -ProfileId $profileId -StageOnly:$StageOnly
    }
    if ($waited.ExitCode -eq 3) { throw 'Vortex finished deployment but live files differ from the staged payload. Inspect the recorded verification before recovery.' }
    if ($status -in @('failed', 'expired', 'interrupted', 'cancelled', 'superseded')) { throw "Vortex Development Bridge finish $status`: $(Get-VortexFinishValue $waited.Result 'error')" }
    return [pscustomobject]@{ Queued = $queued; Waited = $waited; Result = $result; Status = $status; ProfileId = $profileId; ProfileScope = $(if ($StageOnly) { 'stage-only' } elseif ([string]::IsNullOrWhiteSpace($profileId)) { 'all' } else { 'profile' }); Items = $Items }
}
