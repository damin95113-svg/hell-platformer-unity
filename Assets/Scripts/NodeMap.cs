using System.Collections.Generic;
using UnityEngine;

namespace Hell
{
    public static class NodeMap
    {
        public const int RowCount = 8;
        public sealed class Node
        {
            public readonly int Row, Column;
            public RoomType Type { get; internal set; }
            public bool Elite => Row == 3;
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
        static float openedAt, chosenAt;
        const float CutTime = .25f;
        static readonly Color gold = new Color32(245, 193, 92, 255), trail = new Color32(92, 79, 101, 255);

        public static void Generate()
        {
            for (int r = RowCount - 1; r >= 0; r--)
            {
                // The entry combat has two exits on the map, so the first branch has two nodes.
                int count = r == 0 || r == 7 ? 1 : r == 1 ? 2 : G.rng.Next(2, 5);
                var row = rows[r] = new Node[count];
                for (int i = 0; i < count; i++)
                {
                    var node = row[i] = new Node(r, i);
                    if (r < 7)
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
                        0 or 3 => RoomType.Fight, 7 => RoomType.Boss,
                        1 when i == 0 => RoomType.Start,
                        1 or 5 when G.floor == 1 => RoomType.Fight,
                        6 => G.rng.Next(2) == 0 ? RoomType.Shop : RoomType.Altar,
                        _ => RollType(node) };
                }
            }
            path.Clear();
            path.Add(rows[0][0]);
            if (InScene) G.modal = null;
        }

        static RoomType RollType(Node node)
        {
            while (true)
            {
                RoomType type = G.rng.Next(100) switch {
                    < 45 => RoomType.Fight, < 57 => RoomType.Chest, < 67 => RoomType.Rift,
                    < 77 => RoomType.Dice, < 85 => RoomType.Altar, < 93 => RoomType.Shop,
                    _ => RoomType.Fight };
                if (type == RoomType.Fight || !node.Links.Exists(next => next.Type == type)) return type;
            }
        }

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
            G.modal = Modal.Map;
        }

        public static void Choose(int i)
        {
            if (!InScene || readOnly || pending >= 0 || i < 0 || i >= Current.Links.Count) return;
            pending = selected = i;
            chosenAt = Time.unscaledTime;
        }

        // shortcut: fixed row spacing fits the eight-row floor, revisit if floors grow.
        static Vector2 Center(Node n)
        {
            float width = Mathf.Min(Ui.W - 48, 720);
            return new Vector2(Mathf.Round(Ui.W / 2 + width * ((n.Column + .5f) / rows[n.Row].Length - .5f)),
                486 - n.Row * 55);
        }

        static void Keys()
        {
            if (!InScene)
            {
                if (G.modal == null && !Hub.on && !Rooms.Leaving && !G.P.dead && Input.GetKeyDown(KeyCode.M)) Show(true);
                return;
            }
            if (readOnly)
            {
                if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape)) G.modal = null;
                return;
            }
            int count = Current.Links.Count;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) selected = (selected + count - 1) % count;
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) selected = (selected + 1) % count;
            int num = Inp.NumDown();
            if (num > 0 && num <= count) selected = num - 1;
            if (Input.GetKeyDown(KeyCode.E)) Choose(selected);
        }

        public static void OnGUI()
        {
            if (Current == null) return;
            if (inputFrame != Time.frameCount)
            {
                inputFrame = Time.frameCount;
                if (!InScene || pending < 0) Keys();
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
                    Ui.Box(new Rect(Mathf.Round(p.x) - 1, Mathf.Round(p.y) - 1, 3, 3), color);
                }
            }
            foreach (var row in rows)
            foreach (var node in row)
            {
                Vector2 p = Center(node);
                int link = Current.Links.IndexOf(node);
                if (link >= 0) p.y += Mathf.Round(Mathf.Sin(now * 4));
                int size = node.Type == RoomType.Boss ? 48 : 32;
                var icon = new Rect(p.x - size / 2, p.y - size / 2, size, size);
                bool lit = link >= 0 || path.Contains(node);
                Color tint = lit ? Color.white : new Color(.45f, .4f, .48f);
                Ui.Sprite(icon, "sign", RoomInfo.SignFrame(node.Type), tint);
                if (node.Elite)
                {
                    Color red = lit ? new Color32(255, 77, 66, 255) : new Color32(125, 51, 58, 255);
                    Ui.Box(new Rect(p.x - 5, icon.y - 2, 10, 3), red);
                    Ui.Box(new Rect(p.x - 6, icon.y - 6, 3, 5), red);
                    Ui.Box(new Rect(p.x + 3, icon.y - 6, 3, 5), red);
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
                Ui.Label(label, node.Elite ? "정예" : RoomInfo.Label(node.Type), 14, gold, TextAnchor.MiddleCenter);
                if (!readOnly && pending < 0 && Ui.Click(Ui.Hover(icon) || Ui.Hover(label))) selected = link;
            }
            Vector2 here = Center(Current);
            Ui.Sprite(new Rect(here.x + 4, here.y - 47, 40, 40), "player_idle", 0);
            Ui.Label(new Rect(0, Ui.H - 32, Ui.W, 25), readOnly ? "M / Esc  닫기" : "A / D  선택     E  입장",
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
