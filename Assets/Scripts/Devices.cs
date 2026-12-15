// Devices: level hazards/platforms placed by room templates. Rooms calls Spawn per template char, Clear on room enter, Tick and Draw every frame.
// 'm' moving platform, 'c' crumbling platform, 't' flame trap. worldPos = bottom-centre of the template cell (the same "feet" point Rooms uses).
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

        class Dev { public char kind; public Vector2 home; public Phys.Plat plat; public float t, st; public int state; }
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
            else if (kind != 't') { Debug.LogWarning("Devices: unknown kind " + kind); return; }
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
            }
        }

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
        }
    }
}
