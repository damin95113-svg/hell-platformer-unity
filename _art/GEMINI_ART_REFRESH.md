# Gemini 프롬프트 — 아트 리프레시 (보스 10종 + 초반 잡몹 4종)

지금 게임에서 제일 약해 보이는 그림을 골랐어요. 트롤·고블린·해골 같은 새 그림은 어둡고 디테일이 있는데, 이 둘은 귀여운 동화풍 덩어리 그림이라 따로 놀아요.
- **보스 10종** (바엘, 파이몬, 아스모데우스, 아스타로트, 아몬, 스톨라스, 바르바토스, 그레모리, 벨리알, 타락천사): 얼굴이 납작하고 덩치가 장난감 같아서, 스페인 바로크풍 지옥 성당 분위기와 제일 안 맞아요.
- **초반 잡몹 4종** (임프, 브루트, 아처, 하운드): 1~2층에서 가장 많이 보여요. 정예 '블레이드'는 임프 그림을, '가드'는 브루트 그림을 같이 써요.

아이템 아이콘, 상자, 소품, NPC, 타일, 배경, UI는 다른 작업에서 맡고 있어서 넣지 않았어요. 주인공도 사용자 디자인이라 그대로 둬요.

**사용법**
1. Gemini(나노바나나)에서 **새 채팅**을 열어요. 첨부할 이미지는 없어요.
2. 채팅 A에는 보스 프롬프트(1~10)를, 새 채팅 B에는 잡몹 프롬프트(11~14)를 순서대로 하나씩 붙여 넣어요. 같은 채팅 안에서는 2번째부터 "앞 그림과 같은 스타일"로 맞춰져요.
3. 나온 그림은 각 프롬프트 아래 적힌 이름으로 `_art/inbox/refresh/` 폴더에 저장해요.
4. Claude에게 "리프레시 아트 넣어줘"라고 말해요. 초록 배경을 지우고, 칸을 잘라 색을 정리한 뒤 원래 시트 이름으로 `Assets/Resources/Art/`에 넣어요. (맨 아래 "넣는 방법"을 봐요.) 칸 크기는 지금 시트와 같아서 코드는 바꾸지 않아도 돼요.
5. 칸 밖으로 나가거나 픽셀이 뭉개져 나오면 같은 프롬프트로 다시 생성해요.

---

## 채팅 A — 보스

## 1. 바엘 (bael)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Bael, King of Three Heads: a squat, wide demon king whose body is a great warty toad, crouched low. From its shoulders rise three heads on short necks: a toad head in the middle, a lean black cat head on the left and a gaunt pale man's head with a thin iron crown on the right. A tattered maroon velvet mantle with tarnished gold trim drapes over the toad back. Four thick webbed legs with black claws. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: crouched breathing, the toad throat sac swelling in frame 2, the cat head turning slightly. ATTACK 1: rearing up on the hind legs, all three mouths opening, front legs lifted. ATTACK 2: slamming down, front feet hitting the ground, body flattened wide, the three mouths spitting a few small ember sparks.
STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2a2a24 swamp dark, #4e4a36 swamp olive. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_bael.png` (`_art/inbox/refresh` 폴더에 `boss_bael.png` 이름으로)
→ 바꾸는 시트: `boss_bael_idle` (위 2칸) + `boss_bael_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossa.txt`)

## 2. 파이몬 (paimon)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Paimon, the Trumpeting King: a gaunt crowned demon king in a long black and maroon robe embroidered with tarnished gold, a tall spiked iron crown set with dull red stones, riding a lean skeletal hell camel with a bone-plated face, ragged saddle cloth and tarnished gold bridle bells. He holds a long tarnished gold herald trumpet. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: seated upright on the standing camel, the camel's head bobbing down slightly in frame 2, the robe hem swaying. ATTACK 1: the king leans back, trumpet raised to his lips, cheeks drawn in, the camel bracing. ATTACK 2: the trumpet blasts forward, three flat stepped ember-gold sound rings bursting from its bell in front of him, the camel's mouth open in a bellow.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #3a2a22 dark hide, #6b4e3a camel hide. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_paimon.png` (`_art/inbox/refresh` 폴더에 `boss_paimon.png` 이름으로)
→ 바꾸는 시트: `boss_paimon_idle` (위 2칸) + `boss_paimon_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossa.txt`)

## 3. 아스모데우스 (asmodeus)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Asmodeus, the Lance Knight: an armored demon knight with three heads in one black iron helm frame (a horned bull head on the left, a crowned man's head in the middle, a ram head on the right), wearing blackened plate armor with tarnished gold filigree and a torn maroon cape, holding a very long black iron lance with a gold pennant. He rides a small, low, wingless hell dragon with ember-lit scales and a spiked tail. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: mounted, lance held upright, the dragon's chest rising in frame 2. ATTACK 1: the lance lowered level and pulled back, the dragon crouched low on its legs, ready to charge. ATTACK 2: full charge, the dragon stretched forward in a long stride, the lance thrust straight ahead, cape streaming behind.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2a2230 iron dark, #5a5260 iron. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_asmodeus.png` (`_art/inbox/refresh` 폴더에 `boss_asmodeus.png` 이름으로)
→ 바꾸는 시트: `boss_asmodeus_idle` (위 2칸) + `boss_asmodeus_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossa.txt`)

## 4. 아스타로트 (astaroth)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Astaroth, the Viper Rider: a thin pale fallen duke with long lank grey hair and a thorn crown, in a ragged black and maroon coat with tarnished gold buttons, riding a gaunt winged hell dragon with leathery torn wings and a long neck. In his raised right hand he holds a coiled black viper with ember eyes. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: the dragon standing, wings half folded, the viper's head swaying in frame 2. ATTACK 1: the dragon rearing up, wings spread wide, the rider lifting the viper high. ATTACK 2: the dragon's front claws slamming down, wings snapped forward, the viper's jaws open spitting a small spray of ember sparks.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2a2230 iron dark, #5a4a5a dragon hide. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_astaroth.png` (`_art/inbox/refresh` 폴더에 `boss_astaroth.png` 이름으로)
→ 바꾸는 시트: `boss_astaroth_idle` (위 2칸) + `boss_astaroth_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossa.txt`)

## 5. 아몬 (amon)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Amon, the Fire-Breathing Wolf: a large lean hell wolf, black-grey fur in thick shaggy tufts, a bone plate on its brow, ember eyes, a long bare serpent for a tail with an open snake head at its end, a broken tarnished gold chain collar. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: standing four-legged, head low, the snake tail curling and lifting in frame 2, ember drips at the jaw. ATTACK 1: rearing the head back, chest swelling, jaw opening, ember glow in the throat. ATTACK 2: breathing a short flat stepped cone of fire straight forward from the open jaw, front legs braced.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2a2428 fur black, #5a5056 fur grey. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_amon.png` (`_art/inbox/refresh` 폴더에 `boss_amon.png` 이름으로)
→ 바꾸는 시트: `boss_amon_idle` (위 2칸) + `boss_amon_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossa.txt`)

## 6. 스톨라스 (stolas)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Stolas, the Star-Reading Owl Prince: a large dark owl standing upright, deep violet-black feathers, a small tarnished gold crown, two huge round ember-gold eyes, a short maroon velvet cape with a gold clasp, long thin bird legs with black talons. Small pale star shapes hang around him on thin gold threads. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: standing tall, eyes half closing in frame 2, the hanging stars swinging. ATTACK 1: wings spread wide and raised, eyes wide open, the stars lifting. ATTACK 2: wings swept forward, a fan of three small flat pale stars flung ahead of him.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2a1840 deep violet, #6a4a8a violet. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_stolas.png` (`_art/inbox/refresh` 폴더에 `boss_stolas.png` 이름으로)
→ 바꾸는 시트: `boss_stolas_idle` (위 2칸) + `boss_stolas_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossb.txt`)

## 7. 바르바토스 (barbatos)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Barbatos, the Hunter of Beasts: a tall lean demon huntsman in a hooded dark leather coat and a short maroon mantle, antlers growing out through the hood, a bone mask with ember eyes, a quiver of black arrows on his back, holding a long recurve bow made of bone and black iron with gold tips. A small horn hangs at his belt. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: standing with the bow lowered, the mantle shifting in frame 2. ATTACK 1: bow raised level, string drawn fully back to the cheek, an arrow nocked. ATTACK 2: the string released and the bow arm extended, a black arrow just leaving the bow to the right.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2e2420 leather dark, #5e4a3a leather. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_barbatos.png` (`_art/inbox/refresh` 폴더에 `boss_barbatos.png` 이름으로)
→ 바꾸는 시트: `boss_barbatos_idle` (위 2칸) + `boss_barbatos_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossb.txt`)

## 8. 그레모리 (gremory)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Gremory, the Duchess Who Sells Love: a tall veiled demon duchess in a black mourning gown with a high gold-embroidered collar, a tarnished gold ducal crown over a black lace veil, ember eyes behind the veil, riding side-saddle on a gaunt hell camel draped in maroon velvet. In one gloved hand she holds a small gold casket shaped like a heart. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: seated on the standing camel, the veil and gown swaying in frame 2. ATTACK 1: she raises the heart casket high, its lid opening. ATTACK 2: the camel lunges forward a step and a fan of three flat stepped blood-red heart shapes flies out ahead of her.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2a2228 gown black, #6b4e3a camel hide. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_gremory.png` (`_art/inbox/refresh` 폴더에 `boss_gremory.png` 이름으로)
→ 바꾸는 시트: `boss_gremory_idle` (위 2칸) + `boss_gremory_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossb.txt`)

## 9. 벨리알 (belial)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: Belial, the False King: a beautiful, vain angel-demon in gleaming but cheap gilded armor, two small dark wings, a too-large tarnished gold crown, a long maroon cloak, standing in a heavy black iron chariot with spiked wheels, the chariot wreathed in flat stepped ember flames at the back. He holds a short gold sceptre. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: posing proudly in the chariot, chin up, the chariot flames flickering to a different shape in frame 2. ATTACK 1: sceptre raised overhead, wings flared. ATTACK 2: the chariot lurches forward, wheels spinning with fire, the sceptre swung down and pointing ahead.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 128 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 64 x 64 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #2a2230 iron dark, #5a5260 iron. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_belial.png` (`_art/inbox/refresh` 폴더에 `boss_belial.png` 이름으로)
→ 바꾸는 시트: `boss_belial_idle` (위 2칸) + `boss_belial_atk` (아래 2칸), 칸 크기 64×64 (`sheets_bossb.txt`)

## 10. 타락천사 (angel)

```
Make a pixel-art BOSS SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 4 animation frames of one boss in a 2 x 2 grid.
CHARACTER: The Fallen Angel: a tall, slender, sorrowful fallen angel, long silver-grey hair, a pale stern face, a long black and deep maroon robe with tarnished gold seams, two large ragged black wings, and a cracked, broken white-gold halo floating above the head with one piece missing. Thin chains with small holy relics hang from the belt. Small heavenly relics stolen from heaven dangle from it as trophies: tiny white-gold trinkets, a cracked halo shard, a little bell, a feather, drawn in white, pale gold and pale cyan so they read as holy light against the dark hell colours.
FRAMES: IDLE 1 and 2: hovering upright, wings half spread, the robe hem drifting, the halo tilting slightly in frame 2. ATTACK 1: one arm raised high, the cracked halo blazing white, wings spread fully. ATTACK 2: the arm swept down and forward, a short flat white-gold slash of light in front of the hand, wings pulled back.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 160 x 160 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 2 x 2 equal frame cells of 80 x 80 art pixels each: top-left = IDLE 1, top-right = IDLE 2, bottom-left = ATTACK 1 (wind-up), bottom-right = ATTACK 2 (strike). Each cell holds one full frame and nothing crosses from one cell into another. The figure fills about 75 to 90 percent of its cell's width and height, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #5a4220 dark tarnished gold, #8a6a2a tarnished gold, #c8a050 gold, #ffbe5a gold light, #ffffff white, #ffe9a8 pale gold, #9be7ff pale cyan, #1e1a24 wing black, #4a4456 wing grey. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/boss_angel.png` (`_art/inbox/refresh` 폴더에 `boss_angel.png` 이름으로)
→ 바꾸는 시트: `boss_angel_idle` (위 2칸) + `boss_angel_atk` (아래 2칸), 칸 크기 80×80 (`sheets_bossb.txt`)

---

## 채팅 B — 초반 잡몹 (새 채팅에서)

## 11. 임프 (imp)

```
Make a pixel-art ENEMY SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 7 animation frames of one small enemy (the most common grunt).
CREATURE: A small lesser imp of the chapel guard: a wiry dark red demon with two short black horns, ember eyes, a ragged maroon tabard with a tiny tarnished gold cross-shaped clasp, bare clawed feet, a thin whip tail, holding a short black iron pitchfork. At this size keep it simple and chunky: big clear shapes, a readable head and weapon, no tiny detail.
FRAMES: MOVE: a quick hunched trot, pitchfork held across the body, tail bobbing. ATTACK 1: pitchfork pulled back, body coiled. ATTACK 2: a lunging thrust, pitchfork stabbed straight forward at full arm length. ATTACK 3: pulling back to stance.
STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 96 x 48 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 4 columns x 2 rows of equal frame cells of 24 x 24 art pixels each. Top row, left to right: MOVE 1, MOVE 2, MOVE 3, MOVE 4 (a loop). Bottom row, left to right: ATTACK 1 (wind-up), ATTACK 2 (strike), ATTACK 3 (recover), and the last bottom cell stays EMPTY green. Each cell holds one full frame and nothing crosses into another cell. The creature stays inside its cell, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #2a2428 fur black, #5a5056 iron grey, #8a6a2a tarnished gold. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/imp.png` (`_art/inbox/refresh` 폴더에 `imp.png` 이름으로)
→ 바꾸는 시트: `imp_move` (윗줄 4칸) + `imp_atk` (아랫줄 3칸, 마지막 칸은 비어 있어요), 칸 크기 24×24 (`sheets_minions.txt`)

## 12. 브루트 (brute)

```
Make a pixel-art ENEMY SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 7 animation frames of one small enemy (the heavy guard).
CREATURE: A heavy demon gaoler: a hulking hunched brute with thick dark red hide, a black iron bucket-helm with two bull horns through it, a chain wrapped around one forearm, a stained leather apron, carrying a huge iron-banded wooden club. Small ember eyes through the helm slit. At this size keep it simple and chunky: big clear shapes, a readable head and weapon, no tiny detail.
FRAMES: MOVE: a slow heavy stomp, the club dragged low, shoulders rolling. ATTACK 1: the club raised high overhead with both hands, body arched back. ATTACK 2: the club smashed down in front, body bent forward, a few rock chips flying. ATTACK 3: straightening up, club lifting from the ground.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 160 x 80 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 4 columns x 2 rows of equal frame cells of 40 x 40 art pixels each. Top row, left to right: MOVE 1, MOVE 2, MOVE 3, MOVE 4 (a loop). Bottom row, left to right: ATTACK 1 (wind-up), ATTACK 2 (strike), ATTACK 3 (recover), and the last bottom cell stays EMPTY green. Each cell holds one full frame and nothing crosses into another cell. The creature stays inside its cell, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #2a2428 fur black, #5a5056 iron grey, #8a6a2a tarnished gold. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/brute.png` (`_art/inbox/refresh` 폴더에 `brute.png` 이름으로)
→ 바꾸는 시트: `brute_move` (윗줄 4칸) + `brute_atk` (아랫줄 3칸, 마지막 칸은 비어 있어요), 칸 크기 40×40 (`sheets_minions.txt`)

## 13. 아처 (archer)

```
Make a pixel-art ENEMY SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 7 animation frames of one small enemy (the ranged skeleton).
CREATURE: A skeletal chapel archer: a gaunt bone skeleton in a torn maroon hood and a short tattered surplice, a bone bow strung with black gut, a small quiver of black arrows at the hip, ember points of light in the eye sockets. At this size keep it simple and chunky: big clear shapes, a readable head and weapon, no tiny detail.
FRAMES: MOVE: a stiff careful walk, the bow held low. ATTACK 1: bow raised level, string drawn back. ATTACK 2: the string released, a black arrow just leaving the bow to the right. ATTACK 3: lowering the bow.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 96 x 48 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 4 columns x 2 rows of equal frame cells of 24 x 24 art pixels each. Top row, left to right: MOVE 1, MOVE 2, MOVE 3, MOVE 4 (a loop). Bottom row, left to right: ATTACK 1 (wind-up), ATTACK 2 (strike), ATTACK 3 (recover), and the last bottom cell stays EMPTY green. Each cell holds one full frame and nothing crosses into another cell. The creature stays inside its cell, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #2a2428 fur black, #5a5056 iron grey, #8a6a2a tarnished gold. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/archer.png` (`_art/inbox/refresh` 폴더에 `archer.png` 이름으로)
→ 바꾸는 시트: `archer_move` (윗줄 4칸) + `archer_atk` (아랫줄 3칸, 마지막 칸은 비어 있어요), 칸 크기 24×24 (`sheets_minions.txt`)

## 14. 하운드 (hound)

```
Make a pixel-art ENEMY SPRITE SHEET for a dark 2D side-scrolling platformer set in hell: 7 animation frames of one small enemy (the charging beast).
CREATURE: A hell hound: a lean four-legged black-grey dog demon with ridged bony spine plates, ember eyes, a mane of flat stepped ember flames along the neck and back, a spiked iron collar with a broken chain. At this size keep it simple and chunky: big clear shapes, a readable head and weapon, no tiny detail.
FRAMES: MOVE: a fast low gallop, legs alternating, the flame mane streaming back. ATTACK 1: crouched low, head down, hind legs coiled. ATTACK 2: a long leap forward with jaws wide open, body stretched horizontally. ATTACK 3: landing skid, front legs braced.
Same style as the previous image in this chat: same pixel size, same outline, same palette rules and the same lighting. STYLE: grim Spanish-baroque religious gothic hell, a demon court that rules from ruined cathedrals and a storm-wrapped palace: weathered stone, tarnished gold, black iron, candle wax, dried blood, faded maroon velvet. Serious and menacing, not cute, not chibi, not cartoon. Readable silhouette first, detail second. An original design that does not copy or resemble any existing game, film or franchise.
PIXEL GRID: the whole image is exactly a 128 x 48 art-pixel grid, enlarged with nearest-neighbour so every art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw finer pixels than that block, and no detail smaller than one block. The grid is cut into 4 columns x 2 rows of equal frame cells of 32 x 24 art pixels each. Top row, left to right: MOVE 1, MOVE 2, MOVE 3, MOVE 4 (a loop). Bottom row, left to right: ATTACK 1 (wind-up), ATTACK 2 (strike), ATTACK 3 (recover), and the last bottom cell stays EMPTY green. Each cell holds one full frame and nothing crosses into another cell. The creature stays inside its cell, never touching the top or the sides.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow halos, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step. Fire and light are drawn as flat stepped shapes of a few solid colours.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Key light from the top-left, one shade darker on the bottom-right. 3 to 4 shades per material, in clusters, no single-pixel speckle.
COLOURS: use ONLY these colours, nothing else: #0e0810 outline black, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember, #2a2428 fur black, #5a5056 iron grey, #8a6a2a tarnished gold. No pink or magenta anywhere. No bright green on the character: pure green is only the background.
VIEW: flat side view, facing RIGHT, no perspective, no camera angle. The same character at the same size and proportions in every frame; only the pose changes. Feet (or the lowest point of the body or mount) on the bottom edge of each frame cell, all frames on the same baseline.
BACKGROUND: ONE perfectly flat pure green #00ff00 everywhere outside the character, with no ground line, shadow, frame, border, grid lines or vignette. No text, letters, numbers, labels, logos, signatures or watermarks.
```

→ 저장: `_art/inbox/refresh/hound.png` (`_art/inbox/refresh` 폴더에 `hound.png` 이름으로)
→ 바꾸는 시트: `hound_move` (윗줄 4칸) + `hound_atk` (아랫줄 3칸, 마지막 칸은 비어 있어요), 칸 크기 32×24 (`sheets_minions.txt`)

---

## 넣는 방법 (그림이 다 모인 뒤)

그림을 `_art/inbox/refresh`에 넣은 뒤 Claude에게 **"리프레시 아트 넣어줘"**라고 말하면 `python _art/refresh/slice_refresh.py cut-all`을 돌린다.
- 폴더에 있는 그림만 처리해요. 몇 장만 먼저 넣어도 돼요. 이름이 위 목록과 다르면 건너뛰고 알려줘요.
- 초록 배경과 오른쪽 아래 워터마크를 지우고, 칸마다 그림을 찾아 원래 칸 크기(보스 64×64, 타락천사 80×80, 잡몹 24×24 / 하운드 32×24 / 브루트 40×40)로 줄여요. 색은 캐릭터마다 16색 이하로 맞추고, 테두리는 1픽셀 #0e0810, 발은 칸 맨 아래 줄에 놓아요.
- 원래 시트는 처음 한 번만 `_art/refresh/backup/`에 복사해 둬요. 다시 돌려도 원본 백업은 덮어쓰지 않아요.
- 한 장만 다시 넣을 때: `python _art/refresh/slice_refresh.py cut boss_bael _art/inbox/refresh/boss_bael.png`
- 스크립트 점검: `python _art/refresh/slice_refresh.py --test`
- 칸끼리 그림이 붙어 있거나 한 칸이 비어 있으면 "regenerate"라고 멈춰요. 그때는 같은 프롬프트로 다시 생성해요.
