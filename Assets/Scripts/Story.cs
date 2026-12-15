// Story: the opening cutscene, the fall into the throne room, and the talk scenes (Modal.Talk).
// Scripts are lines; a line with `art` is a full-screen cutscene panel, else a dialogue box over the world.
// Illustrations are greybox shapes for now (Panel): swap each case for a sprite when the art lands.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Hell
{
    public static class Story
    {
        public readonly struct Line { public readonly string who, text, art; public Line(string who, string text, string art = null) { this.who = who; this.text = text; this.art = art; } }
        static Line L(string who, string text) => new(who, text);
        static Line Art(string art, string text) => new(null, text, art);
        const string ME = "졸병", PRIEST = "흑사제", SMITH = "대장장이", COLLECTOR = "수집가", BROKER = "천계 브로커", OROBAS = "오로바스", HINT = null;

        static readonly Dictionary<string, Line[]> SCRIPTS = new()
        {
            ["intro"] = new[]
            {
                Art("tower", "지옥은 위로 쌓인 탑이다. 꼭대기 왕좌에는 왕 벨리알이 앉아 있다."),
                Art("grunt", "나는 그 탑 맨 아래층의 졸병. 하는 일은 왕좌 계단 닦기."),
                Art("relic", "그날, 하늘이 찢어지고 무언가 떨어졌다."),
                Art("grab", "천계의 성물. 졸병이 쥐기엔 너무 반짝였다."),
                Art("kick", "당연히 들켰다. 그리고 구덩이로 걷어차였다."),
                Art("fall", "......끝없이, 떨어졌다."),
            },
            ["hub"] = new[]
            {
                L(PRIEST, "하늘에서 졸병이 떨어지다니. 그것도 성물을 쥐고."),
                L(ME, "아야야... 여, 여기가 어디야?"),
                L(SMITH, "버려진 옛 왕좌의 방이다. 벨리알에게 쫓겨난 놈들이 모이는 곳이지."),
                L(COLLECTOR, "히히, 그 반짝이는 거... 천계 물건이잖아? 만져 봐도 돼?"),
                L(ME, "안 돼! ...아마도."),
                L(PRIEST, "성물을 쥔 자는 왕좌에 오를 자격이 있다. 반역을 해 볼 텐가?"),
                L(ME, "반역? 내가? 계단 닦던 내가?"),
                L(SMITH, "위로 올라가 층마다 군주를 쓰러뜨려라. 쓰러지면 이 방으로 굴러떨어질 거다."),
                L(COLLECTOR, "올 때 왕관 조각을 주워 오면, 좋은 걸 보여 줄게. 히히."),
                L(PRIEST, "문은 저 오른쪽 위에 있다. 가라, 졸병. 아니... 반역자."),
                L(HINT, "오른쪽 위의 문 앞에서 E를 눌러 출정한다. 마을 사람들에게도 E로 말을 걸 수 있다."),
            },
            ["fight1"] = new[]
            {
                L(ME, "벨리알의 졸개들이다! 이 성물, 진짜 쓸 수 있는 거겠지?"),
                L(HINT, "마우스로 조준, 클릭으로 공격 · F 근접 · Shift 대시 · Space 점프"),
                L(HINT, "대시하는 동안에는 맞지 않는다. 적 탄을 대시로 뚫으면 완벽 회피."),
                L(ME, "좋아. 반역, 시작이다."),
            },
            ["fight1_again"] = new[] { L(ME, "또 이 계단이군. 이번엔 꼭대기까지 간다.") },
            ["room:Start"] = new[]
            {
                L(ME, "조용한 방이네. 저 석상 앞에서 성물이 웅웅 떨린다."),
                L(HINT, "쉬는 방. 석상에 골드를 바쳐 성물을 벼릴 수 있다."),
            },
            ["room:Shop"] = new[]
            {
                L(BROKER, "어서 와, 꼬마 악마. 골드만 있으면 천국 물건도 지옥에 와."),
                L(ME, "천계 물건을 왜 지옥에서 팔아?"),
                L(BROKER, "...그건 영업 비밀이야. 구경은 공짜고."),
            },
            ["room:Chest"] = new[]
            {
                L(ME, "보물상자가 둘이다! 둘 다 내 거... 겠지?"),
                L(HINT, "보물 방의 상자는 하나만 열 수 있다. 하나를 열면 나머지는 잠긴다."),
            },
            ["room:Altar"] = new[]
            {
                L(ME, "피 냄새가 진동한다. 골드를 바치라는 제단이야."),
                L(HINT, "피의 제단. E를 꾹 눌러 골드를 바치고 보상을 받는다."),
            },
            ["room:Rift"] = new[]
            {
                L(ME, "하늘이 찢어진 자국이다. 성물이 저쪽으로 끌려가려 해."),
                L(HINT, "천계 균열. E를 꾹 눌러 골드를 바치면 성물이 강해진다."),
            },
            ["room:Dice"] = new[]
            {
                L(OROBAS, "한 판 하겠나, 꼬마. 주사위는 정직하다. 나처럼."),
                L(ME, "...말이 말을 한다."),
                L(OROBAS, "말이 말을 하는 게 지옥에서 제일 덜 이상한 일이다."),
            },
            ["room:Heal"] = new[] { L(ME, "따뜻한 샘이다. 영혼이 다시 차오르는 느낌...") },
            ["room:Event"] = new[] { L(ME, "이 방은 뭔가 이상해. 무슨 일이 벌어질지 모르겠다.") },
        };

        // ---------- flow ----------
        static Line[] cur; static int at; static float lineAt; static Action done;
        static string pending; static int wait;
        static bool falling; static int landWait;
        /// Bot runs use their own save key: no story there, so QA never waits on a talk box.
        static bool Off => Hub.key != "hellcoup_meta";
        public static bool Seen(string id) => Hub.M.seen.Contains(id);
        static void Mark(string id) { if (!Seen(id)) { Hub.M.seen.Add(id); Hub.Save(); } }
        public static bool NeedIntro => !Off && !Seen("intro");

        public static void Init() => G.OnRoomEnter += OnEnter;

        public static void Play(string id, Action then = null)
        {
            cur = SCRIPTS[id]; at = 0; lineAt = Time.unscaledTime; done = then; G.modal = Modal.Talk;
        }

        /// Title, first time: the cutscene over a fresh throne room (G.NewRun(true) already ran), then the fall.
        public static void Intro() => Play("intro", () =>
        {
            var p = G.P; float top = G.room.PxH - 2 * Room.T;
            p.b.p = new Vector2(G.room.slots[0].x - 3 * Room.T, top); p.b.v = new Vector2(0, -160); p.b.ground = false; // the gap between the two ledges over the throne
            Cam.Snap(); falling = true;
        });

        static void OnEnter()
        {
            if (Off || Hub.on || G.room == null) return;
            var t = G.room.type; string id = null;
            if (t == RoomType.Fight && G.floor == 1 && NodeMap.Current?.Row == 0 && !Hub.Done("win")) id = Seen("fight1") ? "fight1_again" : "fight1";
            else if (t != RoomType.Fight && t != RoomType.Boss && !Seen("room:" + t)) id = "room:" + t;
            if (id != null) { pending = id; wait = 16; } // after the fade-in (Rooms.FadeTicks), so the room is on screen
        }

        /// Game.Tick, before the player: the fall (input locked until it lands), then any room talk waiting for its fade.
        public static void Tick()
        {
            if (falling)
            {
                Inp.Clear(); Inp.x = 0; Inp.fire = Inp.jumpHeld = Inp.up = Inp.down = false;
                if (G.P.b.ground)
                {
                    falling = false; landWait = 45;
                    Cam.Shake(10); Sfx.Play(Snd.Boom); Fx.Burst(G.P.b.p, new Color(.55f, .5f, .5f), 24, 160, .6f, 3); Fx.Burst(G.P.b.p, Pal.Gold, 10, 90, .5f, 2);
                }
                else if (G.Chance(.6f)) Fx.Spark(G.P.b.p + new Vector2(G.Range(-8, 8), 30), new Vector2(0, 120), Color.white.A(.6f), .25f, 1); // wind streaks
                return;
            }
            if (landWait > 0) { Inp.Clear(); Inp.x = 0; if (--landWait == 0) Play("hub", () => Mark("intro")); return; }
            if (pending != null && --wait <= 0) { string id = pending; pending = null; if (id != "fight1_again") Mark(id); Play(id); }
        }

        // ---------- the talk modal ----------
        const float CPS = 38; // letters a second
        static int Shown => Mathf.Min(cur[at].text.Length, Mathf.FloorToInt((Time.unscaledTime - lineAt) * CPS));

        /// Hud.Update while G.modal == Modal.Talk.
        public static void Update()
        {
            if (cur == null) { G.modal = null; return; }
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; } // skip the whole scene
            bool next = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
            if (!next) return;
            if (Shown < cur[at].text.Length) { lineAt = -999; return; } // first press finishes the line
            if (++at >= cur.Length) Close(); else lineAt = Time.unscaledTime;
        }

        static void Close()
        {
            cur = null; G.modal = null; Inp.Clear(); // the advancing key must not jump or open a door
            var d = done; done = null; d?.Invoke();
        }

        /// Hud.OnGUI while G.modal == Modal.Talk.
        public static void OnGUI()
        {
            if (cur == null) return;
            var l = cur[at]; string text = l.text.Substring(0, Shown);
            bool more = Shown >= l.text.Length && Mathf.Cos(Time.unscaledTime * 6) > 0;
            if (l.art != null)
            {
                Ui.Box(Ui.Full, Color.black);
                float h = Mathf.Min(380, Ui.W * .9f * 9 / 16), w = h * 16 / 9;
                var frame = Ui.Mid(30, w, h);
                Panel(frame, l.art, Time.unscaledTime - lineAt);
                Ui.Label(Ui.Mid(30 + h + 22, Mathf.Min(820, Ui.W - 40), 60), text, 20, Color.white, TextAnchor.UpperCenter);
                Ui.Label(new Rect(Ui.W - 260, Ui.H - 30, 248, 22), (more ? "▼ " : "") + "Space 다음 · Esc 건너뛰기", 12, Color.white.A(.5f), TextAnchor.MiddleRight);
                return;
            }
            float bw = Mathf.Min(760, Ui.W - 24);
            var box = Ui.Mid(Ui.H - 140, bw, 118);
            if (!Ui.Skin(box, "ui_panel")) Ui.Frame(box, new Color32(22, 6, 12, 240), Pal.Gold);
            float tx = box.x + 20;
            if (l.who != null)
            {
                var face = new Rect(box.x + 14, box.y + 14, 90, 90);
                Ui.Frame(face, new Color32(40, 30, 38, 255), Pal.Gold.A(.6f), 1);
                Portrait(face, l.who);
                Ui.Label(new Rect(face.xMax + 14, box.y + 10, 300, 26), l.who, 18, Pal.Gold, TextAnchor.MiddleLeft);
                tx = face.xMax + 14;
            }
            else Ui.Label(new Rect(tx, box.y + 10, 300, 26), "안내", 15, Pal.Gold.A(.7f), TextAnchor.MiddleLeft);
            Ui.Label(new Rect(tx, box.y + 40, box.xMax - tx - 20, 70), text, 17, Color.white, TextAnchor.UpperLeft);
            Ui.Label(new Rect(box.xMax - 250, box.yMax - 26, 236, 20), (more ? "▼ " : "") + "Space 다음 · Esc 건너뛰기", 11, Color.white.A(.5f), TextAnchor.MiddleRight);
        }

        static readonly Dictionary<string, string> FACE = new()
        {
            [ME] = "player_idle", [PRIEST] = "npc_priest", [SMITH] = "npc_smith", [COLLECTOR] = "npc_collector", [BROKER] = "npc_broker", [OROBAS] = "npc_orobas",
        };
        /// The speaker's own sheet fitted in the box, keeping its aspect; a grey silhouette where there is none yet.
        static void Portrait(Rect r, string who)
        {
            Rect uv = default;
            var tex = FACE.TryGetValue(who, out var sheet) ? Draw.Tex(sheet, 0, out uv) : null;
            if (tex == null)
            {
                Ui.Box(new Rect(r.center.x - 16, r.y + 18, 32, 30), Grey(.45f)); Ui.Box(new Rect(r.center.x - 26, r.y + 50, 52, 36), Grey(.45f));
                Ui.Label(r, "?", 22, Color.white.A(.5f), TextAnchor.MiddleCenter);
                return;
            }
            float fw = uv.width * tex.width, fh = uv.height * tex.height, k = Mathf.Min((r.width - 8) / fw, (r.height - 8) / fh);
            var o = GUI.color; GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(r.center.x - fw * k / 2, r.yMax - 4 - fh * k, fw * k, fh * k), tex, uv);
            GUI.color = o;
        }

        // ---------- greybox illustrations ----------
        static Color Grey(float v, float a = 1) => new Color(v, v, v, a);
        /// One cutscene panel drawn from boxes in a 16:9 frame (0..1 coordinates, y down). age = seconds on screen, for a little motion.
        // shortcut: greybox shapes stand in for the six illustrations; replace with Ui.Sprite("story_<art>") once they are painted.
        static void Panel(Rect f, string art, float age)
        {
            Ui.Box(f, Grey(.16f));
            void B(float x, float y, float w, float h, float v, float a = 1) => Ui.Box(new Rect(f.x + x * f.width, f.y + y * f.height, w * f.width, h * f.height), Grey(v, a));
            void Gold(float x, float y, float w, float h, float a = 1) => Ui.Box(new Rect(f.x + x * f.width, f.y + y * f.height, w * f.width, h * f.height), Pal.Gold.A(a));
            void Imp(float x, float y, float s, float v) { B(x, y + .1f * s, .08f * s, .16f * s, v); B(x + .005f * s, y, .02f * s, .05f * s, v); B(x + .055f * s, y, .02f * s, .05f * s, v); B(x + .01f * s, y + .26f * s, .06f * s, .06f * s, v); } // horns, head-body, feet
            float bob = Mathf.Sin(age * 2) * .01f;
            switch (art)
            {
                case "tower":
                    B(0, .85f, 1, .15f, .1f);
                    for (int i = 0; i < 6; i++) { float w = .5f - i * .065f; B(.5f - w / 2, .85f - (i + 1) * .12f, w, .115f, .3f + i * .04f); }
                    Gold(.47f, .07f, .06f, .06f); Gold(.45f, .05f, .1f, .015f, .6f); // the throne at the top
                    break;
                case "grunt":
                    B(0, .78f, 1, .22f, .24f);
                    for (int i = 0; i < 5; i++) B(.55f + i * .08f, .78f - (i + 1) * .1f, .45f, .1f, .34f); // the stair
                    Imp(.3f, .5f + bob, 1, .7f); B(.4f, .62f, .1f, .015f, .55f); B(.48f, .7f, .04f, .06f, .5f); // the mop
                    break;
                case "relic":
                    B(0, .78f, 1, .22f, .24f); Imp(.2f, .48f, 1, .6f);
                    float y = Mathf.Repeat(age * .35f, .6f);
                    Gold(.62f, .05f + y, .035f, .07f); Gold(.635f, 0, .005f, .05f + y, .35f); // the relic and its light trail
                    B(.5f, 0, .3f, .02f, .7f); // the tear in the sky
                    break;
                case "grab":
                    Ui.Halo(new Vector2(f.center.x, f.center.y), f.height * (.35f + .03f * Mathf.Sin(age * 3)), Pal.Gold.A(.35f));
                    Imp(.42f, .3f, 2.2f, .7f); Gold(.47f, .36f, .06f, .12f);
                    break;
                case "kick":
                    B(0, .78f, 1, .22f, .24f); B(.36f, .6f, .14f, .4f, .05f); // the pit
                    B(.1f, .25f, .18f, .53f, .5f); B(.26f, .5f, .14f, .06f, .5f); // a big guard, kicking
                    Imp(.42f + age * .02f, .35f - age * .02f, 1, .7f); Gold(.47f, .38f - age * .02f, .02f, .04f);
                    break;
                case "fall":
                    Ui.Box(f, Grey(.06f));
                    for (int i = 0; i < 14; i++) { float sx = (i * .37f) % 1, sy = Mathf.Repeat(i * .23f - age * 1.4f, 1.2f) - .2f; B(sx, sy, .004f, .18f, .5f, .5f); }
                    Imp(.46f, .35f + bob * 2, 1.2f, .7f); Gold(.5f, .32f, .02f, .04f);
                    break;
            }
            Ui.Outline(f, Grey(.5f));
            Ui.Label(new Rect(f.x + 8, f.y + 6, 300, 18), "[그레이박스 일러스트 · " + art + "]", 11, Color.white.A(.45f), TextAnchor.MiddleLeft, false);
        }
    }
}
