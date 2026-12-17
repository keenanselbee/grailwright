Steel and Bone: Bow Progression and Host Resolve
==============================================

Accepted implementation plan, 2026-09-24, for 4.6.1; Deadeye refined in 4.6.2. This follows the native
1.25 investigation in [archery-progression-review.md](archery-progression-review.md).
The numbers below are deliberate initial tuning, not measured campaign balance.

Bow progression
---------------

Replace 4.6.0's blanket excess-over-40 bow reduction with exact player-template
targets. Native item tiers alone do not describe acquisition or firing class:
early premium light bows need a smaller advantage, Medium remains distinct,
and slower heavy bows and late rewards need room above ordinary light bows.
All 60 current bow template trees were checked against the installed assets;
the 16 high-base player bows below include The Pursuer, absent from the report.

| Bow | Native base | New base | Runtime class |
| --- | --- | --- | --- |
| The Dolorous Shot | 86-95 | 40-44 | Light |
| Perilous Dawn | 81-90 | 40-44 | Light |
| Gilded Adder | 86-95 | 40-44 | Light |
| Assassin's Bow | 86-95 | 44-48 | Light |
| Deadeye Bow | 117-135 | 48-54 | Light |
| Rime Bow | 81-90 | 50-56 | Light |
| Superior Bow | 65-75 | 53-59 | Medium |
| Harrowbend | 112-115 | 78-84 | Heavy |
| Siege Bow | 135-138 | 84-90 | Heavy |
| Tainted Bow of Unraveling | 108-125 | 70-80 | Light |
| The Pursuer | 108-125 | 70-80 | Light |
| Coralsting Bow | 77-86 | 40-44 | Light |
| Tidebreaker | 81-90 | 41-45 | Light |
| Slack Tide | 86-95 | 50-56 | Light |
| Anchor's Mark | 128-133 | 78-84 | Heavy |
| Burial at Sea | 130-135 | 74-80 | Heavy |

Ordinary heavy bows recover their native damage: Standard Issue/Giant/Powerbow
49-52, Drevan 55-60, Greatbow 60-65, and the 55-60 bonus-pack heavy bows.
Composite 29-32 and Bone 36-40 remain unchanged. Bone to Rime is now roughly
39% more average bow base damage instead of 65% under 4.6.0; equal ammunition
and retained upgrade gains narrow the total-shot gap further. This is not DPS.

The 4.6.2 refinement gives Deadeye a +50% weak-spot stat bonus, growing by
two percentage points per internal item level and capped at +100% at level 25.
It keeps its native critical-or-weak-spot condition and ordinary +2 weapon damage
per level. The cap applies only to this item's computed contribution; other
weak-spot bonuses remain separate. This replaces 4.6.1's fixed +100% bonus.

Keep the existing Corpsebinder, Fleetshot, ring and Unending Volley adjustments.
Keep advanced arrow values: Coral 19.5, Titanium and its elemental/sharpened
variants, Dousing and Frailty 20, Wyrdbone 25. Scope these to nine verified
templates, excluding scripted Death's Arrow, NPC and unknown modded ammunition.
No recipe, projectile speed, draw animation, stamina-cost, tier-tag, vendor-stock
or upgrade-rate changes; no new settings or saved-stat rewrites.

Preserve other unique effects. Dolorous's Wood bonus is only eleven ammunition
damage initially, below adjusted Wyrdbone's 25. Perilous's Burning splash uses
a fresh weapon roll: the new base reduces both shot and splash, but does not
fix its partial-draw independence. Do not add projectile/event interception
without a timed gameplay comparison establishing the remaining exploit's size.
Coralsting's Frailty bonus, Burial's Wet bonus, Gilded's ranged growth and
Pursuer's distance effect remain native. Validate their conditional output
separately before a further proc nerf. This preserves identity while addressing
the verified base progression and Deadeye growth problems directly.

Host Resolve
------------

Implement the approved enemy-count proposal without changing baseline Tenacity:

    B = class maximum * campaign strength * configured Tenacity factor
    baseline = min(B, 0.80)
    endpoint = min(B * class Host Resolve maximum, 0.80)
    progress = clamp((eligible summons - 1) / 7, 0, 1)
    retention = 1 - 0.10 * min(additional eligible enemies, 5)
    Tenacity = baseline + (endpoint - baseline) * progress * retention

The target does not count as an additional enemy. Eligible enemies are alive,
undiscarded, hostile Tenacity classes with active native combat AI targeting
the hero or a hero-owned summon (including dependent creatures), in the target's
domain and within 50m. Idle actors, critters, allies and unrelated fights do not
count. Existing per-query summon ownership, life, domain and proximity checks
remain intact. Material/weak-spot relief and all channel conversions run afterward.

Reuse summon buffers and a filtered hostile snapshot, refreshing at most once
per gameplay second while queried. Skip the hostile registry scan with fewer
than two snapshot summons. Cache each target's local enemy count for that
snapshot; smooth only retention at 0.25 per gameplay second. Initialize a new
target from its first sample. Pauses freeze the clock. Sampling can take up to
one second, then a full 1.0-to-0.5 transition takes two seconds.

Retain at most 128 target states. Overflow uses ordinary Host Resolve, with no
eviction/rescan churn. Prune dead, discarded, departed and five-second-unused
targets during sampling. Clear all references on hero/domain changes, disabled
or suspended Tenacity, and shutdown. No LINQ, temporary arrays, physics queries
or per-hit scene scans; buffers retain capacity.

Delivery and acceptance
-----------------------

1. Implement the two changes through existing runtime controls and native routes.
2. Exercise production methods in the equipment and summon harnesses: exact
   values, upgrade/ownership/toggle behavior, eligibility, capped interpolation,
   transition timing, pause, cache reuse/cap/pruning/reset and steady-state work.
3. Run affected combat/encounter/difficulty contracts and compile against the
   installed game. Update focused in-game smoke expectations, leaving them
   unpassed until gameplay supplies evidence. Profile multi-summon crowds in game;
   harness allocation results are not a frame-time measurement.
4. Lightly revise the existing archery and Host Resolve page paragraphs, packaged
   README, Tenacity setting help, internal formulas and compatibility wording.
   Preserve short/file pitches and omit a standalone Unending Volley paragraph.
5. Finalize 4.6.1 metadata/changelogs, stage once through normal VDB finalization,
   then publish that retained exact archive, changelog and descriptions to Nexus.
   Preserve pending deployment/promotion receipts if Vortex is unavailable.
6. Supply the community reply in chat only; do not post it externally.

Automated verification
----------------------

The equipment, summon ownership/Host Resolve, difficulty, encounter and combat
regressions pass. The Host Resolve matrix crosses every eligible class and
preset with 0/1/6/8/9 summons and 0-6 additional enemies; lifecycle, smoothing,
cache limits and pause cases pass. Ten thousand warmed direct calls to the
extracted production methods allocate zero managed bytes in the harness. This
does not measure native registry refreshes, frame time or in-game allocation.
Version consistency, local documentation links and whitespace checks pass.
Gameplay progression comparisons and crowded-scene profiling remain Not run
in [TEST-MATRIX.md](TEST-MATRIX.md).
