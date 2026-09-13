# Vortex Package Layout

Grailwright exports packages in a Vortex-friendly BepInEx plugin shape:

```text
ModFolder/
  ModFolder.dll
  README.txt
  CHANGELOG.txt
```

Asset folders such as `audio/` or reticle PNG files stay beside the DLL when
the runtime expects them there.

Archive filenames use the readable mod display name plus version, such as
`Blood Magic Expansion 2.0.7.zip`. Vortex Development Bridge gives each staged
variant an immutable project/package/build ID. Grailwright reserves each staged
version for one payload; changed packaged files require a new version. Existing
historical duplicates remain untouched. The archive and staged
payload keep the compact plugin folder from `mod.json`, such as
`BloodMagicExpansion`.

Ordinary builds compile locally without staging. After verification, finalize the
package with `Build-Mod.ps1 -Mod <id> -SkipCompile -StageToVortex`; this queues one
durable VDB finish request that stages and updates every registered Tainted Grail profile,
including disabled selections, when safe. Pass `-VortexProfileId` to limit finalization to one profile.
Use `-StageOnly` with `-StageToVortex` when deployment is deliberately deferred; it never
selects a profile. `Build-All.ps1 -StageToVortex` compiles and packages every selected mod first,
then queues one finish-batch request; it never deploys one mod while another still fails.
The package stage lock serializes version reservation and queueing. The guard
checks file names and SHA-256 contents, so ZIP timestamps and entry order do not
create a new version. A matching retry reuses the exact retained archive.

Keep `.vdb/staged-versions`, `.vdb/release-archives`, and `.vdb/stage-receipts`
outside scratch cleanup. The returned `ZipPath` identifies the retained archive
to publish with `-ArchivePath <path> -SkipBuild`. Publication also checks an
existing staged-version reservation before uploading. Missing or changed retained
archives require restoration of the exact bytes or a new version.

ZIP entry paths use the standard `/` separator even when packages are built on
Windows. This lets Linux-native mod managers extract the same folder structure
that Windows and Vortex see instead of creating flattened filenames containing
backslashes. The shared exporter validates this before accepting an archive.

Repository-only content such as `src/`, `tools/`, `mod.json`, and
`nexus-full-desc.txt` or `nexus-changelog.txt` is not included in release zips.
Nexus descriptions and consolidated release text are publishing source, not
runtime install payload.

Vortex should install the package as a BepInEx plugin mod so the payload lands
under:

```text
BepInEx/plugins/ModFolder/
```

`vdb.json` declares every authored package with one stable automation identity,
one canonical Vortex `logicalFileName`, the explicit default BepInEx plugin type,
its Nexus page/file-group identity when published, and `stage-only` activation.
The logical filename matches the established Nexus family name so development,
test, and published versions stay in one Vortex group. VDB ownership and build
selection continue to use `vdbProjectId`, `vdbPackageId`, and `vdbBuildId`; tools
must not infer ownership from the visible group name alone. Final staging invokes
the versioned VDB client,
which snapshots the prepared layout and asks the installed VDB extension to copy,
register, and verify it through Vortex. The local build receives a stable logical
filename and configured Nexus page ID but remains source `other` with publication
state `local`; it never receives a Nexus file ID.

The ignored `.vdb/stage-receipts` directory is durable local identity, not build
scratch. Keep it when cleaning `.codex-temp`. Grailwright still reads the former
`.codex-temp/vdb-stage-receipts` location as a historical receipt compatibility
fallback.

After an exact archive is published, `Publish-NexusMod.ps1` queues a
receipt-backed VDB promotion. The extension verifies the staged payload, imports
or reuses the exact archive through Vortex, and upgrades that version with its real
Nexus file ID, archive hash and size, and archive link. The folder name remains
an immutable VDB build ID; grouping and Nexus source identity live in Vortex
attributes instead of the folder name.
Promotion waits for the exact stage to complete. A receipt-backed retry can be
requested later with `tools/Promote-VortexRelease.ps1`; it does not publish or
upload a Nexus version.

Run `tools/Update-VortexStagedModGrouping.ps1` to register the current project
catalog. Its guarded repair mode may reconcile grouping metadata only for exact
VDB-owned project/package records. A legacy Nexus version or retained
`grailwright-local` stage is eligible for exclusive version switching only when its
game, canonical logical filename, recognized source, and configured Nexus page ID
all match; ambiguous or same-name records remain
untouched and stop the operation. Historical staging folders, queues, and receipts
are never renamed, deleted, or adopted by grouping repair. Run `tools/Test-VortexCollectionReadiness.ps1`
before updating a collection. It reads the active profile through VDB and fails
closed when an enabled Grailwright build is still local rather than an exact
promoted Nexus release.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Update-VortexStagedModGrouping.ps1 -Mod BattlecryVoiceTuner -Repair
```

The one-time legacy migration is complete. Its recovery boundaries and retained
local data are recorded in [Vortex migration retirement](vortex-migration-retirement.md).
