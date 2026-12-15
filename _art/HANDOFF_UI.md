# Handoff: UI overhaul + Gemini art pipeline (2026-12-15)

Written for the next Claude session. Nothing below is committed yet; `git status` shows it all.

## Where things stand
- **UI code: done, compiles** (`dotnet build Assembly-CSharp.csproj` gives 0 errors). Not yet seen in the running game: the Unity Editor holds the project lock, so batch build and capture are blocked. Ask the user to press Play, or to close the Editor so you can build.
- **UI art: a hand-drawn kit is installed** in `Assets/Resources/Art/ui_*.png` (made by `_art/ui_kit/draw_kit.py`). The user now wants **Gemini to redraw the UI** under a strict spec. The kit stays as the fallback until then.
- **Creatures:** these are owned by the session "크리처 AI 개선·신규 4종·웨이브 증량" (Enemies.cs, Rooms.cs FightComplete, `sheets_minions.txt`, `_art/minions_new/wire.py`). Its code is in (ram, ghoul, spitter, cultist, behemoth) and it is waiting on Gemini's sheets.

## The Gemini loop (the user drives Gemini)
1. The user tells Gemini (agent mode): `do this _art/GEMINI_TASK.md`. Gemini then saves 10 UI PNGs and 5 creature sheets into `_art/inbox/`, and writes `_art/inbox/DONE.txt` when finished.
2. The user tells you "다했어". You then run:
   `.claude/skills/sprite-gen/.venv/Scripts/python.exe _art/ingest.py`
   - UI: `_art/ui_kit/ui_fit.py` keys out the `#00ff00` background and crops to the element. It samples each grid cell down to the exact spec size, then forces the 9-slice rules: corners keep their own pixels, edges become one repeated slice, and the interior becomes a flat `#270e14` fill. It writes 2x PNGs straight into `Assets/Resources/Art`. Any piece that is missing keeps the hand-drawn version. If `ui_button` came in but `ui_button_hover` didn't, the hover state is derived from the button.
   - Creatures: copies `inbox/<kind>_sheet.png` to `_art/minions_new/` and runs `wire.py`. Read wire.py's ENGINE / STYLE / PIXEL / GRID warnings.
3. Review before you call it done:
   - Build a contact sheet of the new `ui_*.png` and look at it.
   - Re-render the mockups. The scripts were in the old session's scratchpad and may be gone. Rebuilding them is easy: 9-slice each piece onto a 960x540 canvas, using the exact rects from Hud.cs (`Pick`/`Card`/`BrokerTalk`, `BuildInfo`, `Status`).
   - Gemini output that ignores the grid (an element that does not touch all four edges of its grid, or art drawn off its pixel grid) comes out blurry or shifted. Reject it and ask the user to have Gemini redo that file. Don't hand-fix it.

## The size contract (change all four places together)
| piece | grid WxH | corner l,r,t,b (1x) | `Ui.Cuts` in Core.cs (2x) |
|---|---|---|---|
| ui_panel | 32x36 | 9,9,13,9 | 18,18,26,18 |
| ui_card | 32x40 | 9,9,9,9 | 18,18,18,18 |
| ui_slot | 16x16 | 4,4,4,4 | 8,8,8,8 |
| ui_tooltip | 16x16 | 5,5,5,5 | 10,10,10,10 |
| ui_button / _hover | 32x14 | 6,6,5,5 | 12,12,10,10 |
| ui_plaque | 40x14 | 8,8,5,5 | 16,16,10,10 |
| ui_bar | 64x10 | 11,8,4,2 | 22,16,8,4 |
| ui_card_crest | 17x11 | — | drawn by `Ui.Skin(..., crest:true)` |
| ui_plaque_crest | 13x8 | — | same |

The four places that hold these numbers:
- `_art/GEMINI_TASK.md`, UI table
- `SPEC` in `_art/ui_kit/ui_fit.py`
- `cuts` in `_art/ui_kit/draw_kit.py`
- `Ui.Cuts` in `Assets/Scripts/Core.cs`

`ui_fit.py --test` round-trips the hand-drawn kit through the converter and must print OK. The boss bar's fill rect in `Hud.BossBar` (x+18, y+8, h 6, frame h 20) also depends on the bar art.

## UI code map (Hud.cs / Core.cs)
- `Ui.Skin(r, name, tint, crest)`: native IMGUI 9-slice from `Resources/Art/<name>`. It returns false when the art is missing, and every caller then falls back to the old flat drawing.
- Windows vs boxes:
  - `Ui.Frame` uses the horned `ui_panel` only for rects at least 300x200, and `ui_slot` for anything smaller. The caller's fill (and edge, for small boxes) is still drawn inside, so state colours like owned/locked/grade in Town, Hub and the dice game keep their meaning.
  - `Hud.Panel(r, edge, alpha, window)` uses `ui_panel` only with `window:true`: Pick broker, inventory, pause, ending and title. Everything else gets `ui_tooltip`.
  - Crests appear only on the Pick title, banner, inventory title and card tops.
- `Pick()`: plaque title; cards with paging (◀ ▶); shop mode (`Items.AtShop`) adds `BrokerTalk`, an animated `npc_broker` portrait with lines that react to the hovered card.
- `BuildInfo()` (Tab inventory) has three parts:
  - left: equipped items, 8 stats and currencies
  - right: grids for 타로 / 지옥 아이템 / 네거티브, with slots shrinking from 36 to 22 px to fit
  - bottom: a detail pane for the hovered or clicked item (`infoSel`)
- NPC speech goes through `Draw.Text(..., bubble:true)`, which calls `Ui.Bubble`. It's used in Props (shop/dice), Events:141 and Town:102.
- The Status HUD panel was enlarged to `(4,4,width+12,132)` so its frame does not cover the contents.

## Rules the user set
- Creature art keeps the existing style: the red imp and boar rider (`_art/references/creature_style/`), with a **1-pixel black outline**, not a thick one.
- Image generation stays free: Gemini app/agent on the user's Gemini Plus plan. Antigravity's `generate_image` returns HTTP 500 on this account, an entitlement problem on Google's side. Never switch to a paid API on your own.
- Do not pass `_art/references/ui/reference-01.png` (a commercial kit) to any generator. Use style words only.
- Model roles (memory): Opus main, Fable advisor, Sonnet for workers, Haiku for exploration.
- Commit only when the user asks.

## Open items
1. In-game check of shop, Tab inventory, HUD, boss bar, Town screens and the dice game. Town and dice were never mocked up.
2. Ingest and review Gemini's UI and creature output when the user says "다했어".
3. `GUI.color` above 1 is clamped, so hover cues rely on the outline and `ui_button_hover`. That's fine; just don't add >1 tints again.
