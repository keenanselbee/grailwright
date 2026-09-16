[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$gameRoot = if (![string]::IsNullOrWhiteSpace($env:TAINTED_GRAIL_FOA_DIR)) {
    $env:TAINTED_GRAIL_FOA_DIR
} else {
    'G:\Steam\steamapps\common\Tainted Grail FoA'
}
$core = Join-Path $gameRoot 'BepInEx\core'
$harmony = Join-Path $core '0Harmony.dll'
$framework = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$sdk = & 'C:\Program Files\dotnet\dotnet.exe' --list-sdks |
    ForEach-Object {
        if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)') {
            [Version]$Matches[1]
        }
    } |
    Sort-Object -Descending |
    Select-Object -First 1
if ($null -eq $sdk) {
    throw 'No .NET SDK was found for the native Wyrdspawn fixture.'
}
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
foreach ($path in @($harmony, $framework, $compiler)) {
    if (!(Test-Path -LiteralPath $path)) {
        throw "Required native Wyrdspawn fixture input is unavailable: $path"
    }
}

$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot (
    'native-wyrdspawn-harness-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd(
    [IO.Path]::DirectorySeparatorChar,
    [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing scratch path outside repository .codex-temp.'
}

New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $output = Join-Path $scratch 'NativeWyrdspawnControlHarness.exe'
    $harnessRoot = Join-Path $PSScriptRoot 'NativeWyrdspawnControlHarness'
    $arguments = @(
        $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
        "/out:$output", "/r:$framework\mscorlib.dll", "/r:$framework\System.dll",
        "/r:$framework\System.Core.dll", "/r:$harmony",
        (Join-Path $harnessRoot 'NativeTestDoubles.cs'),
        (Join-Path $modRoot 'src\NativeWyrdspawnControl.cs'),
        (Join-Path $harnessRoot 'Program.cs')
    )
    & 'C:\Program Files\dotnet\dotnet.exe' @arguments
    if ($LASTEXITCODE -ne 0) {
        throw 'Native Wyrdspawn fixture compilation failed.'
    }
    Copy-Item -Path (Join-Path $core '*.dll') -Destination $scratch -Force
    & $output
    if ($LASTEXITCODE -ne 0) {
        throw 'Native Wyrdspawn executable fixture failed.'
    }
}
finally {
    if ((Test-Path -LiteralPath $scratch) -and ($scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase))) {
        Remove-Item -LiteralPath $scratch -Force -Recurse -ErrorAction SilentlyContinue
    }
}

Write-Host 'Native Wyrdspawn fixture passed with real Harmony and a no-inline fake getter; it does not claim native-game validation.'
