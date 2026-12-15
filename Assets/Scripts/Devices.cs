// Devices: level hazards/platforms placed by room templates. Rooms calls Spawn per template char, Clear on room enter, Tick and Draw every frame.
// 'm' moving platform, 'c' crumbling platform, 't' flame trap, 'j' bounce pad, 'w' swinging blade. worldPos = bottom-centre of the template cell (the same "feet" point Rooms uses).
// Platforms are Phys.Plat rects: Phys.Move lands bodies on them like '=' tiles and carries them by Plat.d.
using System.Collections.Generic;
using UnityEngine;
namespace Hell
{
    public static class Devices
    {
        // moving platform: 48x8, +-48 px around the spawn at 40 px/s, 0.4 s pause at each end
        const float M_AMP = 48, M_SPD = 40, M_PAUSE = .4f, M_LEG = 2 * M_AMP / M_SPD, M_PERIOD = 2 * (M_LEG + M_PAUSE);
        // crumbling platform: shakes 0.5 s after being stood on, falls, back 3 s later
        const float C_DELAY = .5f, C_FALL = .4f, C_BACK = 3;
        // flame trap: 1.2 s idle, 0.5 s warning, 0.9 s flame
        const float T_IDLE = 1.2f, T_WARN = .5f, T_FIRE = .9f, T_PERIOD = T_IDLE + T_WARN + T_FIRE;
        // bounce pad: launches the player to an apex of PAD_V^2 / (2 * 980) ~ 143 px (~9 tiles; a jump is ~68)
        const float PAD_V = 530;
        // swinging blade: hangs from the top of its cell, sweeps +-60 deg; at the bottom it passes 8 px above the floor 5 tiles below the pivot
        const float W_LEN = 72, W_AMP = 60 * Mathf.Deg2Rad, W_PERIOD = 2.4f, W_DMG = 4;

        class Dev { public char kind; public Vector2 home; public Phys.Plat plat; public float t, st; public int state; public readonly HashSet<Enemy> cut = new(); }
        static readonly List<Dev> all = new();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        static bool tested;
#endif

        public static void Clear() { all.Clear(); Phys.plats.Clear(); }

        public static void Spawn(char kind, Vector2 worldPos)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!tested) { tested = true; SelfTest(); }
#endif
            var d = new Dev { kind = kind, home = worldPos };
            float top = worldPos.y + Room.T; // flush with the cell top, like a '=' tile
            if (kind == 'm') { d.t = M_PAUSE + M_LEG / 2; d.plat = new Phys.Plat { r = new Rect(worldPos.x - 24, top - 8, 48, 8) }; } // start centred, heading right
            else if (kind == 'c') d.plat = new Phys.Plat { r = new Rect(worldPos.x - 8, top - 8, 16, 8) };
            else if (kind == 'w') d.t = worldPos.x / Room.T * .37f; // neighbouring blades swing out of step
            else if (kind != 't' && kind != 'j') { Debug.LogWarning("Devices: unknown kind " + kind); return; }
            if (d.plat != null) Phys.plats.Add(d.plat);
            all.Add(d);
        }

        /// Offset from home along x at time t: pause at -A, ride right, pause at +A, ride left.
        public static float PlatOffset(float t)
        {
            t = Mathf.Repeat(t, M_PERIOD);
            if (t < M_PAUSE) return -M_AMP; t -= M_PAUSE;
            if (t < M_LEG) return -M_AMP + M_SPD * t; t -= M_LEG;
            if (t < M_PAUSE) return M_AMP; t -= M_PAUSE;
            return M_AMP - M_SPD * t;
        }
        /// Flame trap phase at time t: 0 idle, 1 warning, 2 burning.
        public static int TrapPhase(float t) { t = Mathf.Repeat(t, T_PERIOD); return t < T_IDLE ? 0 : t < T_IDLE + T_WARN ? 1 : 2; }
        /// Blade angle from straight down at time t (radians, + = right).
        public static float BladeAngle(float t) => W_AMP * Mathf.Sin(2 * Mathf.PI * t / W_PERIOD);
        static Vector2 Pivot(Dev d) => d.home + Vector2.up * Room.T;
        static Vector2 Blade(Dev d) { float a = BladeAngle(d.t); return Pivot(d) + W_LEN * new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); }
        static Rect BladeRect(Dev d) { var c = Blade(d); return new Rect(c.x - 9, c.y - 7, 18, 14); }

        public static void Tick()
        {
            float dt = G.DT;
            foreach (var d in all)
            {
                d.t += dt;
                if (d.kind == 'm')
                {
                    float x = d.home.x - 24 + PlatOffset(d.t);
                    d.plat.d = new Vector2(x - d.plat.r.x, 0); d.plat.r.x = x;
                }
                else if (d.kind == 'c')
                {
                    d.st += dt;
                    if (d.state == 0 && d.plat.stood) { d.state = 1; d.st = 0; }                          // stood on: start shaking
                    else if (d.state == 1 && d.st >= C_DELAY) { d.state = 2; d.st = 0; Phys.plats.Remove(d.plat); Fx.Burst(d.plat.r.center, new Color(.35f, .3f, .32f), 5, 40); }
                    else if (d.state == 2 && d.st >= C_BACK) { d.state = 0; d.st = 0; Phys.plats.Add(d.plat); } // shortcut: respawns even if a body overlaps it; bodies above just land, bodies inside fall through
                    d.plat.stood = false;
                }
                else if (d.kind == 't' && TrapPhase(d.t) == 2) Player.HurtIn(FlameRect(d), 1, d.home); // half a soul; Hurt ignores it during i-frames and dashes
                else if (d.kind == 'j')
                {
                    var b = G.P.b; d.st += dt;
                    // shortcut: runs after Player.Tick, so a jump buffered on the landing tick can replace the launch with a plain jump; rare, harmless
                    if (b.ground && !G.P.dashing && Mathf.Abs(b.p.x - d.home.x) < 9 && Mathf.Abs(b.p.y - d.home.y) < 2)
                    {
                        b.v.y = PAD_V; b.ground = false; b.p.y += 1; d.st = 0;
                        Fx.Burst(d.home + Vector2.up * 3, Pal.Gold, 8, 90, .3f, 2, 0); Cam.Shake(1);
                    }
                }
                else if (d.kind == 'w')
                {
                    float before = BladeAngle(d.t - dt);
                    if (Mathf.Sign(before) != Mathf.Sign(BladeAngle(d.t))) d.cut.Clear(); // each pass through the bottom can cut a body once more
                    var r = BladeRect(d); var from = Pivot(d);
                    Player.HurtIn(r, 1, from);
                    G.Each(e => { if (!e.boss && r.Overlaps(e.R) && d.cut.Add(e)) e.Hurt(W_DMG, (e.C - from).normalized, null, 160); }); // lure them into it
                }
            }
        }

        static Rect FlameRect(Dev d) => new Rect(d.home.x - 8, d.home.y + Room.T, 16, 48);

        public static void Draw()
        {
            foreach (var d in all)
            {
                if (d.kind == 'm') Hell.Draw.Sprite("dev_plat", 0, new Vector2(d.plat.r.center.x, d.plat.r.y), false, 8);
                else if (d.kind == 'c')
                {
                    var p = new Vector2(d.plat.r.center.x, d.plat.r.y);
                    if (d.state == 0) Hell.Draw.Sprite("dev_crumble", 0, p, false, 8);
                    else if (d.state == 1) Hell.Draw.Sprite("dev_crumble", d.st < C_DELAY / 2 ? 1 : 2, p + new Vector2(G.Blink(d.st, 30) ? -1 : 1, 0), false, 8); // shake
                    else if (d.st < C_FALL) Hell.Draw.Sprite("dev_crumble", 2, p + Vector2.down * (300 * d.st * d.st), false, 8, Color.white.A(1 - d.st / C_FALL)); // falling
                }
                else if (d.kind == 't')
                {
                    int ph = TrapPhase(d.t);
                    bool glow = ph == 2 || (ph == 1 && G.Blink(d.t, 16)); // warning flicker
                    Hell.Draw.Sprite("dev_nozzle", glow ? 1 : 0, d.home, false, 8);
                    if (ph == 1 && glow) Hell.Draw.Rect(new Rect(d.home.x - 3, d.home.y + Room.T, 6, 3), new Color(1, .55f, .15f, .8f), 35); // ember lick
                    if (ph == 2) Hell.Draw.Sprite("dev_flame", Hell.Draw.Anim("dev_flame", 14, d.t), new Vector2(d.home.x, d.home.y + Room.T), false, 35);
                    if (ph > 0) Hell.Draw.Light(new Vector2(d.home.x, d.home.y + Room.T + (ph == 2 ? 24 : 4)), ph == 2 ? 120 : 40, new Color(1, .55f, .2f, ph == 2 ? 1 : .6f));
                }
                else if (d.kind == 'j') // brass plate on a coiled spring; squashed for a moment after each launch
                {
                    float k = Mathf.Clamp01(d.st / .25f), h = 2 + 3 * k;
                    Hell.Draw.Rect(new Rect(d.home.x - 7, d.home.y, 14, 2), SOOT, 8);
                    for (int i = 0; i < 2; i++) Hell.Draw.Rect(new Rect(d.home.x - 5, d.home.y + 2 + i * h / 2, 10, 1), STEEL, 8);
                    Hell.Draw.Rect(new Rect(d.home.x - 8, d.home.y + 2 + h, 16, 2), Pal.Gold, 9);
                    Hell.Draw.Rect(new Rect(d.home.x - 3, d.home.y + 3 + h, 6, 1), Pal.Ember, 10);
                    Hell.Draw.Glow(new Vector2(d.home.x, d.home.y + 4 + h), 10 + 8 * (1 - k), Pal.Gold.A(.25f), 9);
                }
                else if (d.kind == 'w') // chain up to the ceiling, an iron arm and a crescent blade that glints at the bottom of its swing
                {
                    Vector2 pv = Pivot(d), bl = Blade(d);
                    Hell.Draw.Line(pv, pv + Vector2.up * Phys.Ray(pv, Vector2.up, 400), 1, STEEL.A(.6f), 8);
                    Hell.Draw.Disc(pv, 3, SOOT, 9);
                    Hell.Draw.Line(pv, bl, 2, STEEL, 9);
                    Vector2 dir = (bl - pv) / W_LEN, side = new Vector2(-dir.y, dir.x);
                    Hell.Draw.Line(bl - side * 9, bl + side * 9, 4, new Color(.7f, .72f, .78f), 10);
                    Hell.Draw.Line(bl - side * 8 + dir * 2, bl + side * 8 + dir * 2, 2, new Color(.95f, .95f, 1), 11); // the edge
                    if (Mathf.Abs(BladeAngle(d.t)) < .15f) Hell.Draw.Glow(bl + dir * 3, 12, new Color(1, .9f, .8f, .35f), 11);
                }
            }
        }

        static readonly Color SOOT = new(.07f, .04f, .06f), STEEL = new(.45f, .45f, .52f);

        /// Room-independent check of the path and timing maths (runs once from Spawn in the editor / dev builds).
        public static void SelfTest()
        {
            const float e = .001f;
            Debug.Assert(Mathf.Abs(PlatOffset(0) + M_AMP) < e, "plat starts the cycle paused at -A");
            Debug.Assert(Mathf.Abs(PlatOffset(M_PAUSE + M_LEG / 2)) < e, "plat is centred mid-leg");
            Debug.Assert(Mathf.Abs(PlatOffset(M_PAUSE + M_LEG + .2f) - M_AMP) < e, "plat pauses at +A");
            Debug.Assert(Mathf.Abs(PlatOffset(M_PERIOD - .01f) - (-M_AMP + M_SPD * .01f)) < e, "plat returns to -A at the period end");
            Debug.Assert(Mathf.Abs(PlatOffset(1.3f + M_PERIOD) - PlatOffset(1.3f)) < e, "plat path is periodic");
            for (float t = 0; t < M_PERIOD; t += G.DT) Debug.Assert(Mathf.Abs(PlatOffset(t + G.DT) - PlatOffset(t)) <= M_SPD * G.DT + e, "plat never jumps");
            Debug.Assert(TrapPhase(0) == 0 && TrapPhase(1.19f) == 0, "trap idle 0..1.2");
            Debug.Assert(TrapPhase(1.21f) == 1 && TrapPhase(1.69f) == 1, "trap warns 1.2..1.7");
            Debug.Assert(TrapPhase(1.71f) == 2 && TrapPhase(2.59f) == 2, "trap burns 1.7..2.6");
            Debug.Assert(TrapPhase(2.61f) == 0 && Mathf.Abs(T_PERIOD - 2.6f) < e, "trap cycle is 2.6 s");
            Debug.Assert(Mathf.Abs(BladeAngle(0)) < e && Mathf.Abs(BladeAngle(W_PERIOD / 4) - W_AMP) < e && Mathf.Abs(BladeAngle(W_PERIOD / 2)) < e, "blade starts at the bottom, swings to +A, comes back");
            Debug.Assert(Room.T + 4 * Room.T - W_LEN + 7 >= 15 && Room.T + 4 * Room.T - W_LEN - 7 < 22, "a blade 4 rows over the floor cuts a standing body (0..22) and clears a full jump (68)");
            float apex = PAD_V * PAD_V / (2 * Phys.GRAV);
            Debug.Assert(apex > 8 * Room.T + 8 && apex < 10 * Room.T, $"pad apex {apex:F0} px reaches a ledge 8 tiles up, not 10");
        }
    }
}
