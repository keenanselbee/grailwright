# Eyes in the Dark 1.6.3 in-game matrix

Candidate:

- Eyes in the Dark `1.6.3`
- Blood Magic Expansion `3.3.1` when the corpse-drain cases call for it
- Battlecry Voice Tuner `1.1.4` when the battlecry cases call for it
- Glorious UI `1.7.7` when the integration case calls for it
- Grail Floating Text `2.7.0` when the notification case calls for it
- Soul and Service `3.9.7`, Steel and Bone `4.5.3`, and Enemy Respawn Control `2.2.2` for combined cases
- Tainted Grail Mono Steam build `25629220`

Run the release smoke gate first against the local `1.6.3` candidate after authorized deployment. Keep
Wyrd Hunt,
Custom Timescale, and KS Wyrd Hunt Addon absent except for isolated
incompatibility-notice cases.
For each failure, save the relevant BepInEx log, fix the candidate, rebuild, and
repeat the failed case plus adjacent state transitions.

Use Diagnostics only where requested. Its GFT System summaries are testing
output; the BepInEx log remains the authoritative detailed record.

## Release smoke gate

### Settlement border color acceptance

The private bundle and runtime lifecycle fixtures do not prove native rendering.
Run these against the candidate after authorized deployment.

| ID | Check | Status |
| --- | --- | --- |
| BORDER1 | At the Horns and Allmother during Purple Wyrdnight, confirm both vertical and ground runes are purple, retain their shapes and animation, and have no missing textures or VFX errors. Check the log for successful private variant loading. | Pending |
| BORDER2 | Change Settlement Border Color and intensity (0, 1, and 3) under Advanced - Visual Layers. After a brief effect restart, both rune layers follow the new hue/brightness; alpha fade and bonfire appearance remain unchanged. Test Purple Wyrdness Saturation as well. | Pending |
| BORDER3 | Switch to Orange Wyrdness, disable settlement tint, disable Wyrdnight visuals, and cross dusk/dawn, travel, and save/reload. Original visuals return when appropriate, without lingering purple copies, missing effects, or repeated errors. | Pending |
| BORDER4 | Cross the settlement boundary in both directions with tint on/off and intensity zero. Native safe-zone protection, threat decay, and rest eligibility remain identical. Bonfire controls and ground-ring controls still work independently. | Pending |

### Wyrdknight return acceptance

The 1.6.2 native-reference build and the real-Harmony return fixture pass (115
assertions). The fixture uses native doubles, including string-only save data
and the discarded-NPC/loot-corpse transition; it does not establish native
serialization, placement, reward or quest behavior. These checks remain Pending.

| ID | Check | Status |
| --- | --- | --- |
| WK1 | Defeat the active Wyrdknight after native soul progression unlocks it. Confirm no repeat before three full in-game days; after that, normal exposed Wyrdnight conditions can produce another encounter with native strength and loot. | Pending |
| WK2 | Save/reload during the wait, switch between characters, and advance time through rest/travel. Each playthrough retains its own remaining delay. An already-defeated save without a timestamp begins a full delay on first observation. | Pending |
| WK3 | Fight and kill the returned Wyrdknight, then loot its corpse. New Eyes hunts/watchers do not overlap the living knight; its corpse does not block later encounters or lose native loot/story behavior. Repeat across native night cleanup. | Pending |
| WK4 | While an Eyes hunt, watcher, warning, departure, rest interruption or unrelated combat is active, no new Wyrdknight is admitted. Repeat around load, travel, dawn and protected interiors. | Pending |
| WK5 | Adjust the 1-30 day cooldown, toggle returns, change presets and import settings. Values persist independently; disabling restores native admission, and a native defeat while disabled starts a fresh wait when reenabled. | Pending |

### Level-sensitive leadership acceptance

| ID | Check | Status |
| --- | --- | --- |
| LEVEL1 | Compare low- and high-level characters in the same region and threat band over multiple hunts/watchers. Weaker leaders become less frequent; regional identity and occasional weaker encounters remain. | Pending |
| LEVEL2 | With elites disabled and a depleted nightly budget, eligible encounters still work. Let a weak watcher promote: the same actor leads with normal companion and budget limits. | Pending |

### High-threat pacing acceptance

Automated director checks cover policy and limits. These live checks remain
Pending until observed in the game.

| ID | Check | Status |
| --- | --- | --- |
| PACE1 | With elites disabled and threat between 50 and 75, an ordinary watcher can appear after an eligible cooldown; its hidden aggression uses the 70-80 range. | Pending |
| PACE2 | During unrelated outdoor combat, pressure grows at half speed without another hunt spawning. After combat, eight active seconds and a fresh full warning precede placement. | Pending |
| PACE3 | At sustained 75+ threat, new hunts favor stronger affordable regional leads and eligible companions while preserving recovery, budget and maximum group size. | Pending |
| PACE4 | With Diagnostics disabled, the log records compact pacing summaries and watcher distance/camera data. Compare an unseen watcher against the log; camera bounds do not establish clear line of sight. | Pending |

### Watcher gameplay acceptance

Automated runtime checks exercise real mod code with native doubles. These
in-game checks remain Pending until observed in the game.

| ID | Check | Status |
| --- | --- | --- |
| W1 | Compare the same activity and ongoing exposure with no watcher, a passive watcher, and a fighting watcher: only passive watching doubles new gains. Load reconstruction and threat reductions are unchanged. | Pending |
| W2 | Chase without attacking across several watcher instances. Success commits retreat; failure keeps evasive movement. Repeat approaches never reroll; crowding within 8 m can provoke combat. | Pending |
| W3 | Kill a watcher before promotion. Receive one 5-10 threat reduction, no generic Wyrd-kill surcharge, and no full hunt recovery. Duplicate kill callbacks or later corpse interactions cannot repeat it. | Pending |
| W4 | Let threat cross the watcher threshold. The same living creature leads a hunt, with normal budgeted companions where eligible, and full official rewards only after confirmation. | Pending |
| W5 | Change budget, disable the feature, kill the watcher, enter protection, load, or reach dawn during companion initialization. No duplicate actor, orphan descendant, late promotion or double reward appears. | Pending |
| W6 | Save/load around promotion, lead death and surviving companions. Temporary creatures and their equipment remain unsaved; collected loot saves normally. | Pending |
| W7 | Leave a passive watcher visible through dawn: no further amplification or promotion. Existing fights and safely retiring descendants retain ownership. | Pending |
| W8 | Edit and reload all four Watchers settings; change gameplay presets and import compatible previous values. Settings persist independently and appear in the intended manager order. | Pending |

### Rest and refuge acceptance

Automated policy and native-double runtime checks do not certify live scene
geometry, animation, save restoration or quest behavior. These native checks
remain Pending until observed; retain a disposable save and the diagnostic log.

| ID | Check | Status |
| --- | --- | --- |
| R1 | Place, light, upgrade and rest at an ordinary portable bonfire in a supported quiet home; save/reload and revisit the camp. Native collision, water and combat placement restrictions still work. | Pending |
| R2 | Rest through Wyrdnight in a peaceful interior with no eligible enemies; no added local interruption or attacker appears. | Pending |
| R3 | At 100% local chance, rest near an ordinary hostile dungeon enemy with a direct walking route. Native interruption UI occurs and the same enemy attacks after the fade and controls return. | Pending |
| R4 | Clear the R3 enemies, repeat rest, save/reload and repeat again. Added local risk stays absent until native enemies return. | Pending |
| R5 | An enemy behind a closed door, wall or on another floor does not qualify. Friendly, dead, summoned, unique, dialogue and story-on-death actors do not qualify. | Pending |
| R6 | Repeat in a normally peaceful building with current hostile ordinary occupants. Location classification alone does not grant immunity. | Pending |
| R7 | Confirm a native scripted interruption retains priority; no second custom attacker is queued. Cancel, split and repeat identical rest without a fresh random roll. | Pending |
| R8 | Kill or change the original enemy, disable the feature, load a save or leave the scene during a pending wake. No replacement enemy or delayed attack follows. | Pending |
| R9 | Escape combat through an ordinary supported exterior/interior door in both directions. Locked, required-item, hidden, overridden and unsupported scene portals retain restrictions; fast travel remains native. | Pending |
| R10 | Indoor ordinary camps hide companion talk and pet recall, while outdoor camps retain both; other item-placement types remain native. | Pending |
| R11 | Change and reload all five Rest and Refuge settings; outdoor preset changes leave them alone. Disable Indoor Camping and compare native scene restrictions. | Pending |
| R12 | With Interior Bonfire installed for an isolated overlap check, confirm the log warning. Disable one overlapping feature for normal testing. | Pending |

### Existing Wyrdnight smoke checks

These checks are the practical release gate. The complete extended
matrix remains below for deeper feature and soak coverage.

| ID | Detailed cases | Release check | Status |
| --- | --- | --- | --- |
| S1 | A1 | Eyes-only exterior startup | Pending |
| S2 | A2 | Eyes, GFT, and Glorious startup together | Pending |
| S3 | B1 | Daylight hides Wyrdnight presentation | Pending |
| S4 | B3 | Glorious placement produces one Eyes-owned meter | Pending |
| S5 | B6-B7 | Interior entry and exterior return preserve threat correctly | Pending |
| S6 | B15-B16, B29 | Exposed and protected rest availability remains correct | Pending |
| S7 | B21 | Purple and Orange meter colors, brightness, and red shift | Pending |
| S8 | B26-B27 | Dusk transition and pause behavior | Pending |
| S9 | B33, B37 | Direct load and retained-threat presentation | Pending |
| S10 | B35-B36 | Quick-menu 12-hour, 24-hour, and disabled formatting | Pending |
| S11 | C3, C8 | Combat threat input and dawn reset | Pending |
| S12 | E8, E10, H2 | Failed placement, resolved hunt, and final log review | Pending |
| S13 | E26-E29 | Guard assistance eligibility, range, cap, sidecars, and reacquisition | Pending |
| S14 | B13, B41-B42, D4 | Applied gameplay presets, Custom edits, manager refresh, persistence, and scope | Pending |
| S15 | B58-B59 | New visual defaults: darker world, brighter meter, and preserved custom settings | Pending |
| S16 | I1-I2 | Disposable-save quickload and cold restart with equipped hunters, sidecars, retained corpses and transferred loot | Pending |
| S17 | I3 | Tidewraith child initialization, owner death and forced cleanup with save/load | Pending |
| S18 | I4-I5 | SAS passive targeting, deliberate Attack, descendants, shared combat cap and summon tanking | Pending |
| S19 | I6 | Quest-adjacent guards retain original relationships, story and save state after assistance | Pending |
| S20 | I7 | All borrowed-character sequences, death/retry, same-Hero restoration and no clock catch-up | Pending |
| S21 | I8 | Combined SAS/BME corpse rituals and corpse-retention settings | Pending |
| S22 | I9 | Combined summon HUD, Glorious and GFT rebuild/disable/re-enable | Pending |
| S23 | I10 | Representative Watchful nights with Steel and Bone and Enemy Respawn Control | Pending |
| S24 | E30-E36, F21 | Regional variety, native automatic-spawn ownership, watcher handoff, recovery and schema-28 tuning | Pending |
| S25 | J1-J11 | Earlier pacing, short sprint credit, 60-second admission cutoff and safe dawn departure | Pending |
| S26 | K1-K5 | Ground-ring day/night visibility, physical protection, sight compatibility and renderer recovery | Pending |
| S27 | L1-L4 | Failed watcher engagement recovery, safe cleanup and resumed hunt scheduling | Pending |
| S28 | L5-L6 | Purple/Orange low-threat calibration and selective schema-29 reset | Pending |

## Extended matrix

## A. Startup and optional integrations

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| A1 | Eyes only; load an exterior save | Clean startup; gameplay works without GFT or Glorious | Pending |
| A2 | Eyes + GFT + Glorious; load the same save | All three load without exceptions; Eyes reports the optional integrations | Pending |
| A3 | Eyes + GFT + Wyrd Hunt, main menu only | One GFT System notice says `Wyrd Hunt is flagged as incompatible with Eyes in the Dark.` Neither plugin is altered | Pending |
| A4 | Remove Wyrd Hunt and KS Wyrd Hunt Addon; reload | No incompatibility notice; no legacy meter or addon behavior | Pending |
| A5 | Eyes + GFT + Custom Timescale, main menu only | Exactly one GFT System notice says `Custom Timescale is flagged as incompatible with Eyes in the Dark.` Neither plugin is altered | Pending |

## B. Night state, meter, and boundary

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| B1 | Daylight exterior | Threat meter and all three owned boundary rings hidden | Pending |
| B2 | Valid exterior Wyrdnight without Glorious and at least one active summon | Meter is visible above health, mirrored horizontally and vertically; the summon row rises by one resource-bar row without overlap | Pending |
| B3 | Same state with Glorious enabled | Same Eyes-owned meter appears below resource bars with no duplicate; the summon row remains at Glorious/vanilla placement | Pending |
| B4 | Disable and re-enable Glorious layout control while summons and the meter remain visible | Meter falls back above health and raises the summon row, then returns below the bars and restores the summon row without duplication or accumulated movement | Pending |
| B5 | Enter a protected outdoor area during Wyrdnight | Meter remains visible; threat decays at the protected rate; no hunt advances | Pending |
| B6 | Enter an interior during Wyrdnight with active summons | Meter hides, the summon row returns to its unmodified position, and threat decays slowly instead of resetting | Pending |
| B7 | Exit the interior | Meter and automatic summon-row clearance return with retained threat; activity grace prevents an immediate surge or hunt | Pending |
| B8 | Fast travel, portal, and loading-screen transitions | Meter fails hidden during transitions and returns once the exterior state is valid | Pending |
| B9 | With active summons, rebuild the HUD and change resolution, UI scale, Adjust Summon UI, and Extra Summon UI Vertical Offset | One correctly positioned meter remains readable and attached; automatic clearance tracks one live resource-bar row, the -10 default preserves its 1440p-reference physical spacing, the extra offset responds without drift, and disabling the adjustment restores the current external baseline | Pending |
| B10 | Observe the default layered boundary at normalized brightness 1.0, then change brightness and each ring's radius, brightness, and thickness | The 1.0 default retains the prior vanilla-equivalent HDR peak; three distinct near/middle/outer rings respond independently; protection behavior, gameplay detection, and native mask intensity do not change | Pending |
| B11 | Raise and lower threat, then test pulse amounts 0, 0.8, and 1.0 | Every ring has its own smoothly changing target and timing; threat response remains shared and no ring radius moves; 1.0 stays within dim-to-double brightness | Pending |
| B12 | Pause, resume, select Single Ring, disable customization, then re-enable Three Rings | Pulses freeze while paused; native presentation is restored cleanly in single/disabled modes; no duplicate pass or material leak appears after re-enable | Pending |
| B13 | Review FoA Mod Manager from top to bottom | General contains the master and independent controls; World Clock, HUD, Boundary Appearance, Wyrdnight Appearance, and Notifications follow; Gameplay Preset is immediately followed by its three clearly labeled governed-value sections, then Advanced groups, Diagnostics, and Import Previous Settings last; units are visible in labels | Pending |
| B14 | During daylight, rest outside a protective boundary without crossing into night | Native rest remains available and no Eyes denial appears | Pending |
| B15 | Apply Cursed Night, then target and repeatedly use an exposed bed or fireplace during an active outdoor Wyrdnight; also trigger an upgraded-bonfire action refresh | REST uses the game's greyed-out, inactive presentation before and after refresh; the clock never opens and Eyes queues no warning message | Pending |
| B16 | During an active Wyrdnight, rest at a fueled protective point | Rest proceeds using the native safe-rest and interruption checks; if nothing interrupts it, the Hero may sleep through the Wyrdnight | Pending |
| B17 | Start from a schema-12 config with the old untouched false unprotected-rest default and genuine customized gameplay, HUD, and sky values | A beside-config backup is created; the current schema adopts the true Watchful rest default and palette-preserving brightness behavior while restoring compatible durable values | Pending |
| B18 | Purple palette at 0, 50, and 100 threat; compare Purple Wyrdness Saturation at 0, 0.7, and 1 | Moon surface, corona, moonlight, sky, bubble, and boundary move from grayscale through 70 percent configured saturation to full configured saturation while preserving Rec.709 linear-light luminance and exposure; red-shifted world layers still approach the unchanged threat-red target, and the independently configured meter is unaffected | Pending |
| B19 | Observe NightSkyAmbientColor at 0, 50, and 100 threat | The complete visible sky retains its configured tint strength and selected purple hue while the tinted color brightness follows the shared scale; original sky emission, fog, clouds, terrain lighting, and reflections are not directly changed | Pending |
| B25 | Compare the same scene with Light Control enabled and disabled | EITD retains visible-sky tint ownership; Light Control independently changes intensity and volumetrics, runs before Eyes for shared exposure paths, and neither mod fights over _SkyTint | Pending |
| B20 | Orange Wyrdness palette at low threat in each open-world region; change Purple Wyrdness Saturation from 0 to 1 | Moon, corona, moonlight, sky, bubble, and boundary derive their base hue from that region's original game values rather than using a hard-coded orange, and the Purple-only saturation control changes nothing | Pending |
| B21 | Set distinct Purple and Orange threat-meter base colors, red targets, and brightness values; switch palettes and compare low and high threat | Meter selects the active palette's complete color pair and brightness, responds live across the 0-to-3 range, applies 3x RGB per setting point, retains a clearly visible Purple or Orange base without mana-blue contamination, and shifts smoothly toward its configured red target | Pending |
| B22 | Disable Wyrdnight visuals, enter an interior, return outside, and re-enable | Disablement and the interior restore game-owned environment values immediately; the boundary returns to its base response while the independently configured meter retains its palette, brightness response, and color shift without stale state | Pending |
| B23 | Change every moon, sky, bubble, scale, and red-shift setting live | The next stable visual update adopts the value without cumulative HDR gain, duplicate materials, or a restart | Pending |
| B24 | Exercise normal and Ultra Plus day/night systems plus two fueled protection bubbles | Every integrated Purple Moon Test layer applies once per live instance and restores safely; protection radius, fuel, mask, timescale, and gameplay remain unchanged | Pending |
| B26 | Remain in one stable exterior through natural dusk and dawn with transition duration 60 | Dusk presentation begins approximately 30 real seconds before nightfall, is half blended at the boundary, and finishes approximately 30 seconds after; dawn presentation begins fading when approximately 60 real seconds remain and finishes at dawn. Phase, timescale, meter, and protection still switch immediately | Pending |
| B27 | Pause halfway through a natural presentation transition, then resume | The visual blend freezes while paused and completes over the remaining active real time without a visible jump | Pending |
| B28 | Load between scenes, enter an interior, disable Eyes, and set transition duration to 0 in isolated checks | Short loads hold the last confirmed presentation; confirmed interiors/disablement restore immediately; zero duration snaps at the natural phase boundary without stale materials or ownership | Pending |
| B29 | During active Cursed Wyrdnight exposure, compare Show Wyrdnight Rest Availability enabled and disabled at the same unprotected fireplace | Enabled greys out REST; disabled leaves the native button state; neither setting changes the final accepted-rest guard or interruption policy | Pending |
| B30 | Install Glorious UI 1.7.6 with Eyes 1.5.3 and use mouse, keyboard, and controller in its Sensible Rest Menu | Glorious alone rotates and labels the clock, Eyes alone updates Wyrdnight REST-button availability, and all input and gameplay rules remain aligned | Pending |
| B31 | Disable Glorious UI's Sensible Rest Menu while Eyes remains enabled | The native clock layout and time text return while Eyes continues to show Wyrdnight REST-button availability | Pending |
| B32 | Use an exposed rest point during active Watchful Night | REST remains available if the game otherwise permits it; native interruption is checked first and Eyes then applies 45-to-75-percent threat-scaled cumulative risk | Pending |
| B33 | Load directly into an exterior Wyrdnight from the title screen and through a same-night fast travel | The first visible rendered frame retains/applies the Wyrdnight palette without a brighter vanilla flash; no stale purple survives a confirmed daylight or interior destination | Pending |
| B34 | Open and cancel protected rest, then open it again and ACCEPT a time skip | Opening and accepting rest do not flash vanilla lighting before the native fade; final waking daylight or Wyrdnight presentation is correct when the camera returns | Pending |
| B35 | In Glorious UI, view the quick-menu clock with TwelveHour selected at midnight, noon, and an evening time | The native world time is shown as 12:xx AM, 12:xx PM, and h:mm PM with no leading zero | Pending |
| B36 | In Glorious UI, select TwentyFourHour or disable quick-menu formatting and rebuild/reopen the wheel | The game's native quick-menu time text remains active | Pending |
| B37 | Load a save with substantial retained Wyrd Threat directly into a Wyrdnight | Gameplay, stage, meter fill, and night duration use loaded threat immediately while only its world-palette red shift ramps in smoothly over 10 active seconds | Pending |
| B38 | Compare both palettes through dusk and dawn with Wyrdnight Brightness at 1 | Purple maps to 1.75x exposure plus +0.35 EV; Orange leaves exposure native at 1x and 0 EV; both remain independent of threat and follow the presentation fade | Pending |
| B39 | Repeat B38 with Light Control enabled and disabled and Wyrdnight Brightness at 0, 0.5, 1, and 2 | Each palette scales its exposure targets proportionally after Light Control in every native exposure mode; live changes respond cleanly; HDRP post-exposure, gamma, colors, and global volumes remain untouched | Pending |
| B39a | Compare native indirect diffuse lighting across both palettes and every Wyrdnight Brightness value | Eyes never changes indirect diffuse lighting; direct moonlight, reflections, and native indirect-lighting ownership remain untouched | Pending |
| B40 | Set visual transition duration to 0 and cross nightfall | Presentation snaps at the exact phase boundary; no pre-dusk state remains active | Pending |
| B41 | In FoA Mod Manager, select Uneasy Night, Watchful Night, and Cursed Night in turn; edit one governed value; choose Custom directly; reselect a named preset; save and reload both named and Custom states | Every named selection immediately updates all 28 visible governed values and the manager refreshes without stale originals; a manual governed edit selects Custom without changing other values; choosing Custom directly is a no-op; named and Custom states survive reload; HUD, presentation, clock, notifications, guard, and diagnostics settings remain unchanged | Pending |
| B42 | Apply Uneasy, Watchful, and Cursed in turn and inspect the rest settings | Uneasy writes allow true and 0/0 risk; Watchful writes allow true and 45/75; Cursed writes allow false and 80/100; Show Wyrdnight Rest Availability is never changed | Pending |
| B43 | Begin exposed Cursed rest shortly before nightfall and request enough time to cross the complete Wyrdnight | The rest request is accepted, the native deterministic nightfall surprise is replaced by cumulative risk, and the 80-to-100-percent model is highly likely to interrupt within Wyrdnight | Pending |
| B44 | Divide the same Watchful Wyrdnight exposure among repeated short rests | Exposure accumulates across the night without fresh chance rolls; canceling the popup adds no exposure | Pending |
| B45 | Cause a native sleep interruption during unprotected Wyrdnight overlap | Native wake behavior remains unchanged; Eyes queues no duplicate hunt. After defeating or escaping immediate danger, exposed rest can resume before dawn and remains risky | Pending |
| B46 | Force an Eyes sleep interruption in a valid regional scene | Native wake presentation appears, one official hunt is requested after the transition, and normal level, elite, budget, atomic placement, and zero-cost failure rules remain visible in diagnostics | Pending |
| B47 | After an interruption, defeat or escape the immediate danger and retry before dawn; repeat with native and Eyes interruptions, protected rest, failed placement, and dawn | No until-dawn lock remains. Combat and incoming exposed-night danger block rest; distant retained encounters do not. A later accepted exposed rest starts another risk cycle; protected rest bypasses the exposed-night gate | Pending |
| B47a | Hover disabled REST with a mouse and select it with a controller; clear the restriction while inspecting it, move to another action, close/reopen the menu, and toggle availability presentation | Only the existing description shows the short reason. Normal REST text returns on unblock; other actions keep their descriptions. No popup or HUD element appears. Verify controller navigation reaches disabled REST | Pending |
| B48 | Disable Show Wyrdnight Rest Availability and reopen exposed beds and campfires | Eyes leaves the native REST-button state unchanged; active Cursed gameplay denial still closes an accepted exposed rest silently | Pending |
| B49 | Compare health, mana, stamina, and threat-meter animation, then rebuild the Hero HUD | Threat artwork remains mirrored and fills correctly; its shader animation moves in the same screen-space direction as the vanilla Hero bars; one private meter material shared by fill and glow is replaced cleanly during the rebuild without changing or leaking shared materials | Pending |
| B50 | Compare 0, 25, 50, 75 and 100 threat on both palettes, trigger a large threat loss, and switch between standalone and Glorious placement at different HUD scales | Native mana silhouette, detail and transparent edges remain visible without a rectangle or resource-row bleed; shaped empty background remains dark; loss glow holds briefly then catches up; mana geometry preserves gaps and summon alignment; attachment log identifies native artwork, fill/shimmer shaders and extraction time | Pending |
| B50a | Compare the supplied old Orange/Purple low/high threat HUD references with the candidate at 1440p, then repeat at a different HUD scale | Full width remains about 438 pixels at the reference scale; obsolete 14-17 pixel right shift is removed; standalone clear health gap approaches the old 7-8 pixels; calibrated thickness and bright steady palette remain stable while shimmer moves. Below-bar placement retains a native gap. Record actual candidate screenshots before accepting visual fidelity | Pending |
| B50 | Start from a schema-14 config containing PurpleWyrdnessBrightness and other durable values | A beside-config backup is created; schema 15 skips the retired brightness key, preserves compatible durable values, adopts the 1-second diagnostics default when the old value was untouched, and leaves both diagnostic overrides disabled | Pending |
| B51 | From stable Purple and Orange Wyrdness nights, create sudden 10-point and 20-point threat gains while watching the meter and scene | Gameplay threat and meter fill update immediately; moon, moonlight, protection bubble, and integrated palette approach the new threat color smoothly with the default two-second half-life and no frame-rate spike | Pending |
| B52 | Repeat B51 with Threat Lighting Smoothing at 0, 0.5, 2, and 10 seconds, including pause and resume | Zero applies immediately; positive values follow their configured active-time half-life; pausing freezes the visual transition; no per-frame lighting calculation or warning flood appears | Pending |
| B53 | Start from a schema-15 config with customized legacy Purple exposure, EV compensation, indirect diffuse, and ThreatMeterColor values | A beside-config backup is created; schema 16 skips the retired controls, creates Wyrdnight Brightness at 1 plus separate default Purple and Orange meter colors, and preserves unrelated compatible durable settings | Pending |
| B54 | Start from a schema-16 config containing the former Purple and Orange threat-meter brightness values plus unrelated durable customizations | A beside-config backup is created; schema 17 adopts the recalibrated 1.0 brightness baseline for both palettes instead of importing incompatible same-name values, while unrelated compatible settings remain preserved | Pending |
| B55 | Start from a schema-17 config with customized world ThreatRedColor, meter base colors and brightness values, plus unrelated durable customizations | A beside-config backup is created; schema 18 preserves the customized world red and compatible meter settings, creates both palette-specific meter red targets at #FF3028, and keeps unrelated compatible values | Pending |
| B56 | Start from a schema-18 config with customized shared visual scales, world target and shift, plus compatible palette and gameplay settings | A beside-config backup is created; schema 19 creates the explicitly named world controls and independent meter response controls at their current defaults, while compatible same-name palette, gameplay, and HUD settings remain preserved | Pending |
| B57 | Start from a schema-19 config with EnableWyrdnightVisuals disabled and compatible meter customizations | A beside-config backup is created; schema 20 preserves the world-toggle choice and compatible meter settings, while the meter remains independently threat-reactive | Pending |
| B58 | Use fresh defaults in Purple and Orange Wyrdness; compare 0, 50, and 100 threat, then lower threat again | With low/high settings 2/1, Purple scales through 3, 2, 1 and Orange through 2, 1.5, 1; meter brightness still scales through 0.8, 1, 1.2. World red shift excludes sky hue; lowering threat reverses the response with existing world smoothing | Pending |
| B59 | Load schema-24 configs with untouched visual defaults and, separately, customized visual and gameplay settings | A beside-config backup is created; current defaults replace untouched old values, low-threat brightness resets to 2 even when customized, other compatible customizations survive, and diagnostic overrides remain disabled | Pending |

## C. Threat inputs and anti-spam behavior

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| C1 | Remain exposed through measurable world-night progress | Passive threat follows normalized night progress, not elapsed Unity time | Pending |
| C2 | Walk, then sustain sprinting or fast swimming | Walking adds no movement threat; short and long fast-movement bursts earn proportional threat, with no idle or paused credit | Pending |
| C3 | Deal and receive meaningful combat damage | Damage aggregates within the short window and respects its cap | Pending |
| C3a | Swing into empty space, then strike scenery or a non-damageable object several times | Empty swings add nothing; each confirmed impact queues half the combat-window cap, commits after about 1.5 active seconds by default, adds at most once per attack, and respects the combined cap | Pending |
| C4 | Kill an eligible Wyrd-converted or Wyrd-bound ordinary NPC | One Wyrd-kill threat input is accepted | Pending |
| C5 | Take direct pickups and loot several container/corpse items | Unique acquisitions add capped queued threat; repeated low-value input cannot farm it | Pending |
| C6 | Pause during active cooldowns | Threat windows, GFT cooldowns, warning, recovery, and interior decay do not advance while paused | Pending |
| C7 | Reach each stage in order, then decay downward | Unnoticed, Watched, Hunted, and Marked transitions occur at the documented values | Pending |
| C8 | Reach dawn | Threat, activity windows and nightly budget reset; surviving actors enter safe departure rather than disappearing | Pending |
| C9 | During an exposed Wyrdnight, fire arrows and throw projectiles into empty space, complete spells that hit nothing, then cancel or fail casts | Released projectiles and successful casts add modest capped combat threat; failed/canceled casts add nothing | Pending |
| C10 | Swing melee weapons into empty space, then hit scenery and a damageable target | Empty melee swings add nothing; confirmed scenery contact and damage add combat-window threat | Pending |
| C11 | With Battlecry Voice Tuner installed, cry repeatedly while exposed outdoors during a Wyrdnight | Accepted threat follows full, half, quarter, 12.5 percent, then the 10 percent floor | Pending |
| C12 | Wait at least 30 active seconds after the last accepted cry, then cry again | Battlecry threat returns to the full configured amount; paused time does not advance the reset | Pending |
| C13 | With Blood Magic Expansion installed, complete corpse rituals across its quality range while exposed, then repeat in rejected activity contexts | Each successful exposed ritual adds `CorpseDrainThreatAtAverageQuality * (0.5 + quality)` once; incomplete, daytime, indoor, protected, paused, and loading-grace rituals add none | Pending |
| C14 | With Soul and Service 3.2.7 installed, light-harvest ordinary corpses across its quality range while exposed, then try protected retained bodies, a safe-conversion failure, repeated and failed harvests, greater-soul portions, living-servant unbinding, and Blood Magic-executed servant remains | Each first successful ordinary harvest reports `CorpseDrainThreatAtAverageQuality * (0.5 + quality)` once after its transaction commits; retained but soul-spent bodies report once, while every excluded or noncommitted path adds no corpse-ritual threat | Pending |

## D. Presets and world timescales

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| D1 | Apply Uneasy Night in FoA Mod Manager | Gameplay values plus 6 average-quality corpse-drain threat, 75/210/105 stalker cooldown, and 4 provocation threat are written, elites are disabled, selector remains Uneasy Night, and presentation/diagnostics stay unchanged | Pending |
| D2 | Apply Watchful Night | Recommended defaults plus 8 average-quality corpse-drain threat, 55/165/70 stalker cooldown, and 6 provocation threat are written, elites are disabled, and selector remains Watchful Night | Pending |
| D3 | Apply Cursed Night | Higher-pressure values, 11 average-quality corpse-drain threat, 40/125/55 stalker cooldown, 8 provocation threat, and elite/high-pressure permission are written; selector remains Cursed Night without changing presentation | Pending |
| D4 | Apply each gameplay preset after customizing all three clock durations | Presets leave DayMinutes, BaseNightMinutes, and MaximumThreatNightMinutes unchanged | Pending |
| D5 | Measure one default day | Daylight lasts 60 real minutes within +/-0.5 minute | Pending |
| D6 | Hold threat at 0 for a complete default night | Night lasts 6 real minutes within +/-0.5 minute, close to the game's approximately 6.2-minute Wyrdnight | Pending |
| D7 | Hold threat at 100 for a complete default night | Night lasts 12 real minutes within +/-0.5 minute | Pending |
| D8 | Set threat to 50, then change it materially during the same night | Requested night duration begins near 9 minutes and reacts within one update step without repeated setter logging | Pending |
| D9 | Remain hidden or protected while threat stays low or drains | Night passes faster as the requested duration moves back toward the 6-minute base | Pending |
| D10 | Cross dawn and nightfall naturally | The configured phase rate switches within one update without repeated setter logging | Pending |
| D11 | Load and perform phase-changing time skips | The correct day/night rate is active immediately after the new world/phase becomes valid | Pending |
| D12 | Edit all three duration settings live | An active phase adopts its new duration once; inactive-phase settings apply when relevant | Pending |
| D13 | Disable Dynamic Timescale, then disable Eyes separately | Vanilla duration is restored only when Eyes still owns its last rate | Pending |
| D14 | Let another clock owner change the active rate, then disable Eyes | Eyes does not overwrite the external rate during safe restoration | Pending |
| D15 | Complete representative Watchful nights at the default 60/6/12 durations | Quiet stretches, warnings, hunts, recovery, and roughly 14 percent maximum-night budget capacity remain coherent | Pending |
| D16 | Configure maximum-threat night below the base night | Runtime safely clamps the maximum to the base and never makes increasing threat shorten the night | Pending |
| D17 | Disable Dynamic Timescale, enable Override World Timescale, and test multipliers 2, 0.5, and 1 | The world clock runs at twice, half, and vanilla speed; phase and threat changes do not rewrite the fixed rate; gameplay time is unchanged | Pending |
| D18 | Disable the timescale override, disable Eyes, and repeat after an external clock change | Dynamic timing resumes once when allowed; Eyes restores vanilla only while it still owns the rate and never overwrites the external change | Pending |

## E. Curated director and hunt lifecycle

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| E1 | Level 1 in Horns of the South | Eligible pool contains only Wyrdspirit and pack size is one | Pending |
| E2 | Horns at levels 4, 5, 6, 7, 8, 10, 15, and 20; inspect diagnostics | Native low-tier monsters and undead enter gradually; Sharg remains filtered unless elites are enabled above 75 threat; Ogre remains solo | Pending |
| E3 | Cuanacht at levels 15, 16, 20, 26, and 30 | Native monster, undead, Lost Knight, Slugholder, Ogre, Sharg and Nuckelavee gates and placement match the catalog; rooted Barnaclator is never selected | Pending |
| E4 | Watchful, level 8+, high threat, sufficient budget | A two-member allowed composition can occur; sidecar is not stronger than primary | Pending |
| E5 | Cursed, level 15+, high threat, sufficient budget | A three-member Wyrdspirit cluster can occur without exceeding cost or copy caps | Pending |
| E6 | Reduce remaining budget near a profile/composition cost | Ineligible members are filtered; the final plan never overspends | Pending |
| E7 | Lose exposure, enter protection, or start unrelated combat during warning | Warning cancels without spending budget; environmental loss retains at most half pressure, combat retains earned pressure and requires eight active seconds plus a fresh warning after combat | Pending |
| E8 | Cause an invalid or failed member placement | Entire volatile composition is discarded, cost is zero, and retry recovery begins | Pending |
| E9 | Kill a primary while a sidecar survives | Official hunt resolves; surviving sidecar remains an ordinary enemy and no director lock remains | Pending |
| E10 | Watchful: kill the exact official primary | Threat relief rolls 20-30 and recovery rolls 45-75 active seconds; corpse remains native and living companions retain ownership | Pending |
| E11 | Watchful: sustain 80 m separation for 10 active seconds | Threat relief is 15 and Recently Pursued recovery rolls 60-90 active seconds | Pending |
| E12 | Enter an interior during an active hunt | Counts as escape, discards live volatile targets, grants escape rather than kill relief | Pending |
| E13 | Trigger player death, dawn, gameplay load, and exterior scene change in separate hunts | Each resolves once; dawn retains surviving fights for safe departure, other lifecycle exits clean up; no duplicate hunt or surprise budget spend | Pending |
| E14 | Complete several hunts in one session | Immediate profile and family repeats are visibly reduced in diagnostic weights | Pending |
| E15 | Make one template fail three times in a diagnostic session | Template becomes session-rejected; an empty pool skips safely | Pending |
| E16 | Forlorn at levels 25, 30, and 40 with elites disabled | Native Redcap, Mistling, Bonemasks, undead, Frostbitten, smaller Sharg, Skeleton Archer, and Swarm enter at reviewed gates; no elite enters | Pending |
| E17 | Sarras at levels 25, 27, 28, and 30 with elites disabled | Native Drowners, Drowned crew, Finbled roles, Tadpole, Wailcap, and Tidewraith enter at reviewed gates; no generic Wyrdspawn or out-of-map enemy enters | Pending |
| E18 | Inspect repeated regional compositions | Every regional profile has a one-copy limit; only Wyrdspirit clusters; solo profiles never gain sidecars | Pending |
| E19 | Force one member to fail exact Hero combat confirmation after placement | Atomic composition is discarded, budget cost is zero, and failed-placement recovery begins | Pending |
| E20 | Let a nearby hunter disengage while exposed in the same exterior | Native combat is reasserted no sooner than two active seconds apart and no more than three times per member | Pending |
| E21 | Disengage beyond 60 m, while protected, during loading, or after scene change | No reacquisition occurs; normal sustained escape remains available | Pending |
| E22 | Enable elites at exactly 75 threat, then raise threat above 75 | Every elite remains filtered at 75 and becomes eligible immediately above 75, subject to level, region, cost, and session safety | Pending |
| E23 | Disable elites at 100 threat on each supported map | No Elite actor enters the eligible pool; normal high-tier weighting continues | Pending |
| E24 | Cursed at high level and threat above 75 in Horns, Forlorn, and Sarras | Only reviewed regional Sharg, Skeleton, or Drowned Knight elites appear; none is selected as a sidecar and every profile remains one-copy | Pending |
| E25 | Inspect rejected shipped variants through diagnostics/contracts | Boss, miniboss, friendly, summon, story, challenge, trial, custom, arena, and hero-summon variants never enter any pool | Pending |
| E26 | Start an official mixed hunt within 24 meters of several ordinary settlement guards | At most four distinct eligible non-unique guards join native combat against the exact primary and sidecars; pair requests do not repeat | Pending |
| E27 | Repeat beside unique, quest, story, tutorial, interaction, and bodyguard actors, then disable guard assistance | Special actors never join through Eyes; disabling the feature stops new assistance without altering factions or existing native combat | Pending |
| E28 | Let an official hunter switch from the Hero to an assisting guard | Eyes does not force that hunter back onto the Hero, while unassisted disengaged hunters retain the normal limited Hero reacquisition behavior | Pending |
| E29 | Keep an eligible guard within 24 meters of the Hero while the exact hunter remains more than 24 meters from that guard, then move the pair within range | No assistance is requested while the pair is out of range; the guard may join on a later scan only after both radius requirements are met | Pending |
| E30 | Observe a natural dusk at eligible cleared world spawners, then repeat with Eyes disabled | Only new automatic Wyrdspawn admission is suppressed under Eyes ownership; ordinary enemies, existing actors and the progression stalker remain native; disabling restores future native admission | Pending |
| E31 | Run representative Watchful nights in each region at and above roster level floors | Regional leads and companions appear with varied successive primaries, safe solo starts, no elite leakage and no budget overspend | Pending |
| E32 | Trigger placement failure on unsuitable terrain, move to suitable terrain and wait | Two delayed retries preserve the opportunity; a third failure clears pressure with longer recovery; valid templates are not session-blacklisted for terrain | Pending |
| E33 | Reach a residual budget below the cheapest eligible regional profile | No repeated cheap universal hunt fills the remainder; genuinely low-level fallback still works | Pending |
| E34 | Pause during combat grace, watcher retreat and retry recovery; resume | No timer catch-up, paused handoff cleanup, overlapping hostile encounter or skipped warning | Pending |
| E35 | Upgrade a default schema-26 config and one with customized gameplay settings | Schema 28 adopts new untouched exposure/pressure defaults and min/max relief/recovery ranges, preserves safe customized values as Custom and applies each named preset completely | Pending |
| E36 | Load and travel into an outdoor night, then repeat while Eyes is disabled and during a borrowed-character sequence | Loading, travel and borrowed ownership retain native admission. Stable supported play resumes Eyes ownership; actors already created remain native, and skipped nightfall events are not replayed | Pending |

## F. Ambient stalker lifecycle

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| F1 | Below 50 threat in each supported exterior at the listed level gates | Only the ordinary map roster plus universal Wyrdspirit enters diagnostics; unknown scenes fail closed | Pending |
| F2 | At exactly 50 threat with Allow Elite Enemies off | No new ambient stalker is eligible | Pending |
| F3 | From 50 to below 75 with Allow Elite Enemies on | Only regional high-pressure Sharg, Lost Knight, Finbled Heavy, or Drowned Knight profiles enter at their level gates | Pending |
| F4 | At exactly 75 threat with either toggle state | No new ambient stalker is placed; official-hunt behavior remains available | Pending |
| F5 | Observe several Watchful cooldowns at 0, 25, and near-50 threat | Delays remain randomized; the 55-second minimum holds and the upper bound shrinks from 165 toward 70 seconds | Pending |
| F6 | Let a stalker initialize while Diagnostics is on | Exact profile, map, level, hidden aggression, off-camera placement, and zero budget cost are reported once; no combat starts | Pending |
| F7 | Slowly rotate until a passive stalker enters view | Renderer visibility confirms one sighting; it watches without health bar, compass marker, aggro music, or premature combat | Pending |
| F8 | Move away from a passive stalker | Native FollowMovement shadows the Hero; it returns to Observe before crowding and movement overrides do not stack | Pending |
| F9 | Sprint deliberately toward a representative stalker on each map | Sustained facing, speed, and closing distance trigger native Flee; merely crossing nearby or running away does not | Pending |
| F10 | Raise ordinary threat through several rolled 45-55 values | Each eligible exact watcher becomes the primary of a budgeted official hunt at its hidden value; no duplicate or primary teleport, and only one budget spend | Pending |
| F11 | Raise high-pressure threat through several rolled 70-80 values | The exact eligible high-pressure watcher can lead a hunt even beyond the new-watcher 75 ceiling; current elite, region, level, budget and dawn gates still apply | Pending |
| F12 | Attack the exact passive stalker with melee and ranged Hero damage | The pre-damage hook removes Eyes' passive guards, requests exact-Hero combat immediately, and adds ProvocationThreat once | Pending |
| F13 | Keep attacking a provoked watcher, kill it early, then repeat with a promoted lead | Provocation is charged once. Early player kill grants 5-10 relief once, no generic Wyrd-kill surcharge or official recovery; promoted lead uses ordinary hunt outcomes | Pending |
| F14 | Look away near a watcher, then at 65 m after a sighting and after committed retreat or lifetime expiry | Sighting alone cannot remove it; retreat or lifetime expiry additionally requires sustained safe off-camera distance. Looking back resets the timer | Pending |
| F15 | Run more than 100 m from a hostile stalker and wait | Eyes does not discard it or release the encounter lane because of distance | Pending |
| F16 | Accumulate pressure behind a passive or hostile watcher; repeat while an official hunt owns the lane | Passive pressure can accumulate, but a separate hunt cannot overlap. Passive threshold promotion transfers the same actor; an ordinary hostile watcher blocks separate placement | Pending |
| F17 | Trigger interior, dawn, gameplay load, death, and exterior scene change with a stalker in separate runs | Dawn retains fights and safely retreats passive actors; other lifecycle exits force cleanup. No save persistence or abandoned ownership/listeners | Pending |
| F18 | Force three missing-template or missing-NPC failures, then repeat with terrain/camera failures | Only genuine template failures reject the profile for the session; terrain/camera failures do not remove valid roster entries | Pending |
| F19 | Pursue a fleeing stalker but remain beyond 8 m, then close to exactly 8 m | It continues native Flee outside the defensive boundary, then turns hostile at the boundary with exact-Hero acquisition and no attack-only provocation threat | Pending |
| F20 | Repeat deliberate approaches to watchers with successful and failed intimidation | One decision per watcher. Success commits retreat; failure retains evasive movement with five-second rearm and never rerolls | Pending |
| F21 | Reach 75 percent hunt pressure behind a watcher; repeat after interrupted rest | Normal pressure no longer forces retreat. Interrupted rest can request safe retreat at up to 25 m, then rechecks full admission and the dawn cutoff; visible or hostile actors are retained | Pending |

## G. GFT atmosphere and diagnostics

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| G1 | Minimal notification preset | Only committed official hunts and official outcomes show; stalkers remain visual | Pending |
| G2 | Atmospheric preset | Minimal events plus night begin/end, upward stages, and one witnessed stalker-disappearance line show; sighting and provocation remain implicit | Pending |
| G3 | Detailed preset | Downward stages, protection transitions, major surges, stalker sightings, retreats, and escalation flavor also show; no hidden aggression value is exposed | Pending |
| G4 | Repeat each event pool several times | Text varies and the same pool never repeats immediately | Pending |
| G5 | Diagnostics off | No EITD GFT System summaries appear | Pending |
| G6 | Diagnostics on after entering playable gameplay | Concise low-priority System summaries show exact state, threat, budget, official/ambient filters and weights, hidden aggression, movement, placement, and outcomes | Pending |
| G7 | Generate rapid related diagnostic transitions | Immediate delivery, one diagnostics lane, one stalker atmosphere lane, and active-time cooldowns prevent spam or stale queued messages | Pending |
| G8 | Remove or break GFT for an isolated check | Core threat, meter, boundary, stalkers, and hunts continue; integration failure logs once | Pending |
| G9 | Diagnostics on during continuous exposure, protected decay, and interior decay | One aggregate passive/decay summary appears per ten active seconds and flushes on state/stage/night-end changes | Pending |
| G10 | Temporarily provoke Hero and acquisition listener binding failures | One warning appears per failure episode; retry waits 30 unscaled seconds and retries immediately after Hero/event-system replacement | Pending |
| G11 | Rest across nightfall and dawn with Atmospheric or Detailed notifications | No night-begin, night-end, stage, protection, hunt, or stalker atmosphere from slept-through transitions appears; after waking, Diagnostics may show one final-phase reconciliation summary | Pending |
| G12 | Use Battlecry Voice Tuner with Atmospheric or Detailed, then repeat with Minimal | Atmospheric/Detailed responds after two or three accepted cries from the randomized pool, uses the separate 15-active-second default cooldown before responding again, and Minimal stays quiet | Pending |
| G13 | Trigger Eyes and vanilla GFT Wyrd messages, then switch Purple Wyrdness to Orange Wyrdness live | Every Wyrd atmosphere line uses the configurable Purple group first and Orange group after the switch; priority, duration, and Wyrd icon stay unchanged | Pending |
| G14 | Enable threat override and test 0, 25, 50, 75, and 100, then disable it | Meter, stage, visuals, night duration, ambient eligibility, and hunts follow the forced value; natural gain/relief is suppressed until disable; dawn resets and natural behavior resumes | Pending |
| G15 | Enable Diagnostics and remain at the title screen, enter loading, then load a playable Hero | Eyes emits no diagnostic System message at title/loading/no-Hero; normal diagnostics resume only in playable state, while GFT compatibility notices remain unaffected | Pending |
| G16 | During stable daylight, open and close pause, map, and inventory screens, then load an exterior daylight save; afterward cross dawn naturally | Daylight-only state changes emit no night-end atmosphere; the confirmed Wyrdnight-to-daylight edge emits exactly one randomized dawn line | Pending |
| G17 | With Blood Magic Expansion installed, complete zero-, average-, and maximum-quality corpse rituals while exposed outdoors during a Wyrdnight | Completed rituals add approximately 4, 8, and 12 threat; failed, interrupted, indoor, protected, paused, daytime, and loading-grace rituals add none | Pending |
| G18 | Enable Diagnostics with ShowGrailFloatingTextDiagnostics true, trigger several diagnostic state changes, then disable only ShowGrailFloatingTextDiagnostics and repeat while atmospheric notifications remain enabled | Concise diagnostic System summaries appear only while both diagnostic settings are enabled; detailed log diagnostics and atmospheric messages continue after the subordinate GFT switch is disabled | Pending |
| G19 | With Soul and Service 3.2.7 installed, harvest zero-, average-, and maximum-quality ordinary corpses during an exposed outdoor Wyrdnight, then repeat during every rejected Eyes activity context and once without Eyes installed | Accepted harvests add approximately 4, 8, and 12 corpse-ritual threat at default tuning, rejected contexts add none, and Soul and Service remains fully functional when Eyes is absent | Pending |

## H. Soak and final log review

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| H1 | Complete a 12-minute maximum-threat night with Diagnostics off | No repeated exceptions, per-poll log spam, duplicate meter, uninterrupted chain of hunts, or ambient/official lane overlap | Pending |
| H2 | Review the full session log | No startup, placement, transition, ambient listener, movement, HUD, boundary, or GFT exception loop; every spent cost has a confirmed official composition | Pending |
| H3 | Inspect the staged archive and live candidate version | One top-level folder; only DLL, README, and changelog; assembly reports `1.6.3.0`; no standalone Purple Moon Test package or config remains | Pending |
| H4 | Complete a long diagnostics-on default-cycle soak | No per-frame warnings, passive-threat log flood, repeated clock setters, movement transition flood, or stale GFT diagnostics | Pending |
| H5 | Profile an active Wyrdnight with stable threat and no transition | Visual calculations run about five times per second; environment refreshes do not exceed four per second; the per-frame native-lighting postfix only reapplies cached values | Pending |
| H6 | Compare an absent boundary, an inactive boundary, Native single ring, and active layered rings | The custom layered pass performs no fullscreen draws at zero native intensity; active boundaries still animate and respond within 0.2 seconds | Pending |
| H7 | Observe several stalkers while turning the camera and moving the HUD between layouts | Camera checks do not create repeated renderer/corner-array garbage, the meter does not jitter, and visibility, despawn, and HUD repositioning remain responsive | Pending |

## I. Compatibility hardening

Use disposable saves, compare pre/post inventory and native references, and keep
logs from both the save session and the fresh process. Do not use an already
damaged save as the sole control.

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| I1 | Save immediately after equipped hunter/sidecar spawn, after equipment generation, after death with retained corpses, and during forced cleanup. Quickload, fully exit, cold-load, save again and cold-load again. Repeat with SAS active. | No missing transient-owner item references, growing orphan inventory or failed load; SAS and EITD save exclusions coexist. | Pending |
| I2 | Loot and transfer equipment from an EITD corpse to Hero, a normal container and another legitimate owner; keep ordinary NPC/player inventory controls. Repeat I1. | Only items still owned by exact EITD transient actors are excluded. Legitimately transferred loot and unrelated inventory survive. | Pending |
| I3 | Let a Sarras Tidewraith hunter create children. Save around initialization, kill the parent, and separately disable Eyes, enter borrowed play, travel and force encounter cleanup. | Children follow native owner-death cleanup; forced cleanup leaves no active descendants or saved dangling equipment. Test the native maximum-three-ally configuration. | Pending |
| I4 | With SAS 3.8.8, approach a passive stalker using autonomous serving roots and grandchildren, then issue explicit Attack. Repeat with Eyes/SAS absent or disabled and an unrelated hostile summon. | Autonomous servants leave the passive actor alone; deliberate Attack engages. One owned hit provokes once; ordinary enemies and foreign summons retain native behaviour. | Pending |
| I5 | Compare Hero-only, root-only and mixed root/child damage in the same combat window. Let summons tank official hunters and hostile stalkers, kill the lead hunter, and let a summon die. | Mixed damage obeys the shared cap; kill handling is not duplicated; valid summon targets persist until invalid, then normal reacquisition resumes. | Pending |
| I6 | Fight near ordinary guards, merchants, dialogue/presence/story/death-protected guards and unrelated members of the hunter faction. Exercise failed engagement, four-guard cap, reset and save/reload. | Only eligible local ordinary guards assist exact hunters; temporary markers never save and are removed on failure/reset. Unrelated hostility and quest progression remain intact. | Pending |
| I7 | Enter all three Sarras Afterimages from an active hunt with summons and visible meter. Remain, die/retry, exit and re-enter, including same Hero instance; repeat with SAS and Steel and Bone. | EITD encounters, threat inputs, rest restrictions, clock and presentation suspend; native encounter rules work; restoration resumes with grace, no catch-up and preserved settings. | Pending |
| I8 | With SAS/BME and corpse retention, drain/harvest ordinary and EITD bodies, retry spent and failed rituals, and inspect remains of executed servants. Save and cold-load transferred loot. | Successful eligible ordinary rituals report once; failed/repeated/executed-remains paths do not duplicate reports. Temporary Eyes actors remain ineligible as persistent servant sources. | Pending |
| I9 | With summons, Glorious and GFT, rebuild HUD, change resolution/layout, enter interiors and borrowed play, then disable/re-enable each optional integration. | One meter, no summon-row drift, restored external layout, no duplicate transition claims or repeated optional-lookup warnings. | Pending |
| I10 | Complete representative Watchful nights in each region with current SAS/BME/Steel and Bone/ERC. Compare threat, original respawns, tanking, cleanup and frame times; repeat a baseline without companions. | No additional EITD damage multiplier or duplicate combat threat. ERC world-time intervals remain coherent with the dynamic clock. Record actual pacing and performance rather than inferring balance from builds. | Pending |

The focused release-smoke gate is required before declaring this candidate
release-ready. Extended acceptance remains open until every row is Passed or
explicitly removed from scope. The local compatibility implementation goal can
complete with this native acceptance still pending. Automated contracts do not
replace any in-game result.

## J. Pacing and dawn acceptance

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| J1 | Repeated short sprints separated by walking, then pause/load | Actual fast-movement time counts proportionally; no idle, paused or catch-up threat | Pending |
| J2 | Run full Watchful nights with quiet exploration, ordinary fights and high activity | Record first-hunt time, count, threat, blocked lane time and placement failures; check useful earlier pressure without waves | Pending |
| J3 | Cross the final 60-second boundary during roaming, warning, failed-placement retry and interrupted rest | No new encounter placement; no spent budget or skipped warning | Pending |
| J4 | Reach dawn while fighting an official primary, companion or hostile stalker | Fight continues; no visible deletion; all survivors remain unsaved and block a new encounter | Pending |
| J5 | Kill a primary at dawn with a living companion or summoned descendant | Corpse/loot remain native; each survivor remains owned until safe departure or lifecycle cleanup | Pending |
| J6 | Escape a hostile stalker; observe it, reengage it, or let it fight a summon/guard | Distance alone never clears ownership; only sustained distant off-camera disengagement permits retirement | Pending |
| J7 | Keep an actor or descendant visible, remove camera/view availability, and pause | Cleanup fails closed and paused time never counts | Pending |
| J8 | With departing actors, load, enter an interior, change scene, die, disable Eyes or enter a borrowed sequence | Exact living transient actors and temporary guard relationships are cleaned; unrelated native actors survive | Pending |
| J9 | Reach 75 percent hunt pressure with a passive watcher | No new watcher is admitted; the existing actor follows its own promotion threshold or committed retreat, without overlapping a separate hunt | Pending |
| J10 | Upgrade schema26 defaults and customized configs; apply each preset | New recovery ranges are Uneasy75-90/75-90, Watchful45-75/60-90, Cursed45-60/60-75; removed fixed-outcome customizations are skipped and unrelated customizations remain Custom | Pending |
| J11 | Resolve several hunts under each preset, pause and edit settings during recovery, then test equal bounds | Values vary within documented ranges; one roll per outcome, no pause/config reroll; equal bounds give exact values | Pending |

## K. Ground-ring visibility and renderer recovery

Automated coverage: `tools/Test-BoundaryRuntimeExecutable.ps1` compiles the
production policy, controller and pass against renderer doubles. It covers
clock/sight disagreement, missing state, protection, rest, cleanup/recreation,
material/target replacement, single-mode restoration and owned material release.
The following native checks are not inferred from the executable fixture.

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| K1 | Cross dusk and dawn outdoors with Three Rings; repeat after waiting/resting across the phase boundary | All three rings follow the actual night phase with no daylight persistence or after-midnight delay | Pending |
| K2 | Enter and leave native protected town areas and fueled bonfire protection at night | All three rings hide within physical protection and return outside it; existing protection/gameplay remains native | Pending |
| K3 | Toggle Wyrd Sight and its Wyrdnight effect during day and natural night, inside and outside protection | EITD ground rings follow the real clock and physical repellers regardless of artificial night events | Pending |
| K4 | Load/quickload and travel interior-to-exterior at night; repeat an effect-volume disable/re-enable in a disposable diagnostic session | Rings hide during invalid state and return as one complete three-ring pass without missing materials or duplicates | Pending |
| K5 | Pause/resume, open/close rest without changing time, select Single Ring, disable customization and restore Three Rings | Unchanged valid night rings remain visible during pause/rest; pulses pause; native single/disabled rendering restores; Three Rings resumes correctly | Pending |

## L. Failed engagement recovery and palette calibration

| ID | Setup and action | Expected result | Status |
| --- | --- | --- | --- |
| L1 | Reproduce a watcher that escalates but never obtains a native combat target; keep it and descendants more than 25 metres away and off-camera | After 30 active seconds plus ten continuously safe seconds, the log reports failed engagement retirement, the actor tree is removed, and eligible official hunts resume without threat relief or budget spending | Pending |
| L2 | Interrupt the recovery with pause/loading, approach within 25 metres, or put the watcher or a descendant on-camera | Pause/loading never advance recovery; unsafe observations restart the continuous safe window; no visible or nearby creature disappears | Pending |
| L3 | Let the watcher acquire the Hero, a player summon, or another legitimate native combat target, then disengage | Established combat disables the failed-engagement shortcut; normal escape and departure rules remain authoritative | Pending |
| L4 | Keep a summoned descendant fighting or visible while its failed-engagement owner is otherwise safe | The complete tree remains tracked and blocks new hunts until every living member is safe; cleanup failures retain ownership for retry | Pending |
| L5 | Set World Brightness at No Threat to 2 and maximum to 1, and Moon Surface Multiplier at Maximum Threat to 1; compare Purple and Orange at 0, 50 and 100 threat after smoothing settles | Purple matches the previous 3-to-1 curve with effective 3, 2, 1; Orange retains the previous setting-2 curve with 2, 1.5, 1. Moon, moonlight, sky, bubbles and rings agree; the HUD meter remains independent | Pending |
| L6 | Load schema-28 defaults and customized configs, including low-threat brightness, then try Import Previous Settings | Only the recalibrated low-threat setting is forced to 2; unrelated compatible customizations survive; old low-threat values cannot return through manual import; new schema-29 custom values persist normally | Pending |
| L7 | In both palettes compare moon surface multiplier 1 versus default 2 at 0, 50 and 100 threat; change it live, save/reload, then cross dawn | Relative moon-disc linear brightness is 1x, 1.5x and 2x after smoothing; corona and moonlight are unaffected. Custom values persist, and dawn restores the native disc smoothly | Pending |
| L8 | Load untouched schema-29 defaults, then a customized schema-29 config, into schema 30 | Untouched maximum-threat world brightness becomes 1.5 and both meter red targets become #320000; compatible customized values survive. Both palettes use the new defaults on a fresh config | Pending |


## Steam build 25629220 update smoke

These checks require the new local candidate after authorized deployment. Compilation
and automated contracts do not establish these gameplay results.

| ID | Check | Expected result | Status |
| --- | --- | --- | --- |
| EITD-UPDATE-STARTUP | Start a fresh process with Eyes enabled; reach active play and inspect Unity and BepInEx logs. | No removed-bar TypeLoadException, ReflectionTypeLoadException, or attributable ECS initialization failure. | Not run |
| EITD-UPDATE-HUD | Raise/lower threat with Purple and Orange palettes; resize HUD, change resolution, load/travel, and toggle exact values. Repeat with Glorious UI enabled, disabled, and absent. | One correctly filled meter follows live combined-resource bounds above/below the bars; no native resource corruption, overlap, duplicate meter, or stale summon offset. Check artwork and animation fallback. | Not run |
