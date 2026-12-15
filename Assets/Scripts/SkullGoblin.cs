// SkullGoblin: the skull goblin, an elite of the elite rooms, in two phases.
// Phase 1: small and fast (runs like the small imp, about 118 px/s), it never gives up the chase and, once close, raises both
// claws over its skull and slams them down in front of it.
// At half health it stops, takes no damage and evolves (6 frames) into Meganar, the armoured troll: phase 2.
// Phase 2: a big slow walker that crouches, leaps at the player and slams down where they stood; the landing raises smoke.
// States: 0 move, 1 wind-up, 2 strike (phase 2: the leap), 3 recover, 4 evolving. f0 cooldown, f1 the strike has landed (2 = it hit),
// f2, f3 the troll's landing x and the floor it jumped from (a red mark on the floor follows the player while it crouches, then holds once it jumps).
// A slam that misses buries its fists: it stays down STUCK s longer, the window to punish it.
// Sheets (bottom-centre pivot; made by _art/skull_goblin/build.py and build_troll.py from the supplied drawings, colours as drawn):
// phase 1 (40x40, facing LEFT): goblin_idle x1, goblin_run x6, goblin_slam x4 = claws up, swing down, impact, rise.
// The troll stands 79 px tall (an 80x80 cell, every frame's lowest foot on the bottom row), read on the drawings' grid at about 1.5 drawn pixels per game pixel.
// evolve (64x77, facing RIGHT): goblin_evolve x6 = goblin, green muscle, ... armoured troll.
// phase 2 (facing RIGHT): troll_idle x1 (74x78), troll_walk x6 (72x77; played last to first, one frame per STEP px walked),
// troll_atk x6 (86x106, the leap frames are taller) = crouch, leap, fists up, dive, impact, stand.
using UnityEngine;
namespace Hell
{
    internal static class SkullGoblin
    {
        public const string Kind = "goblin";
        internal const float WIND = .45f, SWING = .07f, STRIKE = .26f, REST = .5f, REACH = 30, HEIGHT = 26;
        internal const float RUN = 118; // px/s on floor 1, as fast as the small imp
        const float ACCEL = 1400, LUNGE = 120, RUN_FPS = 14, BLEND = .08f;
        // evolution: at EVOLVE_AT of max hp; EVOLVE_FRAME s per frame, the last held to EVOLVE_TIME
        internal const float EVOLVE_AT = .5f, EVOLVE_FRAME = .22f, EVOLVE_TIME = 1.7f;
        // phase 2: walk speed, crouch, leap (up speed, longest throw), landing slam box, rest after
        internal const float WALK = 60, CROUCH = .55f, LEAP_UP = 400, LEAP_MAX = 300, LEAP_RANGE = 240, SLAM_W = 46, SLAM_H = 32, LAND_REST = .8f;
        internal const int SLAM_DMG = 3; // in half souls: one and a half souls
        const float STEP = 8, BIG_W = 32, BIG_H = 66; // STEP: px walked per walk frame, the planted foot's travel in the drawings
        static readonly Color DUST = new(.45f, .3f, .3f), SMOKE = new(.52f, .47f, .46f), SMOKE_DARK = new(.3f, .26f, .27f), WARN = new(1, .2f, .1f), GRIT = new(.45f, .6f, .4f);
        const float STUCK = .7f;
        static bool Missed(Enemy e) => Big(e) && e.state == 3 && e.f[1] == 1;

        /// A blow lands: green grit off the goblin, stone chips off the troll's armour.
        internal static void Hit(Enemy e) => Fx.Burst(e.C, Big(e) ? SMOKE_DARK : GRIT, 4, 70, .25f, 2);
        /// It falls: the troll comes down in a cloud, the goblin pops in green grit.
        internal static void Die(Enemy e)
        {
            Cam.Shake(Big(e) ? 5 : 3); Smoke(e.b.p, Big(e) ? 30 : 12, Big(e) ? 1.2f : .7f); Fx.Burst(e.C, GRIT, 16, 140, .5f, 3);
        }
        /// Where the leap will land from here: the same throw as in Troll, on flat ground.
        static float LandX(Enemy e) { float air = 2 * LEAP_UP / Phys.GRAV; return e.b.p.x + Mathf.Clamp((G.PC.x - e.b.p.x) / air, -LEAP_MAX, LEAP_MAX) * air; }

        class Pose { public string sheet = "goblin_idle", old; public int frame, oldFrame; public float blend, squash = 1, walked; public bool big; }
        static Pose Of(Enemy e) => (Pose)(e.data ??= new Pose());
        internal static string Frame(Enemy e) => Of(e).sheet + Of(e).frame;
        internal static bool Big(Enemy e) => Of(e).big;
        static float Spd => 1 + .04f * (G.floor - 1);

        /// Called by Enemy.Hurt before the damage lands: no damage while it evolves, and phase 1 never dies outright
        /// (a blow that would take it past half stops at half, so the evolution always plays). Returns the damage to apply.
        internal static float Damage(Enemy e, float dmg)
        {
            if (e.state == 4) return 0;
            if (!Big(e)) dmg = Mathf.Min(dmg, Mathf.Max(0, e.hp - e.maxHp * EVOLVE_AT));
            return dmg;
        }

        public static void Think(Enemy e, Vector2 d)
        {
            e.f[0] -= G.DT;
            if (e.state == 4) Evolve(e);
            else if (!Big(e) && e.hp <= e.maxHp * EVOLVE_AT + .01f) { Enemies.Go(e, 4); e.b.v = Vector2.zero; Cam.Shake(2); }
            else if (Big(e)) Troll(e, d);
            else Goblin(e, d);
            Animate(e);
        }

        static void Goblin(Enemy e, Vector2 d)
        {
            var b = e.b; float ax = Mathf.Abs(d.x);
            if (e.state == 0)
            {
                // straight at the player, jumping walls and gaps like the small imp; the speed ramps here so a start from rest is not read as a shove
                float was = b.v.x; Enemies.Chase(e, d, RUN * Spd);
                b.v.x = Mathf.MoveTowards(was, ax > REACH * .6f ? e.face * RUN * Spd : 0, ACCEL * G.DT);
                if (b.ground && e.f[0] <= 0 && ax < REACH + 8 && Mathf.Abs(d.y) < 30) { e.face = e.ToPlayer; e.f[1] = 0; Enemies.Go(e, 1); }
            }
            else if (e.state == 1) // claws up over the skull: the telegraph
            {
                Enemies.Steer(e, 0);
                if (e.st < WIND * .6f) e.face = e.ToPlayer;
                if (e.st >= WIND) { Enemies.Go(e, 2); b.v.x = e.face * LUNGE; }
            }
            else if (e.state == 2) // a short lunge and the claws come down in front
            {
                b.v.x = Mathf.MoveTowards(b.v.x, 0, 900 * G.DT);
                if (e.st >= SWING && e.f[1] == 0)
                {
                    e.f[1] = 1; Cam.Shake(2.5f);
                    Fx.Burst(new Vector2(b.p.x + e.face * (REACH - 6), b.p.y + 2), DUST, 12, 100);
                }
                if (e.st >= SWING * .5f && e.st < SWING + .1f && e.f[1] < 2 && Player.HurtIn(Box(e), 1, e.C)) e.f[1] = 2;
                if (e.st >= STRIKE) Enemies.Go(e, 3);
            }
            else Enemies.Recover(e, REST, .5f, .9f);
        }

        internal static Rect Box(Enemy e) => new(e.b.p.x + (e.face > 0 ? 0 : -REACH), e.b.p.y, REACH, HEIGHT);

        static void Evolve(Enemy e)
        {
            var b = e.b; Enemies.Steer(e, 0);
            int fr = Mathf.Min(5, (int)(e.st / EVOLVE_FRAME));
            if (G.Chance(.5f)) Fx.Spark(b.p + new Vector2(G.Range(-14, 14), G.Range(4, 20 + fr * 7)), new Vector2(G.Range(-20, 20), G.Range(20, 60)), G.Chance(.5f) ? SMOKE : new Color(.45f, .6f, .4f), .45f, 2, -40);
            if (fr >= 1 && !Big(e)) Grow(e); // the body is troll-sized from the second frame on
            if (e.st >= EVOLVE_TIME) { Enemies.Go(e, 0); e.f[0] = .6f; Cam.Shake(3); Smoke(b.p, 18); }
        }

        /// The troll's body: wider and taller, centred on the same feet, pushed off any wall it would now overlap.
        static void Grow(Enemy e)
        {
            var b = e.b; Of(e).big = true; b.w = BIG_W; b.h = BIG_H;
            for (int i = 0; i < 24; i++)
            {
                bool l = Solid(b.p + new Vector2(-BIG_W / 2, 8), BIG_H - 10), r = Solid(b.p + new Vector2(BIG_W / 2, 8), BIG_H - 10);
                if (l == r) break;
                b.p.x += l ? 1 : -1;
            }
            Cam.Shake(2); Smoke(b.p, 10);
        }
        static bool Solid(Vector2 p, float h) { for (float y = 0; y <= h; y += 6) if (G.room.Solid(p + Vector2.up * y)) return true; return false; }

        static void Troll(Enemy e, Vector2 d)
        {
            var b = e.b; float ax = Mathf.Abs(d.x);
            if (e.state == 0)
            {
                // plods at the player; steps up on ledges and over gaps like the others (Chase), never runs
                // the speed ramps here: Steer reads a jump from rest to WALK (over 60 px/s) as a shove and never gets there
                float was = b.v.x; Enemies.Chase(e, d, WALK * Spd);
                b.v.x = Mathf.MoveTowards(was, ax > 20 ? e.face * WALK * Spd : 0, 500 * G.DT);
                if (b.ground && e.f[0] <= 0 && ax < LEAP_RANGE && d.y < 90 && d.y > -60) { e.face = e.ToPlayer; e.f[1] = 0; Enemies.Go(e, 1); }
            }
            else if (e.state == 1) // crouches: the telegraph; then throws itself at where the player is now
            {
                Enemies.Steer(e, 0); e.face = e.ToPlayer;
                if (e.st >= CROUCH)
                {
                    Enemies.Go(e, 2); e.f[2] = LandX(e); e.f[3] = b.p.y;
                    float up = LEAP_UP, air = 2 * up / Phys.GRAV; // flat-ground flight time
                    b.v = new Vector2(Mathf.Clamp((G.PC.x - b.p.x) / air, -LEAP_MAX, LEAP_MAX), up); b.ground = false;
                    Smoke(b.p, 6, .6f);
                }
            }
            else if (e.state == 2) // in the air until it lands: the slam
            {
                if (e.st > .08f && b.ground)
                {
                    b.v.x = 0; e.f[1] = 1; Cam.Shake(5);
                    if (Player.HurtIn(SlamBox(e), SLAM_DMG, e.C)) e.f[1] = 2;
                    Smoke(b.p, 26);
                    Enemies.Go(e, 3);
                }
                else if (e.st > 2.5f) Enemies.Go(e, 3); // stuck on something: give up
            }
            else
            {
                if (Missed(e) && e.st < LAND_REST + STUCK && G.Chance(.3f)) Fx.Spark(b.p + new Vector2(e.face * 24 + G.Range(-6, 6), 2), new Vector2(G.Range(-30, 30), G.Range(30, 70)), DUST, .3f, 2, 300);
                Enemies.Recover(e, LAND_REST + (Missed(e) ? STUCK : 0), 1.1f, 1.7f);
            }
        }

        internal static Rect SlamBox(Enemy e) => new(e.b.p.x - SLAM_W, e.b.p.y, SLAM_W * 2, SLAM_H);

        /// The landing: a low cloud rolling out both ways, with dark puffs and grit thrown up.
        static void Smoke(Vector2 at, int n, float k = 1)
        {
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                Fx.Spark(at + new Vector2(side * G.Range(4, 20), G.Range(0, 6)), new Vector2(side * G.Range(50, 170) * k, G.Range(4, 40) * k), G.Chance(.3f) ? SMOKE_DARK : SMOKE, G.Range(.45f, .8f), G.Chance(.5f) ? 4 : 3, -30);
            }
            Fx.Burst(at + Vector2.up * 3, DUST, (int)(10 * k), 140 * k, .4f, 2);
        }

        static void Animate(Enemy e)
        {
            var p = Of(e); string sheet; int frame; float squash = 1; bool crisp = false;
            if (e.state == 4) { sheet = "goblin_evolve"; frame = Mathf.Min(5, (int)(e.st / EVOLVE_FRAME)); squash = 1 + .04f * Mathf.Sin(e.st * 40); crisp = true; }
            else if (p.big)
            {
                if (e.state == 0)
                {
                    // the feet stay planted: one frame per STEP px actually walked; the sheet's feet travel forward, so it plays backward
                    if (Mathf.Abs(e.b.v.x) > 8) { p.walked += Mathf.Abs(e.b.v.x) * G.DT; sheet = "troll_walk"; frame = 5 - (int)(p.walked / STEP) % 6; crisp = true; }
                    else { p.walked = 0; sheet = "troll_idle"; frame = 0; squash = 1 + .015f * Mathf.Sin(e.t * 3); }
                }
                else
                {
                    sheet = "troll_atk";
                    if (e.state == 1) { frame = 0; squash = 1 - .08f * Enemies.WindupWeight(e.st / CROUCH); }
                    else if (e.state == 2) { frame = e.b.v.y > 160 ? 1 : e.b.v.y > -60 ? 2 : 3; squash = 1.04f; }
                    else if (Missed(e) && e.st < .3f + STUCK) { frame = 4; squash = e.st < .1f ? .9f : 1 + .02f * Mathf.Sin(e.st * 30); } // tugging its fists out of the floor
                    else { frame = e.st < .3f ? 4 : 5; squash = e.st < .1f ? .9f : 1; }
                }
            }
            else if (e.state == 0)
            {
                if (Mathf.Abs(e.b.v.x) > 10 || !e.b.ground) { sheet = "goblin_run"; frame = Draw.Anim(sheet, RUN_FPS * Mathf.Max(.6f, Mathf.Abs(e.b.v.x) / RUN), e.t); crisp = true; }
                else { sheet = "goblin_idle"; frame = 0; squash = 1 + .03f * Mathf.Sin(e.t * 5); } // breathing
            }
            else
            {
                sheet = "goblin_slam";
                if (e.state == 1) { frame = 0; squash = 1 + .06f * Enemies.WindupWeight(e.st / WIND); }
                else if (e.state == 2) { frame = e.st < SWING ? 1 : 2; squash = e.st < SWING ? 1.03f : .9f; }
                else frame = e.st < REST * .55f ? 2 : 3;
            }
            if (sheet != p.sheet || frame != p.frame)
            {
                if (sheet != p.sheet || !crisp) { p.old = p.sheet; p.oldFrame = p.frame; p.blend = e.state == 2 ? BLEND * .5f : e.state == 4 ? BLEND * 1.5f : BLEND; } // walk and run steps stay crisp
                p.sheet = sheet; p.frame = frame;
            }
            p.blend = Mathf.Max(0, p.blend - G.DT);
            p.squash = Mathf.Lerp(p.squash, squash, 1 - Mathf.Exp(-30 * G.DT));
        }

        /// The phase 1 drawings face left, every later one faces right.
        static bool Flip(string sheet, int face) => sheet.StartsWith("goblin_") && sheet != "goblin_evolve" ? face > 0 : face < 0;

        public static void Show(Enemy e)
        {
            var p = Of(e);
            float seen = e.f[7] > 0 ? Mathf.Clamp01(1 - e.f[7] / .5f) : 1, hit = Mathf.Clamp01(e.flash / .1f);
            float sy = p.squash * (1 - .12f * hit), sx = (2 - p.squash) * (1 + .12f * hit);
            Draw.Sprite(p.sheet, p.frame, e.b.p, Flip(p.sheet, e.face), 20, Color.white.A(seen), 0, sx, e.flash > .065f, sy);
            if (p.blend > 0 && p.old != null && e.flash <= 0)
                Draw.Sprite(p.old, p.oldFrame, e.b.p, Flip(p.old, e.face), 21, Color.white.A(seen * p.blend / BLEND * .7f), 0, sx, false, sy);
            if (e.state == 1) Enemies.DrawWindupMark(e, e.st / (p.big ? CROUCH : WIND));
            if (p.big && e.state is 1 or 2) // the troll's landing zone: follows the player while it crouches, holds once it is airborne
            {
                float x = e.state == 1 ? LandX(e) : e.f[2], k = e.state == 1 ? Enemies.WindupWeight(e.st / CROUCH) : 1, y = e.state == 1 ? e.b.p.y : e.f[3];
                bool blink = e.state == 2 && (int)(e.st * 30) % 2 == 0;
                Draw.Rect(new Rect(x - SLAM_W, y, SLAM_W * 2, 2), blink ? Color.white : WARN.A(.35f + .5f * k), 45);
                Draw.Rect(new Rect(x - SLAM_W, y, SLAM_W * 2, SLAM_H), WARN.A(.1f * k), 44);
            }
            else if (!p.big && e.state == 1) // the claws' reach on the floor
                Draw.Rect(new Rect(e.b.p.x + (e.face > 0 ? 0 : -REACH), e.b.p.y, REACH, 2), WARN.A(.3f + .6f * Enemies.WindupWeight(e.st / WIND)), 45);
            Enemies.DrawEliteBar(e, e.b.p.y + (p.big ? 86 : 46), p.big ? 46 : 30);
        }
    }
}
