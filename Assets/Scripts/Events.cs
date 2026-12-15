// Events: the eleven "?" rooms and the soul spring of the heal rooms. Props owns the prop (reach, E, used flag);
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
            ("slot", "해골 슬롯머신", "레버 당기기", "덜컹, 덜컹... 레버가 손짓한다"),
            ("coffin", "봉인된 관", "관 살피기", "관 속에서 긁는 소리가 난다"),
            ("pawn", "저승 전당포", "흥정하기", "영혼도, 카드도, 값만 맞으면 받지."),
            ("scale", "심판의 저울", "저울에 올리기", "무엇을 올리든, 저울은 공정하다"),
            ("angel", "사슬에 묶인 천사", "다가가기", "...그 사슬, 끊어 줄 수 있나요?"),
            ("idol", "탐식의 우상", "우상 앞에 서기", "배고프다... 더 좋은 걸로 토해 주마"),
        };
        const int SCALE_MIN = 30;                          // the scale's tarot pack costs all the gold, never less than this
        static int AngelGold => 35 + 7 * G.floor;
        static int IdolGold => 30 + 6 * G.floor;
        const int SLOT_PULLS = 3;
        static int PawnTarot => Mathf.CeilToInt(25 * Items.S.shopMul); // priced like the shop pack: tarot is scarce
        static int PawnGold => 20 + 6 * G.floor;
        static int RedeemCost => 40 + 10 * G.floor;
        static int CoffinGold => 15 + 3 * G.floor;
        static (string id, string n, string verb, string line) Row(string id) => ALL.First(e => e.id == id);
        public static string Verb(string id) => Row(id).verb;

        static readonly List<string> left = new(); static string last; // events not met yet this run, and the latest one
        static bool duel, hurt; static Vector2 ring; static string won; static int pulls; // won: the banner of a fight won with a wound; pulls: slot levers used in this room

        public static void Init()
        {
            G.OnNewRun += left.Clear;
            G.OnRoomEnter += () => { duel = false; pulls = 0; };
            G.OnPlayerHurt += () => hurt = true;
        }

        /// The next event of the run: none repeats until all were met, and none shows up that could not be used.
        public static string Next()
        {
            bool Fits(string id) => id switch { "mirror" => Items.MirrorCards.Any(), "devil" => G.P.maxHp > 2 && Items.HellLeft(3), "duel" or "coffin" => Items.HellLeft(3), "scale" => Items.HellLeft(2), "angel" => Items.curses.Count > 0, "idol" => Items.HellLeft(1), _ => true };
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
                        done(); Wake(new[] { "blade", "brute", "guard" }, p, "결투 승리");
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
                case "slot":
                    foreach (var (stake, luck) in new[] { (10, 0), (25, 1) })
                        opts.Add(Offer("골드 " + stake + " 넣고 당기기", luck == 0 ? "꽝이 잦다" : "판돈이 크면 왕관도 잘 뜬다", "ui_gold", 0,
                            () => Pull(stake, luck, p, done), "해골 셋이면 영혼 반 칸", luck == 0 ? "왕관 셋 8% · 아이템" : "왕관 셋 20% · 아이템", stake));
                    Items.OpenChoice($"{Row(id).n} · 레버 {SLOT_PULLS - pulls}번 남음", opts);
                    return;
                case "coffin":
                    opts.Add(Offer("못을 뽑는다", "안에 든 것이 보물이길 빈다", "icon_hell", 0, () =>
                    {
                        done(); Cam.Shake(3); Fx.Burst(p + Vector2.up * 16, new Color(.5f, .45f, .55f), 26, 150);
                        if (G.Chance(.35f)) { Props.Spawn("hell", p, Items.RandomHell(2, min: 3)); Hud.Banner("관 속의 보물", "주인은 이미 떠난 뒤였다"); }
                        else { Wake(new[] { "hound", "imp", "brute" }, p, "관 주인을 다시 눕혔다"); Hud.Banner("관 주인이 깨어났다!", "한 대도 맞지 않으면 보물을 내놓는다"); }
                    }, "65% · 체력 3배 정예가 깨어난다", "35% · 영웅급 아이템"));
                    opts.Add(Offer("뚜껑의 동전만 줍는다", "골드 " + CoffinGold + "개 · 관은 그대로 둔다", "ui_gold", 0, () =>
                    { done(); G.P.blood += CoffinGold; Fx.Burst(p + Vector2.up * 20, Pal.Gold, 12, 100); Hud.Toast("골드 +" + CoffinGold + " · 긁는 소리가 멎었다"); }));
                    break;
                case "pawn":
                    if (Items.soulDebt > 0) // the devil's buyer: a sold soul can be bought back here
                        opts.Add(Offer("팔린 영혼을 되찾는다", "악마에게 판 영혼 한 칸이 돌아온다", "pk_soul", 0, () =>
                        { done(); Items.soulDebt--; Items.Rebuild(); Player.Heal(2); Fx.Burst(G.PC, Pal.Cyan, 28, 140); Hud.Banner("영혼을 되찾았다", "최대 영혼 +1칸"); }, null, "최대 영혼 +1칸", RedeemCost));
                    if (G.P.hp > 2)
                        opts.Add(Offer("영혼 한 칸을 맡긴다", "골드 " + PawnGold + "개 · 지금 영혼에서 한 칸을 뗀다", "ui_gold", 0, () =>
                        { done(); G.P.hp -= 2; G.P.blood += PawnGold; Cam.Shake(2); Fx.Burst(G.PC, Pal.Gold, 20, 120); Hud.Banner("거래 완료", "골드 +" + PawnGold); }, "영혼 -1칸", "골드 " + PawnGold));
                    opts.Add(Offer("먼지 쌓인 타로를 산다", "무슨 카드인지는 사 봐야 안다", "pk_tarot", 0, () =>
                    { done(); Items.Give("tarot", null); Fx.Burst(G.PC, new Color(.7f, .45f, 1), 18, 120); }, null, "무작위 타로 한 장", PawnTarot));
                    break;
                case "scale": // tarot is scarce: the pack takes every coin; the other pan takes a soul for a rare item
                    {
                        int all = Mathf.Max(SCALE_MIN, G.P.blood);
                        opts.Add(Offer("골드를 전부 올린다", "타로 3장 중 하나를 고른다", "pk_tarot", 0, () =>
                        { done(); Cam.Shake(2); Fx.Burst(p + Vector2.up * 40, Pal.Gold, 30, 160); Items.OpenTarotPick(); }, "가진 골드 전부 (최소 " + SCALE_MIN + ")", "타로 카드팩", all));
                        if (G.P.hp > 2 && Items.HellLeft(2))
                            opts.Add(Offer("영혼 한 칸을 올린다", "저울이 기운 쪽에 아이템이 놓인다", "pk_soul", 0, () =>
                            { done(); G.P.hp -= 2; Cam.Shake(2); Fx.Burst(G.PC, Pal.Cyan, 20, 120); Props.Spawn("hell", p + Vector2.right * 36, Items.RandomHell(2, min: 2)); Hud.Banner("저울이 기울었다", "영혼 -1칸"); },
                            "영혼 -1칸", "희귀급 이상 아이템"));
                    }
                    break;
                case "angel": // only met while a curse is bound (Fits)
                    {
                        string newest = Items.curses.Last(), cn = Items.Info("curse", newest).name;
                        opts.Add(Offer("사슬을 끊는다", "천사가 저주 하나를 거둬 간다", "icon_curse", 0, () =>
                        {
                            done(); G.P.hp = Mathf.Max(1, G.P.hp - 1); Fx.Burst(p + Vector2.up * 30, new Color(1, .95f, .75f), 30, 160); Cam.Shake(2);
                            Items.curses.Remove(newest); Items.Rebuild(); Hud.Banner("천사가 날아올랐다", cn + " 저주가 풀렸다");
                        }, "성스러운 사슬에 데어 영혼 반 칸", cn + " 해제"));
                        opts.Add(Offer("악마들에게 넘긴다", "골드 " + AngelGold + "개 · 천사가 저주를 남긴다", "ui_gold", 0, () =>
                        {
                            done(); G.P.blood += AngelGold; Fx.Burst(p + Vector2.up * 20, Pal.Gold, 24, 140); Items.Give("curse", null);
                            Hud.Banner("배신의 값", "골드 +" + AngelGold);
                        }, "무작위 저주 하나", "골드 " + AngelGold));
                    }
                    break;
                case "idol": // feed it an item, it spits out one a grade higher; or buy an item with gold
                    // the cheapest item owned below legendary, so reopening cannot pick the sacrifice; only while that next grade still drops
                    string eat = Items.hells.Where(h => Items.Info("hell", h).grade < 4).OrderBy(h => Items.Info("hell", h).grade).FirstOrDefault();
                    int g = eat == null ? 0 : Items.Info("hell", eat).grade + 1;
                    if (eat != null && Items.HellLeft(g))
                    {
                        var food = Items.Info("hell", eat);
                        opts.Add(Offer(food.name + " 먹이기", "삼킨 것보다 한 등급 위의 아이템을 토해 낸다", "icon_hell", 0, () =>
                        {
                            done(); Items.hells.Remove(eat); Items.Rebuild(); Cam.Shake(3); Fx.Burst(p + Vector2.up * 30, Pal.Ember, 26, 150);
                            Props.Spawn("hell", p + Vector2.right * 36, Items.HellAt(g, min: g)); Hud.Banner("우상이 토해 냈다", food.name + "은(는) 돌아오지 않는다");
                        }, food.name + "을(를) 잃는다", Items.Graded(g, "아이템")));
                    }
                    opts.Add(Offer("금화를 먹인다", "우상이 삼킨 것 중 하나를 뱉는다", "ui_gold", 0, () =>
                    { done(); Fx.Burst(p + Vector2.up * 30, Pal.Gold, 20, 120); Props.Spawn("hell", p + Vector2.right * 36, Items.RandomHell(2)); Hud.Toast("우상이 트림을 했다"); }, null, "무작위 아이템", IdolGold));
                    break;
            }
            Items.OpenChoice(Row(id).n, opts);
        }

        /// The far side of the room from the player: an elite with DUEL_HP times its life; the door stays shut until it falls.
        static void Wake(string[] kinds, Vector2 p, string title)
        {
            won = title; duel = true; hurt = false; ring = p; G.room.cleared = false;
            float side = G.PC.x > G.room.PxW / 2 ? -1 : 1;
            Enemies.SpawnElite(G.Pick(kinds), new Vector2(Mathf.Clamp(G.PC.x + side * DUEL_GAP, 40, G.room.PxW - 40), p.y), DUEL_HP);
        }

        /// One slot pull (the stake is already paid): three reels, read left to right. A crown line ends the machine, so does the last lever.
        static void Pull(int stake, int luck, Vector2 p, Action done)
        {
            pulls++;
            Vector2 top = p + Vector2.up * 40;
            float r = G.Rand, crown = luck == 0 ? .08f : .2f;
            if (r < crown)
            {
                done(); Props.Spawn("hell", p, Items.RandomHell(2, min: 2)); Cam.Shake(4);
                Fx.Burst(top, Pal.Gold, 40, 200, .8f, 3); Hud.Banner("잭팟!", "왕관 · 왕관 · 왕관"); return;
            }
            if (r < crown + .3f) { G.P.blood += 2 * stake; Fx.Burst(top, Pal.Gold, 24, 160); Hud.Banner("동전 · 동전 · 동전", "골드 +" + 2 * stake); }
            else if (r < crown + .45f) { Player.Heal(2 + 2 * luck); Fx.Burst(G.PC, Pal.Cyan, 20, 120); Hud.Banner("영혼 · 영혼 · 영혼", "영혼 " + (1 + luck) + "칸 회복"); }
            else if (r < crown + .6f) { Fx.Burst(top, Pal.Ember, 24, 160); Hud.Banner("해골 · 해골 · 해골", "기계가 이를 드러냈다"); Player.Hurt(1, top); }
            else Hud.Toast(G.Pick(new[] { "왕관 · 동전 · 해골 ... 꽝", "영혼 · 해골 · 동전 ... 꽝", "동전 · 동전 · 해골 ... 아깝다" }));
            if (pulls >= SLOT_PULLS) { done(); Hud.Toast("슬롯머신이 연기를 뿜으며 멈췄다"); }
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
            if (hurt) { Props.DropBlood(ring + Vector2.up * 8, DUEL_GOLD); Hud.Banner(won, "상처를 입어 골드 " + DUEL_GOLD + "개뿐"); return; }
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
        static readonly Color BONE = new(.92f, .88f, .78f), SOOT = new(.07f, .04f, .06f);
        /// A small grinning skull centred at c (slot reels and crest).
        static void Skull(Vector2 c, int layer, Color bone)
        {
            Art.Disc(c + Vector2.up, 3.5f, bone, layer); Art.Rect(new Rect(c.x - 2, c.y - 3, 4, 2), bone, layer);
            Art.Rect(new Rect(c.x - 2, c.y, 1.5f, 1.5f), SOOT, layer + 1); Art.Rect(new Rect(c.x + .5f, c.y, 1.5f, 1.5f), SOOT, layer + 1);
        }

        /// The skull slot machine: a gilded cabinet on a plinth, a skull crest, three spinning reels (coin, soul, skull), a lever and spilt coins.
        static void DrawSlot(Vector2 p, float t, bool used)
        {
            Color body = used ? SPENT : new Color(.45f, .1f, .14f), trim = used ? SPENT : Pal.Gold;
            Art.Rect(new Rect(p.x - 19, p.y, 38, 5), SOOT, 9);                                   // plinth
            Art.Rect(new Rect(p.x - 16, p.y + 5, 32, 40), body, 9);                               // cabinet
            Art.Rect(new Rect(p.x - 16, p.y + 5, 32, 2), trim, 10); Art.Rect(new Rect(p.x - 16, p.y + 43, 32, 2), trim, 10);
            Art.Rect(new Rect(p.x - 16, p.y + 5, 2, 40), trim, 10); Art.Rect(new Rect(p.x + 14, p.y + 5, 2, 40), trim, 10);
            Art.Rect(new Rect(p.x - 12, p.y + 10, 24, 6), SOOT, 10); Art.Rect(new Rect(p.x - 3, p.y + 12, 6, 1), trim, 11); // coin tray and slot
            Art.Rect(new Rect(p.x - 12, p.y + 21, 24, 14), SOOT, 10);                              // reel window
            for (int i = 0; i < 3; i++)
            {
                Vector2 c = p + new Vector2(-8 + i * 8, 28);
                int face = used ? 2 : Mathf.FloorToInt(t * (5 + i) + i * 1.7f) % 3; // the reels run at different speeds
                if (face == 0) Art.Disc(c, 3, Pal.Gold, 11);
                else if (face == 1) Art.Disc(c, 3, Pal.Cyan, 11);
                else Skull(c, 11, used ? SPENT : BONE);
            }
            Skull(p + new Vector2(0, 51), 11, used ? SPENT : BONE);                               // the crest
            Art.Rect(new Rect(p.x - 8, p.y + 45, 16, 2), trim, 10);
            Vector2 knob = p + (used ? new Vector2(22, 22) : new Vector2(21, 42 + Mathf.Round(Mathf.Sin(t * 3)))); // pulled down once spent
            Art.Line(p + new Vector2(16, 24), knob, 2, trim, 9); Art.Disc(knob, 3, used ? SPENT : Pal.Ember, 10);
            if (used) return;
            for (int i = 0; i < 3; i++) Art.Disc(p + new Vector2(-24 + i * 4, 2 + (i == 1 ? 2 : 0)), 2, Pal.Gold, 10); // coins spilt at its foot
            Art.Glow(p + Vector2.up * 28, 20, Pal.Gold.A(.25f), 11);
        }

        /// The sealed coffin on trestles: chains and a gold cross while it is shut, the lid knocking from inside; once opened the lid leans on the floor.
        static void DrawCoffin(Vector2 p, float t, bool used)
        {
            Color wood = used ? SPENT : new Color(.3f, .19f, .17f), dark = new Color(.15f, .08f, .09f), chain = new Color(.55f, .55f, .6f);
            Art.Rect(new Rect(p.x - 20, p.y, 4, 9), dark, 9); Art.Rect(new Rect(p.x + 16, p.y, 4, 9), dark, 9); // trestles
            Art.Rect(new Rect(p.x - 26, p.y + 9, 52, 12), dark, 9); Art.Rect(new Rect(p.x - 25, p.y + 10, 50, 10), wood, 9);
            for (int s = -1; s <= 1; s += 2) // a candle at each end
            {
                Art.Rect(new Rect(p.x + s * 34 - 1, p.y, 3, 9), BONE, 9);
                if (!used) { Art.Disc(p + new Vector2(s * 34 + .5f, 11), 1.5f, Pal.Gold, 10); Rooms.Fire(p + new Vector2(s * 34, 12), 3 + s, .35f); }
            }
            if (used)
            {
                Art.Rect(new Rect(p.x - 23, p.y + 19, 46, 2), SOOT, 10);                         // the empty box
                Art.Line(p + new Vector2(28, 0), p + new Vector2(44, 26), 5, wood, 8);             // the lid leant against the wall
                return;
            }
            float knock = G.Blink(t, .6f) && G.Blink(t, 9) ? 1 : 0;                               // bursts of knocking
            var lid = new Rect(p.x - 27, p.y + 21 + knock, 54, 5);
            Art.Rect(lid, new Color(.4f, .26f, .22f), 10);
            Art.Rect(new Rect(p.x - 1, lid.y - 9, 2, 13), Pal.Gold, 11); Art.Rect(new Rect(p.x - 4, lid.y - 2, 8, 2), Pal.Gold, 11); // cross
            for (int s = -1; s <= 1; s += 2) Art.Line(p + new Vector2(s * 14, 9), p + new Vector2(s * 10, lid.yMax - p.y), 1, chain, 11);
        }

        /// The underworld pawnshop: the hooded broker (tinted green) behind a counter with a soul in a jar, a coin stack, a tarot card and a barrel.
        static void DrawPawn(Vector2 p, float t, bool used, bool flip)
        {
            if (!used) Art.Sprite("npc_broker", Art.Anim("npc_broker", 2, t), p + Vector2.up * 4, flip, 9, new Color(.55f, .95f, .65f));
            Art.Sprite("barrel", 0, p + new Vector2(32, 0), false, 9);
            Art.Rect(new Rect(p.x - 26, p.y, 52, 15), new Color(.22f, .13f, .11f), 10);          // counter
            Art.Rect(new Rect(p.x - 28, p.y + 15, 56, 3), new Color(.4f, .26f, .18f), 10);
            Art.Rect(new Rect(p.x - 22, p.y + 4, 44, 1), new Color(.32f, .2f, .15f), 11);
            for (int i = 0; i < 3; i++) Art.Rect(new Rect(p.x - 20, p.y + 18 + i * 2, 7, 2), i % 2 == 0 ? Pal.Gold : new Color(.8f, .6f, .25f), 11); // coin stack
            Art.Rect(new Rect(p.x - 8, p.y + 18, 7, 10), new Color(.35f, .2f, .45f), 11); Art.Rect(new Rect(p.x - 7, p.y + 19, 5, 8), new Color(.75f, .6f, .95f), 11); // a tarot card
            var jar = new Rect(p.x + 8, p.y + 18, 11, 13);
            Art.Rect(jar, new Color(.6f, .85f, 1, .22f), 11); Art.Rect(new Rect(jar.x - 1, jar.yMax, 13, 2), new Color(.4f, .3f, .25f), 11);
            if (used) return;
            var soul = jar.center + Vector2.up * Mathf.Round(Mathf.Sin(t * 3));
            Art.Disc(soul, 3, Pal.Cyan, 12); Art.Glow(soul, 14, Pal.Cyan.A(.35f), 12);
        }

        /// The scale of judgement: a brass balance on a plinth, a coin pan and a soul pan see-sawing; level and grey once used.
        static void DrawScale(Vector2 p, float t, bool used)
        {
            Color brass = used ? SPENT : Pal.Gold, stone = new(.25f, .2f, .24f);
            Art.Rect(new Rect(p.x - 14, p.y, 28, 6), stone, 9); Art.Rect(new Rect(p.x - 2, p.y + 6, 4, 44), brass, 9);
            float tilt = used ? 0 : .18f * Mathf.Sin(t * 1.3f);
            Vector2 top = p + Vector2.up * 50, arm = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt)) * 22;
            Art.Line(top - arm, top + arm, 2, brass, 10); Art.Disc(top, 3, brass, 11);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 end = top + arm * s, pan = end + Vector2.down * 18;
                Art.Line(end, pan + Vector2.left * 6, 1, brass.A(.8f), 9); Art.Line(end, pan + Vector2.right * 6, 1, brass.A(.8f), 9);
                Art.Rect(new Rect(pan.x - 8, pan.y - 2, 16, 2), brass, 10);
                if (used) continue;
                if (s < 0) { Art.Disc(pan + new Vector2(-2, 2), 2, Pal.Gold, 11); Art.Disc(pan + new Vector2(2, 2), 2, Pal.Gold, 11); Art.Disc(pan + new Vector2(0, 4), 2, Pal.Gold, 11); }
                else { Art.Disc(pan + Vector2.up * 4, 3, Pal.Cyan, 11); Art.Glow(pan + Vector2.up * 4, 12, Pal.Cyan.A(.35f), 11); }
            }
        }

        /// The chained angel: the angel boss's idle, greyed and kneeling between two posts, chains from each post to its arms.
        static void DrawAngel(Vector2 p, float t, bool used, bool flip)
        {
            Color chain = new(.6f, .6f, .66f), post = new(.2f, .14f, .16f);
            for (int s = -1; s <= 1; s += 2) Art.Rect(new Rect(p.x + s * 34 - 2, p.y, 5, 46), post, 8);
            if (used) { for (int s = -1; s <= 1; s += 2) Art.Line(p + new Vector2(s * 34, 40), p + new Vector2(s * 26, 6), 1, chain, 9); return; } // broken chains hang loose
            if (Art.Has("boss_angel_idle")) Art.Sprite("boss_angel_idle", Art.Anim("boss_angel_idle", 2, t), p, flip, 9, new Color(.85f, .85f, .95f));
            else { Art.Rect(new Rect(p.x - 5, p.y, 10, 26), new Color(.9f, .9f, .95f), 9); Art.Disc(p + Vector2.up * 31, 5, new Color(.95f, .9f, .8f), 9); }
            float sag = Mathf.Round(Mathf.Sin(t * 1.5f));
            for (int s = -1; s <= 1; s += 2) Art.Line(p + new Vector2(s * 34, 40), p + new Vector2(s * 9, 22 + sag), 1, chain, 11);
            Art.Glow(p + Vector2.up * 44, 22, new Color(1, .95f, .7f, .25f), 10); // a dimmed halo
        }

        /// The gluttonous idol: a squat red stone god with a gaping, glowing maw and coins spilt at its feet.
        static void DrawIdol(Vector2 p, float t, bool used)
        {
            Color stone = used ? SPENT : new Color(.42f, .16f, .14f), dark = new(.2f, .07f, .07f);
            Art.Rect(new Rect(p.x - 18, p.y, 36, 6), SOOT, 9);
            Art.Rect(new Rect(p.x - 15, p.y + 6, 30, 26), stone, 9); Art.Rect(new Rect(p.x - 15, p.y + 6, 30, 3), dark, 10); // belly
            Art.Disc(p + Vector2.up * 40, 12, stone, 9);                                                                   // head
            for (int s = -1; s <= 1; s += 2) Art.Rect(new Rect(p.x + s * 10 - 2, p.y + 50, 4, 6), stone, 9);                 // horns
            var maw = new Rect(p.x - 7, p.y + 31, 14, 7 + (used ? 0 : Mathf.Round(1 + Mathf.Sin(t * 2.5f))));
            Art.Rect(maw, SOOT, 10);
            for (int s = -1; s <= 1; s += 2) Art.Disc(p + new Vector2(s * 5, 44), 2, used ? SPENT : Pal.Ember, 11);       // eyes
            if (used) return;
            Art.Glow(maw.center, 14, Pal.Ember.A(.35f), 11);
            for (int i = 0; i < 4; i++) Art.Disc(p + new Vector2(-22 + i * 13, 2 + (i % 2)), 2, Pal.Gold, 10);
        }

        public static void Draw(string id, Vector2 p, float t, bool used, bool near)
        {
            Color tint = used ? SPENT : Color.white;
            bool flip = G.P.b.p.x < p.x;
            if (!used) // each stranger brings its own light
                Art.Light(p + Vector2.up * 26, 110, (id switch { "devil" => new Color(1, .25f, .2f), "duel" => new Color(1, .45f, .3f), "mirror" => new Color(.7f, .45f, 1), "vault" or "slot" => new Color(1, .83f, .42f), "coffin" => new Color(.6f, .5f, .75f), "pawn" => new Color(.45f, 1, .6f), "scale" => Pal.Gold, "angel" => new Color(1, .95f, .75f), "idol" => Pal.Ember, _ => Pal.Cyan }).A(.75f));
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
                case "slot": DrawSlot(p, t, used); break;
                case "coffin": DrawCoffin(p, t, used); break;
                case "pawn": DrawPawn(p, t, used, flip); break;
                case "scale": DrawScale(p, t, used); break;
                case "angel": DrawAngel(p, t, used, flip); break;
                case "idol": DrawIdol(p, t, used); break;
            }
            if (!used && near) Art.Text(p + Vector2.up * 84, Row(id).line, Color.white, 12, true);
        }
    }
}
