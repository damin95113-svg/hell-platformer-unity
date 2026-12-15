// FireSkull: the fire-wing skull, the second elite of the elite rooms. It never lands: it hangs in the air above and beside the player,
// gathers fire in its hands and throws one homing fireball that drags a burning tail.
// States as in Enemies: 0 hover, 1 gather, 2 throw, 3 recover. f0 cooldown, f1 1 once the ball is out, f2 hover side (-1 left of the player, 1 right),
// f3 throws so far: every FAN_EVERY-th throw is a fan of three straight, faster balls instead of the homing one (a doubled glow warns of it).
// Sheets (92x87, facing right, bottom-centre pivot; made by _art/fire_skull/build.py from the supplied drawings):
// skull_move x6 = one wing beat (loops), skull_atk x6 = gather, gather close, thrust, hold, release (empty hands), wings up.
// shot_fireball (31x31, centre) = the ball cut out of the release frame, pointing right.
using UnityEngine;
namespace Hell
{
    internal static class FireSkull
    {
        public const string Kind = "skull";
        internal const float GATHER = .85f, THRUST = .22f, REST = .55f;
        internal const float BALL_SPEED = 105, BALL_TURN = 95, BALL_FOLLOW = 2.4f, BALL_LIFE = 5, BALL_R = 5; // turn in deg/s; it stops turning after BALL_FOLLOW s
        internal const int TAIL = 22; // positions the tail keeps (one per tick)
        const float FLY = 46, SIDE = 120, ABOVE = 64, RANGE = 300, FLAP_FPS = 9, DROP = 6, BLEND = .1f;
        static readonly Vector2 HAND = new(31, 34); // where the ball leaves the hands, from the feet, facing right
        static readonly Color EMBER = new(1, .55f, .15f), CORE = new(1, .9f, .55f), TAILC = new(1, .36f, .08f);
        const int FAN_EVERY = 3; const float FAN_ANGLE = 20, FAN_SPEED = 1.5f;
        static bool Fan(Enemy e) => ((int)e.f[3] + 1) % FAN_EVERY == 0; // the coming throw

        /// A blow lands: embers spray off the bones and it is knocked back a little in the air.
        internal static void Hit(Enemy e, Shot s)
        {
            var away = s != null && s.v.sqrMagnitude > 0 ? s.v.normalized : new Vector2(-e.ToPlayer, 0);
            e.b.v += away * 40; Fx.Burst(e.C, EMBER, 5, 80, .3f, 2, -40);
        }
        /// The skull goes out: its fire bursts, then the bones' last embers fall.
        internal static void Die(Enemy e)
        {
            Cam.Shake(3); Fx.Burst(e.C, EMBER, 26, 170, .5f, 3, 0); Fx.Burst(e.C, CORE, 12, 110, .35f, 2, 0); Fx.Flash(e.C, 90, EMBER, .4f);
            for (int i = 0; i < 10; i++) Fx.Spark(e.C + new Vector2(G.Range(-20, 20), G.Range(-10, 20)), new Vector2(G.Range(-30, 30), G.Range(0, 40)), EMBER, G.Range(.6f, 1.1f), 2, 300);
        }

        class Pose { public string sheet = "skull_move", old; public int frame, oldFrame; public float blend; }
        static Pose Of(Enemy e) => (Pose)(e.data ??= new Pose());
        internal static string Frame(Enemy e) => Of(e).sheet + Of(e).frame;

        /// A spawn point lifted into the air: the skull starts at hover height, never on the floor.
        public static Vector2 Lift(Vector2 p)
        {
            for (float up = 56; up >= 8; up -= 8)
            {
                var at = p + Vector2.up * up; bool free = true;
                for (float y = 0; y <= 64 && free; y += 8) for (float x = -12; x <= 12 && free; x += 12) if (G.room.Solid(at + new Vector2(x, y))) free = false;
                if (free) return at;
            }
            return p;
        }

        public static void Think(Enemy e, Vector2 d)
        {
            var b = e.b; e.f[0] -= G.DT;
            if (e.f[2] == 0) e.f[2] = b.p.x >= G.PC.x ? 1 : -1;
            if (e.state == 0)
            {
                // keeps its side unless the player gets right under it, then drifts to the other side
                if (Mathf.Abs(d.x) < 30 && G.Chance(.6f * G.DT)) e.f[2] = -e.f[2];
                var tgt = G.PC + new Vector2(e.f[2] * SIDE, ABOVE + Mathf.Sin(e.t * 2.1f) * 10);
                b.v = Vector2.Lerp(b.v, Vector2.ClampMagnitude((tgt - b.p) * 1.6f, FLY), 1 - Mathf.Exp(-4 * G.DT));
                b.v.y += Mathf.Sin(e.t * FLAP_FPS / 6 * 6.283f) * 14; // the wing beat lifts and drops it
                e.face = e.ToPlayer;
                if (e.f[0] <= 0 && Enemies.Sees(e, RANGE)) { e.f[1] = 0; Enemies.Go(e, 1); }
            }
            else if (e.state == 1)
            {
                b.v *= .9f; e.face = e.ToPlayer;
                if (G.Chance(.5f)) { var h = Hand(e); var from = h + V.Dir(G.Range(0, 6.283f)) * G.Range(10, 20); Fx.Spark(from, (h - from) * 4, EMBER, .25f, 2); } // fire flows into the hands
                if (e.st >= GATHER) Enemies.Go(e, 2);
            }
            else if (e.state == 2)
            {
                b.v *= .85f;
                if (e.st >= THRUST && e.f[1] == 0) { e.f[1] = 1; Throw(e); Enemies.Go(e, 3); }
            }
            else { b.v *= .9f; if (e.st > REST) { Enemies.Go(e, 0); e.f[0] = G.Range(1.8f, 2.6f); } }
            Animate(e);
        }

        static Vector2 Hand(Enemy e) => e.b.p + new Vector2(e.face * HAND.x, HAND.y - DROP);

        /// One fireball at the player; it follows them for BALL_FOLLOW s, then flies on straight. Walls put it out.
        static void Throw(Enemy e)
        {
            var from = Hand(e); var dir = (G.PC - from).normalized;
            float spd = BALL_SPEED * (1 + .04f * (G.floor - 1));
            if (++e.f[3] % FAN_EVERY == 0) // the fan: three straight balls, no tail, no turning: step out of the lanes the guides showed
            {
                for (int i = -1; i <= 1; i++)
                {
                    var f = Enemies.Bullet(from, V.Rot(dir, i * FAN_ANGLE) * spd * FAN_SPEED, 1, BALL_R);
                    f.sheet = "shot_fireball"; f.col = Color.white; f.life = 3;
                    f.onDie = q => Fx.Burst(q.p, EMBER, 8, 80, .3f, 2);
                }
                Fx.Burst(from, EMBER, 12, 90, .3f, 2, 0); Cam.Shake(2); return;
            }
            var s = Enemies.Bullet(from, dir * spd, 1, BALL_R);
            s.sheet = "shot_fireball"; s.col = Color.white; s.homing = BALL_TURN; s.life = BALL_LIFE; s.tail = TAIL; s.tailCol = TAILC;
            s.onTick = q =>
            {
                if (q.age > BALL_FOLLOW) q.homing = 0;
                if (G.Chance(.55f)) Fx.Spark(q.p - q.v.normalized * 6 + V.Dir(G.Range(0, 6.283f)) * 2, -q.v * .15f + new Vector2(0, G.Range(10, 30)), G.Chance(.5f) ? EMBER : CORE, .3f, G.Chance(.3f) ? 2 : 1);
            };
            s.onDie = q => Fx.Burst(q.p, EMBER, 10, 90, .35f, 2); // effects only: onDie may run inside Shots.Erase's foreach
            Fx.Burst(from, EMBER, 8, 70, .25f, 2, 0); Cam.Shake(1.5f);
        }

        static void Animate(Enemy e)
        {
            var p = Of(e); string sheet; int frame;
            if (e.state == 0) { sheet = "skull_move"; frame = Draw.Anim(sheet, FLAP_FPS, e.t); }
            else
            {
                sheet = "skull_atk";
                if (e.state == 1) frame = e.st < GATHER * .5f ? 0 : 1;
                else if (e.state == 2) frame = e.st < THRUST * .5f ? 2 : 3;
                else frame = e.st < .16f ? 4 : 5;
            }
            if (sheet != p.sheet || frame != p.frame)
            {
                if (sheet != p.sheet || e.state != 0) { p.old = p.sheet; p.oldFrame = p.frame; p.blend = BLEND; } // the wing beat itself stays crisp
                p.sheet = sheet; p.frame = frame;
            }
            p.blend = Mathf.Max(0, p.blend - G.DT);
        }

        public static void Show(Enemy e)
        {
            var p = Of(e); bool left = e.face < 0;
            float seen = e.f[7] > 0 ? Mathf.Clamp01(1 - e.f[7] / .5f) : 1, hit = Mathf.Clamp01(e.flash / .1f);
            var at = e.b.p + Vector2.down * DROP; // the bones' lowest pixel sits DROP px above the cell bottom
            Draw.Sprite(p.sheet, p.frame, at, left, 20, Color.white.A(seen), 0, 1 + .04f * hit, e.flash > .065f, 1 - .04f * hit);
            if (p.blend > 0 && p.old != null && e.flash <= 0)
                Draw.Sprite(p.old, p.oldFrame, at, left, 21, Color.white.A(seen * p.blend / BLEND * .7f), 0, 1, false, 1);
            if (e.state == 1) // a glow that swells in the hands while it gathers
            {
                float k = Mathf.Clamp01(e.st / GATHER);
                Draw.Disc(Hand(e) + new Vector2(-e.face * 14, 0), 3 + 5 * k, EMBER.A(.25f + .2f * k), 19);
                Enemies.DrawWindupMark(e, k);
                bool fan = Fan(e); if (fan) Draw.Disc(Hand(e) + new Vector2(-e.face * 14, 0), 6 + 7 * k, CORE.A(.2f * k), 18); // the fan gathers a bigger fire
                var h = Hand(e); var dir = (G.PC - h).normalized; // short guides where the ball(s) will leave
                for (int i = fan ? -1 : 0; i <= (fan ? 1 : 0); i++)
                {
                    var a = V.Rot(dir, i * FAN_ANGLE);
                    Draw.Line(h + a * 10, h + a * (20 + 50 * k), 1, new Color(1, .4f, .15f, .2f + .6f * k), 45);
                }
            }
            Enemies.DrawEliteBar(e, e.b.p.y + 86, 40);
        }
    }
}
