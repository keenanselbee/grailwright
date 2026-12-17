[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
$sdkRoot = Join-Path $env:ProgramFiles 'dotnet\sdk'
$compiler = Get-ChildItem -LiteralPath $sdkRoot -Directory |
    Sort-Object { [version]($_.Name -split '-')[0] } -Descending |
    ForEach-Object { Join-Path $_.FullName 'Roslyn\bincore\csc.dll' } |
    Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
$references = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
foreach ($path in @($dotnet, $compiler, (Join-Path $references 'mscorlib.dll'))) {
    if (!$path -or !(Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Required encounter stash harness input is unavailable: $path"
    }
}
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('encounter-host-stash-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $scratch)) {
    throw "Refusing an unsafe or existing harness output directory: $scratch"
}
New-Item -ItemType Directory -Path $scratch | Out-Null
$passed = $false
try {
    $output = Join-Path $scratch 'EncounterHostStashHarness.exe'
    & $dotnet $compiler '/nologo' '/noconfig' '/nostdlib' '/langversion:7.3' '/target:exe' "/out:$output" `
        "/r:$references\mscorlib.dll" "/r:$references\System.dll" "/r:$references\System.Core.dll" `
        (Join-Path $modRoot 'src\EncounterHostStash.cs') (Join-Path $PSScriptRoot 'EncounterHostStashHarness.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Encounter host stash harness compilation failed.' }
    & $output
    if ($LASTEXITCODE -ne 0) { throw 'Encounter host stash executable regressions failed.' }
    $passed = $true
}
finally {
    if ($passed) {
        $resolved = [IO.Path]::GetFullPath((Get-Item -LiteralPath $scratch).FullName)
        if (!$resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe harness cleanup path.' }
        $reparse = @(Get-Item -LiteralPath $scratch; Get-ChildItem -LiteralPath $scratch -Recurse -Force) |
            Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }
        if ($reparse) { throw "Retained harness output containing a reparse point: $scratch" }
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
    else {
        Write-Warning "Retained failed harness output for diagnosis: $scratch; reproduce with $PSCommandPath"
    }
}
