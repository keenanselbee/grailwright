[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\EyesInTheDark.cs') -Raw
$methods = foreach ($name in @(
    'RefreshRestDescription', 'GetRestRestriction', 'CanUseNativeRest',
    'TryBeginRest', 'ShowsWyrdnightRestAvailability')) {
    $pattern = '(?ms)^        (?:private|internal) [^\r\n]*\b' + $name + '\(.*?^        \}'
    $matches = [regex]::Matches($source, $pattern)
    if ($matches.Count -ne 1) { throw "Expected one runtime method: $name" }
    $matches[0].Value
}

$framework = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$sdk = & $dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)') { [Version]$Matches[1] }
} | Sort-Object -Descending | Select-Object -First 1
if ($null -eq $sdk) { throw 'No .NET SDK found for the rest availability fixture.' }
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('rest-availability-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid rest fixture scratch path.' }
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $extracted = Join-Path $scratch 'ExtractedRestMethods.cs'
    $content = "using System;`nnamespace EyesInTheDark { internal partial class EyesInTheDarkPlugin {`n" `
        + ($methods -join "`n") + "`n} }"
    [IO.File]::WriteAllText($extracted, $content)
    $output = Join-Path $scratch 'RestAvailabilityHarness.exe'
    & $dotnet $compiler /nologo /noconfig /nostdlib /langversion:7.3 /target:exe "/out:$output" `
        "/r:$framework\mscorlib.dll" "/r:$framework\System.dll" "/r:$framework\System.Core.dll" `
        (Join-Path $modRoot 'src\NightState.cs') `
        (Join-Path $modRoot 'src\RestRisk.cs') `
        (Join-Path $PSScriptRoot 'RestAvailabilityHarness.cs') $extracted
    if ($LASTEXITCODE -ne 0) { throw 'Rest availability fixture compilation failed.' }
    & $output
    if ($LASTEXITCODE -ne 0) { throw 'Rest availability fixture failed.' }
} finally {
    if ((Test-Path -LiteralPath $scratch) -and $scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
}
Write-Host 'Rest availability regressions passed with extracted runtime methods; native mouse/controller smoke tests remain pending.'
