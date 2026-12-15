// Player: movement (run, variable jump, coyote, buffers, air jumps, dash toward the cursor, platform drop; tech: slam/pogo, dash-jump, perfect dodge), hurt/heal/death, firing, drawing.
using System.Collections.Generic;
using UnityEngine;
namespace Hell
{
    public static class Player
    {
        // Fun bar numbers (CONTRACT.md)
        const float RUN = 135, ACC_GROUND = .05f, ACC_AIR = .08f;
        const float JUMP_V = 365.1f;            // sqrt(2 * 980 * 68): apex ~68 px
        const float JUMP_CUT = .45f, FALL_G = 1.6f, COYOTE = .10f, JUMP_BUF = .12f;
        const float DASH_T = .13f, DASH_V = 370, DASH_CD = 1.5f, DASH_BUF = .12f, FIRE_BUF = .12f; // same 48 px dash, faster
        const float MOM_T = 2, MOM_STEP = .06f, MOM_DASH = .15f; const int MOM_MAX = 3; // kill momentum: +6% move/attack speed per kill (cap 3), 2 s, each kill shaves the dash cooldown
        const float INV = 1f, HURT_T = .25f, DEATH_BEAT = .75f, DEATH_ZOOM = 1.8f, THROW_T = .15f;
        internal const float DEATH_SLOW = .3f; // speed of the world while dying: the beat above lasts 2.5 s on the clock
        const float BEAT = .9f; // low-soul heartbeat period
        static readonly Color PINK = Pal.Pink, DUST = new(.55f, .45f, .5f);

        static float coyote, jumpBuf, dashBuf, fireBuf, dashT, dashCd, dashCdMax = DASH_CD, dropT, hurtT, deathT, throwT, throwCd, fireFace, animT;
        static float momT; static int momN;
        // Tech (skill ceiling, base numbers untouched): down+melee in the air slams (pogo off an enemy, shockwave on landing);
        // jump during a ground dash keeps some dash speed; a dash through an enemy bullet gives cooldown back once per dash.
        const float SLAM_V = 520, SLAM_BOUNCE = .8f, SLAM_R = 30, SLAM_MUL = 1.2f, SHOCK_MUL = .7f, CARRY = .55f, CARRY_DRAG = 150, DODGE_CD = .6f;
        static bool slamming, carry, dodged, dashGround; static float bounceT;
        static bool dashFrame, dashReady = true, skid, dashSpare; static float afterDash; // dashSpare: twinshadow's second charge; afterDash: shadow set grace after a dash
        static float squash; // feel only: > 0 tall (jump), < 0 wide (land); decays back to 1:1
        static Vector2 dashStepStart;
        static int airLeft; static bool airDash, cutDone = true, wasGround; static Vector2 dashDir;
        struct Ghost { public Vector2 p; public bool flip; public float t; }
        static readonly List<Ghost> ghosts = new(); static int ghostTick;

        /// True while the feet are on a solid tile or platform (as of the last tick).
        public static bool Grounded => G.P.b.ground;
        public static bool DashInvulnerable => G.P.dashing || dashFrame;
        static int MomMax => MOM_MAX + 2 * Items.Count("musk");
        /// Shadowlord: a kill gives the dash back at once.
        public static void ResetDash() { dashCd = 0; dashSpare = Items.HasHell("twinshadow"); }
        /// Dash readiness for a HUD pip: 0 = just used, 1 = ready.
        public static float DashCd01 => dashCdMax <= 0 ? 1 : 1 - Mathf.Clamp01(dashCd / dashCdMax);
        /// True for a short moment after hurt (hurt pose, no steering).
        public static bool Stunned => hurtT > 0;
        /// Move and attack speed multiplier from kill momentum (1 = none).
        public static float Haste => 1 + MOM_STEP * momN;

        public static void Init() { Sfx.Init(); G.OnRoomEnter += () => { ghosts.Clear(); dropT = 0; slamming = carry = false; G.P.b.drop = false; Melee.Reset(); if (Items.Set("사냥", 5)) momN = 0; };
            G.OnKill += _ => { momN = Mathf.Min(MomMax, momN + 1); momT = MOM_T; dashCd -= MOM_DASH; };
        }
        internal static void ShowAttackPose() => throwT = THROW_T;

        public static void Reset()
        {
            coyote = jumpBuf = dashBuf = fireBuf = dashT = dashCd = dropT = hurtT = deathT = throwT = throwCd = fireFace = animT = 0;
            dashFrame = dashSpare = false; afterDash = 0; dashCdMax = DASH_CD; momT = 0; momN = 0; airLeft = 0; airDash = true; cutDone = true; wasGround = false; dashReady = true; skid = false; squash = 0; ghosts.Clear(); Melee.Reset();
            slamming = carry = dodged = dashGround = false; bounceT = 0;
        }

        public static void Tick()
        {
            var P = G.P; var b = P.b; float dt = G.DT;
            dashFrame = false;
            dashStepStart = b.C;
            for (int i = ghosts.Count - 1; i >= 0; i--) { var gh = ghosts[i]; gh.t -= dt; if (gh.t <= 0) ghosts.RemoveAt(i); else ghosts[i] = gh; }
            if (P.dead)
            {
                deathT += dt; b.g = 1; b.v.x = Mathf.MoveTowards(b.v.x, 0, 300 * dt); b.drop = false; Phys.Move(b);
                Cam.Focus(b.C, Mathf.SmoothStep(0, 1, deathT / (DEATH_BEAT * .5f)), DEATH_ZOOM, leaveRoom: true);
                if (deathT >= DEATH_BEAT && G.modal == null) G.modal = Modal.Dead;
                return;
            }
            animT += dt;
            if (P.inv > 0) P.inv = Mathf.Max(0, P.inv - dt);
            afterDash -= dt; bounceT -= dt; hurtT -= dt; coyote -= dt; jumpBuf -= dt; dashBuf -= dt; fireBuf -= dt; dashCd -= dt; dropT -= dt; throwT -= dt; throwCd -= dt; fireFace -= dt;
            squash *= Mathf.Exp(-14 * dt); Sfx.Tick();
            bool ready = dashCd <= 0; if (ready && !dashReady) { Fx.Burst(b.C, PINK, 6, 45, .3f, 1, 0); Sfx.Play(Snd.DashReady); } dashReady = ready; // dash is back: a pink pop on the body
            if (Inp.jump) jumpBuf = JUMP_BUF;
            if (Inp.dash) dashBuf = DASH_BUF;
            if (Inp.fireDown) { fireBuf = Weapons.UsesDeliberateTiming ? .18f : FIRE_BUF; throwCd = 0; }
            if (Inp.melee) { if (!b.ground && Inp.down && !P.dashing && hurtT <= 0) StartSlam(b); else Melee.Swing(); }

            var S = Items.S; if ((momT -= dt) <= 0 && !Items.Set("사냥", 5)) momN = 0; // the hunt set keeps the momentum for the whole room
            float run = RUN * S.moveSpd * Haste, ix = Inp.x;
            if (b.ground) { coyote = COYOTE; airLeft = S.airJumps; airDash = true; carry = false; }

            // dash start
            if (dashCd <= 0 && Items.HasHell("twinshadow")) dashSpare = true; // a full cooldown refills both charges
            if (dashBuf > 0 && !P.dashing && (dashCd <= 0 || dashSpare) && (b.ground || airDash))
            {
                // toward the cursor; aiming into the floor one stands on slides along it
                var d = P.aim;
                if (b.ground && d.y < 0) d = new Vector2(Mathf.Abs(d.x) > .05f ? d.x : P.face, 0);
                dashDir = d.sqrMagnitude > .001f ? d.normalized : new Vector2(P.face, 0);
                if (!b.ground) airDash = false;
                dashGround = b.ground || coyote > 0; slamming = carry = dodged = false; // a dash cancels a slam
                P.dashing = true; dashT = DASH_T; dashBuf = 0; jumpBuf = 0; cutDone = true;
                if (dashCd <= 0) { dashCdMax = DASH_CD * S.dashCdMul; dashCd = dashCdMax; } else dashSpare = false; // the spare charge leaves the running cooldown alone
                ghostTick = 0;
                if (dashDir.x != 0) P.face = dashDir.x > 0 ? 1 : -1;
                squash = .25f * Mathf.Abs(dashDir.y) - .2f * Mathf.Abs(dashDir.x); // stretched along the dash
                Fx.Burst(b.p + Vector2.up * 4, DUST, 6, 60, .25f, 2, 100); Sfx.Play(Snd.Dash);
                Weapons.OnDashStart(); // ends a dagger combo; a maul wind-up survives the dash
                Melee.Cancel(); // dash cancels the swing; a swing pressed during the dash is buffered by Melee
            }

            if (Melee.Tick()) { throwT = THROW_T; fireFace = .3f; squash = -.12f; } // the body leans into the swing

            if (P.dashing)
            {
                dashFrame = true;
                b.g = 0; b.v = dashDir * DASH_V; b.drop = false;
                if (ghostTick++ % 2 == 0) ghosts.Add(new Ghost { p = b.p, flip = P.face < 0, t = .2f });
                dashT -= dt;
                if (jumpBuf > 0 && dashGround && Mathf.Abs(dashDir.y) < .5f) // dash-jump: trade the rest of the i-frames for speed
                {
                    float vx = dashDir.x * DASH_V * CARRY; EndDash(b); b.g = 1; b.v.x = vx; DoJump(b); coyote = 0; carry = true;
                }
                else if (dashT <= 0) EndDash(b);
            }
            else if (slamming)
            {
                b.g = 0; b.v = new Vector2(0, -SLAM_V); b.drop = false;
                if (ghostTick++ % 2 == 0) ghosts.Add(new Ghost { p = b.p, flip = P.face < 0, t = .2f });
                SlamHit(b);
            }
            else
            {
                // run
                if (hurtT <= 0)
                {
                    float acc = run / (b.ground ? ACC_GROUND : ACC_AIR);
                    bool turning = b.ground && ix * b.v.x < -60; // reversing at speed kicks up a skid puff, once per turn
                    if (turning && !skid) Fx.Burst(b.p + new Vector2(Mathf.Sign(b.v.x) * 4, 2), DUST, 3, 40, .2f, 2, 100);
                    skid = turning;
                    if (carry && ix * b.v.x >= 0 && Mathf.Abs(b.v.x) > run) b.v.x = Mathf.MoveTowards(b.v.x, Mathf.Sign(b.v.x) * run, CARRY_DRAG * dt); // dash-jump speed bleeds off slowly
                    else b.v.x = Mathf.MoveTowards(b.v.x, ix * run, acc * dt);
                    if (carry && Mathf.Abs(b.v.x) > run && ghostTick++ % 3 == 0) ghosts.Add(new Ghost { p = b.p, flip = P.face < 0, t = .15f });
                }
                // jump / drop / air jump
                if (jumpBuf > 0)
                {
                    if (b.ground && Inp.down && OnPlatform(b)) { dropT = .2f; jumpBuf = 0; b.ground = false; coyote = 0; }
                    else if (b.ground || coyote > 0) { DoJump(b); coyote = 0; }
                    else if (Inp.jump && airLeft > 0) { airLeft--; DoJump(b); } // air jump only on a fresh press, never from the buffer
                }
                if (!cutDone && b.v.y > 0 && !Inp.jumpHeld) { b.v.y *= JUMP_CUT; cutDone = true; }
                if (b.v.y <= 0) cutDone = true;
                b.g = b.v.y < 0 ? FALL_G : 1;
                b.drop = dropT > 0;
                float lunge = Weapons.RelicLunge != 0 ? Weapons.RelicLunge : Melee.Lunge; // only speeds up toward the slash, never brakes a run or a knockback
                if (lunge != 0 && hurtT <= 0 && b.v.x * Mathf.Sign(lunge) < Mathf.Abs(lunge)) b.v.x = lunge;
            }

            if (!P.dashing && b.v.y > 0) CornerNudge(b);
            float vyBefore = b.v.y;
            Phys.Move(b);
            if (b.ground && !wasGround && !P.dashing && vyBefore < -100) { squash = -Mathf.Clamp(-vyBefore * .0006f, .1f, .3f); Sfx.Play(Snd.Land, -vyBefore / 450); if (vyBefore < -150) Dust(b); }
            wasGround = b.ground;
            if (slamming && b.ground) Shock(b);
            if (P.hp <= 2 && P.maxHp > 2 && Mathf.Repeat(animT, BEAT) < dt) { Fx.Spark(b.C + Vector2.up * 6, new Vector2(0, 25), PINK, .4f, 2); Sfx.Play(Snd.Heart); } // low souls: a pink mote on each heartbeat
            if (momN > 0 && G.Chance(.15f * momN)) Fx.Spark(b.p + new Vector2(G.Range(-5, 5), G.Range(2, 16)), new Vector2(-b.v.x * .2f, 30), Pal.Gold, .25f, 1); // momentum: gold motes off the body

            // spikes
            if (Phys.OnSpike(b) && Hurt(1, b.p + Vector2.down * 8) && !P.dead) b.v.y = Mathf.Max(b.v.y, 200);

            // fire (never locks movement)
            bool held = Inp.fire || fireBuf > 0;
            if (held)
            {
                fireFace = .3f;
                // shortcut: Weapons has no shot callback, so the throw pose just repeats while the button is held; add Weapons.OnShot if it looks off
                if (!Weapons.UsesDeliberateTiming && throwCd <= 0) { throwT = THROW_T; throwCd = .3f / Mathf.Max(.1f, S.atkSpd); }
            }
            if (!P.dashing)
            {
                if (fireFace > 0 && Mathf.Abs(P.aim.x) > .05f) P.face = P.aim.x > 0 ? 1 : -1;
                else if (ix != 0) P.face = ix > 0 ? 1 : -1;
            }
            var hand = b.p + new Vector2(P.face * 6, 13);
            Weapons.Fire(hand, P.aim, held, Inp.fireUp);
        }

        static void DoJump(Body b)
        {
            b.v.y = JUMP_V; jumpBuf = 0; cutDone = false; b.ground = false; squash = .25f; Sfx.Play(Snd.Jump);
            Dust(b);
        }
        static void EndDash(Body b)
        {
            G.P.dashing = false; b.v *= .4f; squash = -.1f; Fx.Burst(b.C, DUST, 4, 40, .2f, 2, 0); if (Items.Set("그림자", 5)) afterDash = .5f; G.OnDashEnd?.Invoke();
        }

        static void StartSlam(Body b)
        {
            slamming = true; carry = false; ghostTick = 0; squash = .3f; Melee.Cancel();
            Fx.Burst(b.C, PINK, 5, 50, .2f, 1, 0); Sfx.Play(Snd.Swing);
        }

        /// Slam falling into an enemy: hit it and pogo back up with the air dash restored.
        static void SlamHit(Body b)
        {
            var feet = new Rect(b.p.x - b.w / 2 - 2, b.p.y - SLAM_V * G.DT - 2, b.w + 4, b.h / 2 + SLAM_V * G.DT);
            G.Each(e =>
            {
                if (!slamming || !feet.Overlaps(e.R)) return;
                float d = Weapons.Power * SLAM_MUL; var src = Weapons.Crit(ref d);
                e.Hurt(d, Vector2.down, src, 80);
                slamming = false; b.v = new Vector2(0, JUMP_V * SLAM_BOUNCE); cutDone = true; airDash = true; bounceT = .15f; squash = .3f;
                Fx.Burst(new Vector2(b.p.x, e.R.yMax), Pal.Gold, 8, 110, .25f, 2, 200); Cam.Kick(Vector2.down * 4); Sfx.Play(Snd.Hit);
            });
        }

        /// Slam landing: a short shockwave along the floor.
        static void Shock(Body b)
        {
            slamming = false;
            G.EachIn(b.p + Vector2.up * 8, SLAM_R, e => { float d = Weapons.Power * SHOCK_MUL; var src = Weapons.Crit(ref d); e.Hurt(d, new Vector2(e.C.x < b.p.x ? -1 : 1, .6f), src, 180); });
            for (int sg = -1; sg <= 1; sg += 2) for (int i = 0; i < 5; i++) Fx.Spark(b.p + new Vector2(sg * 4, 2), new Vector2(sg * G.Range(80, 180), G.Range(10, 50)), i < 2 ? Pal.Gold : DUST, .25f, 2, 200);
            Cam.Kick(Vector2.down * 4); Sfx.Play(Snd.Land, 1);
        }

        static void Dust(Body b) => Fx.Burst(b.p + Vector2.up * 2, DUST, 5, 50, .25f, 2, 100);

        /// A jump that only clips a ceiling corner by up to 4 px slides past it instead of bonking.
        static void CornerNudge(Body b)
        {
            float head = b.p.y + b.h + b.v.y * G.DT;
            if (!Blocked(b, b.p.x, head)) return;
            for (int d = 1; d <= 4; d++)
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    float x = b.p.x + sg * d;
                    if (!Blocked(b, x, head) && !Blocked(b, x, b.p.y + 1) && !Blocked(b, x, b.p.y + b.h / 2) && !Blocked(b, x, b.p.y + b.h - 1)) { b.p.x = x; return; }
                }
        }
        static bool Blocked(Body b, float x, float y) => G.room.AtW(x - b.w / 2 + .01f, y) == Room.SOLID || G.room.AtW(x + b.w / 2 - .01f, y) == Room.SOLID;

        static bool OnPlatform(Body b)
        {
            var r = G.room; float y = b.p.y - 1;
            byte l = r.AtW(b.p.x - b.w / 2 + 1, y), m = r.AtW(b.p.x + b.w / 2 - 1, y);
            return b.on != null || l != Room.SOLID && m != Room.SOLID && (l == Room.PLAT || m == Room.PLAT);
        }

        public static void Draw()
        {
            var P = G.P; var b = P.b; bool flip = P.face < 0;
            var trail = momN > 0 ? Pal.Gold : PINK; // a gold trail while kill momentum runs
            foreach (var gh in ghosts) Hell.Draw.Sprite("player_dash", 0, gh.p, gh.flip, 29, trail.A(gh.t / .2f * .5f));
            Melee.Draw();
            bool flash = !P.dead && hurtT > HURT_T - .08f; // white the moment a hit lands, then the blink
            if (!P.dead && !flash && P.inv > 0 && G.Blink(P.inv, 20)) return; // blink
            string s; int f;
            if (P.dead) { s = "player_dead"; f = Hell.Draw.Once(s, 6, deathT); }
            else if (P.dashing) { s = "player_dash"; f = Hell.Draw.Anim(s, 16, DASH_T - dashT); }
            else if (hurtT > 0) { s = "player_hurt"; f = 0; }
            else if (throwT > 0) { s = "player_throw"; f = Hell.Draw.Once(s, 2 / THROW_T, THROW_T - throwT); }
            else if (!b.ground) { s = "player_jump"; f = b.v.y > 0 ? 0 : 1; }
            else if (Mathf.Abs(b.v.x) > 10) { s = "player_run"; f = Hell.Draw.Anim(s, 12, animT); }
            else { s = "player_idle"; f = Hell.Draw.Anim(s, 4, animT); }
            if (P.dead) // everything but the body goes dark
                Hell.Draw.Rect(new Rect(b.C.x - 600, b.C.y - 400, 1200, 800), Color.black.A(.94f * Mathf.Clamp01(deathT / (DEATH_BEAT * .8f))), 28);
            float ph = Mathf.Repeat(animT, BEAT), beat = P.hp <= 2 && P.maxHp > 2 && !P.dead ? Mathf.Max(0, 1 - Mathf.Abs(ph - .05f) / .07f) + .6f * Mathf.Max(0, 1 - Mathf.Abs(ph - .25f) / .07f) : 0; // lub-dub
            float sq = P.dead ? 0 : squash;
            Hell.Draw.Sprite(s, f, b.p, flip, 30, Color.Lerp(Color.white, new Color(1, .35f, .45f), beat * .7f), 0, 1 - sq * .7f, flash, 1 + sq);
        }

        /// Damage in half souls. from = where the hit came from (knockback away from it). Ignored (false) while dead, invulnerable or dashing.
        public static bool Hurt(int halves, Vector2 from)
        {
            var P = G.P; var b = P.b;
            if (P.dead || P.inv > 0 || DashInvulnerable || bounceT > 0 || halves <= 0) return false; // bounceT: a pogo off an enemy is not hurt by its body
            if (Weapons.Absorb()) return false; // feather shield, ward or gold armour took it
            slamming = carry = false;
            if (Items.HasCurse("thirteen") && G.Chance(Items.CurseCost)) halves *= 2; // superstition: every hit counts twice (the fate set: half of them)
            P.hp = Mathf.Max(0, P.hp - halves);
            P.inv = INV * Items.S.invMul; hurtT = HURT_T; cutDone = true;
            float dx = b.C.x - from.x; int sx = Mathf.Abs(dx) < .5f ? -P.face : (dx > 0 ? 1 : -1);
            b.v = new Vector2(sx * 150, 150);
            Cam.Shake(3); Fx.Burst(b.C, PINK, 8, 90);
            G.OnPlayerHurt?.Invoke();
            if (P.hp <= 0 && !Hub.Revive()) { P.dead = true; deathT = 0; ghosts.Clear(); Shots.Clear(); Fx.Burst(b.C, PINK, 16, 140, .6f, 3); }
            return true;
        }
        /// Hurt if the rect touches the player's body.
        public static bool DashHitsProjectile(Vector2 from, Vector2 to, float radius, out Vector2 contact)
        {
            contact = to;
            if (!(DashInvulnerable || afterDash > 0) || G.P.dead) return false; // the shadow set: bullets (only) still pass for a moment after a dash

            var body = G.P.b;
            // Sweep in the player's reference frame to cover a shot and dash crossing in one fixed tick.
            Vector2 start = from - (dashFrame ? dashStepStart : body.C), end = to - body.C;
            Vector2 delta = end - start;
            float enter = 0, exit = 1;
            if (!SweepAxis(start.x, delta.x, body.w / 2 + radius, ref enter, ref exit) ||
                !SweepAxis(start.y, delta.y, body.h / 2 + radius, ref enter, ref exit)) return false;
            contact = Vector2.LerpUnclamped(from, to, enter);
            if (DashInvulnerable && !dodged) // perfect dodge: once per dash, a dash through a bullet gives cooldown back
            {
                dodged = true; dashCd -= DODGE_CD;
                Fx.Burst(body.C, Pal.Cyan, 10, 110, .3f, 2, 0); Fx.Num(body.C + Vector2.up * 16, "회피!", Pal.Cyan); Sfx.Play(Snd.DashReady);
            }
            return true;
        }

        static bool SweepAxis(float start, float delta, float extent, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < .0001f) return Mathf.Abs(start) <= extent;
            float a = (-extent - start) / delta, b = (extent - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter <= exit;
        }

        public static bool HurtIn(Rect r, int halves, Vector2 from) => r.Overlaps(G.P.b.R) && Hurt(halves, from);
        /// At least t seconds of invulnerability from now.
        public static void Inv(float t) => G.P.inv = Mathf.Max(G.P.inv, t);

        public static void Heal(int halves)
        {
            var P = G.P; if (P.dead || halves <= 0) return;
            int was = P.hp; P.hp = Mathf.Min(P.maxHp, P.hp + halves);
            if (P.hp > was && Items.HasHell("pact")) Weapons.Blast(P.b.C, 70, 2, Pal.Pink); // the blood pact: every heal bursts
        }
    }
}
