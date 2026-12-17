# Glorious UI Test Matrix

Version under test: 1.7.8

## Better UI coexistence smoke

| ID | Check | Expected result | Status |
| --- | --- | --- | --- |
| GUI-BETTERUI-WHEEL | With Better UI's three existing conflicting wheel settings off, assign six distinct virtual loadouts and repeatedly open, select, refresh, equip, and save/reload. Include bow/ammo, dual wield, offhand spell, and empty hands. | Icons, placement, tooltips, highlights, and equipped items agree, including the two cloned options and independent Better UI refreshes. | Not run |
| GUI-BETTERUI-OWNERSHIP | Toggle Glorious wheel ownership and rebuild/travel with native and virtual options. Repeat keyboard/controller input and Better UI tool wheel/extra pages off and on. | Guard applies only to live registered Glorious-owned options; native behavior resumes when ownership ends. No persistent hidden/duplicate rows or input conflicts. Optional extra-page/tool-wheel coexistence requires its own observations. | Not run |
| GUI-BETTERUI-LIFECYCLE | Start with parent absent, supported current parent, and an intentionally unsupported fixture in automated tests. Disable/unload and repeat startup. | Missing/changed bindings are diagnosed without partial compatibility patches. Other mod features survive and unowned slots are never blocked. | Not run |


## Steam build 25629220 update smoke

These checks require the new local candidate after authorized deployment. Compilation
and automated contracts do not establish these gameplay results.

| ID | Check | Expected result | Status |
| --- | --- | --- | --- |
| GUI-UPDATE-WHEEL | Open the quick wheel with distinct and identical primary/secondary items, empty slots, pending async tooltips and rapid loadout changes. Close/reopen and travel. | One native tooltip layout displays the intended items, suppresses duplicate secondary items and cancels/clears obsolete content. | Not run |
| GUI-UPDATE-HIDE | Reselect a virtual slot while drawn/sheathed with Versatile Weapons, then repeat without it. | Normal weapon show/hide works with the current event payload without missing-field errors or forced instant hiding. | Not run |
| GUI-UPDATE-EYES | Toggle HUD calibration and resource visibility with Eyes enabled, disabled and absent. | Combined native resource bars and the Eyes-owned meter remain correctly placed with no duplicated meter or stale layout request. | Not run |
