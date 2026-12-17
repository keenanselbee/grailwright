$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$runtime = Get-Content -LiteralPath (Join-Path $modRoot 'src\SummonNameRuntime.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'SummonNameHarness.cs') -Raw
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulAndService.cs') -Raw
$manifest = Get-Content -LiteralPath (Join-Path $modRoot 'mod.json') -Raw | ConvertFrom-Json
if (!$plugin.Contains('SummonNameRuntime.Patch(_harmony);') -or
    !$plugin.Contains('SummonNameRuntime.Shutdown();') -or
    $manifest.sourceFiles -notcontains 'src/SummonNameRuntime.cs') {
    throw 'Summon name correction is not wired into the build and plugin lifecycle.'
}
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$references = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$compiler = & dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^(\S+) \[(.+)\]$') {
        Join-Path $Matches[2] ($Matches[1] + '\Roslyn\bincore\csc.dll')
    }
} | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -Last 1
if (!$compiler -or !(Test-Path -LiteralPath $references)) {
    throw 'Summon name executable requires a .NET SDK and .NET Framework 4.8 reference assemblies.'
}

$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('summon-name-executable-' + [Guid]::NewGuid().ToString('N'))))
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
    $output = Join-Path $scratch 'SummonNameHarness.exe'
    $arguments = @(
        $compiler, '/nologo', '/noconfig', '/nostdlib', '/langversion:7.3', '/target:exe',
        "/out:$output", "/r:$references\mscorlib.dll", "/r:$references\System.dll",
        "/r:$references\System.Core.dll",
        (Join-Path $modRoot 'src\SummonNameRuntime.cs'),
        (Join-Path $PSScriptRoot 'SummonNameHarness.cs')
    )
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "Summon name fixture compilation failed." }
    & $output
    if ($LASTEXITCODE -ne 0) { throw "Summon name executable regressions failed." }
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
        Write-Warning "Retained failed summon name executable evidence: $scratch. Reproduce with mods/SoulAndService/tools/Test-SummonNameExecutable.ps1."
    }
}
Write-Output "Summon name executable regressions passed."
