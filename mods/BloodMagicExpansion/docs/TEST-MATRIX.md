# Blood Magic Expansion Test Matrix

Version under test: 3.3.2

## Focused release smoke

| ID | Check | Expected result | Status |
| --- | --- | --- | --- |
| BME-SMOKE-ESSENCE-MULTIPLIER-01 | Change Blood Power > Blood Essence Reward Multiplier between 0.25x, 1x, 2x and 5x; harvest fresh corpses and eligible raised servants. Switch ritual presets, save/reload, and try a spent corpse. | New rewards scale the tier amount plus bonus, round to whole Essence with a minimum of one, and match GFT and the saved total. Existing totals do not rescale. Multiplier persists across presets and reload; XP/healing stay unchanged and spent sources never pay twice. | Not run |
| BME-SMOKE-ESSENCE-TOTAL-01 | With GFT and without Deeds, complete corpse and eligible raised-servant blood rituals, including two rapid rituals. Repeat with compatible Deeds loaded and with GFT absent; compare live-drain XP and a reward with no Essence gain. | Existing corpse XP/Essence messages include the post-gain Essence total only without the compatible Deeds integration. Deeds keeps the shorter gain text. XP-only rewards have no Essence segment; live-drain XP and Blood Power milestones are unchanged. No extra notification, duplicate reward, or error. | Not run |
| BME-SMOKE-KILLER-01 | In one session, kill comparable blood-bearing enemies with the player, a raised flesh servant, and a skeleton. Move servants away and drain each fresh body before saving/reloading. Also check a genuinely bloodless victim and a raised servant's own blood ritual. | Victim eligibility, XP, healing and quality are independent of the killer. Bloodless and no-XP victims remain restricted; each body pays once. Raised-servant rituals retain their source body's eligibility and one-time rewards. | Not run |
| BME-SMOKE-PRESET-01 | On a fresh config, inspect Preset and its five ritual-economy values. Without restarting, select Blood Rite, Desecration, and Exsanguination in turn; confirm Blood/Life and Abhartach strength settings do not change; edit one governed value; select Custom directly; reselect a named preset; then save and reload once with a named preset and once after a Custom edit. | Desecration is the default. Every named selection writes only corpse XP, ritual time, live-drain tick time, live-drain XP per tick, and the per-target cap; FoA Mod Manager refreshes to show those live values. Blood Essence remains the sole spell-strength progression. Editing any governed value selects Custom without changing the others; selecting Custom directly changes nothing. Named and Custom states persist across reload. | Not run |
| BME-SMOKE-CAST-01 | Equip Blood Transfusion and Life Transfusion in both hand orders. Hold both casts, then release together, main hand first, and offhand first; immediately tap-cast and hold-cast again with each hand after every release. Repeat once with the same Transfusion spell in both hands, including several quick held-to-tap transitions. | Each released hand leaves MagicHeavyLoop through MagicHeavyEnd, every performed tap cast leaves MagicLightInitial for Idle or its normal light sequence, and both hands can cast again without changing weapons. The other hand remains independent; cast-speed bonuses remain active, and damage, healing, costs, corpse rewards, and live-drain rewards occur only once. | Not run |


## Steam build 25629220 update smoke

These checks require the new local candidate after authorized deployment. Compilation
and automated contracts do not establish these gameplay results.

| ID | Check | Expected result | Status |
| --- | --- | --- | --- |
| BME-UPDATE-HIDE | Start fresh, cast and hold/release each blood spell, then sheath/draw, interrupt casting, change loadout and travel. Include native instant hide and forced-hide contexts. | OnHideWeapons patch binds. Blood casting/visual cleanup follows instantHide without stuck effects, drain ticks, or altered ordinary weapon hiding. | Not run |
