Set-StrictMode -Version Latest

function Get-VortexArchivePayloadHash {
    param(
        [Parameter(Mandatory = $true)][string]$ArchivePath,
        [string]$PackageName = ''
    )

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($ArchivePath)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $files = New-Object 'System.Collections.Generic.SortedDictionary[string,string]' ([StringComparer]::Ordinal)
        $names = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
        foreach ($entry in $archive.Entries) {
            $name = $entry.FullName.Replace('\', '/')
            if ($name.EndsWith('/')) { continue }
            if (-not [string]::IsNullOrEmpty($PackageName) -and
                -not $name.StartsWith($PackageName + '/', [StringComparison]::Ordinal)) {
                throw "Package entry is outside the required '$PackageName' folder: $name"
            }
            if ($name.StartsWith('/') -or $name.Contains(':') -or
                @($name.Split('/') | Where-Object { $_ -in @('', '.', '..') }).Count -gt 0 -or
                -not $names.Add($name)) {
                throw "Unsafe or duplicate package entry: $name"
            }
            $stream = $entry.Open()
            try {
                $files.Add($name, [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-', '').ToLowerInvariant())
            } finally { $stream.Dispose() }
        }
        if ($files.Count -eq 0) { throw 'Cannot stage an empty package.' }
        $inventory = New-Object System.Text.StringBuilder
        foreach ($file in $files.GetEnumerator()) {
            [void]$inventory.Append($file.Key.Length).Append(':').Append($file.Key).Append(':').Append($file.Value).Append("`n")
        }
        return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($inventory.ToString()))).Replace('-', '').ToLowerInvariant()
    } finally {
        $sha.Dispose()
        $archive.Dispose()
    }
}

function Resolve-VortexRecordedArchive {
    param(
        [Parameter(Mandatory = $true)][string]$RepoRoot,
        [Parameter(Mandatory = $true)][string]$PackageId,
        [Parameter(Mandatory = $true)][string]$Version,
        [Parameter(Mandatory = $true)][string]$ArchivePath,
        [Parameter(Mandatory = $true)][string]$ArchiveSha256,
        [switch]$RequireRetained,
        [switch]$AllowUnavailable
    )

    if ($PackageId -notmatch '^[a-z0-9_-]+$' -or $Version -notmatch '^\d+\.\d\.\d$' -or
        $ArchiveSha256 -notmatch '^[a-fA-F0-9]{64}$' -or
        -not [IO.Path]::IsPathRooted($ArchivePath) -or
        $ArchivePath -match '(^|[\\/])\.{1,2}([\\/]|$)') {
        throw 'Invalid recorded staged archive identity or path.'
    }
    $recorded = [IO.Path]::GetFullPath($ArchivePath)
    $retainedRoot = [IO.Path]::GetFullPath((Join-Path $RepoRoot ".vdb\release-archives\$PackageId\$Version")).TrimEnd('\') + '\'
    $filename = [IO.Path]::GetFileName($recorded)
    if ([string]::IsNullOrWhiteSpace($filename) -or $filename.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0) {
        throw 'Invalid recorded staged archive filename.'
    }
    $candidate = $recorded
    # A moved checkout changes only the root before this exact retained identity.
    # Never search by filename or update the historical record to accept new bytes.
    $suffix = "\.vdb\release-archives\$PackageId\$Version\$filename"
    $isRetained = $recorded.EndsWith($suffix, [StringComparison]::OrdinalIgnoreCase)
    if (-not $isRetained -and ($RequireRetained -or
        $recorded.IndexOf('\.vdb\release-archives\', [StringComparison]::OrdinalIgnoreCase) -ge 0)) {
        throw "The retained staged archive is outside this repository for $PackageId $Version."
    }
    if (-not (Test-Path -LiteralPath $recorded) -and $isRetained) {
        $candidate = Join-Path $retainedRoot $filename
    }
    if (($RequireRetained -or $isRetained) -and
        -not $candidate.Equals((Join-Path $retainedRoot $filename), [StringComparison]::OrdinalIgnoreCase)) {
        throw "The retained staged archive is outside this repository for $PackageId $Version."
    }
    $ancestor = $candidate
    while (-not [string]::IsNullOrEmpty($ancestor)) {
        $item = Get-Item -LiteralPath $ancestor -Force -ErrorAction SilentlyContinue
        if ($null -ne $item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Recorded staged archive paths cannot contain reparse points: $ancestor"
        }
        $ancestor = [IO.Path]::GetDirectoryName($ancestor)
    }
    if (-not (Test-Path -LiteralPath $candidate -PathType Leaf) -or
        (Get-FileHash -LiteralPath $candidate -Algorithm SHA256).Hash -ne $ArchiveSha256) {
        if ($AllowUnavailable) { return $null }
        throw "The retained staged archive is missing or changed for $PackageId $Version. Restore the exact archive or use a new version."
    }
    return $candidate
}

# The staging caller holds the package's stage lock across reservation and queueing.
# ReadOnly validates publication against an existing reservation without creating one.
function Resolve-VortexStageArchive {
    param(
        [Parameter(Mandatory = $true)][string]$RepoRoot,
        [Parameter(Mandatory = $true)][string]$PackageId,
        [Parameter(Mandatory = $true)][string]$Version,
        [Parameter(Mandatory = $true)][string]$ArchivePath,
        [string]$PackageName = '',
        [switch]$ReadOnly
    )

    if ($PackageId -notmatch '^[a-z0-9_-]+$' -or $Version -notmatch '^\d+\.\d\.\d$') {
        throw 'Invalid staged package/version identity.'
    }
    $ArchivePath = [IO.Path]::GetFullPath($ArchivePath)
    $recordPath = Join-Path $RepoRoot ".vdb\staged-versions\$PackageId\$Version.json"
    $receiptRoots = @(
        (Join-Path $RepoRoot ".vdb\stage-receipts\$PackageId"),
        (Join-Path $RepoRoot ".codex-temp\vdb-stage-receipts\$PackageId")
    )
    if ($ReadOnly -and -not (Test-Path -LiteralPath $recordPath -PathType Leaf)) {
        $hasPreviousStage = $false
        foreach ($receiptRoot in $receiptRoots) {
            if ((Test-Path -LiteralPath $receiptRoot -PathType Container) -and
                @(Get-ChildItem -LiteralPath $receiptRoot -Filter "$Version-*.json" -File).Count -gt 0) {
                $hasPreviousStage = $true
            }
        }
        if (-not $hasPreviousStage) { return $ArchivePath }
    }
    $payloadHash = Get-VortexArchivePayloadHash -ArchivePath $ArchivePath -PackageName $PackageName
    $archiveHash = (Get-FileHash -LiteralPath $ArchivePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $selectedArchive = $ArchivePath
    if (Test-Path -LiteralPath $recordPath -PathType Leaf) {
        $record = [IO.File]::ReadAllText($recordPath) | ConvertFrom-Json
        if ($record.schemaVersion -ne 1 -or $record.packageId -ne $PackageId -or $record.version -ne $Version) {
            throw "Invalid staged-version record: $recordPath"
        }
        if ($record.payloadSha256 -ne $payloadHash) {
            throw "$PackageId $Version is already reserved for different staged contents. Bump the mod version before staging or publishing this package."
        }
        $selectedArchive = Resolve-VortexRecordedArchive -RepoRoot $RepoRoot -PackageId $PackageId -Version $Version `
            -ArchivePath ([string]$record.archivePath) -ArchiveSha256 ([string]$record.archiveSha256) -RequireRetained
        return $selectedArchive
    }

    # Existing receipts predate reservations. Accept a known payload only; never
    # infer its contents from a path that has since been overwritten by a build.
    $previous = @()
    foreach ($receiptRoot in $receiptRoots) {
        if (Test-Path -LiteralPath $receiptRoot -PathType Container) {
            foreach ($file in Get-ChildItem -LiteralPath $receiptRoot -Filter "$Version-*.json" -File) {
                $receipt = [IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json
                if ($receipt.packageId -ne $PackageId -or $receipt.version -ne $Version -or
                    [string]::IsNullOrWhiteSpace([string]$receipt.archiveSha256)) {
                    throw "Invalid legacy stage receipt: $($file.FullName)"
                }
                $previous += $receipt
            }
        }
    }
    if ($previous.Count -gt 0) {
        $matched = $false
        foreach ($receipt in $previous) {
            if ($receipt.archiveSha256 -eq $archiveHash) { $matched = $true; break }
            if (-not [string]::IsNullOrWhiteSpace([string]$receipt.archivePath)) {
                $previousArchive = Resolve-VortexRecordedArchive -RepoRoot $RepoRoot -PackageId $PackageId -Version $Version `
                    -ArchivePath ([string]$receipt.archivePath) -ArchiveSha256 ([string]$receipt.archiveSha256) -AllowUnavailable
                if ($null -ne $previousArchive -and (Get-VortexArchivePayloadHash -ArchivePath $previousArchive) -eq $payloadHash) {
                    $selectedArchive = $previousArchive
                    $matched = $true
                    break
                }
            }
        }
        if (-not $matched) {
            throw "$PackageId $Version was already staged. These contents do not match a verifiable prior package. Bump the mod version."
        }
    }
    if ($ReadOnly) { return $selectedArchive }

    $retainedRoot = Join-Path $RepoRoot ".vdb\release-archives\$PackageId\$Version"
    New-Item -ItemType Directory -Path $retainedRoot -Force | Out-Null
    $retainedArchive = Join-Path $retainedRoot ([IO.Path]::GetFileName($selectedArchive))
    $selectedHash = (Get-FileHash -LiteralPath $selectedArchive -Algorithm SHA256).Hash.ToLowerInvariant()
    if (Test-Path -LiteralPath $retainedArchive) {
        if ((Get-FileHash -LiteralPath $retainedArchive -Algorithm SHA256).Hash -ne $selectedHash) {
            throw "A different archive already occupies the reserved path for $PackageId $Version. Bump the mod version."
        }
    } else {
        $temporaryArchive = Join-Path $retainedRoot ([guid]::NewGuid().ToString('N') + '.tmp.zip')
        try {
            Copy-Item -LiteralPath $selectedArchive -Destination $temporaryArchive
            if ((Get-FileHash -LiteralPath $temporaryArchive -Algorithm SHA256).Hash -ne $selectedHash -or
                (Get-VortexArchivePayloadHash -ArchivePath $temporaryArchive -PackageName $PackageName) -ne $payloadHash) {
                throw 'Package contents changed while reserving the staged archive. No stage request was queued.'
            }
            Move-Item -LiteralPath $temporaryArchive -Destination $retainedArchive
        } finally {
            if (Test-Path -LiteralPath $temporaryArchive) { Remove-Item -LiteralPath $temporaryArchive }
        }
    }
    if ((Get-VortexArchivePayloadHash -ArchivePath $retainedArchive -PackageName $PackageName) -ne $payloadHash) {
        throw 'Retained package contents do not match the staged-version reservation.'
    }
    Write-VortexDevelopmentBridgeJsonAtomic -Path $recordPath -Value ([pscustomobject]@{
        schemaVersion = 1
        packageId = $PackageId
        version = $Version
        payloadSha256 = $payloadHash
        archiveSha256 = $selectedHash
        archivePath = [IO.Path]::GetFullPath($retainedArchive)
    })
    return [IO.Path]::GetFullPath($retainedArchive)
}
