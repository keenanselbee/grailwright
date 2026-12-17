[CmdletBinding()]
param([string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA')
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$source = Join-Path $modRoot 'src\TalentBalance.cs'
$harness = Join-Path $PSScriptRoot 'TalentBalanceHarness.cs'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
$scratch = Join-Path $scratchRoot ('talent-balance-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
$passed = $false
try {
    Copy-Item -LiteralPath $source, $harness -Destination $scratch
    @'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup></Project>
'@ | Set-Content -LiteralPath (Join-Path $scratch 'TalentBalanceHarness.csproj') -Encoding utf8
    & $dotnet run --project (Join-Path $scratch 'TalentBalanceHarness.csproj') --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Talent balance executable hooks failed.' }

    # Verify the actual installed branch placement, not a decompile cached by another task.
    $assembly = Join-Path $GameRoot 'Fall of Avalon_Data\Managed\TG.Main.dll'
    $ilspy = Join-Path $repoRoot 'tools\game-inspection\Invoke-ILSpy.ps1'
    $native = (& $ilspy -t Awaken.TG.Main.Character.HealthElement $assembly | Out-String)
    if ($LASTEXITCODE -ne 0) { throw 'Native HealthElement inspection failed.' }
    $match = [regex]::Match($native, '(?s)private void OnDamage\(Damage damage\).*?(?=\n\s*private (?!void OnDamage))')
    if (!$match.Success) { throw 'Cannot locate current native HealthElement.OnDamage.' }
    $body = $match.Value
    $dealing = $body.IndexOf('Events.DealingDamage.RunHooks')
    $taking = $body.IndexOf('Events.TakingDamage.RunHooks')
    $hitbox = $body.IndexOf('Events.DamagePreventedByHitbox')
    $calculation = $body.IndexOf('damage.DamageTypeData.CalculateMultiplier(ref damage, base.ParentModel)')
    $shield = $body.IndexOf('HandleManaShield(damage')
    $late = $body.IndexOf('BeforeHealthDecreaseEvents(damage)')
    if ($dealing -lt 0 -or $taking -le $dealing -or $hitbox -le $taking -or $calculation -le $hitbox -or $shield -le $calculation -or $late -le $shield) {
        throw 'Current native cancellation, hitbox, type/armor, shield, and late-event order changed.'
    }
    if ([regex]::Matches($body, 'CalculateMultiplier\(ref damage, base.ParentModel\)').Count -ne 1) { throw 'Native early anchor is not unique.' }
    foreach ($needle in @('if (damage.DamageDealerPure != null && Events.DealingDamage.RunHooks', 'if (Events.TakingDamage.RunHooks', 'if (exists && hitbox.CanPreventDamage')) {
        $start = $body.IndexOf($needle)
        $end = $body.IndexOf('}', $start)
        if ($start -lt 0 -or $end -lt $start -or !$body.Substring($start, $end-$start).Contains('return;')) { throw "Native prevention no longer returns before the early anchor: $needle" }
    }
    $metadata = Get-FileHash -LiteralPath $assembly -Algorithm SHA256
    Write-Host ('Native OnDamage branch/order contract passed; TG.Main.dll SHA256 ' + $metadata.Hash)
    & (Join-Path $repoRoot 'tools\game-inspection\Invoke-UnityPython.ps1') (Join-Path $PSScriptRoot 'Test-TalentNativeContracts.py') $GameRoot
    if ($LASTEXITCODE -ne 0) { throw 'Installed talent/garb asset contracts failed.' }
    Write-Host 'Qualification uses actual installed assembly inspection and production hooks with native doubles; Unity runtime/gameplay remains separate.'
    $passed = $true
}
finally {
    if ($passed -and (Test-Path -LiteralPath $scratch)) {
        $resolved = (Resolve-Path -LiteralPath $scratch).Path
        if (!$resolved.StartsWith($scratchRoot.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe talent test cleanup path.' }
        $items = @(Get-Item -LiteralPath $resolved) + @(Get-ChildItem -LiteralPath $resolved -Force -Recurse)
        if ($items | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }) { throw 'Reparse point in owned talent test output.' }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
    elseif (!$passed) { Write-Warning "Retained failed talent test output for diagnosis: $scratch" }
}
