"""Snap a Gemini backdrop to its art-pixel grid and a 16-colour palette, then write it as the game's depth plate.

usage: python snap_plate.py <name> <image> [--grid 512x288] [--colors 16]
writes Assets/StreamingAssets/Depth/<name>.png (DepthScenery draws it with point filtering)
"""
import argparse
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]

ap = argparse.ArgumentParser()
ap.add_argument("name"); ap.add_argument("image", type=Path)
ap.add_argument("--grid", default="512x288"); ap.add_argument("--colors", type=int, default=16)
a = ap.parse_args()
gw, gh = map(int, a.grid.split("x"))
src = np.asarray(Image.open(a.image).convert("RGB"))
# sample the centre of each art pixel: no blending across block edges
ys = ((np.arange(gh) + .5) * src.shape[0] / gh).astype(int)
xs = ((np.arange(gw) + .5) * src.shape[1] / gw).astype(int)
img = Image.fromarray(src[ys][:, xs]).quantize(a.colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
dst = ROOT / "Assets/StreamingAssets/Depth" / f"{a.name}.png"
img.save(dst)
n = len(img.getcolors(1 << 16))
assert img.size == (gw, gh) and n <= a.colors, (img.size, n)
print(f"{dst.name}: {gw}x{gh}, {n} colours")
