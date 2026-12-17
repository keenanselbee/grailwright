[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$framework = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$sdk = & $dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)') { [Version]$Matches[1] }
} | Sort-Object -Descending | Select-Object -First 1
if ($null -eq $sdk) { throw 'No .NET SDK found for the settlement fixture.' }
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('settlement-runtime-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid settlement scratch path.' }
New-Item -ItemType Directory -Path $scratch | Out-Null
$passed = $false
try {
    $output = Join-Path $scratch 'SettlementBorderRuntimeHarness.exe'
    & $dotnet $compiler /nologo /noconfig /nostdlib /langversion:7.3 /target:exe "/out:$output" `
        "/r:$framework\mscorlib.dll" "/r:$framework\System.dll" "/r:$framework\System.Core.dll" `
        (Join-Path $modRoot 'src\SettlementBorderRuntime.cs') `
        (Join-Path $PSScriptRoot 'SettlementBorderRuntimeHarness.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Settlement fixture compilation failed.' }
    & $output $scratch
    if ($LASTEXITCODE -ne 0) { throw 'Settlement fixture failed.' }
    $passed = $true
} finally {
    if ($passed) {
        if (!(Test-Path -LiteralPath $scratch) -or !$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Settlement cleanup containment failed.' }
        $items = @(Get-Item -LiteralPath $scratch) + @(Get-ChildItem -LiteralPath $scratch -Recurse -Force)
        if ($items | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }) { throw "Settlement cleanup rejected a reparse point: $scratch" }
        Remove-Item -LiteralPath $scratch -Recurse -Force
        if (Test-Path -LiteralPath $scratch) { throw "Settlement cleanup incomplete: $scratch" }
    } else {
        Write-Warning "Retained failed settlement fixture: $scratch"
    }
}
