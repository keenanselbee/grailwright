[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$modRoot = Join-Path $repoRoot 'mods\EyesInTheDark'
$policyPath = Join-Path $modRoot 'src\ShelterRestPolicy.cs'
$catalogPath = Join-Path $modRoot 'src\ShelterCatalog.cs'
$csvPath = Join-Path $modRoot 'docs\SHELTER-LOCATIONS.csv'

foreach ($path in @($policyPath, $catalogPath, $csvPath)) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Required Eyes in the Dark policy/catalog input is missing: $path"
    }
}

$rows = @(Import-Csv -LiteralPath $csvPath)
if ($rows.Count -eq 0) {
    throw "Shelter catalog CSV contains no rows: $csvPath"
}

$duplicateGuids = @($rows | Group-Object scene_guid | Where-Object Count -gt 1)
$duplicateNames = @($rows | Group-Object scene_name | Where-Object Count -gt 1)
if ($duplicateGuids.Count -gt 0 -or $duplicateNames.Count -gt 0) {
    throw 'Shelter catalog CSV must have unique Guid and Name values.'
}

function ConvertTo-CSharpStringLiteral {
    param([Parameter(Mandatory)][string] $Value)
    return '"' + $Value.Replace('\', '\\').Replace('"', '\"') + '"'
}

$catalogRows = foreach ($row in $rows) {
    if ($row.kind -notin @('Shelter', 'Adventure', 'Outdoor')) {
        throw "Unsupported shelter catalog kind '$($row.kind)' for $($row.scene_name)."
    }

    $allowsWyrdnight = [bool]::Parse($row.allows_wyrd_night)
    $additive = [bool]::Parse($row.additive)
    'new CatalogRow({0}, {1}, ShelterLocationKind.{2}, {3}, {4}),' -f (ConvertTo-CSharpStringLiteral $row.scene_guid), (ConvertTo-CSharpStringLiteral $row.scene_name), $row.kind, $allowsWyrdnight.ToString().ToLowerInvariant(), $additive.ToString().ToLowerInvariant()
}

$harness = @'
namespace EyesInTheDark
{
    internal sealed class CatalogRow
    {
        internal readonly string Guid;
        internal readonly string Name;
        internal readonly ShelterLocationKind Kind;
        internal readonly bool AllowsWyrdnight;
        internal readonly bool Additive;

        internal CatalogRow(
            string guid,
            string name,
            ShelterLocationKind kind,
            bool allowsWyrdnight,
            bool additive)
        {
            Guid = guid;
            Name = name;
            Kind = kind;
            AllowsWyrdnight = allowsWyrdnight;
            Additive = additive;
        }
    }

    public static class ShelterPolicyContractHarness
    {
        private static int _checks;

        public static void Run()
        {
            TestRestPolicy();
            TestCatalog(new CatalogRow[]
            {
                // __CATALOG_ROWS__
            });
            Console.WriteLine("Shelter policy/catalog contracts passed: " + _checks + " checks.");
        }

        private static void TestRestPolicy()
        {
            int minutes;
            Check(!ShelterRestPolicy.TryFindInterruption(
                "no-enemy", 0, 60, 0, 100f, out minutes)
                && minutes == 0,
                "zero reachable enemies has no interruption");
            Check(!ShelterRestPolicy.TryFindInterruption(
                "zero-chance", 0, 60, 4, 0f, out minutes)
                && minutes == 0,
                "zero chance has no interruption");

            bool guaranteed = ShelterRestPolicy.TryFindInterruption(
                "guaranteed", 0, ShelterRestPolicy.IntervalMinutes, 1, 100f, out minutes);
            Check(guaranteed && minutes >= 1 && minutes <= ShelterRestPolicy.IntervalMinutes,
                "100 percent chance interrupts within the first interval");

            int firstMinutes;
            int secondMinutes;
            bool first = ShelterRestPolicy.TryFindInterruption(
                "repeatable-state", 30, 180, 3, 60f, out firstMinutes);
            bool second = ShelterRestPolicy.TryFindInterruption(
                "repeatable-state", 30, 180, 3, 60f, out secondMinutes);
            Check(first == second && firstMinutes == secondMinutes,
                "the same scene and clock state produces the same result");

            bool foundSplitCase = false;
            for (int seed = 0; seed < 2048 && !foundSplitCase; seed++)
            {
                string scene = "split-state-" + seed;
                int fullMinutes;
                bool full = ShelterRestPolicy.TryFindInterruption(
                    scene, 0, 180, 4, 15f, out fullMinutes);
                if (!full || fullMinutes <= 90)
                    continue;

                int firstPartMinutes;
                int secondPartMinutes;
                bool firstPart = ShelterRestPolicy.TryFindInterruption(
                    scene, 0, 90, 4, 15f, out firstPartMinutes);
                bool secondPart = ShelterRestPolicy.TryFindInterruption(
                    scene, 90, 90, 4, 15f, out secondPartMinutes);
                Check(!firstPart && firstPartMinutes == 0,
                    "a split rest has no earlier interruption than its full rest");
                Check(secondPart && 90 + secondPartMinutes == fullMinutes,
                    "a split rest retains its clock-scheduled interruption");
                foundSplitCase = true;
            }
            Check(foundSplitCase, "a deterministic late-interruption split case was found");

            int cappedMinutes;
            int excessMinutes;
            bool capped = ShelterRestPolicy.TryFindInterruption(
                "maximum-contributors", 0, 60, ShelterRestPolicy.MaximumContributors, 100f, out cappedMinutes);
            bool excess = ShelterRestPolicy.TryFindInterruption(
                "maximum-contributors", 0, 60, ShelterRestPolicy.MaximumContributors + 12, 100f, out excessMinutes);
            Check(capped && excess && cappedMinutes == excessMinutes,
                "contributors above the cap use the capped schedule");

            Check(!ShelterRestPolicy.TryFindInterruption(
                    "invalid-duration", 0, 0, 1, 100f, out minutes)
                && !ShelterRestPolicy.TryFindInterruption(
                    "invalid-duration", 0, 1441, 1, 100f, out minutes)
                && !ShelterRestPolicy.TryFindInterruption(
                    "invalid-chance", 0, 60, 1, float.NaN, out minutes)
                && !ShelterRestPolicy.TryFindInterruption(
                    "invalid-chance", 0, 60, 1, float.PositiveInfinity, out minutes)
                && !ShelterRestPolicy.TryFindInterruption(
                    "negative-clock", -1, 60, 1, 100f, out minutes),
                "invalid duration, chance, and clock values are rejected");

            for (int seed = 0; seed < 64; seed++)
            {
                bool wasInterrupted = false;
                for (int chance = 0; chance <= 100; chance += 5)
                {
                    bool interrupted = ShelterRestPolicy.TryFindInterruption(
                        "monotonic-" + seed, 0, 180, 4, chance, out minutes);
                    Check(!wasInterrupted || interrupted,
                        "increasing chance cannot remove an existing scheduled interruption");
                    wasInterrupted = wasInterrupted || interrupted;
                }
                Check(wasInterrupted, "100 percent chance schedules an interruption");
            }
        }

        private static void TestCatalog(CatalogRow[] rows)
        {
            Check(rows != null && rows.Length > 0, "CSV supplies catalog rows");

            foreach (CatalogRow row in rows)
            {
                bool openWorld = row.Kind == ShelterLocationKind.Outdoor;
                ShelterLocation location;
                bool accepted = ShelterCatalog.TryGet(
                    row.Guid,
                    row.Name,
                    openWorld,
                    row.AllowsWyrdnight,
                    row.Additive,
                    false,
                    out location);
                Check(accepted, "CSV catalog row resolves: " + row.Name);
                Check(location.Guid == row.Guid
                    && location.Name == row.Name
                    && location.Kind == row.Kind
                    && location.AllowsWyrdnight == row.AllowsWyrdnight
                    && location.Additive == row.Additive
                    && location.IsIndoor == (row.Kind != ShelterLocationKind.Outdoor),
                    "resolved catalog row retains authored identity and flags: " + row.Name);

                Check(!ShelterCatalog.TryGet(
                        row.Guid + "-unknown",
                        row.Name,
                        openWorld,
                        row.AllowsWyrdnight,
                        row.Additive,
                        false,
                        out location),
                    "unknown GUID is rejected: " + row.Name);
                Check(!ShelterCatalog.TryGet(
                        row.Guid,
                        row.Name + "-unknown",
                        openWorld,
                        row.AllowsWyrdnight,
                        row.Additive,
                        false,
                        out location),
                    "name mismatch is rejected: " + row.Name);
                Check(!ShelterCatalog.TryGet(
                        row.Guid,
                        row.Name,
                        !openWorld,
                        row.AllowsWyrdnight,
                        row.Additive,
                        false,
                        out location),
                    "open-world mismatch is rejected: " + row.Name);
                Check(!ShelterCatalog.TryGet(
                        row.Guid,
                        row.Name,
                        openWorld,
                        !row.AllowsWyrdnight,
                        row.Additive,
                        false,
                        out location),
                    "Wyrdnight mismatch is rejected: " + row.Name);
                Check(!ShelterCatalog.TryGet(
                        row.Guid,
                        row.Name,
                        openWorld,
                        row.AllowsWyrdnight,
                        !row.Additive,
                        false,
                        out location),
                    "additive mismatch is rejected: " + row.Name);
                Check(!ShelterCatalog.TryGet(
                        row.Guid,
                        row.Name,
                        openWorld,
                        row.AllowsWyrdnight,
                        row.Additive,
                        true,
                        out location),
                    "prologue state is rejected: " + row.Name);
            }

            CatalogRow sarras = null;
            foreach (CatalogRow row in rows)
            {
                if (row.Name == "CampaignMap_Sarras")
                    sarras = row;
            }
            Check(sarras != null && !sarras.AllowsWyrdnight
                && sarras.Kind == ShelterLocationKind.Outdoor,
                "Sarras remains an outdoor catalog entry with Wyrdnight disabled");
        }

        private static void Check(bool condition, string description)
        {
            _checks++;
            if (!condition)
                throw new InvalidOperationException("Contract failed: " + description);
        }
    }
}
'@

$harness = $harness.Replace('// __CATALOG_ROWS__', ($catalogRows -join [Environment]::NewLine))
$catalogSource = (Get-Content -LiteralPath $catalogPath -Raw) -replace '(?m)^using .+;\r?\n', ''
# Windows PowerShell's Add-Type compiler predates expression-bodied members.
# Keep the production property behavior while making this standalone harness
# compatible with the repository's established executable-test runner.
$catalogSource = $catalogSource.Replace(
    'internal bool IsIndoor => Kind != ShelterLocationKind.Outdoor;',
    'internal bool IsIndoor { get { return Kind != ShelterLocationKind.Outdoor; } }')

$source = @(
    'using System;'
    ($harness -replace '(?m)^using .+;\r?\n', '')
    ((Get-Content -LiteralPath $policyPath -Raw) -replace '(?m)^using .+;\r?\n', '')
    $catalogSource
) -join [Environment]::NewLine

Add-Type -TypeDefinition $source -Language CSharp
[EyesInTheDark.ShelterPolicyContractHarness]::Run()
Write-Host "Eyes in the Dark shelter policy/catalog executable contracts passed for $($rows.Count) CSV rows."
