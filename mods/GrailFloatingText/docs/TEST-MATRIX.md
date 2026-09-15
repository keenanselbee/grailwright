# Grail Floating Text test matrix

Version under test: 2.7.0

## Focused release smoke

| ID | Check | Expected result | Status |
|---|---|---|---|
| GFT-SMOKE-LESSON-DISPLAY-01 | Trigger several SAB lessons alongside rewards and system messages. | One contextual lesson is visible at a time, with Discovery presentation, an appropriate icon, and configured Long duration. At least ten seconds separate starts for a source; ordinary higher-priority notices retain space. | Not run |
| GFT-SMOKE-LESSON-SUPPRESSION-01 | Queue lessons, then load, enter a cutscene, lose focus, set zero opacity, disable Combat/source/global controls, and restore them both before and after thirty seconds. | Ineligible views never consume a lesson receipt. Recent candidates can show when eligible; expired candidates stay unseen until demonstrated again. No stale startup backlog appears. | Not run |
| GFT-SMOKE-LESSON-HISTORY-01 | Show a lesson, repeat it, restart, switch saves/characters, and reset SAB's learned lessons while another source has a shown event. | Shown history persists across the local config profile; source reset/cancellation preserve other sources and ordinary settings. Queue acceptance alone never marks Shown. | Not run |
| GFT-SMOKE-REGRESSION-01 | Exercise XP and healing batches, consumables, compatibility notices, icons/fonts, and the Deeds quick-wheel panel alongside lessons. | Existing APIs and notifications retain their behavior, durations, priority, and layout. Lessons respect the same presentation settings without intercepting other mod events. | Not run |
