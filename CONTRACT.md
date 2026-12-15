# Hell Coup (가제): 횡스크롤 액션 플랫포머 로그라이크

New Unity 6000.6.7f1 project (Built-in pipeline, legacy Input, NO extra packages). It ports the systems of the top-down game
`C:\Users\User\Documents\다민\card-dungeon-unity` (READ ONLY: never edit that folder, it is being changed by another thread;
never touch `arcana-unity` either) into a side-scrolling action platformer roguelike. Genre feel: fast rooms, snappy
jump + dash, a build that snowballs. Do not copy any existing game's characters, art, names or levels.

Lore (cute and casual tone): a grunt demon picks up a fallen **heavenly relic** and stages a hell coup. Relic = weapon
(one equipped, swap), tarot = attack-shape augment, hell item = plain stats, curses ride on reversed tarot. Currency =
골드 (gold; `blood` in the code), HP = 영혼 (souls, counted in halves). Floors 1-5 end in a random Solomon demon (of 8), floor 6 = fake king
Belial, then the hooded shop broker reveals himself as the fallen angel. All player-facing text is Korean.
Source of truth for data and numbers: the source project's `Assets/Scripts/*.cs` (Relics.cs, ItemCards.cs, Enemies.cs,
BossPatterns.cs, Npcs.cs, Rift.cs, BloodAltar.cs, Chest.cs, Stage3.cs dice rules, Traps.cs, Inventory.cs). Port names,
texts, probabilities and numbers as they are; translate only the geometry (top-down room → side view with gravity).

## Hard rules for every worker
1. Edit ONLY the files you own (listed in your task). `Assets/Scripts/Core.cs` is the shared core: read it first, never edit it.
   If you need something from another module, call the signature in its stub file as written; do not change signatures.
   You may ADD public members to your own static class.
2. Do NOT open Unity, build, run or debug. All modules are merged and built once by the coordinator. Write code that compiles
   against Core.cs and the stubs as they are (C# 9, namespace `Hell`, static classes, no MonoBehaviours, no scenes, no prefabs,
   no new packages, no Physics2D, no coroutines). Re-read your file once at the end for compile errors (missing usings, name clashes).
3. Everything is immediate mode: game logic in `Tick()` at a fixed `G.DT` (1/60 s), drawing in `Draw()` with `Draw.Sprite/Rect/Line/Disc/Text`.
   World units are art pixels, y up, tile 16 px, view 480x270. Positions of bodies are bottom-centre (feet).
4. Art may be missing when the code is written: `Draw.Sprite` shows a placeholder box. Use exactly the sheet names in the
   asset table below so art drops in without code changes.
5. Keep code small and readable; one file per module. A shortcut with a known limit gets a `// shortcut:` comment.
6. Use relevant skills where they apply: Unity skills index at
   `C:\Users\User\AppData\Local\Claude-Data\claude_pzs8sxrjxfjjc\rpm\f57d66c1\16de196e\plugin_012dAT1EB1GCjar34htA97xJ\skills\using-unity\SKILL.md`
   (e.g. ui-imgui for OnGUI code); art workers follow the pixelcore skill (see Art).
7. Finish with a short report: files written, public API added, anything another module must call, known gaps.

## Fun bar (what "feels good" means here; code owners must hit these numbers)
- Player: run 135 px/s with ~0.05 s accel on ground, 0.08 s in air; jump apex ~4.2 tiles (68 px), variable height (release cuts
  upward speed to 45%), gravity x1.6 when falling; coyote time 0.10 s; jump buffer 0.12 s; air jump (Stats.airJumps);
  dash 0.13 s at 370 px/s, i-frames for the whole dash, cooldown 1.5 s (x Stats.dashCdMul), toward the cursor (along the floor when aiming down on the ground),
  one air dash per airtime, dash buffer 0.12 s; drop through platforms with Down+Jump; wall slide is NOT in.
  Fire while moving and in the air; firing never locks movement. Aim = mouse (G.P.aim). Fire input buffer 0.12 s. Melee: 3-hit combo that follows the cursor all the way around, 0.14 s between hits (0.22 s after the finisher), buffer 0.12 s, a dash goes toward the cursor and cancels a swing, but a maul wind-up charges through it. Ranged relics recover 30% slower and hit 15% softer (Weapons.RANGED_RECOVERY, RANGED_DAMAGE). One shot of a volley always flies on the aim line.
  Kill momentum: each kill gives +6% move and attack speed (cap 3 kills) for 2 s and takes 0.15 s off the dash cooldown.
- Hits: enemies flash white 0.1 s (`e.flash > 0` → draw with white:true), squash, knockback, particles in the shot's colour,
  damage numbers (Core does numbers). Camera kick (Cam.Kick, gone in under 0.1 s) of 4 px on a melee hit, 6 px on the finisher and 4 px on a kill; shake 3 px on player hurt, 6 px on boss slams. Core halves all of them (Cam.MOTION) to keep the screen calm. No hit-stop (user turned it off).
- Every enemy attack has a telegraph the player can read: 0.35-0.6 s wind-up pose/flash/line before damage; bosses 0.6-0.9 s.
  Contact damage only from attacking states or chargers, never from idle walkers standing still.
- Player hurt: 1 half soul (bosses' big moves 2), 1.0 s invulnerability (x Stats.invMul) with blinking, knockback away.
- Rooms are short (20-40 s of fighting). A floor = 6-8 rooms then the boss. The player picks the next room at 1-2 doors that show the
  room type (reward preview), so the route is a choice. Fight rooms give a reward on clear (chest logic of the source).
- Builds must change how you play: the relic's style and tarot shape changes are visible on screen at once.

## Core API (see Core.cs for the full comments)
`G` (state, events, rng), `Body`, `Room` (tiles: 0 air, 1 solid, 2 one-way platform, 3 spike), `Phys.Move/Ray/Sight/FloorAt/OnSpike/CircleRect`,
`PlayerState G.P` (hp in halves, blood, inv, aim, dashing), `Enemy` (fields + `Hurt(dmg, dir, shot, knock)` + `tick`/`draw` delegates),
`Shot` + `Shots.Add/Nearest/Clear`, `Inp` (x, up, down, jump, jumpHeld, dash, fire, fireDown, fireUp, interact, interactHeld, info),
`Cam.Shake/MouseWorld`, `Draw.*`, `Ui.*` (OnGUI helpers on a logical 960x540 screen), `Fx.Burst/Spark/Num`.
Main loop order per tick: Player, Weapons, each enemy's `tick`, Shots, Props, Rooms, Items, Fx; dead enemies are removed at the end.
Draw order: Rooms, Props, enemies' `draw`, Player, Weapons, Shots, Fx. OnGUI: world texts, Hud, Props.
Damage numbers: player base attack is 80 like the source (ATK_BASE); enemy and boss HP follow the source tables (HP_UP, BOSS_MUL).
Enemy → player damage is in half souls.

## Modules and owners (one file each, in Assets/Scripts)
| file | owns |
|---|---|
| Player.cs | movement, jump, dash, hurt/heal/death, calls `Weapons.Fire`, player drawing (idle/run/jump/dash/hurt + card-throw arm pose) |
| Items.cs + Weapons.cs | Stats, 12 relics, 22 tarot (+reversed, curses), hell items, pick modal data, shop stock, rift upgrades; firing every relic style in side view, on-hit effects |
| BossFurfur.cs | the floor 1 boss (part of Bosses): low flight, thunder, summoning circle, pose blending |
| Rider.cs | the elite rooms' boar rider: axe and charge attacks, pose blending |
| Enemies.cs | 8 minion kinds, waves by floor, enemy bullets, blood/soul/hell drops on kill (via Props) |
| Bosses.cs | 8 Solomon bosses, Belial, fallen angel; patterns with telegraphs; five items on kill, one to keep |
| Rooms.cs | room templates, floor flow and door choices, tiles/background drawing, traps, clear detection, floor change, win |
| Props.cs | pickups, chest, blood altar, rift, broker shop NPC + hint lines, Orobas dice game modal, interaction prompts |
| Hud.cs | HUD (souls, blood, relic, tarot/hell/curse rows, floor/room), boss bar, pick modal, title, pause, info(Tab), death, win, toasts, banners |
| Events.cs | the five "?" rooms (devil, duel, mirror, vault, soul) and the heal room's spring: looks, offers, results |
| Town.cs | people of the hub: blessing for one run, relic and hell item unlocks with the codex. `Town.Has(id)` gates every random relic and hell item |
| Hub.cs | throne room between runs (`G.NewRun(true)`), permanent growth bought with 왕관 조각 (`Hub.UPS`, read by `Items.Rebuild` through `Hub.Lv(id)`), run earnings (`Hub.Bank`), save in PlayerPrefs key `hellcoup_meta` |
| Core.cs, Qa.cs, Editor/* | coordinator |

Who calls what:
- Rooms: on entering a room set `G.room`, place `G.P.b.p = room.spawn`, zero velocity, call `G.RoomChanged()`, then `Props.Populate()`, and for
  Fight rooms `Enemies.SpawnWave()`, for Boss rooms `Bosses.Spawn(feet)`. When a Fight room has no enemies left: `room.cleared = true; G.OnRoomClear?.Invoke()`,
  open the exit doors. Boss room is cleared when `Bosses.Done`. After floor 6: `G.modal = "win"`.
- Props subscribes `G.OnRoomClear` to drop the clear reward (chest rules from Chest.cs) at `room.slots[0]`.
- Enemies subscribes `G.OnKill` for drops (gold always, a soul rarely, never items) through `Props.DropBlood/Spawn`. Gold flies to the player after 1.5 s; items, tarot packs and relics are taken with E.
- Bosses: on the floor boss's death `Props.SpawnChoice` lays out five items, one to keep; floor 6 has none.
- The rift raises the relic every time it is paid (15, 35, 70 gold). A curse always pays for its price (`Items.CURSES`); none of them touches the controls.
- Player death: `G.P.dead = true; G.modal = "dead"`. Hud restarts with `G.NewRun()`.
- Pick modal: Items fills `Items.pick`, sets `G.modal = "pick"`; Hud draws it and calls `Items.Choose(i)`; Items sets `G.modal = null` when done.

## Art (all made with pixelcore)
Skill: `C:\Users\User\Documents\다민\_vendor\pixelcore\skills\pixelcore\SKILL.md` (read it and follow its workflow, laws and round.mjs clock).
Chrome for its scripts: `export CHROME="C:/Program Files/Google/Chrome/Application/chrome.exe"` (selftest already passes; ffmpeg is absent: PNG only).
Work in `hell-platformer-unity/_art/<your-name>/` (pixelcore projects and scripts). Deliver PNG strips to
`hell-platformer-unity/Assets/Resources/Art/<sheet>.png` plus your own manifest `Assets/Resources/Art/sheets_<your-name>.txt`
with one line per sheet: `name cellW cellH [c]` (`c` = centre pivot; default pivot is bottom-centre: feet on the bottom row of the cell,
centred in x). Every sheet is ONE horizontal strip of equal cells, transparent background (RGBA, hard alpha 0/255, no AA, no glow halo),
1 art px = 1 px. Characters face RIGHT. Example of turning an engine capture into a transparent strip (final + depth, depth-keyed):
`C:\Users\User\Documents\다민\_vendor\art-work\gen\gen.mjs` (`boss()`), PNG helper `lib.mjs` next to it (copy, do not edit there).
Also write a 4x contact sheet PNG of your sheets on a dark wine background to `_art/<your-name>/contact.png` and LOOK at it before handing over.

Art bible (one world, every sheet):
- Hell seen as a storybook: cute, chunky, readable silhouettes; big heads, small bodies; no gore.
- Palette: deep wine/black-violet shadows (#14090e, #2a0f1c, #3b1220), crimson and ember mids (#7a1830, #c0303a, #e8643c), warm lamp
  highlights (#f4c15a, #ffe9a8); the protagonist's accent is hot pink (#ff3d8a, #ff9cc2) and nothing else uses it; heavenly things
  (relics, relic shots, the angel) are white-gold-pale cyan (#ffffff, #ffe9a8, #9be7ff) so "heaven light" always pops against hell.
  Enemy bullets are saturated red-orange with a dark core outline so they never read as relic light.
- Key light from the top-left on every sprite; 3-5 step ramps per material; clusters not speckle; a 1 px dark wine outline (#14090e) on
  characters and pickups for readability against busy backgrounds (not on tiles or backgrounds).
- Motion: whole pixels, held frames; idle = breathing 2 fps feel, run cycles with clear contact poses.

Asset table (sheet name: cell, frames; all horizontal strips):
- Player (reference for the design, measured not pasted: `C:\Users\User\Documents\다민\sprites\protagonist_sheet.png`: a little witch-hat demon girl,
  pink/black split bob, round pink glasses, checker-lined poncho, tarot cards in hand, chunky boots). Body about 24 px tall in a 32x32 cell:
  `player_idle` 32x32 x4, `player_run` x6, `player_jump` x2 (rise, fall), `player_dash` x2, `player_hurt` x1, `player_dead` x4, `player_throw` x2 (arm flick, overlays idle/run timing)
- NPC: `npc_broker` 32x40 x2 (hooded plain merchant, face hidden), `npc_orobas` 40x48 x2 (horse-headed demon gambler, honest and stiff)
- Minions, each `<k>_move` x4 and `<k>_atk` x3 (wind-up, strike, recover), 24x24 unless noted: `imp` (pitchfork grunt), `bat` (flyer; design reference
  `C:\Users\User\Documents\다민\card-dungeon-unity\Assets\Resources\Pixel\bat_fly.png`), `archer` (bone bow), `hound` 32x24 (charger), `mage` (floating caster),
  `eye` (stationary turret eye on a stalk), `brute` 40x40 (big slow smasher), `slime` (blood slime, hops)
- Bosses 64x64, each `boss_<id>_idle` x2 and `boss_<id>_atk` x2 (wind-up, strike), covered in dangling heavenly relics (white-gold trinkets):
  `bael` (toad, cat and man heads), `paimon` (king on a camel with a trumpet), `asmodeus` (three heads, lance, small dragon mount), `astaroth` (dragon rider holding a viper),
  `amon` (wolf with a snake tail, fire breath), `stolas` (crowned owl with stars), `barbatos` (hunter with a bow), `gremory` (duchess on a camel, hearts),
  `belial` (showy beautiful angel-demon on a fire chariot), `angel` 80x80 (the broker without the hood: fallen angel, dark wings, cracked halo)
- Tiles, 16x16 x16 strip per theme, `tiles_1` (ash wasteland islands, floors 1-2), `tiles_2` (blood cathedral, floors 3-4), `tiles_3` (royal hell palace, floors 5-6).
  Index: 0 inner fill, 1 top, 2 top-left corner, 3 top-right corner, 4 left wall, 5 right wall, 6 bottom, 7 bottom-left, 8 bottom-right,
  9 one-way platform middle, 10 platform left end, 11 platform right end, 12 spikes, 13 inner fill variant, 14 inner fill variant, 15 top variant
- Backgrounds per theme n=1..3, 480x270 single cell, tile horizontally (left and right edges must match): `bg_<n>_0` far (opaque sky and far shapes),
  `bg_<n>_1` mid (transparent, silhouettes), `bg_<n>_2` near (transparent, lower third only, darker)
- Props: `chest` 32x24 x3 (shut, opening, open), `altar` 48x32 x2 (idle, lit), `circle` 64x16 x4 (summoning circle filling with blood), `rift` 48x96 x4 (crack of heaven light, loop),
  `door` 32x48 x3 (sealed, open, entered), `brazier` 16x32 x4, `statue` 48x64 x1 (angel statue), `barrel` 16x20 x1, `sign` 16x16 x8 (door icons: fight, chest, shop, altar, rift, dice, boss, start)
- Pickups (centre pivot): `pk_blood` 8x8 x4, `pk_soul` 12x12 x2 (full, half), `pk_tarot` 16x20 x2 (card pack, cursed pack), `pk_relic` 16x16 x4 (white light orb, loop)
- Icons 16x16 (centre pivot): `icon_relic` x12 in the order of RELICS in Relics.cs (light, feather, halo, lance, censer, bell, sword, cherub, water, shield, harp, trumpet),
  `icon_hell` xN in the order of the HELL table in Relics.cs, `icon_curse` xN in the order the curses appear in Relics.cs/ItemCards.cs (write the order into your manifest as comments),
  `ui_soul` 12x12 x3 (full, half, empty), `ui_blood` 10x10 x1
- Shots and fx (centre pivot, facing right): `shot_light` 8x8 x2, `shot_feather` 12x6 x1, `shot_lance` 24x6 x1, `shot_water` 10x10 x2, `shot_ring` 12x12 x2, `shot_shadow` 8x8 x2,
  `shot_card` 10x8 x2 (the thrown tarot card, default look of the player's hand), `shot_enemy` 8x8 x2, `fx_slash` 48x32 x3, `fx_hit` 16x16 x4, `fx_boom` 32x32 x5
- Tarot card faces: reuse the user's existing tarot pixel atlases (`card-dungeon-unity/Assets/Resources/Tarot/*.bytes`, layout in `TarotArt.cs`); the Hud owner copies them.
- Title: `title` 480x270 x1 (key art: the little demon on an ash island under a cracked sky with one beam of heaven light)
