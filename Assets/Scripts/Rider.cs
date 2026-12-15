// Rider: the elite of the elite rooms, an axe warrior on a boar. Two attacks: the axe up close, the charge from afar.
// States as in Enemies: 0 move, 1 wind-up, 2 strike, 3 recover. f0 cooldown, f1 the strike has landed, f2 attack (0 axe, 1 charge), f3 recover kind,
// f4 1 once enraged (below RAGE_AT hp: its cooldowns run RAGE_FAST times as fast; the wind-ups stay as long, so it stays readable).
// Sheets (96x80, facing right): rider_move x6 (one trot cycle = STRIDE px), rider_idle x2,
// each has an _aura twin (96x94, AURA frames per pose): the lights around the axe. rider_axe x6 = raise, draw back, swing, land, hold, lift; rider_charge x5 = lower head, dash, gore, stand, brake.
using UnityEngine;
namespace Hell
{
    internal static class Rider
    {
        public const string Kind = "rider";
        internal const float AXE_WIND = .70f, AXE_SWING = .07f, AXE_STRIKE = .30f, AXE_REST = .85f, AXE_REACH = 44;
        internal const float CHARGE_WIND = .65f, CHARGE_SPEED = 215, CHARGE_TIME = .95f, GORE = .34f, CHARGE_REST = .95f, WALL_STUN = .8f;
        const float WALK = 38, STRIDE = 28, NEAR = 50, FAR = 215, BLEND = .10f; const int AURA = 6;
        static readonly Color DUST = new(.45f, .3f, .3f), WARN = new(1, .2f, .1f), RAGE = new(1, .25f, .15f);
        const float RAGE_AT = .5f, RAGE_FAST = 1.6f;

        /// A blow lands: grit off the boar's hide and a glint off the relics.
        internal static void Hit(Enemy e) { Fx.Burst(e.C, DUST, 4, 70, .25f); Fx.Spark(e.C + Vector2.up * 10, new Vector2(G.Range(-40, 40), G.Range(40, 90)), Pal.Gold, .3f, 2, 300); }
        /// The rider falls: a heavy thud of dust both ways and its relics scattering.
        internal static void Die(Enemy e)
        {
            Cam.Shake(4); Fx.Burst(e.b.p + Vector2.up * 6, DUST, 24, 160, .55f, 3); Fx.Burst(e.C + Vector2.up * 12, Pal.Gold, 16, 150, .6f, 2, 400);
        }

        /// What is on screen now and what it is blending out of, so no pose ever snaps.
        class Pose { public string sheet = "rider_idle", old; public int frame, oldFrame; public float blend, walked, lean, push, squash = 1; }
        static Pose Of(Enemy e) => (Pose)(e.data ??= new Pose());
        internal static string Frame(Enemy e) => Of(e).sheet + Of(e).frame;
        internal static bool Blending(Enemy e) => Of(e).blend > 0;

        /// The spawn point with the most free room around it: the rider is wide and tall.
        public static Vector2 Roomiest(Vector2[] points)
        {
            Vector2 best = points[0]; int most = -1;
            foreach (var p in points)
            {
                int free = 0;
                for (int x = -64; x <= 64; x += 8)
                {
                    if (Phys.FloorAt(p.x + x, p.y) && !G.room.Solid(new Vector2(p.x + x, p.y + 4))) free += 2;
                    for (int y = 12; y <= 68; y += 8) if (!G.room.Solid(new Vector2(p.x + x, p.y + y))) free++;
                }
                if (free > most) { most = free; best = p; }
            }
            return best;
        }

        public static void Think(Enemy e, Vector2 d)
        {
            var b = e.b; e.f[0] -= G.DT; float ax = Mathf.Abs(d.x);
            if (e.f[4] == 1) e.f[0] -= G.DT * (RAGE_FAST - 1);
            else if (e.hp < e.maxHp * RAGE_AT) { e.f[4] = 1; Cam.Shake(3); Fx.Burst(e.C, RAGE, 18, 140, .5f, 3, -60); Fx.Num(e.C + Vector2.up * 40, "격노!", RAGE, true); }
            if (e.state == 0)
            {
                bool sees = Enemies.Sees(e, 240);
                if (sees && ax > 6) e.face = e.ToPlayer;
                if (sees && ax < NEAR - 10) Enemies.Steer(e, 0); else Enemies.Walk(e, sees ? WALK : WALK * .7f, !sees);
                if (b.ground && sees && e.f[0] <= 0 && Mathf.Abs(d.y) < 40 && (ax < NEAR || ax < FAR && ax > 80 && Enemies.Clear(e, 40)))
                {
                    e.f[1] = 0; e.f[2] = ax < NEAR ? 0 : 1; Enemies.Go(e, 1);
                }
            }
            else if (e.f[2] == 0) Axe(e); else Charge(e);
            Animate(e);
        }

        static void Axe(Enemy e)
        {
            var b = e.b;
            if (e.state == 1) { Enemies.Steer(e, 0); if (e.st >= AXE_WIND) Enemies.Go(e, 2); }
            else if (e.state == 2)
            {
                Enemies.Steer(e, e.st < AXE_SWING ? e.face * 60 : 0);
                if (e.st >= AXE_SWING && e.f[1] == 0)
                {
                    e.f[1] = 1; Cam.Shake(4);
                    Fx.Burst(new Vector2(b.p.x + e.face * 34, b.p.y + 4), DUST, 16, 110);
                }
                if (e.st is >= AXE_SWING * .5f and < .17f) Player.HurtIn(Box(e, AXE_REACH, 52), 1, e.C);
                if (e.st >= AXE_STRIKE) Enemies.Go(e, 3);
            }
            else Enemies.Recover(e, AXE_REST, .5f, .9f);
        }

        static void Charge(Enemy e)
        {
            var b = e.b;
            if (e.state == 1)
            {
                Enemies.Steer(e, 0);
                if (G.Chance(.2f)) Fx.Spark(new Vector2(b.p.x - e.face * 16, b.p.y + 1), new Vector2(-e.face * G.Range(30, 80), G.Range(20, 70)), DUST, .35f, 2, 200);
                if (e.st >= CHARGE_WIND) Enemies.Go(e, 2);
            }
            else if (e.state == 2)
            {
                b.v.x = e.face * CHARGE_SPEED * Mathf.Clamp01(.35f + e.st * 5);
                if (G.Chance(.35f)) Fx.Spark(new Vector2(b.p.x - e.face * 18, b.p.y + 1), new Vector2(-e.face * G.Range(20, 70), G.Range(20, 80)), DUST, .35f, 2, 200);
                if (Player.HurtIn(Box(e, 34, 34), 1, e.C)) { e.f[3] = 1; Cam.Shake(4); Enemies.Go(e, 3); return; }
                if (e.st > .05f && (e.face > 0 ? b.wallR : b.wallL)) { e.f[3] = 2; b.v.x = 0; Cam.Shake(4); Fx.Burst(Enemies.Front(e), DUST, 12, 90); Enemies.Go(e, 3); return; }
                if (e.st > CHARGE_TIME || b.ground && !Enemies.Clear(e, 26)) { e.f[3] = 0; Enemies.Go(e, 3); }
            }
            else
            {
                bool edge = !Enemies.Clear(e, 20);
                b.v.x = edge ? 0 : b.v.x * .86f; // skids to a stop
                if (e.st > CHARGE_REST + (e.f[3] == 2 ? WALL_STUN : 0)) { Enemies.Go(e, 0); e.f[0] = G.Range(.6f, 1.1f); }
            }
        }

        /// Where the blow will fall, on the floor: the axe's reach in front, or the charge's whole lane up to the next wall.
        static void DrawWarn(Enemy e)
        {
            bool axe = e.f[2] == 0; float k = Enemies.WindupWeight(e.st / (axe ? AXE_WIND : CHARGE_WIND));
            var from = e.b.p + new Vector2(e.face * 14, 1);
            float len = axe ? AXE_REACH - 14 : Phys.Ray(from + Vector2.up * 8, new Vector2(e.face, 0), CHARGE_SPEED * CHARGE_TIME);
            bool blink = k > .85f && (int)(e.st * 30) % 2 == 0;
            Draw.Rect(new Rect(Mathf.Min(from.x, from.x + e.face * len), from.y, len, 2), blink ? Color.white : WARN.A(.3f + .6f * k), 45);
            if (!axe) Draw.Rect(new Rect(Mathf.Min(from.x, from.x + e.face * len), from.y, len, 30), WARN.A(.08f * k), 44);
        }

        static Rect Box(Enemy e, float reach, float height) => new(e.b.p.x + (e.face > 0 ? 0 : -reach), e.b.p.y + 1, reach, height);

        static void Animate(Enemy e)
        {
            var p = Of(e);
            string sheet; int frame; float lean = 0, push = 0, squash = 1;
            if (e.state == 0)
            {
                float speed = Mathf.Abs(e.b.v.x);
                if (speed > 8) { p.walked += speed * G.DT; sheet = "rider_move"; frame = (int)(p.walked / (STRIDE / 6)) % 6; }
                else { p.walked = 0; sheet = "rider_idle"; frame = (int)(e.t * 2.5f) % 2; }
            }
            else if (e.f[2] == 0)
            {
                sheet = "rider_axe";
                if (e.state == 1) { frame = e.st < .22f ? 0 : 1; float w = Enemies.WindupWeight(e.st / AXE_WIND); lean = 5 * w; push = -4 * w; squash = 1 - .05f * w; }
                else if (e.state == 2) { frame = e.st < AXE_SWING ? 2 : 3; lean = -5; push = 5; squash = e.st < AXE_SWING ? 1.04f : .94f; }
                else if (e.st < .34f) { frame = 4; lean = -2; push = 2; }
                else if (e.st < .56f) frame = 5;
                else if (e.st < .70f) frame = 0;
                else { sheet = "rider_idle"; frame = 0; }
            }
            else
            {
                sheet = "rider_charge";
                if (e.state == 1) { frame = 0; float w = Enemies.WindupWeight(e.st / CHARGE_WIND); push = -6 * w; squash = 1 - .08f * w; lean = -2 * w; }
                else if (e.state == 2) { bool reach = (int)(e.st * 9) % 2 == 0; frame = reach ? 1 : 0; push = reach ? 3 : 0; lean = reach ? -2 : 2; } // gallop: stretch, gather
                else if (e.f[3] == 1 && e.st < GORE) { frame = 2; squash = 1.04f; }
                else if (e.f[3] == 0 && e.st < .22f) { frame = 4; lean = 4; }
                else if (e.f[3] == 2 && e.st < WALL_STUN) { frame = 0; lean = Mathf.Sin(e.st * 18) * 2; squash = .95f; }
                else if (e.st < CHARGE_REST + (e.f[3] == 2 ? WALL_STUN : 0) - .18f) frame = 3;
                else { sheet = "rider_idle"; frame = 0; }
            }
            if (sheet != p.sheet || frame != p.frame)
            {
                // steps of the same walk stay crisp; every change of pose melts into the next
                bool step = sheet == p.sheet && sheet is "rider_move" or "rider_idle" && sheet == p.sheet;
                if (!step) { p.old = p.sheet; p.oldFrame = p.frame; p.blend = e.state == 2 ? BLEND * .5f : BLEND; }
                p.sheet = sheet; p.frame = frame;
            }
            p.blend = Mathf.Max(0, p.blend - G.DT);
            float ease = 1 - Mathf.Exp(-(e.state == 2 ? 40 : 14) * G.DT);
            p.lean = Mathf.Lerp(p.lean, lean, ease); p.push = Mathf.Lerp(p.push, push, ease); p.squash = Mathf.Lerp(p.squash, squash, ease);
        }

        public static void Show(Enemy e)
        {
            var p = Of(e); bool left = e.face < 0; int side = e.face;
            float hit = Mathf.Clamp01(e.flash / .1f), sy = p.squash * (1 - .05f * hit), sx = 2 - p.squash + .05f * hit;
            float seen = e.f[7] > 0 ? Mathf.Clamp01(1 - e.f[7] / .5f) : 1;
            var at = e.b.p + new Vector2(side * p.push, 0);
            int lights = p.frame * AURA + (int)(e.t * 11) % AURA; float glow = seen * (.82f + .18f * Mathf.Sin(e.t * 5));
            Draw.Sprite(p.sheet + "_aura", lights, at, left, 19, Color.white.A(glow), side * p.lean, sx, false, sy);
            Draw.Sprite(p.sheet, p.frame, at, left, 20, Color.white.A(seen), side * p.lean, sx, e.flash > .065f, sy); // a blink only: a body this big would hide the pop
            if (p.blend > 0 && p.old != null && e.flash <= 0)
                Draw.Sprite(p.old, p.oldFrame, at, left, 21, Color.white.A(seen * p.blend / BLEND * .8f), side * p.lean, sx, false, sy);
            if (e.f[4] == 1) Draw.Light(e.C, 60, RAGE.A(.25f + .1f * Mathf.Sin(e.t * 8))); // enraged: a red glow throbs about it
            if (e.state == 1) DrawWarn(e);
            Enemies.DrawEliteBar(e, e.b.p.y + 88, 46);
            if (e.state == 1) Enemies.DrawWindupMark(e, e.st / (e.f[2] == 0 ? AXE_WIND : CHARGE_WIND));
        }
    }
}
