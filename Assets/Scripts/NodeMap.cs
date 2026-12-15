using System.Collections.Generic;
using UnityEngine;

namespace Hell
{
    public static class NodeMap
    {
        public const int RowCount = 15;
        const int Last = RowCount - 1, Step = 55, MaxScroll = (RowCount - 8) * Step + 30; // UI points between rows; eight rows fit the screen, +30 lifts the boss clear of the title fade
        // Row 0 is drawn at Base and scrolling only lifts rows, so no label (icon half 16 + label 18 + bob 1) ends below Base + 35;
        // the hint line sits under that (HintY..HintY+22) and ends above the key help at Ui.H - 32 = 508.
        const int Base = 448, HintY = Base + 36;
        public sealed class Node
        {
            public readonly int Row, Column;
            public RoomType Type { get; internal set; }
            public bool Elite { get; internal set; } // rows 3 and 9: some fights there are elite, so a route can seek or dodge them
            public int Mod { get; internal set; }    // room modifier of a plain fight (index into ModName), 0 = none; Rooms applies it
            public IReadOnlyList<Node> Next => Links;
            internal readonly List<Node> Links = new(2);
            internal Node(int row, int column) { Row = row; Column = column; }
        }

        static readonly Node[][] rows = new Node[RowCount][];
        static readonly List<Node> path = new(RowCount);
        public static IReadOnlyList<Node> Visited => path;
        public static IReadOnlyList<Node> Row(int row) => rows[row];
        public static Node Current => path.Count == 0 ? null : path[path.Count - 1];
        public static bool InScene => G.modal == Modal.Map;
        static bool readOnly;
        static int selected, pending = -1, inputFrame = -1;
        static float openedAt, chosenAt, scroll, scrollTo;
        const float CutTime = .25f;
        static readonly Color gold = new Color32(245, 193, 92, 255), trail = new Color32(92, 79, 101, 255);

        /// Room modifiers: each floor from 2 on draws one, and some of its plain fights carry it.
        public static readonly string[] ModName = { null, "피의 달", "어둠" };
        public static readonly string[] ModHint = { null, "적이 빨라지지만 골드를 두 배로 떨군다", "시야가 좁아지지만 이기면 골드 보너스" };
        static readonly Color[] ModCol = { default, new Color32(230, 40, 52, 255), new Color32(120, 90, 190, 255) };

        public static void Generate()
        {
            for (int r = RowCount - 1; r >= 0; r--)
            {
                // The entry combat has two exits on the map, so the first branch has two nodes.
                int count = r is 0 or Last ? 1 : r is 1 or Last - 1 ? 2 : G.rng.Next(2, 5);
                var row = rows[r] = new Node[count];
                for (int i = 0; i < count; i++)
                {
                    var node = row[i] = new Node(r, i);
                    if (r < Last)
                    {
                        var next = rows[r + 1];
                        int first = i * next.Length / count;
                        int boundary = (i + 1) * next.Length / count;
                        int last = Mathf.Max(first, boundary - 1);
                        // Adjacent spans may share their boundary target without crossing.
                        if (last == first && boundary == first + 1 && boundary < next.Length && G.rng.Next(2) == 0)
                            last = boundary;
                        for (int j = first; j <= last; j++) node.Links.Add(next[j]);
                        Debug.Assert(node.Links.Count >= 1 && node.Links.Count <= 2);
                    }
                    node.Type = r switch {
                        0 or 3 or 9 => RoomType.Fight, Last => RoomType.Boss,
                        1 when i == 0 => RoomType.Start,
                        1 or 5 when G.floor == 1 => RoomType.Fight,
                        7 => RoomType.Event, Last - 1 => RoomType.Heal, // a "?" halfway and a spring before the boss on every path
                        Last - 2 => G.rng.Next(2) == 0 ? RoomType.Shop : RoomType.Altar,
                        _ => RollType(node) };
                    node.Elite = r is 3 or 9;
                }
                // An elite pays a bounty (Rooms), so a row of them with one plain fight beside makes a real choice. Floor 1 row 3 stays the scripted rider.
                if (r is 3 or 9 && count > 1 && !(r == 3 && G.floor == 1))
                {
                    int plain = G.rng.Next(count);
                    foreach (var n in row) n.Elite = n.Column != plain && G.Chance(.6f);
                    if (!System.Array.Exists(row, n => n.Elite)) row[(plain + 1) % count].Elite = true;
                }
            }
            // never row 0 (QA's DebugSelect lands there) nor floor 1 (its scripted fights)
            int mod = 1 + G.rng.Next(ModName.Length - 1);
            for (int r = 1; r < Last && G.floor > 1; r++)
                foreach (var n in rows[r]) n.Mod = n.Type == RoomType.Fight && !n.Elite && G.rng.Next(100) < 35 ? mod : 0;
            path.Clear();
            path.Add(rows[0][0]);
            if (InScene) G.modal = null;
        }

        static RoomType RollType(Node node)
        {
            while (true)
            {
                RoomType type = G.rng.Next(100) switch {
                    < 42 => RoomType.Fight, < 52 => RoomType.Chest, < 61 => RoomType.Rift,
                    < 69 => RoomType.Dice, < 77 => RoomType.Altar, < 85 => RoomType.Shop,
                    < 90 => RoomType.Heal, _ => RoomType.Event };
                if (type == RoomType.Event && node.Row == 8) continue; // right after the fixed one
                // a rolled room never opens a run of three fights (fixed rows can still make one)
                if (type == RoomType.Fight && node.Links.TrueForAll(a => a.Type == RoomType.Fight && a.Links.TrueForAll(b => b.Type == RoomType.Fight))) continue;
                if (type == RoomType.Fight || !node.Links.Exists(next => next.Type == type)) return type;
            }
        }

        static string Name(Node n) => n.Elite ? "정예" : n.Mod > 0 ? ModName[n.Mod] : RoomInfo.Label(n.Type);
        static string Hint(Node n) => n.Mod > 0 ? "전투 · " + ModHint[n.Mod] : n.Elite ? "강적이 섞인 전투 · 이기면 아이템 현상금" : n.Type switch {
            RoomType.Start => "숨 돌리는 방 · 천사상에 조각을 바친다", RoomType.Fight => "적을 모두 쓰러뜨리면 상자가 열린다",
            RoomType.Chest => "아이템과 타로, 골드가 든 금고", RoomType.Shop => "골드로 물건을 산다",
            RoomType.Altar => "대가를 치르고 힘을 얻는다", RoomType.Rift => "성물을 강화한다",
            RoomType.Dice => "오로바스의 주사위 내기", RoomType.Heal => "영혼의 샘에서 회복하거나 골드를 건진다",
            RoomType.Event => "무슨 일이 기다리는지 모른다", RoomType.Boss => "이 층의 주인", _ => "" };

        public static void Advance(int choice) => path.Add(Current.Links[choice]);

        internal static void DebugSelect(RoomType type)
        {
            if (InScene) G.modal = null;
            if (Current == null) Generate();
            Node target = null;
            foreach (var row in rows)
            {
                target = System.Array.Find(row, n => n.Type == type);
                if (target != null) break;
            }
            // QA can request a special room that never rolled anywhere on this floor.
            if (target == null) { target = rows[1][0]; target.Type = type; }
            path.Clear();
            path.Add(target);
        }

        internal static void Show(bool preview)
        {
            readOnly = preview;
            selected = 0;
            pending = -1;
            inputFrame = Time.frameCount;
            openedAt = Time.unscaledTime;
            scroll = scrollTo = Home;
            G.modal = Modal.Map;
        }

        public static void Choose(int i)
        {
            if (!InScene || readOnly || pending >= 0 || i < 0 || i >= Current.Links.Count) return;
            pending = selected = i;
            chosenAt = Time.unscaledTime;
        }

        /// Leaves the map without choosing: the player stands at the door they opened.
        public static void Close()
        {
            if (!InScene || pending >= 0) return;
            G.modal = null; Inp.Clear();
        }

        /// The scroll that puts the current room near the bottom, with the way ahead above it.
        static float Home => Mathf.Clamp((Current.Row - 1) * Step, 0, MaxScroll);
        internal static void ScrollTo(float v) => scrollTo = Mathf.Clamp(v, 0, MaxScroll);
        /// Rows fade out under the title and the key help.
        static float Edge(float y) => Mathf.Clamp01(Mathf.Min(y - 44, Base + 26 - y) / 22);

        static Vector2 Center(Node n)
        {
            float width = Mathf.Min(Ui.W - 48, 720);
            return new Vector2(Mathf.Round(Ui.W / 2 + width * ((n.Column + .5f) / rows[n.Row].Length - .5f)),
                Base - n.Row * Step + Mathf.Round(scroll));
        }

        static void Keys()
        {
            if (!InScene)
            {
                if (G.modal == null && !Hub.on && !Rooms.Leaving && !G.P.dead && Input.GetKeyDown(KeyCode.M)) Show(true);
                return;
            }
            float move = Input.mouseScrollDelta.y * 60;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move += 480 * Time.unscaledDeltaTime;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move -= 480 * Time.unscaledDeltaTime;
            if (move != 0) ScrollTo(scrollTo + move);
            if (Input.GetKeyDown(KeyCode.Escape) || (readOnly && Input.GetKeyDown(KeyCode.M))) { Close(); return; }
            if (readOnly) return;
            int before = selected;
            int count = Current.Links.Count;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) selected = (selected + count - 1) % count;
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) selected = (selected + 1) % count;
            int num = Inp.NumDown();
            if (num > 0 && num <= count) selected = num - 1;
            if (selected != before) scrollTo = Home;
            if (Input.GetKeyDown(KeyCode.E)) Choose(selected);
        }

        public static void OnGUI()
        {
            if (Current == null) return;
            if (inputFrame != Time.frameCount)
            {
                inputFrame = Time.frameCount;
                if (!InScene || pending < 0) Keys();
                scroll = Mathf.Lerp(scroll, scrollTo, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
            }
            if (!InScene) return;
            float now = Time.unscaledTime;
            Ui.Begin();
            Ui.Box(Ui.Full, Color.black);
            float bgScale = Mathf.Max(Ui.W / G.VW, Ui.H / G.VH);
            var bg = new Rect((Ui.W - G.VW * bgScale) / 2, (Ui.H - G.VH * bgScale) / 2, G.VW * bgScale, G.VH * bgScale);
            var mapPlate = DepthScenery.MapPlate(Rooms.Theme);
            if (mapPlate == null)
                Ui.Sprite(bg, $"bg_{Rooms.Theme}_0", 0, new Color(.35f, .35f, .35f));
            else
            {
                Color previous = GUI.color;
                GUI.color = new Color(.45f, .42f, .45f);
                GUI.DrawTexture(Ui.Full, mapPlate, ScaleMode.ScaleAndCrop);
                GUI.color = previous;
            }
            for (int i = 1; i <= 4; i++)
            {
                var shade = new Color(0, 0, 0, .12f);
                Ui.Box(new Rect(0, 0, Ui.W, i * 25), shade);
                Ui.Box(new Rect(0, Ui.H - i * 25, Ui.W, i * 25), shade);
            }
            Ui.Label(new Rect(0, 6, Ui.W, 34), Rooms.FloorTitle, 22, gold, TextAnchor.MiddleCenter);

            foreach (var row in rows)
            foreach (var node in row)
            foreach (var next in node.Links)
            {
                Vector2 a = Center(node), b = Center(next);
                int steps = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / 10));
                Color color = path.Contains(node) && path.Contains(next) ? gold : trail;
                for (int j = 1; j < steps; j++)
                {
                    Vector2 p = Vector2.Lerp(a, b, j / (float)steps);
                    float seen = Edge(p.y);
                    if (seen > 0) Ui.Box(new Rect(Mathf.Round(p.x) - 1, Mathf.Round(p.y) - 1, 3, 3), color.A(seen));
                }
            }
            foreach (var row in rows)
            foreach (var node in row)
            {
                Vector2 p = Center(node);
                float seen = Edge(p.y);
                if (seen <= 0) continue;
                int link = Current.Links.IndexOf(node);
                if (link >= 0) p.y += Mathf.Round(Mathf.Sin(now * 4));
                int size = node.Type == RoomType.Boss ? 48 : 32;
                var icon = new Rect(p.x - size / 2, p.y - size / 2, size, size);
                bool lit = link >= 0 || path.Contains(node);
                Color tint = lit ? Color.white : new Color(.45f, .4f, .48f);
                Ui.Sprite(icon, "sign", RoomInfo.SignFrame(node.Type), tint.A(seen));
                if (node.Elite)
                {
                    Color red = lit ? new Color32(255, 77, 66, 255) : new Color32(125, 51, 58, 255);
                    red.a = seen;
                    Ui.Box(new Rect(p.x - 5, icon.y - 2, 10, 3), red);
                    Ui.Box(new Rect(p.x - 6, icon.y - 6, 3, 5), red);
                    Ui.Box(new Rect(p.x + 3, icon.y - 6, 3, 5), red);
                }
                if (node.Mod > 0) // a small square tag at the icon's lower right
                {
                    Color c = lit ? ModCol[node.Mod] : Color.Lerp(ModCol[node.Mod], Color.black, .5f);
                    var tag = new Rect(icon.xMax - 7, icon.yMax - 9, 8, 8);
                    Ui.Box(tag, Color.black.A(seen)); Ui.Box(new Rect(tag.x + 1, tag.y + 1, 6, 6), c.A(seen));
                }
                if (link < 0) continue;
                if (!readOnly && selected == link)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side < 0 ? icon.x - 5 : icon.xMax + 3;
                        Ui.Box(new Rect(x, p.y - 10, 2, 20), gold);
                        float tip = side < 0 ? x : x - 4;
                        Ui.Box(new Rect(tip, p.y - 10, 6, 2), gold);
                        Ui.Box(new Rect(tip, p.y + 8, 6, 2), gold);
                    }
                }
                var label = new Rect(p.x - 26, icon.yMax, 52, 18);
                Ui.Label(label, Name(node), 14, gold.A(seen), TextAnchor.MiddleCenter);
                if (!readOnly && pending < 0 && Ui.Click(Ui.Hover(icon) || Ui.Hover(label))) selected = link;
            }
            if (!readOnly && selected < Current.Links.Count) // what the highlighted room holds, one line above the keys
            {
                var pick = Current.Links[selected];
                Ui.Label(new Rect(0, HintY, Ui.W, 22), Name(pick) + " · " + Hint(pick), 15, gold, TextAnchor.MiddleCenter);
            }
            Vector2 here = Center(Current);
            if (Edge(here.y) > 0) Ui.Sprite(new Rect(here.x + 4, here.y - 47, 40, 40), "player_idle", 0, Color.white.A(Edge(here.y)));
            // a thin rail shows which part of the floor is on screen
            const float railTop = 60, railH = 430, thumb = railH * 8 / RowCount;
            Ui.Box(new Rect(Ui.W - 14, railTop, 3, railH), trail.A(.5f));
            Ui.Box(new Rect(Ui.W - 15, railTop + (railH - thumb) * (1 - scroll / MaxScroll), 5, thumb), gold.A(.8f));
            Ui.Label(new Rect(0, Ui.H - 32, Ui.W, 25), readOnly ? "휠 / W S  둘러보기     M / Esc  닫기" : "A / D  선택     E  입장     휠 / W S  둘러보기     Esc  방으로 돌아가기",
                14, Color.white, TextAnchor.MiddleCenter);
            float fade = pending >= 0 ? (now - chosenAt) / CutTime : readOnly ? 0 : 1 - (now - openedAt) / CutTime;
            if (fade > 0) Ui.Box(Ui.Full, new Color(0, 0, 0, Mathf.Clamp01(fade)));
            if (pending >= 0 && fade >= 1 && Event.current.type == EventType.Repaint)
            {
                G.modal = null;
                Inp.Clear();
                Rooms.EnterChoice(pending);
                pending = -1;
            }
        }

    }
}
