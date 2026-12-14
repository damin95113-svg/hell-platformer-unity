# Decisions

- **Deliverable:** character — 5 boss sheets (bael, paimon, asmodeus, astaroth, amon), each idle x2 + atk x2 (wind-up, strike), 64x64 cells, delivered as 10 transparent strips.
- **Budget:** 90 min (task brief).
- **Frame:** 256x320 = 4 columns (idle0, idle1, wind-up, strike) x 5 rows (one boss per row), 64x64 cells, 1x. Smallest thing that must read: a relic charm 3x3 px, an eye 2x2. Profile facing right, feet on the cell's bottom row, centred in x.
- **Input:** words only (CONTRACT.md art bible + asset table). Authority: subject, palette, light direction, outline rule.
- **Palette:** bible ramps only: wine/black-violet (#14090e #2a0f1c #3b1220), crimson/ember (#7a1830 #c0303a #e8643c), lamp (#f4c15a #ffe9a8); heaven trinkets white-gold-cyan (#ffffff #ffe9a8 #9be7ff). Extra derived ramps for materials: plum (toad, dragons), ash (cat, wolf), skin (storybook faces), sand (camel), bone (horns). No hot pink.
- **Anchor:** none
- **Views:** side view facing right (3/4-ish faces with both eyes where the head turns to camera), one view per boss.
- **Cells:** 4 x 5 of 64x64; figures 52-62 px tall, filling most of the cell.
- **Parts:** createFigure per boss, hand-built masses (ellipses, capsules, polys), outline #14090e; relic trinkets (chain 1 px gold + 3x3..3x4 charm: ring, bell, feather, star, drop) drawn on top in the same root, emissive-ish so heaven light pops.
- **Loops:** idle = 2 held frames (breath: body +1 px, trinkets swing 1 px); atk = wind-up (lean back, squash, weapon drawn back) then strike (lunge, weapon/breath fully out).
- **Out of scope:** walk cycles, other views, the other five bosses (bossb).
