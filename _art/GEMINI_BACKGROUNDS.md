# Gemini 프롬프트 — 배경 리소스 (통 배경 3장 + 타일 아틀라스 1장)

**쓰는 법**
1. Gemini(나노바나나)에서 새 채팅을 하나 열어요. 크리처 채팅과는 따로 써요.
2. 아래 프롬프트를 **1번부터 순서대로, 같은 채팅에** 하나씩 붙여 넣어요.
3. 받은 이미지를 각 프롬프트 아래에 적힌 이름으로 `_art/inbox/backgrounds/` 폴더에 저장해요.
4. 다 모이면 Claude에게 알려 주세요. 크기와 색 정리, 자르기, 게임 연결은 Claude가 해요.
5. 타일 아틀라스(4번)는 3개 층의 땅·벽·발판·가시를 한 장에 모아 한 번에 뽑아요. 배경과 같은 채팅에서 마지막에 붙여 넣어야 배경 스타일과 맞아요.

게임은 층마다 이 이미지 한 장만 그려요. 위에 겹치는 레이어는 없어요.

## 1. ash — 1~2층 (잿빛 황무지, 무너진 성벽)

```
Make one wide 16:9 image: an original pixel art background for a dark gothic 2D action platformer. No text, letters, numbers, logos, watermarks, people or creatures.

STYLE: grim Spanish-baroque religious gothic. Hand-placed pixel art with clearly visible square pixels, about 4 screen pixels per art pixel, all pixels the same size. Strong chiaroscuro: deep near-black shadows and a few warm lit planes. Weathered stone, tarnished gold, wax candles, dried blood, shrouds, thorns, reliquaries, carved saints with covered faces, iron censers. Solemn, quiet, oppressive.
FLAT PIXELS: flat colour areas only. No gradients, no airbrush, no blur, no soft glow, no photo texture, no anti-aliasing. Light falls off in hard 2-3 step bands. Dithering only as small ordered patterns in the sky.
COLOURS: at most 16 colours in the whole image, drawn from umber and near-black browns, wine and dried-blood reds, bone and parchment, tarnished ochre-gold and cold grey stone, plus the one accent named below. No green, no saturated blue.
ONE COMPLETE SCENE: this single image is the entire backdrop with nothing layered over it, so sky, distance, middle ground and a dark base all live in this one picture.
GAMEPLAY: characters fight in front of it. Keep everything darker and lower in contrast than a game character would be. The horizontal band from 30% to 75% of the height stays visually calm: no bright spots, no busy detail. The bottom 20% is dark, simple ground or floor in large flat masses.
ACCENT COLOUR for this place: ember orange.

SCENE - a ruined pilgrim road of hell at dusk, seen from far away. A dark dead plain of ash and broken stone with thorn hedges. On the horizon at about 55% of the height: a vast half-collapsed cathedral with a bell tower right of centre, and a long broken aqueduct of pointed arches running across. Tall wooden crosses and bare thorned trees stand in silhouette. A low smouldering ember-orange sky with heavy banded clouds, and a dark eclipsed sun in the upper left.
```

→ 저장: `_art/inbox/backgrounds/ash.png`

## 2. palace — 3~4층 (피의 성당, 장미창 회랑)

```
Same art style, pixel size, palette approach and level of darkness as the previous background in this chat, but a new place.

Make one wide 16:9 image: an original pixel art background for a dark gothic 2D action platformer. No text, letters, numbers, logos, watermarks, people or creatures.

STYLE: grim Spanish-baroque religious gothic. Hand-placed pixel art with clearly visible square pixels, about 4 screen pixels per art pixel, all pixels the same size. Strong chiaroscuro: deep near-black shadows and a few warm lit planes. Weathered stone, tarnished gold, wax candles, dried blood, shrouds, thorns, reliquaries, carved saints with covered faces, iron censers. Solemn, quiet, oppressive.
FLAT PIXELS: flat colour areas only. No gradients, no airbrush, no blur, no soft glow, no photo texture, no anti-aliasing. Light falls off in hard 2-3 step bands. Dithering only as small ordered patterns in the sky.
COLOURS: at most 16 colours in the whole image, drawn from umber and near-black browns, wine and dried-blood reds, bone and parchment, tarnished ochre-gold and cold grey stone, plus the one accent named below. No green, no saturated blue.
ONE COMPLETE SCENE: this single image is the entire backdrop with nothing layered over it, so sky, distance, middle ground and a dark base all live in this one picture.
GAMEPLAY: characters fight in front of it. Keep everything darker and lower in contrast than a game character would be. The horizontal band from 30% to 75% of the height stays visually calm: no bright spots, no busy detail. The bottom 20% is dark, simple ground or floor in large flat masses.
ACCENT COLOUR for this place: candle gold.

SCENE - the interior of a vast gilded reliquary chapel, seen straight on. Massive carved stone pillars rise at both sides and frame the view. In the centre stands a towering gold baroque altarpiece with tiers of niches holding shrouded saint statues, and a great round stained-glass window above it in dark red. Banks of melting candles, hanging iron censers and torn wine-red banners. One shaft of cold light falls from a high window. The floor and lower part sink into deep shadow.
```

→ 저장: `_art/inbox/backgrounds/palace.png`

## 3. rift — 5~6층 (폭풍의 왕궁, 타락천사의 옥좌)

```
Same art style, pixel size, palette approach and level of darkness as the previous background in this chat, but a new place.

Make one wide 16:9 image: an original pixel art background for a dark gothic 2D action platformer. No text, letters, numbers, logos, watermarks, people or creatures.

STYLE: grim Spanish-baroque religious gothic. Hand-placed pixel art with clearly visible square pixels, about 4 screen pixels per art pixel, all pixels the same size. Strong chiaroscuro: deep near-black shadows and a few warm lit planes. Weathered stone, tarnished gold, wax candles, dried blood, shrouds, thorns, reliquaries, carved saints with covered faces, iron censers. Solemn, quiet, oppressive.
FLAT PIXELS: flat colour areas only. No gradients, no airbrush, no blur, no soft glow, no photo texture, no anti-aliasing. Light falls off in hard 2-3 step bands. Dithering only as small ordered patterns in the sky.
COLOURS: at most 16 colours in the whole image, drawn from umber and near-black browns, wine and dried-blood reds, bone and parchment, tarnished ochre-gold and cold grey stone, plus the one accent named below. No green, no saturated blue.
ONE COMPLETE SCENE: this single image is the entire backdrop with nothing layered over it, so sky, distance, middle ground and a dark base all live in this one picture.
GAMEPLAY: characters fight in front of it. Keep everything darker and lower in contrast than a game character would be. The horizontal band from 30% to 75% of the height stays visually calm: no bright spots, no busy detail. The bottom 20% is dark, simple ground or floor in large flat masses.
ACCENT COLOUR for this place: pale sickly violet light from the crack.

SCENE - the roof of a ruined palace high above the clouds, open to the sky. Broken colonnades and empty black-marble thrones at both sides; a great stair rises to a distant shattered altar in the centre. Above it the sky is torn open by a jagged arched crack spilling pale violet light. Floating fragments of masonry and small ruined islands hang in the air. A sea of heavy dark clouds lies below the ruins.
```

→ 저장: `_art/inbox/backgrounds/rift.png`

## 4. 타일 아틀라스 — 3개 테마의 땅·벽·발판·가시를 한 장에

**이 프롬프트를 붙일 때 레이아웃 이미지 [`_art/GEMINI_tiles_layout.png`](GEMINI_tiles_layout.png)를 같이 첨부하세요.** 회색 칸이 각 타일 자리예요.

```
Same art style, colours and mood as the three backgrounds earlier in this chat. This time make a TILE ATLAS: the ground pieces characters walk on, in front of those backgrounds.

The attached image is the LAYOUT: keep its exact size, the green background and every piece's position and size. Replace each grey box with finished tile art, filling the box exactly and nothing outside it. Each grey square is one 16 x 16 tile. The grey shades only mark the boxes; ignore them as colours.

Make one wide 16:9 image. No text, letters, numbers, labels, logos or watermarks.
PIXEL GRID: each grey square in the layout is one tile, and each tile is drawn as 32 x 32 art pixels: crisp square pixel blocks, all the same size, enlarged with nearest-neighbour. No detail finer than one block.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow, no blur, no semi-transparent pixels, no anti-aliasing.
COLOURS: at most 12 colours per theme. The ground must read clearly in front of the dark backgrounds: the walkable top surface is the brightest part, the inside is mid-dark, and a 1-pixel near-black outline runs only along open edges.
BACKGROUND: everything that is not a tile is ONE perfectly flat pure green #00ff00. No green inside the tiles.

LAYOUT: three theme groups side by side, left to right, with a wide empty green gap between groups. Each group has exactly two pieces stacked, with a green gap between them:
  TOP PIECE - a solid rectangular chunk of ground exactly 4 tiles wide and 3 tiles tall (64 x 48 blocks), the tiles touching each other so the stone joins seamlessly. Its outline is a perfect rectangle: nothing sticks out above, below or to the sides.
    Top row: walkable surface along the top edge. The left and right tiles of this row are corners (open on top and on their outer side). The third tile of this row has one small decoration on the surface (a candle stub, a skull or a little crack).
    Middle row: solid inside. Left and right tiles are walls open on their outer side. The third tile has a small variation (an embedded bone or a crack).
    Bottom row: the underside, open along the bottom edge (a ceiling seen from below); bottom corners at both ends. The third tile is another small variation.
    The left and right columns are the open sides, so the whole chunk looks like a finished block of ground cut from a level.
  BOTTOM PIECE (left to right on one line): a thin floating platform exactly 3 tiles wide (48 blocks) and only 5-7 blocks thick, with a left end, a middle and a right end; then, separated by a green gap, ONE tile of spikes (16 blocks wide, up to 16 tall) pointing up from a base.

THEME 1 (left group) - the ruined pilgrim road: ash-grey and umber rock, a cracked ember-lit crust on top, small thorn roots in the underside. The platform is a broken plank bridge; the spikes are iron stakes.
THEME 2 (middle group) - the gilded chapel: carved grey-brown cathedral masonry blocks with a thin tarnished-gold trim along the top. The platform is a carved stone ledge; the spikes are gilded iron spikes.
THEME 3 (right group) - the shattered palace roof: black marble with pale violet light catching the top edge. The platform is a floating marble slab; the spikes are jagged black crystal.
```

→ 저장: `_art/inbox/backgrounds/tiles_atlas.png`
