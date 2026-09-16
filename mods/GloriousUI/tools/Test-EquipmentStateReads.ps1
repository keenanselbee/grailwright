[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$sourcePath = Join-Path $modRoot "src\GloriousUI.cs"
$sourceHashBefore = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash
$source = Get-Content -LiteralPath $sourcePath -Raw
$scratchRoot = Join-Path $repoRoot (".codex-temp\equipment-state-reads-" + [guid]::NewGuid().ToString("N"))
$scratchParent = [IO.Path]::GetFullPath((Join-Path $repoRoot ".codex-temp")).TrimEnd('\') + '\'
$script:testCount = 0

function Assert-Test {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) { throw "Equipment state read test failed: $Message" }
    $script:testCount++
}

function Assert-Throws {
    param([type]$ExpectedType, [scriptblock]$Action, [string]$Message)
    try { & $Action }
    catch {
        $actual = $_.Exception
        while ($actual.InnerException -ne $null) { $actual = $actual.InnerException }
        Assert-Test ($ExpectedType.IsAssignableFrom($actual.GetType())) "$Message (got $($actual.GetType().FullName))"
        return
    }
    throw "Equipment state read test failed: $Message (no exception was thrown)"
}

function Test-ByteArrayEqual {
    param([byte[]]$Expected, [byte[]]$Actual)
    if ($null -eq $Expected -or $null -eq $Actual -or $Expected.Length -ne $Actual.Length) { return $false }
    for ($index = 0; $index -lt $Expected.Length; $index++) {
        if ($Expected[$index] -ne $Actual[$index]) { return $false }
    }
    return $true
}

function Get-BracedDeclaration {
    param([string]$Text, [string]$Signature)
    $start = $Text.IndexOf($Signature, [StringComparison]::Ordinal)
    $openBrace = $Text.IndexOf('{', $start)
    if ($start -lt 0 -or $openBrace -lt 0) { throw "Could not locate production declaration: $Signature" }
    $depth = 0
    for ($index = $openBrace; $index -lt $Text.Length; $index++) {
        if ($Text[$index] -eq '{') { $depth++ }
        elseif ($Text[$index] -eq '}') {
            $depth--
            if ($depth -eq 0) { return $Text.Substring($start, $index - $start + 1) }
        }
    }
    throw "Production declaration has no closing brace: $Signature"
}

$constantMatch = [regex]::Match($source, 'private const int MaximumEquipmentStateBytes\s*=\s*[^;]+;')
if (-not $constantMatch.Success) { throw "Could not locate MaximumEquipmentStateBytes." }
$constant = $constantMatch.Value -replace 'private const', 'public const'
$method = Get-BracedDeclaration -Text $source -Signature 'private static byte[] ReadEquipmentState('
$method = $method -replace 'private static byte\[\] ReadEquipmentState', 'public static byte[] ReadEquipmentState'

Add-Type -TypeDefinition @"
using System;
using System.IO;
namespace EquipmentStateReadTests {
    public static class ProductionReader {
        $constant
        $method
    }
    public sealed class ThrowOnReadStream : Stream {
        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return false; } }
        public override long Length { get { return 0; } }
        public override long Position { get { return 0; } set { throw new NotSupportedException(); } }
        public override void Flush() { }
        public override int Read(byte[] b, int o, int c) { throw new InvalidOperationException("Read must not occur."); }
        public override int ReadByte() { throw new InvalidOperationException("Read must not occur."); }
        public override long Seek(long o, SeekOrigin w) { throw new NotSupportedException(); }
        public override void SetLength(long v) { throw new NotSupportedException(); }
        public override void Write(byte[] b, int o, int c) { throw new NotSupportedException(); }
    }
}
"@ -Language CSharp

function Invoke-Reader {
    param([byte[]]$Data, [long]$Length)
    $stream = [IO.MemoryStream]::new($Data, $false)
    try { return ,([EquipmentStateReadTests.ProductionReader]::ReadEquipmentState($stream, $Length)) }
    finally { $stream.Dispose() }
}

function New-EquipmentStateZip {
    param([string]$Path, [byte[]]$Data)
    $archive = [IO.Compression.ZipFile]::Open($Path, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $stream = $archive.CreateEntry("GloriousEquipmentSlots.dat", [IO.Compression.CompressionLevel]::Optimal).Open()
        try { $stream.Write($Data, 0, $Data.Length) }
        finally { $stream.Dispose() }
    }
    finally { $archive.Dispose() }
}

function Read-EquipmentStateZip {
    param([string]$Path)
    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $entry = $archive.GetEntry("GloriousEquipmentSlots.dat")
        $stream = $entry.Open()
        try { return ,([EquipmentStateReadTests.ProductionReader]::ReadEquipmentState($stream, $entry.Length)) }
        finally { $stream.Dispose() }
    }
    finally { $archive.Dispose() }
}

function Read-EquipmentStateFile {
    param([string]$Path)
    $stream = [IO.File]::OpenRead($Path)
    try { return ,([EquipmentStateReadTests.ProductionReader]::ReadEquipmentState($stream, $stream.Length)) }
    finally { $stream.Dispose() }
}

$limit = [EquipmentStateReadTests.ProductionReader]::MaximumEquipmentStateBytes
Assert-Test ($limit -eq 1024 * 1024) "The production equipment-state cap must remain 1 MiB."
Assert-Test ($source.Contains('candidate = ReadEquipmentState(stream, entry.Length);') -and $source.Contains('using (FileStream stream = File.OpenRead(localPath))') -and $source.Contains('localData = ReadEquipmentState(stream, stream.Length);') -and $source.Contains('fallbackData.Length > MaximumEquipmentStateBytes')) "Archive, local, and opaque fallback inputs must use the size boundary."

try {
    New-Item -ItemType Directory -Path $scratchRoot | Out-Null
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $structured = [Text.Encoding]::UTF8.GetBytes("Format=3`nCurrentWeaponSlot=2`nW1.Main=0123456789abcdef0123456789abcdef`nQ1=0123456789abcdef0123456789abcdef`n")
    Assert-Test (Test-ByteArrayEqual $structured (Invoke-Reader $structured $structured.Length)) "A normal structured payload did not round-trip."
    Assert-Test ((Invoke-Reader ([byte[]]@()) 0).Length -eq 0) "A zero-length payload was not accepted as empty."

    $exact = New-Object byte[] $limit
    $exact[65536] = 99
    $exactResult = Invoke-Reader $exact $limit
    Assert-Test ($exactResult.Length -eq $limit -and $exactResult[65536] -eq 99) "An exact-limit payload was not read intact."

    $sentinel = [EquipmentStateReadTests.ThrowOnReadStream]::new()
    try {
        Assert-Throws ([IO.InvalidDataException]) { [EquipmentStateReadTests.ProductionReader]::ReadEquipmentState($sentinel, [long]$limit + 1) | Out-Null } "An over-limit declared size was not rejected before reading."
    }
    finally { $sentinel.Dispose() }
    Assert-Throws ([IO.EndOfStreamException]) { Invoke-Reader ([byte[]](1, 2, 3)) 4 | Out-Null } "A stream shorter than its declared size was not rejected."
    Assert-Throws ([IO.InvalidDataException]) { Invoke-Reader ([byte[]](1, 2, 3)) 2 | Out-Null } "A stream longer than its declared size was not rejected."

    $normalZip = Join-Path $scratchRoot "normal.zip"
    $oversizedZip = Join-Path $scratchRoot "oversized.zip"
    New-EquipmentStateZip $normalZip $structured
    New-EquipmentStateZip $oversizedZip (New-Object byte[] ($limit + 1))
    $normalZipHash = (Get-FileHash -LiteralPath $normalZip -Algorithm SHA256).Hash
    $oversizedZipHash = (Get-FileHash -LiteralPath $oversizedZip -Algorithm SHA256).Hash
    Assert-Test (Test-ByteArrayEqual $structured (Read-EquipmentStateZip $normalZip)) "A normal compressed ZIP entry was not read intact."
    Assert-Throws ([IO.InvalidDataException]) { Read-EquipmentStateZip $oversizedZip | Out-Null } "An oversized compressed ZIP entry was not rejected."

    $normalLocalPath = Join-Path $scratchRoot "normal.slots"
    $oversizedLocalPath = Join-Path $scratchRoot "oversized.slots"
    [IO.File]::WriteAllBytes($normalLocalPath, $structured)
    [IO.File]::WriteAllBytes($oversizedLocalPath, (New-Object byte[] ($limit + 1)))
    $normalLocalHash = (Get-FileHash -LiteralPath $normalLocalPath -Algorithm SHA256).Hash
    $oversizedLocalHash = (Get-FileHash -LiteralPath $oversizedLocalPath -Algorithm SHA256).Hash
    Assert-Test (Test-ByteArrayEqual $structured (Read-EquipmentStateFile $normalLocalPath)) "A normal local state file was not read intact."
    Assert-Throws ([IO.InvalidDataException]) { Read-EquipmentStateFile $oversizedLocalPath | Out-Null } "An oversized local state file was not rejected."
    Assert-Test (
        (Get-FileHash -LiteralPath $normalZip -Algorithm SHA256).Hash -eq $normalZipHash -and
        (Get-FileHash -LiteralPath $oversizedZip -Algorithm SHA256).Hash -eq $oversizedZipHash -and
        (Get-FileHash -LiteralPath $normalLocalPath -Algorithm SHA256).Hash -eq $normalLocalHash -and
        (Get-FileHash -LiteralPath $oversizedLocalPath -Algorithm SHA256).Hash -eq $oversizedLocalHash) "Read and refusal paths changed a fixture."
}
finally {
    $resolvedScratchRoot = [IO.Path]::GetFullPath($scratchRoot)
    if (-not $resolvedScratchRoot.StartsWith($scratchParent, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove scratch path outside $scratchParent"
    }
    if (Test-Path -LiteralPath $resolvedScratchRoot) { Remove-Item -LiteralPath $resolvedScratchRoot -Recurse -Force }
}

Assert-Test ((Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash -eq $sourceHashBefore) "The test changed production source."
Write-Output "Glorious equipment state reads passed ($script:testCount checks)."
