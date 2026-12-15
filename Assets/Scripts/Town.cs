// Town: the three people who live around the throne. The priest sells one blessing for the next run, the smith unlocks
// relics and the collector unlocks hell items; the last two also keep the codex. Everything costs crowns (Hub.M).
// Items asks Has(id) before it offers anything, so a locked thing never turns up in a run.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Art = Hell.Draw;
namespace Hell
{
    public static class Town
    {
        // price in crowns of everything that starts locked; what is not listed here is open from the start
        static readonly Dictionary<string, int> PRICE = new()
        {
            ["halo"] = 30, ["bell"] = 30, ["water"] = 40, ["harp"] = 50, ["censer"] = 50, ["lance"] = 60, ["cherub"] = 70, ["trumpet"] = 80,
            ["die13"] = 20, ["twins"] = 20, ["cloak"] = 25, ["hourglass"] = 25, ["maw"] = 40, ["receipt"] = 40, ["crown"] = 60, ["heart"] = 60,
            // hell items (doc: 희귀 335, 영웅 630, 전설 320 crowns in all); BOSS_KEY items are open only by a first kill, never bought
            ["ash"] = 25, ["wick"] = 25, ["staticcloak"] = 25, ["afterimage"] = 30, ["orb"] = 30, ["ward"] = 40, ["parry"] = 30,
            ["furnace"] = 50, ["overload"] = 50, ["pact"] = 50, ["paper"] = 50, ["twinshadow"] = 60, ["goldarmor"] = 50, ["thread"] = 60, ["headhunter"] = 50, ["maiden"] = 50,
            ["throne"] = 80, ["shadowlord"] = 80, ["greedking"] = 80, ["corruptgrail"] = 80, ["trident"] = 0, ["featherguard"] = 0,
        };
        /// Items a boss opens on its first defeat: item -> boss id, and the line the codex shows while it is locked.
        static readonly Dictionary<string, (string boss, string hint)> BOSS_KEY = new()
        {
            ["trident"] = ("furfur", "푸르푸르를 쓰러뜨리면 해금"), ["featherguard"] = ("angel", "타락천사를 쓰러뜨리면 해금"),
        };
        /// A boss went down: the item it guards opens for good.
        public static void BossBeaten(string boss)
        {
            Hub.Beat(boss);
            foreach (var kv in BOSS_KEY)
                if (kv.Value.boss == boss && Hub.M.open is { } open && !open.Contains(kv.Key)) { open.Add(kv.Key); Hub.Save(); Hud.Toast(Items.HellName(kv.Key) + " 해금"); }
        }
        // blessings: id, name, effect, price. The numbers act in Items.Rebuild; "tarot", "purse", "shard" and "gift" are paid out by StartRun.
        static readonly (string id, string n, string d, int cost)[] BLESSINGS =
        {
            ("atk", "전쟁의 축복", "공격력 +20%", 15), ("soul", "두툼한 영혼", "최대 영혼 +1칸", 15), ("gold", "황금 손", "골드 획득 +50%", 12),
            ("rate", "날랜 축복", "공격 속도 +15%", 15), ("spd", "바람 발굽", "이동 속도 +15%", 10), ("crit", "매의 눈", "치명타 +10%", 15),
            ("dash", "가벼운 그림자", "대시 재사용 -25%", 10), ("tarot", "첫 패", "타로 카드팩 1개로 시작", 20),
            ("purse", "피 묻은 지갑", "골드 40개로 시작", 10), ("shard", "조각 꾸러미", "조각 20개로 시작", 10), ("gift", "지옥의 선물", "무작위 아이템 1개로 시작", 25),
        };
        // slot order from the left of the room (the throne stands between the second and the third)
        static readonly (string id, string n, string verb)[] PEOPLE =
        {
            ("smith", "대장장이", "무기 해금 · 도감"), ("collector", "수집가", "아이템 해금 · 도감"), ("priest", "흑사제", "출정 축복"),
        };
        static (string id, string n, string verb) Who(string id) => PEOPLE.First(p => p.id == id);
        public static string Prompt(string id) => Who(id).n + " · " + Who(id).verb;

        /// True if a relic or hell item may turn up in a run.
        public static bool Has(string id) => !PRICE.ContainsKey(id) || Hub.M.open.Contains(id);
        public static int Price(string id) => PRICE.TryGetValue(id, out int c) ? c : 0;
        /// Everything that starts locked (Items checks every key names a real relic or item).
        public static IEnumerable<string> Locked => PRICE.Keys;
        /// Prices of what the smith or the collector still sells, named without giving the locked thing away (Hub.NextBuy).
        static IEnumerable<int> Prices(string kind) => Items.Codex(kind).Where(id => !Has(id) && !BOSS_KEY.ContainsKey(id)).Select(Price);
        public static IEnumerable<(string n, int c)> Offers() => Prices("relic").Select(c => ("대장장이의 새 성물", c)).Concat(Prices("hell").Select(c => ("수집가의 새 아이템", c)));
        /// What a person says when the player walks up: it follows the crowns and the progress, so the town points at the next goal.
        static string Line(string id)
        {
            int have = Hub.M.crowns; bool won = Hub.Done("win");
            if (id == "priest")
            {
                if (BlessingText(Hub.M.bless) != null) return "축복은 준비됐다. 피를 보고 오너라.";
                int low = offer.Length > 0 ? offer.Min(o => BLESSINGS.First(b => b.id == o).cost) : 0;
                return have >= low ? $"나가기 전에 축복 하나 어때? ★ {low}부터다." : won ? "새 왕께도 축복은 공짜가 아니지." : "빈손이로군. 조각을 모아 오면 축복해 주마.";
            }
            var p = Prices(id == "smith" ? "relic" : "hell").ToList();
            if (p.Count == 0) return id == "smith" ? "더 벼릴 게 없다. 네 손의 무기가 지옥 최고다." : "히히, 내 진열장이 텅 비었네. 다 네 거야.";
            int c = p.Min();
            if (have >= c) return id == "smith" ? $"★ {c}이면 새 성물을 벼려 주지. 들어와 봐." : $"히히, ★ {c}짜리가 기다리고 있어. 구경해 봐.";
            if (won) return id == "smith" ? "새 왕의 칼을 벼린 게 나라고, 다들 알지." : "왕이 되셨어도 값은 깎아 줄 수 없지, 히히.";
            return id == "smith" ? $"다음 성물은 ★ {c - have} 더 모아 와야 한다." : $"★ {c - have}만 더 가져오면 귀한 걸 보여 줄게...";
        }

        // ---------- blessing ----------
        /// The blessing at work in this run, or null.
        public static string Blessing { get; private set; }
        public static string BlessingText(string id) { var b = BLESSINGS.FirstOrDefault(x => x.id == id); return b.id == null ? null : b.n + " · " + b.d; }
        static string[] offer = Array.Empty<string>();
        /// Called before a run or the town is set up: the last run's blessing is over.
        public static void Reset() => Blessing = null;
        /// The blessing bought in town starts working (Hub.StartRun); it is spent even if the run ends early.
        public static void StartRun()
        {
            if (BlessingText(Hub.M.bless) == null) return;
            Blessing = Hub.M.bless; Hub.M.bless = ""; Hub.Save(); Items.Rebuild();
            if (Blessing == "tarot") Props.Spawn("tarot", G.P.b.p + Vector2.right * 24);
            if (Blessing == "purse") G.P.blood += 40;
            if (Blessing == "shard") Items.shards += 20;
            if (Blessing == "gift") { Items.Give("hell", null); Hud.Toast("지옥의 선물 · " + Items.HellName(Items.hells[^1])); } // Hud clears its get popup on OnNewRun, which runs after this
        }

        /// Puts the people in the town room and lays out three blessings.
        public static void Populate()
        {
            offer = G.Shuffled(BLESSINGS.Select(b => b.id)).Take(3).ToArray();
            var spots = G.room.slots.Skip(1).OrderBy(s => s.x).ToArray(); // slot 0 is the throne
            Debug.Assert(spots.Length == PEOPLE.Length, "Town: the room needs one slot per person besides the throne");
            for (int i = 0; i < PEOPLE.Length; i++) Props.Spawn("town", spots[i], PEOPLE[i].id);
        }

        // ---------- buying ----------
        public static bool Unlock(string id)
        {
            int c = Price(id); if (Has(id) || BOSS_KEY.ContainsKey(id) || Hub.M.crowns < c) return false;
            Hub.M.crowns -= c; Hub.M.open.Add(id); Hub.Save(); Flash(id); return true;
        }
        public static bool Bless(int i)
        {
            if (i < 0 || i >= offer.Length || BlessingText(Hub.M.bless) != null) return false;
            var b = BLESSINGS.First(x => x.id == offer[i]); if (Hub.M.crowns < b.cost) return false;
            Hub.M.crowns -= b.cost; Hub.M.bless = b.id; Hub.Save(); Flash(b.id); return true;
        }
        static string lit; static float litAt;
        static void Flash(string id) { lit = id; litAt = Time.unscaledTime; Cam.Shake(3); }
        static float Glow(string id) => id == lit ? Mathf.Clamp01(1 - (Time.unscaledTime - litAt) / .6f) : 0;

        // ---------- looks (shortcut: sprites the game already has; own art can replace each case) ----------
        public static void Draw(string id, Vector2 p, float t, bool near)
        {
            bool flip = G.P.b.p.x < p.x;
            switch (id)
            {
                case "smith": // an anvil between two fires
                    for (int s = -1; s <= 1; s += 2) { Art.Sprite("brazier", Art.Anim("brazier", 8, t + s), p + Vector2.right * s * 46, layer: 5); Rooms.Fire(p + new Vector2(s * 46, 26), s); }
                    var a = p + Vector2.right * 26; bool own = Art.Has("npc_smith"); // own art carries its anvil; the drawn anvil and brute are the fallback
                    if (!own)
                    {
                        Art.Rect(new Rect(a.x - 6, a.y, 12, 3), new Color32(62, 56, 70, 255), 11); Art.Rect(new Rect(a.x - 3, a.y + 3, 6, 5), new Color32(62, 56, 70, 255), 11);
                        Art.Rect(new Rect(a.x - 10, a.y + 8, 20, 5), new Color32(104, 96, 116, 255), 11); Art.Rect(new Rect(a.x - 10, a.y + 12, 20, 1), new Color32(170, 160, 180, 255), 11);
                    }
                    if (Mathf.Repeat(t, 1.4f) < G.DT) Fx.Burst(a + Vector2.up * 14, Pal.Gold, 5, 60, .3f);
                    if (own) Art.Sprite("npc_smith", Art.Anim("npc_smith", 2, t), p, flip, 10);
                    else Art.Sprite("brute_move", Art.Anim("brute_move", 3, t), p, flip, 10, new Color(1, .86f, .7f)); break;
                case "collector":
                    Art.Sprite("stall", 0, p, layer: 9, col: new Color(.72f, .7f, 1));
                    Rooms.Fire(p + new Vector2(46, 62), 5, .95f);
                    if (Art.Has("npc_collector")) Art.Sprite("npc_collector", Art.Anim("npc_collector", 2, t), p, flip, 10);
                    else Art.Sprite("imp_move", Art.Anim("imp_move", 4, t), p, flip, 10, new Color(.8f, .85f, 1)); break;
                case "priest":
                    Art.Sprite("circle", Art.Anim("circle", 4, t), p, layer: 9);
                    Art.Disc(p + Vector2.up * 14, 22, new Color(.65f, .35f, 1, .12f), 9);
                    Art.Light(p + Vector2.up * 20, 120, new Color(.7f, .42f, 1, .85f));
                    if (G.Chance(.08f)) Fx.Spark(p + new Vector2(G.Range(-30, 30), 2), new Vector2(0, 26), new Color(.75f, .5f, 1), .9f, 1);
                    var hov = p + Vector2.up * Mathf.Round(2 + Mathf.Sin(t * 2) * 2);
                    if (Art.Has("npc_priest")) Art.Sprite("npc_priest", Art.Anim("npc_priest", 2, t), hov, flip, 10);
                    else Art.Sprite("mage_move", Art.Anim("mage_move", 4, t), hov, flip, 10); break;
            }
            if (near) Art.Text(p + Vector2.up * (id == "collector" ? 132 : 76), Line(id), Color.white, 12, true);
        }

        // ---------- screens (G.modal == Modal.Town) ----------
        static readonly Color FILL = new Color32(22, 6, 12, 245), CELL = new Color32(44, 18, 28, 255), SHADE = new(.02f, .01f, .02f, 1);
        static string who; static int at, openFrame, top; static float shown; // top: first codex row on screen
        public static void Open(string id)
        {
            who = id; at = 0; shown = Hub.M.crowns; openFrame = Time.frameCount; G.modal = Modal.Town;
        }
        static bool Key(KeyCode k) // the press that opened the screen does not count
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || e.keyCode != k || Time.frameCount == openFrame) return false;
            e.Use(); return true;
        }

        public static void OnGUI()
        {
            float x0 = Ui.W / 2 - 450; var person = Who(who);
            Ui.Box(Ui.Full, new Color(.04f, .01f, .025f, .82f));
            Ui.Frame(new Rect(x0, 16, 900, 508), FILL, Pal.Gold);
            Ui.Label(new Rect(x0 + 24, 22, 180, 40), person.n, 28, Pal.Gold, TextAnchor.MiddleLeft);
            if (Event.current.type == EventType.Repaint) shown = Mathf.MoveTowards(shown, Hub.M.crowns, Mathf.Max(20, Mathf.Abs(Hub.M.crowns - shown) * 5) * Time.unscaledDeltaTime);
            Ui.Label(new Rect(x0 + 500, 20, 270, 44), "★ " + Mathf.RoundToInt(shown), 30, Pal.Gold, TextAnchor.MiddleRight);
            if (Ui.Button(new Rect(x0 + 790, 27, 94, 30), "닫기 (Esc)", 14, KeyCode.Escape)) { G.modal = null; return; }
            if (who == "priest") Blessings(x0); else Codex(x0);
        }

        static void Blessings(float x0)
        {
            string ready = BlessingText(Hub.M.bless);
            Ui.Label(new Rect(x0 + 24, 74, 852, 30), ready == null ? "다음 출정 한 번에만 적용된다. 하나를 고른다." : "준비된 축복 · " + ready, 17, ready == null ? Color.white : Pal.Gold, TextAnchor.MiddleCenter);
            for (int i = 0; i < offer.Length; i++)
            {
                var b = BLESSINGS.First(x => x.id == offer[i]); var r = new Rect(x0 + 48 + i * 276, 126, 252, 330); bool mine = Hub.M.bless == b.id;
                Ui.Frame(r, Color.Lerp(CELL, Pal.Gold, Glow(b.id)), mine ? Pal.Gold : new Color(.5f, .3f, .6f), mine ? 3 : 1);
                Ui.Sprite(new Rect(r.center.x - 48, r.y + 46, 96, 120), "pk_tarot", 1, ready != null && !mine ? new Color(.4f, .36f, .42f) : Color.white);
                Ui.Label(new Rect(r.x, r.y + 186, r.width, 34), b.n, 22, Pal.Gold, TextAnchor.MiddleCenter);
                Ui.Label(new Rect(r.x + 10, r.y + 222, r.width - 20, 34), b.d, 17, Color.white, TextAnchor.MiddleCenter);
                if (mine) { Ui.Label(new Rect(r.x, r.yMax - 56, r.width, 36), "준비 완료", 17, Pal.Gold, TextAnchor.MiddleCenter); continue; }
                bool can = ready == null && Hub.M.crowns >= b.cost;
                if (Ui.Button(new Rect(r.x + 56, r.yMax - 56, r.width - 112, 36), (i + 1) + " · ★ " + b.cost, 17, KeyCode.None, can) || (can && Key(KeyCode.Alpha1 + i))) { Bless(i); return; }
            }
            Ui.Label(new Rect(x0, 478, 900, 28), "축복은 왕관 조각으로 산다. 출정하면 쓴 것으로 친다.", 13, Color.gray, TextAnchor.MiddleCenter);
        }

        static void Codex(float x0)
        {
            string kind = who == "smith" ? "relic" : "hell"; var ids = Items.Codex(kind);
            const int COLS = 6; const float S = 92;
            Ui.Label(new Rect(x0 + 210, 30, 320, 28), $"도감 {ids.Count(Has)} / {ids.Count}", 15, Color.white, TextAnchor.MiddleLeft);
            int rows = (ids.Count + COLS - 1) / COLS;
            if (Key(KeyCode.A) || Key(KeyCode.LeftArrow)) at = (at + ids.Count - 1) % ids.Count;
            if (Key(KeyCode.D) || Key(KeyCode.RightArrow)) at = (at + 1) % ids.Count;
            if (Key(KeyCode.W) || Key(KeyCode.UpArrow)) at = at >= COLS ? at - COLS : at;
            if (Key(KeyCode.S) || Key(KeyCode.DownArrow)) at = Mathf.Min(ids.Count - 1, at + COLS);
            float wheel = Input.mouseScrollDelta.y; if (wheel != 0) at = Mathf.Clamp(at - (int)Mathf.Sign(wheel) * COLS, 0, ids.Count - 1);
            const int VIS = 4; at = Mathf.Clamp(at, 0, ids.Count - 1); // four rows fit; the page follows the selection
            top = Mathf.Clamp(top, at / COLS - VIS + 1, at / COLS); top = Mathf.Clamp(top, 0, Mathf.Max(0, rows - VIS));
            if (rows > VIS) Ui.Label(new Rect(x0 + 22, 78 + VIS * (S + 8) - 6, 6 * (S + 4), 16), (top > 0 ? "▲ " : "") + $"{top + 1}-{Mathf.Min(rows, top + VIS)} / {rows}줄" + (top + VIS < rows ? " ▼" : ""), 12, Color.gray, TextAnchor.MiddleCenter);
            for (int i = top * COLS; i < Mathf.Min(ids.Count, (top + VIS) * COLS); i++)
            {
                var r = new Rect(x0 + 22 + i % COLS * (S + 4), 78 + (i / COLS - top) * (S + 8), S, S); string id = ids[i]; bool has = Has(id);
                var o = Items.Info(kind, id); int grade = kind == "hell" ? o.grade : 0;
                if (Ui.Click(Ui.Hover(r))) at = i;
                Ui.Frame(r, Color.Lerp(has ? CELL : new Color32(58, 44, 54, 255), Pal.Gold, Glow(id)), i == at ? Color.white : grade > 0 ? Items.GradeCol(grade).A(has ? .8f : .35f) : Pal.Gold.A(has ? .7f : .25f), i == at ? 3 : 1);
                var icon = new Rect(r.center.x - 24, r.y + (has ? 12 : 8), 48, 48);
                if (has) { Hud.Icon(icon, o); Ui.Label(new Rect(r.x + 2, r.yMax - 28, S - 4, 24), Plain(kind, o), 11, Color.white, TextAnchor.MiddleCenter); }
                else { Ui.Sprite(icon, o.sheet, o.frame, SHADE); Ui.Label(new Rect(r.x, r.yMax - 30, S, 26), BOSS_KEY.ContainsKey(id) ? "보스" : "★ " + Price(id), 15, !BOSS_KEY.ContainsKey(id) && Hub.M.crowns >= Price(id) ? Pal.Gold : Color.gray, TextAnchor.MiddleCenter); }
            }
            // the page of the selected entry
            string sel = ids[at]; var info = Items.Info(kind, sel); bool open = Has(sel);
            var page = new Rect(x0 + 612, 78, 266, 392);
            Ui.Frame(page, CELL, Pal.Gold.A(.7f), 1);
            var big = new Rect(page.center.x - 48, page.y + 28, 96, 96);
            if (open) Hud.Icon(big, info); else Ui.Sprite(big, info.sheet, info.frame, SHADE);
            Ui.Label(new Rect(page.x + 8, page.y + 142, page.width - 16, 34), open ? Plain(kind, info) : "???", 22, Pal.Gold, TextAnchor.MiddleCenter);
            string sort = kind == "relic" ? Items.Relic(sel).s : Items.Graded(info.grade, "아이템");
            Ui.Label(new Rect(page.x + 8, page.y + 176, page.width - 16, 26), sort, 15, kind == "hell" ? Items.GradeCol(info.grade) : Pal.Ember, TextAnchor.MiddleCenter);
            Ui.Label(new Rect(page.x + 16, page.y + 210, page.width - 32, 90), open ? kind == "relic" ? Items.Relic(sel).d : info.desc : "해금하면 정체가 드러나고,\n모험 중에 나오기 시작한다.", 15, open ? Color.white : Color.gray, TextAnchor.UpperCenter);
            var buy = new Rect(page.x + 43, page.yMax - 56, 180, 38);
            if (open) Ui.Label(buy, "해금됨", 16, Pal.Gold, TextAnchor.MiddleCenter);
            else if (BOSS_KEY.TryGetValue(sel, out var key)) Ui.Label(buy, key.hint, 15, Pal.Ember, TextAnchor.MiddleCenter);
            else
            {
                bool can = Hub.M.crowns >= Price(sel);
                if (Ui.Button(buy, "E · 해금 ★ " + Price(sel), 16, KeyCode.None, can) || (can && (Key(KeyCode.E) || Key(KeyCode.Return)))) Unlock(sel);
            }
            Ui.Label(new Rect(x0, 484, 900, 28), "W A S D 또는 클릭  고르기     E  해금     Esc  닫기", 13, Color.gray, TextAnchor.MiddleCenter);
        }
        static string Plain(string kind, Option o) => kind == "relic" ? Items.Relic(o.id).n : Items.HellName(o.id);
    }
}
