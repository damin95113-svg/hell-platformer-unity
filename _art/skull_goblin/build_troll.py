# Skull goblin phase 2 ("Meganar", the armoured troll): supplied drawings -> game strips, the same way as build.py
# (dominant colour per block, always one of the drawing's own pixels; no palette reduction or colour correction).
# src/evolve.png     6 frames: skull goblin -> green muscle -> armoured troll      -> goblin_evolve
# src/troll_idle.png one still on grey paper, sparkle watermark bottom right       -> troll_idle
# src/troll_walk.png 6 frames walk loop                                            -> troll_walk
# src/troll_atk.png  6 frames: crouch, leap (fists up) x2, dive, impact, stand     -> troll_atk
# One body size for every troll pose: the standing troll is TROLL_H px tall in all four sheets; the goblin of the
# evolve sheet's first frame then lands on its own drawn pixel grid (14.2 source px per pixel).
# Feet on the cell bottom, the body's centre of mass on the cell centre. Drawings face RIGHT.
# Run: python build_troll.py   (pillow, numpy, scipy). Also writes contact_troll.png here.
import os
import numpy as np
from PIL import Image
from scipy import ndimage
import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build import dominant, OUT, HERE

TROLL_H = 66
# sheet: (file, frames, standing troll height in source px for the scale, cell w, cell h)
SHEETS = {
    "goblin_evolve": ("evolve.png", 6, 941, 56, 72),
    "troll_idle": ("troll_idle.png", 1, None, 72, 72),
    "troll_walk": ("troll_walk.png", 6, 825, 72, 72),
    "troll_atk": ("troll_atk.png", 6, 657, 72, 96),
}
FILL = .45


def mask(name):
    rgb = np.array(Image.open(os.path.join(HERE, "src", name)).convert("RGB")).astype(np.int32)
    mn, mx = rgb.min(2), rgb.max(2)
    if name == "troll_idle.png":
        # grey paper with a mottled texture: paper-like pixels connected to the border; the black outline stops the fill
        paper = (mx - mn < 26) & (mn > 105)
        lab, _ = ndimage.label(paper)
        edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
        bg = np.isin(lab, edge[edge > 0])
    else:
        bg = (mn > 200) & (mx - mn < 40)
    fg = ~bg
    fg = ndimage.binary_opening(fg, iterations=2)  # paper noise and hairlines
    return rgb, fg


def blobs(fg, n):
    lab, _ = ndimage.label(ndimage.binary_dilation(fg, iterations=12))
    objs = sorted([o for o in ndimage.find_objects(lab) if (o[0].stop - o[0].start) * (o[1].stop - o[1].start) > 50000], key=lambda o: -(o[0].stop - o[0].start) * (o[1].stop - o[1].start))[:n]
    objs = sorted(objs, key=lambda o: o[1].start)
    assert len(objs) == n, (len(objs), n)
    out = []
    for o in objs:
        m = np.zeros_like(fg); m[o] = fg[o]
        lab2, k = ndimage.label(m)
        sizes = ndimage.sum(m, lab2, range(1, k + 1))
        keep = np.isin(lab2, 1 + np.nonzero(sizes >= sizes.max() * .02)[0])  # loose specks, debris, motion lines, watermark
        out.append(keep)
    return out


def cell(rgb, m, s, cw, ch):
    ys, xs = np.nonzero(m)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    cx = xs.mean()
    out = np.zeros((ch, cw, 4), np.uint8)
    ox = cw / 2 - (cx - x0) / s; oy = ch - (y1 - y0) / s
    w, h = (x1 - x0) / s, (y1 - y0) / s
    ox = min(max(ox, 0), cw - w); oy = max(oy, 0)
    assert w <= cw + .01 and h <= ch + .01, ("cell too small", w, h, cw, ch)
    for cy in range(ch):
        sy0 = y0 + (cy - oy) * s
        a, b = int(round(sy0)), int(round(sy0 + s)); a, b = max(a, y0), min(b, y1)
        if b <= a: continue
        for cxp in range(cw):
            sx0 = x0 + (cxp - ox) * s
            c, d = int(round(sx0)), int(round(sx0 + s)); c, d = max(c, x0), min(d, x1)
            if d <= c: continue
            mm = m[a:b, c:d]
            if mm.mean() < FILL: continue
            out[cy, cxp, :3] = dominant(rgb[a:b, c:d][mm]); out[cy, cxp, 3] = 255
    c = out[..., :3].astype(int); op = out[..., 3] > 0  # pale fringe on the silhouette edge
    grey = op & (c.max(2) > 150) & (c.max(2) - c.min(2) < 18)
    edge = op & ~ndimage.binary_erosion(op, structure=np.ones((3, 3)))
    out[grey & edge] = 0
    return out


def main():
    strips = {}
    for name, (file, n, stand, cw, ch) in SHEETS.items():
        rgb, fg = mask(file)
        frames = blobs(fg, n)
        if stand is None:  # the still: its own height is the standing height
            ys = np.nonzero(frames[0])[0]; stand = ys.max() + 1 - ys.min()
        s = stand / TROLL_H
        print(name, "source px per pixel", round(s, 2))
        cells = [cell(rgb, m, s, cw, ch) for m in frames]
        strips[name] = cells
        Image.fromarray(np.concatenate(cells, 1)).save(os.path.join(OUT, name + ".png"))
        src = set(map(tuple, rgb[fg].reshape(-1, 3)))
        used = {tuple(p[:3]) for f in cells for p in f.reshape(-1, 4) if p[3]}
        print("  frames", len(cells), "colours", len(used), "all from the drawing:", used <= src)
    W = max(sum(c.shape[1] for c in v) for v in strips.values())
    rows = []
    for v in strips.values():
        s = np.concatenate(v, 1); h = 96
        s = np.pad(s, ((h - s.shape[0], 0), (0, W - s.shape[1]), (0, 0)))
        bg = np.zeros_like(s); bg[...] = (40, 14, 26, 255); a = s[..., 3:4] / 255
        c = (s * a + bg * (1 - a)).astype(np.uint8); c[..., 3] = 255; rows.append(c)
    c = np.concatenate(rows, 0)
    Image.fromarray(c).resize((c.shape[1] * 3, c.shape[0] * 3), Image.NEAREST).save(os.path.join(HERE, "contact_troll.png"))


if __name__ == "__main__":
    main()
