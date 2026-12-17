Proposed Weapon Balance List
============================

Review date: 2026-09-16. Proposal only; this list enables no gameplay changes.
See the [scaling investigation](weapon-effect-scaling-review.md) for extraction
methods, native calculations, implementation boundaries and required tests.


Recommended Scope
-----------------

The [minimal balance proposal](minimal-item-balance-proposal.md) now supersedes
this inventory as the recommended intervention shortlist. This document remains
a record of candidate mechanics, not a list of approved nerfs.

Subsequent [community research](community-weapon-balance-research.md) prioritizes
The Lightning and lowers Exploding Morgenstern to a reserve candidate because
specific player complaints were not found for the latter. It also identifies
sneak/critical combinations and Anchor for separate investigation outside this
narrow rule. Retain the existing Tainted Greataxe correction. Keep Stormbringer
native, as explicitly requested.
The remaining names below are lower-priority candidates, effects awaiting
classification, or exclusions; this is not a recommendation to nerf them all.

For an approved effect, retain its base percentage of rolled weapon damage and
remove only that percentage's item-level gain. Ordinary weapon damage continues
to improve, so the special effect still gets stronger. Preserve trigger chance,
areas, target counts, critical behavior, status consumption and other parameters.

All level columns below use internal item level L, including NG+ contributions.
They are not necessarily the visible upgrade suffix. A fixed coefficient also
removes its NG+ growth, which needs explicit balance testing. No +5 item cap is
proposed. Static evidence establishes scaling paths, not that a weapon is
overpowered or even obtainable in the current game.


Confirmed Percentage-Based Special Damage
----------------------------------------

Percentages below multiply rolled weapon damage before other effect processing.
Native values are separate from existing Steel and Bone overrides.

| Weapon | Native L=0 / L=5 / L=10 | Proposed fixed coefficient | Recommendation |
| --- | --- | --- | --- |
| The Lightning | 120% / 170% / 220% | 120% | First test candidate: substantial additional coefficient growth on its on-hit area effect. |
| Exploding Morgenstern | 100% / 125% / 150% | 100% | Reserve test candidate: on-kill area effect, without comparable community evidence of excessive power. Preserve independent status buildup of `200 + 15L`. |
| Tainted Greataxe of the Four Afflictions | 200% / 250% / 300% per consumed status | Existing 150% | Already corrected. Retain 150% and bounded status fractions; do not raise it to the native 200% base or apply another reduction. |
| Surgecaller | 200% / 205% / 210% | 200%, if later justified | Low priority. Small coefficient gain on its status-consumption effect; leave unchanged initially. |
| Verdigris Blade | 200% / 205% / 210% | 200%, if later justified | Low priority, with the same small gain and status-consumption graph. Leave unchanged initially. |

At L=5, fixing the first two at their base coefficients reduces those effects
by 29.4% and 20%, respectively, compared with native scaling at the same weapon
damage. Surgecaller and Verdigris Blade would lose only about 2.4%. These are
effect-damage comparisons, not reductions in total build DPS. Trigger frequency
and ordinary attacks can make the practical impact quite different.


Delayed Critical-Hit Effects: Verify Before Including
---------------------------------------------------

These use the on-critical-hit spawn-location graph. The parent graph multiplies
the calculated coefficient by native damage bounds and passes those values to
the spawned location. Final damage consumption by the spawned object and
in-game availability still need verification. Do not enable these entries
based only on their variable names or shared graph.

| Weapon | Native L=0 / L=5 / L=10 | Candidate fixed value after verification |
| --- | --- | --- |
| Star Catcher | 200% / 210% / 220% | 200% |
| Black Iron Mace | 200% / 210% / 220% | 200% |
| Heavy War Pick | 200% / 210% / 220% | 200% |
| War Pick | 200% / 210% / 220% | 200% |
| The Firm Hand | 200% / 210% / 220% | 200% |
| Crescent Halberd | 400% / 410% / 420% | 400% |

The Firm Hand localizes two distinct templates with identical formulas:
`ItemTemplate_Weapon_1H_Mace_Medium_Tier5_Mace19_Yeet` and
`ItemTemplate_Weapon_1H_Mace_Medium_Tier5_TheFirmHand_Yeet`. Neither asset path is
explicitly marked unused, but that does not establish availability. Resolve
each template separately; never target only the display name. This is one
localized name in the list, not proof of two obtainable weapons.


Conditional Hit Bonuses: Separate Review
---------------------------------------

These modify an existing damage event rather than producing the same kind of
separate special-damage packet. Hold them outside the initial implementation.
Values are bonus fields, not final percentages of total weapon damage.

| Weapon | Native bonus field at L=0 / L=5 / L=10 | Possible later treatment |
| --- | --- | --- |
| Lover's Lament | +30% / +35% / +40% | Review whether fixing the conditional bonus at +30% is warranted. |
| Processional Halberd | +50% / +55% / +60% | Review a fixed +50% conditional bonus. |
| Tethered Spear | +100% / +105% / +110% | Review a fixed +100% conditional bonus. |
| Burial at Sea | +50% / +55% / +60% | Review a fixed +50% conditional bonus. |
| Sanguine Blade | +100% / +105% / +110% in each of two bindings | Trace both owner-status-count bindings and their combined scope before choosing any change. These values are not its total bonus. |


Explicit Exclusions
-------------------

| Weapon | Reason to preserve it under this proposal |
| --- | --- |
| Stormbringer | Explicit user decision to restore native behavior. Its native lightning coefficient remains `5 + 0.3L`; do not include it in this rule or add a trigger restriction. |
| Tainted Staff of the Battle-Mage | Flat special damage of `50 + 2L` before further stat scaling, not the targeted growing percentage of weapon damage. |
| Arcane Mace | Flat mana-spend damage of `20 + L`, not the targeted percentage. |
| Cascade Deluge | Consecutive-hit bonus is flat `(1 + 0.1L) * hit index`, applied through native linear damage addition. It is not a growing weapon-damage multiplier. |
| Tuathan Bulwark | Separate shield/parry mechanics. The traced damage expression is `(1 + parry bonus + 0.2 * block count) * rolled damage`, with parry bonus `0.5 + 0.01L`. Its `10 + 0.1L` stack-capacity field also needs separate control-flow verification. Freezing these together would broaden the policy. |

The broader graph screen also flagged Life Transfusion's magic-cost gain and
The Stag's Defiance's shield-effect gain. Neither is a confirmed additional
weapon-damage percentage candidate; preserve both under this proposal.
Healing, durations, buildup, resource costs, drawbacks, gems and buffs remain
outside the rule. Existing spear, ring, Witchglass and armor decisions remain
separate and are not new candidates here.


Coverage And Implementation Gate
--------------------------------

The damage-named screen produced 25 skill bindings on 22 item templates,
resolved to the 21 localized weapon names above, including Stormbringer and
other exclusions. It covered the relevant positive-gain variables in 845
non-abstract weapon templates and 679 attached skill bindings; broader graph
inspection covered 54 roots and reachable macros. This is a comprehensive
named disposition of that screen, not proof that every possible hard-coded,
inline or indirectly named growth path has been found.

Before enabling any new entry, identify the exact item-template GUID, graph
GUID and gain input; confirm tooltip agreement; and test actual damage at
ordinary and NG+ levels. Compare matched builds against ordinary alternatives,
single enemies and groups. Preserve existing accepted coefficients and verify
that unrelated fields, other actors and excluded weapons remain unchanged.
Do not ship the entire research list as one blanket balance change.
