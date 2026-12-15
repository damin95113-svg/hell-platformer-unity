// Furfur, the boss of floor 1: a fat winged devil that hovers low with a trident. Two attacks, made from the supplied drawings:
//   thunder: draws the trident back over its head and slams it down; a straight bolt falls through the whole screen where the player stood
//     and a shock runs along the floor both ways from where it lands.
//   hex: holds the trident up; a summoning circle forms behind it (Shaders/Dissolve) and sends out bullets that follow the player.
// Phase 2: three bolts, more bullets, and a storm (the combined pattern) of bolts marching across the arena.
// Death: jolts, drops the trident, tips over on its back and burns away; only then the fight is over and the reward appears.
// Sheets (112x104, facing right, LIFT empty px under the hooves): boss_furfur_fly x6, _strike x6, _cast x6, _swing x2 (the sweep of the trident), _death x6 and furfur_trident.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Hell
{
    public static partial class Bosses
    {
        const string FURFUR = "furfur";
        const float HOVER = 22, LIFT = 14, KEEP_AWAY = 95, FLY_SPEED = 70, FLAP_FPS = 9, BLEND = .10f;
        const float THUNDER_TELE = .95f, THUNDER_LOCK = .34f, BOLT_HALF = 11, BOLT_HURTS = .16f, BOLT_LIFE = .34f, BOLT_DROP = .07f, SETTLE = .30f;
        const float SHOCK_SPEED = 150, SHOCK_FAR = 460, SHOCK_NEAR = 44;
        const float DIE_JOLT = .55f, DIE_DROP = .30f, DIE_POP = 130, DIE_GRAVITY = 620, DIE_LIE = .50f, DIE_BURN = 1.15f;
        const float HEX_TELE = .80f, HEX_RAISE = .18f, HEX_GAP = .18f, HEX_GATHER = .40f, HEX_SPEED = 112, HEX_TURN = 85, HEX_FOLLOW = 2.6f, CIRCLE_IN = .70f, CIRCLE_OUT = .45f, CIRCLE_R = 55;
        static readonly int[] HELD = { 4, 3, 2, 3 }; // wings up, half, down, half while the trident is held up

        /// What is on screen now and what it is blending out of, so no pose ever snaps.
        class FurPose { public string sheet = "fly", old; public int frame, oldFrame, swing = -1; public float blend, span = BLEND, lean, dip, squash = 1; }
        class Bolt { public float x, warn, age, shock; public bool hit; } // shock = how far the floor shock runs
        class Circle { public float age, gone = -1; public Vector2 at; public float K => gone >= 0 ? 1 - (age - gone) / CIRCLE_OUT : Mathf.SmoothStep(0, 1, age / CIRCLE_IN); }
        static readonly List<Bolt> bolts = new(); static Circle circle;

        internal static string FurFrame(Enemy e) { var p = ((B)e.data).pose; return p.sheet + p.frame; }
        internal static bool FurBlending(Enemy e) => ((B)e.data).pose.blend > 0;
        internal static int BoltsFalling => bolts.FindAll(b => b.warn <= 0).Count;
        internal static int BoltsWarned => bolts.FindAll(b => b.warn > 0).Count;
        internal static float CircleK => circle == null ? 0 : Mathf.Clamp01(circle.K);
        /// QA: start attack i (0 thunder, 1 hex, 2 storm) on the next tick.
        internal static void Force(Enemy e, int i) { var s = (B)e.data; e.state = 0; e.st = 0; s.force = i; s.rage = s.daze = 0; s.sigNext = false; FurClear(); }

        static void FurClear() { bolts.Clear(); circle = null; hazards.Clear(); } // also every boss's arena twist

        // ---------- moving ----------
        /// Glides along low over the floor, keeping some distance from the player.
        static void FurIdle(Enemy e)
        {
            var to = new Vector2(X(G.PC.x - e.face * KEEP_AWAY), floorY + HOVER);
            e.b.v = Vector2.Lerp(e.b.v, Vector2.ClampMagnitude((to - e.b.p) * 1.6f, FLY_SPEED), 1 - Mathf.Exp(-4 * G.DT));
        }

        // ---------- attacks ----------
        /// n bolts; march = they walk from the boss toward the player's side, otherwise they fall around the player.
        static Act Thunder(Enemy e, B s, int n, float gap, bool march = false)
        {
            var a = new Act { tele = Mathf.Max(.8f, THUNDER_TELE - (s.p2 ? .12f : 0)), kind = 1, hold = .42f + (n - 1) * gap, punish = march ? .7f : 0 }; // the storm spends it
            var mine = new List<Bolt>(); int dir = e.face; float from = e.b.p.x, aim = G.PC.x;
            float At(int i) => march ? from + dir * (34 + i * 46) : aim + (i == 0 ? 0 : (i % 2 == 1 ? 1 : -1) * 52 * ((i + 1) / 2));
            for (int i = 0; i < n; i++)
            {
                float x = At(i); if (march && (x < L + 8 || x > R - 8)) break;
                mine.Add(new Bolt { x = Mathf.Clamp(x, L + 8, R - 8), warn = a.tele + .04f + i * gap, shock = i == 0 && !march ? SHOCK_FAR : SHOCK_NEAR });
            }
            bolts.AddRange(mine);
            a.prep = () =>
            {
                if (march || e.st < THUNDER_LOCK) return; // the marks follow the player, then stay put
                aim = G.PC.x; for (int i = 0; i < mine.Count; i++) mine[i].x = Mathf.Clamp(At(i), L + 8, R - 8);
            };
            bool slam = false;
            a.run = t =>
            {
                if (!slam) { slam = true; Cam.Shake(5); Fx.Burst(e.b.p + new Vector2(e.face * 34, -6), EMBER, 10, 120, .3f); }
                if (t < .12f) Player.HurtIn(new Rect(e.b.p.x + (e.face > 0 ? 6 : -50), e.b.p.y - 16, 44, 50), 1, e.C);
                return t >= a.hold + SETTLE;
            };
            return a;
        }

        /// Phase-2 signature: bolts in every lane 46 px apart, the even lanes first, the odd ones .55 s later; stand on an odd lane, then step over.
        static Act ThunderGrid(Enemy e, B s)
        {
            var a = new Act { tele = THUNDER_TELE, kind = 1, hold = .42f + .55f, punish = .8f };
            float off = L + 14 + G.Range(0, 30); int i = 0;
            for (float x = off; x < R - 8; x += 46, i++) bolts.Add(new Bolt { x = x, warn = a.tele + .04f + (i % 2) * .55f });
            bool slam = false;
            a.run = t =>
            {
                if (!slam) { slam = true; Cam.Shake(5); Fx.Burst(e.b.p + new Vector2(e.face * 34, -6), EMBER, 10, 120, .3f); }
                return t >= a.hold + SETTLE;
            };
            return a;
        }

        /// Two sparks running apart along the floor; jump over them.
        static void Shock(float x, float reach)
        {
            foreach (int d in new[] { -1, 1 })
            {
                var b = Shoot(new Vector2(x + d * 12, floorY + 11), new Vector2(d * SHOCK_SPEED, 0), 1, 7);
                b.sheet = "shot_shock"; b.col = Color.white; b.fps = 14; b.rot = false; b.flip = d < 0; b.ghost = true; b.life = reach / SHOCK_SPEED;
                b.onTick = q => { if (q.p.x < L + 8 || q.p.x > R - 8) q.life = q.age; q.col = Color.white.A(Mathf.Clamp01((q.life - q.age) / .12f)); };
            }
        }

        static Act Hex(Enemy e, B s, int n)
        {
            var a = new Act { tele = HEX_TELE, kind = 2, hold = (n - 1) * HEX_GAP + HEX_GATHER + .15f }; Circle mine = null; int k = 0;
            a.prep = () => { if (mine == null && a.tele - e.st >= HEX_RAISE) circle = mine = new Circle { at = CircleAt(e) }; };
            a.run = t =>
            {
                while (k < n && t >= k * HEX_GAP) Orb(mine, 90 - e.face * 360f * k++ / n);
                if (t >= a.hold && mine.gone < 0) mine.gone = mine.age;
                return t >= a.hold + SETTLE;
            };
            return a;
        }
        static Vector2 CircleAt(Enemy e) => e.b.p + new Vector2(0, 100); // the eye looks over the points of the trident

        /// Gathers on the rim of the circle, then flies at the player and keeps turning after them for a while.
        static void Orb(Circle from, float angle)
        {
            var off = V.Rot(Vector2.right, angle) * CIRCLE_R; Vector2 Rim() => new(Mathf.Clamp(from.at.x + off.x, L + 8, R - 8), from.at.y + off.y);
            var b = Shoot(Rim(), Vector2.zero, 1, 4); b.sheet = "shot_hex_gather"; b.col = Color.white; b.rot = false; b.ghost = true; b.life = 5; b.scale = .2f;
            b.onTick = q =>
            {
                if (q.age < HEX_GATHER) { q.p = Rim(); q.scale = Mathf.Lerp(.2f, 1, q.age / HEX_GATHER); return; }
                if (q.homing == 0 && q.v == Vector2.zero)
                {
                    q.v = (G.PC - q.p).normalized * HEX_SPEED; q.homing = HEX_TURN; q.sheet = "shot_hex"; q.rot = true; q.ghost = false; q.scale = 1;
                    Fx.Burst(q.p, EMBER, 4, 60, .2f);
                }
                if (q.age > HEX_GATHER + HEX_FOLLOW) q.homing = 0;
            };
        }

        static void TickFurfur(Enemy e, B s)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                if (i >= bolts.Count) continue; // a hurt that kills Furfur clears bolts mid-loop
                var b = bolts[i];
                if (b.warn > 0) { b.warn -= G.DT; if (b.warn <= 0) { Cam.Shake(4); if (b.shock > 0) Shock(b.x, b.shock); } continue; }
                if (!b.hit && b.age < BOLT_HURTS && Phys.CircleRect(new Vector2(b.x, Mathf.Max(G.PC.y, floorY)), BOLT_HALF, G.P.b.R)) b.hit = Player.Hurt(2, new Vector2(b.x, G.PC.y));
                b.age += G.DT; if (b.age >= BOLT_LIFE && i < bolts.Count) bolts.RemoveAt(i);
            }
            if (circle != null)
            {
                circle.age += G.DT; circle.at = Vector2.Lerp(circle.at, CircleAt(e), 1 - Mathf.Exp(-10 * G.DT));
                if (circle.K > 0 && circle.K < .95f && G.Chance(.6f)) Fx.Spark(circle.at + V.Rot(Vector2.right, G.Range(0, 360)) * G.Range(20, 52), new Vector2(0, G.Range(15, 50)), G.Chance(.5f) ? EMBER : GOLD, .4f, 1, 0);
                if (circle.gone >= 0 && circle.K <= 0) circle = null;
            }
            AnimateFurfur(e, s);
        }

        // ---------- poses ----------
        static void AnimateFurfur(Enemy e, B s)
        {
            var p = s.pose; string sheet = "fly"; int frame = 0, swing = -1; float lean = -e.face * e.b.v.x * .04f, dip = 0, squash = 1, ease = 10, span = BLEND;
            bool loop = false;
            if (s.act != null && e.state == 1)
            {
                float at = s.act.tele - e.st, w = Enemies.WindupWeight(at / s.act.tele);
                if (s.act.kind == 1)
                {   // lower it, lift it, draw it back over the head; the last moment swings it over
                    if (at < .13f) (sheet, frame) = ("cast", 1); else if (at < .29f) (sheet, frame) = ("cast", 2);
                    else if (e.st > .08f) { (sheet, frame) = ("strike", 1); span = .12f; } else { (sheet, frame) = ("strike", 2); swing = 0; span = .04f; }
                    lean = e.st > .08f ? 4 * w : -3; dip = at < .13f ? -3 : 8 * w; squash = at < .13f ? .97f : 1 + .04f * w;
                }
                else if (at < HEX_RAISE) { (sheet, frame) = ("cast", 1); dip = -4; squash = .96f; }
                else { Held(at - HEX_RAISE); dip = 7 * w; squash = 1.03f; }
            }
            else if (s.act != null && e.state == 2)
            {
                float t = e.f[0], after = t - s.act.hold;
                if (after >= .15f) { (sheet, frame) = ("cast", 5); span = .13f; }
                else if (after >= 0) { (sheet, frame) = ("cast", 1); span = .12f; dip = -2; }
                else if (s.act.kind == 2) { Held(t + s.act.tele - HEX_RAISE); dip = 7; }
                else if (t < .10f) { (sheet, frame) = ("strike", 3); swing = t < .06f ? 1 : -1; span = .04f; lean = -5; dip = -9; squash = .95f; ease = 40; }
                else { (sheet, frame) = ("strike", 4); span = .07f; lean = -2; dip = -7; squash = t < .2f ? .95f : 1; }
            }
            if (sheet == "fly") { frame = Draw.Anim("boss_furfur_fly", FLAP_FPS, e.t); loop = p.sheet == "fly"; }
            void Held(float t) { sheet = "cast"; frame = HELD[(int)(t * 7) % 4]; loop = p.sheet == "cast" && p.frame is 2 or 3 or 4; }
            if (sheet != p.sheet || frame != p.frame)
            {
                if (!loop) { p.old = p.sheet; p.oldFrame = p.frame; p.blend = p.span = span; } // wing beats stay crisp, every change of pose melts into the next
                p.sheet = sheet; p.frame = frame;
            }
            p.swing = swing; p.blend = Mathf.Max(0, p.blend - G.DT); float k = 1 - Mathf.Exp(-ease * G.DT);
            p.lean = Mathf.Lerp(p.lean, lean, k); p.dip = Mathf.Lerp(p.dip, dip, k); p.squash = Mathf.Lerp(p.squash, squash, k);
        }

        static void ShowFurfur(Enemy e, B s)
        {
            var p = s.pose; bool left = e.face < 0; const string N = "boss_furfur_";
            if (circle != null) Draw.Dissolve("fx_circle", Draw.Anim("fx_circle", 11, circle.age), circle.at, 18, Mathf.Clamp01(circle.K));
            float beat = e.t * FLAP_FPS / 6 * Mathf.PI * 2; // rises on each wing beat, drifts slowly in between
            var at = e.b.p + new Vector2(0, p.dip - LIFT + Mathf.Sin(beat - 1.2f) * 2 + Mathf.Sin(e.t * 1.7f) * 3);
            float hit = Mathf.Clamp01(e.flash / .1f), sy = p.squash * (1 - .03f * hit), sx = 2 - p.squash + .03f * hit, rot = e.face * p.lean; bool white = e.flash > .065f;
            int frame = p.sheet == "fly" ? Draw.Anim(N + "fly", FLAP_FPS, e.t) : p.frame; // the entrance draws without ticking
            Draw.Sprite(N + p.sheet, frame, at, left, 20, Color.white, rot, sx, white, sy);
            if (p.blend > 0 && p.old != null && !white) Draw.Sprite(N + p.old, p.oldFrame, at, left, 21, Color.white.A(p.blend / p.span * .85f), rot, sx, false, sy);
            if (p.swing >= 0) Draw.Sprite(N + "swing", p.swing, at, left, 22, Color.white.A(.9f), rot, sx, false, sy);
            float sky = G.room.PxH;
            foreach (var b in bolts)
            {
                if (b.warn > 0)
                {
                    float near = 1 - Mathf.Clamp01(b.warn / THUNDER_TELE), half = Mathf.Lerp(BOLT_HALF + 5, BOLT_HALF, near), k = .10f + .16f * near + .05f * Mathf.Sin(G.time * 30);
                    Draw.Rect(new Rect(b.x - half, floorY, half * 2, sky - floorY), WARN.A(k), 15);
                    Draw.Line(new Vector2(b.x - half, floorY), new Vector2(b.x - half, sky), 1, WARN.A(k + .25f), 15); Draw.Line(new Vector2(b.x + half, floorY), new Vector2(b.x + half, sky), 1, WARN.A(k + .25f), 15);
                    if (b.warn < BOLT_DROP) Column(b.x, 0, Mathf.Lerp(floorY, sky, b.warn / BOLT_DROP), sky);
                    continue;
                }
                float u = b.age / BOLT_LIFE, thin = Mathf.Clamp01((b.age - BOLT_HURTS) / (BOLT_LIFE - BOLT_HURTS));
                Column(b.x, 1 + (int)(b.age / .04f) % 2, floorY, sky, 1 - thin * thin); // goes out by closing in from both sides Draw.Sprite("fx_bolt_hit", Mathf.Min(5, (int)(u * 6)), new Vector2(b.x, floorY), false, 46);
            }
        }
        /// A straight column of lightning, hanging from the top so the part that has not fallen yet is simply missing.
        static void Column(float x, int frame, float bottom, float sky, float width = 1) { for (float y = floorY; y < sky; y += 64) if (y + 48 >= bottom) Draw.Sprite("fx_bolt", frame, new Vector2(x, y), false, 45, null, 0, width, false, 1); }

        // ---------- death ----------
        class Corpse
        {
            public float t, fly = -1, lie = -1, stuck = -1, span, rot, blend = BLEND, squash = 1; public Vector2 p, v, tp, tv; public int face, frame, oldFrame; public string old;
            public float Left => lie < 0 ? 1 : 1 - Mathf.Clamp01((lie - DIE_LIE) / DIE_BURN);
        }
        static Corpse corpse;
        internal static int DeathFrame => corpse?.frame ?? -1;
        internal static float DeathLeft => corpse?.Left ?? 0;

        static void FurDie(Enemy e, B s)
        {
            var c = corpse = new Corpse { face = e.face, p = e.b.p + new Vector2(0, s.pose.dip), old = "boss_furfur_" + s.pose.sheet, oldFrame = s.pose.frame };
            c.tp = c.p + new Vector2(c.face * 34, 38);
            Shots.Clear(true); bolts.Clear(); hazards.Clear(); if (circle != null && circle.gone < 0) circle.gone = circle.age; // the circle still dissolves
            Fx.Burst(e.C, HOLY, 16, 170, .4f, 2); Cam.Shake(5);
        }

        /// One tick of what outlives a boss, called by the core after the enemies.
        public static void After()
        {
            TickFall();
            var c = corpse; if (c == null) return; float dt = G.DT; c.t += dt; c.blend = Mathf.Max(0, c.blend - dt);
            if (circle != null && (circle.age += dt) > 0 && circle.K <= 0) circle = null;
            void Pose(int f) { if (f == c.frame) return; c.old = "boss_furfur_death"; c.oldFrame = c.frame; c.frame = f; c.blend = BLEND; }
            var belly = c.p + new Vector2(0, 26);

            // the trident slips away, turns over once and sticks in the floor
            if (c.t < DIE_DROP) c.tp = c.p + new Vector2(c.face * 34, 38);
            else if (c.stuck < 0)
            {
                const float REST = 40; // height of its middle once it stands on its points
                if (c.span == 0) { c.tv = new Vector2(c.face * 34, 150); c.span = (c.tv.y + Mathf.Sqrt(c.tv.y * c.tv.y + 2 * DIE_GRAVITY * Mathf.Max(0, c.tp.y - floorY - REST))) / DIE_GRAVITY; }
                c.tv.y -= DIE_GRAVITY * dt; c.tp += c.tv * dt; c.tp.x = Mathf.Clamp(c.tp.x, L + 12, R - 12);
                c.rot = -c.face * 190 * Mathf.Clamp01((c.t - DIE_DROP) / c.span);
                if (c.t - DIE_DROP >= c.span) { c.stuck = 0; c.tp.y = floorY + REST; Cam.Shake(2); Fx.Burst(new Vector2(c.tp.x, floorY + 2), EMBER, 8, 90, .3f); }
            }
            else { c.stuck += dt; c.rot = -c.face * 190 + Mathf.Sin(c.stuck * 38) * 7 * Mathf.Exp(-5 * c.stuck); }

            if (c.t < DIE_JOLT)
            {   // its own lightning runs through it
                Pose(c.t < .26f ? 0 : 1); c.p.y += 14 * dt;
                if (G.Chance(.7f)) Fx.Spark(belly + new Vector2(G.Range(-26, 26), G.Range(-20, 26)), V.Dir(G.Range(0f, 6.283f)) * G.Range(30, 110), G.Chance(.5f) ? Color.white : new Color(.62f, .42f, 1), .25f, 2);
            }
            else if (c.lie < 0)
            {
                if (c.fly < 0) { c.fly = 0; c.v = new Vector2(-c.face * 48, DIE_POP); }
                c.fly += dt; c.v.y -= DIE_GRAVITY * dt; c.p += c.v * dt; c.p.x = X(c.p.x); Pose(c.v.y > -20 ? 2 : 3);
                if (c.p.y > floorY || c.v.y > 0) return;
                c.p.y = floorY; c.lie = 0; Pose(4); c.squash = .74f; Cam.Shake(6);
                for (int i = 0; i < 22; i++) Fx.Spark(new Vector2(c.p.x + G.Range(-30, 30), floorY + 2), new Vector2(G.Range(-120, 120), G.Range(15, 80)), G.Chance(.6f) ? new Color(.45f, .3f, .3f) : EMBER, .45f, 2, 200);
            }
            else
            {
                c.lie += dt; c.squash = Mathf.Lerp(c.squash, 1, 1 - Mathf.Exp(-14 * dt)); if (c.lie > .14f) Pose(5);
                if (c.Left < 1 && G.Chance(.85f)) Fx.Spark(c.p + new Vector2(G.Range(-36, 36), G.Range(4, 40)), new Vector2(G.Range(-12, 12), G.Range(25, 75)), G.Chance(.5f) ? EMBER : GOLD, .6f, G.Chance(.3f) ? 2 : 1, 0);
                if (c.Left > 0) return;
                corpse = null; done = true; Props.SpawnChoice(new Vector2(c.p.x, floorY), L, R); NoHit(new Vector2(Side(c.p.x), floorY), true);
                Fx.Burst(belly, GOLD, 30, 200, .8f, 2); Fx.Burst(belly, EMBER, 18, 130, .6f, 2); Cam.Shake(3);
            }
        }

        public static void DrawAfter()
        {
            DrawFall();
            var c = corpse; if (c == null) return;
            if (circle != null) Draw.Dissolve("fx_circle", Draw.Anim("fx_circle", 11, circle.age), circle.at, 18, Mathf.Clamp01(circle.K));
            bool jolt = c.t < DIE_JOLT, white = jolt && c.t % .15f < .045f; float left = c.Left;
            var at = c.p + new Vector2(jolt ? Mathf.Sin(c.t * 75) * 2.4f * (1 - c.t / DIE_JOLT * .5f) : 0, -LIFT * c.squash);
            if (left < 1) { Draw.Burn("boss_furfur_death", c.frame, at, c.face < 0, 20, left); Draw.Burn("furfur_trident", 0, c.tp, c.face < 0, 19, left, c.rot); return; }
            Draw.Sprite("furfur_trident", 0, c.tp, c.face < 0, 19, Color.white, c.rot);
            Draw.Sprite("boss_furfur_death", c.frame, at, c.face < 0, 20, Color.white, 0, 2 - c.squash, white, c.squash);
            if (c.blend > 0 && c.old != null && !white) Draw.Sprite(c.old, c.oldFrame, at, c.face < 0, 21, Color.white.A(c.blend / BLEND * .85f));
        }
    }
}
