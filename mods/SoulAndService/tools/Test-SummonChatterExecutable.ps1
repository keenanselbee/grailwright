$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$runtime = Get-Content (Join-Path $modRoot 'src\SummonChatterRuntime.cs') -Raw
$harness = Get-Content (Join-Path $PSScriptRoot 'SummonChatterHarness.cs') -Raw
$plugin = Get-Content (Join-Path $modRoot 'src\SoulAndService.cs') -Raw
foreach ($required in @(
    'SummonChatterRuntime.Patch(_harmony);',
    'SummonChatterRuntime.Update();',
    'SummonChatterRuntime.Shutdown();',
    'CapturePreservedValue<SummonChatterMode>(profile, "Audio", "SummonChatter");',
    'RestorePreservedValue(SummonChatter, ref restored, ref clamped, ref invalid);'
)) {
    if (!$plugin.Contains($required)) { throw "Missing chatter integration: $required" }
}
if ($plugin -notmatch '(?s)SummonChatter = BindOrdered\(\s*"Audio",\s*"SummonChatter",\s*SummonChatterMode.Reduced,') {
    throw 'Summon chatter must default to Reduced in Audio.'
}
$runtime = [regex]::Replace($runtime, '(?s)^.*?(?=namespace SoulAndService)', '')
$runtime = [regex]::Replace($runtime, 'nameof\((\w+)\)', '"$1"')
Add-Type -TypeDefinition ($harness + "`n" + $runtime)
[SummonChatterHarness]::Run()
