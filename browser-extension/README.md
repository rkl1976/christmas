# JuleHygge Snow

This Chrome and Edge extension brings the Windows Christmas theme's falling snow to regular web pages. It adapts the desktop theme's density, drifting flakes and rotating six-point crystals to the browser viewport. The overlay stays in place while scrolling and lets clicks pass through.

Snow settles along the bottom of the viewport. Three children build a snowman over about 15 minutes, Santa crosses the page in his sleigh, and a plow clears the snow and takes down the finished snowman. The children then move to another spot and start again. Each tab runs its own scene while visible.

## Load locally

1. Open `chrome://extensions` in Chrome or `edge://extensions` in Edge.
2. Enable **Developer mode**, choose **Load unpacked**, and select this `browser-extension` folder.
3. Reload an open web page to see the snow. Pin the extension and open its toolbar panel to see the snow status and turn it on or off across tabs. Choose **Send Santa** to start a flight immediately.

Snow pauses in background tabs. It respects reduced motion by default, and the toolbar panel lets you turn it on explicitly. The extension stores the on/off setting locally and makes no network requests. Browser-controlled pages, such as settings and extension stores, are outside its scope.

## Dark mode

Choose **Turn on site dark mode** in the toolbar panel to darken a light-themed site. The preference is saved locally per origin and works independently of the snow. The color filter preserves ordinary photos, videos, and the snow overlay. CSS background images, inline icons, and custom page effects may look different. Use the same button to restore the site's original colors.

## Santa artwork

`assets/santa.png` and `assets/reindeer-gallop.png` are original artwork generated with OpenAI's built-in ImageGen tool. The extension crops the sleigh from the first image and gives each reindeer its own offset in the eight-pose gallop cycle.

> Photorealistic-natural, wide horizontal browser animation sprite, genuinely transparent background. An original Nordic Father Christmas with real wool coat, white beard and a warm expression, seated in a dark red antique wooden sleigh holding reins, pulled by two anatomically realistic brown reindeer with antlers in mid-leap. Full side profile facing right, sleigh on left and both reindeer ahead to the right, clearly connected, entire silhouette visible with a small margin. Long narrow composition occupying most of image width. Cinematic live-action Christmas film prop photography, gentle warm rim light, realistic fur and fabric, bright enough to read over light or dark sites. No scenery, no ground, no snow particles, no text, no shadows outside the subject.

The reindeer prompt requested the same photorealistic harnessed reindeer in a fixed side profile across a four-column, two-row grid, with eight poses from full extension through gathered suspension. A second ImageGen pass removed the backdrop while preserving the poses and grid.

## Snowman artwork

`assets/children.png` contains three children with four poses each in 96-pixel cells. `assets/snowman.png` contains three 128-pixel stages: stacked snowballs, face and arms, and winter clothes. Both sheets are transparent PNGs generated with OpenAI's built-in ImageGen tool and downscaled for the browser.

`assets/children-walk.png` and `assets/child-green-walk.png` hold eight walking frames per child, in 96-pixel cells. A child's stride advances with distance traveled. During construction, the children take short trips to fetch snow and return to the snowball. New scenes choose a random starting site, and the children choose a different site after the plow clears the snowman.

The builder follows each snowball across the viewport and back. The snow texture rotates as the ball moves, its radius grows, and the pushing sprite uses the walking frames for the child's feet.

> Photorealistic live-action VFX sprite grid, exactly FOUR columns and FOUR rows, 16 full-body cutouts on truly transparent alpha with generous separation. Side view facing right. Foot baseline fixed within every cell. Each pair of rows belongs to one child and shows exactly eight consecutive frames of a WALK cycle. Rows 1-2: fictional Nordic child age 8, brick-red winter parka and cream knitted pompom hat. Rows 3-4: a different fictional Nordic child age 8, navy parka and mustard knitted pompom hat. The eight poses in reading order within each pair: left heel contacts ahead, weight transfers onto left foot, right foot passes the planted left foot, right knee swings forward, right heel contacts ahead, weight transfers onto right foot, left foot passes the planted right foot, left knee swings ahead. Opposite arms swing gently, head always looking right. Keep body scale and clothing consistent, actual different poses including feet together at passing, no repeated stock poses. No text grids backgrounds haze or ground shadows. Real photo textures and sharp little silhouettes.

> Photorealistic live-action VFX walking sprite atlas of a fictional Nordic child age 7 in a dark forest green winter parka and rose pink knitted pompom hat, fully clothed with trousers and boots. Exactly four columns and two rows with one full-body cutout per cell, true transparent alpha. Fixed side view facing right, uniform scale, pelvis centered, same planted-foot baseline. Eight consecutive walk poses with gently counter-swinging arms, in reading order: left foot heel strike, weight transfer, right foot passes under hips, right knee swings forward, right heel strike, weight transfer, left foot passes under hips, left knee swings ahead. Foot spacing visibly changes between poses. One identical child across all eight cells. No text, lines, shadows, fog, background, or other objects. Leave margins around silhouette.

> Photorealistic live-action visual-effects sprite atlas, exactly 4 columns by 3 rows, equal square cells, true transparent alpha in all empty pixels. Each cell has one complete full-body figure, with generous gutters, aligned at same foot baseline and centered. Rows are three different fully clothed fictional Nordic children in winter gear, roughly ages 7 to 10: row 1 brick-red coat, cream knit hat; row 2 navy blue coat, mustard hat; row 3 dark green coat, rose hat. The four cells in each row are the SAME child from the SAME angle, side view facing right, same scale: column 1 walking left foot forward; column 2 walking right foot forward; column 3 crouched a little with BOTH mittens reaching forward to push a low snowball (do not render the ball); column 4 happy celebration with BOTH arms lifted, upright. Keep clean silhouettes for display at only 32 pixels tall, soft natural daylight and realistic textured clothes and faces, studio compositing plate. No text, gridlines, scenery, floor, or shadows. True clean transparent alpha, no white or tinted background.

> Clean the transparent background of the supplied 4-column by 3-row sprite sheet of winter children. Preserve all original twelve figures and poses in exactly their existing cells and alignments. Completely remove all gray, smoke, ghosting, residual matte, speckling and shadows around each silhouette, as well as all background between arms and legs. The empty pixels must have alpha exactly zero. Photographic cutouts with crisp clean silhouettes and antialiasing only on the figure edge. Preserve cell grid, figure sizes, pose and clothing.

> Photorealistic VFX sprite strip of the same small handmade snowman, THREE equal square cells in ONE horizontal row, isolated on completely transparent alpha with NO ground, backdrop, shadow or mist. All three based on the same form: broad slightly uneven bottom snowball, medium rounded belly, small spherical head. Same scale, centered and with identical base alignment and 10% margin per cell. Left cell plain stacked three balls, no accessories. Middle cell exact same snowman now with coal eyes, a carrot nose, two stick arms and coal buttons. Right cell exact same decorated snowman with a knitted dark green hat and dark red wool scarf added. Soft natural winter light, clearly shaped off-white snow with pale blue-gray shadows and granular texture. Clear silhouettes recognizable when each sprite is downscaled to 50 pixels tall. No text, no lines, no grid borders.
