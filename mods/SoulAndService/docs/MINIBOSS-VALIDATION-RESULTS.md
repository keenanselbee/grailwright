# Miniboss Stretch-Cohort Validation Results

This ledger records the live evidence required to promote or remove every Soul
and Service's stretch candidates, first admitted in 3.6.5. Use Soul and Service
3.8.5 with Reference Creature Spawner 0.2.8. The diagnostic reanimation and persistent-test
toggles must both be off so each result exercises the production eligibility
path. See `MINIBOSS-AND-ICON-HANDOFF.md` for the focused retest order and the
independent saved-source and forced-hostility controls.

Tibby is re-enabled for testing in 3.8.5. The supplied save exposed a shared
servant-owned equipment leak; the fatal crash is not confirmed. Use SAS-SMOKE-80
for Tibby lifecycle validation and SAS-SMOKE-81 for native save admission.
The existing report is not a completed reproduction or a successful repair.

## Test protocol

Use a fresh copy of the same disposable baseline save for each family. Enable
Soul and Service diagnostics and Persistent Servants; provide two free summon
slots and enough Soul Vigor. In the spawner, disable Non-Hostile, leave Freeze AI
enabled, select the subject, and run SpawnSelected.

For each row:

1. Confirm the spawn log records the listed LocationTemplate and NPC-template
   GUID without a mismatch rejection. Audit the living subject and corpse.
2. Kill it normally. Confirm one full searchable corpse remains and Soul and
   Service offers production Claim or reanimation without a diagnostic-bridge
   message.
3. Bind it and verify the listed portrait, model, locomotion, attacks, targeting,
   damage reception, and commands.
4. Save and reload while it serves. End service, verify the original inventory
   returns in one full corpse, save and reload again, then rebind that corpse.
5. After the first successful bind or light high-soul drain, spawn a second copy.
   It must be rejected before it grants Soul Vigor or becomes a servant.
6. Complete all six portions on the canonical source. Confirm one loot-preserving
   terminal-remains pile, no duplicated inventory or reward, and no replayed
   story callback.

Record `Passed`, `Failed`, or `N/A` in each evidence column and retain the
matching `REFERENCE_TEST`, Soul and Service decision, persistence, and lifecycle
log lines. A family is promoted only when all applicable columns pass. Any
fade/no-corpse result, unsafe story replay, unusable servant, lost source,
duplicated reward, or accepted second clone removes it from production support.

## Results

| Selector | LocationTemplate GUID | Expected NPC-template GUID | Expected portrait | Identity | Corpse / eligibility | Portrait / combat | Active reload | Corpse reload / rebind | Second clone rejected | Six portions / story / remains | Decision |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Cuanacht Elite Ogre | `132f9d933953c1e4583bed72160c454e` | `ac9330736104895449a94ed80309fc45` | `ogre_cuanacht.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Horns of the South Eldritch Reaver | `1a908808bd049814faf7c9eceaf2e27c` | `700f1027ba90b464581e5b49f3208e2d` | `eldritch_reaver.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Change of Heart Fae Monster | `addd2d4c61704e84e8b69c41fa643ca0` | `9220824b875fcec438769c4c0d58e77c` | `fae_sin.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Forlorn Rootambusher | `0f8d6e3f022775d4aa134923e916c9f3` | `12ef9ba53b049af499d0b743a9141e07` | `rootambusher_forlorn.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Stronger Rootambusher—clean wrapper | `65c6d0c87ec5c3141afd2a26e99e9672` | `61f291a7f98df8d46816af23bad76acb` | `rootambusher_stronger.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Stronger Rootambusher—story wrapper | `ec1e1b31b311c704790b2e791d763b9e` | `61f291a7f98df8d46816af23bad76acb` | `rootambusher_stronger.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Tibby | `6f294eff0adbaf2498bdaf4605117014` | `53043da3f5163ac44ac2b2283ceabeb9` | `tibby.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional; re-enabled in 3.8.5, reload testing pending |
| Merlin Fire Golem | `09210ca9f3934d440906a5432b52752b` | `81599521c97a7f84592b338f743cb49d` | `elemental_golem_fire.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Merlin Ice Golem | `10c533d7d1211d5429b670ca726de525` | `4ac50927d38ade84eb1c1d7acc2ee1f0` | `elemental_golem_ice.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Merlin Lightning Golem | `6603629791e3d5b428ffb017a005ac6b` | `22def49c0a7df6f4cb29835d3cd8dafc` | `elemental_golem_lightning.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Merlin Poison Golem | `af4462f718ecbda4cb6981814c4a472f` | `f8ac21b096f2fc94f82b337ccf04acfb` | `elemental_golem_poison.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Drowned Knight—male | `65fbc81a75c69a24498db5348f0645bf` | `047c5028d57a6244e8b65ef839c90961` | `drowner_knight.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Drowned Knight—female | `f9b513f706c442745b22cb7d28e45746` | `a2ab5d1f3714248488c82c2601be4485` | `drowned_knight_female.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| Herald of Fear | `c0cb2ab09911b604a9df21f94bbfa7b9` | `3756f86fde1e5e6468b09ac83dc509a4` | `scion_of_the_depths.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |
| The Beast's Bastard | `662d8ba2b7e53194286928bbebc56456` | `dde7bff2db17cab46b07ef1e2e35683f` | `scion_of_the_depths.png` | Not run | Not run | Not run | Not run | Not run | Not run | Not run | Provisional |

## Reconciled player-reported session results

The strict cells above intentionally remain the per-phase evidence record. A
`Not run` cell now means that the corresponding protocol phase has no retained,
row-level evidence; it does **not** mean that the selector was not exercised in
the reconciled play session. The following reports are kept separately so they
do not overstate the evidence needed to promote a family.

| Scope | Player-reported result | Evidence-qualified interpretation | Strict-ledger effect |
|---|---|---|---|
| Blood Abomination and ordinary Rootambusher | Previously reported complete lifecycle pass. | Consistent with their established managed-runtime classification. | No stretch-row change; their complete evidence is recorded in the support audit. |
| Other tested stretch selectors | Worked in the reported session. | A useful session result, but it does not identify every protocol phase, save branch, or second-clone check. | Keep the individual phase cells `Not run` until their matching evidence is retained. |
| Stronger Rootambusher - clean wrapper | Worked before the story wrapper was tested. | The two wrappers are one canonical family. The current log records the clean wrapper reserving that family's canonical soul, then rejects the story wrapper because another corpse already owns it. This is duplicate-family enforcement, not evidence that the story wrapper is independently unsafe. | Keep both wrapper rows provisional and phase cells `Not run`; retest the story wrapper first from an untouched baseline. |
| Drowned Knight - male and  - female | Claim worked, but neither left a usable corpse afterward. | The log records successful Claim and promotion for both, then says the canonical corpse was unavailable when service ended; a Drowned Knight was also logged as discarded. This supports the reported no-corpse result, but does not yet isolate whether the source is discarded at Claim, unbind, or another lifecycle step. | Hold promotion; retain all strict cells pending a controlled corpse/source trace. |
| Herald of Fear and The Beast's Bastard | Corpses were reported, but Soul Rend could not damage or reanimate them. | The log configures both spawned subjects with `hostileToHero=False`, and Soul Rend rejects non-hostile living enemies. The observed corpses and failure are therefore compatible with the native non-hostile test setup, not yet proof of an unsafe hostile production path. | Hold promotion; retain all strict cells pending a hostile production-path retest. |

The two Stronger Rootambusher wrappers represent one NPC family. Test each from
a separate untouched baseline branch to validate both source paths. Then use one
branch to confirm that reserving either wrapper makes the other wrapper's later
clone ineligible. Herald of Fear and The Beast's Bastard remain separate soul
families even though the extracted game data proves they use the same visual
asset and therefore intentionally share one portrait.
