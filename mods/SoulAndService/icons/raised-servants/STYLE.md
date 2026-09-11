# Raised Servant Icon Style

Use `fae_sin.png` as the tonal reference for generated raised-servant icons.

## Background standard

- Use a near-black neutral or subtly charcoal-green outer field rather than pure black or visible dark grey.
- In the outer 64-pixel band of a 512 x 512 icon, target a median Rec. 709 luminance of approximately `6-8` on a `0-255` scale.
- An outer-band mean of approximately `8-12` is acceptable when sparse shards or ornament reach the edges.
- Apply the target to the empty surrounding field, not to deliberate black negative space inside the subject.
- Avoid a visible square, halo, complete ornamental circle, or background gradient.

## Generation language

Ask for a near-black field matching `fae_sin.png`, heavy black negative space, extremely restrained charcoal-green mottling, and sparse abstract ornament. Preserve the subject silhouette while changing only the background when normalizing an existing icon.

Use this base prompt for new icons, followed by a short creature-specific silhouette description:

> Create exactly one square abstract raised-servant game icon. Match `fae_sin.png`: an extremely dark neutral charcoal-black background, 5-7 posterized color masses, hard irregular gouache and screen-print planes, rough cut-paper edges, large black negative space, sparse radial shards or flecks, and a strong centered silhouette readable at 32-64 pixels. Do not use photorealism, smooth gradients, glossy 3D rendering, fine texture, scenery, text, a border, a UI frame, a logo, a watermark, or extra creatures.

## Final checks

- Export as a 512 x 512 PNG.
- Flatten the finished image to a fully opaque RGB background; do not leave a semitransparent resize fringe.
- Check recognition and separation at both 64 x 64 and 32 x 32.
- Compare the outer-field darkness beside `fae_sin.png` before accepting the icon.
