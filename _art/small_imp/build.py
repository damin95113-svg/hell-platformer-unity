# Small imp: supplied sheets (white background, upscaled pixel art) -> game strips in Assets/Resources/Art.
# 1) near-white -> transparent, 2) split frames by blobs, 3) area-downsample on the sheet's own pixel grid times SCALE
#    with a shared palette (mode per block), 4) align every frame on the body (centroid of the red skin) and the feet,
#    then a 1 px outline, 5) write smallimp_move / _hit / _atk strips of equal cells + a 4x contact sheet.
# Run: python build.py   (needs pillow, numpy, scipy)
import os
import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Resources", "Art")
# sheet: (file, frames, source pixel size of the drawing). SCALE > 1 makes the imp smaller than the drawing's own grid.
SHEETS = {"smallimp_move": ("run.png", 6, 14.6), "smallimp_hit": ("hit.png", 2, 29.0), "smallimp_atk": ("atk.png", 4, 21.0)}
SCALE = 1.4
CELL_W, CELL_H = 44, 36
OUTLINE = (20, 9, 14, 255)  # art bible: 1 px dark wine outline, put back after the downsample thinned the drawn one


def load(name):
    rgb = np.array(Image.open(os.path.join(HERE, "src", name)).convert("RGB")).astype(np.int32)
    mn, mx = rgb.min(axis=2), rgb.max(axis=2)
    bg = (mn > 200) & (mx - mn < 40)          # paper white and its JPEG-ish fringe
    grey = (mx - mn < 28) & (mn > 110)        # stray grey marks (a corner glyph on the attack sheet)
    return rgb, ~(bg | grey)


def frames(fg, n):
    lab, _ = ndimage.label(ndimage.binary_dilation(fg, iterations=15))
    objs = [o for o in ndimage.find_objects(lab) if (o[0].stop - o[0].start) * (o[1].stop - o[1].start) > 20000]
    objs = sorted(objs, key=lambda o: o[1].start)
    assert len(objs) == n, (len(objs), n)
    xs = [o[1].start for o in objs] + [fg.shape[1]]
    cuts = [0] + [(objs[i][1].stop + objs[i + 1][1].start) // 2 for i in range(n - 1)] + [fg.shape[1]]
    return [(cuts[i], cuts[i + 1]) for i in range(n)]


def palette(samples, k=18, iters=12):
    rng = np.random.default_rng(1)
    c = samples[rng.choice(len(samples), k, replace=False)].astype(float)
    for _ in range(iters):
        d = ((samples[:, None, :] - c[None]) ** 2).sum(-1); a = d.argmin(1)
        for j in range(k):
            m = samples[a == j]
            if len(m): c[j] = m.mean(0)
    return c


def downsample(rgb, fg, s, pal):
    h, w = fg.shape; oh, ow = int(h / s), int(w / s)
    out = np.zeros((oh, ow, 4), np.uint8)
    for y in range(oh):
        y0, y1 = int(y * s), int((y + 1) * s)
        for x in range(ow):
            x0, x1 = int(x * s), int((x + 1) * s)
            m = fg[y0:y1, x0:x1]
            if m.mean() < .42: continue
            px = rgb[y0:y1, x0:x1][m].reshape(-1, 3)
            idx = ((px[:, None, :] - pal[None]) ** 2).sum(-1).argmin(1)
            out[y, x, :3] = pal[np.bincount(idx).argmax()]; out[y, x, 3] = 255
    return out


def skin(img):
    r, g, b, a = [img[..., i].astype(int) for i in range(4)]
    return (a > 0) & (r > 150) & (g < 90) & (b < 90)


def main():
    loaded = {k: load(v[0]) for k, v in SHEETS.items()}
    samples = np.concatenate([rgb[fg][::97] for rgb, fg in loaded.values()])
    pal = palette(samples)
    pal = np.round(pal).clip(0, 255)
    strips = {}
    for key, (file, n, grid) in SHEETS.items():
        rgb, fg = loaded[key]
        cells = []
        for x0, x1 in frames(fg, n):
            img = np.pad(downsample(rgb[:, x0:x1], fg[:, x0:x1], grid * SCALE, pal), ((1, 1), (1, 1), (0, 0)))
            # drop specks of 1-2 px that are not touching the body (dust kept if 3+ px)
            lab, k = ndimage.label(img[..., 3] > 0)
            sizes = ndimage.sum(np.ones_like(lab), lab, range(1, k + 1))
            for i, sz in enumerate(sizes):
                if sz < 3: img[lab == i + 1] = 0
            a = img[..., 3] > 0
            img[ndimage.binary_dilation(a, structure=[[0, 1, 0], [1, 1, 1], [0, 1, 0]]) & ~a] = OUTLINE
            ys, xs = np.nonzero(img[..., 3])
            sk = np.nonzero(skin(img))
            cx = int(round(sk[1].mean())) if len(sk[1]) else int(xs.mean())
            bottom = ys.max()
            cell = np.zeros((CELL_H, CELL_W, 4), np.uint8)
            for y, x in zip(ys, xs):
                cy_, cx_ = CELL_H - 1 - (bottom - y), CELL_W // 2 + (x - cx)
                if 0 <= cy_ < CELL_H and 0 <= cx_ < CELL_W: cell[cy_, cx_] = img[y, x]
                else: print(f"  {key}: clipped px at {cx_},{cy_}")
            print(key, "frame", len(cells), "size", xs.max() - xs.min() + 1, "x", bottom - ys.min() + 1, "body x", cx - xs.min())
            cells.append(cell)
        strip = np.concatenate(cells, axis=1)
        strips[key] = strip
        Image.fromarray(strip, "RGBA").save(os.path.join(OUT, key + ".png"))
    # contact sheet: each strip on dark wine, 4x
    W = max(s.shape[1] for s in strips.values()); H = sum(s.shape[0] + 4 for s in strips.values())
    sheet = np.zeros((H, W, 4), np.uint8); sheet[..., :3] = (42, 15, 28); sheet[..., 3] = 255
    y = 0
    for s in strips.values():
        a = s[..., 3:] / 255.0
        region = sheet[y:y + s.shape[0], :s.shape[1], :3]
        region[:] = (region * (1 - a) + s[..., :3] * a).astype(np.uint8)
        for i in range(0, s.shape[1], CELL_W): sheet[y + s.shape[0] - 1, i:i + CELL_W:2, :3] = (90, 60, 70)
        y += s.shape[0] + 4
    Image.fromarray(sheet).resize((W * 4, H * 4), Image.NEAREST).save(os.path.join(HERE, "contact.png"))


if __name__ == "__main__":
    main()
