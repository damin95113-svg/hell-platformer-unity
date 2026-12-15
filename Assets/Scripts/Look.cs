// Look: everything between the sprites and the eye.
// - A light buffer: a second camera draws only the lamps (Draw.Light) over the ambient colour; one quad multiplies it onto the scenery
//   (sorting order SHADE: tiles, backdrops and props are shaded; fighters, shots and effects never are, so a fight stays readable).
// - The camera's last pass (Shaders/Post): bloom, the grade of the floor's theme, vignette, the hurt edge, flashes, the iris between rooms.
// - The air of a room: drifting embers, dust or ash, floor fog, shafts of light, contact shadows.
// SacramentalRush.exe -nolook turns all of it off (the look before this file, for comparison stills).
using System;
using UnityEngine;
namespace Hell
{
    public class Look : MonoBehaviour
    {
        public static bool on = true;
        public const int SHADE = 15; // sorting order of the shade quad: under it is scenery, over it the fight

        // kind of air: 0 embers rise, 1 dust hangs, 2 ash falls. wx = the weather in front of the room: -1 none, 0 ash fall, 1 incense smoke, 2 ember rain (in `fall`)
        class Mood { public Color amb, shadow, high, lift, air, shaft, haze, fall; public float sat = 1.12f, vig = .42f, bloom = .85f; public int kind, wx = -1; }
        static readonly Mood[] MOODS =
        {
            // 1 ash wasteland under the eclipse: cold violet dusk, so every fire reads warm
            new() { amb = new(.56f, .50f, .64f), shadow = new(.90f, .82f, 1.10f), high = new(1.12f, 1.0f, .84f), lift = new(.034f, .006f, .026f), air = new(1, .52f, .18f), shaft = new(1, .6f, .3f, 0), haze = new(.66f, .26f, .13f, .3f), kind = 0, wx = 0, fall = new(.74f, .68f, .7f, .3f) },
            // 2 the cathedral: dark nave, candle gold, light falling from the rose window
            new() { amb = new(.48f, .44f, .58f), shadow = new(.86f, .84f, 1.12f), high = new(1.14f, 1.02f, .82f), lift = new(.026f, .008f, .032f), air = new(1, .84f, .52f), shaft = new(1, .84f, .58f, .13f), haze = new(.44f, .34f, .3f, .26f), kind = 1, wx = 1, fall = new(.9f, .76f, .6f, .07f) },
            // 3 the storm over the palace: violet, with a cold light from above
            new() { amb = new(.52f, .47f, .70f), shadow = new(.90f, .80f, 1.16f), high = new(1.04f, 1.0f, 1.06f), lift = new(.022f, .002f, .044f), air = new(.82f, .72f, 1), shaft = new(.72f, .66f, 1, .08f), haze = new(.38f, .31f, .56f, .3f), kind = 2, wx = 2, fall = new(1, .5f, .22f, .26f) },
        };
        // home, the throne room: warm gold and rose instead of the palace's storm, an open vignette, still air, no weather
        static readonly Mood HUB = new() { amb = new(.72f, .6f, .54f), shadow = new(.92f, .84f, 1.02f), high = new(1.14f, 1.04f, .88f), lift = new(.03f, .012f, .016f), air = new(1, .82f, .5f), shaft = new(1, .8f, .5f, .14f), haze = new(.5f, .3f, .22f, .2f), sat = 1.06f, vig = .3f, bloom = .95f, kind = 1 };
        // what a room is for tints its light (order of RoomType)
        static readonly Color[] ROOM =
        {
            new(1.12f, 1.06f, 1), new(1, 1, 1), new(1.12f, 1.06f, .92f), new(1.16f, 1.08f, .94f), new(1.12f, .84f, .84f),
            new(.9f, .96f, 1.16f), new(1.12f, 1.02f, .9f), new(.86f, .82f, .92f), new(.9f, 1.06f, 1.16f), new(.96f, .88f, 1.12f),
        };

        static Material post, shade; static Camera eye, lamp; static RenderTexture buffer; static RenderTextureFormat hdr;
        static Color amb, shadow, high, lift, air, shaft, haze, fall; static float sat, vig, bloom, low, enter, clear; static int kind, wx = -1; static bool fresh = true;
        static float flashT, flashMax, hurt, iris = 9, time; static Color flashCol; static Vector2 irisAt = new(.5f, .5f);

        public static void Init(Camera c)
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-nolook") >= 0) on = false;
            var ps = Resources.Load<Shader>("Shaders/Post"); var ss = Resources.Load<Shader>("Shaders/Shade");
            if (!on || ps == null || ss == null || !ps.isSupported || !ss.isSupported) { on = false; return; }
            post = new Material(ps); shade = new Material(ss);
            hdr = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR) ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
            eye = c; c.allowHDR = true; c.cullingMask = ~(1 << Draw.LIGHTS); c.gameObject.AddComponent<Look>();
            var g = new GameObject("Lamps"); g.transform.SetParent(c.transform, false);
            lamp = g.AddComponent<Camera>(); lamp.orthographic = true; lamp.clearFlags = CameraClearFlags.SolidColor; lamp.cullingMask = 1 << Draw.LIGHTS;
            lamp.depth = c.depth - 1; lamp.allowMSAA = false; lamp.allowHDR = true;
            BuildFog(); BuildShaft(); BuildHaze();
            G.OnPlayerHurt += () => hurt = 1;
            G.OnKill += e => { if (e.boss) Flash(new Color(1, .96f, .86f, .8f), .6f); };
            G.OnRoomClear += () => { clear = 1; Flash(Pal.Gold.A(.14f), .3f); }; // the bloom pulse carries most of it
            G.OnRoomEnter += () => { fresh = true; seeded = false; enter = 1; };
        }

        /// The whole screen turns to c (its alpha = how much) and clears in `life` seconds.
        public static void Flash(Color c, float life = .3f) { if (c.a * life >= flashCol.a * flashT) { flashCol = c; flashT = flashMax = life; } }
        /// The round wipe between rooms: 0 = shut, 1 = open; it closes on the player.
        public static void Iris(float open)
        {
            iris = open >= 1 ? 9 : open <= 0 ? -1 : Ease.In(open) * 1.9f + .02f;
            if (eye && G.room != null) { var v = eye.WorldToViewportPoint(G.PC); irisAt = new Vector2(v.x, v.y); }
        }

        static Mood Now => Hub.on ? HUB : MOODS[Mathf.Clamp(Rooms.Theme, 1, MOODS.Length) - 1];

        /// Once a frame, room or not: timers and the mood easing toward what the room asks for. dt = real seconds.
        public static void Frame(float dt)
        {
            if (!on) return;
            time += dt;
            flashT = Mathf.Max(0, flashT - dt); if (flashT == 0) flashCol.a = 0;
            hurt = Mathf.Max(0, hurt - dt * 2.2f);
            enter = Mathf.Max(0, enter - dt / .6f); clear = Mathf.Max(0, clear - dt / .9f);
            if (G.room == null) return;
            // one soul or less: the screen's edge beats like a heart (no aberration, so the fight stays sharp)
            low = !G.P.dead && !Hub.on && G.P.hp <= 2 && G.P.maxHp > 2 ? .14f + .32f * Mathf.Pow(Mathf.Abs(Mathf.Sin(time * 3.4f)), 8) : 0;
            var m = Now; bool boss = G.room.type == RoomType.Boss; Color tint = ROOM[(int)G.room.type];
            float k = fresh ? 1 : 1 - Mathf.Exp(-4 * dt); fresh = false;
            amb = Color.Lerp(amb, m.amb * tint, k); shadow = Color.Lerp(shadow, boss ? m.shadow * new Color(1.12f, .86f, .86f) : m.shadow, k); high = Color.Lerp(high, m.high, k);
            lift = Color.Lerp(lift, boss ? m.lift + new Color(.022f, 0, 0, 0) : m.lift, k); // a boss's room sinks into blood-dark shadow
            air = Color.Lerp(air, m.air, k); fall = Color.Lerp(fall, m.fall, k); shaft = Color.Lerp(shaft, m.shaft, k); haze = Color.Lerp(haze, m.haze, k);
            sat = Mathf.Lerp(sat, G.P.dead ? .35f : m.sat, k); vig = Mathf.Lerp(vig, boss ? m.vig + .12f : m.vig, k); bloom = Mathf.Lerp(bloom, m.bloom, k);
            kind = m.kind; wx = m.wx;
        }

        /// After the camera has moved: aim the light camera with it and lay the shade quad over its view.
        public static void Compose()
        {
            if (!on) return;
            int w = Mathf.Max(16, eye.pixelWidth / 4), h = Mathf.Max(9, eye.pixelHeight / 4);
            if (buffer == null || buffer.width != w || buffer.height != h)
            {
                if (buffer != null) buffer.Release();
                buffer = new RenderTexture(w, h, 0, hdr) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                lamp.targetTexture = buffer; shade.SetTexture("_HellLight", buffer);
            }
            float hh = eye.orthographicSize, hw = hh * eye.aspect; Vector2 p = eye.transform.position;
            lamp.orthographicSize = hh; lamp.aspect = eye.aspect; lamp.backgroundColor = (amb * ((1 - .6f * enter * enter) * (1 + .4f * clear * clear))).A(1); // the room comes up out of the dark; a won room swells with light
            shade.SetFloat("_Steps", 22);
            Draw.Quad(Draw.Px, new Vector2(p.x - hw, p.y - hh), new Vector2(2 * hw, 2 * hh), SHADE, Color.white).sharedMaterial = shade;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!on) { Graphics.Blit(src, dst); return; }
            int w = src.width / 2, h = src.height / 2;
            var b1 = RenderTexture.GetTemporary(w, h, 0, src.format); var b2 = RenderTexture.GetTemporary(w / 2, h / 2, 0, src.format); var b3 = RenderTexture.GetTemporary(w / 4, h / 4, 0, src.format);
            post.SetFloat("_Thresh", .78f);
            Graphics.Blit(src, b1, post, 0); Blur(b1);
            Graphics.Blit(b1, b2); Blur(b2);
            Graphics.Blit(b2, b3); Blur(b3);
            post.SetTexture("_B1", b1); post.SetTexture("_B2", b2); post.SetTexture("_B3", b3);
            post.SetFloat("_Bloom", bloom * (1 + 1.3f * clear * clear)); post.SetFloat("_Sat", sat); post.SetFloat("_Vig", vig);
            post.SetColor("_Shadow", shadow); post.SetColor("_High", high); post.SetColor("_Lift", lift);
            post.SetFloat("_Hurt", Mathf.Max(hurt * hurt, low)); post.SetFloat("_Aberr", .012f * hurt * hurt);
            post.SetColor("_Flash", flashCol.A(flashMax > 0 ? flashCol.a * Ease.In(flashT / flashMax) : 0));
            post.SetVector("_Iris", new Vector4(irisAt.x, irisAt.y, G.room == null ? 9 : iris, (float)src.width / src.height));
            post.SetFloat("_Px", eye.orthographicSize * 2);
            post.SetVector("_Grain", new Vector4(.035f, Mathf.Repeat(Mathf.Floor(time * 12) * .6180339f, 1))); // a new grain 12 times a second, not every frame
            Graphics.Blit(src, dst, post, 2);
            RenderTexture.ReleaseTemporary(b1); RenderTexture.ReleaseTemporary(b2); RenderTexture.ReleaseTemporary(b3);
        }
        static void Blur(RenderTexture rt)
        {
            var t = RenderTexture.GetTemporary(rt.width, rt.height, 0, rt.format);
            post.SetVector("_Dir", new Vector4(1, 0)); Graphics.Blit(rt, t, post, 1);
            post.SetVector("_Dir", new Vector4(0, 1)); Graphics.Blit(t, rt, post, 1);
            RenderTexture.ReleaseTemporary(t);
        }

        // ---------- the air of a room ----------
        struct Mote { public Vector2 p, v; public float d, ph; public int size; }
        static readonly Mote[] motes = new Mote[64], flakes = new Mote[40]; static bool seeded; static int seededKind = -1;
        static Sprite fog, beam, mist; static float floorY; static Room floorOf;
        const int FOG_W = 256, FOG_H = 56;
        const float LANE = 190, FAR = .5f, SLANT = .445f; // shafts: one every LANE px on a plane sliding at FAR of the camera's speed; tan 24 deg

        static void Reseed(Vector2 c, float hw, float hh)
        {
            var r = new System.Random(G.room.W * 31 + G.room.H); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            for (int i = 0; i < motes.Length; i++)
            {
                bool near = i < 7; // a few big ones pass in front of everything
                var m = new Mote { p = c + new Vector2(R(-hw, hw), R(-hh, hh)), d = near ? R(1.25f, 1.6f) : R(.55f, 1), ph = R(0, 6.28f), size = near ? 2 : R(0, 1) < .25f ? 2 : 1 };
                m.v = kind switch { 0 => new Vector2(R(-5, 9), R(7, 24)), 1 => new Vector2(R(-4, 4), R(-3, 3)), _ => new Vector2(R(-16, -5), R(-22, -8)) };
                motes[i] = m;
            }
            for (int i = 0; i < flakes.Length; i++)
            {
                var f = new Mote { p = c + new Vector2(R(-hw, hw), R(-hh, hh)), d = R(1.05f, 1.35f), ph = R(0, 6.28f), size = R(0, 1) < .3f ? 2 : 1 };
                f.v = wx switch { 0 => new Vector2(R(-14, -6), R(-26, -14)), _ => new Vector2(R(-24, -14), R(-130, -85)) };
                flakes[i] = f;
            }
            seeded = true; seededKind = kind * 8 + wx;
        }

        /// Called every frame between Rooms.Draw and the props: the room's air, the player's own lamp, the shadows under feet.
        public static void Air(float dt)
        {
            if (!on || G.room == null) return;
            var c = Cam.View; float hh = G.VH / 2f + 8, hw = Mathf.Max(G.VW / 2f, Cam.cam.aspect * G.VH / 2f) + 8;
            if (!seeded || seededKind != kind * 8 + wx) Reseed(c, hw, hh);

            // motes: wrapped around the view; d < 1 hangs back with the scenery, d > 1 slides past in front
            for (int i = 0; i < motes.Length; i++)
            {
                var m = motes[i]; m.ph += dt;
                var at = Wrap(ref m, (m.v + new Vector2(Mathf.Sin(m.ph * 1.7f) * 6, kind == 1 ? Mathf.Cos(m.ph * 1.1f) * 3 : 0)) * dt, c, new Vector2(hw, hh));
                motes[i] = m;
                float tw = .55f + .45f * Mathf.Sin(m.ph * (kind == 0 ? 5 : 2) + i);
                Color col = kind == 0 ? Color.Lerp(air, Pal.Gold, tw * .6f) : air;
                bool near = m.d > 1.2f;
                // a mote drifting through a shaft catches its light
                float u = at.x + SLANT * (c.y + hh + 10 - at.y) - c.x * (1 - FAR) - 70, lit = Mathf.Clamp01(1 - Mathf.Abs(u - Mathf.Round(u / LANE) * LANE) / 34) * Mathf.Clamp01(shaft.a / .1f);
                float a = (near ? .5f : kind == 1 ? .45f : .8f) * tw * (1 + 2.2f * lit);
                Vector2 px = new(Mathf.Round(at.x), Mathf.Round(at.y));
                Draw.Quad(Draw.Px, px, new Vector2(m.size, m.size), near ? 58 : 17, col.A(a), add: true);
                if (kind == 0 && m.size == 2) Draw.Glow(px + Vector2.one, 7, col.A(.11f * tw), near ? 57 : 16); // hot embers glow
            }

            // weather: over the room (layer 18) but under the enemies (20), the player (30) and every shot (39-40), so it never hides a bullet
            if (wx == 1) // incense hanging in the nave: two bands tiled across the view, drifting against each other
                for (int band = 0; band < 2; band++)
                {
                    float off = Mathf.Repeat(time * (band == 0 ? 7 : -4) - c.x * (band == 0 ? .1f : .16f), FOG_W), y = Mathf.Round(c.y - 30 + band * 75 + 6 * Mathf.Sin(time * .3f + band * 2));
                    for (float x = Mathf.Floor((c.x - hw - off) / FOG_W) * FOG_W + off; x < c.x + hw; x += FOG_W)
                        Draw.Quad(fog, new Vector2(Mathf.Round(x), y), new Vector2(1, .8f), 18, fall.A(fall.a * (band == 0 ? 1 : .7f)), add: true);
                }
            else if (wx >= 0)
                for (int i = 0, n = wx == 0 ? 40 : 28; i < n; i++)
                {
                    var f = flakes[i]; f.ph += dt;
                    var at = Wrap(ref f, (f.v + new Vector2(wx == 0 ? Mathf.Sin(f.ph * 2.3f + i) * 10 : 0, 0)) * dt, c, new Vector2(hw, hh));
                    flakes[i] = f;
                    Vector2 px = new(Mathf.Round(at.x), Mathf.Round(at.y));
                    if (wx == 0) Draw.Quad(Draw.Px, px, new Vector2(f.size, 1), 18, fall.A(fall.a * (.6f + .4f * Mathf.Sin(f.ph * 3 + i)))); // ash tumbling down
                    else Draw.Quad(Draw.Px, px, new Vector2(1, f.size + 2), 18, fall.A(fall.a * (.6f + .4f * Mathf.Sin(f.ph * 9 + i))), add: true); // streaks, not dots: never mistaken for a shot
                }

            // depth haze over the backdrop plate (layer -100), under the tiles: pushes the far art back so the room reads first
            Draw.Quad(mist, c - new Vector2(hw, hh), new Vector2(2 * hw, 2 * hh / 64), -90, haze);

            // fog: two bands over the room's floor, drawn under the shade so lamps warm it
            if (floorOf != G.room)
            {
                floorOf = G.room; int tx = Mathf.Clamp(Mathf.FloorToInt(G.room.spawn.x / Room.T), 0, G.room.W - 1), y = 0;
                while (y < G.room.H && G.room.t[tx, y] == Room.SOLID) y++;
                floorY = y * Room.T;
            }
            if (c.y - hh < floorY + FOG_H)
                for (int band = 0; band < 2; band++)
                {
                    float off = Mathf.Repeat(time * (band == 0 ? 9 : -5) + c.x * (band == 0 ? .0f : .15f), FOG_W);
                    for (float x = Mathf.Floor((c.x - hw - off) / FOG_W) * FOG_W + off; x < c.x + hw; x += FOG_W)
                        Draw.Quad(fog, new Vector2(Mathf.Round(x), floorY - 6 + band * 5), Vector2.one, 14, Color.Lerp(air, Color.white, .35f).A(band == 0 ? .34f : .22f)).flipX = band == 1;
                }

            // shafts: anchored halfway between the backdrop and the room, breathing slowly
            if (shaft.a > .005f)
            {
                for (int n = Mathf.FloorToInt((c.x * FAR - hw - 150) / LANE); n * LANE + 70 < c.x * FAR + hw + 150; n++)
                {
                    float breath = .75f + .25f * Mathf.Sin(time * .6f + n * 2.1f);
                    Draw.Quad(beam, new Vector2(n * LANE + 70 + c.x * (1 - FAR), c.y + hh + 10), new Vector2(2.6f, 2.5f), 16, shaft.A(shaft.a * breath), -24, add: true);
                }
            }

            if (enter > 0) Draw.Light(G.room.spawn + Vector2.up * 24, 70 + 240 * (1 - enter), Pal.Gold.A(.8f * enter)); // the reveal spreads from the door you came in by
            if (clear > 0) Draw.Light(G.PC, 120 + 300 * (1 - clear), Pal.Gold.A(.6f * clear));
            if (!G.P.dead)
            {
                Draw.Light(G.PC, 92, new Color(1, .92f, .86f, .36f));
                Shadow(G.P.b);
            }
            foreach (var e in G.enemies) if (!e.dead) Shadow(e.b);
        }

        // moves m by `by` and wraps it around the view (half = half its size); returns where it draws: d < 1 hangs back, d > 1 slides past in front
        static Vector2 Wrap(ref Mote m, Vector2 by, Vector2 c, Vector2 half)
        {
            m.p += by;
            Vector2 at = m.p + c * (1 - m.d), rel = at - (c - half);
            var w = new Vector2(Mathf.Repeat(rel.x, 2 * half.x), Mathf.Repeat(rel.y, 2 * half.y)) - rel; m.p += w; return at + w;
        }

        // a dark oval on the floor under a body, fading as it rises
        static void Shadow(Body b)
        {
            var r = G.room; int tx = Mathf.FloorToInt(b.p.x / Room.T), ty = Mathf.FloorToInt((b.p.y + 1) / Room.T);
            for (int y = ty; y >= ty - 4; y--)
            {
                byte k = r.At(tx, y - 1); if (k != Room.SOLID && k != Room.PLAT) continue;
                float gy = y * Room.T, up = b.p.y - gy; if (up < -2 || up > 64) return;
                float fade = 1 - Mathf.Clamp01(up / 64);
                Draw.Quad(Draw.Disk, new Vector2(Mathf.Round(b.p.x), gy), new Vector2(Mathf.Round(b.w * (.9f + .5f * fade) + 4) / 32f, 3 / 32f), 16, new Color(.03f, 0, .04f, .42f * fade));
                return;
            }
        }

        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        // value noise that tiles every `period` cells along x
        static float Noise(float x, float y, int period)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = ((xi % period) + period) % period, x1 = (x0 + 1) % period;
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, yi), Hash(x1, yi), fx), Mathf.Lerp(Hash(x0, yi + 1), Hash(x1, yi + 1), fx), fy);
        }
        static void BuildFog()
        {
            var t = new Texture2D(FOG_W, FOG_H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < FOG_H; y++)
                for (int x = 0; x < FOG_W; x++)
                {
                    float n = Noise(x / 32f, y / 14f, 8) * .65f + Noise(x / 12.8f, y / 7f, 20) * .35f;
                    float fall = 1 - y / (float)FOG_H; // thick on the floor, gone at the top
                    float a = Mathf.Clamp01((n - .3f) * 1.8f) * fall * fall * Mathf.Clamp01(y / 5f + .4f);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Floor(a * 5) / 5)); // stepped, so the fog is pixel art too
                }
            t.Apply(); fog = Sprite.Create(t, new Rect(0, 0, FOG_W, FOG_H), Vector2.zero, 1);
        }
        static void BuildHaze()
        {
            var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) { float d = (y / 63f - .36f) / .3f; t.SetPixel(0, y, new Color(1, 1, 1, .3f + .7f * Mathf.Exp(-d * d))); } // thickest on the horizon
            t.Apply(); mist = Sprite.Create(t, new Rect(0, 0, 1, 64), Vector2.zero, 1);
        }
        static void BuildShaft()
        {
            var t = new Texture2D(32, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 32; x++)
                {
                    float across = 1 - Mathf.Abs(x - 15.5f) / 15.5f, along = y / 127f; // bright where it enters at the top, spent at the floor
                    t.SetPixel(x, y, new Color(1, 1, 1, across * across * along * along * (3 - 2 * along)));
                }
            t.Apply(); beam = Sprite.Create(t, new Rect(0, 0, 32, 128), new Vector2(.5f, 1), 1);
        }
    }
}
