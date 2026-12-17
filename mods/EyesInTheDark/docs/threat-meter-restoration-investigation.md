Eyes in the Dark Threat Meter Restoration
========================================

The old meter's shaped, flipped mana-bar presentation can plausibly be restored
on game build 25629220 without restoring the removed mana-bar controller. The
recommended approach is to derive owned graphics from the current native mana
artwork, then restore the separate background, fill, glow and mirroring behavior.
This is a researched implementation proposal, not a completed or visually
verified repair.

Investigation date: 2026-10-01. Current mod: 1.5.7. Current game: 1.30.012,
Steam build 25629220. Findings cover source history, old and current managed
code, the current HUD prefab, native textures, materials and compiled shaders,
and the user's screenshot. Source and live-game files were not changed.


What the old meter actually did
------------------------------

The pre-repair [ThreatMeter.cs](../src/ThreatMeter.cs), inspected from Git commit
`663c29d82044f76f0f1b24b7174888ddee81d662`, cloned the **mana bar**, not the stamina
bar. Stamina supplied a placement reference when the meter appeared below the
resource bars.

It instantiated the whole mana GameObject and retained its visual hierarchy and
native `Bar` components. It disabled the cloned mana controller, mana-cost
prediction and mana-reservation controllers, cleared predictions, and supplied
Wyrd Threat as the fill value. Nonempty `MP_Bar*` sprites became `MP_Bar_white`,
while `MP_Bar_empty` retained the native shaped background. This kept the native
silhouette and allowed independent Purple and Orange colors.

The graphics were flipped horizontally and vertically. The implementation also
reversed filled-Image origins, relevant indicator and anchor settings, and the
animated material's `_Speed` axes. Those corrections mattered: the artwork was
flipped while the intended screen-space fill and animation direction remained
correct. Initial display used an instant fill; subsequent changes used the
cloned native bar's animation. The native `GlowingBar` implementation supports
delayed glow and an indicator, although the precise old prefab wiring and timing
cannot be established from managed code alone.

The old individual mana, stamina and health controllers no longer resolve in
the updated game. Restoring the old strongly typed fields would recreate the
startup `TypeLoadException` and the downstream Unity ECS initialization failures.
The reusable visual behavior must be separated from those removed controllers.


Why version 1.5.7 looks different
--------------------------------

The compatibility repair replaced the clone with two new stretched `Image`
objects. It searches already loaded sprites for `MP_Bar_white`; if unavailable,
it creates a one-pixel white sprite. Both the dark background and colored fill
use that same sprite. With the one-pixel fallback, the result is a rectangle.

The repair also sizes the meter to the full combined resource Image and estimates
its height as one third of that Image. It no longer inherits the mana hierarchy,
the native empty sprite, a separate glow layer or the old indicator. A fixed
`MoveTowards` animation replaces the native bar animation. It searches HUD
graphics for the old animated shader, although the current resource Image uses
a different shader.

The current HUD still contains that old shader on its Wyrd skill indicator, but
the indicator material uses polar coordinates, an HDR orange tint and strong
noise settings. Selecting it by shader name and only whitening the tint and
reversing speed is not sufficient to make it a suitable horizontal mana material.
The log does not establish whether it was selected in the reported session.

The screenshot confirms the plain dark strip regression. The startup log only
confirms that the owned meter was created; it does not record the selected sprite
or material. Therefore the exact fallback selected in that session is not proven.
These source changes explain the regression without implying that the new game
requires a rectangular meter.


What exists in the current game
------------------------------

The native `VHeroHUD` prefab is in `resources.assets`. Its `MainBarsImage` is a
simple, white, maskable Image with **no sprite**, using `Mat_HeroBars` and
`TG/Canvas/ProgressBar/HeroBars`. Its authored RectTransform is approximately
517.4 by 95.2 UI units; live transforms and UI scaling still determine screen size.
`VCHeroBars` creates a private material and updates all three resources through
shader properties.

| Evidence | Finding | Restoration consequence |
| --- | --- | --- |
| Compiled HeroBars fragment shader | Mana selection spans approximately UV Y 0.33 to 0.55; health starts at 0.55 and stamina ends at 0.30 | Three equal rows are not an accurate geometry model |
| `Tex_HeroBars_BaseColor` | 913 by 104 RGBA texture; mana artwork occupies exported top-origin rows 50 through 73, with irregular transparent edges and baked blue RGB | Native mana shape and detail remain available; recoloring requires neutralization |
| `Tex_HeroBars_Background` | 908 by 140; black RGB with soft alpha up to 204 | A native background exists, but its mapping differs from the foreground |
| Current shader properties and compiled bindings | `_MPCurrent`, `_MPPrediction`, `_MPBounds`, flash, line, blocked and insufficient-mana controls exist | A private material can accept independent threat state |
| Saved material versus actual shader | Saved `_MPColor` and `_SPColor` entries have no matching current shader properties or compiled bindings | Setting those names is not a supported recoloring solution |
| Compiled shader output | Vertex color multiplies the rendered color and alpha | UI tint works, but multiplication alone cannot remove the baked blue accurately |
| Retained `Shader Graphs/VFX_UI` | `_Speed` and `_Tiling` remain; current HUD Wyrd skill indicator references its material | There is a concrete dependency route for reusing the old animation technique with corrected material settings |
| Retained `bar-mana-highlight-white` | 820 by 28, fully opaque rectangular alpha | It is not a substitute for the shaped neutral mana sprite |
| Texture import metadata | Foreground, background and highlight textures are not CPU-readable | Direct `GetPixels` cropping of the native objects is unsuitable |

The HeroBars shader applies different sampling and compositing operations to its
textures. The foreground includes the transform `UV * 1.2 + (-0.08, -0.10)`.
Pixel rows in an exported PNG therefore must not be treated as direct normalized
mesh coordinates. Background alignment must follow its own sampling path.

Proven Resources load keys include `prefabs/mapviews/hud/vherohud` and
`prefabs/mapviews/hud/parts/herobars`. No direct load key was established for the
mana texture, `Mat_HeroBars`, the retained highlight sprite or the old animated
material. The best source for current textures is the live resource Image's
material, which already has the required texture references. A disk asset's
presence alone does not prove that `Resources.FindObjectsOfTypeAll` will find it.

The current HUD's `WyrdSkillIndicator/Bar/Bar` and `Glow/Bar` reference
`VFX_UI_WyrdskillGlow`. This establishes a bounded prefab dependency route to the
retained animated material. Its saved values include `_UsePolarCoordinates=1`,
`_Min=2`, `_NoiseMultiply=50`, `_Tiling=(0.5, 3)` and an HDR orange `_Color`.
Reuse needs explicit horizontal-meter settings on an owned copy. Prefer the
existing live HUD reference; a deliberate prefab load is a fallback whose runtime
availability and lifetime should be verified.

`MP_Bar_white` and `MP_Bar_empty` were absent from the inspected current resources
and native HUD dependencies. This is a bounded negative finding, not a claim that
every unrelated game bundle was scanned. An exact legacy-prefab restoration is
therefore not the best supported primary route.


Restoration options
-------------------

| Approach | Expected result | Assessment |
| --- | --- | --- |
| Rebuild owned layers from current native mana artwork | Native shape and texture, independent colors, flipped artwork, separate fill and glow | Recommended; best control over the old behavior without retired controllers |
| Crop one row rendered by a private HeroBars material | Current native mana effects and shape | Useful prototype or alternative; needs neutral artwork, accurate UV mapping and explicit mirror/fill-direction handling |
| Recover the complete old visual prefab | Closest possible reproduction of the old hierarchy | Depends on verified legacy assets; the managed baseline alone cannot provide it |
| Use the retained white highlight by itself | White rectangular strip | Does not restore the silhouette |
| Keep the one-pixel fallback | Functional rectangular progress meter | Does not meet the restoration target |

For the cropped material option, Unity's [RawImage UV rectangle](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/api/UnityEngine.UI.RawImage.html#UnityEngine_UI_RawImage_uvRect)
provides a plausible way to restrict mesh UVs to the mana region without rendering
the other rows. This is an API-supported candidate, not a tested game render.
Setting health and stamina fill to zero is insufficient: their backgrounds may
still draw. The shader has no discovered row-visibility switch or configurable
animation-speed control. Flipping the whole quad can also reverse the shader's
fill and motion; the old Image-origin and `_Speed` corrections do not directly
apply to this new shader.


Recommended implementation sequence
-----------------------------------

1. Resolve `VCHeroBars` and its live Image after HUD initialization. Validate the
   expected shader, foreground/background texture references, dimensions and
   geometry. Log the chosen artwork, rendering path and material once per HUD
   attachment. Use runtime object references rather than disk path IDs.
2. Make bounded owned copies of the native texture data once during attachment.
   A temporary render target, default GPU blit and readback into a readable owned
   texture is a candidate for these nonreadable sources. Preserve alpha, account
   for UV origin and color space, restore the previous active render target and
   release temporary targets in a `finally` block. Validate support and attachment
   cost in the actual game before choosing synchronous versus asynchronous readback.
3. Derive the mana foreground and aligned background using the actual sampling
   geometry. Convert foreground detail to a neutral intensity texture while
   retaining its alpha and irregular edges. Compare intensity normalization with
   plain grayscale so the old brightness scale still looks appropriate. Keep the
   background's native soft alpha; do not use a solid rectangle behind the shape.
4. Build owned background, filled Image, glow and, if warranted by the visual
   comparison, indicator layers. Supply only Wyrd Threat. Do not attach native
   Hero resource controllers, stat listeners, reservations or status animations.
   The common `Bar` and `GlowingBar` classes still exist, but their serialized
   dependencies must be wired correctly before reuse. A small owned animation
   routine is preferable if recreating those private dependencies is brittle.
5. Restore both-axis artwork mirroring and horizontal fill-origin compensation.
   Obtain and validate the retained native `VFX_UI` material, make an owned copy,
   disable polar coordinates, and calibrate its minimum, noise, tiling and gradient
   settings for a horizontal bar. Remove its HDR orange tint and apply speed
   compensation where appropriate. If its texture bindings or alpha behavior do
   not suit this artwork, resolve that in the prototype rather than assuming a
   shader name alone guarantees the old result.
6. Calibrate native mana width, visible height, row spacing and placement from
   the live HUD transform and artwork geometry. Preserve the existing settings,
   standalone above-health placement, below-bars request from Glorious UI,
   summon-row adjustment and restoration, and draw-order behavior. Replace the
   equal-thirds assumption in both meter and summon placement.
7. Retain instant initial fill and smooth later changes; restore delayed glow
   where it matches the old behavior. Keep palette transition, red target,
   brightness, visibility and threat calculations independent of rendering.
8. Destroy owned graphics, sprites, textures and materials on detach and failed
   creation. Rebuild cleanly after HUD recreation and save/scene transitions.
   Texture extraction belongs outside steady-state updates. Do not modify the
   native Image, its live material, shared shader assets or original textures.

Unity documents [GPU blitting](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Graphics.Blit.html)
and [render-target readback](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Texture2D.ReadPixels.html),
including active-target restoration, supported-format requirements and the cost
of synchronous readback. These support the proposed copy mechanism; they do not
establish its performance or appearance inside this game. Owned copies should
remain runtime resources, so no exported game PNGs need to ship with the mod.
Unity also supports [copying material properties into a new material](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Material-ctor.html).

If the alternative HeroBars material path is selected, explicitly reset blocked,
insufficient-mana, flash, line and burn/poison/bleed state on the owned instance.
Never copy current player effects into the threat display unintentionally.


Validation required before release
----------------------------------

Static inspection establishes feasibility, not visual acceptance. Prototype the
shape, background and shader behavior first, then complete the following checks:

| Check | Required result |
| --- | --- |
| Threat at 0, 25, 50, 75 and 100 percent | Shaped background and textured fill; correct end caps and fill direction; no rectangle, stretch, row bleed or clipped tip |
| Rising and falling threat | Instant first display, smooth changes and appropriate delayed glow; effects stop/reset when hidden |
| Purple and Orange palettes and red transition | No unwanted mana-blue contamination; live brightness from 0 to 3 remains usable |
| Both-axis mirror and animated native bars side by side | Artwork is flipped, intended screen-space fill is preserved, motion direction matches the intended native presentation |
| Standalone and Glorious UI, HUD scales and screen aspect ratios | Correct above/below placement, gaps and summon alignment; no overlap with crest, portraits or resource bars |
| HUD rebuild, repeated save loading, scene transitions and display toggles | One meter, no stale material references or accumulating owned objects; summon positions restore correctly |
| Spend/regenerate mana and stamina; damage, reservations and status effects | Native resources remain correct and threat presentation remains independent |
| Material or texture unavailable, readback failure or incompatible shader | One actionable diagnostic; threat gameplay continues; degraded visuals are not reported as a successful restoration |

Use existing matrix cases B2, B21 and B49 as the main visual acceptance anchors
in [TEST-MATRIX.md](TEST-MATRIX.md), and extend coverage for the reconstructed
background, glow and lifecycle. Update [DESIGN.md](DESIGN.md) when the rendering
approach is implemented. Current pending game checks must remain pending until
observed. Build with the repository's canonical mod tools, then inspect packaged
references for removed bar types before staging a new immutable version.


Evidence and remaining limits
-----------------------------

The current source is [ThreatMeter.cs](../src/ThreatMeter.cs); the old source is
the same path at the Git commit recorded above. Native managed inspection uses
the retained decompiles for builds 24270691 and 25629220. Asset findings are
retained locally under `.codex-temp/eitd-meter-restoration-25629220`, including
HUD hierarchy and component decodes, texture metadata and alpha statistics,
shader properties/bindings, and D3D shader disassembly. These ignored game-derived
research files are evidence, not distributable mod assets.

The pre-update baseline preserves managed assemblies and catalogs, but not a
verified complete old HUD prefab and bundle set. Exact old serialized visual
settings and a pixel-identical old render cannot be recovered from managed code
alone. Earlier loose mana texture exports also lack enough provenance to serve
as release assets. The current native textures provide a practical restoration
basis without relying on those files.

The investigation did not run a rendering prototype, modify the DLL, launch the
game or deploy a package. Runtime reference resolution, texture-copy timing,
shader compositing, gamma/brightness calibration and final visual fidelity remain
to be tested during implementation.


Implementation candidate 1.5.8
------------------------------

The subsequent authorized implementation follows the native-derived owned-graphic
route in [ThreatMeterArtwork.cs](../src/ThreatMeterArtwork.cs) and
[ThreatMeter.cs](../src/ThreatMeter.cs). It reads the current material's textures
through bounded GPU copies, samples the actual native foreground/background UV
paths, neutralizes foreground RGB using its strongest channel and preserves alpha.
The dark empty texture retains foreground detail at reduced intensity and clips
native background opacity to that silhouette. This is a reconstruction of the
native mana presentation, not a recovered old `MP_Bar_empty` asset.

Native alpha rows supply placement gaps and visible health/stamina edges. The
mana fill bounds supply width, and the shader's mana band supplies height. Separate
fill and loss-glow Images share one owned animated material. Its polar and radial
cutoffs, HDR tint and noise settings are corrected for a horizontal bar; mirror
compensation preserves fill and animation direction. An unavailable animated
material leaves static shaped artwork with a diagnostic. Owned render resources
are released during detachment and failure, and attachment logs report extraction
time. Existing configuration and gameplay rules remain compatible.

Executable pixel contracts use synthetic cases and the installed native textures;
they cover row selection, neutral RGB, transparent edges, background containment,
invalid inputs and source immutability. GPU readback and final rendering remain
native acceptance items B2, B21 and B49-B50. Build and deployment evidence will be
recorded separately from those pending in-game checks.


Reference calibration candidate 1.5.9
------------------------------------

The user supplied four old reference captures and three current 1.5.8 captures.
Original images have the same 1440-pixel height; current captures add 440-pixel
side borders. After aligning that border, native mana placement and brightness
remain comparable. The threat body is approximately 438 pixels wide in both
sets, but the current body lies 14-17 pixels farther right and approximately
6 pixels lower. Its clear gap above health is 1-2 pixels against the old 7-8.
Body thickness varies along the jagged silhouette: 13-15 pixels in old strips
and 12-17 in current strips. At high threat, current maximum RGB channels are
approximately 29-35 percent of the Orange reference and 34-47 percent of the
Purple reference. These are displayed pixel measurements, not linear-light
brightness or source-alpha measurements. Current Purple low threat does not
contain a reliably identifiable fill; it cannot establish an equal-threat
color comparison.

Candidate 1.5.9 removes the obsolete +9/-9 local clone offsets, applies a small
leftward alignment of 0.015 of the native image width, preserves native width
and scales height to 0.9 of the mana band. Alpha-row occupancy supplies the
visible mana edges. Positioning compensates for padding moved by both-axis
mirroring, placing the visible shape at the native resource gap instead of
placing the sprite rectangle there. Geometry contracts exercise padding at both
ends and multiple resource image sizes.

The neutral foreground detail is lifted 2x with byte clamping; the empty track
retains its original subdued intensity. Steady fill and delayed loss glow use
the ordinary UI material. A separate low-opacity native animated overlay tracks
the fill, keeps white vertex RGB and receives linear hue through an owned
material with zero intensity floor. This avoids the retained VFX_UI shader's
repeated vertex RGB multiplication and keeps motion independent of steady color.
Existing configured colors, brightness, threat response and offsets remain
available. Source/material compositing and actual appearance still require
in-game acceptance; the candidate is not a claim of a pixel-identical old render.

This pass is confined to the meter. World/atmosphere settings and implementation
are outside its scope. Ignored measurement evidence is retained under
`.codex-temp/eitd-meter-restoration-25629220/reference-calibration`.
