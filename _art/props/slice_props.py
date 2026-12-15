"""Cut two Gemini prop atlases (prompts: _art/GEMINI_PROPS.md, layouts: _art/GEMINI_props_a_layout.png / _b_layout.png)
into Assets/Resources/Art/<name>.png strips at 2x texels (cell 2W x 2H, frames side by side, <= 16 colours per sheet,
1-px #0e0810 outline) and rewrite each prop's manifest line to `name 2W 2H [c] x2` in sheets_items.txt / sheets_devices.txt.

Atlas A (small + medium) canvas 1344x756 texels, layout shown at zoom 2 (2688x1512). Atlas B (large) canvas 1792x1008, zoom 1.5 (2688x1512).
Every box is the true sprite size in texels. Frames are found by connected components and matched to slots by position.

usage: python slice_props.py cut a|b <atlas.png>     python slice_props.py --layout     python slice_props.py --test
"""
import argparse, tempfile, shutil
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from scipy.optimize import linear_sum_assignment

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Resources/Art"
OUTLINE = (14, 8, 16)
COLORS = 16
FG, PG, MARGIN = 8, 24, 24   # gap between frames of one prop / between props / canvas margin (texels)
CANVAS = {"a": (1344, 756), "b": (1792, 1008)}
ZOOM = {"a": 2, "b": 1.5}
# (name, world W, world H, frames); rows listed top to bottom, left to right. Cells ship at 2W x 2H.
ROWS = {
    "a": [[("door", 56, 88, 3), ("chest", 80, 72, 3), ("coffer", 32, 24, 3)],
          [("chandelier", 96, 56, 4), ("brazier", 16, 32, 4), ("dtable", 128, 28, 1)],
          [("circle", 144, 16, 4)],
          [("dev_plat", 48, 8, 1), ("dev_crumble", 16, 8, 3), ("dev_nozzle", 16, 16, 2), ("dev_flame", 16, 48, 4)]],
    "b": [[("altar", 128, 112, 2), ("statue", 64, 112, 1), ("stall", 144, 104, 1)],
          [("colossus", 160, 208, 5)]],
}
TOP = {"chandelier"}  # hangs from its top edge; everything else stands on the bottom line


FLAT = {"circle"}  # drawn flat on the floor: may be squashed vertically to fit its cell


def props(which): return [p for row in ROWS[which] for p in row]
def manifest(name): return ART / ("sheets_devices.txt" if name.startswith("dev_") else "sheets_items.txt")


def slots(which):
    """(name, frame, x0, y0, x1, y1) in texels, boxes at 2x the world cell."""
    W, H = CANVAS[which]; rows = ROWS[which]
    hs = [max(2 * p[2] for p in r) for r in rows]
    limit = int(.85 * H) - 8  # keep clear of Gemini's bottom-right watermark corner
    gap = (limit - MARGIN - sum(hs)) // max(len(rows) - 1, 1)
    out, top = [], MARGIN
    for r, rh in zip(rows, hs):
        total = sum(p[3] * 2 * p[1] + (p[3] - 1) * FG for p in r) + (len(r) - 1) * PG
        x = (W - total) // 2
        for name, w, h, n in r:
            y0 = top if name in TOP else top + rh - 2 * h
            for f in range(n):
                out.append((name, f, x, y0, x + 2 * w, y0 + 2 * h)); x += 2 * w + (FG if f < n - 1 else 0)
            x += PG
        top += rh + gap
    for i, s in enumerate(out):  # >= 8 px gaps, margins, watermark corner
        assert s[2] >= 8 and s[3] >= 8 and s[4] <= W - 8 and s[5] <= H - 8, s
        assert s[4] <= .9 * W or s[5] <= .85 * H - 8, f"watermark corner: {s}"
        for t in out[:i]:
            assert s[4] + 8 <= t[2] or t[4] + 8 <= s[2] or s[5] + 8 <= t[3] or t[5] + 8 <= s[3], f"boxes too close: {s} {t}"
    return out


def layout():
    for which in "ab":
        W, H = CANVAS[which]
        im = Image.new("RGB", (W, H), (0, 255, 0)); d = ImageDraw.Draw(im)
        for name, f, x0, y0, x1, y1 in slots(which):
            d.rectangle([x0, y0, x1 - 1, y1 - 1], fill=(120, 110, 115) if f % 2 == 0 else (95, 88, 92))
            y = y0 if name in TOP else y1 - 1  # baseline: the ground line (the ceiling line for the chandelier)
            d.line([x0, y, x1 - 1, y], fill=(205, 195, 200))
        z = ZOOM[which]
        im.resize((round(W * z), round(H * z)), Image.NEAREST).save(ROOT / f"_art/GEMINI_props_{which}_layout.png")
        print(f"_art/GEMINI_props_{which}_layout.png  canvas {W}x{H} texels, zoom {z}, image {round(W * z)}x{round(H * z)}")
        for s in slots(which): print("  ", s)


def key(a):
    r, g, b = (a[..., i].astype(np.int16) for i in range(3))
    # bright green-leaning pixels are key blended into soft edges; dark ones are thin dark lines (legs, chains) to keep
    return ~((g > 150) & (r < 120) & (b < 120)) & ~((g > r + 24) & (g > b + 24) & (g > 110))


def find(fg, px, sl, which):
    """slot index -> source bbox (x0, y0, x1, y1) of the ink that belongs to it."""
    gw, gh = CANVAS[which][0], int(fg.shape[0] / px)
    small = np.array(Image.fromarray(fg.astype(np.uint8) * 255).resize((gw, gh), Image.BOX)) > 76
    lab, _ = ndimage.label(ndimage.binary_closing(small, iterations=2))
    comps = [(s[1].start, s[0].start, s[1].stop, s[0].stop, (lab[s] == i).sum()) for i, s in enumerate(ndimage.find_objects(lab), 1)]
    comps = [c for c in comps if c[4] >= 3]
    # the len(sl) biggest pieces are the frames, matched to slots as a whole (Gemini moves and resizes props, so the
    # nearest slot can be wrong); smaller pieces (debris, chips, sparks) join the frame whose box is nearest
    comps.sort(key=lambda c: -c[4]); big, rest = comps[:len(sl)], comps[len(sl):]
    assert len(big) == len(sl), f"want {len(sl)} frames, found {len(big)} pieces"
    centre = lambda x0, y0, x1, y1: ((x0 + x1) / 2, (y0 + y1) / 2)
    got = np.array([centre(*c[:4]) for c in big]); want = np.array([centre(*s[2:6]) for s in sl])
    norm = lambda v: (v - v.min(0)) / np.maximum(v.max(0) - v.min(0), 1)
    ri, ci = linear_sum_assignment(((norm(got)[:, None] - norm(want)[None]) ** 2).sum(-1))
    box = {int(k): list(big[i][:4]) for i, k in zip(ri, ci)}
    for c in rest:
        cx, cy = centre(*c[:4])
        k = min(box, key=lambda j: max(box[j][0] - cx, cx - box[j][2], 0) ** 2 + max(box[j][1] - cy, cy - box[j][3], 0) ** 2)
        b = box[k]; box[k] = [min(b[0], c[0]), min(b[1], c[1]), max(b[2], c[2]), max(b[3], c[3])]
    assert len(box) == len(sl), f"want {len(sl)} frames, found {len(box)}: missing {[sl[k][:2] for k in sorted(set(range(len(sl))) - set(box))]}"
    out = {}
    for k, (x0, y0, x1, y1) in box.items():
        X0, Y0, X1, Y1 = [int(round(v * px)) for v in (x0 - 1, y0 - 1, x1 + 1, y1 + 1)]
        X0, Y0 = max(X0, 0), max(Y0, 0)
        ys, xs = np.nonzero(fg[Y0:Y1, X0:X1])
        out[k] = (X0 + xs.min(), Y0 + ys.min(), X0 + xs.max() + 1, Y0 + ys.max() + 1)
    return out


def palette(a, fg, boxes):
    """<= 16 colours for one prop from OPAQUE pixels only (the key green never enters), the darkest replaced by the outline colour."""
    pix = np.concatenate([a[y0:y1, x0:x1][fg[y0:y1, x0:x1]] for x0, y0, x1, y1 in boxes]).astype(np.int16)
    pix = pix[~((pix[:, 1] > pix[:, 0] + 24) & (pix[:, 1] > pix[:, 2] + 24))]  # key-tinted pixels map to their nearest colour, never shape the palette
    pix = pix[::max(1, len(pix) // 200000)]
    quant = lambda px_, k: (lambda q: np.array(q.getpalette()[:3 * (q.getextrema()[1] + 1)]).reshape(-1, 3))(
        Image.fromarray(px_.reshape(1, -1, 3).astype(np.uint8)).quantize(k, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE))
    sat = pix.max(1) - pix.min(1)
    hot = pix[sat > 70]  # small saturated accents (rift light, flames, gems) lose the median cut to big stone areas: reserve 3 colours
    pal = quant(pix, COLORS - 3) if len(hot) > 50 else quant(pix, COLORS)
    if len(hot) > 50: pal = np.unique(np.concatenate([pal, quant(hot, 3)]), axis=0)
    pal = pal.copy()
    pal[pal.sum(1).argmin()] = OUTLINE
    return pal


def nearest(crop, pal):
    best = np.full(crop.shape[:2], 1 << 30, np.int32); idx = np.zeros(crop.shape[:2], np.int32); c = crop.astype(np.int32)
    for i, p in enumerate(pal):
        d = (((c - p) ** 2) * [3, 4, 2]).sum(-1)
        m = d < best; best[m] = d[m]; idx[m] = i
    return idx


def cut(atlas, which):
    """Returns {name: RGBA strip image} for atlas a or b."""
    a = np.asarray(atlas.convert("RGB")); fg = key(a)
    fg[int(a.shape[0] * .85):, int(a.shape[1] * .9):] = False  # Gemini's corner watermark
    px = a.shape[1] / CANVAS[which][0]  # source px per texel; the layout keeps the image size
    sl = slots(which); boxes = find(fg, px, sl, which); res = {}
    for name, W, H, n in props(which):
        cw, ch = 2 * W, 2 * H
        ks = [i for i, s in enumerate(sl) if s[0] == name]; assert len(ks) == n
        bx = [boxes[k] for k in ks]
        rel = [(b[0] - sl[k][2] * px, b[2] - sl[k][2] * px) for b, k in zip(bx, ks)]
        ux0, ux1 = min(r[0] for r in rel), max(r[1] for r in rel)
        s = max(px, (ux1 - ux0) / cw, max(b[3] - b[1] for b in bx) / ch)  # shrink only if it will not fit
        s_h = s
        if name in FLAT:  # floor decals: fill the cell's width and squash the height into it
            s = max(px, (ux1 - ux0) / cw); s_h = max(s, max(b[3] - b[1] for b in bx) / ch)
        pal = palette(a, fg, bx)
        strip = Image.new("RGBA", (cw * n, ch))
        for f, ((x0, y0, x1, y1), (rx0, _)) in enumerate(zip(bx, rel)):
            w, h = min(cw, max(1, round((x1 - x0) / s))), min(ch, max(1, round((y1 - y0) / s_h)))
            ys = np.maximum.accumulate(np.linspace(y0, y1, h + 1).astype(int)); xs = np.maximum.accumulate(np.linspace(x0, x1, w + 1).astype(int))
            f_ = fg[ys[0]:ys[-1], xs[0]:xs[-1]]; pi = nearest(a[ys[0]:ys[-1], xs[0]:xs[-1]], pal)
            sy, sx = ys[:-1] - ys[0], xs[:-1] - xs[0]
            red = lambda m: np.add.reduceat(np.add.reduceat(m.astype(np.int32), sy, axis=0), sx, axis=1)
            area = np.maximum(np.diff(ys), 1)[:, None] * np.maximum(np.diff(xs), 1)[None]
            op = red(f_) / area > .5  # each texel takes the most common palette colour of its block, so small details survive
            idx = np.stack([red(f_ & (pi == c)) for c in range(len(pal))]).argmax(0)
            p = np.pad(op, 1)
            edge = op & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
            out = np.zeros((h, w, 4), np.uint8); out[..., :3] = pal[idx]; out[edge, :3] = OUTLINE; out[..., 3] = op * 255
            ox = (cw - round((ux1 - ux0) / s)) // 2 + round((rx0 - ux0) / s)  # frames share one anchor, so the prop does not jitter
            strip.alpha_composite(Image.fromarray(out), (min(max(ox, 0), cw - w) + f * cw, 0 if name in TOP else ch - h))
        used = len({tuple(c[:3]) for c in np.asarray(strip).reshape(-1, 4) if c[3]})
        assert used <= COLORS, f"{name}: {used} colours"
        res[name] = strip
    return res


def set_manifest(path, name, w, h):
    """Rewrite only `name`'s line to `name 2W 2H [c] x2`; every other byte stays."""
    lines = Path(path).read_bytes().splitlines(True); hit = 0
    for i, ln in enumerate(lines):
        t = ln.decode().split()
        if t and t[0] == name:
            end = ln[len(ln.rstrip(b"\r\n")):]
            lines[i] = (f"{name} {2 * w} {2 * h}" + (" c" if "c" in t[3:] else "") + " x2").encode() + end; hit += 1
    assert hit == 1, f"{path}: {name} lines: {hit}"
    Path(path).write_bytes(b"".join(lines))


def test():
    """Both atlases from today's sheets (nearest 2x) -> scale like Gemini -> cut into a temp dir -> check."""
    tmp = Path(tempfile.mkdtemp())
    try:
        for which, sizes in (("a", [(2688, 1512), (2560, 1440), (5376, 3024)]), ("b", [(2688, 1512), (3584, 2016), (5376, 3024)])):
            W, H = CANVAS[which]; src = {}; at = np.zeros((H, W, 3), np.uint8); at[:] = (0, 255, 0)
            for name, f, x0, y0, x1, y1 in slots(which):
                if name not in src:
                    src[name] = Image.open(ROOT / "_art/props/test_src" / f"{name}.png").convert("RGBA")  # the old 1x sheets, a fixed copy
                    w = [p for p in props(which) if p[0] == name][0]
                    assert src[name].size == (w[1] * w[3], w[2]), f"{name}: today's sheet {src[name].size}"
                wd = (x1 - x0) // 2; fr = np.asarray(src[name].crop((f * wd, 0, (f + 1) * wd, (y1 - y0) // 2)).resize((x1 - x0, y1 - y0), Image.NEAREST))
                m = fr[..., 3] > 127; at[y0:y1, x0:x1][m] = fr[..., :3][m]
            for size in sizes:
                big = Image.fromarray(at).resize(size, Image.NEAREST)
                exact = size[0] % W == 0 and size[1] % H == 0
                got = cut(big, which); assert list(got) == [p[0] for p in props(which)]
                worst = 0
                for name, Wd, Ht, n in props(which):
                    g = np.asarray(got[name]); assert g.shape == (2 * Ht, 2 * Wd * n, 4), f"{name}: {g.shape}"
                    assert len({tuple(c[:3]) for c in g.reshape(-1, 4) if c[3]}) <= COLORS
                    cw = 2 * Wd
                    for f in range(n):
                        gf = g[:, f * cw:(f + 1) * cw]; assert (gf[..., 3] > 0).any(), f"{name} frame {f} empty"
                        so = np.asarray(src[name].crop((f * Wd, 0, (f + 1) * Wd, Ht)).resize((cw, 2 * Ht), Image.NEAREST))
                        def trim(im): ys, xs = np.nonzero(im[..., 3] > 127); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
                        a_, b_ = trim(gf), trim(so)
                        assert abs(a_.shape[0] - b_.shape[0]) <= (0 if exact else 2) and abs(a_.shape[1] - b_.shape[1]) <= (0 if exact else 2), f"{name} {f}: size {a_.shape} vs {b_.shape}"
                        h_, w_ = min(a_.shape[0], b_.shape[0]), min(a_.shape[1], b_.shape[1]); a_, b_ = a_[:h_, :w_], b_[:h_, :w_]
                        ma, mb = a_[..., 3] > 0, (b_[..., 3] > 127) & key(b_[..., :3])  # today's stall has green jars; the key (rightly) drops them
                        miss = (ma != mb).sum() / max(mb.sum(), 1)
                        assert miss <= (0 if exact else .12), f"{name} {f}: silhouette differs {miss:.3f}"
                        both = ma & mb; err = np.abs(a_[..., :3].astype(int) - b_[..., :3].astype(int))[both].mean() if both.any() else 0
                        assert err < 45, f"{name} {f}: colour error {err:.1f}"; worst = max(worst, err)
                print(f"  atlas {which} at {size[0]}x{size[1]}: {sum(p[3] for p in props(which))} frames OK, worst mean colour error {worst:.1f}")
        # manifest rewrite on a copy: only the prop's own line changes
        for name, W, H in (("door", 56, 88), ("dev_flame", 16, 48)):
            p = tmp / manifest(name).name; shutil.copy(ROOT / "_art/props/test_src" / p.name, p); before = p.read_bytes().splitlines(True)
            set_manifest(p, name, W, H); after = p.read_bytes().splitlines(True)
            d = [i for i, (x, y) in enumerate(zip(before, after)) if x != y]
            assert len(before) == len(after) and len(d) == 1 and after[d[0]].split()[1:] == [str(2 * W).encode(), str(2 * H).encode(), b"x2"]
        print("OK: both atlases round trip: 15 props, cells 2W x 2H, <=", COLORS, "colours per sheet; manifest rewrite touches one line")
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", nargs="?", choices=["cut"]); ap.add_argument("which", nargs="?", choices=["a", "b"]); ap.add_argument("atlas", nargs="?", type=Path)
    ap.add_argument("--test", action="store_true"); ap.add_argument("--layout", action="store_true")
    a = ap.parse_args()
    if a.layout: layout()
    elif a.test: test()
    elif a.cmd == "cut" and a.which and a.atlas:
        for name, strip in cut(Image.open(a.atlas), a.which).items():
            w, h = [(p[1], p[2]) for p in props(a.which) if p[0] == name][0]
            strip.save(ART / f"{name}.png"); set_manifest(manifest(name), name, w, h)
            print(f"{name}.png: {strip.width // (2 * w)} x {2 * w}x{2 * h}")
    else: ap.error("cut a|b <atlas.png> | --layout | --test")
