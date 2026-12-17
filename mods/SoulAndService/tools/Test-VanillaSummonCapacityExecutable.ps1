param(
    [switch]$NativeSignatures,
    [string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA'
)

$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$project = Join-Path $PSScriptRoot 'VanillaSummonCapacityHarness\VanillaSummonCapacityHarness.csproj'
$ownedRoot = Join-Path $repoRoot ('.codex-temp\vanilla-summon-capacity-' + [Guid]::NewGuid().ToString('N'))
$succeeded = $false
New-Item -ItemType Directory -Path $ownedRoot | Out-Null
try {
    $harnessArguments = @()
    if ($NativeSignatures) {
        $harnessArguments += Join-Path $GameRoot 'Fall of Avalon_Data\Managed\TG.Main.dll'
    }
    & 'C:\Program Files\dotnet\dotnet.exe' run --project $project --configuration Release `
        "-p:BaseIntermediateOutputPath=$ownedRoot\obj\" "-p:BaseOutputPath=$ownedRoot\bin\" -- @harnessArguments
    if ($LASTEXITCODE -ne 0) {
        throw 'Vanilla summon capacity executable regressions failed.'
    }
    $succeeded = $true
}
finally {
    if ($succeeded) {
        $resolvedRoot = [IO.Path]::GetFullPath($ownedRoot)
        $scratchParent = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp')) + [IO.Path]::DirectorySeparatorChar
        if (!$resolvedRoot.StartsWith($scratchParent, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing cleanup outside task scratch: $resolvedRoot"
        }
        $entries = @(Get-Item -LiteralPath $resolvedRoot) + @(Get-ChildItem -LiteralPath $resolvedRoot -Force -Recurse)
        if (@($entries | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -ne 0) {
            throw "Refusing cleanup of task scratch containing a reparse point: $resolvedRoot"
        }
        Remove-Item -LiteralPath $resolvedRoot -Recurse -Force
    }
    else {
        Write-Warning "Retained failed capacity harness output for diagnosis: $ownedRoot"
    }
}
