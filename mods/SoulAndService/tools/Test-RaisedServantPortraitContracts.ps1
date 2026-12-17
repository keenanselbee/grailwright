$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (
    Join-Path $modRoot "src\SoulSalvageRuntime.cs") -Raw
$portraitSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\RaisedServantPortraitRuntime.cs") -Raw
$manifest = Get-Content -LiteralPath (Join-Path $modRoot "mod.json") -Raw
$mapping = Get-Content -LiteralPath (
    Join-Path $modRoot "icons\raised-servants\MAPPING.md") -Raw
$readme = Get-Content -LiteralPath (
    Join-Path $modRoot "README.txt") -Raw
$nexus = Get-Content -LiteralPath (
    Join-Path $modRoot "nexus-full-desc.txt") -Raw

$fallbackKey = "759a3e6e96ddae742ab8cde19fae42f0"
$reviewedOrdinaryMappings = @{
    # Deranged infantry, archers, and their Stronghold variants lack native icons.
    'cd607ea044fdfd04aab5a842cba1dea8' = 'humanoid_melee.png'
    'e5c7760bf65f215469efca6b005199e0' = 'humanoid_heavy.png'
    '9257184245e8d194084131804ffe6f1b' = 'humanoid_ranged.png'
    'f164d147c7a02eb4fae235378c1eb6bc' = 'humanoid_ranged.png'
    '7d21b31eb69468343b15cc12bebbe92b' = 'humanoid_melee.png'
    'd9c8a672c9512a34cb38f59f44d69186' = 'humanoid_heavy.png'
    '8c9f2039c1cdcb341b288e67631a8b1b' = 'dark_priestess.png'
    'b0dfb29a5c3533d468a20925cc91c71e' = 'poisoned_warrior_two_handed.png'
    '22795659916e87c4a8b103b2f3c745c0' = 'archivist.png'
    '262e3fd6c07048c419f025b4fa3c1d1a' = 'archivist.png'
    'cdd32deb79c2051469b1e7581fd4f0f3' = 'bee_swarm.png'
    'b14aa81065cd7314bab4ae8add5871fb' = 'humanoid_caster.png'
}
foreach ($entry in $reviewedOrdinaryMappings.GetEnumerator()) {
    $expected = '"' + $entry.Key + '", "' + $entry.Value + '"'
    if (!$portraitSource.Contains($expected)) {
        throw "Reviewed ordinary portrait mapping is missing: $expected"
    }
    if (!(Test-Path -LiteralPath (Join-Path $modRoot ('icons/raised-servants/' + $entry.Value)))) {
        throw "Reviewed portrait asset is missing: $($entry.Value)"
    }
}
foreach ($required in @(
    "using Awaken.TG.Assets;",
    "private const string GenericRaisedServantPortraitKey =",
    "`"$fallbackKey`";")) {
    if (!$source.Contains($required)) {
        throw "Raised-servant portrait source is missing: $required"
    }
}

$helperMatch = [regex]::Match(
    $source,
    '(?s)private static bool EnsureRaisedServantPortrait\(.+?(?=\r?\n\s*private static bool TryFindEligibleCorpse\()')
if (!$helperMatch.Success) {
    throw "EnsureRaisedServantPortrait was not found."
}

$helper = $helperMatch.Value
foreach ($required in @(
    "npc.NpcIcon",
    "portrait.IsSet",
    "portrait.arSpriteReference =",
    "new ARAssetReference(GenericRaisedServantPortraitKey)")) {
    if (!$helper.Contains($required)) {
        throw "Raised-servant portrait helper is missing: $required"
    }
}

if ($source -notmatch '(?s)TryRaiseCorpse\(.*?raised = RestoringOrderRuntime\.CreateServantLocation\(spawnTemplate, source\.Coords, source\.Rotation\);.*?bool usedFallbackPortrait = EnsureRaisedServantPortrait\(raisedNpc\);.*?npc = SummonUtils\.InitializeSummon\(') {
    throw "Raised-servant portrait fallback must run after the instance spawns and before hero-summon initialization."
}

if ($source.Contains("NpcAttachment.NpcIcon") -or
    $source.Contains("source.Template.NpcIcon")) {
    throw "Raised-servant portrait fallback must not mutate shared NPC attachments or templates."
}

foreach ($required in @(
    'RaisedServantPortraitRuntime.TrackRaisedServant(npc)',
    '.GetAssignedPortraitFilename(raisedNpc)',
    'RaisedServantPortraitRuntime.Patch(_harmony)',
    'RaisedServantPortraitRuntime.Shutdown()')) {
    if (!$source.Contains($required) -and
        !(Get-Content -LiteralPath (Join-Path $modRoot "src\SoulAndService.cs") -Raw).Contains($required)) {
        throw "Custom raised-servant portrait lifecycle is missing: $required"
    }
}

if ($portraitSource -notmatch '(?s)GetAssignedPortraitFilename\(NpcElement npc\).*?Assignments\.TryGetValue\(npc, out assignment\).*?assignment\.Filename' -or
    $source -notmatch '(?s)nativeSpawnPortrait=.*?generic-skeleton-summon.*?finalHudPortrait=.*?custom:.*?customHudPortrait.*?generic-skeleton-summon.*?native') {
    throw "Raised-servant diagnostics must distinguish the native spawn fallback from the final custom HUD portrait."
}

foreach ($required in @(
    'typeof(SpriteReference)',
    'nameof(SpriteReference.RegisterAndSetup)',
    'VHeroSummonPreview preview = owner as VHeroSummonPreview',
    'Assignments.TryGetValue(npc, out assignment)',
    'ImageConversion.LoadImage(texture, bytes, true)',
    'texture.filterMode = FilterMode.Trilinear;',
    'image.sprite = sprite',
    'afterAssign(image, sprite)',
    'Path.Combine(',
    '"icons"',
    '"raised-servants"')) {
    if (!$portraitSource.Contains($required)) {
        throw "Custom raised-servant portrait runtime is missing: $required"
    }
}

if ($portraitSource -notmatch '(?s)new Texture2D\(\s*2,\s*2,\s*TextureFormat\.RGBA32,\s*true\)') {
    throw "Raised-servant portraits must retain a mip chain for clear HUD minification."
}
if ($portraitSource.Contains('texture.filterMode = FilterMode.Bilinear;')) {
    throw "Raised-servant portraits must not use non-mipmapped bilinear HUD minification."
}

$portraitMappings = @{}
$mappingMatches = [regex]::Matches(
    $portraitSource,
    '\{\s*"(?<guid>[0-9a-f]{32})",\s*"(?<file>[^"]+\.png)"\s*\}')
foreach ($match in $mappingMatches) {
    $guid = $match.Groups['guid'].Value
    $filename = $match.Groups['file'].Value
    if ($portraitMappings.ContainsKey($guid)) {
        throw "Raised-servant portrait mapping duplicates template GUID $guid."
    }
    $portraitMappings[$guid] = $filename
}
if ($portraitMappings.Count -lt 150) {
    throw "Raised-servant portrait coverage unexpectedly regressed to $($portraitMappings.Count) exact mappings."
}

foreach ($entry in $portraitMappings.GetEnumerator()) {
    $iconPath = Join-Path $modRoot ("icons\raised-servants\" + $entry.Value)
    if (!(Test-Path -LiteralPath $iconPath -PathType Leaf)) {
        throw "Mapped raised-servant portrait is missing: $iconPath"
    }
    if (!$mapping.Contains('`' + $entry.Value + '`')) {
        throw "Raised-servant portrait mapping documentation is missing $($entry.Value)."
    }
}

$minibossSourceMatch = [regex]::Match(
    $source,
    '(?s)ReanimatableMinibossTemplateGuids\s*=.*?\{(?<body>.*?)\};')
if (!$minibossSourceMatch.Success) {
    throw "ReanimatableMinibossTemplateGuids was not found."
}
$minibossGuids = [regex]::Matches(
    $minibossSourceMatch.Groups['body'].Value,
    '"(?<guid>[0-9a-f]{32})"') |
    ForEach-Object { $_.Groups['guid'].Value }

$expectedMinibossPortraits = @{
    '8a709501a390f4141baa2bc4dcfef4ab' = 'blood_abomination.png'
    '86fe83f56653eb44497ebc6526f8e93e' = 'rootambusher.png'
    '8ae71a8c2d8cd094489cd0f3bef79b43' = 'ogre_forlorn.png'
    '9f14199b71fc33847babc9df3ac610fd' = 'sleepwalker.png'
    '3c9102f4f0e54434eb8be984bf10bf02' = 'ice_weavers_champion.png'
    # Documented sharing: the census confirms Archspire uses Blood Abomination.
    'afe81c0ae17b3f2488f11872c71722cc' = 'blood_abomination.png'
    '148d1f3c9ae0dbe43849753a144a0ccf' = 'wight.png'
    'c58abbec6fa7f294f92084481a6b3988' = 'cairnguard.png'
    '7610c7b2cb3e90d4f951c62e7d640b16' = 'reefback_fleshtree.png'
    'ac9330736104895449a94ed80309fc45' = 'ogre_cuanacht.png'
    '700f1027ba90b464581e5b49f3208e2d' = 'eldritch_reaver.png'
    '9220824b875fcec438769c4c0d58e77c' = 'fae_sin.png'
    '12ef9ba53b049af499d0b743a9141e07' = 'rootambusher_forlorn.png'
    '61f291a7f98df8d46816af23bad76acb' = 'rootambusher_stronger.png'
    '53043da3f5163ac44ac2b2283ceabeb9' = 'tibby.png'
    '81599521c97a7f84592b338f743cb49d' = 'elemental_golem_fire.png'
    '4ac50927d38ade84eb1c1d7acc2ee1f0' = 'elemental_golem_ice.png'
    '22def49c0a7df6f4cb29835d3cd8dafc' = 'elemental_golem_lightning.png'
    'f8ac21b096f2fc94f82b337ccf04acfb' = 'elemental_golem_poison.png'
    '047c5028d57a6244e8b65ef839c90961' = 'drowner_knight.png'
    'a2ab5d1f3714248488c82c2601be4485' = 'drowned_knight_female.png'
    '3756f86fde1e5e6468b09ac83dc509a4' = 'scion_of_the_depths.png'
    'dde7bff2db17cab46b07ef1e2e35683f' = 'scion_of_the_depths.png'
}

if ($minibossGuids.Count -ne 23 -or
    $expectedMinibossPortraits.Count -ne 23) {
    throw "The enabled and provisional miniboss portrait roster must contain exactly 23 template GUIDs."
}

$allowedSharedMinibossPortraits = @{
    # Extracted visual asset 4f1a292155031e741bc29b7cfe221089.
    'blood_abomination.png' = @(
        '8a709501a390f4141baa2bc4dcfef4ab',
        'afe81c0ae17b3f2488f11872c71722cc')
    # Extracted visual asset fe30cf9e996efc8469a32ce74facbd68.
    'scion_of_the_depths.png' = @(
        '3756f86fde1e5e6468b09ac83dc509a4',
        'dde7bff2db17cab46b07ef1e2e35683f')
}
$sharedMinibossPortraitGroups = @(
    $expectedMinibossPortraits.GetEnumerator() |
        Group-Object Value |
        Where-Object { $_.Count -gt 1 })
if ($sharedMinibossPortraitGroups.Count -ne
    $allowedSharedMinibossPortraits.Count) {
    throw 'Unexpected raised-miniboss portrait sharing was introduced.'
}
foreach ($group in $sharedMinibossPortraitGroups) {
    if (!$allowedSharedMinibossPortraits.ContainsKey($group.Name)) {
        throw "Distinct miniboss visuals unexpectedly share $($group.Name)."
    }
    $actualGuids = @($group.Group | ForEach-Object { $_.Key } | Sort-Object)
    $allowedGuids = @($allowedSharedMinibossPortraits[$group.Name] | Sort-Object)
    if (($actualGuids -join ',') -ne ($allowedGuids -join ',')) {
        throw "The proven exact-visual sharing group for $($group.Name) changed."
    }
}

foreach ($guid in $minibossGuids) {
    if (!$portraitMappings.ContainsKey($guid)) {
        throw "Reanimatable miniboss is missing an exact portrait mapping: $guid"
    }
    if (!$expectedMinibossPortraits.ContainsKey($guid)) {
        throw "Reanimatable miniboss mapping is not documented by this contract: $guid"
    }
    if ($portraitMappings[$guid] -ne $expectedMinibossPortraits[$guid]) {
        throw "Reanimatable miniboss maps to unexpected art: $guid -> $($portraitMappings[$guid])"
    }
}
foreach ($guid in $expectedMinibossPortraits.Keys) {
    if ($minibossGuids -notcontains $guid) {
        throw "Stale miniboss portrait contract entry: $guid"
    }
}

foreach ($required in @(
    'src/RaisedServantPortraitRuntime.cs',
    'UnityEngine.ImageConversionModule.dll',
    'UnityEngine.UI.dll')) {
    if (!$manifest.Contains($required)) {
        throw "Soul and Service manifest is missing portrait runtime input: $required"
    }
}

foreach ($icon in @($portraitMappings.Values | Select-Object -Unique)) {
    $iconPath = Join-Path $modRoot ("icons\raised-servants\" + $icon)
    $bytes = [System.IO.File]::ReadAllBytes($iconPath)
    if ($bytes.Length -lt 24 -or
        $bytes[0] -ne 0x89 -or $bytes[1] -ne 0x50 -or
        $bytes[2] -ne 0x4E -or $bytes[3] -ne 0x47) {
        throw "Raised-servant portrait is not a valid PNG: $iconPath"
    }
    $width = [System.Net.IPAddress]::NetworkToHostOrder(
        [BitConverter]::ToInt32($bytes, 16))
    $height = [System.Net.IPAddress]::NetworkToHostOrder(
        [BitConverter]::ToInt32($bytes, 20))
    if ($width -ne 512 -or $height -ne 512) {
        throw "Raised-servant portrait must be 512x512: $iconPath is ${width}x${height}."
    }
}

foreach ($required in @(
    "native NPC portrait",
    "vanilla skeleton-summon portrait")) {
    if (!$readme.Contains($required)) {
        throw "Installed README is missing portrait behavior: $required"
    }
}

foreach ($required in @(
    "native NPC portrait",
    "vanilla skeleton-summon portrait",
    "summon HUD always has a valid image")) {
    if (!$nexus.Contains($required)) {
        throw "Nexus description is missing portrait behavior: $required"
    }
}

Write-Host "Soul and Service raised-servant portrait contracts passed."
