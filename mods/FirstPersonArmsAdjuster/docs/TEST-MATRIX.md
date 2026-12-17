First Person Arms Adjuster Test Matrix
=====================================

Focused release checks for 1.0.5. Automated fixtures model animation between
Update and LateUpdate; they do not establish Unity runtime or visual results.

Automated Checks
----------------

| ID | Check | Status |
|---|---|---|
| FPAA-EFFECT-01 | Production Update/LateUpdate and effect-state regression: animated/static roots, changing offsets, transformed parents, repeated/interrupted renders, cleanup and reactivation | Passed: 744 assertions |
| FPAA-EFFECT-02 | Existing native first-person rendering compatibility contracts | Passed |

Release Smoke Tests
-------------------

| ID | In-game check and expected result | Status |
|---|---|---|
| FPAA-MAGIC-01 | Blood/Life Transfusion in each hand and dual wield: idle, repeated quick casts, held charge, cancellation and recovery stay aligned at magic offsets 0 and 0.30 m | Not tested |
| FPAA-MAGIC-02 | Other spell families: repeat idle, charge, release and cancellation with horizontal/vertical offsets; no displaced particles or trail hitches | Not tested |
| FPAA-MAGIC-03 | Equip/unequip, load, perspective changes and FPAA disable/re-enable restore effects without drift | Not tested |
| FPAA-MAGIC-04 | Spell aiming/hits and Blood Magic Expansion's separate hand light retain correct behavior | Not tested |
