// Enemies: the minion kinds (side view with gravity), waves by floor, enemy bullets, kill drops.
// Numbers ported from card-dungeon-unity Enemies.cs: ET hp, HP_UP 6, HARD per floor, shot speed +4% per floor,
// per-kill heart chance 1% (25% a full soul), hell item 12% (source rolls it on fight-room clear: here on the room's last kill).
// State ids for every kind: 0 move, 1 wind-up (_atk frame 0), 2 strike (frame 1), 3 recover (frame 2).
// f[7] = spawn-in delay (no AI, drawn fading in); f[6] = 1 for a split small slime; other f[] are per kind (see each case).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Hell
{
    public static class Enemies
    {
        // per kind: source ET hp (imp=dice, bat=bat, archer=archer, hound=spear, mage=mage, eye=turret, brute=hat, slime=slime),
        // body size, wind-up seconds, flyer, ignores knockback, first floor it appears on
        static readonly Dictionary<string, (float hp, float w, float h, float wind, bool fly, bool noKnock, int floor)> K = new()
        {
            ["imp"] = (14, 10, 18, .45f, false, false, 1), ["bat"] = (5, 12, 10, .45f, true, false, 1), ["archer"] = (10, 10, 20, SNIPE_WIND, false, false, 2),
            ["hound"] = (12, 22, 14, .55f, false, false, 2), ["mage"] = (12, 10, 20, .55f, true, false, 3), ["eye"] = (16, 12, 20, .6f, true, true, 3),
            ["blade"] = (13, 11, 19, .35f, false, false, 1),
            ["guard"] = (18, 16, 22, .5f, false, false, 1),
            [Rider.Kind] = (85, 34, 46, Rider.AXE_WIND, false, true, 1), // the elite rooms' rider, see Rider.cs
            [FireSkull.Kind] = (60, 24, 64, FireSkull.GATHER, true, true, 1), // the elite rooms' fire-wing skull, see FireSkull.cs
            [SkullGoblin.Kind] = (55, 16, 24, SkullGoblin.WIND, false, true, 1), // the elite rooms' skull goblin, see SkullGoblin.cs
            ["brute"] = (18, 26, 34, .6f, false, true, 4), ["slime"] = (8, 14, 10, .4f, false, false, 1),
            // drawn kinds by size class (cell): small ghoul and spitter (24x24), medium cultist (32x40) and ram (48x40), large behemoth (72x64)
            ["ram"] = (22, 28, 26, .7f, false, false, 1), ["ghoul"] = (9, 10, 15, .3f, false, false, 1),
            ["spitter"] = (11, 20, 14, .6f, false, false, 1), ["cultist"] = (12, 12, 28, .9f, false, false, 2),
            ["behemoth"] = (45, 40, 52, 1.1f, false, true, 2), // the large melee: slow, a long two-fist slam
            [SmallImp.Kind] = (10, 12, 24, SmallImp.WIND, false, false, 1), // fast and relentless, a short pitchfork jab; see the SmallImp block
            // reworked kinds on existing sheets (LOOK): a lobbed bomb that sits and bursts, a pack of tiny bats that dart in turn,
            // a digger that travels under the floor and erupts beneath the player, a caster that blinks in beside the player and bursts a ring
            ["bomber"] = (11, 10, 18, .6f, false, false, 2), ["swarm"] = (2, 8, 6, .45f, true, false, 2),
            ["burrower"] = (16, 18, 14, .6f, false, false, 3), ["blinker"] = (12, 10, 20, .6f, true, false, 4),
        };
        /// Sheet, tint and size for kinds drawn with another kind's sheet.
        static readonly Dictionary<string, (string sheet, Color tint, float scale)> LOOK = new()
        {
            ["guard"] = ("brute", Color.white, 1), ["blade"] = ("imp", Color.white, 1),
            ["bomber"] = ("imp", new Color(1, .72f, .45f), 1.1f), ["swarm"] = ("bat", new Color(.95f, .3f, .32f), .5f),
            ["burrower"] = ("hound", new Color(.82f, .64f, .46f), 1), ["blinker"] = ("mage", new Color(.8f, .62f, 1), 1.1f),
        };
        static readonly Dictionary<string, string> NAME = new() { ["bomber"] = "폭탄 임프", ["swarm"] = "핏빛 박쥐 떼", ["burrower"] = "굴착 사냥개", ["blinker"] = "점멸 주술사" };
        /// Kinds that fight from range; a wave keeps them near RANGED_SHARE and never has more than RANGED_ALIVE alive.
        static readonly HashSet<string> RANGED = new() { "archer", "mage", "eye", "spitter", "cultist", "bomber", "blinker" };
        const float RANGED_SHARE = .3f, TRICKLE_GAP = .35f;
        const int WAVE_BASE = 11, ALIVE_MAX = 7, RANGED_ALIVE = 3, BIG_ALIVE = 1, THEME_MELEE = 3, THEME_RANGED = 2;
        const float SIGIL = .8f; // a trickled-in enemy's spawn-in: the floor mark shows this long before it can act
        static readonly Queue<string> queue = new(); // the rest of the current wave, sent in as the field thins
        static Room queueRoom; static bool queueInner; static float trickle;
        static readonly Color BILE = new(1, .62f, .12f), FIRE = new(1, .42f, .12f);
        public static readonly string[] KINDS = K.Keys.Where(k => k is not (Rider.Kind or FireSkull.Kind or SkullGoblin.Kind)).ToArray(); // the kinds ordinary waves pick from (elites come only by SpawnWave's elite)
        const float SNIPE_WIND = .95f, SNIPE_LOCK = .25f, SNIPE_SPEED = 360, SNIPE_RANGE = 400; // the archer: aims, holds still, then looses one fast arrow
        static readonly float[] HARD = { 1, 1, 1.4f, 1.8f, 2.2f };
        const float HP_UP = 6;
        static float HpScale => 2.5f * HP_UP * (1 + .5f * (G.floor - 1)) * HARD[Mathf.Clamp(G.floor - 1, 0, 4)];
        static float Spd => 1 + .04f * (G.floor - 1);
        static readonly Color DUST = new(.45f, .3f, .3f), SMOKE = new(.35f, .1f, .2f), BLOOD = new(.8f, .12f, .22f),
            MARK = new(1, .22f, .12f), SOUL = new(.75f, .95f, 1), WIND_TINT = new(1, .5f, .42f);
        const int ELITE_GOLD = 10;
        static bool inited; static Room preyRoom;

        public static void Init()
        {
            if (inited) return; inited = true;
            G.OnKill += OnKill;
            G.OnHit += (e, _, s) =>
            {
                if (e.kind == SmallImp.Kind && !e.dead) e.f[5] = e.t + SmallImp.FLINCH;
                if (e.kind == Rider.Kind) Rider.Hit(e); else if (e.kind == FireSkull.Kind) FireSkull.Hit(e, s); else if (e.kind == SkullGoblin.Kind) SkullGoblin.Hit(e);
            };
        }

        public static Enemy Spawn(string kind, Vector2 feet)
        {
            var k = K[kind];
            var e = new Enemy { kind = kind, name = NAME.TryGetValue(kind, out var n) ? n : kind, b = new Body { p = feet, w = k.w, h = k.h, g = k.fly ? 0 : 1 }, tick = Tick, draw = DrawE };
            e.flying = k.fly; e.noKnock = k.noKnock;
            e.hp = e.maxHp = k.hp * HpScale; e.face = G.Chance(.5f) ? 1 : -1;
            e.f[0] = G.Range(.3f, 1f); e.f[7] = .5f;
            if (kind == "bat") { e.f[0] = feet.x; e.f[1] = feet.y; e.f[2] = G.Range(1f, 1.8f); }
            if (kind == "eye") e.f[1] = e.face;
            if (kind == "swarm") { e.f[0] = G.Range(0, 6.283f); e.f[1] = G.Range(1.2f, 2.6f); }
            Puff(e, .45f);
            G.enemies.Add(e); return e;
        }
        static string Silhouette(string kind) => LOOK.TryGetValue(kind, out var l) ? l.sheet : kind;
        // shortcut: a kind whose sheet is missing is left out of waves instead of drawn as a placeholder box; drop once all art is in
        static bool HasArt(string kind) => Draw.Has(Silhouette(kind) + "_move");
        static void Puff(Enemy e, float life) => Fx.Burst(e.C, SMOKE, 10, 60, life, 3, -40);
        /// A spawn point lifted to hover height when it sits on the floor (flyers).
        static Vector2 Hover(Vector2 p) => Phys.FloorAt(p.x, p.y) ? p + Vector2.up * 28 : p;
        /// Spawn at a room spawn point: bats and mages hover (the eye stands on its stalk).
        public static Enemy SpawnAt(string kind, Vector2 p)
        {
            if (kind == "swarm") // one wave slot is a pack of three, spread around the ring they circle on
                for (int i = 1; i < SWARM; i++) { var m = Spawn(kind, Hover(p) + new Vector2(G.Range(-12, 12), G.Range(0, 14))); m.f[0] = i * 6.283f / SWARM; }
            return Spawn(kind, kind is "bat" or "mage" or "swarm" or "blinker" ? Hover(p) : p);
        }
        const int SWARM = 3;
        /// A crowned enemy: hp times the health, a purse of gold on death. Crowned minions also carry one affix (see AFFIX).
        public static Enemy SpawnElite(string kind, Vector2 p, float hp = 5)
        {
            var e = Spawn(kind, p); e.elite = true; e.hp = e.maxHp = e.maxHp * hp;
            if (System.Array.IndexOf(KINDS, kind) >= 0 && G.room?.type != RoomType.Event) // duels stay a plain 1대1
            {
                var a = G.Pick(AFFIX); // the plate only on walkers that turn away now and then; on a shooter or flyer it would never come down
                e.data = a == SHIELD && (kind is "guard" or "burrower" || K[kind].fly || RANGED.Contains(kind)) ? SPLIT : a;
            }
            return e;
        }
        // Minion elite affixes, named in Korean over the crown: 분열 splits in two on death, 방패 turns shots from the front
        // unless it is attacking (hit it mid-swing, from behind or up close), 폭발 leaves a fused bomb that bursts into a ring of bullets.
        const string SPLIT = "분열", SHIELD = "방패", BLAST = "폭발";
        static readonly string[] AFFIX = { SPLIT, SHIELD, BLAST };
        const float FUSE = .75f; const int BLAST_N = 8;
        static string Affix(Enemy e) => e.data as string;
        static Color AffixCol(string a) => a == SPLIT ? new Color(.55f, 1, .4f) : a == SHIELD ? Pal.Gold : FIRE;
        /// Curse prey: one more elite in every fight room; it carries a purse. Called every tick by the main loop.
        public static void Prey()
        {
            if (!Items.HasCurse("prey") || preyRoom == G.room || G.room.type != RoomType.Fight || G.room.cleared || G.enemies.Count == 0 || G.room.spawns.Count == 0) return;
            preyRoom = G.room;
            var points = BattlePoints(G.room, G.room.fightWave == 2);
            if (points.Length == 0) return;
            SpawnElite(G.Pick(KINDS.Where(k => HasArt(k) && k != "behemoth").ToArray()), G.Pick(points)); // a crowned behemoth would be a second boss
            Hud.Toast("사냥감이 쫓긴다");
        }

        /// Fills the current room with a wave for G.floor (uses G.room.spawns). Called by Rooms when a Fight room starts.
        static Enemy lead;
        static bool reinforcementPending;

        public static void StartMeleeEncounter(int encounter, Room room)
        {
            reinforcementPending = encounter != 2;
            var points = BattlePoints(room, false);
            lead = Spawn(encounter == 1 ? "blade" : encounter == 2 ? "guard" : "hound", points[0]);
            lead.face = -1;
            if (encounter == 2)
            {
                var archer = Spawn("archer", points[1]);
                archer.f[0] = 1.25f;
            }
        }

        public static void ReinforceMeleeEncounter(Room room)
        {
            if (room.meleeEncounter == 0 || !reinforcementPending || (!lead.dead && lead.state < 3)) return;
            reinforcementPending = false;
            Spawn("blade", BattlePoints(room, false)[1]);
        }

        public static bool BlocksProjectile(Enemy e, Shot shot)
        {
            if (!(e.kind == "guard" || Affix(e) == SHIELD) || e.state != 0 || shot.tag == (object)BLAST || (shot.p.x - e.C.x) * e.face < 0 ||
                shot.v.x * e.face >= 0 || shot.p.y > e.R.yMax - 2) return false;
            Fx.Burst(shot.p, Pal.Gold, 6, 60);
            return true;
        }

        static Vector2[] BattlePoints(Room room, bool inner)
        {
            return room.spawns.Where(point => room.InInnerBattle(point) == inner)
                .OrderBy(point => (point - room.spawn).sqrMagnitude).ToArray();
        }

        public static void SpawnWave(Room room, bool inner, bool elite)
        {
            var points = BattlePoints(room, inner);
            if (points.Length == 0) return;
            string[] fixedKinds = !inner ? null : room.meleeEncounter switch
            {
                1 => new[] { "blade", "imp" },
                2 => new[] { "guard", "archer", "blade" },
                3 => new[] { "hound", "blade", "imp" },
                _ => null
            };
            if (elite && inner) SpawnElite(Rider.Kind, Rider.Roomiest(points), 1);
            if (fixedKinds != null)
            {
                for (int i = 0; i < Mathf.Min(fixedKinds.Length, points.Length); i++) SpawnAt(fixedKinds[i], points[i]);
                return;
            }
            var pool = KINDS.Where(k => K[k].floor <= G.floor && HasArt(k)).ToArray();
            // each wave draws from a few kinds only, so one room is ghouls and rams and the next slimes and spitters
            // deeper floors mix more kinds per wave: 3 melee + 2 ranged on floor 1, 5 + 3 by floor 5
            var ranged = pool.Where(RANGED.Contains).OrderBy(_ => G.Range(0f, 1f)).Take(THEME_RANGED + (G.floor - 1) / 3).ToArray();
            var melee = pool.Where(k => !RANGED.Contains(k)).OrderBy(_ => G.Range(0f, 1f)).Take(THEME_MELEE + (G.floor - 1) / 2).ToArray();
            int total = WAVE_BASE + G.floor - 1, shooters = ranged.Length == 0 ? 0 : Mathf.RoundToInt(total * RANGED_SHARE);
            queue.Clear(); queueRoom = room; queueInner = inner; trickle = 0;
            var small = melee.Where(k => k != "behemoth").ToArray(); bool big = false;
            for (int i = 0; i < total; i++) // the shooters spread evenly through the wave; at most one behemoth
            {
                string k = (i + 1) * shooters / total > i * shooters / total ? G.Pick(ranged) : G.Pick(melee);
                if (k == "behemoth") { if (big && small.Length > 0) k = G.Pick(small); big = true; }
                queue.Enqueue(k);
            }
            // the opening group: up to ALIVE_MAX, two to a spawn point, nudged apart and fading in one after another
            for (int i = 0; i < ALIVE_MAX && NextKind() is string kind; i++)
            {
                int lap = i / points.Length;
                var e = SpawnAt(kind, kind == "behemoth" ? Rider.Roomiest(points) : points[i % points.Length] + Vector2.right * (lap % 2 == 0 ? 1 : -1) * 14 * lap);
                e.f[7] = .5f + .2f * lap;
            }
            // elite rooms: the outer wave brings one crowned minion with an affix (the rider waits in the inner wave)
            if (elite && !inner && small.Length > 0) SpawnElite(G.Pick(small), G.Pick(points), 3).f[7] = SIGIL + .4f;
        }

        /// Takes the next queued kind that may come in now (shooters and the behemoth have alive caps), or null if none may.
        static string NextKind()
        {
            int shooting = 0, big = 0;
            foreach (var e in G.enemies) if (!e.dead) { if (RANGED.Contains(e.kind)) shooting++; if (e.kind == "behemoth") big++; }
            for (int i = 0; i < queue.Count; i++) // held kinds go to the back
            {
                var k = queue.Dequeue();
                if (RANGED.Contains(k) ? shooting < RANGED_ALIVE : k != "behemoth" || big < BIG_ALIVE) return k;
                queue.Enqueue(k);
            }
            return null;
        }

        /// Forgets the rest of the wave (QA's kill-all).
        public static void DropWave() => queue.Clear();
        /// Sends in the rest of the wave as the field thins; true while kinds are still waiting (the room is not clear yet).
        public static bool WavePending(Room room)
        {
            if (queueRoom != room) { queue.Clear(); queueRoom = null; return false; }
            if (queue.Count == 0) return false;
            trickle -= G.DT;
            if (trickle > 0 || G.enemies.Count(e => !e.dead) >= ALIVE_MAX) return true;
            var far = BattlePoints(room, queueInner).Where(p => (p - G.P.b.p).sqrMagnitude > 90 * 90).ToArray();
            if (far.Length == 0 || NextKind() is not string kind) return true;
            SpawnAt(kind, kind == "behemoth" ? Rider.Roomiest(far) : G.Pick(far)).f[7] = SIGIL; // the big body needs floor room, like the rider
            trickle = TRICKLE_GAP;
            return true;
        }

        public static void InterruptAttack(Enemy enemy)
        {
            enemy.b.v = Vector2.zero;
            Go(enemy, 3);
            enemy.Stun(.22f);
            Fx.Burst(enemy.C, Pal.Gold, 4, 54, .17f);
        }

        /// Shared helper: an enemy bullet (red). dmg in half souls.
        public static Shot Bullet(Vector2 p, Vector2 v, int dmg = 1, float r = 3) =>
            Shots.Add(new Shot { p = p, v = v, dmg = dmg, r = r, friendly = false, life = 4, knock = 0, sheet = "shot_enemy", col = new Color(1, .38f, .15f) });

        // ---------- shared AI helpers ----------
        static void Touch(Enemy e, Rect r) => Player.HurtIn(r, 1, e.C);
        internal static bool Sees(Enemy e, float range) => (G.PC - e.C).sqrMagnitude < range * range && Phys.Sight(e.C, G.PC);
        internal static void Go(Enemy e, int s) { e.state = s; e.st = 0; }
        /// Free and floored `dist` px ahead of the feet in the facing direction.
        internal static bool Clear(Enemy e, float dist) { float x = e.b.p.x + e.face * dist; return !G.room.Solid(new Vector2(x, e.b.p.y + 4)) && Phys.FloorAt(x, e.b.p.y); }
        /// Knockback decays instead of being overwritten by the walk speed.
        internal static void Steer(Enemy e, float vx) => e.b.v.x = Mathf.Abs(e.b.v.x - vx) > 60 ? e.b.v.x * .85f : vx;
        /// Walk forward; at a wall or ledge turn (patrol) or just stop.
        internal static void Walk(Enemy e, float sp, bool turn = true)
        {
            if (e.b.ground && !Clear(e, e.b.w / 2 + 3)) { if (turn) e.face = -e.face; sp = 0; }
            Steer(e, e.face * sp);
        }
        internal static Vector2 Front(Enemy e) => new(e.b.p.x + e.face * (e.b.w / 2 + 2), e.b.p.y + e.b.h * .5f);
        /// Recover state: stand still, then back to moving with a new cooldown in f0.
        internal static void Recover(Enemy e, float time, float cdMin, float cdMax) { Steer(e, 0); if (e.st > time) { Go(e, 0); e.f[0] = G.Range(cdMin, cdMax); } }
        /// Run at the player: jump a wall or a gap ahead (unless the player is below), and now and then leap toward a player above.
        internal static void Chase(Enemy e, Vector2 d, float sp)
        {
            var b = e.b;
            if (Mathf.Abs(d.x) > 4) e.face = d.x > 0 ? 1 : -1;
            if (b.ground)
            {
                float ahead = b.p.x + e.face * (b.w / 2 + 3);
                bool wall = G.room.Solid(new Vector2(ahead, b.p.y + 4)), gap = !Phys.FloorAt(ahead, b.p.y);
                if (wall || (gap && d.y > -8) || (d.y > 24 && Mathf.Abs(d.x) < 70 && G.Chance(1.5f * G.DT)))
                { b.v.y = 330; b.ground = false; }
            }
            Steer(e, Mathf.Abs(d.x) > 6 ? e.face * sp : 0);
        }
        /// End of a hopper's wind-up: leap forward (straight up if there is no floor ahead).
        static void Hop(Enemy e, float wind, float vx, float vy, float reach) { Steer(e, 0); if (e.st >= wind) { Go(e, 2); e.b.v = new Vector2(Clear(e, reach) && Clear(e, reach / 2) ? e.face * vx : 0, vy); } }

        static void Tick(Enemy e)
        {
            if (e.f[7] > 0)
            {
                e.f[7] -= G.DT; if (!e.flying) Phys.Move(e.b);
                if (e.f[7] <= 0) Fx.Burst(e.b.p + Vector2.up * 4, MARK, 8, 70, .3f, 2, -60); // it has arrived
                return;
            }
            e.st += G.DT; float W = K[e.kind].wind; var b = e.b; var d = G.PC - e.C;
            switch (e.kind)
            {
                case "blade":
                case "guard":
                    CloseCombat(e, d);
                    break;
                case "imp": // f0 cooldown
                    e.f[0] -= G.DT;
                    if (e.state == 0)
                    {
                        if (Sees(e, 260)) Chase(e, d, 58); else Walk(e, 32);
                        if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.x) < 96 && Mathf.Abs(d.y) < 28 && Sees(e, 120)) { e.face = e.ToPlayer; Go(e, 1); }
                    }
                    else if (e.state == 1) Hop(e, W, 150, 170, 52);
                    else if (e.state == 2) { Touch(e, new Rect(b.p.x + (e.face > 0 ? 0 : -18), b.p.y + 2, 18, 14)); if (e.st > .1f && b.ground) Go(e, 3); }
                    else Recover(e, .3f, .4f, .7f);
                    break;

                case "bat": // f0,f1 hover anchor; f2 swoop timer; f3,f4 swoop velocity
                    if (e.state == 0)
                    {
                        if (Sees(e, 200)) { var to = G.PC + new Vector2(0, 40); e.f[0] = Mathf.MoveTowards(e.f[0], to.x, 25 * G.DT); e.f[1] = Mathf.MoveTowards(e.f[1], to.y, 25 * G.DT); }
                        var tgt = new Vector2(e.f[0] + Mathf.Sin(e.t * 1.3f) * 10, e.f[1] + Mathf.Sin(e.t * 2.6f) * 6);
                        b.v = (tgt - b.p) * 4; e.face = e.ToPlayer;
                        e.f[2] -= G.DT; if (e.f[2] <= 0 && Sees(e, 170)) Go(e, 1);
                    }
                    else if (e.state == 1)
                    {
                        b.v = -d.normalized * 20; e.face = e.ToPlayer;
                        if (e.st >= W) { var v = d.normalized * 230; e.f[3] = v.x; e.f[4] = v.y; Go(e, 2); }
                    }
                    else if (e.state == 2)
                    {
                        b.v = new Vector2(e.f[3], e.f[4]); Touch(e, e.R);
                        if (e.st > .7f || (e.st > .05f && (b.wallL || b.wallR || b.ceil || b.ground))) Go(e, 3);
                    }
                    else { b.v *= .9f; if (e.st > .35f) { e.f[0] = b.p.x; e.f[1] = b.p.y; e.f[2] = G.Range(1f, 1.8f); Go(e, 0); } }
                    break;

                case "archer": // f0 cooldown; f1,f2 aim direction (locked for the last part of the wind-up)
                    e.f[0] -= G.DT;
                    if (e.state == 0)
                    {
                        float ax = Mathf.Abs(d.x);
                        if (ax < 80) { e.face = -e.ToPlayer; Walk(e, 40, false); }
                        else if (ax > 170) { e.face = e.ToPlayer; Walk(e, 40, false); }
                        else { e.face = e.ToPlayer; Steer(e, 0); }
                        if (e.f[0] <= 0 && b.ground && Sees(e, 260)) { e.face = e.ToPlayer; AimBow(e); Go(e, 1); }
                    }
                    else if (e.state == 1)
                    {
                        Steer(e, 0);
                        if (e.st < W - SNIPE_LOCK) { e.face = e.ToPlayer; AimBow(e); }
                        if (e.st >= W)
                        {
                            var s = Bullet(Bow(e), new Vector2(e.f[1], e.f[2]) * SNIPE_SPEED * Spd, 1, 2.5f); s.sheet = "shot_arrow"; s.col = Color.white; s.life = SNIPE_RANGE / SNIPE_SPEED;
                            Go(e, 2);
                        }
                    }
                    else if (e.state == 2) { Steer(e, 0); if (e.st > .15f) Go(e, 3); }
                    else Recover(e, .35f, 1.3f, 1.9f);
                    break;

                case "hound": // f0 cooldown
                    e.f[0] -= G.DT;
                    if (e.state == 0)
                    {
                        if (Sees(e, 300)) Chase(e, d, 50); else Walk(e, 28);
                        if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.y) < 30 && Mathf.Abs(d.x) < 200 && Sees(e, 210)) { e.face = e.ToPlayer; Go(e, 1); }
                    }
                    else if (e.state == 1)
                    {
                        Steer(e, 0);
                        if (Mathf.FloorToInt(e.st * 60) % 6 == 0) Fx.Spark(new Vector2(b.p.x - e.face * 8, b.p.y + 1), new Vector2(-e.face * G.Range(20, 60), G.Range(20, 60)), DUST, .3f, 2, 200);
                        if (e.st >= W) Go(e, 2);
                    }
                    else if (e.state == 2) // the only contact-damage walk: chargers may run off ledges mid-dash
                    {
                        if (e.st > .05f && (e.face > 0 ? b.wallR : b.wallL)) { e.Stun(.8f); Cam.Shake(2); Fx.Burst(Front(e), DUST, 8, 70); b.v.x = 0; Go(e, 3); break; }
                        b.v.x = e.face * 260; Touch(e, e.R);
                        if (e.st > .9f) Go(e, 3);
                    }
                    else Recover(e, .4f, .8f, .8f);
                    break;

                case "mage": // f0 cooldown; f1 casts since teleport; f4 1 = homing orb, 0 = fan
                    if (e.state == 0)
                    {
                        float side = b.p.x >= G.PC.x ? 1 : -1; var tgt = G.PC + new Vector2(side * 90, 50 + Mathf.Sin(e.t * 2) * 8);
                        b.v = Vector2.ClampMagnitude(tgt - b.p, 40); e.face = e.ToPlayer;
                        e.f[0] -= G.DT; if (e.f[0] <= 0 && Sees(e, 260)) { e.f[4] = G.Chance(.5f) ? 1 : 0; Go(e, 1); }
                    }
                    else if (e.state == 1)
                    {
                        b.v *= .8f; e.face = e.ToPlayer;
                        if (e.st >= W)
                        {
                            var dir = d.normalized; var from = e.C + dir * 8;
                            if (e.f[4] == 1) { var o = Bullet(from, dir * 60 * Spd, 1, 5); o.homing = 70; o.life = 5; }
                            else for (int i = -1; i <= 1; i++) Bullet(from, V.Rot(dir, i * 15) * 110 * Spd);
                            Go(e, 2);
                        }
                    }
                    else if (e.state == 2) { b.v = Vector2.zero; if (e.st > .15f) Go(e, 3); }
                    else
                    {
                        b.v = Vector2.zero;
                        if (e.st > .3f)
                        {
                            if (++e.f[1] >= 2) Teleport(e);
                            e.f[0] = G.Range(1.2f, 1.8f); Go(e, 0);
                        }
                    }
                    break;

                case "eye": // f0 cooldown; f1,f2 aim direction (locked for the last part of the wind-up)
                    b.v = Vector2.zero; e.face = e.ToPlayer;
                    if (e.state == 0 || (e.state == 1 && e.st < W - .2f)) { var a = d.normalized; e.f[1] = a.x; e.f[2] = a.y; }
                    if (e.state == 0) { e.f[0] -= G.DT; if (e.f[0] <= 0 && Sees(e, 300)) Go(e, 1); }
                    else if (e.state == 1) { if (e.st >= W) { var a = new Vector2(e.f[1], e.f[2]); Bullet(e.C + a * 8, a * 240 * Spd); Go(e, 2); } }
                    else if (e.state == 2) { if (e.st > .12f) Go(e, 3); }
                    else if (e.st > .3f) { Go(e, 0); e.f[0] = G.Range(1.1f, 1.7f); }
                    break;

                case "brute": // f0 cooldown
                    e.f[0] -= G.DT;
                    if (e.state == 0)
                    {
                        if (Sees(e, 300)) Chase(e, d, 34); else Walk(e, 18);
                        if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.x) < 52 && Mathf.Abs(d.y) < 30) { e.face = e.ToPlayer; Go(e, 1); }
                    }
                    else if (e.state == 1)
                    {
                        Steer(e, 0);
                        if (e.st >= W)
                        {
                            Go(e, 2); Cam.Shake(3);
                            var at = new Vector2(b.p.x + e.face * 20, b.p.y + 5); Fx.Burst(at, DUST, 12, 90);
                            for (int s = -1; s <= 1; s += 2) { var w = Bullet(at, new Vector2(s * 150, 0), 1, 5); w.life = 1.4f; w.rot = false; w.scale = 1.3f; w.onTick = q => { if (G.Chance(.3f)) Fx.Spark(q.p, new Vector2(0, G.Range(20, 50)), DUST, .25f, 2, 100); }; } // shortcut: the wave runs straight, also over pits
                        }
                    }
                    else if (e.state == 2) { Steer(e, 0); Touch(e, new Rect(b.p.x + (e.face > 0 ? 0 : -34), b.p.y, 34, 30)); if (e.st > .15f) Go(e, 3); }
                    else Recover(e, .5f, .8f, .8f);
                    break;

                case "ram": // f0 cooldown; f2 1 once it has turned for a second charge; f3 this wind-up's length
                    e.f[0] -= G.DT;
                    if (e.state == 0)
                    {
                        if (Sees(e, 300)) Chase(e, d, 40); else Walk(e, 26);
                        if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.y) < 30 && Mathf.Abs(d.x) < 220 && Sees(e, 240)) { e.face = e.ToPlayer; e.f[2] = 0; e.f[3] = W; Go(e, 1); }
                    }
                    else if (e.state == 1) // paws the ground, still turning to the player
                    {
                        Steer(e, 0); e.face = e.ToPlayer;
                        if (Mathf.FloorToInt(e.st * 60) % 5 == 0) Fx.Spark(new Vector2(b.p.x - e.face * 10, b.p.y + 1), new Vector2(-e.face * G.Range(30, 70), G.Range(20, 60)), DUST, .3f, 2, 200);
                        if (e.st >= e.f[3]) Go(e, 2);
                    }
                    else if (e.state == 2)
                    {
                        if (e.st > .05f && (e.face > 0 ? b.wallR : b.wallL)) { e.Stun(1); Cam.Shake(3); Fx.Burst(Front(e), DUST, 12, 90); b.v.x = 0; Go(e, 3); break; }
                        b.v.x = e.face * 300 * Spd; Touch(e, e.R);
                        if (e.f[2] == 0 && d.x * e.face < -40 && Mathf.Abs(d.y) < 40) // ran past: skid, turn, charge again
                        { e.f[2] = 1; e.f[3] = .3f; b.v.x *= .3f; Fx.Burst(Front(e), DUST, 6, 60); Go(e, 1); }
                        else if (e.st > 1.1f) Go(e, 3);
                    }
                    else Recover(e, .5f, 1f, 1.4f);
                    break;

                case "ghoul": // f0 cooldown
                    e.f[0] -= G.DT;
                    if (e.state == 0)
                    {
                        if (Sees(e, 320)) Chase(e, d, 90); else Walk(e, 40);
                        if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.x) < 70 && Mathf.Abs(d.y) < 30 && Sees(e, 100)) { e.face = e.ToPlayer; Go(e, 1); }
                    }
                    else if (e.state == 1) Hop(e, W, 220, 180, 60);
                    else if (e.state == 2) { Touch(e, e.R); if (e.st > .1f && b.ground) Go(e, 3); }
                    else Recover(e, .3f, .5f, .9f);
                    break;

                case "spitter": // f0 cooldown; keeps 120-200 px away and lobs bile
                case "cultist": // f0 cooldown; f1,f2 the marked floor spot of the fire pillar
                case "bomber": // f0 cooldown; keeps its distance like the spitter, lobs a bomb that sits on the floor and bursts (see Lob)
                    e.f[0] -= G.DT;
                    bool cult = e.kind == "cultist", bomb = e.kind == "bomber";
                    if (e.state == 0)
                    {
                        float ax = Mathf.Abs(d.x);
                        if (ax < (cult ? 110 : 120)) { e.face = -e.ToPlayer; Walk(e, 36, false); }
                        else if (ax > (cult ? 220 : 200) && Sees(e, 360)) Chase(e, d, 38);
                        else { e.face = e.ToPlayer; Steer(e, 0); }
                        if (e.f[0] <= 0 && b.ground && Sees(e, cult ? 320 : 300)) { e.face = e.ToPlayer; if (cult) Mark(e); Go(e, 1); }
                    }
                    else if (e.state == 1)
                    {
                        Steer(e, 0); e.face = e.ToPlayer;
                        if (cult && e.st < W - .3f) Mark(e); // the mark follows the player, then holds for the last .3 s
                        if (e.st >= W) { if (cult) { Cam.Shake(1.5f); Fx.Burst(new Vector2(e.f[1], e.f[2] + 6), FIRE, 16, 140, .45f, 3, -120); } else if (bomb) Lob(e); else Spit(e); Go(e, 2); }
                    }
                    else if (e.state == 2)
                    {
                        Steer(e, 0);
                        if (cult && e.st < .25f) Player.HurtIn(PillarRect(e), 1, new Vector2(e.f[1], e.f[2]));
                        if (e.st > (cult ? .3f : .15f)) Go(e, 3);
                    }
                    else Recover(e, .4f, cult ? 1.8f : bomb ? 2.4f : 1.6f, cult ? 2.6f : bomb ? 3.2f : 2.3f);
                    break;

                case "swarm": // f0 angle on the ring it circles the player on; f1 cooldown; f2,f3 dart velocity
                    if (e.state == 0)
                    {
                        e.f[0] += 1.7f * G.DT; e.f[1] -= G.DT;
                        var tgt = G.PC + new Vector2(Mathf.Cos(e.f[0]) * 74, 34 + Mathf.Sin(e.f[0]) * 26);
                        b.v = Vector2.ClampMagnitude((tgt - b.p) * 3, 130); e.face = e.ToPlayer;
                        // one dart at a time: the pack waits while a sibling is already winding up or darting
                        if (e.f[1] <= 0 && Sees(e, 190) && !G.enemies.Exists(q => q != e && !q.dead && q.kind == "swarm" && q.state is 1 or 2)) Go(e, 1);
                    }
                    else if (e.state == 1) // backs off and shivers, its lane drawn (DrawE)
                    {
                        b.v = -d.normalized * 18; e.face = e.ToPlayer;
                        if (e.st >= W) { var v = d.normalized * 250 * Spd; e.f[2] = v.x; e.f[3] = v.y; Go(e, 2); }
                    }
                    else if (e.state == 2)
                    {
                        b.v = new Vector2(e.f[2], e.f[3]); Touch(e, e.R);
                        if (e.st > .45f || (e.st > .05f && (b.wallL || b.wallR || b.ceil || b.ground))) Go(e, 3);
                    }
                    else { b.v *= .9f; if (e.st > .3f) { e.f[1] = G.Range(1.4f, 2.8f); Go(e, 0); } }
                    break;

                case "burrower": // f0 cooldown. Under the floor while moving (a low mound), it stops under the player, rumbles, then erupts
                    e.f[0] -= G.DT;
                    b.h = e.state == 0 || e.state == 1 ? 6 : K["burrower"].h;
                    if (e.state == 0)
                    {
                        e.face = d.x > 0 ? 1 : -1; // it feels the steps through the ground: no sight needed
                        Walk(e, Mathf.Abs(d.x) > 6 ? 82 * Spd : 0, false);
                        if (G.Chance(.35f)) Fx.Spark(b.p + new Vector2(-e.face * 7, 2), new Vector2(-e.face * G.Range(10, 40), G.Range(30, 70)), DUST, .3f, 2, 300);
                        if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.x) < 14 && Mathf.Abs(d.y) < 48) Go(e, 1);
                    }
                    else if (e.state == 1)
                    {
                        Steer(e, 0);
                        if (G.Chance(.5f)) Fx.Spark(b.p + new Vector2(G.Range(-12, 12), 1), new Vector2(0, G.Range(40, 90)), DUST, .25f, 2, 400);
                        if (e.st >= W) { Go(e, 2); b.v = new Vector2(0, 300); b.ground = false; Cam.Shake(2); Fx.Burst(b.p + Vector2.up * 2, DUST, 14, 120, .4f, 3); }
                    }
                    else if (e.state == 2) { Steer(e, 0); if (e.st < .2f) Touch(e, EruptRect(e)); if (e.st > .1f && b.ground) Go(e, 3); }
                    else Recover(e, 1.1f, .5f, .9f); // surfaced and open: the time to hit it
                    break;

                case "blinker": // f0 cooldown; f1,f2 where it will reappear (beside the player, behind them if there is room)
                    if (e.state == 0)
                    {
                        float side = b.p.x >= G.PC.x ? 1 : -1; var tgt = G.PC + new Vector2(side * 150, 40 + Mathf.Sin(e.t * 2) * 8);
                        b.v = Vector2.ClampMagnitude(tgt - b.p, 35); e.face = e.ToPlayer;
                        e.f[0] -= G.DT;
                        if (e.f[0] <= 0 && Sees(e, 300)) { if (BlinkSpot(e)) Go(e, 1); else e.f[0] = .5f; }
                    }
                    else if (e.state == 1) // fades out while the spot it will come back at glows
                    {
                        b.v *= .8f;
                        if (e.st >= W) { Puff(e, .3f); b.p = new Vector2(e.f[1], e.f[2]); b.v = Vector2.zero; e.face = e.ToPlayer; Puff(e, .3f); Go(e, 2); }
                    }
                    else if (e.state == 2) // arrived: a ring swells for BLINK_CAST s (a hit now cancels it), then bursts into bullets
                    {
                        b.v = Vector2.zero; e.face = e.ToPlayer;
                        if (e.st >= BLINK_CAST)
                        {
                            for (int i = 0; i < BLINK_N; i++) Bullet(e.C, V.Dir(i * 6.283f / BLINK_N) * 95 * Spd); // the lanes DrawE showed
                            Fx.Burst(e.C, FIRE, 10, 90, .3f, 2, 0); Go(e, 3);
                        }
                    }
                    else { b.v *= .9f; if (e.st > .6f) { Go(e, 0); e.f[0] = G.Range(2.2f, 3f); } }
                    break;

                case "behemoth": // f0 cooldown
                    e.f[0] -= G.DT;
                    if (e.state == 0)
                    {
                        if (Sees(e, 320)) Chase(e, d, 24); else Walk(e, 16);
                        if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.x) < 70 && Mathf.Abs(d.y) < 40) { e.face = e.ToPlayer; Go(e, 1); }
                    }
                    else if (e.state == 1) { Steer(e, 0); if (e.st >= W) { Go(e, 2); Slam(e); } }
                    else if (e.state == 2) { Steer(e, 0); if (e.st < .12f) Player.HurtIn(SlamRect(e), 2, e.C); if (e.st > .3f) Go(e, 3); }
                    else Recover(e, .8f, 1.4f, 2f);
                    break;

                case Rider.Kind: Rider.Think(e, d); break;
                case SmallImp.Kind: SmallImp.Think(e, d); break;
                case FireSkull.Kind: FireSkull.Think(e, d); break;
                case SkullGoblin.Kind: SkullGoblin.Think(e, d); break;

                case "slime": // f0 wait between hops
                    if (e.state == 0)
                    {
                        Steer(e, 0); e.f[0] -= G.DT;
                        if (b.ground && e.f[0] <= 0 && Sees(e, 300)) { e.face = e.ToPlayer; Go(e, 1); }
                    }
                    else if (e.state == 1) Hop(e, W, 90, 210, 40);
                    else if (e.state == 2) { Touch(e, e.R); if (e.st > .1f && b.ground) Go(e, 3); }
                    else Recover(e, .25f, .25f, .6f);
                    break;
            }
            Phys.Move(b);
        }

        /// The 폭발 elite's last act: a swelling bomb where it fell, sparks rushing in, then a ring of BLAST_N bullets.
        static void Fuse(Vector2 at)
        {
            var s = Bullet(at, Vector2.zero, 1, 3); s.ghost = true; s.rot = false; s.life = FUSE + 1;
            s.friendly = true; s.dmg = 0; s.pierce = 9999; s.tag = BLAST; // inert until it bursts: harmless to touch, never swallowed by a dash or a shield
            s.onTick = q => // spawns from onTick, not onDie: onDie may run inside Shots.Erase's foreach
            {
                q.scale = 1 + q.age / FUSE;
                if (G.Chance(.6f)) { var from = q.p + V.Dir(G.Range(0, 6.283f)) * 28; Fx.Spark(from, (q.p - from) * 3, FIRE, .3f, 2); }
                if (q.age < FUSE) return;
                q.dead = true; Cam.Shake(2); Fx.Burst(q.p, FIRE, 14, 120, .4f, 3);
                if (G.room == null || G.room.cleared) return; // the room is already won: no ring after the fact
                for (int i = 0; i < BLAST_N; i++) Bullet(q.p, V.Dir((i + .5f) * 6.283f / BLAST_N) * 105 * Spd);
            };
        }

        /// A glob on a fixed-time arc that comes down on the player's feet.
        static void Spit(Enemy e)
        {
            Vector2 from = e.C + new Vector2(e.face * 6, 2), to = G.P.b.p + Vector2.up * 4, dd = to - from;
            float t = Mathf.Clamp(Mathf.Abs(dd.x) / 150, .55f, 1.1f) / Spd, g = 500;
            var s = Bullet(from, new Vector2(dd.x / t, dd.y / t + .5f * g * t), 1, 4);
            s.grav = g; s.rot = false; s.col = BILE; s.life = 3;
            s.onDie = q => Fx.Burst(q.p, BILE, 8, 70, .35f, 2); // effects only: onDie may run inside Shots.Erase's foreach
        }
        const float BOMB_FUSE = .9f, BOMB_R = 34, BLINK_CAST = .45f; const int BLINK_N = 8;
        /// The bomber's throw: a bomb on a fixed-time arc to the floor under the player (it hurts if it hits on the way),
        /// then it sits there inert for BOMB_FUSE s, a ring of sparks marking its reach, and bursts: one half soul inside BOMB_R.
        static void Lob(Enemy e)
        {
            Mark(e);
            Vector2 from = e.C + new Vector2(e.face * 3, 10), to = new(e.f[1], e.f[2] + 4), dd = to - from;
            float t = Mathf.Clamp(Mathf.Abs(dd.x) / 160, .6f, 1.1f) / Spd, g = 600;
            var s = Bullet(from, new Vector2(dd.x / t, dd.y / t + .5f * g * t), 1, 4);
            s.grav = g; s.ghost = true; s.rot = false; s.scale = 1.5f; s.life = t + BOMB_FUSE + .2f;
            s.onTick = q => // spawns nothing from onDie: onDie may run inside Shots.Erase's foreach
            {
                if (!q.friendly)
                {
                    if (q.age < t) return;
                    q.p = to; q.v = Vector2.zero; q.grav = 0; Fx.Burst(to, DUST, 6, 60, .3f, 2);
                    q.friendly = true; q.dmg = 0; q.pierce = 9999; q.tag = BLAST; // landed: inert like the 폭발 fuse, never blocked or swallowed
                }
                float k = (q.age - t) / BOMB_FUSE;
                q.scale = 1.5f + .35f * Mathf.Abs(Mathf.Sin(k * k * 30));
                for (int i = 0; i < 3; i++) Fx.Spark(q.p + V.Dir(G.Range(0, 3.1416f)) * BOMB_R, Vector2.zero, MARK.A(.5f + .5f * k), .1f, 2);
                if (k < 1) return;
                q.dead = true; Cam.Shake(2.5f); Fx.Burst(q.p, FIRE, 18, 150, .4f, 3); Fx.Flash(q.p, BOMB_R * 1.6f, FIRE, .25f);
                if (G.room != null && !G.room.cleared && Phys.CircleRect(q.p, BOMB_R, G.P.b.R)) Player.Hurt(1, q.p);
            };
        }
        /// Picks where the blinker comes back: beside the player at their height, behind them if free, else in front. False if neither is free.
        static bool BlinkSpot(Enemy e)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector2(G.PC.x + s * G.P.face * 56, G.P.b.p.y + 8);
                bool free = Phys.Sight(G.PC, p + Vector2.up * 10);
                for (float y = 0; y <= e.b.h && free; y += 5) for (float x = -6; x <= 6 && free; x += 6) if (G.room.Solid(p + new Vector2(x, y))) free = false;
                if (free) { e.f[1] = p.x; e.f[2] = p.y; return true; }
            }
            return false;
        }
        static Rect EruptRect(Enemy e) => new(e.b.p.x - 13, e.b.p.y, 26, 30);
        /// The floor under the player (up to 12 tiles down), where the cultist's pillar will rise.
        static void Mark(Enemy e)
        {
            float x = G.P.b.p.x, y = G.P.b.p.y;
            for (int i = 0; i < 12 && !Phys.FloorAt(x, y); i++) y -= Room.T;
            e.f[1] = x; e.f[2] = (Mathf.Floor((y - 2) / Room.T) + 1) * Room.T;
        }
        static Rect PillarRect(Enemy e) => new(e.f[1] - 9, e.f[2], 18, 72);
        /// The fists land: a wide hit in front (SlamRect, from the strike state) and three arcing chunks of floor.
        static Rect SlamRect(Enemy e) => new(e.face > 0 ? e.b.p.x : e.b.p.x - 64, e.b.p.y, 64, 30);
        static void Slam(Enemy e)
        {
            var at = new Vector2(e.b.p.x + e.face * 34, e.b.p.y + 4);
            Cam.Shake(4); Fx.Burst(at, DUST, 18, 120, .5f, 3);
            for (int i = 0; i < 3; i++)
            {
                var s = Bullet(at + Vector2.up * 6, new Vector2(e.face * G.Range(40, 170), G.Range(230, 320)), 1, 4);
                s.grav = 700; s.rot = false; s.col = DUST; s.life = 2.5f;
            }
        }
        static Vector2 Bow(Enemy e) => e.C + new Vector2(e.face * 6, 3);
        static void AimBow(Enemy e) { var a = (G.PC - Bow(e)).normalized; e.f[1] = a.x; e.f[2] = a.y; }
        /// Where the arrow will fly: a thin sight that widens into the full lane and flashes once it is locked.
        static void DrawSight(Enemy e)
        {
            float W = K[e.kind].wind, k = Mathf.Clamp01(e.st / (W - SNIPE_LOCK)); bool locked = e.st >= W - SNIPE_LOCK;
            Vector2 from = Bow(e), dir = new(e.f[1], e.f[2]); float length = Phys.Ray(from, dir, SNIPE_RANGE); Vector2 end = from + dir * length;
            bool blink = locked && (int)(e.st * 30) % 2 == 0;
            Draw.Line(from, end, Mathf.Lerp(12, 5, k), new Color(1, .16f, .12f, locked ? .34f : .10f + .12f * k), 44);
            Draw.Line(from, end, 1, blink ? Color.white : new Color(1, .35f, .22f, .55f + .45f * k), 45);
            Draw.Rect(new Rect(end.x - 2, end.y - 2, 4, 4), new Color(1, .4f, .25f, .9f), 45);
        }

        /// A small health bar over an elite; the pale part shows what the last blows took.
        internal static void DrawEliteBar(Enemy e, float y, float width)
        {
            float now = Mathf.Clamp01(e.hp / e.maxHp);
            e.barTrail = Mathf.Max(now, Mathf.MoveTowards(e.barTrail, now, Time.deltaTime * .45f));
            float x = Mathf.Round(e.b.p.x - width / 2); y = Mathf.Round(y);
            Draw.Rect(new Rect(x - 2, y - 2, width + 4, 7), Pal.Gold, 46);
            Draw.Rect(new Rect(x - 1, y - 1, width + 2, 5), new Color(.07f, .02f, .05f), 47);
            if (e.barTrail > now) Draw.Rect(new Rect(x, y, width * e.barTrail, 3), new Color(1, .88f, .62f), 48);
            if (now > 0) Draw.Rect(new Rect(x, y, Mathf.Max(1, width * now), 3), new Color(.93f, .13f, .20f), 49);
        }

        static void CloseCombat(Enemy e, Vector2 delta)
        {
            bool guard = e.kind == "guard";
            float reach = guard ? 35 : 23;
            if (e.state == 0)
            {
                e.f[0] -= G.DT;
                e.face = e.ToPlayer;
                if (e.b.ground && e.f[0] <= 0 && Mathf.Abs(delta.x) < reach && Mathf.Abs(delta.y) < 17)
                    Go(e, 1);
                else if (Mathf.Abs(delta.x) > reach - 3) Walk(e, guard ? 45 : 96, false);
                else Steer(e, 0);
                return;
            }
            if (e.state == 1 && e.st >= K[e.kind].wind) Go(e, 2);
            Steer(e, e.state == 2 && !guard && e.st >= .20f && e.st < .32f ? e.face * 100 : 0);
            if (e.state == 2)
            {
                bool second = !guard && e.st >= .25f;
                float swingTime = second ? e.st - .25f : e.st;
                int hit = second ? 2 : 1;
                if (swingTime < .085f)
                {
                    var attack = new Rect(e.b.p.x + (e.face < 0 ? -reach : 0), e.b.p.y + 1, reach, guard ? 24 : 18);
                    if ((int)e.f[1] != hit && Player.HurtIn(attack, 1, e.C)) e.f[1] = hit;
                }
                if (e.st >= (guard ? .12f : .36f)) Go(e, 3);
            }
            else if (e.state == 3 && e.st >= (guard ? .70f : .58f))
            {
                e.f[1] = 0;
                Recover(e, 0, .22f, .38f);
            }
        }

        static void Teleport(Enemy e)
        {
            e.f[1] = 0;
            var sp = BattlePoints(G.room, G.room.fightWave == 2);
            if (sp.Length == 0) return;
            for (int i = 0; i < 5; i++)
            {
                var p = Hover(G.Pick(sp));
                if ((p - G.P.b.p).sqrMagnitude < 60 * 60) continue;
                Puff(e, .4f); e.b.p = p; e.b.v = Vector2.zero; e.f[7] = .3f; Puff(e, .4f);
                return;
            }
        }

        internal static float WindupWeight(float progress) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress));

        internal static void DrawWindupMark(Enemy enemy, float progress)
        {
            float pull = WindupWeight(progress);
            float size = Mathf.Lerp(3f, 1.5f, pull);
            Vector2 tip = enemy.b.p + Vector2.up * (enemy.b.h + (enemy.boss ? 20 : 10));
            var color = new Color(1f, .44f + pull * .36f, .20f, .68f + pull * .32f);
            Draw.Line(tip + new Vector2(-size, size), tip, 1, color, 24);
            Draw.Line(tip, tip + new Vector2(size, size), 1, color, 24);
        }

        /// The spawn-in mark: a red line opening under the feet and a faint column the body fades into.
        static void DrawSigil(Enemy e)
        {
            float k = Mathf.Clamp01(1 - e.f[7] / SIGIL), w = e.b.w * .5f + 6 + 6 * k; var p = e.b.p;
            var c = MARK.A(.35f + .55f * k);
            Draw.Line(p + new Vector2(-w, 0), p + new Vector2(w, 0), 2, c, 19);
            Draw.Line(p + new Vector2(-w * .55f, 2), p + new Vector2(w * .55f, 2), 1, new Color(1, .75f, .45f, c.a), 19);
            Draw.Rect(new Rect(p.x - w * .4f, p.y, w * .8f, e.b.h * (.3f + .9f * k)), MARK.A(.14f * k), 18);
            Draw.Light(p + Vector2.up * 6, 24 + 20 * k, MARK.A(.5f * k));
        }

        static void DrawE(Enemy e)
        {
            if (e.f[7] > 0 && !e.flying && e.f[6] == 0) DrawSigil(e);
            if (e.kind == Rider.Kind) { Rider.Show(e); return; }
            if (e.kind == FireSkull.Kind) { FireSkull.Show(e); return; }
            if (e.kind == SkullGoblin.Kind) { SkullGoblin.Show(e); return; }
            bool atk = e.state >= 1 && e.state <= 3;
            string sh = Silhouette(e.kind) + (atk ? "_atk" : "_move");
            int fr = atk ? e.state - 1 : Draw.Anim(sh, 8, e.t);
            if (e.kind == SmallImp.Kind) SmallImp.Frame(e, ref sh, ref fr);
            float sc = e.f[6] > 0 ? .7f : 1, k = Mathf.Clamp01(e.flash / .1f); // hit squash: wide and short for the 0.1 s of the flash
            float prep = e.state == 1 ? e.st / (e.kind == "ram" ? e.f[3] : K[e.kind].wind) : 0;
            float pull = WindupWeight(prep);
            var look = LOOK.TryGetValue(e.kind, out var lk) ? lk : (sh, Color.white, 1f); sc *= look.Item3;
            var col = e.f[7] > 0 ? look.Item2.A(Mathf.Clamp01(1 - e.f[7] / .5f)) : Color.Lerp(look.Item2, WIND_TINT, pull * pull); // reddens as the blow nears
            if (e.kind == "blinker" && e.state == 1) col.a *= 1 - .8f * pull; // it fades out of where it stands
            if (pull > .6f) Draw.Light(e.C, 20 + e.b.h * .6f, MARK.A((pull - .6f) * 1.4f));
            Vector2 pose = e.b.p + new Vector2(-e.face * 3 * pull, e.flying ? 3 * pull : 0);
            if (e.kind == "burrower" && e.state <= 1) DrawMound(e, prep);
            else Draw.Sprite(sh, fr, pose, e.face < 0, 20, col, -e.face * 5 * pull,
                sc * (1 + .3f * k + .08f * pull), e.flash > 0, sc * (1 - .25f * k - .16f * pull));
            if (e.state == 1) DrawWindupMark(e, prep);
            if (e.kind == "swarm" && e.state == 1) // the lane of the coming dart
                Draw.Line(e.C, e.C + (G.PC - e.C).normalized * (24 + 40 * pull), 1, new Color(1, .3f, .2f, .25f + .6f * pull), 45);
            if (e.kind == "bomber" && e.state == 1) // the bomb held up, its fuse spitting
            {
                var bomb = e.C + new Vector2(-e.face * 2, e.b.h * .5f + 5);
                Draw.Disc(bomb, 4 + pull, new Color(.18f, .06f, .06f), 21); Draw.Disc(bomb + new Vector2(1, 3), 1.5f, FIRE, 22);
                if (G.modal == null && G.Chance(.4f)) Fx.Spark(bomb + new Vector2(1, 4), new Vector2(G.Range(-20, 20), G.Range(20, 50)), FIRE, .2f, 1);
            }
            if (e.kind == "blinker" && e.state == 1) // where it will come back: a mark that fills in
            {
                var at = new Vector2(e.f[1], e.f[2]) + Vector2.up * 10;
                Draw.Disc(at, 3 + 7 * pull, MARK.A(.2f + .4f * pull), 44); Draw.Glow(at, 18 + 10 * pull, MARK.A(.3f * pull));
                Draw.Line(at + new Vector2(-10, -10), at + new Vector2(10, -10), 1, MARK.A(.5f + .5f * pull), 45);
            }
            if (e.kind == "blinker" && e.state == 2) // arrived: the lanes of the ring it is about to burst into
            {
                float c = Mathf.Clamp01(e.st / BLINK_CAST);
                Draw.Glow(e.C, 14 + 12 * c, MARK.A(.3f + .3f * c));
                for (int i = 0; i < BLINK_N; i++) { var a = V.Dir(i * 6.283f / BLINK_N); Draw.Line(e.C + a * 8, e.C + a * (10 + 22 * c), 1, new Color(1, .4f, .15f, .2f + .6f * c), 45); }
            }
            if (e.kind == "burrower" && e.state == 1) // the ground cracks where it will break out
            {
                var r = EruptRect(e); bool blink = prep > .7f && (int)(e.st * 30) % 2 == 0;
                Draw.Rect(r, new Color(1, .2f, .1f, .05f + .12f * pull), 44);
                Draw.Rect(new Rect(r.x - 2, r.y, r.width + 4, 2), blink ? Color.white : MARK.A(.5f + .5f * pull), 45);
            }
            if (e.elite) // a small gold crown
            {
                var top = new Vector2(e.C.x, e.R.yMax + 5);
                Draw.Rect(new Rect(top.x - 5, top.y, 10, 2), Pal.Gold, 23);
                for (int i = -1; i <= 1; i++) Draw.Rect(new Rect(top.x - 1 + i * 4, top.y + 2, 2, i == 0 ? 4 : 3), Pal.Gold, 23);
                DrawEliteBar(e, top.y + 15, 30);
                if (Affix(e) is string a)
                {
                    var c = AffixCol(a);
                    Draw.Text(new Vector2(top.x, top.y + 27), a, c, 12);
                    Draw.Glow(e.C, 14 + e.b.h * .5f, c.A(.18f + .06f * Mathf.Sin(e.t * 4)), 19);
                    if (a == SHIELD && e.state == 0) // the plate it carries in front: shots from this side bounce off
                    {
                        float x = e.C.x + e.face * (e.b.w / 2 + 3), h = Mathf.Min(e.b.h, 20);
                        Draw.Rect(new Rect(x - 2, e.b.p.y + 2, 4, h), Pal.Gold, 22);
                        Draw.Rect(new Rect(x - 1, e.b.p.y + 4, 2, h - 4), new Color(1, .95f, .7f), 23);
                    }
                    if (a == BLAST && G.modal == null && G.Chance(.25f)) Fx.Spark(e.C + new Vector2(G.Range(-4, 4), e.b.h * .3f), new Vector2(G.Range(-10, 10), G.Range(20, 40)), FIRE, .3f, 1); // it smoulders
                }
            }
            if (e.kind is "blade" or "guard")
            {
                bool guard = e.kind == "guard";
                Vector2 hand = e.C + Vector2.right * e.face * 7;
                if (e.state == 0 && guard)
                    Draw.Rect(new Rect(hand.x - 2, hand.y - 8, 4, 17), Pal.Gold, 22);
                if (e.state == 1)
                    Draw.Line(hand, hand + new Vector2(-e.face * 7, 12), 2, Pal.Gold, 22);
                if (e.state == 2 && (e.st < .085f || !guard && e.st >= .25f && e.st < .335f))
                    Draw.Line(hand + Vector2.up * 4, hand + Vector2.right * e.face * (guard ? 28 : 16), 2, Pal.Gold, 22);
            }
            if (e.kind == "archer" && e.state == 1) DrawSight(e);
            if (e.kind == "cultist" && e.state is 1 or 2) DrawPillar(e);
            if (e.kind == "eye" && e.state == 1)
                Draw.Line(e.C, e.C + new Vector2(e.f[1], e.f[2]) * 320, 1, new Color(1, .3f, .2f, .25f + .6f * e.st / K["eye"].wind), 45);
        }

        /// The burrower under the floor: a heap of loose earth that shakes harder as it gets ready to break out.
        static void DrawMound(Enemy e, float prep)
        {
            float j = prep > 0 ? Mathf.Sin(e.t * 70) * (1 + prep) : 0, x = Mathf.Round(e.b.p.x + j), y = e.b.p.y;
            var dirt = Color.Lerp(new Color(.36f, .24f, .2f), WIND_TINT, prep * prep).A(e.f[7] > 0 ? Mathf.Clamp01(1 - e.f[7] / .5f) : 1);
            Draw.Rect(new Rect(x - 10, y, 20, 3), dirt, 20); Draw.Rect(new Rect(x - 6, y + 3, 12, 2), dirt, 20); Draw.Rect(new Rect(x - 2, y + 5, 4, 1), dirt, 20);
            if (e.flash > 0) Draw.Rect(new Rect(x - 10, y, 20, 5), Color.white.A(.8f), 21);
        }

        /// The cultist's mark: a red floor line and a faint column while it aims, then the pillar of fire.
        static void DrawPillar(Enemy e)
        {
            var r = PillarRect(e);
            if (e.state == 1)
            {
                float k = Mathf.Clamp01(e.st / K["cultist"].wind); bool locked = e.st >= K["cultist"].wind - .3f;
                bool blink = locked && (int)(e.st * 30) % 2 == 0;
                Draw.Rect(new Rect(r.x, r.y, r.width, r.height), new Color(1, .2f, .1f, .05f + .12f * k), 44);
                Draw.Rect(new Rect(r.x - 2, r.y, r.width + 4, 2), blink ? Color.white : new Color(1, .3f, .15f, .5f + .5f * k), 45);
                return;
            }
            float f = 1 - Mathf.Clamp01(e.st / .3f), w = r.width * (.6f + .4f * f);
            Draw.Rect(new Rect(r.center.x - w / 2, r.y, w, r.height), FIRE.A(.85f * f), 45);
            Draw.Rect(new Rect(r.center.x - w / 4, r.y, w / 2, r.height), new Color(1, .9f, .6f, f), 46);
        }

        /// The small imp: runs at the player almost as fast as the player and never gives up (no sight check),
        /// jabs its pitchfork when close, and flinches (its _hit pose) every time it is struck.
        /// f0 cooldown; f1 1 once the jab has landed; f5 e.t until which it flinches (set from G.OnHit).
        /// Sheets (44x36): smallimp_move x6, smallimp_hit x2, smallimp_atk x4 = wind-up, thrust, impact, recover.
        internal static class SmallImp
        {
            public const string Kind = "smallimp";
            internal const float WIND = .4f, FLINCH = .28f;
            const float RUN = 118, ACCEL = 1400, LUNGE = 150, REACH = 26, STRIKE = .22f, HIT_TIME = .12f, REST = .3f, ANIM_FPS = 14;
            internal static bool Flinching(Enemy e) => e.t < e.f[5];

            public static void Think(Enemy e, Vector2 d)
            {
                var b = e.b; e.f[0] -= G.DT;
                if (Flinching(e)) { Steer(e, 0); return; } // knocked about: the shove decays, no chasing or attacking
                if (e.state == 0)
                {
                    // shortcut: it runs and jumps straight at the player, no pathfinding around walls.
                    // Chase does the facing and the jumps; the speed ramps here, since Steer reads a jump from rest to 118 px/s as a shove.
                    float was = b.v.x; Chase(e, d, RUN * Spd);
                    b.v.x = Mathf.MoveTowards(was, Mathf.Abs(d.x) > 6 ? e.face * RUN * Spd : 0, ACCEL * G.DT);
                    if (b.ground && e.f[0] <= 0 && Mathf.Abs(d.x) < REACH + 10 && Mathf.Abs(d.y) < 22) { e.face = e.ToPlayer; e.f[1] = 0; Go(e, 1); }
                }
                else if (e.state == 1) // raises the fork over its head: the telegraph
                {
                    Steer(e, 0);
                    if (e.st < WIND * .6f) e.face = e.ToPlayer;
                    if (e.st >= WIND) { Go(e, 2); b.v.x = e.face * LUNGE; }
                }
                else if (e.state == 2) // a short lunge, the fork jabs low in front
                {
                    b.v.x = Mathf.MoveTowards(b.v.x, 0, 900 * G.DT);
                    if (e.st < HIT_TIME && e.f[1] == 0 && Player.HurtIn(Box(e), 1, e.C)) e.f[1] = 1;
                    if (e.st >= STRIKE) Go(e, 3);
                }
                else Recover(e, REST, .35f, .6f);
            }
            static Rect Box(Enemy e) => new(e.b.p.x + (e.face > 0 ? 2 : -2 - REACH), e.b.p.y, REACH, 18);

            /// Which sheet and frame to draw: the flinch wins over everything.
            internal static void Frame(Enemy e, ref string sheet, ref int frame)
            {
                if (Flinching(e)) { sheet = Kind + "_hit"; frame = e.f[5] - e.t > FLINCH / 2 ? 0 : 1; return; }
                if (e.state == 0) { sheet = Kind + "_move"; frame = Draw.Anim(sheet, ANIM_FPS, e.t); return; }
                sheet = Kind + "_atk";
                frame = e.state == 1 ? 0 : e.state == 2 ? (e.st < .06f ? 1 : 2) : 3;
            }
        }

        static void OnKill(Enemy e)
        {
            Fx.Burst(e.C, BLOOD, 14, 130, .45f, 3); Cam.Kick((e.C - G.PC).normalized * 4);
            if (e.boss) return;
            if (e.kind == Rider.Kind) Rider.Die(e); else if (e.kind == FireSkull.Kind) FireSkull.Die(e); else if (e.kind == SkullGoblin.Kind) SkullGoblin.Die(e);
            for (int i = 0; i < 4; i++) // the soul leaves: a few pale motes drift up and away
                Fx.Spark(e.C + new Vector2(G.Range(-4, 4), G.Range(-2, 4)), new Vector2(G.Range(-10, 10), G.Range(25, 50)), SOUL, G.Range(.6f, 1f), i == 0 ? 3 : 2, -30);
            // shortcut: adding to G.enemies here is safe for index loops; any foreach over G.enemies that hurts enemies would throw
            if (e.kind == "slime" && e.f[6] == 0 && G.floor >= 3 && Affix(e) != SPLIT)
                for (int s = -1; s <= 1; s += 2)
                {
                    var c = Spawn("slime", e.b.p); c.f[6] = 1; c.b.w = 10; c.b.h = 7; c.hp = c.maxHp = e.maxHp * .45f;
                    c.f[7] = .15f; c.b.v = new Vector2(s * 70, 150); c.face = s;
                }
            if (Affix(e) == SPLIT)
                for (int s = -1; s <= 1; s += 2)
                {
                    var c = Spawn(e.kind, e.b.p + Vector2.up * 2); c.f[6] = 1; c.b.w = e.b.w * .75f; c.b.h = e.b.h * .75f; c.hp = c.maxHp = e.maxHp * .2f;
                    c.f[7] = .15f; c.b.v = new Vector2(s * 80, e.flying ? 0 : 160); c.face = s;
                }
            if (Affix(e) == BLAST) Fuse(e.C);
            Props.DropBlood(e.C, e.elite ? ELITE_GOLD : 1); // gold on every kill; items never drop from minions
            if (G.Chance(.01f * Items.S.soulDropMul)) Props.Spawn("soul", e.b.p, null, G.Chance(.25f) ? 2 : 1); // lamp doubles it (source: heartP)
        }
    }
}
