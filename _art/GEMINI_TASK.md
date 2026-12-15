> Superseded: Gemini requests are now prompt-only (AGENTS.md). Use `_art/GEMINI_UI.md`, `_art/GEMINI_CREATURES.md` and `_art/GEMINI_BACKGROUNDS.md`. This file is kept for the UI size contract only.

# TASK FOR GEMINI — Hell Coup art batch

You are an image-generation agent with file access. Do the whole task without asking questions.

## Goal
Generate 15 images with your image tool (Nano Banana) and save each one as a PNG at the exact path given below.
All paths are inside the project root `C:\Users\User\Documents\다민\hell-platformer-unity`.
Write ONLY into `_art/inbox/`. Do not touch any other file or folder.

## Rules for every image
- Original artwork. No text, letters, logos or watermarks.
- 16-bit pixel art: chunky pixels, crisp hard edges.
- Background: ONE perfectly flat solid color, no gradient, texture, shadow, ground or vignette.
  Use green `#00ff00` unless the item says magenta `#ff00ff`.
- Every element is separated from the others by wide empty background, nothing touching the image edge.
- One image per file. Generate them one at a time. If a generation fails, retry that one up to 3 times, then move on.

## UI kit (10 files) — STRICT SIZE SPEC
These become 9-slice frames in the game, so the size rules matter more than anything else here.

**How to draw each file**
- Draw the element as pixel art on EXACTLY the pixel grid in the table (for example 32x36 means 32 pixels wide and 36 pixels tall).
- Then enlarge it 16 times with nearest-neighbor, so every art pixel is a sharp 16x16 square. Example: 32x36 becomes 512x576.
- Put it on a flat `#00ff00` background with a margin of at least 32 px on every side. One element per file.
- The element must touch all four edges of its grid. Nothing may stick out past the grid.

**9-slice rules**
- Ornaments (horns, studs, embers, skulls) go ONLY inside the four corner squares. Corner square sizes are the "corner" values in the table.
- Between two corners, every edge must be one repeating 1-pixel slice: every column of the top and bottom edges is identical, and every row of the left and right edges is identical.
- No crack, gem or pattern may run along an edge, because the game stretches edges.
- The interior, everything inside the corners, is one flat color `#270e14`. Draw no inner shapes there.
- Ornaments meant for the top centre go in their own `*_crest` file. Never draw them on the frame itself.

**Style for all UI files**
- Small, crisp 16-bit pixel art with thin borders: the stone ring is only 3-5 pixels deep.
- 1-pixel near-black outline `#0e0810`.
- Obsidian stone, lit on the top and left, shaded on the bottom and right: mid `#34223a`, dark `#221426`, deep shadow `#180e1c`, light `#523e5c`.
- Thin antique gold inner line: `#d9a441`, highlight `#ffe28c`, shadow `#7a5222`.
- Lava embers `#ff6a1f` / `#ffbe5a` (small, corners only).
- Horns `#3a0c10` / `#7a1818` / `#b83a2a`. Bone `#e8dcc0` for skulls, with ember-red eyes.

| Save as | Grid (W x H) | Corner (left, right, top, bottom) | What |
|---|---|---|---|
| `_art/inbox/ui_panel.png` | 32 x 36 | 9, 9, 13, 9 | Large window frame. The top 4 rows are empty except two small curved horns rising from the top corners, which touch the top edge. The stone ring is 5 px deep with a gold inner line and a gold stud in each inner corner. |
| `_art/inbox/ui_card.png` | 32 x 40 | 9, 9, 9, 9 | Item card frame, same ring as the panel, no horns, gold studs in the inner corners. |
| `_art/inbox/ui_card_crest.png` | 17 x 11 | — | Small horned skull crest that sits on the card's top centre. |
| `_art/inbox/ui_slot.png` | 16 x 16 | 4, 4, 4, 4 | Recessed item slot: outline, a 1-px bevel that is dark on top and left and lit on bottom and right (sunken), an inner outline, a single gold pixel on each outer corner. |
| `_art/inbox/ui_tooltip.png` | 16 x 16 | 5, 5, 5, 5 | Light box for tooltips and speech bubbles: thin 4-px ring with a gold line and a bright gold dot in each corner. |
| `_art/inbox/ui_button.png` | 32 x 14 | 6, 6, 5, 5 | Button plate: thin ring with a gold line, small red horn nubs on the left and right ends. |
| `_art/inbox/ui_button_hover.png` | 32 x 14 | 6, 6, 5, 5 | Exactly the same pixels as ui_button, but the gold is brighter and the nubs glow (the hovered state). |
| `_art/inbox/ui_plaque.png` | 40 x 14 | 8, 8, 5, 5 | Title nameplate: thin ring with a gold line, a gold diamond stud near each end, inside the corners. |
| `_art/inbox/ui_plaque_crest.png` | 13 x 8 | — | Tiny horned skull for the nameplate's top centre. |
| `_art/inbox/ui_bar.png` | 64 x 10 | 11, 8, 4, 2 | Boss health bar frame. The left 11 columns are a horned skull cap, the right 8 columns a gold spike cap. The skull and spike fill all 10 rows. Between them is a straight track, from top to bottom: 1 empty row, outline, lit row, outline, an interior 3 rows tall in the fill color (rows 5-7 counting from 1), outline, dark row, outline. |

## Creature sprite sheets (5 files, 16:9)
**STYLE LOCK — most important rule.** Open and study the 3 images in `_art/references/creature_style/` first
(`imp_trident.png`, `boar_rider_a.png`, `boar_rider_b.png`). They are this game's existing creatures. Every new creature MUST look like
it belongs in the same game: same crisp 1-pixel black outline (exactly one pixel wide, never thicker), same flat cel shading with only 2-3 tones per color, same palette
(saturated blood red #e01818 / bright red #ff3a1a for highlights, dark maroon #7a1010 and #4a0c0c for shadows,
near-black #1a0606 outline and dark parts, cream #f4e8c8 only for teeth, tusks and eye glints, tiny orange-yellow eye glow),
same chunky cartoonish proportions and readable silhouette. Do not use other hues (no purple, no grey, no blue). Do not copy
those creatures; design new ones in their style.

**PIXEL QUALITY — beautiful, clean pixel art.** Draw each creature on the exact pixel grid given in its row (one frame = that many
pixels), then show it enlarged with nearest-neighbor so every pixel is a sharp square block of the same size.
Clean pixel clusters, deliberate highlights, smooth 1-pixel outlines with no jaggies or stray pixels, no anti-aliasing, no blur,
no noisy dithering or speckle texture, no gradients. Every frame must be crisp, appealing and readable at game size.

**SIZE CLASS.** The reference creatures are MEDIUM. Make small creatures clearly small and light, and the large creature clearly big
and heavy, using the pixel grid in each row (the grid is the creature's real size in the game).

Shared rules for all 5 creature files: ONE original creature per sheet, the SAME creature at the SAME size in every frame, side view, ALWAYS facing RIGHT.
Fit to the grid: in every frame the creature fills most of the grid's height (about 80-100%), never goes outside the grid (wide poses like a lunge or a raised weapon must still fit, do not draw some frames bigger), and its feet touch the grid's bottom edge.
Layout: two horizontal rows. Top row = 4 frames of a walk cycle. Bottom row = 3 attack frames in order: wind-up, strike, recover. Feet on one baseline per row, frames evenly spaced, wide gaps between frames.

| Save as | Size class, pixel grid per frame | Background | Creature, walk, attack |
|---|---|---|---|
| `_art/inbox/ghoul_sheet.png` | SMALL, 24x24 | green | gaunt little hell ghoul on two legs, emaciated dark maroon body, long black-clawed arms, hunched spine, torn black loincloth, cream fangs, small glowing eyes. Walk: fast hunched scurry. Attack: deep crouch, leaping pounce with claws out, landing crouch. |
| `_art/inbox/spitter_sheet.png` | SMALL, 24x24 | **magenta** | bloated little hell toad demon, squat round red body, swollen bright orange-yellow throat sac full of molten bile, warty dark maroon back with small black horns, wide grinning mouth with cream teeth, stubby legs. Walk: heavy waddle. Attack: throat swelling, spitting a glob of glowing orange bile forward and up, sac deflated. |
| `_art/inbox/cultist_sheet.png` | MEDIUM, 32x40 | green | hooded hell cultist, tall blood-red robe with dark maroon folds, face hidden in a black hood with two glowing eyes, short black staff topped with a small orange flame. Walk: slow glide, robe swaying. Attack: staff raised with flame growing, staff thrust at the ground with flame flaring, staff lowered. |
| `_art/inbox/ram_sheet.png` | MEDIUM, 48x40 | green | hulking hell ram demon on four legs, thick curled near-black horns, shaggy dark maroon mane, blood-red hide, cream eye glints, black hooves. Walk: heavy trot. Attack: head lowered pawing the ground, full head-first charge with legs stretched, skidding stop. |
| `_art/inbox/behemoth_sheet.png` | LARGE, 72x64 | green | huge hell behemoth demon on two thick legs, massive hunched blood-red body with dark maroon armor-like hide plates, small horned head sunk between huge shoulders, cream tusks, enormous fists, one fist wrapped in a black iron chain. Walk: slow ground-shaking stomp. Attack: both fists raised high over the head, both fists slammed into the ground with a burst of debris, slowly straightening up. |

## When finished
1. Check that every listed file exists and opens as an image.
2. Write `_art/inbox/DONE.txt` with one line per file: `<file name> OK` or `<file name> FAILED <short reason>`.
3. Reply with the contents of DONE.txt and stop.
