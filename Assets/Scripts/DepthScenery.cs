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
            Draw.Bitmap(Plates[palette], camera - Shift(FarTravel) + framing,
                new Vector2(width + 2 * (FarTravel + 23), height + 66), -100, Color.white);
            return true;
        }
    }
}

