# Decisions

- **Deliverable:** character — 8 minion sheets for the hell platformer: `<k>_move` x4 + `<k>_atk` x3 (wind-up, strike, recover), transparent PNG strips + manifest + contact sheet.
- **Budget:** 90 min (task).
- **Frame:** 308x352 = 7 slots x 8 rows of 44 px; each creature's own cell (24x24; hound 32x24; brute 40x40) at slot +2. Game view 480x270, tile 16: minions 14-20 px tall read at 1x; brute ~34 px. Output scale 1 (1 art px = 1 px); contact 4x.
- **Input:** words (CONTRACT art bible + asset table) and the approved bat (`bat_fly.png`, measured: round charcoal head, tall violet ears, ringed violet eyes, small round body, violet wings, devil tail; front-facing). Nothing pasted.
- **Palette:** art bible ramps: RED (imp), MAROON (brute, eye stalk), SOOT black-violet (hound, bat), VIOLET (bat ears/wings, the approved design), WINE (mage robe, archer cape), BONE, GOLD (eyes, trim), WOOD, IRON, BLOOD (slime), EYEW (eyeball), EMBER (mane, orb, arrow tip); outline #14090e. No hot pink (protagonist only), no pale cyan (heaven only). ~60 colours.
- **Anchor:** none
- **Views:** profile facing right for all but the bat (front-facing like the approved design, its dive leans right).
- **Cells:** one row per creature: move0-3, atk wind-up, strike, recover. Feet on the cell's bottom row; flyers (bat, mage) fill the middle of the cell with clear space below.
- **Parts:** createFigure per creature; big head (~0.4 of height), small body; weapon or accent as its own part; eyes flat, glowing (emissive 110) on the wind-up frame as the telegraph.
- **Loops:** move = 4-frame cycle (walk: contact, pass/up, contact, pass/up; bat: wing up/mid/down/mid; slime: rest/squash/stretch/settle; eye: sway + blink); atk = 3 held poses. Whole-px only, root fixed per cell (no x drift).
- **Out of scope:** idle/hurt/death frames (not in the table), sound, Unity import settings.

## Changes during the look rounds
- Art direction update (coordinator): full hell concept, more material finish; budget raised to 120 min (same start).
- Light: sheetEnv ambient 0.82, key 0.3, litClamp 1.05 (figure-kit tones are painted in albedo; a near-white light keeps bone and eyes pale).
- Mid steps raised (base 3-4) and lit face patches so 24 px faces sit on a lit tone; speckle patterns dropped.
- Backdrop: the game's dark wine (#2a0f1c) at Z.WALL; export.mjs keys that depth out (alpha 0/255).
- Outline: #14090e all round (selout tried and dropped: it softened lit edges).
