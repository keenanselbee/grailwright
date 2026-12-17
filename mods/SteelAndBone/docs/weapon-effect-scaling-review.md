Weapon Effect Scaling Review
============================

Review date: 2026-09-16. Status: investigation and proposed implementation,
not an enabled balance feature. Local version 4.5.6 restores Stormbringer's
native equipment effect independently of this proposal. No publication or
in-game acceptance is implied by this document.


Recommendation
--------------

The [proposed weapon list](proposed-weapon-balance-list.md) resolves all 21
localized names from the damage-named screen and separates initial test
candidates, deferred reviews and exclusions. Subsequent
[community research](community-weapon-balance-research.md) prioritizes The
Lightning and moves Exploding Morgenstern to reserve. No new entry is enabled
by these documents.

Evaluate a narrow rule for audited special attacks whose damage is already a
percentage of rolled weapon damage: retain their base coefficient and remove
only its positive item-level growth. Ordinary weapon damage still improves
with upgrades, so the special attack also improves. Preserve native trigger
chances, hit conditions, target counts, areas, status consumption, criticals,
resistances and other effect parameters.

Do not enable a global freeze of equipment effects. The native calculation
helpers serve damage coefficients, flat damage, healing, status buildup,
durations, resource costs and other stats. They also serve gems and item buffs.
Freezing these together would change several independent progression systems.

Stormbringer is restored now because the player did not report it as a problem
weapon. Including it in a later fixed-coefficient rule would be a new balance
decision and would make its upgraded lightning weaker than vanilla. Its row
below is evidence for evaluating the proposal, not authorization to apply it.
The existing specific Greataxe, Witchglass, spear and ring adjustments remain
separate; a general scaling rule must not reset their accepted base values.


Evidence And Coverage
---------------------

The installed item bundle yielded 845 non-abstract weapon templates and 679
attached skill bindings. Skill-template defaults were merged before individual
item overrides. There were no item parsing failures. Of those bindings, 128
had a positive effective variable containing `Gain`, across 54 skill graphs.
Those 54 graph roots and reachable macros were structurally scanned, covering
66 archive members. A damage-name filter identified 25 candidate bindings on
12 graphs; selected operand paths were then inspected in detail.

These are template and binding counts, not counts of obtainable weapons or
confirmed problematic builds. Some assets are variants or potentially unused.
The filter does not prove coverage of hard-coded calculations, inline growth
constants, unresolved templates, or every non-damage-named variable. Shared
graphs were inspected to classify their use; structural presence of a damage
node alone does not establish a complete runtime behavior.

Reproducible extraction code, merged variable records, CSV, graph traces and
the investigator's findings are retained in the ignored repository directory
`.codex-temp/weapon-coefficient-review-20260916`. Its main script is
`inventory_weapon_coefficients.py`, run through the repository's
`tools/game-inspection/Invoke-UnityPython.ps1` wrapper. The input files were
`templates.items_assets_all.bundle`, `templates.skills_assets_all.bundle`, the
addressables catalog and `StreamingAssets/Skills/skills.arch` in the installed
game. This retained research is not a production dependency.

The native level/gain helpers, `Skill`, `PassiveStatModifier`, `ItemStats` and
`NewGamePlusSystem` were also freshly decompiled with the repository ILSpy
wrapper. The inspected `TG.Main.dll` SHA-256 was
`749aabbfbec121bb69bda0ae226223154406d2c990df3312ad12365d513fa982`.
No live-game files were modified and no combat tests were performed.


What The Rule Would Change
--------------------------

For weapon damage `W(L)`, the relevant native effect is proportional to
`W(L) * (c + g * L)`, where `c` is its base coefficient, `g` its coefficient
gain, and `L` native internal item level. The proposed rule gives `W(L) * c`.
When weapon damage also rises linearly with level, the native expression has
an additional quadratic term. Removing coefficient gain removes that second
source of growth without freezing the weapon's damage.

This is not a promise of linear final combat damage: perks, conditions,
critical hits, resistances, trigger frequency and overlapping areas still
matter. Coefficient changes below are not percentages of total build DPS.

For a hypothetical fixed 500% effect, increasing rolled weapon damage from
100 to 120 increases the effect from 500 to 600 before other processing.
There is no additional increase to the 500% itself.

### Confirmed rolled-weapon coefficient paths

The following graph paths combine a level-dependent coefficient with native
rolled weapon damage and a damage-dealing path. Values describe native data,
not necessarily current Steel and Bone overrides. `L` is internal item level,
not automatically the visible upgrade suffix.

| Item/template | Native coefficient | L=0 | L=5 | L=10 | Effect reduction at L=5 if fixed at base |
| --- | --- | ---: | ---: | ---: | ---: |
| Stormbringer | `5 + 0.3L` | 500% | 650% | 800% | 23.1% |
| The Lightning | `1.2 + 0.1L` | 120% | 170% | 220% | 29.4% |
| Exploding Morgenstern | `1 + 0.05L` | 100% | 125% | 150% | 20.0% |
| Tainted Greataxe, each of three status bursts | `2 + 0.1L` | 200% | 250% | 300% | 20.0% native comparison |
| Surgecaller | `2 + 0.01L` | 200% | 205% | 210% | 2.4% |
| Verdigris Blade | `2 + 0.01L` | 200% | 205% | 210% | 2.4% |

Stormbringer and The Lightning share `Weapon_OnHitDealDamageInAoE`; Exploding
Morgenstern uses a distinct `Weapon_OnKillDealDamageInAoE` graph. The latter
also has independent buildup of `200 + 15L`; that must not be frozen by a
damage-coefficient rule. Greataxe has one duration-consumption binding and two
buildup-consumption bindings. Surgecaller and Verdigris use the same buildup
graph with much smaller coefficient growth. Equipment availability was not
verified in gameplay.

Steel and Bone already gives Greataxe a fixed 150% coefficient per status,
with bounded status fractions. A future general rule must preserve that
current correction, rather than raising it back to the native 200% base.

The unequal reductions are significant. Uniform wording does not guarantee
uniform balance impact: removing 29.4% from one effect and 2.4% from another
could alter relative weapon strength. Test the affected weapons against their
ordinary alternatives; do not infer that every positive gain is excessive.

### Exclusions and remaining candidates

| Mechanic | Evidence | Proposed treatment |
| --- | --- | --- |
| Delayed spawned effects | Star Catcher and several mace templates use `2 + 0.02L`; Crescent Halberd uses `4 + 0.02L` in `Weapon_OnCrit_SpawnLocation`. | Inspect the spawned object's eventual damage and tooltip path before enabling; template availability remains unverified. |
| Conditional damage bonuses | Processional Halberd, Tethered Spear, Lover's Lament, Burial at Sea and Sanguine Blade have growing conditional bonus fields. | Separate review: these modify an existing event and may have broader scope than a weapon's own special damage packet. |
| Flat damage | Battle Mage staff uses `50 + 2L`; an Arcane Mace template uses `20 + L`. | Preserve. These are not the same double multiplication by growing weapon damage. |
| Shield/parry effects | Tuathan Bulwark's traced expression is `(1 + parry bonus + 0.2 * block count) * rolled damage`; parry bonus is `0.5 + 0.01L`. It also has stack-capacity gain. | Separate review of stacks and trigger semantics. The parry field alone is not its total damage coefficient. |
| Cascade Deluge | `(1 + 0.1L) * consecutive-hit index` feeds native `Damage.AddBonusLinear`. | Exclude: flat bonus damage, not a growing percentage of weapon damage. |
| Other effect progression | Healing, buildup, durations, hit limits, stat values, costs, drawbacks, gems and buffs. | Preserve under this proposal. |


New Game Plus Boundary
----------------------

Fresh native inspection confirms that `GetItemLevelUnit` reads
`Item.Level.ModifiedInt`, while NG+ adds ten internal item levels per cycle.
The native item display separately subtracts the NG+ level contribution from
the visible upgrade suffix. Gems and applied buffs use their own level sources.

Zeroing a coefficient gain therefore removes its NG+ growth too. For example,
Stormbringer's native coefficient at L=10 is 800%, not 500%; freezing it at
500% would reduce that coefficient by 37.5%. Its underlying weapon damage would
still retain native upgrade and NG+ growth.

For a true fixed-coefficient policy, use one fixed coefficient rather than
silently reintroducing coefficient growth through NG+. That is a proposed
balance boundary, not an accepted change. Test NG+ expressly before enabling
it by default. A policy that preserves NG+ coefficient growth is feasible but
would need different wording: only ordinary upgrade growth would be removed.


Implementation Proposal
-----------------------

1. Maintain an explicit table of audited item-template GUID, skill-graph GUID
   and coefficient-gain variable. Classify each damage path before adding it.
   Unknown items and changed graphs retain native behavior.
2. For approved dynamic graphs, suppress only the resolved positive gain input
   through the existing instance-variable query path. Preserve the resolved
   base coefficient, ordinary item stats and every other graph variable.
   Do not patch all `Gain` fields, globally fake item level, or edit shared
   asset templates. Keep gameplay and calculated tooltips on the same path.
3. Restrict scope to the intended player equipment and its tooltip previews;
   verify other actors using a shared item/graph remain outside the rule.
   Respect Difficulty Modifiers and borrowed-hero suspension. Leave native
   trigger rolls, areas and target counts alone.
4. Add one independent opt-in evaluation switch for the proposed behavior;
   avoid per-weapon sliders or a new preset system. Do not enable it by default
   until ordinary and NG+ comparisons support the change. Adding a setting
   alone does not require a config-schema reset under repository policy.
5. Preserve existing specific balance overrides. Do not revive Greataxe's
   native coefficient or use the policy to reverse unrelated ring, spear,
   Witchglass or armor decisions. Decide Stormbringer inclusion explicitly
   before any later implementation; the current restoration leaves it native.

`Skill.GetVariable` evaluates registered computables on demand, making the
dynamic damage graphs suitable for a narrowly targeted gain-input change.
However, native passive stat modifiers capture their value on construction;
the same approach alone would not keep general stat passives synchronized
after a toggle or upgrade. That is another reason to exclude generic stat
effects from the first implementation. Third-party modifications of these
same values require compatibility checks rather than silent ownership claims.


Required Verification
---------------------

- Check each approved effect at L=0, L=5 and higher internal levels, including
  NG+, with coefficient policy enabled and disabled. Confirm underlying weapon
  damage still grows and exclusions retain every native variable.
- Check positive, zero and negative gains, unrelated graphs sharing variable
  names, same-graph variants with different values, other actors, inventory
  previews, equip/re-equip, upgrades while equipped, save/reload and suspension.
- Match actual damage with calculated tooltip values. Follow delayed spawns
  through their eventual damage packet before adding those families.
- Preserve chance, number of rolls, secondary-hit exclusions, status fractions,
  consumption, criticals, resistance, areas, direct hits and native crowd
  interactions. Do not introduce a proc limit through this coefficient policy.
- Compare matched builds using time to kill, stamina/resource use and ordinary
  attack performance against single targets and groups. Report static and
  executable checks separately from in-game balance acceptance.

The completed 4.5.6 restoration passed the equipment executable regression
harness, canonical local build, version/metadata checks and whitespace checks.
Its [gameplay smoke row](TEST-MATRIX.md) remains Not run. No general coefficient
policy has been implemented, staged or published.
