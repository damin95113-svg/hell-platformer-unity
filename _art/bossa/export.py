# Depth-keyed export of the pixelcore capture (bosses/shots/sheet.png + sheet_depth.png, 1x) into transparent strips,
# the manifest, and a 4x contact sheet. Usage: python export.py
import os, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Art'))
NAMES = ['bael', 'paimon', 'asmodeus', 'astaroth', 'amon']
C = 64

fin = Image.open(os.path.join(HERE, 'bosses', 'shots', 'sheet.png')).convert('RGB')
dep = Image.open(os.path.join(HERE, 'bosses', 'shots', 'sheet_depth.png')).convert('RGB')
PX, PY = 96, 88
assert fin.size == (PX * 4, PY * 5) and dep.size == fin.size, fin.size
full = Image.new('RGBA', fin.size)
fp, dp, fl = fin.load(), dep.load(), full.load()
for y in range(fin.size[1]):
    for x in range(fin.size[0]):
        if sum(dp[x, y]) > 0:
            fl[x, y] = fp[x, y] + (255,)
# crop each slot's bottom-centred 64x64 cell; report anything drawn outside it (clipped art)
W, H = C * 4, C * 5
key = Image.new('RGBA', (W, H))
clip = []
for r in range(5):
    for c in range(4):
        x0, y0 = c * PX + (PX - C) // 2, r * PY + PY - C
        slot = full.crop((c * PX, r * PY, (c + 1) * PX, (r + 1) * PY)); total = sum(1 for a in slot.getdata(0) if True) and sum(1 for px in slot.getdata() if px[3])
        cell = full.crop((x0, y0, x0 + C, y0 + C)); inside = sum(1 for px in cell.getdata() if px[3])
        if total != inside: clip.append(f'r{r}c{c}: {total - inside} px outside the cell')
        key.paste(cell, (c * C, r * C))
print('clipped:', clip or 'none')
kp = key.load()

# clean: drop opaque px with no opaque 4-neighbour (stray specks)
stray = 0
for y in range(H):
    for x in range(W):
        if kp[x, y][3] and not any(0 <= x + dx < W and 0 <= y + dy < H and kp[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            kp[x, y] = (0, 0, 0, 0); stray += 1

# the engine lights the figure outline too (uneven dark px on the rim): snap dark rim px to the bible outline #14090e
rim = 0
for y in range(H):
    for x in range(W):
        c = kp[x, y]
        if c[3] and sum(c[:3]) < 150 and any(not (0 <= x + dx < W and 0 <= y + dy < H) or not kp[x + dx, y + dy][3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            kp[x, y] = (0x14, 0x09, 0x0e, 255); rim += 1
print('rim px snapped to outline:', rim)

os.makedirs(OUT, exist_ok=True)
lines, report = [], []
for r, n in enumerate(NAMES):
    for k, kind in enumerate(['idle', 'atk']):
        strip = key.crop((k * 2 * C, r * C, (k * 2 + 2) * C, (r + 1) * C))
        name = f'boss_{n}_{kind}'
        strip.save(os.path.join(OUT, name + '.png'))
        lines.append(f'{name} {C} {C}')
        for i in range(2):
            cell = strip.crop((i * C, 0, (i + 1) * C, C)); bb = cell.getbbox()
            report.append(f'{name}[{i}] bbox={bb} feet_on_bottom={bb[3] == C} cx={(bb[0] + bb[2]) / 2:.1f}')
with open(os.path.join(OUT, 'sheets_bossa.txt'), 'w', newline='\n') as fh:
    fh.write('# bossa: Solomon bosses (pixelcore). idle x2 (breath), atk x2 (0 wind-up telegraph, 1 strike). Facing right, bottom-centre pivot.\n')
    fh.write('\n'.join(lines) + '\n')

# 4x contact sheet on dark wine
S = 4
cs = Image.new('RGBA', (W * S + 16, H * S + 16), (42, 15, 28, 255))
big = key.resize((W * S, H * S), Image.NEAREST)
cs.alpha_composite(big, (8, 8))
cs.save(os.path.join(HERE, 'contact.png'))
print('stray removed:', stray)
print('\n'.join(report))
