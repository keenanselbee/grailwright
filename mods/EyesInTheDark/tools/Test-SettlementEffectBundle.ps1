[CmdletBinding()]
param(
    [string]$GameRoot = 'G:\Steam\steamapps\common\Tainted Grail FoA'
)

$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $modRoot '..\..'))
$framework = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$sdk = & $dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)') { [Version]$Matches[1] }
} | Sort-Object -Descending | Select-Object -First 1
if ($null -eq $sdk) { throw 'No .NET SDK found for the settlement bundle fixture.' }
$compiler = Join-Path ('C:\Program Files\dotnet\sdk\' + $sdk) 'Roslyn\bincore\csc.dll'
$scratchRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-temp'))
$scratch = [IO.Path]::GetFullPath((Join-Path $scratchRoot ('settlement-bundle-' + [Guid]::NewGuid().ToString('N'))))
$prefix = $scratchRoot.TrimEnd('\') + '\'
if (!$scratch.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid settlement scratch path.' }
if ((Test-Path -LiteralPath $scratchRoot) -and ((Get-Item -LiteralPath $scratchRoot -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw 'Settlement scratch root must not be a reparse point.'
}
New-Item -ItemType Directory -Path $scratch | Out-Null
@(
    'Purpose: settlement effect bundle verification; this run owns every file in this directory.'
    'Reproduce: powershell -NoProfile -File mods/EyesInTheDark/tools/Test-SettlementEffectBundle.ps1'
    'Retention: running or interrupted fixtures must remain until the failure is classified.'
) | Set-Content -LiteralPath (Join-Path $scratch 'README.txt') -Encoding UTF8
$success = $false
try {
    $source = Join-Path $GameRoot 'Fall of Avalon_Data\StreamingAssets\aa\StandaloneWindows64\9bade1d0abf539a952e42ba3e1a09995.bundle'
    $output = Join-Path $scratch 'SettlementEffectBundleHarness.exe'
    $fixture = Join-Path $scratch 'clone.bundle'
    & $dotnet $compiler /nologo /noconfig /nostdlib /langversion:7.3 /target:exe "/out:$output" `
        "/r:$framework\mscorlib.dll" "/r:$framework\System.dll" "/r:$framework\System.Core.dll" `
        (Join-Path $modRoot 'src\SettlementEffectBundle.cs') `
        (Join-Path $PSScriptRoot 'SettlementEffectBundleHarness.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Settlement bundle fixture compilation failed.' }
    $managed = & $output $source $fixture
    if ($LASTEXITCODE -ne 0) { throw 'Settlement bundle fixture failed.' }
    $managed | Set-Content -LiteralPath (Join-Path $scratch 'managed-results.txt') -Encoding UTF8
    $managed | Write-Host
    $python = @'
import copy, hashlib, json, struct, sys, warnings
from pathlib import Path
import UnityPy
warnings.filterwarnings('ignore')
UnityPy.config.FALLBACK_UNITY_VERSION = '6000.0.64f1'
source, clone, report = map(Path, sys.argv[1:])
original = UnityPy.load(str(source))
changed = UnityPy.load(str(clone))
old_objects = {o.path_id: o for o in original.objects}
new_objects = {o.path_id: o for o in changed.objects}
assert old_objects.keys() == new_objects.keys()
target = 1075999799675153378
expected = copy.deepcopy(old_objects[target].read_typetree())
f32 = lambda v: struct.unpack('<f', struct.pack('<f', v))[0]
def recolor(value, keys):
    peak = max(value[k] for k in keys)
    for key, hue in zip(keys, (.5, .1, 1.)):
        value[key] = f32(f32(f32(hue) * peak) * 1.5)
sheet = expected['m_Infos']['m_PropertySheet']
for gradient in sheet['m_Gradient']['m_Array']:
    if gradient['m_ExpressionIndex'] in (76, 81):
        for key in ('key1', 'key2'):
            recolor(gradient['m_Value'][key], 'rgb')
recolor(next(v for v in sheet['m_Vector3f']['m_Array'] if v['m_ExpressionIndex'] == 101)['m_Value'], 'xyz')
assert new_objects[target].read_typetree() == expected, 'Unexpected effect typetree change'
old_cab = b'CAB-538f044fefba298d47e176939e8e2269'
new_cab = new_objects[target].assets_file.name.encode()
assert new_cab != old_cab and len(new_cab) == len(old_cab)
bundle_tree = new_objects[1].read_typetree()
old_name = b'0fd28b293a88f62c9ce14caf0150330b.bundle'
new_name = bundle_tree['m_Name'].encode()
assert new_name == bundle_tree['m_AssetBundleName'].encode()
assert new_name == new_cab[4:] + b'.bundle'
for path_id, old_object in old_objects.items():
    if path_id == target:
        continue
    expected_raw = old_object.get_raw_data().replace(old_cab, new_cab).replace(old_name, new_name)
    assert new_objects[path_id].get_raw_data() == expected_raw, ('Other object changed', path_id)
assert any(k == '23cef6eaa5326714dafb7b4b68facb13' and v['asset']['m_PathID'] == target for k, v in bundle_tree['m_Container'])
assert [(e.path, e.guid) for e in old_objects[target].assets_file.externals] == [(e.path, e.guid) for e in new_objects[target].assets_file.externals]
result = dict(sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),
              cloneSha256=hashlib.sha256(clone.read_bytes()).hexdigest(), cloneBytes=clone.stat().st_size,
              objectCount=len(new_objects), exactExpectedEffectTree=True, otherObjectsPreserved=True,
              dependenciesPreserved=True, uniqueCabAndBundleIdentity=True,
              limitation='Unity LoadFromMemory and runtime gradient baking remain in-game checks.')
report.write_text(json.dumps(result, indent=2), encoding='utf-8')
print(json.dumps(result))
'@
    $verification = Join-Path $scratch 'verify.py'
    $python | Set-Content -LiteralPath $verification -Encoding UTF8
    & (Join-Path $repoRoot 'tools\game-inspection\Invoke-UnityPython.ps1') $verification $source $fixture (Join-Path $scratch 'unitypy-results.json')
    if ($LASTEXITCODE -ne 0) { throw 'Independent UnityPy settlement bundle verification failed.' }
    @(
        'Purpose: compact evidence for the authored managed settlement effect clone.'
        'Reproduce: powershell -NoProfile -File mods/EyesInTheDark/tools/Test-SettlementEffectBundle.ps1'
        'Retained: managed-results.txt, unitypy-results.json, and this note; successful binary fixtures are disposable.'
        'Native Unity LoadFromMemory, dependency resolution, runtime gradient baking, and visible appearance require in-game verification.'
    ) | Set-Content -LiteralPath (Join-Path $scratch 'README.txt') -Encoding UTF8
    $success = $true
} finally {
    if ($success) {
        # Only this run's known fixtures are disposable; reject links before removing any.
        foreach ($name in @('SettlementEffectBundleHarness.exe', 'clone.bundle', 'verify.py')) {
            $path = [IO.Path]::GetFullPath((Join-Path $scratch $name))
            if (!$path.StartsWith($scratch.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Cleanup path escaped its run.' }
            foreach ($ancestor in @($scratchRoot, $scratch, $path)) {
                $item = Get-Item -LiteralPath $ancestor -Force
                if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Cleanup rejected reparse point: $ancestor" }
            }
            Remove-Item -LiteralPath $path -Force
            if (Test-Path -LiteralPath $path) { throw "Fixture cleanup failed: $path" }
        }
    } else {
        @(
            'Status: failed or interrupted; fixtures retained for diagnosis.'
            'Failure: ' + [string]$Error[0]
        ) | Add-Content -LiteralPath (Join-Path $scratch 'README.txt') -Encoding UTF8
        Write-Warning "Failed settlement bundle run retained for diagnosis: $scratch"
    }
}
Write-Host "Settlement bundle checks passed; compact evidence retained at $scratch. Native-game checks remain pending."
