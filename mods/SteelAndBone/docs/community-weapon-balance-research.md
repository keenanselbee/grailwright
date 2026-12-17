Community Weapon Balance Research
=================================

Research date: 2026-09-16. Online player reports inform investigation priorities;
they do not establish current damage formulas or authorize balance changes.


Result
------

The subsequent [source-backed minimal proposal](minimal-item-balance-proposal.md)
narrows this investigation to three possible changes. It distinguishes the
already-fixed current Undertow conversion rate from its unbounded converted
amount, identifies Anchor's intrinsic critical bonus, and preserves individual
sneak weapons while addressing their shared vest interaction.

The Lightning has the clearest overlap between our confirmed coefficient path
and specific player complaints. Move it ahead of Exploding Morgenstern for
evaluation. Investigate Shadow Blade and other sneak/critical interactions,
plus Anchor, before widening the percentage-effect allowlist. Several reported
extreme builds rely on mechanics outside the narrow special-packet rule.

These are search-selected anecdotes, not a representative poll or a measured
tier list. Reports vary by patch, upgrade level, NG+, equipment and skill setup.
Multiple comments in one thread are not independent controlled demonstrations.


Named Leads
-----------

| Weapon or combination | What players report | Implication for our proposal |
| --- | --- | --- |
| The Lightning | A dedicated thread reports an Act 1 weapon carrying the build and killing minibosses in one or two hits; another player stopped using it because it felt excessive. A separate Steam discussion also highlights frequent procs and high damage. | Best-supported first candidate for testing the fixed-coefficient rule. These reports do not isolate coefficient growth from armor, skills or proc frequency. |
| Shadow Blade, Wolf dagger, Nightshade Bow; Undertow Bloom Vest interaction | Players identify upgrade-growing sneak multipliers and extreme damage; another discussion describes converting sneak bonuses into critical damage through the vest. | High-priority separate audit of sneak multipliers, upgrade growth and conversion. Do not assume a special-damage-packet patch addresses these. |
| Anchor | Separate DLC and melee discussions describe exceptional power and boss one-shots, including a dated August 20, 2026 report. | High-priority investigation, but its cause is not established by these anecdotes. Trace its damage, heavy-attack and build interactions before selecting a correction. |
| Shadowfang Reaver with Rage Blade | A February/March 2026 thread recommends the combination for high-critical-chance builds and describes extreme upgraded/NG+ performance. | Audit critical bonuses and offhand contributions. Historical claims must be checked against current item variants. |
| Thrygve's Axe | Recommended as an exceptionally strong two-handed weapon in Steam and Reddit discussion. | Secondary comparison weapon and audit lead; recommendation alone is insufficient grounds for a nerf. |
| Galahad's mace, Aerondight, Cracked Stone Sword | Steam participants recommend these for NG+, raw damage or a weight-related skill interaction. | Useful comparison builds, with weaker evidence for an item-specific defect. |

Sources for the rows above:

- [The Lightning player discussion](https://www.reddit.com/r/taintedgrail/comments/1qn1mjx/the_lightning_2h_hammer_from_act_1/).
- [Steam: strongest two-handed weapons](https://steamcommunity.com/app/1466060/discussions/0/563659924718028148/).
- [Sneak multiplier and upgrade reports](https://www.reddit.com/r/taintedgrail/comments/1qmnua1/feeling_over_powered/).
- [Dagger build and Undertow interaction discussion](https://www.reddit.com/r/taintedgrail/comments/1skznkt/ridiculously_op_dagger_build/).
- [DLC power discussion naming Anchor and Undertow equipment](https://www.reddit.com/r/taintedgrail/comments/1tt3yi1/does_sos_make_you_too_powerful_for_act_3/).
- [August 2026 melee discussion with Anchor reports](https://www.reddit.com/r/taintedgrail/comments/1vthxsz/from_a_practicality_standpoint_is_there_any/).
- [One-handed weapon comparisons, Shadowfang Reaver and Rage Blade](https://www.reddit.com/r/taintedgrail/comments/1rg7bmr/best_one_handed_weapon_if_you_upgrade_in_my/).


Patch And Evidence Boundaries
-----------------------------

The developer's March 3, 2026 version 1.20 announcement describes rebalancing
more than 20 items, especially critical-chance equipment, while retaining old
items alongside rebalanced copies. Old-versus-new variants are therefore a
material issue when reproducing reports, even within the same installed game.
See the [developer announcement](https://steamcommunity.com/games/1466060/announcements/detail/524243284595311629)
and its [readable patch-note mirror](https://steamdb.info/patchnotes/22180570/).

Targeted searches did not find comparably specific power complaints for
Exploding Morgenstern, Surgecaller or Verdigris Blade. That is absence of
support in this search, not proof of balance. Keep their static findings but
lower their intervention priority. The supplied Nexus feedback remains the
specific player evidence behind the existing Tainted Greataxe correction.

Stormbringer also receives praise in older player discussions; praise does not
establish a defect. The user's explicit decision to retain native Stormbringer
behavior remains unchanged. Do not conflate it with the separate two-handed
weapon The Lightning.


Revised Investigation Order
---------------------------

1. Test The Lightning with matched builds and the proposed fixed coefficient,
   separating proc frequency, ordinary damage and armor/skill interactions.
2. Audit Shadow Blade, Wolf dagger and Nightshade Bow with and without Undertow
   Bloom Vest. Determine whether the current critical/conversion rules already
   address the reported combinations before proposing further changes.
3. Audit Anchor, then Shadowfang Reaver/Rage Blade and Thrygve's Axe. Verify
   current templates and relevant legacy variants before selecting values.
4. Retain the existing Greataxe correction and native Stormbringer restoration.
   Hold the remaining static candidates pending an actual balance case.

No new weapon values, gameplay patches or published packages resulted from
this research. The [full static candidate list](proposed-weapon-balance-list.md)
remains useful as a mechanics inventory, not a community ranking.
