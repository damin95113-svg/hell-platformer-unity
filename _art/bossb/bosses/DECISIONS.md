# Decisions

- **Deliverable:** character — 5 boss sheets for a side-scrolling game (Unity), PNG strips keyed by depth.
- **Budget:** 90 min (task: `--budget 90`).
- **Frame:** 400x500 page, 4 cols x 5 rows of 100x100 work cells; each figure is cropped in post to its game cell
  (64x64 for stolas/barbatos/gremory/belial, 80x80 for angel), feet on the cell's bottom row, centred in x. 1 art px = 1 px.
  The smallest thing that must read: a dangling relic trinket, 2x2 px plus a 1 px chain (3 % of the 64 cell).
- **Input:** words only (task brief + CONTRACT art bible). Authority: palette, key top-left, 1 px #14090e outline, cute storybook tone.
- **Palette:** bible colours as ramp anchors. WINE 14090e 2a0f1c 3b1220 5a1828 7a1830 · CRIM 2a0f1c 7a1830 c0303a e8643c ·
  EMBER c0303a e8643c f4c15a ffe9a8 · NIGHT (plumage, wings) 0e0710 1e1028 34203e 4e3058 6a4878 · HEAVEN (relics, halo)
  8a6a3a c89a48 f4c15a ffe9a8 ffffff · CYAN 2a5a7a 5aa8cc 9be7ff ffffff · TAN (camel) 4a2418 7a3e24 b06838 d89a58 f4c88a ·
  SKIN 5a2a30 a0606a d8a0a0 f4d8c8 · PALE (angel skin) 3a3a58 7a80a4 c8d0e4 f4f6ff · WOOD 2a1410 4a2418 6e3a22 945430.
  Accent: heaven white-gold-cyan only on relics, halos and the angel's light; hot pink never used (protagonist only).
- **Sound:** none.
- **Anchor:** none
- **Views:** side view facing right only (a game sheet), 3/4 turned bodies (turn 0.85) so faces show both features.
- **Cells:** row per boss: idle0, idle1 (breath: body 1 px down, sy 0.97), atk0 wind-up (big readable telegraph pose:
  raise/draw back, relic glow up), atk1 strike (thrust forward). Bosses ~56-60 px tall/wide in 64; angel ~76 in 80.
- **Parts:** createFigure per boss, parts back to front; dangling trinkets are flat heaven parts on 1 px chains.
  stolas: egg owl body + head mass, wings, crown, star charms. barbatos: big-hood hunter, antler hat, bow, quiver.
  gremory: camel (body, hump, legs, neck/head) + duchess (gown, big hair, tiara), heart fan. belial: chariot
  (car, wheel, flames) + king (huge crown, cape, one white + one dark wing, sceptre). angel: dark wings fill the cell,
  slim robe, pale long hair, cracked halo, glowing hand.
- **Loops:** idle 2 frames at 2 fps (1 px breath); atk 2 frames held by code (wind-up 0.6-0.9 s, strike).
- **Out of scope:** run/hurt/death frames, other views, bossa's five bosses.
