Lighting Compatibility Evidence
===============================

Current package name: Wessberg Lighting Compatibility Fix 0.1.1. This naming
update retains the internal assembly, installation identity, and repair logic
tested below. Version 0.1.0 and its deployed payload remain retained.

Publishing scope: the user supplied Nexus file-group ID `8333865`, short file ID
`b7qF9sgKQ`, and unique mod ID `25280177504481` on November 7, 2026, for the
Miscellaneous file on KS Addons (game-scoped mod ID `225`). These identifiers
come from the supplied Nexus file-info screenshot; they do not verify an uploaded
version or archive hash. Keep this file out of the shared KS Addons page description,
as requested. File updates must not publish this package's short-description draft
as the shared page description.

Candidate 0.1.0, inspected and tested November 7, 2026. This is an early
BepInEx 5 Mono patcher, installed once under `BepInEx/patchers`. The ordinary
parent-plus-addon model remains in use; this shared prerequisite changes the
load-time repair location. Parent DLLs and JSON files remain unchanged on disk.

The installed preloader scans `Paths.DllSearchPaths` (normally Managed), so a
patcher's `TargetDLLs` cannot select plugin assemblies. Its `Finish` callback
runs after patched Managed assemblies load, before the later Chainloader plugin
loop. This patcher uses that callback to install one startup-only redirection of
the reviewed `Chainloader.Start` call to `Assembly.LoadFile(string)`.

The original managers call the removed `int Scene.get_handle()` in `Awake`,
before a normal hard-dependent addon initializes. Installed HarmonyX cannot
repair that missing member with a normal MethodInfo-based transpiler: the actual
Mono runtime supplies a null operand, and .NET Framework prepares the broken
original before the transpiler executes. No manual lifecycle replay is used.


Reviewed identities
-------------------

All parent assembly versions are `1.0.0.0`; package labels are not trusted as
repair eligibility. GUID, exact file hash, all scene call sites, and the original
assembly-location expression must match before a parent is rewritten.

| Parent | Embedded plugin version | MVID | SHA-256 |
| --- | --- | --- | --- |
| TG All Lights Cast Shadows | 1.2.0 | f0ab6269-e1f5-4df2-b5af-cdd832fbbe9e | E33E356C19412128C94ED2C7E1F3CE084E4F138C8D096D995EBE54407A71E262 |
| TG Contact Shadows | 1.0.0 | 9b8d2318-ef40-4727-b4e6-413afab8d680 | BD295BA8731502CF1013B4D7A5595362B4BDE61492B0DB7FF072AA5780410809 |
| TG Global Illumination | 1.0.0 | b9d31a1f-4178-4deb-b6a3-16a2c599963a | 474975A8B0968175B92DE4AFC9C1634DE095159FECB32BEF2833303D7BEEC056 |

Reviewed runtime: `UnityEngine.CoreModule`, version `0.0.0.0`, MVID
`ca6db18f-4cb5-415a-9a90-1e2da66b6973`, SHA-256
`C7DCC8ECB507AD2422819075F744C2F7D6ED24BE358C1D700A5495A599088FF8`.
Its `SceneHandle.op_Implicit(SceneHandle)` returns the underlying `EntityId` as
an integer. `EntityId` has a four-byte sequential layout and integer storage;
its implicit conversion reads that integer directly. The repair uses this
runtime-defined conversion and performs no hash-based identity or truncation.

The loader gate also requires these exact installed hashes:

| Component | SHA-256 |
| --- | --- |
| BepInEx.dll | 9FE4A88D4F949FCDB3222A05C1902FEC94F99655501E5EB60408543492CE9884 |
| BepInEx.Preloader.dll | 9AB1376BB0D4CA87B6B63D493D3FFD5F025E94AC401D47243F0E46FD771909BD |
| 0Harmony.dll, assembly version 2.9.0.0 | 1A21CC03424FC82C3DD1346905D16494536B9595AE4162228D99FB7C285C1031 |


Repair and handoff
------------------

All Lights and Contact have one obsolete getter in `Awake` and two in `Update`.
Global Illumination has one in each. A recursive all-type scan found no other
obsolete Scene getter calls, including cooldown and apply methods. Each parent
has exactly one `Assembly.Location` read, in `Plugin.InitializeCommon`, and no
`Assembly.CodeBase` reads. That location expression is replaced in memory with
the original canonical file path, preserving the parent's JSON directory.
No global Assembly property patch is required. Branches in edited methods are
widened before serialization to preserve valid targets after insertion.

A parent without obsolete calls passes through `Assembly.LoadFile` without a
repair or path rewrite. This establishes only that this repair is unnecessary;
the addon still validates its feature contracts. Unknown broken parents, changed
runtime/loader binaries, duplicate prior assembly loads, and unexpected call
sites are rejected. The patcher neither reloads an initialized parent nor retries
its lifecycle. Removing the patcher requires a restart and restores normal
original-file loading; it has no persistent parent state to roll back.

Addons can query
`GrailwrightLightingCompatibility.LightingCompatibilityPatcher.IsRepaired(Assembly)`
and `GetRepairStatus(Assembly)`. The marker belongs to the exact repaired Assembly
instance, not its filename or version label.


Verification and remaining gates
-------------------------------

Run from the repository root:

```powershell
.\mods\GrailwrightLightingCompatibility\tools\Test-ParentSceneCompatibility.ps1
.\tools\Build-Mod.ps1 -Mod GrailwrightLightingCompatibility
.\tools\Test-ModVersionConsistency.ps1 -Mod GrailwrightLightingCompatibility
```

The contracts embed the installed Mono DLL in an isolated scratch host; they do
not launch the game. They execute authored old/new API fixtures, preserve parent
JSON paths, reject changed call counts without partial edits, compile the actual
installed loader redirection, test the complete early initialization gate and
idempotence, pass through a valid authored native-fixed parent, reject an
unreviewed same-label parent, and validate all three real repaired parents with
the current addon admission helper. All six real `Awake`/`Update` methods JIT
compile, duplicate loads reuse the same Assembly, and disk originals are checked
unchanged. The same admission helper rejects all three original broken parents.

The embedded host has no Unity player to register native internal calls, so JIT
inspection prints expected native-call warnings. Those warnings do not establish
an installation mismatch and do not represent gameplay results. Actual in-game
startup, native-fixed upstream releases, toggles, JSON reload, additive scenes,
transitions, restoration, simultaneous addons, and performance remain unverified.
No live installation, Vortex staging, deployment, publication, or remote CI was
performed for this candidate.
