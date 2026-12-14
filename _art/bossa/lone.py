# lone-px count per delivered strip (px whose 8 neighbours all differ in colour)
import glob, sys
from PIL import Image
for f in sorted(glob.glob(sys.argv[1])):
    im = Image.open(f).convert('RGBA'); W, H = im.size; p = im.load(); n = 0
    for y in range(H):
        for x in range(W):
            c = p[x, y]
            if c[3] and all(not (0 <= x + dx < W and 0 <= y + dy < H) or p[x + dx, y + dy] != c for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy): n += 1
    print(f.split('\\')[-1].split('/')[-1], n)
