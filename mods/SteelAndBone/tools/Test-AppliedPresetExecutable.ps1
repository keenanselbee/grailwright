[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Test-AppliedPresetContracts.ps1')

function Get-ProductionMember([string]$Text, [string]$Signature) {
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
        Get-ProductionMember $difficulty $signature
    }
    foreach ($signature in @(
        'private enum Preset',
        'private static bool TryParsePreset(',
        'private static object ResolveStoredPreset(',
        'private bool AppliedPresetValuesMatch(',
        'private static bool Approximately(',
        'private void CompleteAppliedPresetRecovery()',
        'private void SetPresetRecoveryImporting(')) {
        Get-ProductionMember $main $signature
    }
) -join "`n"
$fields = @()
$expectations = @()
foreach ($field in $governedFields) {
    $property = $field.Substring(1, 1).ToUpperInvariant() + $field.Substring(2)
    $value = $presetValues.Hardened[$property]
    $type = if ($value -in @('true', 'false')) { 'bool' } elseif ($value.EndsWith('f')) { 'float' } else { 'int' }
    $fields += "private ConfigEntry<$type> $field = new ConfigEntry<$type>($value);"
}
foreach ($preset in $presetValues.Keys) {
    $expectations += 'new object[] { ' + (($governedFields | ForEach-Object {
        $property = $_.Substring(1, 1).ToUpperInvariant() + $_.Substring(2)
        $presetValues[$preset][$property]
    }) -join ', ') + ' }'
}
$harness = @'
using System;
using System.Collections.Generic;
using System.Globalization;
public abstract class ConfigEntryBase {
    public Action<ConfigEntryBase> Changed;
    public abstract object BoxedValue { get; set; }
}
public class ConfigEntry<T> : ConfigEntryBase {
    private T _value;
    public ConfigEntry(T value) { _value = value; }
    public T Value { get { return _value; } set {
        if (Equals(_value, value)) return;
        _value = value;
        if (Changed != null) Changed(this);
    } }
    public override object BoxedValue { get { return Value; } set { Value = (T)value; } }
}
public class SettingChangedEventArgs : EventArgs {
    public ConfigEntryBase ChangedSetting;
    public SettingChangedEventArgs(ConfigEntryBase setting) { ChangedSetting = setting; }
}
public class Shield { public void RecalculateTweaks() { } }
public class Stats { public Shield ManaShield = new Shield(); }
public class Hero { public static Hero Current; public Stats CharacterStats = new Stats(); }
public sealed class PresetHarness {
    // PRODUCTION_FIELDS
    // PRODUCTION_MEMBERS
    private const int ConfigSchemaVersion = 36, ConfigRecoveryBaselineSchema = 14;
    private ConfigEntry<Preset> _preset = new ConfigEntry<Preset>(Preset.Hardened);
    private ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
    private ConfigEntry<bool> _staminaDepletedVignetteMode = new ConfigEntry<bool>(false);
    private ConfigEntry<bool> _staminaDepletedVignetteFadeSeconds = new ConfigEntry<bool>(false);
    private bool _applyingPreset, _foaModManagerRefreshPending;
    private object _pendingConfigRecoveryProfile;
    private Preset _pendingConfigRecoveryPreset;
    private void ApplyCurrentStaminaVignetteMode() { }
    private void ReapplyDifficultyStatTweaks() { }
    private void RefreshPlayerArmorDisplay(bool force) { }
    private void RefreshCampaignLogistics() { }
    private void RefreshEnemyRuntimeTweaks() { }
    private void EvaluateCompatibilityOverlaps() { }
    private void Assert(bool condition, string message) {
        if (!condition) throw new Exception(message);
    }
    private void AssertValues(object[] expected, string message) {
        ConfigEntryBase[] values = GetPresetValueSettings();
        for (int i = 0; i < values.Length; i++)
            Assert(Equals(values[i].BoxedValue, expected[i]), message + " value " + i);
    }
    private object Different(object value) {
        if (value is bool) return !(bool)value;
        if (value is int) return (int)value + 1;
        return (float)value + .125f;
    }
    private void RunChecks() {
        ConfigEntryBase[] governed = GetPresetValueSettings();
        Assert(governed.Length == 52, "52 live governed values");
        foreach (ConfigEntryBase entry in governed)
            entry.Changed = changed => OnDifficultySettingChanged(this, new SettingChangedEventArgs(changed));
        _preset.Changed = changed => OnDifficultySettingChanged(this, new SettingChangedEventArgs(changed));
        Preset[] names = { Preset.Tempered, Preset.Hardened, Preset.Crucible, Preset.Inferno, Preset.Damnation };
        object[][] expected = { // EXPECTED_VALUES
        };
        Assert((int)Preset.Inferno == 3 && (int)Preset.Damnation == 4 && (int)Preset.Custom == 5, "current enum identities");
        Preset parsed;
        Assert(TryParsePreset("3", out parsed) && parsed == Preset.Inferno, "current numeric Inferno");
        Assert(TryParsePreset("4", out parsed) && parsed == Preset.Damnation, "current numeric Damnation");
        Assert(TryParsePreset("5", out parsed) && parsed == Preset.Custom, "current numeric Custom");
        Assert(TryParsePreset("damnation", out parsed) && parsed == Preset.Damnation, "textual Damnation");
        Assert(!TryParsePreset("99", out parsed) && !TryParsePreset("future", out parsed), "unknown selector rejected");
        foreach (int schema in new[] { 0, 13, 14, 30, 31, 34, 35, 36, 37 }) {
            foreach (Preset name in new[] { Preset.Tempered, Preset.Hardened, Preset.Crucible, Preset.Inferno, Preset.Damnation, Preset.Custom })
                Assert(Equals(ResolveStoredPreset(name.ToString().ToLowerInvariant(), schema), schema >= 14 && schema < 31 ? Preset.Custom : name), "named semantic identity " + schema + ": " + name);
            for (int id = 0; id <= 6; id++) {
                Preset expectedStored = Preset.Custom;
                if (schema >= 31 && schema <= 36) {
                    if (id <= 2) expectedStored = (Preset)id;
                    if (schema == 35 && id == 4) expectedStored = Preset.Inferno;
                    if (schema == 36 && id <= 5) expectedStored = (Preset)id;
                }
                Assert(Equals(ResolveStoredPreset(id.ToString(), schema), expectedStored), "schema-aware numeric " + schema + ": " + id);
            }
            foreach (string invalid in new[] { null, "", "NotAPreset", "-1", "Tempered, Hardened", "Inferno, Damnation" })
                Assert(Equals(ResolveStoredPreset(invalid, schema), Preset.Custom), "invalid selector is Custom " + schema + ": " + invalid);
        }
        for (int n = 0; n < names.Length; n++) {
            _preset.Value = Preset.Custom;
            _preset.Value = names[n];
            AssertValues(expected[n], "named template " + names[n]);
            Assert(_preset.Value == names[n] && !_applyingPreset, "guard survives programmatic writes");
            Assert(AppliedPresetValuesMatch(names[n]), "recovery compares complete named template");
            Assert(_foaModManagerRefreshPending, "manager refresh deferred");
            _preset.Value = Preset.Custom;
            AssertValues(expected[n], "direct Custom preserves values");
            for (int i = 0; i < governed.Length; i++) {
                _preset.Value = names[n];
                governed[i].BoxedValue = Different(governed[i].BoxedValue);
                Assert(_preset.Value == Preset.Custom, "each manual governed edit selects Custom " + i);
                for (int j = 0; j < governed.Length; j++)
                    if (j != i) Assert(Equals(governed[j].BoxedValue, expected[n][j]), "manual edit preserves peers");
                Assert(!AppliedPresetValuesMatch(names[n]), "recovery detects mismatch " + i);
            }
            _preset.Value = names[n];
            _pendingConfigRecoveryProfile = new object();
            _pendingConfigRecoveryPreset = names[n];
            CompleteAppliedPresetRecovery();
            Assert(_preset.Value == names[n], "named reload recovery " + names[n]);
            _pendingConfigRecoveryProfile = new object();
            _pendingConfigRecoveryPreset = Preset.Custom;
            CompleteAppliedPresetRecovery();
            Assert(_preset.Value == Preset.Custom, "Custom remains Custom even when matching named values");
            AssertValues(expected[n], "Custom recovery preserves values");
            SetPresetRecoveryImporting(true);
            foreach (var pair in GetAppliedPresetValues(names[n])) pair.Key.BoxedValue = pair.Value;
            _preset.Value = names[n];
            SetPresetRecoveryImporting(false);
            AssertValues(expected[n], "manual named import");
            Assert(_preset.Value == names[n], "manual named import selector");
        }
        _preset.Value = Preset.Hardened;
        _preset.Value = (Preset)99;
        Assert(_preset.Value == Preset.Custom, "invalid runtime selector becomes Custom");
        AssertValues(expected[1], "unknown selector does not replace values");
        Assert(GetAppliedPresetValues(Preset.Custom) == null && GetAppliedPresetValues((Preset)99) == null,
            "Custom and unknown selectors have no template");
        Console.WriteLine("Steel and Bone applied-preset executable checks passed (52 fields, five templates, edits, imports, recovery, and selector safety).");
    }
    public static void Run() { new PresetHarness().RunChecks(); }
}
'@
$harness = $harness.Replace('// PRODUCTION_FIELDS', ($fields -join "`n"))
$harness = $harness.Replace('// PRODUCTION_MEMBERS', $members)
$harness = $harness.Replace('// EXPECTED_VALUES', ($expectations -join ",`n"))
$modRoot = Split-Path -Parent $PSScriptRoot
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '.codex-temp'))
if ((Test-Path -LiteralPath $scratchRoot) -and
    ((Get-Item -LiteralPath $scratchRoot).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw 'Preset scratch root is a reparse point.'
}
$scratch = Join-Path $scratchRoot ('applied-preset-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
Set-Content -LiteralPath (Join-Path $scratch 'Harness.cs') -Value $harness -Encoding utf8
'PresetHarness.Run();' | Set-Content -LiteralPath (Join-Path $scratch 'Program.cs') -Encoding utf8
'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup></Project>' |
    Set-Content -LiteralPath (Join-Path $scratch 'Harness.csproj') -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' run --project (Join-Path $scratch 'Harness.csproj') --configuration Release --nologo
if ($LASTEXITCODE -ne 0) { throw "Preset executable failed; retained evidence at $scratch. Reproduce with dotnet run --project Harness.csproj." }
$prefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe preset scratch path.' }
foreach ($item in @(Get-Item -LiteralPath $scratch) + @(Get-ChildItem -LiteralPath $scratch -Force -Recurse)) {
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Preset scratch contains a reparse point.' }
}
Remove-Item -LiteralPath $scratch -Recurse -Force
