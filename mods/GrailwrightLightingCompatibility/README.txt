Wessberg Lighting Compatibility Fix 0.1.1

Previously named Grailwright Lighting Compatibility. The internal DLL and folder
names remain GrailwrightLightingCompatibility so existing addon detection works.

An early BepInEx 5 Mono compatibility patcher for the reviewed TG All Lights Cast
Shadows, TG Contact Shadows, and TG Global Illumination parent binaries on the
reviewed Unity SceneHandle runtime. Keep the original parent mods and KS Addons.

Install GrailwrightLightingCompatibility.dll in BepInEx/patchers, not plugins.
Restart the game after installing or removing it. Remove that DLL to uninstall.
Install one copy only. It has no configuration or background activity.

The patcher preserves original parent DLLs and JSON files on disk. It repairs the
reviewed obsolete Scene.handle calls in memory before the parent initializes,
using Unity's verified integer conversion, and preserves the original JSON
directory. A parent without obsolete calls loads normally without a repair.
Unknown parent, loader, or runtime changes produce a clear log diagnosis and are
not rewritten. Addon feature compatibility is checked separately.

This candidate has isolated executable and assembly-inspection evidence only.
In-game startup, scene transitions, gameplay, and performance remain unverified.
See docs/SUPPORT.md in the source repository for exact supported identities.
