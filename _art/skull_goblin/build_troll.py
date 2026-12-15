# Skull goblin phase 2 ("Meganar", the armoured troll): supplied drawings -> game strips on the drawings' pixel grid.
# The drawn grid makes the standing troll about 120 pixels tall; the game wants it in an 80x80 cell, so each sheet is read on a
# grid STAND times coarser (about 1.5 drawn pixels per game pixel), cell by cell: each cell keeps its dominant colour, always one
# of the drawing's own pixels, and the black outline wins a cell it fills a third of, so lines stay unbroken.
# (No palette reduction, no colour correction.)
# src/evolve.png     6 frames: skull goblin -> green muscle -> armoured troll      -> goblin_evolve
# src/troll_idle.png one still on grey paper, sparkle watermark bottom right       -> troll_idle
# src/troll_walk.png 6 frames walk loop                                            -> troll_walk
# src/troll_atk.png  6 frames: crouch, leap, fists up, dive, impact, stand         -> troll_atk
# Each frame keeps its sideways place from the artist's sixth of the sheet (so the walk does not jitter); per sheet, the body's
# centre goes to the cell centre, and every frame's lowest foot sits on the cell's bottom row (the game's feet), none floating. Drawings face RIGHT.
# Run: python build_troll.py   (pillow, numpy, scipy). Prints the cell sizes for sheets_minions.txt; writes contact_troll.png here.
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build import dominant, OUT, HERE

STAND = 79  # the standing troll's height in game pixels (an 80x80 cell)
# sheet: (file, frames, drawn pixel pitch per frame, the standing troll's height in drawn pixels)
SHEETS = {
    "goblin_evolve": ("evolve.png", 6, [14.2, 6.83, 6.83, 6.83, 6.83, 6.83], 137),  # frame 0, the goblin, stays on its own grid
    "troll_idle": ("troll_idle.png", 1, [16.0], 118),
    "troll_walk": ("troll_walk.png", 6, [6.82] * 6, 121),
    "troll_atk": ("troll_atk.png", 6, [5.45] * 6, 120),
}
INNER = .3  # the cell's colour is read from its middle, away from the upscaler's blurred edges


def mask(name):
    rgb = np.array(Image.open(os.path.join(HERE, "src", name)).convert("RGB")).astype(np.int32)
    mn, mx = rgb.min(2), rgb.max(2)
    if name == "troll_idle.png":
        # grey paper with a mottled texture: paper-like pixels connected to the border; the black outline stops the fill
        paper = (mx - mn < 26) & (mn > 105) & (rgb[..., 0] >= rgb[..., 1] - 2)  # warm grey; the troll's pale skin is greener
        lab, _ = ndimage.label(paper)
        edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
        sizes = ndimage.sum(paper, lab, range(1, lab.max() + 1))
        bg = np.isin(lab, edge[edge > 0]) | np.isin(lab, 1 + np.nonzero(sizes > 6000)[0])  # also paper shut in between arm and body
    else:
        bg = (mn > 200) & (mx - mn < 40)
    return rgb, ndimage.binary_opening(~bg, iterations=2)


def body(fg):
    """The figure in a slice of the sheet: its largest piece and whatever sits close to it; specks, debris, watermark go."""
    lab, k = ndimage.label(fg)
    sizes = ndimage.sum(fg, lab, range(1, k + 1))
    return np.isin(lab, 1 + np.nonzero(sizes >= sizes.max() * .02)[0])


def phase(sig, p):
    """Where the grid lines fall: the phase of the colour-change signal at the pitch."""
    s = sig - sig.mean(); x = np.arange(len(s))
    z = (s * np.exp(2j * np.pi * x / p)).sum()
    return (np.angle(z) / (2 * np.pi) * p + 1) % p  # a change between x and x+1 is a line at x+1


def grid(rgb, m, p, x0):
    """Reads one frame cell by cell. Returns the frame and its top-left in grid cells of the sheet slice."""
    r = rgb[:, x0:x0 + m.shape[1]].astype(float)
    bx = phase(np.abs(np.diff(r, axis=1)).sum(2).sum(0), p); by = phase(np.abs(np.diff(r, axis=0)).sum(2).sum(1), p)
    ys, xs = np.nonzero(m)
    k0, k1 = int((xs.min() - bx) // p), int((xs.max() - bx) // p) + 1
    j0, j1 = int((ys.min() - by) // p), int((ys.max() - by) // p) + 1
    out = np.zeros((j1 - j0, k1 - k0, 4), np.uint8)
    for j in range(j0, j1):
        a, b = by + j * p, by + (j + 1) * p
        ia, ib = int(round(a + INNER * p)), int(round(b - INNER * p))
        fa, fb = int(round(a)), int(round(b))
        for k in range(k0, k1):
            c, d = bx + k * p, bx + (k + 1) * p
            ic, idd = int(round(c + INNER * p)), int(round(d - INNER * p))
            fc, fd = int(round(c)), int(round(d))
            if fa < 0 or fc < 0 or fb > m.shape[0] or fd > m.shape[1]: continue
            if m[fa:fb, fc:fd].mean() < .5: continue
            full = r[fa:fb, fc:fd][m[fa:fb, fc:fd]]
            dark = full.max(1) < 60
            if dark.mean() > .33: px = full[dark]  # the outline keeps its line
            else:
                mi = m[ia:ib, ic:idd]
                px = r[ia:ib, ic:idd][mi] if mi.any() else full
            out[j - j0, k - k0, :3] = dominant(px.astype(np.int32)); out[j - j0, k - k0, 3] = 255
    # the frame's place in the slice, in grid cells, so frames line up as the artist placed them
    return out, (k0 + bx / p, j0 + by / p)


def main():
    strips = {}
    for name, (file, n, pitches, stand) in SHEETS.items():
        k = stand / STAND
        pitches = [p if (name == "goblin_evolve" and i == 0) else p * k for i, p in enumerate(pitches)]
        rgb, fg = mask(file)
        W = fg.shape[1]; frames = []
        for i in range(n):
            x0, x1 = int(round(i * W / n)), int(round((i + 1) * W / n))
            m = body(fg[:, x0:x1])
            frames.append(grid(rgb, m, pitches[i], x0))
        # one cell for the sheet: frames placed by their position in the slice; body centre (median of mass centres) in the middle
        # every frame stands on the cell bottom: its lowest drawn pixel (the planted foot) on the last row, empty rows trimmed
        trimmed = []
        for (f, (ox, oy)) in frames:
            rows = np.nonzero(f[..., 3].any(1))[0]
            trimmed.append((f[rows.min():rows.max() + 1], (ox, oy + rows.min())))
        frames = trimmed
        boxes = []
        for (f, (ox, oy)) in frames:
            X, Y = int(round(ox)), int(round(oy)); boxes.append((X, Y, X + f.shape[1], Y + f.shape[0]))
        # the evolve frames change size: each is centred on its own mass and stands on the cell bottom instead
        own = name == "goblin_evolve"
        cxs = []
        for (f, _), (X, Y, X1, Y1) in zip(frames, boxes):
            xs = np.nonzero(f[..., 3])[1]; cxs.append(X + xs.mean())
        cx = float(np.median(cxs)); bottom = max(b[3] for b in boxes)
        half = max(max(cx - b[0], b[2] - cx) if not own else max(c - b[0], b[2] - c) for b, c in zip(boxes, cxs))
        cw = int(np.ceil(half)) * 2 + 2
        ch = max(b[3] - b[1] for b in boxes)
        cells = []
        for (f, _), (X, Y, X1, Y1), c in zip(frames, boxes, cxs):
            out = np.zeros((ch, cw, 4), np.uint8)
            left = int(round(cw / 2 - ((c if own else cx) - X))); top = ch - (Y1 - Y)
            out[top:top + f.shape[0], left:left + f.shape[1]] = f
            cells.append(out)
        strips[name] = cells
        Image.fromarray(np.concatenate(cells, 1)).save(os.path.join(OUT, name + ".png"))
        used = {tuple(p[:3]) for f in cells for p in f.reshape(-1, 4) if p[3]}
        src = set(map(tuple, rgb[fg].reshape(-1, 3)))
        print(f"{name} {cw} {ch}  frames {n}, colours {len(used)}, all from the drawing: {used <= src}")
    H = max(c[0].shape[0] for c in strips.values()); rows = []
    W = max(sum(c.shape[1] for c in v) for v in strips.values())
    for v in strips.values():
        s = np.concatenate(v, 1); s = np.pad(s, ((H - s.shape[0], 0), (0, W - s.shape[1]), (0, 0)))
        bg = np.zeros_like(s); bg[...] = (40, 14, 26, 255); a = s[..., 3:4] / 255
        c = (s * a + bg * (1 - a)).astype(np.uint8); c[..., 3] = 255; rows.append(c)
    c = np.concatenate(rows, 0)
    Image.fromarray(c).resize((c.shape[1] * 2, c.shape[0] * 2), Image.NEAREST).save(os.path.join(HERE, "contact_troll.png"))


if __name__ == "__main__":
    main()
