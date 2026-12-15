# Gemini 프롬프트 — 지옥 아이템 아이콘 57종 + 태그 아이콘 8종 (아틀라스 3장)

**사용법**
1. Gemini에서 **새 채팅**을 열어요.
2. 레이아웃 이미지 [`_art/GEMINI_icons_a_layout.png`](GEMINI_icons_a_layout.png)를 첨부하고, 아래 **프롬프트 A**를 그대로 붙여 넣어요. 나온 그림을 `_art/inbox/icons_a.png`로 저장해요.
3. **같은 채팅**에서 레이아웃 이미지 [`_art/GEMINI_icons_b_layout.png`](GEMINI_icons_b_layout.png)를 첨부하고 **프롬프트 B**를 붙여 넣어요. 나온 그림을 `_art/inbox/icons_b.png`로 저장해요.
4. 같은 채팅에서 [`_art/GEMINI_icons_c_layout.png`](GEMINI_icons_c_layout.png)를 첨부하고 **프롬프트 C**를 붙여 넣어요. 나온 그림을 `_art/inbox/icons_c.png`로 저장해요.
5. Claude에게 "아이콘 넣어줘"라고 말하면 `python _art/items/slice_icons.py cut a _art/inbox/icons_a.png` (b, c도 같게)로 잘라서 `_art/items/icons_new/<id>.png`가 만들어지고, `python _art/items/slice_icons.py build`가 `Assets/Resources/Art/icon_hell.png`(기존 23칸 + 새 57칸)와 `icon_tag.png`(8칸)를 만들어요. 빠진 아이콘은 빈 칸으로 두고 이름을 알려줘요. (도구만 확인하려면 `python _art/items/slice_icons.py --test`)

회색 칸 하나가 아이콘 하나(16x16 픽셀)예요. 칸 순서는 위에서 아래로, 왼쪽에서 오른쪽으로예요(번호는 프롬프트의 번호와 같아요). 정면 모습으로 칸을 가득 채워야 해요. 레이아웃은 `python _art/items/slice_icons.py --layout`으로 다시 그려요.

## 프롬프트 A (아이콘 1~20)

```
Make an ICON ATLAS for a dark pixel-art roguelike set in hell: 20 tiny item icons, each one a single small object.

The attached image is the LAYOUT: keep its exact size and aspect ratio, the flat green background, and every grey box's position and size. Draw each icon INSIDE its grey box, filling the box and replacing the grey; nothing may cross a box edge, and nothing is drawn outside the boxes. The grey shades only mark boxes; ignore them as colours. Every box is a tiny 16 x 16 pixel icon, so every art pixel is a clearly visible block: keep each object bold, simple and readable at that size, one object per box, centred, front view, as large as the box allows.
Make one wide 16:9 image. No text, letters, numbers, labels, logos or watermarks.
PIXEL GRID: the whole image is a 320 x 180 pixel grid, enlarged with nearest-neighbour so every art pixel is one sharp square block (8 x 8 screen pixels), all blocks the same size and aligned to the grid. No detail finer than one block.
FLAT PIXELS: no gradients, no dithering, no soft edges, no blur, no semi-transparent pixels, no anti-aliasing, no drop shadows. Glows and sparks are flat stepped shapes of a few solid colours.
OUTLINE: every icon has a 1-pixel near-black outline (#0e0810) around its whole silhouette. Inside it, flat colour with 2 or 3 shades per material (a base, a darker shade and a lighter highlight), at most 8 colours per icon.
COLOURS: near-black #0e0810, dried-blood reds #4a0f18 #7a1820 #b8242a, bone #a8906c #e8dcc0, ember orange #ff6a1f, candle gold #ffbe5a, tarnished gold, iron browns, cold stone greys; cyan or electric blue for lightning and sparks; violet for curses and cursed fire. No green anywhere on an icon.
BACKGROUND: everything that is not an icon is ONE perfectly flat pure green #00ff00. No shadows, no floor, no frames, no extra objects, no green inside the icons.

LAYOUT: 20 boxes in 4 rows of 5, read row by row, left to right.
Row 1: boxes 1 to 5
Row 2: boxes 6 to 10
Row 3: boxes 11 to 15
Row 4: boxes 16 to 20

1 a small cloth pouch tied at the neck with string, bulging, with bright yellow powder spilling over its top.
2 a soot-black leather glove, fingers pointing up, with grey smudges and two or three ember-orange specks.
3 a bundle of dry brown sticks tied with a cord, one end glowing with a small orange ember.
4 a loop of copper wire coiled several times, a small bright blue-white spark at one end.
5 a round glass jar with a cork stopper, inside it a tiny dark storm cloud with a small cyan lightning bolt.
6 a tuft of pale grey fur with tiny cyan sparks around it.
7 a small dark-red leather bag tied at the neck with a cord, one red drop on its side.
8 a strip of off-white cloth bandage, partly rolled, with red blood stains.
9 a round black pouch with a short fuse on top and a puff of grey smoke rising from it.
10 a torn rectangular paper ticket with a ragged edge and a dotted line down it, a small gold coin mark on it, no writing.
11 a gold coin with a round hole in the middle and a tiny bright gleam.
12 a long rusty iron nail with a big flat head, rust-brown and orange, one red drop on it.
13 a black candle with a violet flame on top and black wax dripping down its sides.
14 a sleeve cuff of dark-red cloth with gold trim, a white playing card with a red diamond peeking out of its opening.
15 a small dark wooden plaque in the shape of a shield, with a horned beast skull in bone colour on it.
16 a small perfume bottle with a round glass body, a gold neck and cork, filled with red liquid.
17 a short bone-coloured whistle with a small mouth hole and a loop of cord.
18 a lumpy, irregular patch of dark red-brown crusted skin with a lighter rim and a few small cracks.
19 a necklace seen from the front: a cord loop hanging in a U-shape with sharp iron thorns pointing outward all along it.
20 an iron belt buckle: a rectangular iron frame with a centre prong and four small rivets.
```

→ 저장: `_art/inbox/icons_a.png` (폴더: `_art/inbox/`)

## 프롬프트 B (아이콘 21~43) — 같은 채팅에서

```
Same style as the previous image in this chat (same palette, outline, flat pixels, mood). This time make the second ICON ATLAS: 23 more tiny item icons, each one a single small object.

The attached image is the LAYOUT: keep its exact size and aspect ratio, the flat green background, and every grey box's position and size. Draw each icon INSIDE its grey box, filling the box and replacing the grey; nothing may cross a box edge, and nothing is drawn outside the boxes. The grey shades only mark boxes; ignore them as colours. Every box is a tiny 16 x 16 pixel icon, so every art pixel is a clearly visible block: keep each object bold, simple and readable at that size, one object per box, centred, front view, as large as the box allows.
Make one wide 16:9 image. No text, letters, numbers, labels, logos or watermarks.
PIXEL GRID: the whole image is a 320 x 180 pixel grid, enlarged with nearest-neighbour so every art pixel is one sharp square block (8 x 8 screen pixels), all blocks the same size and aligned to the grid. No detail finer than one block.
FLAT PIXELS: no gradients, no dithering, no soft edges, no blur, no semi-transparent pixels, no anti-aliasing, no drop shadows. Glows and sparks are flat stepped shapes of a few solid colours.
OUTLINE: every icon has a 1-pixel near-black outline (#0e0810) around its whole silhouette. Inside it, flat colour with 2 or 3 shades per material (a base, a darker shade and a lighter highlight), at most 8 colours per icon.
COLOURS: near-black #0e0810, dried-blood reds #4a0f18 #7a1820 #b8242a, bone #a8906c #e8dcc0, ember orange #ff6a1f, candle gold #ffbe5a, tarnished gold, iron browns, cold stone greys; cyan or electric blue for lightning and sparks; violet for curses and cursed fire. No green anywhere on an icon.
BACKGROUND: everything that is not an icon is ONE perfectly flat pure green #00ff00. No shadows, no floor, no frames, no extra objects, no green inside the icons.

LAYOUT: 23 boxes in 4 rows of 6, 6, 6 and 5, read row by row, left to right.
Row 1: boxes 1 to 6
Row 2: boxes 7 to 12
Row 3: boxes 13 to 18
Row 4: boxes 19 to 23

1 a branding iron: a long iron rod with a short wooden handle and a round glowing red-orange tip.
2 a clay urn with a lid, grey ash puffing out of the top, two or three orange embers.
3 a short white wax candle stub with a small orange flame, thick wax drips running down its sides.
4 a tall thin iron rod with a pointed top on a small iron base, a small cyan spark at the tip.
5 a dark cloak fluttering, with cyan-blue sparks crackling along its edge.
6 a short metal chain hanging in a curve, with two small cyan sparks on its links.
7 a bat wing skeleton: curved bone-coloured ribs fanning out with a ragged dark membrane between them.
8 a small dark hooded silhouette with a fainter pale blue-grey copy of itself offset behind it, like a ghostly double image.
9 a closed thick book with a dark red leather cover, gold corners and a gold coin on the cover.
10 a rectangular parchment note with curled corners, held by a small nail at the top, a white skull in its centre, no writing.
11 a jagged shard of mirror, pale blue-white with one bright highlight and a dark chipped edge.
12 a crystal ball glowing violet-blue on a small gold stand with three feet.
13 a bone saw: a bone-coloured serrated blade with a short wooden handle.
14 a dagger pointing downward with a steel blade and a single red drop at the tip.
15 a round protective amulet: a gold medallion on a cord with a pale blue gem and a small cross.
16 an iron armoured gauntlet closed into a fist, with rivets and spiked knuckles.
17 a small squat black iron furnace with an arched open mouth full of orange flames.
18 a crown with three points made of dark grey storm clouds, a small cyan lightning bolt in the middle.
19 a red anatomical heart with dark-red veins and cyan sparks crackling around it.
20 a crown of thorns: a ring of dark twisted branch with sharp spikes, red blood dripping from it.
21 a rolled parchment scroll with a red wax seal and a red blood-stained squiggle, no letters.
22 a single white sheet of paper cut in two by a clean diagonal slice, the halves slightly apart.
23 two overlapping dark hooded silhouettes, one slightly behind and offset from the other, each with two glowing violet eyes.
```

→ 저장: `_art/inbox/icons_b.png` (폴더: `_art/inbox/`)

## 프롬프트 C (아이콘 44~57 + 태그 8종) — 같은 채팅에서

```
Same style as the previous image in this chat (same palette, outline, flat pixels, mood). This time make the third ICON ATLAS: 14 more tiny item icons (boxes 1 to 14; the grandest ones, 7 to 14, each have one tiny gold glint pixel) followed by 8 simple symbol icons (boxes 15 to 22), each one a single small object.

The attached image is the LAYOUT: keep its exact size and aspect ratio, the flat green background, and every grey box's position and size. Draw each icon INSIDE its grey box, filling the box and replacing the grey; nothing may cross a box edge, and nothing is drawn outside the boxes. The grey shades only mark boxes; ignore them as colours. Every box is a tiny 16 x 16 pixel icon, so every art pixel is a clearly visible block: keep each object bold, simple and readable at that size, one object per box, centred, front view, as large as the box allows.
Make one wide 16:9 image. No text, letters, numbers, labels, logos or watermarks.
PIXEL GRID: the whole image is a 320 x 180 pixel grid, enlarged with nearest-neighbour so every art pixel is one sharp square block (8 x 8 screen pixels), all blocks the same size and aligned to the grid. No detail finer than one block.
FLAT PIXELS: no gradients, no dithering, no soft edges, no blur, no semi-transparent pixels, no anti-aliasing, no drop shadows. Glows and sparks are flat stepped shapes of a few solid colours.
OUTLINE: every icon has a 1-pixel near-black outline (#0e0810) around its whole silhouette. Inside it, flat colour with 2 or 3 shades per material (a base, a darker shade and a lighter highlight), at most 8 colours per icon.
COLOURS: near-black #0e0810, dried-blood reds #4a0f18 #7a1820 #b8242a, bone #a8906c #e8dcc0, ember orange #ff6a1f, candle gold #ffbe5a, tarnished gold, iron browns, cold stone greys; cyan or electric blue for lightning and sparks; violet for curses and cursed fire. No green anywhere on an icon.
BACKGROUND: everything that is not an icon is ONE perfectly flat pure green #00ff00. No shadows, no floor, no frames, no extra objects, no green inside the icons.

LAYOUT: 22 boxes in 4 rows of 6, 6, 6 and 4, read row by row, left to right.
Row 1: boxes 1 to 6
Row 2: boxes 7 to 12
Row 3: boxes 13 to 18
Row 4: boxes 19 to 22

1 a breastplate armour covered in overlapping gold coin scales, with a tarnished gold edge.
2 a wooden spool wound with red thread, one loose strand ending in a small loop.
3 an executioner's axe: a long wooden handle and a big black iron crescent blade with a dark red stain.
4 a horned beast trophy: a bone-coloured skull with big curved horns mounted on a small wooden plaque.
5 a pair of balance scales: a gold beam on a post with two hanging pans, tilted slightly.
6 an iron maiden: an upright coffin-shaped iron case with a rough face on its lid, the door slightly open showing spikes, dried-blood stains.
7 a tall high-backed black iron throne with bright ember-orange flames licking up its back, one tiny gold glint.
8 a three-pronged black iron trident with cyan lightning arcs between the prongs, one tiny gold glint.
9 a big round mouth full of sharp teeth swallowing a glowing pale-blue ghost wisp, one tiny gold glint.
10 a big black clawed footprint with three claw toes and wisps of grey-violet smoke, one tiny gold glint.
11 a huge gold crown with large red and blue jewels, small gold coins dripping from its lower edge, one tiny gold glint.
12 a black chalice overflowing with glowing violet liquid running down its sides, one tiny gold glint.
13 a black book with a few red vertical scratch marks on its cover grouped in bundles, no letters or numbers, one tiny gold glint.
14 a round shield made of fanned dark feathers with a thin pale-gold rim, one tiny gold glint.
15 a single ember-orange flame with a gold core.
16 a cyan lightning bolt with a white-blue core.
17 a red blood drop with a light highlight.
18 a dark violet-black wisp of smoke curling upward with a pale glow at its tip.
19 a gold coin with a rim and a small highlight.
20 an open eye with a violet iris and a dark pupil.
21 three diagonal claw scratch marks, bone-coloured with red edges.
22 an iron heater shield in cold grey with a rivet and a lighter highlight.
```

→ 저장: `_art/inbox/icons_c.png` (폴더: `_art/inbox/`)
