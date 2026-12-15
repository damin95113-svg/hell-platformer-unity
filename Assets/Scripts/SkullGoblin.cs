// SkullGoblin: the skull goblin, an elite of the elite rooms. Small and fast (runs like the small imp, about 118 px/s), it never gives up the chase
// and, once close, raises both claws over its skull and slams them down in front of it.
// States as in Enemies: 0 run, 1 wind-up (claws up), 2 slam, 3 recover. f0 cooldown, f1 1 once the slam has landed.
// Sheets (40x40, drawn facing LEFT, bottom-centre pivot; made by _art/skull_goblin/build.py from the supplied atlas, colours as drawn):
// goblin_idle x1, goblin_run x6 (loop), goblin_slam x4 = claws up, swing down, impact, rise.
using UnityEngine;
namespace Hell
{
    internal static class SkullGoblin
    {
        public const string Kind = "goblin";
        internal const float WIND = .45f, SWING = .07f, STRIKE = .26f, REST = .5f, REACH = 30, HEIGHT = 26;
        internal const float RUN = 118; // px/s on floor 1, as fast as the small imp
        const float ACCEL = 1400, LUNGE = 120, RUN_FPS = 14, BLEND = .08f;
        static readonly Color DUST = new(.45f, .3f, .3f);

        class Pose { public string sheet = "goblin_idle", old; public int frame, oldFrame; public float blend, squash = 1; }
        static Pose Of(Enemy e) => (Pose)(e.data ??= new Pose());
        internal static string Frame(Enemy e) => Of(e).sheet + Of(e).frame;
        static float Spd => 1 + .04f * (G.floor - 1);

        public static void Think(Enemy e, Vector2 d)
        {
            var b = e.b; e.f[0] -= G.DT; float ax = Mathf.Abs(d.x);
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
            Animate(e);
        }

        internal static Rect Box(Enemy e) => new(e.b.p.x + (e.face > 0 ? 0 : -REACH), e.b.p.y, REACH, HEIGHT);

        static void Animate(Enemy e)
        {
            var p = Of(e); string sheet; int frame; float squash = 1;
            if (e.state == 0)
            {
                if (Mathf.Abs(e.b.v.x) > 10 || !e.b.ground) { sheet = "goblin_run"; frame = Draw.Anim(sheet, RUN_FPS * Mathf.Max(.6f, Mathf.Abs(e.b.v.x) / RUN), e.t); }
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
                if (sheet != p.sheet || e.state != 0) { p.old = p.sheet; p.oldFrame = p.frame; p.blend = e.state == 2 ? BLEND * .5f : BLEND; } // run steps stay crisp
                p.sheet = sheet; p.frame = frame;
            }
            p.blend = Mathf.Max(0, p.blend - G.DT);
            p.squash = Mathf.Lerp(p.squash, squash, 1 - Mathf.Exp(-30 * G.DT));
        }

        public static void Show(Enemy e)
        {
            var p = Of(e); bool flip = e.face > 0; // the drawings face left
            float seen = e.f[7] > 0 ? Mathf.Clamp01(1 - e.f[7] / .5f) : 1, hit = Mathf.Clamp01(e.flash / .1f);
            float sy = p.squash * (1 - .12f * hit), sx = (2 - p.squash) * (1 + .12f * hit);
            Draw.Sprite(p.sheet, p.frame, e.b.p, flip, 20, Color.white.A(seen), 0, sx, e.flash > .065f, sy);
            if (p.blend > 0 && p.old != null && e.flash <= 0)
                Draw.Sprite(p.old, p.oldFrame, e.b.p, flip, 21, Color.white.A(seen * p.blend / BLEND * .7f), 0, sx, false, sy);
            if (e.state == 1) Enemies.DrawWindupMark(e, e.st / WIND);
            Enemies.DrawEliteBar(e, e.b.p.y + 46, 30);
        }
    }
}
