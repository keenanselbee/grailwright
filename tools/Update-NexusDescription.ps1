[CmdletBinding(DefaultParameterSetName = "Update")]
param(
    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [string]$Mod = "",

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [string]$ModRoot = "",

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [string]$NexusUrl = "",

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [string]$ProfileRoot = "",

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [ValidateSet("Chrome")]
    [string]$Browser = "Chrome",

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [int]$RemoteDebuggingPort = 9334,

    [Parameter(ParameterSetName = "Login")]
    [switch]$LoginOnly,

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Revert")]
    [switch]$Save,

    [Parameter(ParameterSetName = "Update")]
    [switch]$UseTestContent,

    [Parameter(ParameterSetName = "Update")]
    [switch]$ForceSave,

    [Parameter(ParameterSetName = "Update")]
    [string]$ShortDescription = "",

    [Parameter(ParameterSetName = "Update")]
    [string]$FullDescriptionPath = "",

    [Parameter(ParameterSetName = "Revert")]
    [string]$BackupPath = "",

    [Parameter(ParameterSetName = "Revert")]
    [switch]$RevertLatest,

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [switch]$KeepOpen,

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [int]$TimeoutSeconds = 180,

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [int]$LockWaitSeconds = 0,

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [int]$LockStaleAfterMinutes = 720,

    [Parameter(ParameterSetName = "Update")]
    [Parameter(ParameterSetName = "Login")]
    [Parameter(ParameterSetName = "Revert")]
    [switch]$ForceStaleLock
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$RequestRoot = Join-Path $RepoRoot ".codex-temp\nexus-description-requests"
$BackupRoot = Join-Path $RepoRoot ".codex-temp\nexus-description-backups"
$LockScript = Join-Path $PSScriptRoot "Lock-Operation.ps1"
if (-not (Test-Path -LiteralPath $LockScript -PathType Leaf)) {
    throw "Missing lock helper: $LockScript"
}

. $LockScript
. (Join-Path $PSScriptRoot "NexusAutomation.ps1")

function Test-JsonProperty {
    param(
        [object]$Object,
        [string]$Name
    )

    return $Object -ne $null -and $Object.PSObject.Properties.Name -contains $Name
}

function Resolve-ModRoot {
    param(
        [string]$RequestedMod,
        [string]$RequestedModRoot
    )

    if (-not [string]::IsNullOrWhiteSpace($RequestedModRoot)) {
        $resolved = [System.IO.Path]::GetFullPath($RequestedModRoot)
        if (-not (Test-Path -LiteralPath (Join-Path $resolved "mod.json") -PathType Leaf)) {
            throw "Missing mod.json under ModRoot: $resolved"
        }

        return $resolved
    }

    if ([string]::IsNullOrWhiteSpace($RequestedMod)) {
        throw "Pass -Mod or -ModRoot."
    }

    $matches = New-Object "System.Collections.Generic.List[string]"
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $RepoRoot "mods") -Recurse -File -Filter "mod.json") {
        $root = Split-Path -Parent $file.FullName
        $manifest = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
        $names = @(
            $manifest.id,
            $manifest.displayName,
            $manifest.packageName,
            (Split-Path -Leaf $root)
        ) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

        if ($names | Where-Object { $_ -ieq $RequestedMod }) {
            $matches.Add($root)
        }
    }

    if ($matches.Count -eq 0) {
        throw "Could not find mod manifest matching '$RequestedMod'."
    }

    if ($matches.Count -gt 1) {
        throw "Multiple mod manifests match '$RequestedMod': $($matches -join ', ')"
    }

    return [System.IO.Path]::GetFullPath($matches[0])
}

function Read-LocalApiSettings {
    param([string]$Root)

    $path = Join-Path $Root "API.txt"
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        return [pscustomobject]@{}
    }

    $settings = @{}
    foreach ($line in Get-Content -LiteralPath $path) {
        $trimmed = $line.Trim()
        if ([string]::IsNullOrWhiteSpace($trimmed) -or $trimmed.StartsWith("#")) {
            continue
        }

        $separator = $trimmed.IndexOf("=")
        if ($separator -lt 1) {
            continue
        }

        $key = $trimmed.Substring(0, $separator).Trim()
        $value = $trimmed.Substring($separator + 1).Trim()
        if (-not [string]::IsNullOrWhiteSpace($key)) {
            $settings[$key] = $value
        }
    }

    foreach ($secretName in @("apiKey", "apikey", "token", "secret", "bearerToken", "password", "nexusApiKey")) {
        if ($settings.ContainsKey($secretName)) {
            throw "Refusing to read Nexus secret '$secretName' from $path. Store secrets in NEXUS_API_KEY only."
        }
    }

    return [pscustomobject]$settings
}

function Read-ModManifest {
    param([string]$Root)

    $path = Join-Path $Root "mod.json"
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Missing mod manifest: $path"
    }

    return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
}

function Get-NexusUrl {
    param(
        [string]$RequestedUrl,
        [object]$ApiSettings,
        [object]$Manifest
    )

    if (-not [string]::IsNullOrWhiteSpace($RequestedUrl)) {
        return $RequestedUrl
    }

    foreach ($name in @("NexusUrl", "nexusUrl", "url", "Url")) {
        if (Test-JsonProperty -Object $ApiSettings -Name $name -and -not [string]::IsNullOrWhiteSpace([string]$ApiSettings.$name)) {
            return [string]$ApiSettings.$name
        }
    }

    if (Test-JsonProperty -Object $Manifest -Name "nexus") {
        foreach ($name in @("NexusUrl", "nexusUrl", "url", "Url")) {
            if (Test-JsonProperty -Object $Manifest.nexus -Name $name -and -not [string]::IsNullOrWhiteSpace([string]$Manifest.nexus.$name)) {
                return [string]$Manifest.nexus.$name
            }
        }
    }

    throw "Could not resolve NexusUrl. Pass -NexusUrl or add NexusUrl to API.txt."
}

function Resolve-DescriptionPath {
    param([string]$Root, [string]$FileName)
    $current = [System.IO.Path]::GetFullPath($Root)
    $modsRoot = [System.IO.Path]::GetFullPath((Join-Path $RepoRoot 'mods')).TrimEnd('\')
    while ($current) {
        $candidate = Join-Path $current $FileName
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
        if ($current -eq $modsRoot) { break }
        $parent = Split-Path -Parent $current
        if (-not $parent.StartsWith($modsRoot + '\', [System.StringComparison]::OrdinalIgnoreCase) -and $parent -ne $modsRoot) { break }
        $current = $parent
    }
    throw "Missing Nexus description file: $FileName for $Root"
}

function Get-MetadataText {
    param(
        [string]$Root,
        [string]$FileName,
        [int]$MaximumLength = 0
    )

    $path = Join-Path $Root $FileName
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Missing Nexus metadata file: $path"
    }

    $text = ([System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)).Trim()
    if ($MaximumLength -gt 0 -and $text.Length -gt $MaximumLength) {
        throw "$FileName is $($text.Length) characters, over limit $MaximumLength`: $path"
    }

    return $text
}

function Get-LatestBackupPath {
    param(
        [string]$Root,
        [string]$PackageName
    )

    $path = Join-Path $Root $PackageName
    if (-not (Test-Path -LiteralPath $path -PathType Container)) {
        throw "No backup directory exists for ${PackageName}: $path"
    }

    $backup = Get-ChildItem -LiteralPath $path -File -Filter "*.json" |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1

    if ($backup -eq $null) {
        throw "No backup JSON files found under $path"
    }

    return $backup.FullName
}

$resolvedModRoot = Resolve-ModRoot -RequestedMod $Mod -RequestedModRoot $ModRoot
$nexusLockModName = if ([string]::IsNullOrWhiteSpace($Mod)) { Split-Path -Leaf $resolvedModRoot } else { $Mod }
$nexusLock = Enter-GrailwrightLock -Name "nexus" -Action "update-nexus-description" -Mod $nexusLockModName -RepoRoot $RepoRoot -TimeoutSeconds $LockWaitSeconds -StaleAfterMinutes $LockStaleAfterMinutes -ForceStaleLock:$ForceStaleLock

try {
$sourceHashes = @{}
foreach ($name in @('mod.json', 'API.txt')) {
    $inputPath = Join-Path $resolvedModRoot $name
    if (Test-Path -LiteralPath $inputPath -PathType Leaf) { $sourceHashes[$inputPath] = (Get-FileHash -LiteralPath $inputPath -Algorithm SHA256).Hash.ToLowerInvariant() }
}
$manifest = Read-ModManifest -Root $resolvedModRoot
$apiSettings = Read-LocalApiSettings -Root $resolvedModRoot
$resolvedNexusUrl = Get-NexusUrl -RequestedUrl $NexusUrl -ApiSettings $apiSettings -Manifest $manifest

if ([string]::IsNullOrWhiteSpace($ProfileRoot)) {
    $ProfileRoot = Join-Path $RepoRoot ".codex-temp\nexus-browser-profile-chrome"
}

if (-not (Test-Path -LiteralPath $RequestRoot -PathType Container)) {
    New-Item -ItemType Directory -Path $RequestRoot | Out-Null
}

if (-not (Test-Path -LiteralPath $BackupRoot -PathType Container)) {
    New-Item -ItemType Directory -Path $BackupRoot | Out-Null
}

$timestamp = (Get-Date -Format "yyyyMMdd-HHmmss") + "-" + [guid]::NewGuid().ToString("N")
$packageName = if (Test-JsonProperty -Object $manifest -Name "packageName" -and -not [string]::IsNullOrWhiteSpace([string]$manifest.packageName)) {
    [string]$manifest.packageName
}
else {
    Split-Path -Leaf $resolvedModRoot
}

$action = "review"
$desiredShort = ""
$desiredFull = ""
$restoreBackupPath = ""

if ($LoginOnly) {
    $action = "login"
}
elseif ($RevertLatest -or -not [string]::IsNullOrWhiteSpace($BackupPath)) {
    $action = if ($Save) { "revert-save" } else { "revert-review" }
    if ([string]::IsNullOrWhiteSpace($BackupPath)) {
        $restoreBackupPath = Get-LatestBackupPath -Root $BackupRoot -PackageName $packageName
    }
    else {
        $restoreBackupPath = [System.IO.Path]::GetFullPath($BackupPath)
    }

    if (-not (Test-Path -LiteralPath $restoreBackupPath -PathType Leaf)) {
        throw "BackupPath not found: $restoreBackupPath"
    }
    $sourceHashes[$restoreBackupPath] = (Get-FileHash -LiteralPath $restoreBackupPath -Algorithm SHA256).Hash.ToLowerInvariant()
}
else {
    $action = if ($Save) { "save" } else { "review" }

    if ($UseTestContent) {
        $stamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss zzz"
        $desiredShort = "TEST ONLY - Nexus description updater verification $stamp"
        $desiredFull = @"
[center][color=#C94A4A][size=6]TEST ONLY[/size][/color]
[i]Nexus description updater verification.[/i][/center]

[line]

This temporary description was written by the Grailwright Nexus description updater at $stamp.

It is safe to revert using the backup JSON path printed by the tool.
"@.Trim()
    }
    else {
        $desiredShort = if ([string]::IsNullOrWhiteSpace($ShortDescription)) {
            $shortPath = Resolve-DescriptionPath -Root $resolvedModRoot -FileName 'nexus-short-desc.txt'
            $sourceHashes[$shortPath] = (Get-FileHash -LiteralPath $shortPath -Algorithm SHA256).Hash.ToLowerInvariant()
            Get-MetadataText -Root (Split-Path -Parent $shortPath) -FileName "nexus-short-desc.txt" -MaximumLength 350
        }
        else {
            $ShortDescription.Trim()
        }

        if ($desiredShort.Length -gt 350) {
            throw "ShortDescription is $($desiredShort.Length) characters, over Nexus limit 350."
        }

        $fullPath = if ([string]::IsNullOrWhiteSpace($FullDescriptionPath)) {
            Resolve-DescriptionPath -Root $resolvedModRoot -FileName "nexus-full-desc.txt"
        }
        else {
            [System.IO.Path]::GetFullPath($FullDescriptionPath)
        }

        if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
            throw "FullDescriptionPath not found: $fullPath"
        }

        $sourceHashes[$fullPath] = (Get-FileHash -LiteralPath $fullPath -Algorithm SHA256).Hash.ToLowerInvariant()
        $desiredFull = ([System.IO.File]::ReadAllText($fullPath, [System.Text.Encoding]::UTF8)).Trim()
    }
}

$request = [pscustomobject]@{
    schemaVersion = 1
    sourceHashes = $sourceHashes
    lockWaitSeconds = $LockWaitSeconds
    forceStaleLock = [bool]$ForceStaleLock
    action = $action
    repoRoot = $RepoRoot
    modRoot = $resolvedModRoot
    packageName = $packageName
    displayName = [string]$manifest.displayName
    nexusUrl = $resolvedNexusUrl
    profileRoot = [System.IO.Path]::GetFullPath($ProfileRoot)
    backupRoot = [System.IO.Path]::GetFullPath($BackupRoot)
    browser = $Browser
    remoteDebuggingPort = $RemoteDebuggingPort
    desiredShortDescription = $desiredShort
    desiredFullDescription = $desiredFull
    forceSave = [bool]$ForceSave
    restoreBackupPath = $restoreBackupPath
    keepOpen = [bool]$KeepOpen
    timeoutSeconds = $TimeoutSeconds
    requestedAt = (Get-Date).ToString("o")
}

$requestPath = Join-Path $RequestRoot ("nexus-description-request-{0}.json" -f $timestamp)
$resultPath = Join-Path $RequestRoot ("nexus-description-result-{0}.json" -f $timestamp)
$request | Add-Member -NotePropertyName resultPath -NotePropertyValue $resultPath
$request | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $requestPath -Encoding UTF8

$sharedResult = Invoke-NexusAutomation -RepoRoot $RepoRoot -Command 'descriptions' -RequestPath $requestPath
    if (-not $LoginOnly) {
        . (Join-Path $PSScriptRoot "NexusLiveState.ps1")
        $result = Read-NexusDescriptionResult -ResultPath $resultPath -ExpectedStatuses @('reviewed', 'already-current', 'saved-and-verified')
        $source = if ($result.status -eq 'saved-and-verified') { 'nexus-browser-save-verified' } else { 'nexus-browser-review' }
        $observedAt = (Get-Date).ToUniversalTime().ToString('o')
        try {
            Set-NexusLivePageSurfaces -RepoRoot $RepoRoot -NexusUrl $resolvedNexusUrl -Updates @(
                [pscustomobject]@{ Surface='shortDescription'; Content=$result.observedShortDescription; ObservedAt=$observedAt; Source=$source; Status='verified-read' },
                [pscustomobject]@{ Surface='fullDescription'; Content=$result.observedFullDescription; ObservedAt=$observedAt; Source=$source; Status='verified-read' }
            )
        }
        catch {
            $operationKind = if ($result.status -eq 'saved-and-verified') { 'save' } else { 'read' }
            throw "Nexus description $operationKind completed and was verified remotely, but writing the local live-state snapshot failed: $($_.Exception.Message). Do not retry a remote save; refresh the local state separately."
        }
    }
    $sharedResult
} finally {
    Exit-GrailwrightLock -Lock $nexusLock
}
