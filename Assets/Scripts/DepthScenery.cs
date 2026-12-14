using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Hell
{
    /// World-space backdrop sprites with overscan for camera movement and hit shake.
    internal static class DepthScenery
    {
        static readonly string[] PlateNames = { "ash", "palace", "rift" };
        static readonly Sprite[] Plates = new Sprite[PlateNames.Length];
        static readonly Color[] MistColors = { new(.77f, .39f, .38f), new(.92f, .48f, .29f), new(.59f, .50f, .87f) };
        static readonly Color[] StoneColors = { new(1f, .86f, .81f), new(1f, .93f, .86f), new(.77f, .83f, 1f) };
        static readonly Color[] EmberColors = { new(1f, .49f, .24f), new(1f, .65f, .33f), new(.65f, .65f, 1f) };
        static readonly Color[] BridgeColors = { new(.79f, .59f, .57f, .76f), new(.76f, .59f, .54f, .62f), new(.64f, .63f, .86f, .66f) };
        const float FarTravel = 26, MiddleTravel = 14, NearTravel = 5; // px each layer slides at most: small, so the backdrop stays calm
        static Sprite bridge, ruins, mist;
        static bool loaded;
        static Room room;
        static Vector2 drift;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            for (int i = 0; i < Plates.Length; i++) { int k = i; LoadSprite(PlateNames[i], s => Plates[k] = s); }
            LoadSprite("bridge", s => bridge = s);
            LoadSprite("ruins", s => ruins = s);

            // A soft, bounded veil. Its clear edges let both copies drift across the plate without a seam.
            const int width = 256, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (width - 1f), v = y / (height - 1f);
                float edge = Mathf.SmoothStep(0, 1, Mathf.Min(u, 1 - u) * 8f);
                float strata = Mathf.Sin(v * Mathf.PI);
                float noise = Mathf.PerlinNoise(u * 6f + 2.3f, v * 3f + .7f) * .72f +
                    Mathf.PerlinNoise(u * 14f, v * 6f + 5f) * .28f;
                float alpha = edge * strata * strata * Mathf.InverseLerp(.21f, .75f, noise);
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            mist = MakeSprite(texture);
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
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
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
        internal static Vector3 LayerScreenX => new(-Shift(FarTravel).x, -Shift(MiddleTravel).x, -Shift(NearTravel).x);
        internal static bool HasSeparatedScenery => bridge != null && ruins != null;

        public static bool DrawWorld(int theme, float halfWidth)
        {
            Load();
            int palette = theme - 1;
            if (Plates[palette] == null) return false;

            var camera = Cam.View;
            var current = G.room;
            // Use the player's room position so fixed-camera arenas still expose the speed difference.
            // Work in screen space relative to the camera to keep the nearest art the slowest on screen.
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
            Draw.Bitmap(Plates[palette], camera - Shift(FarTravel) + framing,
                new Vector2(width + 2 * (FarTravel + 23), height + 66), -100, Color.white);

            var color = MistColors[palette];
            float time = G.time;
            Draw.Bitmap(mist, camera - Shift(43) + new Vector2(34 + Mathf.Sin(time * .17f) * 80, -42),
                new Vector2(width * 1.24f, 104), -96, color.A(.29f));
            if (bridge != null)
                Draw.Bitmap(bridge, camera - Shift(MiddleTravel) + Vector2.down * 13,
                    new Vector2(width + 82, 218), -93, BridgeColors[palette]);
            Draw.Bitmap(mist, camera - Shift(19) + new Vector2(-48 + Mathf.Cos(time * .13f) * 85, -95),
                new Vector2(width * 1.35f, 83), -91, color.A(.24f));
            if (ruins != null)
                Draw.Bitmap(ruins, camera - Shift(NearTravel) + new Vector2(theme == 1 ? -9 : 0, 7),
                    new Vector2(width + 38, height + 23), -87, StoneColors[palette].A(theme == 2 ? .93f : .86f));

            // A shallow cloud of motes above the main combat lane.
            for (int i = 0; i < 25; i++)
            {
                float x = Mathf.Repeat(i * .618034f + time * (.010f + i % 5 * .002f), 1);
                float y = Mathf.Repeat(i * .414214f + time * (.012f + i % 4 * .002f), 1);
                float alpha = Mathf.Sin(y * Mathf.PI) * (.22f + .12f * Mathf.Sin(time * 1.8f + i));
                Vector2 position = camera + new Vector2((x - .5f) * (width + 64), -57 + y * 164);
                bool near = i % 6 == 0;
                position -= Shift(near ? NearTravel : MiddleTravel);
                Draw.Rect(new Rect(position.x, position.y, near ? 2 : 1, near ? 2 : 1),
                    EmberColors[palette].A(alpha), near ? 16 : -82);
            }
            return true;
        }
    }
}

