// QA hooks (coordinator owns this file).
// HellCoup.exe -autoshot <prefix> : plays with a simple bot and saves stills plus runs of consecutive frames (<prefix>_mvNN.png), then quits.
//   The bot run also saves 8 frames, 3 apart, of the first melee hit (<prefix>_ml0..7.png) and of the first active skill (<prefix>_ac0..7.png).
//   The bot enters the throne room first (<prefix>_hub0.png) and walks out of its door. It saves under its own PlayerPrefs key, wiped at launch unless -qakeep is given (to check that a save survives a restart).
//   -qafloor 7 = hub still mode: growth bought up to every room stage (<prefix>_hub1..N.png), the growth screen (_grow), a run's start stats, the summary (_sum).
//   -qafloor 8 = still mode: dizzy + tax curses, prices logged before and after, rift room, one dash, <prefix>_dz0..5.png. -qafloor 9 = rift room still.
//   -qafloor 12 = the three scripted rooms walked by the bot (L<n>_enter, _wave1_NNN, _sealed, _routeNNN, _gate, _wave2_NNN, _clear, _walkNNN, _door, _exitNNN, L1_forge),
//   then the fast lanes (L1_fastNNN, L2_fastNNN, L2_fastgate). Checks log as "QA melee PASS/FAIL"; a bot fight that times out logs TIMEOUT and removes the rest.
// WebGL: the same flags as a URL query (index.html?autoshot=web&qafloor=12). Stills are offscreen 960x540 and go to the console as "QA png <file> <base64>"; Application.Quit does nothing there.
// F9 (debug): panel to jump to any floor or room type.
// F-keys while playing (debug): F1 blood +100, F2 tarot pick, F3 relic pick, F4 invulnerable, F5 kill all, F6 full heal.
using System.Collections;
using UnityEngine;
namespace Hell
{
    public class Qa : MonoBehaviour
    {
        static string prefix; static bool god, panel, mlDone, acDone; static int qfloor, lastShot, hitPrev; static float acPrev; int tick;
        string burst; int burstI, burstAt; // a run of frames being saved (ml / ac)
        public static void Init()
        {
            var a = Web ? WebArgs() : System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) { if (a[i] == "-autoshot") prefix = a[i + 1]; if (a[i] == "-qafloor") qfloor = int.Parse(a[i + 1]); }
            var q = new GameObject("Qa").AddComponent<Qa>(); DontDestroyOnLoad(q.gameObject);
            if (prefix != null) { Hub.key = "hellcoup_meta_melee_proto_qa"; if (System.Array.IndexOf(a, "-qakeep") < 0) PlayerPrefs.DeleteKey(Hub.key); Time.captureFramerate = 60; q.StartCoroutine(q.Run()); }
        }
        static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
        // index.html?autoshot=web&qafloor=12&qakeep -> the same flags as the exe command line
        static string[] WebArgs()
        {
            var a = new System.Collections.Generic.List<string> { "" };
            int q = Application.absoluteURL.IndexOf('?');
            if (q >= 0)
                foreach (var kv in Application.absoluteURL.Substring(q + 1).Split('#')[0].Split('&'))
                {
                    var p = kv.Split('=');
                    a.Add("-" + p[0]);
                    if (p.Length > 1) a.Add(System.Uri.UnescapeDataString(p[1]));
                }
            return a.ToArray();
        }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9)) panel = !panel;
            if (god) G.P.inv = .19f; // .19 keeps the blink phase on 'visible'
            if (G.room == null) return;
            if (prefix != null && Inp.bot != null)
            {
                // only on the frame it happens, and one burst at a time, so frame 0 is always the event itself
                if (!mlDone && burst == null && Melee.hits > hitPrev) { mlDone = true; burst = "ml"; burstI = 0; burstAt = 0; }
                else if (!acDone && burst == null && Actives.cd > acPrev + 1) { acDone = true; burst = "ac"; burstI = 0; burstAt = 0; }
                acPrev = Actives.cd; hitPrev = Melee.hits;
            }
            if (Input.GetKeyDown(KeyCode.F1)) G.P.blood += 100;
            if (Input.GetKeyDown(KeyCode.F2)) Items.OpenTarotPick();
            if (Input.GetKeyDown(KeyCode.F3)) Items.OpenRelicPick();
            if (Input.GetKeyDown(KeyCode.F4)) god = !god;
            if (Input.GetKeyDown(KeyCode.F5)) KillAll();
            if (Input.GetKeyDown(KeyCode.F6)) Player.Heal(99);
        }
        // after the coroutines: Unity keeps one screenshot per frame, so a burst frame waits if Run() took a still this frame
        void LateUpdate()
        {
            if (burst == null || Time.frameCount < burstAt || Time.frameCount == lastShot) return;
            Shot(burst + burstI); burstAt = Time.frameCount + 3; if (++burstI == 8) burst = null;
        }
        // F9 debug panel: teleport by floor and by room type
        void OnGUI()
        {
            if (!panel) return;
            Ui.Begin();
            GUI.Box(new Rect(8, 90, 420, 128), "디버그 이동 (F9)");
            GUI.Label(new Rect(16, 116, 40, 24), "층");
            for (int i = 1; i <= G.LAST; i++)
                if (GUI.Button(new Rect(12 + i * 48, 114, 44, 26), i.ToString())) { Go(); G.floor = i; Rooms.StartFloor(); }
            GUI.Label(new Rect(16, 148, 40, 24), "방");
            for (int i = 0; i <= (int)RoomType.Boss; i++)
                if (GUI.Button(new Rect(60 + i % 4 * 90, 146 + i / 4 * 30, 86, 26), RoomInfo.Label((RoomType)i))) { Go(); Rooms.DebugEnter((RoomType)i); }
            GUI.matrix = Matrix4x4.identity;
        }
        static void Go() { if (G.room == null || G.modal == Modal.Title || G.modal == Modal.Dead || G.modal == Modal.Win) G.NewRun(); G.modal = null; }
        static void KillAll() { foreach (var e in G.enemies.ToArray()) e.Hurt(1e9f, Vector2.zero); }
        static void Shot(string name)
        {
            lastShot = Time.frameCount;
            string path = prefix + "_" + name + ".png";
            if (qfloor < 10 && !Web) { ScreenCapture.CaptureScreenshot(path); return; }

            // A test run in an invisible window still renders gameplay into an offscreen target.
            var camera = Cam.cam;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(960, 540, 24);
            camera.targetTexture = target;
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                // a browser has no folder to write to: the page's console carries the PNG (first line: "QA png <file> <base64>")
                if (Web) Debug.Log("QA png " + path + " " + System.Convert.ToBase64String(image.EncodeToPNG()));
                else System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
            }
        }
        void Log(string s) => Debug.Log($"QA {s} t={G.time:F1} floor={G.floor} room={G.room?.type} {Rooms.roomNo}/{Rooms.roomCount} pos={G.P.b.p} hp={G.P.hp} blood={G.P.blood} en={G.enemies.Count} shots={Shots.all.Count} modal={G.modal}");
        IEnumerator Frames(string name, int n) { for (int i = 0; i < n; i++) { Shot(name + i.ToString("00")); yield return null; } }
        static void Prices() => Debug.Log($"QA shopMul={Items.S.shopMul} rift={Items.RiftCost} altar={Items.AltarCost}");
        IEnumerator Wait(float s) { int n = Mathf.CeilToInt(s * 60); for (int i = 0; i < n; i++) yield return null; }
        // the bot steers by where it wants to go: undo the reversed-steering curse that Player applies to Inp.x
        static void Steer(float x) => Inp.x = Items.HasCurse("back") ? -x : x;
        // walk toward the nearest enemy (or right), aim at it, fire, hop and dash now and then
        void Bot()
        {
            tick++;
            var e = Shots.Nearest(G.P.b.C);
            float dx = e != null ? e.C.x - G.P.b.C.x : 1;
            Steer(e != null && Mathf.Abs(dx) < 60 ? 0 : Mathf.Sign(dx));
            if (e != null) G.P.aim = (e.C - G.P.b.C).normalized; else G.P.aim = Vector2.right;
            Inp.fire = true; if (tick % 20 == 1) Inp.fireDown = true;
            Inp.jumpHeld = tick % 50 < 18; if (tick % 50 == 0 || G.P.b.wallL || G.P.b.wallR) Inp.jump = true;
            if (tick % 140 == 70) Inp.dash = true;
            if (tick % 45 == 10 && e != null && Mathf.Abs(dx) < 50) Inp.melee = true;
            if (e != null && Mathf.Abs(dx) < 70 && Actives.cd <= 0) Inp.active = true; if (tick % 400 == 200) Inp.swap = true;
        }
        // until the room changes or the timeout: take the first node of the map scene, the first option of any pick
        IEnumerator PassModals(Room r, int room, bool shoot, float timeout)
        {
            float t0 = G.time;
            while (G.room == r && G.time - t0 < timeout)
            {
                if (G.modal == Modal.Map) { yield return Wait(.5f); Shot("map" + room); yield return null; NodeMap.Choose(0); while (NodeMap.InScene) yield return null; continue; }
                if (G.modal == Modal.Pick) { if (shoot) { Shot("pickdoor" + room); yield return Wait(.2f); } Items.Choose(0); G.modal = null; }
                yield return null;
            }
        }
        static void HubLog(string s) => Debug.Log($"QA hub {s} crowns={Hub.M.crowns} total={Hub.Total} stage={Hub.Stage} lv={string.Join(",", Hub.M.lv)} dmg={Items.S.dmg} maxHp={G.P.maxHp}");
        // -qafloor 7: buy round-robin until every stage of the room has shown, then one run to prove the levels act, then die for the summary
        IEnumerator HubStills()
        {
            Hub.M.crowns = 2000; float dmg0 = Items.S.dmg; int hp0 = G.P.maxHp; HubLog("granted");
            for (int i = 0, guard = 0; Hub.Stage < Hub.STAGES.Length && guard < 200; i++, guard++)
            {
                int st = Hub.Stage; if (G.modal != Modal.Grow) { Hub.Open(); yield return null; }
                Hub.Buy(i % Hub.UPS.Length);
                if (Hub.Stage == st) continue;
                yield return new WaitForSecondsRealtime(1.2f); HubLog("stage"); Shot("hub" + Hub.Stage); yield return null;
            }
            Hub.Open(); yield return new WaitForSecondsRealtime(.5f); Hub.Buy(0); yield return new WaitForSecondsRealtime(.3f); Shot("grow"); yield return null; HubLog("grow");
            G.NewRun(); yield return Wait(.5f);
            Debug.Log($"QA hub run S.dmg {dmg0}->{Items.S.dmg} maxHp {hp0}->{G.P.maxHp} hp={G.P.hp} blood={G.P.blood} shards={Items.shards} bench={Items.benchId}:{Items.benchUp} dashCdMul={Items.S.dashCdMul} shopMul={Items.S.shopMul}");
            // the angel statue: one grade up for shards, then the benched relic broken down
            int up0 = Items.relicUp, sh0 = Items.shards; Items.OpenForge(); yield return Wait(.3f); Shot("forge"); yield return null; Items.Choose(0);
            int sh1 = Items.shards; Items.OpenForge(); Items.Choose(1);
            Debug.Log($"QA forge relicUp {up0}->{Items.relicUp} shards {sh0}->{sh1}, scrap bench={Items.benchId ?? "none"} shards {sh1}->{Items.shards} modal={G.modal}");
            G.floor = 3; Hub.kills = 37; Hub.bosses = 2; // a made-up tally so the summary has every line
            Player.Hurt(99, G.PC); Debug.Log($"QA hub revive hp={G.P.hp} dead={G.P.dead}"); G.P.inv = 0; Player.Hurt(99, G.PC);
            while (G.modal != Modal.Dead) yield return null;
            yield return new WaitForSecondsRealtime(4f); Shot("sum"); yield return null;
            HubLog("banked " + Hub.earned); Application.Quit();
        }
        static void CheckMelee(bool ok, string label)
        {
            if (ok) Debug.Log("QA melee PASS " + label);
            else Debug.LogError("QA melee FAIL " + label);
        }

        IEnumerator MeleePrototype()
        {
            G.NewRun();
            CheckMelee(G.room.type == RoomType.Fight && NodeMap.Current.Row == 0 && G.enemies.Count == 1,
                "new run immediately enters a normal fight");
            G.NewRun(true);
            G.P.b.p = G.room.exit;
            yield return Wait(.45f);
            CheckMelee(!Rooms.Leaving && G.modal == null && Hub.on, "standing at a door does not move rooms");
            Inp.bot = () => Inp.interact = true;
            yield return Wait(.6f);
            Inp.bot = null;
            CheckMelee(!Hub.on && G.room.meleeEncounter == 1 && G.enemies.Count == 1,
                "interacting with the hub door starts at the first fight");
            KillAll();
            yield return Wait(.1f);
            CheckMelee(!G.room.cleared && G.enemies.Exists(e => !e.dead && e.kind == "blade"), "reinforcement before clear");
            KillAll();
            yield return Wait(.15f);
            CheckMelee(G.room.PxH > G.VH * 2 && G.room.fightWave == 1 && !G.room.cleared && G.modal == null,
                "the vertical entry room remains locked after the bottom fight");
            G.P.b.p = Room.Feet(25, 1);
            yield return Wait(.17f);
            CheckMelee(G.room.fightWave == 1, "horizontal progress cannot trigger the upper fight");
            G.P.b.p = G.room.spawn;
            god = true;
            yield return Route(Routes[0], "starting", "vertical");
            god = false;
            G.P.inv = 0;
            CheckMelee(G.room.fightWave == 2 && G.enemies.Count >= 2 && !G.room.cleared,
                "upper fight begins after climbing");
            KillAll();
            yield return Wait(.15f);
            CheckMelee(G.modal == Modal.Pick && Items.pick.Count == 2, "two melee rewards after both fights");
            Shot("reward");
            yield return null;
            Items.Choose(0);
            CheckMelee(Items.relicId == "daggers" && Items.benchId == "light", "equip daggers and retain crescent");
            Rooms.EnterChoice(0);
            CheckMelee(G.room.type == RoomType.Start, "forge rest remains available after the first fight");
            Rooms.EnterChoice(0);
            Rooms.EnterChoice(0);
            yield return Wait(.65f);
            CheckMelee(G.room.meleeEncounter == 2, "second encounter after optional node");

            G.enemies.Clear();
            bool allAttacksInterrupted = true;
            foreach (string kind in Enemies.KINDS)
            {
                var creature = Enemies.Spawn(kind, new Vector2(215, 16));
                creature.state = 1;
                creature.Hurt(1, Vector2.right);
                allAttacksInterrupted &= creature.state == 3 && creature.stun > .2f;
            }
            CheckMelee(allAttacksInterrupted, "every normal creature can be staggered during its attack tell");
            G.enemies.Clear();
            Shots.Clear();
            G.P.b.p = new Vector2(87, 16);
            int souls = G.P.hp;
            var swallowed = Enemies.Bullet(G.PC + Vector2.right * 29, Vector2.left * 720);
            bool expired = false;
            swallowed.onDie = _ => expired = true;
            Inp.bot = () => { Inp.x = 1; Inp.dash = true; };
            yield return Frames("dash", 8);
            Inp.bot = null;
            yield return Wait(.15f);
            CheckMelee(swallowed.dead && !expired && G.P.hp == souls, "dash absorbs a crossing bullet without damage or expiry effects");
            var unprotected = Enemies.Bullet(G.PC, Vector2.zero);
            yield return Wait(.10f);
            CheckMelee(unprotected.dead && G.P.hp == souls - 1, "normal projectile hits still damage outside the dash");

            var guard = Enemies.Spawn("guard", new Vector2(260, 16));
            guard.face = -1;
            guard.stun = 1;
            Shots.Add(new Shot { p = guard.C - Vector2.right * 20, v = Vector2.right * 240, dmg = 30, life = .15f });
            yield return Wait(.18f);
            CheckMelee(guard.hp == guard.maxHp, "guard blocks a frontal projectile");
            Shots.Add(new Shot { p = guard.C + Vector2.right * 20, v = Vector2.left * 240, dmg = 30, life = .15f });
            yield return Wait(.18f);
            CheckMelee(guard.hp < guard.maxHp, "guard takes a projectile from behind");
            G.enemies.Clear();
            var blade = Enemies.Spawn("blade", new Vector2(170, 16));
            blade.stun = 2;
            G.P.b.p = new Vector2(150, 16);
            G.P.b.v = Vector2.zero;
            Items.S.crit = 0;
            var hitTimes = new System.Collections.Generic.List<float>();
            float secondHitX = 0;
            System.Action<Enemy, float, Hell.Shot> logHit = (enemy, damage, shot) =>
            {
                if (enemy != blade) return;
                hitTimes.Add(G.time);
                if (hitTimes.Count == 2) secondHitX = G.P.b.p.x;
            };
            G.OnHit += logHit;
            Inp.bot = () => { Inp.fire = true; G.P.aim = (blade.C - G.PC).normalized; };
            yield return Frames("daggers", 47);
            Inp.bot = null;
            G.OnHit -= logHit;
            CheckMelee(blade.dead && hitTimes.Count == 3 && Mathf.Abs(G.P.b.p.x - secondHitX) < 1f &&
                G.P.b.p.x < blade.b.p.x, "twin-sword finisher kills without moving through the enemy");
            CheckMelee(hitTimes.Count == 3 && hitTimes[1] - hitTimes[0] >= .25f &&
                hitTimes[2] - hitTimes[1] >= .25f, $"dagger hits have a readable interval ({string.Join(",", hitTimes)})");

            Items.OpenMeleePick();
            if (G.modal == Modal.Pick) Items.Choose(0);
            CheckMelee(Items.relicId == "maul", "equip maul");
            Items.S.crit = 0;
            Weapons.Reset();
            G.enemies.Clear();
            blade = Enemies.Spawn("blade", new Vector2(220, 16));
            blade.stun = 2;
            G.P.b.p = new Vector2(190, 16);
            Inp.bot = () => { Inp.fire = true; G.P.aim = Vector2.right; };
            yield return Wait(.45f);
            Inp.bot = null;
            CheckMelee(!blade.dead && blade.hp < blade.maxHp, "maul does not one-shot without a wall");
            Weapons.Reset();
            G.enemies.Clear();
            float rightWall = G.room.PxW - Room.T;
            blade = Enemies.Spawn("blade", new Vector2(rightWall - 39, 16));
            blade.stun = 2;
            G.P.b.p = new Vector2(rightWall - 68, 16);
            Inp.bot = () => { Inp.fire = true; G.P.aim = Vector2.right; };
            yield return Frames("maul", 28);
            Inp.bot = null;
            CheckMelee(blade.dead && blade.b.p.x > rightWall - 12, $"one maul attack with wall impact (x={blade.b.p.x:F1}, hp={blade.hp:F1})");

            Weapons.Reset();
            G.enemies.Clear();
            guard = Enemies.Spawn("guard", new Vector2(rightWall - 40, 16));
            guard.hp = guard.maxHp = 900;
            guard.stun = 3;
            G.P.b.p = new Vector2(rightWall - 56, 16);
            Inp.bot = () => { Inp.fire = true; G.P.aim = Vector2.right; };
            yield return Wait(.5f);
            float afterSwing = guard.hp;
            yield return Wait(.29f);
            CheckMelee(afterSwing < guard.maxHp && guard.hp == afterSwing, "maul recovery prevents another immediate attack");
            yield return Wait(.45f);
            CheckMelee(guard.hp < afterSwing, "maul can swing again after recovery");
            Inp.bot = null;
            Rooms.EnterChoice(0);
            Rooms.EnterChoice(0);
            yield return Wait(.65f);
            CheckMelee(G.room.meleeEncounter == 3 && G.enemies.Exists(e => e.kind == "hound") &&
                G.room.spawn.y - G.room.exit.y > G.VH, "third encounter descends through a full camera height");
            Shot("hound");
            yield return Wait(.3f);
            Application.Quit();
        }

        // Bot routes through the scripted rooms in Rooms.cs (AshStair, BrokenStair, Sluice), unmirrored tile coordinates:
        // take-off column, landing column, landing standing row, and how: j jump, d jump + air jump, w walk off the edge, p drop through.
        static readonly (int take, int land, int row, char how)[][] Routes =
        {
            new[] { (8, 9, 4, 'j'), (7, 3, 7, 'j'), (5, 9, 10, 'j'), (8, 3, 13, 'j'), (5, 9, 16, 'j'), (9, 9, 21, 'd') },
            new[] { (29, 29, 4, 'j'), (29, 29, 7, 'j'), (29, 29, 10, 'j'), (23, 20, 13, 'j'), (18, 15, 16, 'j'), (13, 10, 19, 'j'), (8, 5, 22, 'j'), (4, 4, 25, 'j') },
            new[] { (27, 27, 21, 'p'), (24, 21, 16, 'w'), (10, 7, 11, 'w'), (7, 12, 6, 'w'), (13, 13, 1, 'p') },
        };
        static readonly (int take, int land, int row, char how)[][] FastRoutes =
        {
            new[] { (26, 26, 6, 'd'), (24, 24, 11, 'd'), (22, 22, 16, 'd'), (21, 21, 21, 'd') },
            new[] { (29, 29, 4, 'j'), (29, 29, 7, 'j'), (29, 29, 10, 'j'), (29, 29, 15, 'd'), (29, 29, 20, 'd'), (29, 29, 25, 'd') },
        };

        /// Plays a route with real inputs; film = still prefix (5 per second) or null.
        IEnumerator Route((int take, int land, int row, char how)[] steps, string label, string film)
        {
            int frame = 0;
            void Still() { if (film != null && frame % 12 == 0 && frame / 12 < 60) Shot(film + (frame / 12).ToString("000")); frame++; }
            foreach (var (take, land, row, how) in steps)
            {
                float takeX = Room.Feet(take, 0).x, landX = Room.Feet(land, 0).x, landY = row * Room.T;
                Inp.bot = () => { float d = takeX - G.P.b.p.x; Steer(Mathf.Abs(d) > 3 ? Mathf.Sign(d) : 0); };
                // take off from a standstill: a slide the wrong way eats the 6-tick window a 3-tile jump has above its ledge
                for (int i = 0; i < 150 && !(G.P.b.ground && Mathf.Abs(takeX - G.P.b.p.x) <= 4 && Mathf.Abs(G.P.b.v.x) < 1); i++) { Still(); yield return null; }
                bool pressed = how == 'w', again = false;
                Inp.bot = () =>
                {
                    float d = landX - G.P.b.p.x;
                    Steer(Mathf.Abs(d) > 3 ? Mathf.Sign(d) : 0);
                    Inp.jumpHeld = how is 'j' or 'd';
                    Inp.down = how == 'p';
                    if (!pressed) Inp.jump = pressed = true;
                    else if (how == 'd' && !again && !G.P.b.ground && G.P.b.v.y < 60) Inp.jump = again = true; // air jump near the apex
                };
                bool reached = false;
                for (int i = 0; i < 110 && !reached; i++)
                {
                    Still();
                    yield return null;
                    reached = i > 2 && G.P.b.ground && Mathf.Abs(G.P.b.p.y - landY) < 1;
                }
                Inp.bot = null;
                CheckMelee(reached, $"{label} route reaches column {land} row {row} ({how})");
                if (!reached) yield break;
            }
        }

        /// Yields until done() or the timeout; saves <name>NNN every `every` frames (at most 24).
        IEnumerator Film(string name, int every, float timeout, System.Func<bool> done)
        {
            for (int i = 0; i < timeout * 60 && !done(); i++)
            {
                if (i % every == 0 && i / every < 24) Shot(name + (i / every).ToString("000"));
                yield return null;
            }
        }

        IEnumerator BotFight(string name, System.Func<bool> done)
        {
            Inp.bot = Bot;
            yield return Film(name, 30, 25, done);
            Inp.bot = null;
            if (done()) yield break;
            Log($"{name} bot fight TIMEOUT: removing the rest"); // the bot is a weak player, the room logic is what is checked
            KillAll(); yield return Wait(.2f); KillAll(); yield return Wait(.2f);
        }

        // -qafloor 12: the three scripted rooms played through with real inputs, stills for review (offscreen, 960x540).
        IEnumerator LevelWalkthrough()
        {
            G.NewRun();
            god = true;
            for (int n = 1; n <= 3; n++)
            {
                string L = $"L{n}_";
                yield return Wait(.3f);
                CheckMelee(G.room.meleeEncounter == n && !G.room.cleared && G.enemies.Count > 0, $"room {n} opens on its first fight");
                Shot(L + "enter"); yield return null;
                yield return BotFight(L + "wave1_", () => G.room.fightWave >= 1);
                yield return Wait(.5f);
                CheckMelee(G.room.fightWave == 1 && !G.room.cleared, $"room {n} stays sealed after the first fight");
                Shot(L + "sealed"); yield return null;
                if (!G.P.b.ground || Mathf.Abs(G.P.b.p.y - G.room.spawn.y) > 1)
                {
                    Log($"room {n}: the bot ended the fight on a ledge, route starts from the spawn");
                    G.P.b.p = G.room.spawn; G.P.b.v = Vector2.zero; yield return Wait(.2f);
                }
                yield return Route(Routes[n - 1], $"room {n}", L + "route");
                CheckMelee(G.room.fightWave == 2 && G.enemies.Exists(e => !e.dead), $"room {n} second fight starts at the end of the route");
                yield return Wait(.6f); Shot(L + "gate"); yield return null;
                yield return BotFight(L + "wave2_", () => G.room.cleared);
                if (G.modal == Modal.Pick) { Log($"room {n} reward pick"); Items.Choose(0); G.modal = null; } // the pick UI is OnGUI, not in offscreen stills
                CheckMelee(G.room.cleared && G.modal == null, $"room {n} clears after the second fight");
                yield return Wait(.4f); Shot(L + "clear"); yield return null;

                // the door like a player: walk to it, hop any step on the way, press E
                var r = G.room;
                Inp.bot = () => { float d = r.exit.x - G.P.b.p.x; Steer(Mathf.Abs(d) < 6 ? 0 : Mathf.Sign(d)); Inp.jumpHeld = true; if (G.P.b.wallL || G.P.b.wallR) Inp.jump = true; };
                yield return Film(L + "walk", 12, 10, () => G.P.b.ground && Mathf.Abs(r.exit.x - G.P.b.p.x) < 8 && Mathf.Abs(r.exit.y - G.P.b.p.y) < 1);
                Inp.bot = null;
                yield return Wait(.2f); Shot(L + "door"); yield return null;
                Inp.bot = () => Inp.interact = true;
                yield return Film(L + "exit", 4, 2, () => G.modal == Modal.Map);
                Inp.bot = null;
                CheckMelee(G.modal == Modal.Map, $"room {n} door leads to the floor map with E");
                G.modal = null; // map picks are not under test here: take the first link like NodeMap does
                if (n == 1)
                {
                    Rooms.EnterChoice(0); yield return Wait(.6f);
                    CheckMelee(G.room.type == RoomType.Start, "the forge rest follows the first room");
                    Shot("L1_forge"); yield return null;
                }
                if (n < 3) { Rooms.EnterChoice(0); Rooms.EnterChoice(0); }
            }

            // the fast lanes of rooms 1 and 2, first fight removed
            G.NewRun();
            KillAll(); yield return Wait(.1f); KillAll(); yield return Wait(.3f);
            yield return Route(FastRoutes[0], "room 1 fast lane", "L1_fast");
            CheckMelee(G.room.fightWave == 2, "room 1 fast lane reaches the summit fight");
            Rooms.EnterChoice(0); Rooms.EnterChoice(0); Rooms.EnterChoice(0); yield return Wait(.6f);
            KillAll(); yield return Wait(.3f);
            yield return Route(FastRoutes[1], "room 2 shaft", "L2_fast");
            CheckMelee(G.room.meleeEncounter == 2 && G.room.fightWave == 2, "room 2 shaft reaches the gallery fight");
            yield return Wait(.6f); Shot("L2_fastgate"); yield return null;
            god = false;
            Application.Quit();
        }

        IEnumerator DepthPrototype()
        {
            G.NewRun();
            for (int theme = 1; theme <= 3; theme++)
            {
                G.floor = theme * 2 - 1;
                Rooms.StartFloor();
                if (theme != 1) Rooms.DebugEnter(RoomType.Fight);
                yield return Wait(.65f);
                CheckMelee(DepthScenery.MapPlate(theme) != null, $"depth art loaded for theme {theme}");
                Shot("theme" + theme);
                yield return null;
                if (theme != 1) continue;
                god = true;
                CheckMelee(DepthScenery.HasSeparatedScenery, "bridge and close stonework are separate sprites");
                var offsets = DepthScenery.LayerScreenX;
                float startX = G.P.b.p.x, cameraX = Cam.pos.x;
                Inp.bot = () => { Inp.x = 1; G.P.aim = Vector2.right; };
                yield return Frames("parallax", 120);
                Vector3 travel = offsets - DepthScenery.LayerScreenX;
                CheckMelee(G.P.b.p.x - startX > 150,
                    "the vertical room still has room for horizontal movement");
                CheckMelee(travel.x > travel.y && travel.y > travel.z && travel.z > 2,
                    $"screen travel far={travel.x:F1}, middle={travel.y:F1}, near={travel.z:F1}");
                Inp.bot = null;
            }
            yield return null;
            Application.Quit();
        }

        IEnumerator Run()
        {
            if (qfloor == 11) { yield return DepthPrototype(); yield break; }
            if (qfloor == 10) { yield return MeleePrototype(); yield break; }
            if (qfloor == 12) { yield return LevelWalkthrough(); yield break; }
            yield return Wait(.5f); Shot("title"); yield return null;
            G.NewRun(true); yield return Wait(.6f); HubLog("enter"); Shot("hub0"); yield return null;
            if (qfloor == 7) { yield return HubStills(); yield break; }
            // out of the throne room by its door, like a player
            Inp.bot = () =>
            {
                float delta = G.room.exit.x - G.P.b.p.x;
                Steer(Mathf.Abs(delta) < 6 ? 0 : Mathf.Sign(delta));
                if (Mathf.Abs(delta) < 14) Inp.interact = true;
            };
            for (int i = 0; Hub.on && i < 600; i++) yield return null;
            Inp.bot = null; if (Hub.on) { Log("hub door TIMEOUT"); G.NewRun(); }
            god = true; if (qfloor > 1 && qfloor <= G.LAST) { G.floor = qfloor; Rooms.StartFloor(); G.P.blood = 200; } yield return Wait(.6f); Log("start"); Shot("start"); yield return null;
            panel = true; yield return null; Shot("debug"); yield return null; panel = false;
            Items.OpenRelicPick(); yield return null; yield return null; Shot("grade"); yield return null; Items.Choose(0); yield return null;
            if (qfloor == 9) { Rooms.DebugEnter(RoomType.Rift); yield return Wait(1f); Shot("rift"); yield return null; Application.Quit(); yield break; } // -qafloor 9 = rift room still
            if (qfloor == 8) // curse still: prices with the tax curse, then the dizzy spin over one dash
            {
                Prices(); Items.Give("curse", "dizzy"); Items.Give("curse", "tax"); Prices();
                Rooms.DebugEnter(RoomType.Rift); yield return Wait(1f); Inp.dash = true; yield return null;
                for (int i = 0; i < 6; i++) { Shot("dz" + i); yield return Wait(4f / 60); }
                Application.Quit(); yield break;
            }
            Actives.Equip("hellfire"); // so the bot has an active to fire for the ac burst
            Inp.bot = Bot;
            yield return Wait(.5f); yield return Frames("mv", 16); Log("moving");
            // walk the run: clear rooms with the bot, take the first door, stop at the end of floor 1 or after 90 s
            for (int room = 0; room < (qfloor > 1 ? 4 : 12) && G.modal != Modal.Win; room++)
            {
                float t0 = G.time; while (G.room != null && !G.room.cleared && G.time - t0 < 25 && G.modal == null) yield return null;
                if (G.modal == Modal.Pick) { Shot("pick" + room); yield return Wait(.3f); Items.Choose(0); if (G.modal == Modal.Pick) Items.Choose(-1); G.modal = null; }
                if (!G.room.cleared) { Log("timeout-killall"); KillAll(); yield return Wait(.4f); KillAll(); yield return Wait(1f); } // twice: slimes split on death
                Log("cleared"); Shot("room" + room); yield return null;
                if (room == 1) yield return Frames("fight", 12);
                // go to the exit and press up/E until the room changes
                var r = G.room;
                Inp.bot = () => { float d = r.exit.x - G.P.b.p.x; Steer(Mathf.Abs(d) < 6 ? 0 : Mathf.Sign(d)); Inp.up = true; if (Mathf.Abs(d) < 14) Inp.interact = true; if (G.P.b.wallL || G.P.b.wallR) Inp.jump = true; Inp.jumpHeld = true; };
                yield return PassModals(r, room, true, 12);
                if (G.room == r) { Log("TELEPORT to exit (bot cannot climb)"); Shot("climb" + room); G.P.b.p = r.exit + Vector2.up; yield return PassModals(r, room, false, 4); }
                if (G.room == r) { Log("STUCK at exit"); Shot("stuck" + room); break; }
                Inp.bot = Bot; yield return Wait(.8f); Log("entered"); Shot("enter" + (room + 1)); yield return null;
                if (G.room.type == RoomType.Boss) { yield return Wait(2f); yield return Frames("boss", 12); }
            }
            Log("end"); yield return Wait(.2f); Application.Quit();
        }
    }
}
