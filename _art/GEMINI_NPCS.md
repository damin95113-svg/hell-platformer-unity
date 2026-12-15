# Gemini 프롬프트 — NPC 6종 (아틀라스 1장)

**사용법**
1. Gemini에서 **새 채팅**을 열어요.
2. 레이아웃 이미지 [`_art/GEMINI_npcs_layout.png`](GEMINI_npcs_layout.png)를 첨부해요. (회색 칸이 NPC 한 동작의 자리예요.)
3. 아래 프롬프트 하나를 그대로 붙여 넣어요.
4. 나온 그림을 `_art/inbox/npcs_atlas.png`로 저장해요.
5. Claude에게 "NPC 아틀라스 넣어줘"라고 말하면 `python _art/npc/slice_npcs.py cut _art/inbox/npcs_atlas.png`로 잘라서 `Assets/Resources/Art/npc_*.png` 6장이 만들어져요. (아틀라스를 못 읽으면 `python _art/npc/slice_npcs.py --test`로 도구만 확인해요.)

```
Make a NPC SPRITE ATLAS for a dark pixel-art platformer set in hell: six merchants and rivals met on the road to the demon throne, each drawn twice (a 2-frame idle loop).

The attached image is the LAYOUT: keep its exact size and aspect ratio, the flat green background, and every grey box's position and size. Draw each character frame INSIDE its grey box, filling the box and replacing the grey; nothing may cross the box edge. The thin light line along the bottom of each box is the ground: the feet (or the lowest point of the figure) stand exactly on that line. The grey shades only mark boxes; ignore them as colours. The boxes are the exact sprite size, so every art pixel is a big block: keep the shapes bold and simple, with few, large details.

Make one wide 16:9 image. No text, letters, numbers, labels, logos or watermarks.
PIXEL GRID: the whole image is a 320 x 180 pixel grid, enlarged with nearest-neighbour so every art pixel is one big sharp square block, all blocks the same size.
FLAT PIXELS: no gradients, no dithering, no soft edges, no glow, no blur, no semi-transparent pixels, no anti-aliasing.
OUTLINE: every character has a 1-pixel near-black outline (#0e0810) around its whole silhouette.
COLOURS: at most 12 colours per character, taken from this dark hell palette: #0e0810, #2a1218, #4a0f18, #7a1820, #b8242a, #e04a3a, #a8906c, #e8dcc0, #ff6a1f, #ffbe5a, plus at most 2 accent colours named for that character. No green anywhere on a character.
FACING: every character faces RIGHT, side-on, in both frames. The two frames of one character are the SAME figure at the SAME size in the SAME place in their box; only the named part moves, by a few pixels.
BACKGROUND: everything that is not a character is ONE perfectly flat pure green #00ff00. No shadows, no floor, no props outside the character, no green inside the characters.

LAYOUT: the boxes come in pairs (left box = frame 1, right box = frame 2), six pairs in two rows. Row 1 left to right: 1 broker, 2 collector, 3 priest. Row 2 left to right: 4 orobas, 5 smith, 6 duelist.

1 BROKER (boxes 32 x 40 pixels): a hooded hell merchant in a long patched coat of dark wine red with brown patches, the face a dark shadow under the hood with two small pale eyes, holding one hand up with a small glowing AMBER vial (accent: amber #ffbe5a and #ff6a1f only; no green vial). Frame 1: standing, vial raised. Frame 2: the chest lifts one pixel in a breath and the vial glints (a bright pixel on the glass).
2 COLLECTOR (boxes 32 x 40 pixels): a small hunched hoarder imp with pointed ears and a big grin, carrying a HUGE overstuffed sack on its back that bulges with trinkets (a coin, a goblet handle, a gem, a key poking out), rubbing its hands together in front of it. Skin dull red, sack in brown and bone. Frame 1: hands apart, leaning forward. Frame 2: hands rubbed together in front of the chest, the grin wider.
3 PRIEST (boxes 32 x 48 pixels): a tall black priest floating just above the ground in a long tattered cassock whose ragged hem trails off in points, with NO feet; a faceless dark hood (only a black void inside), a thin halo ring of dull violet (accent: #6a4a8a, the only extra colour) hanging above the head, one hand holding a small censer on a short chain. Frame 1: the censer hangs low and still. Frame 2: the censer swung forward and up, the hem sways one pixel. The figure hovers, so its lowest point (the hem) touches the bottom line.
4 OROBAS (boxes 40 x 48 pixels): a horse-headed demon gambler with a long muzzle, a short dark mane, and one gold tooth, wearing a dark waistcoat with a bone-coloured shirt and a small gold chain, shaking a bone-white dice cup in one hand. Frame 1: the cup held low at the chest. Frame 2: the cup raised high beside the head, mid-shake, with a tiny die jumping out.
5 SMITH (boxes 40 x 48 pixels): a huge-armed demon blacksmith with short curved horns, an enormous upper body and thick forearms, in a brown leather apron, holding a big hammer, standing behind a small dark-iron anvil at the right of his box. Accent: hot iron orange (#ff6a1f and #ffbe5a, used for the glowing iron on the anvil). Frame 1: the hammer raised high over the shoulder. Frame 2: the hammer down on the anvil, with two orange spark pixels.
6 DUELIST (boxes 40 x 48 pixels): a scarred blood knight in dented dark-iron armour with a closed helmet whose visor slit is dark, a tattered red cape, the point of a long sword planted in the ground in front of him with both hands resting on the pommel. Accent: a pale ember glow (#ffbe5a) only in the eye slit. Frame 1: still, the eye slit dim (dark). Frame 2: the cape stirs, its hem blown out a few pixels to the left, and the eye slit glows.
```

→ 저장: `_art/inbox/npcs_atlas.png`
