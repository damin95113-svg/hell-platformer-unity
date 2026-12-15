using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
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
            Array.Fill(setSeen, -1);
            G.OnNewRun += () => { Array.Fill(setSeen, -1); spare = dashWas = readyWas = false; boss = null; scroll = Vector2.zero; gets.Clear(); goldShown = 0; hpSeen = goldSeen = -1; goldEarned = 0; healAt = goldAt = actAt = momAt = -9; actWas = 0; };
            G.OnPlayerHurt += () => hurtAt = Now;
            G.OnKill += _ => momAt = G.time;
            G.OnRoomClear += () => { if (G.room?.type == RoomType.Fight) Banner("정화 완료", "출구가 열렸다"); };
        }

        // ---------- what was just taken: a card slides in from the right edge, holds, slides back out
        static readonly List<(Option o, float at)> gets = new();
        const float GET_HOLD = 2.6f;
        static float hurtAt = -9, goldShown;
        // edges seen once a frame in Update (OnGUI runs several times a frame): a heal, a gold gain, the active coming back, a boss hit
        static int hpSeen = -1, goldSeen = -1, goldEarned;
        static float healAt = -9, goldAt = -9, actAt = -9, momAt = -9, bossHitAt = -9, bossHp, actWas;
        static void Track()
        {
            if (hpSeen >= 0 && G.P.hp > hpSeen) healAt = Now;
            if (goldSeen >= 0 && G.P.blood > goldSeen)
            {
                goldEarned += G.P.blood - goldSeen; // net per frame: a buy and a gain inside one modal cancel out
                if (Now - goldAt > .22f) goldAt = Now; // a stream of pickups still hops
            }
            hpSeen = G.P.hp; goldSeen = G.P.blood;
            float a = Actives.id == null ? 0 : Actives.Cd01; // 0 = ready
            if (Actives.id != null && a <= 0 && actWas > 0) actAt = Now;
            actWas = a;
            for (int i = 0; i < setSeen.Length; i++) // a set turning on: its banner, once
            {
                string t = Items.TAGS[i]; int n = Items.SetN(t), was = setSeen[i]; setSeen[i] = n;
                int need = was < 0 ? 0 : was < 5 && n >= 5 ? 5 : was < 3 && n >= 3 ? 3 : 0; // -1 = first look of the run: only record
                if (need == 0) continue;
                var s = Items.SETS[t]; Banner($"{t} 세트 {need}", need == 5 ? s.five : s.three); Look.Flash(TagCol(t).A(.25f), .4f);
            }
            // shortcut: mirrors Player's private dashSpare (refilled by a ready cooldown, spent by a dash begun mid-cooldown); a public getter would make it exact
            bool ready = Player.DashCd01 >= 1;
            if (G.P.dashing && !dashWas && !readyWas) spare = false;
            if (ready && Items.HasHell("twinshadow")) spare = true;
            dashWas = G.P.dashing; readyWas = ready;
        }
        static readonly int[] setSeen = new int[Items.TAGS.Length];
        static bool spare, dashWas, readyWas;
        static int Charges => (Player.DashCd01 >= 1 ? 1 : 0) + (spare ? 1 : 0);

        // ---------- hell item tags: colour, "불꽃 2/3", the orb an item without its icon shows
        static readonly Dictionary<string, Color> TagCols = new()
        {
            ["불꽃"] = new(1, .45f, .15f), ["번개"] = new(.5f, .8f, 1), ["피"] = new(.92f, .16f, .26f), ["그림자"] = new(.66f, .5f, .96f),
            ["탐욕"] = new(1, .82f, .25f), ["운명"] = new(1, .5f, .82f), ["사냥"] = new(.5f, .9f, .4f), ["철벽"] = new(.74f, .8f, .88f),
        };
        static Color TagCol(string t) => TagCols.TryGetValue(t, out var c) ? c : White;
        static string TagOf(Option o) => o == null ? "" : o.kind == "hell" ? Items.TagOf(o.id) : o.kind == "set" ? o.id : "";
        /// Distinct owned / the next set size, as Items words it.
        static string Progress(string t) { int n = Items.SetN(t); return $"{t} {n}/{(n >= 3 ? 5 : 3)}"; }
        /// The desc without the " · 불꽃 2/3" Items bakes in; the HUD draws it as a coloured chip instead.
        static string Untagged(Option o) { string t = o.kind == "hell" ? TagOf(o) : ""; return t == "" || o.desc == null ? o.desc : Regex.Replace(o.desc, $" · {t} \\d+/[35]", ""); }
        static void TagChip(Rect r, Option o, int size, TextAnchor a) { string t = o.kind == "hell" ? TagOf(o) : ""; if (t != "") Label(r, Progress(t), size, TagCol(t), a); }
        static void Orb(Rect r, Color c, string letter)
        {
            float rad = Mathf.Min(r.width, r.height) / 2;
            if (Draw.Soft == null) Ui.Box(new Rect(r.center.x - rad * .7f, r.center.y - rad * .7f, rad * 1.4f, rad * 1.4f), c.A(.8f));
            Ui.Halo(r.center, rad * 1.1f, c);
            Ui.Halo(r.center, rad * .6f, Color.Lerp(c, White, .35f));
            Ui.Halo(r.center - Vector2.one * rad * .3f, rad * .3f, White.A(.55f)); // the glint
            Label(r, letter, Mathf.Clamp(Mathf.RoundToInt(r.height * .5f), 9, 26), White);
        }
        static Color Tone(Option o) => o.kind == "curse" ? Red : o.grade > 0 ? Items.GradeCol(o.grade) : Pal.Cyan;
        public static void Get(Option o)
        {
            if (o == null) return;
            gets.RemoveAll(g => g.o.kind == o.kind && g.o.id == o.id);
            if (gets.Count == 3) gets.RemoveAt(0);
            gets.Add((o, Now));
            Color c = Tone(o);
            if (G.room != null && !G.P.dead) { Fx.Flash(G.PC, 90, c.A(.9f), .5f); Fx.Burst(G.PC, c, 14, 120, .5f); }
            if (o.grade >= 4) Look.Flash(c.A(.3f), .4f);
        }
        static string Short(string s, int n) => string.IsNullOrEmpty(s) || s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        static void Gets()
        {
            const float W = 300, H = 62;
            float y = 176; // under the banner plaque and its line
            for (int i = 0; i < gets.Count; i++)
            {
                var (o, at) = gets[i]; float age = Now - at;
                if (age > GET_HOLD + .3f) { gets.RemoveAt(i--); continue; }
                float slide = Ease.Out(Ease.T(age, .28f)) * (1 - Ease.In(Ease.T(age - GET_HOLD, .3f)));
                var r = new Rect(Mathf.Round(Ui.W - (W + 10) * slide), y, W, H); Color c = Tone(o);
                Panel(r, Gold);
                Ui.Box(new Rect(r.x + 5, r.y + 6, 3, H - 12), c);
                var slot = new Rect(r.x + 14, r.y + 9, 44, 44);
                if (o.grade >= 3 || o.kind == "relic") Ui.Halo(slot.center, 36 + 3 * Mathf.Sin(Now * 5), c.A(.4f));
                var old = Ui.Pose(slot.center, 0, Vector2.one * (1 + .4f * (1 - Ease.Out(Ease.T(age - .12f, .25f))))); // the icon punches in
                Slot(slot, o, 1, false); GUI.matrix = old;
                string tag = o.kind switch { "hell" => "지옥 아이템", "relic" => "성물", "tarot" => o.reversed ? "역방향 타로" : "타로", "curse" => "네거티브", "active" => "액티브", _ => "" };
                Label(new Rect(r.x + 66, r.y + 6, W - 74, 16), "획득 · " + tag, 11, c, Left);
                TagChip(new Rect(r.x + 66, r.y + 6, W - 78, 16), o, 11, TextAnchor.MiddleRight);
                Label(new Rect(r.x + 66, r.y + 21, W - 74, 20), Short(o.name, 18), 15, White, Left);
                Label(new Rect(r.x + 66, r.y + 41, W - 74, 16), Short(Untagged(o), 26), 11, White.A(.7f), Left);
                float sweep = Ease.T(age - .1f, .45f); // a glint runs across once
                if (sweep > 0 && sweep < 1) Ui.Box(new Rect(r.x + 4 + (W - 22) * Ease.Out(sweep), r.y + 4, 14, H - 8), White.A(.2f * (1 - sweep)));
                y += H + 6;
            }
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

        // Pause restart always goes to combat; the title goes through StartGame.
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
            Array.Clear(lift, 0, lift.Length);
            shop = false;
            infoSel = null;
            if (G.modal is Modal.Dead or Modal.Win) { killer = G.modal == Modal.Dead && boss != null && !boss.dead ? boss.name : null; Hub.Bank(G.modal == Modal.Win); }
        }

        static bool KeyboardDown => Input.anyKeyDown && !Input.GetMouseButtonDown(0)
            && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2);

        public static void Update()
        {
            ObserveModal();
            switch (G.modal)
            {
                case Modal.Dice: return;
                case Modal.Title: TitleKeys(); return;
                case Modal.Talk: Story.Update(); return;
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
            Track();
            Enemy found = null;
            foreach (var e in G.enemies)
                if (e.boss && !e.dead) { found = e; break; }
            if (found != null)
            {
                float hp = Health(found);
                if (found == boss && hp < bossHp) bossHitAt = Now;
                // the lost chunk holds a beat after the last hit, then drains
                trail = found != boss ? hp : Now - bossHitAt < .35f && trail - hp < .25f ? trail : Mathf.Lerp(trail, hp, 1 - Mathf.Exp(-4 * Time.unscaledDeltaTime));
                trail = Mathf.Max(trail, hp);
                bossHp = hp;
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

        // The kit frame (ui_panel for windows, ui_tooltip for small boxes); a non-gold edge is drawn as a thin highlight over it.
        // Without the kit art: the old translucent fill with a 1 px border.
        static void Panel(Rect r, Color edge, float alpha = 1, bool window = false)
        {
            if (Ui.Skin(r, window ? "ui_panel" : "ui_tooltip", White.A(alpha)))
            {
                if (edge != Gold) Ui.Outline(r, edge.A(edge.a * alpha * .8f));
                return;
            }
            Color fill = Wine;
            fill.a *= alpha;
            edge.a *= alpha;
            Ui.Box(r, fill);
            Ui.Outline(r, edge);
        }

        /// A title on the carved plaque (falls back to a panel).
        static void Plaque(Rect r, string text, int size, Color color, float alpha = 1, bool crest = false)
        {
            if (!Ui.Skin(r, "ui_plaque", White.A(alpha), crest)) Panel(r, Gold, alpha);
            Label(r, text, size, color.A(color.a * alpha));
        }

        /// One item slot with its icon; a count badge when count > 1 (or always for tarot stacks).
        static void Slot(Rect r, Option o, int count, bool lit)
        {
            if (!Ui.Skin(r, "ui_slot")) Ui.Frame(r, Wine, Gold, 1);
            float pad = Mathf.Max(3, r.width * .16f);
            if (o != null) Icon(new Rect(r.x + pad, r.y + pad, r.width - 2 * pad, r.height - 2 * pad), o);
            if (o != null && o.grade > 0) Ui.Box(new Rect(r.x + 3, r.yMax - 4, r.width - 6, 1), Items.GradeCol(o.grade).A(.9f));
            if (count > 1) Label(new Rect(r.x, r.y + r.height * .45f, r.width - 3, r.height * .55f), "×" + count, 11, White, TextAnchor.LowerRight);
            if (lit) Ui.Outline(r, Gold.A(.9f));
        }

        static bool Button(Rect r, string text) => Ui.Button(r, text);

        public static void OnGUI()
        {
            ObserveModal();
            switch (G.modal)
            {
                case Modal.Title: Title(); return;
                case Modal.Talk: Story.OnGUI(); return;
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
            Gets();
            if (tooltip != null)
            {
                float w = Mathf.Min(280, Ui.W - 16);
                Rect r = new Rect(Mathf.Clamp(Ui.Mouse.x + 12, 8, Ui.W - w - 8),
                    Mathf.Min(Ui.Mouse.y + 10, 448), w, 84);
                Panel(r, Gold);
                Label(new Rect(r.x + 12, r.y + 9, w - 24, 23), tooltip.name, 15, Gold, Left);
                TagChip(new Rect(r.x + 12, r.y + 9, w - 24, 23), tooltip, 12, TextAnchor.MiddleRight);
                Label(new Rect(r.x + 12, r.y + 32, w - 24, 46), Untagged(tooltip), 13, White, Left);
            }
        }

        internal static void Icon(Rect r, Option o)
        {
            if (o.kind == "relic" && o.id == "light" && Crescent(r)) return;
            if (Ui.Sprite(r, o.sheet, o.frame)) return;
            if (o.kind == "tarot" && Face(r, o.id, o.reversed)) return;
            string t = TagOf(o);
            if (t != "") { Orb(r, TagCol(t), t.Substring(0, 1)); return; }
            if (o.kind == "hell" && o.grade > 0 && !string.IsNullOrEmpty(o.name)) { Orb(r, Items.GradeCol(o.grade), o.name.Substring(o.name.IndexOf(' ') + 1, 1)); return; } // untagged: the grade's colour, the name's first letter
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
            Panel(new Rect(4, 4, width + 12, 132), Gold); // the frame's stone sits outside the old 10 px layout
            float jolt = Mathf.Max(0, 1 - (Now - hurtAt) / .45f), sx = Mathf.Round(Mathf.Sin(Now * 70) * 3 * jolt); // the souls shake when one is lost
            if (jolt > 0) Ui.Box(new Rect(14, 15, souls * step + 8, 24), Red.A(.3f * jolt));
            int last = (G.P.hp - 1) / 2; // the soul holding the last half
            float heal = 1 - Ease.Out(Ease.T(Now - healAt, .3f)), pulse = .5f + .5f * Mathf.Sin(Now * 7);
            bool low = G.P.hp <= 2 && G.P.maxHp > 2; // one soul or less: it beats red
            for (int i = 0; i < souls; i++)
            {
                int halves = Mathf.Clamp(G.P.hp - i * 2, 0, 2);
                Rect r = new Rect(18 + i * step + sx, 17, step, 20);
                if (i == last && low) Ui.Halo(r.center, 15, Red.A(.25f + .35f * pulse));
                if (i == last && heal > 0) Ui.Halo(r.center, 18, Pink.A(.6f * heal));
                var old = Ui.Pose(r.center, 0, Vector2.one * (i == last ? 1 + .4f * heal : 1)); // the healed soul pops
                if (!Ui.Sprite(r, "ui_soul", 2 - halves))
                {
                    Rect box = new Rect(r.x + 1, r.y + 3, r.width - 2, 14);
                    Panel(box, Pink);
                    Ui.Box(new Rect(box.x + 1, box.y + 1, (box.width - 2) * halves / 2, 12), Pink);
                }
                GUI.matrix = old;
            }
            if (Event.current.type == EventType.Repaint) // gold counts up instead of jumping
                goldShown = G.P.blood < goldShown ? G.P.blood : Mathf.MoveTowards(goldShown, G.P.blood, Mathf.Max(14, (G.P.blood - goldShown) * 7) * Time.unscaledDeltaTime);
            Blood(new Rect(width - 104, 14 - Mathf.Round(3 * Mathf.Sin(Mathf.PI * Ease.T(Now - goldAt, .22f))), 54, 26), // hops on a gain
Mathf.RoundToInt(goldShown), goldShown < G.P.blood - .5f ? Gold : White);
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
                float ready = 1 - Ease.T(Now - actAt, .5f); // back from cooldown: a gold flare and a white rim
                if (ready > 0) { Ui.Halo(ai.center, 22, Gold.A(.55f * ready)); Ui.Outline(ai, White.A(ready)); }
                Label(new Rect(49, 98, width - 85, 26), act.name, 14, Items.GradeCol(act.grade), Left);
                if (Ui.Hover(actRow)) tooltip = act;
            }
            else Label(new Rect(49, 98, width - 85, 26), "액티브 없음", 12, Color.gray, Left);
            Label(new Rect(width - 28, 98, 30, 26), "R", 14 + Mathf.RoundToInt(5 * (1 - Ease.T(Now - actAt, .25f))), Actives.id != null && Actives.cd <= 0 ? Gold : Color.gray);
            float y = 136;
            OwnedRow("tarot", Items.tarots, width, ref y);
            OwnedRow("hell", Items.hells, width, ref y);
            OwnedRow("curse", Items.curses, width, ref y);
            Rect progress = new Rect(Ui.W - 128, 10, 118, 32);
            Panel(progress, Gold);
            Label(progress, $"{G.floor}층  {Rooms.roomNo}/{Rooms.roomCount}", 16, White);
            Momentum(Guards(width + 22) + 4);
        }

        static readonly string[] GUARDS = { "featherguard", "ward", "goldarmor", "twinshadow" };
        /// The owned guards beside the souls; returns the x after them.
        static float Guards(float x)
        {
            foreach (string id in GUARDS)
            {
                if (!Items.HasHell(id)) continue;
                var o = Items.Info("hell", id); Rect r = new Rect(x, 15, 22, 22);
                bool twin = id == "twinshadow";
                float off = id switch { "featherguard" => 1 - Weapons.GuardCharge, "ward" => Weapons.WardUsed ? 1 : 0, "goldarmor" => Weapons.GoldUsed || G.P.blood < 15 ? 1 : 0, _ => Charges == 0 ? 1 : 0 }; // 1 = spent; the feather fills back from the bottom
                Slot(r, o, 1, false);
                if (off > 0) Ui.Box(new Rect(r.x, r.y, r.width, r.height * off), new Color(0, 0, 0, .6f));
                else if (!twin) Ui.Outline(r, Gold.A(.5f + .3f * Mathf.Sin(Now * 4))); // ready: a soft gold rim
                if (twin) Label(new Rect(r.x, r.y + 8, r.width - 1, 16), Charges.ToString(), 11, Charges > 0 ? White : Color.gray, TextAnchor.LowerRight);
                if (Ui.Hover(r)) tooltip = o;
                x += 25;
            }
            return x;
        }

        /// Kill momentum (Player.Haste): the bonus beside the status frame, a bar draining over its 2 s, a pop on each kill.
        static void Momentum(float x)
        {
            float haste = Player.Haste, t = G.time - momAt;
            if (haste <= 1) return;
            int size = 14 + Mathf.RoundToInt(6 * (1 - Ease.Out(Ease.T(t, .18f))));
            Label(new Rect(x, 10, 120, 24), $"기세 +{(haste - 1) * 100:0}%", size, Gold, Left);
            Ui.Box(new Rect(x, 34, 64, 3), new Color(0, 0, 0, .7f));
            Ui.Box(new Rect(x + 1, 35, Mathf.Round(62 * Mathf.Clamp01(1 - t / 2)), 1), Gold); // shortcut: mirrors Player's 2 s MOM_T, which is private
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
                bool hover = Ui.Hover(r);
                Slot(r, o, pair.Value, hover);
                if (hover) tooltip = o;
                i++;
            }
            y += ((i + cols - 1) / cols) * 23 + 3;
        }

        // the entrance of a boss: film bars and the name, sliding in with the camera
        static void BossCard()
        {
            float k = Bosses.IntroK, bar = 58 * k, slide = 60 * (1 - k);
            Ui.Box(new Rect(0, 0, Ui.W, bar), Color.black); Ui.Box(new Rect(0, Ui.H - bar, Ui.W, bar), Color.black);
            Ui.Box(new Rect(0, 392, Ui.W * Ease.Out(k), 78), new Color(.32f, 0, .05f, .6f * k)); // a blood streak behind the name
            Ui.Box(new Rect(0, 392, Ui.W * Ease.Out(k), 2), Red.A(.8f * k));
            Label(new Rect(48 - slide, 372, Ui.W - 96, 30), Bosses.IntroSub, 20, White.A(k), Left);
            Label(new Rect(48 - slide, 400, Ui.W - 96, 62), Bosses.IntroName, 46, Gold.A(k), Left);
            Ui.Box(new Rect(48, 464, 320 * k, 2), Gold.A(k));
            Label(new Rect(Ui.W - 208, Ui.H - 42, 190, 26), "E  건너뛰기", 13, White.A(.7f * k), TextAnchor.MiddleRight);
        }

        static void BossBar()
        {
            Rect r = Ui.Mid(484, Mathf.Min(520, Ui.W - 32), 48);
            float hit = 1 - Ease.T(Now - bossHitAt, .15f);
            Label(new Rect(r.x + 24, r.y, r.width - 24, 20), boss.name, 15, Gold, Left);
            Label(new Rect(r.x, r.y, r.width - 18, 20), $"{Mathf.CeilToInt(boss.hp)} / {Mathf.CeilToInt(boss.maxHp)}", 12, White.A(.8f), TextAnchor.MiddleRight);
            Rect frame = new Rect(r.x, r.y + 20, r.width, 20); // the art's own height: its track is rows 8-13, x 18 to width-14
            bool kit = Ui.Skin(frame, "ui_bar");
            Rect bar = kit ? new Rect(frame.x + 18, frame.y + 8, frame.width - 32, 6) : new Rect(frame.x + 10, frame.y + 8, frame.width - 20, 6);
            if (!kit) { Panel(frame, Gold); Ui.Box(bar, Color.black); }
            Ui.Box(new Rect(bar.x, bar.y, bar.width * trail, bar.height), Color.Lerp(new Color(1, .88f, .62f), White, hit)); // the lost chunk flashes on a hit
            Ui.Box(new Rect(bar.x, bar.y, bar.width * Health(boss), bar.height), Red);
            Ui.Box(new Rect(bar.x, bar.y, bar.width * Health(boss), 1), new Color(1, .6f, .55f)); // a lit top edge
            for (int k = 1; k < 10; k++) Ui.Box(new Rect(bar.x + bar.width * k / 10f, bar.y, 1, bar.height), new Color(0, 0, 0, .45f)); // segments
        }

        static void Announcements()
        {
            float age = Now - bannerStart;
            if (!string.IsNullOrEmpty(bannerTitle) && age < 2.4f)
            {   // the plaque unfolds with an overshoot, a glint runs over it, the line under it follows; it rises away
                float leave = Ease.In(Ease.T(age - 2f, .4f)), a = Mathf.Clamp01(age / .08f) * (1 - leave);
                Rect r = Ui.Mid(121 - 16 * leave, Mathf.Min(460, Ui.W - 24), 46);
                var old = Ui.Pose(r.center, 0, new Vector2(Mathf.Lerp(.3f, 1, Ease.Back(Ease.T(age, .34f))), Mathf.Lerp(.15f, 1, Ease.Out(Ease.T(age, .18f)))));
                Plaque(r, bannerTitle, 24, White, a, true);
                float sweep = Ease.T(age - .2f, .5f);
                if (sweep > 0 && sweep < 1) Ui.Box(new Rect(r.x + 10 + (r.width - 34) * Ease.Out(sweep), r.y + 6, 14, r.height - 12), White.A(.25f * (1 - sweep) * a));
                GUI.matrix = old;
                float sa = a * Ease.Out(Ease.T(age - .14f, .25f));
                if (bannerSub != null) Label(new Rect(r.x, r.yMax + 2 + 6 * (1 - sa), r.width, 22), bannerSub, 14, Gold.A(sa));
            }
            float bottom = boss == null ? 523 : 483;
            for (int i = notices.Count - 1; i >= 0; i--)
            {
                var n = notices[i];
                if (n.end <= Now) { notices.RemoveAt(i); continue; }
                float width = Mathf.Clamp(32 + n.message.Length * 14, 100, Mathf.Min(560, Ui.W - 16));
                float k = Ease.Out(Ease.T(Now - (n.end - 2), .18f)), a = k * Mathf.Clamp01((n.end - Now) / .3f); // rises in, fades out
                Rect r = Ui.Mid(bottom - 28 + Mathf.Round(10 * (1 - k)), width, 28);
                if (!Ui.Skin(r, "ui_tooltip", White.A(a)))
                {
                    GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Wine.A(Wine.a * a), 0, 14);
                    GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Gold.A(a), 1, 14);
                }
                Label(r, n.message, 14, White.A(a));
                bottom -= 32;
            }
        }

        static readonly string[] BrokerLines = {
            "골드만 있으면 천국 물건도 지옥에 와.", "구경은 공짜야, 꼬마 악마.",
            "천계 창고에서 잠깐 '빌려온' 물건들이지.", "망설이면 다음 층엔 없을지도 몰라.",
        };
        static Option pickHover;
        static readonly float[] lift = new float[3];

        static void Pick()
        {
            float age = Now - entered;
            Ui.Box(Ui.Full, Dim.A(Dim.a * Ease.Out(Ease.T(age, .2f))));
            foreach (var opt in Items.pick)
                if (opt.kind == "shop" || opt.price > 0 && opt.kind != "event") { shop = true; break; } // an event's stake is not a sale
            shop |= Items.AtShop;
            Plaque(Ui.Mid(14 - Mathf.Round(56 * (1 - Ease.Back(Ease.T(age, .3f)))), Mathf.Min(560, Ui.W - 32), 46), Items.pickTitle, 21, White, Mathf.Clamp01(age / .1f), true);

            int pages = Mathf.Max(1, (Items.pick.Count + 2) / 3);
            page = Mathf.Clamp(page, 0, pages - 1);
            int first = page * 3, n = Mathf.Min(3, Items.pick.Count - first);
            float spacing = Mathf.Min(226, (Ui.W - 110) / Mathf.Max(1, n));
            float width = Mathf.Min(212, spacing - 12);
            pickHover = null;
            for (int i = 0; i < n; i++)
            {
                float offset = V.Mid(i, n);
                Rect r = Ui.Mid(84 + Mathf.Abs(offset) * 8, width, 309);
                r.x += spacing * offset;
                // dealt one after another from below, turning face up on the way
                float deal = Ease.T(age - .04f - i * .07f, .32f), rest = Ease.Out(deal);
                if (deal <= 0) continue;
                float angle = offset * 3 + (1 - rest) * (offset * 12 - 6), turn = Mathf.Clamp01(deal * 1.7f);
                Vector2 pivot = r.center;
                var old = GUI.matrix;
                GUI.matrix = old * Matrix4x4.Translate(Vector2.up * Mathf.Round(230 * (1 - rest))); // still rising from below
                Ui.Pose(pivot, angle, new Vector2(Mathf.Max(.03f, Mathf.Abs(Mathf.Cos(turn * Mathf.PI))), 1));
                // Map the logical pointer into the tilted card before testing its raised and resting bounds.
                Vector2 localMouse = (Vector2)(Quaternion.Euler(0, 0, -angle) * (Ui.Mouse - pivot)) + pivot;
                Rect hit = new Rect(r.x, r.y - 10, r.width, r.height + 10);
                bool hover = hit.Contains(localMouse);
                if (Event.current.type == EventType.Repaint) lift[i] = Mathf.MoveTowards(lift[i], hover ? 10 : 0, 90 * Time.unscaledDeltaTime); // the hovered card rises instead of jumping
                r.y -= Mathf.Round(lift[i]);
                Option o = Items.pick[first + i];
                if (hover) pickHover = o;
                if (turn < .5f) { CardBack(r); GUI.matrix = old; continue; }
                if (hover && G.P.blood >= o.price) Ui.Halo(r.center, r.width * .8f, (o.grade > 0 ? Items.GradeCol(o.grade) : Gold).A(.22f + .06f * Mathf.Sin(Now * 6)));
                Card(r, o, i + 1, hover);
                bool clicked = Ui.Click(hover);
                GUI.matrix = old;
                if (clicked) { Choose(first + i); return; }
            }
            if (n == 0) Label(Ui.Mid(210, Ui.W - 32, 48), "남은 상품이 없습니다", 20, White);
            if (pages > 1)
            {   // arrows beside the row, the page count under it
                float half = spacing * n / 2 + 26;
                if (page > 0 && Button(new Rect(Ui.W / 2 - half - 34, 220, 34, 44), "◀")) { page--; Array.Clear(lift, 0, lift.Length); return; }
                if (page < pages - 1 && Button(new Rect(Ui.W / 2 + half, 220, 34, 44), "▶")) { page++; Array.Clear(lift, 0, lift.Length); return; }
                Label(Ui.Mid(398, 120, 18), $"{page + 1} / {pages}", 13, White.A(.7f));
            }
            float bottom = 418;
            if (shop) BrokerTalk(Ui.Mid(bottom, Mathf.Min(640, Ui.W - 24), 92));
            if (!Items.pickForced)
            {
                Rect exit = shop ? new Rect(Ui.W / 2 + Mathf.Min(640, Ui.W - 24) / 2 - 130, bottom + 50, 118, 34) : Ui.Mid(470, 132, 36);
                if (Button(exit, shop ? "나가기  Esc" : "넘기기  Esc")) Items.Choose(-1);
            }
        }

        /// The broker's side of the trade: portrait, name, a line that answers what the pointer is on, the purse.
        static void BrokerTalk(Rect r)
        {
            Panel(r, Gold, 1, true);
            Rect face = new Rect(r.x + 12, r.y + 12, 68, 68);
            if (!Ui.Skin(face, "ui_slot")) Ui.Frame(face, Wine, Gold, 1);
            Ui.Sprite(new Rect(face.center.x - 24, face.y + 4, 48, 60), "npc_broker", Mathf.FloorToInt(Now * 2) % 2);
            Label(new Rect(r.x + 92, r.y + 10, 220, 22), "천계 브로커", 15, Gold, Left);
            string line = pickHover == null ? BrokerLines[Mathf.Abs((int)(entered * 7)) % BrokerLines.Length]
                : G.P.blood < pickHover.price ? "골드가 모자라는데? 외상은 안 받아."
                : $"{pickHover.name}? 눈이 좋네. {pickHover.price}골드야.";
            Label(new Rect(r.x + 92, r.y + 34, r.width - 240, 48), line, 14, White, TextAnchor.UpperLeft);
            Blood(new Rect(r.xMax - 128, r.y + 12, 110, 24), G.P.blood, White);
        }

        /// The back of a card while it is turned over: dark stone, the crest, a question mark.
        static void CardBack(Rect r)
        {
            if (!Ui.Skin(r, "ui_card", new Color(.55f, .42f, .52f), true)) Panel(r, Gold);
            Ui.Halo(r.center, r.width * .45f, Gold.A(.25f));
            Label(r, "?", 64, Gold.A(.75f));
        }

        static void Card(Rect r, Option o, int number, bool hover)
        {
            bool affordable = G.P.blood >= o.price;
            Color ink = affordable ? White : Color.gray;
            Color tint = !affordable ? new Color(.55f, .52f, .55f) : White;
            if (!Ui.Skin(r, "ui_card", tint, true)) Panel(r, hover && affordable ? White : Gold);
            if (hover && affordable) Ui.Outline(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), o.grade > 0 ? Items.GradeCol(o.grade) : Gold);
            Rect badge = new Rect(r.x + 10, r.y + 10, 22, 22);
            if (!Ui.Skin(badge, "ui_slot")) Ui.Frame(badge, Wine, Gold, 1);
            Label(badge, number.ToString(), 12, Gold);
            if (o.grade > 0) Label(new Rect(r.xMax - 92, r.y + 10, 80, 22), Items.Graded(o.grade, "").Trim(), 12, affordable ? Items.GradeCol(o.grade) : ink, TextAnchor.MiddleRight);
            float faceW = Mathf.Min(92, r.width - 24);
            Rect face = new Rect(r.center.x - faceW / 2, r.y + 30, faceW, faceW * 208 / 128);
            if (o.kind == "tarot")
            {
                if (!Face(face, o.id, o.reversed))
                {
                    Panel(face, Gold);
                    Label(face, o.name, 15, ink);
                }
            }
            else
            {
                Rect well = new Rect(r.center.x - 44, face.center.y - 44, 88, 88);
                if (!Ui.Skin(well, "ui_slot", tint)) Ui.Frame(well, Wine, Gold, 1);
                Icon(new Rect(r.center.x - 32, face.center.y - 32, 64, 64), o);
            }
            TagChip(new Rect(r.x + 8, r.y + 156, r.width - 16, 22), o, 13, Center);
            Plaque(new Rect(r.x + 8, r.y + 182, r.width - 16, 30), o.name, 16, o.grade > 0 && affordable ? Items.GradeCol(o.grade) : ink);
            Label(new Rect(r.x + 12, r.y + 214, r.width - 24, 46), Untagged(o), 13, ink);
            if (o.curse != null)
            {   // the price in red, what it pays in gold
                Label(new Rect(r.x + 8, r.y + 252, r.width - 16, 20), o.curse, 12, Red);
                Label(new Rect(r.x + 8, r.y + 270, r.width - 16, 20), o.gain, 13, Gold);
            }
            if (o.price > 0 && o.kind != "event") // an event names its stake in the title
            {
                Rect tag = new Rect(r.center.x - 40, r.yMax - 32, 80, 24);
                if (!Ui.Skin(tag, "ui_tooltip")) Panel(tag, Gold);
                Blood(new Rect(tag.x + 14, tag.y, tag.width - 14, tag.height), o.price, affordable ? Gold : Red);
            }
        }

        // ---------- the inventory (Tab): equipped and stats on the left, owned items as a grid on the right, the details of one below it
        static Option infoSel;

        static void BuildInfo()
        {
            Ui.Box(Ui.Full, Dim);
            Rect panel = Ui.Mid(34, Mathf.Min(800, Ui.W - 24), 480);
            Panel(panel, Gold, 1, true);
            Plaque(new Rect(panel.center.x - 120, panel.y - 18, 240, 40), "인벤토리", 20, Gold, 1, true);
            Option hover = null;
            float lx = panel.x + 24, lw = Mathf.Min(250, panel.width * .34f), top = panel.y + 34;

            // left: what is equipped
            Heading(new Rect(lx, top, lw, 20), "장착");
            float y = top + 24;
            var relic = Items.Info("relic", Items.relicId);
            Equip(relic, Items.Relic(Items.relicId).s + " · 주 성물", Items.relicUp, 44);
            if (Items.benchId != null) Equip(Items.Info("relic", Items.benchId), Items.Relic(Items.benchId).s + " · 예비 (Q 교체)", Items.benchUp, 34);
            else Equip(null, "빈 성물 칸 · Q 교체", 0, 34);
            if (Actives.id != null) Equip(Items.Info("active", Actives.id), Actives.cd > 0 ? $"액티브 (R) · {Mathf.CeilToInt(Actives.cd)}초" : "액티브 (R) · 준비", 0, 34, true);
            else Equip(null, "액티브 없음", 0, 34);

            // left: stats
            y += 6;
            Heading(new Rect(lx, y, lw, 20), "능력치");
            y += 24;
            var S = Items.S;
            Stat("영혼", $"{G.P.hp * .5f:0.#} / {G.P.maxHp * .5f:0.#}");
            Stat("피해", Pct(S.dmg));
            Stat("공격 속도", Pct(S.atkSpd));
            Stat("이동 속도", Pct(S.moveSpd));
            Stat("치명타", $"{S.crit * 100:0}% · ×{S.critMul:0.#}");
            Stat("사거리", Pct(S.range));
            Stat("대시 대기", Pct(S.dashCdMul));
            Stat("공중 점프", S.airJumps.ToString());

            // left bottom: currencies
            float fy = panel.yMax - 54;
            Ui.Box(new Rect(lx, fy - 6, lw, 1), Gold.A(.5f));
            Blood(new Rect(lx, fy, 90, 22), G.P.blood, White);
            Label(new Rect(lx + 96, fy, 90, 22), "◆ " + Items.shards, 15, Items.GradeCol(3), Left);
            if (Town.Blessing != null) Label(new Rect(lx, fy + 22, lw, 20), "축복 · " + Town.BlessingText(Town.Blessing), 12, Gold, Left);

            // right: owned items, slot size shrinks until every section fits
            float rx = lx + lw + 26, rw = panel.xMax - 24 - rx, infoH = 112, gridTop = top, gridH = panel.yMax - 30 - infoH - 14 - gridTop;
            Ui.Box(new Rect(rx - 13, top, 1, panel.yMax - 30 - top), Gold.A(.35f));
            var tags = Array.FindAll(Items.TAGS, t => Items.SetN(t) > 0); // the sets this build has begun take a strip above the details
            int setCols = tags.Length > 4 ? 2 : 1, setRows = (tags.Length + setCols - 1) / setCols;
            float setH = tags.Length == 0 ? 0 : 30 + setRows * 17;
            gridH -= setH;
            var sections = new (string title, string kind, List<string> ids)[] { ("타로", "tarot", Items.tarots), ("지옥 아이템", "hell", Items.hells), ("네거티브", "curse", Items.curses) };
            float size = 36;
            for (; size > 18; size -= 2) if (GridHeight(size) <= gridH) break;
            float gy = gridTop;
            foreach (var sec in sections)
            {
                Count(sec.ids);
                Heading(new Rect(rx, gy, rw, 20), sec.title, counts.Count == 0 ? null : sec.ids.Count.ToString());
                gy += 24;
                if (counts.Count == 0) { Label(new Rect(rx + 4, gy, rw, 18), "없음", 12, Color.gray, Left); gy += 24; continue; }
                int cols = Cols(size), k = 0;
                foreach (var pair in counts)
                {
                    var o = Items.Info(sec.kind, pair.Key);
                    Rect r = new Rect(rx + k % cols * (size + 4), gy + k / cols * (size + 4), size, size);
                    bool on = Ui.Hover(r);
                    if (on) hover = o;
                    if (on && Ui.Click(true)) infoSel = o;
                    Slot(r, o, pair.Value, on || (infoSel != null && infoSel.kind == o.kind && infoSel.id == o.id));
                    k++;
                }
                gy += (k + cols - 1) / cols * (size + 4) + 8;
            }

            // right, over the details: per set a dot, the count, pips for 3 and 5, the bonus it holds (or the 3 it reaches for); hover for both
            if (tags.Length > 0)
            {
                float sy = panel.yMax - 38 - infoH - setH, cw = (rw - 10 * (setCols - 1)) / setCols;
                Heading(new Rect(rx, sy, rw, 20), "세트");
                for (int i = 0; i < tags.Length; i++)
                {
                    string t = tags[i]; int n = Items.SetN(t); var b = Items.SETS[t]; Color c = TagCol(t);
                    Rect row = new Rect(rx + i % setCols * (cw + 10), sy + 24 + i / setCols * 17, cw, 16);
                    Orb(new Rect(row.x, row.y + 1, 14, 14), c, "");
                    Label(new Rect(row.x + 18, row.y, 56, 16), $"{t} {n}", 12, c, Left);
                    Pip(row.x + 74, row.y, "3", n >= 3, c); Pip(row.x + 88, row.y, "5", n >= 5, c);
                    Label(new Rect(row.x + 106, row.y, cw - 106, 16), Short(n >= 5 ? b.five : b.three, (int)((cw - 106) / 11)), 11, n >= 3 ? White : White.A(.45f), Left);
                    if (Ui.Hover(row)) hover = new Option { kind = "set", id = t, name = $"{t} 세트 · {n}종", desc = $"3종 · {b.three}\n5종 · {b.five}" };
                }
            }

            // right bottom: the details of the hovered item (or the last one clicked, or the relic)
            Rect info = new Rect(rx, panel.yMax - 30 - infoH, rw, infoH);
            Panel(info, Gold);
            var show = hover ?? infoSel ?? relic;
            Rect big = new Rect(info.x + 12, info.y + 12, 52, 52);
            Slot(big, show, 1, false);
            Label(new Rect(info.x + 76, info.y + 10, rw - 90, 22), show.name, 17, show.grade > 0 ? Items.GradeCol(show.grade) : Gold, Left);
            string kindName = show.kind switch { "set" => "세트 효과", "relic" => "성물", "active" => "액티브", "tarot" => show.reversed ? "역방향 타로" : "타로", "hell" => "지옥 아이템", "curse" => "네거티브", _ => "" };
            Label(new Rect(info.x + 76, info.y + 32, rw - 90, 18), show.grade > 0 ? Items.Graded(show.grade, kindName) : kindName, 12, White.A(.6f), Left);
            TagChip(new Rect(info.x + 76, info.y + 32, rw - 90, 18), show, 12, TextAnchor.MiddleRight);
            Label(new Rect(info.x + 76, info.y + 52, rw - 92, infoH - 58), Untagged(show), 13, White, TextAnchor.UpperLeft);
            Label(new Rect(panel.x, panel.yMax - 26, panel.width - 24, 20), "Tab / Esc  닫기", 12, White.A(.6f), TextAnchor.MiddleRight);

            void Equip(Option o, string sub, int up, float s, bool active = false)
            {
                Rect slot = new Rect(lx, y, s, s);
                bool on = o != null && Ui.Hover(new Rect(lx, y, lw, s));
                if (on) hover = o;
                Slot(slot, o, 1, on);
                if (active && Actives.Cd01 > 0) Ui.Box(new Rect(slot.x + 3, slot.y + 3, s - 6, (s - 6) * Actives.Cd01), new Color(0, 0, 0, .6f));
                Label(new Rect(lx + s + 9, y + (s > 40 ? 3 : 0), lw - s - 9, 20), o?.name ?? "—", s > 40 ? 16 : 14, o == null ? Color.gray : up > 0 ? Items.GradeCol(up) : o.grade > 0 ? Items.GradeCol(o.grade) : White, Left);
                Label(new Rect(lx + s + 9, y + (s > 40 ? 22 : 17), lw - s - 9, 18), sub, 11, White.A(.6f), Left);
                if (up > 0) for (int i = 0; i < Items.UP_MAX; i++) Ui.Box(new Rect(lw + lx - 40 + i * 9, y + 9, 6, 6), i < up ? Gold : new Color(.3f, .25f, .3f));
                y += s + 6;
            }
            void Stat(string name, string value)
            {
                Label(new Rect(lx + 4, y, lw - 8, 19), name, 13, White.A(.75f), Left);
                Label(new Rect(lx + 4, y, lw - 8, 19), value, 13, Gold, TextAnchor.MiddleRight);
                Ui.Box(new Rect(lx + 4, y + 19, lw - 8, 1), new Color(1, 1, 1, .05f));
                y += 21;
            }
            int Cols(float s) => Mathf.Max(1, (int)((rw + 4) / (s + 4)));
            void Pip(float x, float y, string s, bool on, Color c)
            {
                Rect p = new Rect(x, y + 2, 12, 12);
                if (on) Ui.Box(p, c); else Ui.Outline(p, White.A(.35f));
                Label(p, s, 9, on ? Color.black : White.A(.5f));
            }
            float GridHeight(float s)
            {
                float h = 0;
                foreach (var sec in sections) { Count(sec.ids); h += 24 + (counts.Count == 0 ? 24 : (counts.Count + Cols(s) - 1) / Cols(s) * (s + 4) + 8); }
                return h;
            }
        }

        static string Pct(float mul) => Mathf.Approximately(mul, 1) ? "기본" : $"{(mul - 1) * 100:+0;-0}%";

        /// A section title with a gold rule after it and an optional count on the right.
        static void Heading(Rect r, string title, string count = null)
        {
            Label(r, title, 15, Gold, Left);
            float w = Ui.TextWidth(title, 15) + 8;
            Ui.Box(new Rect(r.x + w, r.center.y, r.width - w - (count == null ? 0 : 28), 1), Gold.A(.4f));
            if (count != null) Label(r, count, 12, White.A(.7f), TextAnchor.MiddleRight);
        }

        /// Title: the first start plays the opening and the fall into the throne room; after that the title leads to the town.
        static void StartGame(bool replayIntro = false)
        {
            if (replayIntro || Story.NeedIntro) { NewRun(true); Story.Intro(); return; }
            NewRun(Hub.Known || Story.Seen("intro"));
        }
        static void TitleKeys()
        {
            if (Now - entered < .4f) return; // the logo is still landing
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E)) StartGame();
            else if (Story.Seen("intro") && Input.GetKeyDown(KeyCode.O)) StartGame(true);
        }

        /// The title: the painted sky drifts, a relic falls through the tear again and again, the name lands, then the menu.
        static void Title()
        {
            float age = Now - entered;
            Ui.Box(Ui.Full, new Color32(14, 4, 9, 255));
            int scale = Mathf.FloorToInt(Mathf.Min(Screen.width / (float)G.VW, Screen.height / (float)G.VH));
            float logicalScale = scale > 0 ? scale / Ui.K : Mathf.Min(Ui.W / G.VW, Ui.H / G.VH);
            float h = G.VH * logicalScale * 1.06f, w = G.VW * logicalScale * 1.06f, drift = Mathf.Sin(Now * .12f) * w * .02f; // a slow pan over a slightly larger picture
            Ui.Sprite(new Rect((Ui.W - w) / 2 + drift, (Ui.H - h) / 2, w, h), "title", 0, Color.Lerp(Color.black, White, Ease.Out(Ease.T(age, 1.2f))));
            Ui.Box(new Rect(0, 0, Ui.W, 230), new Color(0, 0, 0, .45f)); Ui.Box(new Rect(0, Ui.H - 150, Ui.W, 150), new Color(0, 0, 0, .55f)); // calm bands for the text

            // the falling relic: a gold mote with a trail, from the tear in the sky
            float fall = Mathf.Repeat(Now * .45f, 1.6f);
            if (fall < 1)
            {
                var rp = new Vector2(Ui.W * .58f - fall * 40, 20 + fall * 300);
                Ui.Halo(rp, 26, Gold.A(.5f * (1 - fall)));
                for (int i = 1; i <= 6; i++) Ui.Box(new Rect(rp.x + i * 2.2f - 1, rp.y - i * 14, 2, 12), Gold.A(.35f * (1 - i / 7f) * (1 - fall)));
                Ui.Box(new Rect(rp.x - 3, rp.y - 5, 6, 10), Gold.A(1 - fall * .6f));
            }

            // the name lands: drops in big, settles, a gold rule draws out under it
            float land = Ease.Out(Ease.T(age - .3f, .35f));
            var pose = Ui.Pose(new Vector2(Ui.W / 2, 92), 0, Vector2.one * (1 + 1.2f * (1 - land)));
            Ui.Halo(new Vector2(Ui.W / 2, 96), 260 + 10 * Mathf.Sin(Now * 2), Gold.A(.12f * land));
            Label(Ui.Mid(56, Ui.W, 34), "SACRAMENTAL", 30, White.A(land));
            Label(Ui.Mid(84, Ui.W, 70), "RUSH", 64, Gold.A(land));
            GUI.matrix = pose;
            float rule = Ease.Out(Ease.T(age - .6f, .4f)) * 360;
            Ui.Box(new Rect(Ui.W / 2 - rule / 2, 156, rule, 1), Gold.A(.8f));
            Label(Ui.Mid(162, Ui.W, 28), "성물을 쥔 졸병, 지옥의 꼭대기까지 돌격한다", 16, White.A(.85f * Ease.T(age - .8f, .4f)));

            // the menu
            if (age < .9f) return;
            float bw = 240, by = 300; bool seen = Story.Seen("intro");
            string first = !seen ? "이야기 시작" : Hub.Known ? "이어서 출정" : "출정";
            if (Button(Ui.Mid(by, bw, 42), first + "   Enter")) { StartGame(); return; }
            if (seen && Button(Ui.Mid(by + 52, bw, 36), "오프닝 다시 보기   O")) { StartGame(true); return; }
            if (Button(Ui.Mid(by + (seen ? 98 : 52), bw, 36), "종료")) { Application.Quit(); return; }

            Label(Ui.Mid(Ui.H - 64, Mathf.Min(760, Ui.W - 24), 44),
                "A/D 이동 · Space 점프 · Shift 대시 · 마우스 조준/공격 · F 근접 · E 상호작용 · Tab 인벤토리\n공중에서 아래+F 내려찍기 · 대시 중 점프로 대시 점프 · 적 탄을 대시로 뚫으면 완벽 회피", 12, White.A(.6f));
        }

        static void Pause()
        {
            Ui.Box(Ui.Full, Dim.A(Dim.a * Ease.Out(Ease.T(Now - entered, .15f))));
            float w = Mathf.Min(304, Ui.W - 24);
            var pose = Ui.Pose(new Vector2(Ui.W / 2, 267), 0, Vector2.one * Mathf.Lerp(.8f, 1, Ease.Back(Ease.T(Now - entered, .22f))));
            Panel(Ui.Mid(124, w, 286), Gold, 1, true);
            Label(Ui.Mid(145, w, 48), "잠시 멈춤", 28, Gold);
            if (Button(Ui.Mid(211, w - 64, 44), "계속")) G.modal = null;
            else if (Button(Ui.Mid(267, w - 64, 44), "다시 시작")) NewRun(false);
            else if (Button(Ui.Mid(323, w - 64, 44), "종료")) Application.Quit();
            GUI.matrix = pose;
        }

        static string killer; // the boss still standing when the player fell, taken as the run ends

        /// The run's end: the verdict lands, the record slides in row by row, the build pops in icon by icon, the crowns count up.
        static void Ending()
        {
            bool won = G.modal == Modal.Win;
            float age = Now - entered;
            Ui.Box(Ui.Full, Dim.A(Dim.a * Ease.Out(Ease.T(age, .4f))));
            float w = Mathf.Min(720, Ui.W - 24);
            Rect panel = Ui.Mid(34, w, 472);
            if (won) Ui.Halo(new Vector2(Ui.W / 2, 82), 300 + 20 * Mathf.Sin(Now * 2), Gold.A(.25f));
            var pose = Ui.Pose(panel.center, 0, Vector2.one * Mathf.Lerp(.75f, 1, Ease.Back(Ease.T(age, .4f))));
            Panel(panel, Gold, 1, true);
            var title = Ui.Pose(new Vector2(Ui.W / 2, 82), 0, Vector2.one * (1 + .5f * (1 - Ease.Out(Ease.T(age - .2f, .3f))))); // the verdict lands
            Label(Ui.Mid(52, w, 60), won ? "지옥의 새 왕" : "영혼이 다했다", 36, (won ? Gold : White).A(Ease.T(age - .2f, .1f)));
            GUI.matrix = title;
            string cause = won ? "왕좌를 빼앗았다" : killer != null ? $"{killer}에게 쓰러졌다" : $"{G.floor}층에서 쓰러졌다";
            Label(Ui.Mid(108, w, 22), cause, 15, (won ? Gold : Red).A(Ease.T(age - .4f, .2f)));
            Ui.Box(new Rect(panel.x + 32, 138, Mathf.Round((w - 64) * Ease.Out(Ease.T(age - .4f, .3f))), 1), Gold.A(.5f));

            float colW = (w - 96) / 2, lx = panel.x + 32, rx = lx + colW + 32;
            // left: the record
            Heading(new Rect(lx, 148, colW, 20), "기록");
            int seconds = Mathf.FloorToInt(G.time);
            Row(0, "도달 층", $"{G.floor}층");
            Row(1, "플레이 시간", $"{seconds / 60:00}:{seconds % 60:00}");
            Row(2, "처치", $"{Hub.kills}마리");
            Row(3, "쓰러뜨린 보스", Hub.bosses.ToString());
            Row(4, "모은 골드", goldEarned.ToString());

            // left bottom: the build, relic and active first
            Heading(new Rect(lx, 326, colW, 20), "빌드");
            int cols = Mathf.Max(1, (int)((colW + 4) / 34)), max = cols * 3, n = 0;
            BuildIcon(Items.Info("relic", Items.relicId), 1);
            if (Items.benchId != null) BuildIcon(Items.Info("relic", Items.benchId), 1);
            if (Actives.id != null) BuildIcon(Items.Info("active", Actives.id), 1);
            BuildKind("tarot", Items.tarots); BuildKind("hell", Items.hells); BuildKind("curse", Items.curses);
            if (n > max && age > .9f + .04f * max) Label(new Rect(lx, 452, colW, 16), $"외 {n - max}개", 11, White.A(.6f), TextAnchor.MiddleRight);

            // right: what the run paid, counted up line by line, then the total
            Heading(new Rect(rx, 148, colW, 20), "왕관 조각");
            float step = (age - 1.1f) / .3f, y = 174;
            for (int i = 0; i < Hub.lines.Count && step > i; i++, y += 26)
            {
                Label(new Rect(rx + 4, y, colW - 8, 24), Hub.lines[i].label, 15, White, Left);
                Label(new Rect(rx + 4, y, colW - 8, 24), "★ +" + Mathf.RoundToInt(Hub.lines[i].v * Mathf.Clamp01(step - i)), 15, Gold, TextAnchor.MiddleRight);
            }
            float end = step - Hub.lines.Count;
            if (end > 0)
            {
                float ty = 178 + 26 * Hub.lines.Count;
                Ui.Box(new Rect(rx + 4, ty, colW - 8, 1), Gold);
                Label(new Rect(rx, ty + 4, colW, 40), "★ +" + Mathf.RoundToInt(Hub.earned * Mathf.Clamp01(end)), 26 + Mathf.RoundToInt(8 * Mathf.Clamp01(2 - end)), Gold);
                Label(new Rect(rx, ty + 44, colW, 20), "가진 왕관 조각 ★ " + Hub.M.crowns, 13, White.A(.8f));
            }
            if (age >= .8f)
                Label(Ui.Mid(472, w, 26), "아무 키나 눌러 왕좌의 방으로", 16, Gold.A(.7f + .3f * Mathf.Cos(Now * 4)));
            GUI.matrix = pose;

            void Row(int i, string name, string value)
            {
                float k = Ease.Out(Ease.T(age - .5f - .12f * i, .25f));
                if (k <= 0) return;
                float ry = 174 + 28 * i, dx = Mathf.Round(16 * (1 - k)); // slides in from the left
                Label(new Rect(lx + 4 - dx, ry, colW - 8, 24), name, 15, White.A(.75f * k), Left);
                Label(new Rect(lx + 4 - dx, ry, colW - 8, 24), value, 16, Gold.A(k), TextAnchor.MiddleRight);
                Ui.Box(new Rect(lx + 4, ry + 25, colW - 8, 1), White.A(.06f * k));
            }
            void BuildKind(string kind, List<string> ids) { Count(ids); foreach (var p in counts) BuildIcon(Items.Info(kind, p.Key), p.Value); }
            void BuildIcon(Option o, int count)
            {
                int i = n++;
                float k = Ease.T(age - .9f - .04f * i, .2f);
                if (i >= max || k <= 0) return;
                Rect r = new Rect(lx + i % cols * 34, 350 + i / cols * 34, 30, 30);
                var old = Ui.Pose(r.center, 0, Vector2.one * Ease.Back(k)); // each pops in after the one before
                Slot(r, o, count, false);
                GUI.matrix = old;
            }
        }
    }
}
