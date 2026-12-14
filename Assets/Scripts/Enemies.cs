// Enemies: the 8 minion kinds (side view with gravity), waves by floor, enemy bullets, kill drops.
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
            ["brute"] = (18, 26, 34, .6f, false, true, 4), ["slime"] = (8, 14, 10, .4f, false, false, 1),
        };
        public static readonly string[] KINDS = K.Keys.Where(k => k != Rider.Kind).ToArray(); // the kinds ordinary waves pick from
        const float SNIPE_WIND = .95f, SNIPE_LOCK = .25f, SNIPE_SPEED = 360, SNIPE_RANGE = 400; // the archer: aims, holds still, then looses one fast arrow
        static readonly float[] HARD = { 1, 1, 1.4f, 1.8f, 2.2f };
        const float HP_UP = 6;
        static float HpScale => 2.5f * HP_UP * (1 + .5f * (G.floor - 1)) * HARD[Mathf.Clamp(G.floor - 1, 0, 4)];
        static float Spd => 1 + .04f * (G.floor - 1);
        static readonly Color DUST = new(.45f, .3f, .3f), SMOKE = new(.35f, .1f, .2f), BLOOD = new(.8f, .12f, .22f);
        const int ELITE_GOLD = 10;
        static bool inited; static Room preyRoom;

        public static void Init()
        {
            if (inited) return; inited = true;
            G.OnKill += OnKill;
        }

        public static Enemy Spawn(string kind, Vector2 feet)
        {
            var k = K[kind];
            var e = new Enemy { kind = kind, name = kind, b = new Body { p = feet, w = k.w, h = k.h, g = k.fly ? 0 : 1 }, tick = Tick, draw = DrawE };
            e.flying = k.fly; e.noKnock = k.noKnock;
            e.hp = e.maxHp = k.hp * HpScale; e.face = G.Chance(.5f) ? 1 : -1;
            e.f[0] = G.Range(.3f, 1f); e.f[7] = .5f;
            if (kind == "bat") { e.f[0] = feet.x; e.f[1] = feet.y; e.f[2] = G.Range(1f, 1.8f); }
            if (kind == "eye") e.f[1] = e.face;
            Puff(e, .45f);
            G.enemies.Add(e); return e;
        }
        static void Puff(Enemy e, float life) => Fx.Burst(e.C, SMOKE, 10, 60, life, 3, -40);
        /// A spawn point lifted to hover height when it sits on the floor (flyers).
        static Vector2 Hover(Vector2 p) => Phys.FloorAt(p.x, p.y) ? p + Vector2.up * 28 : p;
        /// Spawn at a room spawn point: bats and mages hover (the eye stands on its stalk).
        public static Enemy SpawnAt(string kind, Vector2 p) => Spawn(kind, kind is "bat" or "mage" ? Hover(p) : p);
        /// A crowned enemy: hp times the health, a purse of gold on death.
        public static Enemy SpawnElite(string kind, Vector2 p, float hp = 5)
        {
            var e = Spawn(kind, p); e.elite = true; e.hp = e.maxHp = e.maxHp * hp; return e;
        }
        /// Curse prey: one more elite in every fight room; it carries a purse. Called every tick by the main loop.
        public static void Prey()
        {
            if (!Items.HasCurse("prey") || preyRoom == G.room || G.room.type != RoomType.Fight || G.room.cleared || G.enemies.Count == 0 || G.room.spawns.Count == 0) return;
            preyRoom = G.room;
            var points = BattlePoints(G.room, G.room.fightWave == 2);
            if (points.Length == 0) return;
            SpawnElite(G.Pick(KINDS), G.Pick(points));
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
            if (e.kind != "guard" || e.state != 0 || (shot.p.x - e.C.x) * e.face < 0 ||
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
            var kinds = fixedKinds ?? KINDS.Where(k => K[k].floor <= G.floor).ToArray();
            int count = fixedKinds?.Length ?? Mathf.Clamp(3 + (G.floor >= 3 ? 1 : 0), 3, 5);
            if (elite && inner) SpawnElite(Rider.Kind, Rider.Roomiest(points), 1);
            count = Mathf.Min(count, points.Length);
            for (int i = 0; i < count; i++)
            {
                int point = fixedKinds != null ? i : Mathf.RoundToInt(i * (points.Length - 1f) / Mathf.Max(1, count - 1));
                SpawnAt(fixedKinds != null ? kinds[i] : G.Pick(kinds), points[point]);
            }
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
        /// End of a hopper's wind-up: leap forward (straight up if there is no floor ahead).
        static void Hop(Enemy e, float wind, float vx, float vy, float reach) { Steer(e, 0); if (e.st >= wind) { Go(e, 2); e.b.v = new Vector2(Clear(e, reach) && Clear(e, reach / 2) ? e.face * vx : 0, vy); } }

        static void Tick(Enemy e)
        {
            if (e.f[7] > 0) { e.f[7] -= G.DT; if (!e.flying) Phys.Move(e.b); return; }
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
                        Walk(e, 32);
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
                        Walk(e, 28);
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
                        if (Sees(e, 220)) { e.face = e.ToPlayer; Walk(e, 22, false); } else Walk(e, 18);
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

                case Rider.Kind: Rider.Think(e, d); break;

                case "slime": // f0 wait between hops
                    if (e.state == 0)
                    {
                        Steer(e, 0); e.f[0] -= G.DT;
                        if (b.ground && e.f[0] <= 0 && Sees(e, 200)) { e.face = e.ToPlayer; Go(e, 1); }
                    }
                    else if (e.state == 1) Hop(e, W, 90, 210, 40);
                    else if (e.state == 2) { Touch(e, e.R); if (e.st > .1f && b.ground) Go(e, 3); }
                    else Recover(e, .25f, .4f, .9f);
                    break;
            }
            Phys.Move(b);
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

        static void DrawE(Enemy e)
        {
            if (e.kind == Rider.Kind) { Rider.Show(e); return; }
            bool atk = e.state >= 1 && e.state <= 3;
            string silhouette = e.kind == "guard" ? "brute" : e.kind == "blade" ? "imp" : e.kind;
            string sh = silhouette + (atk ? "_atk" : "_move");
            int fr = atk ? e.state - 1 : Draw.Anim(sh, 8, e.t);
            float sc = e.f[6] > 0 ? .7f : 1, k = Mathf.Clamp01(e.flash / .1f); // hit squash: wide and short for the 0.1 s of the flash
            float prep = e.state == 1 ? e.st / K[e.kind].wind : 0;
            float pull = WindupWeight(prep);
            var col = e.f[7] > 0 ? Color.white.A(Mathf.Clamp01(1 - e.f[7] / .5f)) : Color.white;
            Vector2 pose = e.b.p + new Vector2(-e.face * 3 * pull, e.flying ? 3 * pull : 0);
            Draw.Sprite(sh, fr, pose, e.face < 0, 20, col, -e.face * 5 * pull,
                sc * (1 + .3f * k + .08f * pull), e.flash > 0, sc * (1 - .25f * k - .16f * pull));
            if (e.state == 1) DrawWindupMark(e, prep);
            if (e.elite) // a small gold crown
            {
                var top = new Vector2(e.C.x, e.R.yMax + 5);
                Draw.Rect(new Rect(top.x - 5, top.y, 10, 2), Pal.Gold, 23);
                for (int i = -1; i <= 1; i++) Draw.Rect(new Rect(top.x - 1 + i * 4, top.y + 2, 2, i == 0 ? 4 : 3), Pal.Gold, 23);
                DrawEliteBar(e, top.y + 15, 30);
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
            if (e.kind == "eye" && e.state == 1)
                Draw.Line(e.C, e.C + new Vector2(e.f[1], e.f[2]) * 320, 1, new Color(1, .3f, .2f, .25f + .6f * e.st / K["eye"].wind), 45);
        }

        static void OnKill(Enemy e)
        {
            Fx.Burst(e.C, BLOOD, 14, 130, .45f, 3); Cam.Kick((e.C - G.PC).normalized * 4);
            if (e.boss) return;
            // shortcut: adding to G.enemies here is safe for index loops; any foreach over G.enemies that hurts enemies would throw
            if (e.kind == "slime" && e.f[6] == 0 && G.floor >= 3)
                for (int s = -1; s <= 1; s += 2)
                {
                    var c = Spawn("slime", e.b.p); c.f[6] = 1; c.b.w = 10; c.b.h = 7; c.hp = c.maxHp = e.maxHp * .45f;
                    c.f[7] = .15f; c.b.v = new Vector2(s * 70, 150); c.face = s;
                }
            Props.DropBlood(e.C, e.elite ? ELITE_GOLD : 1); // gold on every kill; items never drop from minions
            if (G.Chance(.01f * Items.S.soulDropMul)) Props.Spawn("soul", e.b.p, null, G.Chance(.25f) ? 2 : 1); // lamp doubles it (source: heartP)
        }
    }
}
