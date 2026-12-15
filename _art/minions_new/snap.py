"""Snap a Gemini creature sheet (row 1 = 4 move frames, row 2 = 3 attack frames, facing right, on #00ff00)
to the house tiers: one scale for every frame, the tier's fixed palette, a 1-px outline, feet on the cell's bottom row.
Writes Assets/Resources/Art/<kind>_move.png (x4) and <kind>_atk.png (x3).

usage: python snap.py <kind> <sheet.png> [--fill 28]   (--fill: the widest frame's width in art pixels)
"""
import argparse
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
NORMAL = ["0e0810", "4a0f18", "7a1820", "b8242a", "e04a3a", "a8906c", "e8dcc0", "ff6a1f"]
ELITE = NORMAL + ["2a1218", "ffbe5a", "3b2a2e", "6b5248"]
TIER = {"behemoth": (64, ELITE)}  # everything else: 32 cell, NORMAL palette


def join(big, small):
    """Join each small piece (a projectile or chip, as [x0,y0,x1,y1]) to the big frame box nearest its centre. Mutates big."""
    for s in small:
        cx, cy = (s[0] + s[2]) / 2, (s[1] + s[3]) / 2
        k = min(range(len(big)), key=lambda i: max(big[i][0] - cx, cx - big[i][2], 0) + max(big[i][1] - cy, cy - big[i][3], 0))
        big[k] = [min(big[k][0], s[0]), min(big[k][1], s[1]), max(big[k][2], s[2]), max(big[k][3], s[3])]
    return big


def frames(sheet):
    a = np.asarray(sheet.convert("RGB")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    fg = ~((g > 150) & (r < 120) & (b < 120))
    lab, _ = ndimage.label(ndimage.binary_closing(fg, iterations=6))
    boxes = [s for s in ndimage.find_objects(lab) if (s[0].stop - s[0].start) * (s[1].stop - s[1].start) > 400]
    rects = [[s[1].start, s[0].start, s[1].stop, s[0].stop] for s in boxes]
    area = lambda q: (q[2] - q[0]) * (q[3] - q[1])
    rect = join([q for q in rects if area(q) > 40000], [q for q in rects if area(q) <= 40000])
    mid = a.shape[0] / 2
    rows = [sorted([q for q in rect if (q[1] + q[3]) / 2 < mid]), sorted([q for q in rect if (q[1] + q[3]) / 2 >= mid])]
    assert [len(x) for x in rows] == [4, 3], f"want 4 move + 3 attack frames, found {[len(x) for x in rows]}"
    return a, fg, rows


def render(kind, a, fg, row, scale):
    """Snap one row of frame boxes (rgb array a, foreground mask fg) to the kind's tier: returns the strip image."""
    cell, pal_hex = TIER.get(kind, (32, NORMAL))
    pal = np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in pal_hex])
    strip = Image.new("RGBA", (cell * len(row), cell))
    for i, (x0, y0, x1, y1) in enumerate(row):
        w, h = max(1, round((x1 - x0) * scale)), max(1, round((y1 - y0) * scale))
        assert w <= cell and h <= cell, f"{kind} frame {i}: {w}x{h} does not fit {cell}"
        f = fg[y0:y1, x0:x1]
        pidx = ((a[y0:y1, x0:x1, None, :] - pal[None, None]) ** 2 * [3, 4, 2]).sum(-1).argmin(-1)  # palette index per source pixel
        # each art pixel takes the most common palette colour of its source block, so dark details (mouths, eyes) survive
        ys = np.linspace(0, y1 - y0, h + 1).astype(int); xs = np.linspace(0, x1 - x0, w + 1).astype(int)
        op = np.zeros((h, w), bool); idx = np.zeros((h, w), int)
        for yy in range(h):
            for xx in range(w):
                blk = f[ys[yy]:max(ys[yy + 1], ys[yy] + 1), xs[xx]:max(xs[xx + 1], xs[xx] + 1)]
                if blk.mean() <= .5: continue
                op[yy, xx] = True
                counts = np.bincount(pidx[ys[yy]:max(ys[yy + 1], ys[yy] + 1), xs[xx]:max(xs[xx + 1], xs[xx] + 1)][blk], minlength=len(pal))
                counts[0] = counts[0] * 3 // 2  # nudge toward the outline colour: thin dark lines are the first to vanish
                idx[yy, xx] = counts.argmax()
        p = np.pad(op, 1)
        edge = op & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
        idx[edge] = 0  # the 1-px outline
        out = np.zeros((h, w, 4), np.uint8)
        out[..., :3] = pal[idx]; out[..., 3] = op * 255
        strip.alpha_composite(Image.fromarray(out), (i * cell + (cell - w) // 2, cell - h))
    used = len({tuple(c) for c in np.asarray(strip).reshape(-1, 4) if c[3]})
    assert used <= len(pal), f"{kind}: {used} colours"
    return strip


def save(kind, state, strip, outdir=ROOT / "Assets/Resources/Art"):
    dst = Path(outdir) / f"{kind}_{state}.png"
    strip.save(dst)
    print(f"{dst.name}: {strip.width // strip.height} x {strip.height}x{strip.height}")


def snap(kind, path, fill):
    a, fg, rows = frames(Image.open(path))
    scale = fill / max(q[2] - q[0] for q in rows[0])  # one scale from the move loop (attacks may carry a projectile)
    for state, row in zip(("move", "atk"), rows):
        save(kind, state, render(kind, a, fg, row, scale))


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("kind"); ap.add_argument("sheet", type=Path); ap.add_argument("--fill", type=int, default=28)
    a = ap.parse_args()
    snap(a.kind, a.sheet, a.fill)
