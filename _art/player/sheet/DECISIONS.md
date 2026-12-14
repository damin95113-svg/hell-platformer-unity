# Decisions

- **Deliverable:** character — game sprite strips (PNG, transparent, 1 art px = 1 px) for the Unity platformer:
  player_idle x4, player_run x6, player_jump x2, player_dash x2, player_hurt x1, player_dead x4, player_throw x2 (32x32),
  npc_broker x2 (32x40), npc_orobas x2 (40x48). Files to Assets/Resources/Art + sheets_player.txt + _art/player/contact.png.
- **Budget:** 75 min (the coordinator's).
- **Frame:** 448x152: three rows of cells at exact px (rows of 32, 32, 48 px), gaps of 4 px; the smallest thing that
  must read is the face under the hat brim (eye 1x2 px behind a 3x2 pink lens) on a 24 px body. Output scale 1; locked camera, side view, facing right.
- **Input:** protagonist_sheet.png (the user's design): authority for the parts and colours (witch hat with bent tip and
  crescent charm, pink/black split bob, pink glasses, dark poncho with pink checker lining, cards, chunky boots); its
  painted light, proportions (re-staged chunky: head+hat over half the height) and fine detail (stitches, chain links,
  stars, belt pouch) are dropped. CONTRACT.md: authority for cells, counts, palette, outline, key from top-left.
- **Palette:** DARK (hat, poncho, boots) 14090e 2a0f1c 4a1c34 6e2c4c 94486a; PINK (accent, only on her) 7a1846 c02868
  ff3d8a ff9cc2 ffd0e2; SKIN 6e3040 b06468 e8a898 ffd8c8; HAIR black-violet; SILVER (charm, band); broker ROBE ash brown;
  Orobas COAT ember brown, VEST crimson, LAMP gold. Backdrop: wine 2a0f1c (keyed out by depth). < 64 colours.
- **Sound:** none.
- **Anchor:** none
- **Views:** one: the side view facing right, for every cell (a game strip, not a turnaround).
- **Cells:** row 1: idle 1-4, run 1-6, jump 1-2; row 2: dash 1-2, hurt, dead 1-4, throw 1-2; row 3: broker 1-2, orobas 1-2.
  Player body 24 px to the hat crown (tip to 27), broker 34 px, Orobas 44 px. Root at the cell's bottom-centre.
- **Parts:** createFigure by hand, back to front: poncho lining (pink checker), far boot/leg, near boot/leg, poncho,
  black back hair, head, pink fringe, lens + eye, brim (pink underside), crown with bent tip, band, charm, near arm, hand, card fan.
- **Loops:** idle 4 frames (breath 1 px held, charm and cards lag); run 6 frames (contact, down, pass per side;
  stride 10 px, bob 1 px, poncho and hat tip lag); jump rise/fall; dash 2; hurt 1; dead 4 (stagger, fall, down, settled); throw 2 (wind-up, flick).
- **Out of scope:** front/back views, no copied sprite; no laces, stitches, chain links; no blink in idle (2 fps).
