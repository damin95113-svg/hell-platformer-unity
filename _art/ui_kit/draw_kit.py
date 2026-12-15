"""Hand-placed pixel UI kit for Hell Coup (no generator). Draws every piece at 1x, saves at 2x nearest so one art pixel
matches a world pixel (world 480x270 shown on the 960x540 UI). Edge strips are uniform so IMGUI 9-slice stretching never
smears; ornaments live in corners or in separate *_crest sprites that Ui.Skin draws over the top centre.
Borders printed here (already doubled) must match Ui.Cuts in Assets/Scripts/Core.cs.

usage: python draw_kit.py [out_dir]   (default: ./final, plus _contact.png)
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent / "final"
X = 2  # export scale
P = {  # charcoal stone, antique gold filigree, crimson gems and wells
    "O": (7, 2, 4), "a": (39, 38, 42), "b": (58, 58, 64), "c": (88, 86, 94), "d": (26, 25, 30),
    "g": (122, 90, 48), "G": (205, 169, 118), "Y": (246, 222, 160),
    "r": (116, 13, 36), "R": (196, 24, 48), "y": (255, 92, 92),
    "h": (74, 15, 36), "H": (116, 13, 36), "J": (196, 24, 48),
    "W": (232, 220, 192), "w": (160, 146, 120),
    "F": (39, 14, 20),
}
FILL_A = 238


def canvas(w, h):
    return np.zeros((h, w, 4), np.uint8)


def put(a, x, y, k):
    if 0 <= y < a.shape[0] and 0 <= x < a.shape[1]:
        a[y, x] = (*P[k], FILL_A if k == "F" else 255)


def stamp(a, x0, y0, rows, flip=False):
    for j, row in enumerate(rows):
        if flip: row = row[::-1]
        for i, k in enumerate(row):
            if k != ".": put(a, x0 + i, y0 + j, k)


def ring(a, x0, y0, x1, y1, k):
    for x in range(x0, x1 + 1): put(a, x, y0, k); put(a, x, y1, k)
    for y in range(y0, y1 + 1): put(a, x0, y, k); put(a, x1, y, k)


def frame(w, h, top=0, gold=True, heavy=True):
    """Bevelled obsidian frame: outline, lit top-left / dark bottom-right stone, gold inner line, dark gap, fill.
    top = empty rows above the stone (room for horns)."""
    a = canvas(w, h)
    x0, y0, x1, y1 = 0, top, w - 1, h - 1
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): put(a, x, y, "F")
    ring(a, x0, y0, x1, y1, "O")
    layers = ["b", "a"] if heavy else ["a"]
    for i, k in enumerate(layers, 1):
        ring(a, x0 + i, y0 + i, x1 - i, y1 - i, k)
    i = len(layers)
    # bevel light on the outer stone: top and left lit, bottom and right shaded
    for x in range(x0 + 1, x1): put(a, x, y0 + 1, "c")
    for y in range(y0 + 1, y1): put(a, x0 + 1, y, "c")
    for x in range(x0 + 1, x1): put(a, x, y1 - 1, "d")
    for y in range(y0 + 1, y1): put(a, x1 - 1, y, "d")
    n = i + 1
    if gold:
        ring(a, x0 + n, y0 + n, x1 - n, y1 - n, "G")
        for x in range(x0 + n, x1 - n + 1): put(a, x, y0 + n, "Y")
        for x in range(x0 + n, x1 - n + 1): put(a, x, y1 - n, "g")
        for y in range(y0 + n + 1, y1 - n): put(a, x1 - n, y, "g")
        n += 1
    ring(a, x0 + n, y0 + n, x1 - n, y1 - n, "O")
    return a, n + 1  # ring thickness


HORN = [  # gold crown spike rising above a window's top corner (5 rows, base on the stone)
    "....O....",
    "...OGO...",
    "..OGYgO..",
    ".OGYRggO.",
    "OGGRyrggO",
]
FILIGREE = [  # top-left corner of a heavy frame, 9x9: gem on the corner, gold scrolls along both edges
    "OOOOOOOOO",
    "OgGGGGYGG",
    "OGRRgGGOO",
    "OGRygG...",
    "OGggOGY..",
    "OGG.YgG..",
    "OYG..Gg..",
    "OGO......",
    "OGO......",
]
STUD = [".g.", "gYg", ".g."]
GEM = ["..g..", ".gRg.", "gRyrg", ".grg.", "..g.."]


def flips(a, rows, top):
    h, w = a.shape[:2]
    n, m = len(rows), len(rows[0])
    stamp(a, 0, top, rows); stamp(a, w - m, top, rows, flip=True)
    stamp(a, 0, h - n, rows[::-1]); stamp(a, w - m, h - n, rows[::-1], flip=True)


def corners(a, thick, top, horns=True, studs=True, cracks=True):
    h, w = a.shape[:2]
    if horns:
        stamp(a, 0, 0, HORN); stamp(a, w - 9, 0, HORN, flip=True)
    if studs:
        flips(a, FILIGREE, top)


SKULL = [  # card crest, 17x11: crimson diamond gem in a winged gold setting
    "........O........",
    ".......OGO.......",
    "O.....OGRgO.....O",
    "GO...OGRyrgO...OG",
    "OGGOOGRyRrrgOOGgO",
    ".OGYGRyRRrrrgGgO.",
    "..OGggRRrrrhggO..",
    "...OOOgrrrhgOOO..",
    "......OgrhgO.....",
    ".......OghO......",
    "........OO.......",
]
SMALL_SKULL = [  # nameplate crest, 13x8: small crimson gem with gold wings
    "......O......",
    ".....OGO.....",
    "O...OGRgO...O",
    "GOOOGRyrgOOOG",
    "OGYGRRrrhgGgO",
    ".OOOgRrhgOOO.",
    "....OgrhO....",
    ".....OOO.....",
]


def save(a, name, made):
    Image.fromarray(a).resize((a.shape[1] * X, a.shape[0] * X), Image.NEAREST).save(OUT / f"{name}.png")
    made.append(name)


def hover(a):
    o = a.astype(float)
    m = np.all(a[..., :3] == P["F"], axis=-1) & (a[..., 3] > 0)
    o[m, :3] = (92, 14, 30)  # the well lights up crimson like a pressed rune
    for k, (f, add) in {"G": (1.15, 20), "Y": (1.0, 0), "g": (1.35, 30), "R": (1.0, 40), "r": (1.4, 40), "c": (1.2, 18)}.items():
        m = np.all(a[..., :3] == P[k], axis=-1) & (a[..., 3] > 0)
        o[m, :3] = np.minimum(o[m, :3] * f + add, 255)
    return o.astype(np.uint8)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    made, cuts = [], {}

    # panel: big windows. horns rise 4 px above the stone
    a, t = frame(32, 36, top=4); corners(a, t, 4)
    save(a, "ui_panel", made); cuts["ui_panel"] = (9, 9, 13, 9)

    # card: item choice card, crest drawn apart
    a, t = frame(32, 40); corners(a, t, 0, horns=False)
    save(a, "ui_card", made); cuts["ui_card"] = (9, 9, 9, 9)
    c = canvas(17, 11); stamp(c, 0, 0, SKULL); save(c, "ui_card_crest", made)

    # slot: recessed well, dark bevel reversed (lit bottom-right reads as sunken)
    a = canvas(16, 16)
    for y in range(16):
        for x in range(16): put(a, x, y, "F")
    ring(a, 0, 0, 15, 15, "O"); ring(a, 1, 1, 14, 14, "b")
    for x in range(1, 15): put(a, x, 1, "d"); put(a, x, 14, "c")
    for y in range(1, 15): put(a, 1, y, "d"); put(a, 14, y, "c")
    ring(a, 2, 2, 13, 13, "O")
    for (x, y) in [(0, 0), (15, 0), (0, 15), (15, 15)]: put(a, x, y, "G")
    save(a, "ui_slot", made); cuts["ui_slot"] = (4, 4, 4, 4)

    # tooltip: light frame for small boxes, bubbles and toasts
    a, t = frame(16, 16, heavy=False)
    for (x, y) in [(1, 1), (14, 1), (1, 14), (14, 14)]: put(a, x, y, "Y")
    save(a, "ui_tooltip", made); cuts["ui_tooltip"] = (5, 5, 5, 5)

    # button: stone plate with horn nubs on both ends, gold rim
    a, t = frame(32, 14, gold=True, heavy=False)
    nub = ["O..", "gO.", "RgO", "yRg", "RgO", "gO.", "O.."]
    for side in (0, 1):
        stamp(a, 0 if side == 0 else 29, 3, nub, flip=side == 1)
    save(a, "ui_button", made); save(hover(a), "ui_button_hover", made); cuts["ui_button"] = cuts["ui_button_hover"] = (6, 6, 5, 5)

    # plaque: title plate, small skull crest apart, gold studs at the ends
    a, t = frame(40, 14, heavy=False)
    stamp(a, 2, 4, GEM); stamp(a, 33, 4, GEM)
    save(a, "ui_plaque", made); cuts["ui_plaque"] = (8, 8, 5, 5)
    c = canvas(13, 8); stamp(c, 0, 0, SMALL_SKULL); save(c, "ui_plaque_crest", made)

    # bar: boss health frame, skull cap left, spike cap right, empty track
    a = canvas(64, 13)
    for y in range(3, 10):
        for x in range(9, 58): put(a, x, y, "F")
    for x in range(9, 58): put(a, x, 2, "O"); put(a, x, 3, "c"); put(a, x, 9, "d"); put(a, x, 10, "O")
    for x in range(9, 58): put(a, x, 4, "O"); put(a, x, 8, "O")
    stamp(a, 0, 1, [  # gem socket cap: stone block, gold ring, crimson gem
        "OOOOOOOOOO.",
        "OcccccccbO.",
        "OcGGGGGGaOO",
        "OcGRRRrGaOc",
        "OcGRyRrGaOO",
        "OcGRRrhGaO.",
        "OcGrrhhGaO.",
        "ObGGGGGgdO.",
        "OOOOOOOOOO.",
    ])
    stamp(a, 58, 1, [
        "O......",
        "cO.....",
        "cGO....",
        "cGGOO..",
        "bGyRGO.",
        "bGGOO..",
        "aGO....",
        "aO.....",
        "O......",
    ])
    a = a[1:11]  # trim to the drawn rows so the art touches all four edges (ui_fit.py rule)
    save(a, "ui_bar", made); cuts["ui_bar"] = (11, 8, 4, 2)

    # contact sheet on grey + a stretched preview of each frame
    ims = [Image.open(OUT / f"{n}.png").convert("RGBA") for n in made]
    S, x, y, rh = 3, 8, 8, 0
    sheet = Image.new("RGBA", (900, 700), (96, 92, 100, 255))
    for im in ims:
        im = im.resize((im.width * S, im.height * S), Image.NEAREST)
        if x + im.width > 900: x, y, rh = 8, y + rh + 8, 0
        sheet.alpha_composite(im, (x, y)); x += im.width + 8; rh = max(rh, im.height)
    sheet.crop((0, 0, 900, y + rh + 8)).save(OUT / "_contact.png")
    for n, c in cuts.items():
        print(n, "cut x2 =", tuple(v * X for v in c))


if __name__ == "__main__":
    main()
