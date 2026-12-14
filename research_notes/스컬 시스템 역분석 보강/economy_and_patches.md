# Skul: The Hero Slayer — in-run economy, healing, and patch history (to v1.9.1)

Source key (used throughout):
- STEAM = official SouthPAW/Neowiz announcements on Steam, read through the Steam news API for app 1147560. Link form: `https://store.steampowered.com/news/app/1147560/view/<id>`. Where the id could not be captured, the news hub is linked and the post is named by title and date.
- FANDOM = skul.fandom.com (community wiki; pages are undated and several look pre-1.5/1.6 — treat numbers as version-dependent).
- NAMU = namu.wiki Korean community wiki (page last edited 2026-09-09; lists current version as v1.09.01.1f5).

## 1. Gold: sources, amounts, shop prices, reroll, food, Headless, Quintessence Artisan

### Takeaway
Structure and rules of the gold economy are well documented (sources, shop layout, restock rule, sell-back values), but hard price tables are not published in any source reached: only a few point values exist (a first-shop item at 400-500 gold, sell-back 176/211/281/421 by rarity). The developers explicitly tuned gold so that it "remains an important currency that users will have to strategically spend".

### Cited Findings
- Gold sources listed: killing enemies, Evil Druid buff, Thief skull passive, Gold gates (gold reward rooms), destroying items (needs Witch trait Ancient Alchemy), special event stages, hidden gold rooms — [FANDOM Collector](https://skul.fandom.com/wiki/Collector)
- Door colours: plain orange door = gold reward, yellow door with a chest = item chest, green door with a skull = skull reward — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Shop frequency: guaranteed twice per chapter (once before the adventurer mini-boss, once before the boss); chapter 5 has only one shop — [FANDOM Shop](https://skul.fandom.com/wiki/Shop); same "once before, once after the mid-boss" in [NAMU stages](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%ED%85%8C%EC%9D%B4%EC%A7%80%20%EB%B0%8F%20%EC%A0%81)
- Shop contents: always 1 meal (Chef) and 4 items (Collector); Headless and Quintessence Artisan appear only sometimes; Artisan sells exactly 1 random quintessence for gold and it cannot be rerolled — [FANDOM Shop](https://skul.fandom.com/wiki/Shop), [FANDOM Quintessence Artisan](https://skul.fandom.com/wiki/Quintessence_Artisan)
- v1.6 (2022-08-02): "The number of Black Market Collector's sales stands has increased by 1" (reason given: after 1.5 the item pool grew and wanted items became harder to find) — [STEAM 1.6 notes](https://store.steampowered.com/news/app/1147560/view/4587497456697641451). Conflict: FANDOM and NAMU both still say 4 items; they may predate 1.6 or count differently.
- Shop rarity by chapter: chapter 1 shop goes up to Rare, chapter 2 up to Unique, and from chapter 3 Legendary items can appear — [NAMU stages](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%ED%85%8C%EC%9D%B4%EC%A7%80%20%EB%B0%8F%20%EC%A0%81) (Korean wording is ambiguous between "only" and "up to")
- Only concrete price found: a "Carleon" item in the first shop costs 400-500 gold; the Carleon Insignia item pays 30 gold per Carleon item on each map change — [NAMU items](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Restock (reroll): added 2020-08-28 as "for a fixed price, you can now request that the Collector restocks its items" — [STEAM EA #14](https://store.steampowered.com/news/app/1147560/view/3788045105527101623). Later behaviour: each restock raises both item prices and the restock price up to a cap — [NAMU characters](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EB%93%B1%EC%9E%A5%EC%9D%B8%EB%AC%BC); "every time you reroll... the price to reroll increases" — [FANDOM Collector](https://skul.fandom.com/wiki/Collector). v1.7.0 "Increased the reroll cost for repeatedly rerolling the Collector's items" — [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596)
- Sell/destroy value (Witch trait Ancient Alchemy, level 1 / level 2): Common 176 / 352, Rare 211 / 422, Unique 281 / 562, Legendary 421 / 842 gold — [FANDOM Witch](https://skul.fandom.com/wiki/Witch); NAMU confirms 421 per level, max 842, varying by rarity — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Selling an item in the shop returns it to the pool, so a reroll can offer it again — [FANDOM Collector](https://skul.fandom.com/wiki/Collector)
- Price scaling by progress exists and was reduced on 2020-06-23: "Decreased the rate of item price increase as the game progresses. The increased amount of gold earned in [later] parts of the game has also been decreased accordingly." — [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014)
- v1.0.2 (2021-01-27) economy easing: more gold from gold piles after clearing a map, lower Black Market item prices, lower restock cost, lower gold cost for the Temple Priest blessing and for Little Gust / Lion's Sword, higher health-orb drop rate in chapters 2-4 — [STEAM 1.0.2](https://store.steampowered.com/news/app/1147560/view/4050393736333656449)
- Headless: trades his displayed skull for the skull you currently have equipped (default skull allowed); no bone fragments are given for the traded skull; displayed skull is random, Common to Legendary — [FANDOM Headless](https://skul.fandom.com/wiki/Headless)
- Other gold sinks: Dark Priest (pay gold to reroll the current skull's skill, cost rises per use up to a cap), Little Gust & Lion's Sword (pay gold for a random item, cheaper than the shop, made cheaper again in 1.5), Altar of Greed event (kill waves while a gold counter rises; the counter becomes the price of the chest) — [NAMU characters](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EB%93%B1%EC%9E%A5%EC%9D%B8%EB%AC%BC), [NAMU stages](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%ED%85%8C%EC%9D%B4%EC%A7%80%20%EB%B0%8F%20%EC%A0%81)
- Dangerous Chest event: small chests hold gold or bones at low odds and traps at high odds; very rare outcomes are 9,999 gold or 100 bone fragments; one trap deals 50 damage — [NAMU stages](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%ED%85%8C%EC%9D%B4%EC%A7%80%20%EB%B0%8F%20%EC%A0%81)
- Enemies that die by their own suicide/"light tentacle" transformation in chapter 4 give no gold and no Dark Quartz — [NAMU stages](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%ED%85%8C%EC%9D%B4%EC%A7%80%20%EB%B0%8F%20%EC%A0%81)
- Treasure inscription (1.5, replaced "Miser"): at 2, one enemy per room carries a treasure chest with gold; at 4, the chest can also hold items — [STEAM 1.5 part 1](https://store.steampowered.com/news/app/1147560/view/3324233322398276841)
- Thief skull gold per enemy was cut in 1.4 (3 → 2 gold; other variants 5 → 3) — [STEAM 1.4 part 1](https://store.steampowered.com/news/app/1147560/view/3120434024088084280)

### Inferences
- The gold loop is: combat/gold doors → two fixed shops per chapter → items, food, optional quintessence; reroll and skill-reroll are escalating sinks with caps. Sell-back (176-421 at trait level 1) is roughly 40% of the one known buy price (400-500), which fits the NAMU remark that a bad cheap item can still be recouped by destroying it.
- The 2:3:4 style sell ratio (176/211/281/421 = 1 : 1.2 : 1.6 : 2.4) is the only published rarity price ratio; buy prices probably follow a similar curve but this is not sourced.

### Gaps
- No source reached gives: gold-room payout numbers, per-enemy gold drops, the Collector's buy price by rarity and chapter, the numeric restock price curve, food prices, or the Quintessence Artisan's price. FANDOM pages "Gold", "Black_Market", "Dark_Quartz", "Bone_Fragments", "Version_History" do not exist (404); the wiki's NPC pages carry no price tables.
- Whether the shop now shows 4 or 5 Collector stands (1.6 note vs both wikis) was not verified in-game.

## 2. Bones and Dark Quartz: sources, income, what they buy

### Takeaway
Bones are a per-run upgrade currency (destroy a skull for 5/11/23/44, awaken for 10/30/100); Dark Quartz is the permanent meta currency spent on Witch traits (30 to 6,000 per level), castle NPC second gifts (10 each), Grave Robber unlocks, and castle repairs (126,500 total).

### Cited Findings
- Awakening cost: Common→Rare 10, Rare→Unique 30, Unique→Legendary 100 bones (Common to Legendary = 140 total) — [FANDOM Arachne](https://skul.fandom.com/wiki/Arachne), [NAMU skulls](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Bones from destroying a skull: Common 5, Rare 11, Unique 23, Legendary 44 (sometimes 1 fewer, apparently rounding) — [NAMU skulls](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Leaving a map without picking up a skull auto-destroys it for its bones; the last skull and Little Bone cannot be destroyed for bones — [FANDOM Arachne](https://skul.fandom.com/wiki/Arachne)
- Arachne appears after each mini-boss and each chapter boss (floors 1-2, 2-1 ... 5-1) — [FANDOM Arachne](https://skul.fandom.com/wiki/Arachne)
- Harpy Knight (caged field NPC): free bones; "about 25" per NAMU, "random, up to 50" per FANDOM — [NAMU characters](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EB%93%B1%EC%9E%A5%EC%9D%B8%EB%AC%BC); contradicted in amount by [FANDOM Harpy Knight](https://skul.fandom.com/wiki/Harpy_Knight)
- Other bone sources: Treasure inscription, special event stages (Dang-Ka Knight defence pays bones or gold, more in later chapters) — [FANDOM Arachne](https://skul.fandom.com/wiki/Arachne), [NAMU stages](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%ED%85%8C%EC%9D%B4%EC%A7%80%20%EB%B0%8F%20%EC%A0%81)
- Dark Mirror level 4 unlock: three altars in Arachne rooms, 15 bones per stack, 10 stacks each (physical+magic attack +10% per stack; heal and max HP +10 per stack; attack speed and cooldown +10% per stack) — [NAMU Dark Mirror](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8), [FANDOM Dark Mirror](https://skul.fandom.com/wiki/Dark_Mirror). Before 1.7 surplus bones had no use after awakening — [NAMU characters](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EB%93%B1%EC%9E%A5%EC%9D%B8%EB%AC%BC)
- Dark Quartz drops from killing enemies and is spent at the Witch in the castle — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Witch trait tree (3 branches × 4 tiers; Common 10 levels, Rare 10 levels, Unique 2, Legendary 2). Cost per level: tier 1 = 30/60/.../300; tier 2 = 40/80/.../400; tier 3 = 700/1400; tier 4 = 3000/6000 — [FANDOM Witch](https://skul.fandom.com/wiki/Witch)
- Trait effects (max): Physical Attack +60% (6%/lv); Max HP +50 (5/lv); Power skulls take -20% damage; Reassemble = one revive at 30%/60% HP; Magic Attack +60%; swap cooldown -40%; Balance skill cooldown speed +30/60%; 10/20 barrier for 1 s on swap; crit +10%; quintessence cooldown -40%; Speed skulls +10/20% attack speed and +5/10% move speed; Ancient Alchemy = gold for destroying items — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); FANDOM words the HP trait as "+5% per level" — [FANDOM Witch](https://skul.fandom.com/wiki/Witch)
- Fox Hunter (castle, rescued in chapter 1): 1 free Common/Rare skull per run, a second for 10 Dark Quartz. Ogre Peddler (rescued in chapter 2): 1 free Common/Rare item, a second for 10 Dark Quartz — [FANDOM Fox Hunter](https://skul.fandom.com/wiki/Fox_Hunter), [FANDOM Ogre Peddler](https://skul.fandom.com/wiki/Ogre_Peddler)
- Death Knight (rescued in chapter 4): four cosmetic castle repairs costing 1,500 / 5,000 / 20,000 / 100,000 Dark Quartz — [NAMU characters](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EB%93%B1%EC%9E%A5%EC%9D%B8%EB%AC%BC); "purely aesthetic" — [FANDOM Death Knight](https://skul.fandom.com/wiki/Death_Knight)
- Grave Robber (added 1.1.0, random shop NPC): sells items/skulls/quintessences for Dark Quartz; a purchase permanently unlocks that entry into the normal drop pool; he stops appearing once everything is bought. FANDOM lists 38 items, 3 skulls (Davy Jones, Grave Digger, Stone Monkey), 5 quintessences (Balrog, Banshee, Phantom, Steel Golem, Wisp) — [FANDOM Grave Robber](https://skul.fandom.com/wiki/Grave_Robber), [STEAM 1.1.0](https://store.steampowered.com/news/app/1147560/view/4058278841272575945)
- Dark Quartz income tuning: 1.7.0 raised drop rates in chapters 1-3 and lowered them in chapter 4; 1.6 removed Dark Quartz from the Quintessence Sanctuary and Risky Box event rewards — [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596), [STEAM 1.6](https://store.steampowered.com/news/app/1147560/view/4587497456697641451)
- NAMU beginner tip: late chapters give "a considerable amount" of quartz, so pushing to chapters 3-4 is advised for farming — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Dark Mirror uses Dark Quartz in-run too: second starting skull/item at the Crafter devices, and up to 20 rerolls per run of the special shop pillar — [FANDOM Dark Mirror](https://skul.fandom.com/wiki/Dark_Mirror)

### Inferences
- Summing the FANDOM cost table: one trait branch = 1,650 + 2,200 + 2,100 + 9,000 = 14,950 Dark Quartz; all three = 44,850. With castle repairs (126,500) the long-tail sink is about 171,000 plus Grave Robber unlocks.
- Bone exchange rate: destroying returns about half of the next awakening step for Common (5 of 10), about a third for Rare (11 of 30), about a quarter for Unique (23 of 100); a full Common→Legendary awakening (140) needs about 28 Common or 3-4 Legendary skulls destroyed.

### Gaps
- Typical Dark Quartz or bone income per run is not stated numerically anywhere reached.
- Grave Robber prices per entry were not found.
- Exact Dark Quartz drop per enemy was not found.

## 3. Healing sources and player max HP

### Takeaway
Healing is deliberately scarce: the reliable source is one shop meal (20-60% of max HP), plus small HP orbs (about 10 HP each) and a few NPC/shrine sources. Base max HP is implied to be 100, rising to 150 with the Witch trait.

### Cited Findings
- Base HP: investing Dark Quartz raises base max HP "up to 150" and the trait gives +5 per level, max +50 — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer). At Early Access launch Rookie Mode added +100 max HP; on 2020-06-23 it became "decrease incoming damage by 50%" — [STEAM EA start](https://store.steampowered.com/news/app/1147560/view/2578811485586299131), [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014)
- Damage scale for reference: chapter 1 big Ent hits for 10+, chapter 3-4 suicide enemies 20+, mid-boss hits 10-20, mace warrior jump attack 30+; there is no post-hit invincibility — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- HP orbs: low drop chance from normal enemies; adventurers and bosses always drop them; each orb heals about 10 (final boss excepted) — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer). Orb drop rate raised in 1.0.2 (chapters 2-4) and again in 1.7.0 (all chapters) — [STEAM 1.0.2](https://store.steampowered.com/news/app/1147560/view/4050393736333656449), [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596)
- Food: 1 meal per shop; since 2020-07-21 food "heals a percentage of health rather than a fixed amount" — [STEAM EA #13](https://store.steampowered.com/news/app/1147560/view/4738301364299367344)
- Food heal values (FANDOM, by rarity): Common 30% (Hawaiian Pizza 40%); Rare 35% (Braised Moss Rock 20% + 30 barrier; Amanitas 50% with +30% damage taken); Unique 40% (Vampire Pudding 20%, Amanitas 10 years 30%); Legendary 40% (Chef's Special 50%, Korean Spicy Noodles 60% with doubled damage both ways, Amanitas 100 years 1% with all incoming damage set to 1). Buffs last 1-3 maps — [FANDOM Chef](https://skul.fandom.com/wiki/Chef). NAMU lists the same dishes with some different numbers (e.g. Half Burger 20%, Amanitas 10 years 50%) — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Halfling Girl (field NPC, 1.3.0) gives a healing herb; 1.7.0 values: Fruit of Love 15% → 20%, Moonlight Herb 25% → 30%, Inferno Flower 60% → 50% — [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596)
- Healing shrine (altar): heals nearby enemies while standing; destroying it gives the player healing over time; the defence shrine gives a 30 HP barrier (20 → 30 on 2020-08-28) — [FANDOM Shrines](https://skul.fandom.com/wiki/Shrines), [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer), [STEAM EA #14](https://store.steampowered.com/news/app/1147560/view/3788045105527101623)
- 2020-06-23: "Changed many 'max HP % healing' effects to 'static number healing' effects"; Altar of Energy healing reduced — [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014)
- Self-heal items exist but are rated low-efficiency; advice is to buy food first when HP is red — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Revive: Witch trait Reassemble, once per run at 30% / 60% HP — [FANDOM Witch](https://skul.fandom.com/wiki/Witch)
- Max HP growth in run: since 1.7.0 destroying a quintessence raises max HP by an amount that depends on its rarity — [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596); Dark Mirror spider altar +10 heal and +10 max HP per 15 bones; Dark Ability "+20/30% max HP"; stacked builds reach 300-400 HP — [NAMU Dark Mirror](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8)
- HP as a cost: the Remaining One NPC gives a random skull for 10% of max HP (leaves 1 HP if short), ignoring shields — [NAMU characters](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EB%93%B1%EC%9E%A5%EC%9D%B8%EB%AC%BC)
- Skull-specific heal: Ghoul "Digest" consumes flesh chunks to restore some health (1.4) — [STEAM Dev Blog #7](https://store.steampowered.com/news/app/1147560/view/4224935490638249215)
- Player request acknowledged after 1.0: "I need more ways to restore my HP during runs" — [STEAM Launch Q&A](https://store.steampowered.com/news/app/1147560/view/4050393736337568045)

### Inferences
- Base max HP = 100 (150 cap minus the +50 trait); no source states "100" outright.
- One meal at 30-40% of ~100-150 HP equals 30-60 HP, i.e. 2-4 mid-boss hits; with two shops per chapter the budgeted heal is under one full bar per chapter, which explains the dodge-first balance NAMU describes.

### Gaps
- Exact HP-orb drop chance and exact orb value per chapter not found; healing-shrine tick value not found; food price not found.
- FANDOM and NAMU disagree on some dish percentages; neither is version-stamped.

## 4. Death and run reset

### Takeaway
Sources confirm what persists (Dark Quartz spent on traits, rescued castle NPCs, Grave Robber unlocks, castle repairs, Dark Mirror level unlocks); none of the sources reached states in one sentence what is wiped, though every run-scoped system (gold, bones, skulls, items, quintessence, food buffs) is described as starting fresh.

### Cited Findings
- Each run starts from the default skull: once Little Bone is replaced "the only way to play as Little Bone again is to start a new run" — [FANDOM Skulls](https://skul.fandom.com/wiki/Skulls)
- Rescued castle officials "from then on out... will help you in the Demon Castle before you start each run" — [STEAM 1.0 launch](https://store.steampowered.com/news/app/1147560/view/4043637702545400147)
- Start-of-run gifts each run: 1 free skull (+1 for 10 quartz), 1 free item (+1 for 10 quartz), Evil Druid random buff — [FANDOM NPCs](https://skul.fandom.com/wiki/NPCs), [FANDOM Fox Hunter](https://skul.fandom.com/wiki/Fox_Hunter)
- Dark Quartz gathered in the run is shown on the Game Over screen — [STEAM EA #07](https://store.steampowered.com/news/app/1147560/view/3112492477899336169); "permanent upgrades are a big fun factor when it comes to rogue-lite games" — [STEAM 2020-06-05 feedback post](https://store.steampowered.com/news/app/1147560/view/3157533729854050065)
- Grave Robber purchases unlock entries permanently — [FANDOM Grave Robber](https://skul.fandom.com/wiki/Grave_Robber)
- Mid-run save: auto-save "continue where you left off" was planned for Q2 2021 and existed by 1.3.0 (that patch reset saved run data) — [STEAM Dev Blog #5](https://store.steampowered.com/news/app/1147560/view/4570566564990964951), [STEAM 1.3.0](https://store.steampowered.com/news/app/1147560/view/4056035920071287531). Quitting and relaunching restarts the current room in its entry state (usable to retry bosses or re-see shop rerolls) — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Dark Mirror: each cleared level (0-10) permanently unlocks a device (see section 6 table) — [FANDOM Dark Mirror](https://skul.fandom.com/wiki/Dark_Mirror)

### Inferences
- Lost on death: gold, bones, skulls, items, quintessence, inscriptions, food buffs. Kept: unspent and spent Dark Quartz, traits, rescued NPCs, unlocks, repairs. This matches every system description but is not quoted from a source.

### Gaps
- No explicit official or wiki sentence listing "lost on death" was found; whether unspent Dark Quartz is fully kept on death is implied (Game Over tally) but not quoted.

## 5. Item acquisition rules

### Takeaway
Reward choice is layered: pick 1 of 2 doors (gold / skull / item), then pick 1 of 3 items in an item room (since 1.7.0), 1 of 3 reward types after adventurers, and 1 of 7 after a boss; inventory is 2 skulls, 9 items, 1 quintessence.

### Cited Findings
- Door choice: after each cleared map two doors appear, drawn from three types (gold, skull, item) — [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014)
- Item room: "Players will now be given 3 reward options to choose from after clearing the Item Map" (1.7.0) — [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596); NAMU: choose 1 of 3 from the chest — [NAMU items](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Adventurer (mini-boss) room: three rewards appear — a skull, a quintessence, an item; taking one removes the other two, and destroying one counts as taking it; NAMU items page adds that the item is itself a 1-of-3 choice and that adventurer corpses can be looted (1.7.0) — [NAMU skulls](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC), [NAMU items](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8), [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596)
- Boss chest: since 1.6 "multiple choices"; NAMU says 1 of 7 items/quintessences; boss-only "Boss Items" were added in 1.1.0 — [STEAM 1.6](https://store.steampowered.com/news/app/1147560/view/4587497456697641451), [NAMU items](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8), [STEAM 1.1.0](https://store.steampowered.com/news/app/1147560/view/4058278841272575945)
- Capacity: 2 skulls; 9 items (raised from 6 on 2020-06-23); 1 quintessence; duplicate items allowed — [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014), [FANDOM Quintessence](https://skul.fandom.com/wiki/Quintessence), [NAMU items](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Skull graves: grave tier sets rarity — same-tier skull at high odds, higher tier at low odds; higher-tier graves are more likely in later chapters. FANDOM names four tiers (Soldier, Knight, King, Gods; the last guarantees Legendary) but flags this as an editor's unverified reading — [NAMU skulls](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC), [FANDOM Graveyard](https://skul.fandom.com/wiki/Graveyard)
- Skill slots: Common/Rare skulls get 1 random skill, Unique and above get 2; awakening Rare → Unique adds the second skill — [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer), [FANDOM Arachne](https://skul.fandom.com/wiki/Arachne)
- Destroying: items can be destroyed by holding a button, even without picking them up, and at full inventory a compare/exchange UI appears (2020-08-28); gold is only paid with the Ancient Alchemy trait — [STEAM EA #14](https://store.steampowered.com/news/app/1147560/view/3788045105527101623), [FANDOM Witch](https://skul.fandom.com/wiki/Witch)
- 22 items never appear at the Collector (boss/transformation items such as World Tree Seed, Gold Mane Rapier) — [FANDOM Collector](https://skul.fandom.com/wiki/Collector)
- Magical Slime (1.3.0) duplicates one item you hold; NAMU values even a bad copy at "at least 300 gold" — [NAMU characters](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EB%93%B1%EC%9E%A5%EC%9D%B8%EB%AC%BC)
- Dark Mirror level 1 adds Omen chests to treasure rooms; level 6 adds two shop pillars that lock in +1 of an inscription you own, for gold — [FANDOM Dark Mirror](https://skul.fandom.com/wiki/Dark_Mirror)

### Inferences
- Before 1.7.0 the item room likely gave a single item (the note says players "will now be given 3"); the pre-1.7 count is not stated.

### Gaps
- Chest/grave rarity odds by chapter are not published as numbers in any source reached.
- How the two offered doors are rolled (weights, guarantees) is not documented.

## 6. Patch history and growth of system volume

### Takeaway
The game launched in Early Access with 22 skulls, 3 chapters and 6 item slots; the June 2020 "2.0" build introduced the door choice, 9 slots and the two-stat damage model; inscriptions arrived August 2020; 1.0 added chapters 4-5 and awakening; then 1.1 (+38 items, +7 inscriptions), 1.5 (+67 items, inscription rework), 1.7 Dark Mirror, 1.8 chapter 6 plus Mythology Pack (5 skulls, 20 items), 1.9 (+1 skull).

### Cited Findings

| Date | Version | Stated additions (numbers) | Source |
|---|---|---|---|
| 2020-02-19 | Early Access launch | 22 skulls; playable to chapter 3; price $17.99; Rookie Mode +100 max HP; 6 item slots; no map rewards or branching | [STEAM 1M milestone](https://store.steampowered.com/news/app/1147560/view/4237326104317484106), [STEAM EA FAQ](https://store.steampowered.com/news/app/1147560/view/2578811485586296023), [STEAM EA start](https://store.steampowered.com/news/app/1147560/view/2578811485586299131) |
| 2020-03-04 | EA #04 | +3 skulls (Bomber, Shield, Carleon Recruit) | [STEAM Dev Blog #4 recap](https://store.steampowered.com/news/app/1147560/view/3917534300090792370) |
| 2020-03-27 | EA #06 | "wide range of new items" (count not captured) | [STEAM news hub, "Early Access Patch Notes #06"](https://store.steampowered.com/news/app/1147560) |
| 2020-04-24 | EA #08 | +3 skulls (Archlich, Aqua, Thief) | [STEAM Dev Blog #4 recap](https://store.steampowered.com/news/app/1147560/view/3917534300090792370) |
| 2020-05-22 | EA #10 | +3 skulls (Living Armor, Alchemist, Ent) | same |
| 2020-06-23 | EA #11 ("Release 2.0") | 2-door reward choice (gold/skull/item); item slots 6 → 9; 10+ attack stats → 2 (Physical, Magic) + True damage; crit 2x → 1.5x; fewer maps per chapter; +1 skull (Prisoner, Dead Cells crossover); type bonuses Power +20% phys, Balance +20% magic, Speed +10% crit | [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014) |
| 2020-07-21 | EA #13 | +3 skulls (Archmage, Rock Star, Ghoul); food heals % | [STEAM EA #13](https://store.steampowered.com/news/app/1147560/view/4738301364299367344) |
| 2020-08-28 | EA #14 | Inscription system (every item has 2 inscriptions); Collector restock; destroy-without-pickup | [STEAM EA #14](https://store.steampowered.com/news/app/1147560/view/3788045105527101623) |
| 2021-01-20 | 1.0 | Chapters 4 and 5; Arachne awakening + bone fragments; rescued castle NPCs; new field NPCs; about 50 achievements; 34 trading cards; price $19.99 | [STEAM 1.0 launch](https://store.steampowered.com/news/app/1147560/view/4043637702545400147), [STEAM Dev Blog #4](https://store.steampowered.com/news/app/1147560/view/3917534300090792370), [STEAM DevBlog #0](https://store.steampowered.com/news/app/1147560/view/3788045105541389765) |
| 2021-03-10 | 1.1.0 | +38 items (4 Common, 13 Rare, 12 Unique, 9 Legendary); +7 inscriptions; Grave Robber; boss items | [STEAM 1.1.0](https://store.steampowered.com/news/app/1147560/view/4058278841272575945) |
| 2021-04-13 | 1.2.0 | +4 special event maps; UI text overhaul | [STEAM 1.2.0](https://store.steampowered.com/news/app/1147560/view/4117954073016660083) |
| 2021-06-22 | 1.3.0 | +2 skulls (Stone Monkey, Grave Digger) + The King awakening; +6 quintessences, -1 (Pegasus), all quintessences reworked; +5 NPCs; +2 event maps | [STEAM 1.3.0](https://store.steampowered.com/news/app/1147560/view/4056035920071287531) |
| 2021-10-21 | console launch | Switch / Xbox One / PS4 | [STEAM news](https://store.steampowered.com/news/app/1147560) (post "Enjoy Skul on Switch, XBOX, PS4 from 21st October!") |
| 2022-02-09 | 1.4 "Reformation" | Skull balance rework of existing skulls (no new-skull count); "100 skulls including Awakened ones" stated Nov 2021 | [STEAM 1.4 part 1](https://store.steampowered.com/news/app/1147560/view/3120434024088084280), [STEAM Dev Blog #7](https://store.steampowered.com/news/app/1147560/view/4224935490638249215) |
| 2022-06-08 | 1.5 | +67 items; inscription system rebuilt (thresholds at 2 and 4, some at 1/2/3/5/6; max effect needs 2-6 instead of up to 8); list of 33 inscriptions; status effects rebuilt (5 effects, bosses affected); character info window | [STEAM 1.5 part 1](https://store.steampowered.com/news/app/1147560/view/3324233322398276841), [STEAM 1.5 part 2](https://store.steampowered.com/news/app/1147560/view/4480532526713804331) |
| 2022-08-02 | 1.6 | +2 skulls (Davy Jones, Mage); Collector stands +1; boss chest gives multiple choices | [STEAM 1.6](https://store.steampowered.com/news/app/1147560/view/4587497456697641451) |
| 2023-01-12 | 1.7.0 Dark Mirror | Hard mode with levels 0-10 (11 worlds), new final boss form, Dark Abilities, Curses, Omen items, Quartz Tech devices; item room 1-of-3; loot adventurers; quintessence destroy → max HP; fewer maps in chapters 3-4 | [STEAM 1.7.0](https://store.steampowered.com/news/app/1147560/view/5035620840530045596), [FANDOM Dark Mirror](https://skul.fandom.com/wiki/Dark_Mirror), [FANDOM The Dark Mirror](https://skul.fandom.com/wiki/The_Dark_Mirror) |
| 2023-11-16 | 1.8.0 + Mythology Pack DLC | Chapter 6 "Demon King Castle"; 2 bosses; inscription modification via Witch. DLC: 5 skulls, 20 items, new inscription "Mystery" | [STEAM news hub, "Release 1.8.0 Patch Notes"](https://store.steampowered.com/news/app/1147560), [STEAM DLC dev blog](https://store.steampowered.com/news/app/1147560/view/5220292521183131604), [FANDOM Equipment](https://skul.fandom.com/wiki/Equipment) |
| 2024-04-05 | 1.9.0 | +1 skull (Dominator, Legendary Speed; backer reward) | [STEAM 1.9.0](https://store.steampowered.com/news/app/1147560/view/5756237364310847623), [STEAM Supporter Murdoc blog](https://store.steampowered.com/news/app/1147560/view/5749481331439358633) |
| 2024-06-27 | 1.9.1 | Balance patch; latest listed patch note | [STEAM 1.9.1](https://store.steampowered.com/news/app/1147560/view/5842939267307838601) |

- Other volume statements: target of 50 skulls by 1.0, "double the amount we started out with" — [STEAM 2020-06-05](https://store.steampowered.com/news/app/1147560/view/3157533729854050065); "about 100 skulls in Harmonia" (Sep 2021) — [STEAM Dev Blog #6](https://store.steampowered.com/news/app/1147560/view/3936699406869309806); "112 individual skulls" including Skul and quintessence forms (undated wiki count) — [FANDOM Fox Hunter](https://skul.fandom.com/wiki/Fox_Hunter)
- Quintessence count on the wiki: 7 Common, 16 Rare, 10 Unique, 6 Legendary = 39 (undated) — [FANDOM Quintessence](https://skul.fandom.com/wiki/Quintessence)
- Inscription names on the wiki index: at least 36 (includes Omen, Sin, Mystery added after 1.5) — [FANDOM Inscriptions](https://skul.fandom.com/wiki/Inscriptions)
- Sales milestones: 1,000,000 (2022-01-26), 2,000,000 (2023-12-28); mobile port 2024-06-04 — [STEAM 1M milestone](https://store.steampowered.com/news/app/1147560/view/4237326104317484106), [STEAM news hub "2 Million Copies Sold!"](https://store.steampowered.com/news/app/1147560), [NAMU main](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Dark Mirror permanent unlocks by cleared level: 0 Skull/Supply Crafter (pick up to 2 Common skulls and items at start; second costs quartz); 1 Omen chests; 2 rotating shop pillar; 3 more Dark Abilities + new enemies; 4 bone altars; 5 extra shop pillar (1 item per visit, max 2 per run, 20 quartz rerolls per run); 6 inscription lock-in pillars; 7 more abilities, Rare skulls selectable; 8 extra gold in gold rooms and extra bones in skull rooms; 9 more Curses; 10 Little Bone skin — [FANDOM Dark Mirror](https://skul.fandom.com/wiki/Dark_Mirror)
- Chapter 6 access: after clearing the Dark Mirror twice (levels 0, 1, 2 per a NAMU footnote) — [NAMU stages](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%ED%85%8C%EC%9D%B4%EC%A7%80%20%EB%B0%8F%20%EC%A0%81), [NAMU Dark Mirror](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8)

### Inferences
- Base skull lines: 22 at EA launch + 13 added during EA = 35 by July 2020; the "about 100 skulls" at 1.0-era counts awakened forms (roughly 4 forms per Common line). Post-1.0 base lines added: Stone Monkey, Grave Digger, Davy Jones, Mage, 5 DLC skulls, Dominator = 10.
- Items added after 1.0 by stated counts: 38 + 67 + 20 (DLC) = 125, plus Omen items in 1.7 (21 "Omen:" pages exist on the FANDOM wiki).
- Growth pattern: content count (skulls) first, then build-layer systems (inscriptions 2020-08, awakening 2021-01), then meta/unlock layers (Grave Robber 2021-03), then a rework pass (1.4, 1.5), then a difficulty-plus-progression layer (1.7), then story close and paid content (1.8).

### Gaps
- Number of items and inscriptions at EA launch and at 1.0 is not stated in any post read; the count of inscriptions in the first (2020-08) system was not captured.
- Enemy counts per update were not found; 1.7 notes do not give counts of new enemies, Dark Abilities or Omen items.
- The Steam id for the 1.8.0 notes, 1.4 part 1 body, and EA #06 could not be captured as direct links (hub linked instead). FANDOM "Update History" only covers EA patches #01-#03.

## 7. Developer statements on design intent

### Takeaway
Official posts give direct intent for the door choice (pace and per-run uniqueness), the stat simplification and slot increase (readable synergies), inscriptions (shape your build; later, cut collection stress), awakening (reduce luck in skull rarity), swap (reward skilled swapping), and hard mode (add player-side systems, do not just inflate enemy stats).

### Cited Findings
- Door reward choice: a room holding only a grave or chest "disrupted the flow of the run", so rewards moved to the end of each map and "there will be 2 doors instead of just 1... you can choose which door you want to enter depending on what you need at that given moment" — [STEAM Upcoming Update Preview 2020-06-12](https://store.steampowered.com/news/app/1147560/view/3309530667979014095). Developer comment: "We hope that with this change, each run will feel unique and different from the last." — [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014)
- Pace: fewer maps per chapter "to increase the pace of our game and make the game less tedious to replay" — [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014)
- Gold: "We want gold to remain as an important currency that users will have to strategically spend." — [STEAM EA #11](https://store.steampowered.com/news/app/1147560/view/3384966595888425014)
- Looking back, the team called 2.0 "risky... extremely experimental"; before it "there were no map rewards or crossroads" and items were capped at 6 — [STEAM 1M milestone](https://store.steampowered.com/news/app/1147560/view/4237326104317484106)
- Swap: "Increased the efficiency of swapping skulls. Users will be rewarded for being able to masterfully swap between skulls." — [STEAM 2020-06-12 preview](https://store.steampowered.com/news/app/1147560/view/3309530667979014095)
- Skull count: "We strongly believe that the amount of skulls directly affects how fun our game is as a rogue-lite game." — [STEAM 2020-06-05](https://store.steampowered.com/news/app/1147560/view/3157533729854050065); "A diverse pool of skulls defines fun in Skul." and the three design checks per skull are "concept, fun, and efficiency" — [STEAM Dev Blog #7](https://store.steampowered.com/news/app/1147560/view/4224935490638249215)
- Skill slots: "In Skul, where you can only have up to two skills... Skulls with essential skills will have much less skill combinations, so we try not to lock the skills down as essentials." — [STEAM Dev Blog #7](https://store.steampowered.com/news/app/1147560/view/4224935490638249215)
- Awakening: not originally planned; added because having a high-grade skull "greatly affected the likelihood of finishing the game", which raised "the importance of luck"; it delayed 1.0 — [STEAM 1M milestone](https://store.steampowered.com/news/app/1147560/view/4237326104317484106), [STEAM Dev Blog #7](https://store.steampowered.com/news/app/1147560/view/4224935490638249215)
- Inscriptions (2020): "We hope that this system will allow you to mold your character however you see fit. This should really emphasize the uniqueness of each item." — [STEAM EA #14](https://store.steampowered.com/news/app/1147560/view/3788045105527101623); "a huge undertaking... adds a lot more depth" — [STEAM Dev Blog #4](https://store.steampowered.com/news/app/1147560/view/3917534300090792370)
- Inscription rework (1.5): intent "to make gathering inscriptions less stressful"; players were "giving up the legendary item for common ones to maintain the inscription"; effects now trigger at 2-3 and cap at 2-6; "concept based synergy is important as much as performance based synergy" — [STEAM Dev Blog #8](https://store.steampowered.com/news/app/1147560/view/4348798430273942356), [STEAM 1.5 part 1](https://store.steampowered.com/news/app/1147560/view/3324233322398276841)
- Stats: "we have 10+ stats related to just the damage aspect"; reduced to two so players can "more clearly... stack synergies" — [STEAM 2020-06-12 preview](https://store.steampowered.com/news/app/1147560/view/3309530667979014095)
- Randomized maps rejected: "a huge development task and doesn't align with the gaming experience we want to deliver" — [STEAM 2020-06-05](https://store.steampowered.com/news/app/1147560/view/3157533729854050065)
- Hard mode: weakening the player and randomising enemy patterns were tried and dropped as "just not 'Skul Style'... The very core of Skul is the player"; instead new enemies plus a new player growth layer — [STEAM Dev Blog #6](https://store.steampowered.com/news/app/1147560/view/3936699406869309806). RNG: "too much RNG can change its genre, turning it into a casino slot machine instead of an action game"; Dark Abilities were made as "a progression element with fewer RNG factors" — [STEAM Dev Blog #9](https://store.steampowered.com/news/app/1147560/view/5141475722344233602)
- DLC skulls were designed "to require a bit more skill to master"; one is chosen at run start to unlock it — [STEAM DLC dev blog](https://store.steampowered.com/news/app/1147560/view/5220292521183131604)
- Studio background: team formed 2017 by CEO Park Sang-woo (designer/animator); 8 people listed (director, 4 programmers, 2 background artists, 1 character artist); aim was a 2D pixel rogue-lite in the line of Kirby and Mega Man — [Unity case study](https://unity.com/en/resources/skul-the-hero-slayer-case-study) (read through a summariser; wording not verified verbatim)

### Inferences
- The door choice was introduced as a pacing fix first and a strategy layer second; the "what you need right now" framing is the stated intent.
- The repeated pattern is: add a system, observe player stress (rarity luck, inscription hoarding, item pool dilution), then add a player-controlled lever (awakening, lower thresholds, extra shop stand, lock-in pillars).

### Gaps
- No interview was found in which the developers explain the origin of the skull-swap idea itself; Korean press interviews surfaced by search did not cover it. The Unity case study only describes the concept.
- No developer statement was found on chest rarity odds or on shop price design beyond the gold comment above.
