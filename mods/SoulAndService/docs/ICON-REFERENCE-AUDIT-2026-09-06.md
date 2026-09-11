# Summon reference review — 6 September 2026

## Decisions

The photo-reference dropdown is a visual census, not a supported-summon list.
Its unsaved photo actors are unsuitable for testing Persistent Servants. This
review supersedes the candidate status of the older generated icon shortlist.

| Candidate | Decision and evidence |
| --- | --- |
| Barnaclator / Wyrdstump | Excluded from living Soul Claim and corpse reanimation in 3.6.6, including Elite and SmallStory templates. Rooted actors cannot serve as mobile followers. Harvesting remains available. No new art; the unused `wyrdstump.png` was moved to `.codex-temp/retired-summon-icons/wyrdstump.png` for recovery. |
| Ordinary Beholder / Beholder DPS | Keep as a summon/art candidate. Both are Normal NPC templates, not the separate Ancient Beholder boss. The photo-session rejection was `that target cannot preserve its source safely`, not proof of a boss restriction. Both currently map to `ancient_beholder.png`; that filename is misleading but does not grant boss support. Validate an authentic or explicitly saved test source before declaring its full lifecycle passed. |
| Ancient Beholder | Separate Boss template; not approved for reanimation. Do not infer support from the ordinary Beholder portrait filename. |
| Kingie | Remove from the actionable summon-art queue. The tested Animal_Prey actor was nonhostile (`hostileToHero=False`), outside the hostile-enemy eligibility policy. Not a boss. A photograph is not evidence that changing this policy is desirable. |
| Ghost in Painting / wall ghost | Defer art and support decisions. It has custom GhostInPainting behavior; the session's unsaved-source rejection does not establish a permanent incompatibility. Must demonstrate movement, combat, death, and persistence before approval. Do not force support just to justify an icon. |

## Runtime mapping review, 3.6.9

The runtime dictionary contains 243 unique NPC GUIDs using 95 PNG files. All
mapped files exist and there are no duplicate GUID entries. After the September 8
cleanup there are 110 PNGs; the remaining 15 unused files are inventoried below. A dictionary
entry selects art only after gameplay eligibility is resolved; it cannot itself
make a protected actor summonable.

Six assignments use existing reviewed art: Dark Priestess caster, two-handed
Poisoned Warrior, two Archivist templates sharing their visual prefab, Bee Swarm,
and Deranged Battlemage using the intentional generic caster. Their ordinary
type and spawn-spec evidence is in
`.codex-temp/raised-servant-portraits/census/npc-template-census.csv`.
All 23 allowlisted miniboss templates remain mapped to 21 files; the only shared
miniboss pairs are the two Blood Abominations and Herald/Beast, whose visual
asset identities are documented in `MINIBOSS-SUPPORT-AUDIT.md`.

| Unused files | Disposition |
| --- | --- |
| `buggane.png`, `curlghast.png`, `frostgrot.png`, `marrowghast.png` | Retain pending an exact display-name/template match. Existing labelled photos are useful but spawn order is insufficient. |
| `doubting_deserter.png`, `infected_red_death.png`, `strawchild.png`, `strawfather.png`, `swarm.png`, `syldren_morgen.png`, `wyrdtouched_peasant.png` | Retain pending a reviewed mapping and visual match. Compatible census families alone do not prove this art fits the precise template. |
| `croakmaw.png`, `reefback.png`, `strawfolk.png` | Retain as uncertain family references; no exact census-template match established in this pass. |
| `ghost_crew.png` | Retain as a broad-family spare while more specific art is used; spare classification is tentative. |

On September 8, the user requested deletion of `foredweller_weaver.png`,
`foredweller_weaver_mage.png`, `giant_yeti.png`, `finbled.png`, and
`frostbitten_warrior.png`. These unused files were removed from the source assets;
older staged packages retain copies. Wyrdstump's previously
retired file remains recoverable under `.codex-temp/retired-summon-icons`.

## Screenshot index

All filenames begin `Fall of Avalon 2026-09-05 ` and end `.png`, under
`C:/Google Drive/Pictures/Afterburner/`. Times below use filename time, not
log timestamps. Matches combine visible labels/forms with the recorded spawn
sequence; sequence-only subtype assignments are explicitly provisional.

| Time(s) | Visible subject / likely reference entry | Confidence or use |
| --- | --- | --- |
| 23-28-03 | Eldritch Reaver | Useful visual reference; before the later icon-list sequence. |
| 23-28-46 | Fae | Useful visual reference; before the later icon-list sequence. |
| 23-45-51 | Wyrdstump / Barnaclator | Identifiable; excluded from summon art. |
| 23-46-57 | Beholder | Useful ordinary Beholder reference. |
| 23-47-54 | The Beast's Bastard | Visible subject; do not relabel solely from dropdown position. |
| 23-48-38 | Buggane | Visible subject; distinguish display name from internal reference name. |
| 23-49-49 | Unclear dead small creature | Unresolved; not a reliable standalone reference. |
| 23-50-23, 23-50-24 | Kingie | Identifiable; not an actionable summon-art candidate. |
| 23-50-36 | Frostgrot | Visible display name; internal template match not established. |
| 23-50-48, 23-51-05, 23-51-17, 23-51-19, 23-51-20 | Marrowghast | Useful repeated views; internal template and subtype split not established. |
| 23-51-35, 23-51-37 | Curlghast | Visible display name; internal template match not established. |
| 23-52-23, 23-52-24, 23-52-27 | Foredweller Warrior | Useful repeated angles. |
| 23-52-40, 23-52-41 | Skeleton Archer | Both visibly carry bow and quiver; two shots, not two dropdown entries. |
| 23-52-52 | Undead skeleton | Useful reference; exact melee/elite template remains provisional. |
| 23-53-01 | Undead skeleton with antlers and spiked mace | Useful reference; exact template remains provisional, not visually a Red Death. |
| 23-53-11, 23-53-12 | Red Death Two-Handed candidate | Useful views; exact subtype inferred from sequence. |
| 23-53-34, 23-53-35 | Red Death Infected; Frantic selector candidate | The visible label in 23-53-34 is Red Death Infected. Frantic is inferred from spawn order, not a confirmed template identity. |
| 23-53-45, 23-53-46 | Red Death Shield | Useful repeated views. |
| 23-53-55, 23-54-04 | Corrupted Priestess / Dark Priestess caster then melee | Family identified; subtype assignment is order-inferred. |
| 23-54-05 | Mod Manager UI | Not an art reference. |
| 23-54-13, 23-54-20 | Poisoned Knight / Poisoned Warrior 1H then 2H | Family identified; subtype assignment is order-inferred. |
| 23-54-27 | Demented Miner | Useful reference. |
| 23-54-35 | Outcast Archer | Useful reference. |
| 23-54-44 | Outlaw Spear + Shield | Useful reference. |
| 23-54-52 | Deranged Battlemage | Useful reference. |
| 23-54-58 | Disgraced Knight | Useful reference. |

The recorded dropdown spawn sequence is Barnaclator, Beholder DPS, Bullrat
(twice), Ghost in Painting, Kingie (twice), Snail, Slugholder DPS, Slugholder
Mage, Slugholder Roller, Foredweller Warrior (twice), the three Skeletons,
the three Red Deaths, two Dark Priestesses, two Poisoned Warriors, Demented
Miner, Outcast Archer, Outlaw Spear + Shield, Deranged Battlemage, Disgraced
Knight. Repeated spawns and photographs prevent a strict one-photo-per-row map.
No supplied photograph positively identifies Bullrat or Ghost in Painting.
The Beast's Bastard and Buggane labels must not be replaced with those internal
names simply to make the sequence fit. Likewise Frostgrot, Marrowghast, and
Curlghast need an exact template/display-name cross-check before asset assignment.

## Next focused in-game checks

These are pending, not inferred passes from source contracts or screenshots.

1. Deploy Soul and Service 3.7.2 and Dishonored Dynamic Crosshair 3.7.4 through
   Vortex, then restart the game. The build queued activation/deployment; it did
   not establish that these versions are running.
2. Verify rooted Wyrdstump variants reject both living Claim and corpse binding
   without spending resources, while light corpse harvesting remains available.
3. For ordinary Beholder, use an authentic saved enemy source or a separately
   configured saved source using spawner 0.2.8's SpawnSavedIconLifecycleTest,
   with Diagnostic Reanimation Test off and Force Hostile for Lifecycle Test on.
   Test bind, follow, combat, save/load, death, and corpse save/load. Keep
   Persistent Servants enabled; disabling it would skip the test that matters.
4. Defer Kingie. For Ghost in Painting, first establish a mobile, combat-capable
   actor in a controlled saved-source diagnostic before testing the full cycle.
5. At default 80px base and 1440p reference sizing, compare matching corpse
   quality across BME, S&S, KBM impact markers, and execution previews. Maximum
   quality should reach 160px rather than 176px; lower quality remains smaller.
   The KBM settle animation must not overshoot the default maximum. Custom
   multipliers and resolution-relative sizing can change physical pixel size.
6. While crouched, move the crosshair between an enemy, neutral target, and empty
   space. Eye and pupil should track the base reticle's RGB color, including red
   on enemies, while retaining the configured stealth-indicator opacity.

DDC schema 21 resets the old KillingBlowSizeMultiplier because it now applies
over the shared quality curve; other safe customized settings use normal typed
recovery. New in-game behavior still needs the checks above.
