using System;
using UnityEngine;
using Art = Hell.Draw;

namespace Hell
{
    public static class Rooms
    {
        public static int roomNo, roomCount;
        public static RoomType[] NextChoices { get; private set; } = Array.Empty<RoomType>();

        // Maps read top to bottom. P and X mark feet.
        static readonly string[] Start =
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "................======........",
            "..............................",
            "..............................",
            ".........=====................",
            "..............................",
            "...P..........s...........X...",
            "##############################",
            "##############################",
        };

        static readonly string[] Calm =
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..P....s...s...s...s......X...",
            "##############################",
            "##############################",
        };

        static readonly string[] Arena =
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "............======............",
            "..............................",
            "..............................",
            "....=====............=====....",
            "..............................",
            "..P............s..........X...",
            "##############################",
            "##############################",
        };

        static readonly string[] Gallery =
        {
            "################################################################",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#..............................................................#",
            "#...................========................==========.........#",
            "#..............................................................#",
            "#........==========.................=========.........======...#",
            "#..............................................................#",
            "#..P.........e......e..##...e...s.......e..##.e...e..s..e..eX..#",
            "################################################################",
        };

        static readonly string[] Kiln =
        {
            "######################################################################",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#....................................................................#",
            "#.........................................=========.........======...#",
            "#...................................c................................#",
            "#.........=========....================............========..........#",
            "#................................................##..................#",
            "#..P.........e.......e..##...e.^^^.s.....e....e..##..e.....s.e....Xe.#",
            "######################################################################",
        };

        static readonly string[] Terraces =
        {
            "##########################################################################",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#........................................................................#",
            "#............................==========..................................#",
            "#...........................................................==========...#",
            "#..................========.............=========........................#",
            "#......==========.................................=======................#",
            "#.......................###..............................................#",
            "#..P.........e......e.#####..e.......s.....e.....e.....e..##...s.e...eX..#",
            "##########################################################################",
        };

        static readonly string[] Aqueduct =
        {
            "##############################################################################",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#............................................................................#",
            "#.......................................................=========............#",
            "#.................................==========.................................#",
            "#..........=========....=========............m..======.............=======...#",
            "#............................................................................#",
            "#..P..........e.......e...##....e.^^^^.s....e....e..^^^.e...##t.e..s....e.X..#",
            "##############################################################################",
        };

        static readonly string[] BellTower =
        {
            "####################################################################",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#..................................................................#",
            "#............................========..............................#",
            "#................============........===========..........========.#",
            "#..................................m...............................#",
            "#.......==========..............................=========..........#",
            "#.....................##...........................................#",
            "#..P........e....e....##.e........s....e....e......e..##.s.e..e.X..#",
            "####################################################################",
        };

        static readonly string[] Procession =
        {
            "################################################################################",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#..............................................................................#",
            "#.........................========.................=========...................#",
            "#.........============.................=========..............==========.......#",
            "#..............................................................##..............#",
            "#..P...........e.......e...###...e...t..s.....e.###..e...t..e..##e...s...e..X..#",
            "################################################################################",
        };

        static readonly string[] Cistern =
        {
            "########################################################################",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#......................................................................#",
            "#.................................c........==========..................#",
            "#.............................==========.................m.............#",
            "#.........=========....======........................==========........#",
            "#......................................................................#",
            "#..P........e.......e..##...e.^^^^..s.....e...e..##.e..^^^^..s.e..e.X..#",
            "########################################################################",
        };

        static readonly string[] Watchtower =
        {
            "##################################################################",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#................................................................#",
            "#............................========............................#",
            "#........................................========................#",
            "#...................=======......................................#",
            "#......................................m.........=========.......#",
            "#........=========........................................=====..#",
            "#................................................................#",
            "#..P........e.......e..##...e....s......e...e..##e.....s.e..e.X..#",
            "##################################################################",
        };

        static readonly string[] Throne =
        {
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "...............................",
            "..P............s............X..",
            "###############################",
            "###############################",
        };

        // The three scripted early rooms (floor 1 rows 0, 3, 5; also in the ordinary vertical pool). Design rules:
        // single jump tops out at ~49 px, so a plain step rises at most 3 tiles (2-3 tile gaps); a 4-5 tile rise asks for the air jump;
        // every drop is 4-6 tiles so its landing is on screen before the player leaves the ledge; walkers never leave their ledge,
        // so each fight sits on one wide floor and the ledges above it are the player's escape. The door ends the route.

        // Ash Stair (climb). Duel on the floor under the stair; a stone spine splits a safe zigzag chimney (left, 3-tile steps)
        // from a fast lane of one-way perches (right, air-jump rises); a tunnel through the spine at row 16 swaps lanes.
        // Both lanes surface on the summit deck where the second fight starts; the door waits on the raised dais at the far end.
        static readonly string[] AshStair =
        {
            "################################",
            "#.........#####.....##.........#",
            "#.........#####.....##.........#",
            "#.........#####.....##.........#",
            "#.........#####.....##.........#",
            "#...................##.........#",
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#........................se..X.#",
            "#..=====................########",
            "#.......................########",
            "#|...........e..e.e.....########",
            "#===========########====########",
            "#...........########...........#",
            "#...........########...........#",
            "#####..........................#",
            "#####..........s...............#",
            "#.......############=====......#",
            "#.......############...........#",
            "#...........########...........#",
            "######......########...........#",
            "######......########...........#",
            "#...........########..=====....#",
            "#.......############...........#",
            "#.......####...................#",
            "#..............................#",
            "######....................e....#",
            "######..................=====..#",
            "#..............................#",
            "#......=====...................#",
            "#..............................#",
            "#..P........e........e.....e...#",
            "################################",
        };

        // Broken Stair (climb, switchback). Shield guard mid-floor with the archer behind it toward the wall; a perch lets the
        // player vault the guard. The route runs up the right-wall shaft, then up a flying stair right-to-left, then back along the
        // gallery to the door. The shaft continues with air-jump perches straight to the door end: faster, but you surface behind
        // the line. Upper fight: guard on the deck, archer on the perch above it, blade on the dais by the door.
        static readonly string[] BrokenStair =
        {
            "################################",
            "#...........######.............#",
            "#...........######.............#",
            "#...........######.............#",
            "#...........######.............#",
            "#..............................#",
            "#..............................#",
            "#.............e................#",
            "#...........=====.......e......#",
            "#.....................####.....#",
            "#|..........e.........####s..X.#",
            "#=======##################=====#",
            "#.......##################.....#",
            "#..............................#",
            "#######........................#",
            "#######........................#",
            "#######.....................===#",
            "#......#####...................#",
            "#......#####...................#",
            "#......#####...................#",
            "#...........#####..............#",
            "#...........#####...........===#",
            "#...........#####..s...........#",
            "#................#####.........#",
            "#................#####.........#",
            "#................#####.........#",
            "#.....................######===#",
            "#.....................######...#",
            "#............................e.#",
            "#...........................===#",
            "#..............................#",
            "#............................e.#",
            "#.........=====.............===#",
            "#..............................#",
            "#..P............e........e.....#",
            "################################",
        };

        // Sluice (descent). Hound and blade come from the right along the top gallery, the wall behind the start stops a
        // baited charge, the perch lets the player hop it. Down through the gallery's open end, then 5-tile drops that switch
        // sides (ledge, shelf with a flame vent, chute, one-way step), each landing visible before the drop, into the bottom
        // hall where the second fight comes from the door side only.
        static readonly string[] Sluice =
        {
            "################################",
            "#........................#####.#",
            "#........................#####.#",
            "#........................#####.#",
            "#........................#####.#",
            "#........====..................#",
            "#..............................#",
            "#..P............e........e...e.#",
            "#######################========#",
            "#######################........#",
            "#######........................#",
            "#######........................#",
            "#######........................#",
            "#######.................########",
            "#######.................########",
            "#######....................#####",
            "#######....................#####",
            "#######......t.....s.......#####",
            "#........###############...#####",
            "#........###############...#####",
            "#..........................#####",
            "#..........................#####",
            "#..........................#####",
            "#########......................#",
            "#########......................#",
            "#..............................#",
            "#..............................#",
            "#..............................#",
            "#.........=======..............#",
            "#..............................#",
            "#...................====.......#",
            "#..............................#",
            "#|.................e...e.se.X..#",
            "################################",
        };

        const int VerticalLayoutCount = 3;
        static readonly string[][] Fights = {
            AshStair, BrokenStair, Sluice, Gallery, Kiln, Terraces, Aqueduct, BellTower, Procession, Cistern, Watchtower
        };
        static readonly string[] FloorNames = { "로비", "블랙잭 라운지", "금고", "하이롤러 룸", "펜트하우스", "타락천사의 옥좌" };
        internal static string FloorTitle => $"{G.floor}층 · {FloorNames[G.floor - 1]}";
        public static bool Elite => NodeMap.Current?.Elite == true;
        static readonly float[] Scroll = { .1f, .3f, .6f };
        static readonly Color Wine = Pal.Wine, Ember = Pal.Ember, Gold = Pal.Gold;
        /// Art theme 1-3 of the floor (tiles_n, bg_n_*): two floors each.
        internal static int Theme => Hub.on ? 3 : (G.floor + 1) / 2; // the throne room is palace-themed
        static int lastFight = -1, enteringDoor = -1;
        const int FadeTicks = 15, T = Room.T;
        static int fade; // positive: ticks until room swap; negative: fading back into play
        static Vector2 jet;
        static int jetTick;
        internal static bool Leaving => fade > 0;

        public static void Init()
        {
            Validate(Start, "Start");
            Validate(Calm, "Calm");
            Validate(Arena, "Arena");
            Validate(Throne, "Throne");
            for (int i = 0; i < Fights.Length; i++) Validate(Fights[i], $"Fight {i + 1}");
        }

        static void Validate(string[] rows, string name)
        {
            int starts = 0, exits = 0, slots = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i].Length != rows[0].Length)
                {
                    Debug.LogError($"Rooms: {name} row {i + 1} has the wrong width.");
                    return;
                }
                for (int x = 0; x < rows[i].Length; x++)
                {
                    char c = rows[i][x];
                    if (c == 'P') starts++;
                    if (c == 'X') exits++;
                    if (c == 's') slots++;
                    if ("PefXs".IndexOf(c) >= 0 && (i + 1 >= rows.Length || x >= rows[i + 1].Length || "#=".IndexOf(rows[i + 1][x]) < 0))
                        Debug.LogError($"Rooms: {name} unsupported {c} at column {x + 1}, row {i + 1}.");
                }
            }
            if (starts != 1 || exits != 1 || slots == 0) Debug.LogError($"Rooms: {name} requires one P, one X and at least one s.");
        }

        public static void NewRun()
        {
            fade = 0;
            enteringDoor = lastFight = -1;
            StartFloor();
        }

        public static void StartFloor() // public for QA floor jumps
        {
            NodeMap.Generate();
            fade = Mathf.Min(fade, 0);
            enteringDoor = -1;
            Enter();
            Hud.Banner(FloorTitle);
        }

        public static void DebugEnter(RoomType type)
        {
            NodeMap.DebugSelect(type);
            fade = 0;
            enteringDoor = -1;
            Enter();
        }

        /// The hub between runs: one calm room with the throne; its door starts the run.
        public static void EnterHub()
        {
            fade = -FadeTicks;
            enteringDoor = -1;
            Load(Throne, RoomType.Start, false);
            Props.Spawn("throne", G.room.slots[0]);
            Hud.Banner("왕좌의 방", "왕좌에서 강해지고, 문으로 출정한다");
        }

        static void Enter()
        {
            var node = NodeMap.Current;
            RoomType type = node.Type;
            roomCount = NodeMap.RowCount;
            roomNo = node.Row + 1;
            string[] map = Calm;
            if (type == RoomType.Start) map = Start;
            if (type == RoomType.Boss) map = Arena;
            int encounter = G.floor == 1 && type == RoomType.Fight ? node.Row switch {
                0 => 1, 3 => 2, 5 => 3, _ => 0
            } : 0;
            if (type == RoomType.Fight)
            {
                if (encounter > 0) lastFight = encounter - 1;
                else if (node.Row == 0 || G.Chance(.5f))
                    lastFight = G.PickNot(VerticalLayoutCount, lastFight < VerticalLayoutCount ? lastFight : -1);
                else
                    lastFight = VerticalLayoutCount + G.PickNot(Fights.Length - VerticalLayoutCount, lastFight - VerticalLayoutCount);
                map = Fights[lastFight];
            }
            Load(map, type, encounter == 0 && G.Chance(.5f), encounter);
        }

        static void Load(string[] map, RoomType type, bool mirror, int encounter = 0)
        {
            int w = map[0].Length, h = map.Length;
            var r = new Room { W = w, H = h, t = new byte[w, h], type = type, meleeEncounter = encounter, cleared = type != RoomType.Fight && type != RoomType.Boss };
            Devices.Clear();
            G.room = r;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 feet = Room.Feet(x, y);
                char kind = map[h - y - 1][mirror ? w - x - 1 : x];
                switch (kind)
                {
                    case '#': r.t[x, y] = Room.SOLID; break;
                    case '=': r.t[x, y] = Room.PLAT; break;
                    case '^': r.t[x, y] = Room.SPIKE; break;
                    case 'P': r.spawn = feet; break;
                    case 'X': r.exit = feet; break;
                    case 'e': case 'f': r.spawns.Add(feet); break;
                    case 's': r.slots.Add(feet); break;
                    case '|': r.battleGateY = feet.y; break;
                    case 'm': case 'c': case 't': Devices.Spawn(kind, feet); break;
                }
            }
            float mid = r.PxW / 2;
            if (type == RoomType.Fight)
            {
                Vector2 center = (r.spawn + r.exit) / 2f;
                jet = r.slots[0];
                foreach (var spot in r.slots)
                    if ((spot - center).sqrMagnitude < (jet - center).sqrMagnitude) jet = spot;
                r.slots.Sort((a, b) => (a - r.exit).sqrMagnitude.CompareTo((b - r.exit).sqrMagnitude));
            }
            else
            {
                r.slots.Sort((a, b) => Mathf.Abs(a.x - mid).CompareTo(Mathf.Abs(b.x - mid)));
                jet = r.slots[0];
            }
            jetTick = 0;
            NextChoices = type == RoomType.Boss && G.floor == G.LAST ? Array.Empty<RoomType>() : new[] { RoomType.Start };
            G.P.b.p = r.spawn;
            G.P.b.v = Vector2.zero;
            G.P.b.ground = true;
            G.P.face = mirror ? -1 : 1;
            G.RoomChanged();
            Props.Populate();
            if (type == RoomType.Fight)
            {
                if (encounter > 0) Enemies.StartMeleeEncounter(encounter, r);
                else Enemies.SpawnWave(r, false, Elite);
            }
            if (type == RoomType.Boss) Bosses.Spawn(new Vector2(mid, r.spawn.y));
        }

        static Vector2 DoorPos(int i) => G.room.exit + Vector2.right * (i * 62);

        static bool DoorInReach(Vector2 position)
        {
            Vector2 delta = G.P.b.p - position;
            return Mathf.Abs(delta.x) <= 20 && delta.y >= -2 && delta.y <= 18;
        }

        internal static void EnterChoice(int i)
        {
            NodeMap.Advance(i);
            fade = -FadeTicks;
            Enter();
        }

        static bool JetLive => G.floor >= 2 && G.room.type == RoomType.Fight && !G.room.cleared;
        static Rect JetBounds => new Rect(jet.x - 8, jet.y, 16, 36);

        public static void Tick()
        {
            if (G.P.dead || G.modal != null) return;
            if (fade > 0)
            {
                if (--fade > 0) return;
                if (Hub.on) { G.NewRun(); return; }
                enteringDoor = -1;
                fade = -FadeTicks;
                if (G.room.type == RoomType.Boss) { G.floor++; StartFloor(); }
                else NodeMap.Show(false);
                return;
            }
            if (fade < 0) fade++;
            Devices.Tick();
            var r = G.room;
            if (!r.cleared && FightComplete(r))
            {
                r.cleared = true;
                if (r.type == RoomType.Fight) G.OnRoomClear?.Invoke();
                else if (G.floor == G.LAST) { G.modal = Modal.Win; return; }
            }
            if (JetLive)
            {
                // Traps.cs plate cycle: dormant, telegraph, then a short burst from the floor.
                jetTick = (jetTick + 1) % 204;
                if (jetTick >= 168) Player.HurtIn(JetBounds, 1, jet);
            }
            if (!r.cleared || fade != 0 || !Inp.interact) return;
            for (int i = 0; i < NextChoices.Length; i++)
            {
                if (!DoorInReach(DoorPos(i))) continue;
                Inp.interact = false;
                enteringDoor = i;
                fade = FadeTicks;
                break;
            }
        }


        static bool FightComplete(Room room)
        {
            if (room.type == RoomType.Fight) Enemies.ReinforceMeleeEncounter(room);
            if (G.enemies.Exists(e => !e.dead)) return false;
            if (room.type != RoomType.Fight) return Bosses.Done;

            if (room.fightWave == 0)
            {
                room.fightWave = 1;
                string direction = room.battleGateY <= 0 ? "안쪽으로 전진" :
                    room.exit.y > room.spawn.y ? "위층으로 올라가기" : "아래층으로 내려가기";
                Hud.Banner(direction, "다음 전투 구역에 적이 남아 있다");
            }
            if (room.fightWave == 2) return true;
            if (!room.InInnerBattle(G.P.b.p, room.battleGateY > 0 ? 4 : 24)) return false;
            room.fightWave = 2;
            Enemies.SpawnWave(room, true, Elite);
            Hud.Banner("두 번째 전투");
            return false;
        }

        static int TileFrame(Room r, int x, int y, byte tile, int hash)
        {
            if (tile == Room.SPIKE) return 12;
            if (tile == Room.PLAT)
            {
                if (r.At(x - 1, y) != Room.PLAT) return 10;
                if (r.At(x + 1, y) != Room.PLAT) return 11;
                return 9;
            }
            bool left = r.At(x - 1, y) != Room.SOLID, right = r.At(x + 1, y) != Room.SOLID;
            if (r.At(x, y + 1) != Room.SOLID)
            {
                if (left) return 2;
                if (right) return 3;
                return hash % 5 == 0 ? 15 : 1;
            }
            if (r.At(x, y - 1) != Room.SOLID) return left ? 7 : right ? 8 : 6;
            if (left) return 4;
            if (right) return 5;
            switch (hash % 7)
            {
                case 0: return 13;
                case 1: return 14;
                default: return 0;
            }
        }

        static readonly Color BgTint = new Color(.66f, .64f, .72f); // backgrounds sit back so enemies and tiles read
        static void Background(int theme, float halfWidth)
        {
            var cam = Cam.pos;
            for (int i = 0; i < Scroll.Length; i++)
            {
                string sheet = $"bg_{theme}_{i}";
                if (!Art.Has(sheet)) continue;
                float origin = Mathf.Round(cam.x * (1 - Scroll[i]));
                float left = origin + G.VW * Mathf.Floor((cam.x - halfWidth - origin) / G.VW);
                float bottom = Mathf.Round((cam.y - G.VH / 2f) * (1 - .25f * Scroll[i]));
                for (float x = left; x < cam.x + halfWidth; x += G.VW)
                {
                    Vector2 p = new Vector2(x + G.VW / 2, bottom);
                    Art.Sprite(sheet, 0, p, layer: -100 + i, col: BgTint);
                    if (i == 0 && bottom + G.VH < cam.y + G.VH / 2 + 8)
                        Art.Sprite(sheet, 0, p + Vector2.up * G.VH, layer: -100, col: BgTint);
                }
            }
        }

        static void DrawJet()
        {
            bool firing = jetTick >= 168;
            bool warning = jetTick >= 132 && !firing;
            Art.Rect(new Rect(jet.x - 10, jet.y, 20, 3), Wine, 6);
            Color light = warning && jetTick / 4 % 2 == 0 ? Gold : Ember;
            Art.Rect(new Rect(jet.x - 8, jet.y + 1, 16, 2), light, 7);
            if (warning)
            {
                for (int y = 6; y < 36; y += 7)
                    Art.Rect(new Rect(jet.x - 1, jet.y + y, 2, 3), light, 7);
            }
            if (!firing) return;
            Art.Rect(JetBounds, Ember, 7);
            Art.Rect(new Rect(jet.x - 4, jet.y, 8, 29 + jetTick % 5), Gold, 8);
        }

        public static void Draw()
        {
            var r = G.room;
            int theme = Theme;
            float halfWidth = Mathf.Max(G.VW / 2f, Cam.cam.aspect * G.VH / 2) + 10, hx = G.VW / 2 + 10, hy = G.VH / 2 + 10;
            if (Cam.Spinning) halfWidth = hx = hy = Mathf.Max(halfWidth, 286); // dizzy: the turning view shows its whole diagonal
            if (!DepthScenery.DrawWorld(theme, halfWidth)) Background(theme, halfWidth);
            string sheet = $"tiles_{theme}";
            bool art = Art.Has(sheet);
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Cam.pos.x - hx) / T));
            int x1 = Mathf.Min(r.W - 1, Mathf.FloorToInt((Cam.pos.x + hx) / T));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((Cam.pos.y - hy) / T));
            int y1 = Mathf.Min(r.H - 1, Mathf.FloorToInt((Cam.pos.y + hy) / T));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                byte tile = r.t[x, y];
                if (tile == Room.AIR) continue;
                Vector2 p = Room.Feet(x, y);
                int hash = ((x * 73856093) ^ (y * 19349663)) & int.MaxValue;
                if (art) Art.Sprite(sheet, TileFrame(r, x, y, tile, hash), p, layer: 0);
                else if (tile == Room.SOLID) Art.Rect(new Rect(p.x - 8, p.y, T, T), Wine, 0);
                else if (tile == Room.PLAT) Art.Rect(new Rect(p.x - 8, p.y + 13, T, 3), Ember, 0);
                else
                {
                    for (int k = 0; k < 2; k++)
                    {
                        Art.Rect(new Rect(p.x - 8 + k * 8, p.y, 7, 5), Color.red, 0);
                        Art.Rect(new Rect(p.x - 6 + k * 8, p.y + 5, 3, 5), Color.red, 0);
                    }
                }
                if (!Hub.on && tile == Room.SOLID && x % 13 == 5 && r.At(x, y + 1) == Room.AIR && r.At(x, y + 2) == Room.AIR)
                    Art.Sprite("brazier", Art.Anim("brazier", 8, G.time), p + Vector2.up * T, layer: 5);
            }

            Devices.Draw();
            if (JetLive) DrawJet();
            float alpha = fade > 0 ? 1 - fade / (float)FadeTicks : -fade / (float)FadeTicks;
            int visibleDoors = r.cleared ? NextChoices.Length : Mathf.Max(1, NextChoices.Length);
            for (int i = 0; i < visibleDoors; i++)
            {
                Vector2 p = DoorPos(i);
                Art.Sprite("door", !r.cleared ? 0 : enteringDoor == i ? 2 : 1, p, layer: 9);
                if (!r.cleared) continue;
                Art.Sprite("sign", RoomInfo.SignFrame(NextChoices[i]), p + Vector2.up * 91, layer: 10);
                string action = Hub.on ? "출정" : G.room.type == RoomType.Boss ? "다음 층" : "지도";
                Art.Text(p + Vector2.up * 114, DoorInReach(p) && fade == 0 ? $"E · {action}" : action,
                    new Color(1, .93f, .75f, 1 - alpha), 14);
            }
            if (alpha > 0)
                Art.Rect(new Rect(Cam.pos.x - halfWidth, Cam.pos.y - hy, halfWidth * 2, hy * 2), new Color(0, 0, 0, alpha), 90);
        }
    }
}
