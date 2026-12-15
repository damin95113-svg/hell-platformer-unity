// Items: the build. Relic table, 22 tarot (+reversed with a paired curse), hell items, curses, rift boosts,
// the Stats rebuild, the pick modal data and the broker's stock. Ported from card-dungeon-unity Relics.cs / ItemCards.cs / Rift.cs
// (plan v1 numbers kept). Weapons.cs reads Items.S and the helpers here to fire.
// Icon frames: icon_relic = RELICS order, icon_hell = HELL order,
// icon_curse = the frame column of CURSES
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Hell
{
    public class Stats
    {
        // multipliers unless noted; rebuilt by Items whenever the build changes
        public float dmg = 1, atkSpd = 1, moveSpd = 1, shotSpd = 1, size = 1, crit = .05f, critMul = 2, invMul = 1, bloodMul = 1, dashCdMul = 1;
        public int airJumps = 1;       // extra jumps in the air
        public float range = 1, soulDropMul = 1, shopMul = 1; // shopMul: broker and rift prices
        public int spread, extra, rear, bounce, pierce;       // tarot shape changes (Weapons translates them per relic kind)
        public float homing, chain, knock, burn; public bool split;
        // hell item numbers Weapons reads: burn length (s), burn damage factor, burn chance per hit, wire chance, lightning damage factor, chain hops
        public float burnTime = 3, burnMul = 1, burnProc, wireProc, zapMul = 1; public int hops = 1;
    }
    public class Option
    {
        public string kind;            // "tarot" | "relic" | "hell" | "rift" | "shop" | "active"
        public string id, name, desc, curse, gain; // curse = name and price of the curse that comes with a card, gain = what that curse pays; or null
        public string sheet; public int frame; // icon (may be missing)
        public int grade;              // 1-4 = 일반/희귀/영웅/전설 (0 = no grade)
        public bool reversed;          // tarot only: reversed card (draw the cursed card face)
        public int price;              // 0 = free
        public Action take;            // what Items.Choose runs (Hud never calls this)
    }
    public static class Items
    {
        public static Stats S = new();
        public static string relicId = "light"; public static int relicUp = 1;   // equipped relic and its rift stage 1-4
        public const int UP_MAX = 4;                                              // the complete form
        public static int relicLv = 1;                                            // floor it was found on: +30% damage per level
        public static readonly List<string> relicMods = new();                    // rift boosts on the equipped relic (RELIC_MODS ids)
        // the benched relic (Q swaps it with the active one); benchId null = empty slot
        public static string benchId; public static int benchUp = 1, benchLv = 1; public static readonly List<string> benchMods = new();
        public const float SWAP_CD = 1; public static float swapCd;               // seconds left before Q works again
        public static int soulDebt;                                              // whole souls sold to the devil this run (Events)
        public static int shards;                                                 // 조각: second currency from passed / replaced relics, spent at the statue (OpenForge)
        public static readonly List<string> tarots = new(), hells = new(), curses = new(); // owned ids (duplicates = stacks)
        public static readonly List<string> tarotRev = new();                     // the reversed copies (also listed in tarots)
        // the pick modal (G.modal == "pick"): Hud draws `pick`, the player chooses with Choose(i)
        public static readonly List<Option> pick = new(); public static string pickTitle = ""; public static bool pickForced; // forced = cannot pass

        /// id -> row index of a table, built once.
        public static Dictionary<string, int> Map<T>(T[] rows, Func<T, string> id) { var d = new Dictionary<string, int>(); for (int i = 0; i < rows.Length; i++) d[id(rows[i])] = i; return d; }
        /// Row index, or -1 for an unknown id.
        public static int Ix(Dictionary<string, int> d, string id) => id != null && d.TryGetValue(id, out int i) ? i : -1;

        // id, name, style, description, cooldown multiplier, damage multiplier, colour,
        // kind for the tarot translation table (shot / laser / zone / melee), sheet of its shots
        public static readonly (string id, string n, string s, string d, float cd, float dm, string col, string kind, string sheet)[] RELICS =
        {
            ("light", "금빛 초승달", "탄막", "금빛 초승달 칼날을 탄막으로 던진다", 1.2f, 1f, "#ffd23f", "shot", "shot_moon"),
            ("feather", "세라핌의 깃털", "산탄", "빛 깃털 다섯 개를 부채꼴로 흩뿌린다", 1.35f, .5f, "#fff2b0", "shot", "shot_feather"),
            ("halo", "천사의 고리", "레이저", "조준한 방향을 꿰뚫는 레이저", 1.2f, 1f, "#9be7ff", "laser", "shot_card"),
            ("lance", "롱기누스의 창", "저격", "느리지만 무겁게 꿰뚫는 창", 1.7f, 2.4f, "#ffd166", "shot", "shot_lance"),
            ("censer", "성스러운 향로", "장판", "조준한 곳에 타오르는 빛 장판", 1.8f, .32f, "#ffb347", "zone", "shot_card"),
            ("bell", "심판의 종", "주변 파동", "내 주변에 빛의 파동을 울린다", 1.4f, 1.5f, "#e8f6ff", "zone", "shot_card"),
            ("sword", "대천사의 검", "근접", "앞을 크게 벤다. 적 탄도 지운다", 1.3f, 2f, "#ffffff", "melee", "shot_card"),
            ("cherub", "케루빔의 눈", "소환", "주위를 도는 눈이 가까운 적을 쏜다", 1f, .45f, "#ffe9a8", "shot", "shot_light"),
            ("water", "성수 병", "투척", "던지면 터지는 성수 병", 1.5f, 1.7f, "#8fd8ff", "zone", "shot_water"),
            ("shield", "미카엘의 방패", "반사", "앞을 밀치고 적 탄을 되받아친다", 1.2f, 1.4f, "#ffd98a", "melee", "shot_card"),
            ("harp", "천상의 하프", "튕김", "벽에 튕기며 커지는 음파 고리", 1.2f, .9f, "#c9b6ff", "shot", "shot_ring"),
            ("trumpet", "가브리엘의 나팔", "차지", "눌렀다 떼면 충격파, 오래 모을수록 강하다", .8f, 1f, "#ffe08a", "laser", "shot_card"),
            ("daggers", "쌍검", "근접 연격", "1타로 짧게 파고들고 3타째에 제자리에서 두 검을 교차해 벤다", .39f, 1f, "#aeeaff", "melee", null),
            ("maul", "대형 철퇴", "근접 강타", "잠시 모아 적을 밀어낸다. 벽에 부딪히면 추가 피해", .82f, 1f, "#ffce79", "melee", null),
        };
        static readonly Dictionary<string, int> RI = Map(RELICS, r => r.id);
        static readonly Color[] RELIC_COL = RELICS.Select(r => ColorUtility.TryParseHtmlString(r.col, out var c) ? c : Color.white).ToArray();
        static int RelicI(string id) => Mathf.Max(0, Ix(RI, id)); // an unknown id reads as the first relic
        public static (string id, string n, string s, string d, float cd, float dm, string col, string kind, string sheet) Relic(string id) => RELICS[RelicI(id)];
        public static Color Col(string id) => RELIC_COL[RelicI(id)];
        /// Relic kind for the tarot translation table: shot / laser / zone / melee.
        public static string KindOf(string id) => Relic(id).kind;
        public static string RK => KindOf(relicId);

        // 22 major arcana: id, name, class (one per class in a pack), stack cap,
        // number card (a reversed copy adds +1 to the count), the fixed curse of its reversed copy
        static readonly (string id, string n, string cls, int cap, bool num, string curse)[] TAROT =
        {
            ("fool", "바보", "특수", 1, false, "tax"), ("magician", "마법사", "크기", 3, false, "rust"), ("priestess", "여사제", "적중", 1, false, "dark"),
            ("empress", "여황제", "처치", 2, false, "grudge"), ("emperor", "황제", "수", 3, true, "tax"), ("hierophant", "교황", "궤적", 2, false, "thirteen"),
            ("lovers", "연인", "궤적", 2, false, "myopia"), ("chariot", "전차", "움직임", 1, false, "thirteen"), ("strength", "힘", "적중", 1, false, "rust"),
            ("hermit", "은둔자", "궤적", 2, false, "dark"), ("wheel", "운명의 수레바퀴", "특수", 1, false, "prey"), ("justice", "정의", "방어", 1, false, "crack"),
            ("hanged", "매달린 남자", "리듬", 1, false, "rust"), ("death", "죽음", "적중", 3, false, "crack"), ("temperance", "절제", "리듬", 1, false, "tax"),
            ("devil", "악마", "저주", 1, false, "prey"), ("tower", "탑", "리듬", 2, false, "grudge"), ("star", "별", "수", 3, true, "myopia"),
            ("moon", "달", "소환", 2, false, "dark"), ("sun", "태양", "소환", 2, false, "grudge"), ("judgement", "심판", "수", 1, true, "myopia"), ("world", "세계", "적중", 1, false, "crack"),
        };
        static readonly Dictionary<string, int> TI = Map(TAROT, t => t.id);
        /// Row of a tarot id (= its cell in the card atlas), or -1.
        public static int TarotIndex(string id) => Ix(TI, id);
        static (string id, string n, string cls, int cap, bool num, string curse) Tarot(string id) => TAROT[TI[id]];
        /// Hanged man on the relics that already charge (trumpet) or wind up (maul): faster charge instead of the hold-and-release shot.
        public static bool Charges => relicId is "trumpet" or "maul";
        /// Upright text for the equipped relic kind; rev = also the reversed card's own boost.
        public static string TarotDesc(string id, bool rev = false)
        {
            string k = RK;
            string up = id switch
            {
                "fool" => "방에 들어갈 때마다 갖지 않은 타로 한 장을 빌려 그 방에서 쓴다",
                "magician" => k == "shot" ? "탄 크기 +25%" : k == "laser" ? "굵기 +25%" : k == "zone" ? "범위 +25%" : "반경 +25%",
                "priestess" => "적중한 적에 3초 표식(받는 피해 +20%), 표식된 적이 죽으면 가까운 적에게 옮겨 간다",
                "empress" => "처치하면 25% 확률로 빛 폭발(공격력 100%)",
                "emperor" => k == "shot" ? "부채꼴 탄 +1" : k == "laser" ? "갈래 +1" : k == "zone" ? "작은 장판 +1" : "베기 각도 +30도",
                "hierophant" => (k == "shot" ? "탄이 지나간 자리" : k == "laser" ? "레이저가 지나간 자리" : k == "zone" ? "장판 테두리" : "베기 궤적") + "에 0.6초 빛 흔적(초당 공격력 30%)",
                "lovers" => k == "shot" ? "벽 튕김 +1" : k == "laser" ? "벽에서 한 번 반사" : k == "zone" ? "장판이 적에게 다가간다" : "튕기는 검기 발사",
                "chariot" => k == "shot" ? "공중에서 공격하면 아래 대각선 탄 +1" : k == "laser" ? "공중에서 공격하면 아래로 짧은 레이저" : k == "zone" ? "공중에서 공격하면 착지 자리에 작은 장판" : "공중 베기 범위 +40%",
                "strength" => "넉백 증가, 벽에 부딪힌 적 공격력 100% 추가 피해",
                "hermit" => k == "shot" ? "유도 탄" : k == "laser" ? "조준 자동 보정" : k == "zone" ? "가까운 적 위치에 생성" : "베기 방향 자동 보정",
                "wheel" => "적중마다 분열·표식·넉백·작은 폭발 중 하나",
                "justice" => k == "shot" ? "탄 1발이 적 탄 1개를 지운다" : k == "laser" ? "닿은 적 탄을 모두 지운다" : k == "zone" ? "장판 안의 적 탄을 지운다" : "적 탄을 벤다, 지운 탄마다 다음 베기 피해 +10%(최대 +50%)",
                "hanged" => Charges ? "충전 속도 +40%" : "눌렀다 떼면 모아 쏜다, 0.6초 모으면 피해 ×2.5·크기 ×1.5",
                "death" => k == "shot" ? "관통 +1" : k == "laser" ? "처치한 자리에서 레이저가 다시 뻗는다" : k == "zone" ? "장판 안에서 죽은 적이 작은 장판을 남긴다" : "처치하면 검기 1개",
                "temperance" => "세 번째 공격마다 피해 ×1.8, 크기 ×1.3",
                "devil" => "저주 하나당 붉은 유도탄 1발(공격력 40%), 가져가면 저주가 붙는다",
                "tower" => (k == "shot" ? "벽·바닥에 닿은 탄이" : k == "laser" ? "레이저 끝이" : k == "zone" ? "장판이 끝날 때" : "벽을 벤 자리가") + " 파편 3개로 부서진다(공격력 30%)",
                "star" => k == "shot" ? "탄 +1" : k == "laser" ? "레이저 +1줄" : k == "zone" ? (relicId == "bell" ? "파동 2연타" : "장판 +1") : "2연속 베기",
                "moon" => "공격마다 50% 확률로 유도 그림자 탄(공격력 50%)",
                "sun" => "머리 위 작은 태양이 1초마다 가까운 적에게 빛줄기(공격력 40%)",
                "judgement" => k == "shot" ? "등 뒤로도 발사" : k == "laser" ? "뒤로도 레이저" : k == "zone" ? (relicId == "bell" ? "파동 범위 +25%" : "내 자리에도 장판") : "360도 베기",
                "world" => k == "shot" ? "명중 시 세 갈래 분열" : k == "laser" ? "끝에서 세 갈래 분기" : k == "zone" ? "끝나면 작은 장판 3개" : "검기 세 갈래",
                _ => "",
            };
            return rev ? up + " · 역방향: " + RevDesc(id) : up;
        }
        /// The reversed card's own boost (the doc's table; extra copies add the upright value on top).
        static string RevDesc(string id) => id switch
        {
            "fool" => "두 장을 빌린다", "magician" => "크기 +45%", "priestess" => "표식 6초, 두 명에게 옮겨 간다",
            "empress" => "확률 45%, 폭발이 한 번 더 이어진다", "emperor" => "장수 +1", "hierophant" => "흔적 1.2초",
            "lovers" => "튕김 +2, 튕길 때마다 피해 +15%", "chariot" => "공중 공격 피해 +30%", "strength" => "벽 충돌 피해 200%, 0.5초 기절",
            "hermit" => "보정 2배", "wheel" => "효과 두 개", "justice" => "지운 탄이 빛 조각이 되어 가까운 적에게 날아간다",
            "hanged" => Charges ? "충전 속도 +70%" : "0.4초 모으면 피해 ×3", "death" => RK == "shot" ? "관통 +2" : "재발동 2번",
            "temperance" => "세 번째마다 피해 ×2.5", "devil" => "유도탄 공격력 70%", "tower" => "파편 5개", "star" => "장수 +1",
            "moon" => "확률 100%", "sun" => "0.6초마다", "judgement" => "위·아래·앞·뒤 네 방향", "world" => "갈라진 공격 피해 ×2",
            _ => "",
        };
        static int Cap(string id) => (id == "death" && RK != "shot" ? 1 : Tarot(id).cap) + (HasHell("thread") ? 1 : 0);
        // tarot strength: kept copies (up to the cap) and how many of them are reversed
        static readonly Dictionary<string, int> tc = new(), rc = new();
        /// Kept copies of a card (a borrowed card counts 1).
        public static float Tc(string id) => tc.TryGetValue(id, out var v) ? v : 0;
        /// Kept reversed copies of a card.
        public static int Rev(string id) => rc.TryGetValue(id, out var v) ? v : 0;
        /// A card's value: the reversed value for each reversed copy, the upright value for every other copy.
        public static float Tv(string id, float up, float rev) => up * (Tc(id) - Rev(id)) + rev * Rev(id);
        /// Whole-number strength for count cards; a reversed number card adds +1, at most one over the cap.
        public static int Num(string id) { int t = (int)Tc(id); return t <= 0 ? 0 : Mathf.Min(Cap(id) + 1, t + (Tarot(id).num ? Rev(id) : 0)); }
        static int Own(string id) => tarots.Count(q => q == id);
        // the fool's cards for this room (not owned: they never show in the build lists)
        static readonly List<string> lent = new();
        /// The fool: a new room lends one card not owned (two with a reversed fool) for that room only.
        public static void Borrow()
        {
            lent.Clear();
            int n = Mathf.RoundToInt(Tv("fool", 1, 2));
            if (n > 0) lent.AddRange(G.Shuffled(TAROT.Where(t => t.id != "fool" && Own(t.id) == 0)).Take(n).Select(t => t.id));
            Rebuild();
            if (lent.Count > 0) Fx.Num(G.P.b.C + Vector2.up * 24, "바보 · " + string.Join(" · ", lent.Select(q => Tarot(q).n)), Pal.Gold);
        }

        // running sums of one Rebuild: additive bonuses (capped at the end) around the Stats being built.
        // hp = max souls in halves; cc = how much of a curse's price is paid (운명 set of 5 halves it)
        class Acc { public Stats s = new(); public float atk, rate, spd, range, shot, size, crit, roll, blood, dmgMul = 1, cc = 1; public int nc, hp; }
        // hell items: id, name, description, tier (grade - 1: 0 일반 / 1 희귀 / 2 영웅 / 3 전설), unique, tag ("" = none), stat change per copy
        // (null = no plain stat: read where it acts, HasHell). Values stack additively.
        // The first 23 rows keep their order (icon_hell frame = row index); new items are appended in the icon atlas order (_art/items/slice_icons.py).
        static readonly (string id, string n, string d, int tier, bool u, string tag, Action<Acc> f)[] HELL =
        {
            ("horn", "부러진 뿔", "공격력 +12%", 0, false, "", a => a.atk += .12f),
            ("ember", "꺼지지 않는 불씨", "공격 속도 +10%", 0, false, "", a => a.rate += .1f),
            ("hoof", "지옥마의 편자", "이동 속도 +10%", 0, false, "그림자", a => a.spd += .1f),
            ("eye", "박쥐의 눈", "사거리 +25%", 0, false, "", a => a.range += .25f),
            ("wing", "그을린 날개", "탄속 +25%, 탄 크기 +5%", 0, false, "", a => { a.shot += .25f; a.size += .05f; }),
            ("fang", "독사의 송곳니", "치명타 +8%", 0, false, "", a => a.crit += .08f),
            ("tail", "임프의 꼬리", "구르기 재사용 -15%", 0, false, "그림자", a => a.roll += .15f),
            ("pouch", "해진 금화 주머니", "골드 획득 +30%", 0, false, "탐욕", a => a.blood += .3f),
            ("lamp", "영혼 등잔", "영혼이 떨어질 확률 2배", 0, false, "피", a => a.s.soulDropMul *= 2),
            ("leash", "지옥견의 목줄", "최대 영혼 +1칸, 영혼 1칸 회복", 1, true, "피", a => a.hp += 2),
            ("chalice", "피의 성배", "영혼이 절반 이하일 때 피해 +45%", 1, true, "피", null),
            ("die13", "망자의 주사위", "13번째 공격마다 피해 4배", 1, true, "운명", null),
            ("twins", "쌍둥이 묘비", "타로 두 장마다 공격 속도 +10%(최대 +30%)", 1, true, "운명", a => a.rate += .1f * Mathf.Min(3, tarots.Count / 2)),
            ("thorns", "가시 갑옷", "피격되면 주변 적에게 공격력 150%", 1, true, "철벽", null),
            ("cloak", "그림자 망토", "구르기 후 1초 동안 피해 +35%", 1, true, "그림자", null),
            ("vamp", "흡혈 송곳니", "처치하면 3% 확률로 영혼 반 칸", 1, true, "피", null),
            ("hourglass", "깨진 모래시계", "방에 들어가면 4초 동안 공격 속도 +50%", 1, true, "사냥", null),
            ("archhorn", "대악마의 뿔", "공격력 +50%, 최대 영혼 -1칸", 3, true, "사냥", a => { a.atk += .5f; a.hp -= 2; }),
            ("crown", "죄인의 왕관", "저주 하나당 공격력 +15%, 공격 속도 +5%", 2, true, "운명", a => { a.atk += .15f * a.nc; a.rate += .05f * a.nc; }),
            ("maw", "탐욕의 아귀", "가진 골드 10개당 공격력 +2%(최대 +30%)", 1, true, "탐욕", a => a.atk += Mathf.Min(.3f, .02f * (G.P.blood / 10))),
            ("fallen", "타락한 후광", "성물 강화 비용 -30%(균열 골드와 천사상 조각 모두)", 2, true, "탐욕", null),
            ("heart", "지옥불 심장", "영혼 1칸 이하일 때 모든 공격에 화상, 무적 시간 2배", 2, true, "불꽃", a => { if (G.P.hp <= 2) a.s.invMul *= 2; }),
            ("receipt", "브로커의 영수증", "상점·제단·균열 비용 -30%", 2, true, "탐욕", a => a.s.shopMul *= .7f),
            // ---- new 일반 ----
            ("sulfur", "유황 가루", "적중하면 10% 확률로 2초 화상(초당 공격력 20%)", 0, false, "불꽃", a => a.s.burnProc += .1f),
            ("soot", "숯검댕 장갑", "화상 피해 +30%", 0, false, "불꽃", a => a.s.burnMul += .3f),
            ("kindling", "마른 장작", "화상 지속 +1초", 0, false, "불꽃", a => a.s.burnTime += 1),
            ("wire", "구리 철사", "적중하면 10% 확률로 연쇄 번개(공격력 50%, 2명까지 튕김)", 0, false, "번개", a => a.s.wireProc += .1f),
            ("stormjar", "폭풍 병", "번개 피해 +30%", 0, false, "번개", a => a.s.zapMul += .3f),
            ("staticfur", "정전기 털", "치명타 +5%, 치명타가 나면 작은 스파크(공격력 20%)", 0, false, "번개", a => a.crit += .05f),
            ("bloodbag", "피주머니", "방을 클리어하면 10% 확률로 영혼 반 칸", 0, false, "피", null),
            ("bandage", "붕대 조각", "층이 바뀔 때 영혼 반 칸 회복", 0, false, "피", null),
            ("smoke", "연기 주머니", "구르기를 시작한 자리에 작은 연막, 닿은 적 탄을 지운다", 0, false, "그림자", null),
            ("coupon", "할인 쿠폰", "상점 가격 -10%", 0, false, "탐욕", a => a.s.shopMul *= .9f),
            ("luckycoin", "행운 동전", "상자에서 나오는 골드 2배", 0, false, "탐욕", null),
            ("nail", "저주받은 못", "저주 하나당 치명타 +4%", 0, false, "운명", a => a.crit += .04f * a.nc),
            ("blackcandle", "검은 초", "저주가 하나라도 있으면 이동 속도 +10%", 0, false, "운명", a => { if (a.nc > 0) a.spd += .1f; }),
            ("sleeve", "카드 소매", "상점 타로팩 가격 -30%", 0, false, "운명", null),
            ("trophy", "사냥 기념패", "정예에게 주는 피해 +20%", 0, false, "사냥", null),
            ("musk", "피 냄새 향수", "처치 기세 최대 중첩 +2(기본 3번)", 0, false, "사냥", null),
            ("whistle", "사냥꾼의 휘파람", "방에 들어가면 가장 가까운 적 하나에 5초 표식(받는 피해 +20%)", 0, false, "사냥", null),
            ("scab", "딱지", "피격 후 무적 시간 +25%", 0, false, "철벽", a => a.s.invMul *= 1.25f),
            ("thornneck", "가시 목걸이", "몸에 닿은 적에게 0.5초마다 공격력 30%", 0, false, "철벽", null),
            ("buckle", "철 버클", "피격되면 주변의 적 탄을 지운다", 0, false, "철벽", null),
            // ---- new 희귀 ----
            ("brand", "낙인 인두", "화상 중인 적에게 주는 피해 +25%", 1, true, "불꽃", null),
            ("ash", "화장터 재", "화상 중에 죽은 적이 폭발한다(공격력 60%)", 1, true, "불꽃", null),
            ("wick", "촛농 심지", "구르기가 끝난 자리에 1.5초 불길(초당 공격력 40%)", 1, true, "불꽃", null),
            ("rod", "피뢰침", "5번째 공격마다 가장 가까운 적에게 낙뢰(공격력 150%)", 1, true, "번개", null),
            ("staticcloak", "정전기 망토", "구르기가 끝나면 주변 적 3명에게 번개(공격력 80%)", 1, true, "번개", null),
            ("conductor", "도체 사슬", "연쇄 번개가 한 명 더 튕긴다", 1, true, "번개", a => a.s.hops += 1),
            ("batwing", "박쥐 날개뼈", "공중 점프 +1", 1, true, "그림자", a => a.s.airJumps += 1),
            ("afterimage", "잔상", "구르기로 적을 통과하면 그 적에게 공격력 100%", 1, true, "그림자", null),
            ("interest", "이자 장부", "층이 바뀔 때 가진 골드의 15%를 받는다(최대 30)", 1, true, "탐욕", null),
            ("bounty", "현상금 쪽지", "정예를 잡으면 골드 15와 영혼 반 칸", 1, true, "탐욕", null),
            ("mirror", "거울 조각", "역방향 타로 한 장당 공격력 +8%", 1, true, "운명", a => a.atk += .08f * tarotRev.Count),
            ("orb", "점술가의 구슬", "타로팩에서 4장 중 하나를 고른다", 1, true, "운명", null),
            ("bonesaw", "뼈톱", "체력 30% 이하인 적에게 주는 피해 +30%", 1, true, "사냥", null),
            ("firstblood", "첫 피", "방에서 처음 맞히는 공격의 피해 3배", 1, true, "사냥", null),
            ("ward", "수호 부적", "방마다 첫 피격을 막는다", 1, true, "철벽", null),
            ("parry", "되받아치기 장갑", "적 탄을 지울 때마다 공격력 50% 빛탄을 되쏜다", 1, true, "철벽", null),
            // ---- new 영웅 ----
            ("furnace", "지옥 아궁이", "화상이 3번까지 겹친다(겹친 만큼 피해)", 2, true, "불꽃", null),
            ("stormcrown", "뇌운 왕관", "연쇄 번개에 맞은 적이 0.4초 기절(보스 제외)", 2, true, "번개", null),
            ("overload", "과부하 심장", "치명타가 나면 반드시 연쇄 번개", 2, true, "번개", null),
            ("martyr", "순교자의 가시관", "피격될 때마다 그 방에서 피해 +10%(최대 +50%)", 2, true, "피", a => a.atk += .1f * Mathf.Min(5, martyrN)),
            ("pact", "피의 계약서", "최대 영혼 -1칸. 영혼을 회복할 때마다 주변 폭발(공격력 200%)", 2, true, "피", a => a.hp -= 2),
            ("paper", "종이 한 장", "적 탄이 닿기 직전에 구르면 2초 동안 공격 속도 +40%", 2, true, "그림자", null),
            ("twinshadow", "쌍둥이 그림자", "구르기를 2번까지 모아 둔다", 2, true, "그림자", null),
            ("goldarmor", "금화 갑옷", "방마다 한 번, 피격 대신 골드 15를 잃는다", 2, true, "탐욕", null),
            ("thread", "운명의 실", "모든 타로의 최대 장수 +1", 2, true, "운명", null),
            ("axe", "처형인의 도끼", "체력 10% 이하인 일반 적은 즉시 쓰러진다", 2, true, "사냥", null),
            ("headhunter", "우두머리 사냥꾼", "보스에게 주는 피해 +25%. 보스가 격노하면 3초 동안 공격 속도 +50%", 2, true, "사냥", null),
            ("scales", "심판의 천칭", "피격되면 2초 동안 적 탄 속도 ×0.4", 2, true, "철벽", null),
            ("maiden", "철의 처녀", "최대 영혼 +2칸, 이동 속도 -10%", 2, true, "철벽", a => { a.hp += 4; a.spd -= .1f; }),
            // ---- new 전설 ----
            ("throne", "타오르는 왕좌", "모든 공격이 화상을 입히고, 화상 피해도 치명타가 터진다", 3, true, "불꽃", a => a.s.burn += .2f),
            ("trident", "푸르푸르의 삼지창", "모든 적중이 연쇄 번개를 일으키고, 번개 피해 +50%", 3, true, "번개", a => a.s.zapMul += .5f),
            ("devourer", "영혼 포식자", "처치 20번마다 최대 영혼 +반 칸(한 런에 최대 +3칸)", 3, true, "피", a => a.hp += devourN),
            ("shadowlord", "그림자 군주의 발자국", "처치하면 구르기가 바로 돌아오고, 구르기가 끝날 때마다 성물 공격이 한 번 나간다", 3, true, "그림자", null),
            ("greedking", "탐욕왕의 왕관", "골드 5개를 쓸 때마다 그 층 동안 공격력 +1%(최대 +60%)", 3, true, "탐욕", a => a.atk += .01f * greedN),
            ("corruptgrail", "타락의 성배", "저주 칸이 5칸이 되고, 저주가 4개 이상이면 모든 피해 ×1.5", 3, true, "운명", a => { if (a.nc >= 4) a.dmgMul *= 1.5f; }),
            ("ledger", "학살자의 장부", "피격 없이 방을 클리어할 때마다 그 층 동안 공격력 +8%(최대 +40%). 피격되면 쌓인 값의 절반을 잃는다", 3, true, "사냥", a => a.atk += .08f * ledgerN),
            ("featherguard", "타락천사의 깃털 방패", "4초마다 보호막 1겹(최대 1겹). 보호막이 깨지면 주변 폭발(공격력 300%)", 3, true, "철벽", null),
        };
        static readonly Dictionary<string, int> HI = Map(HELL, h => h.id);
        public static readonly string[] TAGS = { "불꽃", "번개", "피", "그림자", "탐욕", "운명", "사냥", "철벽" };
        // run counters the item lambdas read (Weapons and Items move them): martyr hits this room, devourer half souls, ledger steps, greed steps this floor
        internal static int martyrN, devourN, devourK, ledgerN, greedN, greedSpent, lastFloor, freeFloor;
        static readonly Dictionary<string, int> setN = new();
        /// Distinct owned items of a tag.
        public static int SetN(string tag) => setN.TryGetValue(tag, out int n) ? n : 0;
        /// True once `need` (3 or 5) distinct items of the tag are owned.
        public static bool Set(string tag, int need) => SetN(tag) >= need;
        public static string TagOf(string id) => Ix(HI, id) is int i && i >= 0 ? HELL[i].tag : "";
        /// Copies of a hell item owned (common items stack).
        public static int Count(string id) => hells.Count(h => h == id);
        /// Set bonus lines by tag, for the item card and the Tab screen.
        public static readonly Dictionary<string, (string three, string five)> SETS = new()
        {
            ["불꽃"] = ("화상 지속 +1초", "화상 중에 죽은 적의 불이 가까운 적 2명에게 옮겨붙는다"),
            ["번개"] = ("연쇄 번개 확률 +15%", "연쇄 번개가 2명 더 튕긴다"),
            ["피"] = ("최대 영혼 +1칸", "보스를 잡으면 영혼이 가득 찬다"),
            ["그림자"] = ("구르기 재사용 -15%", "구르기가 끝난 뒤 0.5초 동안 적 탄이 통과한다"),
            ["탐욕"] = ("골드 획득 +25%", "층마다 상점 물건 하나가 무료"),
            ["운명"] = ("타로팩을 열 때 한 번 다시 뽑을 수 있다", "저주의 대가가 절반"),
            ["사냥"] = ("정예·보스에게 주는 피해 +15%", "처치 기세가 방 안에서 끊기지 않는다"),
            ["철벽"] = ("피격 후 무적 시간 +20%", "피격되면 주변 폭발(공격력 200%)"),
        };
        /// Ids whose effect is not wired yet: they stay out of every drop (empty when all 80 work).
        static readonly HashSet<string> WIP = new();
        static bool Drops(string id) => Town.Has(id) && !WIP.Contains(id);
        static void CheckTable()
        {
            int[] tiers = { 29, 25, 17, 9 };
            for (int t = 0; t < 4; t++) Debug.Assert(HELL.Count(h => h.tier == t) == tiers[t], $"Items: grade {t + 1} should hold {tiers[t]} items");
            var tags = new Dictionary<string, int> { ["불꽃"] = 9, ["번개"] = 9, ["피"] = 9, ["그림자"] = 9, ["탐욕"] = 10, ["운명"] = 10, ["사냥"] = 10, ["철벽"] = 9, [""] = 5 };
            foreach (var kv in tags) Debug.Assert(HELL.Count(h => h.tag == kv.Key) == kv.Value, $"Items: tag '{kv.Key}' should hold {kv.Value} items");
            Debug.Assert(HELL.All(h => h.tier == 0 || h.u), "Items: every item from 희귀 up is one per run");
            Debug.Assert(HI.Count == HELL.Length, "Items: duplicate hell item id");
            foreach (var t in TAROT) Debug.Assert(TarotDesc(t.id) != "" && RevDesc(t.id) != "", $"Items: tarot {t.id} needs an upright and a reversed text");
            foreach (string id in Town.Locked) Debug.Assert(HI.ContainsKey(id) || RI.ContainsKey(id), $"Town.PRICE names an unknown id: {id}");
            int[] cost = { 0, 335, 630, 320 }; // the design doc's crown totals per grade
            for (int t = 1; t < 4; t++) Debug.Assert(HELL.Where(h => h.tier == t).Sum(h => Town.Price(h.id)) == cost[t], $"Items: grade {t + 1} unlocks should cost {cost[t]} crowns");
        }
        // grades 1-4, shared by relics (= relicUp) and hell items (= tier + 1): name, colour, shards for a passed / replaced relic, shop price factor
        static readonly (string n, Color c, int shard, float price)[] GRADES =
        {
            ("일반", new Color(.82f, .82f, .80f), 3, 1), ("희귀", new Color(.38f, .66f, 1f), 6, 1.6f),
            ("영웅", new Color(.74f, .45f, 1f), 12, 2.5f), ("전설", new Color(1f, .82f, .25f), 25, 4),
        };
        static (string n, Color c, int shard, float price) Grade(int g) => GRADES[Mathf.Clamp(g, 1, 4) - 1];
        public static Color GradeCol(int g) => Grade(g).c;
        public static float GradeMul(int g) => g <= 0 ? 1 : Grade(g).price; // shop price factor for graded goods
        /// The grade's name in front of a name ("희귀 부러진 뿔").
        public static string Graded(int g, string name, string sep = " ") => GRADES[g - 1].n + sep + name;
        static void PayShards(int g, string msg) { shards += GRADES[g - 1].shard; Hud.Toast(msg + GRADES[g - 1].shard); }
        // percent of 일반/희귀/영웅 (rest = 전설) by floor band 1-2 / 3-4 / 5-6; rows: normal reward, elite or chest, boss
        static readonly int[,,] GRADE_ODDS = { { { 70, 25, 5 }, { 50, 35, 13 }, { 30, 40, 23 } }, { { 40, 45, 13 }, { 20, 45, 28 }, { 5, 40, 40 } }, { { 0, 60, 35 }, { 0, 35, 50 }, { 0, 15, 55 } } };
        /// Rolled grade 1-4. src: 0 normal reward, 1 elite or chest, 2 boss.
        public static int RollGrade(int src = 0)
        {
            int band = Mathf.Clamp((G.floor - 1) / 2, 0, 2), x = G.rng.Next(100), g = 1;
            for (int i = 0; i < 3; i++) { x -= GRADE_ODDS[src, band, i]; if (x < 0) break; g++; }
            return g;
        }
        // curses (3 slots, the oldest is pushed out): a price and what it pays, always together. id, name, price, gain, icon_curse frame,
        // stat change (null = read where it acts, HasCurse). High risk, high return: none of them touches the controls.
        static readonly (string id, string n, string cost, string gain, int icon, Action<Acc> f)[] CURSES =
        {
            ("crack", "유리 심장", "최대 영혼 -2칸", "공격력 +70%", 3, a => { a.atk += .7f; a.hp -= a.cc < 1 ? 2 : 4; }),
            ("rust", "녹슨 뿔", "공격 속도 -30%", "한 방 피해 +90%", 0, a => { a.rate -= .3f * a.cc; a.atk += .9f; }),
            ("myopia", "근시", "사거리 -40%", "피해 +60%", 4, a => { a.range -= .4f * a.cc; a.atk += .6f; }),
            ("tax", "탐욕세", "상점·제단·강화 비용 +50%", "골드 획득 +100%", 6, a => { a.s.shopMul *= 1 + .5f * a.cc; a.blood += 1; }),
            ("prey", "사냥감", "전투방마다 정예 +1", "정예가 골드 10개를 떨군다", 13, null),
            ("grudge", "원한", "쓰러진 적이 탄을 남긴다", "쓰러진 적이 폭발한다", 12, null),
            ("dark", "어둠 시야", "시야가 좁아진다", "치명타 +25%", 10, a => a.crit += .25f),
            ("thirteen", "미신", "받는 피해 2배", "이동·공격 속도 +35%", 11, a => { a.spd += .35f; a.rate += .35f; }),
        };
        static readonly Dictionary<string, int> CI = Map(CURSES, c => c.id);
        public const int CURSE_MAX = 3;
        /// Curse slots: 3, or 5 with 타락의 성배.
        public static int CurseMax => HasHell("corruptgrail") ? 5 : CURSE_MAX;
        /// Share of a curse's price that is paid: 운명 set of 5 halves it (Weapons and Player read it for the curses that act there).
        public static float CurseCost => Set("운명", 5) ? .5f : 1;
        public static bool HasCurse(string id) => curses.Contains(id);
        public static bool HasHell(string id) => hells.Contains(id);
        public static bool HasMod(string id) => relicMods.Contains(id);

        // rift (Rift.cs): index = current stage - 1. rel null = common boost, otherwise only for that relic.
        static readonly int[] RIFT_COST = { 15, 35, 70 };
        static int RiftI => Mathf.Clamp(relicUp, 1, 3) - 1;
        /// A gold price after the shop multiplier (broker, altar and rift all pay through this).
        static int Price(float b) => Mathf.CeilToInt(b * S.shopMul);
        /// Raising the relic never fails; only the price climbs with every stage.
        public static int RiftCost => Price(RIFT_COST[RiftI] * (HasHell("fallen") ? .7f : 1));
        public static int AltarCost => Price(20); // BloodAltar.cs
        // id, name, relic (null = common), stat change (null = read where it acts, Weapons: HasMod)
        static readonly (string id, string n, string rel, Action<Acc> f)[] RELIC_MODS =
        {
            ("dmg", "공격력 +25%", null, a => a.atk += .25f), ("rate", "공격속도 +15%", null, a => a.rate += .15f), ("pierce", "관통 +1", null, a => a.s.pierce += 1), ("size", "빛 크기 +15%", null, a => a.size += .15f),
            ("range", "사거리 +20%", null, a => a.range += .2f), ("crit", "치명타 +10%", null, a => a.crit += .1f), ("home", "유도 +1", null, a => a.s.homing += 1),
            ("light_a", "탄 +1", "light", a => a.s.extra += 1), ("light_b", "적중 시 작은 빛 튕김", "light", null),
            ("feather_a", "부채꼴 +2", "feather", null), ("feather_b", "깃털이 바닥에 꽂힌다", "feather", null),
            ("halo_a", "레이저 굵기 +40%", "halo", null), ("halo_b", "레이저가 잠시 남아 지진다", "halo", null),
            ("lance_a", "벽에 꽂힌 창이 폭발", "lance", null), ("lance_b", "처치마다 다음 창 피해 +20%", "lance", null),
            ("censer_a", "장판 최대 개수 +3", "censer", null), ("censer_b", "장판 위에서 공격속도 +20%", "censer", null),
            ("bell_a", "파동 2연타", "bell", null), ("bell_b", "파동이 적 탄을 지운다", "bell", null),
            ("sword_a", "3타째 검기 발사", "sword", null), ("sword_b", "탄을 지우면 잠깐 무적", "sword", null),
            ("cherub_a", "눈 +1", "cherub", null), ("cherub_b", "눈이 적 탄을 막는다", "cherub", null),
            ("water_a", "터진 자리에 성수 웅덩이", "water", null), ("water_b", "한 번에 세 병", "water", null),
            ("shield_a", "반사탄 유도", "shield", null), ("shield_b", "탄 다섯 개마다 영혼 보호막", "shield", null),
            ("harp_a", "튕김 +2", "harp", null), ("harp_b", "고리가 적을 묶는다", "harp", null),
            ("trumpet_a", "충전 속도 +40%", "trumpet", null), ("trumpet_b", "풀차지 시 기절", "trumpet", null),
        };

        // relics lying on the floor keep their stage, level and boosts
        static readonly Dictionary<string, (int up, int lv, List<string> mods)> saved = new();
        static readonly Dictionary<string, int> MI = Map(RELIC_MODS, m => m.id);
        static (int, int, int, int) key; static List<Option> shop; static bool atShop;
        public static bool AtShop => atShop; // Hud draws the broker's dialogue on the shop modal
        static readonly HashSet<string> shardPaid = new(); // relics already turned into shards once (no drop / pick-up farming)

        public static void Init() { CheckTable(); Rebuild(); }
        public static void Reset()
        {
            relicId = "light"; relicUp = relicLv = 1; relicMods.Clear(); saved.Clear();
            benchId = null; benchUp = benchLv = 1; benchMods.Clear(); swapCd = 0; shards = soulDebt = 0; shardPaid.Clear(); Actives.Reset();
            tarots.Clear(); tarotRev.Clear(); lent.Clear(); hells.Clear(); curses.Clear(); pick.Clear(); shop = null; atShop = false;
            martyrN = devourN = devourK = ledgerN = greedN = greedSpent = lastFloor = freeFloor = 0; Rebuild();
            Debug.Assert(benchId == null && relicId == "light" && Actives.id == null, "Items.Reset: run must start with the light active, an empty bench and no active skill");
        }
        public static void Tick()
        {
            if (swapCd > 0) swapCd -= G.DT;
            if (Inp.swap) SwapBench();
            Actives.Tick();
            if (G.floor != lastFloor) { if (lastFloor > 0 && G.floor > lastFloor) NewFloor(); lastFloor = G.floor; }
            if ((G.P.hp, G.P.blood / 10, relicUp, G.P.maxHp) != key) Rebuild(); // low-soul items, maw, a stage raised from outside
        }

        /// A deeper floor begins: interest, bandages, and the floor-long stacks start over.
        static void NewFloor()
        {
            if (HasHell("interest")) { int n = Mathf.Min(30, G.P.blood * 15 / 100); if (n > 0) { G.P.blood += n; Hud.Toast("이자 장부 · 골드 +" + n); } }
            if (Count("bandage") > 0 && G.P.hp < G.P.maxHp) { Player.Heal(Count("bandage")); Hud.Toast("붕대 조각 · 영혼 회복"); }
            greedN = greedSpent = ledgerN = 0; Rebuild();
        }

        // ---------- stats ----------
        /// Rebuilds S from the whole build (additive sums with the plan v1 caps) and the max souls.
        public static void Rebuild()
        {
            var a = new Acc { nc = curses.Count, hp = 6 + 2 * Hub.Lv("hp") + (Town.Blessing == "soul" ? 2 : 0) - 2 * soulDebt }; var s = a.s;
            setN.Clear(); foreach (var id in hells.Distinct()) { string t = TagOf(id); if (t != "") setN[t] = SetN(t) + 1; }
            if (Set("운명", 5)) a.cc = .5f;
            tc.Clear(); rc.Clear();
            foreach (var t in TAROT)
            {
                int n = Own(t.id); if (n == 0) continue;
                int keep = Mathf.Min(n, Cap(t.id)), r = Mathf.Min(keep, tarotRev.Count(q => q == t.id));
                tc[t.id] = keep; if (r > 0) rc[t.id] = r;
            }
            foreach (var id in lent) tc.TryAdd(id, 1);
            foreach (var id in curses) { int i = Ix(CI, id); if (i >= 0) CURSES[i].f?.Invoke(a); }
            // tarot only changes the attack's shape (the rest of the cards act in Weapons)
            a.size += Tv("magician", .25f, .45f);
            s.spread += Num("emperor"); s.extra += Num("star"); s.rear = Num("judgement");
            s.bounce += Mathf.RoundToInt(Tv("lovers", 1, 2)); if (RK == "shot") s.pierce += Mathf.RoundToInt(Tv("death", 1, 2));
            s.homing += Tv("hermit", 1, 2); s.split = Tc("world") > 0; s.knock += 60 * Tc("strength");
            foreach (var id in hells) { int i = Ix(HI, id); if (i >= 0) HELL[i].f?.Invoke(a); }
            // tag sets (3 / 5 distinct items); the rest of them act where their moment is (Weapons, Player, Props, the pick)
            if (Set("불꽃", 3)) s.burnTime += 1;
            if (Set("번개", 3)) s.chain += .15f;
            if (Set("번개", 5)) s.hops += 2;
            if (Set("피", 3)) a.hp += 2;
            if (Set("그림자", 3)) a.roll += .15f;
            if (Set("탐욕", 3)) a.blood += .25f;
            if (Set("철벽", 3)) s.invMul *= 1.2f;
            // rift stage looks: 2-3 slightly bigger, 3 also one extra shot, 4 is the complete form
            if (relicUp >= 2) s.size *= 1.12f;
            if (relicUp >= 3) { s.size *= 1.12f; s.extra += 1; }
            if (relicUp >= 4) { s.size *= 1.15f; a.dmgMul *= 1.5f; s.pierce += 1; }
            if (Actives.buff == "thirst") a.rate += .5f;     // timed active buffs (Actives ends them and rebuilds)
            if (Actives.buff == "frenzy") a.dmgMul *= 1.4f;
            foreach (var id in relicMods) { int i = Ix(MI, id); if (i >= 0) RELIC_MODS[i].f?.Invoke(a); }
            // permanent growth from the hub (Hub.UPS) feeds the same sums and caps
            a.atk += .15f * Hub.Lv("dmg"); a.rate += .1f * Hub.Lv("rate"); a.roll += .12f * Hub.Lv("dash"); s.shopMul *= 1 - .1f * Hub.Lv("deal");
            switch (Town.Blessing) // one run only
            {
                case "atk": a.atk += .2f; break;
                case "gold": a.blood += .5f; break;
                case "rate": a.rate += .15f; break;
                case "spd": a.spd += .15f; break;
                case "crit": a.crit += .1f; break;
                case "dash": a.roll += .25f; break;
            }
            // caps: rate +100%, speed +50%, crit 50%, dash cooldown -50%
            s.atkSpd *= 1 + Mathf.Clamp(a.rate, -.8f, 1f); s.moveSpd *= 1 + Mathf.Clamp(a.spd, -.8f, .5f); s.range *= 1 + Mathf.Max(-.8f, a.range);
            s.shotSpd *= 1 + Mathf.Max(-.8f, a.shot); s.size *= 1 + Mathf.Max(-.5f, a.size); s.crit = Mathf.Min(.5f, s.crit + a.crit);
            s.dashCdMul *= 1 - Mathf.Min(.5f, a.roll); s.bloodMul *= Mathf.Max(0, 1 + a.blood);
            s.dmg = Mathf.Max(.1f, 1 + a.atk) * (1 + .3f * (relicLv - 1)) * a.dmgMul; // attack = 80 x this x the relic's multiplier (Weapons)
            S = s;
            G.P.maxHp = Mathf.Max(2, a.hp);
            if (G.P.hp > G.P.maxHp) G.P.hp = G.P.maxHp;
            key = (G.P.hp, G.P.blood / 10, relicUp, G.P.maxHp);
        }

        // ---------- taking things ----------
        public static void Give(string kind, string id, int grade = 0) // "hell" | "tarot" | "relic" | "curse" | "active"; id null = random; grade: relic only, 0 = rolled
        {
            switch (kind)
            {
                case "hell":
                    {
                        id ??= RandomHell(); var h = HELL[HI[id]];
                        if (h.u && HasHell(id)) { id = RandomHell(); h = HELL[HI[id]]; } // a second copy of a unique item turns into another one
                        hells.Add(id); Rebuild();
                        if (id == "leash") G.P.hp = Mathf.Min(G.P.maxHp, G.P.hp + 2);
                        Hud.Get(Info("hell", id)); break;
                    }
                case "tarot":
                    if (id == null) { var ok = TAROT.Where(t => Own(t.id) < Cap(t.id)).ToArray(); id = G.Pick(ok.Length > 0 ? ok : TAROT).id; }
                    TakeTarot(id, false); break;
                case "relic":
                    if (id == null) { var ok = RELICS.Where(r => Town.Has(r.id) && r.id != relicId && r.id != benchId).ToArray(); id = G.Pick(ok).id; }
                    Swap(id, grade > 0 ? grade : RollGrade()); break;
                case "curse": BindCurse(id ?? RollCurse()); break;
                case "active": Actives.Equip(id ?? Actives.RandomId(Actives.id)); break;
            }
        }
        /// Grade rolled by RollGrade (floor table, src as there). Unique items never repeat; ids in `not` are skipped, min = lowest grade.
        public static string RandomHell(int src = 0, List<string> not = null, int min = 1) => HellAt(Mathf.Max(RollGrade(src), min), not, min);
        /// One item of grade g; with none left there, any of grade >= min, then anything. Items whose tag is already owned weigh x1.5.
        public static string HellAt(int g, List<string> not = null, int min = 1)
        {
            bool Ok(int i) => Drops(HELL[i].id) && (!HELL[i].u || !HasHell(HELL[i].id)) && (not == null || !not.Contains(HELL[i].id));
            var all = Enumerable.Range(0, HELL.Length).Where(Ok).ToList();
            var pool = all.Where(i => HELL[i].tier == g - 1).ToList();
            if (pool.Count == 0) pool = all.Where(i => HELL[i].tier >= min - 1).ToList();
            if (pool.Count == 0) pool = all;
            if (pool.Count == 0) return HELL[0].id; // shortcut: unreachable while common items stack; only a fully locked table lands here
            float W(int i) => HELL[i].tag != "" && SetN(HELL[i].tag) > 0 ? 1.5f : 1;
            float x = G.Rand * pool.Sum(W);
            foreach (int i in pool) { x -= W(i); if (x < 0) return HELL[i].id; }
            return HELL[pool[^1]].id;
        }
        /// True if an item of at least this grade can still turn up.
        public static bool HellLeft(int min) => HELL.Any(h => h.tier >= min - 1 && Drops(h.id) && (!h.u || !HasHell(h.id)));
        /// Every id of a kind ("relic" | "hell"), in codex order.
        public static List<string> Codex(string kind) => kind == "relic" ? RELICS.Select(r => r.id).ToList() : HELL.OrderBy(h => h.tier).Select(h => h.id).ToList();
        public static string HellName(string id) => HELL[HI[id]].n;
        /// n different items at boss odds.
        public static List<string> BossRewards(int n)
        {
            var ids = new List<string>(); for (int i = 0; i < n; i++) ids.Add(RandomHell(2, ids));
            return ids;
        }
        static string RollCurse() { var cs = CURSES.Where(c => !HasCurse(c.id)).ToArray(); if (cs.Length == 0) cs = CURSES; return G.Pick(cs).id; }
        static (string id, string n, string cost, string gain, int icon, Action<Acc> f) Curse(string id) => CURSES[Mathf.Max(0, Ix(CI, id))];
        static void BindCurse(string id)
        {
            if (HasCurse(id)) return;
            while (curses.Count >= CurseMax) curses.RemoveAt(0); // the oldest curse is pushed out
            curses.Add(id); Rebuild(); Hud.Get(Info("curse", id));
        }
        static void TakeTarot(string id, bool rev)
        {
            tarots.Add(id); if (rev) tarotRev.Add(id);
            lent.Remove(id); // a borrowed card that is now owned
            if (id == "devil") BindCurse(RollCurse());
            Rebuild(); if (id == "fool") Borrow(); if (id != "devil") Hud.Get(Info("tarot", id));
        }
        // a new relic fills the empty bench first; with both slots full it replaces the active one,
        // which stays on the floor (not the bare starting light) and pays shards once by its grade
        static void Swap(string id, int grade = 1, bool equip = false) // grade applies to a relic seen for the first time
        {
            if (id == relicId || id == benchId) return;
            int up, lv; var mods = new List<string>();
            if (saved.TryGetValue(id, out var sv)) { up = sv.up; lv = sv.lv; mods.AddRange(sv.mods); saved.Remove(id); }
            else { up = Mathf.Clamp(grade, 1, UP_MAX); lv = Mathf.Clamp(G.floor, 1, G.LAST); } // relics found deeper hit harder
            var got = Info("relic", id); got.grade = up; got.name = Graded(up, got.name); Hud.Get(got);
            if (benchId == null)
            {
                benchId = equip ? relicId : id; benchUp = equip ? relicUp : up; benchLv = equip ? relicLv : lv;
                benchMods.Clear(); benchMods.AddRange(equip ? relicMods : mods);
                if (equip)
                {
                    relicId = id; relicUp = up; relicLv = lv;
                    relicMods.Clear(); relicMods.AddRange(mods);
                    Weapons.ClearFx(); Rebuild();
                }
                Hud.Toast("Q로 성물 교체");
                return;
            }
            string old = relicId; int oldUp = relicUp; saved[old] = (relicUp, relicLv, new List<string>(relicMods)); bool bare = old == "light" && relicLv <= 1 && relicUp <= 1;
            relicId = id; relicUp = up; relicLv = lv; relicMods.Clear(); relicMods.AddRange(mods);
            Weapons.ClearFx(); Rebuild();
            if (!bare) Props.Spawn("relic", G.P.b.p, old);
            if (shardPaid.Add(old)) PayShards(oldUp, "조각 +");
            Debug.Assert(relicId != benchId, "Items.Swap: the same relic sits in both slots");
        }
        /// Q: active and benched relic trade places, then a burst of 150% attack around the player.
        static void SwapBench()
        {
            if (benchId == null || swapCd > 0 || G.P.dead) return;
            (relicId, benchId) = (benchId, relicId); (relicUp, benchUp) = (benchUp, relicUp); (relicLv, benchLv) = (benchLv, relicLv);
            var tmp = new List<string>(relicMods); relicMods.Clear(); relicMods.AddRange(benchMods); benchMods.Clear(); benchMods.AddRange(tmp);
            swapCd = SWAP_CD; Weapons.ClearFx(); Rebuild();
            Weapons.Blast(G.P.b.C, 60, 1.5f, Col(relicId)); Cam.Shake(2);
        }

        // ---------- pick modal ----------
        static void Open(string title, List<Option> opts, bool forced) { pick.Clear(); pick.AddRange(opts); pickTitle = title; pickForced = forced; atShop = false; G.modal = Modal.Pick; }
        /// 3 tarot cards of different classes, capped cards never show; 20% that one is reversed (its own boost + its paired curse).
        /// cursed = the altar's cursed pack: all three reversed and no passing.
        public static void OpenTarotPick(bool cursed = false, bool rerolled = false)
        {
            int count = HasHell("orb") ? 4 : 3;
            var ok = G.Shuffled(TAROT.Where(t => Own(t.id) < Cap(t.id))).ToList();
            var cs = ok.Take(0).ToList(); // empty, same row type
            foreach (var t in ok) if (cs.Count < count && cs.All(c => c.cls != t.cls)) cs.Add(t);
            foreach (var t in ok.Concat(G.Shuffled(TAROT))) if (cs.Count < count && !cs.Any(c => c.id == t.id)) cs.Add(t); // short on classes or cards: fill up
            int rev = cursed ? count : G.Chance(.2f) ? 1 : 0;
            var opts = cs.Select((t, i) =>
            {
                string d = TarotDesc(t.id);
                if (i >= rev) return new Option { kind = "tarot", id = t.id, name = t.n, desc = d, take = () => TakeTarot(t.id, false) };
                var c = Curse(HasCurse(t.curse) ? RollCurse() : t.curse); // a curse already carried would be a free ride
                return new Option { kind = "tarot", id = t.id, name = t.n, desc = TarotDesc(t.id, true), curse = c.n + " · " + c.cost, gain = c.gain, reversed = true, take = () => { TakeTarot(t.id, true); BindCurse(c.id); } };
            }).ToList(); opts = G.Shuffled(opts).ToList();
            if (!rerolled && Set("운명", 3)) opts.Add(new Option { kind = "shop", id = "reroll", name = "다시 뽑기", desc = "운명 세트 · 이 팩을 한 번 다시 뽑는다", sheet = "pk_tarot", take = () => OpenTarotPick(cursed, true) });
            Open(cursed ? "네거티브 카드 · 한 장은 가져가야 한다" : "타로를 한 장 고른다", opts, cursed);
        }
        /// An offer built elsewhere (Events); the player may walk away from it.
        internal static void OpenChoice(string title, List<Option> opts) => Open(title, opts, false);
        /// Owned tarot cards that still have an upright copy.
        internal static IEnumerable<string> MirrorCards => tarots.Distinct().Where(id => Own(id) > tarotRev.Count(q => q == id));
        /// The cursed mirror: one owned card turns negative, with its own reversed boost and its curse. done runs when a card is chosen.
        public static void OpenMirror(Action done)
        {
            Open("저주의 거울 · 뒤집을 카드를 고른다", G.Shuffled(MirrorCards).Take(3).Select(id =>
            {
                var t = Tarot(id); var c = Curse(HasCurse(t.curse) ? RollCurse() : t.curse);
                return new Option { kind = "tarot", id = id, name = t.n, desc = TarotDesc(id, true), curse = c.n + " · " + c.cost, gain = c.gain, reversed = true, take = () => { tarotRev.Add(id); BindCurse(c.id); Rebuild(); done(); } };
            }).ToList(), false);
        }
        public static void OpenMeleePick()
        {
            var options = new[] { "daggers", "maul" }.Where(id => id != relicId && id != benchId).Select(id =>
            {
                var option = Info("relic", id);
                option.grade = 1;
                option.take = () => Swap(id, 1, equip: true);
                return option;
            }).ToList();
            if (options.Count > 0) Open("근접 성물을 하나 고른다", options, false);
        }

        public static void OpenRelicPick()
        {
            var opts = G.Shuffled(RELICS.Where(r => Town.Has(r.id) && r.id != relicId && r.id != benchId)).Take(3).Select(r => { var o = Info("relic", r.id); int g = saved.TryGetValue(r.id, out var sv) ? sv.up : RollGrade(1); o.grade = g; o.name = Graded(g, o.name); o.take = () => Swap(r.id, g); return o; }).ToList();
            Open("성물을 하나 고른다", opts, false);
        }
        /// A paid rift: next stage, banner, then pick 1 of 3 boosts, one of them relic-only.
        public static void OpenRiftPick()
        {
            if (relicUp < UP_MAX) relicUp++;
            Rebuild();
            string head = Relic(relicId).n + " +" + (relicUp - 1) + (relicUp == UP_MAX ? " · 완전체!" : "");
            Hud.Banner(head);
            var own = G.Shuffled(RELIC_MODS.Where(m => m.rel == relicId && !relicMods.Contains(m.id))).Take(1).ToList();
            var com = G.Shuffled(RELIC_MODS.Where(m => m.rel == null && !(m.id == "pierce" && relicId == "lance"))).Take(3 - own.Count); // lance already pierces everything
            var opts = com.Concat(own).Select(m => new Option { kind = "rift", id = m.id, name = m.n, desc = Relic(relicId).n + "에 깃든다 · 성물 강화 " + relicUp + "단계", sheet = "icon_relic", frame = Ix(RI, relicId), take = () => { relicMods.Add(m.id); Rebuild(); } }).ToList();
            Open(head + " · 하나 고르기", opts, true);
        }
        /// The broker sells a relic orb, a tarot pack and one active skill (source prices 30 / 12 / 20, x shop multiplier,
        /// graded goods x GradeMul). Rolled once per shop room by Props.
        public static List<Option> ShopStock()
        {
            var act = Info("active", Actives.RandomId(Actives.id)); string aid = act.id;
            act.kind = "shop"; act.name = Graded(act.grade, act.name); act.price = Mathf.CeilToInt(20 * S.shopMul * GradeMul(act.grade)); act.take = () => Give("active", aid);
            var stock = new List<Option>
            {
                // shortcut: the relic orb's grade is rolled when it opens, so it is not grade-priced; price it by grade if the orb ever pre-rolls
                new Option { kind = "shop", id = "relic", name = "천계 브로커의 성물", desc = "성물 3개 중 하나를 고른다", sheet = "pk_relic", price = Price(30), take = () => { OpenRelicPick(); pickForced = true; } }, // a bought relic cannot be passed
                new Option { kind = "shop", id = "tarot", name = "타로 카드팩", desc = "타로 3장 중 하나를 고른다", sheet = "pk_tarot", price = Price(25 * Mathf.Pow(.7f, Count("sleeve"))), take = () => OpenTarotPick() },
                act,
            };
            if (Set("탐욕", 5) && freeFloor != G.floor) { freeFloor = G.floor; stock[0].price = 0; stock[0].desc += " · 탐욕 세트로 무료"; } // one free good per floor
            return stock;
        }
        static readonly int[] FORGE_COST = { 10, 25, 60 }; // shards to raise the equipped relic one grade (index = grade - 1)
        static int ForgeCost => Mathf.CeilToInt(FORGE_COST[relicUp - 1] * (HasHell("fallen") ? .7f : 1));
        static string Tag(int g) => $"<color=#{ColorUtility.ToHtmlStringRGB(GradeCol(g))}>{Grade(g).n}</color>";
        /// Prompt of the angel statue: the next step's cost and the grade it gives, in that grade's colour.
        public static string ForgeHint => "천사상에 조각 바치기" + (relicUp < UP_MAX ? $" · ◆ {ForgeCost} → {Tag(relicUp + 1)}" : "");
        /// The angel statue (floor start room and shop): shards raise the equipped relic one grade; the benched relic breaks down into its grade's shards.
        public static void OpenForge()
        {
            var opts = new List<Option>();
            if (relicUp < UP_MAX)
            {
                int c = ForgeCost; var o = Info("relic", relicId);
                o.kind = "forge"; o.grade = relicUp + 1; o.name = Graded(o.grade, o.name); o.desc = $"◆ {c} · {Tag(relicUp)} → {Tag(relicUp + 1)}" + (shards < c ? "\n조각이 부족하다" : "");
                o.take = () =>
                {
                    if (shards < c) { Hud.Toast("조각이 부족하다 · " + c + " 필요"); return; }
                    shards -= c; relicUp++; Rebuild(); Hud.Banner(Graded(relicUp, Relic(relicId).n), "성물 등급이 올랐다");
                    Fx.Burst(G.PC, GradeCol(relicUp), 24, 160, .6f, 3); Cam.Shake(3);
                };
                opts.Add(o);
            }
            if (benchId != null)
            {
                var o = Info("relic", benchId); int g = benchUp;
                o.kind = "forge"; o.name += " 분해"; o.desc = $"보조 성물을 부순다 · ◆ +{Grade(g).shard}";
                o.take = () => { shardPaid.Add(benchId); benchId = null; benchMods.Clear(); PayShards(g, "성물 분해 · 조각 +"); };
                opts.Add(o);
            }
            if (opts.Count == 0) { Hud.Toast("더 올릴 성물이 없다"); return; }
            Open("천사상 · 조각 ◆ " + shards, opts, false);
        }
        public static void OpenShop(List<Option> stock)
        {
            if (stock == null || stock.Count == 0) { Hud.Toast("상인: 오늘은 다 팔렸어."); return; }
            Open("후드 쓴 상인 · 골드로 산다", stock, false); shop = stock; atShop = true;
        }
        public static void Choose(int i)                            // i = index in pick, or -1 = pass/close
        {
            if (i < 0 || i >= pick.Count)
            {
                if (pickForced) return;
                if (!atShop && pick.Any(q => q.kind == "relic")) PayShards(Mathf.Clamp(pick.Max(q => q.grade), 1, 4), "성물을 넘겼다 · 조각 +"); // passing pays by the best grade shown
                if (atShop) shop = null; Done(); return;
            }
            var o = pick[i];
            if (!Pay(o.price)) return;
            if (atShop) shop.Remove(o);
            atShop = false; G.modal = null; o.take?.Invoke();       // shop goods open their own pick
            if (G.modal == null) Done();
        }
        /// Takes `cost` gold; without enough it says so and returns false.
        public static bool Pay(int cost)
        {
            if (G.P.blood < cost) { Hud.Toast("골드가 부족하다 · " + cost + " 필요"); return false; }
            G.P.blood -= cost;
            if (cost > 0 && HasHell("greedking")) { greedSpent += cost; int n = Mathf.Min(60, greedSpent / 5); if (n != greedN) { greedN = n; Rebuild(); } }
            return true;
        }
        // back to the shop while it has stock, else close
        static void Done() { if (shop != null && shop.Count > 0) OpenShop(shop); else { shop = null; atShop = false; pick.Clear(); G.modal = null; } }

        /// " · 불꽃 2/3" (distinct items owned of the tag / the next set size), or "" for an untagged item.
        static string TagLine(string tag) { if (tag == "") return ""; int n = SetN(tag); return $" · {tag} {n}/{(n >= 3 ? 5 : 3)}"; }
        /// name/desc/icon for tags and the info screen. kind: "relic" | "tarot" | "hell" | "curse" | "rift" (a rift boost id) | "active".
        public static Option Info(string kind, string id)
        {
            var o = new Option { kind = kind, id = id, name = id, desc = "" };
            switch (kind)
            {
                case "relic": { int i = Ix(RI, id); if (i < 0) break; o.name = RELICS[i].n; o.grade = id == relicId ? relicUp : id == benchId ? benchUp : 0; o.desc = RELICS[i].s + " · " + RELICS[i].d; o.sheet = i < 12 ? "icon_relic" : null; o.frame = i; break; }
                case "tarot": { int i = TarotIndex(id); if (i < 0) break; o.name = TAROT[i].n; o.reversed = tarotRev.Contains(id); o.desc = TarotDesc(id, o.reversed); break; }
                case "hell": { int i = Ix(HI, id); if (i < 0) break; o.name = Graded(HELL[i].tier + 1, HELL[i].n); o.grade = HELL[i].tier + 1; o.desc = HELL[i].d + TagLine(HELL[i].tag); o.sheet = i < Draw.Frames("icon_hell") ? "icon_hell" : null; o.frame = i; break; }
                case "curse": { int i = Ix(CI, id); if (i < 0) break; o.name = CURSES[i].n; o.desc = CURSES[i].cost + " / " + CURSES[i].gain; o.sheet = "icon_curse"; o.frame = CURSES[i].icon; break; }
                case "rift": { int i = Ix(MI, id); if (i < 0) break; o.name = RELIC_MODS[i].n; o.desc = "성물 강화"; break; }
                case "active": { int i = Actives.Index(id); if (i < 0) break; var a = Actives.ACTIVES[i]; o.name = a.n; o.grade = a.grade; o.desc = a.d + " · 재사용 " + a.cd + "초 · R"; break; }
            }
            return o;
        }
    }
}
