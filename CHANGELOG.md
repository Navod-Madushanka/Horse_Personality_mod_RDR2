# Changelog

## Unreleased

### No slowing down while you're wanted (Dec 16, 2026)
- While the law is after you (`IS_LAW_INCIDENT_ACTIVE` or a wanted level above 0), none of the mod's slowdowns apply: no pushed wind-down (a push is only a snort), no tired sulk, no Hill crawler, Town dawdler or Strict cap, no Moody refusal or Balker stops. A wind-down already under way ends at once. Fear reactions still happen. The log says when it starts and ends.
- DevTools trigger 70 logs whether the mod sees you as wanted, once a second for 30 s (the two game checks are unverified until it's run).

### INI switches for the risky horse features (Dec 16, 2026)
- Four new settings, all on by default: `HorsesFollowYou` (Guard dog, War horse and Shadow horses follow you on foot), `SlowHorsesTire` (Lazy pace and Unhurried horses sulk once tired), `PushingSlowsHorses` (a pushed horse may slow to a walk; off: a snort only), `RacerCalmRefill` (calming a Racer gives back stamina). Each one turns off only that feature; the horses keep their other habits.

### Saddle hater removed (Dec 13, 2026)
- The nip as you get on threw the rider about instead (the game's agitate action bucks while you are in the saddle). The signature and its *Saddle hater chance* Behavior row are gone from the Tiger Striped Bay Mustang, the White Roan Nokota and the Red Chestnut Suffolk Punch.

### One rear per five minutes (Dec 12, 2026, after the Thoroughbred test)
- A timid horse (Courage below the Rear courage) rears at most once per *Rear cooldown* (300 s, new Behavior row). Other scares in that time, from threats or from random spooks, are an agitated stamp instead.

### Following you on foot is regulated (Dec 14, 2026)
- After a Grullo Dun walked into a cleared O'Driscoll camp while Navod looted and died in the campfire: when you get off a horse (or hitch it), it stays where you left it for at least 3 minutes (*Stay minutes*) before any following starts. A hitched horse never follows.
- After the stay, **Guard dog** horses follow close (*Guard follow distance*, 3 m). **War horse** and **Shadow** horses are bodyguards who keep their distance: they stand while you're within 30 m (*Bodyguard far distance*), then walk up to about 15 m (*Bodyguard near distance*) and stop. A predator or someone fighting you within 30 m of you (*Escort danger range*) brings them to your side.
- Nosy horses don't follow. Nothing follows beyond 80 m, in missions, or while you ride. Five new Behavior rows.
- This replaces the Dec 12 entry that said following was removed: the Dec 12 code kept it (following unless hitched); Shadow's own single follow was removed then and Shadow horses follow as bodyguards.
- Feeding never agitates a horse, in any breed (Dec 12).

### Pushing a horse slows it down; it never bucks you for it (Dec 7, 2026)
- Pushed hard (a long sprint, spurring at low stamina) a horse now snorts and slows down gradually, from a gallop to a walk over 8 seconds, holds that for 6, then lets you run again. It no longer throws you or stops dead. A hard stop only earns a snort. The roll (Push buck chance, Temper slope) is unchanged. New Behavior rows *Wind down seconds*, *Wind down hold seconds* and *Wind down ratio*.
- A War horse in a fight is never slowed for being pushed. A Racer is never slowed at all: it runs until its stamina ends, and any calming gives back 35 stamina points (*Racer calm stamina*; the stamina-setting native is unverified until tested).
- Scared horses (a Temper +1 or more horse spooked by gunfire or a predator, outside a War horse fight) can still buck you; only the push buck is gone.

### Bodyguards keep following; feeding never agitates (Dec 7, 2026)
- Horses with the Shadow quirk, Guard dog or War horse keep following you on foot (within 80 m, re-told every 5 s) instead of stopping after 6 seconds. New Behavior rows *Bodyguard follow range* and *Bodyguard follow refresh*.
- A grumpy horse no longer agitates when fed: a gruff snort at most.

### Grumpy horses snort at brushing (Dec 7, 2026, after in-game testing)
- A grumpy horse (Temper +0.75 or more) used to stamp and agitate at every brushing. It now only snorts, and loses its patience on the third brushing in a row (two new Behavior tab rows: *Brush streak agitate*, 3, and *Brush streak seconds*, 120). A pat, a treat or calming in between starts the count again. Hates brushing still agitates every time.

### Standing still is calmer (Dec 6, 2026, after in-game testing)
- Standardbreds (Restless, the breed's Impatient demeanor and Head-tosser) were agitated again and again whenever you stood still. Restless and Impatient now show their restlessness as a snort and a glance to each side instead of the agitated state, and all three share one long *Standing fidget cooldown* (300 s, a new Behavior tab row), so a standing horse fidgets once in a while.

### Sixth sense warns once per pack (Dec 6, 2026, after in-game testing)
- A pack of predators made one snort each, three to five a quarter of a second apart. The warning now plays at most once per *Sixth sense gap seconds* (20, a new Behavior tab row). Every animal still counts as sensed, so none warns again later.

### Predator skill counts a pack once (Dec 6, 2026, after in-game testing)
- Each wolf used to count as its own predator encounter, so one pack (seven wolves in ten seconds) nearly filled a horse's predator skill. Encounters now count at most once per *Predator gap seconds* (60, a new Skills tab row). Every wolf still gets its own fear check.

### Slow horses stay useful (Dec 6, 2026, after in-game testing)
- **Lazy pace and Unhurried** no longer cap the pace all the time. The horse gallops normally until its stamina bar runs low (10%), then sulks at a trot (a walk unspurred) until it's back to 95% and at least 90 s have passed, so a pat or calming that refills the bar can't cut it short. Danger and a loved treat still lift it.
- **Every pace cap has a 20-minute cooldown** after it ends: the tired sulk, Hill crawler, Town dawdler and Strict. Hill crawler, Town dawdler and Strict also last at most 60 s each time.
- Five new Behavior tab rows (*Pace cap cooldown*, *Pace cap max seconds*, *Tired stamina*, *Rested stamina*, *Tired rest seconds*). DevTools trigger 69 logs the stamina bar for 15 s.

### Faster testing: habit packs (Nov 30, 2026)
- Ten new test presets, *Pack: Town*, *Trail*, *Tough*, *Slowpoke*, *Standing*, *Left alone*, *Scaredy*, *Runner*, *Care A* and *Care B*, give any horse a group of coat habits. All 66 habits are covered, each in one pack, so they can be tested on one horse with F11 instead of finding every coat. Presets take an optional `signatures` list.
- New fast test route doc: 8 sessions grouped by place, about 2 reloads in all.

### Trust test key and cap (Nov 29, 2026)
- Test mode: `TestTrustKey` (default F12) moves the horse you ride or stand by to its next trust level (1, 2, 3, 4, then 1). Going up plays the level-up reaction, so one horse can test every preset's reaction.
- Trust stops at the level 4 value for the horse's model. Trigger 42 had pushed one horse to 19,753; such values are cut back on the next gain.

### Trust: the mod's own bond (built Nov 28, 2026; needs the game)
- Home test Stage 13 showed that bond XP a script sets never reaches the game's save, so bond pace had no lasting effect. The mod no longer writes bond XP at all: the game's bond is 100% vanilla.
- Each permanent horse has a **trust** value in `horses.json`, in bond XP points, with levels 1-4 on the game's own thresholds for its model. Every rise in the game's bond XP is scaled by the horse's pace (Bond affinity, the slower climb to level 4 for good and prized horses, Hard wild horses) and added to trust. Drops (the game restoring its saved value) are ignored; jumps over 100 XP (trainers, DevTools trigger 42) are added as they are.
- Trust starts at the horse's bond XP the first time the mod reads it, so existing horses keep their bond. No schema change.
- The stat reveal, spook weighting, care reactions, signatures, long-use growth and admired horses follow the trust level. Temporary personalities use the game's bond level.
- The overlay shows a Trust line. The saddle horse's bond is read as well as the ridden horse's, so pats on foot count.
- **Trust level-up reaction (Nov 29):** when a horse reaches trust 2, 3 or 4 it turns to look at you and reacts in character: a contented nicker (affectionate and neutral horses, plus a call at trust 4), a snort (grumpy, plus a nicker at trust 4), or only a long look (aloof and Stoic). It waits up to 30 minutes for you to ride it or come within 10 m, and is held in missions. Two new Behavior tab rows (*Trust reaction range*, *Trust reaction wait minutes*). Home test 13.5 and 13.6.
- Fixed (Nov 29): when the game gave a despawned horse's handle to another horse (a stable swap), the difference between their bond XP could be added to the new horse's trust. Each horse now starts from its own value.

### Phase 8b: admired horses (built Nov 28, 2026; needs the game)
- People now compliment any horse at bond 4 that is clean and fit (both cores at 70 or more), not just the breeds the game already praises. A person within 8 m glances at the horse and says the game's own *NICE_HORSE* line (the gang in camp: *PLAYER_HORSE_IN_GOOD_CONDITION*) while you ride slowly or stand beside it. At most one compliment every 3 minutes, and each person once in 10 minutes; held in missions.
- New INI setting `NpcCompliments` (default on). Nine new rows in the sheet's Behavior tab (*Admire ...*).
- DevTools triggers 66 (does this person have the lines?), 67 and 68 (say "Nice horse", two speech settings); the stat readout now logs Dirtiness. Home test Stage 16.

### Phase 9: polish and release (built Nov 28, 2026; the play session with other horse mods waits for the game)
- **Settings check:** a misspelled setting gets a log warning naming the setting it probably meant. Testing settings left on (`TestPersonalities`, `ExperienceSpeed`, `RestoreVanillaStats`, `DebugOverlay`, `LogLevel = Debug`) are warned about at startup; test mode and a changed `ExperienceSpeed` also show in the "loaded" banner.
- **Performance:** the town check runs at most once per behavior check.
- **README** rewritten for players; developer notes moved to `docs/DEVELOPING.md`.
- **Release zip:** `tools/make-release.ps1` (Windows) and `tools/make-release.sh` build `dist/HorsePersonalities-<version>.zip` with the `scripts` folder to copy into the game, the default INI, README, LICENSE and changelog. Version 0.9.0 until the acceptance run passes.

### Phase 5 in game (Nov 27, 2026)
- Stage 9 passed: the reveal follows the bond level, the game resets changed base ranks on reload (the mod re-applies within a second) and keeps them through a stable visit, so uninstalling and reloading gives vanilla stats.
- DevTools trigger 42 now sets the bond XP for the next level: `_SET_MOUNT_BONDING_LEVEL` alone did nothing in game.
- Bond pace leaves jumps over 300 XP alone (trigger 42, trainers) instead of scaling them.
- Found: the game puts bond XP the mod sets back within minutes, so Phase 6's bond pace probably has no lasting effect. Check in row 10.10.

### Phase 8: skills, experience and long-use growth (built Nov 28, 2026)
- Each permanent horse counts gunfights, predator encounters, minutes ridden and galloping, and sprints (`experience` in `horses.json`; older files load with none). Skills come from those counts, the new **Skills** sheet tab and the breed's learning rate.
- Gunfire and predator skills add Courage in their own situation only.
- Natural speed and acceleration now show on the stat bars (positive ones once the skill grows into them). Long use adds +1 at bond 3 and 10 hours; community favorites +2 at bond 4 and 30 hours, past the tier.
- Experimental: handling skill raises the Agility rank.
- The overlay shows experience, skills and long-use ranks. New INI setting `ExperienceSpeed` (default 1) speeds growth up for testing.

### Open problem: bond pace does not last (Nov 28, 2026)
- In game the bond XP the mod sets is put back by the game within about three minutes, so bond pace has no lasting effect. DevTools triggers 64 (add +50 bond XP with `ADD_ATTRIBUTE_POINTS`) and 65 (set +50, the control) watch the bond XP for 5 minutes; home test Stage 13. The plan records what happens next either way.

### Phase 7b: coat personalities and signature behaviors (built Nov 27, 2026)
- The sheet's new Coats tab: hand-written personalities per coat (Navod's seven Arabian coats). A coat's leanings replace its breed's with a tighter spread (*Coat spread* 0.3); its signature quirks always show; its demeanor and loved/ignored treats replace the breed's. Other horses roll exactly as before.
- 17 signature behaviors (Snake drama, Moody refusal, Mud tantrum, Town disdain, City lover, Night owl, Dramatic rear, Escape artist, Prankster, Lazy pace, Roadside grazer, Hill sigh, Brush excitement, Scatterbrain, Wolf brawler, Soul stare, Camp creeper), sharing a 60 s *Signature cooldown*, held in missions.
- Every snake model is a threat (5 added to `predator-models.csv`).
- `horses.json` saves each horse's archetype and signatures. `data/treats.csv` names treats (item codes still to fill).
- Test mode preset **Coat design**, assigned to the Arabian coats. DevTools triggers 43-55.
- breeds.json schema 7; Roller version 4; 29 new Behavior/Roller settings.
- **Missouri Fox Trotter coats** (Navod): the Blue-Collar Athlete baseline (five coats), the Elusive Celebrity (Silver Dapple Pinto), the Golden Retriever (Amber Champagne). New signatures Stoic, Wanderlust, Bored buck, Clumsy, Snack magnet (8 new Behavior settings); cornering, fence knocking and loot nudging cut.
- The Silver Dapple Pinto is on the Prized tab as a community favorite (Navod): always good, never below its design, never Unbreakable, and in line for the +2 long-use growth in Phase 8.
- The White Arabian is on the Prized tab as Rare (Navod): always good, never below its design, never Unbreakable, but more often Hard to break.
- **Mustang coats** (Navod): the Short King baseline (five coats), the Scarred Mercenary (Tiger Striped Bay), the Stoic Bodyguard (Grullo Dun), the Scrappy Underdog (Wild Bay). New signatures Short king, Selective hearing, Saddle hater, Bounty stomper, Guard dog, Silent stealth, Unhurried, Jealous (13 new Behavior settings); DevTools triggers 56-59 (whistle, ignoring a whistle, hogtied, sneaking).
- The Tiger Striped Bay Mustang is on the Prized tab as Rare (Navod): always good, never below its design, never Unbreakable, but more often Hard to break.
- **Turkoman coats** (Navod): the Elite Adrenaline Junkie baseline (four coats), the Aristocratic Assassin (Dark Bay), the Hollywood Action Star (Gold), the Stoic Ghost (Silver). New signatures Restless, Trail snob, War horse, Snob, Showboat, Must lead, Vain (11 new Behavior settings).
- The Gold Turkoman is on the Prized tab as a community favorite (Navod): always good, never below its design, in line for the +2 long-use growth in Phase 8.
- **American Standardbred coats** (Navod): the Thin-Skinned Sports Car baseline (Light Buckskin), the Midnight Legend (Black), the Golden Boy (Silver Tail Buckskin), the Teacher's Pet (Palomino Dapple), the Track Rookie (Buckskin). New signatures Racer, Spoiled, Separation anxiety, No brakes (8 new Behavior settings).
- The Black American Standardbred is on the Prized tab as Rare (Navod): always good, never below its design, never Unbreakable, but more often Hard to break.
- **Nokota coats** (Navod): the Stunt Driver (Reverse Dapple Roan), the Scarred Survivor (Blue Roan), the Wild Child (White Roan). New signatures Grudge, Downhill snob, Stranger danger (6 new Behavior settings); DevTools trigger 60 (damage watch).
- The Reverse Dapple Roan Nokota is on the Prized tab as a community favorite (Navod): always good, never below its design, in line for the +2 long-use growth in Phase 8.
- **Thoroughbred coats** (Navod): the High-Strung Drama Queen baseline (Black Chestnut), the Exotic Supermodel (Brindle), the Brooding Outlaw Prince (Reverse Dapple Black), the Untamed Rebel (Blood Bay), the Loyal Veteran (Dapple Grey). New signatures Needs soothing, Hill crawler, Water sigh, Apple beggar (8 new Behavior settings); DevTools trigger 61 (in water). Rachel (John's horse) is a story model and stays vanilla.
- The Reverse Dapple Black Thoroughbred (Ultimate Edition) is on the Prized tab as Special (Navod): always good, never below its design.
- The home test plan (Stages 1 to 12) is now in the repo as `docs/testing/home-test-plan.md`.
- **Andalusian coats** (Navod, Nov 28): the Waterfall Spirit (Perlino), the Heavy Enforcer (Dark Bay), the Pit-Fighter (Rose Gray). New signature Hates brushing.
- The Perlino Andalusian is on the Prized tab as Rare (Navod): always good, never below its design, never Unbreakable, but more often Hard to break.
- **Ardennes coats** (Navod, Nov 28): the Heavyweight Brawler (Strawberry Roan), the Gentle Giant (Bay Roan), the Silent Juggernaut (Iron Grey Roan). New signature Balker (1 new Behavior setting).
- The Iron Grey Roan Ardennes (pre-order bonus) is on the Prized tab as Special (Navod): always good, never below its design.
- **Hungarian Halfbred coats** (Navod, Nov 28): the Military Pedigree baseline (Liver Chestnut), the Outlaw Mercenary (Piebald Tobiano), the Cavalry Officer (Dapple Dark Grey), the Fiery Sergeant (Flaxen Chestnut). New signature Strict (2 new Behavior settings).
- The Piebald Tobiano Hungarian Halfbred is on the Prized tab as Rare (Navod): always good, never below its design, never Unbreakable.
- **Kicker kicks in town too** (Navod, Nov 28): it kicks an NPC standing right behind it whether or not anyone is watching, so a kick in town can bring the law. The *Kicker witness range* setting is retired. It kicks dogs behind it too (new `data/dog-models.csv`, 12 dog models), but never Rufus or Cain, the story dogs. DevTools trigger 63 reads the nearest animal's model, to confirm Cain's.
- **American Paint coats** (Navod, Nov 28): the Mystic Wanderer (Splashed White), the Trailblazer (Overo), the Ranch Hand (Tobiano), the Desert Scout (Grey Overo). New signatures Sixth sense, Night stare, Curious, Country bumpkin, Deadpan (6 new Behavior settings); DevTools trigger 62 (stare at a spot).
- The Splashed White American Paint is on the Prized tab as Rare (Navod): always good, never below its design, never Unbreakable.
- **Appaloosa coats** (Navod, Nov 28): the Clever Backtalker baseline (Black Snowflake), the Spotted Diva (Leopard), the Ghostly Tracker (Few Spotted), the Trail Boss (Brown Leopard), the Wild Adventurer (Blanket and Leopard Blanket). New signatures Crowd shy and Bribable (4 new Behavior settings).
- **Dutch Warmblood coats** (Navod, Nov 28): the Polished Professional (Chocolate Roan), the Gritty Prospector (Sooty Buckskin), the Quiet Professional (Seal Brown). New signature Spur snob (2 new Behavior settings). Buell waits on a decision (story model).
- **Buell and Rachel get personalities** (Navod, Nov 28): exceptions to the story-model rule. Buell (Hamish Sinclair's Cremello Gold) counts as a Dutch Warmblood with his own coat, *The Noble Veteran* (new signature Cliff nerves); Rachel (John's epilogue horse, model to confirm) as a Thoroughbred with the Dapple Grey's *Loyal Veteran*.
- **Belgian Draft coats** (Navod, Nov 28): the Gentle Giant (Blond Chestnut), the Union Foreman (Mealy Chestnut). No new signatures; Bribable now lifts Lazy pace as well as Hill crawler.
- **Shire coats** (Navod, Nov 28): the Chaotic Titan (Raven Black), the Immovable Mountain (Dark Bay), the Sleepy Cloud (Light Grey). New signature Treat tantrum (2 new Behavior settings).
- **Suffolk Punch coats** (Navod, Nov 28): the Round-Bellied Optimist (Sorrel), the Grumpy Old-Timer (Red Chestnut). New signatures Town dawdler and Turn grumble (3 new Behavior settings); Bribable now lifts Unhurried too.
- **Kentucky Saddler coats** (Navod, Nov 28): the Polished Showboat (Buttermilk Buckskin), the Over-Eager Sidekick (Silver Bay), the Free-Spirited Wanderer (Chestnut Pinto), the Polite Town Commuter (Black and Grey). New signatures Freeze and Bail out.
- **Morgan coats** (Navod, Nov 28): the Pocket-Sized Prince (Palomino), the Feisty Little Brawler (Liver Chestnut), the Gentle Sidekick (Flaxen Chestnut), the Honest Worker (Bay and Bay Roan). New signature Winded (2 new Behavior settings).
- **Tennessee Walker coats** (Navod, Nov 28), the last breed: the Dependable Everyday Partner baseline (Gold Palomino), the Humble First Partner (Mahogany Bay), the Desert Nomad (Flaxen Roan), the Country Explorer (Dapple Bay), the Honest Worker (Black Rabicano, Chestnut, Red Roan). Every breed model now has a coat design.
- The Mahogany Bay Tennessee Walker (Arthur's first horse) is on the Prized tab as Rare (Navod): always good, never below its design, never Unbreakable.
- Fixed: a horse more than 15 m from you was no longer checked, so Escape artist could never fire. Escape artist and Wanderlust horses are now watched at any distance, for those habits only.

### Phase 7: quirks, care reactions, demeanor, and test mode (built Nov 26, 2026)
- All 7 quirks: Chatterbox, Kicker (no witnesses), Head-tosser, Nosy, Shadow, Wanderer (wander, then graze), Picky eater (by the treat fed, fixed per horse).
- Care reactions after pat, brush, feed and calm, affectionate, aloof or grumpy by traits, softening with the bond.
- Breed demeanor (sheet's new Demeanor tab): impatient, alert, affectionate, fussy.
- **Test mode** (`TestPersonalities = true`): no random rolls, 12 presets in `test-personalities.json`, F11 cycles the horse you ride through them, saved to `horses.test.json` so the real save is untouched.
- 26 new Behavior tab settings. breeds.json schema 6.

### Phase 6: core behaviors (built Nov 26, 2026)
- Threat spooks from Courage (predators, gunfire, explosions), each threat judged once; rearing, throwing the rider, bolting or watching, by Courage and Temper.
- Random spooks from Nerves, weighted by night, gallop and bond, times `SpookFrequency`: noticeable but rare.
- Bucks and refusals from Temper when pushed (low-stamina spur, long sprint, hard stop); kicks when you linger behind.
- Bond XP scaled by Bond affinity, slower from bond 3 to 4 for good (0.75) and prized (0.5) horses, and for Hard wild horses (0.8).
- Hard wild horses throw you twice more; Unbreakable ones every attempt.
- Cooldowns per behavior and a 20 s gap; everything held during missions and cutscenes.
- New sheet tab Behavior (37 settings) and `data/predator-models.csv`; breeds.json schema 5.

### Phase 5: stats and the bond reveal, and prized horses (built Nov 26, 2026)
- **Prized horses:** stable horses and the sheet's new Prized tab (six PC bonus coats so far) always roll good with no trait flaw; prized wild horses break Hard more often but are never Unbreakable. Shown as "(prized)".
- **Stat bars:** health and stamina base ranks get the natural difference: the first rank at bond 2, a second rank (only -2 horses) at bond 3. The bonus rank (tack) is never touched. Originals are stored in `horses.json` and re-applied after a reset.
- `RestoreVanillaStats` puts each horse back to its original for an uninstall. `RevealPerBondLevel` is retired.
- DevTools trigger 42 steps the bond level, for testing the reveal.
- breeds.json schema 4 (prized models; five new Roller tab settings). Roller version 3.

### In-game results (Nov 26, 2026)
- **Phase 1 passed.** Wanderer works as wander-then-graze; mission flag and every cutscene detector work; Show-off was cut.
- **Phases 2, 3 and 4 passed in game:** stable ids and personalities across 3 reloads, the schema 1 save upgraded to ranks, a broken save recovered from the backup.

### Phase 4 fix (Nov 25, 2026)
- After a broken `horses.json` is replaced by the backup, `horses.json` is written again straight away. Before, it stayed missing until some later event, because the hook never reports the game closing (see the Phase 4 entry).

### Plan changes, not built yet (Nov 25, 2026)
- **Prized horses:** stable-bought, special, rare and community-favorite horses always roll good, with flaws only as fun quirks. Prized wild horses break Hard more often but are never Unbreakable. The list of special, rare and favorite models lives in the breed sheet's new Prized tab.
- **Long-use growth:** any horse ridden and bonded with for a long time grows speed and acceleration 1 rank past its natural ceiling (within its tier). Community favorites grow to 2 ranks above their breed, past the tier. Earned through bond levels and riding time (Phase 8).
- **Bond 4 is earned:** levels 1 to 3 at the normal pace; the climb from 3 to 4 is slower for good horses (0.75) and slowest for prized ones (0.5). Proposed numbers in the sheet's Roller tab.

### After Phase 1 testing (Nov 25, 2026)
- **Natural stats are whole ranks.** The game's stats are ranks 0-9, one stat-bar segment each, so a fraction of a rank would never show. Each stat now rolls a rank offset: mostly 0, about a third +1, about one in seven -1, under 1% -2. Every tier climbs at most 1 rank; Elite (Arabians) never drops.
- `MaxStatVariance` (percent) is replaced by `MaxStatRankChange` (ranks, default 2; 0 turns natural stats off). An old INI key is ignored with a log warning.
- The sheet's Tiers tab holds whole ranks; Roller tab *Stat spread* 0.6 and *Stat quality shift* 0.3 are in ranks. breeds.json is schema 3.
- **Show-off is cut from v1**: the game has no piaffe a script can start. Removed from the quirk list and from the Andalusian, Kentucky Saddler and Turkoman likely quirks.
- **horses.json schema 2.** A schema 1 file is upgraded on load: traits and quirks kept, natural stats re-rolled from each horse's seed as ranks, then written back. Tested on the Nov 24 in-game save.
- Roller version 2: the same seed still gives the same traits; natural stats and quirk picks follow the new rules.
- DevTools triggers 36-41 for retesting Wanderer: grazing and resting with their conditional animation named, wander nearby, wander freely, and wander-then-graze.

- Handling is now each breed's stat tier (Heavy, Standard, Race, Elite); breeds.json and the sheet converter reject any other value.
- MIT license.
- Decided: horses with no breed row (gang and story-only models, mules, Online-only breeds) stay vanilla in v1.

### Phase 4: Save file (built ahead of Phase 1, by decision)
- `horses.json` in the plan's format, written when a horse becomes permanent, when a kept horse is seen on a new day, and straight after an upgrade or a recovery from the backup. Nothing is written on exit: the hook never reports the game closing. Full precision, so a reload gives back the exact horse.
- Writes go through a temporary file; the previous file is kept as `horses.backup.json`.
- A broken file is kept as `horses.broken-<time>.json` and the backup loads; both broken starts empty without crashing.
- `ResetAllHorses` moves the save aside as `horses.reset-<time>.json` and turns itself back to false.

### Phase 2: Horse tracking and identity (built ahead of Phase 1, by decision)
- Fingerprint of model, sex and coat (coat is `default` until the game shows a way to read it).
- Mounting someone else's horse gives a temporary personality; your saddle makes it permanent with the same values. A new saddle horse, including the starting horse, is rolled once.
- The overlay shows the fingerprint and whether the personality is temporary or permanent; it replaces the Phase 3 preview.
- DevTools trigger 35, *Read horse identity*, for checking what the game exposes.

### Phase 3: Personality roller (Core built ahead of Phase 1, by decision)
- Rolls good or bad, four traits around the breed's leanings, 1 or 2 quirks (likely quirks weighted), natural stats within the tier caps, and breaking difficulty for wild horses.
- Same seed, same horse: a SplitMix64 generator with a fixed number of draws per roll.
- Tuning numbers come from two new sheet tabs, Roller and Tiers; breeds.json is now schema 2.
- Debug overlay (F9, off by default) shows each mounted horse's breed, tier, sex, bond and a preview roll, plus the live tick time. Preview rolls are not saved yet (Phases 2 and 4).
- 186 new unit tests, including 10,000 rolls per breed.

### Phase 0: Setup and hello world (passed in game, v0.1)
- Fixed in game: the loading-screen native reads true all session, so the banner and mount reports never ran. Mount tracking no longer waits for the banner; the banner waits for the player to be playing and the screen faded in, with a 30 s fallback.
- Solution with Core, Game, DevTools, Tests and the sheet-to-json tool.
- The game script shows "Horse Personalities loaded" once the game is playable.
- On every mount it shows the horse's breed, model name, sex and bond level, and logs them.
- `HorsePersonalities.ini` is written with defaults on first run; bad values fall back to defaults with a log line.
- `breeds.json` generated from the breed sheet: 19 breeds, 89 models mapped to them, 57 other horse models listed by name.

### Phase 1: Trigger spike
- DevTools panel (F10) with 34 triggers to try on your horse: sounds, look-at, rear, buck, agitate, dismount, quick stop, bolt, kick candidates, a horse-action explorer, grazing scenarios, follow, stat rank changes, bond and stat readouts.
- Results recorded to `HorsePersonalities/phase1-results.csv` for the sheet's Quirks tab.
- Detectors for pat, brush and feed, calming, saddle swap, mission flag, screen fades, wild-horse breaking, taming state and bond XP.
