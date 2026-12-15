"""Cut the Gemini art-refresh images (prompts: _art/GEMINI_ART_REFRESH.md) into the game's sheets in Assets/Resources/Art/.

Inputs in _art/inbox/refresh/<name>.png:
  boss_<bael|paimon|asmodeus|astaroth|amon|stolas|barbatos|gremory|belial|angel>.png  2 x 2 grid:
      top = idle 1, idle 2 -> boss_<n>_idle;  bottom = attack 1 (wind-up), attack 2 (strike) -> boss_<n>_atk
  <imp|brute|archer|hound>.png  4 x 2 grid: top = move 1-4 -> <n>_move;  bottom = attack 1-3 -> <n>_atk (8th cell empty)
Cell sizes come from the manifests (sheets_bossa/bossb/minions.txt, all pivot bottom-centre, no c, no x2) and the frame
count from the sheet already in the game; today both match the prompts 1:1 (2+2, 4+3). If a game sheet ever holds more
frames than the prompt gives, frame i reuses prompt frame i % n (the animation loops); fewer, the extra prompt frames drop.

Gemini output is not pixel-exact (other scale and aspect, drift, noisy #00ff00, soft edges, a watermark bottom right), so:
frames are found by connected components and matched to the grid slots by position; the art-pixel block is estimated
from the period of colour edges inside each frame; every output texel takes the median colour of its source block's centre
(<= 16 colours per character, the darkest = the #0e0810 outline); the silhouette border is forced to the outline;
every frame stands on the bottom row and its feet (lowest quarter) are centred, so a thrust does not move the body.
The old sheet is copied to _art/refresh/backup/ once (a second run never overwrites that original). Manifests and
.meta files are left alone.

usage: python slice_refresh.py cut <name> <png>      python slice_refresh.py cut-all      python slice_refresh.py --test
"""
import shutil, sys, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage
from scipy.cluster.vq import kmeans2
from scipy.optimize import linear_sum_assignment

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Resources/Art"
INBOX = ROOT / "_art/inbox/refresh"
BACKUP = Path(__file__).resolve().parent / "backup"
MANIFESTS = ["sheets_bossa.txt", "sheets_bossb.txt", "sheets_minions.txt"]
OUTLINE = (14, 8, 16)
COLORS = 16
BOSSES = "bael paimon asmodeus astaroth amon stolas barbatos gremory belial angel".split()
MINIONS = ["imp", "brute", "archer", "hound"]


def plan(name):
    """-> cols, rows, [(sheet, [slot, ...])]; slots count left to right, top to bottom."""
    if name.startswith("boss_") and name[5:] in BOSSES: return 2, 2, [(name + "_idle", [0, 1]), (name + "_atk", [2, 3])]
    if name in MINIONS: return 4, 2, [(name + "_move", [0, 1, 2, 3]), (name + "_atk", [4, 5, 6])]
    raise ValueError(f"unknown refresh image {name!r}: want boss_<{'|'.join(BOSSES)}> or <{'|'.join(MINIONS)}>")


def cell(sheet):
    for m in MANIFESTS:
        for ln in (ART / m).read_text().splitlines():
            t = ln.split()
            if t and t[0] == sheet: return int(t[1]), int(t[2])
    raise ValueError(f"{sheet}: not in {MANIFESTS}")


def key(a):
    r, g, b = (a[..., i].astype(np.int16) for i in range(3))
    # bright green-leaning pixels are key blended into soft edges; dark ones are thin dark lines (legs, chains) to keep
    return ~((g > 150) & (r < 120) & (b < 120)) & ~((g > r + 24) & (g > b + 24) & (g > 110))


def find(fg, cols, rows, slots, minion):
    """Source boxes (x0, y0, x1, y1), one per slot in slot order."""
    H, W = fg.shape
    if minion: fg[int(H * .85):, int(W * .9):] = False  # the corner watermark; that grid cell is empty
    # boss: attack 2 stands in that corner, so drop only small pieces lying wholly inside it (before any closing joins them)
    y0, x0 = int(H * .85), int(W * .85)
    lab, _ = ndimage.label(fg[y0:, x0:])
    for i, s in enumerate(ndimage.find_objects(lab), 1):
        if s[0].start > 0 and s[1].start > 0 and (lab[s] == i).sum() < .005 * H * W:
            fg[y0:, x0:][s][lab[s] == i] = False
    d = max(1, min(H, W) // 256)
    small = np.asarray(Image.fromarray(fg.astype(np.uint8) * 255).resize((W // d, H // d), Image.BOX)) > 76
    lab, _ = ndimage.label(ndimage.binary_closing(small, iterations=2))
    comps = [(s[1].start, s[0].start, s[1].stop, s[0].stop, (lab[s] == i).sum()) for i, s in enumerate(ndimage.find_objects(lab), 1)]
    comps = sorted((c for c in comps if c[4] >= 2), key=lambda c: -c[4])
    big, rest = comps[:len(slots)], comps[len(slots):]
    if len(big) < len(slots): raise ValueError(f"want {len(slots)} frames, found {len(big)} pieces: frames touch or are missing; regenerate")
    centre = lambda c: ((c[0] + c[2]) / 2, (c[1] + c[3]) / 2)
    norm = lambda v: (v - v.min(0)) / np.maximum(v.max(0) - v.min(0), 1e-6)
    got = norm(np.array([centre(c) for c in big]))
    want = norm(np.array([((k % cols + .5) / cols, (k // cols + .5) / rows) for k in slots]))
    ri, ci = linear_sum_assignment(((got[:, None] - want[None]) ** 2).sum(-1))
    box = {int(k): list(big[i][:4]) for i, k in zip(ri, ci)}
    for c in rest:  # halo, arrow, sparks, rock chips join the frame whose box is nearest
        cx, cy = centre(c)
        k = min(box, key=lambda j: max(box[j][0] - cx, cx - box[j][2], 0) ** 2 + max(box[j][1] - cy, cy - box[j][3], 0) ** 2)
        b = box[k]; box[k] = [min(b[0], c[0]), min(b[1], c[1]), max(b[2], c[2]), max(b[3], c[3])]
    out = []
    for k in range(len(slots)):
        X0, Y0, X1, Y1 = [max(0, int(v * d)) for v in (box[k][0] - 1, box[k][1] - 1, box[k][2] + 1, box[k][3] + 1)]
        ys, xs = np.nonzero(fg[Y0:Y1, X0:X1])
        out.append((X0 + xs.min(), Y0 + ys.min(), X0 + xs.max() + 1, Y0 + ys.max() + 1))
    return out


def block(a, fg, boxes):
    """Source px per art px (x, y): the period of the colour edges inside the art, scored per frame (frames drift, so
    their phases differ). The largest peak period within 5% of the best: p/2, p/3 score the same as p."""
    res = []
    for ax in (1, 0):  # x: edges between columns; y: between rows
        ps = np.arange(2, 40, .02); sc = np.zeros(len(ps))
        for x0, y0, x1, y1 in boxes:
            c = a[y0:y1, x0:x1].astype(np.int32); m = fg[y0:y1, x0:x1]
            e = np.abs(np.diff(c, axis=ax)).sum(-1) > 60
            mm = (m[:, 1:] | m[:, :-1]) if ax == 1 else (m[1:] | m[:-1])
            E = (e & mm).sum(axis=1 - ax).astype(float)
            if E.sum() == 0: continue
            pos = np.arange(len(E)) + 1
            sc += np.abs((E[None] * np.exp(2j * np.pi * pos[None] / ps[:, None])).sum(1)) / E.sum()
        peak = np.r_[False, (sc[1:-1] >= sc[:-2]) & (sc[1:-1] >= sc[2:]), False] & (sc >= .95 * sc.max())
        res.append(ps[np.nonzero(peak)[0].max()])
    return res


def palette(pix):
    """<= 16 colours from the opaque texels (the key never enters), the darkest = the outline. k-means++ seeding reaches
    small distinct accents (embers, relics, eyes) that a population median cut splits away into shades of the body."""
    pix = pix[~((pix[:, 1] > pix[:, 0] + 24) & (pix[:, 1] > pix[:, 2] + 24))].astype(float)  # key-tinted texels never shape it
    pal, lab = kmeans2(pix, min(COLORS, len(np.unique(pix, axis=0))), minit="++", seed=1)
    pal = np.round(pal[np.unique(lab)]).astype(np.int64)  # drop empty clusters
    pal[pal.sum(1).argmin()] = OUTLINE
    return pal


def nearest(crop, pal):
    best = np.full(crop.shape[:2], 1 << 30, np.int64); idx = np.zeros(crop.shape[:2], np.int32); c = crop.astype(np.int64)
    for i, p in enumerate(pal):
        dd = (((c - p) ** 2) * [3, 4, 2]).sum(-1)
        m = dd < best; best[m] = dd[m]; idx[m] = i
    return idx


def sample(a, fg, bx, sx, sy, cw, ch):
    """One frame at sx x sy source px per texel -> (rgb, opaque): opaque where most of the block is art, the colour is the
    median of the block's centre (soft edges and noise sit at the block borders, never at its centre)."""
    x0, y0, x1, y1 = bx
    w, h = min(cw, max(1, round((x1 - x0) / sx))), min(ch, max(1, round((y1 - y0) / sy)))
    ys = np.maximum.accumulate(np.linspace(y0, y1, h + 1).astype(int)); xs = np.maximum.accumulate(np.linspace(x0, x1, w + 1).astype(int))
    red = lambda m: np.add.reduceat(np.add.reduceat(m.astype(np.int32), ys[:-1] - ys[0], axis=0), xs[:-1] - xs[0], axis=1)
    area = np.maximum(np.diff(ys), 1)[:, None] * np.maximum(np.diff(xs), 1)[None]
    op = red(fg[ys[0]:ys[-1], xs[0]:xs[-1]]) / area > .5
    r = max(0, int(min(sx, sy) / 4)); o = np.arange(-r, r + 1)
    cy = ((ys[:-1] + ys[1:]) // 2)[:, None, None, None] + o[None, None, :, None]
    cx = ((xs[:-1] + xs[1:]) // 2)[None, :, None, None] + o[None, None, None, :]
    rgb = np.median(a[np.clip(cy, 0, a.shape[0] - 1), np.clip(cx, 0, a.shape[1] - 1)].reshape(h, w, -1, 3), axis=2)
    return rgb, op


def paint(rgb, op, pal):
    """Texels to palette colours, the silhouette border forced to the outline."""
    p = np.pad(op, 1)
    edge = op & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
    out = np.zeros(op.shape + (4,), np.uint8); out[..., :3] = pal[nearest(rgb, pal)]; out[edge, :3] = OUTLINE; out[..., 3] = op * 255
    return out


def cut(name, img, art=ART):
    """-> {sheet: RGBA strip}, sized exactly like the sheet in `art`."""
    cols, rows, sheets = plan(name)
    a = np.asarray(img.convert("RGB")); fg = key(a)
    slots = [k for _, s in sheets for k in s]
    boxes = dict(zip(slots, find(fg, cols, rows, slots, name in MINIONS)))
    cw, ch = cell(sheets[0][0])
    bx_, by_ = block(a, fg, boxes.values())
    tall, wide = max(b[3] - b[1] for b in boxes.values()), max(b[2] - b[0] for b in boxes.values())
    by_ = min(by_, tall / (.6 * ch))  # a doubled period would leave the tallest frame under 60% of the cell (prompt: 75-90%)
    # one scale and one palette per character, so idle and attack match; shrink further only if a frame would not fit
    sx, sy = max(bx_, wide / cw), max(by_, tall / ch)
    texels = {k: sample(a, fg, b, sx, sy, cw, ch) for k, b in boxes.items()}
    pal = palette(np.concatenate([rgb[op] for rgb, op in texels.values()]))
    res = {}
    for sheet, ks in sheets:
        assert cell(sheet) == (cw, ch), f"{sheet}: cell {cell(sheet)} differs from {(cw, ch)}"
        old = Image.open(art / f"{sheet}.png"); n = old.width // cw
        assert old.size == (n * cw, ch), f"{sheet}.png is {old.size}, manifest cell {cw}x{ch}"
        if n != len(ks): print(f"  {sheet}: game has {n} frames, prompt {len(ks)}: frame i uses prompt frame i % {len(ks)}")
        strip = Image.new("RGBA", (n * cw, ch))
        for f in range(n):
            fr = paint(*texels[ks[f % len(ks)]], pal); h, w = fr.shape[:2]
            feet = np.nonzero(fr[max(0, h - max(2, h // 4)):, :, 3])[1]  # the lowest quarter is the anchor, not the weapon
            ox = min(max(round(cw / 2 - (feet.mean() + .5 if len(feet) else w / 2)), 0), cw - w)
            strip.alpha_composite(Image.fromarray(fr), (f * cw + ox, ch - h))
        used = len({tuple(c[:3]) for c in np.asarray(strip).reshape(-1, 4) if c[3]})
        assert used <= COLORS, f"{sheet}: {used} colours"
        res[sheet] = strip
    print(f"  {name}: block {bx_:.2f}x{by_:.2f} src px, scale {sx:.2f}x{sy:.2f}, cell {cw}x{ch}")
    return res


def write(name, png, art=ART, backup=BACKUP):
    plan(name)  # an unknown name fails before the file is read
    for sheet, strip in cut(name, Image.open(png), art).items():
        dst = art / f"{sheet}.png"; bk = backup / dst.name
        backup.mkdir(parents=True, exist_ok=True)
        if not bk.exists(): shutil.copy2(dst, bk)  # first run keeps the original; later runs never overwrite it
        strip.save(dst); print(f"{dst.name}: {strip.width // cell(sheet)[0]} frames {strip.width}x{strip.height}")


def cut_all(inbox=INBOX, art=ART, backup=BACKUP):
    pngs = sorted(inbox.glob("*.png")) if inbox.is_dir() else []
    if not pngs: print(f"nothing in {inbox}"); return 0
    bad = 0
    for p in pngs:
        try: write(p.stem, p, art, backup)
        except (ValueError, AssertionError, OSError) as e: print(f"SKIP {p.name}: {e}"); bad += 1
    return bad


# ---------- self-test: a synthetic Gemini-like image ----------

PAL = [(74, 15, 24), (122, 24, 32), (184, 36, 42), (224, 74, 58), (168, 144, 108), (232, 220, 192), (255, 106, 31), (200, 160, 80), (42, 36, 40)]


def studs(k): return [i for i in range(3) if (k + 1) >> i & 1]  # frame k carries the 3-bit code k+1, so the order is checkable


def fake_frame(k, cw, ch, spear):
    """Body in the same place every frame, head on top, frame code as bone studs on the body, a long spear on one frame."""
    fr = Image.new("RGBA", (cw, ch)); d = ImageDraw.Draw(fr)
    bw, bh = max(11, int(cw * .45)), ch // 2; x0 = (cw - bw) // 2 - 1; top = ch - bh
    d.rectangle([x0, top, x0 + bw - 1, ch - 1], fill=PAL[1]); d.rectangle([x0 + 1, top + 1, x0 + bw // 2, top + bh // 3], fill=PAL[2])
    hh = max(4, ch // 5); d.rectangle([x0 + bw // 4, top - hh, x0 + 3 * bw // 4, top], fill=PAL[4])
    d.rectangle([x0 + 3 * bw // 4 - 2, top - hh + 1, x0 + 3 * bw // 4 - 1, top - hh + 2], fill=PAL[6])
    sy = ch - 1 - bh // 2
    for i in studs(k): d.rectangle([x0 + 1 + 3 * i, sy - 1, x0 + 2 + 3 * i, sy], fill=PAL[5])
    if spear: d.rectangle([x0 + bw, top + 2, cw - 4, top + 3], fill=PAL[8])
    a = np.asarray(fr).copy(); m = a[..., 3] > 0
    a[m & ~ndimage.binary_erosion(m, border_value=0), :3] = OUTLINE
    return a, x0, sy


def fake(name, rng, f=7.37, canvas=None, wm="corner"):
    """Grid art at 1 px per art px, drifted per frame, nearest upscaled by a non-integer f onto a canvas of another aspect
    with a green margin, softened, noisy, with a sparkle watermark. -> image, [(frame rgba, body x0, stud y)] per slot."""
    cols, rows, sheets = plan(name); cw, ch = cell(sheets[0][0]); slots = [k for _, s in sheets for k in s]
    grid = np.zeros((rows * ch, cols * cw, 3), np.uint8); grid[:] = (0, 255, 0); src = []
    for k in slots:
        fr, x0, sy = fake_frame(k, cw, ch, spear=k == slots[-1] - (0 if rows == 2 and cols == 2 else 1))
        dx, dy = int(rng.integers(-2, 3)), int(rng.integers(-1, 1))  # Gemini drift; dy lifts the feet off the line
        gx, gy = (k % cols) * cw + dx, (k // cols) * ch + dy
        m = fr[..., 3] > 0; ys, xs = np.nonzero(m)
        grid[gy + ys, gx + xs] = fr[ys, xs, :3]; src.append((fr, x0, sy))
    big = Image.fromarray(grid).resize((round(grid.shape[1] * f), round(grid.shape[0] * f)), Image.NEAREST)
    W, H = canvas or (1024, 1024)
    im = Image.new("RGB", (W, H), (0, 255, 0)); ox, oy = 40, 30; im.paste(big, (ox, oy))
    d = ImageDraw.Draw(im)
    cx, cy = (ox + big.width + 18, oy + big.height - 16) if wm == "beside" else (W - 45, H - 45)  # beside = next to attack 2's feet
    r = 12; d.polygon([(cx, cy - r), (cx + 3, cy - 3), (cx + r, cy), (cx + 3, cy + 3), (cx, cy + r), (cx - 3, cy + 3), (cx - r, cy), (cx - 3, cy - 3)], fill=(225, 230, 225))
    im = im.filter(ImageFilter.GaussianBlur(.6))
    a = np.asarray(im).astype(float) + rng.normal(0, 5, (H, W, 3))
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), src


def check(name, got, src):
    cols, rows, sheets = plan(name); cw, ch = cell(sheets[0][0]); lefts = []
    for sheet, ks in sheets:
        g = np.asarray(got[sheet]); assert g.shape == (ch, cw * len(ks), 4), f"{sheet}: {g.shape}"
        cols_ = {tuple(int(v) for v in c[:3]) for c in g.reshape(-1, 4) if c[3]}
        assert len(cols_) <= COLORS, f"{sheet}: {len(cols_)} colours"
        assert not any(c[1] > c[0] + 40 and c[1] > c[2] + 40 for c in cols_), f"{sheet}: green left"
        assert set(np.unique(g[..., 3])) <= {0, 255}, f"{sheet}: semi-transparent pixels"
        for f, k in enumerate(ks):
            gf = g[:, f * cw:(f + 1) * cw]; op = gf[..., 3] > 0
            assert op[-1].any(), f"{sheet} {f}: feet not on the bottom row"
            p = np.pad(op, 1)
            border = op & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
            assert (gf[border, :3] == OUTLINE).all(), f"{sheet} {f}: silhouette border not #0e0810"
            fr, x0, sy = src[k]
            trim = lambda m: m[np.nonzero(m.any(1))[0].min():, np.nonzero(m.any(0))[0].min():np.nonzero(m.any(0))[0].max() + 1]
            a_, b_ = trim(op), trim(fr[..., 3] > 0)
            assert abs(a_.shape[0] - b_.shape[0]) <= 1 and abs(a_.shape[1] - b_.shape[1]) <= 1, f"{sheet} {f}: size {a_.shape} vs {b_.shape}"
            h_, w_ = min(a_.shape[0], b_.shape[0]), min(a_.shape[1], b_.shape[1])
            miss = (a_[-h_:, :w_] != b_[-h_:, :w_]).sum() / b_.sum()
            assert miss < .1, f"{sheet} {f}: silhouette differs {miss:.2f} (watermark or lost feet?)"
            left = np.nonzero(op.any(0))[0].min(); lefts.append(left)
            code = [i for i in range(3) if gf[sy, left + 1 + 3 * i: left + 3 + 3 * i, :3].astype(int).sum(-1).max() > 550]
            assert code == studs(k), f"{sheet} {f}: frame code {code}, want {studs(k)}: wrong order or scale"
    assert max(lefts) - min(lefts) <= 2, f"{name}: body jumps across frames {lefts}"


def test():
    rng = np.random.default_rng(7)
    cases = [("boss_bael", 7.37, (1024, 1024), "beside"), ("boss_angel", 6.1, (1024, 1024), "corner"),
             ("hound", 7.37, (1024, 576), "corner"), ("imp", 9.6, (1024, 576), "corner"), ("brute", 5.55, (1024, 576), "corner")]
    for name, f, canvas, wm in cases:
        img, src = fake(name, rng, f, canvas, wm)
        cols, rows, sheets = plan(name)
        a = np.asarray(img.convert("RGB")); fg = key(a); slots = [k for _, s in sheets for k in s]
        bx_, by_ = block(a, fg, find(fg.copy(), cols, rows, slots, name in MINIONS))
        assert abs(bx_ - f) < .25 and abs(by_ - f) < .25, f"{name}: block {bx_:.2f}x{by_:.2f}, drawn at {f}"
        check(name, cut(name, img), src)
        print(f"  ok {name}: x{f} on {canvas[0]}x{canvas[1]}, watermark {wm}")
    # writer: backup once, never overwritten; game sheet keeps its size; manifests untouched
    with tempfile.TemporaryDirectory() as t:
        t = Path(t); art, bk, inbox = t / "art", t / "bk", t / "in"; art.mkdir(); inbox.mkdir()
        sheets = [s for s, _ in plan("hound")[2]]
        for s in sheets: shutil.copy2(ART / f"{s}.png", art)
        img, _ = fake("hound", rng, 7.37, (1024, 576)); img.save(inbox / "hound.png"); (inbox / "notes.png").write_bytes(b"")
        man = [(ART / m).read_bytes() for m in MANIFESTS]
        assert cut_all(inbox, art, bk) == 1  # notes.png is skipped, not fatal
        assert cut_all(inbox, art, bk) == 1
        for s in sheets:
            assert (bk / f"{s}.png").read_bytes() == (ART / f"{s}.png").read_bytes(), f"{s}: backup is not the original"
            assert Image.open(art / f"{s}.png").size == Image.open(ART / f"{s}.png").size
        assert man == [(ART / m).read_bytes() for m in MANIFESTS]
        assert cut_all(t / "missing", art, bk) == 0
    print("OK: 5 synthetic Gemini sheets cut to exact cells, frame order, <=16 colours, #0e0810 border, feet on the line, watermark dropped; backup kept")


if __name__ == "__main__":
    args = sys.argv[1:]
    if "--test" in args: test()
    elif args[:1] == ["cut-all"]: sys.exit(1 if cut_all() else 0)
    elif args[:1] == ["cut"] and len(args) == 3: write(args[1], Path(args[2]))
    else: print(__doc__); sys.exit(2)
