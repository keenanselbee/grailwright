[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$summons = Get-Content -LiteralPath (Join-Path $modRoot 'src\SummonRuntime.cs') -Raw
$salvage = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulSalvageRuntime.cs') -Raw
$ranks = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulforgedRuntime.cs') -Raw

function Get-Method([string]$Source, [string]$Name) {
    $matches = [regex]::Matches($Source, ('(?m)^        (?:private|internal) static [\w<>]+ ' + $Name + '\('))
    if ($matches.Count -ne 1) { throw "Expected one production method: $Name" }
    $start = $matches[0].Index
    $opening = $Source.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $Source.Length) {
        if ($Source[$position] -eq '{') { $depth++ }
        if ($Source[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated production method: $Name" }
    return $Source.Substring($start, $position - $start)
}

# These entry points run outside the filtered formation host. A pet must return
# before initialization, native AI interception, persistence or collision work.
foreach ($entry in @(
    @($summons, 'AfterSummonInit', 'string summonId'),
    @($summons, 'BeforeStayCloseToAlly', 'SoulAndServicePlugin plugin'),
    @($summons, 'BeforeFindTarget', 'SoulAndServicePlugin plugin'),
    @($summons, 'AfterFindTarget', 'SoulAndServicePlugin plugin'),
    @($summons, 'ApplyPlayerPassThrough', 'string id'),
    @($summons, 'BeforeAddLimitedLocation', 'SynchronizeSummonRegistryCapacity(__instance);'),
    @($salvage, 'OnSummonInitialized', 'string summonId'),
    @($salvage, 'BeforeGetManaExpended', 'SoulAndServicePlugin plugin'),
    @($salvage, 'BeforeDestroySummon', 'SoulAndServicePlugin plugin'))) {
    $body = Get-Method $entry[0] $entry[1]
    $work = $body.IndexOf($entry[2], [StringComparison]::Ordinal)
    if ($work -lt 0 -or $body.Substring(0, $work) -notmatch 'NpcHeroPetAlly[\s\S]*?return(?: true)?;') {
        throw "Native pets must exit before servant work in $($entry[1])."
    }
}
foreach ($name in @('RaiseAll', 'TryResolveOwnedLivingSummon', 'TryFindFocusedSoulTarget')) {
    $body = Get-Method $salvage $name
    if ($body -notmatch '!\((?:candidateSummon|summon) is NpcHeroPetAlly\)') {
        throw "Native pets must be excluded from Soul Rend and blood-servant eligibility: $name"
    }
}

# Execute the actual ownership and identity predicates against both summon
# classes, including a pet that is otherwise a fully valid player-owned actor.
$owned = (Get-Method $summons 'IsOwnedSummon').Replace('private ', 'public ')
$combat = (Get-Method $summons 'IsOwnedHeroSummon').Replace('private ', 'public ')
$identity = (Get-Method $summons 'GetSummonId').Replace('private ', 'public ')
$ranked = (Get-Method $ranks 'IsOwnedSummon').Replace('private ', 'public ')
$aiTick = (Get-Method $summons 'GetAiTickInterval').Replace('private ', 'public ')
$spawnRecovery = (Get-Method $summons 'GetSpawnRecoverySeconds').Replace('private ', 'public ')
$spawnTranspiler = (Get-Method $summons 'TranspileSpawnRecovery').Replace('private ', 'public ')
$harness = @'
using System;
namespace SoulAndServicePetRegression {
    public class Model { public string ID = "summon"; public bool HasBeenDiscarded; }
    public class Hero { public static Hero Current = new Hero(); }
    public class NpcElement : Model {
        public bool IsAlive = true, IsHeroSummon = true;
        public NpcHeroSummon Summon;
        public T TryGetElement<T>() where T : class { return Summon as T; }
    }
    public class NpcHeroSummon : Model {
        public NpcElement ParentModel;
        public Hero Ally;
        public bool IsVanilla;
    }
    public class NpcHeroPetAlly : NpcHeroSummon { }
    public static class ServantScopeRuntime {
        public static bool IsManagedSummon(NpcHeroSummon summon) {
            return summon != null && !(summon is NpcHeroPetAlly) && !summon.IsVanilla;
        }
    }
    public static class Runtime {
        // RUNTIME_METHODS
    }
    public static class Ranks {
        // RANK_METHOD
    }
    public static class Tests {
        private static void Check(bool value, string message) {
            if (!value) { throw new Exception(message); }
        }
        public static void Run() {
            foreach (NpcHeroSummon summon in new NpcHeroSummon[] {
                new NpcHeroSummon(), new NpcHeroPetAlly() }) {
                summon.Ally = Hero.Current;
                summon.ParentModel = new NpcElement { Summon = summon };
                bool servant = !(summon is NpcHeroPetAlly);
                Check(Runtime.IsOwnedSummon(summon, Hero.Current) == servant, "Formation/control eligibility");
                Check(Runtime.IsOwnedHeroSummon(summon.ParentModel) == servant, "Combat modifier eligibility");
                Check((Runtime.GetSummonId(summon.ParentModel) != null) == servant, "Animation/readiness identity");
                Check(Ranks.IsOwnedSummon(summon) == servant, "Soulforged eligibility");
                summon.IsVanilla = true;
                Check(!Runtime.IsOwnedSummon(summon, Hero.Current)
                    && Runtime.GetSummonId(summon.ParentModel) == null
                    && !Ranks.IsOwnedSummon(summon), "Native ordinary scope must not gain managed control or ranks");
                Check(Runtime.IsOwnedHeroSummon(summon.ParentModel) == servant,
                    "Native ordinary summons retain broad friendly ownership");
                summon.IsVanilla = false;
                summon.Ally = new Hero();
                Check(!Runtime.IsOwnedSummon(summon, Hero.Current) && !Ranks.IsOwnedSummon(summon), "Foreign ownership");
                summon.Ally = Hero.Current;
                summon.ParentModel.IsAlive = false;
                Check(!Runtime.IsOwnedSummon(summon, Hero.Current) && !Ranks.IsOwnedSummon(summon), "Dead actor");
            }
            Check(!Runtime.IsOwnedSummon(null, Hero.Current) && !Ranks.IsOwnedSummon(null), "Null summon");
            Check(Runtime.GetSummonId(null) == null, "Null identity");
        }
    }
}
'@
$harness = $harness.Replace('// RUNTIME_METHODS', "$owned`n$combat`n$identity").Replace('// RANK_METHOD', $ranked)
Add-Type -TypeDefinition $harness
[SoulAndServicePetRegression.Tests]::Run()

# Compile the actual timing helpers and async transpiler against only the
# minimal Harmony/native surface. This verifies pets retain native timing even
# with non-default servant responsiveness settings.
$timingHarness = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace SoulAndServicePetTimingRegression {
    public class Model { public string ID = "servant"; }
    public class NpcAlly : Model { }
    public class NpcHeroSummon : NpcAlly { public bool IsVanilla; }
    public class NpcHeroPetAlly : NpcHeroSummon { }
    public static class ServantScopeRuntime {
        public static bool IsManagedSummon(NpcHeroSummon summon) {
            return summon != null && !(summon is NpcHeroPetAlly) && !summon.IsVanilla;
        }
    }
    public class FloatEntry { public float Value; }
    public class SoulAndServicePlugin {
        public static SoulAndServicePlugin Instance;
        public bool IsEnabled;
        public FloatEntry AiTickInterval = new FloatEntry();
        public FloatEntry SpawnRecoverySeconds = new FloatEntry();
    }
    public static class SoulProgressionRuntime {
        public static float Power;
        public static float GetNecromanticPower() { return Power; }
    }
    public static class Time { public static float unscaledTime; }
    public static class Mathf {
        public static float Clamp01(float value) { return Math.Max(0f, Math.Min(1f, value)); }
        public static float Lerp(float from, float to, float t) { return from + (to - from) * t; }
    }
    public static class SummonRuntime {
        private const float NoviceAiDecisionInterval = 0.75f;
        private const float AiDecisionIntervalRefreshSeconds = 0.50f;
        private const float AiDecisionIntervalJitterFraction = 0.05f;
        private static float _nextAiDecisionIntervalRefreshTime;
        private static float _cachedAiDecisionInterval;
        // TIMING_METHODS
    }
    public sealed class StateWithOwner {
        public NpcHeroSummon owner;
        public void MoveNext() { }
    }
    public sealed class StateWithoutOwner {
        public int other;
        public void MoveNext() { }
    }
    public static class Tests {
        private static void Check(bool value, string message) {
            if (!value) throw new Exception(message);
        }
        private static bool Near(float actual, float expected, float tolerance = 0.0001f) {
            return Math.Abs(actual - expected) <= tolerance;
        }
        public static void Run() {
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin {
                IsEnabled = true,
                AiTickInterval = new FloatEntry { Value = 0.20f },
                SpawnRecoverySeconds = new FloatEntry { Value = 0.10f }
            };
            SoulProgressionRuntime.Power = 100f;
            Time.unscaledTime = 10f;
            NpcHeroSummon servant = new NpcHeroSummon { ID = "servant" };
            NpcHeroPetAlly pet = new NpcHeroPetAlly { ID = "pet" };
            float servantTick = SummonRuntime.GetAiTickInterval(servant);
            Check(servantTick >= 0.19f && servantTick <= 0.21f,
                "servants must retain configured non-default AI timing");
            Check(Near(SummonRuntime.GetAiTickInterval(pet), 2.5f),
                "pets must retain native 2.5-second AI timing");
            Check(Near(SummonRuntime.GetSpawnRecoverySeconds(servant), 0.10f),
                "servants must retain configured non-default spawn recovery");
            Check(Near(SummonRuntime.GetSpawnRecoverySeconds(pet), 1.5f),
                "pets must retain native 1.5-second spawn recovery");
            servant.IsVanilla = true;
            Check(Near(SummonRuntime.GetAiTickInterval(servant), 2.5f)
                && Near(SummonRuntime.GetSpawnRecoverySeconds(servant), 1.5f),
                "unmanaged ordinary summons must retain native timing");
            servant.IsVanilla = false;
            SoulAndServicePlugin.Instance.IsEnabled = false;
            Check(Near(SummonRuntime.GetAiTickInterval(servant), 2.5f),
                "disabled plugin must preserve native AI timing");
            Check(Near(SummonRuntime.GetSpawnRecoverySeconds(servant), 1.5f),
                "disabled plugin must preserve native spawn recovery");
            SoulAndServicePlugin.Instance = null;
            Check(Near(SummonRuntime.GetAiTickInterval(servant), 2.5f),
                "missing plugin must preserve native AI timing");
            Check(Near(SummonRuntime.GetSpawnRecoverySeconds(null), 1.5f),
                "missing plugin and null summon must preserve native spawn recovery");

            List<CodeInstruction> source = new List<CodeInstruction> {
                new CodeInstruction(OpCodes.Nop),
                new CodeInstruction(OpCodes.Ldc_R4, 1.5f) { labels = { "duration" }, blocks = { "block" } },
                new CodeInstruction(OpCodes.Ret)
            };
            List<CodeInstruction> rewritten = SummonRuntime.TranspileSpawnRecovery(
                source, typeof(StateWithOwner).GetMethod("MoveNext")).ToList();
            Check(rewritten.Count == 5 && rewritten[1].opcode == OpCodes.Ldarg_0
                && rewritten[2].opcode == OpCodes.Ldfld && rewritten[3].opcode == OpCodes.Call,
                "spawn transpiler must replace one literal with owner load and helper call");
            Check(rewritten[1].labels.Contains("duration") && rewritten[1].blocks.Contains("block"),
                "spawn transpiler must preserve literal labels and exception blocks");
            FieldInfo owner = rewritten[2].operand as FieldInfo;
            MethodInfo helper = rewritten[3].operand as MethodInfo;
            Check(owner != null && owner.FieldType == typeof(NpcHeroSummon)
                && helper != null && helper.Name == "GetSpawnRecoverySeconds",
                "spawn transpiler must load the async state's summon owner");
            Throws<InvalidOperationException>(() => SummonRuntime.TranspileSpawnRecovery(
                new[] { new CodeInstruction(OpCodes.Nop) },
                typeof(StateWithOwner).GetMethod("MoveNext")).ToList(),
                "missing native duration literal must fail closed");
            Throws<MissingFieldException>(() => SummonRuntime.TranspileSpawnRecovery(
                new[] { new CodeInstruction(OpCodes.Ldc_R4, 1.5f) },
                typeof(StateWithoutOwner).GetMethod("MoveNext")).ToList(),
                "missing async summon owner must fail closed");
        }
        private static void Throws<T>(Action action, string message) where T : Exception {
            try { action(); }
            catch (T) { return; }
            throw new Exception(message);
        }
    }
}

namespace HarmonyLib {
    public sealed class CodeInstruction {
        public OpCode opcode;
        public object operand;
        public List<string> labels = new List<string>();
        public List<string> blocks = new List<string>();
        public CodeInstruction(OpCode opcode) { this.opcode = opcode; }
        public CodeInstruction(OpCode opcode, object operand) { this.opcode = opcode; this.operand = operand; }
        public CodeInstruction MoveLabelsFrom(CodeInstruction source) {
            labels.AddRange(source.labels); source.labels.Clear(); return this;
        }
        public CodeInstruction MoveBlocksFrom(CodeInstruction source) {
            blocks.AddRange(source.blocks); source.blocks.Clear(); return this;
        }
    }
    public static class AccessTools {
        public static MethodInfo Method(Type type, string name) {
            return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        }
    }
}
'@
$timingSource = $timingHarness.Replace('// TIMING_METHODS', "$aiTick`n$spawnRecovery`n$spawnTranspiler")
$timingSource = $timingSource.Replace('nameof(GetSpawnRecoverySeconds)', '"GetSpawnRecoverySeconds"')
Add-Type -TypeDefinition $timingSource
[SoulAndServicePetTimingRegression.Tests]::Run()
Write-Output 'Soul and Service native pet exclusions and ownership regressions passed.'
