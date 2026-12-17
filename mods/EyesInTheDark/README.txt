Eyes in the Dark - Wyrdnight Overhaul
=====================================

Version: 1.6.3
Platforms: Windows and Linux through Proton.

Eyes in the Dark is a timescale-aware overhaul of outdoor Wyrdnights in
Tainted Grail: The Fall of Avalon. Inspired by Wyrd Hunt, it combines
probabilistic threat, eerie ambient stalkers, level- and region-appropriate
hunters, mixed encounters, atmospheric feedback, and extended-night pacing.
As Wyrd Threat rises, the meter burns brighter while the world darkens and
reddens. The night stretches longer, and increasingly dangerous hunts become
more likely.

Current Features
----------------

- Settlement safe-zone borders use a separate purple color during Purple
  Wyrdnight. Tint Settlement Borders, Settlement Border Color, and Settlement
  Border Intensity are under Advanced - Visual Layers, independently of bonfires.
  Defaults are enabled, #B050FF (with Purple Wyrdness Saturation), and intensity 1.
  These controls adjust brightness, not opacity. Orange Wyrdness and disabling
  tint restore the native effect. Color/intensity changes briefly restart it.
  The supported game effect is checked before recoloring; an unsupported update
  retains native visuals and logs a warning. Protection and safe-zone size stay
  native. This candidate still needs an in-game visual check at the Horns.

- Rest through the Wyrdnight: place the ordinary portable bonfire in supported
  interiors and dungeons, then sleep through the dangerous hours. Existing
  nearby hostile enemies with a clear direct route can interrupt indoor rest.
  Clearing them removes Eyes' added local risk until enemies return. Scripted
  interruptions remain under the game's control; no new attackers are spawned.
- Indoor Camping, Local Rest Danger and Combat Door Escape default to enabled
  under Rest and Refuge, independently of outdoor gameplay presets. Local danger
  defaults to 20 percent per enemy per game hour, up to four eligible enemies
  within 35 metres. Walls, closed doors and separate floors exclude enemies.
- Ordinary combat doors between supported outdoor regions and interiors can
  be used to retreat. Locks, item requirements and story overrides still apply.
  Special quest scenes outside the reviewed catalog retain native behavior.
- Indoor bonfires retain native placement, upgrades and saving. Companion
  conversation and pet recall remain outdoor activities. Disable Interior
  Bonfire when using Indoor Camping because the features overlap; Eyes does
  not replace that mod's unrelated features.
- Eyes replaces new automatic Wyrdspawn waves with its own encounters during
  supported outdoor Wyrdnights. The wave replacement leaves ordinary world
  enemies, existing actors, quests and soul-progression stalkers in place.
  Disabling Eyes lets the game create new Wyrdspawn waves again.
- The Wyrdknight can return after defeat, defaulting to a three-game-day wait.
  Native soul requirements, strength, spawning, and loot remain in control.
  Return Cooldown (Game Days) and Allow Wyrdknight to Return are independent
  Wyrdknight settings. The timer is saved per playthrough; rest and travel count.
  Already defeated on installation starts a full wait when first observed.
  Cooldown expiry permits an attempt, not an instant spawn. New Eyes hunts and
  watchers wait while he is alive, and he waits for an unoccupied encounter lane.
  Disabling returns restores native spawning; native defeats still update the
  saved timestamp so reenabling cannot reuse an older kill's expired timer.
- Weaker regional creatures become less common as hunt leaders and new watchers
  as you outlevel them, when stronger eligible options are available. They remain
  possible companions and budget fallbacks. Existing watchers retain their identity.
- Regional creatures lead hunts and watchers when safely eligible. Hunts
  avoid immediate primary repeats when alternatives exist, prefer regional
  companions and become quiet when the remaining budget cannot afford a
  regional hunt. Wyrdspirits remain occasional hunters and the safe fallback
  below regional level floors; new characters still receive solo encounters.
- Passive watchers double ordinary positive threat gains while stalking you.
  Chasing can drive one away: one decision per watcher, with a 50 percent chance
  at zero threat falling linearly to zero at 100. Killing it early grants 5-10
  relief without official hunt recovery. Fighting ends the passive multiplier.
- At its hidden threat threshold, an eligible watcher becomes the exact lead
  actor of an official hunt. Reinforcements respect normal group, level and
  budget limits. Defeating the promoted leader grants normal hunt rewards;
  surviving companions remain dangerous. Watcher settings are independent of
  gameplay presets.
- Eligible outdoor combat builds hunt pressure at half speed, capped at one
  opportunity. Combat interruptions preserve it, with eight active
  seconds of breathing room and a fresh warning after combat. Terrain,
  camera and temporary combat failures do not blacklist valid enemy templates.
- Continuous Wyrd Threat from 0 to 100 with four presentation stages:
  Unnoticed, Watched, Hunted, and Marked.
- First-class dynamic world-clock control presented in real minutes. Defaults
  produce approximately 60 minutes of day, six minutes of night at zero
  threat, and 12 minutes at maximum threat without changing gameplay
  Time.timeScale, combat, animations, effects, or pause behavior.
- Passive exposed-night threat based on normalized Wyrdnight progress, so
  changing the world timescale does not multiply the passive baseline.
- Throttled activity threat from time spent sprinting or fast swimming,
  meaningful combat, released projectiles, successful spell casts, confirmed
  melee impacts against scenery or non-damageable objects, eligible Wyrd kills,
  direct world pickups, and items taken from containers or corpses. An arrow,
  throwable, or completed spell adds modest threat even when it misses. Empty
  melee swings add nothing, and each melee attack can add at most one
  environment-impact contribution. All combat activity shares the configured
  cap and response window.
- Moderate protected-area decay and slower active-real-time interior decay.
- Dawn reset, modest load reconstruction, and grace after loading or leaving
  an interior.
- An Eyes-owned, color-configurable Wyrd Threat meter above the vanilla Hero
  HUD. It remains visible outdoors throughout a valid Wyrdnight, including
  protected areas, and hides during daylight, interiors, loading, and
  missing-Hero states.
- While that standalone meter is visible, Eyes automatically raises the
  vanilla summon portraits by one live resource-bar row. It restores their
  normal position whenever the meter hides or Glorious UI owns the active HUD
  layout; the adjustment can be disabled or fine-tuned vertically.
- Purple and Orange Wyrdness each have separate threat-meter base colors,
  target colors, constant RGB brightness, and maximum color-shift strengths.
  Independent low- and high-threat brightness scales control how strongly the
  meter brightens with threat without changing world visuals.
- The meter recreates the native mana silhouette and texture beside the combined
  resource HUD, with a shaped dark background, independent Purple and Orange
  colors, animated fill and a delayed glow after threat falls. Its artwork is
  mirrored horizontally and vertically while its fill direction is preserved.
  Native artwork is copied once when the HUD attaches; the game resources remain
  untouched. When Glorious UI requests its versioned layout contract, Eyes moves
  the meter below the resource bars. The fill displays its color once, with
  brighter white detail and a separate native animated shimmer. Visible edges
  determine spacing, the old clone offsets are removed, and thickness is
  calibrated against the previous meter. The shimmer preserves its movement
  direction despite the mirror; static shaped artwork remains available if
  that animated material is missing.
- A complete configurable Wyrdnight palette for the moon disc, HDR corona,
  directional and volumetric moonlight, full visible-sky tint, fueled
  protection bubble, Wyrd boundary, and threat meter. Purple Wyrdness is the
  default; Orange Wyrdness preserves the game's regional base hues.
- One palette-aware Wyrdnight Brightness setting follows the natural visual
  fade and remains independent of threat. Its default is 0.75. At a setting
  of 1, Purple Wyrdness uses a 1.75 exposure multiplier plus +0.35 EV, while
  Orange Wyrdness leaves exposure at the native 1 multiplier and 0 EV.
  Other values scale those palette targets proportionally. Automatic and
  physical-camera exposure add EV, while fixed exposure subtracts it. Eyes
  applies after Light Control and does not modify HDRP post-exposure, gamma,
  colors, indirect diffuse lighting, or global volumes.
- Purple Wyrdness world and boundary colors use a 0.7 saturation multiplier
  by default, reducing their configured saturation by 30 percent without
  changing Rec.709 linear-light luminance, exposure, the threat-red target,
  Orange Wyrdness, or the independently configured HUD meter.
- Moon, moonlight, bubble, and boundary colors smoothly move toward a shared
  configurable world target as threat rises. Their low- and high-threat
  brightness scales and maximum color shift are independent of the meter. The
  night-sky color retains its selected base hue. World visual strength falls
  from a low-threat setting of 2 to 1.5 at maximum threat by default. Purple
  calibrates the low endpoint to an effective 3, retaining its previous look;
  Orange uses 2 directly. The world dims while the meter grows brighter.
- World lighting and palette changes caused by threat use a configurable
  two-active-second half-life by default. Gameplay threat, the meter, hunts,
  notifications, and dynamic Wyrdnight length still react immediately.
- Configurable three-ring Wyrd boundary with near, middle, and outer visual
  distances, independent brightness and thickness, and a native-style single
  ring fallback. Smooth bounded pulses remain independent of the world threat
  scale; protection, native mask intensity, gameplay detection, thickness, and
  configured radii are never changed dynamically by threat.
- Optional Grail Floating Text notifications with Minimal, Atmospheric, and
  Detailed presets, randomized text pools, immediate-repeat prevention, and
  pause-aware per-lane cooldowns. Dawn text requires a confirmed transition
  from Wyrdnight into daylight. Atmospheric and Detailed claim GFT's built-in
  night-transition event so only Eyes' nightfall and dawn text is shown. They
  also react after two or three accepted battlecries with a separate, longer
  response cooldown.
- Optional Battlecry Voice Tuner integration adds exposed-Wyrdnight threat.
  Repeated cries grant full, half, quarter, and then diminishing threat down to
  a 10 percent floor; 30 active seconds without a cry restores the full gain.
- Optional Blood Magic Expansion and Soul and Service integrations add threat
  only after a supported corpse ritual completes successfully while exposed
  outdoors during a Wyrdnight. The default 8 threat at average quality scales
  linearly from 4 to 12.
- A separate ambient-stalker lane between official hunts. One reviewed native
  creature can appear outside the camera, watch from a distance, follow when
  the Hero moves away, and use native Flee movement when deliberately pursued.
  It holds a wider observation buffer, waits briefly before another flee
  episode, and turns hostile if the pursuing Hero closes within 8 meters while
  it is fleeing. One encounter owns each actor; promotion transfers the existing
  watcher instead of replacing it with a new creature.
- A 33-profile stalker catalog: 26 ordinary candidates below 50 threat, also
  available from 50 to below 75 when elite enemies are disabled, and
  seven high-pressure Sharg, Lost Knight, Finbled Heavy, and Drowned Knight
  candidates from 50 to below 75 threat when Allow Elite Enemies is enabled.
  Player level, exact map, template safety, and three-template-failure rejection
  remain hard gates; only Wyrdspirit is universal.
- Every stalker receives a hidden aggression value. Selections below 50 threat
  use 45 to 55; selections from 50 to below 75 use 70 to 80, including ordinary
  watchers when elites are disabled. Reaching that value
  requests an eligible official hunt. Attacking it early provokes an ordinary
  fight without unlocking the official reward. Crowding one to 8 meters
  while it is fleeing also makes it defend itself; only an actual Hero attack
  adds the configured one-time provocation threat.
- Passive stalkers use an owned combat block and hidden HUD/compass presentation
  without changing factions, global perception, or general AI. They are
  volatile and unsaved. Spawns require native walkable verification, connected
  path graphs, Wyrd-protection rejection, and an expanded off-camera margin.
- A passive stalker can disappear only after it is sufficiently distant and
  continuously outside the camera. A hostile stalker never disappears or
  releases the encounter lane because of distance alone. After escape, living
  actors and descendants must be disengaged, distant and continuously off-camera
  before cleanup. Dawn lets fights finish and retains the same save exclusions.
- A capped square-root long-night danger-budget bonus based on the game's
  actual world-clock rate. Danger cost is spent only after a hunter's native
  placement and combat entry have been confirmed.
- New encounters stop in the final 60 estimated real seconds before dawn.
  Surviving fights finish normally; safe cleanup preserves normal corpses/loot.
- Accumulated encounter hazard driven by threat, night progress, quiet time,
  eligibility, and remaining danger budget. A randomized target creates
  uncertainty without frequent independent random rolls or fixed spawn
  thresholds.
- A 49-profile level- and region-aware director: one universal Wyrdspirit
  fallback plus 48 map-specific shipped enemies cross-checked against native
  location specs, open-world scene references, and NPC-template data. Horns,
  Cuanacht, Forlorn, and Sarras each receive a varied native roster; unknown
  scenes and empty regional pools fail closed.
- Threat-weighted normal-enemy selection without spawn thresholds, plus an
  explicit greater-than-75 eligibility gate for enabled elites, immediate
  profile and family repeat penalties, and session rejection after three
  template-resolution or missing-NPC failures from the same template.
- Solo and mixed encounters with weaker-sidecar preference, level and budget
  caps, and curated two- or three-member Wyrdspirit clusters. Placement is
  atomic: if any planned member fails validation, every volatile member is
  discarded and the encounter costs zero.
- The exact primary actor owns the official hunt. Killing it resolves the hunt
  and releases surviving sidecars as ordinary enemies; unrelated creatures are
  never matched by template alone.
- Applied Uneasy Night, Watchful Night, and Cursed Night gameplay presets.
  Choosing one writes the complete visible gameplay-tuning groups. Editing any
  governed value selects Custom without touching HUD, GFT, boundary, or
  diagnostics.
  Uneasy and Watchful disable elite enemies; Cursed enables reviewed elites,
  which still require Wyrd Threat greater than 75 percent.
- Protected areas, native pacifist safe zones, unrelated combat, swimming,
  travel, loading, and invalid placement prevent a hunt from spawning.
- Protected outdoor Wyrdnight areas slowly drain threat at the configured
  active-real-time rate and bypass the exposed-night rest gate at a fueled boundary.
  Watchful permits unprotected rest but adds a 45-to-75-percent interruption
  risk as threat rises. Uneasy adds no Eyes risk. Cursed uses 80 to 100 percent
  risk and blocks starting exposed rest after nightfall. Repeated short rests
  accumulate shared exposure instead of rerolling. After an interruption,
  the next accepted exposed rest starts another risk cycle.
- Native sleep interruptions remain authoritative. An Eyes interruption uses
  the native wake flow, queues one official hunt under the normal regional,
  level, budget, and placement rules. Rest becomes available again once immediate
  danger clears, without waiting for dawn. GFT reconciles directly to the final
  waking phase instead of announcing transitions slept through.
- Show Wyrdnight Rest Availability is enabled by default. It greys out the
  fireplace REST button when immediate danger or Eyes' Wyrdnight rules prevent rest.
  Hovering or selecting REST shows a short reason in its existing description.
  Disabling this presentation setting leaves the button native while the final
  accepted-rest guard and interruption rules remain active.
- Every spawned member must enter combat and acquire the exact Hero before the
  atomic composition is confirmed. A nearby disengaged official hunter may
  receive at most three native combat reacquisition requests, two active
  seconds apart and only while the Hero remains exposed in the same exterior.
  By default, up to four nearby ordinary non-unique guards within 24 meters of
  the Hero may join against exact active official-hunt members that are also
  within 24 meters of that guard, including sidecars. Unique, quest, story,
  bodyguard, and other structurally protected actors are excluded. Temporary
  unsaved hostility targets only exact hunters, and ambient stalkers are never
  targeted. A hunter already fighting an assisting guard or player-owned summon
  is not forced back onto the Hero by Eyes' limited
  reacquisition safeguard.
- Hunters, stalkers, native summoned descendants and equipment they still own
  stay out of saves. Loot transferred to the player saves normally. This does
  not repair existing saves with missing actor references.
- Soul and Service 3.8.8 or later leaves passive stalkers alone during autonomous
  targeting. Explicit Attack can provoke one; player-owned summon damage shares
  Eyes' existing combat-threat cap. Persistent servant creation still rejects
  temporary Eyes actors.
- During borrowed-character sequences such as Sarras Afterimages, Eyes releases
  its encounters, clock, rest restrictions and presentation, then resumes normal
  play with activity grace. Main-character configuration is retained.
- A watcher that turns hostile but never establishes combat can retire after
  30 active seconds plus ten continuously safe seconds with its whole living
  actor tree at least 25 metres away, disengaged and off-camera. This releases
  the hunt slot without threat relief; established fights keep normal rules.
- Killing the official hunter grants the greatest threat relief. Sustained
  outdoor escape or entering an interior grants less relief and generally longer
  Recently Pursued recovery. Failed placement spends no danger budget.
- When Diagnostics is enabled, optional concise GFT System notifications show
  useful internal state, threat-source, pacing, eligible-pool, final-weight,
  composition, cost, budget, placement, and resolution summaries. Full detail
  remains in the BepInEx log, and GFT absence or failure cannot stop gameplay.
- HUD, native-boundary, and GFT presentation failures are isolated from core
  threat and encounter behavior and logged once. Exact meter text updates only
  when its rounded value changes, and boundary colors are reparsed only after
  their configured text changes.

Requirements
------------

- Tainted Grail: The Fall of Avalon on the Mono branch.
- [BepInEx 5 Mono](https://www.nexusmods.com/taintedgrailthefallofavalon/mods/50?tab=description).

Plugin GUID: ks.tgfoa.eyes-in-the-dark

Configuration
-------------

Config path:
BepInEx/config/ks.tgfoa.eyes-in-the-dark.cfg

The FoA Mod Manager config title is simply "Eyes in the Dark"; the installed
package retains the full Wyrdnight Overhaul name. Its primary sections keep
common choices concise, while detailed gameplay, stalker, boundary, visual,
and diagnostic controls are clearly labeled Advanced.

Defaults:

- Enabled: true
- Show Wyrdnight rest availability: true
- Allow unprotected Wyrdnight rest: true
- Added unprotected-rest interruption chance: 45 percent at zero threat to
  75 percent at maximum threat
- Dynamic timescale: enabled
- Day length: approximately 60 real minutes
- Quiet zero-threat night length: approximately 6 real minutes
- Maximum-threat night length: approximately 12 real minutes
- Live Wyrdnight length: interpolates from 6 to 12 minutes with current threat
- Gameplay preset: Watchful Night
- Passive threat per complete exposed night: 25
- Actual sprint or fast-swim threat per minute: 4; short bursts count
- Maximum combat threat per short window: 2
- Combat response delay: 1.5 active real-time seconds
- Eligible Wyrd kill threat: 5
- Unique acquisition threat per item: 0.75
- Successful compatible corpse ritual threat: 8 at average quality, scaling
  linearly from 4 at zero quality to 12 at maximum quality
- Protected decay per active real-time minute: 4
- Interior decay per active real-time minute: 1
- Maximum load reconstruction by dawn: 8
- Load and interior-exit grace: 15 active real-time seconds
- Show exact threat value: false
- Purple / Orange threat meter base colors: #1F003F / #3F1F00; selected by
  the active Wyrdness palette
- Purple / Orange threat meter red target colors: #320000 / #320000
- Purple / Orange threat meter brightness: 1.0 / 1.0 on a 0-to-3 range; each
  point applies 3 times the configured RGB before the meter threat scale
- Purple / Orange maximum meter color shift: 0.8 / 0.8
- Meter brightness at zero / maximum threat: 0.8 / 1.2
- Meter offset adjustments: 0, 0 (automatic native visible-edge placement)
- Adjust summon UI for the standalone meter: enabled; automatic one-row lift
  with a -10 additional vertical offset in 1440p-reference pixels
- Base nightly encounter budget: 52
- Long-night bonus scale: 0.35
- Maximum long-night bonus: 0.75, for a maximum total budget of 91
- Base/threat/night-progress hunt pressure per minute: 0.14, 0.60, 0.14
- Randomized accumulated-pressure threshold: 0.85 to 1.15
- Warning duration: 6 active real-time seconds
- Curated danger costs: 8 to 44 according to native level, durability,
  combat role, elite classification, and pack safety
- Encounter cost multiplier: 1.0
- Maximum encounter size: 2, further capped by player level and profile safety
- Additional hunter chance: 0.75 maximum, reached at 75 threat for the first
  companion. At 75+ threat, new hunts prefer stronger eligible regional leads
  when affordable; low-level and low-budget fallback remains available.
- Allow elite enemies: false; when enabled, reviewed high-pressure stalkers
  use the 50-to-below-75 band, while reviewed official elites still require
  threat greater than 75 percent and can never be sidecars
- Hunter requested spawn distance: 35 meters
- Nearby guard assistance: enabled; 24-meter Hero-to-guard and guard-to-hunter
  radius, with four distinct guards per official hunt
- Outdoor escape: 80 meters sustained for 10 active real-time seconds
- Official hunter kill threat relief: random 20-30; escape relief: 15
- Watchful kill/escape recovery: random 45-75 / 60-90 active real-time seconds
- Uneasy kill/escape recovery: 75-90 / 75-90 seconds; Cursed: 45-60 / 60-75
- Relief and recovery each roll once on resolution; equal min/max bounds give
  fixed outcomes. A maximum below minimum uses minimum. Pauses and setting edits
  never reroll an active recovery
- Failed-placement retry recovery: 30, then 60, then 90 active real-time
  seconds; the first two failures retain the ready opportunity
- Ambient stalkers: enabled
- Ambient cooldown: randomized 55 to 165 active seconds at zero threat; the
  upper bound shrinks smoothly to 70 seconds as threat approaches 50
- Stalker provocation threat: 6, applied once to the exact attacked stalker
- Stalker requested spawn distance: 45 to 70 meters
- Passive stalker disappearance: at least 65 meters away and continuously
  outside the camera for 2.5 active seconds
- Boundary customization: enabled
- Boundary style: Three Rings
- Three Rings follows the actual night clock and native protection zones.
  Rings hide in daylight, protected areas, interiors and loading transitions,
  and recover after the renderer resets. Single Ring keeps native visibility.
- Boundary color: #B878FF
- Boundary brightness: 1.0 (internally preserves the vanilla-equivalent HDR
  peak)
- Near ring radius / brightness / thickness: 10 / 0.05 / 0.25
- Middle ring radius / brightness / thickness: 20 / 0.05 / 0.25
- Outer ring radius / brightness / thickness: 30 / 0.05 / 0.25
- Organic boundary pulse: enabled; amount 0.8 (configurable to 1.0);
  independent per-ring duration of 2.5 to 6 seconds before speed scaling
- Wyrdnight visuals: enabled
- Natural visual transition: 60 active real-time seconds. Dusk fades the
  integrated environment and protection-bubble palette from 30 seconds before
  nightfall until 30 seconds after nightfall;
  dawn fading begins during the final 60 real seconds of the Wyrdnight and
  finishes at dawn. Gameplay, world-clock phase, meter visibility, and
  protection state remain immediate.
- Wyrdness palette: Purple Wyrdness; Orange Wyrdness is available
- Wyrdnight brightness: 0.75; configurable from 0 to 2. At 1, Purple uses 1.75x
  exposure plus +0.35 EV and Orange retains native 1x exposure with 0 EV
- Purple Wyrdness saturation: 0.7; configurable from grayscale at 0 to the
  complete configured world and boundary saturation at 1 while preserving
  Rec.709 linear-light luminance
- World brightness at zero / maximum threat: 2 / 1.5; Purple calibrates the low
  endpoint to 3, Orange uses 2 directly; dims as threat rises
- Threat lighting smoothing half-life: 2 active real-time seconds
- World threat target color / maximum world color shift: #FF0000 / 0.8
- Moon surface color / tint / HDR intensity: #3200FF / 0.75 / 1.5
- Moon surface multiplier at maximum threat: 2; scales smoothly from 1 at zero
  threat and multiplies surface intensity and world brightness in both palettes.
  Configurable from 0 to 8; set to 1 to disable. Corona and moonlight are separate.
- Moon corona: enabled; color / intensity: #8000FF / 1.5
- Directional and volumetric moonlight color / tint: #3F007F / 1
- Full Wyrdnight sky tint: enabled; #7133AF / 1.0. This layer uses the sky
  material's _SkyTint property, keeps its configured tint strength while its
  brightness follows the world threat-brightness scale, and never shifts
  toward red. It does not directly alter fog, clouds, terrain lighting, or
  reflections.
- Fueled protection-bubble tint: enabled; #B050FF; body/border intensity 1 / 1
- GFT notifications: enabled
- GFT Wyrd color group: Purple by default; switches live to Orange with the
  Orange Wyrdness palette
- GFT notification preset: Atmospheric
- Detailed exact threat: false
- GFT atmospheric cooldown: 8 active real-time seconds
- GFT battlecry-response cooldown: 15 active real-time seconds
- GFT diagnostic System cooldown: 1 active real-time second
- Diagnostics: false
- Show GFT diagnostics: true; inactive while Diagnostics is false
- Diagnostic threat override: disabled; override value 0
- Diagnostic timescale override: disabled; multiplier 1.0

The final Import Previous Settings tab reports compatible config backups and
provides a conservative one-shot import action.

Version 1.5.3 regenerates configuration for maximum-threat world brightness
of 1.5 and #320000 threat-meter red targets in both palettes. Untouched old
defaults adopt the new values; compatible customizations remain recoverable.

Version 1.5.2 resets World Brightness at No Threat to 2 because its default and
Purple calibration changed. Older custom values for that setting are not
restored; other compatible customizations remain recoverable.

Version 1.4.9 regenerates configuration for the new pacing defaults and explicit
minimum/maximum relief and recovery settings. Old customized fixed-outcome
values do not migrate into the new ranges; unrelated compatible customizations
remain recoverable as Custom.

Version 1.4.5 regenerates configuration for 14 changed visual defaults,
including world lighting that dims as threat rises. Untouched old defaults
adopt the new values while compatible customized settings remain preserved.

Version 1.3.1 regenerates configuration because OwnRestMenu and
RestClockLabelFormat were removed when clock and time presentation moved to
Glorious UI, and ShowWyrdnightRestAvailability now controls only the fireplace
REST-button state. Other compatible durable customizations remain eligible for
conservative recovery.

Version 1.1.4 regenerates configuration because PurpleWyrdnessBrightness was
removed and the existing diagnostic GFT System cooldown default changed from
3 seconds to 1 second. Compatible durable customizations remain eligible for
conservative recovery; the retired brightness value is intentionally skipped.

Version 1.0.7 regenerates configuration because the quiet and maximum-threat
Wyrdnight defaults changed from 5/15 to 6/12 minutes and the raw
BoundaryHdrIntensity setting was replaced by normalized BoundaryBrightness.
Compatible durable customizations remain eligible for conservative recovery;
the retired raw boundary value is intentionally not imported.

Version 1.0.6 regenerates configuration because the existing
BattlecryResponseCooldownSeconds default changed from 45 to 15 active seconds.
Genuine customized values remain eligible for conservative recovery.

Version 0.9.8 regenerates configuration because the former DayTimescale and
NightTimescale multipliers were replaced by real-minute day, base-night, and
maximum-threat-night durations. Other compatible durable customizations are
preserved, while the new diagnostic override remains safely disabled.

Version 0.9.7 regenerated configuration because NightSkyAmbientColor now
controls the complete visible-sky tint rather than the narrow night-texture
tint. Compatible customized color and strength values remain eligible for
restoration. Version 0.9.6 regenerated configuration because the former boundary-only
threat toggle, intensity range, and thickness escalation were replaced by the
shared Wyrd visual response. Other compatible durable customizations are
preserved. The retired Purple Moon Test config is not imported.

Diagnostics
-----------

State transitions, threat reconstruction, stage changes, dawn resets, rest
safety and post-sleep reconciliation, pacing,
hazard commitment, official and ambient eligibility filters, final selection
weights, hidden aggression, movement transitions, camera-safe placement,
encounter composition, placement identity, budget spending, hunt resolution,
presentation failures, and accepted activity sources are written to
BepInEx/LogOutput.log. Every 30 active outdoor-night seconds, compact hunt and
ambient summaries report blocking reasons, pressure, recovery, budget, watcher
distance and camera bounds visibility, even with Diagnostics disabled. Camera
bounds visibility does not prove an unobstructed line of sight. First camera
sightings are also logged once per watcher. Enable Diagnostics for ten-active-second passive/decay
summaries plus input-queue and load-state detail. Discrete activity, selection,
placement, and outcome events remain immediate. If Grail Floating Text is
installed, Diagnostics also shows
concise low-priority System summaries of meaningful behind-the-scenes changes;
these use immediate delivery and do not queue stale messages through loading
or menus. Unsafe or unknown states remain Inactive and include their reason in
the transition log.

Override World Timescale is a diagnostics-only testing control. When enabled,
it replaces normal dynamic day and Wyrdnight timing with a fixed multiplier of
the vanilla world clock. A value of 1 is vanilla speed, 2 is twice as fast, and
0.5 is half speed. It never changes combat, animation, effect, or pause speed.

Compatibility
-------------

- Grail Floating Text is optional. It provides atmospheric notifications,
  diagnostics-only System summaries, and the soft main-menu notice when Wyrd
  Hunt and Eyes in the Dark are both loaded. Atmospheric and Detailed replace
  GFT's built-in Wyrdnight falls/fades text while active; Minimal and disabled
  Eyes notifications leave GFT's default messages available. Minimal remains
  focused on official hunts; Atmospheric adds only witnessed stalker
  disappearances; Detailed adds sightings, retreats, and escalation flavor
  without revealing a stalker's hidden aggression value.
- Glorious UI is optional. Eyes remains the sole Wyrd Threat meter owner;
  Glorious requests its below-resource-bars layout and can independently
  provide a noon-at-top rest clock with matching time formatting.
- Blood Magic Expansion is optional. Successfully completed exposed-Wyrdnight
  corpse drains add quality-scaled threat; incomplete or rejected rituals do
  not report completion.
- Soul and Service 3.2.7 or newer is optional. Successful ordinary corpse
  harvests add the same quality-scaled threat. Failed or repeated harvests,
  greater-soul portions, living-servant unbinding, and Blood Magic-executed
  servant remains do not report completion.
- Wyrd Hunt is flagged as incompatible with Eyes in the Dark. Do not run both
  night directors together.
- Custom Timescale (Nexus mod 76) is flagged as incompatible because it and
  Eyes both modify the GameRealTime weather rate. GFT shows one compatibility
  notice when both are loaded; neither mod is disabled or reconfigured.
  https://www.nexusmods.com/taintedgrailthefallofavalon/mods/76
- KS Wyrd Hunt Addon is retired and should not be installed with Eyes in the
  Dark. Its useful preset and composition ideas now live in this project.
- Purple Moon Test is fully integrated and retired. Do not install its
  standalone DLL alongside Eyes in the Dark.

Known Beta Limits
-----------------

- The native roster is intentionally curated. Only explicitly reviewed elites
  can be enabled; friendlies, summons, bosses, minibosses, challenge, trial,
  story, custom, arena, and hero-summon variants remain excluded.
- Wyrd Threat and active encounters do not add custom save persistence. Loading
  reconstructs only modest dawn-progress threat, and volatile spawned hunters
  and stalkers are excluded from saves.
- No indoor hunts, custom enemies, rewards, bosses, unique actors, summons, or
  third-party encounter-profile framework are included.

Troubleshooting
---------------

- If the meter is missing, confirm that the player is outdoors during a valid
  Wyrdnight and not in a loading or transition state. Indoors it is hidden by
  design while threat decays slowly.
- If no hunt occurs, check protection, unrelated combat, swimming, travel,
  player level, exact map, remaining danger budget, and the BepInEx log.
- If no stalker appears, check the below-75 threat limit, Allow Elite Enemies,
  current official-hunt lane, player level, exact map, protection, combat, and
  diagnostics. Failed off-camera or path-connected placement is safely retried.
- Enable Diagnostics for concise GFT System summaries and fuller log details.
  Invalid selection or placement safely costs zero.
