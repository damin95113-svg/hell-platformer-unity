"""Cut a Gemini NPC atlas (prompt: _art/GEMINI_NPCS.md, layout: _art/GEMINI_npcs_layout.png) into Assets/Resources/Art/npc_<name>.png
(2 frames side by side, facing right, feet on the cell's bottom row, <= 12 colours, 1-px #0e0810 outline).

Atlas: 320x180 art px, two rows of three NPCs on #00ff00; each NPC is a box pair (frame 1, frame 2) at its exact cell size.
Frames are found by connected components and matched to the layout slots by position, so Gemini may drift a little.

usage: python slice_npcs.py cut <atlas.png>     python slice_npcs.py --layout     python slice_npcs.py --test
"""
import argparse
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Resources/Art"
W, H = 320, 180
OUTLINE = (14, 8, 16)
NPCS = [("broker", 32, 40), ("collector", 32, 40), ("priest", 32, 48), ("orobas", 40, 48), ("smith", 40, 48), ("duelist", 40, 48)]
BASE = (80, 150)  # box bottom of row 1 and row 2 (the watermark corner x>288, y>153 stays empty)


def slots():
    """(name, frame, x0, y0, x1, y1) in art px, fixed order: row 1 = broker, collector, priest; row 2 = orobas, smith, duelist."""
    out = []
    for row in range(2):
        npcs = NPCS[row * 3:row * 3 + 3]
        total = sum(2 * w for _, w, _ in npcs) + 3 * 8 + 2 * 14
        x = (W - total) // 2
        for name, w, h in npcs:
            for f in range(2):
                out.append((name, f, x, BASE[row] - h, x + w, BASE[row])); x += w + 8
            x += 14 - 8
    return out


def layout():
    """The guide image the user attaches in Gemini: a grey box per frame at its exact cell size, 320x180 art px shown 8x."""
    im = Image.new("RGB", (W, H), (0, 255, 0)); d = ImageDraw.Draw(im)
    for name, f, x0, y0, x1, y1 in slots():
        d.rectangle([x0, y0, x1 - 1, y1 - 1], fill=(120, 110, 115) if f == 0 else (95, 88, 92))
        d.line([x0, y1 - 1, x1 - 1, y1 - 1], fill=(205, 195, 200))  # baseline: feet go here
    im.resize((W * 8, H * 8), Image.NEAREST).save(ROOT / "_art/GEMINI_npcs_layout.png")


def key(a):
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    return ~((g > 150) & (r < 120) & (b < 120))


def find(a, fg, px):
    """slot index -> source bbox (x0, y0, x1, y1) of the pixels that belong to it."""
    fg = fg.copy(); fg[int(a.shape[0] * .85):, int(a.shape[1] * .9):] = False  # Gemini's corner watermark
    gh, gw = int(a.shape[0] / px), int(a.shape[1] / px)
    small = np.array(Image.fromarray(fg.astype(np.uint8) * 255).resize((gw, gh), Image.BOX)) > 76  # an art px counts when 30% is ink
    lab, _ = ndimage.label(ndimage.binary_closing(small, iterations=2))
    sl = slots(); box = {}
    for i, s in enumerate(ndimage.find_objects(lab), 1):
        if (lab[s] == i).sum() < 3: continue
        cx, cy = (s[1].start + s[1].stop) / 2, (s[0].start + s[0].stop) / 2
        k = min(range(len(sl)), key=lambda j: max(sl[j][2] - cx, cx - sl[j][4], 0) ** 2 + max(sl[j][3] - cy, cy - sl[j][5], 0) ** 2)
        b = box.get(k, [1e9, 1e9, 0, 0])
        box[k] = [min(b[0], s[1].start), min(b[1], s[0].start), max(b[2], s[1].stop), max(b[3], s[0].stop)]
    assert len(box) == len(sl), f"want {len(sl)} frames, found {len(box)}: missing slots {sorted(set(range(len(sl))) - set(box))}"
    out = {}
    for k, (x0, y0, x1, y1) in box.items():
        X0, Y0, X1, Y1 = [int(round(v * px)) for v in (x0 - 1, y0 - 1, x1 + 1, y1 + 1)]
        X0, Y0 = max(X0, 0), max(Y0, 0)
        ys, xs = np.nonzero(fg[Y0:Y1, X0:X1])
        out[k] = (X0 + xs.min(), Y0 + ys.min(), X0 + xs.max() + 1, Y0 + ys.max() + 1)
    return out


def palette(a, fg, boxes):
    """<= 12 colours for one NPC: median cut over both frames' ink, the darkest one replaced by the outline colour."""
    pix = np.concatenate([a[y0:y1, x0:x1][fg[y0:y1, x0:x1]][::5] for x0, y0, x1, y1 in boxes])
    q = Image.fromarray(pix.reshape(1, -1, 3).astype(np.uint8)).quantize(12, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    n = q.getextrema()[1] + 1; pal = np.array(q.getpalette()[:3 * n]).reshape(n, 3)
    pal = pal.copy(); pal[pal.sum(1).argmin()] = OUTLINE
    return pal


def cut(atlas):
    """Returns {name: RGBA strip image}."""
    a = np.asarray(atlas.convert("RGB")).astype(int); fg = key(a)
    px = a.shape[1] / W  # source pixels per art pixel; the layout keeps the image size
    boxes = find(a, fg, px); sl = slots(); res = {}
    for n, (name, cw, ch) in enumerate(NPCS):
        ks = [2 * n, 2 * n + 1]; bx = [boxes[k] for k in ks]
        rel = [(b[0] - sl[k][2] * px, b[2] - sl[k][2] * px) for b, k in zip(bx, ks)]  # x extent relative to each frame's own box
        ux0, ux1 = min(r[0] for r in rel), max(r[1] for r in rel)
        s = max(px, (ux1 - ux0) / cw, max(b[3] - b[1] for b in bx) / ch)  # source px per art px; shrink only if it will not fit
        pal = palette(a, fg, bx)
        pidx = ((a[..., None, :] - pal[None, None]) ** 2 * [3, 4, 2]).sum(-1).argmin(-1)
        strip = Image.new("RGBA", (cw * 2, ch))
        for f, ((x0, y0, x1, y1), (rx0, _)) in enumerate(zip(bx, rel)):
            w, h = min(cw, max(1, round((x1 - x0) / s))), min(ch, max(1, round((y1 - y0) / s)))
            ys = np.linspace(y0, y1, h + 1).astype(int); xs = np.linspace(x0, x1, w + 1).astype(int)
            op = np.zeros((h, w), bool); idx = np.zeros((h, w), int)
            for yy in range(h):
                for xx in range(w):
                    sel = fg[ys[yy]:max(ys[yy + 1], ys[yy] + 1), xs[xx]:max(xs[xx + 1], xs[xx] + 1)]
                    if sel.mean() <= .5: continue
                    op[yy, xx] = True  # each art pixel takes the most common palette colour of its block, so small details survive
                    counts = np.bincount(pidx[ys[yy]:max(ys[yy + 1], ys[yy] + 1), xs[xx]:max(xs[xx + 1], xs[xx] + 1)][sel], minlength=len(pal))
                    idx[yy, xx] = counts.argmax()
            p = np.pad(op, 1)
            edge = op & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
            out = np.zeros((h, w, 4), np.uint8); out[..., :3] = pal[idx]; out[edge, :3] = OUTLINE; out[..., 3] = op * 255
            ox = (cw - round((ux1 - ux0) / s)) // 2 + round((rx0 - ux0) / s)  # both frames share one anchor, so the body does not jitter
            strip.alpha_composite(Image.fromarray(out), (min(max(ox, 0), cw - w) + f * cw, ch - h))
        used = len({tuple(c[:3]) for c in np.asarray(strip).reshape(-1, 4) if c[3]})
        assert used <= 12, f"npc_{name}: {used} colours"
        res[name] = strip
    return res


def test():
    """Draw an atlas from the broker and orobas strips (stand-ins for the other slots), blow it up 10x like Gemini, cut it, check it."""
    src = {n: np.asarray(Image.open(ART / f"npc_{n}.png").convert("RGBA")) for n in ("broker", "orobas")}
    at = np.zeros((H, W, 3), np.uint8); at[:] = (0, 255, 0)
    for name, f, x0, y0, x1, y1 in slots():
        cw, ch = x1 - x0, y1 - y0
        s = src["orobas" if cw == 40 else "broker"]; sw, sh = s.shape[1] // 2, s.shape[0]
        fr = s[:, f * sw:(f + 1) * sw]; m = fr[..., 3] > 127
        at[y1 - sh:y1, x0 + (cw - sw) // 2:x0 + (cw - sw) // 2 + sw][m] = fr[..., :3][m]
    big = Image.fromarray(at).resize((W * 10, H * 10), Image.NEAREST)
    got = cut(big); assert list(got) == [n for n, _, _ in NPCS]
    for name, cw, ch in NPCS:
        g = np.asarray(got[name]); assert g.shape == (ch, cw * 2, 4), f"{name}: {g.shape}"
        assert len({tuple(c[:3]) for c in g.reshape(-1, 4) if c[3]}) <= 12
        for f in range(2):
            assert (g[:, f * cw:(f + 1) * cw, 3] > 0).any(), f"{name} frame {f} empty"
    for name in ("broker", "orobas"):
        g, w = np.asarray(got[name]), src[name]; cw = w.shape[1] // 2
        for f in range(2):
            def trim(im): ys, xs = np.nonzero(im[..., 3]); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
            a, b = trim(g[:, f * cw:(f + 1) * cw]), trim(w[:, f * cw:(f + 1) * cw])  # the cut re-anchors frames, so compare the trimmed art
            assert a.shape == b.shape, f"{name} {f}: size {a.shape} vs {b.shape}"
            assert (a[..., 3] > 0).sum() == (b[..., 3] > 0).sum() and ((a[..., 3] > 0) == (b[..., 3] > 0)).all(), f"{name} {f}: silhouette differs"
            m = b[..., 3] > 0; err = np.abs(a[..., :3].astype(int) - b[..., :3].astype(int))[m].mean()
            assert err < 30, f"{name} {f}: colour error {err:.1f}"
            print(f"  {name} frame {f + 1}: silhouette exact, mean colour error {err:.1f}")
    print("OK: atlas round trip: 6 NPCs, 12 frames, sizes", {n: (w, h) for n, w, h in NPCS}, "<= 12 colours each")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", nargs="?", choices=["cut"]); ap.add_argument("atlas", nargs="?", type=Path)
    ap.add_argument("--test", action="store_true"); ap.add_argument("--layout", action="store_true")
    a = ap.parse_args()
    if a.layout:
        layout(); print("_art/GEMINI_npcs_layout.png")
        for s in slots(): print(s)
    elif a.test: test()
    elif a.cmd == "cut" and a.atlas:
        for name, strip in cut(Image.open(a.atlas)).items():
            strip.save(ART / f"npc_{name}.png"); print(f"npc_{name}.png: 2 x {strip.width // 2}x{strip.height}")
    else: ap.error("cut <atlas.png> | --layout | --test")
