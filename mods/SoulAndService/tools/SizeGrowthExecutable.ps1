$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulAndService.cs') -Raw
$summons = Get-Content -LiteralPath (Join-Path $modRoot 'src\SummonRuntime.cs') -Raw
$rank = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulforgedRuntime.cs') -Raw

function Get-SizeGrowthMethod {
    param([string]$Source, [string]$Signature)

    $start = $Source.IndexOf($Signature, [StringComparison]::Ordinal)
    if ($start -lt 0) {
        throw "Missing production method: $Signature"
    }
    $opening = $Source.IndexOf('{', $start)
    $depth = 1
    for ($index = $opening + 1; $index -lt $Source.Length; $index++) {
        if ($Source[$index] -eq '{') { $depth++ }
        if ($Source[$index] -eq '}') { $depth-- }
        if ($depth -eq 0) {
            return $Source.Substring($start, $index - $start + 1)
        }
    }
    throw "Unclosed production method: $Signature"
}

if ($plugin -notmatch '(?s)ServantSizeGrowthPercent = BindOrdered\(\s*"Persistence",\s*"ServantSizeGrowthPercent",\s*100\.0f,.*?new AcceptableValueRange<float>\(0\.0f, 100\.0f\)\),\s*"Servant Size Growth",\s*displayOrder: 40\)' -or
    $plugin -notmatch '(?s)case "Persistence":\s*return "Host and Persistence";' -or
    $plugin -notmatch '(?s)case "Host and Persistence":\s*return 30;') {
    throw 'Servant Size Growth must bind a 0-100 percent setting, default 100, with explicit Host and Persistence display metadata.'
}

$visual = Get-SizeGrowthMethod $summons 'private static void ApplyEmpowermentVisual('
$lateVisual = Get-SizeGrowthMethod $summons 'private static bool ApplyLateEmpowermentVisual('
if ($visual -notmatch '(?s)GetCombinedVisualSizeMultiplier\(.*?state\.OriginalLocalScale,\s*Vector3\.one \* combinedSize' -or
    $visual -notmatch '(?s)visualRoot\.localScale = state\.OriginalLocalScale;\s*visualRoot\.localPosition = state\.OriginalLocalPosition;' -or
    $lateVisual -notmatch 'ApplyEmpowermentVisual\(controller, state\);' -or
    $summons -notmatch '(?s)class EmpowermentVisualEnforcer.*?void LateUpdate\(\).*?ApplyLateEmpowermentVisual\(Controller\)') {
    throw 'Existing servants must re-read the combined scale through their visual enforcer and preserve the original visual baseline.'
}

$size = Get-SizeGrowthMethod $summons 'internal static float GetCombinedVisualSizeMultiplier('
$empowerSize = Get-SizeGrowthMethod $summons 'internal static float GetEmpowermentSizeMultiplier('
$empowerCombat = Get-SizeGrowthMethod $summons 'internal static float GetEmpowermentCombatMultiplier('
$rankSize = Get-SizeGrowthMethod $rank 'internal static float GetVisualSizeMultiplier('
$rankCombat = Get-SizeGrowthMethod $rank 'internal static float GetMultiplier('
$rankDamage = Get-SizeGrowthMethod $rank 'internal static float GetDamageMultiplier('
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'SizeGrowthHarness.cs') -Raw
$production = @"
namespace SizeGrowthHarness
{
    internal static partial class SummonRuntime
    {
        $size
        $empowerSize
        $empowerCombat
    }
    internal static partial class SoulforgedRuntime
    {
        $rankSize
        $rankCombat
        $rankDamage
    }
}
"@
Add-Type -TypeDefinition ($harness + [Environment]::NewLine + $production)
[SizeGrowthHarness.Program]::Run()
Write-Output 'Servant Size Growth executable regressions passed (production scale and combat methods; native visual smoke remains required).'
