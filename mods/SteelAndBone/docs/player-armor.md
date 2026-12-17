Player Armor
============

Version 4.4.0 changes how player armor points convert into protection. Native
percentage armor made low values weak and high values disproportionately strong.
The player uses `min(0.95, A / (A + 50))`, where `A` is nonnegative effective
armor after native penetration. Below the retained ceiling at 950 points,
armor-only effective health is `1 + A / 50` relative to no armor.

The same curve applies to every named preset. Version 4.7.0 exposes `PlayerArmorCurveConstant` and `PlayerArmorProtectionCap` as governed Custom values (defaults 50 and 0.95); combat, prediction and display all read them. At K=66, 99 effective armor gives 60% protection. Configuration changes force the current inventory display to refresh. `Difficulty - Player / ModifyPlayerArmorCurve`
is an independent enable toggle, default true, gated by `Enabled` and
`DifficultyModifiersEnabled`. Adding this setting alone does not reset schema 31.
Presets do not replace the independent choice.

Version 4.5.8 adds `Difficulty - Player / ModifyArmorTierProtection`, default
true, requiring the active armor curve and Difficulty Modifiers. Physical armor
points use Light x1.00, Medium x1.05, and Heavy/Overload x1.10 on every preset,
before native penetration and conversion. GenericPhysical, Slashing, Piercing,
and Bludgeoning qualify; magical and other subtypes receive no tier bonus.
Disabling the curve also disables the bonus, avoiding the former native-cap
problem. Borrowed-hero encounters retain native rules. Adding the independent
setting keeps schema 33 and normal typed recovery; preset selection leaves it alone.

| Armor | Native protection | Curve |
| --- | ---: | ---: |
| 8 | 8% | 13.8% |
| 28 | 28% | 35.9% |
| 50 | 50% | 50% |
| 64 | 64% | 56.1% |
| 90 | 90% | 64.3% |

Existing high-armor builds take substantially more damage. Other defensive
layers can still provide very high total protection; this curve is not a cap
on all defenses combined. K=50 preserves protection around the sampled late
set's base armor while reducing upgrade/perk stacking. Campaign balance still
requires the recorded in-game checks.


Implementation Boundary
-----------------------

- `PlayerArmor.cs` replaces exactly one armor-helper call in each native combat
  and prediction method. Combat passes its actual target; prediction passes its
  target argument. Only Hero targets use the new conversion. The original
  penetration subtraction, eligibility, IgnoreArmor, resistance, subtype
  normalization, block/parry and final damage logic remain intact.
- A `Hero.TotalArmor(DamageSubType)` postfix multiplies positive physical armor
  query results by the current load-tier bonus. Actual combat and prediction
  both query this method before penetration. The hook belongs to the same
  fail-closed Harmony owner as conversion and display.
- Raw hero/item stats, native armor multipliers, upgrades, requirements, perks,
  NG+ adjustments and saved values are not modified. NPCs, including root and child
  summons, continue through the native helper and existing material rules.
- Negative armor gives zero protection. The 950-point bound prevents overflow
  and retains 95% protection even for positive infinity; NaN yields zero armor
  protection in the new helper. No new penetration clamp is introduced.
- The equipment display replaces only the native `ArmorValue * 0.01` input.
  Its localized text remains native and its percentage reflects base protection
  before the physical-only tier bonus, penetration and other defenses. Better UI copies the corrected
  native label. Item and attribute comparisons keep raw armor points.
- Active equipment views refresh when the observed hero armor or feature state
  changes during the existing difficulty update. Closing views are tolerated.
  Opening a new view uses the patched native method directly.
- Combat, prediction and display hooks form one feature. Missing or unexpected
  call sites remove its patches and leave native armor active with a load error.
  Unloading removes the separate armor patch owner. Changing configuration gates
  the calculation without rewriting stats or saves.
- Another mod replacing armor conversion directly overlaps. Disable one owner;
  a mod adjusting raw armor feeds into this conversion, with combined tuning
  still requiring assessment.


Validation
----------

Run `tools/Test-PlayerArmorExecutable.ps1`, the existing difficulty and applied
preset contracts, config recovery/preservation contracts, and the canonical mod
build. The executable harness checks production formula, target/gating behavior
and transpiler boundaries; assembly inspection checks the installed hook shapes.
These do not substitute for running the game.

The armor rows in [TEST-MATRIX.md](TEST-MATRIX.md) retain explicit in-game status.
Required scenarios include mixed damage, penetration, magic/DOT/environment,
IgnoreArmor, active/passive shields, mana shields, retaliation, NG+, requirements,
attribute and upgrade changes, Better UI, enable/disable, scene/save transitions,
and early/middle/late light/medium/heavy builds. Repeated Born in Armor refresh
must be compared with native behavior: its graph may include its prior additive
bonus when recomputing. No perk rewrite is part of this feature.

Include each physical subtype and a mixed physical/magic hit across Light,
Medium, Heavy and Overload, bonus and curve toggles, and upgraded equipment
crossing native load thresholds. The bonus is discrete: entering a lighter tier
can lose its former bonus even when the equipment's raw armor rises. Record
that tradeoff and weight/stamina costs in the campaign balance comparison.
