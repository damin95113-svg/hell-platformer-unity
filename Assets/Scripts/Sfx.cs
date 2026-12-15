// Sfx: procedural sound. Every clip is synthesized from float arrays (no assets, no streaming callback: works on WebGL)
// and played through a small pool of AudioSources. Dark, chunky, retro: low sweeps, filtered noise, bells in a minor key.
// Music: five 16 s looping themes (ash floors 1-2, cathedral 3-4, palace 5-6, boss, hub) and a boss phase-2 layer, each rendered
// lazily the first time it is wanted, a few ms per frame, then crossfaded in. Music sits well under the effects.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Hell
{
    public enum Snd { Jump, Land, Dash, DashReady, Hurt, Heart, Hit, Crit, Kill, Boom, Clear, Gold, Soul, Swing, Victory, Defeat, UiOpen, UiClose, Elite }
    public static class Sfx
    {
        const int SR = 22050, VOICES = 12, PER_SOUND = 3; const float MASTER = .5f, PITCH = .06f;
        //                           Jump  Land  Dash  Rdy   Hurt  Heart Hit   Crit  Kill  Boom  Clear Gold  Soul  Swing Win   Lose  Open  Close Elite
        static readonly float[] VOL = { .3f, .5f, .4f, .25f, .7f, .55f, .25f, .45f, .45f, .9f, .5f, .2f, .45f, .3f, .7f, .7f, .2f, .17f, .6f };
        static readonly float[] GAP = { .05f, .06f, .1f, .2f, .1f, .2f, .045f, .05f, .04f, .25f, .5f, .035f, .1f, .05f, 1, 1, .06f, .06f, .6f }; // min seconds between two of the same
        static readonly bool[] FIXED = { false, false, false, false, false, false, false, false, false, false, true, false, false, false, true, true, false, false, false }; // tuned to the music: no pitch jitter
        static AudioClip[] clips; static readonly float[] last = new float[VOL.Length];
        static AudioSource[] pool; static int next, lastBlood, lastHp, elites;
        static readonly System.Random rng = new(13); // own noise source: never touches the game's seeded rng

        public static void Init()
        {
            var go = new GameObject("Sfx"); UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<AudioListener>(); // the camera has none
            pool = new AudioSource[VOICES];
            for (int i = 0; i < VOICES; i++) { pool[i] = go.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            float[] gm = Hz(43, 50, 55, 58), amaj = Hz(45, 52, 57, 61), amin = Hz(33, 45, 48, 52), tri = Hz(40, 41, 46, 52);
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
                Make(1.6f, t => .4f * (Brass(t, Mi(55)) * Gate(t, .07f, .01f, .08f) + Brass(t - .08f, Mi(58)) * Gate(t - .08f, .07f, .01f, .08f)  // room clear: a G minor brass call,
                    + Brass(t - .16f, Mi(62)) * Gate(t - .16f, .07f, .01f, .08f) + Brass(t - .24f, Mi(67)) * Gate(t - .24f, .5f, .01f, .6f))      // a bell and an organ under the last note
                    + .5f * Bell(t - .24f, Mi(55), 1, 1.3f) + .3f * Chord(t - .24f, gm, .5f, .05f, .6f, Pipe)),
                Make(.09f, t => .5f * Sq(t * (t < .035f ? 988 : 1319)) * Env(t < .035f ? t : t - .035f, .001f, .02f)),                     // gold tick
                Make(.5f, t => (.5f * Sin(Ph(t, 330, 660, 6)) + .3f * Sin(Ph(t, 495, 990, 6))) * (1 + .3f * Mathf.Sin(t * 113)) * Env(t, .02f, .2f)), // soul shimmer
                Make(.14f, Lp(t => .08f + .5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .12f)), 2, t => Env(t, .02f, .06f))),               // swing whoosh
                Make(4.5f, t => .45f * (Brass(t, Mi(57)) * Gate(t, 3.2f, .02f, 1) + Brass(t - .15f, Mi(61)) * Gate(t - .15f, 3.05f, .02f, 1) // victory: A major brass climbing
                    + Brass(t - .3f, Mi(64)) * Gate(t - .3f, 2.9f, .02f, 1) + Brass(t - .45f, Mi(69)) * Gate(t - .45f, 2.8f, .02f, 1.2f))    // over an organ, two bells, two drums
                    + .35f * Chord(t - .45f, amaj, 3, .1f, 1.2f, Pipe) + .3f * (Bell(t - .45f, Mi(69), 1.5f, 4) + Bell(t - 1.2f, Mi(76), 1.2f, 3.2f))
                    + .5f * (Drum(t, 49, .3f) + Drum(t - .45f, 49, .5f))),
                Make(4.2f, t => .4f * (Pipe(t, Mi(52)) * Gate(t, .5f, .02f, .25f) + Pipe(t - .6f, Mi(50)) * Gate(t - .6f, .5f, .02f, .25f)  // defeat: an organ falling E-D-C
                    + Pipe(t - 1.2f, Mi(48)) * Gate(t - 1.2f, .5f, .02f, .25f)) + .45f * Chord(t - 1.8f, amin, 1.2f, .05f, 1.2f, Pipe)        // into a low A minor, a toll and a drum
                    + .3f * Choir(t - 1.8f, Mi(64)) * Gate(t - 1.8f, 1, .3f, 1.3f) + .4f * Bell(t - 1.8f, Mi(45), 2.2f, 2.4f) + .5f * Drum(t - 1.8f, 41, .6f)),
                Make(.2f, t => .5f * (Tri(t * 784) * Env(t, .002f, .03f) + Tri((t - .05f) * 1175) * Env(t - .05f, .002f, .04f))),           // ui open: up a fifth
                Make(.2f, t => .5f * (Tri(t * 1175) * Env(t, .002f, .03f) + Tri((t - .05f) * 784) * Env(t - .05f, .002f, .04f))),           // ui close: down
                Make(1.3f, t => .5f * Chord(t, tri, .25f, .005f, .6f, Brass) + .6f * Drum(t, 41, .35f) + .3f * Bell(t, Mi(46), .8f, 1.3f)), // elite: a crushed tritone stab
            };
            for (int k = 0; k < 2; k++) deck[k] = LoopSource(go);
            layer = LoopSource(go);
            go.AddComponent<SfxDriver>(); // music and modal cues run per frame: Tick only runs during play
            G.OnHit += (e, d, s) => Play(s != null && s.crit ? Snd.Crit : Snd.Hit);
            G.OnKill += e => Play(e.boss || e.elite ? Snd.Boom : Snd.Kill);
            G.OnPlayerHurt += () => Play(Snd.Hurt);
            G.OnRoomClear += () => Play(Snd.Clear);
            G.OnRoomEnter += Sync; G.OnNewRun += Sync;
        }
        static void Sync() { lastBlood = G.P.blood; lastHp = G.P.hp; elites = 0; }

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
            src.clip = c; src.volume = MASTER * VOL[i] * Mathf.Clamp01(vol); src.pitch = FIXED[i] ? 1 : 1 + UnityEngine.Random.Range(-PITCH, PITCH); src.Play();
        }

        /// Once per game tick (Player calls it): gold and soul gains tick, a new elite in the room rings a warning.
        public static void Tick()
        {
            if (clips == null) return;
            if (G.P.blood > lastBlood) Play(Snd.Gold);
            if (G.P.hp > lastHp && !G.P.dead) Play(Snd.Soul);
            int el = 0; foreach (var e in G.enemies) if (e.elite && !e.boss && !e.dead) el++;
            int seen = elites; Sync(); elites = el;
            if (el > seen) Play(Snd.Elite);
        }

        // --- music ---
        const float LOOP = 16, XF = 1, MUSIC = .28f, FADE = .6f; const double BUDGET = .003; // loop s, seam crossfade s, music level, fade speed (x level per s), render ms per frame
        const int BOSS = 3, HUB = 4, LAYER = 5;
        static readonly float[] GAIN = { .9f, .85f, .85f, .95f, .75f, .8f }; // ash, cathedral, palace, boss, hub, boss phase-2 layer
        static readonly AudioClip[] mclip = new AudioClip[6];
        static readonly AudioSource[] deck = new AudioSource[2]; static AudioSource layer;
        static int live, playing = -1, jobTh = -1; static string lastModal = Modal.Title; static bool wasP2;
        static readonly List<int> queue = new(); static Func<float, float> fn; static float[] buf; static int pos;

        /// Every frame (SfxDriver): picks the theme, crossfades decks, ducks for menus and low souls, cues modal changes, renders queued themes.
        internal static void Frame()
        {
            if (clips == null) return;
            string m = G.modal;
            if (m != lastModal)
            {
                if (m == Modal.Dead) Play(Snd.Defeat);
                else if (m == Modal.Win) Play(Snd.Victory);
                else if (lastModal == null && m != Modal.Title) Play(Snd.UiOpen);
                else if (m == null && lastModal != Modal.Title && lastModal != Modal.Dead && lastModal != Modal.Win) Play(Snd.UiClose);
                lastModal = m;
            }
            bool inRun = G.room != null && !Hub.on && m != Modal.Title, boss = false, p2 = false;
            if (inRun && G.room.type == RoomType.Boss)
            {
                foreach (var e in G.enemies) if (e.boss && !e.dead) { boss = true; p2 |= e.hp < e.maxHp * .5f; }
                boss |= Bosses.Intro;
            }
            if (p2 && !wasP2) Play(Snd.Elite); // the boss is past half: a warning as the music thickens
            wasP2 = p2;
            int want = m == Modal.Dead || m == Modal.Win || (inRun && m == null && G.P.dead) ? -1 : !inRun ? HUB : boss ? BOSS : Mathf.Clamp((G.floor - 1) / 2, 0, 2);
            if (want != playing)
            {
                if (want < 0) playing = -1;
                else if (mclip[want] != null && (want != BOSS || mclip[LAYER] != null))
                {
                    live = 1 - live; var d = deck[live]; d.Stop(); d.clip = mclip[want]; d.volume = 0; d.Play(); playing = want;
                    if (want == BOSS) { layer.Stop(); layer.clip = mclip[LAYER]; layer.volume = 0; layer.Play(); } // same length, started together: stays in step
                }
                else { Want(want); if (want == BOSS) Want(LAYER); }
            }
            float duck = m == Modal.Pause ? .45f : m != null && m != Modal.Title ? .75f : inRun && G.P.hp <= 2 ? .5f : 1; // low souls: the music sinks under the heartbeat
            float lvl = MASTER * MUSIC * duck, step = MASTER * MUSIC * FADE * Time.unscaledDeltaTime;
            for (int k = 0; k < 2; k++) Fade(deck[k], k == live && playing >= 0 ? lvl * GAIN[playing] : 0, step);
            Fade(layer, playing == BOSS && p2 ? lvl * GAIN[LAYER] : 0, step, playing == BOSS); // silent but running through the boss fight, so it stays in step
            if (fn == null && queue.Count == 0) { if (inRun) { Want(BOSS); Want(LAYER); } else Want(0); } // idle: render what comes next (boss in a run, floor 1 from the hub)
            Render();
        }
        static void Fade(AudioSource a, float to, float step, bool keep = false) { a.volume = Mathf.MoveTowards(a.volume, to, step); if (!keep && to == 0 && a.volume == 0 && a.isPlaying) a.Stop(); }
        static void Want(int th) { if (mclip[th] == null && jobTh != th && !queue.Contains(th)) queue.Add(th); }
        static AudioSource LoopSource(GameObject go) { var a = go.AddComponent<AudioSource>(); a.loop = true; a.volume = 0; a.playOnAwake = false; return a; }

        /// Renders the queued theme a slice per frame; when done, folds the extra second over the head (seamless loop), normalizes, makes the clip.
        static void Render()
        {
            if (fn == null)
            {
                if (queue.Count == 0) return;
                jobTh = queue[0]; queue.RemoveAt(0); fn = Theme(jobTh); buf = new float[(int)((LOOP + XF) * SR)]; pos = 0;
            }
            double t0 = Time.realtimeSinceStartupAsDouble;
            while (pos < buf.Length && Time.realtimeSinceStartupAsDouble - t0 < BUDGET)
                for (int end = Mathf.Min(buf.Length, pos + 512); pos < end; pos++) buf[pos] = fn(pos / (float)SR);
            if (pos < buf.Length) return;
            int n = (int)(LOOP * SR), x = buf.Length - n; float peak = 1e-4f;
            // the periodic parts are equal at t and t+LOOP, so only the noise really crossfades; sample 0 continues the last sample
            for (int i = 0; i < x; i++) { float w = i / (float)x; buf[i] = buf[i] * w + buf[i + n] * (1 - w); }
            Array.Resize(ref buf, n);
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            for (int i = 0; i < n; i++) buf[i] *= .9f / peak;
            var c = AudioClip.Create("music" + jobTh, n, 1, SR, false); c.SetData(buf, 0); mclip[jobTh] = c;
            fn = null; buf = null; jobTh = -1;
        }

        /// The themes. Everything is periodic in LOOP (notes by age modulo LOOP, drones on multiples of 1/LOOP Hz) except wind noise.
        static Func<float, float> Theme(int th)
        {
            switch (th)
            {
                case 0: // ash wasteland: D minor, 60 bpm. Wind, a low drone, a choir walking i-VI-iv-V, a far bell, a slow processional drum
                {
                    var wind = Lp(t => .012f + .008f * Mathf.Sin(t * 1.3f), 4, t => 1);
                    float[][] ch = { Hz(50, 53, 57), Hz(46, 50, 53), Hz(43, 46, 50), Hz(45, 49, 52) };
                    float d1 = Qf(Mi(38)), d2 = Qf(Mi(45)), b0 = Mi(62), b1 = Mi(57);
                    Func<int, float, float> choir = (i, a) => Chord(a, ch[i], 4, 1.2f, 1.5f, Choir), bell = (i, a) => Bell(a, i == 0 ? b0 : b1, 1.8f, 7),
                        drum = (i, a) => (i % 2 == 0 ? 1 : .5f) * Drum(a, 49, .4f);
                    return t => .6f * wind(t) + .35f * (Sin(t * d1) + .6f * Sin(t * d2)) * (.75f + .25f * Sin(t * 2 / LOOP))
                        + .45f * Grid(t, 4, choir) + .4f * Grid(t, 8, bell) + .55f * Grid(t, 4, drum);
                }
                case 1: // cathedral: C minor organ i-VI-iv-V, an organ melody, a choir, bells and timpani on the changes
                {
                    float[][] org = { Hz(36, 48, 51, 55), Hz(32, 44, 48, 51), Hz(29, 41, 44, 48), Hz(31, 43, 47, 50) };
                    float[][] cho = { Hz(63, 67), Hz(63, 68), Hz(65, 68), Hz(62, 67) };
                    float[] mel = Ev(0, 67, 1, 1, 63, 1, 2, 62, 1, 3, 60, 1, 4, 68, 1.5f, 5.5f, 67, .5f, 6, 65, 1, 7, 63, 1,
                                     8, 65, 1, 9, 68, 1, 10, 67, 1, 11, 65, 1, 12, 67, 1, 13, 65, .5f, 13.5f, 63, .5f, 14, 62, 2);
                    float b0 = Mi(60), b1 = Mi(55);
                    Func<int, float, float> organ = (i, a) => Chord(a, org[i], 4, .06f, .25f, Pipe), choir = (i, a) => Chord(a, cho[i], 4, 1, 1.2f, Choir),
                        bell = (i, a) => Bell(a, i == 0 ? b0 : b1, 2, 7), drum = (i, a) => Drum(a, 45, .5f);
                    Func<float, float, float, float> lead = (a, f, len) => Pipe(a, f) * Gate(a, len * .92f, .03f, .2f);
                    return t => .45f * Grid(t, 4, organ) + .3f * Seq(t, mel, .2f, lead) + .3f * Grid(t, 4, choir) + .35f * Grid(t, 8, bell) + .35f * Grid(t, 4, drum);
                }
                case 2: // palace: E Phrygian dominant, 90 bpm. A plucked ostinato, low brass, war drums, a high choir
                {
                    int[] root = { 40, 41, 40, 41, 38, 40 }, third = { 4, 4, 4, 4, 3, 4 }, pat = { 0, 1, 2, 3, 2, 1, 2, 1 };
                    float[] arp = new float[48]; float[][] brass = new float[6][], cho = new float[6][];
                    int[] top = { 71, 72, 71, 72, 69, 68 }, low = { 68, 69, 68, 69, 65, 64 };
                    for (int b = 0; b < 6; b++)
                    {
                        int r = root[b] + 12; int[] tone = { r, r + third[b], r + 7, r + 12 };
                        for (int k = 0; k < 8; k++) arp[b * 8 + k] = Mi(tone[pat[k]]);
                        brass[b] = Hz(root[b], root[b] + 7); cho[b] = Hz(low[b], top[b]);
                    }
                    float[] vel = { 1, 0, 0, .5f, .8f, 0, .5f, .4f };
                    const float E8 = 1 / 3f, BAR = 8 / 3f;
                    Func<int, float, float> pluck = (i, a) => Pluck(a, arp[i], .3f), low8 = (i, a) => Chord(a, brass[i], BAR, .15f, .4f, Brass),
                        drum = (i, a) => vel[i % 8] * Drum(a, 50, .2f), choir = (i, a) => Chord(a, cho[i], BAR, .5f, .8f, Choir);
                    return t => .3f * Grid(t, E8, pluck) + .4f * Grid(t, BAR, low8) + .55f * Grid(t, E8, drum) + .25f * Grid(t, BAR, choir);
                }
                case BOSS: // A minor, 120 bpm, i-VI-VII-V: kick on every beat, snare on 2 and 4, a driving bass, organ stabs, a bell every 4 bars
                {
                    int[] root = { 45, 45, 41, 41, 43, 43, 40, 40 }, pat = { 0, 0, 12, 0, 0, 7, 12, 7 };
                    float[][] st = { Hz(57, 60, 64), Hz(57, 60, 64), Hz(57, 60, 65), Hz(57, 60, 65), Hz(55, 59, 62), Hz(55, 59, 62), Hz(56, 59, 64), Hz(56, 59, 64) };
                    float[] bass = new float[64]; for (int i = 0; i < 64; i++) bass[i] = Mi(root[i / 8] + pat[i % 8]);
                    float b0 = Mi(57), b1 = Mi(52);
                    Func<int, float, float> kick = (i, a) => (i % 4 == 0 ? 1 : .75f) * Drum(a, 50, .16f), snare = (i, a) => i % 2 == 1 ? Snare(a) : 0,
                        bas = (i, a) => Bass(a, bass[i]), stab = (i, a) => Chord(a, st[i / 2], i % 2 == 0 ? .45f : .25f, .01f, .15f, Pipe),
                        bell = (i, a) => Bell(a, i == 0 ? b0 : b1, 1.5f, 6);
                    return t => .6f * Grid(t, .5f, kick) + .35f * Grid(t, .5f, snare) + .4f * Grid(t, .25f, bas) + .3f * Grid(t, 1, stab) + .3f * Grid(t, 8, bell);
                }
                case HUB: // the throne room: A minor music box over a soft organ, the brazier crackling
                {
                    int[][] tones = { new[] { 69, 72, 76, 81 }, new[] { 65, 69, 72, 77 }, new[] { 67, 72, 76, 79 }, new[] { 68, 71, 76, 80 } };
                    int[] pat = { 0, 1, 2, 3, 2, 1, 2, 1 }; float[] box = new float[32];
                    for (int i = 0; i < 32; i++) box[i] = Mi(tones[i / 8][pat[i % 8]]);
                    float[][] org = { Hz(45, 52, 57), Hz(41, 48, 57), Hz(48, 52, 55), Hz(40, 47, 56) };
                    Func<int, float, float> mbox = (i, a) => Box(a, box[i]), organ = (i, a) => Chord(a, org[i], 4, 1, 1.5f, Pipe),
                        crackle = (i, a) => Nz(i * .37f + 3) > .75f ? Nz(a) * Env(a, .0005f, .006f) : 0;
                    return t => .35f * Grid(t, .5f, mbox) + .3f * Grid(t, 4, organ) + .25f * Grid(t, .04f, crackle);
                }
                default: // boss phase 2 layer, in step with the boss theme: 16th hats, a high choir on the chords, tom rolls every 2 bars
                {
                    float[][] cho = { Hz(72, 76), Hz(72, 76), Hz(69, 77), Hz(69, 77), Hz(71, 74), Hz(71, 74), Hz(68, 76), Hz(68, 76) };
                    Func<int, float, float> hat = (i, a) => (i % 2 == 0 ? .6f : .35f) * Hat(a), choir = (i, a) => Chord(a, cho[i], 2, .3f, .5f, Choir),
                        tom = (i, a) => i % 32 >= 28 ? Drum(a, 90 - i % 4 * 8, .08f) : 0;
                    return t => .3f * Grid(t, .125f, hat) + .4f * Grid(t, 2, choir) + .45f * Grid(t, .125f, tom);
                }
            }
        }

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
        /// sin of ph cycles, from a table: the music renders a few hundred thousand samples of a dozen sines each
        static float Sin(float ph) { float x = (ph - Mathf.Floor(ph)) * 4096; int i = (int)x; return SINE[i] + (SINE[i + 1] - SINE[i]) * (x - i); }
        static readonly float[] SINE = new float[4097].Select((_, i) => Mathf.Sin(i * 2 * Mathf.PI / 4096)).ToArray();
        static float Sq(float ph) => ph - Mathf.Floor(ph) < .5f ? .6f : -.6f;
        static float Tri(float ph) => 4 * Mathf.Abs(ph - Mathf.Floor(ph) - .5f) - 1;
        static float Env(float t, float atk, float dec) => t < 0 ? 0 : Mathf.Min(1, t / atk) * Mathf.Exp(-t / dec);
        /// Low-passed white noise: cut(t) = filter coefficient 0-1 (higher = brighter). Stateful: sample in time order only.
        static Func<float, float> Lp(Func<float, float> cut, float gain, Func<float, float> env)
        { float y = 0; return t => { y += cut(t) * ((float)rng.NextDouble() * 2 - 1 - y); return y * gain * env(t); }; }
        /// Stateless white noise from the sample index (-1..1): the same hit always gets the same grain, so loops stay periodic.
        static float Nz(float a) { uint h = (uint)(int)(a * SR) * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xffff) / 32768f - 1; }
        static float Thump(float t) => t < 0 ? 0 : Sin(Ph(t, 75, 40, 20)) * Env(t, .003f, .06f);
        /// A church bell: inharmonic partials (hum, prime, minor tierce, quint, nominal...), faded out by `life` s.
        static float Bell(float t, float f, float tau, float life)
        {
            if (t < 0 || t > life) return 0;
            float s = Sin(t * f * .5f) + .8f * Sin(t * f) + .5f * Sin(t * f * 1.19f) + .4f * Sin(t * f * 1.5f) + .35f * Sin(t * f * 2) + .2f * Sin(t * f * 2.52f) * Mathf.Exp(-t * 2);
            return .3f * s * Env(t, .003f, tau) * Mathf.Clamp01((life - t) / .5f);
        }

        // instruments: a = seconds since the note began (negative = not yet), f = Hz; each peaks near 1
        static float Pipe(float a, float f) => (Sin(a * f) + .5f * Sin(a * f * 2) + .25f * Sin(a * f * 3) + .12f * Sin(a * f * 4)) * .53f;
        static float Choir(float a, float f) { float ph = a * f + f * .00025f * Mathf.Sin(a * 31.4f); return (Sin(ph) + .6f * Sin(ph * 1.004f) + .45f * Sin(ph * 2) + .25f * Sin(ph * 3)) * .43f; } // vibrato and a detuned twin
        static float Brass(float a, float f) { float b = Mathf.Clamp01(a * 6); return (Sin(a * f) + b * (.7f * Sin(a * f * 2) + .5f * Sin(a * f * 3) + .3f * Sin(a * f * 4) + .2f * Sin(a * f * 5))) * .37f; } // brightens as it speaks
        static float Pluck(float a, float f, float dec) => a < 0 || a > dec * 6 ? 0 : (Sin(a * f) + .5f * Sin(a * f * 2) * Mathf.Exp(-a * 8) + .3f * Sin(a * f * 3) * Mathf.Exp(-a * 14)) * Env(a, .002f, dec) * .55f;
        static float Bass(float a, float f) => a < 0 || a > 1.2f ? 0 : (Sin(a * f) + .5f * Sin(a * f * 2) + .33f * Sin(a * f * 3) + .25f * Sin(a * f * 4)) * Env(a, .003f, .2f) * .48f;
        static float Box(float a, float f) => a < 0 || a > 4 ? 0 : (Sin(a * f) + .35f * Sin(a * f * 2.76f) * Mathf.Exp(-a * 5)) * Env(a, .002f, .6f) * .74f; // music box tine
        static float Drum(float a, float f, float dec) => a < 0 || a > dec * 6 ? 0 : Sin(Ph(a, f * 2, f, 25)) * Env(a, .002f, dec) + .3f * Nz(a) * Env(a, .001f, .015f);
        static float Snare(float a) => a < 0 || a > .4f ? 0 : .8f * Nz(a) * Env(a, .001f, .08f) + .5f * Sin(Ph(a, 260, 180, 30)) * Env(a, .001f, .05f);
        static float Hat(float a) => a < 0 || a > .1f ? 0 : (Nz(a) - Nz(a - 1f / SR)) * .5f * Env(a, .0005f, .02f); // differenced noise: only the hiss
        /// 0 before a, rising over atk, held to len, released over rel.
        static float Gate(float a, float len, float atk, float rel) => a < 0 ? 0 : a < len ? Mathf.Min(1, a / atk) : Mathf.Min(1, len / atk) * Mathf.Max(0, 1 - (a - len) / rel);
        static float Chord(float a, float[] hz, float len, float atk, float rel, Func<float, float, float> v)
        { float g = Gate(a, len, atk, rel); if (g <= 0) return 0; float s = 0; foreach (var f in hz) s += v(a, f); return s * g / Mathf.Sqrt(hz.Length); }
        /// A note every `step` s on a loop-long grid; v(index, age) plays note `index`. The previous note rings on under the new one.
        static float Grid(float t, float step, Func<int, float, float> v)
        { int n = Mathf.RoundToInt(LOOP / step), i = (int)(t / step); float a = t - i * step; return v(i % n, a) + v((i + n - 1) % n, a + step); }
        /// Free-timed notes: ev = (onset s, Hz, length s) triples, each heard for its length plus tail, wrapping round the loop.
        static float Seq(float t, float[] ev, float tail, Func<float, float, float, float> v)
        { float s = 0; for (int i = 0; i < ev.Length; i += 3) { float a = Mathf.Repeat(t - ev[i], LOOP); if (a < ev[i + 2] + tail) s += v(a, ev[i + 1], ev[i + 2]); } return s; }
        static float Mi(float midi) => 440 * Mathf.Pow(2, (midi - 69) / 12);
        static float[] Hz(params int[] m) { var f = new float[m.Length]; for (int i = 0; i < m.Length; i++) f[i] = Mi(m[i]); return f; }
        static float[] Ev(params float[] x) { for (int i = 1; i < x.Length; i += 3) x[i] = Mi(x[i]); return x; }
        static float Qf(float f) => Mathf.Round(f * LOOP) / LOOP; // nearest pitch that repeats exactly every loop
    }

    /// Drives Sfx.Frame every rendered frame, menus and death screens included.
    public class SfxDriver : MonoBehaviour { void Update() => Sfx.Frame(); }
}
