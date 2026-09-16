Borrowed Heroes and Status Balance
=================================

Steel and Bone 4.5.2 and Soul and Service 3.8.7 use native rules during
temporary preset-character encounters, including Sarras Afterimages. Ordinary
Sarras exploration retains the player's configured mod rules. This is automatic
and does not rewrite settings or save a second copy of the player's character.


Borrowed-hero boundaries
-----------------------

The game keeps the same Hero object and creates `CachedHeroData`. Both mods
compile the shared `BorrowedHeroContext` and intercept `StashDevelopment` before
native stat capture. Steel and Bone removes its stat and enemy adjustments,
clears its potion-drain state, and cancels pending combat lessons. Soul and
Service restores native item costs, removes runtime servant and talent tweaks,
and cancels pending servant reconstruction. An unfinished original service is
rolled back with its prepaid Vigor refunded; this is separate from encounter
rewards, which remain disabled.

The native cache, plus a transition latch, disables gameplay modifications until
the first Update after native restoration. This keeps them suspended through
`RestoreItems`, `RestoreDevelopment`, cache disposal, and native summon dismissal.
Native death/retry and save restrictions remain authoritative. The mods keep
their cleanup callbacks installed rather than shutting down their plugins.
Quest bookkeeping for existing managed servants continues during suspension.

Encounter summons use native admission, costs, stats, commands, and persistence.
They do not receive Soulforged registration or spend/award the normal character's
Soul Vigor. Native entry/exit dismissals still run. Grail Floating Text 2.7.0 can
show one shared explanation; both mods use the same lesson identity to avoid a
duplicate when installed together. Ordinary matchup lessons pause until return.

The optional notice resolves GFT through the BepInEx plugin registry and caches
exact display/cancellation delegates for that provider. Missing providers use a
cheap registry retry; unsupported providers do not trigger repeated reflection.
The five-second delivery retry remains because queued notices may expire before
display. No encounter update or cancellation scans all loaded types.


Targeted status balance
-----------------------

These two adjustments follow Steel and Bone's Enabled and Difficulty Modifiers
switches and pause during borrowed-hero encounters:

- Poison Ring grants a fixed +50% damage against poisoned targets, without item
  level growth. The patch checks both its exact item template and skill graph
  before overriding effective variable reads. The calculated tooltip value uses
  the same bonus, including for an already-initialized ring. Other equipment
  sharing the graph is unaffected, and disabling the rules restores native reads.
- Player-caused Frozen on elites, minibosses, and bosses cannot replace an active
  freeze. A successfully applied freeze grants three unscaled seconds of recovery
  after it ends. The protection belongs to the target, so different weapons and
  owned summons share it. Native immunity and duration still determine the first
  freeze. Scripted/unattributed applications, ordinary enemies, cold damage, and
  Chill remain native. Death/domain disposal does not create recovery state.

Frozen is the regular `Status_Cold2_Frozen` template, with an eight-second unscaled
duration and Replace reapplication. Buildup-triggered effects that eventually
apply Frozen still reach its `CharacterStatuses.AddStatus` hook; there is no
global cold-buildup suppression.

Native replacements of a tracked freeze keep its recovery tracking even when
the replacement has a scripted or unrelated source. Recovery begins after the
replacement ends. Ordinary updates prune expired recovery and discarded/dead
targets; losing the hero or shutting down the plugin clears the remaining state.

Tenacity's existing health adjustment now also applies to attributable player and
player-owned-summon DoT. It is applied once at the health-modifier hook, using
`1 - tenacity * 0.5`, after the same bounded Tenacity and weakness calculations.
Interact/environmental and unrelated NPC sources are excluded. The shared
Tenacity resolver still rejects DoT unless the health caller explicitly opts in;
poise, force, and stamina callers retain their exclusions. No status duration or
tick-frequency change is introduced by Tenacity.


Verification boundaries
-----------------------

Executable regression coverage exercises native-context transitions, exact ring
identity and variable reads, freeze refresh/recovery, scripted replacement chains,
expiry without further attacks, death/teardown cleanup, and DoT admission. Existing
combat, armor, summon, persistence, and quest contracts remain required.

Notification regressions cover missing/unsupported and late-loading providers,
throttled retries after rejection or acceptance, provider exceptions, cancellation,
shutdown/restart, and matching notice identity across two compiled consumers.
An in-game frame-time comparison is still required to confirm the reported hitch.

Native acceptance is still required for all three Afterimages with each mod
alone and together, low/high Vigor, death/retry, entry with an existing host,
and return with the same hero object. Compare full poison builds with the ring
and Tenacity changes separately and together. Measure freeze uptime with
weapons, equipment, and owned summons. Automated checks establish behavior at
the tested boundaries; they do not establish final campaign balance.
