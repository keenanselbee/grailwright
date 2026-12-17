Archery Balance
===============

Implemented in 4.6.0 and refined in 4.6.1 and 4.6.2. Gameplay balance and the in-game lifecycle checks remain
unverified until the corresponding rows in TEST-MATRIX.md are passed.

This pass addresses the combined high-base-damage bow, advanced ammunition,
Corpsebinder/Fleetshot and weak-spot stamina build. It follows EnableItemTweaks
and Difficulty Modifiers, including borrowed-hero suspension, on every preset.
No additional setting or config reset is required.


Accepted Rules
--------------

Sixteen verified player bow templates use the explicit min/max targets in the
accepted [progression plan](archery-and-host-resolve-plan.md). Ordinary lower-tier
and heavy bows retain native damage; the previous blanket bow curve is removed.
Nine verified advanced arrow templates retain their first 10 base points and
half the excess, independently for minimum and maximum without rounding.
Scripted Death's Arrow, NPC variants and unknown templates remain native.
Normal item-level damage gains remain intact. Elemental effects, arrow recipes,
weapon requirements, draw strength and native buffs retain their normal routes.
NPC-owned weapon damage is excluded; unowned and shop item previews use the
same values as player equipment.

| Item/effect | Base bonus | Gain per internal item level |
| --- | --- | --- |
| Corpsebinder chest ranged damage | 15% | 1 percentage point |
| Corpsebinder chest stamina-cost reduction | 15% | Unchanged (native zero) |
| Corpsebinder current/legacy helm ranged damage | 10% | 0.5 percentage points |
| Corpsebinder current/legacy helm ranged critical chance | 5% | Unchanged (native zero) |
| Corpsebinder current/legacy gloves draw speed | 25% | 0.5 percentage points |
| Corpsebinder legacy gloves ranged critical chance | 10% | Unchanged (native zero) |
| Fleetshot boots ranged damage | 10% | 1 percentage point |
| Fleetshot vambraces draw speed after a dash | 40%, three seconds | Unchanged (native zero) |
| Strong Arrow ring ranged damage | 15% | 0.5 percentage points |
| Legacy Marksman's Treasure ranged critical chance | 10% | Unchanged (native zero) |
| Deadeye Bow weak-spot stat bonus | 50% | Two percentage points, capped at 100% total at internal level 25 |
| Unending Volley stamina restoration | 5/10 per arrow weak-spot hit | Talent ranks, not item levels |

Current glove critical damage, helm maximum stamina, Fleetshot movement/dash
bonuses, other rings, Unnatural Focus and Deadly Aim are not changed. The Novice
Ogre Hunter amulet's offensive effect targets two-handed polearms and remains
native. Equipment effects are qualified by exact item, graph and stat identities;
unrelated effects sharing a graph are not adjusted.


Runtime Contract
----------------

The base-damage reduction is a constant derived from the unmodified template,
subtracted only at the input to native TweakSystem.Recalculate for BaseMinDmg
and BaseMaxDmg. Native upgrade increments and saved values are never rewritten.
The original buff pipeline then applies normally. Item-stat reads invalidate
cached results when the effective gate or player/NPC ownership changes. Weak
keys retain no permanent inventory registry.

Equipment variable overrides retain native computed-variable evaluation and
tooltip localization. Deadeye caps only its computed ValueCalculated contribution
at 1.0 after native item-level evaluation, before other weak-spot stat bonuses.
Its base is 0.50 and gain is 0.02; disabling Item Tweaks restores native values
and uncapped growth even on the same equipped item. Cached equipped passives must re-evaluate their live
variables when Item Tweaks changes or a borrowed hero is entered/exited. The
native item-power subgraph is neutral for these armor and jewelry items; its
extra multipliers apply to rods, qualifying melee/shields, soul cubes and daggers.
Fleetshot status overrides resolve through the status source item, preserving
the existing three-second duration while restoring native values when disabled.
Unending Volley changes only the identified skill's RegenAmount; no new event
listener, cooldown or stamina resource is introduced.


Evidence And Verification
-------------------------

Installed 1.25 item templates, talent templates and native skill graphs confirm
the current numbers. Wyrdbone arrows have 40 base damage and craft ten at a time
from one each of Wyrd Bone, wood and feathers. BowPull charges stamina over time,
so faster drawing also reduces draw stamina per shot. Unending Volley calls a
flat stamina increase after an arrow weak-spot outcome, with rank values 10/20.

The item and talent research is under ignored .codex-temp/bow-balance-followup;
it is not a build or runtime dependency. Test-EquipmentBalanceExecutable.ps1
covers the production balance routes with doubles. A native build checks game
API compatibility. Neither proves campaign balance or replaces in-game testing
of tooltips, upgraded builds, toggles, ownership changes, status expiry and saves.
