Wyrd Sight Addon Test Matrix
===========================

Version 1.2.9 supports the inspected Wyrd Sight 1.2.0 and 1.3.0 Mono contracts.
Automated checks use the actual adapter and plugin lifecycle with engine doubles.
They verify behavior, not Unity execution, Harmony binding, visual fidelity, or
gameplay. Metadata checks inspect the retained parent DLLs without executing them.
No gameplay result is inferred from an automated pass.

Run from the repository root:

```powershell
.\mods\KSAddons\KSWyrdSightAddon\tools\Test-WyrdAdapterExecutable.ps1
.\tools\game-inspection\Invoke-UnityPython.ps1 .\mods\KSAddons\KSWyrdSightAddon\tools\verify-parent-metadata.py
.\tools\Build-Mod.ps1 -Mod WyrdSightAddon
```

The executable check compiles unchanged production source with deterministic
engine doubles and uses a unique repository scratch directory, removed on success.
The metadata check requires the local retained 1.2.0 and 1.3.0 staging DLLs at
their recorded locations and checks their SHA256 identities first. It checks
static/instance shape, exact signatures, writable raw state, config field types,
and required key strings. Constructor config binding was also inspected in the
retained decompilations; runtime config availability is checked by the adapter.
Neither automated check launches the game or writes live configuration.


Release Smoke
-------------

Use a separately authorized disposable save and intentional mod selections.
Keep comparison saves untouched. Restart between parent-version comparisons.
Record the addon and parent versions, selected settings, and log for each run.

| ID | Check and expected result | Status |
| --- | --- | --- |
| WYRD-01 | With parent Start Enabled off, press Highlight Key. One pulse starts, repeated presses extend it, and logical expiry turns it off once. | Not run |
| WYRD-02 | In 1.3.0, verify Wyrdnight, glow invalidation, and enabled/disabled notifications. Repeat with notifications disabled and a different notification type. | Not run |
| WYRD-03 | Observe the parent's default four-second item fade after logical expiry. Quest outlines disappear at logical off; no second off toggle reactivates either parent version during fading. | Not run |
| WYRD-04 | Test Start Enabled and an externally enabled raw toggle. The addon does not acquire it or turn it off. With parent Enabled off, quest outlines stay off and the raw external state is preserved. | Not run |
| WYRD-05 | Use illegal-item and storage-dump hotkeys separately and while Highlight Key is pressed, including all keys bound identically. Each native auxiliary command occurs once. | Not run |
| WYRD-06 | At menus or transitions without a Hero, keys do nothing. An owned off attempt waits and retries within its configured bound; repeated diagnostics do not flood the log. | Not run |
| WYRD-07 | Load another disposable save or change full scenes during a pulse. Quest resources clear, and the new parent's Start Enabled state remains external to the addon. | Not run |
| WYRD-08 | Disable the addon setting during a pulse and disable quest highlights separately. Owned state and outlines clean up; disabling only the addon restores native highlight-key behavior. | Not run |
| WYRD-09 | Check Thorough, Balanced, and Precise quest highlighting near known available, blocked, and uncertain quest givers. Outlines return on each pulse without stale poses or duplicate scans. | Not run |
| WYRD-10 | With the shadows addon enabled intentionally, protected Wyrd lights retain their parent behavior during repeated pulses and scene changes. | Not run |


Automated Coverage
------------------

The executable harness covers both API shapes, invalid return/parameter/static
signatures, absent members or config entries, no-Hero transitions and auxiliary
input, disabled-parent raw versus active state, external and Start Enabled
ownership, repeated extension, expiry, legacy visual fade, native notification
preference, overlapping auxiliary keys, changed Highlight Key, scene reset,
disable and unload, transition rollback, retry delay and cap, quest gating, and
one warning followed by native input for an unsupported contract.

Off failures restore the previous raw state and retry only to the configured
limit. If no Hero exists or side effects keep failing, the addon eventually
releases ownership and leaves the parent alone. Teardown cannot safely force a
native transition without a Hero; the parent's scene reset supplies the next
Start Enabled state. These cases require the gameplay checks above.
After retry exhaustion or a runtime contract fault, addon behavior stays inactive
for that parent instance and native input resumes on the next key press. The
failing current press is consumed so native code cannot toggle a second time
after a partially completed transition or auxiliary command.
