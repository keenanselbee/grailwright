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
variant an immutable project/package/build ID so distinct development payloads
can coexist even when their version label is the same. The archive and staged
payload keep the compact plugin folder from `mod.json`, such as
`BloodMagicExpansion`.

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
must not infer ownership from the visible group name alone. Ordinary builds invoke
the versioned VDB client,
which snapshots the prepared layout and asks the installed VDB extension to copy,
register, and verify it through Vortex. The local build receives a stable logical
filename and configured Nexus page ID but remains source `other` with publication
state `local`; it never receives a Nexus file ID.

The ignored `.vdb/stage-receipts` directory is durable local identity, not build
scratch. Keep it when cleaning `.codex-temp`. Grailwright still reads the former
`.codex-temp/vdb-stage-receipts` location as a migration fallback.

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

For an unacknowledged legacy Nexus promotion, use
`tools/Migrate-VortexLegacyReleases.ps1` without `-Apply` first. Its VDB dry run
requires exact live `grailwright-local` attributes, staged-folder identity, archive
SHA-256/MD5/size, immutable release receipt, Nexus page/file-group/file IDs, and a
byte-for-byte ZIP/staging inventory match. When the retired workflow created the
exact folder but never consumed its grouping request, the signed migration receipt
may instead accept a wholly absent four-field identity tuple; a partial or
conflicting tuple is never accepted. In that case, Vortex's metadata lookup must
return exactly one archive with the receipt's MD5 and size and no attribution;
ambiguous or partly attributed results are rejected. Apply mode repeats that preflight and updates
only supported Nexus metadata and archive linkage. It never changes profile
enablement, deployment, staging folders, or VDB ownership.

This migration path was live-qualified on 2026-09-11. All 21 exact receipt-backed
candidates passed preflight; 20 remaining records were migrated and Soul and Service
3.7.3 was recognized as already migrated. A second full dry run reported all 21 as
`already-migrated` with zero layout differences. All staged versions and the Test
profile's enabled set were retained, while 44 ambiguous historical records remained
outside the migration scope.
