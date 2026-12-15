# Gemini 프롬프트 — UI 부품 10종 (한 장 아틀라스)

**쓰는 법**
1. Gemini(나노바나나)에서 새 채팅을 하나 열어요. 크리처, 배경 채팅과는 따로 써요.
2. 레이아웃 이미지 [`_art/GEMINI_ui_layout.png`](GEMINI_ui_layout.png)를 **첨부**하고, 아래 프롬프트를 한 번만 붙여 넣어요. 회색 칸이 각 부품 자리예요.
3. 받은 이미지를 `_art/inbox/ui_atlas.png`로 저장해요. (하위 폴더가 아니라 inbox 바로 아래)
4. Claude에게 알려 주세요. `_art/ingest.py`가 한 장을 10개로 자르고 칸 크기와 9-slice 규칙을 맞춰서 게임에 넣어요.

해상도: 부품마다 지금 게임에 보이는 크기는 그대로이고, 픽셀만 두 배로 촘촘하게 그려요(그림 512x288 격자).

UI는 게임이 늘려서 쓰는 9-slice 틀이라서 칸 크기와 모서리 규칙이 가장 중요해요. 모서리 장식이 가장자리까지 번지거나, 칸 크기·위치를 안 지킨 결과는 쓸 수 없어요. 그럴 땐 같은 프롬프트로 다시 생성해 주세요. 레이아웃 이미지의 파일이 바뀌었다면(`python _art/ui_kit/slice_ui_atlas.py --layout`) 새 걸 첨부해요.

```
Make one UI ATLAS image: ten separate pieces of a single UI kit for a dark gothic hell 2D action game, all in the same pixel style.

The attached image is the LAYOUT: keep its exact size and 16:9 shape, the pure green #00ff00 background, and every piece's position and size. Replace each grey box with the finished piece, filling the box exactly and nothing outside it. The two grey shades only mark the boxes and the 9-slice corner squares; ignore them as colours. Leave all the green between the pieces empty. Keep the bottom-right corner empty green. No text, letters, numbers, labels, logos or watermarks.

PIXEL GRID: the whole image is a 512 x 288 pixel grid, enlarged with nearest-neighbour, so every art pixel is one sharp square block, all blocks the same size. Use these small pixels for fine detail: delicate gold filigree scrolls, faceted gems with a highlight, chiselled stone with small cracks and bevels. Each box below is given in art pixels (width x height). Every piece is exactly its size, no more, no fewer.
FLAT PIXELS: no gradients, no soft edges, no glow, no blur, no semi-transparent pixels, no anti-aliasing. Shading is done with separate flat colours, pixel by pixel.
STYLE: detailed crisp 16-bit gothic vampire-castle pixel art. 1-pixel near-black outline #070204. Charcoal grey stone (cold, no purple), lit top and left, shaded bottom and right: light #58565e, mid #3a3a40, dark #27262a, deep shadow #1a191e. Antique gold filigree: #cda976, highlight #f6dea0, shadow #7a5a30. Crimson gems: dark #4a0f24, mid #740d24, bright #c41830, highlight #ff5c5c. Use only these colours.
9-SLICE RULES (they apply to every frame piece, i.e. every piece except the two crests; the game stretches these frames, so these matter most):
- The piece touches all four edges of its box. Nothing sticks out past it.
- Ornaments (gold filigree, gems, spikes) go ONLY inside the corner squares given for that piece. The lighter grey squares in the layout are those corner squares.
- Between two corners every edge is one repeating 1-pixel slice: every column of the top and bottom edges is identical, every row of the left and right edges is identical. No crack, gem or pattern along an edge (cracks and detail go in the corners only).
- Everything inside the corners is one flat very dark crimson #270e14. No shapes in the interior.
The two crests are not stretched: each fills its whole box, touching all four edges.

THE TEN PIECES, in layout order (left to right, top to bottom):

Top row:
1. Window frame, 64 x 72 pixels. Corner squares: left 18, right 18, top 26, bottom 18. A large window frame. The top 8 rows are empty except two small pointed gold crown spikes rising from the top-left and top-right corners, touching the top edge. The stone ring is 10 pixels deep: outline, bevelled charcoal stone, a 2-pixel gold inner line, outline. Each corner has a curling gold filigree bracket holding a small faceted crimson diamond gem.
2. Item card frame, 64 x 80 pixels. Corner squares: 18 on every side. The same 10-pixel stone ring, gold inner line and gold-filigree corners with crimson gems as the window frame, no crown spikes.
3. Card crest, 34 x 22 pixels. No corners. A faceted crimson diamond gem in a gold setting with two small feathered gold wings spreading left and right, sitting on top of a card.
4. Item slot, 32 x 32 pixels. Corner squares: 8 on every side. A recessed item slot: outline, then a 2-pixel bevel that is dark on top and left and lit on bottom and right (so it looks sunken), then an inner outline, and a small gold rivet on each outer corner.
5. Tooltip box, 32 x 32 pixels. Corner squares: 10 on every side. A light box for tooltips and speech bubbles: a thin 8-pixel charcoal ring with a gold line and a small bright gold diamond in each corner.

Middle row:
6. Button, 64 x 28 pixels. Corner squares: left 12, right 12, top 10, bottom 10. A button plate: thin charcoal stone ring with a gold line, a small gold point with a crimson gem on the left and right ends.
7. Hovered button, 64 x 28 pixels. Corner squares: left 12, right 12, top 10, bottom 10. Identical layout to the button, but the interior is a brighter crimson #5c0e1e instead of the dark fill, and the end gems are bright #ff5c5c.
8. Title nameplate, 80 x 28 pixels. Corner squares: left 16, right 16, top 10, bottom 10. Thin stone ring with a gold line, and a small faceted crimson diamond gem in gold filigree near each end, inside the corner squares.
9. Nameplate crest, 26 x 16 pixels. No corners. A small faceted crimson gem in gold with two short gold wings, sitting on top of a nameplate.

Bottom row:
10. Boss health bar frame, 128 x 20 pixels. Corner squares: left 22, right 16, top 8, bottom 4 (the two lighter squares in the layout are full-height end caps). The left 22 columns are a square stone socket with a gold filigree ring around a faceted crimson gem, and the right 16 columns are a gold spike cap with a crimson gem; both fill all 20 rows. Between them is a straight track, from top to bottom: 2 empty rows, 1 outline row, 4 lit stone rows, 1 outline row, then 6 rows of flat #270e14 (the bar fill shows here), 1 outline row, 4 dark stone rows, 1 outline row. Every column of the track is identical.
```

→ 저장: `_art/inbox/ui_atlas.png`
