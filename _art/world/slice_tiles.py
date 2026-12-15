"""Cut a Gemini tile atlas (prompt: _art/GEMINI_BACKGROUNDS.md section 4, layout: _art/GEMINI_tiles_layout.png) into tiles_1..3.png (16 tiles of OUT x OUT each).

Atlas, left to right: theme 1 (ash), 2 (palace), 3 (rift). Per theme, on #00ff00:
  a solid 4x3 chunk of ground, tiles touching:   TL  T   T'  TR      -> 2 1 15 3
                                                L   F   F'  R       -> 4 0 13 5
                                                BL  B   F'' BR      -> 7 6 14 8
  below it, a 3-tile platform (L M R -> 10 9 11) and, apart from it, one spike tile (12).
Each piece is found by its bounding box, so Gemini may drift; the chunk's width sets the art-pixel size.

usage: python slice_tiles.py <atlas.png> [--colors 12]     python slice_tiles.py --test
"""
import argparse
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Resources/Art"
CHUNK = [[2, 1, 15, 3], [4, 0, 13, 5], [7, 6, 14, 8]]
T = 16    # one tile in the layout, in layout art px (the game's tile is 16 world units)
OUT = 32  # one tile in the shipped sheet: twice the world grid, drawn at half scale (Rooms.Draw, sheets_world.txt)


def key(a):
    """Foreground mask. Green-leaning pixels count as background too: Gemini's soft edges blend the key into the art."""
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    return ~((g > 150) & (r < 120) & (b < 120)) & ~((g > r + 24) & (g > b + 24))


def grid(a, fg, x0, y0, x1, y1, w, h):
    """Sample the centre of each art pixel of the box onto a w x h grid (no blending)."""
    ys = (y0 + (np.arange(h) + .5) * (y1 - y0) / h).astype(int)
    xs = (x0 + (np.arange(w) + .5) * (x1 - x0) / w).astype(int)
    out = np.zeros((h, w, 4), np.uint8)
    out[..., :3] = a[ys][:, xs, :3]; out[..., 3] = fg[ys][:, xs] * 255
    return out


def cut(atlas):
    a = np.asarray(atlas.convert("RGB")); fg = key(a)
    fg[int(a.shape[0] * .85):, int(a.shape[1] * .9):] = False  # Gemini's corner watermark; the layout keeps this corner empty
    lab, _ = ndimage.label(ndimage.binary_closing(fg, iterations=2))
    boxes = [(s[1].start, s[0].start, s[1].stop, s[0].stop) for s in ndimage.find_objects(lab)]
    boxes = [b for b in boxes if (b[2] - b[0]) * (b[3] - b[1]) > a.shape[0] * a.shape[1] / 4000]
    chunks = sorted(sorted(boxes, key=lambda b: (b[2] - b[0]) * (b[3] - b[1]))[-3:])  # the 3 biggest: one per theme
    assert len(chunks) == 3, f"want 3 ground chunks, found {len(chunks)}"
    sheets = []
    for x0, y0, x1, y1 in chunks:
        px = (x1 - x0) / (4 * OUT)  # atlas pixels per shipped tile pixel
        tiles = [None] * 16
        # the grid hangs from the chunk's top edge: roots, arches or rubble Gemini adds below the 3 rows are dropped
        g = grid(a, fg, x0, y0, x1, min(y1, y0 + 3 * OUT * px), 4 * OUT, 3 * OUT)
        for r, row in enumerate(CHUNK):
            for c, i in enumerate(row): tiles[i] = g[r * OUT:(r + 1) * OUT, c * OUT:(c + 1) * OUT]
        below = sorted(b for b in boxes if b[1] >= y1 - px and b[0] < x1 + 2 * px * OUT and b[2] > x0 - px * OUT and b not in chunks)
        assert len(below) >= 2, f"theme at x={x0}: want a platform and spikes below the chunk, found {len(below)} pieces"
        plat = max(below, key=lambda b: b[2] - b[0]); spike = next(b for b in below if b != plat)
        ph = max(1, round((plat[3] - plat[1]) / px)); assert ph <= OUT, f"platform {ph} px tall"
        pg = grid(a, fg, *plat, 3 * OUT, ph)
        for c, i in enumerate((10, 9, 11)):  # platforms hang from the top of their cell
            tiles[i] = np.zeros((OUT, OUT, 4), np.uint8); tiles[i][:ph] = pg[:, c * OUT:(c + 1) * OUT]
        sw = min(OUT, max(1, round((spike[2] - spike[0]) / px))); sh = min(OUT, max(1, round((spike[3] - spike[1]) / px)))
        tiles[12] = np.zeros((OUT, OUT, 4), np.uint8)  # spikes stand on the bottom of their cell
        tiles[12][OUT - sh:, (OUT - sw) // 2:(OUT - sw) // 2 + sw] = grid(a, fg, *spike, sw, sh)
        sheets.append(Image.fromarray(np.concatenate(tiles, axis=1)))
    return sheets


def limit(sheet, colors):
    """Cap the colours. The palette comes from opaque pixels only, so the key green under transparent ones never enters it."""
    a = np.asarray(sheet.convert("RGBA")); op = a[..., 3] > 0
    pal = Image.fromarray(a[op][None, :, :3]).quantize(colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    rgb = np.asarray(sheet.convert("RGB").quantize(palette=pal, dither=Image.Dither.NONE).convert("RGB")).copy()
    rgb[~op] = 0
    return Image.fromarray(np.dstack([rgb, op * np.uint8(255)]))


def test():
    """Lay today's tiles out as an atlas, blow it up 10x like Gemini would, and cut it back: must match exactly."""
    W, H = 256, 144
    at = np.zeros((H, W, 3), np.uint8); at[:] = (0, 255, 0)
    # the old 16 px tiles (a fixed copy) stand in for Gemini's art; the cut comes back at OUT px, so compare them blown up
    src = [np.asarray(Image.open(ROOT / "_art/world/test_tiles16" / f"tiles_{t}.png").convert("RGBA")) for t in (1, 2, 3)]
    for t, s in enumerate(src):
        tile = lambda i: s[:, i * T:(i + 1) * T]
        x = 16 + t * 80
        for r, row in enumerate(CHUNK):
            for c, i in enumerate(row):
                m = tile(i)[..., 3] > 127; at[24 + r * T:24 + (r + 1) * T, x + c * T:x + (c + 1) * T][m] = tile(i)[..., :3][m]
        for c, i in enumerate((10, 9, 11)):
            m = tile(i)[..., 3] > 127; at[88:104, x + c * T:x + (c + 1) * T][m] = tile(i)[..., :3][m]
        m = tile(12)[..., 3] > 127; at[88:104, x + 52:x + 52 + T][m] = tile(12)[..., :3][m]  # as in _art/GEMINI_tiles_layout.png
    big = Image.fromarray(at).resize((W * 10, H * 10), Image.NEAREST)
    k = OUT // T
    for t, (got, want) in enumerate(zip(cut(big), src)):
        g, w = np.asarray(got), want.repeat(k, 0).repeat(k, 1)
        w[w[..., 3] <= 127] = 0; g = g.copy(); g[g[..., 3] == 0] = 0; w[..., 3] = (w[..., 3] > 127) * 255
        # spikes and platforms are re-centred by their bounding box, so compare the solid 12 exactly and the rest by coverage
        solid = [0, 1, 2, 3, 4, 5, 6, 7, 8, 13, 14, 15]
        for i in solid:
            assert (g[:, i * OUT:(i + 1) * OUT] == w[:, i * OUT:(i + 1) * OUT]).all(), f"theme {t + 1} tile {i} differs"
        for i in (9, 10, 11, 12):
            assert (g[:, i * OUT:(i + 1) * OUT, 3] > 0).sum() == (w[:, i * OUT:(i + 1) * OUT, 3] > 0).sum(), f"theme {t + 1} tile {i} coverage differs"
    print("OK: atlas round trip matches tiles_1..3")


def layout():
    """The guide image the user attaches in Gemini: grey boxes where each piece goes, 256x144 art px shown 10x."""
    from PIL import ImageDraw
    im = Image.new("RGB", (256, 144), (0, 255, 0)); d = ImageDraw.Draw(im)
    for t in range(3):
        x = 16 + t * 80
        for r in range(3):
            for c in range(4):
                v = (120, 110, 115) if (r + c) % 2 == 0 else (95, 88, 92)
                d.rectangle([x + c * T, 24 + r * T, x + c * T + T - 1, 24 + r * T + T - 1], fill=tuple(u + 40 for u in v) if r == 0 else v)
        for c in range(3):
            d.rectangle([x + c * T, 88, x + c * T + T - 1, 93], fill=(150, 140, 145) if c % 2 == 0 else (125, 116, 120))
        d.polygon([(x + 52, 103), (x + 56, 90), (x + 60, 103), (x + 64, 90), (x + 67, 103)], fill=(170, 160, 165))
    im.resize((2560, 1440), Image.NEAREST).save(ROOT / "_art/GEMINI_tiles_layout.png")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("atlas", nargs="?", type=Path); ap.add_argument("--colors", type=int, default=12)
    ap.add_argument("--out", type=Path, default=ART, help="folder for tiles_1..3.png (default: the game's art folder)")
    ap.add_argument("--test", action="store_true"); ap.add_argument("--layout", action="store_true")
    a = ap.parse_args()
    if a.layout: layout(); print("_art/GEMINI_tiles_layout.png")
    elif a.test: test()
    else:
        for t, sheet in enumerate(cut(Image.open(a.atlas)), 1):
            limit(sheet, a.colors).save(a.out / f"tiles_{t}.png"); print(f"tiles_{t}.png: 16 x {OUT}x{OUT}")
