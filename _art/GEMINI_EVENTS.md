# Gemini 프롬프트: 이벤트 소품 3종 (거울, 성수반, 옥좌 깃발)

지금은 이 셋이 대체 그림으로 그려져요.
- 거울: 사각형으로 그려요.
- 회복방 성수반: 제단을 파랗게 물들여 써요.
- 마을 깃발: 사각형으로 그려요.

그림이 들어오면 게임이 그 그림을 써요. 그림이 없으면 지금처럼 대체 그림이 계속 나와요.

**사용법**
1. Gemini에서 **새 채팅**을 열어요. 첨부할 이미지는 없어요.
2. 아래 프롬프트를 1번부터 순서대로 **같은 채팅**에 하나씩 붙여 넣어요.
3. 나온 그림은 각 프롬프트 아래에 적힌 이름으로 `_art/inbox/events/` 폴더에 저장해요.
4. 저장이 끝나면 Claude에게 "이벤트 소품 넣어줘"라고 말해요. Claude가 `python _art/events/slice_events.py`를 돌려요. 이 스크립트가 초록 배경을 지우고 칸을 잘라 `Assets/Resources/Art/ev_mirror.png`, `ev_spring.png`, `hub_banner.png`를 만들어요.

---

## 1. 저주받은 거울 (2프레임)

```
Make a pixel-art PROP SPRITE for a dark 2D platformer set in a ruined hell cathedral: a cursed standing mirror, drawn twice side by side (2 frames).

STYLE: grim Spanish-baroque religious gothic: tarnished gold, black iron, dried blood, weathered stone. Dark flat pixel areas with hard light steps (2 or 3 shades per material).
OBJECT: a tall oval standing mirror in a heavy carved frame of tarnished gold with small horned skull ornaments at the top and bottom, on a short black-iron stand with two clawed feet. The glass is a deep violet-black. The object is about 1.5 times taller than wide and stands upright, seen straight from the side, with no perspective.
FRAME 1 (left half of the image): the mirror is awake. In the glass a faint violet ghost-shape of a horned figure, three thin diagonal violet light streaks across the glass, the frame's gold catching a little violet light.
FRAME 2 (right half of the image): the SAME mirror at the SAME size and in the SAME place in its half, now spent. The glass is dark and cracked with a few thin pale cracks, no ghost and no streaks, and the gold is duller.
PIXEL GRID: the whole image is a 192 x 128 pixel grid (each half 96 x 128), enlarged with nearest-neighbour so every art pixel is one sharp square block, all blocks the same size. The mirror fills most of its half, its feet touching the bottom edge of the image.
FLAT PIXELS: no gradients, no dithering, no soft edges, no blur, no semi-transparent pixels, no anti-aliasing. Any glow is drawn as flat stepped shapes of a few solid colours.
OUTLINE: a 1-pixel near-black outline (#0e0810) around the whole silhouette.
COLOURS: at most 14 colours: near-black #0e0810, iron greys, tarnished gold #8a6a2a #c8a050 #ffbe5a, dried blood #4a0f18 #7a1820, violet #2a1840 #6a4a8a #b48cff. No green anywhere on the prop.
BACKGROUND: everything that is not the mirror is ONE perfectly flat pure green #00ff00. No shadow, no floor, no other objects.
No text, letters, numbers, labels, logos or watermarks.
```

→ 저장: `_art/inbox/events/ev_mirror.png` (`_art/inbox/events` 폴더에 `ev_mirror.png` 이름으로)

---

## 2. 성수반 (회복방, 2프레임)

```
Same style as the previous image in this chat (same palette rules, outline, flat pixels and mood). This time a HOLY WATER FONT for a healing room, drawn twice side by side (2 frames).

OBJECT: a wide stone baptismal font: a carved octagonal basin of pale weathered stone on a short thick pedestal and a stepped square base, with a small kneeling stone angel on each side of the basin holding it up, and dried-blood stains on the base. Seen straight from the side, with no perspective. It is about 1.1 times wider than tall.
FRAME 1 (left half of the image): the font is full. The basin brims with glowing pale cyan water that spills over the lip in two thin flat streams down the sides, and three small cyan droplets float just above the surface. The stone near the water catches cyan light in flat steps.
FRAME 2 (right half of the image): the SAME font at the SAME size and in the SAME place in its half, now dry. The basin is empty and dark, there are no streams and no droplets, a thin crack runs down the basin, and the stone is uniformly dull.
PIXEL GRID: the whole image is a 384 x 176 pixel grid (each half 192 x 176), enlarged with nearest-neighbour so every art pixel is one sharp square block, all blocks the same size. The font fills most of its half, its base touching the bottom edge of the image.
FLAT PIXELS: no gradients, no dithering, no soft edges, no blur, no semi-transparent pixels, no anti-aliasing. The water glow is drawn as flat stepped shapes of a few solid colours.
OUTLINE: a 1-pixel near-black outline (#0e0810) around the whole silhouette.
COLOURS: at most 14 colours: near-black #0e0810, pale stone greys and bone #a8906c #e8dcc0, dried blood #4a0f18 #7a1820, cyan water #1a4a5a #3aa8c8 #8ae8ff #e0fcff. No green anywhere on the prop.
BACKGROUND: everything that is not the font is ONE perfectly flat pure green #00ff00. No shadow, no floor, no other objects.
No text, letters, numbers, labels, logos or watermarks.
```

→ 저장: `_art/inbox/events/ev_spring.png` (`_art/inbox/events` 폴더에 `ev_spring.png` 이름으로)

---

## 3. 옥좌의 깃발 (마을, 1프레임)

```
Same style as the previous image in this chat (same palette rules, outline, flat pixels and mood). This time ONE tall hanging BANNER for the throne hall of a usurper in hell.

OBJECT: a long narrow cloth banner hanging straight down from a short black-iron rod with gold finials at both ends. The cloth is deep wine red with a tarnished-gold border, and in its upper third a gold emblem of a horned crown above a single upright sword. The bottom edge is cut into three pointed tails with small gold tassels. The cloth has a few vertical folds in flat darker steps, and one small tear near the bottom. Seen straight from the front, flat.
PIXEL GRID: the whole image is a 48 x 192 pixel grid (a tall thin image, 1:4), enlarged with nearest-neighbour so every art pixel is one sharp square block, all blocks the same size. The rod touches the top edge of the image and the banner fills the height.
FLAT PIXELS: no gradients, no dithering, no soft edges, no blur, no semi-transparent pixels, no anti-aliasing.
OUTLINE: a 1-pixel near-black outline (#0e0810) around the whole silhouette.
COLOURS: at most 10 colours: near-black #0e0810, wine reds #3a0a18 #7a1830 #a8243c, tarnished gold #8a6a2a #c8a050 #ffbe5a, iron grey. No green anywhere on the banner.
BACKGROUND: everything that is not the banner is ONE perfectly flat pure green #00ff00. No shadow, no wall, no other objects.
No text, letters, numbers, labels, logos or watermarks.
```

→ 저장: `_art/inbox/events/hub_banner.png` (`_art/inbox/events` 폴더에 `hub_banner.png` 이름으로)
