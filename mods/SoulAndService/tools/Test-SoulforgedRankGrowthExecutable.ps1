$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$rank = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulforgedRuntime.cs') -Raw
$summons = Get-Content -LiteralPath (Join-Path $modRoot 'src\SummonRuntime.cs') -Raw

function Get-SourceMember([string] $Source, [string] $Pattern) {
    $match = [regex]::Match($Source, $Pattern)
    if (!$match.Success) { throw "Missing rank-growth member: $Pattern" }
    $open = $Source.IndexOf('{', $match.Index)
    $depth = 1
    for ($cursor = $open + 1; $cursor -lt $Source.Length; $cursor++) {
        if ($Source[$cursor] -eq '{') { $depth++ }
        if ($Source[$cursor] -eq '}') { $depth-- }
        if ($depth -eq 0) { return $Source.Substring($match.Index, $cursor - $match.Index + 1) }
    }
    throw "Unbalanced rank-growth member: $Pattern"
}

$rankMembers = @('private sealed class SoulforgedState') | ForEach-Object {
    Get-SourceMember $rank ([regex]::Escape($_))
}
foreach ($name in @('GetEffectiveRank', 'GetMultiplier', 'GetDamageMultiplier', 'GetAppliedHealthBonus',
        'ClearHealthBonuses', 'BeginNativeSave', 'EndNativeSave', 'RefreshHealthBonus',
        'GetUnrankedMaximumHealth', 'SynchronizeHealthBonus', 'IsOwnedSummon', 'TryGetHoverText')) {
    $rankMembers += Get-SourceMember $rank ('(?:internal|private) static [^\r\n]+ ' + $name + '\(')
}
$saveMembers = foreach ($name in @('BeforeRankHealthSave', 'FinalizeRankHealthSave')) {
    Get-SourceMember $summons ('private static [^\r\n]+ ' + $name + '\(')
}
$passiveActionName = [regex]::Match($summons,
    '(?s)public string DefaultActionName =>.*?;').Value
if ([string]::IsNullOrEmpty($passiveActionName)) { throw 'Missing servant action-name property.' }
# Windows PowerShell's fixture compiler needs a getter body instead of an expression-bodied property.
$passiveActionName = $passiveActionName.Replace('public string DefaultActionName =>',
    'public string DefaultActionName { get { return') + ' } }'
if ($summons -notmatch '(?s)nameof\(BeforeRankHealthSave\).*?finalizer:.*?nameof\(FinalizeRankHealthSave\)' -or
    $summons -notmatch '(?s)GetSummonDamageTakenMultiplier\(\).*?SoulforgedRuntime.GetMultiplier\(.*?GetSummonDamageMultiplier\(\).*?SoulforgedRuntime.GetDamageMultiplier\(' -or
    $rank -notmatch '(?s)OnSummonInitialized\(.*?SynchronizeHealthBonus\(previous, 0.0f\)' -or
    $rank -notmatch '(?s)OnSummonDiscarded\(.*?SynchronizeHealthBonus\(state, 0.0f\)' -or
    $rank -notmatch '(?s)Shutdown\(\).*?ClearHealthBonuses\(\).*?States.Clear\(\)' -or
    $rank -notmatch '(?s)RefreshPresentation\(SoulforgedState state\).*?RefreshHealthBonus\(state\)' -or
    $summons -notmatch '(?s)Shutdown\(\).*?SoulforgedRuntime.ClearHealthBonuses\(\)') {
    throw 'Rank growth must retain lifecycle cleanup, fraction-safe save rollback, and distinct incoming/outgoing multipliers.'
}

# Compile actual production members against small native-boundary doubles.
# This tests lifecycle arithmetic and rollback, not Unity or native save acceptance.
$harness = @'
using System;
using System.Collections.Generic;
using System.Globalization;
public class Model {
    public string ID;
    public bool HasBeenDiscarded, MarkedNotSaved;
    public virtual void Discard() { HasBeenDiscarded = true; }
}
public class Stat {
    public float BaseValue, NativeMultiplier = 1, NativeAdd;
    public readonly List<StatTweak> Tweaks = new List<StatTweak>();
    public float ModifiedValue {
        get { float value = BaseValue * NativeMultiplier + NativeAdd;
            foreach (var tweak in Tweaks) if (!tweak.HasBeenDiscarded) value += tweak.Modifier;
            return value; }
    }
}
public class StatTweak : Model {
    public float Modifier;
    public Stat Stat;
    public static StatTweak Add(Stat stat, float bonus, object priority, NpcElement owner) {
        var result = new StatTweak { Stat = stat, Modifier = bonus };
        stat.Tweaks.Add(result); return result;
    }
    public void SetModifier(float value) { Modifier = value; }
}
public class Health {
    public Stat Maximum;
    public float Raw;
    public float UpperLimit { get { return Maximum.ModifiedValue; } }
    public float ModifiedValue { get { return Raw = Math.Min(UpperLimit, Math.Max(0, Raw)); } }
    public float Percentage { get { return ModifiedValue / UpperLimit; } }
    public void SetToFull() { Raw = UpperLimit; }
    public void DecreaseBy(float value) { Raw = Math.Max(0, ModifiedValue - value); }
}
public class AliveStats { public Stat MaxHealth; }
public class NpcElement : Model {
    public Health Health;
    public AliveStats AliveStats;
    public bool IsAlive = true;
}
public class NpcHeroSummon : Model {
    public NpcElement ParentModel;
    public object Ally;
    public bool Managed = true;
}
public class NpcHeroPetAlly : NpcHeroSummon { }
public class Hero { public static object Current = new object(); }
public static class World {
    public static Dictionary<string, Model> Models = new Dictionary<string, Model>();
    public static Model ByID(string id) { Model model; return Models.TryGetValue(id, out model) ? model : null; }
}
public static class Mathf {
    public static float Clamp(float value, float min, float max) { return Math.Max(min, Math.Min(max, value)); }
    public static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(max, value)); }
    public static float Clamp01(float value) { return Clamp(value, 0, 1); }
}
public class Entry<T> { public T Value; public Entry(T value) { Value = value; } }
public enum SoulforgedRankOverride { Disabled = -1, XVII = 17 }
public enum ServantInformationMode { Compact, Detailed, Off }
public enum SummonCommandState { None, Attack, Hold }
public class ActionNameHarness {
    private bool _feedbackOnly;
    private SummonCommandState _kind;
    private string _actionName;
    ACTION_NAME_MEMBER
    public static void Run() {
        var action = new ActionNameHarness { _feedbackOnly = true, _kind = SummonCommandState.None, _actionName = "" };
        if (action.DefaultActionName != "") throw new Exception("Off must not display None");
        action._actionName = "HP: 50% | Rank: MAX";
        if (action.DefaultActionName != action._actionName) throw new Exception("Compact passive text lost");
        action._feedbackOnly = false; action._kind = SummonCommandState.Attack; action._actionName = null;
        if (action.DefaultActionName != "Attack") throw new Exception("Command fallback changed");
        action._actionName = "Swarm";
        if (action.DefaultActionName != "Swarm") throw new Exception("Command override changed");
    }
}
public class SoulAndServicePlugin {
    public static SoulAndServicePlugin Instance = new SoulAndServicePlugin();
    public bool IsEnabled = true, KeepVanillaSummonsEffective;
    public Entry<float> SoulforgedHealthPerRank = new Entry<float>(2);
    public Entry<float> SoulforgedDamagePerRank = new Entry<float>(2);
    public Entry<ServantInformationMode> ServantInformation = new Entry<ServantInformationMode>(ServantInformationMode.Compact);
    public Entry<SoulforgedRankOverride> OverrideSoulforgedRank = new Entry<SoulforgedRankOverride>(SoulforgedRankOverride.Disabled);
}
public static class ServantScopeRuntime {
    public static bool IsManagedSummon(NpcHeroSummon summon) { return summon != null && summon.Managed; }
    public static bool IsVanillaSummon(NpcHeroSummon summon) { return summon != null && !summon.Managed; }
}
public static class SoulSalvageRuntime {
    public static string GetSummonDisplayName(NpcHeroSummon summon) { return "Wolf"; }
}
public static class SummonRuntime {
    SAVE_MEMBERS
    public static float GetPersonalUpkeepPercentPerMinute(NpcHeroSummon summon) { return 2.5f; }
    public static float GetEmpowermentCombatMultiplier(string id) { return 1.3f; }
    public static void Save(Action body) {
        bool entered = false;
        Exception error = null;
        try { BeforeRankHealthSave(out entered); body(); } catch (Exception exception) { error = exception; }
        error = FinalizeRankHealthSave(error, entered);
        if (error != null) throw error;
    }
}
public static class SoulforgedRuntime {
    RANK_MEMBERS
    private const int MaximumRank = 17;
    private static readonly string[] RomanRanks = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII", "XIII", "XIV", "XV", "XVI", "XVII" };
    private static readonly Dictionary<string, SoulforgedState> States = new Dictionary<string, SoulforgedState>();
    private static int _nativeSaveDepth;
    private static int GetRankProgressPercent(string id) { return 42; }
    private static void Equal(float expected, float actual, string message) {
        if (Math.Abs(expected - actual) > .0002f) throw new Exception(message + ": expected " + expected + ", got " + actual);
    }
    private static SoulforgedState NewState(float current = 20, int rank = 17) {
        var maximum = new Stat { BaseValue = 40 };
        var npc = new NpcElement { AliveStats = new AliveStats { MaxHealth = maximum }, Health = new Health { Maximum = maximum, Raw = current } };
        var summon = new NpcHeroSummon { ID = "wolf", ParentModel = npc, Ally = Hero.Current };
        var state = new SoulforgedState { Summon = summon, EarnedRank = rank, OriginalMaximumHealth = 40, DamageDealt = 0 };
        States[summon.ID] = state;
        World.Models[summon.ID] = summon;
        return state;
    }
    public static void Run() {
        var plugin = SoulAndServicePlugin.Instance;
        var state = NewState();
        RefreshHealthBonus(state);
        Equal(74, state.Summon.ParentModel.Health.UpperLimit, "Rank XVII maximum Health");
        Equal(37, state.Summon.ParentModel.Health.ModifiedValue, "Rank preserves damaged fraction");
        Equal(40, GetUnrankedMaximumHealth(state), "Threshold capture excludes rank bonus");
        Equal(1.34f, GetDamageMultiplier("wolf"), "Default rank damage");
        Equal(1.17f, GetMultiplier("wolf"), "Defense remains reciprocal 1% per rank");
        for (int i = 0; i < 50; i++) RefreshHealthBonus(state);
        Equal(74, state.Summon.ParentModel.Health.UpperLimit, "Repeated updates do not stack");
        if (!state.HealthTweak.MarkedNotSaved) throw new Exception("Rank tweak must not serialize");
        plugin.SoulforgedHealthPerRank.Value = 3;
        RefreshHealthBonus(state);
        Equal(91, state.Summon.ParentModel.Health.UpperLimit, "Live Health setting");
        Equal(45.5f, state.Summon.ParentModel.Health.ModifiedValue, "Setting preserves fraction");
        plugin.SoulforgedDamagePerRank.Value = 0;
        Equal(1, GetDamageMultiplier("wolf"), "Damage setting can disable bonus");
        plugin.SoulforgedDamagePerRank.Value = 100;
        Equal(2.7f, GetDamageMultiplier("wolf"), "Damage setting clamps to supported range");
        plugin.SoulforgedDamagePerRank.Value = 2;
        plugin.SoulforgedHealthPerRank.Value = 2;
        state.EarnedRank = 2;
        RefreshHealthBonus(state);
        Equal(44, state.Summon.ParentModel.Health.UpperLimit, "Rank removal changes maximum");
        Equal(22, state.Summon.ParentModel.Health.ModifiedValue, "Rank removal preserves fraction");
        state.EarnedRank = 17;
        RefreshHealthBonus(state);
        string title, detail;
        if (!TryGetHoverText(state.Summon, out title, out detail)
            || title != "Wolf [XVII]" || detail != "HP: 50% | Rank: MAX")
            throw new Exception("Default Compact hover must retain the original display: " + detail);
        plugin.ServantInformation.Value = ServantInformationMode.Off;
        if (!TryGetHoverText(state.Summon, out title, out detail)
            || title != "Wolf [XVII]" || detail != "")
            throw new Exception("Off must retain name and rank without stat detail");
        plugin.ServantInformation.Value = ServantInformationMode.Compact;
        state.EarnedRank = 2;
        if (!TryGetHoverText(state.Summon, out title, out detail)
            || title != "Wolf [II]" || detail != "HP: 50% | Rank: 42%")
            throw new Exception("Compact rank progress incorrect: " + detail);
        state.EarnedRank = 0;
        if (!TryGetHoverText(state.Summon, out title, out detail) || title != "Wolf")
            throw new Exception("Rank-zero hover must not invent a rank");
        state.EarnedRank = 17;
        plugin.ServantInformation = null;
        if (!TryGetHoverText(state.Summon, out title, out detail) || detail != "HP: 50% | Rank: MAX")
            throw new Exception("Missing setting must safely default to Compact");
        plugin.ServantInformation = new Entry<ServantInformationMode>(ServantInformationMode.Detailed);
        if (!TryGetHoverText(state.Summon, out title, out detail)
            || title != "Wolf [XVII]" || !detail.Contains("HP: 37/74")
            || !detail.Contains("+34% damage | -14.5% taken")
            || !detail.Contains("Empower x1.3") || !detail.Contains("Upkeep: 2.5%/min")
            || detail.Split('\n').Length != 2)
            throw new Exception("Hover must report focused values and true damage reduction: " + detail);
        Equal(37, state.Summon.ParentModel.Health.ModifiedValue, "Information modes do not change Health");
        ActionNameHarness.Run();
        SummonRuntime.Save(() => {
            Equal(40, state.Summon.ParentModel.Health.UpperLimit, "Save normalizes maximum");
            Equal(20, state.Summon.ParentModel.Health.ModifiedValue, "Save normalizes current HP");
            SummonRuntime.Save(() => Equal(20, state.Summon.ParentModel.Health.ModifiedValue, "Nested save"));
            Equal(40, state.Summon.ParentModel.Health.UpperLimit, "Inner finalizer keeps outer normalization");
        });
        Equal(74, state.Summon.ParentModel.Health.UpperLimit, "Save finalizer restores maximum");
        Equal(37, state.Summon.ParentModel.Health.ModifiedValue, "Save finalizer restores current HP");
        var failure = new Exception("Synthetic native serialization failure");
        try { SummonRuntime.Save(() => { throw failure; }); throw new Exception("Save failure swallowed"); }
        catch (Exception observed) { if (!Object.ReferenceEquals(failure, observed)) throw; }
        Equal(74, state.Summon.ParentModel.Health.UpperLimit, "Failed-save rollback maximum");
        Equal(37, state.Summon.ParentModel.Health.ModifiedValue, "Failed-save rollback HP");
        for (int i = 0; i < 25; i++) {
            float saved = 0;
            SummonRuntime.Save(() => saved = state.Summon.ParentModel.Health.ModifiedValue);
            ClearHealthBonuses();
            States.Clear();
            state = NewState(saved);
            RefreshHealthBonus(state);
            Equal(37, state.Summon.ParentModel.Health.ModifiedValue, "Repeated native reconstruction preserves HP");
            Equal(40, state.OriginalMaximumHealth, "Original rank threshold remains stable");
        }
        state.Summon.ParentModel.AliveStats.MaxHealth.NativeMultiplier = .75f;
        state.Summon.ParentModel.AliveStats.MaxHealth.NativeAdd = 20;
        state.Summon.ParentModel.Health.Raw = 42;
        Equal(84, state.Summon.ParentModel.Health.UpperLimit, "Flat HP composes after quality and Might");
        SummonRuntime.Save(() => {
            Equal(50, state.Summon.ParentModel.Health.UpperLimit, "Save preserves native quality and Might");
            Equal(25, state.Summon.ParentModel.Health.ModifiedValue, "Native bonuses retain health fraction");
        });
        Equal(42, state.Summon.ParentModel.Health.ModifiedValue, "Native bonuses survive save rollback");
        plugin.IsEnabled = false;
        RefreshHealthBonus(state);
        Equal(50, state.Summon.ParentModel.Health.UpperLimit, "Disable removes rank HP");
        Equal(25, state.Summon.ParentModel.Health.ModifiedValue, "Disable preserves fraction");
        plugin.IsEnabled = true;
        RefreshHealthBonus(state);
        state.Summon.Managed = false;
        plugin.KeepVanillaSummonsEffective = true;
        RefreshHealthBonus(state);
        Equal(50, state.Summon.ParentModel.Health.UpperLimit, "Vanilla-mode ordinary summons are excluded");
        Equal(1, GetDamageMultiplier("wolf"), "Vanilla-mode ordinary rank damage excluded");
        state.Summon.Managed = true;
        RefreshHealthBonus(state);
        state.Summon.Ally = new object();
        RefreshHealthBonus(state);
        Equal(50, state.Summon.ParentModel.Health.UpperLimit, "Outsider exclusion");
        state.Summon.Ally = Hero.Current;
        RefreshHealthBonus(state);
        state.Summon.ParentModel.IsAlive = false;
        RefreshHealthBonus(state);
        Equal(50, state.Summon.ParentModel.Health.UpperLimit, "Dead summons do not retain a rank tweak");
        state.Summon.ParentModel.IsAlive = true;
        RefreshHealthBonus(state);
        var npc = state.Summon.ParentModel;
        state.Summon = new NpcHeroPetAlly { ID = "wolf", ParentModel = npc, Ally = Hero.Current };
        RefreshHealthBonus(state);
        Equal(50, npc.Health.UpperLimit, "Pets are excluded");
        state.Summon = new NpcHeroSummon { ID = "wolf", ParentModel = npc, Ally = Hero.Current };
        RefreshHealthBonus(state);
        npc.Health.SetToFull();
        plugin.SoulforgedHealthPerRank.Value = 3;
        RefreshHealthBonus(state);
        Equal(101, npc.Health.ModifiedValue, "Full Health stays full after setting changes");
        plugin.SoulforgedHealthPerRank.Value = 0;
        RefreshHealthBonus(state);
        Equal(50, npc.Health.ModifiedValue, "Zero Health bonus disables growth without wounding");
        ClearHealthBonuses();
    }
}
'@
Add-Type -TypeDefinition $harness.Replace('RANK_MEMBERS', ($rankMembers -join "`n")).Replace('SAVE_MEMBERS', ($saveMembers -join "`n")).Replace('ACTION_NAME_MEMBER', $passiveActionName)
[SoulforgedRuntime]::Run()
Write-Output 'Soulforged rank-growth executable checks passed (native boundaries doubled; in-game acceptance remains separate).'
