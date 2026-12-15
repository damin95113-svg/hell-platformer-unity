"""Cuts the Gemini event-prop images (_art/GEMINI_EVENTS.md) into game sheets.

python _art/events/slice_events.py            # reads _art/inbox/events/*.png, writes Assets/Resources/Art/<name>.png (+ .meta)
python _art/events/slice_events.py --test     # self-check on a synthetic image, writes nothing to Assets
Each image: flat green background, N frames side by side. Every frame is cropped to its art, scaled (nearest) to fit the
cell from sheets_items.txt and stood bottom-centre in it, so the frames line up.
"""
import sys, uuid, shutil
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SHEETS = {"ev_mirror": (96, 128, 2), "ev_spring": (192, 176, 2), "hub_banner": (48, 192, 1)}  # cell w, h, frames

def key(im):
    im = im.convert("RGBA"); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if g > 150 and r < 120 and b < 120 and g > r + 60 and g > b + 60: px[x, y] = (0, 0, 0, 0)
    return im

def cut(im, cw, ch, n):
    im = key(im); out = Image.new("RGBA", (cw * n, ch), (0, 0, 0, 0)); part = im.width / n
    for i in range(n):
        f = im.crop((round(i * part), 0, round((i + 1) * part), im.height)); box = f.getbbox()
        if box is None: raise SystemExit(f"frame {i + 1} is empty")
        f = f.crop(box); k = min(cw / f.width, ch / f.height)
        f = f.resize((max(1, round(f.width * k)), max(1, round(f.height * k))), Image.NEAREST)
        out.alpha_composite(f, (i * cw + (cw - f.width) // 2, ch - f.height))
    return out

def write(name, sheet):
    dst = ROOT / "Assets/Resources/Art" / f"{name}.png"; sheet.save(dst)
    meta = dst.with_suffix(".png.meta")
    if not meta.exists():  # same import settings as the other prop sheets, a fresh guid
        src = (ROOT / "Assets/Resources/Art/coffer.png.meta").read_text(encoding="utf-8").splitlines()
        meta.write_text("\n".join(f"guid: {uuid.uuid4().hex}" if l.startswith("guid:") else l for l in src) + "\n", encoding="utf-8")
    print("wrote", dst.relative_to(ROOT))

def test():
    im = Image.new("RGB", (400, 300), (0, 255, 0))
    for i, c in enumerate([(200, 40, 40), (40, 40, 200)]):
        for y in range(60, 290):
            for x in range(40 + i * 200, 160 + i * 200): im.putpixel((x, y), c)
    s = cut(im, 96, 128, 2)
    assert s.size == (192, 128), s.size
    assert s.getpixel((48, 127))[3] == 255 and s.getpixel((144, 127))[3] == 255, "frames stand on the bottom edge"
    assert s.getpixel((0, 0))[3] == 0, "green is keyed out"
    print("test ok")

if __name__ == "__main__":
    if "--test" in sys.argv: test(); sys.exit()
    found = 0
    for name, (cw, ch, n) in SHEETS.items():
        src = ROOT / "_art/inbox/events" / f"{name}.png"
        if src.exists(): write(name, cut(Image.open(src), cw, ch, n)); found += 1
        else: print("missing", src.relative_to(ROOT))
    if found == 0: sys.exit(1)
