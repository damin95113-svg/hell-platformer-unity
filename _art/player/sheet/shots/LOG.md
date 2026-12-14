
## round 01 · min 12/75 · vs the spec · shots\rounds\r01\sheet.png
- r01.1 face unreadable (skin on darkest step, eye in another part) -> flat skin, eye as a mark on the head part, lens split round it
- r01.2 boots and hat melted into wine -> base 3 on DARK parts, pink cuffs and brim trim
- r01.3 dead frames rotated out of the cell -> squash pile under the hat instead of rot

## round 02 · min 17/75 · vs the spec · shots\rounds\r02\sheet.png
- r02.1 every figure fails the lit edge check: ink outline on the darkest wine -> backdrop to a crimson mid of the bible (the strips are depth-keyed), dark-wine reading judged on contact.png
- r02.2 face mark not counted: the eye has lens px beside it that are not head -> the lens part is named face
- r02.3 charm reads as a feather on the hat and changes shape -> smaller, whole-px centre, hung left of the crown

## round 03 · min 21/75 · vs the spec · shots\rounds\r03\sheet.png
- r03.1 last dead frames showed half a face under the hat -> the hat drops over the head, no head drawn
- r03.2 crown stubby for a witch hat -> crown 1 px taller, tip bent back
- r03.3 figure sat 2 px right of the cell centre -> root 1 px left, brim on the centre line; dash feet down to the floor row

## round 04 · min 24/75 · vs the spec · shots\rounds\r04\sheet.png
- r04.1 charm changed shape frame to frame where it overlapped the tip -> 4x4 cells hung clear of the tip, 2x2 silver core
- r04.2 open hand in throw and hurt was 1 px of skin -> hand radius 1.9
- r04.3 run and idle read at 1x on dark wine (contact.png): nothing bigger open

COMPLETE (min 26/75): a complete working version exists. From here every round spends the time on the biggest difference or the next lever (process.md §9.1).

## round 05 · min 28/75 · vs the spec · shots\rounds\r05\sheet.png
- r05.1 Orobas: vest hidden under a thick sleeve, mane and tail lost on wine -> wider vest, thinner arm, mane and tail one step up
- r05.2 Orobas cup read as a funnel -> straight-sided cup
- r05.3 broker reads (hood void, pack, vial): nothing open
TICK view-drawn n/a (min 30/75): game strips: one side view facing right per cell, no front or back view is drawn
TICK side-parts n/a (min 30/75): no part is placed with fig.z: every part lies on the profile plane
TICK limb-split (min 30/75): run frames at 8x (zoom.png): near boot DARK step 3 with a hot-pink cuff, far boot one step down with a dark-pink cuff; both told apart in contact and pass
TICK marks-hold (min 30/75): eye 1x2 ink on flat skin between two lens px, cuffs 3x1, charm 2x2 silver in ink, checker in 2x2 blocks: all hold at 1x on wine in contact.png
TICK whole-px (min 30/75): one fixed root per cell, every offset a whole px (by, hb, feet), charm centre rounded; cut.mjs prints each frame's box: feet on row 31, x box steady in idle
TICK floor n/a (min 30/75): sprite strips carry no contact shadow (shadow drawn by nobody; the cells are depth-keyed to alpha)

## round 06 · min 32/75 · vs the spec · shots\rounds\r06\sheet.png
- r06.1 dead frame 2 was a squashed standing figure -> knocked back onto the seat: hips down 3 px, lean back, hat lifting off [timing]
- r06.2 dead frame 2 touched the cell's left edge -> root 2 px right
- r06.3 manifest had no hold times -> a comment line per sheet with frames and fps [timing]
SPENT views (min 34/75) n/a: game strips in one side view facing right (the contract's sheets); no turnaround is part of the deliverable
  evidence: n/a: does not apply to this brief (not checked)

## round 07 · min 36/75 · vs the spec · shots\rounds\r07\sheet.png
- r07.1 nothing bigger open on the round sheet: 25 of 25 figures read on the lit frame [figures]
- r07.2 poncho hem and hat tip already lag per pose (run 1-2 px, dash 4-5 px, fall lift 4 px) [cloth]
- r07.3 cards follow the hand, scatter in hurt, leave in the throw flick; charm lags the tip [carried]
SPENT figures (min 37/75): round 7: 25 of 25 actor boxes read with exact masks (edge 100 %, face mark on every frame that shows a face)
  evidence: gap closed in r07: 25 figure(s) read on the lit frame; it was 25 of 25 figure(s) fail the lit check (p-idle:1, p-idle:2) in r01
SPENT timing (min 37/75): frame order and holds written per sheet in sheets_player.txt; run is contact/down/pass per leg with 1 px bob each way; every action has a wind-up or a settle frame (throw 0, dead 0-1)
  evidence: no number measures this lever: the reason stands
SPENT cloth (min 37/75): hem and back lining take flare/lift per pose: 0 idle, 1-2 px run, 4-5 px dash, lift 4 px in the fall, pressed down in the rise; visible in contact.png
  evidence: no number measures this lever: the reason stands
SPENT carried (min 37/75): card fan rides the hand through idle and run, one card in the wind-up, none in the flick, two knocked loose in hurt; the charm hangs clear of the tip and lags it by 1-2 px
  evidence: no number measures this lever: the reason stands

## round 08 · min 38/75 · vs the spec · shots\rounds\r08\sheet.png
- r08.1 v2 witch: face a pink cluster, cards on the cheek -> hand moved forward
- r08.2 charm an oversized ring -> small crescent
- r08.3 poncho short and speckled -> one lining band

HANDOVER EARLY (min 40/75, 54 %): every measured item is closed, the look list is ticked and all five levers are spent or do not apply; the strips are delivered and a second capture is byte-identical; the coordinator merges this worker with others and gains nothing from idle minutes

## round 09 · min 9/75 · vs the spec · shots\rounds\r09\sheet.png
- r09.1 brief changed by the coordinator: the witch is dropped, the hero is now the red imp of hero_ref.png -> whole player rig rewritten
- r09.2 lone-px 1.5 % from checker lining -> gone with the witch
- r09.3 next: imp body reads as clutter under the head -> thicker arm, clearer chest

## round 10 · min 19/75 · vs the spec · shots\rounds\r10\sheet.png
- r10.1 7 faces failed: crown plate the same value as the red skin -> plate to the horn ramp's darkest step
- r10.2 forearm 1 px and grey on grey -> arm r 2, claw r 2.4
- r10.3 shot crescent 5 px in a 10x8 cell -> R 2.6, fills the cell

## round 11 · min 21/75 · vs the spec · shots\rounds\r11\sheet.png
- r11.1 19 faces fail: dark crown plate sits within 0.09 of the red skin's value -> plate to the pale bone step
- r11.2 idle feet merged into one -> stance 3 / -3
- r11.3 lone-px 1.6 %: gems, bell, teeth gaps are meant single px; look again after the face fix

## round 12 · min 22/75 · vs the spec · shots\rounds\r12\sheet.png
- r12.1 7 faces still at 0.09-0.10: what is round the face is the ears, the same red -> ears one step down the ramp
- r12.2 crown plate now pale bone, gem reads
- r12.3 body under the arm is a red mass -> look at chest

## round 13 · min 23/75 · vs the spec · shots\rounds\r13\sheet.png
- r13.1 6 faces at 0.09: chin meets the red upper arm -> black collar band over the arm, under the chin
- r13.2 ears a step darker: head stands off them
- r13.3 run legs: far foot lost behind the loincloth in down frames

## round 14 · min 25/75 · vs the spec · shots\rounds\r14\sheet.png
- r14.1 [figures] hurt and dead:1 at 0.09: small shut mouth leaves a red blob -> a yell, 6 x 3 with a teeth row
- r14.2 collar band and bell now read under the chin (idle, run)
- r14.3 lone-px 1.6 %: single-px gems and fang gaps; check after this

## round 15 · min 26/75 · vs the spec · shots\rounds\r15\sheet.png
- r15.1 [figures] hurt, dead:1 still 0.09: ears drooped along the cheek -> ears up in both
- r15.2 lone-px 1.7 %: four 1-px maw gaps per grin -> one 3-px maw between two fangs
- r15.3 crescent gem 1 px -> 2 px along the blade

## round 16 · min 28/75 · vs the spec · shots\rounds\r16\sheet.png
- r16.1 [figures] hurt, dead:1 stay at 0.09 after ears up and the yell: the ears ARE the skin's red by the reference; left as measured
- r16.2 grin with one 3-px maw read as an O -> fangs every third px, 2-px maw pairs
- r16.3 lone-px 1.6 %

## round 17 · min 29/75 · vs the spec · shots\rounds\r17\sheet.png
- r17.1 lone-px 1.6 %: far limbs, far ear and horn, wing and hair carried 1-px form tones -> flat, one step down
- r17.2 [figures] hurt and dead:1 at 0.09, unchanged
- r17.3 body under the collar: arm covers the tan chest; kept, the bell and collar carry the read

COMPLETE (min 30/75): a complete working version exists. From here every round spends the time on the biggest difference or the next lever (process.md §9.1).
TICK limb-split (min 31/75): imp run frames at 9x (zoom.png): near leg bright red with a grey claw foot, far leg flat dark red with a darker foot; told apart in contact and flight
TICK marks-hold (min 31/75): white 2x2 eyes, cream teeth row with 2-px maw pairs, 2x2 magenta gem, 2x2 gold bell on a black collar, 2-px crescent gem: all hold at 1x on wine in contact.png
TICK whole-px (min 31/75): one fixed root per cell, every pose offset a whole px (by, ear, tt, feet); cut.mjs prints each frame's box: feet on row 39 in grounded frames, x mid 21-21.5 across idle

## round 18 · min 31/75 · vs the spec · shots\rounds\r18\sheet.png
- r18.1 [figures] jump:2 joined the fails: every red round the face sits within 0.1 luma of the skin -> ear insides tan and large, far ear tan
- r18.2 lone-px 1.5 %
- r18.3 near ear lost its red rim to the tan -> tan 1 px lower

## round 19 · min 33/75 · vs the spec · shots\rounds\r19\sheet.png
- r19.1 [figures] 1 left, hurt at 0.09: head sheared into the far-arm claw -> less shear, head 1 px up
- r19.2 ear rim red again, tan inside reads at 1x
- r19.3 lone-px 1.5 %: what is left is 1-px rim and shade tones on 2-px limbs

## round 20 · min 34/75 · vs the spec · shots\rounds\r20\sheet.png
- r20.1 lone-px 1.5 %: 674 of the 1155 lone px are outline ink on diagonal edges of horns, ears and tail (1.1 % of figure px are lone colour px); the spiky silhouette is the brief
- r20.2 upper arm hid the vest and chest -> thinner at the shoulder, elbow 0.6 lower: purple vest shows
- r20.3 NPC strips restored from round 7's final view (npcfix.mjs): they stay as delivered

## round 21 · min 38/75 · vs the spec · shots\rounds\r21\sheet.png
- r21.1 [soft] loincloth was rigid in every pose -> pinned at the belt, free end trails 1-3 px (run, dash, throw flick)
- r21.2 lone-px 1.5 %, cause as in r20
- r21.3 nothing else measured open
SPENT motion (min 38/75): idle 4 frames: body down 1 px on frames 2-3, ears and tail tip follow one frame late; run: contact, down, flight per leg with ears and tail streaming, body +1/-2 px; dash low lean with ears swept; throw wind-up then flick
  evidence: no number measures this lever: the reason stands

## round 22 · min 39/75 · vs the spec · shots\rounds\r22\sheet.png
- r22.1 lone-px 1.5 %: tried tail and near foot flat: 1.49 %, and the tail lost its form -> reverted
- r22.2 682 of 1174 lone px are outline ink on 1-px diagonals of horns, ears, tail, crescent: 0.87 % by themselves; not reachable without blunting the silhouette the reference asks for
- r22.3 delivered strips re-shot: byte-identical
SPENT cloth (min 40/75): ears, tail tip and loincloth are pinned at one end and trail the motion by whole px (ear/earB/tt/cl per pose); zoom.png run, dash
  evidence: no number measures this lever: the reason stands
SPENT carried (min 40/75) n/a: sprite strips for Unity, cut from the albedo view: no engine light ships, and the art bible forbids glow in the sheets
  evidence: n/a: does not apply to this brief (not checked)

## round 23 · min 153/75 · vs the spec · shots\rounds\r23\sheet.png
- r23.1 final: all 27 figures read; delivered strips re-shot byte-identical
- r23.2 lone-px 1.5 % stays open: outline ink on 1-px diagonals of horns, ears, tail
- r23.3 tan chest mostly hidden by the weapon arm

HANDOVER (min 154/75, 205 %)
