"""Turn a hand-made creature sheet (row 1 = 4 walk frames, row 2 = 3 attack frames, facing right, on a chroma key)
into the game's <kind>_move / <kind>_atk strips, then flags frames that leave the red style or come out mushy/noisy.

Rows are split here; keying, component extraction and the downscale to the cell are the sprite-gen engine's own
`prepare` / `extract` / `compose-atlas` stages. Only the final strip layout (frames side by side, as Draw expects) is ours.

usage: python wire.py <kind> [<kind> ...] [--sheet-dir DIR] [--art-dir DIR]
"""
import argparse, json, re, shutil, subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SG = ROOT / ".claude/skills/sprite-gen/.venv/Scripts/sprite-gen.exe"
CELL = {"ghoul": (32, 32), "spitter": (32, 32), "cultist": (32, 32), "ram": (32, 32), "behemoth": (64, 64)}  # normal mob 32, elite 64 (house size tiers)
KEY = {}  # all on green; name a kind here to key it on magenta
HEX = {"green": "#00FF00", "magenta": "#FF00FF"}
PALETTE = {"behemoth": 12}  # house colour caps: elite 12, normal mobs 8
STATES = (("move", 4), ("atk", 3))


def key_mask(img, key):
    a = np.asarray(img.convert("RGB")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (g > 150) & (r < 120) & (b < 120) if key == "green" else (r > 150) & (b > 150) & (g < 120)


def split_rows(sheet, key):
    """Cut between the two rows on the most key-filled line of the sheet's middle third."""
    bg = key_mask(sheet, key).mean(axis=1)
    h = sheet.height
    mid = h // 3 + int(np.argmax(bg[h // 3: 2 * h // 3]))
    return sheet.crop((0, 0, sheet.width, mid)), sheet.crop((0, mid, sheet.width, h))


def palette_warning(strip):
    """The creature style is blood red, maroon and near-black with cream teeth: flag a strip with much colour outside that."""
    img = np.asarray(strip.convert("RGBA")).astype(float) / 255
    op = img[..., 3] > .5
    a = img[op][:, :3]
    if len(a) == 0: return "empty"
    mx, mn = a.max(1), a.min(1); sat = (mx - mn) / np.maximum(mx, 1e-6)
    hue = np.zeros(len(a)); d = np.maximum(mx - mn, 1e-6); r, g, b = a.T
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    coloured = (sat > .35) & (mx > .3)
    off = coloured & (hue > 50) & (hue < 320)  # green, cyan, blue, violet
    grey = (sat < .15) & (mx > .35) & (mx < .85)  # mid greys read as off-style flats
    # the outline is a crisp 1-px dark line: judge the silhouette's edge pixels, so the rule holds at any creature size
    p = np.pad(op, 1); edge = op & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:])
    outline = (img[..., :3].max(-1)[edge] < .3).mean()  # shipped creatures: 91-100%
    notes = []
    if off.mean() > .05: notes.append(f"{off.mean():.0%} off-palette hue")
    if grey.mean() > .2: notes.append(f"{grey.mean():.0%} mid grey")
    if outline < .8: notes.append(f"broken outline (only {outline:.0%} of the silhouette edge is dark)")
    return ", ".join(notes)


def pixel_warning(cell):
    """Clean pixel art (the shipped minions): no soft alpha, 5-30 colours, 6-18% pixels with no same-colour neighbour."""
    a = np.asarray(cell.convert("RGBA")).astype(np.int64); op = a[..., 3] > 0
    if not op.any(): return "empty frame"
    soft = ((a[..., 3] > 0) & (a[..., 3] < 255)).sum() / op.sum()
    key = np.where(op, a[..., 0] * 65536 + a[..., 1] * 256 + a[..., 2], -1)
    colours = len(np.unique(key[op]))
    same = np.zeros_like(op)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): same |= np.roll(np.roll(key, dy, 0), dx, 1) == key
    lone = (op & ~same).sum() / op.sum()
    notes = []
    if soft > .02: notes.append(f"mushy edge ({soft:.0%} soft alpha)")
    if colours > 40: notes.append(f"mushy shading ({colours} colours)")
    if lone > .25: notes.append(f"noisy ({lone:.0%} lone pixels)")
    return ", ".join(notes)


def run(*args):
    out = subprocess.run([str(SG), *map(str, args)], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if out.returncode:
        sys.exit(f"sprite-gen {args[0]} failed:\n{out.stdout[-2000:]}\n{out.stderr[-2000:]}")
    return out.stdout


def wire(kind, sheet_dir, art_dir):
    w, h = CELL[kind]; key = KEY.get(kind, "green")
    sheet = Image.open(sheet_dir / f"{kind}_sheet.png").convert("RGBA")
    rd = HERE / f"run_{kind}"
    if rd.exists(): shutil.rmtree(rd)
    run("prepare", "--out-dir", rd, "--character-id", kind, "--request", HERE / f"{kind}.request.json",
        "--cell-width", w, "--cell-height", h, "--safe-margin", 0, "--chroma-key", HEX[key],  # feet on the bottom row, as Draw pivots
        "--fit-align-y", "bottom", "--fit-pixel-unfake", "--fit-palette-size", PALETTE.get(kind, 8))  # snap to the sheet's own pixel grid, one shared palette
    (rd / "raw").mkdir(exist_ok=True)
    for (state, _), part in zip(STATES, split_rows(sheet, key)):
        part.save(rd / "raw" / f"{state}.png")
    run("extract", "--run-dir", rd)
    run("compose-atlas", "--run-dir", rd)
    manifest = json.loads((rd / "frames" / "frames-manifest.json").read_text(encoding="utf-8"))
    for warn in manifest.get("warnings", []): print(f"ENGINE WARNING {kind}: {warn}")
    # frames the engine had to shrink (kCentroid) to fit the cell: blended pixels, and a size jump if only some were
    for state, n in STATES:
        for warn in manifest.get("warnings", []):
            if m := re.match(rf"{state}: native logical exceeds the physical cap .*capped frames \(reroll candidates\): (.*)", str(warn)):
                capped = [c.split(":")[0] for c in m.group(1).split(", ")]
                for i in capped: print(f"PIXEL WARNING {kind}_{state} frame {i}: drawn bigger than the cell, shrunk to fit (blended pixels)")
                if len(capped) < n: print(f"PIXEL WARNING {kind}_{state}: only frames {','.join(capped)} of {n} were shrunk, so the size jumps mid-animation")
    for state, n in STATES:
        row = next(r for r in manifest["rows"] if r.get("state") == state)
        files = [rd / f for f in row["files"]]  # manifest paths are relative to the run dir
        assert len(files) == n, f"{kind} {state}: {len(files)} frames, want {n}"
        strip = Image.new("RGBA", (w * n, h))
        for i, f in enumerate(files):
            cell = Image.open(f).convert("RGBA")
            assert cell.size == (w, h), f"{f} is {cell.size}, want {(w, h)}"
            strip.alpha_composite(cell, (i * w, 0))
            if (warn := pixel_warning(cell)): print(f"PIXEL WARNING {kind}_{state} frame {i}: {warn}")
        strip.save(art_dir / f"{kind}_{state}.png")
        # how much of the cell the figure fills: far under means the sheet was drawn on a smaller grid than asked
        tall = max(Image.open(f).getbbox()[3] - Image.open(f).getbbox()[1] for f in files)
        if tall < .6 * h: print(f"GRID WARNING {kind}_{state}: tallest frame {tall}px of a {h}px cell (sheet grid smaller than asked?)")
        if (warn := palette_warning(strip)): print(f"STYLE WARNING {kind}_{state}: {warn}")
        print(f"{kind}_{state}: {n} x {w}x{h} -> {art_dir / f'{kind}_{state}.png'}")


if __name__ == "__main__":
    sys.stdout.reconfigure(errors="replace")  # engine warnings carry characters a cp949 console cannot print
    ap = argparse.ArgumentParser()
    ap.add_argument("kinds", nargs="+")
    ap.add_argument("--sheet-dir", type=Path, default=HERE)
    ap.add_argument("--art-dir", type=Path, default=ROOT / "Assets/Resources/Art")
    a = ap.parse_args()
    for k in a.kinds: wire(k, a.sheet_dir, a.art_dir)
