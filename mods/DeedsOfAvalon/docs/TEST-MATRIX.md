Deeds of Avalon Test Matrix
==========================

Release Smoke: 1.9.5
--------------------

Use Grail Floating Text 2.6.4 or newer. Automated contracts cover display
selection and tracking boundaries; these rows require an in-game check.

| ID | Check and expected result | Status |
| --- | --- | --- |
| VIS-01 | Existing settings survive the upgrade. All new Show switches default to enabled and appear in the documented FoA Mod Manager sections. | Not tested |
| VIS-02 | Hide Deaths and another ordinary counter, trigger those events, save/reload, then restore their displays. Hidden rows stay absent and restored rows show current saved totals. JSON export retains the hidden counters. | Not tested |
| VIS-03 | Select just Blood Essence and Soul Vigor. Both values update after gains; other statistics, the foe column, and empty backplates stay absent. | Not tested |
| VIS-04 | Toggle Health/Mana/Stamina, resources, points, Level/XP, and character name independently. Lines close gaps, icons remain paired with their values, and no empty headings remain. Check resource-only and right-column-only layouts, then hide all content. | Not tested |
| VIS-05 | Exercise each integration's Simple/Detailed mode, individual corpse tiers, Essence/Vigor-only and Power-only choices. Labels and parentheses remain clear; re-enabling the parent section respects its individual switches. | Not tested |
| VIS-06 | Enable loading-screen panels, save a full panel, hide Deaths, and load that slot from the main menu. The old snapshot never reveals Deaths; the restored live panel and next matching snapshot honor the new selection. Repeat after a settings change and with all content hidden. | Not tested |
