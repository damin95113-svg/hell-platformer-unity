# Artboards of every in-game image, one PNG per group: python _art/artboards/make.py
# Frames are cut the way Draw.Get does (Core.cs): manifest cell width, bottom row, else height x height.
import glob, io, os, re
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
ART = os.path.join(ROOT, 'Assets', 'Resources', 'Art')
OUT = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(ROOT, 'Assets', 'Resources', 'Fonts', 'NotoSansKR-Regular.otf')
W, M, GAP = 2000, 32, 4

manifest = {}
for f in glob.glob(os.path.join(ART, 'sheets_*.txt')):
    for line in open(f, encoding='utf-8'):
        a = line.split()
        if len(a) >= 3 and not a[0].startswith('#') and a[1].isdigit() and a[2].isdigit():
            manifest[a[0]] = (int(a[1]), int(a[2]), 'x2' in a[3:])

# (file, title, target cell px, max scale, wrap)
GROUPS = [
    ('01_player_npc', '플레이어 · NPC', 160, 4),
    ('02_minions', '일반 몬스터', 112, 4),
    ('03_elites', '엘리트 (라이더 · 해골 · 고블린/트롤)', 224, 2),
    ('04_bosses', '보스', 224, 3),
    ('05_projectiles', '투사체 (shot_*)', 72, 6),
    ('06_fx', '이펙트 (fx_*)', 128, 4),
    ('07_props_devices', '프롭 · 장치', 224, 4),
    ('08_pickups_icons', '픽업 · 아이콘', 48, 4),
    ('09_ui', 'UI 프레임 (9-slice, 통째로)', 192, 4),
    ('10_world', '타일 · 배경 · 타이틀 · 깊이 장면', 64, 2),
    ('11_tarot', '타로 아틀라스 (128×208 칸, 8×3)', 1024, 1),
    ('99_misc', '기타 (분류 안 됨)', 96, 4),
]
MINIONS = 'imp bat archer hound mage eye brute slime spitter smallimp ghoul ram cultist behemoth'.split()
PROPS = 'altar chest statue door stall chandelier circle dtable coffer brazier barrel sign rift colossus'.split()

def group(name):
    base = name.split('_')[0]
    if base in ('player', 'npc'): return '01_player_npc'
    if base in MINIONS: return '02_minions'
    if base in ('rider', 'skull', 'goblin', 'troll'): return '03_elites'
    if base == 'boss' or name == 'furfur_trident': return '04_bosses'
    if base == 'shot': return '05_projectiles'
    if base == 'fx': return '06_fx'
    if name in PROPS or base == 'dev': return '07_props_devices'
    if base in ('pk', 'icon') or name in ('ui_gold', 'ui_soul', 'ui_blood'): return '08_pickups_icons'
    if base == 'ui': return '09_ui'
    if base in ('tiles', 'bg', 'title', 'depth'): return '10_world'
    if base == 'tarot': return '11_tarot'
    return '99_misc'

def frames(name, im):
    """Cells as Draw.Get cuts them; UI frames, depth scenes and tarot atlases are drawn whole."""
    if name.startswith(('ui_', 'depth_', 'tarot_')) and name not in manifest: return [im], im.size, ''
    cw, ch, x2 = manifest.get(name, (im.height, im.height, False))
    ch = min(ch, im.height)
    n = max(1, im.width // cw)
    return [im.crop((i * cw, im.height - ch, (i + 1) * cw, im.height)) for i in range(n)], (cw, ch), ' · x2' if x2 else ''

assets = []
for p in sorted(glob.glob(os.path.join(ART, '*.png'))):
    assets.append((os.path.basename(p)[:-4], Image.open(p).convert('RGBA')))
for p in sorted(glob.glob(os.path.join(ROOT, 'Assets', 'StreamingAssets', 'Depth', '*.png'))):
    assets.append(('depth_' + os.path.basename(p)[:-4], Image.open(p).convert('RGBA')))
for p in sorted(glob.glob(os.path.join(ROOT, 'Assets', 'Resources', 'Tarot', '*.bytes'))):
    assets.append(('tarot_' + os.path.basename(p)[:-6].replace('tarot_atlas_', '').replace('_1x', ''), Image.open(io.BytesIO(open(p, 'rb').read())).convert('RGBA')))

f_title = ImageFont.truetype(FONT, 40)
f_label = ImageFont.truetype(FONT, 17)

def checker(w, h, s=8, light=False):
    c = Image.new('RGBA', (w, h), (200, 196, 188, 255) if light else (44, 44, 52, 255))
    d = ImageDraw.Draw(c)
    for y in range(0, h, s):
        for x in range((y // s % 2) * s, w, 2 * s):
            d.rectangle((x, y, x + s - 1, y + s - 1), fill=(214, 210, 202, 255) if light else (54, 54, 64, 255))
    return c

def card(name, im, target, smax):
    fr, (cw, ch), tag = frames(name, im)
    s = max(1, min(smax, target // max(cw, ch)))
    aura = name.endswith('_aura')  # near-black shadow masks: light backdrop, 1x so 104 frames stay compact
    if aura: s = 1
    while s > 1 and cw * s > W - 2 * M: s -= 1
    fw, fh = cw * s + GAP, ch * s + GAP
    cols = min(len(fr), 6 if aura else max(1, (W - 2 * M) // fw))
    rows = -(-len(fr) // cols)
    label = f'{name}  ·  {cw}×{ch}  ·  {len(fr)}프레임  ·  ×{s}{tag}'
    if name == 'fx_circle': label += '  (Dissolve 채널 데이터)'
    if aura: label += '  (어두운 오라 마스크)'
    if name.startswith('depth_'): label += '  (StreamingAssets/Depth)'
    lw = int(f_label.getlength(label)) + 4
    w, h = max(cols * fw, lw), 26 + rows * fh
    c = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(c).text((0, 0), label, font=f_label, fill=(220, 214, 200, 255))
    for i, f in enumerate(fr):
        x, y = i % cols * fw, 26 + i // cols * fh
        cell = checker(cw * s, ch * s, light=aura)
        cell.alpha_composite(f.resize((cw * s, ch * s), Image.NEAREST))
        c.paste(cell, (x, y))
    return c

placed = 0
by = {}
for name, im in assets:
    by.setdefault(group(name), []).append((name, im))
for key, title, target, smax in GROUPS:
    items = by.get(key, [])
    if not items:
        continue
    cards = [card(n, im, target, smax) for n, im in items]
    pos, x, y, rowh = [], M, M + 64, 0
    for c in cards:  # shelf packing, left to right
        if x > M and x + c.width > W - M:
            x, y, rowh = M, y + rowh + 28, 0
        pos.append((x, y)); x += c.width + 28; rowh = max(rowh, c.height)
    bw = max(W, max(px + c.width for (px, _), c in zip(pos, cards)) + M)
    board = Image.new('RGBA', (bw, y + rowh + M), (24, 22, 28, 255))
    ImageDraw.Draw(board).text((M, M - 8), f'{title}  —  {len(items)}개', font=f_title, fill=(240, 200, 150, 255))
    for (px, py), c in zip(pos, cards):
        board.alpha_composite(c, (px, py))
    board.convert('RGB').save(os.path.join(OUT, key + '.png'))
    placed += len(items)
    print(f'{key}: {len(items)} -> {board.size}')

assert placed == len(assets), (placed, len(assets))
missing = sorted(n for n in manifest if not os.path.exists(os.path.join(ART, n + '.png')))
print(f'placed {placed}/{len(assets)}; in manifests but no PNG: {" ".join(missing)}')
