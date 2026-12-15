// Bosses: Furfur (floor 1, BossFurfur.cs), the eight Solomon demons (floors 2-5, random, no repeats per run), fake king Belial and the fallen angel (floor 6).
// Each boss loops: rest (walk / hover) -> telegraph (wind-up pose + translucent red warnings, 0.6-0.9 s) -> pattern -> rest.
// Phase 2 at 50% HP: shorter rests, shorter telegraphs, and every third pattern is the boss's combined pattern.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Hell
{
    public static partial class Bosses
    {
        // ---------- types ----------
        class Act
        {
            public float tele;
            public readonly List<(Vector2 a, Vector2 b)> lines = new();
            public readonly List<(Vector2 c, float r)> discs = new();
            public Action prep;            // every telegraph tick (flyers moving into place)
            public Func<float, bool> run;  // t = seconds since the strike; returns true when done
            public int kind; public float hold; // BossFurfur: which attack, and when its recovery starts
            public bool warnRun;           // keep drawing the warnings while running
            public bool hot;               // Seq: the next part strikes in an instant (marks flash hot)
            public float punish;           // after a big committed move: the boss stands dazed this long (a free window for the player)
        }
        class B { public Def d; public Act act; public bool p2, hidden, sigNext; public string head; public int last = -1, n; public float tele, dying, rage, daze, rageHp, sayT, sayCd, twistT; public Vector2 deathPos; public string say; public bool saidLow; public int php; public int force = -1; public readonly FurPose pose = new(); }
        delegate Act Pat(Enemy e, B s);
        class Def { public string id, name, sub; public bool fly; public float hpMul = 1, rest = 1.3f, tele = .8f, speed = 45; public Pat[] pats; public Pat combo, sign; public string[] heads; } // sign: phase-2 signature move
        class Beam { public Vector2 a, b; public float w, warn, live; public Color col; public bool hit; }

        static readonly Color HOT = new(1, .9f, .7f, .85f), WARN = new(1, .15f, .1f, .45f), EMBER = new(.91f, .39f, .24f), GOLD = new(.96f, .76f, .35f),
            HOLY = new(1, .97f, .8f), POISON = new(.55f, .85f, .3f, .85f), VIOLET = new(.6f, .3f, .8f);

        // ---------- boss table (themes from the lore; numbers from the source's Enemies.cs / Debt.cs) ----------
        static readonly Def[] DEFS = {
            new() { id = FURFUR, name = "간부 푸르푸르", sub = "번개를 부르는 백작", fly = true, rest = 1.5f,
                pats = new Pat[] { (e, s) => Thunder(e, s, s.p2 ? 3 : 1, .14f), (e, s) => Hex(e, s, s.p2 ? 8 : 6) },
                combo = (e, s) => Thunder(e, s, 8, .12f, true), sign = ThunderGrid },
            new() { id = "bael", name = "간부 바엘", sub = "세 머리의 왕", heads = new[] { "두꺼비 머리", "고양이 머리", "사람 머리" },
                pats = new Pat[] { (e, s) => Fan(e, s, 5, 50, 110, 2), (e, s) => Slam(e, s), (e, s) => Vanish(e, s) },
                combo = (e, s) => Both(Slam(e, s), Fan(e, s, 7, 70, 100)),
                sign = (e, s) => Seq(s, .9f, () => Vanish(e, s), () => Vanish(e, s), () => Vanish(e, s)) }, // three heads, three ambushes
            new() { id = "paimon", name = "간부 파이몬", sub = "나팔 부는 낙타 왕",
                pats = new Pat[] { (e, s) => Trumpet(e, s, 4, 120), (e, s) => Summon(e, s, "imp", "imp"), (e, s) => Fan(e, s, 3, 30, 120, 3, true) },
                combo = (e, s) => Both(Trumpet(e, s, 5, 130), Fan(e, s, 5, 60, 100)),
                sign = (e, s) => Punish(Both(Trumpet(e, s, 4, 110), Rain(e, s, 100)), .8f) }, // march: jump the waves inside a rain gap
            new() { id = "asmodeus", name = "간부 아스모데우스", sub = "용을 탄 창기사",
                pats = new Pat[] { (e, s) => Charge(e, s, 280), (e, s) => Lance(e, s, 3), (e, s) => Fan(e, s, 3, 40, 130, 2) },
                combo = (e, s) => Both(Charge(e, s, 300), Lance(e, s, 2)),
                sign = (e, s) => Seq(s, .9f, () => Charge(e, s, 300), () => Charge(e, s, 300), () => Lance(e, s, 2)) }, // there and back, then the lance
            new() { id = "astaroth", name = "간부 아스타로트", sub = "독사를 쥔 용기수",
                pats = new Pat[] { (e, s) => Clouds(e, s, 3), (e, s) => Fan(e, s, 3, 24, 140, 2, true), (e, s) => Slam(e, s) },
                combo = (e, s) => Both(Clouds(e, s, 4), Fan(e, s, 5, 50, 110)),
                sign = (e, s) => Seq(s, .7f, () => Clouds(e, s, 5), () => Slam(e, s)) }, // poison floor, then she lands on you
            new() { id = "amon", name = "간부 아몬", sub = "불을 뿜는 늑대", speed = 55,
                pats = new Pat[] { (e, s) => Breath(e, s, .9f, 150), (e, s) => Charge(e, s, 330, true), (e, s) => Slam(e, s) },
                combo = (e, s) => Both(Charge(e, s, 300, true), Breath(e, s, .8f, 150)),
                sign = (e, s) => Seq(s, .9f, () => Charge(e, s, 330), () => { e.face = e.ToPlayer; return Breath(e, s, 1, 150); }, () => Charge(e, s, 330)) },
            new() { id = "stolas", name = "간부 스톨라스", sub = "별을 읽는 올빼미 왕자", fly = true,
                pats = new Pat[] { (e, s) => Stars(e, s), (e, s) => Ring(e, s, 14, 80, 2), (e, s) => Rain(e, s, 120) },
                combo = (e, s) => Both(Stars(e, s), Rain(e, s, 110)),
                sign = (e, s) => Seq(s, .9f, () => Stars(e, s), () => Stars(e, s), () => Ring(e, s, 16, 70)) }, // a constellation that follows you
            new() { id = "barbatos", name = "간부 바르바토스", sub = "짐승을 부리는 사냥꾼",
                pats = new Pat[] { (e, s) => Fan(e, s, 3, 16, 170, 3, true), (e, s) => Summon(e, s, "bat", "hound"), (e, s) => Rain(e, s, 200) },
                combo = (e, s) => Both(Fan(e, s, 3, 16, 170, 3, true), Rain(e, s, 180)),
                sign = (e, s) => Seq(s, .8f, () => Rain(e, s, 170, 10), () => Rain(e, s, 170, 32), () => Fan(e, s, 3, 16, 170, 3, true)) }, // the second volley lands in the first one's gaps
            new() { id = "gremory", name = "간부 그레모리", sub = "사랑을 파는 공작부인",
                pats = new Pat[] { (e, s) => Heart(e, s, 50), (e, s) => Charge(e, s, 240), (e, s) => Fan(e, s, 5, 40, 100) },
                combo = (e, s) => Both(Heart(e, s, 55), Charge(e, s, 260)),
                sign = (e, s) => Seq(s, .9f, () => Cage(e, s), () => Charge(e, s, 260)) },
            // final 1: looks mighty, deliberately easy (x0.6 HP, slow and obvious)
            new() { id = "belial", name = "가짜 왕 벨리알", sub = "불 전차의 지옥 왕", hpMul = .6f, rest = 2.2f, tele = .9f, speed = 30,
                pats = new Pat[] { (e, s) => Charge(e, s, 160, false, true), (e, s) => Fan(e, s, 5, 60, 80), (e, s) => Rain(e, s, 90) },
                combo = (e, s) => Both(Charge(e, s, 170, false, true), Fan(e, s, 3, 40, 80)),
                sign = (e, s) => Seq(s, 1.4f, () => Charge(e, s, 160, false, true), () => Charge(e, s, 160, false, true)) }, // all show: two wall hits, a long daze
            // final 2: hardest; x1.5 HP (provisional, was x3 on the old curve)
            new() { id = "angel", name = "타락천사", fly = true, hpMul = 1.5f, rest = .9f, tele = .7f,
                pats = new Pat[] { (e, s) => Pillars(e, s, 4), (e, s) => Fan(e, s, 7, 70, 150, 2, true), (e, s) => DashSlash(e, s) },
                combo = (e, s) => G.Chance(.5f) ? Both(Pillars(e, s, 5), Fan(e, s, 9, 90, 130)) : Both(DashSlash(e, s), Pillars(e, s, 3)),
                sign = (e, s) => Seq(s, .7f, () => PillarWall(e, s), () => PillarWall(e, s), () => DashSlash(e, s)) }, // judgement: find the gap twice
        };

        // ---------- voice and phase-2 arena twist ----------
        // lines: intro, phase 2, a hard hit on the player, the player low. twist: 0 = a floor section burns, 1 = debris falls (shadow first).
        static readonly Dictionary<string, (string[] lines, int twist, Color col)> FLAVOR = new()
        {
            [FURFUR] = (new[] { "꼬마 악마가 반란이라고? 번개 맛부터 봐라.", "감히 백작을 화나게 했겠다!", "찌릿하지? 백작의 인사다.", "벌써 타들어 가는군. 엎드려 빌어라." }, 0, new Color(.75f, .6f, 1)),
            ["bael"] = (new[] { "세 머리가 모두 너를 비웃는다.", "머리 셋이 한꺼번에 깨어났다!", "어느 머리한테 맞았는지도 모르겠지?", "왕좌? 네 머리 하나도 못 지키면서." }, 1, new Color(.42f, .3f, .28f)),
            ["paimon"] = (new[] { "나팔 소리에 맞춰 무릎 꿇어라!", "이제부터 진짜 행진곡이다!", "박자를 놓쳤구나, 꼬마.", "장송곡이라도 불어 줄까?" }, 1, new Color(.5f, .38f, .26f)),
            ["asmodeus"] = (new[] { "용 위에서 보니 참 작구나.", "용이여, 짓밟아라!", "창끝 맛이 어떠냐?", "기사도는 여기까지다." }, 1, new Color(.42f, .3f, .28f)),
            ["astaroth"] = (new[] { "숨 쉬는 것부터 조심하렴.", "독이 네 피를 다 마셔 버릴 거야.", "쉿... 독사가 물었네.", "숨이 가쁘지? 곧 편해질 거야." }, 0, POISON),
            ["amon"] = (new[] { "크르릉... 오랜만의 사냥감이군.", "아우우! 불길이 끓어오른다!", "잘 구워졌군, 꼬마 악마.", "도망쳐 봐. 쫓는 게 더 즐겁거든." }, 0, EMBER),
            ["stolas"] = (new[] { "별자리에 네 패배가 적혀 있었다.", "별이 떨어진다. 예언대로.", "읽은 그대로다. 정확히 그 자리.", "네 별이 꺼져 가는구나." }, 1, GOLD),
            ["barbatos"] = (new[] { "사냥개들아, 새 사냥감이다.", "몰이는 끝났다. 이제 사냥이다!", "명중. 박제해서 걸어 두마.", "숨어 봐라. 그래야 재미있지." }, 1, new Color(.45f, .36f, .25f)),
            ["gremory"] = (new[] { "어머, 귀여운 반역자네. 내 것이 될래?", "사랑을 거절하면 아픈 법이야.", "그 표정, 반했구나?", "가엾어라. 마지막 입맞춤을 해 줄게." }, 0, new Color(1, .42f, .62f)),
            ["belial"] = (new[] { "짐이 지옥의 진짜 왕이다! ...아마도.", "전차여, 더 빨리! ...좀 더 빨리!", "보았느냐! 이것이 왕의 위엄이다!", "무릎 꿇어라! 짐은 관대하니라!" }, 0, GOLD),
            ["angel"] = (new[] { "단골손님, 마지막 거래를 하자.", "날개까지 펼 줄은 몰랐지?", "환불은 안 돼.", "왕좌의 값은 네 영혼이야." }, 1, HOLY),
        };
        static void Say(B s, int line, float t = 2.6f) { s.say = FLAVOR[s.d.id].lines[line]; s.sayT = t; }

        /// Phase-2 hazards; one wave at a time, never while a signature move is next.
        class Haz { public float x, warn, live; public int kind; public Color col; }
        static readonly List<Haz> hazards = new();
        const float BURN_W = 84, BURN_WARN = 1, BURN_LIVE = 1.3f, ROCK_WARN = 1.1f, ROCK_FALL = .28f, ROCK_R = 9;
        static void Twist(Enemy e, B s)
        {
            if ((s.twistT -= G.DT) > 0 || hazards.Count > 0 || e.state != 0 || s.sigNext || (s.n + 1) % 6 == 0) return;
            var f = FLAVOR[s.d.id]; s.twistT = 3.2f;
            if (f.twist == 0) { hazards.Add(new Haz { x = Mathf.Clamp(G.PC.x, L + BURN_W / 2, R - BURN_W / 2), warn = BURN_WARN, live = BURN_LIVE, col = f.col }); return; }
            hazards.Add(new Haz { kind = 1, x = X(G.PC.x), warn = ROCK_WARN, col = f.col });
            hazards.Add(new Haz { kind = 1, x = X(G.PC.x + (G.Chance(.5f) ? -1 : 1) * G.Range(60, 120)), warn = ROCK_WARN + .3f, col = f.col });
        }
        static Vector2 RockAt(Haz h) => new(h.x, Mathf.Lerp(floorY + ROCK_R, top, h.warn / ROCK_FALL));
        static void TickHazards()
        {
            var pb = G.P.b;
            for (int i = hazards.Count - 1; i >= 0; i--)
            {
                var h = hazards[i];
                if (h.kind == 1)
                {   // the rock is only there for its last ROCK_FALL seconds; it hurts on the way down and shatters on the floor
                    if ((h.warn -= G.DT) < ROCK_FALL && h.warn > 0 && Phys.CircleRect(RockAt(h), ROCK_R, pb.R)) Player.Hurt(1, RockAt(h));
                    if (h.warn <= 0) { Cam.Shake(2); Fx.Burst(new Vector2(h.x, floorY + 4), h.col, 10, 110, .35f, 2); hazards.RemoveAt(i); }
                    continue;
                }
                if (h.warn > 0) { h.warn -= G.DT; continue; }
                if (pb.ground && pb.p.y < floorY + 3 && Mathf.Abs(pb.p.x - h.x) < BURN_W / 2 + pb.w / 2 - 2) Player.Hurt(1, new Vector2(pb.p.x, floorY));
                if (G.Chance(.5f)) Fx.Spark(new Vector2(h.x + G.Range(-BURN_W / 2, BURN_W / 2), floorY + 2), new Vector2(0, G.Range(30, 80)), h.col, .4f, 2);
                if ((h.live -= G.DT) <= 0) hazards.RemoveAt(i);
            }
        }
        static void DrawHazards()
        {
            foreach (var h in hazards)
            {
                if (h.kind == 1)
                {
                    float near = 1 - Mathf.Clamp01(h.warn / ROCK_WARN), sw = 8 + 18 * near; // the shadow grows as it nears
                    Draw.Rect(new Rect(h.x - sw / 2, floorY, sw, 3), Color.black.A(.25f + .4f * near), 15);
                    Draw.Line(new Vector2(h.x, floorY), new Vector2(h.x, top), 1, WARN.A(.12f + .2f * near), 15);
                    if (h.warn < ROCK_FALL) Draw.Disc(RockAt(h), ROCK_R, h.col, 44);
                    continue;
                }
                float l = h.x - BURN_W / 2;
                if (h.warn > 0)
                {
                    float k = .2f + .2f * (1 - h.warn / BURN_WARN) + .06f * Mathf.Sin(G.time * 30);
                    Draw.Rect(new Rect(l, floorY, BURN_W, 5), h.col.A(k), 15);
                    Draw.Line(new Vector2(l, floorY), new Vector2(l, floorY + 14), 1, h.col.A(k + .25f), 15); Draw.Line(new Vector2(l + BURN_W, floorY), new Vector2(l + BURN_W, floorY + 14), 1, h.col.A(k + .25f), 15);
                }
                else { Draw.Rect(new Rect(l, floorY, BURN_W, 9), h.col.A(.65f + .2f * Mathf.Sin(G.time * 40)), 44); Draw.Light(new Vector2(h.x, floorY + 6), BURN_W * .7f, h.col.A(.4f)); }
            }
        }

        /// No-hit bonus: decided at the killing blow (after the boss reached phase 2), paid where the reward appears.
        static bool hurt, clean;
        static void OnPlayerHurt()
        {
            if (cur == null || !(cur.data is B s) || s.dying > 0) return;
            hurt = true; if (G.P.hp <= 0) return; // fires before Player sets dead
            if (G.P.hp <= 2 && !s.saidLow) { s.saidLow = true; Say(s, 3); }
            else if (s.php - G.P.hp >= 2 && s.sayCd <= 0 && s.sayT <= 0) { Say(s, 2, 2); s.sayCd = 8; }
        }
        static void NoHit(Vector2 feet, bool item)
        {
            if (!clean) return; clean = false;
            Hud.Banner("무피격 처치!", item ? "한 대도 맞지 않았다 · 보너스 아이템" : "한 대도 맞지 않았다");
            if (item) Props.Spawn("hell", feet, Items.RandomHell(2, min: 3));
            Fx.Burst(feet + Vector2.up * 10, GOLD, 24, 160, .6f, 2);
        }
        /// Out on the far side of the arena from the reward row.
        static float Side(float x) => x < (L + R) / 2 ? R - 30 : L + 30;

        // ---------- state ----------
        static readonly string[] SOL = { "bael", "paimon", "asmodeus", "astaroth", "amon", "stolas", "barbatos", "gremory" };
        static readonly List<string> pool = new(SOL);
        // provisional: was {1,5,10,15,20} with floor 5 x2 (about 39 s on floor 1, 106 s+ on floor 2). Aimed at about 60-75 s a boss
        // for a player whose damage grows about like the minion HP curve (Enemies.HpScale); retune after playtests. Index 5 = floor 6.
        static readonly float[] BOSS_MUL = { 1.5f, 3.5f, 5, 7, 9, 9 };
        const float BASE_HP = 255 * 2.5f * 6;  // source floor-1 boss: hp 255 x 2.5 x HP_UP 6
        static readonly List<Enemy> minions = new();
        static readonly List<Beam> beams = new();
        static Enemy cur; static bool done = true;
        const float INTRO = 2.6f, INTRO_OUT = .45f, INTRO_ZOOM = 1.7f; // the entrance: length, the way back to the player, how close the camera comes
        static float intro; static Enemy star;
        /// True while the camera presents a boss; nothing else moves.
        public static bool Intro => intro > 0;
        /// 0-1: how far the presentation is in. Read by Hud for the name card.
        public static float IntroK { get; private set; }
        public static string IntroName { get; private set; }
        public static string IntroSub { get; private set; }
        static float floorY, L, R, top;        // arena, read from the room at spawn

        /// True once the floor's boss fight is completely over (floor 6: after the angel dies).
        public static bool Done => done;
        /// True once a boss's phase-2 roar (and its invulnerability) is over; bosses without phases count as over.
        public static bool RageOver(Enemy e) => e.data is not B s || (s.p2 && s.rage <= 0);
        /// Name of the boss currently fighting (null between fights); the HUD may also read Enemy.name.
        public static string CurrentName => cur?.name;

        public static void Init()
        {
            G.OnNewRun += () => { pool.Clear(); pool.AddRange(SOL); cur = null; done = true; };
            G.OnRoomEnter += () => { beams.Clear(); FurClear(); corpse = null; fall = null; minions.Clear(); cur = null; intro = IntroK = 0; };
            G.OnKill += OnKill; G.OnHit += OnHit; G.OnPlayerHurt += OnPlayerHurt;
        }

        static void Present(Enemy e, string sub) { star = e; IntroName = e.name; IntroSub = sub; intro = INTRO; IntroK = 0; }
        /// One tick of the entrance; false when none is running. Jump, E or a click skips to the end.
        public static bool IntroTick()
        {
            if (intro <= 0) return false;
            float t = INTRO - intro;
            if (t > .8f && intro > INTRO_OUT && (Inp.jump || Inp.interact || Inp.fireDown)) intro = INTRO_OUT;
            intro = star.dead ? 0 : intro - G.DT;
            star.t += G.DT;
            IntroK = Mathf.SmoothStep(0, 1, Mathf.Min((t - .2f) / .6f, intro / INTRO_OUT));
            Cam.Focus(star.C, IntroK, INTRO_ZOOM);
            return true;
        }

        /// Spawns the boss of G.floor at feet: floor 1 Furfur, floors 2-5 a random Solomon demon not yet met this run, floor 6 Belial then the fallen angel.
        public static Enemy Spawn(Vector2 feet)
        {
            Arena(feet); done = false; hurt = clean = false; corpse = null; fall = null; beams.Clear(); FurClear(); minions.Clear();
            string id = "belial";
            if (G.floor == 1) id = FURFUR;
            else if (G.floor < G.LAST) { if (pool.Count == 0) pool.AddRange(SOL); id = G.Pick(pool); pool.Remove(id); }
            var e = Make(id, new Vector2(X(feet.x), floorY));
            Present(e, ((B)e.data).d.sub);
            return e;
        }

        static Enemy Make(string id, Vector2 feet)
        {
            var d = Array.Find(DEFS, x => x.id == id); bool big = id == "angel";
            float hp = BASE_HP * BOSS_MUL[Mathf.Clamp(G.floor - 1, 0, BOSS_MUL.Length - 1)] * d.hpMul;
            var e = new Enemy { kind = "boss_" + id, boss = true, noKnock = true, name = d.name, hp = hp, maxHp = hp, flying = d.fly, tick = Tick, draw = DrawBoss, data = new B { d = d } };
            e.b = new Body { p = feet, w = big ? 40 : 34, h = big ? 56 : 40, g = d.fly ? 0 : 1, drop = true }; // ground bosses never stand on one-way platforms
            if (d.fly) e.b.p.y = top - e.b.h - 4;  // flyers drift down into the arena
            if (id == FURFUR) { e.b.w = 40; e.b.h = 56; e.b.p.y = floorY + HOVER; } // this one stays low
            e.face = e.ToPlayer; e.st = 1.5f; Say((B)e.data, 0, 2.4f); // bubbles wait out the entrance, then the line shows
            G.enemies.Add(e); cur = e;
            return e;
        }

        static void Arena(Vector2 feet)
        {
            var r = G.room; floorY = feet.y; int tx = Mathf.FloorToInt(feet.x / Room.T);
            for (int y = 0; y < r.H; y++) if (r.At(tx, y) == Room.SOLID && r.At(tx, y + 1) != Room.SOLID) { floorY = (y + 1) * Room.T; break; }
            var o = new Vector2(feet.x, floorY + 8);
            L = feet.x - Phys.Ray(o, Vector2.left, r.PxW); R = feet.x + Phys.Ray(o, Vector2.right, r.PxW);
            top = Mathf.Min(r.PxH, o.y + Phys.Ray(o, Vector2.up, 260));
        }

        // ---------- loop ----------
        static void Tick(Enemy e)
        {
            var s = (B)e.data;
            if (s.dying > 0) { DyingBelial(e, s); return; }
            s.sayT -= G.DT; s.sayCd -= G.DT; s.php = G.P.hp;
            TickBeams(); TickHazards(); if (s.p2 && s.rage <= 0) Twist(e, s);
            if (!s.p2 && e.hp < e.maxHp * .5f) Enrage(e, s);
            if (s.rage > 0) Raging(e, s);
            else if (e.state == 0)
            {
                if (s.daze > 0) { s.daze -= G.DT; Damp(e, s); Dazed(e); } else Idle(e, s);
                if ((e.st -= G.DT) <= 0) { s.tele = s.p2 ? Mathf.Max(.6f, s.d.tele - .15f) : s.d.tele; s.act = Pick(e, s); e.state = 1; e.st = s.act.tele; }
            }
            else if (e.state == 1) { Damp(e, s); s.act.prep?.Invoke(); if ((e.st -= G.DT) <= 0) { e.state = 2; e.f[0] = 0; } }
            else
            {
                Damp(e, s);
                if (s.act.run(e.f[0])) { e.state = 0; s.daze = s.act.punish; e.st = s.d.rest * (s.p2 ? .55f : 1) * .85f /* tempo: shorter rest, telegraphs untouched */ + s.daze; s.act = null; s.hidden = false; }
                e.f[0] += G.DT;
            }
            if (s.d.fly)
            {   // flyers ignore tiles, kept inside the arena
                e.b.p += e.b.v * G.DT;
                e.b.p.x = Mathf.Clamp(e.b.p.x, L + e.b.w / 2, R - e.b.w / 2); e.b.p.y = Mathf.Clamp(e.b.p.y, floorY, top - e.b.h);
            }
            else Phys.Move(e.b);
            if (s.d.id == FURFUR) TickFurfur(e, s);
        }

        static Act Pick(Enemy e, B s)
        {
            s.n++;
            if (s.force >= 0) { int f = s.force; s.force = -1; return f < s.d.pats.Length ? s.d.pats[s.last = f](e, s) : s.d.combo(e, s); }
            bool sign = s.d.sign != null && (s.sigNext || s.p2 && s.n % 6 == 0); // the roar opens with it, then every other combined slot
            if (sign || s.p2 && s.d.combo != null && s.n % 3 == 0) { s.sigNext = false; if (s.d.heads != null) s.head = "세 머리"; return sign ? s.d.sign(e, s) : s.d.combo(e, s); }
            int i = s.last = G.PickNot(s.d.pats.Length, s.last);
            // shortcut: Bael's head swap is a label + puff (one sprite sheet); per-head art would need boss_bael_<head> sheets
            if (s.d.heads != null) { if (s.head != s.d.heads[i]) Fx.Burst(e.C + Vector2.up * 16, VIOLET, 12, 90); s.head = s.d.heads[i]; }
            return s.d.pats[i](e, s);
        }

        static void Idle(Enemy e, B s)
        {
            float dx = G.PC.x - e.b.p.x; e.face = e.ToPlayer;
            if (s.d.id == FURFUR) FurIdle(e);
            else if (s.d.fly) { var tgt = new Vector2(X(G.PC.x - e.face * 90), floorY + 85 + Mathf.Sin(e.t * 2) * 8); e.b.v = Vector2.ClampMagnitude((tgt - e.b.p) * 1.5f, 90); }
            else
            {
                float ad = Mathf.Abs(dx), want = ad > 110 ? Mathf.Sign(dx) * s.d.speed : ad < 60 ? -Mathf.Sign(dx) * s.d.speed * .6f : 0;
                e.b.v.x = Mathf.MoveTowards(e.b.v.x, want, 300 * G.DT);
            }
        }
        /// Phase 2 begins with a roar: everything in the air is wiped, the boss can't be hurt for RAGE seconds, then it comes back faster.
        const float RAGE = 1.2f;
        static void Enrage(Enemy e, B s)
        {
            s.p2 = true; s.rage = RAGE; s.rageHp = e.hp; s.twistT = 1.5f; s.daze = 0; Say(s, 1); s.sigNext = true; s.act = null; s.hidden = false; e.state = 0;
            beams.Clear(); bolts.Clear(); if (circle != null && circle.gone < 0) circle.gone = circle.age; // Furfur's circle still dissolves
            Shots.Erase(null, EMBER);
            Hud.Banner(e.name + " 격노!", FLAVOR[s.d.id].twist == 0 ? "패턴이 빨라진다 · 바닥이 달아오른다" : "패턴이 빨라진다 · 머리 위를 조심하라");
            Cam.Shake(6); Fx.Flash(e.C, 140, EMBER, .5f); Fx.Burst(e.C, EMBER, 30, 220, .6f, 3); Fx.Burst(e.C, GOLD, 14, 120, .5f, 2);
        }
        static void Raging(Enemy e, B s)
        {
            float was = s.rage; s.rage -= G.DT; Damp(e, s); e.face = e.ToPlayer;
            if ((int)(was / .3f) != (int)(s.rage / .3f)) { e.flash = .1f; Cam.Shake(3); Fx.Burst(e.C, EMBER, 10, 170, .4f, 2); } // roars in pulses
            if (s.rage <= 0) e.st = .4f; // a short breath before the first faster pattern
        }
        /// Gold sparks circling over its head while it is dazed.
        static void Dazed(Enemy e)
        {
            float a = e.t * 9; var h = e.b.p + new Vector2(0, e.b.h + 8);
            for (int i = 0; i < 2; i++) Fx.Spark(h + new Vector2(Mathf.Cos(a + i * Mathf.PI) * 12, Mathf.Sin(a + i * Mathf.PI) * 4), Vector2.zero, GOLD, .12f, 2);
        }
        static void Damp(Enemy e, B s) { if (s.d.fly) e.b.v *= s.d.id == FURFUR ? .93f : .85f; else e.b.v.x *= .8f; }

        // ---------- death ----------
        static void OnKill(Enemy e)
        {
            if (e != cur) return;
            if (e.data is B bd) { Town.BossBeaten(bd.d.id); clean = !hurt && bd.p2; }
            if (e.data is B { d: { id: FURFUR } } s) { cur = null; FurDie(e, s); return; } // the fight ends with its death scene
            cur = null; var b = (B)e.data; Quiet();
            fall = new Fall { sheet = "boss_" + b.d.id + "_atk", p = e.b.p, h = e.b.h, left = e.face < 0 };
            Fx.Flash(e.C, 120, HOLY, .3f); Fx.Burst(e.C, HOLY, 16, 170, .4f, 2); Cam.Shake(5);
        }
        // The death of the other bosses: it shudders, blinks and cracks with light for FALL seconds, then bursts; only then the reward.
        class Fall { public string sheet; public Vector2 p; public float h, t; public bool left; }
        static Fall fall; const float FALL = 1.1f;
        static void TickFall()
        {
            var f = fall; if (f == null) return; float was = f.t; f.t += G.DT; var c = f.p + Vector2.up * f.h / 2;
            if ((int)(was / .18f) != (int)(f.t / .18f)) { Fx.Burst(c + new Vector2(G.Range(-16, 16), G.Range(-14, 14)), G.Chance(.5f) ? GOLD : EMBER, 8, 130, .35f, 2); Cam.Shake(2); }
            if (f.t < FALL) return;
            fall = null; done = true; EndFight(c);
            if (G.floor < G.LAST) Props.SpawnChoice(new Vector2(f.p.x, floorY), L, R);
            NoHit(new Vector2(Side(f.p.x), floorY), G.floor < G.LAST); // the last floor has no reward row; banner only
        }
        static void DrawFall()
        {
            var f = fall; if (f == null) return; float u = f.t / FALL;
            var at = f.p + new Vector2(Mathf.Sin(f.t * 70) * 2.5f * (1 - u), 0);
            Draw.Sprite(f.sheet, 1, at, f.left, 20, Color.white.A(1 - u * u), Mathf.Sin(f.t * 40) * 3 * u, 1 + .12f * u, G.Blink(f.t, 8 + 10 * u), 1 - .2f * u);
            Draw.Light(f.p + Vector2.up * f.h / 2, 30 + 60 * u, HOLY.A(.5f * u));
        }
        // Belial must not leave the enemy list (nothing else ticks us), so his fatal hit is caught here: he stays at 1 hp,
        // plays a short fall, then spawns the angel from his own tick.
        // shortcut: during the 1.4 s beat his body is parked off-map at size 0; a weapon with unlimited-range auto-aim could point there briefly.
        static void OnHit(Enemy e, float dmg, Shot src)
        {
            if (!(e.data is B s)) return;
            // shortcut: the damage number still pops while it roars; hiding it would need a Core hook
            // Core's Hurt calls this before its death check, so burn, executes and 1e9 hits all land back on the snapshot (no float drift from hp + dmg)
            if (s.rage > 0) { e.hp = s.rageHp; return; }
            if (e.hp > 0) return;
            if (s.dying > 0) { e.hp = 1; return; }
            if (e != cur || s.d.id != "belial") return;
            e.hp = 1; e.burn = 0; s.dying = 1.4f; s.deathPos = e.b.p; e.boss = false; cur = null; s.act = null; s.hidden = false;
            EndFight(e.C); clean = !hurt && s.p2; NoHit(new Vector2(Side(e.b.p.x), floorY), true);
            Props.Spawn("soul", new Vector2(e.b.p.x, floorY), null, 2); Hud.Toast("벨리알이 영혼 하나를 떨궜다"); // a breather before the real final fight
            e.b.p = new Vector2(-9999, -9999); e.b.w = e.b.h = 0;
        }
        static void DyingBelial(Enemy e, B s)
        {
            s.dying -= G.DT; e.hp = 1;
            if (G.Chance(.5f)) Fx.Spark(s.deathPos + new Vector2(G.Range(-20, 20), G.Range(0, 40)), new Vector2(0, G.Range(30, 80)), G.Chance(.5f) ? EMBER : GOLD, .5f, 2);
            if (s.dying > 0) return;
            e.dead = true;
            var a = Make("angel", new Vector2((L + R) / 2, floorY)); a.st = 1.8f;
            Present(a, "상인이 후드를 벗었다");
            Hud.Toast("상인: 수고했어, 꼬마 악마. 왕좌는 내가 가져갈게.");
            Cam.Shake(6); Fx.Burst(a.C, HOLY, 40, 220, .8f, 3);
        }
        /// Stops the fight at once: enemy bullets, beams, bolts and summons go.
        static void Quiet()
        {
            Shots.Clear(true); beams.Clear(); FurClear();
            foreach (var m in minions) m.dead = true;  // quiet removal: no drops for summons
            minions.Clear();
        }
        static void EndFight(Vector2 p)
        {
            Quiet();
            Fx.Burst(p, GOLD, 40, 240, .9f, 3); Fx.Burst(p, EMBER, 30, 160, .7f, 2); Fx.Burst(p, HOLY, 20, 120, 1f, 2, 0); Cam.Shake(6);
        }

        // ---------- drawing ----------
        static void DrawBoss(Enemy e)
        {
            var s = (B)e.data; string id = s.d.id;
            // shortcut: bubble heights are guesses from the sheet sizes (Furfur's art is 104 px tall); per-boss tuning after a look in game
            if (s.sayT > 0 && s.dying <= 0) Draw.Text(new Vector2(e.b.p.x, e.b.p.y + (id == FURFUR ? 96 : e.b.h + 44)), s.say, Color.white, 11, true);
            DrawHazards();
            if (s.dying > 0) { Draw.Sprite("boss_" + id + "_idle", 0, s.deathPos, e.face < 0, 20, Color.white.A(s.dying / 1.4f), 0, 1, G.Blink(s.dying, 12)); return; }
            if (id == FURFUR) { ShowFurfur(e, s); return; }
            float prep = e.state == 1 && s.act != null && s.act.tele > 0 ? 1 - e.st / s.act.tele : 0;
            // the marks grow bolder as the strike nears and flash hot in its last instant, so the timing reads as well as the place
            float k = (e.state == 1 ? .3f + .25f * prep : .35f) + .1f * Mathf.Sin(G.time * 30);
            bool now = e.state == 1 && e.st < .12f || s.act != null && s.act.hot;
            var wl = now ? HOT : WARN.A(k); var wd = now ? HOT.A(.3f) : WARN.A(k * .5f);
            if (s.act != null && (e.state == 1 || s.act.warnRun))
            {
                foreach (var (a, b) in s.act.lines) Draw.Line(a, b, 2 + prep, wl, 15);
                foreach (var (c, r) in s.act.discs) Draw.Disc(c, r, wd, 15);
            }
            foreach (var bm in beams)
            {
                if (bm.warn > 0) { bool go = bm.warn < .12f; Draw.Line(bm.a, bm.b, go ? 3 : 2, go ? HOT : WARN.A(.35f + .1f * Mathf.Sin(G.time * 30)), 15); Draw.Disc(bm.b, bm.w / 2, go ? HOT.A(.3f) : wd, 15); }
                else Draw.Line(bm.a, bm.b, bm.w * Mathf.Clamp01(bm.live / .15f + .3f), bm.col, 45);
            }
            bool atk = e.state > 0; string sh = "boss_" + id + (atk ? "_atk" : "_idle");
            int fr = e.state == 1 ? 0 : e.state == 2 ? 1 : Draw.Anim(sh, 2, e.t);
            float pull = Enemies.WindupWeight(prep);
            Vector2 pos = e.b.p + new Vector2(-e.face * 4 * pull, e.flying ? 4 * pull : 0);
            float wob = s.daze > 0 ? Mathf.Sin(e.t * 14) * 5 : 0; // reeling
            Draw.Sprite(sh, fr, pos, e.face < 0, 20, s.hidden ? Color.white.A(.12f) : Color.white,
                -e.face * 3 * pull + wob, 1 + .04f * pull, e.flash > 0, 1 - .07f * pull);
            if (!s.hidden && e.state == 1) Enemies.DrawWindupMark(e, prep);
            if (s.head != null && !s.hidden) Draw.Text(new Vector2(e.b.p.x, e.b.p.y + e.b.h + 30), s.head, GOLD, 10);
        }

        // ---------- shared helpers ----------
        static float X(float x) => Mathf.Clamp(x, L + 24, R - 24);
        static Vector2 Mouth(Enemy e) => e.C + new Vector2(e.face * 18, 6);
        static float Ang(int i, int n, float spread) => n == 1 ? 0 : -spread / 2 + spread * i / (n - 1);
        static Shot Shoot(Vector2 p, Vector2 v, int dmg = 1, float r = 3) => Enemies.Bullet(p, v, dmg, r);
        static Act New(B s) => new Act { tele = s.tele };
        static void Touch(Enemy e, int halves) { var r = e.R; Player.HurtIn(new Rect(r.x + 4, r.y, r.width - 8, r.height - 4), halves, e.C); }
        /// Pattern runner: fire(k) for k = 0..n-1, one every `gap` seconds from t = 0; done after n gaps.
        static Func<float, bool> Waves(int n, float gap, Action<int> fire) { int k = 0; return t => { while (k < n && t >= k * gap) fire(k++); return t >= n * gap; }; }
        /// Pattern runner: fire once at t = 0; done after dur.
        static Func<float, bool> Once(float dur, Action fire) { bool did = false; return t => { if (!did) { did = true; fire(); } return t >= dur; }; }
        static void RingShot(Vector2 c, int n, float spd, float off) { for (int i = 0; i < n; i++) Shoot(c, V.Rot(Vector2.right, off + 360f * i / n) * spd); }

        static void TickBeams()
        {
            for (int i = beams.Count - 1; i >= 0; i--)
            {
                if (i >= beams.Count) continue; // a hurt that kills the boss (feather blast, thorns) clears beams mid-loop
                var bm = beams[i];
                if (bm.warn > 0) { bm.warn -= G.DT; if (bm.warn <= 0 && bm.w >= 20) Cam.Shake(2); continue; }
                bm.live -= G.DT;
                var q = V.Closest(bm.a, bm.b, G.PC);
                if (!bm.hit && Phys.CircleRect(q, bm.w / 2, G.P.b.R)) bm.hit = Player.Hurt(2, q);
                if (bm.live <= 0 && i < beams.Count) beams.RemoveAt(i);
            }
        }

        /// Two patterns at once (phase-2 combined move): one that moves the boss + one that shoots.
        static Act Both(Act a, Act b)
        {
            var c = new Act { tele = Mathf.Max(a.tele, b.tele), prep = a.prep + b.prep, punish = Mathf.Max(a.punish, b.punish) };
            c.lines.AddRange(a.lines); c.lines.AddRange(b.lines); c.discs.AddRange(a.discs); c.discs.AddRange(b.discs);
            bool da = false, db = false;
            c.run = t => { if (!da) da = a.run(t); if (!db) db = b.run(t); return da && db; };
            return c;
        }

        static Act Punish(Act a, float p) { a.punish = p; return a; }
        /// Parts one after another. A later part is built when the one before ends (so it aims at where the player is then)
        /// and shows its warnings for `gap` seconds, flashing hot at the end, before it strikes. Ends dazed for `punish`.
        static Act Seq(B s, float punish, params Func<Act>[] parts)
        {
            var now = parts[0](); var c = new Act { tele = now.tele, prep = now.prep, punish = punish }; int i = 0; float start = 0; const float GAP = .6f;
            void Show() { c.lines.Clear(); c.lines.AddRange(now.lines); c.discs.Clear(); c.discs.AddRange(now.discs); }
            Show();
            c.run = t =>
            {
                if (t < start) { now.prep?.Invoke(); c.hot = start - t < .12f; return false; } // the next part is still warning
                c.hot = false; bool end = now.run(t - start); c.warnRun = now.warnRun; Show();
                if (!end) return false;
                if (++i == parts.Length) return true;
                now = parts[i](); start = t + GAP; c.warnRun = true; Show();
                return false;
            };
            return c;
        }

        // ---------- patterns (each returns an Act built at telegraph start) ----------
        /// Aimed fan; reaim = later waves re-aim at the player.
        static Act Fan(Enemy e, B s, int n, float spread, float spd, int waves = 1, bool reaim = false)
        {
            var a = New(s); var o0 = Mouth(e); var d = (G.PC - o0).normalized;
            for (int i = 0; i < n; i++) a.lines.Add((o0, o0 + V.Rot(d, Ang(i, n, spread)) * 90));
            a.run = Waves(waves, .3f, k =>
            {
                var o = Mouth(e); if (reaim && k > 0) d = (G.PC - o).normalized;
                for (int i = 0; i < n; i++) Shoot(o, V.Rot(d, Ang(i, n, spread)) * spd);
            });
            return a;
        }

        static Act Ring(Enemy e, B s, int n, float spd, int waves = 1)
        {
            var a = New(s); a.discs.Add((e.C, 30));
            a.run = Waves(waves, .35f, k => RingShot(e.C, n, spd, k * 180f / n));
            return a;
        }

        /// Leap onto the player's spot; landing shakes the room and sends two floor shockwaves.
        static Act Slam(Enemy e, B s)
        {
            var a = New(s); float tx = X(G.PC.x), vx = 0; bool up = false; a.punish = .6f;
            a.discs.Add((new Vector2(tx, floorY), 34)); a.lines.Add((new Vector2(tx - 44, floorY + 1), new Vector2(tx + 44, floorY + 1)));
            a.run = t =>
            {
                if (!up) { up = true; e.b.v.y = 430; vx = (tx - e.b.p.x) / .88f; e.face = vx >= 0 ? 1 : -1; }
                if (t < .1f || !e.b.ground) { e.b.v.x = vx; if (t > .1f) Touch(e, 2); return t > 2.5f; }
                e.b.v.x = 0; Cam.Shake(6); Fx.Burst(e.b.p, EMBER, 18, 160, .5f, 3);
                if (Mathf.Abs(G.PC.x - e.b.p.x) < 44 && G.P.b.p.y < floorY + 20) Player.Hurt(2, e.b.p);
                foreach (int d in new[] { -1, 1 }) Shoot(new Vector2(e.b.p.x + d * 24, floorY + 6), new Vector2(d * 130, 0), 1, 4);
                return true;
            };
            return a;
        }

        /// Ground charge across the arena (slams into the wall) or a dash that stops past the player (toPlayer). Jump over it or dash through.
        static Act Charge(Enemy e, B s, float spd, bool toPlayer = false, bool fire = false)
        {
            var a = New(s); int dir = e.ToPlayer; e.face = dir; a.punish = toPlayer ? 0 : .8f; // a wall slam leaves it reeling
            float stop = toPlayer ? X(G.PC.x + dir * 60) : dir > 0 ? R - e.b.w / 2 - 1 : L + e.b.w / 2 + 1;
            for (int k = 0; k < 2; k++) { float y = e.b.p.y + 4 + k * (e.b.h - 8); a.lines.Add((new Vector2(e.b.p.x, y), new Vector2(stop, y))); }
            a.run = t =>
            {
                e.b.v.x = dir * spd; e.face = dir; Touch(e, 2);
                if (fire) Fx.Spark(e.b.p + new Vector2(-dir * 16, G.Range(2, 24)), new Vector2(-dir * G.Range(20, 70), G.Range(10, 50)), G.Chance(.5f) ? EMBER : GOLD, .45f, 2);
                bool end = (dir > 0 ? e.b.p.x >= stop : e.b.p.x <= stop) || (t > .1f && (e.b.wallL || e.b.wallR)) || t > 3;
                if (!end) return false;
                e.b.v.x = 0; if (!toPlayer) { Cam.Shake(6); Fx.Burst(e.C + new Vector2(dir * 18, 0), EMBER, 14, 140); }
                return true;
            };
            return a;
        }

        /// Bael's man head: vanish, reappear beside the player (marked by a disc) and burst a ring.
        // shortcut: the boss stays hittable while invisible; hiding the hitbox would need a Core hook
        static Act Vanish(Enemy e, B s)
        {
            var a = New(s); a.discs.Add((e.C, 28)); bool gone = false;
            a.run = t =>
            {
                if (!gone)
                {
                    gone = true; s.hidden = true; Fx.Burst(e.C, VIOLET, 14, 90);
                    float nx = X(G.PC.x + (G.Chance(.5f) ? -1 : 1) * 90); e.b.p.x = nx;
                    a.discs.Clear(); a.lines.Clear(); a.discs.Add((new Vector2(nx, floorY + 20), 28)); a.warnRun = true;
                }
                if (t < .7f) return false;
                s.hidden = false; a.warnRun = false; e.face = e.ToPlayer;
                Fx.Burst(e.C, VIOLET, 14, 90); RingShot(e.C, 12, 90, G.Range(0, 30));
                return true;
            };
            return a;
        }

        /// Paimon's trumpet: sound waves rolling along the floor both ways; jump each one.
        static Act Trumpet(Enemy e, B s, int n, float spd)
        {
            var a = New(s); float y = floorY + 6;
            a.lines.Add((new Vector2(L, y), new Vector2(R, y)));
            a.run = Waves(n, .6f, _ =>
            {
                Fx.Burst(Mouth(e), GOLD, 6, 70);
                foreach (int d in new[] { -1, 1 }) Shoot(new Vector2(e.b.p.x + d * 20, y), new Vector2(d * spd, 0), 1, 5);
            });
            return a;
        }

        static Act Summon(Enemy e, B s, params string[] kinds)
        {
            var a = New(s); var pts = new List<Vector2>();
            for (int i = 0; i < kinds.Length; i++)
            {
                float x = X(e.b.p.x + (i % 2 == 0 ? -1 : 1) * (56 + 24 * (i / 2)));
                pts.Add(new Vector2(x, kinds[i] == "bat" ? floorY + 60 : floorY)); a.discs.Add((pts[i] + Vector2.up * 8, 12));
            }
            a.run = Once(.4f, () =>
            {
                minions.RemoveAll(q => q.dead);
                for (int i = 0; i < kinds.Length && minions.Count < 4; i++) { minions.Add(Enemies.Spawn(kinds[i], pts[i])); Fx.Burst(pts[i] + Vector2.up * 8, VIOLET, 10, 80); }
            });
            return a;
        }

        /// Astaroth's poison breath: lobbed globs that settle on the floor as clouds for a few seconds, with gaps between.
        static Act Clouds(Enemy e, B s, int n)
        {
            var a = New(s); var xs = new float[n]; float fy = floorY + 8;
            for (int i = 0; i < n; i++) { xs[i] = X(G.PC.x + V.Mid(i, n) * 72 + G.Range(-10, 10)); a.discs.Add((new Vector2(xs[i], fy), 14)); }
            a.run = Once(.5f, () =>
            {
                var o = Mouth(e);
                foreach (var x in xs)
                {   // ballistic: lands at (x, fy) after 0.6 s with grav 400
                    var b = Shoot(o, new Vector2((x - o.x) / .6f, (fy - o.y + 72) / .6f), 1, 5);
                    b.grav = 400; b.ghost = true; b.life = 5; b.sheet = null; b.col = POISON;
                    b.onTick = q => { if (q.grav > 0 && q.v.y < 0 && q.p.y <= fy) { q.p.y = fy; q.v = Vector2.zero; q.grav = 0; q.r = 11; } };
                }
            });
            return a;
        }

        /// Amon's fire breath: a short-range cone, mostly horizontal.
        static Act Breath(Enemy e, B s, float dur, float spd)
        {
            var a = New(s); var fwd = new Vector2(e.face, 0);
            var d = V.Rot(fwd, Mathf.Clamp(Vector2.SignedAngle(fwd, G.PC - Mouth(e)), -35, 35));
            a.lines.Add((Mouth(e), Mouth(e) + V.Rot(d, 16) * 130)); a.lines.Add((Mouth(e), Mouth(e) + V.Rot(d, -16) * 130));
            float next = 0;
            a.run = t =>
            {
                while (next <= t) { next += .04f; Shoot(Mouth(e), V.Rot(d, G.Range(-16, 16)) * spd * G.Range(.85f, 1.1f), 1, 4).life = 130f / spd; }
                return t >= dur;
            };
            return a;
        }

        /// Stolas: a pentagram of stars is drawn above the player, hangs, then bursts outward.
        static Act Stars(Enemy e, B s)
        {
            var a = New(s); const float rad = 52;
            var c = new Vector2(X(G.PC.x), Mathf.Min(G.PC.y + 80, top - rad - 8));
            var v = new Vector2[5];
            for (int i = 0; i < 5; i++) v[i] = c + rad * new Vector2(Mathf.Sin(i * 72 * Mathf.Deg2Rad), Mathf.Cos(i * 72 * Mathf.Deg2Rad));
            var pts = new List<Vector2>();
            for (int j = 0; j < 5; j++) { Vector2 p0 = v[j * 2 % 5], p1 = v[(j + 1) * 2 % 5]; a.lines.Add((p0, p1)); for (int u = 0; u < 3; u++) pts.Add(Vector2.Lerp(p0, p1, u / 3f)); }
            var shots = new List<Shot>(); int k = 0;
            a.run = t =>
            {
                while (k < pts.Count && t >= k * .04f) { var b = Shoot(pts[k++], Vector2.zero, 1, 4); b.life = 4; shots.Add(b); }
                if (t < .9f) return false;
                foreach (var b in shots) if (!b.dead) b.v = (b.p - c).normalized * 85;
                return true;
            };
            return a;
        }

        /// Falling stars / arrow rain in marked lanes 44 px apart (36 px safe gaps).
        static Act Rain(Enemy e, B s, float spd, float off = -1)
        {
            var a = New(s); var xs = new List<float>();
            for (float x = L + (off < 0 ? G.Range(10, 40) : off); x < R - 8; x += 44) { xs.Add(x); a.lines.Add((new Vector2(x, top), new Vector2(x, floorY))); a.discs.Add((new Vector2(x, floorY), 5)); }
            a.run = Once(.3f, () => { foreach (var x in xs) { var b = Shoot(new Vector2(x, top - 4), new Vector2(0, -spd), 1, 4); b.ghost = true; b.life = (top - 4 - floorY) / spd; } });
            return a;
        }

        /// Gremory: a heart of slow bullets that drifts at the player, homing a little.
        static Act Heart(Enemy e, B s, float spd)
        {
            var a = New(s); var c = Mouth(e) + new Vector2(e.face * 34, 14); var pts = new List<Vector2>();
            for (int i = 0; i < 16; i++)
            {
                float u = i / 16f * Mathf.PI * 2, sn = Mathf.Sin(u);
                pts.Add(c + 1.6f * new Vector2(16 * sn * sn * sn, 13 * Mathf.Cos(u) - 5 * Mathf.Cos(2 * u) - 2 * Mathf.Cos(3 * u) - Mathf.Cos(4 * u)));
            }
            for (int i = 0; i < 16; i++) a.lines.Add((pts[i], pts[(i + 1) % 16]));
            a.run = Once(.3f, () => { var d = (G.PC - c).normalized; foreach (var p in pts) { var b = Shoot(p, d * spd, 1, 4); b.homing = 18; b.life = 7; } });
            return a;
        }

        /// Gremory's signature: a dome of bullets settles around the player and closes on its middle; a marked gap (no bullets) lets them out, or dash through.
        static Act Cage(Enemy e, B s)
        {
            const int N = 18; const float RAD = 64;
            var a = New(s); var c = G.PC; int gap = 1 + G.PickNot(N / 2 - 3, -1); var pts = new List<Vector2>(); // the gap is always in the upper half
            bool Gap(int i) => (i - gap + N) % N < 3;
            void Lay()
            {
                pts.Clear(); a.lines.Clear();
                for (int i = 0; i < N; i++) { var p = c + V.Rot(Vector2.right, 360f * i / N) * RAD; if (p.y > floorY + 4 && !Gap(i)) pts.Add(p); }
                for (int i = 0; i < pts.Count; i++) { var q = pts[(i + 1) % pts.Count]; if ((q - pts[i]).magnitude < RAD * .5f) a.lines.Add((pts[i], q)); }
            }
            Lay(); a.prep = () => { if (e.st > .3f) { c = G.PC; Lay(); } }; // follows the player, then stays put
            var shots = new List<Shot>();
            a.run = t =>
            {
                if (shots.Count == 0) foreach (var p in pts) { var b = Shoot(p, Vector2.zero, 1, 4); b.ghost = true; b.life = 2.5f; shots.Add(b); }
                if (t < .45f) return false;
                foreach (var b in shots) if (!b.dead) b.v = (c - b.p).normalized * 80;
                return true;
            };
            return a;
        }

        /// Angel's signature: light pillars over the whole arena but for one gap a short run from the player.
        static Act PillarWall(Enemy e, B s)
        {
            var a = New(s); int d = G.PC.x < (L + R) / 2 ? 1 : -1; if (G.Chance(.35f)) d = -d;
            float gx = X(G.PC.x + d * G.Range(50, 90));
            for (float x = L + 16; x < R - 8; x += 40)
                if (Mathf.Abs(x - gx) > 34) beams.Add(new Beam { a = new Vector2(x, top), b = new Vector2(x, floorY), w = 22, warn = s.tele + .15f, live = .35f, col = HOLY });
            a.run = t => t >= .5f;
            return a;
        }

        /// Asmodeus' lance: n thrusts at the player's height, each with its own warning line.
        static Act Lance(Enemy e, B s, int n)
        {
            var a = New(s); int k = 1; Thrust(e, s.tele);
            a.run = t => { if (k < n && t >= (k - 1) * .6f) { k++; Thrust(e, .6f); } return t >= (n - 1) * .6f + .25f; };
            return a;
        }
        static void Thrust(Enemy e, float warn)
        {
            int d = e.ToPlayer; e.face = d;
            var o = new Vector2(e.b.p.x + d * 16, Mathf.Max(G.PC.y, floorY + 10));
            beams.Add(new Beam { a = o, b = o + Vector2.right * d * 200, w = 10, warn = warn, live = .2f, col = EMBER });
        }

        /// Angel: light pillars from above with ground markers; one on the player, the rest 56+ px apart.
        static Act Pillars(Enemy e, B s, int n)
        {
            var a = New(s); var xs = new List<float> { X(G.PC.x) };
            for (int tries = 0; xs.Count < n && tries < 40; tries++) { float x = G.Range(L + 16, R - 16); if (xs.TrueForAll(o => Mathf.Abs(o - x) > 56)) xs.Add(x); }
            foreach (var x in xs) beams.Add(new Beam { a = new Vector2(x, top), b = new Vector2(x, floorY), w = 22, warn = s.tele, live = .35f, col = HOLY });
            a.run = t => t >= .35f;
            return a;
        }

        /// Angel: moves to the far side at the player's height, then slashes across the whole arena. Dash through it.
        static Act DashSlash(Enemy e, B s)
        {
            var a = New(s); float y = Mathf.Clamp(G.PC.y - e.b.h / 2, floorY, top - e.b.h); a.punish = .5f;
            int dir = G.PC.x >= (L + R) / 2 ? 1 : -1;
            float sx = dir > 0 ? L + 30 : R - 30, ex = dir > 0 ? R - 30 : L + 30, ly = y + e.b.h / 2;
            a.lines.Add((new Vector2(L, ly), new Vector2(R, ly)));
            a.prep = () => { e.face = dir; e.b.v = Vector2.ClampMagnitude((new Vector2(sx, y) - e.b.p) * 8, 700); };
            a.run = t =>
            {
                e.face = dir; e.b.p.y = y; e.b.v = new Vector2(dir * 520, 0);
                var r = e.R; r.xMin -= 10; r.xMax += 10; Player.HurtIn(r, 2, e.C);
                Fx.Spark(e.C + new Vector2(0, G.Range(-20, 20)), new Vector2(-dir * 40, G.Range(-20, 20)), HOLY, .3f, 2);
                bool end = dir > 0 ? e.b.p.x >= ex : e.b.p.x <= ex;
                if (end) e.b.v = Vector2.zero;
                return end || t > 1.5f;
            };
            return a;
        }
    }
}
