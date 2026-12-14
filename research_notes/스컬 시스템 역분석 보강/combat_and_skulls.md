# Skul: The Hero Slayer — player combat kit and skull rules (v1.9.x, Dark Mirror + Mythology Pack)

Source shorthand used below:
- NAMU-MAIN = https://namu.wiki/w/Skul:%20The%20Hero%20Slayer (page lists current version v1.09.01.1f5; last edited 2026-09-09)
- NAMU-SKULL = https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC (last edited 2026-12-07; the page itself warns that some text is written against older versions)
- NAMU-ITEM = https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8
- NAMU-DM = https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8
- FANDOM pages under https://skul.fandom.com/wiki/ (thin, partly outdated, no version stamps)
- SKULONOMICON = https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409 (Steam guide, "v1.9.0+ & DLC"; only read through a summarising fetcher, first 200k of 280k chars)

All sources are community wikis/guides, not official documentation. No official patch notes were read directly.

## 1. Base controls and move set

### Takeaway
Default kit: move, dash (2 consecutive invulnerable dashes for Balance/Speed, 1 non-chainable "tackle" for most Power skulls), double jump, down+jump to drop through thin platforms, attack, 2 skill keys, quintessence key, swap key. Exact dash cooldown and swap cooldown in seconds were NOT found in any source.

### Cited Findings
- Default key map (PC / pad): arrows = move (option exists for double-tap-to-dash); Z = dash; X = attack; C = jump; A, S = skills; F = interact; D = quintessence; Space = swap skull; Tab = inventory; Esc = menu (full pause, timer stops). Controls are rebindable. — [NAMU-MAIN §5.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Dash: "number of dashes differs by skull type"; most Power skulls and Skeleton-Pike have a hitbox on the dash; dash has temporary invulnerability and destroys projectiles inside the dash range. — [NAMU-MAIN §5.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Dash count by type: Power = 1 dash, Balance = 2 dashes, Speed = 2 dashes. — [NAMU-SKULL §2.3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- "Two invulnerable dashes are provided by default and the invulnerability window is generous." — [NAMU-MAIN §7 and footnote 7](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Power "Tackle": dash has an attack hitbox, passes through enemies dealing damage, cannot be used consecutively. Exceptions listed (no tackle): Predator, Gene, Warrior, Davy Jones. — [NAMU-SKULL §2.3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); skill text "Tackle: dash counts as attack, no consecutive dash" on Skeleton-Shield — same page §3.4; same wording on Fandom Gladiator ("Dashes are considered attacks. Cannot dash consecutively.") — [Fandom search excerpt](https://skul.fandom.com/wiki/Gladiator)
- Skeleton-Pike is stated to be the only skull that both dashes twice and has an attacking dash. — [NAMU-SKULL §3.3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Dash invulnerability is innate since the 1.0 trait rework (it used to be a purchasable upgrade); Gene, whose "dash" is a teleport, lost the invulnerability. — [NAMU-MAIN §5.4](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Projectiles that hit an invulnerable (dashing) player are destroyed without damage/status; multi-hit projectiles count as area attacks and are NOT destroyed. — [NAMU-MAIN §6](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Attacking or jumping right after a dash cancels the dash end-lag (relevant for Mummy, Petty Thief). — [NAMU-MAIN §6](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); SKULONOMICON says the same for Mummy — [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409)
- Gargoyle exception: 3 air dashes that do not recharge on a cooldown like normal dashes; must land to regain them. Implies normal dashes are cooldown-based. — [NAMU-SKULL (Gargoyle)](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409)
- Dash cooldown is a modifiable stat ("dash cooldown speed +30%" food; Chase inscription 2-set raises dash cooldown speed); Skeleton-Pike "Forward March" greatly reduces dash cooldown for 8–12 s but removes dash invulnerability for the duration. — [NAMU-MAIN §5.13](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [NAMU-SKULL §3.3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Jump: double jump is default; down + jump drops through thin floors. A food buff adds +1 max jump count; the Dark Mirror curse "Wax Wings" adds 2 more air jumps (non-Gargoyle) at +50% damage taken while airborne. — [NAMU-MAIN §5.1, §5.13](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [NAMU-DM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8)
- Basic attack (Little Bone): overhead swing then backhand swing, loops as long as attack is pressed (i.e. a 2-hit repeating chain); aerial = single downward swing. — [Fandom Skul](https://skul.fandom.com/wiki/Skul)
- Power-type air attack: drops straight down into a ground slam (jump-cancel skill expected). — [NAMU-SKULL §2.3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409)
- Some skulls charge ("concentrate") by holding attack (e.g. Skeleton-Shield: hold attack, completed concentration empowers the attack). — [NAMU-SKULL §3.4](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Hit stagger: enemies flinch and get pushed back slightly when hit; many enemies have super armor. — [NAMU-MAIN §5, §6](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Swap: max 2 skulls carried; swap key swaps heads and triggers that skull's swap skill; the benched skull's skill cooldowns keep ticking. — [NAMU-SKULL §2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Swap cooldown modifiers: Witch trait "Quick Dislocation" -4% swap cooldown per level, max 40%; "Exoskeleton Reinforcement" gives a 10/20 barrier for 1 s after swap and -1 s swap cooldown if the barrier is not broken; food gives +30% swap cooldown speed. — [NAMU-MAIN §5.4, §5.13](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [Fandom Witch](https://skul.fandom.com/wiki/Witch)
- Quintessence: separate active on its own key (D), own cooldown (trait "Ancestral Fortitude" -4%/level, max 40%); described as usable like "a third skill"; harder to find than items/skulls. — [NAMU-MAIN §5.1, §5.4, §6](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Little Bone skills: "Skull Throw" CD 6 s — throws head for Magic damage; cooldown resets when the thrown head is picked up. "Rebone" (KR: 머리가 본체) CD 3 s — while headless, teleport to the head. Swap skill "Pass the Baton": spinning bone attack, Physical damage. No passive. — [Fandom Skul](https://skul.fandom.com/wiki/Skul); [NAMU-SKULL §3.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Skull Throw details: single-target; head flies very fast; head bounces upward on hitting something or after some time; after the skull rework the throw/teleport can be done only once while airborne (previously allowed climbing in mid-air). Little Bone's swap skill locks controls for a long time with small range. — [NAMU-SKULL §3.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Little Bone is a droppable/re-pickable skull like any other but cannot be destroyed for bone fragments and cannot awaken. — [NAMU-SKULL §3.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); [Fandom Arachne](https://skul.fandom.com/wiki/Arachne). Conflict: [Fandom Skulls](https://skul.fandom.com/wiki/Skulls) says Little Bone cannot be recovered once replaced (likely outdated).

### Inferences
- Because Gargoyle's air dashes are singled out as "not on a dash cooldown like other skulls", the standard dash is a charge system (1 or 2 charges) refilled by a cooldown.
- "Basic combo length" is per-skull, not a global rule; only Little Bone's 2-hit loop is documented in what was read.

### Gaps
- Base dash cooldown in seconds: not stated in any source read.
- Base swap cooldown in seconds: not stated in any source read (namu, Fandom, both Steam guides, two web searches). Needs in-game measurement or datamine.
- Dash distance, dash duration, exact i-frame length: not found.
- Jump heights, combo lengths for skulls other than Little Bone: not collected.
- Fandom has no Controls page (404).

## 2. Skill assignment: counts, slots, randomness, reroll

### Takeaway
A skull typically owns a pool of 4 skills; Common/Rare forms use 1 random skill from the pool, Unique/Legendary use 2 random skills. Some skulls have a fixed skill that occupies a slot. The Dark Priest NPC rerolls the active skull's skills for escalating gold.

### Cited Findings
- "Number of skills and skill slots depends on skull kind and rarity. Some skulls have 1–2 fixed ones. Rare and below mostly use 1 skill; Unique and above are filled with 2 random skills." — [NAMU-MAIN §5.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Common: except Little Bone, only one skill usable; it is picked at random from the skull's skill pool. — [NAMU-SKULL §3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Rare: mostly 1 skill; some use 2 (Rider has fixed skill "Hell Bike" plus one random; pre-rework Ghoul had a fixed hook, now a command input; tutorial-only Guard Captain). — [NAMU-SKULL §4 and footnote 27](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Unique: 2 skills by default. — [NAMU-SKULL §5](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Awakening Rare -> Unique unlocks the second skill, granted already at Unique quality. — [Fandom Skulls](https://skul.fandom.com/wiki/Skulls); [Fandom Arachne](https://skul.fandom.com/wiki/Arachne)
- Pool size examples: Skeleton-Sword 4 skills, Skeleton-Pike 4, Skeleton-Shield 4, Werewolf 4 (each listed with per-rarity cooldowns/effects). — [NAMU-SKULL §3.2–3.5](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC). "Most skulls have 4; Alchemist has 5" — [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409). Prisoner has 5 skills, The King 19. — same guide.
- Fixed-skill example: Rock Star "always has the skill Amp". — [NAMU-SKULL §5.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Little Bone has exactly its 2 skills; paying the Dark Priest changes nothing. — [NAMU-SKULL §3.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Skill versions scale with rarity: same skill names, changed cooldowns/effects per rank (e.g. Triple Pierce 8 s at Common, 12 s from Rare with added Wound). — [NAMU-SKULL §3.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Dark Priest: random field NPC (not in shop/boss/landing maps), freed from a cage; offers "Skill Swap" for gold; result is random but guaranteed to change at least 1 skill; applies to the currently active skull; a permanent (fixed) skill stays and the other is rerolled; repeatable at increasing cost; starting price 110/220/340 gold "at stage 1/2/4" (sic), +20 gold in the second half of a stage (after adventurers). — [Fandom Dark Priest](https://skul.fandom.com/wiki/Dark_Priest) (no version stamp; treat prices as version-dependent)
- A rescued hostage NPC is very unlikely to reappear; an unrescued one tends to reappear at the next hostage slot (named example: Dark Priest). — [NAMU-MAIN §6](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Save-scum note: quitting and resuming restarts the map at entry state, which can reroll the second skill gained on Unique awakening. — [NAMU-MAIN §6.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Charge-type skills exist (Werewolf "Beast Leap": 12 s recharge, up to 3 charges). — [NAMU-SKULL §3.5](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Each skull also has one passive and one swap skill, both upgraded by rarity. — [NAMU-SKULL tables](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)

### Inferences
- Slot rule: 1 slot at Common/Rare, 2 at Unique/Legendary; a fixed skill consumes or adds a slot depending on the skull (Rider shows 2 at Rare).
- Dark Priest price list "1/2/4" on Fandom is probably a typo for stages 1/2/3.

### Gaps
- Whether the skill kept on awakening Common -> Rare is always preserved (sources imply yes but do not state it explicitly).
- Exact Dark Priest price escalation per reroll.
- Any other reroll method besides Dark Priest and save-scumming: none found.

## 3. Skull types (Balance / Speed / Power)

### Takeaway
Type sets dash behaviour and a type bonus that is purchased through the Witch trait tree; the numbers quoted per type on namu equal the maxed trait values.

### Cited Findings
- Power: -20% damage taken / 1 dash / mainly Physical. High basic-attack damage, slow animations; dash becomes "Tackle" (damaging, pass-through, not chainable) except Predator, Gene, Warrior, Davy Jones; air attack is a plunging slam. — [NAMU-SKULL §2.3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Balance: +60% skill cooldown speed / 2 dashes / mainly Magic. Average attack damage and speed. — same source
- Speed: +20% attack speed and movement speed / 2 dashes / mainly crit and attack speed; "has a crit bonus by default" (no number given). — same source. Conflict: the Witch trait for Speed is +20% attack speed and +10% move speed at max — [NAMU-MAIN §5.4](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [Fandom Witch](https://skul.fandom.com/wiki/Witch)
- These type bonuses come from Witch traits: "Heavy Frame" Power damage taken -10/20%; "Nutrition Supply" Balance skill cooldown speed +30/60%; "Spirit Acceleration" Speed attack speed +10/20% and move speed +5/10%. — [Fandom Witch](https://skul.fandom.com/wiki/Witch); [NAMU-MAIN §5.4](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Each skull page lists: type, basic-attack damage type (Physical/Magic), dash-attack damage type (or none). Example: Little Bone Balance / Physical basic / no dash attack (Fandom labels it "Hybrid" because Skull Throw is Magic). — [NAMU-SKULL §3.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); [Fandom Skul](https://skul.fandom.com/wiki/Skul)
- Qualitative descriptions matching the above (Balance = skills, Speed = fast low-damage hits, Power = slow hard hits, single slightly longer tackle dash, ground slam). — [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409)
- Born-low-rarity skulls keep short basic-attack range and weaker swap skills even after awakening. — [NAMU-SKULL §3, §5](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)

### Inferences
- With zero Witch traits the three types likely differ only in dash rule and animation set; the 20%/60%/20% numbers are meta-progression, not innate.

### Gaps
- Per-type base stat numbers (move speed, attack speed, base damage multipliers) are not published in any source read.
- The "default crit bonus" of Speed skulls has no number.

## 4. Awakening

### Takeaway
Awakening raises a skull one rarity at Arachne for bone fragments: 10 / 30 / 100 (Common->Rare->Unique->Legendary). It upgrades skills, passive and swap skill, and Rare->Unique adds the second skill slot.

### Cited Findings
- Costs: Common->Rare 10, Rare->Unique 30, Unique->Legendary 100; totals to Legendary: 140 / 130 / 100. — [Fandom Arachne](https://skul.fandom.com/wiki/Arachne); [NAMU-SKULL §2.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409)
- Where: Arachne appears after each adventurer (mini-boss) fight and each stage boss; Fandom lists floors 1-2, 2-1, 2-2, 3-1, 3-2, 4-1, 4-2, 5-1. — [Fandom Arachne](https://skul.fandom.com/wiki/Arachne); [NAMU-SKULL §2.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Not awakenable: Little Bone and born-Legendary skulls. — [NAMU-SKULL §2.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Effects: existing skill effects are strengthened, some passives change, name/appearance change per rank (e.g. Skeleton-Sword -> Guard -> Royal Guard -> Royal Guard Captain). — [NAMU-SKULL §2.2, §3.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); [Fandom Skulls](https://skul.fandom.com/wiki/Skulls)
- Bone fragment income: destroying a skull gives 5 (Common) / 11 (Rare) / 23 (Unique) / 44 (Legendary); sometimes 1 short (rounding suspected). — [NAMU-SKULL §2.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC). Other sources: Treasure inscription, special event maps, Harpy Knight NPC (25 per namu; 30 per the outdated 2021 Steam guide). — [Fandom Arachne](https://skul.fandom.com/wiki/Arachne); [NAMU-MAIN §7.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [old Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2384436632)
- Leaving a map without picking up a skull auto-destroys it for fragments; the last remaining skull cannot be destroyed. — [Fandom Arachne](https://skul.fandom.com/wiki/Arachne)
- Dark Mirror (after clearing level 4): three altars in Arachne's room take bone fragments — Black Widow altar +10% Physical and Magic Attack per tier; Huntsman altar heals and +10 max HP per tier; Joro altar +10% attack speed and skill cooldown per tier; 15 fragments per tier, max 10 tiers each. — [NAMU-DM §3.5](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8)
- Skull acquisition routes (Fox Hunter start skulls: first free, second 10 dark quartz, Common–Rare; green-door bone graves; Headless shop NPC takes your equipped skull in exchange; red-door adventurer room 3-way reward skull/quintessence/item; "Remaining One" NPC trades 10% HP for a random skull; Dark Mirror skull maker picks 2). — [NAMU-SKULL §2.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)

### Inferences
- Economy check: a full Common->Legendary path (140) needs roughly 28 destroyed Common skulls or about 3 Legendaries plus change, which is why namu calls single-skull investment a lock-in.

### Gaps
- Whether awakening cost differs in Dark Mirror: not stated.
- Exact stat multipliers gained per rarity (base damage scaling) are not published.

## 5. Stats system

### Takeaway
Damage is typed Physical / Magic / fixed. "Increase" (증가) bonuses add together; "amplify" (증폭) bonuses multiply, each one separately. Cooldown bonuses are "cooldown speed" (divide the cooldown). Damage-taken reductions multiply. No source read gives a complete stat list or base crit numbers.

### Cited Findings
- Damage types and colours: Physical = orange numbers, Magic = sky blue, fixed damage = white, damage to the player = red. — [NAMU-MAIN §5.6](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Increase vs amplify: increase is additive, amplify is multiplicative. Example: at 300% Physical Attack, +30% increase gives 330%; 30% amplify gives 390%. — [NAMU-ITEM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Separate-category "damage increase" (e.g. dash damage +80%, Thorn Pauldron) multiplies the result like an amplify (100 x 1.8 = 180) but two copies add within the category (100 x (1+0.8+0.8) = 260); stacked amplifies multiply each other (two 30% amplifies: 100 x 1.3 x 1.3 = 169). — [NAMU-ITEM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Cooldown speed: base 100%; +50% makes cooldowns tick 1.5x faster; a 15 s skill becomes 10 s at 150% and 5 s at 300%. — [NAMU-ITEM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Damage taken reduction is multiplicative: two -20% effects give 64% damage taken, not 60%; values round at 0.05. — [NAMU-ITEM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Crit rule: attacks made by items/inscriptions have "item attack" tagging and cannot crit (exception: hidden reward "Jealous Tibia" makes all attacks crit, including item attacks). — [NAMU-ITEM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%95%84%EC%9D%B4%ED%85%9C%EA%B3%BC%20%EA%B0%81%EC%9D%B8)
- Attack tags are distinct: basic attack, skill, dash attack, swap, item attack. Legendary Skeleton-Pike converts basic attacks to dash-attack tagging, so basic-attack bonuses stop applying. — [NAMU-SKULL §3.3](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Stats seen named across sources (not an official list): Max HP, Physical Attack, Magic Attack, Attack Speed, Movement Speed, Crit Rate, Crit Damage, Skill Cooldown Speed, Swap Cooldown Speed, Quintessence Cooldown Speed, Dash Cooldown Speed, Dash Distance, Damage Taken, barrier/shield, charge ("concentration") speed, max jump count, gold gain, HP recovery amount. — [NAMU-MAIN §5.4, §5.13](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [NAMU-DM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8)
- Witch traits (meta-progression, dark quartz): Physical Attack +6%/lv to 60%; Max HP +5/lv to +50; Magic Attack +6%/lv to 60%; swap cooldown -4%/lv to 40%; Crit Rate +1%/lv to 10%; quintessence cooldown -4%/lv to 40%; revive once at 30/60% HP; destroy items for gold. — [NAMU-MAIN §5.4](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [Fandom Witch](https://skul.fandom.com/wiki/Witch) (Fandom writes Max HP as "(5 x Level) %" — conflicts with namu's flat +5)
- Status damage keeps its own type even when the Dark Mirror curse "Twisted Fate" swaps a skull's Physical/Magic output. — [NAMU-DM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8)
- Dark Mirror curse "Heads or Tails": crit rate fixed at 50%, crit damage -40%. — [NAMU-DM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8); [Fandom](https://skul.fandom.com/wiki/Head_or_Tails)

### Inferences
- Damage formula shape consistent with the examples: base x (1 + sum of increases) x product of (1 + each amplify) x (1 + sum of same-category tag bonuses).

### Gaps
- Base crit rate and base crit damage multiplier: not found.
- Official complete stat list and caps: not found (Fandom has no Stats page).
- Per-hit damage coefficients of attacks/skills: not published in sources read.

## 6. Status effects

### Takeaway
Five statuses since the 1.5 rework: Poison, Wound (-> Bleed), Burn, Freeze, Stun; namu and Fandom agree on durations and tick rates.

### Cited Findings
- Poison: Physical damage every 0.33 s for 3 s. — [NAMU-MAIN §5.7](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [Fandom Status Effects](https://skul.fandom.com/wiki/Status_Effects). Estimated 4 per tick at 100% Physical Attack (marked as an estimate by namu, footnote 9).
- Wound: no effect alone, lasts permanently; applying Wound to an already-wounded enemy triggers Bleed, one large Physical hit, and clears Wound. Bleed = 40 damage at 100% Physical Attack (footnote 10). — [NAMU-MAIN §5.7](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer); [Fandom Status Effects](https://skul.fandom.com/wiki/Status_Effects)
- Burn: Magic damage every 2 s for 10 s, plus larger Magic damage to nearby enemies; at 100% Magic Attack the burning target takes 8 and nearby enemies take 16 (footnote 11). — same sources
- Freeze: immobilised 3 s, broken when hit; the enemy resumes its interrupted action afterward. — same sources
- Stun: immobilised 1.5 s and the current action is cancelled (some bosses resume instead). — same sources
- Since 1.5, bosses can be afflicted; some enemy patterns have an "unstoppable" state immune to Freeze and Stun; on bosses, Freeze/Stun durations have diminishing limits. — [NAMU-MAIN §5.7](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Example application chances: Skeleton-Sword basic attack 5% Wound (10% from Rare), swap skill +30%/+50% Wound chance for 8 s. — [NAMU-SKULL §3.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Skull-specific sub-statuses exist (Tetanus 5 s Physical DoT on bled enemies; Viking Electrocution 10 s, 3 stacks trigger damage; Great Warlock Despair DoT; slows). — [NAMU-SKULL §3.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC); [Steam guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2965065409)
- 1.9 meta note: statuses are mostly used as triggers for "when afflicted" bonus effects rather than for their own damage, Bleed excepted. — [NAMU-MAIN §5.7](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)

### Gaps
- Whether Poison/Burn stack or only refresh: not stated.
- Exact boss diminishing-return formula for Freeze/Stun: not stated.
- Whether the player can receive these statuses and with what numbers: not covered.

## 7. Player HP, damage taken, invulnerability

### Takeaway
Base max HP is implied to be 100 (150 with the full +50 trait). There are NO invulnerability frames after being hit; dash is the only universal i-frame. No per-chapter player damage-taken multiplier was found.

### Cited Findings
- "Investing dark quartz can raise base max HP up to 150"; the trait gives +5 per level, max +50. — [NAMU-MAIN §5.2, §5.4](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- No post-hit invulnerability: multiple hits can land at once; multi-hit attacks can kill quickly. — [NAMU-MAIN §5.2 and footnote 21](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Reference enemy damage: stage 1 big Ent 10+; stage 3–4 suicide mobs 20+; mini-bosses 10–20 per hit; mace warrior jump attack 30+. — [NAMU-MAIN §5.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Rookie Mode: -50% damage taken; not applied in Dark Mirror. — [NAMU-MAIN §5.2, §6.1](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Healing: food from the black-market chef (20–60% HP plus a buff lasting 1–3 maps); HP orbs drop rarely from enemies and always from adventurers/bosses, about 10 HP per orb; self-heal items give 1–2. — [NAMU-MAIN §5, §5.13, §6](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Stage 4 is described as applying heavy "damage taken increase" debuffs to the player (mentioned in passing, no numbers). — [NAMU-SKULL §3.4](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EC%8A%A4%EC%BB%AC)
- Dark Mirror raises enemy HP and attack and adds new enemies at levels 0, 4 and 8 (no multipliers given in what was read). — [NAMU-MAIN §5.2](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer)
- Max HP in Dark Mirror builds can reach 300–400, over 500 with heavy investment. — [NAMU-DM](https://namu.wiki/w/Skul:%20The%20Hero%20Slayer/%EA%B2%80%EC%9D%80%20%EA%B1%B0%EC%9A%B8)

### Inferences
- Base HP 100 = 150 max minus the +50 trait; no source states "100" outright.
- Difficulty by chapter appears to be authored through enemy stats rather than a global player damage-taken multiplier.

### Gaps
- Explicit starting HP figure: not stated directly.
- Damage-taken scaling by chapter or by Dark Mirror level: no numbers found.
- Dash i-frame duration in seconds/frames: not found.
