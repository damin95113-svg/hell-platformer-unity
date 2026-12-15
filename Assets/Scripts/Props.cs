// Room props, loose rewards and Orobas's dice table.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Art = Hell.Draw;

namespace Hell
{
    public static class Props
    {
        sealed class Prop
        {
            public string kind, id, speech;
            public Body body = new();
            public bool pickup, used, paid, choice; // choice: taking one removes the other choices
            public int amount, rounds = 3;
            public float age, fill, opened = -1;
            public Option info;
            public List<Option> stock;
            public List<(string kind, int amount, string id)> loot;
            public string box; public int grade; // chest kind ("gold" | "item" | "tarot" | "rtarot" | "relic") and an item chest's grade 1-4
        }

        static readonly List<Prop> props = new();
        // per kind: loose pickup, picked up by touch, pickup height, interaction reach height, [E] label height
        static readonly Dictionary<string, (bool pickup, bool auto, float h, float reach, float label)> Defs = new()
        {
            ["blood"] = (true, true, 8, 0, 16), ["soul"] = (true, true, 12, 0, 16), ["hell"] = (true, false, 16, 0, 34),
            ["tarot"] = (true, false, 20, 0, 16), ["relic"] = (true, false, 16, 0, 16),
            ["chest"] = (false, false, 0, 24, 38), ["shop"] = (false, false, 0, 38, 51), ["dice"] = (false, false, 0, 38, 51),
            ["altar"] = (false, false, 0, 38, 118), ["rift"] = (false, false, 0, 90, 214),
            ["spring"] = (false, false, 0, 38, 122), ["event"] = (false, false, 0, 38, 70), // Events draws both and owns their offers
            ["town"] = (false, false, 0, 38, 62), // the people of the hub (Town)
            ["forge"] = (false, false, 0, 38, 118), ["throne"] = (false, false, 0, 38, 122), // forge = the angel statue that takes shards; throne = the hub's growth screen (Hub draws it)
        };
        static readonly Color gold = new(1, .83f, .42f), red = new(.96f, .25f, .31f), ice = new(.67f, .91f, 1);
        static bool firstFight = true, rewarded;
        const float GOLD_WAIT = 1.5f; // seconds dropped gold lies around before it flies to the player
        static float bloodFraction;
        static Prop table;
        static Vector2 Slot => G.room.slots.Count > 0 ? G.room.slots[0] : G.room.spawn;

        public static void Init()
        {
            G.OnRoomEnter -= ClearRoom;
            G.OnRoomEnter += ClearRoom;
            G.OnRoomClear -= FightClear;
            G.OnRoomClear += FightClear;
        }

        static void ClearRoom()
        {
            foreach (var q in props) if (q.kind == "blood") Bank(q.amount); // gold left lying in the last room is not lost
            props.Clear();
            table = null;
            rewarded = false;
            if (G.modal == Modal.Dice) G.modal = null;
        }

        public static void Reset()
        {
            props.Clear();
            ClearRoom();
            firstFight = true;
            bloodFraction = 0;
        }

        public static void Populate()
        {
            switch (G.room.type)
            {
                case RoomType.Chest: Vault(); break;
                case RoomType.Start: if (!Hub.on) Spawn("forge", Slot); break; // the floor's rest room
                case RoomType.Shop: Spawn("shop", Slot); Spawn("forge", G.room.slots[^1]); break;
                case RoomType.Altar: Spawn("altar", Slot); break;
                case RoomType.Rift: Spawn("rift", Slot); break;
                case RoomType.Dice: Spawn("dice", Slot); break;
                case RoomType.Heal: Spawn("spring", Slot); break;
                case RoomType.Event: Spawn("event", Slot, Events.Next()); break;
            }
        }

        static void FightClear()
        {
            if (G.room?.type != RoomType.Fight || rewarded) return;
            rewarded = true;
            // the fight's chest: mostly gold, often an item of a rolled grade, rarely a tarot pack (the first fight of a run always one)
            float r = G.Rand; string box = firstFight ? "tarot" : r < .05f ? "tarot" : r < .08f ? "rtarot" : r < .10f ? "relic" : r < .32f ? "item" : "gold";
            firstFight = false;
            Chest(Slot, box, "clear", box == "item" ? Items.RollGrade(0) : 0);
            if (G.room.meleeEncounter == 1) Items.OpenMeleePick();
            Fx.Burst(Slot + Vector2.up * 6, red, 10);
        }

        public static void Spawn(string kind, Vector2 feet, string id = null, int arg = 0)
        {
            if (!Defs.TryGetValue(kind, out var def)) return;
            var q = new Prop { kind = kind, id = id, amount = Mathf.Max(1, arg), pickup = def.pickup };
            q.body.p = feet;
            switch (kind)
            {
                case "hell":
                    q.id = id ?? Items.RandomHell();
                    q.info = Items.Info("hell", q.id);
                    break;
                case "relic": if (id != null) q.info = Items.Info(kind, id); break;
                case "chest": q.loot = new(); q.box = "gold"; break;
                case "shop":
                    q.stock = Items.ShopStock();
                    q.speech = G.floor switch {
                        3 => "요즘 단골이 하나둘 안 보이네...", 4 => "그 성물, 어디서 났는지 알 것 같은데.",
                        >= 5 => "이번이 마지막 거래가 되겠군.", _ => "어서 와, 꼬마 악마. 천계 물건 싸게 줄게." };
                    break;
                case "dice": q.speech = "주사위는 정직하다. 나처럼."; break;
            }
            if (q.pickup)
            {
                q.body.h = def.h;
                q.body.w = Mathf.Min(16, q.body.h);
                q.body.g = .58f;
                q.body.v = new Vector2(G.Range(-45, 45), G.Range(98, 136));
            }
            props.Add(q);
        }

        /// A chest of a kind with its loot rolled now, so its look tells what is inside. id: "clear" (a fight's, opens after a beat) or "vault" (a treasure room's, one of two).
        static Prop Chest(Vector2 feet, string box, string id, int grade = 0)
        {
            Spawn("chest", feet, id); var q = props[^1]; q.box = box; q.grade = grade;
            int luck = 1 + Items.Count("luckycoin"); // the lucky coin doubles a chest's gold, per copy
            switch (box)
            {
                case "item": { string hid = Items.HellAt(grade, min: grade); q.grade = Items.Info("hell", hid).grade; q.loot.Add(("hell", 1, hid)); AddCoins(q, G.rng.Next(1, 3) * luck); break; } // the label shows the grade really inside
                case "tarot": q.loot.Add(("tarot", 1, null)); break;
                case "rtarot": q.loot.Add(("tarot", 1, "cursed")); AddCoins(q, 3 * luck); break; // three reversed cards, one must be taken
                case "relic": q.loot.Add(("relic", 1, null)); break;
                default: AddCoins(q, G.rng.Next(3, 7) * luck); if (G.Rand < .1f * Items.S.soulDropMul) q.loot.Add(("soul", 1, null)); break;
            }
            return q;
        }
        /// The treasure room: two chests and only one may be opened, an item of 희귀 or better against a tarot pack (30% a reversed one).
        static void Vault()
        {
            var a = G.room.slots[0]; var b = G.room.slots.Count > 1 && Mathf.Abs(G.room.slots[^1].x - a.x) > 100 ? G.room.slots[^1] : a + Vector2.right * 110;
            bool left = G.Chance(.5f);
            var item = Chest(left ? a : b, "item", "vault", Mathf.Max(2, Items.RollGrade(1)));
            var card = Chest(left ? b : a, G.Chance(.3f) ? "rtarot" : "tarot", "vault");
            int gold = G.rng.Next(15, 26); // the old vault gold rides in whichever chest is opened
            foreach (var q in new[] { item, card }) for (int i = 0; i < 3; i++) q.loot.Add(("blood", Share(gold, 3, i), null));
            Hud.Toast("상자 하나만 열 수 있다");
        }
        static readonly Color VIOLET = new(.8f, .6f, 1), CURSED = new(.95f, .3f, .38f);
        /// Tint and light of a chest by its kind (item chests by grade).
        static Color BoxCol(Prop q) => q.box switch { "item" => Items.GradeCol(q.grade), "tarot" => VIOLET, "rtarot" => CURSED, "relic" => ice, _ => gold };
        /// The big dais reliquary: treasure-room chests and item chests of 영웅 or better.
        static bool BigBox(Prop q) => q.id == "vault" || (q.box == "item" && q.grade >= 3);
        static string BoxName(Prop q) => q.box switch
        {
            "item" => Items.Graded(q.grade, "아이템 상자"), "tarot" => "타로 상자", "rtarot" => "역방향 타로 상자 · 저주", "relic" => "성물 상자", _ => "골드 상자",
        };

        /// A boss's reward: five items side by side between the arena walls, one to keep.
        public static void SpawnChoice(Vector2 feet, float left, float right)
        {
            const float STEP = 44; var ids = Items.BossRewards(5);
            float half = STEP * (ids.Count - 1) / 2 + 24; feet.x = Mathf.Clamp(feet.x, left + half, right - half);
            for (int i = 0; i < ids.Count; i++)
            {
                Spawn("hell", feet + Vector2.right * V.Mid(i, ids.Count) * STEP, ids[i]);
                var q = props[^1]; q.choice = true; q.body.v = new Vector2(0, 120 + 12 * i);
            }
            Hud.Toast("아이템을 하나 고른다 · E");
        }
        internal static int Count(string kind) => props.Count(q => q.kind == kind);
        internal static Vector2 At(string kind, int i) => props.Where(q => q.kind == kind).ElementAt(i).body.p;

        internal static int Grade(string kind) => props.First(q => q.kind == kind).info.grade;
        internal static void DebugEvent(string id) => props.First(q => q.kind == "event").id = id;

        static void AddCoins(Prop chest, int count)
        {
            for (int i = 0; i < count; i++) chest.loot.Add(("blood", 1, null));
        }

        public static void DropBlood(Vector2 p, int amount)
        {
            int piles = Mathf.Min(3, amount);
            for (int i = 0; i < piles; i++)
                Spawn("blood", p, arg: Share(amount, piles, i));
        }
        /// Part i of `total` split into n near-equal whole parts.
        static int Share(int total, int n, int i) => total / n + (i < total % n ? 1 : 0);

        static bool Near(Prop q)
        {
            if (q.pickup) return Phys.CircleRect(q.body.C, 10, G.P.b.R);
            return G.P.b.R.Overlaps(new Rect(q.body.p.x - 22, q.body.p.y, 44, Defs[q.kind].reach));
        }

        static bool Available(Prop q) => !q.used && (q.pickup ? q.age >= .4f :
            q.kind != "chest" || (q.opened < 0 && (q.id != "clear" || q.age >= .6f)));

        public static void Tick()
        {
            if (G.P.dead || G.modal != null) return;
            Prop target = null;
            float nearest = float.MaxValue;
            for (int i = props.Count - 1; i >= 0; i--)
            {
                var q = props[i];
                q.age += G.DT;
                if (q.pickup)
                {
                    MovePickup(q);
                    if (Defs[q.kind].auto)
                    {
                        if (Available(q) && Phys.CircleRect(q.body.C, q.body.w / 2, G.P.b.R) &&
                            (q.kind != "soul" || G.P.hp < G.P.maxHp))
                        { props.RemoveAt(i); Take(q); }
                        continue;
                    }
                }
                else if (q.opened >= 0 && q.loot != null && q.age - q.opened >= .3f)
                {
                    var p = q.body.p + Vector2.up * 14;
                    for (int j = 0; j < q.loot.Count; j++)
                    {
                        var reward = q.loot[j];
                        Spawn(reward.kind, p, reward.id, reward.amount);
                        props[props.Count - 1].body.v.x = V.Mid(j, q.loot.Count) * 24;
                    }
                    q.loot = null;
                    Fx.Burst(p, gold, 9);
                }
                if (!Available(q) || !Near(q)) continue;
                float distance = (q.body.C - G.P.b.C).sqrMagnitude;
                if (distance < nearest) { nearest = distance; target = q; }
            }
            if (target == null) return;
            if (target.kind is "altar" or "rift") Channel(target);
            else if (Inp.interact)
            {
                Inp.interact = false;
                switch (target.kind)
                {
                    case "chest":
                        target.opened = target.age; Cam.Shake(1);
                        if (target.id == "vault") foreach (var o in props) if (o != target && o.kind == "chest" && o.id == "vault" && o.opened < 0) { o.used = true; Fx.Burst(o.body.p + Vector2.up * 30, Color.gray, 10, 60); }
                        break;
                    case "shop": Items.OpenShop(target.stock); break;
                    case "dice": OpenDice(target); break;
                    case "forge": Items.OpenForge(); break;
                    case "throne": Hub.Open(); break;
                    case "town": Town.Open(target.id); break;
                    case "spring": Events.OpenSpring(() => target.used = true); break;
                    case "event": Events.Open(target.id, target.body.p, () => target.used = true); break;
                    default:
                        props.Remove(target);
                        if (target.choice) props.RemoveAll(q => { if (q.choice) Fx.Burst(q.body.C, Items.GradeCol(q.info.grade), 8); return q.choice; });
                        Take(target); break;
                }
            }
        }

        static void MovePickup(Prop q)
        {
            var b = q.body;
            float late = q.age - GOLD_WAIT;
            if (q.kind == "blood" && late >= 0)
            {   // gold flies home on its own, faster and faster, through walls
                b.p = Vector2.MoveTowards(b.p, G.P.b.C - Vector2.up * b.h / 2, (140 + 620 * late) * G.DT);
                return;
            }
            b.g = .58f;
            if (b.ground) b.v.x = Mathf.MoveTowards(b.v.x, 0, 320 * G.DT);
            Phys.Move(b);
        }

        /// Adds gold after the gain multiplier (fractions carry over) and returns the whole coins gained.
        static int Bank(int amount)
        {
            bloodFraction += amount * Items.S.bloodMul;
            int n = Mathf.FloorToInt(bloodFraction);
            G.P.blood += n; bloodFraction -= n; return n;
        }

        static void Take(Prop q)
        {
            string name; Color color = gold;
            switch (q.kind)
            {
                case "blood":
                    int n = Bank(q.amount); if (n == 0) return;
                    name = "골드 +" + n; break;
                case "soul": Player.Heal(q.amount); name = q.amount == 1 ? "영혼 반 칸" : "영혼"; color = ice; break;
                case "hell": Items.Give("hell", q.id); name = q.info.name; break;
                case "tarot": Items.OpenTarotPick(q.id == "cursed"); name = "타로 카드팩"; break;
                default:
                    if (q.id == null) Items.OpenRelicPick(); else Items.Give("relic", q.id);
                    name = q.info?.name ?? "성물"; color = ice; break;
            }
            Fx.Burst(q.body.C, color, 5, 55);
            Fx.Num(q.body.C + Vector2.up * 8, name, color);
        }

        /// The one price of an altar or rift use: shown on the prompt and charged by Channel.
        static int Cost(bool rift) => rift ? Items.RiftCost : Items.AltarCost;
        static void Channel(Prop q)
        {
            if (!Inp.interactHeld || G.enemies.Exists(e => !e.dead)) return;
            bool rift = q.kind == "rift";
            if (!q.paid)
            {
                if (!Inp.interact) return;
                Inp.interact = false;
                if (rift && Items.relicUp >= Items.UP_MAX) { Hud.Toast("이미 완전체 성물이다"); return; }
                if (!Items.Pay(Cost(rift))) return;
                q.paid = true;
            }
            q.fill = Mathf.MoveTowards(q.fill, 1, G.DT / (rift ? 1.5f : 2f));
            if (q.fill < .99999f) return;
            q.fill = 0; q.paid = false;
            Fx.Burst(q.body.C, rift ? ice : red, 16);
            if (!rift) { Summon(q.body.p); return; }
            Items.OpenRiftPick(); // always works; the next stage just costs more
            q.used = Items.relicUp >= Items.UP_MAX;
        }

        static readonly string[] altarMinions = { "imp", "slime", "hound" };
        static void Summon(Vector2 p)
        {
            float roll = G.Rand;
            if (roll < .30f)
            {
                Hud.Banner("악마가 소환됐다!");
                int n = G.rng.Next(2, 4);
                for (int i = 0; i < n; i++)
                {
                    var points = G.room.spawns;
                    var feet = points.Count > 0 ? points[i % points.Count] : p;
                    Enemies.Spawn(G.Pick(altarMinions), feet);
                }
            }
            else if (roll < .55f)
            {
                float prize = G.Rand;
                int blood = prize < .6f ? 15 : prize < .9f ? 30 : 60;
                G.P.blood += blood; Hud.Banner("금화가 쏟아졌다! +" + blood);
            }
            else if (roll < .80f) { Spawn("hell", p); Hud.Banner("지옥 아이템이 떨어졌다"); }
            else if (roll < .92f) { Spawn("hell", p, Items.RandomHell(2)); Hud.Banner("귀한 지옥 아이템이 떠올랐다"); }
            else { Hud.Banner("네거티브 카드가 기어나왔다"); Items.OpenTarotPick(true); }
        }

        public static void Draw()
        {
            foreach (var q in props)
            {
                var p = q.body.p;
                if (q.pickup)
                {
                    p = q.body.C + Vector2.up * Mathf.Round(Mathf.Sin(q.age * 4) * 2);
                    string sheet = q.kind switch { "hell" => "icon_hell", "blood" => "pk_gold", _ => "pk_" + q.kind };
                    int frame = q.kind switch {
                        "hell" => q.info.frame, "soul" => q.amount == 1 ? 1 : 0,
                        "tarot" => q.id == "cursed" ? 1 : 0, _ => Art.Anim(sheet, 5, q.age) };
                    if (q.choice) Art.Disc(p, 12, Items.GradeCol(q.info.grade).A(.35f), 11);
                    if (q.kind == "hell" && q.info.sheet == null) Art.Disc(p, 6, Items.GradeCol(q.info.grade), 12); // shortcut: a new item without its icon yet shows a grade-coloured orb, until icon_hell has 80 frames
                    else Art.Sprite(sheet, frame, p, layer: 12);
                    // every pickup is its own small lamp: gold, soul blue, the grade of an item, heaven light for a relic
                    Color lamp = q.kind switch { "blood" => gold, "soul" => ice, "hell" => Items.GradeCol(q.info.grade), "tarot" => new Color(.8f, .6f, 1), _ => ice };
                    float glow = q.kind == "blood" ? 26 : q.kind == "relic" ? 60 : 42;
                    Art.Light(p, glow, lamp.A(q.kind == "blood" ? .5f : .8f));
                    if (q.kind != "blood") Art.Glow(p, glow * .3f, lamp.A(.3f), 11);
                    if (q.kind == "hell" && (!q.choice || Near(q))) // five names side by side would overlap: a choice shows its own up close
                    {
                        Art.Text(p + Vector2.up * 23, q.info.name, Items.GradeCol(q.info.grade));
                        Art.Text(p + Vector2.up * 15, q.info.desc, Color.white, 11);
                    }
                }
                else
                {
                    switch (q.kind)
                    {
                        case "chest":
                            int lid = q.opened < 0 ? 0 : q.age - q.opened < .3f ? 1 : 2;
                            // shortcut: one sprite per size, tinted by kind; swap for per-kind chest art when it exists
                            var bc = BoxCol(q); bool big = BigBox(q);
                            Art.Sprite(big ? "chest" : "coffer", lid, p, false, 10, q.used ? new Color(.35f, .33f, .38f) : Color.Lerp(Color.white, bc, q.box == "gold" ? 0 : .45f)); // the dais reliquary or the coffer
                            float open = q.opened < 0 ? 0 : Mathf.Clamp01(1.4f - (q.age - q.opened)); // the light inside spills out and settles
                            if (!q.used) Art.Light(p + Vector2.up * (big ? 44 : 14), 60 + 90 * open + (q.box == "gold" ? 0 : 20), bc.A(q.opened < 0 ? .45f : .55f + .45f * open));
                            if (open > 0) Art.Glow(p + Vector2.up * (big ? 46 : 14), 34 * open, bc.A(.5f * open), 11);
                            break;
                        case "altar":
                            Art.Sprite("altar", q.paid ? 1 : 0, p, layer: 10);
                            Art.Sprite("circle", Mathf.Min(3, (int)(q.fill * 4)), p, layer: 10);
                            Art.Light(p + Vector2.up * 46, 120 + 50 * q.fill, new Color(1, .22f, .2f, .65f + .35f * q.fill));
                            Rooms.Fire(p + new Vector2(-45, 88), 1, .5f); Rooms.Fire(p + new Vector2(45, 88), 2, .5f); // its two candles
                            break;
                        case "rift":
                            // one colossal fallen angel; its chest crack is the rift (frames 0-3 shimmer, frame 4 = sealed)
                            Art.Sprite("colossus", q.used ? 4 : Mathf.FloorToInt(q.age * 5) % 4, p, layer: 10);
                            if (q.used) Art.Text(p + Vector2.up * 14, "닫힌 하늘의 틈", ice);
                            else
                            {   // heaven leaks through the crack in its chest
                                float beat = .8f + .2f * Mathf.Sin(q.age * 3);
                                Art.Light(p + Vector2.up * 118, 170 * beat, new Color(.72f, .66f, 1, .95f));
                                Art.Glow(p + Vector2.up * 118, 30 * beat, new Color(.8f, .75f, 1, .45f), 11);
                            }
                            break;
                        case "forge": Art.Sprite("statue", 0, p, layer: 9); Art.Light(p + Vector2.up * 84, 76, ice.A(.4f)); break;
                        case "throne": break;
                        case "town": Town.Draw(q.id, p, q.age, G.modal == null && (G.P.b.p - p).sqrMagnitude < 60 * 60); break;
                        case "spring": Events.DrawSpring(p, q.age, q.used); break;
                        case "event": Events.Draw(q.id, p, q.age, q.used, G.modal == null && (G.P.b.p - p).sqrMagnitude < 90 * 90); break;
                        default:
                            string npc = q.kind == "shop" ? "npc_broker" : "npc_orobas";
                            if (q.kind == "shop") { Art.Sprite("stall", 0, p, layer: 9); Rooms.Fire(p + new Vector2(46, 62), 5, .95f); Art.Light(p + new Vector2(-30, 50), 90, new Color(1, .8f, .55f, .5f)); }
                            else
                            {
                                Art.Sprite("dtable", 0, p, layer: 9); // behind Orobas so the dealer stays readable
                                var lamp = p + Vector2.up * 112;
                                Art.Sprite("chandelier", Art.Anim("chandelier", 6, q.age), lamp, layer: 9);
                                Rooms.Fire(lamp + Vector2.up * 30, 7, 1.35f);
                                Art.Rect(new Rect(lamp.x, lamp.y + 54, 1, Mathf.Max(0, G.room.PxH - lamp.y - 54)), new Color32(76, 70, 80, 255), 9);
                            }
                            Art.Sprite(npc, Art.Anim(npc, 2, q.age), p, G.P.b.p.x < p.x, 10);
                            if ((G.P.b.p - p).sqrMagnitude < 90 * 90 && G.modal == null)
                                Art.Text(p + Vector2.up * (q.kind == "shop" ? 112 : 69), q.speech, Color.white, 12, true);
                            break;
                    }
                }
                if (G.modal != null || G.P.dead || !Available(q) || !Near(q)) continue;
                string verb = q.kind switch {
                    "chest" => BoxName(q) + " 열기", "tarot" => "타로 카드팩 열기", "relic" => (q.info?.name ?? "성물") + " 줍기", "hell" => q.choice ? "하나만 고르기" : "줍기",
                    "shop" => "천계 브로커와 거래", "forge" => Items.ForgeHint, "throne" => "반역의 왕좌", "town" => Town.Prompt(q.id), "spring" => "영혼의 샘", "event" => Events.Verb(q.id), "dice" => "오로바스와 주사위 굴리기",
                    "altar" => q.paid ? "꾹 누르기" : $"피의 제단 · 꾹 (골드 {Cost(false)})",
                    "rift" => Items.relicUp >= Items.UP_MAX ? "천계 균열 · 완전체" : q.paid ? "꾹 누르기" :
                        $"성물 강화 · 꾹 (골드 {Cost(true)})",
                    _ => null };
                if (verb == null) continue;
                float height = q.kind == "chest" && BigBox(q) ? 78 : q.id == "collector" ? 118 : Defs[q.kind].label; // the big chest sits on a dais
                var label = p + Vector2.up * height;
                Art.Text(label, "[E] " + verb, q.kind == "chest" && q.box != "gold" ? Color.Lerp(gold, BoxCol(q), .6f) : gold);
                if (q.paid)
                {
                    Art.Rect(new Rect(label.x - 20, label.y - 9, 40, 3), Color.black, 13);
                    Art.Rect(new Rect(label.x - 19, label.y - 8, Mathf.Round(38 * q.fill), 1),
                        q.kind == "rift" ? ice : red, 14);
                }
            }
        }

        enum Phase { Bet, Hold, Won, Guess }
        static Phase phase;
        static readonly int[] dice = new int[5], bloodBets = { 3, 6, 12 };
        static readonly bool[] held = new bool[5];
        static readonly (string name, float multiplier)[] hands = {
            ("노 페어", 0), ("원 페어", 0), ("투 페어", 0), ("트리플", 1),
            ("스트레이트", 2), ("풀하우스", 1.5f), ("포카드", 3), ("파이브", 10) };
        static string result;
        static int stake, winnings, doubles, baseDie;
        static bool souls, showHand;
        static int Roll() => G.rng.Next(1, 7);

        static void OpenDice(Prop q)
        {
            table = q;
            phase = Phase.Bet;
            showHand = false;
            result = q.rounds > 0 ? "판돈을 고르세요" : "오늘은 여기까지";
            G.modal = Modal.Dice;
        }

        static int Rank()
        {
            var groups = dice.GroupBy(v => v).Select(g => g.Count()).OrderByDescending(n => n).ToArray();
            if (groups[0] == 5) return 7;
            if (groups[0] == 4) return 6;
            if (groups[0] == 3) return groups[1] == 2 ? 5 : 3;
            if (groups.Length == 5 && dice.Max() - dice.Min() == 4) return 4;
            if (groups[0] == 2) return groups[1] == 2 ? 2 : 1;
            return 0;
        }

        static void Bet(int amount, bool soulBet)
        {
            if (table.rounds <= 0 || (soulBet ? G.P.hp <= amount : G.P.blood < amount)) return;
            if (soulBet) G.P.hp -= amount; else G.P.blood -= amount;
            table.rounds--;
            souls = soulBet; stake = amount; doubles = 0; winnings = 0;
            for (int i = 0; i < dice.Length; i++) { dice[i] = Roll(); held[i] = false; }
            phase = Phase.Hold; showHand = true;
            result = "남길 주사위를 고르고 한 번 더 굴릴 수 있다";
        }

        static void Settle(bool reroll)
        {
            for (int i = 0; i < dice.Length; i++)
            {
                if (reroll && !held[i]) dice[i] = Roll();
                held[i] = false;
            }
            int rank = Rank();
            var hand = hands[rank];
            winnings = Mathf.RoundToInt(stake * hand.multiplier);
            result = hand.name + (winnings > 0 ? " ×" + hand.multiplier : " · 꽝");
            int packs = stake >= 12 && rank >= 6 ? 1 : 0; // tarot is scarce: only the top hand at a high stake pays a pack
            for (int i = 0; i < packs; i++) Spawn("tarot", table.body.p);
            if (packs > 0) result += " + 타로 카드팩 " + packs + "개 (방에 놓였다)";
            phase = winnings > 0 ? Phase.Won : Phase.Bet;
        }

        static void Collect()
        {
            if (G.Chance(.70f))
            {
                int value = winnings * 2;
                if (souls) Player.Heal(value); else G.P.blood += value;
                result = souls ? "영혼 보상 · 반 칸 ×" + value : "골드 +" + value;
            }
            else
            {
                bool hell = G.Chance(.75f);
                Spawn(hell ? "hell" : "tarot", table.body.p);
                result = (hell ? "지옥 아이템" : "타로 카드팩") + " (방에 놓였다)";
            }
            phase = Phase.Bet;
        }

        static void Guess(int direction)
        {
            int next = Roll();
            int sign = next.CompareTo(baseDie);
            if (sign == 0) result = next + " · 무승부, 상금 유지";
            else if (sign == direction) { winnings *= 2; result = next + " · 성공! 상금 두 배"; }
            else { winnings = 0; result = next + " · 실패, 상금을 잃었다"; }
            phase = winnings > 0 ? Phase.Won : Phase.Bet;
        }

        static bool Button(Rect r, string text, KeyCode key, bool enabled = true) => Ui.Button(r, text, 15, key, enabled);

        static void Pips(Rect face, int value)
        {
            // Each bit is one square on the die's 3 by 3 grid, read left to right.
            int mask = value switch { 1 => 16, 2 => 257, 3 => 273, 4 => 325, 5 => 341, _ => 365 };
            for (int i = 0; i < 9; i++)
                if ((mask & (1 << i)) != 0)
                    Ui.Box(new Rect(face.x + 14 + i % 3 * 16, face.y + 14 + i / 3 * 16, 8, 8),
                        value == 1 || value == 4 ? red : Color.black);
        }

        public static void OnGUI()
        {
            if (G.modal != Modal.Dice || table == null) return;
            float x = Ui.W / 2 - 300;
            Ui.Box(Ui.Full, new Color(.05f, .02f, .04f, .78f));
            Ui.Frame(new Rect(x, 54, 600, 432), new Color(.16f, .07f, .10f), gold);
            void Line(int y, string text, int size, Color color) => Ui.Label(Ui.Mid(y, 580, 40), text, size, color, TextAnchor.MiddleCenter);
            Line(66, "오로바스의 다이스 포커", 26, gold);
            Line(104, $"남은 판 {table.rounds}회     골드 {G.P.blood}     영혼 {G.P.hp * .5f:0.#}칸", 16, Color.white);
            Line(144, phase == Phase.Guess ? "기준 주사위" : showHand ? hands[Rank()].name : "판돈을 고르세요", 20, ice);
            if (phase == Phase.Guess)
            {
                var face = new Rect(x + 266, 194, 68, 68);
                Ui.Frame(face, Color.white, gold); Pips(face, baseDie);
            }
            else if (showHand)
            {
                for (int i = 0; i < 5; i++)
                {
                    var face = new Rect(x + 89 + i * 88, held[i] ? 184 : 194, 68, 68);
                    Ui.Frame(face, held[i] ? gold : Color.white, held[i] ? red : gold);
                    Pips(face, dice[i]);
                    if (phase != Phase.Hold) continue;
                    var key = (KeyCode)((int)KeyCode.Alpha1 + i);
                    if (Button(new Rect(face.x - 4, 269, 76, 31), $"{i + 1} {(held[i] ? "해제" : "고정")}", key) || Ui.Click(Ui.Hover(face)))
                        held[i] = !held[i];
                }
            }
            Line(303, result, 15, Color.white);
            Rect left = new(x + 58, 350, 230, 42), right = new(x + 312, 350, 230, 42);
            switch (phase)
            {
                case Phase.Bet:
                    for (int i = 0; i < bloodBets.Length; i++)
                    {
                        int amount = bloodBets[i];
                        if (Button(new Rect(x + 20 + i * 140, 350, 132, 42), $"{i + 1} · 골드 {amount} 걸기",
                            (KeyCode)((int)KeyCode.Alpha1 + i), table.rounds > 0 && G.P.blood >= amount))
                            Bet(amount, false);
                    }
                    if (Button(new Rect(x + 440, 350, 140, 42), "4 · 영혼 반 칸", KeyCode.Alpha4,
                        table.rounds > 0 && G.P.hp > 1)) Bet(1, true);
                    if (Button(new Rect(x + 217, 400, 166, 32), "닫기 (Esc)", KeyCode.Escape))
                    { table = null; G.modal = null; }
                    break;
                case Phase.Hold:
                    if (Button(left, "다시 굴리기 (R)", KeyCode.R)) Settle(true);
                    else if (Button(right, "이대로 정산 (Enter)", KeyCode.Return)) Settle(false);
                    break;
                case Phase.Won:
                    if (Button(left, "상금 받기 (Enter)", KeyCode.Return)) Collect();
                    else if (Button(right, $"더블 업 {doubles}/3 (D)", KeyCode.D, doubles < 3))
                    {
                        doubles++; baseDie = Roll(); phase = Phase.Guess;
                        result = "다음 주사위가 높을까 낮을까? 같으면 무승부";
                    }
                    if (phase == Phase.Won) Line(398, "상금 " + winnings + (souls ? " × 영혼 반 칸" : " 골드"), 15, ice);
                    break;
                case Phase.Guess:
                    if (Button(left, "낮다 (←)", KeyCode.LeftArrow)) Guess(-1);
                    else if (Button(right, "높다 (→)", KeyCode.RightArrow)) Guess(1);
                    break;
            }
            Line(436, "이 판은 공정합니다.", 15, gold);
        }
    }
}
