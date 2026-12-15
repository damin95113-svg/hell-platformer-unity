"""Cut a Gemini UI atlas (prompt: _art/GEMINI_UI.md, layout: _art/GEMINI_ui_layout.png) into _art/inbox/ui_<name>.png for ui_fit.py.

The layout is a 256x144 art-px grid (shown 10x): 10 grey boxes of each piece's exact grid size on #00ff00.
Pieces are found by connected components, then matched to layout slots by position relative to the whole set,
so Gemini may drift or scale a little. ui_fit.py does the grid snap and 9-slice enforcement afterwards.

usage: python slice_ui_atlas.py --layout      python slice_ui_atlas.py cut <atlas.png> [inbox_dir]      python slice_ui_atlas.py --test
"""
import sys
import tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from scipy.optimize import linear_sum_assignment

HERE = Path(__file__).resolve().parent
ART = HERE.parent
sys.path.insert(0, str(HERE))
import ui_fit  # noqa: E402

SPEC = ui_fit.SPEC
W, H, ZOOM = 256, 144, 10
# name: (x, y) top-left in art px, in the fixed reading order (left to right, top to bottom); every gap is >= 16 px
SLOTS = {
    "ui_panel": (14, 14), "ui_card": (62, 14), "ui_card_crest": (110, 14), "ui_slot": (147, 14), "ui_tooltip": (181, 14),
    "ui_button": (14, 70), "ui_button_hover": (62, 70), "ui_plaque": (110, 70), "ui_plaque_crest": (166, 70),
    "ui_bar": (14, 104),
}
GREEN = (0, 255, 0)


def rect(name):
    x, y = SLOTS[name]; w, h, _ = SPEC[name]
    return x, y, x + w, y + h


def layout(path=None):
    im = Image.new("RGB", (W, H), GREEN); d = ImageDraw.Draw(im)
    for name in SLOTS:
        x0, y0, x1, y1 = rect(name); corner = SPEC[name][2]
        d.rectangle([x0, y0, x1 - 1, y1 - 1], fill=(120, 114, 118))
        if corner:  # corner squares a touch lighter so the 9-slice sizes are visible; the bar's caps are full height
            l, r, t, b = corner
            if name == "ui_bar": boxes = [(x0, y0, x0 + l, y1), (x1 - r, y0, x1, y1)]
            else: boxes = [(x0, y0, x0 + l, y0 + t), (x1 - r, y0, x1, y0 + t), (x0, y1 - b, x0 + l, y1), (x1 - r, y1 - b, x1, y1)]
            for a, b_, c, e in boxes: d.rectangle([a, b_, c - 1, e - 1], fill=(150, 144, 148))
    out = path or ART / "GEMINI_ui_layout.png"
    im.resize((W * ZOOM, H * ZOOM), Image.NEAREST).save(out)
    return out


def components(img):
    """Bounding boxes (x0, y0, x1, y1) in screen px of the 10 biggest pieces, in no particular order."""
    a = np.asarray(img.convert("RGB")); fg = ui_fit.key(a)
    s = a.shape[1] / W  # screen px per art px
    fg[int(a.shape[0] * .85):, int(a.shape[1] * .9):] = False  # Gemini's corner watermark; the layout keeps this corner empty
    lab, n = ndimage.label(ndimage.binary_closing(fg, iterations=max(2, int(2 * s))))  # bridges gaps up to ~4 art px
    area = ndimage.sum(fg, lab, range(1, n + 1))
    keep = np.argsort(area)[::-1][:len(SLOTS)]
    assert n >= len(SLOTS), f"want {len(SLOTS)} pieces, found only {n}"
    sl = ndimage.find_objects(lab)
    return [(sl[i][1].start, sl[i][0].start, sl[i][1].stop, sl[i][0].stop) for i in keep], s


def cut(atlas, inbox):
    boxes, s = components(atlas)
    names = list(SLOTS)
    def norm(cs):  # centres relative to the bounding box of the whole set
        cs = np.array(cs, float); lo, hi = cs.min(0), cs.max(0)
        return (cs - lo) / np.maximum(hi - lo, 1)
    got = norm([((b[0] + b[2]) / 2, (b[1] + b[3]) / 2) for b in boxes])
    want = norm([((rect(n)[0] + rect(n)[2]) / 2, (rect(n)[1] + rect(n)[3]) / 2) for n in names])
    ri, ci = linear_sum_assignment(((got[:, None] - want[None]) ** 2).sum(-1))
    a = np.asarray(atlas.convert("RGB")).copy(); r, g, b = (a[..., k].astype(int) for k in range(3))
    a[(g > r + 24) & (g > b + 24)] = (0, 255, 0)  # Gemini's soft edges blend the key into the art: make them key, so ui_fit drops them
    rgb = Image.fromarray(a); inbox.mkdir(parents=True, exist_ok=True); m = int(3 * s)
    for i, j in zip(ri, ci):
        x0, y0, x1, y1 = boxes[i]; w, h, _ = SPEC[names[j]]
        assert abs((x1 - x0) / s / w - 1) < .5 and abs((y1 - y0) / s / h - 1) < .5, \
            f"{names[j]}: found {(x1 - x0) / s:.0f}x{(y1 - y0) / s:.0f} art px, layout wants {w}x{h}; regenerate"
        rgb.crop((max(x0 - m, 0), max(y0 - m, 0), x1 + m, y1 + m)).save(inbox / f"{names[j]}.png")
    return names


def test():
    """Draw the hand-drawn kit onto the layout positions, blow it up 10x like Gemini, cut and fit it: must equal the kit."""
    kit = ART / "ui_kit/final"; X = ui_fit.X
    at = Image.new("RGBA", (W, H), GREEN + (255,)); src = {}
    for name, (w, h, corner) in SPEC.items():
        a = np.asarray(Image.open(kit / f"{name}.png").convert("RGBA"))[::X, ::X].copy(); a[a[..., 3] > 0, 3] = 255
        assert a.shape[:2] == (h, w), f"{name}: kit is {a.shape[1]}x{a.shape[0]}, spec {w}x{h}"
        at.alpha_composite(Image.fromarray(a), SLOTS[name][:2]); src[name] = a
    gaps = [(a, b) for a in SLOTS for b in SLOTS if a < b and not (rect(a)[2] + 8 <= rect(b)[0] or rect(b)[2] + 8 <= rect(a)[0] or rect(a)[3] + 8 <= rect(b)[1] or rect(b)[3] + 8 <= rect(a)[1])]
    assert not gaps, f"layout boxes closer than 8 px: {gaps}"
    assert all(rect(n)[2] < W and rect(n)[3] < H for n in SLOTS), "a box leaves the layout"
    assert not any(rect(n)[2] > W * .9 and rect(n)[3] > H * .85 for n in SLOTS), "a box sits in the watermark corner"
    big = at.convert("RGB").resize((W * ZOOM, H * ZOOM), Image.NEAREST)
    with tempfile.TemporaryDirectory() as d:
        d = Path(d); inbox, out = d / "in", d / "out"; out.mkdir()
        names = cut(big, inbox)
        assert sorted(p.stem for p in inbox.glob("ui_*.png")) == sorted(SPEC), "cut did not write all 10 pieces"
        done, missing = ui_fit.run(inbox, out)
        assert not missing, f"ui_fit missing {missing}"
        bad = []
        for name, (w, h, corner) in SPEC.items():
            want = src[name].copy()
            if corner: want = ui_fit.enforce(want, corner, bar=name == "ui_bar")
            got = np.asarray(Image.open(out / f"{name}.png").convert("RGBA"))[::X, ::X]
            if not (np.array_equal(want[..., 3] > 0, got[..., 3] > 0) and np.array_equal(want[want[..., 3] > 0, :3], got[got[..., 3] > 0, :3])):
                bad.append(name)
        assert not bad, f"atlas round trip changed: {bad}"
    print(f"OK: atlas round trip matches the kit for all {len(SPEC)} pieces")


if __name__ == "__main__":
    args = sys.argv[1:]
    if "--layout" in args: print(layout())
    elif "--test" in args: test()
    elif args[:1] == ["cut"] and len(args) >= 2:
        names = cut(Image.open(args[1]), Path(args[2]) if len(args) > 2 else ART / "inbox")
        print("cut", len(names), "pieces ->", "inbox")
    else: print(__doc__)
