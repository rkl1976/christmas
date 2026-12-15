# Windows Christmas sprite artwork

The child, sleigh, and reindeer images reuse the original artwork from the project's browser extension. The four nisse characters and snowplow are new original cutouts generated with OpenAI's built-in ImageGen tool. The Windows build embeds the PNGs as resources.

The four personalities have separate atlas rows, silhouettes, heights, and walking speeds: the steady gray nisse, the quick green nisse, the short and stocky ochre nisse, and the tall and deliberate navy nisse.

## Nisse prompt

> Original photorealistic tiny Danish Christmas nisse, adult bearded folkloric gnome in charcoal gray wool with a soft floppy red knit cap and leather boots. Transparent alpha sprite sheet, exactly four columns by two rows of equal cells. Same full body, same profile facing right, same head and foot alignment, generous transparent gutters. Eight successive walking poses with visibly alternating stride and matching arm swing. No props, background, shadow or text. Real wool texture and soft winter daylight. Designed to remain legible at 45 pixels tall.

> Remove the pale background of the supplied 4 by 2 walking sprite sheet of the gray wool Danish nisse with red cap completely to alpha zero. Preserve all eight poses, original positions and dimensions. Clean transparent cutouts, no haze, no floor. The other supplied image of a truck is unrelated; use only the sheet showing eight nisse figures.

> A limpid true transparent alpha sprite sheet, four columns and two rows with eight equal cells, one full body profile facing right per cell. Same original petite adult Danish Christmas nisse with dark forest green wool jacket, burgundy knit cap with a tassel, short brown beard, brown leather boots. Eight successive poses in one walking gait with varied legs, alternating stride and arm swing, consistent scale and aligned heels. Photorealistic stop-motion prop appearance, neutral winter daylight. No paper, floor, shadow, smoke, objects or backdrop whatsoever. Empty gutters truly transparent.

> Photorealistic original Scandinavian Christmas gnome animation sprite atlas, true transparent alpha with no matte, exactly FOUR columns by FOUR rows, all cells equal, full body and same foot baseline. Two distinct adult Danish nisse characters, eight sequential walk poses each, right-facing side profile. Top two rows: very short stout cheerful nisse, round white beard, warm russet jacket, mustard knitted tassel cap, brown boots, short bouncy steps. Bottom two rows: tall slender elderly nisse, long silver beard, navy wool coat, wine red tall soft cap, gray boots, long measured steps. Clear identical character within each pair of rows, eight distinct frames from heel strike through passing pose and opposite foot strike; counter-swinging arms. Keep every figure within its cell with transparent gutters, no captions or walls or floor or shadows or scenery. Natural lighting, realistic wool, side profile only.

> Clean the preceding photorealistic 4 by 4 nisse animation atlas. Remove the conspicuous colored halo and residual fringe around each figure and all matte, including between arms and torso. Match the existing figures, scale, exactly 4×4 grid, poses and clothing. Retain true transparency, alpha zero everywhere outside the silhouettes including gutters. No floor or glow.

## Snowplow prompt

> Photorealistic cutout sprite of one orange Scandinavian compact snowplow truck, right-facing perfect side profile, entire truck and blade in frame. Amber warning beacon, dark tires with hubs clear enough to see turning, dark steel hinged blade with a yellow safety edge. Soft winter daylight, original unbranded design, clear silhouette at 100 pixels wide. Genuine transparent alpha, no background, no ground, no cast shadow, no snow particles, no text. Wide landscape composition.

## Gift prompt

> Photorealistic Christmas gift sprite atlas exactly 2 columns and 2 rows, same equal square cells, fully transparent alpha. Four separately centered complete wrapped boxes, generous gutters: deep green square with gold satin bow; navy blue wide low box with cream ribbon; tall cranberry red parcel with gold ribbon; violet rectangular parcel with silver bow. Three-quarter view showing front and right face, realistic paper and ribbon texture, soft daylight. No floor shadows scenery lettering or background. Readable at 18 pixels tall.

## Parachute and Christmas light prompts

> Photorealistic isolated gift parachute canopy ONLY, transparent alpha. A small festive round parachute viewed level from the front and slightly below, horizontally symmetrical inflated low dome, soft scalloped hem, alternating deep red and ivory fabric gores, detailed stitched seams and convincing fabric tension, backlit softly. No cords, no object below, no background, no cast shadow or text. Whole canopy inside generous margins, 2:1 wide silhouette, readable at 45 pixels wide.

> Photorealistic isolated traditional miniature Christmas light bulb sprite, true transparent alpha, one bulb vertically pointing DOWN with dark green socket and cut stem at TOP, clear gently amber-tinted teardrop glass, softly lit pale ivory filament visibly glowing inside, small believable highlights and refraction on glass. Close-up studio product photography, front view, one object aligned straight down, centered and fully visible. No wire, no glow outside the physical glass, no ground, no bokeh, no text. Designed to read at 18 pixels tall.

## Windows snowplow fleet

OpenAI ImageGen generated the transparent three-row atlas in `plow-fleet.png`. The top row depicts an orange Volvo FMX-style salt truck, the middle row a green farm tractor and the bottom row a red Kenworth-style dump truck. These are illustrative vehicles with approximate proportions. The app adds the readable badges, rotating hubs and flashing beacons at render time.

For testing, set `JULE_PLOW_MODEL` to 0 (original), 1 (Volvo), 2 (tractor) or 3 (Kenworth) and run with `--sneplov=1`.
