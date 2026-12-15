// Events: the five "?" rooms and the soul spring of the heal rooms. Props owns the prop (reach, E, used flag);
// this file owns what it looks like, what it offers and what the choice does. Every offer names its price before it is taken.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Art = Hell.Draw;
namespace Hell
{
    public static class Events
    {
        const int HEAL = 4, RESCUE_GOLD = 40, DUEL_GOLD = 15;         // halves healed by the spring; gold for selling the soul; gold for a duel won with a wound
        const float VAULT_WIN = .55f, DUEL_HP = 5, DUEL_GAP = 120;
        static readonly int[] STAKES = { 10, 30 };
        static int SpringGold => 15 + 5 * G.floor;

        static readonly (string id, string n, string verb, string line)[] ALL =
        {
            ("devil", "악마의 거래", "거래 조건 듣기", "영혼 한 칸이면 돼. 싸게 쳐 주는 거야."),
            ("duel", "피의 결투", "결투 신청", "한 대도 안 맞을 자신 있나?"),
            ("mirror", "저주의 거울", "거울 들여다보기", "거울 속 카드가 뒤집혀 있다"),
            ("vault", "낡은 금고", "금고 열기", "안에서 금화 소리와 딸깍 소리가 난다"),
            ("soul", "길 잃은 영혼", "말 걸기", "...나가는 길을 아시나요?"),
        };
        static (string id, string n, string verb, string line) Row(string id) => ALL.First(e => e.id == id);
        public static string Verb(string id) => Row(id).verb;

        static readonly List<string> left = new(); static string last; // events not met yet this run, and the latest one
        static bool duel, hurt; static Vector2 ring;

        public static void Init()
        {
            G.OnNewRun += left.Clear;
            G.OnRoomEnter += () => duel = false;
            G.OnPlayerHurt += () => hurt = true;
        }

        /// The next event of the run: none repeats until all five were met, and none shows up that could not be used.
        public static string Next()
        {
            bool Fits(string id) => id switch { "mirror" => Items.MirrorCards.Any(), "devil" => G.P.maxHp > 2 && Items.HellLeft(3), "duel" => Items.HellLeft(3), _ => true };
            if (!left.Any(Fits)) { left.Clear(); left.AddRange(ALL.Select(e => e.id).Where(id => id != last)); } // never twice in a row
            string pick = G.Pick(left.Where(Fits).ToArray()); left.Remove(pick); return last = pick;
        }

        static Option Offer(string name, string desc, string sheet, int frame, Action take, string price = null, string gain = null, int gold = 0) =>
            new() { kind = "event", name = name, desc = desc, sheet = sheet, frame = frame, curse = price, gain = gain, price = gold, take = take };

        /// Opens the offer of event `id` standing at p. done marks the prop as used; walking away keeps it open.
        public static void Open(string id, Vector2 p, Action done)
        {
            var opts = new List<Option>();
            switch (id)
            {
                case "devil":
                    opts.Add(Offer("거래한다", "되돌릴 수 없다", "icon_curse", 3, () =>
                    {
                        done(); Items.soulDebt++; Items.Rebuild(); Cam.Shake(3); Fx.Burst(G.PC, Pal.Ember, 24, 140);
                        Props.Spawn("hell", p, Items.RandomHell(2, min: 3)); Hud.Banner("거래 성립");
                    }, "최대 영혼 -1칸", "영웅급 이상 아이템"));
                    break;
                case "duel":
                    opts.Add(Offer("받아들인다", "이길 때까지 문이 잠긴다", "sign", 0, () =>
                    {
                        done(); duel = true; hurt = false; ring = p; G.room.cleared = false;
                        float side = G.PC.x > G.room.PxW / 2 ? -1 : 1; // the far side of the room from the player
                        Enemies.SpawnElite(G.Pick(new[] { "blade", "brute", "guard" }), new Vector2(Mathf.Clamp(G.PC.x + side * DUEL_GAP, 40, G.room.PxW - 40), p.y), DUEL_HP);
                        Hud.Banner("피의 결투", "한 대도 맞지 않으면 보상이 커진다");
                    }, "체력 3배 정예와 1대1", "맞지 않고 이기면 영웅급 아이템"));
                    break;
                case "mirror": Items.OpenMirror(() => { done(); Cam.Shake(2); Fx.Burst(G.PC, new Color(.65f, .35f, 1), 24, 140); }); return;
                case "vault":
                    foreach (int s in STAKES)
                    {
                        int stake = s;
                        opts.Add(Offer("골드 " + stake + " 넣기", "금고가 열리거나, 함정이 열린다", "ui_gold", 0, () =>
                        {
                            done();
                            if (G.Chance(VAULT_WIN)) { G.P.blood += 2 * stake; Fx.Burst(p + Vector2.up * 20, Pal.Gold, 30, 180, .7f, 3); Hud.Banner("금고가 열렸다! +" + 2 * stake); }
                            else { Hud.Banner("함정이었다!"); Fx.Burst(p + Vector2.up * 20, Pal.Ember, 30, 180); Player.Hurt(1, p); }
                        }, "함정 · 골드와 영혼 반 칸을 잃는다", "성공 " + Mathf.RoundToInt(VAULT_WIN * 100) + "% · 두 배로", stake));
                    }
                    break;
                case "soul":
                    opts.Add(Offer("길을 알려 준다", "고마움의 표시로 영혼을 나눠 준다", "pk_soul", 0, () => { done(); Player.Heal(G.P.maxHp); Fx.Burst(G.PC, Pal.Cyan, 24, 120); Hud.Banner("영혼이 가득 찼다"); }, null, null));
                    opts.Add(Offer("팔아넘긴다", "골드 " + RESCUE_GOLD + "개를 받는다", "ui_gold", 0, () => { done(); G.P.blood += RESCUE_GOLD; Fx.Burst(p + Vector2.up * 20, Pal.Gold, 20, 120); Hud.Banner("골드 +" + RESCUE_GOLD); }));
                    break;
            }
            Items.OpenChoice(Row(id).n, opts);
        }

        /// The heal room: souls or gold, once.
        public static void OpenSpring(Action done)
        {
            int gold = SpringGold;
            Items.OpenChoice("영혼의 샘 · 하나만 고른다", new List<Option>
            {
                Offer("샘물을 마신다", "영혼 " + HEAL / 2 + "칸 회복" + (G.P.hp >= G.P.maxHp ? "\n(지금은 가득 차 있다)" : ""), "pk_soul", 0, () => { done(); Player.Heal(HEAL); Fx.Burst(G.PC, Pal.Cyan, 24, 120); Hud.Toast("영혼이 차오른다"); }),
                Offer("동전을 건진다", "골드 " + gold + "개", "ui_gold", 0, () => { done(); G.P.blood += gold; Fx.Burst(G.PC, Pal.Gold, 16, 120); Hud.Toast("골드 +" + gold); }),
            });
        }

        /// Pays the duel once Rooms has seen the last enemy fall.
        public static void Tick()
        {
            if (!duel || !G.room.cleared) return;
            duel = false;
            if (hurt) { Props.DropBlood(ring + Vector2.up * 8, DUEL_GOLD); Hud.Banner("결투 승리", "골드 " + DUEL_GOLD + "개"); return; }
            Props.Spawn("hell", ring, Items.RandomHell(2, min: 3)); Hud.Banner("완벽한 승리", "귀한 아이템이 떨어졌다");
        }

        // ---------- looks (shortcut: sprites the game already has, tinted; own art can replace each case) ----------
        static readonly Color SPENT = new(.4f, .36f, .42f);
        public static void DrawSpring(Vector2 p, float t, bool used)
        {
            if (Art.Has("ev_spring")) Art.Sprite("ev_spring", used ? 1 : 0, p, layer: 10); // _art/GEMINI_EVENTS.md
            else Art.Sprite("altar", 0, p, layer: 10, col: used ? SPENT : new Color(.62f, .82f, 1));
            if (used) return;
            var s = p + Vector2.up * (74 + Mathf.Round(Mathf.Sin(t * 2) * 3));
            Art.Disc(s, 20, Pal.Cyan.A(.18f), 11); Art.Sprite("pk_soul", 0, s, layer: 12, scale: 2);
            Art.Light(s, 130, Pal.Cyan.A(.9f)); Art.Glow(s, 26, Pal.Cyan.A(.3f), 11);
        }
        public static void Draw(string id, Vector2 p, float t, bool used, bool near)
        {
            Color tint = used ? SPENT : Color.white;
            bool flip = G.P.b.p.x < p.x;
            if (!used) // each stranger brings its own light
                Art.Light(p + Vector2.up * 26, 110, (id switch { "devil" => new Color(1, .25f, .2f), "duel" => new Color(1, .45f, .3f), "mirror" => new Color(.7f, .45f, 1), "vault" => new Color(1, .83f, .42f), _ => Pal.Cyan }).A(.75f));
            switch (id)
            {
                case "devil": if (!used) Art.Sprite("npc_orobas", Art.Anim("npc_orobas", 2, t), p, flip, 10, new Color(1, .5f, .5f)); break;
                case "duel":
                    if (used) break;
                    if (Art.Has("npc_duelist")) Art.Sprite("npc_duelist", Art.Anim("npc_duelist", 2, t), p, flip, 10);
                    else Art.Sprite("brute_move", Art.Anim("brute_move", 3, t), p, flip, 10, new Color(1, .7f, .6f)); break;
                case "mirror":
                    if (Art.Has("ev_mirror")) { Art.Sprite("ev_mirror", used ? 1 : 0, p, layer: 10); break; }
                    Art.Rect(new Rect(p.x - 17, p.y, 34, 4), Pal.Wine, 9);
                    Art.Rect(new Rect(p.x - 14, p.y + 4, 28, 50), used ? SPENT : Pal.Gold, 9);
                    Art.Rect(new Rect(p.x - 11, p.y + 7, 22, 44), new Color(.16f, .07f, .25f), 10);
                    if (!used) for (int i = 0; i < 3; i++) Art.Line(p + new Vector2(-8 + i * 5, 14 + i * 4), p + new Vector2(-2 + i * 5, 34 + i * 4), 2, new Color(.72f, .45f, 1, .35f + .25f * Mathf.Sin(t * 2 + i)), 11);
                    break;
                case "vault": Art.Sprite("coffer", used ? 2 : 0, p, layer: 10, scale: 2); break;
                case "soul":
                    if (used) break;
                    var s = p + Vector2.up * (22 + Mathf.Round(Mathf.Sin(t * 2) * 3));
                    Art.Disc(s, 18, Pal.Cyan.A(.18f), 9); Art.Sprite("pk_soul", 0, s, flip, 10, tint, scale: 2); break;
            }
            if (!used && near) Art.Text(p + Vector2.up * 84, Row(id).line, Color.white, 12, true);
        }
    }
}
