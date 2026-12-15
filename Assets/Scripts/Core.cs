// Core: shared types, physics, projectiles, immediate-mode drawing, input, camera, fx and the main loop.
// OWNER: the coordinator thread. Other modules must not edit this file; ask for changes instead.
// World units are art pixels, y is up. One tile = 16 px. The view is 480x270 px. A game tick is a fixed 1/60 s (G.DT).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Hell
{
    public class Body
    {
        public Vector2 p, v;            // p = bottom-centre (feet)
        public float w = 10, h = 22, g = 1; // size, gravity scale (0 = flyer)
        public bool ground, wallL, wallR, ceil, drop; // drop = fall through one-way platforms this tick
        public Phys.Plat on;                          // dynamic platform stood on after the last Move, or null
        public Rect R => new Rect(p.x - w / 2, p.y, w, h);
        public Vector2 C => new Vector2(p.x, p.y + h / 2);
    }

    public enum RoomType { Start, Fight, Chest, Shop, Altar, Rift, Dice, Boss, Heal, Event }
    public static class RoomInfo
    {
        static readonly string[] labels = { "휴식", "전투", "보물", "상점", "제단", "균열", "주사위", "보스", "회복", "이벤트" };
        public static string Label(RoomType t) => labels[(int)t];
        /// Frame of the `sign` sheet (fight, chest, shop, altar, rift, dice, boss, start, heal, event).
        public static int SignFrame(RoomType t) => t > RoomType.Boss ? (int)t : ((int)t + 7) % 8;
    }
    /// G.modal values (null = playing).
    public static class Modal { public const string Title = "title", Pick = "pick", Dice = "dice", Pause = "pause", Dead = "dead", Win = "win", Map = "map", Grow = "grow", Town = "town", Info = "info", Talk = "talk"; }
    /// Art-bible palette (CONTRACT.md). Only for colours that are exactly these values.
    public static class Pal
    {
        public static readonly Color Gold = new Color32(244, 193, 90, 255), Ember = new Color32(232, 100, 60, 255), Wine = new Color32(59, 18, 32, 255);
        public static readonly Color Pink = new Color32(255, 61, 138, 255), Cyan = new(.61f, .91f, 1);
    }
    public static class V
    {
        public static Vector2 Dir(float rad) => new(Mathf.Cos(rad), Mathf.Sin(rad));
        public static Vector2 Rot(Vector2 v, float deg) => (Vector2)(Quaternion.Euler(0, 0, deg) * v);
        /// Offset of item i of n from the middle of a centred row (-1, 0, 1 for n = 3).
        public static float Mid(int i, int n) => i - (n - 1) / 2f;
        /// The point of segment a-b nearest to p.
        public static Vector2 Closest(Vector2 a, Vector2 b, Vector2 p) { var ab = b - a; return a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1)); }
        public static Color A(this Color c, float a) { c.a = a; return c; }
    }

    /// Easing curves for staged motion: t runs 0-1.
    public static class Ease
    {
        public static float T(float since, float dur) => Mathf.Clamp01(since / dur);
        public static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        public static float In(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        /// Overshoots to about 1.1 before it settles.
        public static float Back(float t) { t = Mathf.Clamp01(t) - 1; return 1 + 2.70158f * t * t * t + 1.70158f * t * t; }
    }

    public class Room
    {
        public const int T = 16;
        /// Feet point (bottom-centre) of tile cell x, y.
        public static Vector2 Feet(int x, int y) => new(x * T + T / 2, y * T);
        public const byte AIR = 0, SOLID = 1, PLAT = 2, SPIKE = 3;
        public int W, H; public byte[,] t;           // t[x, y], y = 0 is the bottom row
        public RoomType type; public bool cleared; public int meleeEncounter, fightWave;
        public Vector2 spawn;                          // player start (feet)
        public List<Vector2> spawns = new();           // enemy spawn points (feet, on ground or in air for flyers)
        public List<Vector2> slots = new();            // ground points for props (chest, altar, npc, rewards), most central first
        public float battleGateY;                     // nonzero for a room split by elevation
        public Vector2 exit;                           // where exit doors appear (feet); Rooms owns the doors
        public float PxW => W * T; public float PxH => H * T;
        public byte At(int x, int y) => x < 0 || x >= W || y < 0 ? SOLID : y >= H ? AIR : t[x, y];
        public byte AtW(float wx, float wy) => At(Mathf.FloorToInt(wx / T), Mathf.FloorToInt(wy / T));
        public bool Solid(Vector2 w) => AtW(w.x, w.y) == SOLID;
        public bool InInnerBattle(Vector2 point, float margin = 0)
        {
            if (battleGateY > 0) return (point.y - battleGateY) * Mathf.Sign(exit.y - spawn.y) >= -margin;
            return (point.x - PxW / 2) * Mathf.Sign(exit.x - spawn.x) >= -margin;
        }
    }

    public static class Phys
    {
        public const float GRAV = 980, MAXFALL = 420;
        static int Fl(float v) => Mathf.FloorToInt(v / Room.T);
        /// Dynamic one-way platform owned by Devices: r = world rect, d = how far it moved on its last tick (carried to bodies on it), stood = set when a body lands on it.
        public class Plat { public Rect r; public Vector2 d; public bool stood; }
        public static readonly List<Plat> plats = new();
        /// Gravity + move + tile collision. Sets b.ground / wallL / wallR / ceil. Speeds must stay under 900 px/s.
        public static void Move(Body b)
        {
            var r = G.room; float dt = G.DT;
            b.v.y = Mathf.Max(b.v.y - GRAV * b.g * dt, -MAXFALL);
            float dx = b.v.x * dt, dy = b.v.y * dt;
            if (b.on != null && b.ground && plats.Contains(b.on)) { dx += b.on.d.x; b.p.y += b.on.d.y; } // ride the platform
            b.on = null;
            b.ground = b.wallL = b.wallR = b.ceil = false;
            b.p.x += dx;
            int y0 = Fl(b.p.y + .01f), y1 = Fl(b.p.y + b.h - .01f);
            if (dx > 0) { int tx = Fl(b.p.x + b.w / 2); for (int y = y0; y <= y1; y++) if (r.At(tx, y) == Room.SOLID) { b.p.x = tx * Room.T - b.w / 2 - .001f; b.v.x = 0; b.wallR = true; break; } }
            else if (dx < 0) { int tx = Fl(b.p.x - b.w / 2); for (int y = y0; y <= y1; y++) if (r.At(tx, y) == Room.SOLID) { b.p.x = (tx + 1) * Room.T + b.w / 2 + .001f; b.v.x = 0; b.wallL = true; break; } }
            float oldY = b.p.y; b.p.y += dy;
            int x0 = Fl(b.p.x - b.w / 2 + .01f), x1 = Fl(b.p.x + b.w / 2 - .01f);
            if (dy <= 0)
            {
                int ty = Fl(b.p.y);
                for (int x = x0; x <= x1; x++)
                {
                    byte k = r.At(x, ty);
                    if (k == Room.SOLID || (k == Room.PLAT && !b.drop && oldY >= (ty + 1) * Room.T - .01f)) { b.p.y = (ty + 1) * Room.T; b.v.y = 0; b.ground = true; break; }
                }
                if (!b.drop)
                    foreach (var pl in plats) // same pass-through rule as '=' tiles
                    {
                        float top = pl.r.yMax;
                        if (b.p.y <= top && oldY >= top - .01f && b.p.x + b.w / 2 > pl.r.xMin && b.p.x - b.w / 2 < pl.r.xMax) { b.p.y = top; b.v.y = 0; b.ground = true; b.on = pl; pl.stood = true; }
                    }
            }
            else { int ty = Fl(b.p.y + b.h); for (int x = x0; x <= x1; x++) if (r.At(x, ty) == Room.SOLID) { b.p.y = ty * Room.T - b.h - .001f; b.v.y = 0; b.ceil = true; break; } }
        }
        public static bool OnSpike(Body b) { var r = G.room; return r.AtW(b.p.x - b.w / 2 + 1, b.p.y + 2) == Room.SPIKE || r.AtW(b.p.x + b.w / 2 - 1, b.p.y + 2) == Room.SPIKE; }
        public static bool CircleRect(Vector2 c, float rad, Rect r) { float x = Mathf.Clamp(c.x, r.xMin, r.xMax) - c.x, y = Mathf.Clamp(c.y, r.yMin, r.yMax) - c.y; return x * x + y * y <= rad * rad; }
        /// Distance from a point along dir (unit) to the first solid tile, up to max.
        public static float Ray(Vector2 from, Vector2 dir, float max) { for (float d = 0; d < max; d += 4) if (G.room.Solid(from + dir * d)) return d; return max; }
        public static bool Sight(Vector2 a, Vector2 b) { var d = b - a; float m = d.magnitude; return m < 1 || Ray(a, d / m, m) >= m; }
        /// True if there is floor (solid or platform) right under this point: lets walkers turn at ledges.
        public static bool FloorAt(float wx, float wy) { byte k = G.room.AtW(wx, wy - 2); return k == Room.SOLID || k == Room.PLAT; }
    }

    public class PlayerState
    {
        public Body b = new() { w = 10, h = 22 };
        public int face = 1;             // 1 right, -1 left
        public int hp = 6, maxHp = 6;    // souls in HALVES (6 = three souls)
        public int blood;                // currency, shown to the player as 골드 (gold)
        public float inv;                // invulnerable seconds left
        public Vector2 aim = Vector2.right; // unit vector from the body centre to the mouse
        public bool dead, dashing;
    }

    public class Enemy
    {
        public string kind; public Body b = new(); public float hp = 10, maxHp = 10; public int face = 1;
        public bool dead, boss, elite, flying, noKnock; public string name;      // name: shown on the boss bar
        public float flash, stun, burn, mark, barTrail = 1;                             // seconds left; set by weapons. Core counts them down; stun skips tick
        public int state; public float st, t;                             // free for the AI: state id, state timer, age
        public float[] f = new float[8]; public object data;              // free for the AI
        public Action<Enemy> tick, draw;                                  // set by whoever spawns it (Enemies.cs / Bosses.cs)
        public Rect R => b.R; public Vector2 C => b.C;
        /// 1 if the player is to the right of the feet, else -1.
        public int ToPlayer => G.PC.x >= b.p.x ? 1 : -1;
        public bool Knockable => !boss && !noKnock;
        /// Bosses ignore stun; bosses and heavy kinds ignore shoves.
        public void Stun(float t) { if (!boss) stun = Mathf.Max(stun, t); }
        public void Push(Vector2 v) { if (Knockable) b.v += v; }
        /// All damage to enemies goes through here. dir = knockback direction (may be zero), src = the shot or null.
        public void Hurt(float dmg, Vector2 dir, Shot src = null, float knock = 0)
        {
            if (dead || dmg <= 0) return;
            if (mark > 0) dmg *= 1.2f;
            if (kind == SkullGoblin.Kind && (dmg = SkullGoblin.Damage(this, dmg)) <= 0) return; // no damage while it evolves; phase 1 stops at half
            hp -= dmg; flash = .1f;
            if (hp > 0 && !boss && kind is not (Rider.Kind or FireSkull.Kind or SkullGoblin.Kind) && (state == 1 || state == 2)) Enemies.InterruptAttack(this);
            Fx.Hit(this, dir, src, hp <= 0);
            if (knock > 0) Push(dir.normalized * knock);
            Fx.Num(C + Vector2.up * (b.h / 2 + 4), Mathf.CeilToInt(dmg).ToString(), src != null && src.crit ? new Color(1, .85f, .3f) : Color.white, src != null && src.crit);
            G.OnHit?.Invoke(this, dmg, src);
            if (hp <= 0) { dead = true; G.OnKill?.Invoke(this); }
        }
    }

    /// One generic projectile for both sides. Weapons and enemies configure it with fields and callbacks.
    public class Shot
    {
        public Vector2 p, v; public float r = 3, dmg = 1, life = 2, age, grav, homing, knock = 40; // homing = turn rate in deg/s toward the nearest target
        public bool friendly = true, dead, ghost, crit, flip, rot = true; // ghost = passes through tiles; rot = sprite turns to face its velocity
        public int pierce, bounce;                                        // extra enemies it can pass / wall bounces left
        public string sheet; public float fps = 10, scale = 1; public Color col = Color.white;
        public Action<Shot, Enemy> onHit; public Action<Shot> onDie, onTick; public object tag;
        public HashSet<Enemy> seen = new();
        public int tail; public Color tailCol = Color.white; public List<Vector2> past; // tail = how many recent positions it drags behind it as a tapering streak
    }

    public static class Shots
    {
        public static readonly List<Shot> all = new();
        public static Shot Add(Shot s) { all.Add(s); return s; }
        public static void Clear(bool enemyOnly = false) { if (enemyOnly) all.RemoveAll(s => !s.friendly); else all.Clear(); }
        public static Enemy Nearest(Vector2 p, float max = 1e9f, Func<Enemy, bool> ok = null)
        {
            Enemy best = null; float bd = max * max;
            foreach (var e in G.enemies) { if (e.dead || (ok != null && !ok(e))) continue; float d = (e.C - p).sqrMagnitude; if (d < bd) { bd = d; best = e; } }
            return best;
        }
        public static void Tick()
        {
            float dt = G.DT; var room = G.room;
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i]; if (s.dead) continue;
                s.age += dt; if (s.age >= s.life) { Kill(s); continue; }
                s.v.y -= s.grav * dt;
                if (s.homing > 0)
                {
                    Vector2? tgt = s.friendly ? Nearest(s.p, 200, e => !s.seen.Contains(e))?.C : G.P.b.C;
                    if (tgt.HasValue) { float sp = s.v.magnitude; var want = (tgt.Value - s.p).normalized; s.v = (Vector2)Vector3.RotateTowards(s.v / Mathf.Max(sp, .01f), want, s.homing * Mathf.Deg2Rad * dt, 0) * sp; }
                }
                s.onTick?.Invoke(s); if (s.dead) continue;
                var np = s.p + s.v * dt;
                if (!s.ghost && room.Solid(np))
                {
                    if (s.bounce > 0) { s.bounce--; if (room.Solid(new Vector2(np.x, s.p.y))) s.v.x = -s.v.x; if (room.Solid(new Vector2(s.p.x, np.y))) s.v.y = -s.v.y; np = s.p; }
                    else { s.p = np; Fx.Burst(s.p, s.col, 3, 40); Kill(s); continue; }
                }
                if (!s.friendly && Player.DashHitsProjectile(s.p, np, s.r, out Vector2 contact))
                {
                    s.dead = true; // A swallowed shot never runs its expiry effects.
                    Fx.Burst(contact, Pal.Cyan, 7, 72, .18f);
                    continue;
                }
                s.p = np;
                if (s.tail > 0) { s.past ??= new(); s.past.Insert(0, s.p); if (s.past.Count > s.tail) s.past.RemoveAt(s.past.Count - 1); }
                if (s.friendly)
                {
                    for (int j = 0; j < G.enemies.Count; j++)
                    {
                        var e = G.enemies[j];
                        if (e.dead || s.seen.Contains(e) || !Phys.CircleRect(s.p, s.r, e.R)) continue;
                        if (Enemies.BlocksProjectile(e, s)) { Kill(s); break; }
                        s.seen.Add(e); e.Hurt(s.dmg, s.v, s, s.knock); s.onHit?.Invoke(s, e);
                        if (s.pierce-- <= 0) { Kill(s); break; }
                    }
                }
                else if (Phys.CircleRect(s.p, s.r, G.P.b.R) && Player.Hurt(Mathf.Max(1, Mathf.RoundToInt(s.dmg)), s.p)) Kill(s); // ordinary damage immunity does not swallow the shot
            }
            all.RemoveAll(s => s.dead);
        }
        /// The streak behind a shot: segments through its recent positions, wide and bright at the head, thin and faded at the end.
        static void DrawTail(Shot s)
        {
            int n = s.past.Count;
            for (int i = 0; i < n - 1; i++)
            {
                float k = 1 - (float)i / n, w = Mathf.Max(1, s.r * 1.8f * s.scale * k);
                Hell.Draw.Line(s.past[i], s.past[i + 1], w, s.tailCol.A(.75f * k * s.col.a), 38);
                if (k > .45f) Hell.Draw.Line(s.past[i], s.past[i + 1], Mathf.Max(1, w * .45f), Color.Lerp(s.tailCol, new Color(1, .9f, .6f), .7f).A(k * s.col.a), 39);
            }
        }
        static void Kill(Shot s) { if (s.dead) return; s.dead = true; s.onDie?.Invoke(s); }
        /// Kills the live enemy shots that `hit` accepts (null = all), with a small burst in `fx`. Returns how many.
        public static int Erase(Func<Shot, bool> hit = null, Color? fx = null)
        {
            int n = 0;
            foreach (var s in all) if (!s.friendly && !s.dead && (hit == null || hit(s))) { if (fx.HasValue) Fx.Burst(s.p, fx.Value, 3, 40); Kill(s); n++; }
            return n;
        }
        public static void Draw()
        {
            foreach (var s in all)
            {
                if (s.past != null) DrawTail(s);
                float rot = s.rot ? Mathf.Atan2(s.v.y, s.v.x) * Mathf.Rad2Deg : 0;
                Hell.Draw.Light(s.p, 22 + s.r * 4, s.col.A(.55f)); Hell.Draw.Glow(s.p, 5 + s.r * 2.2f, s.col.A(s.friendly ? .3f : .22f), 39);
                if (s.sheet == null || !Hell.Draw.Has(s.sheet)) Hell.Draw.Disc(s.p, s.r * s.scale, s.col, 40);
                else Hell.Draw.Sprite(s.sheet, Hell.Draw.Anim(s.sheet, s.fps, s.age), s.p, s.flip, 40, s.col, rot, s.scale);
            }
        }
    }

    /// Global run state and events.
    public static class G
    {
        public const float DT = 1f / 60;
        public const int VW = 480, VH = 270, LAST = 6; // LAST = the final floor
        public static float time;                 // seconds of game time in this run
        public static int floor = 1;              // 1..5 random Solomon boss floors, 6 = final (Belial, then the fallen angel)
        public static Room room;
        public static string modal = Modal.Title; // null = playing, else one of Modal
        public static PlayerState P = new();
        public static readonly List<Enemy> enemies = new();
        public static System.Random rng = new();
        public static float Rand => (float)rng.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * Rand;
        public static bool Chance(float p) => rng.NextDouble() < p;
        public static T Pick<T>(IList<T> x) => x[rng.Next(x.Count)];
        /// Random index 0..n-1 that is not `last` (last < 0 = any).
        public static int PickNot(int n, int last) { if (last < 0 || n < 2) return rng.Next(n); int i = rng.Next(n - 1); return i >= last ? i + 1 : i; }
        public static IEnumerable<T> Shuffled<T>(IEnumerable<T> x) => x.OrderBy(_ => Rand);
        public static bool Blink(float t, float hz) => Mathf.FloorToInt(t * hz) % 2 == 0;
        public static Vector2 PC => P.b.C;
        /// Live enemies by index: a kill may add enemies (hooks of other modules) while we iterate.
        public static void Each(Action<Enemy> f) { for (int i = 0; i < enemies.Count; i++) { var e = enemies[i]; if (!e.dead) f(e); } }
        public static void EachIn(Vector2 p, float r, Action<Enemy> f) => Each(e => { if (Phys.CircleRect(p, r, e.R)) f(e); });
        /// Live enemies whose centre is within max of p, nearest first.
        public static List<Enemy> Near(Vector2 p, float max) => enemies.Where(e => !e.dead && (e.C - p).magnitude < max).OrderBy(e => (e.C - p).sqrMagnitude).ToList();
        // events: subscribe once in your module's Init()
        public static Action<Enemy> OnKill; public static Action<Enemy, float, Shot> OnHit;
        public static Action OnRoomClear, OnRoomEnter, OnPlayerHurt, OnDashEnd, OnNewRun;
        /// hub = enter the throne room instead of floor 1 (its door calls NewRun() to start the run).
        public static void NewRun(bool hub = false)
        {
            rng = new System.Random(); time = 0; floor = 1; P = new PlayerState(); enemies.Clear(); Shots.Clear(); Fx.Clear(); Hub.on = hub;
            // direct calls, not OnNewRun: the order matters (Items before Rooms, which spawns the first room)
            Town.Reset(); Items.Reset(); Weapons.Reset(); Player.Reset(); Props.Reset();
            if (hub) Rooms.EnterHub(); else { Rooms.NewRun(); Hub.StartRun(); }
            OnNewRun?.Invoke(); modal = null;
        }
        /// Rooms calls this after it has set G.room and placed the player: clears per-room lists.
        public static void RoomChanged() { enemies.Clear(); Shots.Clear(); Fx.Clear(); Cam.Snap(); OnRoomEnter?.Invoke(); }
    }

    public static class Inp
    {
        public static float x; public static bool up, down, jumpHeld, fire, interactHeld; // held
        public static bool jump, dash, fireDown, fireUp, interact, melee, swap, active;      // latched until one game tick has read them (swap = Q, active = R)
        public static Action bot;                                                                  // QA: overrides the fields each frame
        public static void Poll()
        {
            x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow); down = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            jumpHeld = Input.GetKey(KeyCode.Space); fire = Input.GetMouseButton(0) || Input.GetKey(KeyCode.J); interactHeld = Input.GetKey(KeyCode.E);
            jump |= Input.GetKeyDown(KeyCode.Space); dash |= Input.GetKeyDown(KeyCode.LeftShift) || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.K);
            fireDown |= Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J); fireUp |= Input.GetMouseButtonUp(0) || Input.GetKeyUp(KeyCode.J);
            interact |= Input.GetKeyDown(KeyCode.E);
            melee |= Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(2);
            if (G.modal == null) { swap |= Input.GetKeyDown(KeyCode.Q); active |= Input.GetKeyDown(KeyCode.R); }
            var m = Cam.MouseWorld() - G.P.b.C; if (m.sqrMagnitude > 1) G.P.aim = m.normalized;
            bot?.Invoke();
        }
        public static void Clear() { jump = dash = fireDown = fireUp = interact = melee = swap = active = false; }
        /// Number key pressed this frame (top row or keypad): 1-9, or 0.
        public static int NumDown() { for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) return i + 1; return 0; }
    }

    public static class Cam
    {
        public static Camera cam; public static Vector2 pos; static Vector2 kick, focus; static float shake, look, pull, zoom = 1; static bool free;
        const float MOTION = .5f, LOOK = 10, LOOK_EASE = .04f; // strength of shakes and kicks; how far and how slowly the view leans ahead
        public static void Shake(float amp) { shake = Mathf.Max(shake, amp * MOTION); } // amp in px: 1 light hit, 3 heavy, 6 boss slam
        /// A push of the view by v px that is gone in under 0.1 s (hit feedback; no time freeze).
        public static void Kick(Vector2 v) { v *= MOTION; if (v.sqrMagnitude > kick.sqrMagnitude) kick = v; }
        public static Vector2 MouseWorld() => cam ? (Vector2)cam.ScreenToWorldPoint(Input.mousePosition) : Vector2.zero;
        /// Staged shots (boss entrance, death): k = 0 is the normal view, 1 is centred on p at `close` times the size.
        public static void Focus(Vector2 p, float k, float close, bool leaveRoom = false) { free = leaveRoom; focus = p; pull = k; zoom = Mathf.Lerp(1, close, k); }
        static Vector2 Target() => Inside(G.P.b.C + new Vector2(look, 16), 1);
        static Vector2 Inside(Vector2 p, float zoom)
        {
            var r = G.room;
            float hw = G.VW / 2f / zoom, hh = G.VH / 2f / zoom;
            p.x = r.PxW <= 2 * hw ? r.PxW / 2 : Mathf.Clamp(p.x, hw, r.PxW - hw);
            p.y = r.PxH <= 2 * hh ? r.PxH / 2 : Mathf.Clamp(p.y, hh, r.PxH - hh);
            return p;
        }
        /// Where the camera really sits: whole pixels, before shake. Backdrops hang on this so they never shimmer against the tiles.
        public static Vector2 View => new(Mathf.Round(pos.x), Mathf.Round(pos.y));
        public static void Snap() { pull = 0; zoom = 1; look = G.P.face * LOOK; kick = Vector2.zero; if (G.room != null) pos = Target(); }
        public static void Tick() { if (G.room == null) return; look = Mathf.Lerp(look, G.P.face * LOOK, LOOK_EASE); var t = Target(); pos.x = Mathf.Lerp(pos.x, t.x, .12f); pos.y = Mathf.Lerp(pos.y, t.y, .1f); shake *= .85f; if (shake < .3f) shake = 0; kick *= .6f; if (kick.sqrMagnitude < .25f) kick = Vector2.zero; }
        public static void Apply()
        {
            var o = shake > 0 ? new Vector2(Mathf.Round(UnityEngine.Random.Range(-shake, shake)), Mathf.Round(UnityEngine.Random.Range(-shake, shake))) : Vector2.zero;
            cam.orthographicSize = G.VH / 2f / zoom;
            if (pull > 0)
            {   // not rounded: a zoomed view would jump by several screen pixels at each step
                var eye = Vector2.Lerp(pos, free ? focus : Inside(focus, zoom), pull) + o;
                cam.transform.position = new Vector3(eye.x, eye.y, -10); return;
            }
            cam.transform.position = new Vector3(Mathf.Round(pos.x + kick.x) + o.x, Mathf.Round(pos.y + kick.y) + o.y, -10);
        }
    }

    /// Immediate-mode drawing: call these every frame from your Draw(). Sprites are horizontal strips in Resources/Art.
    /// Layers (sorting order): bg -100..-90, tiles 0, props 10, enemies 20, player 30, shots 40, fx 50.
    public static class Draw
    {
        class Sheet { public Sprite[] fr; public int cw, ch; }
        static readonly Dictionary<string, Sheet> sheets = new(); static readonly Dictionary<string, (int w, int h, bool centre, int density)> manifest = new();
        static readonly List<SpriteRenderer> pool = new(), lamps = new(); static int used, lit; static Transform root; static Material matN, matW, matD, matB, matA; static Sprite px, disc, soft;
        public const int LIGHTS = 31; // Unity layer of the lamps: only Look's light camera sees it
        internal static Sprite Px => px; internal static Sprite Disk => disc; internal static Sprite Soft => soft; internal static Material AddMat => matA;
        public struct Txt { public Vector2 p; public string s; public Color c; public int size; public bool bubble; }
        public static readonly List<Txt> texts = new();
        public static void Init()
        {
            root = new GameObject("Draw").transform; UnityEngine.Object.DontDestroyOnLoad(root.gameObject);
            matN = new Material(Shader.Find("Sprites/Default")); matW = new Material(Resources.Load<Shader>("Shaders/White")); matD = new Material(Resources.Load<Shader>("Shaders/Dissolve")); matB = new Material(Resources.Load<Shader>("Shaders/Burn"));
            var t = new Texture2D(1, 1) { filterMode = FilterMode.Point }; t.SetPixel(0, 0, Color.white); t.Apply(); px = UnityEngine.Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0, 0), 1);
            var d = new Texture2D(32, 32) { filterMode = FilterMode.Point };
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) d.SetPixel(x, y, (x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f) <= 256 ? Color.white : Color.clear);
            d.Apply(); disc = UnityEngine.Sprite.Create(d, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 1);
            matA = new Material(Resources.Load<Shader>("Shaders/Add"));
            var g = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; // a lamp's falloff: bright core, long soft skirt
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float a = Mathf.Clamp01(1 - Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f); g.SetPixel(x, y, new Color(1, 1, 1, a * a * (1.6f - .6f * a))); }
            g.Apply(); soft = UnityEngine.Sprite.Create(g, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 1);
            // manifests: "name cellW cellH [c] [x2]" per line; c = centre pivot (default pivot is bottom-centre),
            // x2 = the art has 2 texels per world unit (finer environment art), so it draws at half its texel size
            foreach (var ta in Resources.LoadAll<TextAsset>("Art"))
                foreach (var line in ta.text.Split('\n'))
                {
                    var a = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (a.Length >= 3 && !a[0].StartsWith("#") && int.TryParse(a[1], out int w) && int.TryParse(a[2], out int h)) manifest[a[0]] = (w, h, Array.IndexOf(a, "c", 3) > 0, Array.IndexOf(a, "x2", 3) > 0 ? 2 : 1);
                }
        }
        static Sheet Get(string name)
        {
            if (name == null) return null;
            if (sheets.TryGetValue(name, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Art/" + name);
            if (tex == null) { sheets[name] = null; return null; }
            tex.filterMode = FilterMode.Point;
            var m = manifest.TryGetValue(name, out var mm) ? mm : (tex.height, tex.height, false, 1);
            int n = Mathf.Max(1, tex.width / m.Item1);
            s = new Sheet { fr = new Sprite[n], cw = m.Item1, ch = m.Item2 };
            for (int i = 0; i < n; i++) s.fr[i] = UnityEngine.Sprite.Create(tex, new Rect(i * m.Item1, 0, m.Item1, Mathf.Min(m.Item2, tex.height)), new Vector2(.5f, m.Item3 ? .5f : 0), m.Item4, 0, SpriteMeshType.FullRect);
            sheets[name] = s; return s;
        }
        public static bool Has(string sheet) => Get(sheet) != null;
        public static int Frames(string sheet) => Get(sheet)?.fr.Length ?? 1;
        public static Texture2D Tex(string sheet, int frame, out Rect uv) { var s = Get(sheet); if (s == null) { uv = default; return null; } var sp = s.fr[Mod(frame, s.fr.Length)]; var tx = sp.texture; uv = new Rect(sp.rect.x / tx.width, sp.rect.y / tx.height, sp.rect.width / tx.width, sp.rect.height / tx.height); return tx; }
        /// Looping frame index for a time in seconds.
        public static int Anim(string sheet, float fps, float t) => Mod(Mathf.FloorToInt(t * fps), Frames(sheet));
        /// One-shot frame index: holds the last frame.
        public static int Once(string sheet, float fps, float t) => Mathf.Min(Mathf.FloorToInt(t * fps), Frames(sheet) - 1);
        static int Mod(int a, int n) => ((a % n) + n) % n;
        static SpriteRenderer Next(int layer, bool white = false)
        {
            if (used == pool.Count) { var g = new GameObject("s"); g.transform.SetParent(root, false); pool.Add(g.AddComponent<SpriteRenderer>()); }
            var sr = pool[used++]; sr.enabled = true; sr.sortingOrder = layer; sr.sharedMaterial = white ? matW : matN; sr.flipX = false; sr.color = Color.white;
            sr.transform.localRotation = Quaternion.identity; sr.transform.localScale = Vector3.one; return sr;
        }
        public static void Begin() { used = lit = 0; texts.Clear(); }
        public static void End() { for (int i = used; i < pool.Count; i++) pool[i].enabled = false; for (int i = lit; i < lamps.Count; i++) lamps[i].enabled = false; }
        /// A lamp: lights the scenery within `radius` px (Look's light buffer). c.a = strength; the fighters are never shaded, so this is for mood, not for sight.
        public static void Light(Vector2 p, float radius, Color c)
        {
            if (!Look.on) return;
            if (lit == lamps.Count) { var g = new GameObject("l") { layer = LIGHTS }; g.transform.SetParent(root, false); var n = g.AddComponent<SpriteRenderer>(); n.sprite = soft; n.sharedMaterial = matA; lamps.Add(n); }
            var sr = lamps[lit++]; sr.enabled = true; sr.color = c; sr.transform.localPosition = p; float k = radius / 32f; sr.transform.localScale = new Vector3(k, k, 1);
        }
        /// A soft halo that adds its colour to what is behind it (seen directly, and picked up by the bloom).
        public static void Glow(Vector2 p, float radius, Color c, int layer = 45) { if (Look.on) Quad(soft, p, new Vector2(radius / 32f, radius / 32f), layer, c, add: true); }
        /// Any sprite as a free quad: scale in sprite units, optional turn, optionally additive.
        internal static SpriteRenderer Quad(Sprite s, Vector2 pos, Vector2 scale, int layer, Color c, float rot = 0, bool add = false)
        {
            var sr = Next(layer); sr.sprite = s; sr.color = c; if (add) sr.sharedMaterial = matA;
            sr.transform.localPosition = pos; sr.transform.localScale = new Vector3(scale.x, scale.y, 1);
            if (rot != 0) sr.transform.localRotation = Quaternion.Euler(0, 0, rot);
            return sr;
        }
        /// Draws frame `frame` of a strip. pos = the sheet's pivot (bottom-centre unless the manifest says centre). white = solid white silhouette (hit flash).
        /// If the sheet is missing it draws a coloured placeholder box and returns false.
        public static bool Sprite(string sheet, int frame, Vector2 pos, bool flipX = false, int layer = 0, Color? col = null, float rot = 0, float scale = 1, bool white = false, float scaleY = 0)
        {
            var s = Get(sheet);
            if (s == null) { int hsh = (sheet ?? "").GetHashCode(); Rect(new Rect(pos.x - 6, pos.y, 12, 16), Color.HSVToRGB((hsh & 255) / 255f, .6f, .9f), layer); return false; }
            var sr = Next(layer, white); sr.sprite = s.fr[Mod(frame, s.fr.Length)]; sr.flipX = flipX; sr.color = col ?? Color.white;
            sr.transform.localPosition = new Vector3(Mathf.Round(pos.x), Mathf.Round(pos.y), 0);
            if (rot != 0) sr.transform.localRotation = Quaternion.Euler(0, 0, rot);
            if (scale != 1 || scaleY != 0) sr.transform.localScale = new Vector3(scale, scaleY != 0 ? scaleY : scale, 1); // scaleY: squash and stretch
            return true;
        }
        /// The summoning circle forming out of nothing: there = 0-1, how much of it has appeared (Shaders/Dissolve).
        public static void Dissolve(string sheet, int frame, Vector2 pos, int layer, float there) { if (Sprite(sheet, frame, pos, false, layer, Color.white.A(there))) pool[used - 1].sharedMaterial = matD; }
        /// A sprite burning away: left = 1 whole, 0 gone (Shaders/Burn).
        public static void Burn(string sheet, int frame, Vector2 pos, bool flipX, int layer, float left, float rot = 0) { if (Sprite(sheet, frame, pos, flipX, layer, Color.white.A(left), rot)) pool[used - 1].sharedMaterial = matB; }
        internal static void Bitmap(Sprite bitmap, Vector2 center, Vector2 size, int layer, Color color)
        {
            var sr = Next(layer);
            sr.sprite = bitmap;
            sr.color = color;
            sr.transform.localPosition = center;
            sr.transform.localScale = new Vector3(size.x / bitmap.rect.width, size.y / bitmap.rect.height, 1);
        }
        public static void Rect(Rect r, Color c, int layer = 50)
        {
            var sr = Next(layer); sr.sprite = px; sr.color = c;
            sr.transform.localPosition = new Vector3(Mathf.Round(r.x), Mathf.Round(r.y), 0); sr.transform.localScale = new Vector3(Mathf.Round(r.width), Mathf.Round(r.height), 1);
        }
        public static void Line(Vector2 a, Vector2 b, float width, Color c, int layer = 50)
        {
            var d = b - a; var sr = Next(layer); sr.sprite = px; sr.color = c;
            var n = new Vector2(-d.y, d.x).normalized * (width / 2);
            sr.transform.localPosition = a - n; sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); sr.transform.localScale = new Vector3(d.magnitude, width, 1);
        }
        public static void Disc(Vector2 c, float radius, Color col, int layer = 50)
        { var sr = Next(layer); sr.sprite = disc; sr.color = col; sr.transform.localPosition = new Vector3(Mathf.Round(c.x), Mathf.Round(c.y), 0); float k = radius / 16f; sr.transform.localScale = new Vector3(k, k, 1); }
        /// World-anchored text (centred on p), drawn by the core in OnGUI. size is in UI points (logical 540-high screen).
        public static void Text(Vector2 p, string s, Color c, int size = 12, bool bubble = false) => texts.Add(new Txt { p = p, s = s, c = c, size = size, bubble = bubble });
    }

    /// OnGUI helpers. Logical screen is Ui.W x 540 (W = 960 at 16:9); call Ui.Begin() first in every OnGUI.
    public static class Ui
    {
        public const float H = 540; public static float K => Screen.height / H; public static float W => Screen.width / K;
        public static Font font; static GUIStyle st; static Texture2D white;
        public static Vector2 Mouse => new Vector2(Input.mousePosition.x / K, (Screen.height - Input.mousePosition.y) / K);
        public static void Begin()
        {
            if (st == null)
            {
                // a browser has no OS fonts, so WebGL ships its own Hangul font (Assets/Resources/Fonts)
                if (Application.platform == RuntimePlatform.WebGLPlayer) font = Resources.Load<Font>("Fonts/NotoSansKR-Regular");
                if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 16);
                st = new GUIStyle { font = font, richText = true, wordWrap = true }; white = Texture2D.whiteTexture;
            }
            GUI.matrix = Matrix4x4.Scale(new Vector3(K, K, 1));
        }
        public static void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
        public static void Frame(Rect r, Color fill, Color edge, float t = 2)
        {
            // windows get the horned kit panel, everything smaller the recessed slot; the caller's fill and edge keep their meaning inside the stone
            bool window = r.width >= 300 && r.height >= 200;
            if (Skin(r, window ? "ui_panel" : "ui_slot"))
            {
                float side = window ? 10 : 6, top = window ? 18 : 6;
                var inner = new Rect(r.x + side, r.y + top, r.width - 2 * side, r.height - top - side);
                Box(inner, fill);
                if (!window) Outline(inner, edge.A(edge.a * (t >= 3 ? 1 : .75f)), t >= 3 ? 2 : 1);
                return;
            }
            Box(r, edge); Box(new Rect(r.x + t, r.y + t, r.width - 2 * t, r.height - 2 * t), fill);
        }
        public static void Outline(Rect r, Color c, float t = 1) { Box(new Rect(r.x, r.y, r.width, t), c); Box(new Rect(r.x, r.yMax - t, r.width, t), c); Box(new Rect(r.x, r.y, t, r.height), c); Box(new Rect(r.xMax - t, r.y, t, r.height), c); }

        // UI kit (Resources/Art/ui_*.png, hand-placed pixels from _art/ui_kit/draw_kit.py at 2x): 9-slice frames drawn by IMGUI from these borders (left, right, top, bottom)
        static readonly Dictionary<string, RectOffset> Cuts = new()
        {
            ["ui_panel"] = new RectOffset(18, 18, 26, 18), ["ui_card"] = new RectOffset(18, 18, 18, 18), ["ui_slot"] = new RectOffset(8, 8, 8, 8),
            ["ui_button"] = new RectOffset(12, 12, 10, 10), ["ui_button_hover"] = new RectOffset(12, 12, 10, 10), ["ui_tooltip"] = new RectOffset(10, 10, 10, 10),
            ["ui_plaque"] = new RectOffset(16, 16, 10, 10), ["ui_bar"] = new RectOffset(22, 16, 8, 4),
        };
        static readonly Dictionary<string, GUIStyle> skins = new();
        /// Draws a kit frame stretched over r (tinted, alpha kept). False when its art is missing: the caller draws its flat fallback.
        public static bool Skin(Rect r, string name, Color? tint = null, bool crest = false)
        {
            if (!skins.TryGetValue(name, out var s))
            {
                var tex = Resources.Load<Texture2D>("Art/" + name);
                if (tex != null) tex.filterMode = FilterMode.Point;
                skins[name] = s = tex == null ? null : new GUIStyle { normal = { background = tex }, border = Cuts[name] };
            }
            if (s == null) return false;
            if (Event.current.type == EventType.Repaint)
            {
                var o = GUI.color; GUI.color = tint ?? Color.white; s.Draw(r, false, false, false, false);
                var top = crest ? Crest(name) : null; // an ornament over the top centre that a stretched edge cannot carry
                if (top != null) GUI.DrawTexture(new Rect(Mathf.Round(r.center.x - top.width / 2f), Mathf.Round(r.y - top.height * .6f), top.width, top.height), top);
                GUI.color = o;
            }
            return true;
        }
        static readonly Dictionary<string, Texture2D> crests = new();
        static Texture2D Crest(string name)
        {
            if (crests.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Art/" + name + "_crest");
            if (t != null) t.filterMode = FilterMode.Point;
            return crests[name] = t;
        }
        public static float TextWidth(string s, int size) { st.fontSize = size; st.wordWrap = false; float w = st.CalcSize(new GUIContent(s)).x; st.wordWrap = true; return w; }
        /// A speech bubble whose tail points down at p (a world speaker's head).
        public static void Bubble(Vector2 p, string s, int size, Color c)
        {
            if (string.IsNullOrEmpty(s)) return;
            float w = Mathf.Min(TextWidth(s, size) + 24, 320), h = size + 18;
            var r = new Rect(Mathf.Round(p.x - w / 2), Mathf.Round(p.y - h - 6), w, h);
            if (!Skin(r, "ui_tooltip")) Frame(r, new Color(.08f, .03f, .07f, .92f), Pal.Gold.A(.8f), 1);
            for (int i = 0; i < 4; i++) Box(new Rect(p.x - 4 + i, r.yMax - 1 + i, 8 - 2 * i, 1), Pal.Gold.A(.85f)); // tail
            Label(r, s, size, c, TextAnchor.MiddleCenter);
        }
        public static void Label(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool shadow = true)
        {
            st.fontSize = size; st.alignment = a;
            if (shadow) { st.normal.textColor = new Color(0, 0, 0, c.a * .8f); GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, st); }
            st.normal.textColor = c; GUI.Label(r, s, st);
        }
        public static bool Hover(Rect r) => r.Contains(Mouse);
        public static Rect Full => new Rect(0, 0, W, H);
        /// A rect centred across the screen.
        public static Rect Mid(float y, float w, float h) => new Rect((W - w) / 2, y, w, h);
        /// True (and the event is used up) on a left click while `inside`.
        public static bool Click(bool inside, bool anyButton = false)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || (!anyButton && e.button != 0) || !inside) return false;
            e.Use(); return true;
        }
        /// A sheet frame drawn into a UI rect (point-filtered). Returns false if the sheet is missing.
        public static bool Sprite(Rect r, string sheet, int frame = 0, Color? col = null)
        {
            var tx = Draw.Tex(sheet, frame, out var uv); if (tx == null) return false;
            var o = GUI.color; GUI.color = col ?? Color.white; GUI.DrawTextureWithTexCoords(r, tx, uv); GUI.color = o; return true;
        }
        /// key = keyboard shortcut. A disabled button is drawn grey and never fires.
        public static bool Button(Rect r, string s, int size = 16, KeyCode key = KeyCode.None, bool enabled = true)
        {
            if (!enabled) { if (!Skin(r, "ui_button", new Color(.45f, .42f, .45f))) Frame(r, Color.black, Color.gray); Label(r, s, size, Color.gray, TextAnchor.MiddleCenter); return false; }
            bool h = Hover(r);
            if (!Skin(r, h ? "ui_button_hover" : "ui_button")) Frame(r, h ? new Color(.45f, .08f, .16f, .95f) : new Color(.16f, .04f, .08f, .92f), h ? new Color(1, .82f, .45f) : new Color(.55f, .2f, .25f));
            Label(r, s, size, h ? new Color(1, .86f, .55f) : Color.white, TextAnchor.MiddleCenter);
            var e = Event.current;
            if (!Click(h) && !(key != KeyCode.None && e.type == EventType.KeyDown && e.keyCode == key)) return false;
            e.Use(); return true;
        }
        /// Turns and scales what is drawn next around p (logical points). Put the returned matrix back into GUI.matrix when done.
        public static Matrix4x4 Pose(Vector2 p, float deg, Vector2 scale)
        {
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), new Vector3(scale.x, scale.y, 1)) * Matrix4x4.Translate(-p);
            return old;
        }
        /// A soft round halo in the UI (alpha-blended: IMGUI has no additive blend).
        public static void Halo(Vector2 c, float radius, Color col) { if (Draw.Soft == null) return; var o = GUI.color; GUI.color = col; GUI.DrawTexture(new Rect(c.x - radius, c.y - radius, 2 * radius, 2 * radius), Draw.Soft.texture); GUI.color = o; }
        public static Vector2 WorldToUi(Vector2 w) { var s = Cam.cam.WorldToScreenPoint(w); return new Vector2(s.x / K, (Screen.height - s.y) / K); }
    }

    public static class Fx
    {
        struct P { public Vector2 p, v; public float life, max, size, grav; public Color c; }
        struct N { public Vector2 p; public float t; public string s; public Color c; public bool big; }
        struct H { public Vector2 p; public float t, turn; public bool big, flip; }
        const float HIT_FPS = 24, HIT_T = 5 / HIT_FPS;
        struct L { public Vector2 p; public float r, t, max; public Color c; }
        static readonly List<P> ps = new(); static readonly List<N> ns = new(); static readonly List<H> hs = new(); static readonly List<L> ls = new();
        public static void Clear() { ps.Clear(); ns.Clear(); hs.Clear(); ls.Clear(); }
        /// A burst of light on the scenery that dies away in `life` seconds.
        public static void Flash(Vector2 p, float radius, Color c, float life = .25f) { if (ls.Count < 24) ls.Add(new L { p = p, r = radius, c = c, t = life, max = life }); }
        internal static int Hits => hs.Count;
        /// A blow that landed: one small white pop at the point of contact. Hits in the same moment and place share one.
        public static void Hit(Enemy e, Vector2 dir, Shot src, bool kill)
        {
            var r = e.R; var p = src != null && src.p != Vector2.zero ? src.p : e.C - (dir.sqrMagnitude > 0 ? dir.normalized : Vector2.zero) * e.b.w * .55f;
            p = new Vector2(Mathf.Clamp(p.x, r.xMin - 3, r.xMax + 3), Mathf.Clamp(p.y, r.yMin + 3, r.yMax - 3));
            foreach (var h in hs) if (h.t < .07f && (h.p - p).sqrMagnitude < 100) return;
            bool big = kill || src != null && src.crit;
            hs.Add(new H { p = p, big = big, turn = 90 * Mathf.Floor(G.Range(0f, 3.99f)), flip = G.Chance(.5f) }); // quarter turns keep the pixels square
            Flash(p, big ? 64 : 36, new Color(1, .92f, .8f, big ? .9f : .6f), big ? .22f : .12f);
        }
        static void DrawHit(H h)
        {
            string sheet = h.big ? "fx_burst_big" : "fx_burst";
            Hell.Draw.Sprite(sheet, Hell.Draw.Once(sheet, HIT_FPS, h.t), h.p, h.flip, 51, null, h.turn);
        }
        /// n square particles flying out from p.
        public static void Burst(Vector2 p, Color c, int n = 6, float speed = 80, float life = .35f, float size = 2, float grav = 300)
        { for (int i = 0; i < n; i++) { ps.Add(new P { p = p, v = V.Dir(G.Range(0, 6.283f)) * G.Range(speed * .4f, speed), life = life, max = life, size = size, grav = grav, c = c }); } if (n >= 8) Flash(p, 24 + speed * .3f, c.A(.7f), life * .8f); }
        public static void Spark(Vector2 p, Vector2 v, Color c, float life = .3f, float size = 2, float grav = 0) => ps.Add(new P { p = p, v = v, life = life, max = life, size = size, grav = grav, c = c });
        /// Small rising text in the world (damage numbers, pickup names). big = crit: starts large and settles.
        public static void Num(Vector2 p, string s, Color c, bool big = false) => ns.Add(new N { p = p + new Vector2(G.Range(-4, 4), 0), s = s, c = c, big = big });
        public static void Tick()
        {
            for (int i = ps.Count - 1; i >= 0; i--) { var q = ps[i]; q.life -= G.DT; if (q.life <= 0) { ps.RemoveAt(i); continue; } q.v.y -= q.grav * G.DT; q.p += q.v * G.DT; ps[i] = q; }
            for (int i = hs.Count - 1; i >= 0; i--) { var q = hs[i]; q.t += G.DT; if (q.t > HIT_T) hs.RemoveAt(i); else hs[i] = q; }
            for (int i = ls.Count - 1; i >= 0; i--) { var q = ls[i]; q.t -= G.DT; if (q.t <= 0) ls.RemoveAt(i); else ls[i] = q; }
            for (int i = ns.Count - 1; i >= 0; i--) { var q = ns[i]; q.t += G.DT; if (q.t > .7f) { ns.RemoveAt(i); continue; } q.p.y += 24 * G.DT; ns[i] = q; }
        }
        public static void Draw()
        {
            foreach (var q in hs) DrawHit(q);
            foreach (var q in ls) { float k = q.t / q.max; Hell.Draw.Light(q.p, q.r * (1.3f - .3f * k), q.c.A(q.c.a * k)); }
            foreach (var q in ps) { float s = q.life < q.max * .4f ? Mathf.Max(1, q.size - 1) : q.size; Hell.Draw.Rect(new Rect(q.p.x - s / 2, q.p.y - s / 2, s, s), q.c, 50); }
            foreach (var q in ns) Hell.Draw.Text(q.p, q.s, q.c.A(Mathf.Clamp01((.7f - q.t) * 4)), q.big ? 15 + Mathf.RoundToInt(9 * Mathf.Clamp01(1 - q.t / .12f)) : 11);
        }
    }

    public class Game : MonoBehaviour
    {
        float acc;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Application.targetFrameRate = 120; QualitySettings.vSyncCount = 1; QualitySettings.antiAliasing = 0;
            var go = new GameObject("Game"); DontDestroyOnLoad(go);
            var cg = new GameObject("Cam"); DontDestroyOnLoad(cg); var c = cg.AddComponent<Camera>();
            c.orthographic = true; c.orthographicSize = G.VH / 2f; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.06f, .015f, .03f); c.allowMSAA = false; Cam.cam = c;
            Draw.Init(); Look.Init(c); Items.Init(); Weapons.Init(); Player.Init(); Enemies.Init(); Bosses.Init(); Props.Init(); Events.Init(); Rooms.Init(); Hud.Init(); Hub.Init(); Story.Init();
            go.AddComponent<Game>(); Qa.Init(); Hub.Load(); // after Qa: the bot uses its own save key
        }
        void Update()
        {
            Inp.Poll(); Hud.Update();
            float elapsed = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime, real = elapsed;
            if (G.modal == null && G.P.dead) elapsed *= Player.DEATH_SLOW; // the last moments play in slow motion
            acc = Mathf.Min(acc + elapsed, .1f);
            while (acc >= G.DT) { acc -= G.DT; if (G.modal == null && G.room != null) Tick(); Inp.Clear(); }
            Draw.Begin();
            if (G.room != null) { Rooms.Draw(); Look.Air(real); Hub.Draw(); Props.Draw(); foreach (var e in G.enemies) e.draw?.Invoke(e); Bosses.DrawAfter(); Player.Draw(); Weapons.Draw(); Shots.Draw(); Fx.Draw(); Cam.Apply(); Look.Compose(); }
            Draw.End(); Look.Frame(real);
        }
        static void Tick()
        {
            if (Bosses.IntroTick()) { Rooms.FadeIn(); Fx.Tick(); Cam.Tick(); return; } // the world waits for a boss entrance
            G.time += G.DT;
            Story.Tick();
            Player.Tick(); Weapons.Tick();
            G.Each(e =>
            {
                e.t += G.DT; e.flash -= G.DT; e.burn -= G.DT; e.mark -= G.DT;
                if (e.stun > 0) { e.stun -= G.DT; if (!e.flying) Phys.Move(e.b); return; }
                e.tick?.Invoke(e);
            });
            Bosses.After();
            Shots.Tick(); Props.Tick(); Events.Tick(); Rooms.Tick(); Items.Tick(); Enemies.Prey(); Fx.Tick();
            G.enemies.RemoveAll(e => e.dead);
            Cam.Tick();
        }
        void OnGUI()
        {
            Ui.Begin();
            if (G.room != null && !G.P.dead && !Bosses.Intro) foreach (var t in Draw.texts) { var p = Ui.WorldToUi(t.p); if (t.bubble) Ui.Bubble(p, t.s, t.size, t.c); else Ui.Label(new Rect(p.x - 150, p.y - 12, 300, 24), t.s, t.size, t.c, TextAnchor.MiddleCenter); }
            Hud.OnGUI(); Props.OnGUI(); NodeMap.OnGUI(); Reticle.OnGUI();
        }
    }
}
