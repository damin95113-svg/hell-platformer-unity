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
        };
        public static string id;                 // equipped active, null = empty slot
        public static float cd;                  // seconds left
        public static string buff; static float buffT; // running timed buff ("thirst" | "frenzy") for Items.Rebuild

        static readonly Dictionary<string, int> IX = Items.Map(ACTIVES, x => x.id);
        public static int Index(string a) => Items.Ix(IX, a);
        public static (string id, string n, string d, float cd, int grade) Get(string a) => ACTIVES[Mathf.Max(0, Index(a))];
        public static float Cd01 => id == null ? 0 : Mathf.Clamp01(cd / Get(id).cd); // 1 = just used, 0 = ready
        public static string RandomId(string not = null) => ACTIVES[G.PickNot(ACTIVES.Length, Index(not))].id;

        public static void Reset() { id = buff = null; cd = buffT = 0; bolts = 0; }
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
            if (!Inp.active || G.P.dead) return;
            if (id == null) { Hud.Toast("액티브 스킬이 없다"); return; }
            if (cd > 0) { Hud.Toast(Get(id).n + " · " + Mathf.CeilToInt(cd) + "초"); return; }
            if (Use(id)) cd = Get(id).cd;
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
