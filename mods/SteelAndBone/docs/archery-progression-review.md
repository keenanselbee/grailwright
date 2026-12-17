Archery Progression Review
=========================

Research date: 2026-09-24. This is a pre-implementation review of the supplied
community bow report against Steel and Bone 4.6.0. It proposes priorities, not
approved replacement values. The implemented rules remain in
[archery-balance.md](archery-balance.md).


Result
--------

The reported base-damage anomaly is real, and the 4.6.0 curve reduces rather
than eliminates it. A targeted follow-up is justified. However, importing the
community's complete replacement table, or treating its raw bow-versus-spear
comparison as a damage-per-second comparison, is not justified by this review.

The strongest remaining cases are early high-base light uniques, the two
Sarras light bows with T4 filenames, and Deadeye's upgrade-growing weak-spot
bonus. Perilous Dawn also has an important draw-strength interaction that a
base-damage table does not represent. Several high-tier heavy bows are already
near the proposed values; ordinary lower-tier heavy bows are being reduced by
the current blanket threshold despite not having the reported T5 anomaly.


Evidence And Identity
---------------------

Read the current installed templates.items bundle and skills.arch without
modifying the game. All 15 bows in the supplied table have live component
trees matching the cached item export, including damage, upgrade gains,
abstract inheritance and item-skill references. TG.Main.dll SHA-256 remains
749AABBFBEC121BB69BDA0AE226223154406D2C990DF3312AD12365D513FA982,
matching the inspected native-code cache.

ItemTemplate determines bow class from abstract inheritance, not filenames,
weight or tier tags. ItemUtils uses that classification for displayed subtype.
Superior Bow is Medium despite its Light filename. The other reported Light
bows inherit AbstractShortBow; Harrowbend, Siege, Anchor's Mark and Burial at
Sea inherit AbstractHeavyBow. Some tier tags conflict with filenames. A future
mapping should identify exact templates and verified classes rather than parse
filenames or assume every tier tag represents intended campaign placement.

Ignored supporting extracts and scripts are retained under
.codex-temp/bow-progression-deep-review. They are research evidence, not a
build or runtime dependency. No gameplay test, build, deployment or Nexus
update was performed for this review.


Base Damage Comparison
----------------------

These are unrounded template-base values, before ordinary upgrades, arrows,
character bonuses and conditional effects. The final column reproduces the
community proposal for comparison; it is not approved tuning.

| Bow | Native | 4.6.0 | Community proposal |
| --- | --- | --- | --- |
| The Dolorous Shot | 86-95 | 63-67.5 | 29-33 |
| Perilous Dawn | 81-90 | 60.5-65 | 29-32 |
| Gilded Adder | 86-95 | 63-67.5 | 32-35 |
| Assassin's Bow | 86-95 | 63-67.5 | 35-39 |
| Deadeye | 117-135 | 78.5-87.5 | 36-40 |
| Rime Bow | 81-90 | 60.5-65 | 49-55 |
| Superior Bow (Medium) | 65-75 | 52.5-57.5 | 53-59 |
| Harrowbend | 112-115 | 76-77.5 | 78-84 |
| Siege Bow | 135-138 | 87.5-89 | 82-88 |
| Tainted Bow of Unraveling | 108-125 | 74-82.5 | 68-78 |
| Coralsting | 77-86 | 58.5-63 | 40-44 |
| Tidebreaker | 81-90 | 60.5-65 | 41-45 |
| Slack Tide | 86-95 | 63-67.5 | 50-56 |
| Anchor's Mark | 128-133 | 84-86.5 | 74-80 |
| Burial at Sea | 130-135 | 85-87.5 | 68-74 |

Ordinary heavy examples expose the blanket curve's tradeoff: Standard Issue
Warbow changes from 49-52 to 44.5-46, Drevan from 55-60 to 47.5-50, and the
ordinary T4 Greatbow from 60-65 to 50-52.5. Restoring these would preserve the
existing class progression while a separate table addresses actual outliers.

The report's spear examples match the item export: Kamelot Legionnaire's
Longspear 31-36, Surgestopper 38-45, Champion's Longspear 49-58. All gain two
damage per internal item level. Most reported bows gain one; Superior,
Deadeye and Unraveling gain two. Thus base-only comparisons omit a real
difference in upgrade growth.


Damage And Effect Findings
--------------------------

Damage.GetBowDamageFrom adds the arrow's damage to the weapon roll before
applying draw strength and ordinary damage modifiers. The existing arrow
curve leaves Wood/Copper/Iron/Meteorite at 1/3/5/10, changes Coral to 19.5,
Titanium and its inspected variants to 20, and Wyrdbone to 25.

Bone Bow averages 38; Rime averages 62.75 under 4.6.0. That is a 65.1% bow-base
increase, but the pre-modifier shot increase depends on ammunition:

| Same ammunition and upgrade level | Bone shot | Rime shot | Increase |
| --- | --- | --- | --- |
| Iron, internal level 0 | 43 | 67.75 | 57.6% |
| Wyrdbone, internal level 0 | 63 | 87.75 | 39.3% |
| Iron, internal level 10 | 53 | 77.75 | 46.7% |
| Wyrdbone, internal level 10 | 73 | 97.75 | 33.9% |

These are arithmetic comparisons, not measured damage per second. They omit
Rime's status effect, target defenses, class animation duration, misses,
critical/weak-spot frequency and stamina downtime. Do not infer a universal
20-40% tier rule from three melee examples.

The unique effects were traced from template variables through their actual
skill graphs and native damage methods:

- Deadeye adds 1.0 + 0.1L to the hero's ranged weak-spot multiplier. Its own
  damage is cancelled unless the event is critical OR a weak-spot hit. A
  critical body shot qualifies without receiving the weak-spot bonus. The
  native weak-spot contribution is (hitbox multiplier - 1) times the hero and
  item weak-spot stat sum; critical, sneak and weak-spot contributions are
  added within the hit modifier. The tooltip does not mean a universal 2x
  multiplier on every qualifying hit. L is internal item level; NG+ adds ten
  levels per cycle. Freezing the bonus at +100% is a targeted candidate, but
  should be evaluated alongside the selected base damage and accuracy rates.
- Perilous Dawn's current coefficient is 0.5, not the older 0.1 alternative.
  Its equipped OnDamageDealt graph checks that the damage item is this bow
  and the target has Burning, then searches a four-unit sphere for living
  enemy NPCs. The explosion amount is half a fresh, character-scaled weapon
  damage roll. That roll does not include arrow damage or original draw
  strength. The separate damage event is non-primary and cannot crit; native
  passive-listener reentry protection prevents direct recursive invocation.
  A partial draw therefore weakens the arrow without proportionally weakening
  this proc in the inspected path. Confirm actual quick-release behavior
  before compensating with a very low base value. An always-multiplied
  'bow damage x 1.5' model is insufficient.
- The Dolorous Shot adds 10 + 0.1L to the Wooden Arrow template's minimum and
  maximum item damage through an equipped item-type tweak. This is flat
  ammunition damage, not a percentage bonus or a second damage packet. Wood
  starts at one, so at L=0 the arrow contribution is eleven. Its +10 bonus
  does not automatically make Wood stronger than our 25-damage Wyrdbone.
- Coralsting adds a fixed 0.33 to the damage event's additional multiplier
  when its target has active Frailty. Its equipped graph has no source-item
  filter, unlike Burial at Sea's graph. This is not proof of an unintended
  bug, but it means a bow-only comparison omits possible effects on other
  damage while equipped. The bonus shares the additional-multiplier bucket
  with other bonuses; it is not always a separate final x1.33.
- Burial at Sea checks its source item and active Wet, then adds 0.5 + 0.01L
  to that additional multiplier. The report's 50% is the starting value, not
  the value at every upgrade. Its growth is much smaller than Deadeye's and
  positive growth alone is not evidence that it needs to be removed.
- Gilded Adder also has a ranged-damage stat bonus of 0.05 + 0.01L in its
  template, in addition to its duration-related effect. This was not adjusted
  by the 4.6.0 equipment mapping and belongs in upgraded-loadout comparisons.


Acquisition Confidence
----------------------

The [Osmond reference](https://taintedgrail.wiki.gg/wiki/Osmond) lists the three
reported DLC light bows among his Act 2 wares. Native catalog inspection
confirms Osmond shop and stock assets, but did not resolve the named stock
entries or their conditions in this bounded review. Treat early purchase as
externally corroborated, not a locally verified absence of every gate.

[Deadeye's location](https://taintedgrail.wiki.gg/wiki/Deadeye_Bow) is a chest
after the boss in Sir Gawain's tomb. The
[tomb reference](https://taintedgrail.wiki.gg/wiki/Tomb_Of_Sir_Gawain) says it
requires the shield fragment during Act 2's Grail Cycle. This supports a
later Act 2 reward rather than grouping it with an immediate vendor purchase.
[Assassin's Bow](https://taintedgrail.wiki.gg/wiki/Assasin%27s_Bow) has several
listed sources, including an Act 2 quest and Act 3 NPC loot; its exact earliest
quest access was not established. These are external location references,
not completed in-game acquisition tests.


Revised Recommendation
----------------------

1. Replace the blanket bow reduction with explicit, verified template targets
   if a second pass is approved. Preserve ordinary lower-tier bows and their
   native upgrade increments. Keep Medium distinct. Inventory the remaining
   bows before treating the community's 15 names as an exhaustive list.
2. Prioritize the early light uniques and Sarras light outliers. Ordinary T5
   light targets around 49-59 and Sarras targets around 40-45 remain plausible
   trial bands, not values proven balanced by these calculations.
3. Evaluate a fixed +100% Deadeye weak-spot bonus and its base damage together.
   Do not assume that the report's 36-40 and removal of bonus growth are
   independently validated changes. Compare body crits, mixed accuracy and
   consistent weak spots against a normal bow.
4. Verify Perilous Dawn at partial and full draw on one Burning target and a
   group. If the proc creates excessive quick-release damage, address that
   behavior directly rather than lowering ordinary shots enough to hide it.
5. Avoid a second blanket heavy-bow, arrow, armor, ring or stamina nerf. Several
   current heavy values already match the suggested neighborhood. Keep the
   4.6.0 supporting-build reductions while testing the bow changes.

Before final tuning, record matched shots and timed volleys at internal levels
0 and 10, with Iron and Wyrdbone, ordinary equipment and the reported optimized
loadout. Include body hits, weak spots, criticals, partial/full draws, an armored
target and a lightly armored target. Record stamina downtime and conditional
proc damage separately. These gameplay comparisons remain unrun; static
inspection establishes the mechanics and remaining risks, not campaign balance.
