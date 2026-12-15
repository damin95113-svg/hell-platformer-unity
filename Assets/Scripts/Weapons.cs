// Weapons: fires the equipped relic in side view and runs every on-hit / on-kill effect of the build (Items.cs).
// Ported from card-dungeon-unity Relics.cs / Projectiles.cs. Source lengths (800x560 view) are scaled by 0.6 to art pixels.
// shot relics -> Shots; lasers -> hitscan to the first solid tile; zones land on the floor; melee = arc in front of the player.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using D = Hell.Draw; // Weapons.Draw() hides the Draw class in here
namespace Hell
{
    public static class Weapons
    {
        const float ATK_BASE = 80, RATE = 2.24f, RANGE = 220, SPEED = 260, TAU = 6.2832f; // base attack, attacks per second, shot reach and speed in px; a full turn
        class Beam { public Vector2 a, b; public float t, t0, w = 1, d, tick; public Color col; }
        class Zone { public Vector2 p; public float r, t, t0, tick, d; public bool pulse, drift, split, own; public Color col; } // own = the relic's own zone (tower, hierophant)
        class Glim { public Vector2 a, b; public float w, t, t0; public bool ring; } // hierophant: a light segment (ring = a zone rim of radius w)
        class Slash { public Vector2 p; public float a, r, h, t = .16f; public Color col; }
        class Zap { public Vector2 a, b; public float t = .15f; }
        class Pop { public Vector2 p; public float t, scale; public string sheet; }
        const float RANGED_RECOVERY = 1.3f, RANGED_DAMAGE = .85f; // ranged relics (shots, lasers, thrown zones) rest longer and hit softer than melee ones
        static readonly List<Beam> beams = new(); static readonly List<Zone> zones = new(); static readonly List<Slash> slashes = new();
        static readonly List<Zap> zaps = new(); static readonly List<Pop> pops = new(); static readonly List<(float t, Action f)> later = new();
        static readonly Dictionary<Enemy, float> burnDps = new();       // burn damage per second by enemy
        static readonly Shot critSrc = new() { crit = true };            // src for direct hits that crit (gold number)
        static readonly Color GOLD = new(1, .91f, .66f), CYAN = Pal.Cyan, WATER = new(.56f, .85f, 1), BURN = new(1, .48f, .1f);
        static float cd, charge, trumpetCd, roomT, dashAt = -9, stunNext, burnT, atkNow = 1;
        static int omenN, swingN, blockN, lanceStack;
        // tarot: this attack's size factor and the next attack's boosts (hanged man), hanged charge, sun timer, trail tick,
        // the chariot's air reach, justice stacks for the next melee attack, temperance count
        static float sizeNow = 1, boost = 1, grow = 1, hang, sunT, trailT, reachMul = 1; static int justN, tempN;
        static readonly List<Glim> trails = new();
        static readonly Dictionary<Shot, (Vector2 p, int bounce, bool cut)> track = new(); // friendly shots: last trail point, bounces left, erased a shot (justice)
        static readonly Color DEVIL = new(1, .22f, .28f);
        static Vector2 org, aim = Vector2.right;
        static int daggerStep, maulFacing, fanSide = 1;
        static float lungeSpeed;
        static float daggerTimeout, lungeTime, maulWindup;
        static readonly List<(Enemy enemy, int dir, float time, float damage)> wallPushes = new();
        // feel only (no gameplay): muzzle star, cherub eye flash, maul wind-up length, trumpet full-charge ping, relic swap pop
        static readonly Color DUST = new(.78f, .62f, .52f);
        static float muzzleT, muzzleA, eyeFlash, maulT0 = 1, swapT = 9; static bool chargePing; static string lastRid; static int swapIcon = -1, lightN, bellRes;
        // hell item state: furnace burn stacks, afterimage targets this dash, bosses already enraged (headhunter), shots slowed by the scales
        static readonly Dictionary<Enemy, int> burnN = new();
        static readonly Dictionary<Enemy, float> burnBase = new(); // dps before the burn factor and stacks, so spreading never compounds
        static readonly HashSet<Enemy> dashHit = new(), hunted = new();
        static readonly HashSet<Shot> slowed = new();
        static float paperT, huntT, slowT, thornT, smokeT, guardT = 4; static Vector2 smokeP;
        static bool firstHit, roomHurt, wardUsed, goldUsed, guard; static int rodN;

        // shield items for the HUD (read only): feather guard ready and its 4 s recharge 0-1, ward / gold armour spent this room
        public static bool GuardReady => guard;
        public static float GuardCharge => guard ? 1 : Mathf.Clamp01(1 - guardT / 4);
        public static bool WardUsed => wardUsed;
        public static bool GoldUsed => goldUsed;
        public static bool UsesDeliberateTiming => Rid is "daggers" or "maul";
        public static float RelicLunge => lungeTime > 0 ? lungeSpeed : 0;

        /// A dash ends the dagger combo. A maul wind-up keeps charging through it and lands once the dash is over.
        public static void OnDashStart()
        {
            daggerStep = 0; daggerTimeout = lungeTime = 0; dashHit.Clear();
            var c = G.P.b.C;
            if (Items.HasHell("smoke")) { smokeP = c; smokeT = .6f; zones.Add(new Zone { p = c, r = 24, t = .6f, t0 = .6f, col = new Color(.55f, .5f, .58f) }); }
            if (Items.HasHell("paper") && Shots.all.Exists(s => !s.friendly && !s.dead && (V.Closest(s.p, s.p + s.v * .2f, c) - c).magnitude < 12 + s.r))
            { paperT = 2; Fx.Num(c + Vector2.up * 18, "종이 한 장!", GOLD); }
        }

        static void CancelRelicWindup()
        {
            daggerStep = 0;
            daggerTimeout = lungeTime = maulWindup = 0;
        }

        static Stats S => Items.S; static string Rid => Items.relicId;
        static float Tc(string id) => Items.Tc(id);
        static bool RM(string id) => Items.HasMod(id);
        static float Atk => Power * atkNow;                              // x the relic's damage multiplier for its own attack
        static bool Ranged => Items.RK is "shot" or "laser" || Rid is "censer" or "water";
        static float Cd => Items.Relic(Rid).cd * (Ranged ? RANGED_RECOVERY : 1) / (RATE * S.atkSpd * Player.Haste);
        static float Reach => RANGE * S.range;
        /// Reach factor of blades and pulses: only a range penalty shortens them, bonuses are for shots.
        internal static float Arm => Mathf.Min(1, S.range);
        static float Sp => SPEED * S.shotSpd;
        static float Knock => 40 + S.knock;
        /// Angle of item i of n: item 0 always flies exactly along b, the rest alternate beside it. An even count has one side heavier; fanSide flips it every attack.
        static float Fan(float b, int i, int n, float s) => b + (i % 2 == 1 ? (i + 1) / 2 : -(i / 2)) * fanSide * s;
        /// f(angle) for n angles fanned `step` apart around a, and again around every extra direction (judgement).
        static void Spread(float a, int n, float step, Action<float> f) { foreach (var b in Dirs(a)) for (int i = 0; i < n; i++) f(Fan(b, i, n, step)); }
        static float Rad(Enemy e) => Mathf.Max(e.b.w, e.b.h) / 2;
        static Enemy Other(Enemy e, float r) => Shots.Nearest(e.C, r, x => x != e);
        static void Bolt(Vector2 p) => zaps.Add(new Zap { a = p + new Vector2(G.Range(-12, 12), 110), b = p, t = .2f }); // a lightning line from above
        /// Sets an enemy on fire: dps before the burn factor, t = seconds (0 = the build's burn length). furnace: up to 3 stacks, each adding the same dps.
        static void Burn(Enemy e, float dps, float t = 0)
        {
            bool lit = e.burn > 0;
            int n = Items.HasHell("furnace") ? Mathf.Min(3, (lit && burnN.TryGetValue(e, out int k) ? k : 0) + 1) : 1;
            if (lit && burnBase.TryGetValue(e, out float old)) dps = Mathf.Max(dps, old); // a weaker burn never replaces a stronger one
            burnN[e] = n; burnBase[e] = dps; e.burn = Mathf.Max(e.burn, t > 0 ? t + S.burnTime - 3 : S.burnTime); burnDps[e] = dps * S.burnMul * n;
        }
        static void Soul(string msg) { if (G.P.hp >= G.P.maxHp) return; Player.Heal(1); Hud.Toast(msg); }

        public static void Init()
        {
            G.OnKill += OnKill; G.OnPlayerHurt += OnHurt; G.OnDashEnd += OnDashEnd; G.OnRoomClear += OnRoomClear; G.OnKill += KillFx; G.OnHit += HitFx;
            G.OnRoomEnter += () => { ClearFx(); Items.Borrow(); roomT = 0; firstHit = roomHurt = wardUsed = goldUsed = false; if (Items.martyrN > 0) { Items.martyrN = 0; Items.Rebuild(); } };
        }
        public static void Reset()
        {
            ClearFx(); cd = charge = trumpetCd = roomT = stunNext = burnT = sunT = 0; dashAt = -9; atkNow = sizeNow = boost = grow = reachMul = 1; omenN = swingN = blockN = lanceStack = rodN = justN = tempN = 0;
            paperT = huntT = slowT = thornT = smokeT = 0; guardT = 4; guard = firstHit = roomHurt = wardUsed = goldUsed = false; hunted.Clear();
        }
        /// Base attack of the build (no per-attack bonuses), for actives and the swap burst.
        public static float Power => ATK_BASE * S.dmg;
        /// Rolls a crit for a direct hit: on a crit d is multiplied and the gold-number src comes back, else null.
        public static Shot Crit(ref float d) { if (!G.Chance(S.crit)) return null; d *= S.critMul; return critSrc; }
        /// One-shot ring of damage = mul x attack, on-hit effects included (swap burst, actives). bolt = a lightning zap from above.
        public static void Blast(Vector2 p, float r, float mul, Color col, bool bolt = false)
        {
            Pulse(p, r, Power * mul, col);
            if (bolt) Bolt(p);
        }
        /// Drops every beam, zone and delayed hit (room change, relic swap).
        public static void ClearFx() { CancelRelicWindup(); wallPushes.Clear(); beams.Clear(); zones.Clear(); slashes.Clear(); zaps.Clear(); pops.Clear(); later.Clear(); burnDps.Clear(); burnN.Clear(); burnBase.Clear(); dashHit.Clear(); slowed.Clear(); slowT = smokeT = 0; charge = hang = 0; trails.Clear(); track.Clear(); }

        /// Called by Player every tick. origin = hand position, dir = unit aim. held = fire button down, released = it was let go this tick.
        public static void Fire(Vector2 origin, Vector2 dir, bool held, bool released)
        {
            org = origin; if (dir.sqrMagnitude > .01f) aim = dir.normalized;
            if (Rid == "maul")
            {
                if (G.P.dead) return;
                if (maulWindup > 0)
                {
                    maulFacing = Facing(aim);
                    maulWindup -= G.DT;
                    if (G.P.dashing) maulWindup = Mathf.Max(maulWindup, .001f); // fully charged: wait for the dash to end
                    if (maulWindup <= 0)
                    {
                        Attack(aim);
                        cd = .67f;
                    }
                }
                else if (held && cd <= 0 && !G.P.dashing)
                {
                    maulFacing = Facing(aim);
                    maulWindup = maulT0 = .20f / Mathf.Max(.5f, S.atkSpd * Player.Haste) / (1 + Items.Tv("hanged", .4f, .7f)); // hanged man: a faster wind-up
                }
                return;
            }
            if (Rid == "daggers" && G.P.dashing) return;
            if (Rid == "trumpet") // hold to charge, release to blast
            {
                if (held && !released) charge = Mathf.Min(1.5f, charge + G.DT * (RM("trumpet_a") ? 1.4f : 1) * (1 + Items.Tv("hanged", .4f, .7f))); // hanged man: a faster charge
                else if (charge > 0) { if (trumpetCd <= 0) { Attack(aim); trumpetCd = Cd; } charge = 0; }
                return;
            }
            if (Tc("hanged") > 0) // hanged man: hold while ready to charge, let go to fire; a full charge hits harder and bigger
            {
                if (held && !released && hang < 1) { if (cd <= 0) hang += G.DT; return; } // shortcut: a 1 s hold fires by itself, so a held button (QA soak bot) still attacks
                if (hang <= 0) return;
                bool rv = Items.Rev("hanged") > 0;
                if (hang >= (rv ? .4f : .6f)) { boost = rv ? 3 : 2.5f; grow = 1.5f; Fx.Flash(org, 34, Color.white.A(.8f), .12f); }
                hang = 0;
            }
            else if (!held || cd > 0) return;
            Attack(aim);
            cd = Rid == "daggers" ? (daggerStep == 0 ? .60f : .30f) : Cd;
        }

        // ---------- one attack ----------
        static void Attack(Vector2 dir)
        {
            if (UsesDeliberateTiming) Player.ShowAttackPose();
            float a = Mathf.Atan2(dir.y, dir.x);
            atkNow = boost; sizeNow = grow; boost = grow = 1; fanSide = -fanSide;
            if (Tc("temperance") > 0 && ++tempN % 3 == 0) { atkNow *= Items.Rev("temperance") > 0 ? 2.5f : 1.8f; sizeNow *= 1.3f; Fx.Flash(org, 30, GOLD.A(.8f), .12f); } // temperance: every 3rd attack
            bool air = Tc("chariot") > 0 && !G.P.b.ground; // chariot: an attack from the air
            if (air) atkNow *= 1 + Items.Tv("chariot", 0, .3f);
            reachMul = air && Items.RK == "melee" ? 1.4f : 1;
            if (Items.RK == "melee" && justN > 0) { atkNow *= 1 + .1f * justN; justN = 0; } // justice: shots cut before this swing
            if (Items.HasHell("die13") && ++omenN % 13 == 0) { atkNow *= 4; Fx.Num(G.P.b.C + Vector2.up * 18, "XIII", GOLD); }
            if (Items.HasHell("chalice") && G.P.hp * 2 <= G.P.maxHp) atkNow *= 1.45f;
            if (Items.HasHell("cloak") && G.time - dashAt < 1) atkNow *= 1.35f;
            if (Rid == "lance" && lanceStack > 0) { atkNow *= 1 + .2f * lanceStack; lanceStack = 0; }
            var st = S; float s0 = st.size; st.size *= sizeNow; // this attack only (a rebuild mid-attack makes a fresh Stats)
            Volley(a); AfterFire(a, air);
            st.size = s0; atkNow = sizeNow = reachMul = 1;
        }
        // judgement: fire backwards too (a reversed one adds both sides)
        static IEnumerable<float> Dirs(float a) { yield return a; if (S.rear >= 1) yield return a + Mathf.PI; if (S.rear >= 2) { yield return a + Mathf.PI / 2; yield return a - Mathf.PI / 2; } }
        static Shot PShot(Vector2 p, float a, float speed, float dmg, string sheet = null)
        {
            bool crit = G.Chance(S.crit);
            return Shots.Add(new Shot
            {
                p = p, v = V.Dir(a) * speed, dmg = dmg * (crit ? S.critMul : 1), crit = crit, life = Reach / speed, pierce = S.pierce, bounce = S.bounce, homing = 340 * S.homing,
                r = 3 * S.size, scale = S.size, knock = Knock, sheet = sheet ?? Items.Relic(Rid).sheet, col = Items.Col(Rid), onHit = (s, e) => OnHitFx(e, s.dmg, s.v, s, 1),
                tail = crit ? 8 : 5, tailCol = crit ? GOLD : Items.Col(Rid), // a light streak; crits drag a longer gold one
                onDie = Items.RK == "shot" && Tc("tower") > 0 ? TowerDie : null,
            });
        }
        // small tarot shards (split, empress, light bounce): no pierce, no bounce, never split again
        static Shot Mini(Vector2 p, float a, float dmg, float size, float life, Enemy skip = null)
        {
            var m = PShot(p, a, Sp * .8f, dmg); m.tag = "mini"; m.scale = S.size * size; m.r = 3 * S.size * size; m.pierce = m.bounce = 0; m.life = life; m.tail = 3; m.onDie = null;
            if (skip != null) m.seen.Add(skip); return m;
        }
        static void Volley(float a)
        {
            var rd = Items.Relic(Rid); var col = Items.Col(Rid); float d = Atk * rd.dm * (Ranged ? RANGED_DAMAGE : 1), sp = Sp; int k = 1 + S.extra, n = k + S.spread;
            if (Ranged && Rid != "cherub") Muzzle(a, col);
            switch (Rid)
            {
                case "daggers":
                    if (daggerTimeout <= 0) daggerStep = 0;
                    int step = ++daggerStep;
                    if (step == 3) daggerStep = 0;
                    daggerTimeout = .78f;
                    if (step == 1)
                    {
                        lungeSpeed = Mathf.Cos(a) * 225;
                        lungeTime = .055f;
                    }
                    RelicStrike(a, d * (step == 3 ? 1.20f : .70f), step == 3 ? 43 : 32, false, twin: step == 3);
                    break;
                case "maul":
                    RelicStrike(a, d * 1.65f, 52, true);
                    break;
                case "feather": // five light feathers in a fan
                    n += 4 + (RM("feather_a") ? 2 : 0);
                    // twist, point blank: a feather hits 1.35x at the hand and fades to 0.8x at the end of its flight (about even at mid range)
                    Spread(a, n, .16f, an => { var s = PShot(org, an, sp * .95f, d); if (RM("feather_b")) s.onDie += FeatherLand; float d0 = s.dmg, sc0 = s.scale; s.onTick = x => { float f = Mathf.Lerp(1.35f, .8f, x.age / x.life); x.dmg = d0 * f; x.scale = sc0 * (.7f + .3f * f); }; });
                    break;
                case "lance": // slow, heavy, pierces everything
                    Spread(a, n, .12f, an => { var s = PShot(org, an, sp * .75f, d); s.pierce = 99; s.scale = S.size * 1.3f; s.r = 4 * S.size; s.knock += 60; s.life = Reach * 1.2f / (sp * .75f); if (RM("lance_a")) s.onDie += LanceWall; s.tail = 6; var hit = s.onHit; s.onHit = (x, e) => { hit(x, e); Cam.Kick(x.v.normalized * 3); Fx.Burst(e.C, GOLD, 4, 90, .2f, 1, 0); }; });
                    break;
                case "harp": // rings that bounce off tiles, grow and hit again every .3 s
                    Spread(a, n, .2f, an => { var s = PShot(org, an, sp * .7f, d); s.pierce = 99; s.bounce = 2 + S.bounce + (RM("harp_a") ? 2 : 0); s.rot = false; s.life = Reach * 1.6f / (sp * .7f); s.onTick = RingTick; s.tail = 0; });
                    break;
                case "cherub": // each orbiting eye shoots the nearest enemy it can see
                    for (int j = 0; j < EyeN; j++)
                    {
                        var ep = EyePos(j); var t = Shots.Nearest(ep, Reach, e => Phys.Sight(ep, e.C)); float ea = t != null ? Mathf.Atan2(t.C.y - ep.y, t.C.x - ep.x) : a;
                        Spread(ea, n, .12f, an => { var s = PShot(ep, an, sp, d); s.scale *= .8f; s.r *= .8f; });
                        Fx.Spark(ep, V.Dir(ea) * 90, Color.white, .1f, 2); eyeFlash = .12f;
                    }
                    break;
                case "halo":
                case "trumpet":
                    {
                        float mul = 1, w = RM("halo_a") ? 1.4f : 1;
                        if (Rid == "trumpet") { float c = Mathf.Clamp01(charge / 1.5f); mul = 1 + 2 * c; w = 1.6f + c; if (c >= 1 && RM("trumpet_b")) stunNext = 1; Cam.Shake(1 + 2 * c); }
                        if (Tc("hermit") > 0) a = AutoAim(a, 15 * Items.Tv("hermit", 1, 2));
                        Spread(a, n, .14f, an => Laser(an, Reach * 1.15f, d * mul, col, w, S.bounce, Tc("world") > 0));
                        stunNext = 0; break;
                    }
                case "censer": // burning zones on the first floor under the aim point
                    {
                        float reach = Mathf.Min(115, Reach * .55f); var tg = Targets(reach * 1.6f);
                        for (int i = 0; i < n; i++)
                        {
                            var dv = V.Dir(Fan(a, i, n, .5f)); var p = i < tg.Count ? tg[i].C : org + dv * Mathf.Max(0, Mathf.Min(reach, Phys.Ray(org, dv, reach) - 4));
                            AddZone(Floor(p), 31 * S.size * (i >= k ? .7f : 1), 2.4f, d);
                        }
                        if (S.rear > 0) AddZone(Floor(org), 31 * S.size * .6f, 2.4f, d);
                        break;
                    }
                case "bell": // pulses around the player
                    {
                        float r = 57 * Arm * S.size * (1 + .25f * Items.Num("judgement")); int reps = k + (RM("bell_a") ? 1 : 0);
                        BellPulse(G.P.b.C, r, d);
                        for (int i = 1; i < reps; i++) later.Add((.25f * i, () => BellPulse(G.P.b.C, r, d)));
                        for (int i = 0; i < S.spread; i++) // emperor: small pulses at the aim point (hermit: on an enemy)
                        {
                            var t = Tc("hermit") > 0 ? Shots.Nearest(org, 156) : null;
                            BellPulse(t != null ? t.C : org + V.Dir(Fan(a, i, S.spread, .6f)) * 72, r * .7f, d);
                        }
                        break;
                    }
                case "water": // bottles that arc with gravity and burst
                    {
                        n += RM("water_b") ? 2 : 0; var tg = Targets(Reach * .8f);
                        for (int i = 0; i < n; i++) Bottle(i < tg.Count ? (tg[i].C - org) / .5f + Vector2.up * 130 : V.Dir(Fan(a, i, n, .25f)) * 210 * S.shotSpd + Vector2.up * 50, d);
                        if (S.rear > 0) Bottle(new Vector2(0, 60), d);
                        break;
                    }
                case "sword":
                case "shield":
                    {
                        if (Tc("hermit") > 0) a = AutoAim(a, 45 * Items.Tv("hermit", 1, 2));
                        Swing(a, d, false);
                        for (int i = 1; i < k; i++) { float aa = a; later.Add((.14f * i, () => Swing(aa, d, true))); } // star: more swings
                        break;
                    }
                default: // light: a volley of white orbs; every 4th is a full moon (twist: no extra damage, it is bigger and cuts through two more)
                    bool moon = ++lightN % 4 == 0; int li = 0;
                    Spread(a, n, .17f, an => { var s = PShot(org + V.Dir(an) * 6, an, sp, d); if (moon && li++ == 0) { s.scale *= 1.6f; s.r *= 1.4f; s.pierce += 2; s.tail = 8; s.tailCol = GOLD; } });
                    if (moon) { Fx.Flash(org, 40, GOLD.A(.9f), .15f); Fx.Burst(org + aim * 6, GOLD, 6, 110, .2f, 1, 0); }
                    break;
            }
        }
        // after every attack: chariot's air attack, lightning rod, moon shadow shots, devil shots
        static void AfterFire(float a, bool air)
        {
            if (air) // chariot: one more attack slanting down (melee: the wider air swing is in reachMul)
            {
                float da = Mathf.Cos(a) >= 0 ? -Mathf.PI / 4 : -3 * Mathf.PI / 4, d = Atk * Items.Relic(Rid).dm * (Ranged ? RANGED_DAMAGE : 1);
                switch (Items.RK)
                {
                    case "shot": PShot(org, da, Sp, d); break;
                    case "laser": Laser(-Mathf.PI / 2, Reach * .35f, d, Items.Col(Rid), .8f, 0, false); break;
                    case "zone": SmallZone(Floor(org), 31 * S.size * .6f, 1.6f, Rid == "censer" ? d : d * .2f); break; // censer d is per tick already; burst relics tick a fifth
                }
            }
            if (Items.HasHell("rod") && ++rodN % 5 == 0) // lightning rod: every 5th attack a bolt on the nearest enemy
            { var t = Shots.Nearest(org, Reach); if (t != null) { Pulse(t.C, 30, Power * 1.5f * S.zapMul, CYAN); Bolt(t.C); } }
            for (int i = 0, mn = (int)Tc("moon"); i < mn; i++) // a reversed copy always fires
                if (i < Items.Rev("moon") || G.Chance(.5f)) { var s = PShot(org, a + G.Range(-.6f, .6f), Sp * .8f, Atk * .5f, "shot_shadow"); s.homing = 680; s.scale = S.size * .7f; s.col = Color.white; }
            if (Tc("devil") > 0) // devil: a red homing shot per curse carried
                for (int i = 0; i < Items.curses.Count; i++) { var s = PShot(org, a + G.Range(-.8f, .8f), Sp * .8f, Atk * Items.Tv("devil", .4f, .7f), "shot_light"); s.homing = 680; s.scale = S.size * .7f; s.col = s.tailCol = DEVIL; }
        }

        static int Facing(Vector2 direction) => Mathf.Abs(direction.x) > .05f ? (direction.x > 0 ? 1 : -1) : G.P.face;

        static void RelicStrike(float angle, float damage, float reach, bool heavy, bool twin = false)
        {
            var direction = V.Dir(angle); // the strike follows the cursor; only the maul push stays horizontal
            int face = Facing(direction);
            Vector2 center = G.PC;
            reach *= Mathf.Sqrt(S.size) * Arm * reachMul;
            float height = heavy ? 34 : 25;
            Trail(center, center + direction * reach, height / 2); WallCut(center, reach, angle, .25f);
            if (Tc("justice") > 0) // justice: the blade cuts the shots in front
            { int k = Shots.Erase(o => (o.p - center).magnitude < reach + o.r && Vector2.Dot(o.p - center, direction) > -4, GOLD); justN = Mathf.Min(5, justN + k); Erased(k, center); }
            float heading = angle;
            slashes.Add(new Slash { p = center, a = heading + (twin ? .34f * face : 0),
                r = reach, h = heavy ? 1f : .56f, col = Items.Col(Rid) });
            if (twin)
                slashes.Add(new Slash { p = center + Vector2.down * 3, a = heading - .34f * face,
                    r = reach * .92f, h = .50f, col = Color.white });
            bool hit = false;
            G.Each(enemy =>
            {
                if (!Melee.BladeHits(center, direction, 0, reach, height / 2, enemy.R) || !Phys.Sight(center, enemy.C) || damage <= 0) return;
                hit = true;
                float amount = damage;
                var source = Crit(ref amount);
                enemy.Hurt(amount, direction, source, heavy ? 0 : 16);
                OnHitFx(enemy, amount, direction, null, 1, source != null);
                if (heavy && enemy.Knockable && !enemy.dead)
                {
                    wallPushes.RemoveAll(push => push.enemy == enemy);
                    enemy.b.v.x = 300 * face;
                    enemy.Stun(.21f);
                    wallPushes.Add((enemy, face, .20f, damage * .70f));
                }
            });
            if (hit) Cam.Kick(direction * (heavy || twin ? 6 : 4)); // contract: 4 px melee hit, 6 px finisher
            if (heavy && G.P.b.ground) // the maul head lands: dust kicks up along the floor in front
                for (int i = 0; i < 6; i++) Fx.Spark(G.P.b.p + new Vector2(face * G.Range(8, 30), 2), new Vector2(face * G.Range(20, 90), G.Range(30, 90)), DUST, .35f, 2, 300);
        }

        static void TickWallPushes()
        {
            for (int i = wallPushes.Count - 1; i >= 0; i--)
            {
                var push = wallPushes[i];
                if (push.enemy.dead || push.time <= 0)
                {
                    wallPushes.RemoveAt(i);
                    continue;
                }
                if (push.dir > 0 ? push.enemy.b.wallR : push.enemy.b.wallL)
                {
                    wallPushes.RemoveAt(i);
                    push.enemy.Hurt(push.damage, Vector2.right * push.dir);
                    Fx.Burst(push.enemy.C, Pal.Gold, 12, 90);
                    Ring(push.enemy.C, 30, Pal.Gold); Cam.Kick(Vector2.right * push.dir * 4); // the wall slam is its own little payoff
                    continue;
                }
                push.time -= G.DT;
                wallPushes[i] = push;
            }
        }

        // ---------- shared hit (every relic) ----------
        /// A direct hit that is not a Shot. pk: proc scale (1 swing or beam, .25 zone tick, 0 = no on-hit effects).
        static void HitP(Enemy e, float d, Vector2 dir, float pk = 1)
        {
            if (e.dead) return;
            var src = Crit(ref d);
            e.Hurt(d, dir, src, pk >= 1 ? Knock : 0);
            if (pk > 0) OnHitFx(e, d, dir, null, pk, src != null);
        }
        static void OnHitFx(Enemy e, float d, Vector2 dir, Shot b, float pk, bool crit = false)
        {
            int wf = -1, wf2 = -1; // wheel: split / mark / knock / small burst, one per hit (reversed: two different ones)
            if (Tc("wheel") > 0 && G.Chance(pk)) { wf = G.rng.Next(4); if (Items.Rev("wheel") > 0) wf2 = (wf + 1 + G.rng.Next(3)) % 4; }
            bool W(int k) => wf == k || wf2 == k;
            if (d <= 0) return;
            crit |= b != null && b.crit;
            bool mini = b != null && b.tag as string == "mini"; float a = Mathf.Atan2(dir.y, dir.x);
            // per-target items: one extra hit for the bonus share (Core owns the damage of the hit itself)
            float more = 0;
            if (e.burn > 0 && Items.HasHell("brand")) more += .25f;
            if (e.hp < e.maxHp * .3f && Items.HasHell("bonesaw")) more += .3f;
            if (e.elite) more += .2f * Items.Count("trophy");
            if (e.boss && Items.HasHell("headhunter")) more += .25f;
            if ((e.elite || e.boss) && Items.Set("사냥", 3)) more += .15f;
            if (pk >= 1 && !firstHit && Items.HasHell("firstblood")) { firstHit = true; more += 2; Fx.Num(e.C + Vector2.up * 20, "첫 피", BURN); }
            if (more > 0 && !e.dead) e.Hurt(d * more, Vector2.zero);
            float ch = S.chain;
            if (Items.HasHell("trident") || (crit && Items.HasHell("overload"))) ch = 1;
            if (ch > 0 && G.Chance(ch * pk)) Chain(e, d * .6f, S.hops); // chain lightning to other enemies
            if (S.wireProc > 0 && G.Chance(S.wireProc * pk)) Chain(e, Power * .5f, 2);
            if (crit && Items.Count("staticfur") > 0 && !e.dead) { e.Hurt(Power * .2f * Items.Count("staticfur") * S.zapMul, Vector2.zero); Fx.Burst(e.C, CYAN, 4, 60); }
            if (!mini && pk >= 1 && ((S.split && b != null && Items.RK == "shot") || W(0)))
                for (int i = -1; i <= 1; i++) Mini(e.C, a + i * .7f + G.Range(-.15f, .15f), d * .4f * Mathf.Max(1, Items.Tv("world", 1, 2)), .55f, .45f, e);
            if (!mini && b != null && Rid == "light" && RM("light_b") && G.Chance(.2f)) // small light bounces to another enemy
            {
                var o = Other(e, 130);
                if (o != null) Mini(e.C, Mathf.Atan2(o.C.y - e.C.y, o.C.x - e.C.x), d * .5f, .6f, .6f, e);
            }
            if (Tc("priestess") > 0) e.mark = Mathf.Max(e.mark, Items.Tv("priestess", 3, 6)); // Core fixes the mark bonus at +20%
            if (W(1)) e.mark = Mathf.Max(e.mark, 3);
            if (e.dead) return;
            if (W(2) && e.Knockable) e.Push(dir.normalized * 160);
            if (W(3)) Pulse(e.C, 24 * S.size, d * .5f, GOLD, pk: 0); // no on-hit effects: a burst never rolls the wheel again
            if (e.dead) return;
            if (pk >= 1 && Tc("strength") > 0 && e.Knockable && Mathf.Abs(dir.x) > .01f && G.room.Solid(e.C + new Vector2(Mathf.Sign(dir.x) * (e.b.w / 2 + 8), 0)))
            { e.Hurt(d * Items.Tv("strength", 1, 2), Vector2.zero); if (e.dead) return; if (Items.Rev("strength") > 0) e.Stun(.5f); } // strength: slammed into a wall
            float burn = S.burn + (Items.HasHell("heart") && G.P.hp <= 2 ? .2f : 0);
            if (burn > 0) Burn(e, Power * burn);
            if (S.burnProc > 0 && G.Chance(S.burnProc * pk)) Burn(e, Power * .2f, 2);
            float stun = stunNext;
            if (Rid == "harp" && RM("harp_b")) stun = Mathf.Max(stun, .3f);
            if (stun > 0) e.Stun(stun);
            if (Items.HasHell("axe") && !e.boss && !e.elite && e.hp <= e.maxHp * .1f) { e.Hurt(e.hp + 1, Vector2.zero); Fx.Num(e.C + Vector2.up * 20, "처형", GOLD); }
        }
        /// Chain lightning: d x the lightning factor jumps up to `hops` times, never to the same enemy twice (stormcrown stuns each one).
        static void Chain(Enemy from, float d, int hops)
        {
            d *= S.zapMul; var seen = new List<Enemy> { from }; var at = from;
            for (int i = 0; i < hops; i++)
            {
                var o = Shots.Nearest(at.C, 100, x => !seen.Contains(x)); if (o == null) break;
                zaps.Add(new Zap { a = at.C, b = o.C }); seen.Add(o); o.Hurt(d, Vector2.zero);
                if (Items.HasHell("stormcrown")) o.Stun(.4f);
                at = o;
            }
        }
        /// Enemy shots erased by the player (blades, pulses, eyes, smoke, buckle, actives): parry glove fires light back, up to 4 a time.
        public static void Erased(int n, Vector2 at)
        {
            if (n <= 0 || !(Items.HasHell("parry") || Items.Rev("justice") > 0)) return; // parry glove, reversed justice
            for (int i = 0; i < Mathf.Min(4, n); i++)
            {
                var t = Shots.Nearest(at, Reach * 1.5f); float an = t != null ? Mathf.Atan2(t.C.y - at.y, t.C.x - at.x) : Mathf.Atan2(aim.y, aim.x);
                var s = PShot(at, an + G.Range(-.15f, .15f), Sp, Power * .5f, "shot_light"); s.homing = 400; s.scale = S.size * .7f; track[s] = (s.p, s.bounce, true); // already cut: no justice cascade
            }
        }
        /// Player.Hurt asks first: a feather shield, the room's ward or the gold armour can take the hit instead (true = taken).
        public static bool Absorb()
        {
            var c = G.P.b.C;
            if (guard && Items.HasHell("featherguard")) { guard = false; guardT = 4; Blast(c, 70, 3, GOLD); Fx.Num(c + Vector2.up * 18, "깃털 방패", GOLD); }
            else if (!wardUsed && Items.HasHell("ward")) { wardUsed = true; Fx.Burst(c, GOLD, 12, 90); Fx.Num(c + Vector2.up * 18, "수호 부적", GOLD); }
            else if (!goldUsed && Items.HasHell("goldarmor") && G.P.blood >= 15) { goldUsed = true; G.P.blood -= 15; Fx.Burst(c, GOLD, 12, 90); Fx.Num(c + Vector2.up * 18, "골드 -15", GOLD); }
            else return false;
            Player.Inv(.6f); Cam.Shake(2); return true;
        }
        // hermit on laser / melee: nudge the aim onto the nearest enemy inside the cone
        static float AutoAim(float a, float deg)
        {
            float best = deg, r = a;
            G.Each(e => { float ea = Mathf.Atan2(e.C.y - org.y, e.C.x - org.x), df = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, ea * Mathf.Rad2Deg)); if (df < best) { best = df; r = ea; } });
            return r;
        }
        // hermit on zones: the nearest enemies, closest first (empty without hermit)
        static List<Enemy> Targets(float max) => Tc("hermit") > 0 ? G.Near(org, max) : new List<Enemy>();

        // ---------- hooks ----------
        static void OnKill(Enemy e)
        {
            if (Tc("empress") > 0 && G.Chance(Items.Tv("empress", .25f, .45f))) // empress: a burst of light; reversed, a second one follows to a neighbour
            {
                Pulse(e.C, 40, Power, GOLD, pk: 0);
                if (Items.Rev("empress") > 0) { var o = Other(e, 90); var p2 = o != null ? o.C : e.C; After(.15f, () => Pulse(p2, 40, Power, GOLD, pk: 0)); }
            }
            if (e.mark > 0 && Tc("priestess") > 0) // priestess: the mark moves on to the nearest enemy (reversed: two)
                foreach (var o in G.Near(e.C, 160).Where(x => x != e && x.mark <= 0).Take(Items.Rev("priestess") > 0 ? 2 : 1))
                { o.mark = Items.Tv("priestess", 3, 6); Link(e.C, o.C); Ring(o.C, Rad(o) + 6, GOLD, .3f); }
            if (Items.RK != "shot" && Tc("death") > 0) Reap(e); // death on lasers, zones and blades (shots pierce instead)
            if (Items.HasHell("vamp") && G.Chance(.03f)) Soul("영혼 반 칸");
            if (e.burn > 0 && Items.HasHell("ash")) Pulse(e.C, 36, Power * .6f, BURN);
            if (e.burn > 0 && Items.Set("불꽃", 5) && burnBase.TryGetValue(e, out var fb)) // the fire set: the flames jump to two neighbours
                foreach (var o in G.Near(e.C, 80).Where(x => x != e).Take(2)) { Burn(o, fb); zaps.Add(new Zap { a = e.C, b = o.C }); }
            if (e.elite && Items.HasHell("bounty")) { Props.DropBlood(e.C, 15); Soul("현상금 · 영혼 반 칸"); }
            if (e.boss && Items.Set("피", 5)) { Player.Heal(G.P.maxHp); Hud.Toast("피 세트 · 영혼이 가득 찼다"); }
            if (Items.HasHell("shadowlord")) Player.ResetDash();
            if (Items.HasHell("devourer") && ++Items.devourK % 20 == 0 && Items.devourN < 6)
            { Items.devourN++; Items.Rebuild(); Player.Heal(1); Hud.Toast("영혼 포식 · 최대 영혼 +반 칸"); }
            if (Rid == "lance" && RM("lance_b")) lanceStack = Mathf.Min(5, lanceStack + 1);
            if (Items.HasCurse("grudge")) // the fallen burst, and half of them leave a shot behind
            {
                Pulse(e.C, 42, Power, GOLD);
                if (G.Chance(.5f * Items.CurseCost)) Enemies.Bullet(e.C, (G.P.b.C - e.C).normalized * 85);
            }
            burnDps.Remove(e); burnN.Remove(e); burnBase.Remove(e);
        }
        static void OnHurt() // thorns, low-soul items
        {
            Items.martyrN++; roomHurt = true; Items.ledgerN /= 2; Items.Rebuild();
            var at = G.P.b.C;
            if (Items.HasHell("buckle")) Erased(Shots.Erase(s => (s.p - at).magnitude < 60, GOLD), at);
            if (Items.HasHell("scales")) { slowT = 2; SlowShots(); }
            if (Items.Set("철벽", 5)) Blast(at, 70, 2, GOLD);
            if (!Items.HasHell("thorns")) return;
            var c = G.P.b.C; zones.Add(new Zone { p = c, r = 78, t = .35f, t0 = .35f, pulse = true, col = GOLD });
            G.Each(e => { if ((e.C - c).magnitude <= 78) e.Hurt(Power * 1.5f, e.C - c, null, 80); });
        }
        static void OnDashEnd()
        {
            dashAt = G.time; if (G.modal != null || G.P.dead) return;
            if (Items.HasHell("shadowlord")) Attack(G.P.aim); // shadowlord: auto attack at the end of a dash
            var c = G.P.b.C;
            if (Items.HasHell("wick")) zones.Add(new Zone { p = G.P.b.p, r = 22, t = 1.5f, t0 = 1.5f, d = Power * .1f, col = BURN }); // 40% a second, a tick every .25 s
            if (Items.HasHell("staticcloak"))
                foreach (var o in G.Near(c, 120).Take(3)) { zaps.Add(new Zap { a = c, b = o.C }); o.Hurt(Power * .8f * S.zapMul, o.C - c); }
        }
        static void OnRoomClear()
        {
            if (G.room == null || G.room.type is not (RoomType.Fight or RoomType.Boss)) return;
            if (G.Chance(.1f * Items.Count("bloodbag"))) Soul("피주머니 · 영혼 반 칸");
            if (!roomHurt && Items.HasHell("ledger") && Items.ledgerN < 5) { Items.ledgerN++; Items.Rebuild(); Hud.Toast($"학살자의 장부 · 공격력 +{8 * Items.ledgerN}%"); }
        }
        /// Scales: every live enemy shot not slowed yet flies at 40%.
        static void SlowShots() { foreach (var s in Shots.all) if (!s.friendly && !s.dead && slowed.Add(s)) s.v *= .4f; }

        // ---------- fire styles ----------
        static int EyeN => 2 + (RM("cherub_a") ? 1 : 0);
        static Vector2 EyePos(int j) { float an = G.time * 2.2f + j * Mathf.PI * 2 / EyeN; return G.P.b.C + new Vector2(Mathf.Cos(an) * 26, Mathf.Sin(an) * 18 + 4); }
        static void RingTick(Shot s)
        {
            float g = 1 + 1.5f * s.age / s.life; s.scale = S.size * g; s.r = 4 * S.size * g;
            if (Mathf.FloorToInt(s.age / .3f) != Mathf.FloorToInt((s.age - G.DT) / .3f)) s.seen.Clear();
            if (G.Chance(.2f)) Fx.Spark(s.p + V.Dir(G.Range(0, TAU)) * s.r * s.scale, new Vector2(G.Range(-15, 15), G.Range(15, 35)), s.col, .35f, 1); // the ring hums: motes shed from its edge
        }
        static void FeatherLand(Shot s) { if (zones.Count < 40) zones.Add(new Zone { p = s.p, r = 10 * S.size, t = .5f, t0 = .5f, d = s.dmg * .4f, col = Items.Col("feather") }); }
        static void LanceWall(Shot s) { if (!G.room.Solid(s.p)) return; var p = s.p - s.v.normalized * 4; float d = s.dmg; later.Add((1f, () => Pulse(p, 42 * S.size, d, Items.Col("lance")))); }
        // dmg 0: the bottle itself never hurts, its burst does
        static void Bottle(Vector2 v, float d) => Shots.Add(new Shot { p = org, v = v, dmg = 0, grav = 520, life = 2, r = 4, scale = S.size, sheet = "shot_water", col = Color.white, tag = d, onDie = BottleBurst, tail = 6, tailCol = WATER });
        static void BottleBurst(Shot s)
        {
            float d = (float)s.tag; Pulse(s.p, 36 * S.size, d, WATER, Tc("world") > 0).own = true;
            if (Tc("justice") > 0) Erased(Shots.Erase(o => (o.p - s.p).magnitude < 36 * S.size + o.r, GOLD), s.p);
            Fx.Burst(s.p, WATER, 10, 120, .45f, 2, 420); Fx.Burst(s.p, Color.white, 4, 70, .25f, 1, 300); // glass and splash
            if (RM("water_a")) zones.Add(new Zone { p = Floor(s.p), r = 29 * S.size, t = 2, t0 = 2, d = d * .2f, col = WATER });
        }
        /// The top of the first floor under a point (steps up first if the point is inside a wall).
        static Vector2 Floor(Vector2 p)
        {
            for (int i = 0; i < 16 && G.room.Solid(p); i++) p.y += 4;
            float y = p.y - Phys.Ray(p, Vector2.down, 400);
            return new Vector2(p.x, Mathf.Floor(y / Room.T) * Room.T + Room.T);
        }
        static void AddZone(Vector2 p, float r, float t, float d, bool child = false)
        {
            zones.Add(new Zone { p = p, r = r, t = t, t0 = t, d = d, col = Items.Col(Rid), drift = Tc("lovers") > 0, split = !child && Tc("world") > 0, own = !child });
            Ring(p + Vector2.up * 2, r * .8f, Items.Col(Rid), .2f); for (int i = 0; i < 5; i++) Fx.Spark(p + new Vector2(G.Range(-r, r) * .6f, 2), new Vector2(G.Range(-30, 30), G.Range(40, 90)), Items.Col(Rid), .4f, 2, 120); // ignition puff
            int over = zones.Count(z => !z.pulse) - (6 + (RM("censer_a") ? 3 : 0)); // never more than 6 (9) zones
            for (int i = 0; i < zones.Count && over > 0; i++) if (!zones[i].pulse) { zones.RemoveAt(i--); over--; }
        }
        /// A short extra zone (chariot, death): outside AddZone's cap so it never pushes the relic's own zones out.
        static void SmallZone(Vector2 p, float r, float t, float d) { if (zones.Count < 40) zones.Add(new Zone { p = p, r = r, t = t, t0 = t, d = d, col = Items.Col(Rid), drift = Tc("lovers") > 0 }); }
        // one-shot ring of damage (bell, holy water burst, tower bolt, lance blast)
        static Zone Pulse(Vector2 p, float r, float d, Color col, bool split = false, float pk = 1)
        {
            var z = new Zone { p = p, r = r, t = .35f, t0 = .35f, d = d, pulse = true, col = col, split = split }; zones.Add(z);
            pops.Add(new Pop { p = p, sheet = "fx_boom", scale = r / 16 });
            G.EachIn(p, r, e => HitP(e, d, e.C - p, pk));
            return z;
        }
        static void BellPulse(Vector2 p, float r, float d)
        {
            // twist, resonance: each pulse that catches an enemy widens the next (0.9x up to 1.2x); a pulse into nothing resets it
            r *= .9f + .1f * bellRes; bool any = false; G.EachIn(p, r, _ => any = true);
            if ((p - G.P.b.C).sqrMagnitude < 1) bellRes = any ? Mathf.Min(3, bellRes + 1) : 0; // only the pulses around the player count, not the emperor's at the aim point
            if (bellRes == 3) Ring(p, r * 1.3f, GOLD, .35f); // full resonance
            Pulse(p, r, d, Color.Lerp(Items.Col("bell"), GOLD, bellRes / 3f), Tc("world") > 0).own = true;
            After(.09f, () => Ring(p, r * 1.15f, Color.white, .25f)); // the bell's echo: a second thin ring just behind the first
            if (RM("bell_b") || Tc("justice") > 0) Erased(Shots.Erase(s => (s.p - p).magnitude < r), p);
        }
        static void Swing(float a, float d, bool echo)
        {
            bool sh = Rid == "shield"; var c = G.P.b.C; var dv = V.Dir(a); var col = sh ? Items.Col("shield") : Color.white;
            float r = (sh ? 42 : 48) * S.size * Arm * reachMul, half = S.rear > 0 ? 180 : (sh ? 55 : 70) + 15 * Items.Num("emperor");
            slashes.Add(new Slash { p = c, a = a, r = r, h = half * Mathf.Deg2Rad, col = col });
            TrailArc(c, r * .85f, a, half * Mathf.Deg2Rad); WallCut(c, r, a, half * Mathf.Deg2Rad);
            bool In(Vector2 p, float rr) => (p - c).magnitude < rr && Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, Mathf.Atan2(p.y - c.y, p.x - c.x) * Mathf.Rad2Deg)) < half;
            bool cut = false;
            G.Each(e =>
            {
                if (!In(e.C, r + Rad(e))) return;
                cut = true; HitP(e, d, dv); if (sh && !e.dead) e.Push(dv * 160); // the shield shoves
            });
            if (cut) Cam.Kick(dv * 4); // contract: 4 px on a melee hit
            bool parried = false; int erased = 0, got = 0;
            for (int i = 0; i < Shots.all.Count; i++)
            {
                var b = Shots.all[i]; if (b.friendly || b.dead || !In(b.p, sh ? r * 1.6f : r)) continue;
                parried = true; got++; Fx.Burst(b.p, col, 4, 50); Fx.Flash(b.p, 28, Color.white.A(.8f), .12f); // a parry should be seen
                if (!sh) { b.dead = true; erased++; continue; } // the sword erases, the shield sends it back at full attack
                b.friendly = true; b.v = (b.p - c).normalized * Sp; b.dmg = d / Items.Relic("shield").dm; b.age = 0; b.life = 1.5f; b.col = col; b.pierce = 0; b.knock = 40;
                b.homing = RM("shield_a") ? 680 : 0; b.seen.Clear(); b.onTick = null; b.onDie = null; b.onHit = (s, e) => OnHitFx(e, s.dmg, s.v, s, 1);
                if (RM("shield_b") && ++blockN % 5 == 0) Soul("영혼 보호막"); // shortcut: there is no separate soul shield here, so it heals half a soul
            }
            if (parried && !sh && RM("sword_b")) Player.Inv(.5f);
            Erased(erased, c);
            if (Tc("justice") > 0) justN = Mathf.Min(5, justN + got); // justice: each shot cut or sent back adds 10% to the next swing
            if (echo) return;
            int lv = S.bounce;
            for (int i = 0; i < lv; i++) Wave(c, Fan(a, i, lv, .2f), d * .5f, 1);
            if (Tc("world") > 0) for (int i = -1; i <= 1; i++) Wave(c, a + i * .35f, d * .4f * Items.Tv("world", 1, 2), 0);
            if (!sh && RM("sword_a") && ++swingN % 3 == 0) Wave(c, a, d, 0);
        }
        /// A flying blade (sword waves, lovers, world, death).
        static Shot Wave(Vector2 c, float an, float dm, int bounce)
        { var s = PShot(c, an, Sp * .9f, dm, "fx_slash"); s.fps = 0; s.scale = S.size * .5f; s.r = 7 * S.size; s.pierce = 2; s.bounce = bounce; s.life = Mathf.Min(Reach, 156) / (Sp * .9f); s.tail = 0; return s; }
        // hitscan to the first solid tile; lovers: reflects, world: three branches at the end
        static void Laser(float a, float len, float d, Color col, float w, int refl, bool branch, Vector2? from = null)
        {
            Vector2 s = from ?? org, end = s; float keep = RM("halo_b") ? .3f : .14f, endA = a;
            for (int seg = 0; seg <= refl && len > 1; seg++)
            {
                var dir = V.Dir(a); float lim = Phys.Ray(s, dir, len); var e2 = s + dir * lim; var back = e2 - dir * 4;
                BeamHit(s, e2, d, w, 1);
                beams.Add(new Beam { a = s, b = e2, col = col, w = w * sizeNow, d = d, t = keep, t0 = keep }); // drawn after this attack's size boost ends
                Trail(s, e2, 5 * S.size * w);
                if (Tc("justice") > 0) Erased(Shots.Erase(o => (V.Closest(s, e2, o.p) - o.p).magnitude < 5 * S.size * w + o.r, GOLD), e2);
                end = back; endA = lim < len ? a + Mathf.PI : a;
                if (lim < len) { Fx.Burst(e2 - dir * 2, col, 5, 90, .22f, 1, 0); Fx.Flash(e2, 30, col.A(.7f), .12f); } // the beam scorches the wall it meets
                if (branch && (seg == refl || lim >= len))
                    for (int i = -1; i <= 1; i++) { var bd = V.Dir(a + i * .5f); var be = back + bd * Phys.Ray(back, bd, 72); BeamHit(back, be, d * .4f * Mathf.Max(1, Items.Tv("world", 1, 2)), w * .6f, 1); beams.Add(new Beam { a = back, b = be, col = col, w = w * .6f * sizeNow, t = .14f, t0 = .14f }); }
                if (lim >= len) break;
                bool fx = G.room.Solid(new Vector2(e2.x, back.y)), fy = G.room.Solid(new Vector2(back.x, e2.y)); // which face did it hit
                if (fx || !fy) dir.x = -dir.x; if (fy || !fx) dir.y = -dir.y;
                a = Mathf.Atan2(dir.y, dir.x); len -= lim; s = back;
                if (Items.Rev("lovers") > 0) d *= 1.15f; // reversed lovers: each reflection hits harder
            }
            Shatter(end, endA); // tower: shards from the beam's end
        }
        static void BeamHit(Vector2 s, Vector2 e2, float d, float w, float pk)
        {
            var dv = e2 - s; float lim = dv.magnitude; if (lim < .01f) return; var dir = dv / lim;
            G.Each(e => { if (Phys.CircleRect(V.Closest(s, e2, e.C), 5 * S.size * w, e.R)) HitP(e, d, dir, pk); });
        }

        // ---------- tick ----------
        public static void Tick()   // cooldowns, lasers, zones, orbiters, burn ticks
        {
            float dt = G.DT;
            lungeTime -= dt;
            daggerTimeout -= dt;
            TickWallPushes();
            for (int i = later.Count - 1; i >= 0; i--) { var q = later[i]; q.t -= dt; if (q.t > 0) { later[i] = q; continue; } later.RemoveAt(i); q.f(); }
            foreach (var b in beams)
            {
                b.t -= dt; if (b.t0 < .3f) continue; // halo_b: the beam stays and sears
                b.tick -= dt; if (b.tick > 0) continue; b.tick = .1f; BeamHit(b.a, b.b, b.d * .25f, b.w, 0);
            }
            beams.RemoveAll(b => b.t <= 0);
            foreach (var s in slashes) s.t -= dt; slashes.RemoveAll(s => s.t <= 0);
            foreach (var z in zaps) z.t -= dt; zaps.RemoveAll(z => z.t <= 0);
            foreach (var p in pops) p.t += dt; pops.RemoveAll(p => p.t > .4f);
            bool onZone = false;
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i]; z.t -= dt;
                if (z.t <= 0)
                {
                    zones.RemoveAt(i);
                    if (z.own) { Shatter(z.p + Vector2.up * 6, Mathf.PI / 2); Trail(z.p, z.p, z.r, true); } // tower shards, hierophant rim
                    if (z.split) for (int j = -1; j <= 1; j++) zones.Add(new Zone { p = Floor(z.p + new Vector2(j * z.r * .8f, 8)), r = Mathf.Max(12, z.r * .45f), t = 1.2f, t0 = 1.2f, d = z.d * (z.pulse ? .25f : .5f) * Mathf.Max(1, Items.Tv("world", 1, 2)), col = z.col }); // world: three small zones
                    continue;
                }
                if (z.pulse) continue;
                if (z.own && Tc("justice") > 0) Erased(Shots.Erase(o => (o.p - z.p).magnitude < z.r + o.r, GOLD), z.p); // justice: no enemy shot crosses the zone
                if ((G.P.b.C - z.p).magnitude < z.r) onZone = true;
                if (G.Chance(.12f)) Fx.Spark(z.p + new Vector2(G.Range(-z.r, z.r), 2), new Vector2(0, G.Range(20, 50)), z.col, .4f, 1); // rising motes
                if (z.drift) { var t = Shots.Nearest(z.p, 240); if (t != null) z.p = Vector2.MoveTowards(z.p, t.b.p, 27 * dt); } // lovers: the zone creeps toward enemies
                z.tick -= dt; if (z.tick > 0) continue; z.tick = .25f;
                G.EachIn(z.p, z.r, e => HitP(e, z.d, e.C - z.p, .25f));
            }
            // burn: damage twice a second so the numbers stay readable
            if ((burnT -= dt) <= 0)
            {
                burnT = .5f; bool hot = Items.HasHell("throne"); // the burning throne: burn ticks can crit
                G.Each(e => { if (e.burn > 0 && burnDps.TryGetValue(e, out var bd)) { float x = bd * .5f; var src = hot ? Crit(ref x) : null; e.Hurt(x, Vector2.zero, src); Fx.Burst(e.C, BURN, 3, 40); } });
            }
            TickItems(dt);
            TickTarot(dt);
            // conditional attack speed: the cooldown runs faster
            float bonus = 0;
            roomT += dt; if (Items.HasHell("hourglass") && roomT < 4) bonus += .5f;
            if (paperT > 0) bonus += .4f;
            if (huntT > 0) bonus += .5f;
            if (onZone && RM("censer_b")) bonus += .2f;
            // Keep a readable floor on the new weapons even with temporary attack-speed bonuses.
            float tempo = UsesDeliberateTiming ? Mathf.Clamp(S.atkSpd * Player.Haste * (1 + bonus), .65f, 1.18f) : 1 + bonus;
            cd -= dt * tempo;
            trumpetCd -= dt * (1 + bonus);
            if (Rid == "cherub") // the eyes fire on their own; cherub_b: they block bullets
            {
                if (cd <= 0 && !G.P.dashing && !G.P.dead && Shots.Nearest(G.P.b.C, Reach) != null) { Attack(aim); cd = Cd; }
                if (RM("cherub_b")) for (int j = 0; j < EyeN; j++) { var p = EyePos(j); Erased(Shots.Erase(s => (s.p - p).magnitude < s.r + 6), p); }
            }
            TickFx(dt);
        }

        // ---------- tarot shapes on the clock ----------
        /// Hierophant trails, the per-shot watch (hierophant, justice, reversed lovers) and the sun.
        static void TickTarot(float dt)
        {
            for (int i = trails.Count - 1; i >= 0; i--) if ((trails[i].t -= dt) <= 0) trails.RemoveAt(i);
            if (trails.Count > 0 && (trailT -= dt) <= 0) // one hit per enemy per tick, however many segments it stands in
            {
                trailT = .2f;
                G.Each(e => { for (int i = 0; i < trails.Count; i++) if (Touches(trails[i], e)) { HitP(e, Power * .3f * .2f, Vector2.zero, 0); break; } });
            }
            bool hiero = Tc("hierophant") > 0 && Items.RK == "shot", just = Tc("justice") > 0, lov = Items.Rev("lovers") > 0;
            if (hiero || just || lov)
                for (int i = 0; i < Shots.all.Count; i++) // by index: erasing can add shots
                {
                    var s = Shots.all[i]; if (!s.friendly || s.dead || s.tag as string == "mini") continue;
                    if (!track.TryGetValue(s, out var k)) k = (s.p, s.bounce, false);
                    if (lov && s.bounce < k.bounce) s.dmg *= 1.15f; // reversed lovers: each bounce hits harder
                    if (hiero && (s.p - k.p).sqrMagnitude >= 64) { Trail(k.p, s.p, s.r); k.p = s.p; }
                    if (just && !k.cut) // justice: each shot cuts one enemy shot
                    {
                        int one = 1;
                        int n = Shots.Erase(o => one > 0 && (o.p - s.p).magnitude < o.r + s.r + 2 && one-- > 0, GOLD);
                        if (n > 0) { k.cut = true; Erased(n, s.p); }
                    }
                    track[s] = (k.p, s.bounce, k.cut);
                }
            if (track.Count > 0) foreach (var x in track.Keys.Where(x => x.dead).ToList()) track.Remove(x);
            if (Tc("sun") > 0 && !G.P.dead && (sunT -= dt) <= 0) // sun: a beam from overhead at the nearest enemy in sight
            {
                var sp = SunPos; var t = Shots.Nearest(sp, Reach, e => Phys.Sight(sp, e.C));
                if (t != null) { sunT = 1 / Items.Tv("sun", 1, 1 / .6f); beams.Add(new Beam { a = sp, b = t.C, col = GOLD, w = .5f, t = .12f, t0 = .12f }); HitP(t, Power * .4f, t.C - sp, .5f); }
            }
        }
        static Vector2 SunPos => G.P.b.C + new Vector2(0, 26 + 2 * Mathf.Sin(G.time * 3));
        /// Hierophant: a light segment that lingers 0.6 s (reversed 1.2 s); ring = the rim of a zone of radius w.
        static void Trail(Vector2 a, Vector2 b, float w, bool ring = false)
        {
            if (Tc("hierophant") <= 0 || trails.Count > 240) return;
            float t = Items.Tv("hierophant", .6f, 1.2f);
            trails.Add(new Glim { a = a, b = b, w = Mathf.Max(3, w), t = t, t0 = t, ring = ring });
        }
        /// Hierophant on a swing: the arc stays as a chain of segments.
        static void TrailArc(Vector2 c, float r, float a, float half)
        {
            if (Tc("hierophant") <= 0) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(2 * half * r / 14), 2, 10); var p = c + V.Dir(a - half) * r;
            for (int i = 1; i <= n; i++) { var q = c + V.Dir(a - half + 2 * half * i / n) * r; Trail(p, q, 5); p = q; }
        }
        static bool Touches(Glim t, Enemy e) => t.ring ? Mathf.Abs((e.C - t.a).magnitude - t.w) < 5 + Rad(e) : (V.Closest(t.a, t.b, e.C) - e.C).magnitude < t.w + Rad(e);
        /// Tower: shards (3, reversed 5) fan out from p around angle a, 30% attack each. Shards never shatter again.
        static void Shatter(Vector2 p, float a)
        {
            if (Tc("tower") <= 0) return;
            int n = Mathf.RoundToInt(Items.Tv("tower", 3, 5));
            for (int i = 0; i < n; i++) Mini(p, a + (i - (n - 1) / 2f) * .45f + G.Range(-.1f, .1f), Power * .3f, .5f, .35f);
            Fx.Burst(p, GOLD, 5, 80, .2f, 1, 0);
        }
        /// Tower on shots: one that dies in a wall or the floor breaks into shards (a dead shot sits inside the tile, so step back first).
        static void TowerDie(Shot s) { if (s.tag as string == "mini" || !G.room.Solid(s.p)) return; var back = -s.v.normalized; Shatter(s.p + back * 6, Mathf.Atan2(back.y, back.x)); }
        /// Tower on blades: the first point of the arc that bites into a wall breaks into shards.
        static void WallCut(Vector2 c, float r, float a, float half)
        {
            if (Tc("tower") <= 0) return;
            for (int i = 0; i <= 4; i++)
            {
                var dv = V.Dir(a - half + half * i / 2); var p = c + dv * r; if (!G.room.Solid(p)) continue;
                for (int j = 0; j < 8 && G.room.Solid(p); j++) p -= dv * 4;
                Shatter(p, Mathf.Atan2(-dv.y, -dv.x)); return;
            }
        }
        /// Death on lasers, zones and blades: the kill spot attacks again (reversed: twice). Deferred, so no list is changed while it is walked.
        static void Reap(Enemy e)
        {
            var p = e.C; int n = Mathf.RoundToInt(Items.Tv("death", 1, 2)); float a0 = Mathf.Atan2(aim.y, aim.x);
            float d = Power * Items.Relic(Rid).dm * (Ranged ? RANGED_DAMAGE : 1);
            switch (Items.RK)
            {
                case "laser": // the beam runs on from the kill spot
                    for (int i = 0; i < n; i++) { float an = Fan(a0, i, n, .35f); After(.06f * (i + 1), () => Laser(an, Reach * .6f, d, Items.Col(Rid), .8f, 0, false, p)); }
                    break;
                case "zone": // only a death inside a damaging zone leaves a small one
                    if (zones.Exists(z => z.d > 0 && (z.p - p).magnitude < z.r + Rad(e)))
                        for (int i = 0; i < n; i++) { float x = (i - (n - 1) / 2f) * 14; After(.05f, () => SmallZone(Floor(p + new Vector2(x, 0)), 16 * S.size, 1.2f, Power * .15f)); }
                    break;
                default: // a blade flies from the kill spot at the next enemy
                    {
                        var o = Other(e, 160); float b = o != null ? Mathf.Atan2(o.C.y - p.y, o.C.x - p.x) : a0;
                        for (int i = 0; i < n; i++) { float an = Fan(b, i, n, .3f); After(.05f, () => Wave(p, an, d * .5f, 0)); }
                        break;
                    }
            }
        }

        // ---------- feel (visual only: never adds Shots, never hurts) ----------
        /// A visual-only shockwave ring, drawn like a pulse but with no damage (kills, swaps, actives).
        public static void Ring(Vector2 p, float r, Color col, float t = .3f) => zones.Add(new Zone { p = p, r = r, t = t, t0 = t, pulse = true, col = col });
        /// A lightning line between two points (actives' chains).
        public static void Link(Vector2 a, Vector2 b) => zaps.Add(new Zap { a = a, b = b, t = .2f });
        /// Runs f after t seconds of play (dropped on a room change or relic swap).
        static void After(float t, Action f) => later.Add((t, f));
        static void Muzzle(float a, Color col)
        {
            var p = org + V.Dir(a) * 6; muzzleT = .07f; muzzleA = a;
            Fx.Flash(p, 26, col.A(.8f), .1f);
            for (int i = 0; i < 3; i++) Fx.Spark(p, V.Dir(a + G.Range(-.5f, .5f)) * G.Range(60, 130), Color.Lerp(col, Color.white, .5f), .12f, 1);
        }
        static void KillFx(Enemy e) { Ring(e.C, Rad(e) + (e.boss ? 40 : 14), Items.Col(Rid), e.boss ? .5f : .25f); }
        static void HitFx(Enemy e, float dmg, Shot src)
        {
            if (src == null || !src.crit || !src.friendly) return; // crits only: this also fires on burn and zone ticks
            for (int i = 0; i < 4; i++) Fx.Spark(e.C, V.Dir(.785f + i * 1.571f) * 110, GOLD, .16f, 2); // a gold X: "that one was a crit"
        }
        static void TickFx(float dt)
        {
            muzzleT -= dt; eyeFlash -= dt; swapT += dt;
            foreach (var s in Shots.all) // streak width comes from r x scale in Core: shorten fat ones, drop the fattest (size-stacked builds)
            {
                if (!s.friendly || s.tail <= 0) continue; float w = 1.8f * s.r * s.scale;
                if (w > 10) { s.tail = 0; s.past = null; } else if (w > 7) s.tail = Mathf.Min(s.tail, 3);
            }
            bool full = Rid == "trumpet" && charge >= 1.5f;
            if (full && !chargePing) { Fx.Burst(org, Color.white, 8, 100, .25f, 1, 0); Ring(G.P.b.C, 22, Color.white, .2f); } // full charge: let go now
            chargePing = full;
            if (Rid != lastRid) // a relic swap (or a new relic): the new relic announces itself
            {
                if (lastRid != null && roomT > .2f)
                {
                    var col = Items.Col(Rid); Ring(G.P.b.C, 64, col, .45f); Ring(G.P.b.C, 40, Color.white, .3f); Fx.Burst(G.P.b.C, col, 16, 150, .5f, 2, 0);
                    swapT = 0; swapIcon = Array.FindIndex(Items.RELICS, r => r.id == Rid);
                }
                lastRid = Rid;
            }
            if (Actives.buff != null && G.Chance(.25f)) // thirst / frenzy: the body smoulders while the buff runs
                Fx.Spark(G.P.b.C + new Vector2(G.Range(-6, 6), G.Range(-10, 6)), new Vector2(G.Range(-10, 10), G.Range(30, 60)), Actives.buff == "frenzy" ? new Color(1, .24f, .35f) : new Color(1, .45f, .3f), .4f, 2);
        }
        /// Hell items that run on the clock: afterimage, thorn necklace, feather shield, scales, smoke, headhunter, whistle.
        static void TickItems(float dt)
        {
            var me = G.P.b; paperT -= dt; huntT -= dt;
            if (G.P.dashing && Items.HasHell("afterimage")) G.Each(e => { if (e.R.Overlaps(me.R) && dashHit.Add(e)) HitP(e, Power, e.C - me.C); });
            if (Items.Count("thornneck") > 0 && (thornT -= dt) <= 0) { thornT = .5f; G.Each(e => { if (e.R.Overlaps(me.R)) e.Hurt(Power * .3f * Items.Count("thornneck"), e.C - me.C); }); }
            if (!guard && Items.HasHell("featherguard") && (guardT -= dt) <= 0) { guard = true; Fx.Burst(me.C, GOLD, 8, 60); }
            if (slowT > 0) { slowT -= dt; SlowShots(); } else if (slowed.Count > 0) slowed.Clear();
            if (smokeT > 0) { smokeT -= dt; Erased(Shots.Erase(s => (s.p - smokeP).magnitude < 24 + s.r, new Color(.7f, .65f, .72f)), smokeP); }
            if (Items.HasHell("headhunter")) G.Each(e => { if (e.boss && e.hp < e.maxHp * .5f && Bosses.RageOver(e) && hunted.Add(e)) huntT = 3; }); // after the phase-2 roar, not during its invulnerability
            if (Items.Count("whistle") > 0 && roomT >= .6f && roomT - dt < .6f) { var t = Shots.Nearest(me.C); if (t != null) { t.mark = 5; Fx.Num(t.C + Vector2.up * 16, "표식", GOLD); } }
        }

        // ---------- draw ----------
        static void Arc(Vector2 c, float r, float a0, float a1, float w, Color col, int layer = 45)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(a1 - a0) * r / 8), 3, 28); var p = c + V.Dir(a0) * r;
            for (int i = 1; i <= n; i++) { var q = c + V.Dir(Mathf.Lerp(a0, a1, i / (float)n)) * r; D.Line(p, q, w, col, layer); p = q; }
        }
        public static void Draw()   // lasers, zones, slashes, charge glow
        {
            if (maulWindup > 0)
            {
                var grip = G.PC - Vector2.right * maulFacing * 4;
                var head = grip + new Vector2(-maulFacing * 9, 15);
                Hell.Draw.Line(grip, head, 2, GOLD, 44);
                Hell.Draw.Rect(new Rect(head.x - 4, head.y - 3, 8, 6), GOLD, 44);
                float mk = 1 - Mathf.Clamp01(maulWindup / maulT0); // wind-up glow swells until the slam
                D.Glow(head, 8 + 16 * mk, GOLD.A(.5f * mk), 45);
                if (mk > .8f) D.Rect(new Rect(head.x - 3, head.y - 2, 6, 4), Color.white, 45);
            }
            var pc = G.P.b.C;
            if (muzzleT > 0)
            {   // muzzle star along the aim
                float k = muzzleT / .07f; var mp = org + V.Dir(muzzleA) * 7; var dv = V.Dir(muzzleA); var nv = new Vector2(-dv.y, dv.x);
                D.Disc(mp, 2 + 3 * k, Color.white.A(.9f), 47); D.Line(mp - dv * 2, mp + dv * 12 * k, 2, Color.white, 47); D.Line(mp - nv * 5 * k, mp + nv * 5 * k, 1, Color.white.A(.8f), 47);
            }
            if (Rid == "lance" && lanceStack > 0) // lance_b stacks: gold pips circling the player
                for (int i = 0; i < lanceStack; i++) D.Disc(pc + V.Dir(G.time * 3 + i * TAU / lanceStack) * 14, 1.5f, GOLD, 46);
            if (Actives.buff != null) Arc(pc, 15 + Mathf.Sin(G.time * 10), 0, TAU, 1, (Actives.buff == "frenzy" ? new Color(1, .24f, .35f) : new Color(1, .45f, .3f)).A(.5f), 44);
            if (swapT < .7f && swapIcon >= 0 && swapIcon < 12 && D.Has("icon_relic")) // the new relic's icon rises and fades over the head
                D.Sprite("icon_relic", swapIcon, pc + Vector2.up * (22 + 14 * swapT), false, 48, Color.white.A(Mathf.Clamp01((.7f - swapT) * 4)), 0, 1 + .5f * Mathf.Clamp01(1 - swapT * 6));
            foreach (var t in trails) // hierophant: lingering light
            {
                float k = t.t / t.t0;
                if (t.ring) { Arc(t.a, t.w, 0, TAU, 2, GOLD.A(.6f * k), 43); continue; }
                D.Line(t.a, t.b, t.w * 1.4f, GOLD.A(.25f * k), 43); D.Line(t.a, t.b, 1, Color.white.A(.6f * k), 43);
            }
            if (Tc("sun") > 0) { var sp = SunPos; D.Glow(sp, 14, GOLD.A(.6f), 45); D.Disc(sp, 4, GOLD, 46); D.Disc(sp, 2, Color.white, 47); } // the little sun overhead
            if (hang > 0) // hanged man: charge ring, white when full
            {
                float k = Mathf.Clamp01(hang / (Items.Rev("hanged") > 0 ? .4f : .6f)); var col = k >= 1 ? Color.white : Items.Col(Rid);
                Arc(pc, 14, Mathf.PI / 2, Mathf.PI / 2 - k * TAU, 2, col, 46);
            }
            foreach (var z in zones)
            {
                if (z.pulse)
                {   // shockwave: soft bloom, a coloured band racing out and a thin white lip
                    float k = z.t / z.t0, e = 1 - k * k * k, rr = z.r * (.3f + .7f * e);
                    D.Disc(z.p, rr, z.col.A(.22f * k), 44); Arc(z.p, rr, 0, TAU, 4 * k + 1, z.col.A(k)); Arc(z.p, rr - 3, 0, TAU, 1, Color.white.A(k * k));
                }
                else
                {   // lingering zone: breathing pool of light with a bright rim and rising motes
                    float k = Mathf.Min(1, z.t * 2), br = 1 + .05f * Mathf.Sin(G.time * 5 + z.p.x);
                    D.Disc(z.p, z.r * br, z.col.A(.28f * k), 44); Arc(z.p, z.r * br, 0, TAU, 1, GOLD.A(.7f * k));
                    D.Line(z.p - new Vector2(z.r, 0), z.p + new Vector2(z.r, 0), 2, Color.white.A(.8f * k), 45);
                    if (z.col == Items.Col("censer")) // censer: flame tongues lick up from the pool
                        for (int f = 0; f < 4; f++) { float fx = z.p.x + (f - 1.5f) * z.r * .45f, fh = (3 + 6 * Mathf.Abs(Mathf.Sin(G.time * 9 + f * 1.7f + z.p.x))) * k; D.Line(new Vector2(fx, z.p.y), new Vector2(fx, z.p.y + fh), 2, z.col.A(.85f * k), 45); D.Line(new Vector2(fx, z.p.y), new Vector2(fx, z.p.y + fh * .5f), 1, Color.white.A(.8f * k), 46); }
                }
            }
            foreach (var b in beams)
            {
                float k = Mathf.Min(1, b.t / .14f), bw = S.size * b.w * (1 + .12f * Mathf.Sin(G.time * 70));
                D.Line(b.a, b.b, 12 * bw, b.col.A(.2f * k), 44); D.Line(b.a, b.b, 6 * bw * (.6f + .4f * k), b.col.A(.6f * k), 45); D.Line(b.a, b.b, 2 * bw * k + 1, Color.white.A(k), 46);
                D.Disc(b.a, 5 * bw, Color.white.A(.8f * k), 46); D.Disc(b.b, 7 * bw, b.col.A(.7f * k), 45); D.Disc(b.b, 3 * bw, Color.white.A(k), 46);
            }
            foreach (var s in slashes)
            {   // the arc sweeps in from the trailing edge: gold afterglow, white cutting edge
                float k = s.t / .16f, rr = s.r * (1.05f - k * .2f), sw = (1 - k) * s.h * .5f; var trail = s.col == Color.white ? GOLD : s.col;
                Arc(s.p, rr - 5, s.a - s.h + sw, s.a + s.h, 8 * k + 2, trail.A(.35f * k)); Arc(s.p, rr - 2, s.a - s.h + sw, s.a + s.h, 4 * k + 1, trail.A(.85f * k)); Arc(s.p, rr + 1, s.a - s.h + sw, s.a + s.h, 2 * k + 1, Color.white.A(k), 46);
                if (D.Has("fx_slash") && s.h < 3) D.Sprite("fx_slash", D.Once("fx_slash", 18, .16f - s.t), s.p + V.Dir(s.a) * s.r * .55f, false, 46, s.col, s.a * Mathf.Rad2Deg, s.r / 40);
            }
            foreach (var z in zaps) { var m = (z.a + z.b) / 2 + new Vector2(G.Range(-6, 6), G.Range(-6, 6)); D.Line(z.a, m, 2, CYAN, 46); D.Line(m, z.b, 2, CYAN, 46); D.Line(z.a, m, 1, Color.white, 47); D.Line(m, z.b, 1, Color.white, 47); }
            foreach (var p in pops) if (D.Has(p.sheet)) D.Sprite(p.sheet, D.Once(p.sheet, 15, p.t), p.p, false, 47, null, 0, p.scale);
            foreach (var e in G.enemies)
            {
                if (e.dead) continue;
                if (e.mark > 0) Arc(e.C, Rad(e) + 4, 0, TAU, 1, GOLD.A(.8f)); // priestess mark
                if (e.burn > 0) D.Disc(e.C + new Vector2(Mathf.Sin(G.time * 9 + e.t) * e.b.w * .3f, e.b.h * .3f), 2, BURN, 46); // burning
            }
            if (Rid == "cherub")
                for (int j = 0; j < EyeN; j++)
                {   // white eye with a dark pupil that looks along the aim
                    var p = EyePos(j); D.Disc(p, 7 + 30 * Mathf.Max(0, eyeFlash), GOLD.A(.3f + 3 * Mathf.Max(0, eyeFlash)), 44); D.Disc(p, 4, Color.white, 45); D.Disc(p + aim * 1.5f, 1.5f, new Color(.23f, .16f, .06f), 46);
                }
            if (Rid == "trumpet" && charge > 0)
            {   // charge ring around the player, white when full, and a thin aim line
                float k = Mathf.Clamp01(charge / 1.5f); var col = k >= 1 ? Color.white : Items.Col("trumpet");
                Arc(pc, 14, Mathf.PI / 2, Mathf.PI / 2 - k * TAU, 2, col, 46); D.Disc(org + aim * 6, 2 + 3 * k, col.A(.8f), 46);
                D.Line(org, org + aim * Phys.Ray(org, aim, Reach * 1.15f), 1, col.A(.25f + .25f * k), 44);
            }
            if (Items.HasCurse("dark")) { Dark(pc, 104, .6f); Dark(pc, 88, .35f); } // curse: dark vision (shortcut: a square window made of rects, layer 60 over the world)
        }
        static void Dark(Vector2 c, float h, float a)
        {
            var col = new Color(0, 0, 0, a); const float F = 700;
            D.Rect(new Rect(c.x - F, c.y + h, 2 * F, F), col, 60); D.Rect(new Rect(c.x - F, c.y - h - F, 2 * F, F), col, 60);
            D.Rect(new Rect(c.x - F, c.y - h, F - h, 2 * h), col, 60); D.Rect(new Rect(c.x + h, c.y - h, F - h, 2 * h), col, 60);
        }
    }
}
