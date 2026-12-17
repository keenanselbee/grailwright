param(
    [ValidateSet('Host', 'ServantState')]
    [string] $Fixture = 'Host'
)

$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$references = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$compiler = & dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^(\S+) \[(.+)\]$') {
        Join-Path $Matches[2] ($Matches[1] + '\Roslyn\bincore\csc.dll')
    }
} | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -Last 1
if (!$compiler -or !(Test-Path -LiteralPath $references)) {
    throw 'Encounter host executable requires a .NET SDK and .NET Framework 4.8 reference assemblies.'
}

$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('encounter-' + $Fixture.ToLowerInvariant() + '-executable-' + [Guid]::NewGuid().ToString('N'))))
$scratchPrefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase) -or
    (Test-Path -LiteralPath $scratch)) {
    throw "Refusing an existing or out-of-scope executable scratch directory: $scratch"
}
foreach ($directory in @($repoRoot, $scratchRoot)) {
    if ((Test-Path -LiteralPath $directory) -and
        ((Get-Item -LiteralPath $directory -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Refusing an executable scratch directory through a reparse point: $directory"
    }
}
New-Item -ItemType Directory -Path $scratch | Out-Null
$passed = $false
try {
    $runtimeName = if ($Fixture -eq 'Host') { 'EncounterHostRuntime' } else { 'EncounterServantState' }
    $harnessName = if ($Fixture -eq 'Host') { 'EncounterHostHarness' } else { 'EncounterServantStateHarness' }
    $output = Join-Path $scratch ($harnessName + '.exe')
    $arguments = @(
        $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
        "/out:$output", "/r:$references\mscorlib.dll", "/r:$references\System.dll",
        "/r:$references\System.Core.dll",
        (Join-Path $modRoot ('src\' + $runtimeName + '.cs')),
        (Join-Path $PSScriptRoot ($harnessName + '.cs'))
    )
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "Encounter $Fixture fixture compilation failed." }
    & $output
    if ($LASTEXITCODE -ne 0) { throw "Encounter $Fixture executable regressions failed." }
    $passed = $true
}
finally {
    if ($passed) {
        $resolved = [IO.Path]::GetFullPath((Get-Item -LiteralPath $scratch -Force).FullName)
        $entries = @(Get-Item -LiteralPath $scratch -Force) + @(Get-ChildItem -LiteralPath $scratch -Force)
        if (!$resolved.StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase) -or
            @($entries | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -ne 0 -or
            @($entries | Where-Object { $_.PSIsContainer -and $_.FullName -ne $scratch }).Count -ne 0) {
            throw "Refusing cleanup of unexpected executable scratch contents: $scratch"
        }
        Remove-Item -LiteralPath $scratch -Force -Recurse
    }
    else {
        Write-Warning "Retained failed encounter executable evidence: $scratch. Reproduce with mods/SoulAndService/tools/Test-EncounterHostExecutable.ps1 -Fixture $Fixture."
    }
}
Write-Output "Production encounter $Fixture executable regressions passed; native snapshot and in-game acceptance remain separate."
