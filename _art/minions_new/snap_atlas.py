"""One Gemini atlas for ghoul, cultist, ram, behemoth (rows, top to bottom; each row = 4 move frames, 3 attack frames).
Prompt: _art/GEMINI_CREATURES.md. Guide image the user attaches: _art/GEMINI_creatures_layout.png (this file's --layout).

usage: python snap_atlas.py atlas <atlas.png>      cut the atlas and write Assets/Resources/Art/<kind>_move.png / _atk.png
       python snap_atlas.py --layout               write the guide image
       python snap_atlas.py --test                 round trip with the spitter strips (writes nothing to Assets)
"""
import argparse, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
import snap

ROOT = snap.ROOT
ART = ROOT / "Assets/Resources/Art"
KINDS = ["ghoul", "cultist", "ram", "behemoth"]
W, H, SHOW = 512, 288, 5  # layout in art pixels, shown at 5x
ROW_Y = [12, 60, 108, 160]  # box tops; the bottom-right corner (Gemini's watermark) stays empty


def boxes():
    """Per row, 7 (x, y, size): 4 move boxes, a 16 px gap, 3 attack boxes; 8 px between the others."""
    out = []
    for kind, y in zip(KINDS, ROW_Y):
        n = snap.TIER.get(kind, (32,))[0]
        x = (W - (7 * n + 5 * 8 + 16)) // 2
        row = []
        for i in range(7):
            row.append((x, y, n)); x += n + (16 if i == 3 else 8)
        out.append(row)
    return out


def layout():
    im = Image.new("RGB", (W, H), (0, 255, 0)); d = ImageDraw.Draw(im)
    for row in boxes():
        for x, y, n in row:
            d.rectangle([x, y, x + n - 1, y + n - 1], fill=(110, 104, 108))
            d.line([x, y + n - 1, x + n - 1, y + n - 1], fill=(190, 184, 188))  # baseline: the feet go on this row
    im.resize((W * SHOW, H * SHOW), Image.NEAREST).save(ROOT / "_art/GEMINI_creatures_layout.png")


def cut(atlas):
    """-> (rgb array, fg mask, {kind: [move row, atk row]} of frame rects in atlas pixels)."""
    a = np.asarray(atlas.convert("RGB")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    fg = ~((g > 150) & (r < 120) & (b < 120))
    fg[int(a.shape[0] * .85):, int(a.shape[1] * .9):] = False  # Gemini's corner watermark
    s = a.shape[1] / W  # atlas pixels per art pixel
    lab, _ = ndimage.label(ndimage.binary_closing(fg, iterations=max(2, round(1.2 * s))))
    rects = [[o[1].start, o[0].start, o[1].stop, o[0].stop] for o in ndimage.find_objects(lab)]
    area = lambda q: (q[2] - q[0]) * (q[3] - q[1])
    big = [q for q in rects if area(q) > 80 * s * s]
    small = [q for q in rects if 3 * s * s <= area(q) <= 80 * s * s]
    big = sorted(snap.join(big, small), key=lambda q: q[1])
    groups = []  # y-clustering: a box joins the row whose vertical extent it overlaps (or comes within 8 art px of)
    for q in big:
        if groups and q[1] <= groups[-1][1] + 8 * s: groups[-1][0].append(q); groups[-1][1] = max(groups[-1][1], q[3])
        else: groups.append([[q], q[3]])
    assert len(groups) == 4, f"want 4 creature rows, found {len(groups)}"
    rows = {}
    for kind, (row, _) in zip(KINDS, groups):
        row = sorted(row)
        assert len(row) == 7, f"{kind}: want 4 move + 3 attack frames, found {len(row)}"
        rows[kind] = [row[:4], row[4:]]
    return a, fg, rows


def snap_atlas(path, outdir=ART):
    a, fg, rows = cut(Image.open(path))
    s = a.shape[1] / W
    for kind, (mv, at) in rows.items():
        cell = snap.TIER.get(kind, (32,))[0]
        # the layout boxes are the cell, so 1/s art px per atlas px; shrink only if Gemini drew past the box
        scale = min([1 / s] + [cell / (q[2] - q[0]) for q in mv + at] + [cell / (q[3] - q[1]) for q in mv + at])
        if scale < .999 / s: print(f"{kind}: drawn {1 / (s * scale):.2f}x too big, shrunk to fit the cell")
        for state, row in (("move", mv), ("atk", at)):
            snap.save(kind, state, snap.render(kind, a, fg, row, scale), outdir)


def test():
    src = {k: np.asarray(Image.open(ART / f"spitter_{k}.png").convert("RGBA")) for k in ("move", "atk")}
    at = np.zeros((H, W, 3), np.uint8); at[:] = (0, 255, 0)
    for kind, row in zip(KINDS, boxes()):
        k2 = 2 if kind == "behemoth" else 1
        for i, (x, y, n) in enumerate(row):
            s_ = src["move"][:, i * 32:(i + 1) * 32] if i < 4 else src["atk"][:, (i - 4) * 32:(i - 3) * 32]
            if k2 == 2: s_ = s_.repeat(2, 0).repeat(2, 1)
            m = s_[..., 3] > 127; at[y:y + n, x:x + n][m] = s_[..., :3][m]
    with tempfile.TemporaryDirectory() as tmp:
        for size in ((2560, 1440), (1376, 768)):  # 5x, and Gemini's usual non-integer scale
            Image.fromarray(at).resize(size, Image.NEAREST).save(Path(tmp) / "atlas.png")
            snap_atlas(Path(tmp) / "atlas.png", tmp)
            worst = 1
            for kind in KINDS:
                cell, pal = snap.TIER.get(kind, (32, snap.NORMAL)); k2 = cell // 32
                for state, name in (("move", "move"), ("atk", "atk")):
                    got = np.asarray(Image.open(Path(tmp) / f"{kind}_{state}.png").convert("RGBA"))
                    want = src[name].repeat(k2, 0).repeat(k2, 1)
                    n = want.shape[1] // cell
                    assert got.shape == (cell, cell * n, 4), f"{kind} {state}: size {got.shape}"
                    assert len({tuple(c) for c in got.reshape(-1, 4) if c[3]}) <= len(pal), f"{kind} {state}: too many colours"
                    sil = ((got[..., 3] > 0) == (want[..., 3] > 0)).mean()
                    same = (((got[..., 3] > 0) == (want[..., 3] > 0)) & ((got[..., 3] == 0) | (got[..., :3] == want[..., :3]).all(-1))).mean()
                    worst = min(worst, same)
                    # a plain 2x copy has a 2-px outline that the 1-px outline pass redraws, so the elite row only has to match in shape
                    assert sil > .97 and same > (.93 if k2 == 2 else .97), f"{kind} {state}: silhouette {sil:.3f}, colours {same:.3f} match the source"
            print(f"OK {size[0]}x{size[1]}: 4 kinds x (4 move + 3 atk) frames, tier sizes and colour caps hold, worst match {worst:.4f}")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", nargs="?", choices=["atlas"]); ap.add_argument("path", nargs="?", type=Path)
    ap.add_argument("--layout", action="store_true"); ap.add_argument("--test", action="store_true")
    a = ap.parse_args()
    if a.layout: layout(); print("wrote _art/GEMINI_creatures_layout.png"); [print(k, r) for k, r in zip(KINDS, boxes())]
    elif a.test: test()
    else: assert a.cmd and a.path, "usage: snap_atlas.py atlas <atlas.png> | --layout | --test"; snap_atlas(a.path)
