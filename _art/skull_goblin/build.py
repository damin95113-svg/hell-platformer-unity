# Skull goblin: the supplied 40x40 atlas (src/atlas.png: titles, labels, white paper, upscaled pixel art) -> game strips of 40x40 cells.
# 1) paper white -> transparent; title and label text are left out by cutting only the three sprite rows,
# 2) the faint sparkle watermark on the last slam frame is painted over with the body colour around it, loose specks dropped,
# 3) each frame is mapped onto the 40x40 grid: every output pixel takes the dominant colour of its block, and that colour is
#    one of the atlas's own pixels (no palette reduction, no colour correction, no new colours),
# 4) all three rows use one body size (each row is drawn at its own upscale: idle 4.0, run 3.77, slam 5.7 px per art pixel),
#    feet on the cell bottom, skull centred where the frame allows.
# Writes goblin_idle (x1), goblin_run (x6), goblin_slam (x4) to Assets/Resources/Art and contact.png here.
# Run: python build.py   (pillow, numpy, scipy)
import os
import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Resources", "Art")
CELL = 40
# row: (y0, y1, source px per art pixel, frame x ranges)
ROWS = {
    "goblin_idle": (120, 314, 4.0, [(10, 210)]),
    "goblin_run": (352, 542, 3.77, [(0, 200), (200, 390), (390, 576), (576, 760), (760, 952), (952, 1152)]),
    "goblin_slam": (578, 864, 5.7, [(15, 283), (283, 580), (580, 870), (870, 1152)]),
}
WATERMARK = ("goblin_slam", 3, (1000, 712, 1064, 770))  # sheet, frame, box (x0, y0, x1, y1) in atlas pixels
FILL = .45  # a block is opaque when this share of it is drawn


def load():
    rgb = np.array(Image.open(os.path.join(HERE, "src", "atlas.png")).convert("RGB")).astype(np.int32)
    mn, mx = rgb.min(2), rgb.max(2)
    paper = (mn > 200) & (mx - mn < 40)
    return rgb, ~paper


def unmark(rgb, fg, box):
    """The sparkle is a translucent white diamond over the body: pale, washed-out pixels in the box. Each takes the colour
    of the nearest untouched body pixel."""
    x0, y0, x1, y1 = box
    r = rgb[y0:y1, x0:x1]; f = fg[y0:y1, x0:x1]
    mx, mn = r.max(2), r.min(2); sat = (mx - mn) / np.maximum(mx, 1)
    bone = (r[..., 0] > 200) & (r[..., 1] > 180) & (r[..., 2] > 120)
    pale = f & (mx > 70) & ~bone & (sat < .5) & (r[..., 0] < 200)  # tinted brown (b37a60) and grey dots; the lit brown (d3956b) stays
    pale = ndimage.binary_dilation(pale, iterations=1) & f & ~bone
    good = f & ~pale & (mx > 70)
    _, (iy, ix) = ndimage.distance_transform_edt(~good, return_indices=True)
    r[pale] = r[iy[pale], ix[pale]]
    rgb[y0:y1, x0:x1] = r
    return int(pale.sum())


def despeck(fg):
    lab, n = ndimage.label(fg)
    if n == 0: return fg
    sizes = ndimage.sum(fg, lab, range(1, n + 1)); keep = sizes >= max(300, sizes.max() * .02)
    return keep[lab - 1] & (lab > 0)


def dominant(px):
    """The most common colour of a block, as one of its own pixels: bins of 16 levels, the pixel nearest that bin's mean."""
    q = px >> 4; key = (q[:, 0] << 8) | (q[:, 1] << 4) | q[:, 2]
    top = np.bincount(key).argmax(); m = px[key == top]
    return m[((m - m.mean(0)) ** 2).sum(1).argmin()]


def sample(rgb, fg, x0, x1, y0, y1, s, ox, oy):
    """40x40 cell. Output pixel (cx, cy) covers source [x0 + (cx - ox) * s, ...) at scale s; ox, oy place the drawing."""
    out = np.zeros((CELL, CELL, 4), np.uint8)
    for cy in range(CELL):
        sy0 = y0 + (cy - oy) * s; sy1 = sy0 + s
        if sy1 <= y0 or sy0 >= y1: continue
        for cx in range(CELL):
            sx0 = x0 + (cx - ox) * s; sx1 = sx0 + s
            if sx1 <= x0 or sx0 >= x1: continue
            a, b = int(round(sy0)), int(round(sy1)); c, d = int(round(sx0)), int(round(sx1))
            a, c = max(a, y0), max(c, x0); b, d = min(b, y1), min(d, x1)
            if b <= a or d <= c: continue
            m = fg[a:b, c:d]
            if m.mean() < FILL: continue
            out[cy, cx, :3] = dominant(rgb[a:b, c:d][m]); out[cy, cx, 3] = 255
    # paper fringe: pale grey pixels on the silhouette edge (the anti-aliased white around ear tips) go
    c = out[..., :3].astype(int); op = out[..., 3] > 0
    grey = op & (c.max(2) > 90) & (c.max(2) - c.min(2) < 30)
    edge = op & ~ndimage.binary_erosion(op, structure=np.ones((3, 3)))
    out[grey & edge, 3] = 0; out[grey & edge, :3] = 0
    return out


def main():
    rgb, fg = load()
    sheet, i, box = WATERMARK
    print("watermark pixels painted over:", unmark(rgb, fg, box))
    # one body size for all rows: the largest frame, in art pixels, decides how much every row shrinks to fit 40
    info = {}
    for name, (y0, y1, px, frames) in ROWS.items():
        for j, (x0, x1) in enumerate(frames):
            f = despeck(fg[y0:y1, x0:x1])
            ys, xs = np.nonzero(f)
            info[name, j] = (x0 + xs.min(), x0 + xs.max() + 1, y0 + ys.min(), y0 + ys.max() + 1, f)
    k = max(max((b[1] - b[0]) / ROWS[n][2], (b[3] - b[2]) / ROWS[n][2]) for (n, _), b in info.items()) / (CELL - .5)
    print("art pixels per cell pixel:", round(k, 3))
    strips = {}
    for name, (y0, y1, px, frames) in ROWS.items():
        s = px * k; cells = []
        for j, (fx0, fx1) in enumerate(frames):
            x0, x1, ya, yb, f = info[name, j]
            m = np.zeros_like(fg); m[y0:y1, fx0:fx1] = f
            # skull centre (cream bone) is the horizontal anchor, kept inside the cell
            r = rgb[ya:yb, x0:x1]
            bone = m[ya:yb, x0:x1] & (r[..., 0] > 200) & (r[..., 1] > 180) & (r[..., 2] > 120)
            bx = x0 + np.nonzero(bone)[1].mean() if bone.any() else (x0 + x1) / 2
            w = (x1 - x0) / s
            ox = CELL / 2 - (bx - x0) / s
            ox = min(max(ox, 0), CELL - w)
            oy = CELL - (yb - ya) / s
            cells.append(sample(rgb, m, x0, x1, ya, yb, s, ox, oy))
        strips[name] = cells
        Image.fromarray(np.concatenate(cells, 1)).save(os.path.join(OUT, name + ".png"))
        print(name, len(cells), "frames")
    # colours: every one comes from the atlas
    src = set(map(tuple, rgb[fg].reshape(-1, 3)))
    used = {tuple(p[:3]) for c in strips.values() for f in c for p in f.reshape(-1, 4) if p[3]}
    print("colours used:", len(used), "all from the atlas:", used <= src)
    # 4x contact sheet on the game's wine backdrop
    rows = []
    for name in ROWS:
        s = np.concatenate(strips[name] + [np.zeros((CELL, CELL, 4), np.uint8)] * (6 - len(strips[name])), 1)
        bg = np.zeros_like(s); bg[...] = (40, 14, 26, 255); a = s[..., 3:4] / 255
        c = (s * a + bg * (1 - a)).astype(np.uint8); c[..., 3] = 255
        for x in range(CELL, c.shape[1], CELL): c[:, x - 1, :3] = (70, 30, 45)
        rows.append(c)
    c = np.concatenate(rows, 0)
    Image.fromarray(c).resize((c.shape[1] * 4, c.shape[0] * 4), Image.NEAREST).save(os.path.join(HERE, "contact.png"))


if __name__ == "__main__":
    main()
