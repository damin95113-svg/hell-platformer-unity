// Sfx: procedural sound. Every clip is synthesized once at boot from float arrays (no assets, no streaming callback: works on WebGL)
// and played through a small pool of AudioSources. Dark, chunky, retro: low sweeps, filtered noise, bells in a minor key.
using System;
using UnityEngine;
namespace Hell
{
    public enum Snd { Jump, Land, Dash, DashReady, Hurt, Heart, Hit, Crit, Kill, Boom, Clear, Gold, Soul, Swing }
    public static class Sfx
    {
        const int SR = 22050, VOICES = 12, PER_SOUND = 3; const float MASTER = .5f, AMB = .16f, LOOP = 8, PITCH = .06f;
        //                           Jump  Land  Dash  Rdy   Hurt  Heart Hit   Crit  Kill  Boom  Clear Gold  Soul  Swing
        static readonly float[] VOL = { .3f, .5f, .4f, .25f, .7f, .55f, .25f, .45f, .45f, .9f, .55f, .2f, .45f, .3f };
        static readonly float[] GAP = { .05f, .06f, .1f, .2f, .1f, .2f, .045f, .05f, .04f, .25f, .5f, .035f, .1f, .05f }; // min seconds between two of the same
        static AudioClip[] clips; static readonly float[] last = new float[14];
        static AudioSource[] pool; static AudioSource calm, tense; static int next, lastBlood, lastHp;
        static readonly System.Random rng = new(13); // own noise source: never touches the game's seeded rng

        public static void Init()
        {
            var go = new GameObject("Sfx"); UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<AudioListener>(); // the camera has none
            pool = new AudioSource[VOICES];
            for (int i = 0; i < VOICES; i++) { pool[i] = go.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            clips = new[]
            {
                Make(.15f, t => Sq(Ph(t, 150, 380, 25)) * Env(t, .004f, .06f), true),                                                      // jump: rising square
                Make(.16f, Lp(t => .08f, 3, t => Env(t, .002f, .04f)), t => Sin(Ph(t, 110, 45, 30)) * Env(t, .002f, .06f)),               // land: thud
                Make(.22f, Lp(t => .05f + .4f * Mathf.Exp(-t * 15), 2, t => Env(t, .01f, .08f)), t => .3f * Sq(Ph(t, 260, 90, 18)) * Env(t, .002f, .06f)), // dash: whoosh
                Make(.18f, t => Tri(t * (t < .06f ? 294 : 440)) * Env(t < .06f ? t : t - .06f, .002f, .06f)),                             // dash ready: low fifth
                Make(.3f, Lp(t => .3f, 1, t => Env(t, .002f, .1f)), t => .6f * Sq(Ph(t, 240, 70, 10)) * Env(t, .002f, .12f), true),        // hurt
                Make(.45f, t => Thump(t) + .7f * Thump(t - .2f)),                                                                         // heartbeat: lub-dub
                Make(.08f, Lp(t => .25f, 1.5f, t => Env(t, .001f, .025f)), t => .5f * Sin(Ph(t, 200, 90, 40)) * Env(t, .001f, .04f)),      // hit: soft tick
                Make(.15f, Lp(t => .5f, 1, t => Env(t, .001f, .03f)), t => .35f * Sq(Ph(t, 700, 250, 20)) * Env(t, .001f, .07f), true),    // crit: bright snap
                Make(.22f, Lp(t => .15f, 2, t => Env(t, .001f, .06f)), t => Sin(Ph(t, 220, 50, 15)) * Env(t, .002f, .1f)),                // kill pop
                Make(1.2f, Lp(t => .03f + .1f * Mathf.Exp(-3 * t), 3, t => Env(t, .002f, .35f)), t => Sin(Ph(t, 90, 28, 4)) * Env(t, .005f, .5f), true), // boss/elite boom
                Make(2.4f, t => Bell(t, 196, 1.6f, 3) + .25f * Organ(t, 98, 116.5f, 146.8f) * Env(t, .08f, 1)),                           // room clear: bell over a G minor organ
                Make(.09f, t => .5f * Sq(t * (t < .035f ? 988 : 1319)) * Env(t < .035f ? t : t - .035f, .001f, .02f)),                     // gold tick
                Make(.5f, t => (.5f * Sin(Ph(t, 330, 660, 6)) + .3f * Sin(Ph(t, 495, 990, 6))) * (1 + .3f * Mathf.Sin(t * 113)) * Env(t, .02f, .2f)), // soul shimmer
                Make(.14f, Lp(t => .08f + .5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .12f)), 2, t => Env(t, .02f, .06f))),               // swing whoosh
            };
            // ambience: 8 s seamless loops (every drone frequency is a multiple of 1/8 Hz), a far bell once per loop
            calm = Loop(go, Make(LOOP, t => Organ(t, 73.375f, 110, 146.75f) * (.8f + .2f * Mathf.Sin(t * Mathf.PI * .5f)) + .35f * Bell(t - 1, 146.75f, 1.6f, 6.5f)));
            tense = Loop(go, Make(LOOP, t => Organ(t, 73.375f, 103.875f, 146.75f) * (.55f + .45f * Mathf.Abs(Mathf.Sin(t * Mathf.PI))) + .4f * (Bell(t - .5f, 73.375f, 1, 3.3f) + Bell(t - 4.5f, 73.375f, 1, 3.3f))));
            G.OnHit += (e, d, s) => Play(s != null && s.crit ? Snd.Crit : Snd.Hit);
            G.OnKill += e => Play(e.boss || e.elite ? Snd.Boom : Snd.Kill);
            G.OnPlayerHurt += () => Play(Snd.Hurt);
            G.OnRoomClear += () => Play(Snd.Clear);
            G.OnRoomEnter += Sync; G.OnNewRun += Sync;
        }
        static void Sync() { lastBlood = G.P.blood; lastHp = G.P.hp; }

        /// One sound; vol scales it (0-1). Skipped if the same sound played less than its gap ago or already has PER_SOUND voices.
        public static void Play(Snd s, float vol = 1)
        {
            if (clips == null || vol <= 0) return;
            int i = (int)s; var c = clips[i];
            if (Time.unscaledTime - last[i] < GAP[i]) return;
            int busy = 0; foreach (var a in pool) if (a.isPlaying && a.clip == c) busy++;
            if (busy >= PER_SOUND) return;
            last[i] = Time.unscaledTime;
            AudioSource src = null;
            for (int k = 0; k < VOICES && src == null; k++) { var a = pool[(next + k) % VOICES]; if (!a.isPlaying) src = a; }
            src ??= pool[next]; next = (next + 1) % VOICES; // all busy: steal round-robin
            src.clip = c; src.volume = MASTER * VOL[i] * Mathf.Clamp01(vol); src.pitch = 1 + UnityEngine.Random.Range(-PITCH, PITCH); src.Play();
        }

        /// Once per game tick (Player calls it): ambience follows the room, gold and soul gains tick.
        public static void Tick()
        {
            if (clips == null) return;
            bool boss = false; if (G.room != null && G.room.type == RoomType.Boss) foreach (var e in G.enemies) if (e.boss && !e.dead) { boss = true; break; }
            calm.volume = Mathf.MoveTowards(calm.volume, boss ? 0 : AMB * MASTER, .2f * G.DT);
            tense.volume = Mathf.MoveTowards(tense.volume, boss ? AMB * MASTER * 1.2f : 0, .2f * G.DT);
            if (G.P.blood > lastBlood) Play(Snd.Gold);
            if (G.P.hp > lastHp && !G.P.dead) Play(Snd.Soul);
            Sync();
        }

        static AudioSource Loop(GameObject go, AudioClip c) { var a = go.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.volume = 0; a.playOnAwake = false; a.Play(); return a; }

        // --- synthesis ---
        /// Sums the layers over len seconds, crushes to 16 levels if asked (chunky), normalizes to 0.9 peak, de-clicks the tail.
        static AudioClip Make(float len, Func<float, float> a, Func<float, float> b, bool crush = false)
        {
            int n = Mathf.CeilToInt(len * SR); var d = new float[n]; float peak = 1e-4f;
            for (int i = 0; i < n; i++) { float t = i / (float)SR; d[i] = (a(t) + (b != null ? b(t) : 0)) * Mathf.Clamp01((len - t) / .005f); peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
            for (int i = 0; i < n; i++) { d[i] *= .9f / peak; if (crush) d[i] = Mathf.Round(d[i] * 8) / 8; }
            var c = AudioClip.Create("sfx", n, 1, SR, false); c.SetData(d, 0); return c;
        }
        static AudioClip Make(float len, Func<float, float> a, bool crush = false) => Make(len, a, null, crush);

        /// Cycles elapsed by a tone sliding from f0 towards f1 at rate k (analytic, so no phase state).
        static float Ph(float t, float f0, float f1, float k) => f1 * t + (f0 - f1) * (1 - Mathf.Exp(-k * t)) / k;
        static float Sin(float ph) => Mathf.Sin(ph * 2 * Mathf.PI);
        static float Sq(float ph) => ph - Mathf.Floor(ph) < .5f ? .6f : -.6f;
        static float Tri(float ph) => 4 * Mathf.Abs(ph - Mathf.Floor(ph) - .5f) - 1;
        static float Env(float t, float atk, float dec) => t < 0 ? 0 : Mathf.Min(1, t / atk) * Mathf.Exp(-t / dec);
        /// Low-passed white noise: cut(t) = filter coefficient 0-1 (higher = brighter). Stateful: sample in time order only.
        static Func<float, float> Lp(Func<float, float> cut, float gain, Func<float, float> env)
        { float y = 0; return t => { y += cut(t) * ((float)rng.NextDouble() * 2 - 1 - y); return y * gain * env(t); }; }
        static float Thump(float t) => t < 0 ? 0 : Sin(Ph(t, 75, 40, 20)) * Env(t, .003f, .06f);
        /// A church bell: inharmonic partials (hum, prime, minor tierce, quint, nominal...), faded out by `life` s.
        static float Bell(float t, float f, float tau, float life)
        {
            if (t < 0 || t > life) return 0;
            float s = Sin(t * f * .5f) + .8f * Sin(t * f) + .5f * Sin(t * f * 1.19f) + .4f * Sin(t * f * 1.5f) + .35f * Sin(t * f * 2) + .2f * Sin(t * f * 2.52f) * Mathf.Exp(-t * 2);
            return .3f * s * Env(t, .003f, tau) * Mathf.Clamp01((life - t) / .5f);
        }
        /// Three organ pipes with a soft octave each.
        static float Organ(float t, float a, float b, float c) => (Sin(t * a) + Sin(t * b) + Sin(t * c) + .3f * (Sin(t * a * 2) + Sin(t * b * 2) + Sin(t * c * 2))) / 4;
    }
}
