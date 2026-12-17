[CmdletBinding()]
param(
    [string]$GameRoot
)

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
Set-Location -LiteralPath $repoRoot
$gameRoot = if (![string]::IsNullOrWhiteSpace($GameRoot)) {
    $GameRoot
} elseif (![string]::IsNullOrWhiteSpace($env:TAINTED_GRAIL_FOA_DIR)) {
    $env:TAINTED_GRAIL_FOA_DIR
} else {
    'G:\Steam\steamapps\common\Tainted Grail FoA'
}
$core = Join-Path $gameRoot 'BepInEx\core'
$harmony = Join-Path $core '0Harmony.dll'
$framework = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$sdk = & $dotnet --list-sdks | ForEach-Object { if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)') { [Version]$Matches[1] } } | Sort-Object -Descending | Select-Object -First 1
if ($LASTEXITCODE -ne 0 -or $null -eq $sdk) { throw 'No .NET SDK was found for the executable fixture.' }
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
foreach ($path in @($harmony, $framework, $compiler)) {
    if (!(Test-Path -LiteralPath $path)) { throw "Required real-Harmony harness input is unavailable: $path" }
}
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('wyrdknight-return-harness-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Refusing scratch path outside repository .codex-temp.' }
foreach ($path in @($repoRoot, $scratchRoot, $scratch)) {
    if ((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Refusing reparse-point scratch ancestry: $path"
    }
}
New-Item -ItemType Directory -Path $scratch | Out-Null
$passed = $false
$previousRepo = $env:EITD_HARNESS_REPO
try {
    $out = Join-Path $scratch 'WyrdknightReturnHarness.exe'
    $runtimeSource = Join-Path $modRoot 'src\WyrdknightReturnRuntime.cs'
    $harnessSource = Join-Path $PSScriptRoot 'WyrdknightReturnHarness.cs'
    @($runtimeSource, $harnessSource, $harmony) | ForEach-Object {
        $hash = (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash
        "$hash  $_"
    } | Set-Content -LiteralPath (Join-Path $scratch 'INPUTS.txt')
    $compilerArgs = @(
        $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
        "/out:$out", "/r:$framework\mscorlib.dll", "/r:$framework\System.dll",
        "/r:$framework\System.Core.dll", "/r:$harmony",
        $runtimeSource, $harnessSource
    )
    & $dotnet @compilerArgs | Tee-Object -FilePath (Join-Path $scratch 'compile.log')
    if ($LASTEXITCODE -ne 0) { throw 'Wyrdknight return fixture compilation failed.' }
    Copy-Item -Path (Join-Path $core '*.dll') -Destination $scratch
    $env:EITD_HARNESS_REPO = $repoRoot
    & $out | Tee-Object -FilePath (Join-Path $scratch 'run.log')
    if ($LASTEXITCODE -ne 0) { throw 'Wyrdknight return executable regressions failed.' }
    $passed = $true
} catch {
    @(
        'Purpose: retained failed Wyrdknight return executable fixture evidence.',
        'Reproduce: powershell -NoProfile -File mods/EyesInTheDark/tools/Test-WyrdknightReturnExecutable.ps1',
        ('Failure: ' + $_.Exception.Message),
        'Retain until the failure has been diagnosed; this is not a native game save/load receipt.'
    ) | Set-Content -LiteralPath (Join-Path $scratch 'RETENTION.txt')
    Write-Warning "Failed fixture evidence retained at $scratch"
    throw
} finally {
    $env:EITD_HARNESS_REPO = $previousRepo
    if ($passed) {
        foreach ($path in @($repoRoot, $scratchRoot)) {
            if ((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Refusing cleanup through changed reparse-point ancestry; retained at $scratch"
            }
        }
        $resolved = [IO.Path]::GetFullPath((Get-Item -LiteralPath $scratch -Force).FullName)
        if ($resolved -ne $scratch -or !$resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Refusing cleanup outside the exact owned scratch directory.'
        }
        $entries = @((Get-Item -LiteralPath $scratch -Force)) + @(Get-ChildItem -LiteralPath $scratch -Force -Recurse)
        if ($entries | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }) {
            throw "Refusing cleanup of reparse-point fixture output; retained at $scratch"
        }
        Remove-Item -LiteralPath $scratch -Force -Recurse
    }
}
Write-Host 'Wyrdknight fixture passed; successful scratch output removed. Native-game/save-load checks remain separate.'
