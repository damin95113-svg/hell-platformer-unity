"""Cut three Gemini icon atlases (prompts: _art/GEMINI_ICONS.md, layouts: _art/GEMINI_icons_{a,b,c}_layout.png)
into 16x16 icons (_art/items/icons_new/<id>.png, tags as tag_<name>.png) and build Assets/Resources/Art/icon_hell.png
(the 23 old frames untouched + the new ones, 16 px tall strip) and icon_tag.png (8 frames).

Canvas 320x180 art-px, shown at zoom 8 (2560x1440). Every box is one 16x16 icon. Pieces are found by connected components
and matched to slots by position.

usage: python slice_icons.py --layout | cut a|b|c <atlas.png> | build | --test
"""
import argparse, shutil, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from scipy.optimize import linear_sum_assignment

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Resources/Art"
NEW = ROOT / "_art/items/icons_new"
BACKUP = ROOT / "_art/items/icon_hell_23_backup.png"
OUTLINE = (14, 8, 16)
CELL, OLD = 16, 23
W, H, ZOOM = 320, 180, 8
COLORS = 8  # per icon, plus the outline colour

IDS = """sulfur soot kindling wire stormjar staticfur bloodbag bandage smoke coupon luckycoin nail blackcandle sleeve trophy musk whistle scab thornneck buckle
brand ash wick rod staticcloak conductor batwing afterimage interest bounty mirror orb bonesaw firstblood ward parry furnace stormcrown overload martyr pact paper twinshadow
goldarmor thread axe headhunter scales maiden throne trident devourer shadowlord greedking corruptgrail ledger featherguard""".split()
TAGS = "fire lightning blood shadow greed fate hunt iron".split()
assert len(IDS) == 57
# atlas -> (icon names in reading order, columns)
ATLAS = {"a": (IDS[:20], 5), "b": (IDS[20:43], 6), "c": (IDS[43:] + ["tag_" + t for t in TAGS], 6)}


def slots(which):
    """[(name, x0, y0, x1, y1)] in art-px, reading order, 16x16 boxes with wide gaps, clear of the bottom-right corner."""
    names, cols = ATLAS[which]
    rows = -(-len(names) // cols); sx, sy = 48, 36
    y0 = 14
    out = []
    for i, n in enumerate(names):
        r, c = divmod(i, cols); k = min(cols, len(names) - r * cols)
        x = (W - ((cols - 1) * sx + CELL)) // 2 + c * sx; y = y0 + r * sy
        out.append((n, x, y, x + CELL, y + CELL))
    assert y0 + (rows - 1) * sy + CELL <= int(.85 * H) - 8
    return out


def layout():
    for which in ATLAS:
        im = Image.new("RGB", (W, H), (0, 255, 0)); d = ImageDraw.Draw(im)
        for i, (n, x0, y0, x1, y1) in enumerate(slots(which)):
            d.rectangle([x0, y0, x1 - 1, y1 - 1], fill=(120, 110, 115) if i % 2 == 0 else (95, 88, 92))
        p = ROOT / f"_art/GEMINI_icons_{which}_layout.png"
        im.resize((W * ZOOM, H * ZOOM), Image.NEAREST).save(p)
        print(f"{p.name}: {len(slots(which))} boxes, canvas {W}x{H}, image {W * ZOOM}x{H * ZOOM}")


def key(a):
    r, g, b = (a[..., i].astype(np.int16) for i in range(3))
    return ~((g > 150) & (r < 120) & (b < 120)) & ~((g > r + 24) & (g > b + 24) & (g > 110))


def find(fg, px, sl):
    """slot index -> source bbox (x0, y0, x1, y1) of its ink; slots with nothing are missing from the dict."""
    small = np.array(Image.fromarray(fg.astype(np.uint8) * 255).resize((W, round(fg.shape[0] / px)), Image.BOX)) > 64
    lab, _ = ndimage.label(ndimage.binary_closing(small, iterations=1))
    comps = [(s[1].start, s[0].start, s[1].stop, s[0].stop, (lab[s] == i).sum()) for i, s in enumerate(ndimage.find_objects(lab), 1)]
    comps = sorted((c for c in comps if c[4] >= 2), key=lambda c: -c[4])
    big, rest = comps[:len(sl)], comps[len(sl):]  # sparks and chips join the nearest frame
    ctr = lambda x0, y0, x1, y1: ((x0 + x1) / 2, (y0 + y1) / 2)
    got = np.array([ctr(*c[:4]) for c in big]); want = np.array([ctr(*s[1:5]) for s in sl])
    norm = lambda v: (v - want.min(0)) / np.maximum(want.max(0) - want.min(0), 1)
    ri, ci = linear_sum_assignment(((norm(got)[:, None] - norm(want)[None]) ** 2).sum(-1))
    box = {int(k): list(big[i][:4]) for i, k in zip(ri, ci)}
    for c in rest:
        cx, cy = ctr(*c[:4])
        k = min(box, key=lambda j: max(box[j][0] - cx, cx - box[j][2], 0) ** 2 + max(box[j][1] - cy, cy - box[j][3], 0) ** 2)
        b = box[k]; box[k] = [min(b[0], c[0]), min(b[1], c[1]), max(b[2], c[2]), max(b[3], c[3])]
    out = {}
    for k, (x0, y0, x1, y1) in box.items():
        X0, Y0, X1, Y1 = [int(round(v * px)) for v in (x0 - 1, y0 - 1, x1 + 1, y1 + 1)]
        X0, Y0 = max(X0, 0), max(Y0, 0)
        ys, xs = np.nonzero(fg[Y0:Y1, X0:X1])
        out[k] = (X0 + xs.min(), Y0 + ys.min(), X0 + xs.max() + 1, Y0 + ys.max() + 1)
    return out


def palette(pix):
    pix = pix[~((pix[:, 1] > pix[:, 0] + 24) & (pix[:, 1] > pix[:, 2] + 24))].astype(np.uint8)  # key-tinted edge pixels never shape it
    if len(pix) == 0: return np.array([OUTLINE])
    q = Image.fromarray(pix.reshape(1, -1, 3)).quantize(COLORS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    return np.array(q.getpalette()[:3 * (q.getextrema()[1] + 1)]).reshape(-1, 3)


def nearest(crop, pal):
    best = np.full(crop.shape[:2], 1 << 30, np.int32); idx = np.zeros(crop.shape[:2], np.int32); c = crop.astype(np.int32)
    for i, p in enumerate(pal):
        d = (((c - p) ** 2) * [3, 4, 2]).sum(-1); m = d < best; best[m] = d[m]; idx[m] = i
    return idx


def to_icon(a, fg, box, px):
    """Source bbox -> 16x16 RGBA: majority per block, nearest palette, forced 1-px outline."""
    x0, y0, x1, y1 = box
    s = max(px, max(x1 - x0, y1 - y0) / CELL)  # shrink only if it will not fit
    w, h = min(CELL, max(1, round((x1 - x0) / s))), min(CELL, max(1, round((y1 - y0) / s)))
    ys = np.maximum.accumulate(np.linspace(y0, y1, h + 1).astype(int)); xs = np.maximum.accumulate(np.linspace(x0, x1, w + 1).astype(int))
    f_ = fg[ys[0]:ys[-1], xs[0]:xs[-1]]; crop = a[ys[0]:ys[-1], xs[0]:xs[-1]]
    pal = palette(crop[f_]); pi = nearest(crop, pal)
    sy, sx = ys[:-1] - ys[0], xs[:-1] - xs[0]
    red = lambda m: np.add.reduceat(np.add.reduceat(m.astype(np.int32), sy, axis=0), sx, axis=1)
    area = np.maximum(np.diff(ys), 1)[:, None] * np.maximum(np.diff(xs), 1)[None]
    op = red(f_) / area > .5
    idx = np.stack([red(f_ & (pi == c)) for c in range(len(pal))]).argmax(0)
    p = np.pad(op, 1); edge = op & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
    small = np.zeros((h, w, 4), np.uint8); small[..., :3] = pal[idx]; small[edge, :3] = OUTLINE; small[..., 3] = op * 255
    out = Image.new("RGBA", (CELL, CELL)); out.alpha_composite(Image.fromarray(small), ((CELL - w) // 2, (CELL - h) // 2))
    return out


def cut(atlas, which):
    """{name: 16x16 RGBA}; prints the names it could not find."""
    a = np.asarray(atlas.convert("RGB")); fg = key(a)
    fg[int(a.shape[0] * .85):, int(a.shape[1] * .9):] = False  # Gemini's corner watermark
    px = a.shape[1] / W; sl = slots(which); boxes = find(fg, px, sl)
    res = {sl[k][0]: to_icon(a, fg, b, px) for k, b in sorted(boxes.items())}
    miss = [s[0] for s in sl if s[0] not in res]
    if miss: print("MISSING:", " ".join(miss))
    return res


def build(art=ART, new=NEW, backup=BACKUP):
    old = Image.open(art / "icon_hell.png").convert("RGBA")
    if not backup.exists(): backup.parent.mkdir(parents=True, exist_ok=True); shutil.copy(art / "icon_hell.png", backup)
    strip = Image.new("RGBA", (CELL * (OLD + len(IDS)), CELL)); strip.paste(old.crop((0, 0, CELL * OLD, CELL)), (0, 0))  # the old 23 never change
    miss = []
    for i, n in enumerate(IDS):
        f = new / f"{n}.png"
        if f.exists(): strip.paste(Image.open(f).convert("RGBA"), ((OLD + i) * CELL, 0))
        else: miss.append(n)
    strip.save(art / "icon_hell.png"); print(f"icon_hell.png: {strip.width // CELL} frames; missing: {' '.join(miss) or 'none'}")
    if any((new / f"tag_{t}.png").exists() for t in TAGS):
        tg = Image.new("RGBA", (CELL * len(TAGS), CELL)); miss = []
        for i, t in enumerate(TAGS):
            f = new / f"tag_{t}.png"
            if f.exists(): tg.paste(Image.open(f).convert("RGBA"), (i * CELL, 0))
            else: miss.append(t)
        tg.save(art / "icon_tag.png"); print(f"icon_tag.png: {len(TAGS)} frames; missing: {' '.join(miss) or 'none'}")


def test():
    """Fake atlases (blobs with outline + a detached spark, shifted) -> cut -> build into a temp dir."""
    rng = np.random.default_rng(7); tmp = Path(tempfile.mkdtemp())
    try:
        (tmp / "art").mkdir(); shutil.copy(ART / "icon_hell.png", tmp / "art/icon_hell.png")
        for which in ATLAS:
            sl = slots(which); canvas = np.zeros((H, W, 3), np.uint8); canvas[:] = (0, 255, 0); want = {}
            for n, x0, y0, x1, y1 in sl:
                bw, bh = rng.integers(9, 13, 2); m = np.zeros((CELL, CELL), bool)
                yy, xx = np.mgrid[:CELL, :CELL]; m[((xx - bw / 2) / (bw / 2)) ** 2 + ((yy - bh / 2) / (bh / 2)) ** 2 <= 1] = True
                m[7:9, 14:16] = True  # detached spark
                p = np.pad(m, 1); ed = m & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
                col = rng.integers(80, 230, 3); col[1] = min(col[1], max(col[0], col[2]));  # the real icons have no green either
                tile = np.zeros((CELL, CELL, 3), np.uint8); tile[:] = col; tile[ed] = OUTLINE
                tile[(yy < bh // 2) & m & ~ed] = (col * .6).astype(np.uint8)
                dx, dy = rng.integers(-3, 4, 2)  # Gemini does not hit the box exactly
                canvas[y0 + dy:y0 + dy + CELL, x0 + dx:x0 + dx + CELL][m] = tile[m]; want[n] = m
            for size in ((W * 8, H * 8), (2688, 1512)):
                got = cut(Image.fromarray(canvas).resize(size, Image.NEAREST), which); assert list(got) == [s[0] for s in sl], list(got)
                bad = 0
                for n, im in got.items():
                    g = np.asarray(im); assert g.shape == (CELL, CELL, 4)
                    op = g[..., 3] > 0; assert op.any() and set(np.unique(g[..., 3])) <= {0, 255}, (n, np.unique(g[..., 3]))
                    ed = op & ~np.pad(op, 1)[:-2, 1:-1] | op & ~np.pad(op, 1)[2:, 1:-1] | op & ~np.pad(op, 1)[1:-1, :-2] | op & ~np.pad(op, 1)[1:-1, 2:]
                    assert (g[ed][:, :3] == OUTLINE).all(), n
                    assert len({tuple(c[:3]) for c in g[op]}) <= COLORS + 1, n
                    t = lambda m_: m_[np.ix_(m_.any(1), m_.any(0))]
                    a_, b_ = t(op), t(want[n]); bad = max(bad, 1.0 if a_.shape != b_.shape else (a_ != b_).sum() / b_.sum())
                    im.save(tmp / f"{n}.png")
                print(f"  atlas {which} at {size[0]}x{size[1]}: {len(got)} icons OK, worst silhouette diff {bad:.3f}")
                assert bad <= (0 if size[0] % W == 0 else .15), bad
        old = np.asarray(Image.open(ART / "icon_hell.png").convert("RGBA"))[:, :CELL * OLD]
        build(tmp / "art", tmp, tmp / "backup.png"); got = np.asarray(Image.open(tmp / "art/icon_hell.png").convert("RGBA"))
        assert got.shape == (CELL, CELL * 80, 4) and (got[:, :CELL * OLD] == old).all()
        for i, n in enumerate(IDS):
            assert (got[:, (OLD + i) * CELL:(OLD + i + 1) * CELL] == np.asarray(Image.open(tmp / f"{n}.png").convert("RGBA"))).all(), n
        assert Image.open(tmp / "art/icon_tag.png").size == (CELL * 8, CELL)
        print("OK: layout slots, cut (exact + rescaled), build (23 old frames byte-identical, 57 new in order, 8 tags)")
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", nargs="?", choices=["cut", "build"]); ap.add_argument("which", nargs="?", choices=list(ATLAS)); ap.add_argument("atlas", nargs="?", type=Path)
    ap.add_argument("--test", action="store_true"); ap.add_argument("--layout", action="store_true")
    a = ap.parse_args()
    if a.layout: layout()
    elif a.test: test()
    elif a.cmd == "build": build()
    elif a.cmd == "cut" and a.which and a.atlas:
        NEW.mkdir(parents=True, exist_ok=True)
        for n, im in cut(Image.open(a.atlas), a.which).items(): im.save(NEW / f"{n}.png")
        print(f"cut {a.which}: saved to {NEW}")
    else: ap.error("cut a|b|c <atlas.png> | build | --layout | --test")
