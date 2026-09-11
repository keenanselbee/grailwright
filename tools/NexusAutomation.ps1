# Repository adapter: locate the versioned shared package without embedding a workstation path.
function Get-NexusAutomationRoot {
    param([string]$RepoRoot)
    $root = $env:NEXUS_AUTOMATION_ROOT
    if ([string]::IsNullOrWhiteSpace($root)) {
        $configPath = Join-Path $RepoRoot 'nexus-automation.local.json'
        if (-not (Test-Path -LiteralPath $configPath -PathType Leaf)) { throw 'Configure nexus-automation.local.json toolRoot or NEXUS_AUTOMATION_ROOT. See Nexus Automation README.' }
        $root = [string](([System.IO.File]::ReadAllText($configPath) | ConvertFrom-Json).toolRoot)
    }
    if (-not [System.IO.Path]::IsPathRooted($root)) { throw 'Nexus Automation toolRoot must be absolute.' }
    $root = [System.IO.Path]::GetFullPath($root)
    $package = [System.IO.File]::ReadAllText((Join-Path $root 'package.json')) | ConvertFrom-Json
    if ($package.name -ne '@keenan/nexus-automation') { throw 'Configured toolRoot is not Nexus Automation.' }
    return $root
}

function Invoke-NexusAutomation {
    param([string]$RepoRoot, [string]$Command, [string]$RequestPath)
    $toolRoot = Get-NexusAutomationRoot -RepoRoot $RepoRoot
    $cli = Join-Path $toolRoot 'bin/nexus.mjs'
    $versionJson = & node $cli version
    if ($LASTEXITCODE -ne 0) { throw 'Could not check Nexus Automation protocol.' }
    $version = ($versionJson -join "`n") | ConvertFrom-Json
    if ($version.protocolVersion -ne 1) { throw 'Unsupported Nexus Automation protocol.' }
    $output = & node $cli $Command --request $RequestPath
    if ($LASTEXITCODE -ne 0) { throw "Nexus Automation $Command failed. Inspect its result/journal before retrying a write." }
    return (($output -join "`n") | ConvertFrom-Json)
}
