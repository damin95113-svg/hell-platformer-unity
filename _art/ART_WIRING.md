# After Gemini — wiring notes (for Codex / Claude; not part of any prompt)

## Creatures

- The model will not keep the exact grid or palette by itself. The hard guarantee comes from wiring: block downscale to the cell, then quantize to the tier palette (8 colours, 12 for behemoth).
- One atlas covers ghoul, cultist, ram, behemoth (spitter is done). Prompt: `_art/GEMINI_CREATURES.md`; the guide image the user attaches is `_art/GEMINI_creatures_layout.png`.
- `python _art/minions_new/snap_atlas.py atlas _art/inbox/creatures/atlas.png` cuts the rows by y-clustering (needs 4 rows x 7 frames), joins projectiles, and writes `Assets/Resources/Art/<kind>_move.png` / `<kind>_atk.png` (32x32 cells, behemoth 64x64). The scale is the atlas width / 512, shrunk only if a frame is bigger than its cell.
- `python _art/minions_new/snap_atlas.py --layout` redraws the guide image; `--test` must print two OK lines (writes nothing to Assets).
- Single sheet fallback: `python _art/minions_new/snap.py <kind> <sheet.png> --fill 28`.
- `Assets/Resources/Art/sheets_minions.txt`: set the 4 kinds' cell sizes (32, behemoth 64).
- `Enemies.cs` `K` bodies that no longer fit the art: cultist `12 x 28` -> about `12 x 22`, ram `28 x 26` -> about `26 x 18`. Check the others against the wired art.
- Then `python _art/minions_new/wire.py ghoul cultist ram behemoth --sheet-dir _art/inbox/creatures` if the old wire path is still wanted; otherwise snap_atlas output is already in Assets.

## Backgrounds

- Check each plate: the calm middle band (30-75% of the height) and a dark base matter more than detail.
- Not covered: the fallback `bg_n_0..2` (seen only while WebGL loads the plates) and `title.png`.
- Plates: `python _art/world/snap_plate.py <name> _art/inbox/backgrounds/<name>.png` (512x288, 16 colours; DepthScenery draws them with point filtering).
- Tile atlas: `python _art/world/slice_tiles.py _art/inbox/backgrounds/tiles_atlas.png` writes `tiles_1..3.png` at 32 px per tile (manifest `tiles_n 32 32 x2`: 2 texels per world unit, drawn at half size; colours capped at 12 per theme, palette from opaque pixels only; the grid hangs from the chunk top). `--test` must print OK. It ignores Gemini's bottom-right watermark by itself.

## Props

- World props (door, chest, coffer, brazier, chandelier, circle, dtable, dev_*, altar, statue, stall, colossus) are redrawn at 2x texels. Prompt: `_art/GEMINI_PROPS.md` (two atlases in one chat); the guide images the user attaches are `_art/GEMINI_props_a_layout.png` (canvas 1344x756, zoom 2) and `_art/GEMINI_props_b_layout.png` (canvas 1792x1008, zoom 1.5).
- `python _art/props/slice_props.py cut a _art/inbox/props_a.png` and `cut b _art/inbox/props_b.png` write `Assets/Resources/Art/<name>.png` (cell 2W x 2H, 16 colours per sheet, 1-px outline; the chandelier is anchored to the cell top) and rewrite only that prop's line in `sheets_items.txt` / `sheets_devices.txt` to `name 2W 2H [c] x2`. The engine must draw `x2` sheets at half size.
- `--layout` redraws both guides; `--test` must print OK (writes nothing to Assets).
