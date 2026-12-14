Deliverable: still (an atlas of sprite cells, cut into Unity strips by post.mjs)
Anchor: none

FRAME      640x233 atlas (atlas.mjs layout); every cell 1 art px = 1 px; the smallest thing that must read: a 16x16 icon (one object, 14 px inside a 1 px outline); output scale 1, contact sheet 4x
INPUT      words only: CONTRACT.md asset table + art bible, coordinator update (hell cathedral furniture), Relics.cs / ItemCards.cs tables for icon order and meaning
PLANES     one play plane, no backdrop (depth = 0 keys alpha); parts of one sprite step nearer by 0.004 z each
SHAPES     per sheet in main.js; props: reliquary coffer, carved blood altar, summoning circle, heaven rift, gothic gate with demon keystone, wrought brazier, gothic angel statue, barrel, door signs
FORMS      round (sphere, cylinder, cylinderX) for turned things, bevel for slabs and plates, relief + ridges for feathers, stone courses, planks, folds
MATERIALS  ramps: wine, crimson, ember, gold, cyan, heaven white, stone, pale marble, wood, iron, bone, purple, green, soul blue, rust, blood, hot (enemy bullet)
LIGHT      sheetEnv key from the top-left [-0.55,-0.83], ambient .36, key .8, no bloom halo (keyed out anyway); emissive: heaven light, flames, blood runes, glows
MOTION     per-frame geometry in whole px: brazier flame 4, rift zigzag shift + motes (period 4), relic orb pulse + orbiting spark, blood drop bob, circle fill stages, fx frames
PALETTE    17 ramps, about 80 colours; hot pink not used (protagonist only)
FORMAT     29 PNG strips + sheets_items.txt; budget 120 min · BANNED: pasted bitmaps, glow halos, AA alpha · QA: props at 4x, icons at 1x and 4x, alpha edges
