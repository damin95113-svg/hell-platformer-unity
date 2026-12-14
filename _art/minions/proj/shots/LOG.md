
## round 01 · min 25/120 · vs the spec · shots\rounds\r01\sheet.png
- r01.1 imp hide sits on the same value as the dark ground (fig 0.11 vs 0.12) -> RED mid step 4 for body/head/limbs
- r01.2 speckle: lone px 1.6 % from per-cell patterns (hound coat, mage robe, brute hide/club, imp belt) -> drop those patterns, keep stripes that follow structure (horn ridges, ribs, wing ribs)
- r01.3 mage face check fails by design (a dark hood void with glowing eyes, no skin) -> keep, eyes are emissive gold

## round 02 · min 33/120 · vs the spec · shots\rounds\r02\sheet.png
- r02.1 imp 'melts' flag: it is bright ember-red on a black sky in the frame (figLuma reads 0.11 vs a 0.12 band at the sheet's top row); the face now has a lit patch and reads at 4x -> no change, recheck at capture
- r02.2 lone px 1.5 %: 1-px ridge stripes on horns and wing ribs -> drop the horn and wing patterns, keep ribs and eyes
- r02.3 archer/mage face rule: skull sockets glow and the mage face is a void by design -> keep

COMPLETE (min 42/120): a complete working version exists. From here every round spends the time on the biggest difference or the next lever (process.md §9.1).

## round 03 · min 42/120 · vs the spec · shots\rounds\r03\sheet.png
- r03.1 imp FIGURES flag measures the imp against the round frame's grey sky (bg 0.12); in game it sits on dark wine (#2a0f1c, luma ~0.02) where its ember-red reads; checked on contact.png
- r03.2 glow halos: wind-up eyes bloomed into white blobs -> emissive 45, glow colour gold 2 steps under white
- r03.3 imp wind-up fork hid behind the horns -> fork held level overhead, above the horn tips

## round 04 · min 46/120 · vs the spec · shots\rounds\r04\sheet.png
- r04.1 imp legs hidden under the body -> hips up 1 px, legs 2.8+2.8, belt above the hips: the stride reads at 1x
- r04.2 archer read as a dark tangle -> smaller cape set back, ribs/pelvis/legs thicker on BONE step 4, two rib gaps
- r04.3 brute lacked hell armour -> spiked iron pauldron on the back shoulder (metal finish), face patch with glowing slit eyes and tusks
TICK view-drawn (min 47/120): each cell at 5-8x (zoom.mjs): side-view creatures show the face in three-quarter (two eyes), the bat is front-facing like the approved design with both eyes, ears and wings
TICK side-parts n/a (min 47/120): no fig.z() parts: every creature is drawn in screen u/v only (one fixed view per sheet)
TICK limb-split (min 47/120): near/far legs and arms use dim 1-2 on the far part (imp, archer, hound, brute); checked mid-stride frames move1/move3 at 5x
TICK marks-hold (min 47/120): eyes, fangs, pupils are flat parts 1-2 steps off the face patch; face patches added so marks sit on a lit tone, not the core shadow
TICK whole-px (min 47/120): root fixed per cell (rx, ry integers), bob in whole px; export prints per-frame x extents: body columns stable across move frames
TICK floor n/a (min 47/120): no contact shadow on purpose: transparent sprites keyed by depth; the game draws its own shadow if any

## round 05 · min 49/120 · vs the spec · shots\rounds\r05\sheet.png
- r05.1 the lit figure check returns the same imp/archer numbers on a black sky and on the new wine backdrop (imp 0.11 vs 0.12, archer bg 0.20 on a #2a0f1c ground): its numbers do not match the frame's pixels -> judged by eye on contact.png and a 2x game-scale preview on wine
- r05.2 frames felt stiff -> secondary motion: imp tail tip, archer cape hem, brute loincloth, hound flame tongues lag the stride
- r05.3 backdrop: the sheet now renders on the game's dark wine (Z.WALL), export keys that depth out, alpha stays 0/255

## round 06 · min 52/120 · vs the spec · shots\rounds\r06\sheet.png
- r06.1 56/56 figures flag the edge against the new wine backdrop: the #14090e outline is within 0.05 luma of #2a0f1c -> bible outline kept, read by interior colour
- r06.2 imp lit-figure numbers unchanged across backgrounds earlier -> resolved: the median includes its dark wings, tail and outline
- r06.3 no other change this round

## round 07 · min 55/120 · vs the spec · shots\rounds\r07\sheet.png
- r07.1 eye turret floated on a tripod of roots -> a fleshy mound at the stalk's foot
- r07.2 selout tested for the dark-wine edge check -> dropped, the bible's dark outline wins; silhouettes read by their interior colours
- r07.3 figure check: 56/56 flag outline-vs-wine edge (#14090e on #2a0f1c) -> by design of the bible's outline; noted for the handover

## round 08 · min 59/120 · vs the spec · shots\rounds\r08\sheet.png
- r08.1 hound read dark on wine -> CHAR mid step 4 on hide, head and near legs
- r08.2 archer had an isolated outline px off the cowl tip in every frame -> cowl point pulled in; 0 isolated px left in all 16 strips
- r08.3 fletching was 1 px lines -> one small capsule on the quiver

## round 09 · min 74/120 · vs the spec · shots\rounds\r09\sheet.png
- r09.1 no change since round 8: strips, contact and 2x wine preview re-read
- r09.2 open: lit figure edge check vs the bible's dark outline
- r09.3 open: lone-px by 4-neighbour count (outline diagonals)

HANDOVER (min 197/120, 164 %)
