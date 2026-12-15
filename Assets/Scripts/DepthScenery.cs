using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Hell
{
    /// One full-frame backdrop plate per theme, with overscan for camera drift and hit shake.
    internal static class DepthScenery
    {
        static readonly string[] PlateNames = { "ash", "palace", "rift" };
        static readonly Sprite[] Plates = new Sprite[PlateNames.Length];
        const float FarTravel = 26; // px the plate slides at most: small, so the backdrop stays calm
        static bool loaded;
        static Room room;
        static Vector2 drift;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            for (int i = 0; i < Plates.Length; i++) { int k = i; LoadSprite(PlateNames[i], s => Plates[k] = s); }
        }

        static void LoadSprite(string name, System.Action<Sprite> done)
        {
            // WebGL: StreamingAssets is a URL, so fetch it. Until it arrives, Rooms draws its older backdrop.
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                var request = UnityWebRequest.Get(Application.streamingAssetsPath + "/Depth/" + name + ".png");
                request.SendWebRequest().completed += _ =>
                {
                    if (request.result == UnityWebRequest.Result.Success) done(Decode(request.downloadHandler.data));
                    else Debug.LogError($"Depth plate {name}: {request.error}");
                    request.Dispose();
                };
                return;
            }
            string path = Path.Combine(Application.streamingAssetsPath, "Depth", name + ".png");
            if (File.Exists(path)) done(Decode(File.ReadAllBytes(path)));
        }

        static Sprite Decode(byte[] png)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; // pixel-art plates: keep the pixels sharp
            if (texture.LoadImage(png, true)) return MakeSprite(texture);
            Object.Destroy(texture);
            return null;
        }

        static Sprite MakeSprite(Texture2D texture) =>
            Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);

        public static Texture2D MapPlate(int theme)
        {
            Load();
            return Plates[theme - 1] != null ? Plates[theme - 1].texture : null;
        }


        static Vector2 Shift(float travel) => new(drift.x * travel, drift.y * travel * .23f);
        internal static float PlateScreenX => -Shift(FarTravel).x;

        public static bool DrawWorld(int theme, float halfWidth)
        {
            Load();
            int palette = theme - 1;
            if (Plates[palette] == null) return false;

            var camera = Cam.View;
            var current = G.room;
            // Drift by the player's room position, so fixed-camera arenas still move the plate a little.
            float horizontalReach = Mathf.Max(1, current.PxW / 2f - 24);
            Vector2 target = new(
                Mathf.Clamp((G.PC.x - current.PxW / 2f) / horizontalReach, -1, 1),
                Mathf.Clamp((G.PC.y - camera.y + 94f) / 104f, -1, 1));
            if (room != current) { room = current; drift = target; }
            else
            {
                float elapsed = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
                drift = Vector2.Lerp(drift, target, 1f - Mathf.Exp(-5f * elapsed));
            }

            float width = halfWidth * 2f;
            float height = G.VH;
            Vector2 framing = theme == 1 ? new Vector2(11, -10) : Vector2.down * 4;
            Vector2 center = camera - Shift(FarTravel) + framing, size = new(width + 2 * (FarTravel + 23), height + 66);
            Draw.Bitmap(Plates[palette], center, size, -100, Hub.on ? new Color(1, .9f, .8f) : Color.white); // home: the palace plate in warm lamplight, not the storm
            Life(theme, center, size);
            return true;
        }

        // Light that lives in the plate (layer -99: over the art, under Look's haze and the tiles). Points are plate px from its top-left (512x288).
        static void Life(int theme, Vector2 center, Vector2 size)
        {
            float t = G.time, k = size.x / 512;
            Vector2 At(float x, float y) => center + new Vector2((x / 512 - .5f) * size.x, (.5f - y / 288) * size.y);
            float Flick(float seed) => .75f + .15f * Mathf.Sin(t * 11 + seed * 3.1f) + .1f * Mathf.Sin(t * 23 + seed);
            switch (theme)
            {
                case 1: // the eclipse's corona breathes, the far horizon smoulders
                    Draw.Glow(At(137, 59), 44 * k * (1 + .07f * Mathf.Sin(t * .9f)), new Color(1, .34f, .12f, .32f), -99);
                    Draw.Glow(At(300, 140), 230 * k, new Color(1, .4f, .15f, .1f + .03f * Mathf.Sin(t * .5f)), -99);
                    break;
                case 2: // gold through the rose window; the nave's candles and censers flicker
                    Draw.Glow(At(257, 48), 48 * k, new Color(1, .8f, .45f, .16f + .04f * Mathf.Sin(t * .7f)), -99);
                    Draw.Glow(At(258, 192), 26 * k, new Color(1, .7f, .3f, .22f * Flick(1)), -99);
                    Draw.Glow(At(80, 200), 14 * k, new Color(1, .62f, .25f, .3f * Flick(2)), -99);
                    Draw.Glow(At(432, 200), 14 * k, new Color(1, .62f, .25f, .3f * Flick(3)), -99);
                    Draw.Glow(At(80, 136), 12 * k, new Color(1, .45f, .18f, .28f * Flick(4)), -99);
                    Draw.Glow(At(428, 136), 12 * k, new Color(1, .45f, .18f, .28f * Flick(5)), -99);
                    break;
                case 3: // embers in the hanging censers; now and then lightning behind the throne's stair (not at home)
                    Color censer = Hub.on ? new Color(1, .62f, .28f) : new Color(.85f, .6f, 1); // home's censers burn gold, the storm's violet
                    Draw.Glow(At(80, 138), 12 * k, censer.A(.22f * Flick(6)), -99);
                    Draw.Glow(At(428, 138), 12 * k, censer.A(.22f * Flick(7)), -99);
                    if (Hub.on) break;
                    const float EVERY = 6.5f;
                    float slot = Mathf.Floor(t / EVERY), s = t - slot * EVERY - 3 * Mathf.Repeat(Mathf.Sin(slot * 12.9898f) * 43758.55f, 1);
                    float flash = s >= 0 && s < .08f ? 1 : s >= .16f && s < .34f ? .6f * (1 - (s - .16f) / .18f) : 0; // a strike, then a fading echo
                    if (flash > 0)
                    {
                        Draw.Glow(At(256, 70), 190 * k, new Color(.8f, .75f, 1, .32f * flash), -99);
                        Draw.Light(At(256, 40), 300 * k, new Color(.75f, .72f, 1, .3f * flash)); // the strike lights the scenery for a blink
                    }
                    break;
            }
        }
    }
}

