// Reticle: the aim cursor. Replaces the system cursor while the game is being played; menus get the normal one back.
using UnityEngine;
namespace Hell
{
    public static class Reticle
    {
        const float GAP = 5, ARM = 7, W = 2, KICK = 5, KICK_T = .12f; // UI points: gap around the dot, arm length and width, how far the arms open on a click
        static readonly Color INK = new(.08f, .035f, .055f, .9f);
        static float pressed = -9;

        static bool Playing => G.room != null && G.modal == null && !G.P.dead && Application.isFocused;

        /// Drawn last, over the HUD.
        public static void OnGUI()
        {
            Cursor.visible = !Playing;
            if (!Playing || Bosses.Intro || Event.current.type != EventType.Repaint) return;
            Ui.Begin();
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(2) || Input.GetKeyDown(KeyCode.F)) pressed = Time.unscaledTime;
            float gap = GAP + KICK * Mathf.Clamp01(1 - (Time.unscaledTime - pressed) / KICK_T);
            var m = Ui.Mouse; m = new Vector2(Mathf.Round(m.x), Mathf.Round(m.y));
            for (int pass = 0; pass < 2; pass++) // dark outline first, then the gold
            {
                float o = pass == 0 ? 1 : 0; var c = pass == 0 ? INK : Pal.Gold;
                Bar(m.x - gap - ARM, m.y - W / 2, ARM, W, o, c); Bar(m.x + gap, m.y - W / 2, ARM, W, o, c);
                Bar(m.x - W / 2, m.y - gap - ARM, W, ARM, o, c); Bar(m.x - W / 2, m.y + gap, W, ARM, o, c);
                Bar(m.x - W / 2, m.y - W / 2, W, W, o, pass == 0 ? INK : Color.white);
            }
            float cd = Player.DashCd01; // dash cooldown under the cursor, where the eyes are; gone when the dash is ready
            if (cd < 1) { var r = new Rect(m.x - 8, m.y + GAP + KICK + ARM + 3, 16, 2); Bar(r.x, r.y, r.width, r.height, 1, INK); Ui.Box(new Rect(r.x, r.y, Mathf.Round(r.width * cd), r.height), Pal.Pink); }
        }
        static void Bar(float x, float y, float w, float h, float outline, Color c) => Ui.Box(new Rect(x - outline, y - outline, w + 2 * outline, h + 2 * outline), c);
    }
}
