using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hell
{
    public static class Hud
    {
        static readonly Color Wine = new Color32(22, 6, 12, 230), Gold = Pal.Gold; // Wine: the panel fill, darker than Pal.Wine
        static readonly Color Pink = Pal.Pink, Red = new Color32(255, 95, 104, 255);
        static readonly Color White = Color.white, Dim = new Color(0.04f, 0.01f, 0.025f, .82f);
        const TextAnchor Center = TextAnchor.MiddleCenter, Left = TextAnchor.MiddleLeft;
        static Texture2D atlas, cursedAtlas;
        static readonly List<(string message, float end)> notices = new();
        static string bannerTitle, bannerSub, lastModal;
        static float bannerStart, entered, trail;
        static Enemy boss;
        static int page;
        static bool shop;
        static Vector2 scroll;
        static Option tooltip;
        static float Now => Time.unscaledTime;

        public static void Init()
        {
            atlas = LoadAtlas("tarot_atlas_1x");
            cursedAtlas = LoadAtlas("tarot_atlas_cursed_1x");
            G.OnNewRun += () => { boss = null; scroll = Vector2.zero; };
        }

        static Texture2D LoadAtlas(string name)
        {
            var bytes = Resources.Load<TextAsset>("Tarot/" + name);
            if (!bytes) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes.bytes, true) && tex.width >= 1024 && tex.height >= 624)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                return tex;
            }
            UnityEngine.Object.Destroy(tex);
            return null;
        }

        static bool Face(Rect r, string id, bool reversed)
        {
            var tex = reversed && cursedAtlas ? cursedAtlas : atlas;
            if (!tex) return false;
            int i = Items.TarotIndex(id);
            if (i < 0) i = 22;
            Rect uv = new Rect(i % 8 * 128f / tex.width, 1 - (i / 8 + 1) * 208f / tex.height,
                128f / tex.width, 208f / tex.height);
            if (reversed)
                uv = new Rect(uv.xMax, uv.yMax, -uv.width, -uv.height);
            GUI.DrawTextureWithTexCoords(r, tex, uv);
            return true;
        }

        public static void Toast(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            if (notices.Count == 3) notices.RemoveAt(0);
            notices.Add((s, Now + 2));
        }

        public static void Banner(string title, string sub = null)
        {
            bannerTitle = title;
            bannerSub = sub;
            bannerStart = Now;
        }

        // The first run starts in combat; once the player owns anything the title leads to the town. Pause restart always goes to combat.
        static void NewRun(bool hub = true)
        {
            notices.Clear();
            bannerTitle = null;
            Inp.Clear();
            G.NewRun(hub);
        }

        static void ObserveModal()
        {
            if (lastModal == G.modal) return;
            lastModal = G.modal;
            entered = Now;
            page = 0;
            shop = false;
            if (G.modal is Modal.Dead or Modal.Win) Hub.Bank(G.modal == Modal.Win);
        }

        static bool KeyboardDown => Input.anyKeyDown && !Input.GetMouseButtonDown(0)
            && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2);

        public static void Update()
        {
            ObserveModal();
            switch (G.modal)
            {
                case Modal.Dice: return;
                case Modal.Title:
                    if (KeyboardDown) NewRun(hub: Hub.Known);
                    return;
                case Modal.Dead:
                    if (Now - entered >= .8f && KeyboardDown) NewRun();
                    return;
                case Modal.Win:
                    if (Now - entered >= .8f && KeyboardDown) NewRun();
                    return;
                case Modal.Pause:
                    if (Input.GetKeyDown(KeyCode.Escape)) G.modal = null;
                    return;
                case Modal.Info:
                    if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape)) G.modal = null;
                    return;
                case Modal.Pick:
                    int num = Inp.NumDown();
                    if (Input.GetKeyDown(KeyCode.Escape) && !Items.pickForced) Items.Choose(-1);
                    else if (num >= 1 && num <= 3) Choose(page * 3 + num - 1);
                    return;
                case null:
                    if (Input.GetKeyDown(KeyCode.Escape)) { G.modal = Modal.Pause; return; }
                    if (Input.GetKeyDown(KeyCode.Tab)) { G.modal = Modal.Info; scroll = Vector2.zero; return; } // Q (swap) and R (active) are latched by Inp.Poll
                    break;
                default: return;
            }
            Enemy found = null;
            foreach (var e in G.enemies)
                if (e.boss && !e.dead) { found = e; break; }
            if (found != null)
            {
                float hp = Health(found);
                trail = found != boss ? hp : Mathf.Lerp(trail, hp, 1 - Mathf.Exp(-3 * Time.unscaledDeltaTime));
                trail = Mathf.Max(trail, hp);
            }
            boss = found;
        }

        static float Health(Enemy e) => Mathf.Clamp01(e.hp / Mathf.Max(1, e.maxHp));
        static void Choose(int i)
        {
            if (i >= 0 && i < Items.pick.Count && Items.pick[i].price <= G.P.blood)
                Items.Choose(i);
        }

        static void Label(Rect r, string text, int size, Color color, TextAnchor anchor = Center)
            => Ui.Label(r, text ?? "", size, color, anchor);

        // Draw the border separately so the translucent panel still shows the world behind it.
        static void Panel(Rect r, Color edge, float alpha = 1)
        {
            Color fill = Wine;
            fill.a *= alpha;
            edge.a *= alpha;
            Ui.Box(r, fill);
            Ui.Box(new Rect(r.x, r.y, r.width, 1), edge);
            Ui.Box(new Rect(r.x, r.yMax - 1, r.width, 1), edge);
            Ui.Box(new Rect(r.x, r.y, 1, r.height), edge);
            Ui.Box(new Rect(r.xMax - 1, r.y, 1, r.height), edge);
        }

        static bool Button(Rect r, string text)
        {
            Panel(r, Gold);
            Label(r, text, 16, Ui.Hover(r) ? Gold : White);
            return Ui.Click(Ui.Hover(r));
        }

        public static void OnGUI()
        {
            ObserveModal();
            switch (G.modal)
            {
                case Modal.Title: Title(); return;
                case Modal.Pick: Pick(); return;
                case Modal.Pause: Pause(); return;
                case Modal.Info: BuildInfo(); return;
                case Modal.Grow: Hub.OnGUI(); return;
                case Modal.Town: Town.OnGUI(); return;
                case Modal.Dead: case Modal.Win: Ending(); return;
                case null: break;
                default: return;
            }
            if (G.P.dead) return;
            if (Bosses.Intro) { BossCard(); return; }
            tooltip = null;
            if (Hub.on) { Rect r = new Rect(Ui.W - 150, 10, 140, 32); Panel(r, Gold); Label(r, "★ " + Hub.M.crowns, 18, Gold); string ready = Town.BlessingText(Hub.M.bless); if (ready != null) Label(new Rect(Ui.W - 330, 44, 320, 24), "축복 · " + ready, 14, Gold, TextAnchor.MiddleRight); }
            else Status();
            if (boss != null && !boss.dead) BossBar();
            Announcements();
            if (tooltip != null)
            {
                float w = Mathf.Min(280, Ui.W - 16);
                Rect r = new Rect(Mathf.Clamp(Ui.Mouse.x + 12, 8, Ui.W - w - 8),
                    Mathf.Min(Ui.Mouse.y + 10, 454), w, 78);
                Panel(r, Gold);
                Label(new Rect(r.x + 9, r.y + 4, w - 18, 23), tooltip.name, 15, Gold, Left);
                Label(new Rect(r.x + 9, r.y + 28, w - 18, 46), tooltip.desc, 13, White, Left);
            }
        }

        internal static void Icon(Rect r, Option o)
        {
            if (o.kind == "relic" && o.id == "light" && Crescent(r)) return;
            if (Ui.Sprite(r, o.sheet, o.frame)) return;
            if (o.kind == "tarot" && Face(r, o.id, o.reversed)) return;
            Panel(r, Gold);
            if (!string.IsNullOrEmpty(o.name)) Label(r, o.name.Substring(0, 1), 12, White);
        }

        // the starting relic's icon: its gold crescent projectile (shot_moon frame 0, 12x10 cells), whole-number scaled and centred
        static bool Crescent(Rect r)
        {
            float k = Mathf.Min(r.width / 12, r.height / 10); if (k >= 1) k = Mathf.Floor(k);
            return Ui.Sprite(new Rect(Mathf.Round(r.center.x - 6 * k), Mathf.Round(r.center.y - 5 * k), 12 * k, 10 * k), "shot_moon", 0, Items.Col("light"));
        }

        static void Blood(Rect r, int count, Color color)
        {
            Rect icon = new Rect(r.x, r.center.y - 8, 16, 16);
            if (!Ui.Sprite(icon, "ui_gold", 0, color)) Label(icon, "G", 12, color);
            Label(new Rect(r.x + 21, r.y, r.width - 21, r.height), count.ToString(), 15, color, Left);
        }

        static void Status()
        {
            float width = Mathf.Min(252, Ui.W * .54f);
            int souls = (G.P.maxHp + 1) / 2;
            float step = Mathf.Min(22, (width - 130) / Mathf.Max(1, souls));
            Panel(new Rect(10, 10, width, 120), Gold);
            for (int i = 0; i < souls; i++)
            {
                int halves = Mathf.Clamp(G.P.hp - i * 2, 0, 2);
                Rect r = new Rect(18 + i * step, 17, step, 20);
                if (!Ui.Sprite(r, "ui_soul", 2 - halves))
                {
                    Rect box = new Rect(r.x + 1, r.y + 3, r.width - 2, 14);
                    Panel(box, Pink);
                    Ui.Box(new Rect(box.x + 1, box.y + 1, (box.width - 2) * halves / 2, 12), Pink);
                }
            }
            Blood(new Rect(width - 104, 14, 54, 26), G.P.blood, White);
            Color shardCol = Items.GradeCol(3);
            Label(new Rect(width - 46, 14, 16, 26), "◆", 13, shardCol);
            Label(new Rect(width - 29, 14, 36, 26), Items.shards.ToString(), 15, shardCol, Left);
            if (Ui.Hover(new Rect(width - 46, 14, 54, 26))) tooltip = new Option { name = "조각", desc = "넘기거나 밀려난 성물이 남긴 조각" };
            Option relic = Items.Info("relic", Items.relicId);
            Rect relicRow = new Rect(17, 43, width - 14, 28);
            Icon(new Rect(18, 44, 26, 26), relic);
            Label(new Rect(51, 43, width - 97, 27), relic.name, 15, Items.GradeCol(Items.relicUp), Left);
            for (int i = 0; i < Items.UP_MAX; i++)
                Ui.Box(new Rect(width - 35 + i * 9, 54, 6, 6), i < Items.relicUp ? Gold : Color.gray);
            if (Ui.Hover(relicRow)) tooltip = relic;
            // benched relic: smaller row, Q hint, thin swap cooldown bar
            Rect benchRow = new Rect(17, 73, width - 14, 18);
            if (Items.benchId != null)
            {
                Option bench = Items.Info("relic", Items.benchId);
                Icon(new Rect(22, 74, 16, 16), bench);
                Label(new Rect(44, 73, width - 80, 18), bench.name, 12, Items.GradeCol(Items.benchUp), Left);
                if (Ui.Hover(benchRow)) tooltip = bench;
            }
            else Label(new Rect(44, 73, width - 80, 18), "빈 성물 칸", 12, Color.gray, Left);
            Label(new Rect(width - 28, 73, 30, 18), "Q", 12, Items.benchId != null && Items.swapCd <= 0 ? Gold : Color.gray);
            Ui.Box(new Rect(18, 92, width - 16, 2), Color.black);
            Ui.Box(new Rect(18, 92, (width - 16) * (1 - Mathf.Clamp01(Items.swapCd / Items.SWAP_CD)), 2), Gold);
            // active skill: icon darkened from the top while cooling down, seconds left, R hint
            Rect actRow = new Rect(17, 98, width - 14, 26);
            if (Actives.id != null)
            {
                Option act = Items.Info("active", Actives.id);
                Rect ai = new Rect(18, 99, 24, 24);
                Icon(ai, act);
                float f = Actives.Cd01;
                if (f > 0) { Ui.Box(new Rect(ai.x, ai.y, ai.width, ai.height * f), new Color(0, 0, 0, .65f)); Label(ai, Mathf.CeilToInt(Actives.cd).ToString(), 12, White); }
                Label(new Rect(49, 98, width - 85, 26), act.name, 14, Items.GradeCol(act.grade), Left);
                if (Ui.Hover(actRow)) tooltip = act;
            }
            else Label(new Rect(49, 98, width - 85, 26), "액티브 없음", 12, Color.gray, Left);
            Label(new Rect(width - 28, 98, 30, 26), "R", 14, Actives.id != null && Actives.cd <= 0 ? Gold : Color.gray);
            float y = 136;
            OwnedRow("tarot", Items.tarots, width, ref y);
            OwnedRow("hell", Items.hells, width, ref y);
            OwnedRow("curse", Items.curses, width, ref y);
            Rect progress = new Rect(Ui.W - 128, 10, 118, 32);
            Panel(progress, Gold);
            Label(progress, $"{G.floor}층  {Rooms.roomNo}/{Rooms.roomCount}", 16, White);
        }

        static readonly Dictionary<string, int> counts = new();
        static void Count(List<string> ids)
        {
            counts.Clear();
            foreach (string id in ids)
            {
                counts.TryGetValue(id, out int n);
                counts[id] = n + 1;
            }
        }

        static void OwnedRow(string kind, List<string> ids, float width, ref float y)
        {
            if (ids.Count == 0) return;
            Count(ids);
            int cols = Mathf.Max(1, (int)(width / 24));
            int i = 0;
            foreach (var pair in counts)
            {
                var o = Items.Info(kind, pair.Key);
                Rect r = new Rect(10 + (i % cols) * 24, y + (i / cols) * 23, 23, 22);
                Ui.Box(r, Wine);
                Icon(new Rect(r.x + 2, r.y + 1, 19, 20), o);
                if (pair.Value > 1 || kind == "tarot")
                    Label(new Rect(r.x + 6, r.y + 9, 17, 14), pair.Value.ToString(), 10, White, TextAnchor.LowerRight);
                if (Ui.Hover(r)) tooltip = o;
                i++;
            }
            y += ((i + cols - 1) / cols) * 23 + 3;
        }

        // the entrance of a boss: film bars and the name, sliding in with the camera
        static void BossCard()
        {
            float k = Bosses.IntroK, bar = 58 * k, slide = 60 * (1 - k);
            Ui.Box(new Rect(0, 0, Ui.W, bar), Color.black); Ui.Box(new Rect(0, Ui.H - bar, Ui.W, bar), Color.black);
            Label(new Rect(48 - slide, 372, Ui.W - 96, 30), Bosses.IntroSub, 20, White.A(k), Left);
            Label(new Rect(48 - slide, 400, Ui.W - 96, 62), Bosses.IntroName, 46, Gold.A(k), Left);
            Ui.Box(new Rect(48, 464, 320 * k, 2), Gold.A(k));
            Label(new Rect(Ui.W - 208, Ui.H - 42, 190, 26), "E  건너뛰기", 13, White.A(.7f * k), TextAnchor.MiddleRight);
        }

        static void BossBar()
        {
            Rect r = Ui.Mid(491, Mathf.Min(480, Ui.W - 32), 39);
            Panel(r, Gold);
            Label(new Rect(r.x, r.y + 1, r.width, 23),
                $"{boss.name}   {Mathf.CeilToInt(boss.hp)} / {Mathf.CeilToInt(boss.maxHp)}", 14, White);
            Rect bar = new Rect(r.x + 10, r.y + 26, r.width - 20, 6);
            Ui.Box(bar, Color.black);
            Ui.Box(new Rect(bar.x, bar.y, bar.width * trail, bar.height), Gold);
            Ui.Box(new Rect(bar.x, bar.y, bar.width * Health(boss), bar.height), Red);
        }

        static void Announcements()
        {
            float age = Now - bannerStart;
            if (!string.IsNullOrEmpty(bannerTitle) && age < 2.2f)
            {
                float a = Mathf.Clamp01(Mathf.Min(age / .16f, (2.2f - age) / .25f));
                Rect r = Ui.Mid(121 - 12 * (1 - a), Mathf.Min(430, Ui.W - 24), bannerSub == null ? 42 : 65);
                Panel(r, Gold, a);
                Label(new Rect(r.x, r.y, r.width, 42), bannerTitle, 25, White.A(a));
                if (bannerSub != null) Label(new Rect(r.x, r.y + 39, r.width, 22), bannerSub, 14, White.A(a));
            }
            float bottom = boss == null ? 523 : 483;
            for (int i = notices.Count - 1; i >= 0; i--)
            {
                var n = notices[i];
                if (n.end <= Now) { notices.RemoveAt(i); continue; }
                float width = Mathf.Clamp(32 + n.message.Length * 14, 100, Mathf.Min(560, Ui.W - 16));
                Rect r = Ui.Mid(bottom - 28, width, 28);
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Wine, 0, 14);
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Gold, 1, 14);
                Label(r, n.message, 14, White);
                bottom -= 32;
            }
        }

        static void Pick()
        {
            Ui.Box(Ui.Full, Dim);
            foreach (var opt in Items.pick)
                if (opt.kind == "shop" || opt.price > 0) { shop = true; break; }
            Label(Ui.Mid(22, Ui.W - 32, 46), Items.pickTitle, 28, White);
            if (shop) Blood(Ui.Mid(68, 80, 24), G.P.blood, White);

            int pages = Mathf.Max(1, (Items.pick.Count + 2) / 3);
            page = Mathf.Clamp(page, 0, pages - 1);
            int first = page * 3, n = Mathf.Min(3, Items.pick.Count - first);
            float spacing = Mathf.Min(222, (Ui.W - 36) / Mathf.Max(1, n));
            float width = Mathf.Min(212, spacing - 10);
            for (int i = 0; i < n; i++)
            {
                float offset = V.Mid(i, n);
                Rect r = Ui.Mid(112 + Mathf.Abs(offset) * 10, width, 309);
                r.x += spacing * offset;
                float angle = offset * 4;
                var old = GUI.matrix;
                Vector2 pivot = r.center;
                GUIUtility.RotateAroundPivot(angle, pivot);
                // Map the logical pointer into the tilted card before testing its raised and resting bounds.
                Vector2 localMouse = (Vector2)(Quaternion.Euler(0, 0, -angle) * (Ui.Mouse - pivot)) + pivot;
                Rect hit = new Rect(r.x, r.y - 12, r.width, r.height + 12);
                bool hover = hit.Contains(localMouse);
                if (hover) r.y -= 12;
                Option o = Items.pick[first + i];
                Card(r, o, i + 1, hover);
                bool clicked = Ui.Click(hover);
                GUI.matrix = old;
                if (clicked) { Choose(first + i); return; }
            }
            if (n == 0) Label(Ui.Mid(210, Ui.W - 32, 48), "남은 상품이 없습니다", 20, White);
            if (pages > 1)
            {
                if (page > 0 && Button(Ui.Mid(440, 76, 30), "이전")) { page--; return; }
                if (page < pages - 1 && Button(Ui.Mid(477, 76, 30), "다음")) { page++; return; }
            }
            if (!Items.pickForced)
            {
                Rect exit = pages > 1 ? new Rect(Ui.W - 138, 471, 118, 36) : Ui.Mid(471, 118, 36);
                if (Button(exit, shop ? "나가기" : "넘기기")) Items.Choose(-1);
            }
        }

        static void Card(Rect r, Option o, int number, bool hover)
        {
            bool affordable = G.P.blood >= o.price;
            Color ink = affordable ? White : Color.gray;
            Panel(r, hover && affordable ? White : Gold);
            Label(new Rect(r.x + 7, r.y + 6, 20, 21), number.ToString(), 13, Gold);
            float faceW = Mathf.Min(96, r.width - 20);
            Rect face = new Rect(r.center.x - faceW / 2, r.y + 22, faceW, faceW * 208 / 128);
            if (o.kind == "tarot")
            {
                if (!Face(face, o.id, o.reversed))
                {
                    Panel(face, Gold);
                    Label(face, o.name, 15, ink);
                }
            }
            else Icon(new Rect(r.center.x - 32, face.center.y - 32, 64, 64), o);
            Label(new Rect(r.x + 6, r.y + 182, r.width - 12, 30), o.name, 18, o.grade > 0 && affordable ? Items.GradeCol(o.grade) : ink);
            Label(new Rect(r.x + 9, r.y + 212, r.width - 18, 53), o.desc, 13, ink);
            if (o.curse != null)
            {   // the price in red, what it pays in gold
                Label(new Rect(r.x + 5, r.y + 257, r.width - 10, 22), o.curse, 13, Red);
                Label(new Rect(r.x + 5, r.y + 278, r.width - 10, 22), o.gain, 14, Gold);
            }
            if (o.price > 0 && o.kind != "event") // an event names its stake in the title
                Blood(new Rect(r.center.x - 26, r.yMax - 25, 70, 23), o.price, ink);
            if (!affordable) Ui.Box(r, new Color(.15f, .15f, .15f, .36f));
        }

        static void BuildInfo()
        {
            Ui.Box(Ui.Full, Dim);
            Rect panel = Ui.Mid(22, Mathf.Min(640, Ui.W - 24), 496);
            Panel(panel, Gold);
            Label(new Rect(panel.x, 34, panel.width, 40), "보유 장비", 25, White);
            Label(new Rect(panel.x, 66, panel.width, 20), $"골드 {G.P.blood}     조각 ◆ {Items.shards}" + (Town.Blessing == null ? "" : "     축복 · " + Town.BlessingText(Town.Blessing)), 14, Gold);
            Label(new Rect(panel.x, 497, panel.width, 20), "Tab / Esc  닫기", 13, White);
            Rect view = new Rect(panel.x + 16, 92, panel.width - 32, 402);
            float width = view.width - 22;
            // Measure wrapped rows with the same font and width used by Ui.Label.
            float height = BuildRows(width, false);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, width, height));
            BuildRows(width, true);
            GUI.EndScrollView();
        }

        static GUIStyle measure;
        static float BuildRows(float width, bool draw)
        {
            if (measure == null) measure = new GUIStyle { font = Ui.font, fontSize = 14, wordWrap = true, richText = true };
            float y = 0;
            Section("성물", null, "relic");
            if (Actives.id != null) Section("액티브 (R)", new List<string> { Actives.id }, "active");
            Section("타로", Items.tarots, "tarot");
            Section("지옥 아이템", Items.hells, "hell");
            Section("네거티브", Items.curses, "curse");
            return y;

            void Section(string heading, List<string> ids, string kind)
            {
                if (draw) Label(new Rect(4, y, width - 8, 26), heading, 16, Gold, Left);
                y += 29;
                if (ids == null) { Row(Items.relicId, Items.relicUp); if (Items.benchId != null) Row(Items.benchId, Items.benchUp); }
                else
                {
                    Count(ids);
                    if (counts.Count == 0)
                    {
                        if (draw) Label(new Rect(10, y, width - 20, 22), "없음", 13, White, Left);
                        y += 24;
                    }
                    foreach (var entry in counts) Row(entry.Key, entry.Value);
                }
                y += 8;

                void Row(string id, int count)
                {
                    Option o = Items.Info(kind, id);
                    float textWidth = width - 58;
                    float h = Mathf.Max(20, measure.CalcHeight(new GUIContent(o.desc ?? ""), textWidth));
                    if (draw)
                    {
                        Icon(new Rect(8, y + 4, 31, 31), o);
                        string suffix = kind == "relic" ? $" · {count}단계" : $" ×{count}";
                        Label(new Rect(48, y, textWidth, 22), o.name + suffix, 15, o.grade > 0 ? Items.GradeCol(o.grade) : White, Left);
                        Label(new Rect(48, y + 23, textWidth, h), o.desc, 14, White, Left);
                    }
                    y += 31 + h;
                }
            }
        }

        static void Title()
        {
            Ui.Box(Ui.Full, new Color32(22, 6, 12, 255));
            int scale = Mathf.FloorToInt(Mathf.Min(Screen.width / (float)G.VW, Screen.height / (float)G.VH));
            float logicalScale = scale > 0 ? scale / Ui.K : Mathf.Min(Ui.W / G.VW, Ui.H / G.VH);
            float h = G.VH * logicalScale;
            Ui.Sprite(Ui.Mid((Ui.H - h) / 2, G.VW * logicalScale, h), "title");
            float w = Mathf.Min(500, Ui.W - 24);
            Panel(Ui.Mid(65, w, 124), Gold);
            Label(Ui.Mid(71, w, 70), "HELL COUP", 54, Gold);
            Label(Ui.Mid(143, w, 31), "졸병 악마의 지옥 쿠데타", 21, White);
            float blink = .68f + .32f * Mathf.Cos(Now * 4);
            Label(Ui.Mid(383, w, 47), "아무 키나 눌러 시작", 23, White.A(blink));
            Panel(Ui.Mid(463, Mathf.Min(730, Ui.W - 16), 55), Gold);
            Label(Ui.Mid(464, Mathf.Min(712, Ui.W - 28), 53),
                "A/D 이동 · Space 점프 · Shift 대시 · 마우스 조준/공격 · E 상호작용 · Tab 인벤토리", 15, White);
            if (Ui.Click(Ui.Hover(Ui.Full), true)) NewRun();
        }

        static void Pause()
        {
            Ui.Box(Ui.Full, Dim);
            float w = Mathf.Min(304, Ui.W - 24);
            Panel(Ui.Mid(124, w, 286), Gold);
            Label(Ui.Mid(145, w, 48), "잠시 멈춤", 28, Gold);
            if (Button(Ui.Mid(211, w - 64, 44), "계속")) G.modal = null;
            else if (Button(Ui.Mid(267, w - 64, 44), "다시 시작")) NewRun(false);
            else if (Button(Ui.Mid(323, w - 64, 44), "종료")) Application.Quit();
        }

        static void Ending()
        {
            bool won = G.modal == Modal.Win;
            Ui.Box(Ui.Full, Dim);
            float w = Mathf.Min(420, Ui.W - 24);
            Panel(Ui.Mid(50, w, 440), Gold);
            Label(Ui.Mid(62, w, 60), won ? "지옥의 새 왕" : "영혼이 다했다", 36, won ? Gold : White);
            int seconds = Mathf.FloorToInt(G.time);
            Label(Ui.Mid(126, w, 56), $"도달 층  {G.floor}층     처치  {Hub.kills}마리\n플레이 시간  {seconds / 60:00}:{seconds % 60:00}", 17, White);
            // what the run paid, counted up line by line, then the total
            float step = (Now - entered - .5f) / .35f, x = (Ui.W - w) / 2 + 40, y = 196;
            for (int i = 0; i < Hub.lines.Count && step > i; i++, y += 28)
            {
                Label(new Rect(x, y, w - 80, 26), Hub.lines[i].label, 17, White, Left);
                Label(new Rect(x, y, w - 80, 26), "★ +" + Mathf.RoundToInt(Hub.lines[i].v * Mathf.Clamp01(step - i)), 17, Gold, TextAnchor.MiddleRight);
            }
            float end = step - Hub.lines.Count;
            if (end > 0)
            {
                Ui.Box(new Rect(x, 372, w - 80, 1), Gold);
                Label(Ui.Mid(378, w, 44), "왕관 조각 +" + Mathf.RoundToInt(Hub.earned * Mathf.Clamp01(end)), 28 + Mathf.RoundToInt(8 * Mathf.Clamp01(2 - end)), Gold);
                Label(Ui.Mid(422, w, 24), "가진 왕관 조각 ★ " + Hub.M.crowns, 14, White);
            }
            if (Now - entered >= .8f)
                Label(Ui.Mid(452, w, 30), "아무 키나 눌러 왕좌의 방으로", 16, Gold);
        }
    }
}
