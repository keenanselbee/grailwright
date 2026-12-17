[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..\..'))
$scratch = Join-Path $repoRoot ('.codex-temp\wyrd-harness-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
$output = Join-Path $scratch 'WyrdAdapterHarness.dll'
$dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
$sdk = @(& $dotnet --list-sdks) | Select-Object -Last 1
if ($sdk -notmatch '^(\S+) \[(.+)\]$') {
    throw "Could not resolve the installed Roslyn compiler; retained $scratch"
}
$compiler = Join-Path $matches[2] ($matches[1] + '\Roslyn\bincore\csc.dll')
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
# Compile unchanged production files with the same supported language level.
$sources = @(
    (Join-Path $PSScriptRoot 'WyrdAdapterHarness.cs'),
    (Join-Path $modRoot 'src\WyrdSightParentAdapter.cs'),
    (Join-Path $modRoot 'src\WyrdSightAddon.cs')
)
& $dotnet $compiler /nologo /target:library /langversion:7.3 /nostdlib+ "/out:$output" "/reference:$framework\mscorlib.dll" "/reference:$framework\System.dll" "/reference:$framework\System.Core.dll" @sources
if ($LASTEXITCODE -ne 0) { throw "Harness compilation failed; retained $scratch" }
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($output))
try {
    [WyrdAdapterHarness]::Run()
} catch {
    Write-Warning "Harness failure retained at $scratch"
    throw
}
$resolved = (Resolve-Path -LiteralPath $scratch).Path
if (-not $resolved.StartsWith(($repoRoot + '\.codex-temp\'), [StringComparison]::OrdinalIgnoreCase) -or
    ((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw 'Unsafe harness scratch cleanup path.'
}
Remove-Item -LiteralPath $resolved -Recurse -Force
