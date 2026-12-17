Better Movement Addon Test Matrix
================================

Version 0.2.5 fixes shared terrain-shader ownership. The September 24 slide-start
hang has no retained thread dump, so its cause remains unconfirmed. The committed
executable harnesses use engine doubles; they do not verify actual GPU execution
or gameplay. Separate isolated verification of the production SFX route with
installed FMOD 2.03.06 measured master-output signal after repeated idle gaps
and checked owned/borrowed lock cleanup and recovery after another owner releases
its lock. That check used NOSOUND output and did not launch the game.
An additional isolated run compiled the production audio runtime with minimal
game-component doubles and the installed FMOD engine. It verified output after
fade-in and idle restart, confirmed an invalid old group and zero output during
forced route loss, recovered the same requested surface without another surface
callback, and stayed silent when a slide ended during the outage.
Slide silence was reported with 0.2.5 despite successful surface detections.
Version 0.2.7 corrects the reproduced stale SFX route and asynchronous lock
lifetime defects. Audio restoration and hang prevention in gameplay remain
unverified. A successful play call or nonzero channel audibility alone is not
proof that the audio reaches the master output.

Run the focused automated checks from the repository root:

```powershell
.\mods\KSAddons\KSBetterMovementAddon\tools\Test-SlideSurfaceExecutable.ps1
.\mods\KSAddons\KSBetterMovementAddon\tools\Test-SlideAudioRoutingContracts.ps1
.\mods\KSAddons\KSBetterMovementAddon\tools\Test-SlideSfxRouteExecutable.ps1
.\tools\Build-Mod.ps1 -Mod BetterMovementAddon
```

Release Smoke
-------------

Restart the game between enabled/disabled comparisons. Keep Better Movement
enabled and use the same save, location, terrain, and slide input. Do not save
over the original comparison save.

| ID | Check and expected result | Status |
| --- | --- | --- |
| SLIDE-01 | First slide after loading on the previously affected terrain starts and ends without a freeze; slide audio follows the movement. | Not run |
| SLIDE-02 | Repeat slides on grass, stone, and blended terrain; walk and run between slides. Normal footsteps keep the correct surface sounds. | Not run |
| SLIDE-03 | End a slide, reload the save, and slide again. No sampler errors, freeze, or stale surface audio. | Not run |
| SLIDE-04 | In a separate fresh session, disable only this addon's General/Enabled setting before the first slide. Repeat the same slide with Better Movement still enabled and record both outcomes. | Not run |
| SLIDE-05 | After a quiet idle interval, slide repeatedly and cross surfaces. Audio resumes on every slide; active loops have a valid SFX group and no persistent route recovery warnings. | Not run |
| SLIDE-06 | Adjust the game's SFX volume and mute while sliding. Slide volume follows those controls; restore the original values afterward. | Not run |

Enable the addon's Diagnostics setting for these checks. Confirm addon 0.2.7 in
`BepInEx/LogOutput.log`. Record whether the slide-start sound played and whether
the game froze or exited. If it hangs, capture a process dump while it is still
unresponsive before closing it; the existing monitor waits 60 seconds before
recording a main-thread stall. Preserve the logs before launching another session.

For missing audio, make two slides and inspect the `Slide playback:` lines.
Each queried value includes its FMOD result code; values paired with a failure
code are not reliable observations. A fading-out voice can correctly report
zero volume. Compare an active loop's audibility, SFX and channel mute/pause,
and listener distance against its maximum distance before attributing silence.
