# Gemini 프롬프트 — 새 크리처 4종 (한 장짜리 아틀라스)

**쓰는 법**
1. Gemini(나노바나나)에서 새 채팅을 하나 열어요.
2. `_art/GEMINI_creatures_layout.png`를 첨부해요. 회색 칸이 프레임 하나의 실제 크기예요.
3. 아래 프롬프트 하나를 붙여 넣고 생성해요. 칸을 벗어나거나 크리처가 칸보다 크게 나오면 같은 프롬프트로 다시 생성해요.
4. 받은 이미지를 `_art/inbox/creatures/atlas.png`로 저장해요.
5. Claude에게 알려 주세요. 자르기, 색 정리, 게임 연결은 Claude가 해요 (`python _art/minions_new/snap_atlas.py atlas _art/inbox/creatures/atlas.png`).

Ember Grub(스피터)은 이미 게임에 들어가 있어서 이번에는 빼요. 위에서부터 Gnasher(구울), Chain Penitent(컬티스트), Skull Ox(램), Slag Golem(베히모스) 순서예요. 앞의 셋은 32×32 칸(8색), 맨 아래 베히모스는 64×64 칸(12색)이에요.

```
The attached image is the layout for one 16:9 sprite atlas. Keep its size, its pure green background and its box positions exactly. Draw one sprite frame inside each grey box, replacing the grey: the creature's feet touch the bottom edge of the box, and nothing is drawn outside the boxes. Leave the green between boxes empty. No text, letters, numbers, labels, logos, watermarks, grey boxes or lines in the result.

The boxes are the exact sprite size. Every box is a tiny pixel-art canvas: the three upper rows are 32 x 32 art pixels each and the bottom row is 64 x 64 art pixels each. So the pixels are big: each art pixel is one large sharp square block, all blocks exactly the same size across the whole image. Never draw with finer, smaller pixels than that, and no detail smaller than one block. A normal creature is only 20 to 28 blocks wide and at most 24 blocks tall, so it never fills its box. The bottom-row giant is 44 to 56 blocks wide.

There are four rows, one creature per row, an original 16-bit pixel art creature for a dark hell side-scrolling platformer. In each row the first 4 boxes are the MOVE loop, left to right, and the last 3 boxes (after the wider gap) are the ATTACK, left to right. Every frame faces RIGHT. Within a row it is the same creature with the same size and proportions in all 7 frames; only the pose changes. Feet on the same baseline.

ROW 1 (top) - Gnasher, a small hunched lesser demon: a bare bone skull for a head with an oversized underbite jaw of bone teeth, thin maroon body, a ridge of bone spikes down the spine, long arms ending in three bone claws, short digitigrade legs, a thin whip tail, small ember eye dots.
MOVE (4 frames, loop): fast hunched run on two legs, leaning forward, long arms swinging low, tail trailing.
ATTACK (3 frames): 1 deep crouch coiled to spring, jaw open; 2 airborne leap forward, both claws stretched ahead, body horizontal; 3 landing in a low crouch, claws on the ground.

ROW 2 - Chain Penitent, a thin hooded figure in a long ragged maroon robe, face hidden in black shadow with two ember eye dots, bare bone hands. It holds a short chain with a small bone censer at the end that glows ember inside. Narrow and tall.
MOVE (4 frames, loop): slow gliding walk, robe hem swaying, the censer swinging gently at its side.
ATTACK (3 frames): 1 both arms raised, the censer lifted above the head; 2 slamming the censer straight down onto the ground in front, chain taut, a small ember burst at the impact; 3 straightening up, lowering the chain back to rest.

ROW 3 - Skull Ox, a heavy four-legged hell bull, low and wide: thick maroon hide, a big bone skull plate covering its face like a plough, two thick forward-curving horns, bone spikes on the shoulder hump, cloven hooves, ember glow in the eye sockets.
MOVE (4 frames, loop): heavy trot, legs alternating diagonally, head held low, body bobbing slightly.
ATTACK (3 frames): 1 head lowered, one front hoof pawing the ground, weight pulled back on the hind legs; 2 full charge, body stretched forward, head down with horns leading, legs in a long stride; 3 skidding to a stop, front legs braced, head lifting.

ROW 4 (bottom, the big 64 x 64 boxes) - Slag Golem, a hulking brute of black cooled lava rock: massive shoulders and two enormous fists, a small head sunk low between the shoulders with two ember eye dots, short thick legs. Ember and ember-light lines glow in the cracks between the rock plates. A few bone shards stuck in its shoulders like trophies. It is much bigger than the creatures above.
MOVE (4 frames, loop): slow heavy stomping walk, upper body swaying side to side, fists dragging close to the ground.
ATTACK (3 frames): 1 both fists raised high overhead, body arched back, cracks glowing brighter; 2 both fists smashed into the ground in front, body bent forward, a few small rock chunks flying up; 3 pushing back up from the crouch, fists lifting.

COLOURS: rows 1 to 3 use ONLY these 8 colours, nothing else: #0e0810 outline, #4a0f18 deep maroon, #7a1820 maroon, #b8242a blood red, #e04a3a bright red, #a8906c bone shadow, #e8dcc0 bone, #ff6a1f ember. Row 4 uses ONLY those 8 plus these 4: #2a1218 near-black, #ffbe5a ember light, #3b2a2e dark rock, #6b5248 rock. The green background does not count.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow, no blur, no semi-transparent pixels, no anti-aliasing. Every edge is a hard pixel step.
OUTLINE AND LIGHT: a continuous 1-pixel #0e0810 outline around every silhouette. Light from the top-left, one shade darker on the bottom-right.
BACKGROUND: ONE perfectly flat pure green #00ff00 with no ground line, shadow or vignette. Nothing touches the image edge.
```
