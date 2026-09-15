# Physical Matchup Balance Review

Review date: 2026-09-12. Scope: the current 4.4.0 working source, including
uncommitted work, reviewed against the supplied September 9-12 player comments.
Status: accepted implementation design for 4.5.0. Production changes and isolated
executable checks are in place; native gameplay acceptance remains in the active
test matrix. This document preserves the original review and rationale. Current
lesson behavior and coverage are in [combat-lessons.md](combat-lessons.md).

## Recommendation

Ship one coherent physical-matchup update: Slash leads against exposed/light
flesh, Pierce leads against Medium armor and retains its precise-strike creature
specialties, and Blunt leads modestly against Heavy armor and strongly against
bone/stone. Remove routine arrow damage bonuses against living flesh and reduce
the most extreme arrow penalties. Ordinary alternatives should remain usable.

Include proportional elite weakness limits, proportional material-based Tenacity
relief, consistent native physical handling, and optional GFT combat lessons
with appropriate icons, shown once per lesson across sessions and saves.
These are part of the recommendation rather than deferred alternatives: the
current shared rules can erase or disproportionately amplify the new weapon
roles. Verify each component separately, then assess the integrated result as
one update. Keep existing material-impact inheritance and general difficulty
pressure; the evidence does not justify a general weapon-stat or AI rewrite.

## Evidence And Limits

The review covers the physical and exact-target tables, humanoid armor detection
and damping, arrow delivery, mixed damage, weapon inference, heavy attacks,
pommel attacks, native amplification, elite limits, material impact, Tenacity,
presets, the recent player-armor change, and relevant test coverage. It is not a
line-by-line audit of unrelated UI, consumable, localization, or integration code.

Primary implementation references are [SteelAndBone.cs](../src/SteelAndBone.cs)
and [DifficultyOverhaul.cs](../src/DifficultyOverhaul.cs). The
[design](steel-and-bone-design.md), [enemy inventory](steel-and-bone-enemies.md),
and [template research](research/npc-template-resistance-research-report.md)
provide intent and stored game-file evidence. The template research describes
local game 1.25 data; this review did not re-export the installed game or measure
live combat. The screenshots do not establish the commenters' preset, config,
weapons, perks, enemy sample, or installed version.

The current [focused test matrix](TEST-MATRIX.md) has nine rows, all marked
`Not run`. Its current release focus does not include dedicated physical matchup
rows. Older design checklists describe such tests but do not record completion.
Existing source contracts are useful consistency checks, not measured balance.

The follow-up review recalculated the proposed formulas in memory over 1,200
combinations: three preset intensities, ordinary/elite custom weakness handling,
five native armor-remaining fractions, five pre-relief Tenacity values, weak
spot on/off, and four armor tiers. The intended humanoid health-damage ordering
held in every sample. This evaluates the proposed algebra, not production code,
weapon statistics, or gameplay, and does not change any test-matrix status.

## What The Comments Identify

- Blunt feels useful across too many encounters, so changing weapon type feels
  less rewarding than choosing Blunt once.
- Slash should beat Pierce against exposed or lightly protected flesh.
- Pierce should lose less effectiveness than Slash as armor increases.
- Bone should distinguish chopping from stabbing: Blunt best, Slash usable,
  Pierce poor. Arrows can be a separate, worse matchup than melee Pierce.
- Bows already feel strong without additional favorable-target damage bonuses.

These are useful gameplay goals. The commenters' historical claims and the
linked cutting demonstration are not necessary evidence for the balance change.
The pasted humanoid table is the current Hardened table, not a consistent set of
replacement values matching the comment's prose.

## Findings

### 1. Ordinary flesh favors Pierce over Slash

`DamageRules` gives ordinary, infected, and sea flesh Pierce x1.06 and Slash
x1.04. The humanoid table gives exposed targets the same ordering, then penalizes
Slash against Light armor at x0.98 while Pierce retains x1.03.

Slash does have special targets: flora, straw, Wyrdspawn, Singworms, Lir tentacles,
and Blood Abominations. Blunt also has real drawbacks against several soft-body
targets. The problem is the ordinary matchup distribution, not a total absence
of counterexamples. Changing only the human table would leave the broad flesh
families favoring Pierce.

### 2. Blunt receives several broad advantages

The humanoid table is x1.00/x1.00/x1.08/x1.15 for Blunt, from Exposed to Heavy.
Slash and Pierce receive penalties against heavier armor. Flesh Undead and
Drowned add Blunt bonuses of x1.05 and x1.10, alongside the bone and stone roles.

`DampArmorTierResistanceAgainstNativeArmor` softens added penalties when native
numeric armor already reduces the hit, but it does not soften bonuses. With
50% native damage remaining, Heavy Slash's x0.82 overlay becomes x0.91 and
Pierce's x0.90 becomes x0.95, while Blunt retains x1.15. These are illustrative
overlay values before other modifiers, not final weapon damage comparisons.

### 3. Skeletons compound a native weakness with strong custom penalties

The stored template audit found 39 enemy templates with native Bludgeoning
x1.33, associated with skeleton entries. It found no non-neutral native Slash
or Pierce entries. The shared x0.55 bone Slash/Pierce rule is therefore a mod
choice, not a requirement imposed by the audited native templates.

Native-respect normally skips the custom x1.08 bone Blunt overlay when the
actual damage part already has the native Bludgeoning reaction. Native
amplification still strengthens x1.33. For a non-elite target with those native
values, neutral native Slash, and ordinary attacks:

| Preset | Current Slash | Amplified native Blunt | Blunt / Slash |
| --- | ---: | ---: | ---: |
| Tempered | 0.7525 | 1.3300 | 1.77 |
| Hardened | 0.5500 | 1.4455 | 2.63 |
| Crucible | 0.3925 | 1.5610 | 3.98 |

These ratios isolate material treatment for equal starting damage. They exclude
weapon speed, raw damage, upgrades, perks, armor, Tenacity, and attack techniques.
They nevertheless show why changing only the fallback Blunt x1.08 would miss
much of the issue.

### 4. Small weaknesses grant a large Tenacity benefit

`HasConfirmedTenacityWeakness` halves Tenacity whenever resolved effectiveness
exceeds x1.0001, or a weak spot is confirmed. A tiny surviving bonus therefore
receives the same Tenacity relief as a strong weakness. Health uses half the
remaining Tenacity; poise, force, and direct stamina damage use its full value.

For a level-35 Normal enemy on Hardened without Host Resolve, Tenacity is 18%.
A neutral hit retains 91% health damage and 82% control. Any qualifying weakness
retains 95.5% health damage and 91% control, before other relevant modifiers.
This affects arrows and spells too; it is not a Blunt-only rule.

`TryGetMaterialImpactMultiplier` separately carries 60% of resistance into poise
and force reductions. At x0.55 effectiveness, those channels retain x0.73 before
Tenacity. At x0.85 they retain x0.91. Weaknesses do not directly amplify impact,
but they can indirectly improve it through Tenacity relief. This supports raising
bone Slash rather than simply lowering all Blunt damage.

### 5. Elite limits erase small custom niches

`ApplyEliteRuleClamp` subtracts 0.10 from a custom weakness's bonus. Thus x1.04,
x1.06, and x1.08 become neutral on elite-class targets. Native amplification
does not pass through that custom clamp. A small new Slash bonus could therefore
disappear against elites while native skeleton Blunt remains strongly favorable.

This also interacts with presets: a x1.12 base weakness becomes x1.066 on
Tempered and is then erased by the flat elite reduction. The current promise
of the same matchups with different intensity is imperfect at this boundary.

### 6. Arrows are polarized, not uniformly strong

Current favorable arrow overlays include x1.20 exposed humans, x1.08 Light armor,
x1.12 ordinary flesh, x1.15 infected flesh, and x1.10 sea flesh. Separately,
player arrow velocity increases by x1.10/x1.30/x1.50 with the presets. Velocity
is not an extra damage multiplier, but it may influence practical hit rate.

At the other extreme, the skeleton x0.20 base becomes x0.05 on Crucible after
intensity and clamping. This also crosses the routine-flinch suppression
threshold. A global bow damage nerf would worsen those already severe failures.

`TryResolveArrowMaterialRule` uses its own delivery treatment and does not use
the ordinary native-subtype skip check. Weighted composition can combine it
with native physical reactions. The audited templates have neutral Pierce, but
modded or future non-neutral native arrow carriers need a composition test.

### 7. The important separation safeguards already exist

Ordinary humanoid armor excludes stronger creature/material families. Within
the ordinary rule resolver, exact rules take precedence over broad rules. The
dedicated physical-arrow path resolves before that resolver, so ordinary exact
physical rules do not override it. A damage part receives one selected custom
result. Weighted composition preserves separate physical and elemental shares.
Pierce is a damage identity, not automatic armor penetration.

Heavy attacks partially relieve custom rigid-target resistance. Pommel attacks
provide a Blunt alternative, but their armor values duplicate the normal Blunt
table and must change with it. Native subtype reactions can bypass those custom
techniques. GenericPhysical weapon inference does not rewrite native damage
parts: an inferred mace can use a different reaction path from an actual
Bludgeoning part. That is a test requirement, not proof that every live mace
currently behaves inconsistently.

The recent [player armor curve](player-armor.md) applies to Hero targets only.
It does not rebalance enemy armor or fix outgoing physical type dominance.

### 8. The player sees outcomes more clearly than causes

Floating numbers are enabled by default and mild material effects already alter
their styling. Critical and weak-spot emphasis can be more salient, however, and
normal presentation does not explain which material/type relationship caused
the result. Resistance-only modes do not report favorable matchups at all.

Damage numbers show final damage, while material styling intentionally excludes
numerical armor and Tenacity. A favorable matchup can therefore still produce a
small number. That distinction is legitimate and should be explained rather
than hidden by stronger colors. Currently resistance-notice eligibility also
uses the sensitivity-adjusted visual multiplier; a cosmetic setting can change
whether the player sees a resistance notice. New explanatory labels should use
the raw resolved material result.

## Recommended Physical Tuning

These are the chosen implementation targets, not competing options. They are
Hardened custom overlays before native armor damping, native reactions, elite
limits, techniques, and Tenacity. Runtime comparisons can refine their magnitude
without reopening the intended roles or expanding the change into unrelated
systems.

### Humanoid armor

| Type | Exposed | Light | Medium | Heavy |
| --- | ---: | ---: | ---: | ---: |
| Slash | 1.15 | 1.08 | 0.95 | 0.85 |
| Pierce | 1.05 | 1.05 | 1.05 | 1.00 |
| Blunt | 1.00 | 1.00 | 1.00 | 1.05 |
| Arrow physical share | 1.00 | 1.00 | 1.00 | 0.75 |
| Generic physical | 1.00 | 0.98 | 0.94 | 0.88 |

Slash wins exposed/light melee matchups. Pierce gets an actual Medium-armor win
instead of being second-best at every humanoid tier. Blunt remains reliable and
has a modest Heavy-armor advantage, reduced from x1.15 to x1.05. The proportional
Tenacity rule below prevents that small bonus from automatically granting the
full counterplay benefit. Armor still reduces every eligible hit through the
native calculation. Keep the existing resistance damping and do not treat Pierce
as automatic armor penetration. Mirror the Blunt table in pommel handling.

### Body families

| Family | Slash | Pierce | Blunt | Physical arrows |
| --- | ---: | ---: | ---: | ---: |
| Ordinary flesh | 1.15 | 1.05 | 1.00 | 1.00 |
| Infected / sea flesh | 1.10 | 1.05 | 1.00 | 1.00 |
| Flesh undead / drowned | 1.05 | 0.90 | 1.05 | 0.85 |
| Bone | 0.85 | 0.55 | 1.15 fallback; preserve native reaction | 0.45 for confirmed skeletons |
| Stone | 0.75 | 0.75 | 1.15 | 0.50 |
| Flora / wood | 1.15; retain Axe 1.20 exception | 0.70 | 1.00 | 0.60 |

Existing exact identities, spirit treatment, and swarm treatment remain separate.
The non-arrow body values retain the existing native-skip and exact-rule
precedence. Physical arrows retain their dedicated delivery path, which takes
priority over ordinary exact physical rules and composes with native reactions;
the proposed values are not replacements for the native multiplier. Broad Bone
without confirmed Skeleton identity retains its distinct arrow handling.

Slash gains everyday flesh targets and a usable bone fallback. Pierce retains
its existing exact advantages against enemies such as Ogres and Ancient
Beholders. Both Slash and Blunt work against fleshy undead; trimming Drowned
Blunt to x1.05 removes another unnecessary x1.10 bonus without making crushing
dead tissue inexplicably bad. Keep soft-body Blunt resistance and exact enemy
exceptions rather than spreading the same physical table to every creature.

Bone Slash x0.85 and unamplified native Blunt x1.33 give isolated Blunt/Slash
ratios of 1.45/1.56/1.67 across the presets, down from 1.77/2.63/3.98. The
fallback Blunt x1.15 applies only where the target has no native physical
reaction for the resolved type. Native x1.33 is not multiplied by that fallback.
Use the same fallback bone value for applicable pommel handling.

Raising the skeleton arrow base to x0.45 gives x0.6975/x0.45/x0.2575 across the
presets. It remains a distinctly poor physical tool, but avoids Crucible's x0.05
floor. Also floor the mod's added physical-arrow multiplier at x0.25 after preset
intensity; this raises the Crucible swarm overlay from x0.1225 to x0.25 and
bounds extreme Custom intensity. It is not a minimum final-damage guarantee:
native resistances, armor, and true immunity still apply. Keep every native zero
at zero and apply the floor only to the custom physical-arrow overlay.

This deliberately reduces archery's extremes: less automatic damage against
flesh and less severe failure against sparse/hard targets. Retain elemental
payload behavior and test enchanted arrows separately. Keep arrow velocity,
gravity, weak-spot bonuses, and native bow perks at their current values in this
update; changing them as well is not supported by the current evidence.

## Recommended Resolution And Weakness Changes

Include these changes in the same product update, with separate executable
coverage and regression review. Elite and Tenacity changes affect magic as well
as physical damage; that broader effect is intentional and must be measured.

### Resolve physical identity consistently

Retain native physical multipliers at their native strength instead of adding
the preset's extra native amplification. Keep existing amplification of magical
subtypes. This preserves the native skeleton Blunt x1.33 advantage without
expanding it to x1.4455/x1.561 while custom Slash/Pierce penalties also intensify.
Apply the same rule to native physical resistance, including modded data, so
the policy is simple: native physical reactions stay native; custom physical
matchups scale with the preset.

For an actual GenericPhysical part confidently identified from its source weapon
as Slash, Pierce, or Blunt, resolve the corresponding native subtype response as
well as the custom rule. The intended material result should match an explicitly
typed part with otherwise identical inputs. Do not infer from animation or a
vague name when an explicit subtype or reliable item identity is available.

Correct for the native multiplier already applied using a bounded ratio within
the existing per-part composition; do not multiply the same native response
twice or rewrite item assets. The native subtype query includes umbrella
GenericPhysical resistance, which must remain present. Never divide through or
resurrect a native zero. A newly resolved subtype immunity must also reach
feedback and impact handling, not just health damage. Unknown sources retain
GenericPhysical handling, mixed elemental parts retain their identities, and
mining interactions remain excluded.
Test ordinary attacks, heavy attacks, pommels, projectiles, and inferred weapons
explicitly before treating this as runtime-verified consistency.

### Preserve elite matchup ordering

Replace flat bonus subtraction with 50% retention of the custom weakness bonus
after preset intensity: x1.15 becomes x1.075 and x1.05 becomes x1.025 on Hardened.
Keep the resistance floor and native immunity handling. Do not apply this
custom-bonus reduction to the preserved native multiplier.

This makes elite targets tougher without removing mild strengths completely.
It also changes magic: x1.33 would become x1.165 rather than the current x1.23.
Check Blood, Necrotic, elemental, exact-target, and Axe results before adopting
the shared change. Do not compensate for the old flat clamp by inflating every
physical weakness beyond 10%.

### Make Tenacity relief proportional

Keep confirmed weak spots eligible for the existing maximum relief. For material
weaknesses, use a continuous curve instead of the current neutral/weak binary:

```text
weaknessStrength = clamp((resolvedMaterialMultiplier - 1) / 0.20, 0, 1)
effectiveTenacity = baseTenacity * (1 - 0.50 * weaknessStrength)
```

This grants 12.5% relative Tenacity relief at x1.05, 25% at x1.10, and the current
maximum 50% at x1.20 or above. A weak spot and material weakness take the stronger
single relief, never multiply together. Use the resolved mixed-hit material
effectiveness before visual sensitivity or unrelated critical/backstab bonuses.
When that resolved value exists, do not fall back to a native weakness to grant
relief after the completed material result is neutral or resisted. Use native
fallback only when the resolved result is unavailable.

Retain the material-impact rule initially. Raising excessively low damage
multipliers already improves poise and force. Revisit the 60% inheritance only
if measured interruption behavior still makes the second-best tool impractical.

## Recommended Player Feedback

### Optional GFT combat lessons

Use Grail Floating Text notifications with the appropriate weapon, magic, or
mechanic icon. Do not append teaching text to floating damage numbers. This is
an optional player-facing integration, independent of Steel and Bone's damage
number mode and diagnostics. It can teach a player who has hidden damage numbers.
Without GFT, combat and existing damage feedback continue normally and teaching
stays silent; do not substitute debug notices or an alternate HUD.

Add a single `ShowCombatLessons` setting in the GFT integration section, enabled
by default when the required optional provider capability is available. Respect
GFT's overall, category, and per-source controls. These are gameplay lessons, so
use stable combat-lesson event IDs, not the existing diagnostic event path or
Debug category. Use GFT's existing placement, configurable colors, and durations.
Recommend Discovery styling, Combat category, Low priority, and Long duration
(currently 4.5 seconds by default), with the specific icon overriding the style
default. Wording should be short, concrete, and understandable without numbers.

### Show each lesson once

Once means once per semantic lesson in the local player's GFT/config profile,
remembered across game restarts, saves, characters, enemy spawns, and preset
changes. It does not mean once per enemy or once per combat. For example, learning
that bone resists Pierce should not repeat when another skeleton is encountered
or when a dagger is replaced by a spear.

Use a stable source-scoped lesson identity, such as
`ks.tgfoa.steel-and-bone / bone-resists-pierce / revision-1`. Do not key learning
to an enemy instance, displayed text, language, exact multiplier, or release
version. New lessons start unseen. Only a material change to a lesson's meaning
gets a new semantic revision; ordinary tuning and wording fixes do not replay it.
Provide an explicit Reset Learned Combat Lessons action scoped to this source.
Ordinary configuration/schema resets must preserve learned history.

GFT should own the bounded queue, actual display, and persistent shown receipts.
Steel and Bone owns the lesson catalog and gameplay triggers. Mark a lesson
shown only when GFT actually begins rendering it in eligible visible gameplay,
not merely when an API call accepts it into a queue. A disabled, rejected,
expired, or never-visible notification leaves the lesson eligible for a future
qualifying event. Do not consume or queue lessons while the integration is off.

### Concrete lesson catalog

Author an explicit entry for every distinct, useful, verified rule, including
exact-target exceptions. Share lessons across damage sources when the teaching
is the same, and keep an exact exception separate when general wording would be
misleading. Do not generate a lesson for every numeric table cell or target name.

The initial catalog should cover the following areas. Example wording describes
the recommended balance; each entry needs a confirmed qualifying event and must
match the final implementation before it is enabled.

| Lesson | Example message | GFT icon |
| --- | --- | --- |
| Slash into ordinary exposed flesh | Slashing is effective against exposed flesh. | Actual sword/axe icon |
| Slash into Light armor | Slashing remains effective against light armor. | Actual sword/axe icon |
| Pierce into Medium armor | Piercing is effective against medium armor. | Actual spear/dagger icon |
| Slash into Heavy armor | Heavy armor resists slashing. | Actual sword/axe icon |
| Blunt into Heavy armor | Blunt weapons are effective against heavy armor. | Actual blunt-weapon icon |
| Slash into bone | Bone resists slashing, but cutting remains usable. | Actual sword/axe icon |
| Pierce into bone | Bone strongly resists piercing. | Actual spear/dagger icon |
| Blunt into bone | Blunt weapons are effective against bone. | Actual blunt-weapon icon |
| Arrows into skeletons | Skeletons strongly resist physical arrows. | `archery` |
| Arrows into swarms | Individual arrows are poor against swarms. | `archery` |
| Physical attacks into stone | Stone resists blades and points. | Actual weapon icon |
| Blunt into stone | Blunt weapons are effective against stone. | Actual blunt-weapon icon |
| Axes into wood/flora | Axes are especially effective against wood and plants. | Actual axe icon |
| Blunt into confirmed soft bodies | This soft body absorbs blunt impacts. | Actual blunt-weapon icon |
| Fire into confirmed cold-aligned bodies | This frozen enemy is vulnerable to Fire. | `magic_fire` |
| Electric into qualifying drowned bodies | This drowned enemy is vulnerable to Electric damage. | `magic_electric` |
| Wet into confirmed fire-aligned bodies | This fire-aligned enemy is vulnerable to Wet damage. | `magic_wet` |
| Cold into a confirmed Wyrd Slime | Cold is effective against Wyrd Slimes. | `magic_cold` |
| Blood into living flesh | Blood Magic is effective against living flesh. | `magic_blood` |
| Necrotic into spirits | Necrotic damage is effective against spirits. | `necro` |
| Confirmed status immunity | Bleed cannot affect this target. | `magic_blood` or `status` |
| Successful custom heavy breach | Heavy attacks partly overcome this material's resistance. | Actual weapon icon |
| Successful pommel matchup | Pommel strikes provide a blunt option against rigid targets. | `unarmed` or actual weapon icon |
| Confirmed weak spot with Tenacity relief | Weak spots reduce this enemy's Tenacity. | `critical` |

Expand coverage to the other implemented physical, elemental, biological, armor,
and exact-enemy relationships using the same evidence requirements. The catalog
is finite and tied to authored rules, not free-form generated advice. Broader
consumable or noncombat tutorials are not implied by this matchup proposal.

GFT already exposes one- and two-handed sword, axe, blunt, and spear icons,
a one-handed dagger icon, and archery/magic icons; see its
[API reference](../../GrailFloatingText/docs/API.md).
Select the icon from the confirmed attack/item identity. If a suitable icon is
unavailable, use a supported category fallback such as `combat` or `magic`.
Do not require new art or select a sword icon for every Slashing source.

### Trigger only lessons the event establishes

Evaluate candidates after the resolved material result is known. Use actual
type/delivery, target identity, native reaction, selected custom rule, technique
application, and current configuration. Raw damage magnitude, critical color,
enemy display name alone, or a rule that was skipped do not establish a lesson.
Confirmed native weaknesses can teach too; a custom overlay need not have run.

For mixed attacks, a component-specific message may teach only that component
when its contribution is clear and relevant; it must not describe the entire
hit as favorable when the combined result is resisted. Prefer an unambiguous
direct hit and leave the lesson unseen when attribution is uncertain. DOT ticks
must not repeatedly trigger lessons. Status immunity requires a confirmed status
interaction, not an inference from low direct damage. Techniques require their
actual effect, and the Tenacity lesson requires that Tenacity and its relief
really applied. Never claim that piercing ignores armor.

If one event qualifies for several lessons, select one: prefer a specific
exception or a strongly resisted/immunity result, then a newly demonstrated
technique or favorable ordinary matchup. Do not enumerate unobserved rules at
startup or explain every related rule after a single hit.

### Delivery and API boundary

Allow at most one Steel and Bone lesson on screen, with at least ten seconds
between lesson starts. Keep at most three recent candidates and expire an
unshown candidate after thirty seconds. Deduplicate pending candidates by lesson
identity. Favor current events over a stale backlog; combat lessons must not
reappear hours later on startup. Defer while loading, in cutscenes, unfocused,
or otherwise unable to present readable gameplay, while honoring that expiry.
GFT's ordinary reward and important system notifications retain priority.

The current GFT API supports icons, event IDs, categories, priorities, durations,
and deferred delivery. Its `TryShowEvent` Boolean is not a persistent once-only
display receipt. Reliable show-once teaching therefore needs a small provider
extension, proposed as a feature-probed `TryShowOnceEvent` capability using a
source-scoped lesson ID/revision and bounded gameplay delivery. Keep shown
receipts durable and source-scoped; pending contextual lessons should not survive
a restart as stale tutorial messages. Add a source-scoped reset operation.
The API name and exact signature remain implementation details; the required
contract is accepted/pending/shown distinction, deduplication, expiry, persistent
shown history, and no consumption when suppressed.

Probe that capability through the existing optional reflection integration. Older
or absent GFT providers leave this teaching feature inactive without preventing
Steel and Bone from loading. Implement and test the provider capability in GFT
before enabling the integration. Do not pretend the existing general notification
API alone guarantees the new once-only behavior.

Keep final health damage, material effectiveness, and visual emphasis distinct.
The raw material result used for teaching should agree with material impact and
Tenacity relief. Numerical armor and Tenacity can still lower final damage on an
advantageous hit; player documentation should explain that once. Keep the
separately recommended correction that existing resistance-notice eligibility
uses raw effectiveness rather than cosmetic color sensitivity.

## Implementation And Validation Plan

1. Add executable coverage around production matchup resolution and composition.
   Existing `Test-DifficultyOverhaulContracts.ps1` largely checks source strings;
   the player-armor harness tests incoming Hero armor, not these rules. Test all
   humanoid cells, family/exact precedence, presets, elite outcomes, native
   x1.33 preservation without extra amplification, zero immunity, and native
   armor damping. Compare identified GenericPhysical and explicit-subtype paths,
   including umbrella native resistance and mixed damage.
2. Implement the physical tables as one coherent change, including duplicated
   pommel values, ordinary/infected/sea flesh, undead fallbacks, and favorable
   arrow families. Keep the existing weighted per-part workflow. Test explicit
   Slash/Pierce/Bludgeoning and inferred GenericPhysical attacks, heavy attacks,
   pommels, mining exclusions, the arrow overlay floor, and physical-plus-elemental
   arrows. Test native physical handling independently from unchanged magical
   amplification.
3. Implement proportional elite limits and Tenacity relief as separately
   reviewable changes. Test continuity near x1.0, neutral/resisted mixed hits
   with a native weakness, maximum relief, weak-spot non-stacking, hero-owned
   summons, Host Resolve endpoints, and health/poise/force/stamina behavior.
   Include magic integrations because the shared helpers affect them. Verify
   the completed table preserves Slash's exposed/light lead, Pierce's Medium
   lead, and Blunt's Heavy lead on every named preset with default elite limits.
4. Add permanent physical-balance rows to the active test matrix. Use comparable
   sword, spear/dagger, mace, and bow equipment at matched upgrades and perk
   investment, then repeat with representative real builds. Test ordinary and
   elite humans across armor tiers, common skeletons, a skeleton boss, a stone
   body, flora, drowned, infected flesh, and a known soft-body Blunt resistance.
5. Compare Tempered/Hardened/Crucible at early and late campaign levels. Record
   final damage, hits/time to kill, stamina per kill, interruption frequency,
   and practical bow hit rate. Capture native subtype, inferred identity,
   native multiplier, selected custom rule, armor damping, elite adjustment,
   and Tenacity in diagnostics. Measure baseline first and keep other gameplay
   mods/configuration fixed during comparisons. Verify GFT lesson wording/icons,
   deduplication within and across enemies, pending expiry, actual-display
   receipts, restart/save/character persistence, semantic revisions, source-only
   reset, disabled/category-filtered delivery, missing/older GFT, mixed-hit and
   status attribution, and notification priority. Verify teaching works with
   damage numbers hidden and diagnostics off, does not alter existing feedback
   modes, and never changes combat outcomes.
6. Update the owning design, enemy guidance, active test expectations, and Nexus
   tables only when the changes are accepted and implemented. Revise stale
   descriptions that call Pierce best on ordinary flesh or treat Slash/Pierce
   as one bone response. A changed elite setting meaning/default needs the
   repository's schema reset/recovery rules; do not reinterpret a stored 0.10
   flat reduction as a new fractional setting. Include the changed native
   amplification scope and Tenacity meaning in that configuration review.
   Code-only rule tuning does not by itself require resetting otherwise
   compatible player configuration.

Acceptance means each physical type has a recognizable use, the second-best
ordinary tool remains viable, and higher presets intensify those relationships
without silently deleting them. Equal base-damage math is diagnostic evidence;
actual weapon speed, stamina, perks, and control determine whether the result
feels balanced. No new AI, enemy health scaling, universal armor penetration,
or general weapon-stat rewrite is needed to begin addressing this feedback.
