// QA hooks (coordinator owns this file).
// SacramentalRush.exe -autoshot <prefix> : plays with a simple bot and saves stills plus runs of consecutive frames (<prefix>_mvNN.png), then quits.
//   The bot run also saves 8 frames, 3 apart, of the first melee hit (<prefix>_ml0..7.png) and of the first active skill (<prefix>_ac0..7.png).
//   The bot enters the throne room first (<prefix>_hub0.png) and walks out of its door. It saves under its own PlayerPrefs key, wiped at launch unless -qakeep is given (to check that a save survives a restart).
//   -qafloor 7 = hub still mode: growth bought up to every room stage (<prefix>_hub1..N.png), the growth screen (_grow), a run's start stats, the summary (_sum).
//   -qafloor 8 = still mode: tax curse, prices logged before and after, rift room (<prefix>_tax.png). -qafloor 9 = rift room still.
//   -qafloor 12 = the three scripted rooms walked by the bot (L<n>_enter, _wave1_NNN, _sealed, _routeNNN, _gate, _wave2_NNN, _clear, _walkNNN, _door, _exitNNN, L1_forge),
//   then the fast lanes (L1_fastNNN, L2_fastNNN, L2_fastgate). Checks log as "QA melee PASS/FAIL"; a bot fight that times out logs TIMEOUT and removes the rest.
//   -qafloor 13 = combat feel checks: jump height, aimed melee, shots on the aim line, recovery times, the maul through a dash ("QA melee PASS/FAIL").
//   -qafloor 14 = item flow checks: gold, E pickups, relic upgrades, boss choice, drops, curses, with stills of the screens.
//   -qafloor 15 = map and staging checks: 15 rows, Esc back, heal room, the five events, boss entrance, death.
//   -qafloor 19 = Furfur checks: floor 1 boss, hover, thunder, summoning circle and homing bullets, blending, with stills.
//   -qafloor 17 = elite rider checks: both attacks, poise, blending, elite rooms, with stills.
//   -qafloor 23 = small imp checks: sheets, the run at the player, the jab, the flinch, waves, with stills (<prefix>_si_*).
//   -qafloor 24 = elite fire-wing skull checks: hover, gather, one homing fireball with its tail, poise, elite rooms, with stills.
//   -qafloor 22 = elite skull goblin checks: run speed, the slam's poses and reach, poise, the half-health evolution, the troll's leap slam, elite rooms, with stills.
//   -qafloor 16 = town checks: people, unlocks and the pools they gate, blessings, save.
// WebGL: the same flags as a URL query (index.html?autoshot=web&qafloor=12). Stills are offscreen 960x540 and go to the console as "QA png <file> <base64>"; Application.Quit does nothing there.
// F9 (debug): panel to jump to any floor or room type.
// SacramentalRush.exe -arena goblin : a test fight you play yourself: floor 2, a flat room, only that elite (rider or goblin); a new one comes 2 s after each kill. Saves under its own key.
// F-keys while playing (debug): F1 gold +100, F2 tarot pick, F3 relic pick, F4 invulnerable, F5 kill all, F6 full heal.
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
            int ar = System.Array.IndexOf(a, "-arena"); if (ar >= 0 && ar < a.Length - 1 && prefix == null) { Hub.key = "hellcoup_meta_arena"; q.StartCoroutine(q.Arena(a[ar + 1])); }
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
            GUI.Box(new Rect(8, 90, 420, 158), "디버그 이동 (F9)");
            GUI.Label(new Rect(16, 116, 40, 24), "층");
            for (int i = 1; i <= G.LAST; i++)
                if (GUI.Button(new Rect(12 + i * 48, 114, 44, 26), i.ToString())) { Go(); G.floor = i; Rooms.StartFloor(); }
            GUI.Label(new Rect(16, 148, 40, 24), "방");
            for (int i = 0; i <= (int)RoomType.Event; i++)
                if (GUI.Button(new Rect(60 + i % 4 * 90, 146 + i / 4 * 30, 86, 26), RoomInfo.Label((RoomType)i))) { Go(); Rooms.DebugEnter((RoomType)i); }
            GUI.matrix = Matrix4x4.identity;
        }
        static void Go() { if (G.room == null || G.modal == Modal.Title || G.modal == Modal.Dead || G.modal == Modal.Win) G.NewRun(); G.modal = null; }
        static void KillAll() { Enemies.DropWave(); foreach (var e in G.enemies.ToArray()) e.Hurt(1e9f, Vector2.zero); }
        static void Shot(string name)
        {
            lastShot = Time.frameCount;
            string path = prefix + "_" + name + ".png";
            if ((qfloor < 10 || qfloor >= 14) && !Web) { ScreenCapture.CaptureScreenshot(path); return; }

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
        static void Steer(float x) => Inp.x = x;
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
            Inp.bot = () => { G.P.aim = Vector2.right; Inp.x = 1; Inp.dash = true; };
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
                float offset = DepthScenery.PlateScreenX;
                float startX = G.P.b.p.x, cameraX = Cam.pos.x;
                Inp.bot = () => { Inp.x = 1; G.P.aim = Vector2.right; };
                yield return Frames("parallax", 120);
                float travel = offset - DepthScenery.PlateScreenX;
                CheckMelee(G.P.b.p.x - startX > 150,
                    "the vertical room still has room for horizontal movement");
                CheckMelee(travel > 2, $"backdrop plate drifts with the player: {travel:F1} px");
                Inp.bot = null;
            }
            yield return null;
            Application.Quit();
        }

        static float ShotError(Vector2 aim)
        {
            float best = 360; foreach (var s in Shots.all) if (!s.dead) best = Mathf.Min(best, Vector2.Angle(s.v, aim));
            return best;
        }
        // seconds between the first two volleys while fire is held
        float interval;
        IEnumerator MeasureInterval()
        {
            Weapons.Reset(); Shots.Clear(); Inp.bot = () => { Inp.fire = true; G.P.aim = Vector2.right; };
            float first = -1; int before = 0; interval = -1;
            for (int i = 0; i < 180 && interval < 0; i++)
            {
                yield return null; int n = Shots.all.Count;
                if (n > before) { if (first < 0) first = G.time; else interval = G.time - first; }
                before = n;
            }
            Inp.bot = null;
        }
        IEnumerator CombatFeel()
        {
            G.NewRun(); yield return Wait(.6f);
            god = true; G.enemies.Clear(); Shots.Clear();
            Inp.bot = () => { Inp.x = 0; };
            G.P.b.p = new Vector2(150, 16); G.P.b.v = Vector2.zero; yield return Wait(.3f);
            float y0 = G.P.b.p.y, top = y0; bool press = true;
            Inp.bot = () => { Inp.x = 0; Inp.jumpHeld = true; if (press) { Inp.jump = true; press = false; } };
            for (int i = 0; i < 40; i++) { yield return null; top = Mathf.Max(top, G.P.b.p.y); }
            CheckMelee(top - y0 > 60 && top - y0 < 72, $"jump apex {top - y0:F1} px");
            yield return Wait(.6f);

            // the F slash only hits what the cursor points at
            foreach (var d in new[] { Vector2.up, Vector2.right, Vector2.left, new Vector2(1, 1).normalized, new Vector2(-1, 1).normalized })
            {
                for (int wrong = 0; wrong < 2; wrong++)
                {
                    Melee.Reset(); G.enemies.Clear();
                    var e = Enemies.Spawn("imp", Vector2.zero); e.hp = e.maxHp = 9999; e.stun = 9; e.flying = true; e.b.p = G.PC + d * 30 - Vector2.up * e.b.h / 2;
                    var aim = wrong == 1 ? -d : d; bool swing = true;
                    Inp.bot = () => { G.P.aim = aim; if (swing) { Inp.melee = true; swing = false; } };
                    yield return Wait(.05f); if (wrong == 0) Shot("slash" + Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
                    yield return Wait(.4f);
                    CheckMelee((e.hp < e.maxHp) == (wrong == 0), $"slash aimed {(wrong == 1 ? "away from" : "at")} a target at {d}");
                }
            }
            G.enemies.Clear();

            foreach (int more in new[] { 0, 1, 2, 3 }) // 1 to 4 crescents
            {
                Weapons.Reset(); Shots.Clear(); Items.S.extra = more; var aim = new Vector2(.8f, .6f); bool shoot = true;
                Inp.bot = () => { G.P.aim = aim; Inp.fire = shoot; shoot = false; };
                yield return null; yield return null; yield return null;
                CheckMelee(Shots.all.Count == more + 1 && ShotError(aim) < .5f, $"{Shots.all.Count} crescents, nearest to the aim line {ShotError(aim):F2} deg");
                if (more == 1) { yield return Wait(.1f); Shot("fan2"); }
                yield return Wait(.8f);
            }
            Items.Rebuild();
            yield return MeasureInterval(); CheckMelee(interval > .65f && interval < .75f, $"crescent interval {interval:F2} s");
            Items.Give("relic", "feather", 1); Inp.bot = () => Inp.swap = Items.relicId != "feather"; yield return Wait(.2f); // the first find lands on the bench
            CheckMelee(Items.relicId == "feather", "feather equipped");
            yield return MeasureInterval(); CheckMelee(interval > .74f && interval < .83f, $"feather interval {interval:F2} s");

            // the maul: dash in the middle of the wind-up; the blow must still land, after the dash
            Items.Give("relic", "maul", 1); G.modal = null; Weapons.Reset(); G.enemies.Clear(); G.P.b.p = new Vector2(150, 16); G.P.b.v = Vector2.zero; yield return Wait(.6f);
            var g = Enemies.Spawn("brute", new Vector2(G.P.b.p.x + 75, 16)); g.hp = g.maxHp = 9999; g.stun = 9;
            int t = 0; bool early = false;
            Inp.bot = () => { G.P.aim = Vector2.right; Inp.x = 1; Inp.fire = t < 3; if (t == 6) Inp.dash = true; t++; if (G.P.dashing && g.hp < g.maxHp) early = true; };
            for (int i = 0; i < 24; i++) { if (i % 3 == 0) Shot("mauldash" + i.ToString("00")); yield return null; }
            yield return Wait(.2f);
            CheckMelee(g.hp < g.maxHp && !early, $"maul lands after a dash in its wind-up (hp {g.hp:F0}/{g.maxHp:F0}, during dash {early})");
            Inp.bot = null; yield return Wait(.2f); Application.Quit();
        }

        static void Stand(Vector2 p) { G.P.b.p = p; G.P.b.v = Vector2.zero; }
        IEnumerator PressE() { bool e = true; Inp.bot = () => { Inp.x = 0; Inp.interact = e; e = false; }; yield return Wait(.1f); Inp.bot = null; }
        IEnumerator ItemFlow()
        {
            G.NewRun(); yield return Wait(.6f);
            god = true; G.enemies.Clear(); Rooms.DebugEnter(RoomType.Start); yield return Wait(.5f);
            Vector2 home = G.room.slots[0] + Vector2.left * 90; Stand(home); yield return Wait(.3f);

            G.P.blood = 0; Props.Spawn("blood", home + new Vector2(120, 4), null, 5);
            yield return Wait(1.2f); CheckMelee(G.P.blood == 0, "dropped gold lies still at first");
            yield return Wait(1.6f); CheckMelee(G.P.blood == 5 && Props.Count("blood") == 0, $"gold comes home by itself ({G.P.blood})");

            Props.Spawn("hell", home, "horn"); yield return Wait(.6f); var lying = Props.At("hell", 0); Stand(lying + Vector2.left * 24); yield return Wait(.6f);
            CheckMelee((Props.At("hell", 0) - lying).magnitude < 1, "no magnet on items");
            Stand(lying); yield return Wait(.5f); Shot("item"); yield return null;
            CheckMelee(Props.Count("hell") == 1 && Items.hells.Count == 0, "touching an item does not take it");
            yield return PressE(); CheckMelee(Items.hells.Count == 1 && Props.Count("hell") == 0, "E takes the item");
            Props.Spawn("tarot", home); yield return Wait(.6f); Stand(Props.At("tarot", 0)); yield return Wait(.2f);
            CheckMelee(G.modal == null, "a tarot pack waits for E"); yield return PressE(); CheckMelee(G.modal == Modal.Pick, "E opens the tarot pack");
            Items.Choose(0); G.modal = null;

            G.P.blood = 500; Items.OpenTarotPick(true); yield return Wait(.2f); Shot("negative"); yield return null; G.modal = null; Items.pick.Clear();
            Items.Reset(); Rooms.DebugEnter(RoomType.Rift); yield return Wait(.5f); Stand(G.room.slots[0]); G.P.blood = 120;
            yield return Wait(.2f); Shot("rift"); yield return null;
            for (int i = 0, left = 120; i < 3; i++)
            {
                left -= new[] { 15, 35, 70 }[i]; bool press = true;
                Inp.bot = () => { Inp.x = 0; Inp.interactHeld = true; Inp.interact = press; press = false; };
                for (int k = 0; k < 180 && G.modal == null; k++) yield return null;
                Inp.bot = null; CheckMelee(G.modal == Modal.Pick && Items.relicUp == i + 2 && G.P.blood == left, $"upgrade {i + 1} always works, {G.P.blood} gold left");
                Items.Choose(0); yield return Wait(.2f);
            }

            G.enemies.Clear(); Items.Reset(); Rooms.DebugEnter(RoomType.Fight); yield return Wait(.5f);
            for (int i = 0; i < 300; i++) { var e = Enemies.Spawn("imp", G.room.spawn); e.Hurt(1e9f, Vector2.zero); }
            CheckMelee(Props.Count("hell") == 0 && Props.Count("tarot") == 0 && Props.Count("relic") == 0, "300 minions drop no items"); G.enemies.Clear();
            Items.Reset(); Rooms.DebugEnter(RoomType.Chest); yield return Wait(.3f);
            CheckMelee(Props.Count("chest") == 2, $"the treasure room offers {Props.Count("chest")} chests, one to open");

            Items.Reset(); G.floor = 2; Rooms.DebugEnter(RoomType.Boss); yield return Wait(.6f); KillAll(); yield return Wait(1.4f);
            CheckMelee(Props.Count("hell") == 5 && Props.Count("relic") == 0, $"the boss leaves {Props.Count("hell")} items");
            Stand(Props.At("hell", 1)); yield return Wait(.2f); Shot("choice"); yield return null; yield return PressE();
            CheckMelee(Items.hells.Count == 1 && Props.Count("hell") == 0, "one is kept, the rest vanish");

            Items.Reset(); float dmg = Items.S.dmg, rate = Items.S.atkSpd; int hp = G.P.maxHp;
            Items.Give("curse", "crack"); CheckMelee(G.P.maxHp == Mathf.Max(2, hp - 4) && Items.S.dmg > dmg * 1.5f, $"glass heart: souls {hp}->{G.P.maxHp}, attack {dmg:F2}->{Items.S.dmg:F2}");
            Items.Reset(); int mh = G.P.maxHp; foreach (var id in new[] { "lamp", "bloodbag", "bandage" }) Items.Give("hell", id);
            CheckMelee(Items.Set("피", 3) && G.P.maxHp == mh + 2, $"three blood items open the blood set: souls {mh}->{G.P.maxHp}");
            Items.Reset(); Items.Give("curse", "rust"); CheckMelee(Items.S.atkSpd < rate * .8f && Items.S.dmg > dmg * 1.6f, $"rust: rate {rate:F2}->{Items.S.atkSpd:F2}, attack {Items.S.dmg:F2}");
            Items.Reset(); int price = Items.RiftCost; Items.Give("curse", "tax"); CheckMelee(Items.RiftCost > price && Items.S.bloodMul >= 2, $"tax: upgrade {price}->{Items.RiftCost}, gold x{Items.S.bloodMul}");
            Items.Reset(); god = false; G.P.inv = 0; G.P.hp = 6; Player.Hurt(1, G.PC); CheckMelee(G.P.hp == 5, "a hit costs half a soul");
            Items.Give("curse", "thirteen"); G.P.inv = 0; G.P.hp = 6; Player.Hurt(1, G.PC); CheckMelee(G.P.hp == 4, "superstition doubles it"); god = true;
            Items.Reset(); Items.Give("curse", "prey"); G.floor = 2; Rooms.DebugEnter(RoomType.Fight); yield return Wait(.8f);
            var elite = G.enemies.Find(e => e.elite); CheckMelee(elite != null, "prey brings an elite");
            if (elite != null) { G.enemies.RemoveAll(e => e != elite); elite.stun = 2; Stand(elite.b.p + Vector2.left * 40); yield return Wait(.3f); Shot("elite"); yield return null; int had = G.P.blood; elite.Hurt(1e9f, Vector2.zero); yield return Wait(3.5f); CheckMelee(G.P.blood - had >= 10, $"the elite pays {G.P.blood - had} gold"); }
            Items.Reset(); Items.Give("curse", "grudge"); G.enemies.Clear(); var a = Enemies.Spawn("imp", G.PC + Vector2.right * 60); var b = Enemies.Spawn("brute", G.PC + Vector2.right * 75); b.hp = b.maxHp = 9999; a.Hurt(1e9f, Vector2.zero);
            CheckMelee(b.hp < b.maxHp, "grudge: the fallen burst and hurt their neighbours");
            G.enemies.Clear(); Items.Reset(); Weapons.Reset(); Shots.Clear(); Stand(G.room.spawn); Inp.bot = () => { Inp.fire = true; G.P.aim = Vector2.right; };
            for (int i = 0; i < 90 && !Shots.all.Exists(q => q.friendly); i++) yield return null;
            Inp.bot = null;
            var shot = Shots.all.Find(q => q.friendly); CheckMelee(shot != null && Mathf.Abs(shot.dmg / (shot.crit ? Items.S.critMul : 1) / Weapons.Power - .85f) < .01f, $"a ranged shot deals {(shot == null ? 0 : shot.dmg / (shot.crit ? Items.S.critMul : 1) / Weapons.Power):F2} of its old damage");
            Items.Give("curse", "dark"); Items.Give("curse", "myopia"); Items.Give("hell", "archhorn"); Items.Give("hell", "fallen"); Items.Give("tarot", "star"); G.enemies.Clear();
            G.modal = Modal.Info; yield return Wait(2.2f); Shot("inventory"); yield return null; yield return null; Application.Quit();
        }

        IEnumerator EnterEvent(string id) // opens the offer of one event
        {
            G.enemies.Clear(); Rooms.DebugEnter(RoomType.Heal); Rooms.DebugEnter(RoomType.Event); Props.DebugEvent(id); Stand(Props.At("event", 0) + Vector2.left * 12);
            yield return Wait(.6f); Shot("ev_" + id); yield return null; yield return PressE();
            CheckMelee(G.modal == Modal.Pick && Items.pick.Count > 0, $"event {id} opens {Items.pick.Count} offers"); yield return Wait(.1f); Shot("ev_" + id + "_offer"); yield return null;
        }
        IEnumerator TownFlow()
        {
            Hub.M.crowns = 0; G.NewRun(true); yield return Wait(.6f); CheckMelee(Props.Count("town") == 3 && !Hub.Known, "three people live in the town"); Shot("town0"); yield return null;
            bool Pool(bool relic, string id) // can it turn up?
            {
                for (int i = 0; i < 400; i++)
                    if (!relic) { if (Items.RandomHell(2) == id) return true; }
                    else { Items.OpenRelicPick(); bool hit = Items.pick.Exists(o => o.id == id); G.modal = null; Items.pick.Clear(); if (hit) return true; }
                return false;
            }
            var relics = Items.Codex("relic"); var hells = Items.Codex("hell");
            CheckMelee(relics.FindAll(Town.Has).Count == 6 && hells.FindAll(Town.Has).Count == 50 && relics.Count == 14 && hells.Count == 80, $"at first {relics.FindAll(Town.Has).Count} of {relics.Count} relics and {hells.FindAll(Town.Has).Count} of {hells.Count} items are open");
            bool leak = false; foreach (string id in relics) if (!Town.Has(id)) leak |= Pool(true, id); foreach (string id in hells) if (!Town.Has(id)) leak |= Pool(false, id);
            CheckMelee(!leak, "nothing locked turns up"); CheckMelee(!Town.Unlock("lance"), "no unlock without crowns");
            Hub.M.crowns = 200;
            for (int i = 0; i < 3; i++)
            {
                Stand(Props.At("town", i)); yield return Wait(.3f); Shot("person" + i); yield return null; yield return PressE();
                CheckMelee(G.modal == Modal.Town, $"person {i} answers E"); yield return Wait(.1f);
                if (i == 0) CheckMelee(Town.Unlock("lance") && !Town.Unlock("lance") && Hub.M.crowns == 140, "the smith sells the lance once for 60");
                if (i == 1) CheckMelee(Town.Unlock("maw") && Hub.M.crowns == 100, "the collector sells the maw for 40");
                yield return Wait(.8f); Shot("screen" + i); yield return null;
                if (i == 2) { int c = Hub.M.crowns; CheckMelee(Town.Bless(0) && !Town.Bless(1) && Hub.M.crowns < c, "the priest sells one blessing"); yield return Wait(.8f); Shot("blessed"); yield return null; }
                G.modal = null; yield return Wait(.1f);
            }
            CheckMelee(Pool(true, "lance") && Pool(false, "maw"), "both turn up after the unlock");
            string bought = Hub.M.bless; int left = Hub.M.crowns; Hub.M = new Hub.Meta(); Hub.Load();
            CheckMelee(Town.Has("lance") && Town.Has("maw") && !Town.Has("halo") && Hub.M.bless == bought && Hub.M.crowns == left && Hub.Known, "the save keeps unlocks, blessing and crowns");
            float atk = 0, gold = 0, rate = 0, spd = 0, crit = 0, dash = 0; int hp = 0;
            foreach (string id in new[] { "", "atk", "gold", "rate", "spd", "crit", "dash", "soul", "tarot" })
            {
                Hub.M.bless = id; G.NewRun(); var s = Items.S;
                if (id == "") { atk = s.dmg; gold = s.bloodMul; rate = s.atkSpd; spd = s.moveSpd; crit = s.crit; dash = s.dashCdMul; hp = G.P.maxHp; continue; }
                bool ok = id switch { "atk" => s.dmg > atk * 1.15f, "gold" => s.bloodMul > gold * 1.4f, "rate" => s.atkSpd > rate * 1.1f, "spd" => s.moveSpd > spd * 1.1f, "crit" => s.crit > crit + .09f, "dash" => s.dashCdMul < dash * .8f, "soul" => G.P.maxHp == hp + 2 && G.P.hp == G.P.maxHp, _ => Props.Count("tarot") == 1 };
                CheckMelee(ok && Hub.M.bless == "" && Town.Blessing == id, $"blessing {id} works and is spent");
            }
            G.modal = Modal.Info; yield return Wait(.2f); Shot("info"); yield return null; G.NewRun(); CheckMelee(Town.Blessing == null && Props.Count("tarot") == 0, "the next run has no blessing");
            yield return null; Application.Quit();
        }
        IEnumerator MapAndStage()
        {
            G.NewRun(); yield return Wait(.4f); god = true;
            int bad = 0; var seen = new System.Collections.Generic.Dictionary<RoomType, int>();
            for (int n = 0; n < 300; n++)
            {
                G.floor = 1 + n % G.LAST; NodeMap.Generate();
                for (int r = 0; r < NodeMap.RowCount; r++)
                    foreach (var node in NodeMap.Row(r))
                    {
                        seen.TryGetValue(node.Type, out int c); seen[node.Type] = c + 1;
                        if (r < NodeMap.RowCount - 1 && node.Next.Count is < 1 or > 2) bad++;
                        if (r > 0) { bool reached = false; foreach (var q in NodeMap.Row(r - 1)) foreach (var t in q.Next) reached |= t == node; if (!reached) bad++; }
                        if ((r == NodeMap.RowCount - 1) != (node.Type == RoomType.Boss)) bad++;
                    }
            }
            CheckMelee(bad == 0 && NodeMap.RowCount == 15, $"300 floors of 15 rows are sound ({string.Join(", ", System.Linq.Enumerable.Select(seen, s => s.Key + " " + s.Value))})");

            // the door, the map, Esc back, and in again
            G.floor = 1; Rooms.StartFloor(); G.enemies.Clear(); Rooms.DebugEnter(RoomType.Heal); yield return Wait(.5f); var room = G.room; Stand(room.exit); yield return Wait(.1f);
            yield return PressE(); for (int i = 0; i < 60 && G.modal == null; i++) yield return null; CheckMelee(G.modal == Modal.Map, "the door opens the map");
            NodeMap.Close(); yield return Wait(.5f); CheckMelee(G.modal == null && G.room == room && !Rooms.Leaving, "leaving the map returns to the same room");
            yield return PressE(); for (int i = 0; i < 60 && G.modal == null; i++) yield return null; CheckMelee(G.modal == Modal.Map, "the door opens the map again"); NodeMap.Close();
            Rooms.StartFloor(); NodeMap.Show(false); yield return Wait(.5f); Shot("map_low"); yield return null; NodeMap.ScrollTo(9999); yield return Wait(.8f); Shot("map_high"); yield return null; NodeMap.Close(); G.enemies.Clear();

            Rooms.DebugEnter(RoomType.Heal); Stand(G.room.slots[0]); yield return Wait(.6f); Shot("spring"); yield return null;
            G.P.hp = 1; yield return PressE(); CheckMelee(G.modal == Modal.Pick && Items.pick.Count == 2, "the spring offers souls or gold"); yield return Wait(.1f); Shot("spring_offer"); yield return null;
            Items.Choose(0); CheckMelee(G.P.hp == 5 && G.modal == null, $"the spring heals two souls ({G.P.hp})"); yield return Wait(.2f);
            yield return PressE(); CheckMelee(G.modal == null, "the spring works once");

            int max = G.P.maxHp; yield return EnterEvent("devil"); Items.Choose(0); yield return Wait(.7f);
            CheckMelee(G.P.maxHp == max - 2 && Props.Count("hell") == 1 && Props.Grade("hell") >= 3, $"devil: souls {max}->{G.P.maxHp}, item grade {Props.Grade("hell")}");
            yield return EnterEvent("devil"); Items.Choose(-1); yield return PressE(); CheckMelee(G.modal == Modal.Pick, "walking away keeps an offer open"); Items.Choose(-1);
            Items.Reset(); G.P.hp = G.P.maxHp;

            for (int wound = 0; wound < 2; wound++)
            {
                yield return EnterEvent("duel"); Items.Choose(0); yield return Wait(.7f);
                CheckMelee(!G.room.cleared && G.enemies.Count == 1 && G.enemies[0].elite, "the duel locks the door with one elite");
                if (wound == 0) { Shot("duel"); yield return null; }
                if (wound == 1) { god = false; G.P.inv = 0; G.P.hp = 6; Player.Hurt(1, G.PC); god = true; }
                G.enemies[0].Hurt(1e9f, Vector2.zero); yield return Wait(.3f);
                CheckMelee(G.room.cleared && G.modal == null && Props.Count("hell") == (wound == 0 ? 1 : 0), wound == 0 ? "a clean duel drops an item" : "a wounded duel pays gold only");
            }

            Items.Give("tarot", "star"); yield return EnterEvent("mirror"); Items.Choose(0); yield return Wait(.2f);
            CheckMelee(Items.tarotRev.Count == 1 && Items.tarots.Count == 1 && Items.curses.Count == 1, "the mirror turns a card negative and binds its curse"); Items.Reset();
            int won = 0, lost = 0; god = false;
            for (int n = 0; n < 40; n++)
            {
                Events.Open("vault", G.PC, () => { }); if (n == 0) { G.P.blood = 100; yield return Wait(.1f); }
                G.P.blood = 100; G.P.hp = 6; G.P.inv = 0; Items.Choose(1);
                if (G.P.blood == 130 && G.P.hp == 6) won++; else if (G.P.blood == 70 && G.P.hp == 5) lost++;
            }
            god = true; CheckMelee(won + lost == 40 && won > 8 && lost > 5, $"vault: {won} wins, {lost} traps"); yield return EnterEvent("vault"); Items.Choose(-1);
            G.P.hp = 1; yield return EnterEvent("soul"); Items.Choose(0); CheckMelee(G.P.hp == G.P.maxHp, "the lost soul heals fully");
            yield return EnterEvent("soul"); int purse = G.P.blood; Items.Choose(1); CheckMelee(G.P.blood == purse + 40, "or sells for 40 gold");
            bool twice = false; string prev = null; for (int n = 0; n < 300; n++) { string ev = Events.Next(); twice |= ev == prev; prev = ev; } CheckMelee(!twice, "no event comes twice in a row");

            G.floor = 2; Rooms.DebugEnter(RoomType.Boss); var boss = G.enemies[0]; Vector2 stood = boss.b.p;
            for (int i = 0; i < 4; i++) { yield return Wait(i == 0 ? .35f : .4f); Shot("intro" + i); yield return null; }
            CheckMelee(Bosses.Intro && (boss.b.p - stood).magnitude < 1, "the boss waits during its entrance");
            yield return Wait(1.6f); CheckMelee(!Bosses.Intro && Mathf.Approximately(Cam.cam.orthographicSize, G.VH / 2f), "the entrance ends and the view is back");
            Rooms.DebugEnter(RoomType.Boss); yield return Wait(1f); yield return PressE(); yield return Wait(.6f); CheckMelee(!Bosses.Intro, "E skips the entrance");
            Shot("boss"); yield return null;

            god = false; G.enemies.Clear(); Items.Reset(); G.floor = 1; Rooms.DebugEnter(RoomType.Fight); yield return Wait(1.2f);
            G.P.inv = 0; G.P.hp = 1; float died = Time.time; Player.Hurt(1, G.PC + Vector2.right * 10);
            CheckMelee(G.P.dead, "the last hit kills"); for (int i = 0; G.modal != Modal.Dead && i < 400; i++) { if (i % 35 == 10) Shot("death" + i / 35); yield return null; }
            float beat = Time.time - died; CheckMelee(G.modal == Modal.Dead && beat > 2 && beat < 3.2f, $"death plays in slow motion ({beat:F1} s)");
            yield return Wait(2.5f); Shot("ending"); yield return null; G.NewRun(); yield return Wait(.2f); CheckMelee(Mathf.Approximately(Cam.cam.orthographicSize, G.VH / 2f), "a new run starts with the normal view"); yield return null; Application.Quit();
        }

        // One attack from start to finish with a still whenever the pose changes.
        IEnumerator RiderAttack(string name, float gap, bool dodge)
        {
            G.enemies.Clear(); G.P.hp = G.P.maxHp; float y = G.room.spawn.y, x = G.room.PxW / 2f;
            var e = Enemies.SpawnElite(Rider.Kind, new Vector2(x - 60, y), 1); e.face = 1; Stand(new Vector2(x - 60 + gap, y));
            yield return Wait(.6f); e.f[0] = 0; god = false; G.P.inv = 0; int hp = G.P.hp; string last = "", path = ""; int n = 0, snaps = 0; bool dodged = false;
            for (int i = 0; i < 260; i++)
            {
                string now = Rider.Frame(e);
                if (now != last)
                {
                    if (last != "" && !(now.StartsWith("rider_move") && last.StartsWith("rider_move")) && !(now.StartsWith("rider_idle") && last.StartsWith("rider_idle")) && !Rider.Blending(e)) snaps++;
                    if (e.state > 0 || n > 0) { path += now.Replace("rider_", "") + " "; if (n < 14) Shot(name + n.ToString("00")); n++; }
                    last = now;
                }
                if (dodge && e.state == 1 && e.st > .5f && !dodged) { dodged = true; Stand(new Vector2(e.b.p.x - e.face * 70, y)); }
                if (n > 4 && e.state == 0) break;
                yield return null;
            }
            god = true; CheckMelee(snaps == 0, name + " poses all blend: " + path);
            CheckMelee(dodge ? G.P.hp == hp : G.P.hp < hp, name + (dodge ? " can be dodged" : " hurts") + $" ({hp}->{G.P.hp})");
            CheckMelee(e.state == 0, name + " returns to walking");
        }

        Enemy furfur;
        // One attack of Furfur from start to finish: a still at every new pose, and no pose may snap.
        IEnumerator FurfurAttack(string name, int which, System.Action<int> each)
        {
            Shots.Clear(); G.P.hp = G.P.maxHp; G.P.inv = 0; while (furfur.state != 0 || Shots.all.Count > 0) { Shots.Clear(); yield return null; }
            yield return Wait(.4f); Bosses.Force(furfur, which); yield return null; string last = Bosses.FurFrame(furfur), path = ""; int n = 0, snaps = 0;
            bool Beat(string f) => f.StartsWith("fly") || f is "cast2" or "cast3" or "cast4";
            for (int i = 0; i < 420; i++)
            {
                string now = Bosses.FurFrame(furfur);
                if (now != last)
                {
                    if (!(Beat(now) && Beat(last) && now[0] == last[0]) && !Bosses.FurBlending(furfur)) snaps++;
                    path += now + " "; if (n < 24) Shot(name + n.ToString("00")); n++; last = now;
                }
                each?.Invoke(i); if (n > 3 && furfur.state == 0) break;
                yield return null;
            }
            CheckMelee(snaps == 0 && furfur.state == 0, name + " poses all blend: " + path);
        }

        IEnumerator FurfurFlow()
        {
            int first = 0, again = 0;
            for (int i = 0; i < 12; i++) { G.NewRun(); G.floor = 1; Rooms.DebugEnter(RoomType.Boss); if (G.enemies[0].kind == "boss_furfur") first++; G.floor = 2 + i % 4; Rooms.DebugEnter(RoomType.Boss); if (G.enemies[0].kind == "boss_furfur") again++; }
            CheckMelee(first == 12 && again == 0, $"Furfur is always the floor 1 boss ({first}/12) and never a later one ({again})");
            foreach (var (sheet, count) in new[] { ("boss_furfur_fly", 6), ("boss_furfur_strike", 6), ("boss_furfur_cast", 6), ("boss_furfur_swing", 2), ("fx_circle", 24), ("boss_furfur_death", 6), ("shot_shock", 4), ("fx_bolt", 3), ("fx_bolt_hit", 6), ("shot_hex", 4), ("shot_hex_gather", 4) })
                CheckMelee(Draw.Has(sheet) && Draw.Frames(sheet) == count, $"{sheet} has {count} frames");
            G.NewRun(); god = true; G.floor = 1; Rooms.DebugEnter(RoomType.Boss); furfur = G.enemies[0]; yield return Wait(1.5f); Shot("intro"); yield return Wait(2f);
            float y = G.room.spawn.y, lo = 1e9f, hi = 0; furfur.st = 4; Stand(new Vector2(120, y));
            for (int i = 0; i < 180; i++) { if (i == 60) Stand(new Vector2(G.room.PxW - 120, y)); if (i > 30) { lo = Mathf.Min(lo, furfur.b.p.y - y); hi = Mathf.Max(hi, furfur.b.p.y - y); } if (i % 24 == 0) Shot("fly" + i / 24); yield return null; }
            CheckMelee(lo > 8 && hi < 40, $"flies low: {lo:F0}-{hi:F0} px above the floor");

            float mid = G.room.PxW / 2f; god = false; Stand(new Vector2(mid + 90, y)); int hp = 0, most = 0; float spread = 0;
            yield return FurfurAttack("thunder", 0, i => { if (i == 0) { Stand(new Vector2(mid + 90, y)); hp = G.P.hp; } if (Bosses.BoltsFalling > most) { most = Bosses.BoltsFalling; Shot("bolt"); } });
            CheckMelee(most == 1 && G.P.hp == hp - 2, $"one bolt hits a player who stands still ({hp}->{G.P.hp})");
            yield return FurfurAttack("dodge", 0, i => { if (i == 0) { Stand(new Vector2(mid + 60, y)); hp = G.P.hp; } if (furfur.state == 1 && furfur.st < .3f && furfur.st > .27f) Stand(new Vector2(mid + 110, y)); });
            CheckMelee(G.P.hp >= hp - 1, $"stepping aside after the mark locks avoids the bolt, only the shock can reach ({hp}->{G.P.hp})");

            int left = 0, right = 0; bool hopped = false; Shots.Clear();
            yield return FurfurAttack("shock", 0, i =>
            {
                if (i == 0) { Stand(new Vector2(mid + 40, y)); hp = G.P.hp; } if (furfur.state == 1 && furfur.st is < .3f and > .27f) Stand(new Vector2(mid + 110, y));
                foreach (var q in Shots.all) if (q.sheet == "shot_shock") { if (q.v.x < 0) left++; else right++; if (!hopped && q.v.x > 0 && G.PC.x - q.p.x < 34) { hopped = true; Inp.bot = () => { Inp.jump = !G.P.dead && G.P.b.ground; Inp.jumpHeld = true; }; } }
                if (left is 1 or 8 or 16 or 24) Shot("shock" + left);
            });
            Inp.bot = null; CheckMelee(left > 20 && right > 20, $"the bolt sends a shock along the floor both ways ({left}, {right} ticks)"); CheckMelee(hopped && G.P.hp == hp, $"a jump clears it ({hp}->{G.P.hp})");
            yield return Wait(1f); yield return FurfurAttack("zap", 0, i => { if (i == 0) { Stand(new Vector2(mid + 40, y)); hp = G.P.hp; } if (furfur.state == 1 && furfur.st is < .3f and > .27f) Stand(new Vector2(mid + 110, y)); });
            yield return Wait(.5f); CheckMelee(G.P.hp == hp - 1, $"standing in it hurts ({hp}->{G.P.hp})");

            int orbs = 0; float k0 = -1, k1 = 0, turned = 0; bool grew = true; var aims = new System.Collections.Generic.Dictionary<Shot, Vector2>();
            yield return FurfurAttack("hex", 1, i =>
            {
                if (i == 0) { Stand(new Vector2(mid + 120, y)); hp = G.P.hp; }
                if (furfur.state == 1 && Bosses.CircleK > 0) { if (Bosses.CircleK < k1) grew = false; k1 = Bosses.CircleK; if (k0 < 0) k0 = k1; }
                if (i is 14 or 20 or 26 or 32 or 38 or 46) Shot("circle" + i);
                orbs = Mathf.Max(orbs, Shots.all.FindAll(q => !q.friendly).Count); if (i == 75) Stand(new Vector2(mid - 120, y));
                foreach (var q in Shots.all) if (q.v != Vector2.zero) { if (aims.TryGetValue(q, out var v)) spread = Mathf.Max(spread, Vector2.Angle(v, q.v)); else aims[q] = q.v; }
                if (i is 90 or 110 or 130) Shot("hexfly" + i);
            });
            turned = spread; CheckMelee(k0 is >= 0 and < .1f && grew && k1 > .8f, $"the circle dissolves in ({k0:F2} to {k1:F2} during the wind-up)");
            CheckMelee(aims.Count == 6, $"the circle sends out {aims.Count} bullets"); CheckMelee(turned > 45, $"they turn after the player ({turned:F0} degrees)");
            yield return Wait(.6f); CheckMelee(Bosses.CircleK == 0, "the circle dissolves away afterwards");

            god = true; furfur.hp = furfur.maxHp * .45f; yield return Wait(.3f); most = 0;
            yield return FurfurAttack("three", 0, i => { if (i == 0) Stand(new Vector2(mid, y)); if (Bosses.BoltsFalling > most) { most = Bosses.BoltsFalling; Shot("three" + most + "x"); } }); CheckMelee(most is 2 or 3, $"phase 2 strikes with several bolts ({most} at once)");
            int marked = 0; yield return FurfurAttack("storm", 2, i => { marked = Mathf.Max(marked, Bosses.BoltsWarned); if (i == 85) Shot("stormx"); }); CheckMelee(marked >= 3, $"the storm marks {marked} bolts");
            Bosses.Force(furfur, 1); yield return Wait(1.3f); furfur.Hurt(1e9f, Vector2.zero); yield return Wait(.1f);
            CheckMelee(furfur.dead && !Bosses.Done && !Shots.all.Exists(q => !q.friendly), "dying mid-attack clears the bullets and starts the death scene");
            string played = ""; float lastLeft = 1, began = G.time; bool even = true;
            for (int i = 0; i < 400 && !Bosses.Done; i++) { if (!played.EndsWith(Bosses.DeathFrame.ToString())) played += Bosses.DeathFrame; if (i % 10 == 0) Shot("die" + (i / 10).ToString("00")); even &= Bosses.DeathLeft <= lastLeft; lastLeft = Bosses.DeathLeft; if (Props.Count("hell") > 0) even = false; yield return null; }
            CheckMelee(played == "012345" && even && Bosses.Done, $"it jolts, falls, lies and burns away in {G.time - began:F1} s (poses {played})");
            yield return Wait(.3f); CheckMelee(Props.Count("hell") == 5 && Bosses.CircleK == 0, "then leaves the reward"); yield return Wait(.5f); CheckMelee(G.room.cleared, "and opens the way"); yield return null; Application.Quit();
        }

        IEnumerator SkullFlow()
        {
            G.NewRun(); god = true; G.floor = 2; Rooms.DebugEnter(RoomType.Heal); yield return Wait(.8f);
            foreach (var sheet in new[] { "skull_move", "skull_atk" }) CheckMelee(Draw.Has(sheet) && Draw.Frames(sheet) == 6, $"{sheet} has 6 frames");
            CheckMelee(Draw.Has("shot_fireball"), "the fireball has its sprite");
            float y = G.room.spawn.y, x = G.room.PxW / 2f; Stand(new Vector2(x + 60, y));
            var e = Enemies.SpawnElite(FireSkull.Kind, FireSkull.Lift(new Vector2(x - 80, y)), 1); e.f[0] = 99; yield return Wait(1.2f);
            float low = 1e9f; for (int i = 0; i < 90; i++) { low = Mathf.Min(low, e.b.p.y - y); if (i % 8 == 0) Shot("hover" + (i / 8).ToString("00")); yield return null; }
            CheckMelee(!e.b.ground && low > 30, $"it stays in the air (lowest {low:F0} px over the floor)");
            // the throw: stills on every pose change, then the ball is followed as the player moves
            e.f[0] = 0; god = false; G.P.inv = 0; G.P.hp = G.P.maxHp; string last = "", path = ""; int n = 0;
            for (int i = 0; i < 160 && Shots.all.Count == 0; i++)
            {
                string now = FireSkull.Frame(e); if (now != last && e.state > 0) { path += now.Replace("skull_", "") + " "; Shot("throw" + n++.ToString("00")); last = now; }
                if (e.state == 1 && e.st > .3f && e.st < .32f) { e.Hurt(1, Vector2.right); CheckMelee(e.state == 1, "a hit does not break the gather"); }
                yield return null;
            }
            CheckMelee(Shots.all.Count == 1 && Shots.all[0].sheet == "shot_fireball" && Shots.all[0].homing > 0, "one homing fireball: " + path);
            var ball = Shots.all.Count > 0 ? Shots.all[0] : null; Vector2 v0 = ball?.v ?? Vector2.zero;
            Stand(new Vector2(x + 140, y)); god = true; // the player moves away: the ball must turn after them
            for (int i = 0; i < 50 && ball != null && !ball.dead; i++) { if (i % 10 == 5) Shot("ball" + (i / 10).ToString("00")); yield return null; }
            CheckMelee(ball != null && Vector2.Angle(v0, ball.v) > 8, $"the ball turns after the player ({(ball == null ? 0 : Vector2.Angle(v0, ball.v)):F0} deg)");
            CheckMelee(ball != null && ball.past != null && ball.past.Count == FireSkull.TAIL, "the ball drags its tail");
            god = false; G.P.inv = 0; int hp = G.P.hp; for (int i = 0; i < 300 && ball != null && !ball.dead; i++) yield return null;
            CheckMelee(G.P.hp < hp || ball == null || ball.age >= ball.life - .05f, $"the ball lands on the player or burns out ({hp} -> {G.P.hp})"); god = true; Shots.Clear();
            e.Hurt(e.maxHp * .4f, Vector2.right); yield return Wait(.05f); Shot("bar"); yield return null;
            e.Hurt(1e9f, Vector2.zero); CheckMelee(e.dead, "the skull can be killed"); yield return Wait(.3f);
            CheckMelee(System.Array.IndexOf(Enemies.KINDS, FireSkull.Kind) < 0, "ordinary waves never pick the skull");
            int seen = 0, stuck = 0, extra = 0;
            for (int f = 1; f <= 6; f++) for (int k = 0; k < 6; k++)
            {
                G.floor = f; Rooms.DebugEnter(RoomType.Fight); G.enemies.Clear(); Enemies.SpawnWave(G.room, true, true);
                var r = G.enemies.Find(q => q.kind == Rider.Kind); if (r == null) continue; seen++; // elite rooms bring the rider only (438dae1)
                if (G.enemies.Exists(q => q.kind == FireSkull.Kind)) extra++;
                G.enemies.Clear(); var s = Enemies.SpawnElite(FireSkull.Kind, FireSkull.Lift(r.b.p), 1); s.f[0] = 99; // the skull at the elite's own spot
                var body = s.R; for (float px = body.xMin + 1; px < body.xMax; px += 6) for (float py = body.yMin + 2; py < body.yMax; py += 6) if (G.room.Solid(new Vector2(px, py))) { stuck++; px = 1e9f; break; }
                if (seen == 1) { Stand(s.b.p + new Vector2(-90, -60)); yield return Wait(1f); Shot("room"); yield return null; }
            }
            CheckMelee(seen > 0 && extra == 0, $"elite rooms bring the rider only, never the skull ({seen}/36 rooms, {extra} skulls)"); CheckMelee(stuck == 0, $"no skull starts inside a wall ({stuck})");
            yield return null; Application.Quit();
        }

        /// -arena: one elite at a time in a quiet room, for playing against it by hand.
        IEnumerator Arena(string kind)
        {
            yield return null; yield return null;
            G.NewRun(); G.modal = null; G.floor = 2; Rooms.DebugEnter(RoomType.Heal); G.enemies.Clear();
            float y = G.room.spawn.y, x = G.room.PxW;
            while (true)
            {
                yield return Wait(2f);
                if (G.room == null || G.P.dead) continue;
                G.enemies.Clear();
                var at = new Vector2(G.P.b.p.x < x / 2 ? x * .78f : x * .22f, y);
                Enemies.SpawnElite(kind, at, 1);
                Hud.Toast("정예 등장");
                while (G.enemies.Exists(q => q.kind == kind && !q.dead)) yield return null;
            }
        }

        IEnumerator GoblinFlow()
        {
            G.NewRun(); god = true; G.floor = 2; Rooms.DebugEnter(RoomType.Heal); yield return Wait(.8f);
            foreach (var (sheet, count) in new[] { ("goblin_idle", 1), ("goblin_run", 6), ("goblin_slam", 4) }) CheckMelee(Draw.Has(sheet) && Draw.Frames(sheet) == count, $"{sheet} has {count} frames");
            float y = G.room.spawn.y; Stand(new Vector2(360, y));
            var e = Enemies.SpawnElite(SkullGoblin.Kind, new Vector2(70, y), 1); e.f[0] = 99; yield return Wait(.7f);
            float x0 = e.b.p.x, top = 0; for (int i = 0; i < 60; i++) { top = Mathf.Max(top, Mathf.Abs(e.b.v.x)); if (i % 5 == 0) Shot("run" + (i / 5).ToString("00")); yield return null; }
            float speed = e.b.p.x - x0, want = SkullGoblin.RUN * (1 + .04f * (G.floor - 1));
            CheckMelee(Mathf.Abs(top - want) < 2 && speed > want * .85f, $"it runs as fast as the small imp ({speed:F0} px in 1 s, top {top:F0}, want {want:F0})");
            // the slam: stills on every pose change; it must land on a player standing in reach
            G.enemies.Clear(); Stand(new Vector2(260, y)); e = Enemies.SpawnElite(SkullGoblin.Kind, new Vector2(150, y), 1); e.f[0] = 99; yield return Wait(.8f);
            e.f[0] = 0; god = false; G.P.inv = 0; G.P.hp = G.P.maxHp; int hp = G.P.hp; string last = "", path = ""; int n = 0; bool held = false;
            for (int i = 0; i < 180 && !(e.state == 0 && e.f[1] > 0); i++)
            {
                Stand(new Vector2(Mathf.Max(G.P.b.p.x, e.b.p.x + 14), e.b.ground ? e.b.p.y : y)); // waits in place (it comes to the player), on the floor it stands on
                string now = SkullGoblin.Frame(e); if (now != last && e.state > 0) { path += now.Replace("goblin_", "") + " "; Shot("slam" + n++.ToString("00")); last = now; }
                if (e.state == 1 && !held && e.st > .2f) { held = true; G.P.inv = 0; e.Hurt(1, Vector2.right); CheckMelee(e.state == 1, "a hit does not break the wind-up"); G.P.inv = 0; }
                yield return null;
            }
            CheckMelee(path.StartsWith("slam0 slam1 slam2 slam3"), "the slam plays its four poses in order: " + path);
            CheckMelee(G.P.hp < hp, $"the slam lands on a player in reach ({hp} -> {G.P.hp})"); god = true;
            // out of reach behind it: the claws come down in front only
            G.enemies.Clear(); G.P.hp = G.P.maxHp; e = Enemies.SpawnElite(SkullGoblin.Kind, new Vector2(150, y), 1); e.face = 1; Enemies.Go(e, 2); e.f[1] = 0;
            Stand(new Vector2(150 - 40, y)); god = false; G.P.inv = 0; hp = G.P.hp; e.f[7] = 0;
            for (int i = 0; i < 20; i++) { e.face = 1; yield return null; }
            CheckMelee(G.P.hp == hp, $"a player behind it is not hit ({hp} -> {G.P.hp})"); god = true;
            e.Hurt(e.maxHp * .4f, Vector2.right); yield return Wait(.05f); Shot("bar"); yield return null;
            // half health: it evolves into the troll, taking no damage meanwhile
            foreach (var (sheet, count) in new[] { ("goblin_evolve", 6), ("troll_idle", 1), ("troll_walk", 6), ("troll_atk", 6) }) CheckMelee(Draw.Has(sheet) && Draw.Frames(sheet) == count, $"{sheet} has {count} frames");
            G.enemies.Clear(); Shots.Clear(); Stand(new Vector2(300, y)); e = Enemies.SpawnElite(SkullGoblin.Kind, new Vector2(160, y), 1); e.f[0] = 99; yield return Wait(.7f);
            e.Hurt(1e9f, Vector2.right); CheckMelee(!e.dead && Mathf.Abs(e.hp - e.maxHp * .5f) < .5f, $"a killing blow in phase 1 stops at half ({e.hp:F0}/{e.maxHp:F0})");
            yield return null; CheckMelee(e.state == 4, "at half health it starts to evolve");
            float hpAt = e.hp; e.Hurt(50, Vector2.right); CheckMelee(e.hp == hpAt, "no damage while it evolves");
            last = ""; path = ""; n = 0;
            for (int i = 0; i < 160 && e.state == 4; i++) { string now = SkullGoblin.Frame(e); if (now != last) { path += now.Replace("goblin_evolve", "") + " "; Shot("evolve" + n++.ToString("00")); last = now; } yield return null; }
            CheckMelee(path.Trim() == "0 1 2 3 4 5", "the evolution plays its six frames: " + path);
            CheckMelee(SkullGoblin.Big(e) && e.b.w > 28 && e.b.h > 60, $"phase 2 has the troll's body ({e.b.w}x{e.b.h})");
            // phase 2: walks, then crouches, leaps at the player and slams down with smoke
            Stand(new Vector2(e.b.p.x + 170, y)); e.f[0] = 99; yield return Wait(.3f);
            float wx = e.b.p.x; for (int i = 0; i < 40; i++) { if (i % 6 == 0) Shot("walk" + (i / 6).ToString("00")); yield return null; }
            CheckMelee(e.b.p.x - wx > 20 && SkullGoblin.Frame(e).StartsWith("troll_walk"), $"the troll walks at the player ({e.b.p.x - wx:F0} px in 0.67 s)");
            e.f[0] = 0; god = false; G.P.inv = 0; G.P.hp = G.P.maxHp; hp = G.P.hp; float px0 = G.P.b.p.x, top2 = 0; last = ""; path = ""; n = 0;
            for (int i = 0; i < 200 && !(e.state == 3 && e.st > .45f); i++)
            {
                Stand(new Vector2(px0, y)); top2 = Mathf.Max(top2, e.b.p.y - y);
                string now = SkullGoblin.Frame(e); if (now != last && e.state > 0) { path += now.Replace("troll_", "") + " "; Shot("leap" + n++.ToString("00")); last = now; }
                yield return null;
            }
            CheckMelee(path.StartsWith("atk0 atk1") && path.Contains("atk3") && path.Contains("atk4") && path.Contains("atk5"), "the leap plays crouch, leap, dive, impact, stand: " + path);
            CheckMelee(top2 > 50, $"it jumps high ({top2:F0} px)"); CheckMelee(Mathf.Abs(e.b.p.x - px0) < SkullGoblin.SLAM_W, $"it lands on the player ({e.b.p.x - px0:F0} px off)");
            CheckMelee(G.P.hp == hp - SkullGoblin.SLAM_DMG, $"the slam takes one and a half souls ({hp} -> {G.P.hp})"); god = true;
            e.Hurt(e.maxHp * .2f, Vector2.right); yield return Wait(.05f); Shot("bar2"); yield return null;
            e.Hurt(1e9f, Vector2.zero); CheckMelee(e.dead, "the troll can be killed"); yield return Wait(.3f);
            CheckMelee(System.Array.IndexOf(Enemies.KINDS, SkullGoblin.Kind) < 0, "ordinary waves never pick the goblin");
            int seen = 0, stuck = 0, extra = 0;
            for (int f = 1; f <= 6; f++) for (int k = 0; k < 6; k++)
            {
                G.floor = f; Rooms.DebugEnter(RoomType.Fight); G.enemies.Clear(); Enemies.SpawnWave(G.room, true, true);
                var r = G.enemies.Find(q => q.kind == Rider.Kind); if (r == null) continue; seen++; // elite rooms bring the rider only (438dae1)
                if (G.enemies.Exists(q => q.kind == SkullGoblin.Kind)) extra++;
                G.enemies.Clear(); var s = Enemies.SpawnElite(SkullGoblin.Kind, r.b.p, 1); s.f[0] = 99; // the goblin at the elite's own spot
                var body = s.R; for (float px = body.xMin + 1; px < body.xMax; px += 4) for (float py = body.yMin + 2; py < body.yMax; py += 4) if (G.room.Solid(new Vector2(px, py))) { stuck++; px = 1e9f; break; }
                if (seen == 1) { Stand(s.b.p + new Vector2(-70, 0)); yield return Wait(1f); Shot("room"); yield return null; }
            }
            CheckMelee(seen > 0 && extra == 0, $"elite rooms bring the rider only, never the goblin ({seen}/36 rooms, {extra} goblins)"); CheckMelee(stuck == 0, $"no goblin starts inside a wall ({stuck})");
            yield return null; Application.Quit();
        }

        IEnumerator RiderFlow()
        {
            G.NewRun(); god = true; G.floor = 2; Rooms.DebugEnter(RoomType.Heal); yield return Wait(.8f);
            foreach (var (sheet, count) in new[] { ("rider_move", 6), ("rider_idle", 2), ("rider_axe", 6), ("rider_charge", 5) }) CheckMelee(Draw.Has(sheet) && Draw.Frames(sheet) == count, $"{sheet} has {count} frames");
            float y = G.room.spawn.y; var e = Enemies.SpawnElite(Rider.Kind, new Vector2(90, y), 1); e.f[0] = 99; Stand(new Vector2(330, y)); yield return Wait(1.2f);
            for (int i = 0; i < 12; i++) { Shot("walk" + i.ToString("00")); yield return Wait(.125f); }
            yield return RiderAttack("axe", 40, false); yield return RiderAttack("axemiss", 40, true);
            yield return RiderAttack("charge", 130, false); yield return RiderAttack("chargemiss", 130, true);
            G.enemies.Clear(); e = Enemies.SpawnElite(Rider.Kind, new Vector2(200, y), 1); Stand(new Vector2(235, y)); yield return Wait(.6f); e.f[0] = 0;
            for (int i = 0; i < 60 && e.state != 1; i++) yield return null; e.Hurt(1, Vector2.right); yield return null; CheckMelee(e.state == 1, "a hit does not break the wind-up");
            CheckMelee(Fx.Hits > 0, "a hit draws its burst");
            foreach (var sheet in new[] { "rider_move", "rider_idle", "rider_axe", "rider_charge" }) CheckMelee(Draw.Frames(sheet + "_aura") == Draw.Frames(sheet) * 6, sheet + " has its lights");
            e.Hurt(e.maxHp * .4f, Vector2.right); yield return Wait(.05f); Shot("bar"); yield return null; yield return Wait(.05f); Shot("bar2"); yield return null;
            e.Hurt(1e9f, Vector2.zero); CheckMelee(e.dead, "the rider can be killed"); yield return Wait(.3f);
            // how long the starting relic needs, shooting without a pause
            G.NewRun(); G.floor = 2; Rooms.DebugEnter(RoomType.Heal); G.enemies.Clear(); e = Enemies.SpawnElite(Rider.Kind, new Vector2(260, y), 1); e.stun = 99; Stand(new Vector2(200, y)); int ticks = 0;
            Inp.bot = () => { G.P.aim = Vector2.right; Inp.fire = true; e.stun = 99; }; while (!e.dead && ticks++ < 5400) yield return null; Inp.bot = null;
            CheckMelee(ticks is > 840 and < 1500, $"the starting relic needs {ticks / 60f:F1} s of steady fire for a floor 2 rider ({e.maxHp:F0} hp)"); Shots.Clear();

            // the archer: a sight first, then one straight arrow along it
            G.enemies.Clear(); Stand(new Vector2(330, y)); e = Enemies.Spawn("archer", new Vector2(180, y)); yield return Wait(.6f); e.f[0] = 0;
            for (int i = 0; i < 60 && e.state != 1; i++) yield return null; yield return Wait(.35f); Shot("sight"); yield return null; yield return Wait(.45f); Shot("locked"); var lane = new Vector2(e.f[1], e.f[2]); Stand(new Vector2(330, y + 60));
            for (int i = 0; i < 60 && Shots.all.Count == 0; i++) yield return null;
            CheckMelee(Shots.all.Count == 1 && Shots.all[0].sheet == "shot_arrow" && Vector2.Angle(Shots.all[0].v, lane) < 1, "one arrow flies along the locked sight"); yield return Wait(.15f); Shot("arrow"); yield return null;
            Shots.Clear(); G.enemies.Clear(); Stand(new Vector2(240, y)); yield return Wait(.4f);

            // the dash goes to the cursor, whatever the keys say
            foreach (var (aim, keys, want) in new[] { (Vector2.left, 1, Vector2.left), (new Vector2(.6f, .8f), -1, new Vector2(.6f, .8f)), (new Vector2(.6f, -.8f), -1, Vector2.right) })
            {
                Stand(new Vector2(240, y)); yield return Wait(1.6f); Stand(new Vector2(240, y)); G.P.face = keys; Vector2 was = G.P.b.p; bool pressed = false;
                Inp.bot = () => { G.P.aim = aim; Inp.x = keys; Inp.dash = !pressed; pressed = true; }; yield return null; yield return null; for (int i = 0; i < 30 && G.P.dashing; i++) yield return null; Inp.bot = null;
                CheckMelee(Vector2.Angle(G.P.b.p - was, want) < 12, $"dash aimed at {aim} moves {G.P.b.p - was}");
                int rest = 0; while (Player.DashCd01 < 1 && rest++ < 200) yield return null; CheckMelee(rest is > 75 and < 92, $"the dash is back after {rest / 60f + .13f:F2} s");
            }
            int good = 0, stuck = 0, tries = 0;
            for (int f = 1; f <= 6; f++) for (int k = 0; k < 4; k++)
            {
                G.floor = f; Rooms.DebugEnter(RoomType.Fight); G.enemies.Clear(); tries++;
                Enemies.SpawnWave(G.room, true, true); var r = G.enemies.Find(q => q.kind is Rider.Kind or FireSkull.Kind or SkullGoblin.Kind); if (r == null) continue; good++;
                r.f[0] = 99; var body = r.R; for (float px = body.xMin + 1; px < body.xMax; px += 6) for (float py = body.yMin + 2; py < body.yMax; py += 6) if (G.room.Solid(new Vector2(px, py))) { stuck++; px = 1e9f; break; }
            }
            CheckMelee(good == tries, $"every elite second wave brings an elite, rider, skull or goblin ({good}/{tries})"); CheckMelee(stuck == 0, $"no elite starts inside a wall ({stuck})");
            G.floor = 3; Rooms.DebugEnter(RoomType.Fight); G.enemies.Clear(); Enemies.SpawnWave(G.room, true, true); var boss = G.enemies.Find(q => q.kind == Rider.Kind);
            if (boss != null) { Stand(boss.b.p + Vector2.left * 60); yield return Wait(1f); Shot("room"); yield return null; }
            yield return null; Application.Quit();
        }

        // -qafloor 20: stills of every theme and room type for judging the look (add -nolook for the same stills without Look.cs)
        IEnumerator LookTour()
        {
            god = true;
            G.NewRun(true); yield return Wait(1f); Shot("town"); yield return null;
            // the staged screens: cards being dealt, then settled; an item popup; a banner unfolding
            G.NewRun(); yield return Wait(.5f);
            Items.OpenTarotPick(); yield return new WaitForSecondsRealtime(.16f); Shot("pick_deal"); yield return null;
            yield return new WaitForSecondsRealtime(.8f); Shot("pick"); yield return null; Items.Choose(0);
            Items.Give("hell", null); Items.Give("relic", null, 4); yield return new WaitForSecondsRealtime(.35f); Shot("get"); yield return null;
            Hud.Banner("정화 완료", "출구가 열렸다"); yield return new WaitForSecondsRealtime(.12f); Shot("banner_in"); yield return null;
            foreach (int f in new[] { 1, 3, 5 })
            {
                G.NewRun(); G.floor = f; Rooms.StartFloor(); G.P.blood = 200;
                Inp.bot = Bot; yield return Wait(2.2f); Shot($"t{f}_fight"); yield return null; Inp.bot = null;
                foreach (var type in new[] { RoomType.Shop, RoomType.Chest, RoomType.Altar, RoomType.Rift, RoomType.Dice, RoomType.Heal, RoomType.Event, RoomType.Start })
                {
                    if (f != 1 && type is RoomType.Dice or RoomType.Start or RoomType.Rift) continue;
                    Rooms.DebugEnter(type); yield return Wait(.9f); Shot($"t{f}_{type}"); yield return null;
                }
                Rooms.DebugEnter(RoomType.Boss); yield return Wait(.5f); Shot($"t{f}_bossintro"); yield return null;
                for (int i = 0; i < 400 && Bosses.Intro; i++) yield return null;
                Inp.bot = Bot; yield return Wait(2.5f); Shot($"t{f}_boss"); yield return null; Inp.bot = null;
            }
            Application.Quit();
        }

        /// -qafloor 21: every calm room, arena and fight map: a still of each, and in fights a walk from P to X.
        IEnumerator MapTour()
        {
            god = true; G.NewRun(); yield return Wait(.5f);
            // every calm map with every prop that stands in it, plain and mirrored
            var calmTypes = new[] { RoomType.Shop, RoomType.Chest, RoomType.Altar, RoomType.Rift, RoomType.Dice, RoomType.Heal, RoomType.Event };
            for (int i = 0; i < Rooms.MapCount("calm"); i++)
                foreach (var type in calmTypes)
                {
                    if (type == RoomType.Rift && i == 3) continue; // the crypt never hosts the colossus
                    G.floor = 1 + i % 5; Rooms.DebugMap("calm", i, type, type == RoomType.Dice || type == RoomType.Event); yield return Wait(.4f);
                    Shot($"c{i + 1}_{type}"); yield return null;
                }
            // every arena against the floor 1 boss: the bot fights a while, the player must stay inside the boss's reach
            for (int i = 0; i < Rooms.MapCount("arena"); i++)
            {
                G.floor = 1; G.P.hp = G.P.maxHp; Rooms.DebugMap("arena", i); yield return Wait(.4f);
                for (int k = 0; k < 400 && Bosses.Intro; k++) yield return null;
                Inp.bot = Bot; yield return Wait(5f); Inp.bot = null;
                var boss = G.enemies.Find(e => e.boss);
                CheckMelee(boss != null && !boss.dead, $"arena {i + 1}: floor 1 boss is up after 5 s of fighting");
                Shot($"furfur_arena{i + 1}"); yield return null;
            }
            foreach (var kind in new[] { "calm", "arena", "fight" })
                for (int i = 0; i < Rooms.MapCount(kind); i++)
                {
                    G.floor = 1 + i % 5; Rooms.DebugMap(kind, i); yield return Wait(.6f);
                    if (kind == "arena") for (int k = 0; k < 400 && Bosses.Intro; k++) yield return null;
                    Shot($"{kind}{i + 1}"); yield return null;
                    if (kind != "fight") continue;
                    foreach (var e in G.enemies) e.dead = true; // only the ground is under test
                    var r = G.room; float t0 = Time.time;
                    Inp.bot = () => { float d = r.exit.x - G.P.b.p.x; Steer(Mathf.Abs(d) < 6 ? 0 : Mathf.Sign(d)); Inp.jumpHeld = true; if (G.P.b.wallL || G.P.b.wallR || G.P.b.ground && Time.frameCount % 40 == 0) Inp.jump = true; };
                    while (Time.time - t0 < 25 && !(Mathf.Abs(r.exit.x - G.P.b.p.x) < 10 && Mathf.Abs(r.exit.y - G.P.b.p.y) < 20)) yield return null;
                    Inp.bot = null;
                    CheckMelee(Mathf.Abs(r.exit.x - G.P.b.p.x) < 10, $"fight map {i + 1}: P walks to X ({Time.time - t0:0.0}s)");
                }
            Application.Quit();
        }

        IEnumerator SmallImpFlow()
        {
            const string K = Enemies.SmallImp.Kind;
            G.NewRun(); G.floor = 1; Rooms.DebugEnter(RoomType.Heal); yield return Wait(.8f);
            foreach (var (sheet, count) in new[] { (K + "_move", 6), (K + "_hit", 2), (K + "_atk", 4) }) CheckMelee(Draw.Has(sheet) && Draw.Frames(sheet) == count, $"{sheet} has {count} frames");
            float y = G.room.spawn.y; G.enemies.Clear(); god = true; Stand(new Vector2(340, y));
            var e = Enemies.Spawn(K, new Vector2(100, y)); e.face = 1; e.f[0] = 99; // no jab yet: watch it run
            yield return Wait(.55f); float from = e.b.p.x; int t = 0;
            for (; t < 240 && G.PC.x - e.b.p.x > 40; t++) { if (t % 6 == 0 && t < 72) Shot("si_run" + (t / 6).ToString("00")); yield return null; }
            float speed = (e.b.p.x - from) / Mathf.Max(1, t) * 60;
            CheckMelee(speed > 95, $"runs at the player at {speed:F0} px/s (player 135)");
            // the jab: wind-up, thrust, impact, recover
            god = false; G.P.inv = 0; int souls = G.P.hp; e.f[0] = 0; bool wound = false, struck = false;
            for (int i = 0; i < 120 && !(struck && e.state == 3); i++)
            {
                Stand(new Vector2(e.b.p.x + 20 * e.face, y));
                if (e.state == 1 && !wound) { wound = true; yield return Wait(.2f); Shot("si_wind"); }
                if (e.state == 2 && !struck) { struck = true; Shot("si_jab"); }
                yield return null;
            }
            CheckMelee(wound && struck, "winds up, then jabs");
            CheckMelee(G.P.hp == souls - 1, $"the jab takes one half soul ({souls} -> {G.P.hp})");
            god = true; yield return Wait(.1f); Shot("si_recover"); yield return Wait(.6f);
            // the flinch: hit pose, no chasing while it lasts
            Stand(new Vector2(e.b.p.x + 120, y)); e.f[0] = 99; yield return Wait(.3f);
            e.Hurt(1, Vector2.left, null, 60); yield return null;
            CheckMelee(Enemies.SmallImp.Flinching(e), "a hit makes it flinch"); Shot("si_hit0"); yield return Wait(.17f); Shot("si_hit1");
            yield return Wait(.2f); CheckMelee(!Enemies.SmallImp.Flinching(e), "the flinch ends");
            float gap = Mathf.Abs(G.PC.x - e.C.x); yield return Wait(.5f);
            CheckMelee(Mathf.Abs(G.PC.x - e.C.x) < gap - 30, "after the flinch it runs at the player again");
            // a hit during the wind-up still breaks the attack
            Stand(new Vector2(e.b.p.x + 20 * e.face, y)); e.f[0] = 0; for (int i = 0; i < 90 && e.state != 1; i++) { Stand(new Vector2(e.b.p.x + 20 * e.face, y)); yield return null; }
            e.Hurt(1, Vector2.right); CheckMelee(e.state == 3 && e.stun > .2f && Enemies.SmallImp.Flinching(e), "a hit in the wind-up breaks the jab");
            // it chases a player it cannot see (high up and far away)
            G.enemies.Clear(); e = Enemies.Spawn(K, new Vector2(60, y)); e.f[0] = 99; Stand(new Vector2(420, y)); yield return Wait(.5f); from = e.b.p.x; yield return Wait(1f);
            CheckMelee(e.b.p.x - from > 80, $"keeps after a far player ({e.b.p.x - from:F0} px in 1 s)");
            int seen = 0;
            for (int i = 0; i < 20; i++) { G.floor = 1; Rooms.DebugEnter(RoomType.Fight); G.enemies.Clear(); Enemies.SpawnWave(G.room, false, false); Enemies.DropWave(); if (G.enemies.Exists(q => q.kind == K)) seen++; }
            CheckMelee(seen > 0, $"floor 1 waves bring small imps ({seen}/20)");
            G.floor = 1; Rooms.DebugEnter(RoomType.Fight); G.enemies.Clear(); Enemies.DropWave();
            for (int i = 0; i < 3; i++) Enemies.Spawn(K, G.room.spawn + Vector2.right * (110 + 30 * i));
            yield return Wait(1.4f); Shot("si_room"); yield return null;
            yield return null; Application.Quit();
        }

        IEnumerator Run()
        {
            if (qfloor == 21) { yield return MapTour(); yield break; }
            if (qfloor == 20) { yield return LookTour(); yield break; }
            if (qfloor == 11) { yield return DepthPrototype(); yield break; }
            if (qfloor == 10) { yield return MeleePrototype(); yield break; }
            if (qfloor == 19) { yield return FurfurFlow(); yield break; }
            if (qfloor == 17) { yield return RiderFlow(); yield break; }
            if (qfloor == 23) { yield return SmallImpFlow(); yield break; }
            if (qfloor == 24) { yield return SkullFlow(); yield break; }
            if (qfloor == 22) { yield return GoblinFlow(); yield break; }
            if (qfloor == 16) { yield return TownFlow(); yield break; }
            if (qfloor == 15) { yield return MapAndStage(); yield break; }
            if (qfloor == 14) { yield return ItemFlow(); yield break; }
            if (qfloor == 13) { yield return CombatFeel(); yield break; }
            if (qfloor == 12) { yield return LevelWalkthrough(); yield break; }
            yield return Wait(.5f); Shot("title"); yield return null;
            G.NewRun(true); yield return Wait(.6f); HubLog("enter"); Shot("hub0"); yield return null;
            if (qfloor == 7) { yield return HubStills(); yield break; }
            // out of the throne room by its door, like a player
            Inp.bot = () =>
            {
                float delta = G.room.exit.x - G.P.b.p.x;
                Steer(Mathf.Abs(delta) < 6 ? 0 : Mathf.Sign(delta));
                Inp.jumpHeld = true; if (G.P.b.wallL || G.P.b.wallR) Inp.jump = true; // up the step to the door terrace
                if (Mathf.Abs(delta) < 14) Inp.interact = true;
            };
            for (int i = 0; Hub.on && i < 600; i++) yield return null;
            Inp.bot = null; if (Hub.on) { Log("hub door TIMEOUT"); G.NewRun(); }
            god = true; if (qfloor > 1 && qfloor <= G.LAST) { G.floor = qfloor; Rooms.StartFloor(); G.P.blood = 200; } yield return Wait(.6f); Log("start"); Shot("start"); yield return null;
            panel = true; yield return null; Shot("debug"); yield return null; panel = false;
            Items.OpenRelicPick(); yield return null; yield return null; Shot("grade"); yield return null; Items.Choose(0); yield return null;
            if (qfloor == 9) { Rooms.DebugEnter(RoomType.Rift); yield return Wait(1f); Shot("rift"); yield return null; Application.Quit(); yield break; } // -qafloor 9 = rift room still
            if (qfloor == 8) // curse still: prices with the tax curse
            {
                Prices(); Items.Give("curse", "tax"); Prices();
                Rooms.DebugEnter(RoomType.Rift); yield return Wait(1f); Shot("tax"); yield return null;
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
