# Decisions

- **Deliverable:** still — 9 parallax layers (bg_n_0..2, 480x270), 3 tile strips (16x16 x16), title (480x270); PNG only.
- **Budget:** 180 min (coordinator raised it from 120 for the high-quality hell direction).
- **Frame:** bg mode 960x270, content periodic every 480 px, crop x 240..720 (the crop's left column is followed by frame col 720: byte-equal = seamless). Tile atlas and title 480x270. 1x, scale 1. Camera locked.
- **Input:** words only (contract art bible + coordinator update). Authority: themes, palette hexes, key from the top-left, play plane most readable.
- **Planes:** sky z1 (painted bands, unlit) | far z.92 (haze ~58 %, hazy values, emitters: glass, crack, embers) | mid z.80 (silhouette masses, lighter darks than near) | near z.68 (lower third, darkest bg) | play z.42 tiles (brightest tops: ash, stone moulding, gold trim). The lightest light: the heaven crack (T3, title); the darkest dark: near plane / tile joints.
- **Shapes:** T1 floating obsidian islands, ash crusts, ruined shrine arch + columns, horizon cathedral, near spires. T2 vault bays (160), rose window (r46) + triple lancets, clustered piers with pointed arches, demon statues, censers, candle banks, pews. T3 sky crack, great altar with obelisks and horns, palace towers, colonnade, banners, balustrade. Recurring: islands, candles, columns (recipes with per-instance variation).
- **Forms:** every mass normals from its own distance to the edge (mass(): rounded bevel, radius 2-6); flat interior faces the viewer; tiles carry explicit bevel normals per block/trim.
- **Materials:** obsidian (facet strata), ash crust, blood stone courses (20x9 far, 16x8 tiles), black marble + gold inlay, iron, wax, wood, stained glass (emissive panes, lead lines).
- **Light:** key azimuth 135 (top-left), elevation 50, warm 0xffc8a0 x1.15; fill wine per theme; soft point lights at the rose/lancets, censers, candle banks, altar, crack (repeated every 480 so the seam matches); bloom on emitters only; no cast shadows on tiles (OCC_CAST, caster 0) so each tile's light is local and the cells tile.
- **Motion:** none: still.
- **Palette:** wine, crimson, ember, ash, obsidian (+ stone/wood/iron/glass in T2, marble/gold in T3), heaven, pink (title figure only), plus mixRamps of the theme's materials under the key. ≤ 256.
- **Anchor:** none
- **Regions to check:** tile tops vs bg (tops brighter), rose window, altar, crack, island crusts, candle banks.
- **Out of scope:** animation; parallax motion; any copy of existing games.
