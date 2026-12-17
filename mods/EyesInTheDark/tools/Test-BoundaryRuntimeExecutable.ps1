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
if ($null -eq $sdk) { throw 'No .NET SDK found for the boundary fixture.' }
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('boundary-runtime-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid boundary scratch path.' }
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $output = Join-Path $scratch 'BoundaryRuntimeHarness.exe'
    & $dotnet $compiler /nologo /noconfig /nostdlib /langversion:7.3 /target:exe "/out:$output" `
        "/r:$framework\mscorlib.dll" "/r:$framework\System.dll" "/r:$framework\System.Core.dll" `
        (Join-Path $modRoot 'src\NightState.cs') `
        (Join-Path $modRoot 'src\BoundaryController.cs') `
        (Join-Path $modRoot 'src\LayeredBoundaryPass.cs') `
        (Join-Path $PSScriptRoot 'BoundaryRuntimeHarness.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Boundary fixture compilation failed.' }
    & $output
    if ($LASTEXITCODE -ne 0) { throw 'Boundary fixture failed.' }
} finally {
    if ((Test-Path -LiteralPath $scratch) -and $scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
}
Write-Host 'Boundary runtime regressions passed with renderer test doubles; native-game visual checks remain pending.'
