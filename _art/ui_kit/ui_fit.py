"""Gemini UI pieces (_art/inbox/ui_*.png, drawn on the grid in GEMINI_TASK.md, upscaled, on #00ff00) -> game 9-slice frames.
For each piece: key out green, crop to the element, sample the centre of every grid cell down to the exact spec size, make alpha
hard, then ENFORCE the 9-slice rules whatever was drawn (uniform edge strips, flat interior) and save at 2x into Resources/Art.
With D = 2 the 2x file carries real 2x detail (one texel per art pixel), so the UI is twice the spec resolution.
SPEC is the contract shared with GEMINI_TASK.md and Ui.Cuts in Core.cs (Cuts = corner x2). Change all three together.

usage: python ui_fit.py [inbox_dir] [out_dir]          self-test: python ui_fit.py --test
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

ART = Path(__file__).resolve().parents[1]
ROOT = ART.parent
# name: (W, H, corner l r t b or None for crests)
SPEC = {
    "ui_panel": (32, 36, (9, 9, 13, 9)), "ui_card": (32, 40, (9, 9, 9, 9)), "ui_card_crest": (17, 11, None),
    "ui_slot": (16, 16, (4, 4, 4, 4)), "ui_tooltip": (16, 16, (5, 5, 5, 5)),
    "ui_button": (32, 14, (6, 6, 5, 5)), "ui_button_hover": (32, 14, (6, 6, 5, 5)),
    "ui_plaque": (40, 14, (8, 8, 5, 5)), "ui_plaque_crest": (13, 8, None), "ui_bar": (64, 10, (11, 8, 4, 2)),
}
FILL = (39, 14, 20, 238)  # = draw_kit F
X = 2  # the shipped PNG is the spec grid x2 (Ui.Cuts in Core.cs are corner x2)
D = 2  # art pixels per spec cell: UI keeps Gemini's finer detail (D = X: one shipped texel per art pixel); D = 1 snaps to the spec grid


def key(rgb):
    r, g, b = (rgb[..., i].astype(int) for i in range(3))
    # green-leaning pixels are background too: Gemini's soft edges blend the key into the art
    return ~((g > 150) & (r < 130) & (b < 130) & (g - np.maximum(r, b) > 60)) & ~((g > r + 24) & (g > b + 24))


def fit(img, W, H):
    rgb = np.asarray(img.convert("RGB"))
    fg = key(rgb)
    ys, xs = np.where(fg)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    bw, bh = (x1 - x0) / W, (y1 - y0) / H
    out = np.zeros((H, W, 4), np.uint8)
    for j in range(H):
        for i in range(W):  # the centre of each art pixel; a 3x3 vote keeps a stray edge pixel from winning
            cx, cy = int(x0 + (i + .5) * bw), int(y0 + (j + .5) * bh)
            win = fg[max(cy - 1, 0):cy + 2, max(cx - 1, 0):cx + 2]
            if win.mean() >= .5:
                out[j, i, :3] = rgb[cy, cx]; out[j, i, 3] = 255
    return out


def enforce(a, corner, bar=False):
    H, W = a.shape[:2]
    l, r, t, b = corner
    mx, my = (l + W - r) // 2, (t + H - b) // 2
    if bar:  # the track repeats along x through the whole height
        a[:, l:W - r] = a[:, mx:mx + 1]
        return a
    a[:t, l:W - r] = a[:t, mx:mx + 1]
    a[H - b:, l:W - r] = a[H - b:, mx:mx + 1]
    a[t:H - b, :l] = a[my:my + 1, :l]
    a[t:H - b, W - r:] = a[my:my + 1, W - r:]
    a[t:H - b, l:W - r] = FILL
    return a


def hover_from(a):
    o = a.astype(float); r, g, b = o[..., 0], o[..., 1], o[..., 2]
    warm = (r > 110) & (r > b + 40) & (a[..., 3] > 0)
    o[warm, :3] = np.minimum(o[warm, :3] * 1.25 + 20, 255)
    return o.astype(np.uint8)


def run(inbox, out):
    done, missing = [], []
    for name, (W, H, corner) in SPEC.items():
        src = inbox / f"{name}.png"
        if not src.exists():
            if name == "ui_button_hover" and (out / "ui_button.png").exists() and "ui_button" in done:
                Image.fromarray(hover_from(np.asarray(Image.open(out / "ui_button.png")))).save(out / f"{name}.png"); done.append(name + " (derived)")
            else:
                missing.append(name)
            continue
        a = fit(Image.open(src), W * D, H * D)
        if corner: a = enforce(a, tuple(c * D for c in corner), bar=name == "ui_bar")
        Image.fromarray(a).resize((W * X, H * X), Image.NEAREST).save(out / f"{name}.png")
        done.append(name)
    return done, missing


def selftest():
    """Every hand-drawn kit piece, upscaled 16x with a little jitter onto green, must come back pixel-identical."""
    import tempfile
    kit = ART / "ui_kit/final"
    with tempfile.TemporaryDirectory() as d:
        d = Path(d); inbox, out = d / "in", d / "out"; inbox.mkdir(); out.mkdir()
        for name, (W, H, _) in SPEC.items():
            a = np.asarray(Image.open(kit / f"{name}.png").convert("RGBA"))[::X, ::X].copy()
            a[a[..., 3] > 0, 3] = 255  # Gemini delivers opaque art; the kit's translucent fill would blend into the test's green
            big = Image.fromarray(a).resize((W * 16, H * 16), Image.NEAREST)
            bg = Image.new("RGBA", (W * 16 + 70, H * 16 + 64), (0, 255, 0, 255)); bg.alpha_composite(big, (37, 30))
            bg.convert("RGB").save(inbox / f"{name}.png")
        run(inbox, out)
        bad = []
        for name, (W, H, corner) in SPEC.items():
            want = np.asarray(Image.open(kit / f"{name}.png").convert("RGBA"))[::X, ::X].copy()
            if corner: want = enforce(want, corner, bar=name == "ui_bar")
            got = np.asarray(Image.open(out / f"{name}.png").convert("RGBA"))[::X, ::X]  # blocky kit art: the finer grid must not change it
            if not (np.array_equal(want[..., 3] > 0, got[..., 3] > 0) and np.array_equal(want[want[..., 3] > 0, :3], got[got[..., 3] > 0, :3])):
                bad.append(name)
        assert not bad, f"ui_fit self-test changed: {bad}"
        print("ui_fit self-test OK:", len(SPEC), "pieces round-trip")


if __name__ == "__main__":
    if "--test" in sys.argv:
        selftest(); sys.exit(0)
    inbox = Path(sys.argv[1]) if len(sys.argv) > 1 else ART / "inbox"
    out = Path(sys.argv[2]) if len(sys.argv) > 2 else ROOT / "Assets/Resources/Art"
    done, missing = run(inbox, out)
    print("UI in game:", ", ".join(done) or "none", "| missing:", ", ".join(missing) or "none")
