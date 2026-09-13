# Vortex Migration Retirement

The legacy Grailwright Nexus Metadata extension and its receipt-backed migration
tool were retired after the Vortex Development Bridge cutover. This note records the
recovery boundary without providing a replay workflow.


Migration Closeout
------------------

The pre-cleanup Grailwright commit was `0275bed`. The Vortex Development Bridge
recovery point is `8b0e0a5`.

On 2026-09-11, all 21 exact receipt-backed candidates passed migration preflight.
Twenty remaining records were migrated, while Soul and Service 3.7.3 was already
migrated. A second full dry run reported all 21 as `already-migrated` with zero
layout differences. Staged versions and the Test profile's enabled set were retained.

Forty-four ambiguous historical records were outside that migration scope. They stay
unadopted and must remain untouched by normal grouping repair or collection work.


Retained Local Data
-------------------

Keep the ignored `.vdb/stage-receipts` directory as durable build-to-release identity.
The VDB client also continues to read the former ignored
`.codex-temp/vdb-stage-receipts` location for historical receipt compatibility. Do
not delete either receipt location during routine cleanup.

The legacy Vortex metadata state remains under
`%APPDATA%\Vortex\grailwright-nexus-metadata`. It is retained as historical evidence;
this retirement does not rename, delete, alter, or replay its queues, acknowledgements,
archives, staging folders, or Vortex profile state.
