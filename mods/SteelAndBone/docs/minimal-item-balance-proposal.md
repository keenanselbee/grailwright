Minimal Item Balance Proposal
=============================

Review date: 2026-09-16. Research and recommended starting values only.
No gameplay changes, build, installation or publication are part of this review.

The objective is to preserve strong, distinctive equipment while reducing a few
large advantages over ordinary alternatives. This narrows the earlier
[candidate inventory](proposed-weapon-balance-list.md); positive item-level
growth alone is not a reason to change a weapon.


Recommended Scope
-----------------

Evaluate no more than three new targeted changes: bound Undertow Bloom Vest's
converted critical bonus, reduce Anchor's unusually large intrinsic critical
bonus, and remove The Lightning's extra proc coefficient growth. Prioritize the
vest first. Each has a distinct cause, so a blanket item-effect freeze is a
poor fit. These starting values require matched gameplay comparisons before a
claim of balanced difficulty or a release recommendation.

| Item | Current installed-data finding | Proposed starting value |
| --- | --- | --- |
| Undertow Bloom Vest | Current version adds 50% of accumulated SneakDamageMultiplier to CriticalDamageMultiplier. A retained legacy version increases that conversion with internal level. The converted contribution has no cap in the traced graph. | Keep 50% conversion, but limit this item's converted contribution to +200 percentage points of critical damage. Apply the same rule to both versions. |
| Anchor | Base damage 70-78, +3 per internal level, heavy multiplier 2, separate +100% heavy-damage effect, and intrinsic +200 percentage points of critical damage. Its effect description mentions only the heavy bonus. | Reduce only the intrinsic critical bonus from +200 to +100 percentage points. Preserve weapon damage, upgrades and the signature heavy effect. |
| The Lightning | Base damage 59-64, +3 per internal level; lightning coefficient `1.2 + 0.1L`, chance 20%, radius 5 m. | Fix the lightning coefficient at 120% weapon damage. Preserve ordinary damage growth, trigger chance and area. |

The choice of +200 for the vest and +100 for Anchor is conservative initial
tuning, not a measured optimum. The source establishes the mechanism and the
direction of change; it cannot establish final encounter balance.


Undertow: Address The Shared Conversion
-------------------------------------

Several independent player discussions identify the vest together with Shadow
Blade, Wolf's Fang or Nightshade Bow as a source of extreme critical damage.
The reports cover both early DLC builds and later discussions. Players also
describe ordinary builds struggling, so a broad additional player-damage nerf
would miss the objective. See [DLC weapon comparisons](https://www.reddit.com/r/taintedgrail/comments/1q5ndxh/best_weapon_after_dlc/),
[difficulty and optimized builds](https://www.reddit.com/r/taintedgrail/comments/1uyk2k4/difficulty_and_optimized_builds/),
and [requests for more difficulty](https://www.reddit.com/r/taintedgrail/comments/1slu1id/making_the_game_more_difficult/).

The March 3, 2026 [developer announcement](https://steamcommunity.com/games/1466060/announcements/detail/524243284595311629),
also available as [mirrored patch notes](https://steamdb.info/patchnotes/22180570/),
already fixed the vest's conversion rate at 2:1 and retained older equipment
alongside balanced copies. Installed assets confirm the distinction:

- Current vest: converted contribution `C = 0.5 * S`.
- Legacy `_Unbalanced` vest: `C = (0.5 + 0.05L) * S`.
- Both also have a separate sneak bonus of `0.2 + 0.02L`.

Here `S` is the hero's modified SneakDamageMultiplier, expressed as a multiplier
value: 4 means a +400% sneak bonus. The proposal is
`C = min(0.5 * S, 2)`, preserving any negative contribution if one is
possible through other modifications rather than turning a penalty into a buff.
Only the positive converted contribution is bounded. This does not cap total
critical damage, sneak damage, ordinary weapon damage, or final hit damage.

| Accumulated sneak bonus | Current vest contribution | Proposed contribution |
| --- | ---: | ---: |
| +200% | +100% critical damage | +100% |
| +400% | +200% critical damage | +200% |
| +1000% | +500% critical damage | +200% |
| +2000% | +1000% critical damage | +200% |

This keeps useful conversion at moderate investment and removes the incentive
to choose every weapon slot solely to multiply an unrestricted armor bonus.
Shadow Blade, Wolf's Fang and Nightshade Bow keep their actual stealth behavior
and their upgrade progression. The vest retains its separate sneak bonus and
ordinary armor progression. The cap deliberately stops further conversion
growth above the threshold, including in NG+; it must be described explicitly.

Steel and Bone currently scales accumulated positive critical bonuses above
the native 0.45 baseline by 1.0, 0.75 or 0.5, depending on preset/settings.
Those are proportional reductions, not diminishing returns. At default
Hardened settings, the proposed maximum converted contribution would account
for +150 percentage points after that scaling in a build with positive bonuses
and no further multiplicative modification of the critical stat.
Other critical bonuses remain available. Lowering the global multiplier again
would penalize ordinary critical builds while leaving very large disparities.


Anchor: Preserve The Heavy-Attack Identity
----------------------------------------

Players repeatedly describe Anchor as an exceptional two-handed choice, with
boss one-shots and successful jumping-heavy builds. Reports include an
[August 2026 melee discussion](https://www.reddit.com/r/taintedgrail/comments/1vthxsz/from_a_practicality_standpoint_is_there_any/)
and the [DLC comparison thread](https://www.reddit.com/r/taintedgrail/comments/1q5ndxh/best_weapon_after_dlc/).
These establish a strong investigation lead, not an isolated damage benchmark.

The installed template has no upgrade gain on its special heavy bonus, so
freezing effect coefficients would not change it. Its intrinsic critical bonus
is a separate and more focused adjustment opportunity. Fresh native
`HealthElement.GetCriticalMultiplier` inspection confirms the item's critical
stat is added to the hero's bonus when a hit is critical.

Selected raw template comparisons:

| Weapon | Base damage | Damage gain per L | Native heavy multiplier | Intrinsic critical bonus |
| --- | ---: | ---: | ---: | ---: |
| Anchor | 70-78 | 3 | 2, plus separate heavy effect | +200% |
| Thrygve's Axe | 82-92 | 2 | 2 | +100% |
| Shadowfang Reaver | 33-38 | 2 | 1.5 | +100% |
| Ogre Bonk | 40-52 | 3 | 4 | 0% |
| The Lightning | 59-64 | 3 | 2 | 0% |

These are neither DPS rankings nor equally obtainable alternatives. Attack
speed, stamina, perks, requirements, crowd behavior, statuses, saved item
modifications and other special effects still matter. Older online descriptions
of Shadowfang Reaver can differ from the inspected current template.

With no other extra critical bonuses, native baseline critical damage and
default Hardened scaling, Anchor's critical factor is `1.45 + 0.75 * 2 = 2.95`.
Changing its intrinsic bonus to 1 makes this `2.20`, about 25.4% less damage on
such a critical hit. Noncritical hits are unaffected. Other positive critical
bonuses make the relative reduction smaller. This is an isolated factor
comparison, not a prediction of final damage or total DPS.

The heavy graph checks the source item and a heavy attack, then adds 1 to
RawDamageData's additive multiplier. Native melee heavy processing separately
uses the item's heavy multiplier of 2. With no other modifiers, those two
pieces give a 4x ordinary-hit factor. Retaining both preserves its signature
role. Do not simultaneously reduce weight, base damage, stamina efficiency,
heavy bonus and critical bonus in the initial test.


The Lightning: Remove Only The Second Growth Factor
--------------------------------------------------

Player reports explicitly call out The Lightning's early availability and
ability to displace later equipment. See the [dedicated player discussion](https://www.reddit.com/r/taintedgrail/comments/1qn1mjx/the_lightning_2h_hammer_from_act_1/)
and [Steam weapon comparisons](https://steamcommunity.com/app/1466060/discussions/0/563659924718028148/).

The inspected graph requires a qualifying primary damage event associated with
the source item. It rolls chance per such event, then applies secondary area
damage proportional to rolled weapon damage. Secondary lightning is nonprimary;
the graph does not by itself demonstrate unlimited self-triggering lightning.
It can critically hit. Multiple primary targets can generate multiple rolls.

| Internal level L | Native proc coefficient | Proposed | Proc reduction at equal weapon damage |
| --- | ---: | ---: | ---: |
| 0 | 120% | 120% | 0% |
| 5 | 170% | 120% | 29.4% |
| 10 | 220% | 120% | 45.5% |
| 20 | 320% | 120% | 62.5% |

In a deliberately simplified single-target normal-hit example with direct
damage `W`, one 20% roll, no criticals or other differences, expected damage is
`W * (1 + 0.2 * coefficient)`. At L=5 this changes 1.34W to 1.24W, about 7.5%
less overall; at L=10 it changes 1.44W to 1.24W, about 13.9% less. This is not a
combat benchmark. Groups, heavy attacks, resistances and criticals alter it.

The rule leaves the original L=0 power spike intact; it addresses later
scaling, not all causes of strong early-game performance. It also does not
limit crowd procs. A recent [throwing-knife build report](https://www.reddit.com/r/taintedgrail/comments/1vcmdc9/i_put_together_a_2h_melee_knife_throwing_build/)
describes duplicate projectiles triggering held-weapon effects. That interaction
has not been reproduced or traced end to end here, so it is a separate test
case, not justification for a new universal proc restriction.


Items To Leave Alone In This Pass
--------------------------------

- Stormbringer: preserve the requested native restoration.
- Shadow Blade, Wolf's Fang and Nightshade Bow: target the vest conversion
  first, preserving the weapons' stealth identity.
- Shadowfang Reaver and Thrygve's Axe: retain their critical strengths; use
  them as comparison weapons rather than treating popularity as a defect.
- Rage Blade and Smuggler's Knife: growing critical bonuses are worth monitoring,
  but their native costs/conditions and current values need matched comparisons
  before another correction. Smuggler's Dagger is a different item.
- Exploding Morgenstern, Surgecaller, Verdigris Blade and the delayed-effect
  candidates: static scaling evidence does not establish a pressing balance case.
- Existing Poison Ring, Bleed Hefty Spear, Witchglass and Greataxe corrections:
  retain the accepted values without adding another nerf in this proposal.

Do not cap every item at +5, freeze all effect gains, lower every weapon's
damage, or add another global critical penalty as part of this targeted pass.


Verification And Limits
-----------------------

Implementation is feasible within the existing exact-item approach. The vest
uses graph `5b62d967456f0e040aace9179c247ca2`: `StatPreCalculated` is the
conversion coefficient and `StatCalculated` is that coefficient multiplied by
the referenced stat's ModifiedValue. A StatBasedStatModifierUnit adds the result
with AddPreMultiply priority and listens for changes to the referenced stat.
Clamp the vest's own supplied value, not the shared graph or total critical
stat. This is a cap before any further critical-stat multipliers, not a universal
final-damage ceiling. Show the cap in the item description.

The native passive stores its supplied value. A query override alone needs
explicit refresh handling when the feature is toggled or suspended; the existing
Witchglass TweakFn/refresh pattern is relevant, but is not proof of correctness
for this listener-based passive. Verify listener replacement, source-stat
changes and recalculation without introducing a sneak/critical dependency loop.

Anchor's intrinsic bonus belongs to ItemStats, not a skill gain variable. Prefer
a reversible, owned -1 additive item-stat adjustment to overwriting the full
resolved value, preserving other upgrades and item modifiers. Validate the
runtime item lifecycle and tooltip path before implementation. The Lightning
fits the existing item/graph-qualified gain-input override. No shared template
mutation, global level spoofing, new proc listener or per-weapon slider is needed
for the proposed behavior.

The source portion uses installed assets, merged skill-template defaults and
item overrides, localized names, graph operand paths, and native C# inspection.
Research is retained under `.codex-temp/minimal-item-balance-review-20260916`;
the earlier Lightning extraction remains under
`.codex-temp/weapon-coefficient-review-20260916`. These are research artifacts,
not production dependencies. Inspected `TG.Main.dll` SHA-256:
`749aabbfbec121bb69bda0ae226223154406d2c990df3312ad12365d513fa982`.

No matched gameplay trials were run. A final implementation should test:

- Vest alone, each sneak weapon alone, combined weapons and vest, legacy/current
  vest, and unaffected conventional stealth and critical builds.
- Anchor against comparable heavy weapons at equal internal level and build,
  separating noncritical/critical and light/heavy hits; measure attack time and
  stamina as well as damage. Include its weight-related and DLC perk combinations.
- Lightning against one target and groups at L=0, 5, 10 and NG+ levels. Confirm
  ordinary damage still grows and the proposed coefficient actually matches
  tooltip and combat output. Include throwing knives and duplicate projectiles.
- Equip, unequip, upgrade, save/reload, switching presets, disabling Difficulty
  Modifiers, borrowed-hero suspension and unrelated items sharing each graph.

Gameplay acceptance should require more than smaller numbers: the changed item
should retain a reason to equip it, and alternatives should win some relevant
situations. An unusually strong result requiring deliberate specialization is
different from one item automatically dominating unrelated builds.
