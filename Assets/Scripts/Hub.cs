// Hub: the throne room between runs, the permanent growth bought with 왕관 조각 (crowns), and what a run pays.
// The levels act through Items.Rebuild (S.* stats) and StartRun; nothing here changes combat directly.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Art = Hell.Draw;
namespace Hell
{
    public static class Hub
    {
        [Serializable] public class Meta { public int crowns; public int[] lv = new int[16]; public List<string> open = new(); public string bless = ""; public List<string> done = new(); public int slain; public List<string> seen = new(); } // lv: one slot per UPS row (spare slots for later rows); open: unlocked relics and items, bless: bought for the next run (Town); done: goals already paid (GOALS ids, "boss:", "win:", "set:"), slain: kills over all runs
        public static Meta M = new();
        public static string key = "hellcoup_meta";   // PlayerPrefs key (one JSON string); Qa swaps it so bot runs never touch the real save
        public static bool on;                        // true while the player is in the throne room
        public static int kills, bosses, earned;      // this run's tally, and what Bank paid for it
        public static readonly List<(string label, int v)> lines = new(); // the run summary, in the order it is counted up
        static bool revived;
        static int R(float v) => Mathf.RoundToInt(v);

        static readonly string[] BRANCH = { "힘", "생존", "탐욕" };
        static readonly Color[] BRANCH_COL = { Pal.Ember, Pal.Cyan, Pal.Gold };
        // id, branch, name, crowns per level, effect text at level v (fractional while the number rolls up after a purchase)
        public static readonly (string id, int br, string n, int[] cost, Func<float, string> fx)[] UPS =
        {
            ("dmg", 0, "반역의 칼날", new[] { 10, 20, 35, 55, 80 }, v => $"공격력 +{R(15 * v)}%"),
            ("rate", 0, "날랜 손", new[] { 15, 30, 50 }, v => $"공격 속도 +{R(10 * v)}%"),
            ("relic", 0, "빼돌린 성물", new[] { 40, 90, 160 }, v => Items.Graded(Mathf.Clamp(R(v) + 1, 1, 4), "성물로 시작")),
            ("hp", 1, "굳센 영혼", new[] { 10, 25, 50 }, v => $"최대 영혼 +{R(v)}칸"),
            ("dash", 1, "그림자 걸음", new[] { 15, 30, 50 }, v => $"대시 재사용 -{R(12 * v)}%"),
            ("revive", 1, "두 번째 숨", new[] { 50, 80, 120 }, v => $"부활 1회 · 영혼 {R(v)}칸"),
            ("blood", 2, "군자금", new[] { 10, 20, 40 }, v => $"골드 {R(15 * v)}개로 시작"),
            ("deal", 2, "뒷거래", new[] { 15, 30, 50 }, v => $"상점·제단·강화 -{R(10 * v)}%"),
            ("shard", 2, "조각 주머니", new[] { 10, 20, 40 }, v => $"조각 {R(10 * v)}개로 시작"),
            ("crown", 2, "왕관 수집가", new[] { 20, 40, 80 }, v => $"왕관 조각 +{R(25 * v)}%"),
        };
        static readonly Dictionary<string, int> UI = Items.Map(UPS, u => u.id);
        public static int Lv(string id) => M.lv[UI[id]];
        public static int Total => M.lv.Sum();
        // the throne room fills in as the total level passes these
        public static readonly (int at, string n)[] STAGES = { (2, "화로에 불이 붙었다"), (5, "반역의 깃발이 걸렸다"), (9, "샹들리에가 밝혀졌다"), (14, "졸개들이 모여들었다"), (20, "거상이 깨어났다") };
        public static int Stage => STAGES.Count(s => Total >= s.at);

        // ---------- goals: paid once each, in the run summary of the run that reached them ----------
        static int best; static bool wonRun; // the run being banked: floors cleared, won
        public static readonly (string id, string n, int v, Func<bool> ok)[] GOALS =
        {
            ("first", "첫 반역", 20, () => true), ("floor1", "1층 돌파", 15, () => best >= 1), ("kill100", "누적 처치 100", 15, () => M.slain >= 100),
            ("floor2", "2층 돌파", 20, () => best >= 2), ("floor3", "3층 돌파", 25, () => best >= 3), ("kill500", "누적 처치 500", 30, () => M.slain >= 500),
            ("floor4", "4층 돌파", 30, () => best >= 4), ("floor5", "5층 돌파", 40, () => best >= 5), ("win", "지옥 정복", 100, () => wonRun),
            ("kill1500", "누적 처치 1500", 60, () => M.slain >= 1500),
        };
        const int BOSS_V = 25, RELIC_V = 40, SET_V = 30;
        static readonly List<string> beat = new(); // boss ids beaten this run (Town.BossBeaten)
        public static bool Done(string id) => M.done.Contains(id);
        internal static void Beat(string boss)
        {
            beat.Add(boss);
            if (!Done("boss:" + boss)) Hud.Toast($"업적 · 처음 쓰러뜨린 보스  ★ +{BOSS_V}");
        }
        static int toasted; // highest floor already announced this run (OnRoomEnter fires every room)
        static void FloorToast()
        {
            int fl = G.floor - 1; if (on || fl <= toasted) return; toasted = fl;
            foreach (var g in GOALS) if (g.id == "floor" + fl && !Done(g.id)) Hud.Toast($"업적 · {g.n}  ★ +{g.v}");
        }
        /// The next goals not reached yet, with progress where it counts up (the throne screen shows them).
        public static IEnumerable<string> NextGoals(int n) => GOALS.Where(g => !Done(g.id)).Take(n)
            .Select(g => $"{g.n}{(g.id.StartsWith("kill") ? $" ({M.slain}/{g.id.Substring(4)})" : "")}  ★ {g.v}");

        public static void Init()
        {
            G.OnKill += e => { kills++; if (e.boss) bosses++; }; G.OnNewRun += () => { kills = bosses = 0; revived = false; beat.Clear(); toasted = 0; };
            G.OnRoomEnter += FloorToast;
        }
        public static void Load()
        {
            try { M = JsonUtility.FromJson<Meta>(PlayerPrefs.GetString(key, "")) ?? new Meta(); } catch (ArgumentException) { M = new Meta(); } // a broken save starts over
            if (M.lv == null || M.lv.Length != 16) Array.Resize(ref M.lv, 16);
            M.open ??= new(); M.bless ??= ""; M.done ??= new(); M.seen ??= new(); M.slain = Mathf.Max(0, M.slain);
            M.crowns = Mathf.Max(0, M.crowns);
            for (int i = 0; i < 16; i++) M.lv[i] = i < UPS.Length ? Mathf.Clamp(M.lv[i], 0, UPS[i].cost.Length) : 0;
            Items.Rebuild();
        }
        /// True once anything was earned or bought: from then on the title leads to the town.
        public static bool Known => M.crowns > 0 || Total > 0 || M.open.Count > 0;
        internal static void Save() { PlayerPrefs.SetString(key, JsonUtility.ToJson(M)); PlayerPrefs.Save(); }

        /// The start-of-run gifts (G.NewRun, after Items.Reset).
        public static void StartRun()
        {
            Town.StartRun();
            G.P.blood += 15 * Lv("blood"); Items.shards += 10 * Lv("shard");
            if (Lv("relic") > 0) Items.Give("relic", null, Lv("relic") + 1);
            G.P.hp = G.P.maxHp;
        }
        /// Player.Hurt asks this on a fatal hit: once per run it keeps the player alive.
        public static bool Revive()
        {
            int n = Lv("revive"); if (n == 0 || revived) return false;
            revived = true; G.P.hp = Mathf.Min(G.P.maxHp, 2 * n); Player.Inv(2); Shots.Clear(true);
            Hud.Banner("두 번째 숨", "이번 런에는 더 없다"); Fx.Burst(G.PC, Pal.Gold, 30, 200, .7f, 3); Cam.Shake(6);
            return true;
        }
        /// Pays the run into the save and fills `lines` for the summary (Hud calls it once when the run ends).
        public static void Bank(bool won)
        {
            lines.Clear(); int fl = G.floor - (won ? 0 : 1);
            void Add(string s, int v) { if (v > 0) lines.Add((s, v)); }
            Add($"돌파한 층 {fl}", fl * 10); Add($"쓰러뜨린 보스 {bosses}", bosses * 10); Add($"처치한 적 {kills}", kills / 3); Add($"남은 조각 {Items.shards}", Items.shards);
            if (won) Add("지옥 정복", 60);
            int sum = lines.Sum(l => l.v), pct = 25 * Lv("crown");
            Add($"왕관 수집가 +{pct}%", sum * pct / 100);
            // goals reached for the first time: one line, so the summary never outgrows its panel
            best = fl; wonRun = won; M.slain += kills;
            var got = new List<(string n, int v)>();
            void Goal(string id, string n, int v) { if (!Done(id)) { M.done.Add(id); got.Add((n, v)); } }
            foreach (var g in GOALS) if (g.ok()) Goal(g.id, g.n, g.v);
            foreach (string b in beat) Goal("boss:" + b, "처음 쓰러뜨린 보스", BOSS_V);
            if (won) Goal("win:" + Items.relicId, Items.Relic(Items.relicId).n + " 정복", RELIC_V);
            foreach (string t in Items.hells.Select(Items.TagOf).Distinct()) if (t != "" && Items.SetN(t) >= 5) Goal("set:" + t, t + " 세트 완성", SET_V);
            if (got.Count > 0) lines.Add((got.Count == 1 ? "업적 · " + got[0].n : $"업적 {got.Count}개 · {got[0].n} 외", got.Sum(g => g.v)));
            earned = lines.Sum(l => l.v); M.crowns += earned; Save();
        }

        // ---------- throne room ----------
        static float flash; // seconds left of the white flash after a new stage
        static Vector2 C => G.room.slots[0];
        static readonly (string k, float x)[] GUARD = { ("imp", 96), ("archer", 116), ("brute", 140), ("imp", -96), ("hound", -116), ("brute", -140) };
        static readonly float[] BANNER = { -215, -88, 88, 215 }, FIRE = { -76, 76, -160, 160 };
        public static void Draw()
        {
            if (!on || G.room == null) return;
            int st = Stage; float t = Time.unscaledTime; var c = C;
            bool awake = st >= 5;
            Art.Sprite("colossus", awake ? Mathf.FloorToInt(t * 5) % 4 : 4, c, layer: 3, col: awake ? new Color(1, .9f, .72f) : new Color(.3f, .25f, .34f));
            Art.Sprite("altar", Total > 0 ? 1 : 0, c, layer: 9);
            for (int i = 0; i < FIRE.Length; i++) // the inner pair lights at stage 1, the outer pair at stage 2
            {
                bool lit = st > i / 2;
                Art.Sprite("brazier", lit ? Art.Anim("brazier", 8, t) : 0, c + Vector2.right * FIRE[i], layer: 5, col: lit ? Color.white : new Color(.28f, .26f, .34f));
                if (lit) Rooms.Fire(c + new Vector2(FIRE[i], 26), i);
            }
            if (st >= 2)
                foreach (float x in BANNER)
                {
                    float top = G.room.PxH, bx = c.x + x - 11;
                    if (Art.Has("hub_banner")) { Art.Sprite("hub_banner", 0, new Vector2(bx + 11, top - 96), layer: 4); continue; }
                    Art.Rect(new Rect(bx, top - 96, 22, 96), new Color32(122, 24, 48, 255), 4); Art.Rect(new Rect(bx, top - 96, 22, 3), Pal.Gold, 4);
                    Art.Rect(new Rect(bx, top - 6, 22, 6), Pal.Gold, 4); Art.Rect(new Rect(bx + 7, top - 60, 8, 8), Pal.Gold, 4); // rod, hem, crest
                }
            if (st >= 3)
                for (int s = -1; s <= 1; s += 2)
                {
                    var lamp = new Vector2(c.x + s * 150, c.y + 150);
                    Art.Sprite("chandelier", Art.Anim("chandelier", 6, t), lamp, layer: 8);
                    Rooms.Fire(lamp + Vector2.up * 30, 11 + s, 1.4f);
                    Art.Rect(new Rect(lamp.x, lamp.y + 54, 1, Mathf.Max(0, G.room.PxH - lamp.y - 54)), new Color32(76, 70, 80, 255), 8);
                }
            if (st >= 4)
                foreach (var g in GUARD) { string sh = g.k + "_move"; Art.Sprite(sh, Art.Anim(sh, 3, t + g.x), c + Vector2.right * g.x, g.x > 0, 10); } // they face the throne
            Art.Light(c + Vector2.up * 60, awake ? 230 : 120, Pal.Gold.A(awake ? .7f : Total > 0 ? .4f : .2f)); // the throne's own glow grows with the coup
            if (awake && G.Chance(.15f)) Fx.Spark(c + new Vector2(G.Range(-70, 70), G.Range(120, 200)), new Vector2(0, -20), Pal.Gold, .8f, 1);
            if (flash > 0) { flash -= Time.unscaledDeltaTime; Art.Rect(new Rect(Cam.pos.x - 400, Cam.pos.y - 200, 800, 400), Color.white.A(Mathf.Clamp01(flash * 2)), 89); }
        }

        // ---------- growth screen (G.modal == Modal.Grow) ----------
        static int buyI = -1; static float buyAt, shown; // last purchase (row, time) and the rolling crown counter
        static readonly List<(Vector2 p, Vector2 v, float t)> sparks = new();
        public static void Open() { G.modal = Modal.Grow; shown = M.crowns; buyI = -1; sparks.Clear(); }
        static Rect Row(int i) => new Rect(Ui.W / 2 - 434 + UPS[i].br * 292, 104 + UPS.Take(i).Count(u => u.br == UPS[i].br) * 100, 284, 94);
        public static bool Buy(int i)
        {
            var u = UPS[i]; int lv = M.lv[i], st = Stage;
            if (lv >= u.cost.Length || M.crowns < u.cost[lv]) return false;
            M.crowns -= u.cost[lv]; M.lv[i]++; Save(); Items.Rebuild(); G.P.hp = G.P.maxHp;
            buyI = i; buyAt = Time.unscaledTime; Cam.Shake(3);
            var r = Row(i); for (int k = 0; k < 28; k++) sparks.Add((new Vector2(r.xMax - 54, r.yMax - 20), V.Dir(G.Range(0, 6.283f)) * G.Range(80, 420), G.Range(.4f, .8f)));
            if (Stage > st) // the room changed: close the screen and show it
            {
                G.modal = null; flash = .5f; Cam.Shake(6); Hud.Banner(STAGES[Stage - 1].n, "왕좌의 방이 달라졌다");
                Fx.Burst(C + Vector2.up * 60, Pal.Gold, 50, 260, .9f, 3); Fx.Burst(C + Vector2.up * 60, Pal.Ember, 30, 180, .7f, 2);
            }
            return true;
        }
        /// What the crowns can buy now, and the nearest thing they cannot yet (growth rows, the smith's and the collector's locks).
        public static string NextBuy()
        {
            var all = UPS.Where((u, i) => M.lv[i] < u.cost.Length).Select((u) => (n: u.n, c: u.cost[Lv(u.id)])).Concat(Town.Offers()).ToList();
            if (all.Count == 0) return "더 살 것이 없다. 왕좌는 완성되었다.";
            int can = all.Count(o => o.c <= M.crowns); var next = all.Where(o => o.c > M.crowns).OrderBy(o => o.c).FirstOrDefault();
            string a = can > 0 ? $"지금 살 수 있는 것 {can}개" : "", b = next.n != null ? $"다음 · {next.n}까지 ★ {next.c - M.crowns}" : "";
            return a != "" && b != "" ? a + "   " + b : a + b;
        }
        public static void OnGUI()
        {
            float now = Time.unscaledTime, dt = Event.current.type == EventType.Repaint ? Time.unscaledDeltaTime : 0, x0 = Ui.W / 2 - 450, age = now - buyAt;
            Color fill = new Color32(22, 6, 12, 245);
            Ui.Box(Ui.Full, new Color(.04f, .01f, .025f, .82f));
            Ui.Frame(new Rect(x0, 16, 900, 508), fill, Pal.Gold);
            Ui.Label(new Rect(x0 + 24, 22, 300, 40), "반역의 왕좌", 28, Pal.Gold, TextAnchor.MiddleLeft);
            Ui.Label(new Rect(x0 + 200, 30, 300, 28), "왕관 조각으로 영원히 강해진다", 14, Color.white, TextAnchor.MiddleLeft);
            shown = Mathf.MoveTowards(shown, M.crowns, Mathf.Max(20, Mathf.Abs(M.crowns - shown) * 5) * dt);
            Ui.Label(new Rect(x0 + 500, 20, 270, 44), "★ " + R(shown), 30, Pal.Gold, TextAnchor.MiddleRight);
            if (Ui.Button(new Rect(x0 + 790, 27, 94, 30), "닫기 (Esc)", 14, KeyCode.Escape)) { G.modal = null; return; }
            for (int b = 0; b < 3; b++) Ui.Label(new Rect(x0 + 16 + b * 292, 70, 284, 30), BRANCH[b], 20, BRANCH_COL[b], TextAnchor.MiddleCenter);
            for (int i = 0; i < UPS.Length; i++)
            {
                var u = UPS[i]; var r = Row(i); int lv = M.lv[i], n = u.cost.Length; bool max = lv >= n, hot = i == buyI && age < .6f;
                Ui.Frame(r, hot ? Color.Lerp(Pal.Gold, fill, age / .6f) : fill, BRANCH_COL[u.br].A(.7f), 1);
                Ui.Label(new Rect(r.x + 10, r.y + 5, 190, 24), u.n, 17, BRANCH_COL[u.br], TextAnchor.MiddleLeft);
                for (int k = 0; k < n; k++)
                {
                    float s = hot && k == lv - 1 ? 9 + 8 * (1 - age / .6f) : 9; // the new pip pops
                    Ui.Box(new Rect(r.xMax - 4 - (n - k) * 13 + (9 - s) / 2, r.y + 12 + (9 - s) / 2, s, s), k < lv ? Pal.Gold : new Color(.3f, .26f, .3f));
                }
                Ui.Label(new Rect(r.x + 10, r.y + 31, 264, 24), lv > 0 ? u.fx(hot ? lv - 1 + Mathf.Clamp01(age / .4f) : lv) : "아직 없음", 15, lv > 0 ? Color.white : Color.gray, TextAnchor.MiddleLeft);
                Ui.Label(new Rect(r.x + 10, r.y + 60, 176, 26), max ? "끝까지 올렸다" : "다음 · " + u.fx(lv + 1), 13, max ? Color.gray : Pal.Gold, TextAnchor.MiddleLeft);
                if (Ui.Button(new Rect(r.xMax - 94, r.yMax - 34, 86, 28), max ? "최대" : "★ " + u.cost[lv], 15, KeyCode.None, !max && M.crowns >= u.cost[lv]) && Buy(i)) return;
            }
            // the space under 힘 and 생존: what to chase next
            var gr = new Rect(x0 + 16, 404, 576, 96);
            Ui.Frame(gr, fill, Pal.Gold.A(.5f), 1);
            Ui.Label(new Rect(gr.x + 12, gr.y + 4, 200, 24), "다음 목표", 17, Pal.Gold, TextAnchor.MiddleLeft);
            Ui.Label(new Rect(gr.xMax - 212, gr.y + 4, 200, 24), $"달성한 업적 {M.done.Count}", 13, Color.gray, TextAnchor.MiddleRight);
            float gy = gr.y + 30;
            foreach (string g in NextGoals(1)) Ui.Label(new Rect(gr.x + 16, gy, 544, 20), "· " + g, 14, Color.white, TextAnchor.MiddleLeft);
            int Got(string pre) => M.done.Count(d => d.StartsWith(pre));
            Ui.Label(new Rect(gr.x + 16, gy + 20, 544, 20), $"· 언제나 · 새 보스 ★ {BOSS_V} ({Got("boss:")})   성물마다 정복 ★ {RELIC_V} ({Got("win:")}/{Items.RELICS.Length})   5세트 ★ {SET_V} ({Got("set:")})", 13, Color.white.A(.8f), TextAnchor.MiddleLeft);
            Ui.Label(new Rect(gr.x + 16, gr.yMax - 24, 544, 20), NextBuy(), 13, Pal.Gold, TextAnchor.MiddleLeft);
            // payoff of the last purchase: gold burst from the button, white flash, the name called out
            for (int k = sparks.Count - 1; k >= 0; k--)
            {
                var s = sparks[k]; s.t -= dt; if (s.t <= 0) { sparks.RemoveAt(k); continue; }
                s.v.y += 600 * dt; s.p += s.v * dt; sparks[k] = s; Ui.Box(new Rect(s.p.x - 2, s.p.y - 2, 4, 4), (k % 3 == 0 ? Color.white : Pal.Gold).A(Mathf.Clamp01(s.t * 3)));
            }
            if (buyI < 0 || age > 1) return;
            float a = Mathf.Clamp01((1 - age) * 3);
            Ui.Box(Ui.Mid(232, 900, 70), new Color(0, 0, 0, .7f * a));
            Ui.Label(Ui.Mid(232, 900, 70), $"{UPS[buyI].n}  Lv.{M.lv[buyI]}", 34 + R(14 * Mathf.Clamp01(1 - age / .15f)), Pal.Gold.A(a), TextAnchor.MiddleCenter);
            if (age < .25f) Ui.Box(Ui.Full, Color.white.A(.55f * (1 - age / .25f)));
        }
    }
}
