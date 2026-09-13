# Release Checklist

A mod release or Nexus file update includes Vortex staging, deployment, and
exact-release Nexus metadata promotion unless the user explicitly excludes
those steps. A request naming only the live Nexus file still includes this local
finalization. Compile-only iterations and description-only updates are separate.

1. Iterate with `tools/Build-Mod.ps1 -Mod <id>` and the relevant tests locally.
   The default build compiles and validates; it neither packages nor stages.
   Finalize the mod source version, assembly version, README, Nexus description,
   and changelog before staging.
2. Update the mod's `mod.json` version.
3. Do not use patch components of 10 or higher for Grailwright authored mods.
   Roll `X.Y.9` to `X.(Y+1).0`, such as `2.0.9` to `2.1.0`.
4. Once all required checks pass, finalize once with `tools/Build-Mod.ps1 -Mod <id> -SkipCompile -StageToVortex`; it durably stages and finalizes every registered Tainted Grail profile, including disabled selections. Pass `-VortexProfileId` only to limit that scope. Add `-StageOnly` only when deployment is intentionally deferred; it does not select a profile.
   If a `.codex-temp\locks\mod-<package>.lock` conflict appears, wait or confirm the recorded owner is stale before forcing it.
5. Confirm Vortex Development Bridge recorded staging separately from activation/deployment, then retain its returned `ZipPath` under `.vdb/release-archives`.
   The archive uses the readable display name plus version; the Vortex stage uses the immutable VDB build identity.
   Changed packaged contents after this point require a version bump and renewed checks.
   Identical retries reuse the reserved archive; do not remove reservations or old versions to bypass the guard.
6. Inspect the zip or VDB stage for one compact top-level plugin folder and the expected DLL.
   ZIP entry paths must use `/`, never `\`; the shared exporter validates this before publishing or staging.
7. Confirm the zip does not contain `src`, `tools`, `mod.json`, or
   Nexus publishing metadata such as `nexus-full-desc.txt` or `nexus-changelog.txt`.
8. For a Desktop-only zip, use `-DesktopOnly` when explicitly requested. For a local archive without staging, use `-PackageOnly -DestinationDirectory <path>`.
9. Publish and update Nexus only through `tools/Publish-NexusMod.ps1` and
   `tools/Update-NexusDescription.ps1` so `.codex-temp\locks\nexus.lock` serializes remote updates.
   Reuse the final stage's exact retained archive with `-ArchivePath <ZipPath> -SkipBuild`.
   Do not rebuild a staged release for upload. Staging, Nexus publishing, release promotion, and deployment are separate results; report pending steps accurately.
   Complete and verify Vortex release promotion after upload. If a release was
   already uploaded without local finalization, use `tools/Stage-VortexMod.ps1`
   with `-ModRoot` and `-PackageArchive` pointing to that exact verified release,
   then `tools/Promote-VortexRelease.ps1 -Mod <id> -Version <version>`.
   Verify completed stage, profile/deployment, and promotion results; a queued
   request alone does not complete the release workflow.
10. Let `Publish-NexusMod.ps1 -AddChangelog` resolve the current Nexus file-group version and collect every newer local changelog block through the upload target.
11. When more than one local version is included and the reviewed consolidation is missing or stale, review the generated candidate and save the final text as the mod's `nexus-changelog.txt`. A valid reviewed consolidation is reused without generating another candidate. Merge repeated work on the same feature into one final-state change while retaining distinct changes and still-relevant compatibility, config-reset, or migration effects.
12. Confirm the Nexus payload contains one target-version entry, no embedded version headings, no duplicate or work-in-progress lines, and no content from the already-published baseline block.
