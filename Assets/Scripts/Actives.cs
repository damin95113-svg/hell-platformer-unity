// Actives: the one active-skill slot (key R, latched by Hud.Update). Data table + effects built from existing systems only
// (G.enemies / Enemy.Hurt / e.stun, Shots, Player.Heal, G.P, Weapons.Blast, Hud.Toast). Timed buffs are read by Items.Rebuild.
// Ticked and reset by Items (Core is not ours to edit).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Hell
{
    public static class Actives
    {
        // id, name, description, cooldown seconds, grade 1-4
        public static readonly (string id, string n, string d, float cd, int grade)[] ACTIVES =
        {
            ("hellfire", "지옥불 폭발", "주변에 공격력 300% 폭발", 8, 1),
            ("warp", "시간 왜곡", "화면의 적 탄을 모두 지운다", 10, 1),
            ("shadow", "그림자 걸음", "조준 방향으로 순간이동, 잠깐 무적", 6, 2),
            ("thirst", "피의 갈증", "5초 동안 공격 속도 +50%", 15, 2),
            ("chain", "사슬 낙인", "가까운 적 셋을 2초 묶고 공격력 100% 피해 (보스는 300%)", 12, 2),
            ("thunder", "낙뢰", "무작위 적에게 낙뢰 5번, 각 공격력 200%", 14, 3),
            ("reap", "영혼 수확", "영혼 반 칸 회복", 45, 3),
            ("frenzy", "광기", "10초 동안 피해 +40%, 영혼 반 칸을 바친다", 25, 4),
            ("bloodrush", "혈류 돌진", "조준 방향으로 돌진, 지나간 적에게 공격력 250% 피해, 길 위의 적 탄을 지운다", 11, 2),
            ("imp", "임프 소환", "8초 동안 곁에서 불씨를 쏘는 임프를 부른다 (발당 공격력 60%)", 18, 2),
            ("abyss", "심연의 소용돌이", "조준한 곳에 3초 동안 적과 적 탄을 빨아들이는 소용돌이, 끝에 공격력 300% 폭발", 16, 3),
            ("rewind", "역류의 시계", "2.5초 동안 주변 적 탄을 멈추고, 끝나면 공격력 150%로 적에게 되돌려 쏜다", 18, 3),
            ("nova", "희생의 신성", "영혼 반 칸을 바쳐 잠시 뒤 큰 폭발, 공격력 1000%", 28, 4),
        };
        public static string id;                 // equipped active, null = empty slot
        public static float cd;                  // seconds left
        public static string buff; static float buffT; // running timed buff ("thirst" | "frenzy") for Items.Rebuild

        static readonly Dictionary<string, int> IX = Items.Map(ACTIVES, x => x.id);
        public static int Index(string a) => Items.Ix(IX, a);
        public static (string id, string n, string d, float cd, int grade) Get(string a) => ACTIVES[Mathf.Max(0, Index(a))];
        public static float Cd01 => id == null ? 0 : Mathf.Clamp01(cd / Get(id).cd); // 1 = just used, 0 = ready
        public static string RandomId(string not = null) => ACTIVES[G.PickNot(ACTIVES.Length, Index(not))].id;

        public static void Reset() { id = buff = null; cd = buffT = 0; bolts = 0; Stop(); }
        static int bolts; static float boltT; static Room boltRoom; // thunder: bolts still to fall, a beat apart, in the room it was called in
        public static void Equip(string a)
        {
            if (Index(a) < 0) return;
            id = a; cd = 0; // shortcut: the old active is simply replaced (Props has no "active" pickup to drop it), add a drop when Props gets one
            Hud.Get(Items.Info("active", a));
        }

        public static void Tick()
        {
            if (cd > 0 && (cd -= G.DT) <= 0 && id != null && !G.P.dead) { Fx.Burst(G.P.b.C, Pal.Gold, 8, 80, .3f, 2, 0); Weapons.Ring(G.P.b.C, 20, Pal.Gold, .25f); } // ready again: a small gold ping
            if (buff != null && (buffT -= G.DT) <= 0) { buff = null; Items.Rebuild(); }
            if (bolts > 0 && (boltT -= G.DT) <= 0)
            {
                var l = G.enemies.Where(e => !e.dead).ToList();
                if (l.Count == 0 || G.room != boltRoom || G.P.dead || G.modal != null) bolts = 0; // no storm after death or behind a modal
                else { bolts--; boltT = .12f; Weapons.Blast(G.Pick(l).C, 30, 2, CYAN, true); Cam.Shake(2); }
            }
            TickLive();
            if (!Inp.active || G.P.dead) return;
            if (id == null) { Hud.Toast("액티브 스킬이 없다"); return; }
            if (cd > 0) { Hud.Toast(Get(id).n + " · " + Mathf.CeilToInt(cd) + "초"); return; }
            if (Use(id)) cd = Get(id).cd;
        }

        // ---- effects that last a while: one of each at a time (every cooldown outlasts its effect), all ended by Stop() on a room change, death or a new run.
        // Their bodies are inert friendly Shots: Core draws them, and Shots.Clear on a room change wipes them too.
        const float REW_R = 120, WELL_R = 110;
        static Room liveRoom; static float impT, impFire, wellT, rewT, novaT; static Shot imp, well; static Vector2 wellP;
        static readonly List<(Shot s, Vector2 v, Vector2 p)> held = new(); // rewind: frozen enemy shots, their velocity and where they hang

        static Shot Host(Vector2 p, string sheet, Color col, float scale, float life) =>
            Shots.Add(new Shot { p = p, sheet = sheet, col = col, scale = scale, ghost = true, rot = false, dmg = 0, pierce = 9999, life = life, knock = 0, fps = 8 });

        /// Ends every lasting effect. Frozen shots get their speed back (they leave with the room anyway on a room change).
        static void Stop()
        {
            foreach (var h in held) h.s.v = h.v;
            held.Clear(); impT = wellT = rewT = novaT = 0;
            if (imp != null) imp.dead = true; if (well != null) well.dead = true; imp = well = null;
        }

        static void TickLive()
        {
            if (G.room != liveRoom || G.P.dead) { Stop(); liveRoom = G.room; return; }
            float dt = G.DT; var pc = G.PC;
            foreach (var h in new[] { imp, well }) if (h != null) foreach (var e in G.enemies) h.seen.Add(e); // bodies never touch enemies (no shield blocks)
            if (imp != null && (imp.dead || !Shots.all.Contains(imp))) { imp = null; impT = 0; } // the body went first: the effect goes with it
            if (well != null && (well.dead || !Shots.all.Contains(well))) { well = null; wellT = 0; }
            if (imp != null)
            {
                if ((impT -= dt) <= 0) { Fx.Burst(imp.p + Vector2.up * 10, FIRE, 10, 70); imp.dead = true; imp = null; }
                else
                {
                    var home = pc + new Vector2(-G.P.face * 16, 4 + 3 * Mathf.Sin(G.time * 5));
                    imp.p = Vector2.Lerp(imp.p, home, .15f); imp.col.a = impT < 1.5f && G.Blink(impT, 8) ? .4f : 1; // blinks before it leaves
                    var muzzle = imp.p + Vector2.up * 12; var t = Shots.Nearest(muzzle, 200, e => Phys.Sight(muzzle, e.C));
                    imp.flip = t != null ? t.C.x < imp.p.x : G.P.face < 0;
                    if (G.Chance(.3f)) Fx.Spark(imp.p + new Vector2(G.Range(-5, 5), 2), new Vector2(0, G.Range(20, 40)), Pal.Gold.A(.8f), .35f, 1); // gold embers: ours, not the enemy imp
                    if ((impFire -= dt) <= 0 && t != null)
                    {
                        impFire = .45f; var v = (t.C - muzzle).normalized * 240;
                        Shots.Add(new Shot { p = muzzle, v = v, dmg = Weapons.Power * .6f, life = 1, r = 3, sheet = "shot_light", col = FIRE, homing = 240, tail = 4, tailCol = FIRE });
                        Fx.Burst(muzzle, FIRE, 3, 50, .15f, 1, 0);
                    }
                }
            }
            if (well != null)
            {
                G.Each(e =>
                {
                    var d = wellP - e.C; float m = d.magnitude; if (!e.Knockable || m > WELL_R || m < 6) return;
                    var step = d / m * 70 * dt; if (!e.flying) step.y = 0;
                    var np = e.b.p + step; float edge = np.x + Mathf.Sign(step.x) * e.b.w / 2;
                    if (!G.room.Solid(new Vector2(edge, np.y + e.b.h / 2)) && !G.room.Solid(new Vector2(edge, np.y + 2))) e.b.p = np; // never into a wall
                });
                foreach (var s in Shots.all)
                {
                    if (s.friendly || s.dead) continue; var d = wellP - s.p; float sp = s.v.magnitude;
                    if (d.magnitude < WELL_R && sp > 1) s.v = (Vector2)Vector3.RotateTowards(s.v, d.normalized * sp, 5 * dt, 0); // enemy shots curl into the eye
                }
                Weapons.Erased(Shots.Erase(s => (s.p - wellP).magnitude < 14 + s.r, SHADE), wellP);
                for (int i = 0; i < 2; i++) { var o = V.Dir(G.Range(0, 6.283f)) * G.Range(WELL_R * .5f, WELL_R); Fx.Spark(wellP + o, -o * 2.5f, SHADE.A(.8f), .38f, 2); } // motes spiral in
                if (G.Blink(wellT, 1.25f) != G.Blink(wellT + dt, 1.25f)) Weapons.Ring(wellP, 40, SHADE, .3f);
                if ((wellT -= dt) <= 0) { Weapons.Blast(wellP, 60, 3, SHADE); Weapons.Ring(wellP, 80, Color.white, .35f); Fx.Burst(wellP, SHADE, 20, 160, .5f, 3, 0); Cam.Shake(3); well.dead = true; well = null; }
            }
            if (rewT > 0)
            {
                foreach (var s in Shots.all) if (!s.friendly && !s.dead && (s.p - pc).magnitude < REW_R && !held.Exists(h => h.s == s)) { held.Add((s, s.v, s.p)); Fx.Burst(s.p, CYAN, 2, 30, .2f, 1, 0); }
                foreach (var h in held) { h.s.p = h.p; h.s.v = Vector2.zero; h.s.age -= dt; } // hung in the air, its life on hold (still hurts to walk into)
                if (G.Chance(.3f)) { var o = V.Dir(G.Range(0, 6.283f)) * REW_R; Fx.Spark(pc + o, Vector2.zero, CYAN.A(.6f), .3f, 1); } // the edge of the stopped field
                if ((rewT -= dt) <= 0)
                {
                    int n = 0;
                    foreach (var h in held)
                    {
                        var s = h.s; if (s.dead || !Shots.all.Contains(s)) continue; n++;
                        s.friendly = true; s.onTick = null; s.onDie = null; s.onHit = null; s.seen.Clear(); // ours now: none of its enemy behaviour
                        s.v = -(h.v.sqrMagnitude > 1 ? h.v.normalized : (s.p - pc).normalized) * Mathf.Max(h.v.magnitude, 200);
                        s.dmg = Weapons.Power * 1.5f; s.age = 0; s.life = 1.5f; s.homing = 200; s.pierce = 0; s.bounce = 0; s.knock = 40; s.col = CYAN; s.tail = 4; s.tailCol = CYAN;
                    }
                    held.Clear(); Weapons.Ring(pc, REW_R, CYAN, .4f); if (n > 0) Hud.Toast("역류 · 탄 " + n + "개"); Cam.Shake(2);
                }
            }
            if (novaT > 0)
            {
                for (int i = 0; i < 3; i++) { var o = V.Dir(G.Range(0, 6.283f)) * G.Range(50, 80); Fx.Spark(pc + o, -o * 2.4f, BLOOD, .4f, 2); } // the blood gathers in
                if ((novaT -= dt) <= 0)
                {
                    Weapons.Blast(pc, 140, 10, BLOOD); Cam.Shake(6); Fx.Flash(pc, 160, BLOOD, .4f);
                    Weapons.Ring(pc, 150, BLOOD, .55f); Weapons.Ring(pc, 100, Color.white, .4f); Fx.Burst(pc, BLOOD, 30, 220, .6f, 3, 200);
                }
            }
        }

        static readonly Color FIRE = new(1, .45f, .12f), BLOOD = new(1, .24f, .35f), CYAN = Pal.Cyan, SHADE = new(.55f, .3f, .9f);
        /// Runs one active. false = nothing to do (no cooldown spent).
        static bool Use(string a)
        {
            var P = G.P; var c = P.b.C;
            switch (a)
            {
                case "hellfire": Weapons.Blast(c, 80, 3, FIRE); Cam.Shake(3); Weapons.Ring(c, 100, FIRE, .45f); Fx.Burst(c, FIRE, 24, 180, .5f, 3, 200); return true;
                case "warp":
                    {
                        int n = Shots.Erase(null, CYAN); Weapons.Erased(n, G.PC);
                        Shots.Clear(true); // off the screen at once; safe: Items.Tick runs after Shots.Tick, nothing is iterating the list
                        Weapons.Ring(c, 140, CYAN, .5f); Weapons.Ring(c, 90, Color.white, .35f); Fx.Burst(c, CYAN, 12, 120, .4f, 2, 0);
                        Hud.Toast("시간이 멈췄다 · 탄 " + n + "개 소멸"); return true;
                    }
                case "shadow":
                    {
                        var dir = P.aim.sqrMagnitude > .01f ? P.aim.normalized : new Vector2(P.face, 0);
                        float d = Mathf.Max(0, Phys.Ray(c, dir, 80) - 12); // stop short of a wall (half the body height)
                        Fx.Burst(c, SHADE, 10, 70);
                        for (int i = 1; i < 8; i++) Fx.Spark(c + dir * d * i / 8, new Vector2(0, G.Range(10, 30)), SHADE.A(.8f), .35f, 3); // afterimage trail
                        P.b.p += dir * d; P.b.v = Vector2.zero; Player.Inv(.4f);
                        Fx.Burst(P.b.C, SHADE, 10, 70); Weapons.Ring(P.b.C, 26, SHADE, .25f); return true;
                    }
                case "thirst": case "frenzy":
                    buff = a; buffT = a == "thirst" ? 5 : 10;
                    if (a == "frenzy" && P.hp > 1) P.hp--; // the price: half a soul, never the last one
                    Items.Rebuild(); Fx.Burst(c, BLOOD, 12, 90); Weapons.Ring(c, 34, BLOOD, .35f); Hud.Toast(Get(a).n + " · " + Get(a).d); return true;
                case "reap":
                    if (P.hp >= P.maxHp) { Hud.Toast("영혼이 가득하다"); return false; }
                    Player.Heal(1); Fx.Burst(c, CYAN, 10, 60); for (int i = 0; i < 8; i++) Fx.Spark(c + new Vector2(G.Range(-10, 10), -10), new Vector2(0, G.Range(40, 80)), CYAN, .6f, 2); return true;
                case "chain":
                    {
                        var near = G.Near(c, 160).Take(3).ToList();
                        if (near.Count == 0) { Hud.Toast("묶을 적이 없다"); return false; }
                        foreach (var e in near)
                        {
                            e.Stun(2); e.Hurt(Weapons.Power * (e.boss ? 3 : 1), e.C - c); // bosses ignore stun (Enemy.Stun): a heavy hit instead
                            Fx.Burst(e.C, SHADE, 6, 50); Weapons.Link(c, e.C);
                        }
                        return true;
                    }
                case "bloodrush":
                    {
                        var dir = P.aim.sqrMagnitude > .01f ? P.aim.normalized : new Vector2(P.face, 0);
                        var end = c + dir * Mathf.Max(0, Phys.Ray(c, dir, 120) - 12);
                        G.Each(e => { if (!Phys.CircleRect(V.Closest(c, end, e.C), 12, e.R)) return; float d = Weapons.Power * 2.5f; var src = Weapons.Crit(ref d); e.Hurt(d, dir, src, 120); Fx.Burst(e.C, BLOOD, 6, 70); });
                        Weapons.Erased(Shots.Erase(s => (V.Closest(c, end, s.p) - s.p).magnitude < 12 + s.r, BLOOD), end);
                        for (int i = 0; i <= 12; i++) Fx.Spark(Vector2.Lerp(c, end, i / 12f) + new Vector2(G.Range(-3, 3), G.Range(-6, 6)), -dir * G.Range(10, 40), BLOOD.A(.9f), .3f + i * .02f, 3); // a blood streak, freshest at the end
                        P.b.p += end - c; P.b.v = dir * 120; Player.Inv(.5f); Cam.Shake(2); Cam.Kick(dir * 4);
                        Weapons.Ring(c, 24, BLOOD, .25f); Weapons.Ring(end, 40, BLOOD, .3f); Fx.Burst(end, BLOOD, 10, 90); return true;
                    }
                case "imp":
                    if (imp != null) imp.dead = true; imp = Host(c + Vector2.up * 6, "imp_move", new Color(1, .85f, .6f), 1, 8.2f); impT = 8; impFire = .3f;
                    Fx.Burst(c, FIRE, 14, 100, .4f, 2, 0); Weapons.Ring(c, 30, FIRE, .3f); Hud.Toast("임프가 따라온다 · 8초"); return true;
                case "abyss":
                    {
                        var dir = P.aim.sqrMagnitude > .01f ? P.aim.normalized : new Vector2(P.face, 0);
                        wellP = c + dir * Mathf.Max(0, Phys.Ray(c, dir, 100) - 10); wellT = 3;
                        if (well != null) well.dead = true; well = Host(wellP, "shot_shadow", SHADE, 3, 3.2f);
                        Weapons.Ring(wellP, 90, SHADE, .4f); Fx.Burst(wellP, SHADE, 12, 90, .4f, 2, 0); return true;
                    }
                case "rewind":
                    rewT = 2.5f; Weapons.Ring(c, REW_R, CYAN, .45f); Weapons.Ring(c, 70, Color.white, .3f); Hud.Toast("시계가 멈췄다 · 2.5초"); return true;
                case "nova":
                    if (P.hp <= 1) { Hud.Toast("바칠 영혼이 없다"); return false; } // never the last half soul
                    P.hp--; novaT = .45f; Player.Inv(.8f); Fx.Burst(c, BLOOD, 12, 60); Cam.Shake(2); return true;
                case "thunder":
                    {
                        var live = G.enemies.Where(e => !e.dead).ToList();
                        if (live.Count == 0) { Hud.Toast("벼락 맞을 적이 없다"); return false; }
                        Weapons.Blast(G.Pick(live).C, 30, 2, CYAN, true); Cam.Shake(3);
                        bolts = 4; boltT = .12f; boltRoom = G.room; // the rest fall one by one, a beat apart: a storm, not one flash
                        return true;
                    }
            }
            return false;
        }
    }
}
