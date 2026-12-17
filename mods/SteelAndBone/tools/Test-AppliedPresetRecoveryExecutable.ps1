[CmdletBinding()]
param(
    [string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA'
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Test-AppliedPresetContracts.ps1')

function Get-RecoveryProductionMember([string]$Text, [string]$Signature) {
    $start = $Text.IndexOf($Signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production member: $Signature" }
    $open = $Text.IndexOf('{', $start)
    $depth = 1
    for ($end = $open + 1; $end -lt $Text.Length -and $depth -gt 0; $end++) {
        if ($Text[$end] -eq '{') { $depth++ }
        elseif ($Text[$end] -eq '}') { $depth-- }
    }
    if ($depth -ne 0) { throw "Unbalanced production member: $Signature" }
    return $Text.Substring($start, $end - $start)
}
$members = @(
    foreach ($signature in @(
        'private ConfigEntryBase[] GetPresetValueSettings()',
        'private bool IsPresetValueSetting(',
        'private void OnDifficultySettingChanged(',
        'private void ApplySelectedPreset()',
        'private IDictionary<ConfigEntryBase, object> GetAppliedPresetValues(',
        'private void ApplyPreset(',
        'private static bool TryGetAppliedPresetTuning(',
        'private sealed class AppliedPresetTuning')) {
        Get-RecoveryProductionMember $difficulty $signature
    }
    foreach ($signature in @(
        'private enum Preset',
        'private sealed class PresetAcceptableValues',
        'private static bool TryParsePreset(',
        'private static object ResolveStoredPreset(',
        'private void ResetConfigIfSchemaChanged()',
        'private void PrepareAppliedPresetRecovery()',
        'private bool AppliedPresetValuesMatch(',
        'private static bool Approximately(',
        'private void CompleteAppliedPresetRecovery()',
        'private Grailwright.Shared.ConfigRecoveryAppliedPresetPolicy CreateAppliedPresetRecoveryPolicy()',
        'private void SetPresetRecoveryImporting(',
        'private static void RestorePreservedSetting<T>(')) {
        Get-RecoveryProductionMember $main $signature
    }
    (Get-RecoveryProductionMember $main 'private static readonly Grailwright.Shared.ConfigRecoveryKeepCurrentDefaultRule[]') + ';'
    (Get-RecoveryProductionMember $main 'private static readonly ConfigDefinition[] ConfigRecoveryPermanentExclusions') + ';'
) -join "`n"
$fields = @()
$bindings = @()
$restore = @()
foreach ($field in $governedFields) {
    $property = $field.Substring(1, 1).ToUpperInvariant() + $field.Substring(2)
    $value = $presetValues.Hardened[$property]
    $type = if ($value -in @('true', 'false')) { 'bool' } elseif ($value.EndsWith('f')) { 'float' } else { 'int' }
    $fields += "private ConfigEntry<$type> $field;"
    $binding = [regex]::Match($source, [regex]::Escape($field) + '\s*=\s*Config\.Bind\([\s\S]*?\);')
    if (!$binding.Success) { throw "Missing production binding: $field" }
    $bindings += $binding.Value
    $restore += "RestorePreservedSetting(profile, $field, ref restored, ref clamped);"
}
$harness = @'
namespace Grailwright.Shared {
internal static class GrailFloatingTextLoadErrorNotifier {
    internal static void TryShowConfigReset(string guid, string name, int oldSchema, int newSchema) { }
}
public class Shield { public void RecalculateTweaks() { } }
public class Stats { public Shield ManaShield = new Shield(); }
public class Hero { public static Hero Current; public Stats CharacterStats = new Stats(); }
public sealed class SteelAndBonePresetRecoveryHarness {
    // PRODUCTION_FIELDS
    // PRODUCTION_MEMBERS
    private const int ConfigSchemaVersion = 36, ConfigRecoveryBaselineSchema = 14;
    private const string PluginGuid = "test.sab", PluginName = "Steel and Bone";
    private readonly BepInEx.Logging.ManualLogSource Log = new BepInEx.Logging.ManualLogSource("SAB-real-recovery");
    private ConfigFile Config;
    private ConfigEntry<Preset> _preset;
    private ConfigEntry<bool> _enabled;
    private ConfigEntry<bool> _staminaDepletedVignetteMode = null, _staminaDepletedVignetteFadeSeconds = null;
    private bool _applyingPreset, _invalidStoredPreset;
    private bool _foaModManagerRefreshPending { get; set; }
    private ConfigRecoveryCustomizationProfile _pendingConfigRecoveryProfile;
    private Preset _pendingConfigRecoveryPreset;
    private static float Clamp(float value, float minimum, float maximum) { return Math.Max(minimum, Math.Min(value, maximum)); }
    private void ApplyCurrentStaminaVignetteMode() { }
    private void ReapplyDifficultyStatTweaks() { }
    private void RefreshPlayerArmorDisplay(bool force) { }
    private void RefreshCampaignLogistics() { }
    private void RefreshEnemyRuntimeTweaks() { }
    private void EvaluateCompatibilityOverlaps() { }
    private static ConfigDescription ConfigUi(string description, string section, string name,
        int sectionOrder, int order, AcceptableValueBase range = null) {
        return new ConfigDescription(description, range);
    }
    private SteelAndBonePresetRecoveryHarness(string path, bool recover) {
        Config = new ConfigFile(path, false);
        Config.SaveOnConfigSet = false;
        if (recover) ResetConfigIfSchemaChanged();
        Config.Bind("General", "ConfigSchemaVersion", ConfigSchemaVersion, "");
        // PRODUCTION_SELECTOR_BINDING
        if (_invalidStoredPreset) _preset.Value = Preset.Custom;
        _enabled = Config.Bind("General", "Enabled", true, "");
        // PRODUCTION_BINDINGS
        if (recover) {
            PrepareAppliedPresetRecovery();
            var profile = _pendingConfigRecoveryProfile;
            int restored = 0, clamped = 0;
            RestorePreservedSetting(profile, _preset, ref restored, ref clamped);
            RestorePreservedSetting(profile, _enabled, ref restored, ref clamped);
            // PRODUCTION_RESTORE_CALLS
            CompleteAppliedPresetRecovery();
            ApplySelectedPreset();
            Config.Save();
        }
        Config.SettingChanged += OnDifficultySettingChanged;
    }
    private static void Assert(bool condition, string message) {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static string Entry(string type, string defaultValue, string key, string value) {
        return "# Setting type: " + type + "\n# Default value: " + defaultValue + "\n" + key + " = " + value + "\n";
    }
    private static string Serialized(object value) {
        return Convert.ToString(value, CultureInfo.InvariantCulture);
    }
    private void WriteFixture(string path, int schema, string selector, string selectorDefault,
        string potionValue, bool selectorFirst, bool includeSchema, bool compact = false) {
        string schemaEntry = includeSchema ? Entry("Int32", schema.ToString(), "ConfigSchemaVersion", schema.ToString()) : "";
        string selectorEntry = selector == null ? "" : Entry("Preset", selectorDefault, "Preset", selector);
        var text = new System.Text.StringBuilder("[General]\n");
        text.Append(selectorFirst ? selectorEntry + schemaEntry : schemaEntry + selectorEntry);
        text.Append(Entry("Boolean", "true", "Enabled", "false"));
        foreach (ConfigEntryBase entry in GetPresetValueSettings()) {
            string oldDefault = Serialized(entry.DefaultValue);
            if (ReferenceEquals(entry, _buyPriceMultiplier) || ReferenceEquals(entry, _sellPriceMultiplier)
                || ReferenceEquals(entry, _potionWeightMultiplier)) oldDefault = "1";
            string value = oldDefault;
            // Deliberately disagree with every named template. Named recovery owns
            // all governed values; Custom preserves these through BepInEx clamping.
            if (ReferenceEquals(entry, _potionWeightMultiplier)) value = potionValue;
            if (ReferenceEquals(entry, _playerArmorCurveConstant)) value = "65";
            if (ReferenceEquals(entry, _playerDamageTakenMultiplier)) value = "4";
            text.Append("\n[" + entry.Definition.Section + "]\n");
            text.Append(Entry(entry.SettingType.Name, oldDefault, entry.Definition.Key, value));
        }
        File.WriteAllText(path, compact ? text.ToString().Replace(" = ", "=") : text.ToString());
    }
    private void AssertNamed(Preset expected, string label) {
        Assert(!_applyingPreset, "named preset event guard completed");
        Assert(_preset.Value == expected && AppliedPresetValuesMatch(expected), label + ": full current 52-value named template");
        object[][] expectedValues = { // EXPECTED_VALUES
        };
        ConfigEntryBase[] actual = GetPresetValueSettings();
        for (int i = 0; i < actual.Length; i++)
            Assert(Equals(actual[i].BoxedValue, expectedValues[(int)expected][i]), label + ": independently authored matrix value " + i);
        Assert(!_enabled.Value, label + ": independent disabled master preserved");
    }
    private void AssertCustom(string potionValue, string label, bool resetDefaults = true) {
        Assert(_preset.Value == Preset.Custom && (int)_preset.Value == 5, label + ": semantic Custom identity preserved");
        float expectedPotion = potionValue == "1" && resetDefaults ? 2f : Math.Min(float.Parse(potionValue, CultureInfo.InvariantCulture), 10f);
        Assert(_potionWeightMultiplier.Value == expectedPotion, label + ": untouched old potion default skipped; genuine customization restored/clamped");
        Assert(_buyPriceMultiplier.Value == (resetDefaults ? 1.05f : 1f) && _sellPriceMultiplier.Value == (resetDefaults ? .95f : 1f),
            label + ": untouched old price defaults");
        Assert(_playerArmorCurveConstant.Value == 65f && _playerDamageTakenMultiplier.Value == 3f,
            label + ": exact durable customization restored and current range enforced");
        Assert(!_enabled.Value, label + ": independent disabled master preserved");
    }
    private static int _caseCount;
    private static void Case(string scratch, int schema, string selector, Preset expected,
        string potionValue, bool sameSelector, string selectorDefault = "Hardened", bool selectorFirst = false, bool compact = false, string metadata = "valid") {
        string directory = Path.Combine(scratch, "case-" + (++_caseCount));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "steel.cfg");
        var fixture = new SteelAndBonePresetRecoveryHarness(path, false);
        fixture.WriteFixture(path, schema, selector, selectorDefault, potionValue, selectorFirst, true, compact);
        if (metadata != "valid") {
            string originalEntry = Entry("Preset", selectorDefault, "Preset", selector);
            string replacement = originalEntry;
            if (metadata == "missing-type") replacement = replacement.Replace("# Setting type: Preset\n", "");
            if (metadata == "wrong-type") replacement = replacement.Replace("# Setting type: Preset", "# Setting type: Boolean");
            if (metadata == "missing-default") replacement = replacement.Replace("# Default value: " + selectorDefault + "\n", "");
            if (metadata == "invalid-default") replacement = replacement.Replace("# Default value: " + selectorDefault, "# Default value: NotAPreset");
            if (metadata == "empty-default") replacement = replacement.Replace("# Default value: " + selectorDefault, "# Default value: ");
            File.WriteAllText(path, File.ReadAllText(path).Replace(originalEntry, replacement));
        }
        string original = File.ReadAllText(path);
        var automatic = new SteelAndBonePresetRecoveryHarness(path, true);
        string[] backups = Directory.GetFiles(directory, "steel.cfg.pre-schema-*.bak");
        Assert(backups.Length == 1 && File.ReadAllText(backups[0]) == original, "actual startup reset retains exact input before writes");
        bool named = expected != Preset.Custom;
        if (named) automatic.AssertNamed(expected, "automatic " + schema + ": " + selector);
        else automatic.AssertCustom(potionValue, "automatic " + schema + ": " + selector);
        if (metadata != "valid")
            Assert(automatic._enemyAttackSlotBonus.Value == 1 && automatic._materialRuleIntensity.Value == 1f,
                "malformed selector must not pre-apply a named template during startup");
        Assert(File.ReadAllText(path).Replace("\r\n", "\n").Contains("Preset = " + expected + "\n"), "automatic save uses semantic name");
        var saved = new SteelAndBonePresetRecoveryHarness(path, true);
        if (named) saved.AssertNamed(expected, "saved automatic " + selector);
        else saved.AssertCustom(potionValue, "saved automatic " + selector);
        Assert(Directory.GetFiles(directory, "steel.cfg.pre-schema-*.bak").Length == 1, "current-schema reload does not reset again");

        // An unchanged selector must still import all values. Starting Custom from
        // a named template exercises the real event guard during typed restore.
        saved._applyingPreset = true;
        saved._preset.Value = sameSelector ? expected : Preset.Damnation;
        saved._enabled.Value = true;
        foreach (ConfigEntryBase entry in saved.GetPresetValueSettings()) entry.BoxedValue = entry.DefaultValue;
        saved._applyingPreset = false;
        saved.Config.Save();
        Assert(ConfigPreviousSettingsRecovery.Bind(saved.Config, saved.Log,
            "Steel and Bone", ConfigSchemaVersion, ConfigRecoveryBaselineSchema,
            ConfigRecoveryKeepCurrentDefaultRules, ConfigRecoveryPermanentExclusions,
            saved.CreateAppliedPresetRecoveryPolicy()), "manual action bound");
        var action = saved.Config[new ConfigDefinition(ConfigPreviousSettingsRecovery.RecoverySection,
            ConfigPreviousSettingsRecovery.RecoveryKey)];
        action.BoxedValue = true;
        Assert(!(bool)action.BoxedValue && !saved._applyingPreset, "manual action and guard reset");
        if (named) saved.AssertNamed(expected, "manual " + selector);
        else saved.AssertCustom(potionValue, "manual " + selector);
        Assert(Directory.GetFiles(directory, "steel.cfg.pre-import-*.bak").Length == 1, "pre-import transaction backup");
        action.BoxedValue = true;
        Assert(Directory.GetFiles(directory, "steel.cfg.pre-import-*.bak").Length == 1, "repeat import idempotent");
        Assert(File.ReadAllText(path).Replace("\r\n", "\n").Contains("Preset = " + expected + "\n"), "manual save uses semantic name");
        var imported = new SteelAndBonePresetRecoveryHarness(path, true);
        if (named) imported.AssertNamed(expected, "saved manual " + selector);
        else imported.AssertCustom(potionValue, "saved manual " + selector);
    }
    private static void StartupBoundary(string scratch, int schema, string selector, Preset expected, bool includeSchema, bool compact = false) {
        string directory = Path.Combine(scratch, "startup-" + (++_caseCount));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "steel.cfg");
        var fixture = new SteelAndBonePresetRecoveryHarness(path, false);
        fixture.WriteFixture(path, schema, selector, "Hardened", "3", true, includeSchema, compact);
        string original = File.ReadAllText(path);
        if (schema > ConfigSchemaVersion && includeSchema) {
            bool rejected = false;
            try { new SteelAndBonePresetRecoveryHarness(path, true); }
            catch (InvalidOperationException) { rejected = true; }
            Assert(rejected && File.ReadAllText(path) == original, "future schema rejected before mutation");
            Assert(Directory.GetFiles(directory).Length == 1, "future schema rejected before any backup or save");
            return;
        }
        var active = new SteelAndBonePresetRecoveryHarness(path, true);
        if (!includeSchema && selector == "Hardened")
            Assert(active._pendingConfigRecoveryPreset == Preset.Hardened, "unversioned named identity resolved before legacy customization restore");
        Assert(active._preset.Value == expected, "startup schema boundary selector " + schema + ": " + selector);
        if (expected == Preset.Custom) active.AssertCustom("3", "startup boundary", schema != ConfigSchemaVersion);
        else active.AssertNamed(expected, "startup boundary");
    }
    public static void Run(string scratch) {
        foreach (int schema in new[] { 31, 34, 35 })
            foreach (string selector in new[] { "Tempered", "Hardened", "Crucible", "Inferno", "Damnation", "3", "4", "Custom" })
                foreach (string metadata in new[] { "missing-type", "wrong-type", "missing-default", "invalid-default", "empty-default" })
                    Case(scratch, schema, selector, Preset.Custom, "3", true, "Hardened", true, false, metadata);
        foreach (int schema in new[] { 31, 34, 35 }) {
            foreach (Preset named in new[] { Preset.Tempered, Preset.Hardened, Preset.Crucible, Preset.Inferno, Preset.Damnation })
                foreach (bool same in new[] { false, true })
                    Case(scratch, schema, named.ToString(), named, "99", same, same ? "Custom" : "Hardened", same);
            for (int id = 0; id <= 5; id++) {
                Preset expected = id <= 2 ? (Preset)id : schema == 35 && id == 4 ? Preset.Inferno : Preset.Custom;
                Case(scratch, schema, id.ToString(), expected, "3", false, "3", true);
            }
            foreach (string selector in new[] { "Custom", "cUsToM", "99", "NotAPreset", "Tempered, Hardened", null })
                foreach (string potion in new[] { "1", "3", "99" })
                    Case(scratch, schema, selector, Preset.Custom, potion, true, "Custom", true);
            Case(scratch, schema, "3", Preset.Custom, "3", true, "3");
            Case(scratch, schema, "4", schema == 35 ? Preset.Inferno : Preset.Custom, "3", true, "4");
        }
        // Schemas before applied-template semantics recover individual settings as
        // Custom; treating a historical selector as a template would overwrite them.
        foreach (int schema in new[] { 14, 30 }) {
            foreach (string selector in new[] { "Tempered", "Hardened", "Crucible", "Inferno", "Damnation", "Custom", "0", "1", "2", "3", "4", "5" })
                Case(scratch, schema, selector, Preset.Custom, "99", true, selector, true);
        }
        foreach (string selector in new[] { "3", "4", "5", "Custom", "99", null }) {
            Preset expected = selector == "3" ? Preset.Inferno : selector == "4" ? Preset.Damnation : Preset.Custom;
            StartupBoundary(scratch, 36, selector, expected, true);
        }
        StartupBoundary(scratch, 36, "Damnation", Preset.Damnation, true);
        StartupBoundary(scratch, 0, "4", Preset.Custom, false);
        StartupBoundary(scratch, 0, "Hardened", Preset.Custom, false);
        StartupBoundary(scratch, 37, "3", Preset.Custom, true);
        StartupBoundary(scratch, 37, "Damnation", Preset.Custom, true);
        StartupBoundary(scratch, 37, "3", Preset.Custom, true, true);
        StartupBoundary(scratch, 36, "4", Preset.Damnation, true, true);
        Case(scratch, 35, "4", Preset.Inferno, "99", true, "4", true, true);
        Console.WriteLine("Steel and Bone real-BepInEx schema-36 recovery passed: " + _caseCount + " cases; five independent 52-value matrices; actual startup reset, schema order, old selector metadata, guarded automatic/manual imports, clamping, same-selector imports, idempotence, names on save, and future-schema write rejection.");
    }
}
}
'@
$expectations = foreach ($preset in $presetValues.Keys) {
    'new object[] { ' + (($governedFields | ForEach-Object {
        $property = $_.Substring(1, 1).ToUpperInvariant() + $_.Substring(2)
        $presetValues[$preset][$property]
    }) -join ', ') + ' }'
}
$harness = $harness.Replace('// EXPECTED_VALUES', ($expectations -join ",`n"))
$harness = $harness.Replace('// PRODUCTION_FIELDS', ($fields -join "`n"))
$harness = $harness.Replace('// PRODUCTION_MEMBERS', $members)
$harness = $harness.Replace('// PRODUCTION_BINDINGS', ($bindings -join "`n"))
$selectorBinding = [regex]::Match($main, '_preset\s*=\s*Config\.Bind\([\s\S]*?\);').Value
$harness = $harness.Replace('// PRODUCTION_SELECTOR_BINDING', $selectorBinding)
$harness = $harness.Replace('// PRODUCTION_RESTORE_CALLS', ($restore -join "`n"))
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $modRoot)
$helper = Get-Content -LiteralPath (Join-Path $repositoryRoot 'tools\shared\ConfigPreviousSettingsRecovery.cs') -Raw
# Windows PowerShell's Add-Type compiler predates null-conditional syntax.
# Lower only this engine-side null guard; preset/event/recovery logic stays intact.
$harness = $harness.Replace('Hero.Current?.CharacterStats?.ManaShield.RecalculateTweaks();',
    'if (Hero.Current != null && Hero.Current.CharacterStats != null) Hero.Current.CharacterStats.ManaShield.RecalculateTweaks();')
$bepInEx = Join-Path $GameRoot 'BepInEx\core\BepInEx.dll'
[void][Reflection.Assembly]::LoadFrom($bepInEx)
Add-Type -TypeDefinition ($helper + "`n" + $harness) -ReferencedAssemblies $bepInEx
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
if ((Test-Path -LiteralPath $scratchRoot) -and
    ((Get-Item -LiteralPath $scratchRoot).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw 'Recovery scratch root is a reparse point.'
}
$scratch = Join-Path $scratchRoot ('preset-real-recovery-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    [Grailwright.Shared.SteelAndBonePresetRecoveryHarness]::Run($scratch)
} catch {
    throw "Real preset recovery failed; evidence retained at $scratch. Reproduce with this script. $($_.Exception.Message)"
}
$prefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe recovery scratch path.' }
foreach ($item in @(Get-Item -LiteralPath $scratch) + @(Get-ChildItem -LiteralPath $scratch -Recurse -Force)) {
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Recovery scratch contains a reparse point.' }
}
Remove-Item -LiteralPath $scratch -Recurse -Force
