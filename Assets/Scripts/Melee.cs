// Melee: 3-hit crescent slash combo (F / middle mouse). Player owns input, pose and lunge; this owns timing, hits and the slash drawing.
using System.Collections.Generic;
using UnityEngine;
namespace Hell
{
    public static class Melee
    {
        const float BUF = .12f, RESET = .6f, LUNGE_V = 120, LUNGE_T = .06f, ARC_T = .12f;
        static readonly float[] GAP = { .14f, .14f, .22f }; // recovery after each hit of the combo
        static readonly float[] MUL = { .9f, .9f, 1.6f };
        static readonly Color GOLD = new(1, .85f, .35f);
        struct Arc { public Vector2 p, aim; public int dir, step; public float t; } // p: offset from the player's centre, so the slash travels with a running player
        static readonly List<Arc> arcs = new();
        static int step; static Vector2 aim = Vector2.right; static float cd, idle, lungeT, buf;
        /// Enemies hit by swings since the last Reset (QA reads it).
        public static int hits;

        /// Horizontal speed to force while lunging (0 = none). Player applies it.
        public static float Lunge => lungeT > 0 ? aim.x * LUNGE_V : 0;

        /// True if a blade of the given reach and half-width, swung from `from` along the unit vector `dir`, touches the rect. inset = where the blade starts.
        public static bool BladeHits(Vector2 from, Vector2 dir, float inset, float reach, float half, Rect r)
        {
            float a = inset + half, b = Mathf.Max(a, reach - half);
            for (int i = 0; i <= 4; i++) if (Phys.CircleRect(from + dir * Mathf.Lerp(a, b, i / 4f), half, r)) return true;
            return false;
        }

        public static void Reset() { arcs.Clear(); step = 0; cd = idle = lungeT = buf = 0; hits = 0; }
        /// Ask for the next combo hit: it lands as soon as the previous one's recovery (or a dash) is over, if that is within BUF seconds.
        public static void Swing() => buf = BUF;
        /// Dash cancels the swing in progress (lunge and any queued hit) and restarts the combo.
        public static void Cancel() { buf = 0; lungeT = 0; step = 0; cd = 0; }

        /// Call once per tick from Player. Returns true on the tick a hit lands (Player shows the throw pose).
        public static bool Tick()
        {
            float dt = G.DT;
            cd -= dt; lungeT -= dt; buf -= dt; idle += dt;
            for (int i = arcs.Count - 1; i >= 0; i--) { var a = arcs[i]; a.t += dt; if (a.t >= ARC_T) arcs.RemoveAt(i); else arcs[i] = a; }
            if (idle > RESET) step = 0;
            if (buf <= 0 || cd > 0 || G.P.dashing) return false;
            buf = 0; cd = GAP[step] / Player.Haste; idle = 0; lungeT = LUNGE_T;
            var P = G.P; var b = P.b;
            aim = P.aim.sqrMagnitude > .01f ? P.aim.normalized : new Vector2(P.face, 0); // the slash follows the cursor
            int dir = Mathf.Abs(aim.x) > .05f ? (aim.x > 0 ? 1 : -1) : P.face;
            bool big = step == 2; float w = big ? 44 : 34, h = big ? 38 : 30, inset = b.w / 2 - 2;
            w *= Weapons.Arm;
            Vector2 from = b.C, cut = aim, push = new(cut.x, Mathf.Max(0, cut.y) * .6f + .35f);
            float knock = big ? 220 + Items.S.knock : 120;
            G.Each(e =>
            {
                if (!BladeHits(from, cut, inset, inset + w, h / 2, e.R)) return;
                hits++;
                float d = Weapons.Power * MUL[step]; var src = Weapons.Crit(ref d); // crit rolled per enemy, like Weapons' direct hits
                e.Hurt(d, push, src, knock);
                if (big) e.Stun(.1f); // finisher staggers
                Fx.Burst(e.C, GOLD, big ? 6 : 3, 70);
                for (int i = big ? 6 : 4; i > 0; i--) Fx.Spark(e.C, cut * G.Range(120, 260) + new Vector2(0, G.Range(-60, 120)), Color.white, .15f, 2);
                Cam.Kick(cut * (big ? 6 : 4));
            });
            if (big) Weapons.Erased(Shots.Erase(s => (V.Closest(from + cut * (inset + h / 2), from + cut * (inset + w - h / 2), s.p) - s.p).magnitude <= h / 2 + s.r, GOLD), from);
            arcs.Add(new Arc { p = cut * (inset + w / 2), aim = cut, dir = dir, step = step, t = 0 });
            Sfx.Play(Snd.Swing);
            step = (step + 1) % 3;
            return true;
        }

        /// The slash: the gold crescent card sprite swept top-to-bottom, drawn at 3 trailing angles that fade.
        // shortcut: procedural arc from "shot_card"; swap for a dedicated slash animation later
        public static void Draw()
        {
            foreach (var a in arcs)
            {
                float heading = Mathf.Atan2(a.aim.y, a.aim.x) * Mathf.Rad2Deg;
                float k = a.t / ARC_T, scale = a.step == 2 ? 4.4f : 3.4f;
                for (int j = 0; j < 4; j++)
                {
                    float sweep = Mathf.Lerp(70, -70, Mathf.Clamp01(k * 1.6f - j * .18f)); // degrees, top to bottom; the sweep is done at 60% and the blade holds
                    float ang = heading + sweep * a.dir;
                    var pos = G.P.b.C + a.p + V.Dir(ang * Mathf.Deg2Rad) * 6 - a.aim * 6;
                    Hell.Draw.Sprite("shot_moon", 0, pos, false, 41, j == 0 ? Color.white.A(Mathf.Clamp01((1 - k) * 2.5f)) : GOLD.A((1 - k) * (1 - j * .25f)), ang, scale); // white leading blade, gold trail // long side along the arc's tangent
                }
            }
        }
    }
}
