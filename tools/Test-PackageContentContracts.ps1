[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$exportPath = Join-Path $PSScriptRoot 'Export-VortexPackage.ps1'
$fixtureParent = Join-Path $repoRoot '.codex-temp'
$fixtureRoot = Join-Path $fixtureParent ('package-content-contract-' + [guid]::NewGuid().ToString('N'))
$passed = $false

function Assert-PackageContentContract {
    param([bool]$Condition, [string]$Message)

    if (-not $Condition) {
        throw "Package content contract failed: $Message"
    }
}

function Write-FixtureFile {
    param([string]$Root, [string]$RelativePath)

    $path = Join-Path $Root $RelativePath
    New-Item -ItemType Directory -Path (Split-Path -Parent $path) -Force | Out-Null
    Set-Content -LiteralPath $path -Value "fixture: $RelativePath" -Encoding UTF8
}

try {
    New-Item -ItemType Directory -Path $fixtureRoot -Force | Out-Null

    # Load only the real validator functions, without running an export.
    $tokens = $null
    $parseErrors = $null
    $ast = [Management.Automation.Language.Parser]::ParseFile($exportPath, [ref]$tokens, [ref]$parseErrors)
    Assert-PackageContentContract ($parseErrors.Count -eq 0) 'exporter has syntax errors.'
    foreach ($name in @('Test-DevelopmentPackagePath', 'Assert-PortableArchiveLayout')) {
        $function = $ast.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $name }, $true)
        Assert-PackageContentContract ($null -ne $function) "missing validator function $name."
        . ([scriptblock]::Create($function.Extent.Text))
    }

    $runtimeFiles = @('FixtureMod.dll', 'README.txt', 'CHANGELOG.txt', 'docs/API.md', 'audio/README.txt', 'audio/theme.wav', 'reticles/custom.png', 'assets/settings.json', 'assets/bundle')
    $developmentFiles = @(
        '.codex-temp/run/scratch.dll', 'audio/.CODEX-TEMP/nested/notes.txt',
        'src/FixtureMod.cs', 'assets/Source/old.dll', 'tools/inspect.txt',
        'mod.json', 'assets/mod.schema.json', 'API.txt', 'assets/API.txt',
        'nexus-full-desc.txt', 'assets/nexus-short-desc.txt', 'nexus-file-desc.txt', 'nexus-changelog.txt',
        '.git/config', 'assets/.gitignore', '.github/workflows/build.yml', '.codex/agents/worker.toml', '.vscode/settings.json',
        'AGENTS.md', 'TEST-MATRIX.md', 'loose.cs', 'project.csproj', 'project.sln', 'Directory.Build.props', 'build.ps1'
    )

    foreach ($layout in @('direct', 'nested', 'legacy')) {
        $modRoot = Join-Path $fixtureRoot $layout
        $payloadRoot = $modRoot
        if ($layout -eq 'legacy') {
            $payloadRoot = Join-Path $modRoot 'BepInEx/plugins/FixtureMod'
        }
        elseif ($layout -eq 'nested') {
            $payloadRoot = Join-Path $modRoot 'FixtureMod'
        }
        foreach ($file in ($runtimeFiles + $developmentFiles)) {
            Write-FixtureFile -Root $payloadRoot -RelativePath $file
        }
        # The API reference is copied by a deliberate, supported exception.
        Write-FixtureFile -Root $modRoot -RelativePath 'docs/API.md'
        if ($layout -eq 'legacy') {
            Write-FixtureFile -Root (Join-Path $modRoot 'BepInEx/plugins') -RelativePath 'mod.json'
            Write-FixtureFile -Root (Join-Path $modRoot 'BepInEx/plugins') -RelativePath 'build.ps1'
        }

        $result = & $exportPath -ModRoot $modRoot -DestinationDirectory (Join-Path $fixtureRoot "output-$layout") -PackageName 'FixtureMod' -ArchiveName 'Fixture Mod' -Version '0.0.1'
        $archive = [IO.Compression.ZipFile]::OpenRead($result.ZipPath)
        try {
            $actual = @($archive.Entries | ForEach-Object { $_.FullName })
            $expected = @($runtimeFiles | ForEach-Object { "FixtureMod/$_" })
            $difference = @(Compare-Object -ReferenceObject $expected -DifferenceObject $actual)
            Assert-PackageContentContract ($difference.Count -eq 0) "$layout export did not retain exactly the runtime assets and API reference."
        }
        finally {
            $archive.Dispose()
        }
    }

    # Bypass copy filtering to prove the final ZIP boundary independently rejects leaks.
    $index = 0
    foreach ($file in $developmentFiles) {
        $archivePath = Join-Path $fixtureRoot ("forbidden-$index.zip")
        $archive = [IO.Compression.ZipFile]::Open($archivePath, [IO.Compression.ZipArchiveMode]::Create)
        try {
            $null = $archive.CreateEntry("FixtureMod/$file")
        }
        finally {
            $archive.Dispose()
        }
        $rejected = $false
        try {
            Assert-PortableArchiveLayout -ArchivePath $archivePath -PackageName 'FixtureMod'
        }
        catch {
            if ($_.Exception.Message -notlike '*forbidden development content*') {
                throw
            }
            $rejected = $true
        }
        Assert-PackageContentContract $rejected "final ZIP validator accepted $file."
        $index++
    }

    $passed = $true
    Write-Host "Package content contracts passed: three export layouts, $index forbidden ZIP fixtures."
}
finally {
    if ($passed -and (Test-Path -LiteralPath $fixtureRoot)) {
        $prefix = [IO.Path]::GetFullPath($fixtureParent).TrimEnd('\') + '\'
        $resolvedRoot = [IO.Path]::GetFullPath($fixtureRoot)
        if (-not $resolvedRoot.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing cleanup outside the owned fixture directory: $resolvedRoot"
        }
        $reparsePoints = @(Get-Item -LiteralPath $resolvedRoot -Force; Get-ChildItem -LiteralPath $resolvedRoot -Recurse -Force) |
            Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }
        if ($reparsePoints) {
            throw "Refusing fixture cleanup containing reparse points: $resolvedRoot"
        }
        Remove-Item -LiteralPath $resolvedRoot -Recurse -Force
    }
    elseif (Test-Path -LiteralPath $fixtureRoot) {
        Write-Warning "Retained failed package fixtures at $fixtureRoot. Reproduce with tools/Test-PackageContentContracts.ps1."
    }
}
