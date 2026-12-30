# Changelog

## 1.10.0 - 8 December 2026

The Goblin and Orc release, built on 1.9.0. It needs Race Framework 1.6 and Diet Setup 1.7. The 1.10.0-dev sections below list each test build and its config keys.

- Goblin spit key: the race ability key repairs a damaged placed block or coats a held melee weapon. `/rfgoblinspit` is gone. A coated blade lasts a few hits and drips. Stab it into dirt, sand or gravel to wipe off one hit.
- Fester: a coated hit, or a thrown coated weapon with Combat Overhaul, marks its target. A marked creature or player heals at half the usual rate and draws flies, and a marked creature that flees runs slower.
- Goblin fighting: a dagger strike after a fall, or in mid-air, hits a creature harder. With Combat Overhaul a dagger hit gives a burst of speed to the Goblin and to Goblins near them. A blow from a creature or a player gives a short burst of speed, and a Goblin chased by a beast runs faster for a while.
- Clamber: a dagger in a hand counts as a free hand, climbing a tree needs the Clamber stance, a wall grip lets the Goblin leap off toward where it looks, and a sneaking Goblin can step down a one-block drop.
- Goblin sun and dark: direct sun withers the rot aura, raises steam and then a sizzle that costs spit charges. In the dark a Goblin sneaks almost as fast as it walks, crawls faster with CrawlAndDive, and a Goblin fed on rot hears a faint buzz at small animals nearby.
- Rot: the aura shows as a dark haze, flies show the spit charges, the aura strengthens dark healing and dark stealth, and a nearby Goblin shares its strength. Hold the race ability key on a small dead creature to gnaw it whole; it leaves one bone.
- Goblin nest: clutter that a Goblin places counts toward a nest. A drifter, shiver or bowtorn gives up its chase once the Goblin is in its nest, unless the Goblin hit it.
- Small animals are more likely to turn and fight a Goblin who hurts them.
- DodgeMaster: with DodgeMaster installed, only races in `GoblinDodgeRaces` (Goblin and Elf by default) can dodge. Set `EnableGoblinDodgeRaceGate` to false to leave DodgeMaster alone.
- Orc Frenzy: Frenzy starts on blood, when an Orc hits a living creature or a player or when something bleeding is close. The Orc sprints faster and sprinting burns the hunger bar. The old hunger gate and protein cost are gone.
- Orc Mending replaces Burn: a heal at low health that slows as it mends, stops short of full and spends the hunger bar. A Blooded Orc heals slowly all the way to full.
- Orc bands: protein alone lifts an Orc to Standard, and only a fresh kill rended lifts it to Bulky. The bodies are taller, and bands no longer change hunger. A stomach growl warns before a band drops.
- Orc skin and fists: the skin turns blows from creatures only, and only while the chest is bare of body armor. Bare fists hit harder as the Orc grows.
- Rend: hold the race ability key on a carcass. The meal is as big as the body rended. When another Orc is near at the first rend, the carcass stays a short while and each Orc rends it once.
- Roar: a tap of the race ability key makes a roar that Orcs far away hear and that scares small animals close by. Now and then it starts Frenzy in the roarer and in Orcs near it.
- Da Biggest: one Bulky Orc at a time earns the title by rending a grizzly or a larger beast. The holder grows a fourth body step with more health and the deepest voice. Server owners have `/orcbiggest`.
- Blooded fear: while an Orc is Blooded, prey animals run from farther, wolves do not start a fight and some bears run.
- Orc voice and footsteps get deeper as the body grows.
- Headroom: a Standard or Bulky Orc and a Half-Giant stay low where the standing body does not fit, so the view no longer sees through the block above.
- Gnome false wall: a wall in an unloaded chunk keeps its place in the count.
- Halfling packed lunch: packing a bowl from the ground needs the same land claim access as using it.
- Player Model Lib: the server refuses a model change to a model that Player Model Lib does not know or has disabled, unless that model is listed for the player. A change between enabled models is not checked.
- Admin command `/rfresetlevels <player> <oldrace> [confirm]`: after a race change, lowers each Almanac level that still equals the old race's start level. Experience is kept.
- Start levels: with Almanac installed, a Goblin starts with some Foraging and Panning and an Orc with some Hunting and Melee.
- A Harmony patch class that fails to apply no longer stops the others, and the log gives an "N of M patch classes applied" summary.
- Removes 54 config settings that nothing read. A server's config file drops them on its next start.
- New since 1.10.0-dev.11: `RendHoldSlackMs` (250, server) is the allowance for packet delay on the Rend hold. It was a fixed 250 before, so nothing changes in play.
- Server owners: an existing `rfmechanics.json` keeps its old values, new keys are added at their defaults on the first start, and the migration counters named in the sections below move a stored old default once. A stored `RaceStartLevels` list replaces the default list, so add these rows by hand: `{"Race":"Goblin","Domain":"FOR","Level":5}`, `{"Race":"Orc","Domain":"HUN","Level":5}` and `{"Race":"Orc","Domain":"MEL","Level":5}`. Sound credits are in `assets/rfmechanics/sounds/orc/SOURCES.md`.

## 1.10.0-dev.11 - 2026-12-07

Built on 1.10.0-dev.10. Review fixes. Needs Race Framework 1.6.0-dev.3 or later and Diet Setup 1.7.0-dev.1 or later.

- False wall: a wall in an unloaded chunk now keeps its place in the count. At the cap the oldest wall that is in a loaded chunk collapses. With none loaded the new wall is refused with a line and costs nothing.
- Packed lunch: packing a bowl from the ground now needs the same land claim access as using it. A refused Halfling gets the game's own claim message and the bowl stays.
- Rend: a second Rend right after the first no longer fails for a few milliseconds of packet jitter, and a refused repeat now shows a line.
- Shared carcass: while Orcs hold a carcass, a right-click no longer opens its empty loot window, so closing that window can no longer remove the carcass and the kill scent early. New key `EnableOrcSharedCarcassLootGuard` (true, client); false restores the window.
- Player Model Lib: the server now refuses a model change to a model that Player Model Lib does not know or has disabled, unless that model is listed for the player. A refused change keeps the old model and traits and writes one line to the server log. A change between enabled models is not checked yet.
- Admin command `/rfresetlevels <player> <oldrace> [confirm]` (controlserver, online player): after a race change, lowers each Almanac level that still equals the old race's start level to the higher of the present race's and the class's start level. Without confirm it only lists the changes. Experience is kept. A level earned to exactly the old start level is lowered too.
- Race start levels: the listeners that re-apply start levels on a race change are now removed when the player leaves, so they no longer pile up across reconnects. No change in play.

Config keys, with defaults (server unless noted):
- New: `EnableGnomeFalseWallUnloadedKeep` (true).
- New: `EnableHalflingPackedLunchClaimCheck` (true).
- New: `RendRepeatSlackMs` (250; 0 restores the strict gap).
- New: `EnableOrcSharedCarcassLootGuard` (true, client).
- New: `EnableModelCodeGuard` (true; false accepts any model code as before).
- New: `EnableRaceLevelResetCommand` (true; false leaves `/rfresetlevels` unregistered).

## 1.10.0-dev.10 - 2026-12-06

Built on 1.10.0-dev.9. Orc fixes after the dev.9 walk. Needs Race Framework 1.6.0-dev.3 and Diet Setup 1.7.0-dev.1.

- Rend refusals: the lines that say a carcass is too big, too old or empty now always show.
- Tough skin: the Orc skin works against creatures only. A blow caused by another player goes through it.
- Da Biggest: the holder has more health and a heavier run than a Bulky Orc.
- Test commands: `/rfband setband` and `/orcbiggest set|clear` change your size at once. A claim or loss in play still grows or shrinks you slowly.
- Grizzly floor: a grizzly is now the smallest beast that can claim Da Biggest. Bears are no longer listed by code, so a beast counts by size alone, and a sun bear is too small.
- Blood stain: the rend blood marks now show the name "Blood stain" instead of the raw block code.

Config keys, with defaults (server unless noted):
- New: `OrcBiggestMaxHpExtraPoints` (2.0), `OrcBiggestSprintSpeedDelta` (-0.05).
- Migration counter, not a setting to edit: `OrcDev10FixRevision` (0).

Changed defaults, moved by the new counter `OrcDev10FixRevision` (revision 1):
- `OrcBiggestPreyMinVolume` 2.0 -> 1.7.
- `OrcBiggestPreyCodes` `["game:bear-*"]` -> `[]`.
- Each moves only when the stored value is still the old default. A value you set yourself stays, and the counter still becomes 1.

## 1.10.0-dev.9 - 2026-12-06

Built on 1.10.0-dev.8. Orc pass 2, build 2 fixes. Needs Race Framework 1.6.0-dev.3 and Diet Setup 1.7.0-dev.1.

- Blooded haze: a Blooded Orc shows only the falling drops now. The red haze that rose from the Orc during the Blooded healing was the Burn haze firing by mistake, and it is gone.
- Rend sound: a rend no longer plays the slash sound. The chew, and the splatter on large kills, stay.
- Shared kill hold: the carcass stays for other Orcs only when another Orc is near at the first rend. A lone Orc rends the whole body and the carcass is gone at once, as before. The hold is shorter, too.
- Blood marks: most rend marks are now red splatter that covers the block face. The rest keep the small pale marks.
- Blood smell: the Blood smell is a faint dark-red wisp, fewer of them, and no longer a diamond.
- Da Biggest rule: a Bulky Orc claims the title by rending any bear or a very large beast. The old "predator" test no longer decides it. Server owners can run `/orcbiggest why` to see the holder and the result of the last claim.
- Da Biggest and kills: the death of the holder, by anyone, no longer moves the title. It passes only by the keep time, by a long absence, or by an admin command.
- Rend volume: a Standard Orc can now rend a male bear as well as a female one. Moose, muskox and polar bears still need a Bulky Orc.

Config keys, with defaults (server unless noted):
- New: `OrcSharedCarcassNearRange` (24), `RendBloodDecalRedShare` (0.67), `OrcBiggestPreyCodes` (`["game:bear-*"]`).
- Migration counter, not a setting to edit: `OrcBuild2FixRevision` (0).

Changed defaults, moved by the new counter `OrcBuild2FixRevision` (revision 1):
- `OrcSharedCarcassSeconds` 60 -> 20.
- `OrcBiggestPreyMinVolume` 1.4 -> 2.0.
- `RendStandardMaxVolume` 2.0 -> 2.1.
- Each moves only when the stored value is still the old default. A value you set yourself stays, and the counter still becomes 1.

## 1.10.0-dev.8 - 2026-12-06

Built on 1.10.0-dev.7. Orc pass 2, build 2. Needs Race Framework 1.6.0-dev.3 and Diet Setup 1.7.0-dev.1.

Most of the sound, Rend chew, Blooded, headroom, voice and shared-carcass items were already in the 1.10.0-dev.7 test ZIP, which was built from source 5fb3e69 before this section was written. The roar and Da Biggest first ship here. No Orc config migration ran in dev.7, so the counter below still applies.

- Hunger stat: Race Framework 1.6.0-dev.3 drops the extra hunger loss from the Orc's negative trait, so an Orc no longer burns food faster than a Human. The big stomach stays.
- Roar: a tap of the race ability key makes a roar. Everyone nearby hears it, with a lower voice as the body grows. An Orc far away hears it faintly from the right direction, and small animals close by run from it. Now and then the roar also starts Frenzy in the roarer and in Orcs near it, at the cost of some of the hunger bar; otherwise it is only a sound and costs nothing. A hold still rends a carcass, and Shift or Alt with the key does not roar.
- Roar sounds: eight roar recordings under CC0 licences ship with the mod, picked and trimmed from preview files. `OrcRoarVersion` chooses the sound: A to C are built from game sounds, D to K are the recordings. A stays the default until the choice is made.
- Stomach growl: the warning before a band drops is now a shipped recording, so it no longer needs the Feverstone Wilds mod. The Frenzy breath is now the game's bear growl, for the same reason.
- Sound fallback: a sound the game cannot find now falls back to a game sound and writes one log line for each missing sound.
- Rend chew: the Orc chews a crunching sound while it holds the key on a carcass, and other players near the Orc hear it. It stops when the hold stops.
- Blooded: a Blooded Orc shows drops but no longer shows the red haze.
- Blooded fear: while an Orc is Blooded, prey animals notice it from farther and run from farther, vanilla wolves do not start a fight unless the Orc hits first, and some vanilla bears run. Each bear decides once for each Blooded time. Tame and bred animals do not react.
- Headroom: tall bodies (a Standard or Bulky Orc and a Half-Giant) stay low where the standing body does not fit, and the eye stays under the ceiling, so the view no longer sees through the block above. A Bulky Orc still does not fit a one-block-high gap, by design of the body size.
- Voice and steps: the Orc's voice gets deeper with each body step, and footsteps get lower and a little louder. Other players hear it too. A Dwarf's steps are unchanged.
- Shared kill: two or more Orcs can rend one kill. The carcass stays for about a minute after the first rend, each Orc rends it once, and the largest Orc gets the full meal while the others get a share. A kill can be smelled from farther by other Orcs. Non-Orcs gain nothing from it.
- Da Biggest: one Orc at a time can earn the title of biggest Orc of all by rending a great beast as a Bulky Orc. The holder grows a fourth, taller body step with the deepest voice and a bigger roar. All Orcs hear one far roar when the title changes hands, and the title can be lost to a kill, a long wait or a long absence. Server owners have `/orcbiggest`.
- Study, not built: how other mods draw ground tracks, and a plan for the Orc trail in build 3 (a client-side trail only, nothing on the server).
- Not built: none. Every item above shipped.
- Goblin nest: clutter that a goblin places now counts toward a nest, whatever its source (creative, trader, chest or a survival break). Clutter placed by anyone else counts only with the game's collected mark, as before; worldgen clutter never counts. New key `EnableGoblinPlacedClutterNest` (on). A temporary debug line logs each nest change.

Config keys, with defaults (server unless noted; the Orc ones and the headroom ones are sent to clients in memory only):
- Headroom (client): `EnableHeadroomGuard` (true), `HeadroomGuardMinStandingHeight` (2), `HeadroomGuardEyeMargin` (0.25).
- Roar: `EnableOrcRoar` (true, client), `OrcRoarTapMs` (400, client), `OrcRoarNearRange` (32, client), `OrcRoarFarRange` (300, client), `OrcRoarFarPlayDistance` (12, client), `OrcRoarFarMinVolume` (0.25, client), `OrcRoarPitchByStep` ([1, 0.9, 0.8, 0.7], client), `OrcRoarSoundCooldownSeconds` (30), `OrcRoarFrenzyCooldownMinutes` (10), `OrcRoarFrenzyRange` (24), `OrcBiggestRoarFrenzyRange` (48), `OrcRoarSatietyCost` (150), `OrcRoarFleeRange` (16), `OrcRoarFleeMaxVolume` (0.4), `OrcRoarFleeSeconds` (6). The Frenzy part needs `EnableOrcBloodFrenzy` and `EnableFrenzy` on.
- Sounds: `OrcRoarVersion` ("A", client).
- Voice and steps (all client): `EnableOrcBandVoice` (true), `OrcVoicePitchOffsetByStep` ([0, -0.05, -0.1, -0.15]), `OrcStepPitchByStep` ([1, 0.95, 0.9, 0.85]), `OrcStepVolumeByStep` ([1, 1.05, 1.1, 1.15]).
- Blooded fear: `EnableOrcBloodedFear` (true), `OrcBloodedFleeRangeMul` (1.5), `OrcBloodedBearFleeChance` (0.5).
- Rend chew (all client): `EnableOrcRendChew` (true), `OrcRendChewSound` (`game:sounds/player/eat_crunchy`), `OrcRendChewPitch` (0.8), `OrcRendChewVolume` (1), `OrcRendChewRange` (16), `OrcRendChewFadeSeconds` (0.3).
- Shared carcass: `EnableOrcSharedCarcass` (true, client), `OrcSharedCarcassSeconds` (60), `OrcSharedCarcassOtherShare` (0.5), `OrcKillScentRange` (64, client). It needs `EnableOrcRendBySize`.
- Da Biggest: `EnableOrcBiggest` (true), `OrcBiggestSize` (1.45), `OrcBiggestPreyMinVolume` (1.4), `OrcBiggestKeepOnlineHours` (12), `OrcBiggestAbsenceDays` (7). A value of 0 for the keep or absence limit switches that limit off.
- Goblin nest: `EnableGoblinPlacedClutterNest` (true).
- Migration counter, not a setting to edit: `OrcBuild2Revision` (0).

Changed defaults, moved by the new counter `OrcBuild2Revision` (revision 1):
- `OrcFrenzyBreathSound` `feverstonewilds:sounds/direwolf/direwolf-growl` -> `game:sounds/creature/bear/growl1`.
- `OrcStomachGrowlSound` `feverstonewilds:sounds/horse/horseeating` -> `rfmechanics:sounds/orc/stomach-growl-1`.
- `HazeBloodedDensity` 1 -> 0 (the Blooded haze is off; drops use `HazeBloodDripDensity`).
- Each moves only when the stored value is still the old default. A value you set yourself stays, and the counter still becomes 1.

Testing (dev builds, `controlserver`; replies go to the caller only):
- `/orcroartest cooldown clear|soon` readies both roar timers now or in a few seconds; `/orcroartest far <blocks>` plays a far roar to you from a random bearing.
- `/orccarcasstest hold soon` makes the nearest held carcass expire in a few seconds.
- `/orcbloodedfeartest blood <minutes>` starts a Blooded time; `/orcbloodedfeartest end` ends it.
- `/orcbiggest show|clear|set <player>` is the admin command; `/orcbiggest keep soon` and `/orcbiggest absence soon` run the keep and absence limits out in a few seconds.
- `.orcsound roar A` to `.orcsound roar K` [step 0 to 3] plays a roar version at a body step; `.orcsound 21` plays the stomach growl. `.orcsound` needs `EnableOrcSoundTestCommand` on.

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- `OrcBuild2Revision` (migration revision 1) moves the three stored old defaults listed above and leaves any value you changed.
- CC0 sound credits: the stomach growl is by `SamanthaCastleberry`, and the roar recordings are by `zatar`, `Dinsfire`, `marc3122`, `HecticFace455`, `JalynCatbtg`, `colorsCrimsonTears`, `_justMonke_` and `lauramellis`, all CC0 1.0 from Freesound. Sources and trims are in `assets/rfmechanics/sounds/orc/SOURCES.md`.
- Stopped items: none.

## 1.10.0-dev.7 - 2026-12-06

Built on 1.10.0-dev.6. Goblin pass 2, build 6. Needs Race Framework 1.6.0-dev.2 and Diet Setup 1.7.0-dev.1.

- Clamber step-down: in the Clamber stance a sneaking Goblin can step down a one-block drop instead of stopping at the edge. A deeper drop still holds the Goblin at the edge, as before. This runs on the client.
- Night buzz reach: the buzz now reaches 24 blocks (was 12). It plays clear out to 6 blocks and fades to faint at the far edge.
- Nest and chasers: a drifter, shiver or bowtorn already chasing you gives up once you are in your nest, unless you have hit that creature. Only a hit (not being seen) breaks the nest's cover.
- Nest clutter: clutter counts toward a nest only after it is broken and re-placed in survival. Clutter placed in creative never counts, by game rule.
- Testing: temporary, the nest state change is logged at debug level for the walk (`[rfmechanics] goblin nest on/off: entityId=...` in server-debug.log); it will be removed before release.
- Not built: none. Every item above shipped.

Config keys, with defaults (server unless noted; every Goblin key is sent to clients in memory only):
- Clamber step-down (client): `EnableGoblinClamberStepDown` (true), `GoblinClamberStepDownMinDrop` (2, the smallest drop in blocks that still stops a sneaking Goblin; read as 2 to 8).
- Night buzz falloff (client): `GoblinNightBuzzReferenceDistance` (6, the distance inside which the buzz is clear; read as 0.5 to 16).
- Nest: `EnableGoblinNestDropsChase` (true, server only).

Changed defaults, moved by the new counter `GoblinBuild6Revision` (revision 1):
- `GoblinNightBuzzRange` 12 -> 24. The counter moves it only when the stored value is still 12. A value you set yourself stays, and the counter still becomes 1.

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- Stopped items: none.

## 1.10.0-dev.6 - 2026-12-06

Built on 1.10.0-dev.5. Goblin pass 2, build 5. Needs Race Framework 1.6.0-dev.2 and Diet Setup 1.7.0-dev.1.

- Haze: the rot aura shows as a dark haze around the Goblin, as wide as the aura's reach, and it thins as the aura weakens. The quick flies now show only the spit charges: two for each charge, one fixed size.
- Night buzz: the dark test counted moonlight, so the buzz stayed off on a moonlit night. After sunset only block light counts. The buzz now sounds like the Fester buzz, with its sound, pitch and volume.
- Gnaw bone: the bone from a gnawed creature stays on the ground. The Goblin cannot pick it up for 3 seconds.
- Blade clean: stabbing a coated blade into dirt, sand or gravel with the race ability key wipes off one hit of the coat, with a small puff. Combat Overhaul swings into terrain are client-only, so the attack input was not used.
- Not built: none. All four items shipped.

Config keys, with defaults (server unless noted; every Goblin key is sent to clients in memory only):
- Haze (client): `EnableGoblinHaze` (true), `GoblinHazePerSquareBlock` (1.2), `GoblinHazeMaxCount` (256), `GoblinHazeSize` (0.035), `GoblinHazeDriftSpeed` (0.12), `GoblinSpitFliesSize` (0.06, now the size of every charge fly).
- Gnaw bone: `GoblinGnawBoneNoPickupSeconds` (3).
- Blade clean: `EnableGoblinBladeClean` (true), `GoblinBladeCleanCooldownMs` (500), `GoblinBladeCleanPuffCount` (10), `GoblinBladeCleanPuffColorRgb` (45, 50, 20).
- Retired, kept and unused: `GoblinRotFlySizeMax`, `GoblinNightBuzzNearVolume`, `GoblinNightBuzzNearBlocks`, `GoblinNightBuzzEdgeVolume`, `GoblinNightBuzzPitch`, `GoblinNightBuzzSound`. The night buzz uses `GoblinFesterBuzzSound`, `GoblinFesterBuzzPitch`, `GoblinFesterBuzzVolume` and `GoblinFesterBuzzReferenceDistance`.

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- No default changed in this build, so there is no new migration counter.
- Stopped items: none.

## 1.10.0-dev.5 - 2026-12-06

Built on 1.10.0-dev.4. Orc pass 2, build 1. The Orc trait text and the raw-meat diet ship in Race Framework 1.6.0-dev.2 and Diet Setup 1.7.0-dev.1. The breath and stomach growl sounds come from the Feverstone Wilds mod and stay silent without it.

- Frenzy on blood: Frenzy starts when an Orc hits a living creature or another player, or when something bleeding is close. While it runs, the Orc sprints faster, a pale haze hangs about it, and players nearby hear its breathing. Sprinting in Frenzy burns the hunger bar and walking does not. The old hunger gate and protein cost are gone, and Hunt pursuit speed is folded in. Frenzy ends a while after the last blood, or when the Orc rends a carcass.
- Mending: the low-health heal replaces Burn. It heals fast at low health, slows as it mends, stops well short of full and spends the hunger bar. It stops when the bar is empty. A hit from another player halves it for a short while, and a Goblin's Fester slows it. A Blooded Orc heals slowly all the way to full. Above the stop point an Orc's own recovery is slower. The red haze and the "burn" message stay.
- Bands grown by the Rend: protein alone lifts an Orc only to Standard. Only a fresh kill rended lifts it to Bulky. Bulky fades after enough online time without a rend, and falls at once if protein runs low. A stomach growl warns before a band drops. The band survives a relog and a restart.
- Body size: Lean, Standard and Bulky are taller steps (Bulky is the tallest), still shorter than a Half-Giant. Bands no longer change hunger, Lean no longer loses health, and Bulky no longer aims worse.
- Skin by bare chest: the skin turns blows only while the chest is bare of body armor. It is thicker as the Orc grows.
- Fists: bare fists hit harder as the Orc grows, and a Bulky fist drives the target back with a deeper thud.
- Rend by size: the meal is as big as the body rended, so a big kill feeds a Bulky Orc fully. Hold the race ability key on the carcass for about a breath. A tap does nothing, and Shift, Alt or Ctrl with the key does not start a rend. Rending ends Frenzy.
- Sound test command: `.orcsound list` and `.orcsound <asset or number> [pitch]` let a tester hear sound candidates. It is off unless the server owner turns it on.
- Orc settings reach every client: the server sends its Orc settings, and the smell, haze and focus settings the client reads, to each player on join, and the client's own copy no longer changes what an Orc sees. The smell colour cache clears on join.
- `/rfphase0` exists only in `-dev` builds.
- Goblin join fix (SQ-570): the Goblin scouting check no longer throws for a player whose join is still being delayed (the player's world is not attached yet, as on a fresh world with no pregeneration). Until the join finishes that player counts as not a Goblin.
- Start ranks: new Orc characters start at Hunting 5 and Melee 5 with Almanac. Server owners add the two rows by hand (below).
- Not built: none. Every item above shipped.

Config keys, with defaults (server unless noted; the Orc ones are sent to clients in memory only):
- Frenzy: `EnableOrcBloodFrenzy` (true), `OrcFrenzyBloodRange` (16), `OrcOwnBleedSeconds` (13), `OrcFrenzyLingerSeconds` (20), `OrcFrenzySatietyPerSecond` (3), `OrcBloodScanIntervalMs` (2000), breath sound `OrcFrenzyBreathSound`, `OrcFrenzyBreathRange` (12), `OrcFrenzyBreathVolume` (0.25), `OrcFrenzyBreathPitch` (0.75), all client.
- Mending: `EnableOrcLowHealthHeal` (true), `OrcHealStopFrac` (0.75), `OrcHealSatietyPerHp` (0.03), `OrcHighHealthRegenMul` (0.5), `OrcBloodedRegenHpPerSecond` (0.1), `OrcHealPvpWindowSeconds` (15), `OrcHealPvpRateMul` (0.5).
- Bands: `EnableOrcRendBands` (true), `OrcBulkyFadeOnlineHours` (6), `OrcBandDropWarnMinutes` (30), `OrcBandGrowlProteinMargin` (0.03), `OrcStomachGrowlCooldownSeconds` (300), `OrcStomachGrowlSound`, `OrcStomachGrowlPitch` (0.8), `OrcStomachGrowlVolume` (1), `OrcStomachGrowlRange` (24).
- Changed defaults: `BandSizes` (1.0 / 1.15 / 1.30, was 1.0 / 1.12 / 1.28), `HungerRateMult` (1 / 1 / 1, was 1 / 1.3 / 1.8), `MaxHpExtraPoints` Lean (0, was -1), `RangedAccDelta` Bulky (0, was -0.15).
- Skin: `EnableOrcSkinChestRule` (true), `OrcSkinLeanFlat` (0.3), `OrcSkinLeanRelative` (0.4), `OrcSkinStandardFlat` (0.5), `OrcSkinStandardRelative` (0.75), `OrcSkinStandardTier` (1), `OrcSkinBulkyFlat` (0.6), `OrcSkinBulkyRelative` (0.77), `OrcSkinBulkyTier` (2).
- Fists: `EnableOrcFists` (true), `OrcFistDamageLean` (2), `OrcFistDamageStandard` (3), `OrcFistDamageBulky` (4), `OrcBulkyKnockback` (1.5), `OrcFistHitSound`, `OrcFistHitPitchBulky` (0.75).
- Rend: `EnableOrcRendBySize` (true, client too), `RendSatietyPerVolume` (1000).
- Sound test: `EnableOrcSoundTestCommand` (false).
- Migration counter, not a setting to edit: `OrcBuild1Revision` (0).

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- `OrcBuild1Revision` (migration revision 1) moves a stored old default and leaves any value you changed: the `BandSizes` Standard and Bulky steps, the `HungerRateMult` Standard and Bulky rates, `MaxHpExtraPoints` Lean and `RangedAccDelta` Bulky, as listed above.
- A stored `RaceStartLevels` list replaces the default list, so add these two rows by hand: `{"Race":"Orc","Domain":"HUN","Level":5}` and `{"Race":"Orc","Domain":"MEL","Level":5}`.
- Stopped items: none.

## 1.10.0-dev.4 - 2026-12-06

Built on 1.10.0-dev.3. Goblin pass 2, build 4. Needs Race Framework 1.6.0-dev.1 and Diet Setup 1.6.

- Thrown coat: a coated weapon thrown with Combat Overhaul that hits a creature or player spends one coat use and marks the target like a coated blade. A miss or a full block costs nothing. A throw never counts as a drop strike or scatter. A coated weapon in the left hand now drips and draws flies at that hand, as the right hand does.
- Fester slow: a marked creature that flees runs at 0.7 of its flee speed, only while marked. Players and chasing creatures are never slowed.
- Gnaw bones: gnawing a small dead creature leaves one bone, read from the drops of its remains.
- Scavenger flies: the flies on a find now add on top of the cloud around the Goblin, which keeps its count. The fly size is matched to the old cube area (size key 0.15, was 0.035).
- Night buzz: in the dark, a Goblin fed on rot and holding no light hears a faint buzz at small living animals nearby, the nearest three first.
- Dark sneak: a Goblin sneaks almost as fast as it walks in the dark (sneak speed bonus 0.48, was 0).
- Dark crawl: with CrawlAndDive installed, a Goblin crawls 50% faster in the dark.
- Answer 1: the Fester buzz now follows `EnableGoblinFesterCue` only.
- Answer 2: the Fester mark length was checked. The mark ends on time; the flies and the buzz may linger up to one second. No change.
- Answer 5: pressing the race ability key on a blade that is still coated now says "Your blade is still coated."
- Not built: none. All seven items shipped. The DodgeInAir change is rig config only.

Config keys, with defaults (server unless noted; every Goblin key is sent to clients in memory only):
- Thrown coat: `EnableGoblinThrownCoat` (true), `EnableGoblinCoatOffhandCue` (true, client).
- Fester slow: `EnableGoblinFesterSlow` (true), `GoblinFesterSlowFactor` (0.7).
- Gnaw bones: `EnableGoblinGnawBones` (true).
- Night buzz: `EnableGoblinNightBuzz` (true), `GoblinNightBuzzRange` (12), `GoblinNightBuzzNearVolume` (0.2, client), `GoblinNightBuzzNearBlocks` (2, client), `GoblinNightBuzzEdgeVolume` (0.05, client), `GoblinNightBuzzPitch` (1.2, client), `GoblinNightBuzzMaxTargets` (3), `GoblinNightBuzzSound` (`game:sounds/creature/beemob`), `GoblinNightBuzzRefreshSeconds` (2).
- Dark speed: `EnableGoblinDarkCrawl` (true), `GoblinDarkCrawlSpeedFactor` (1.5), `GoblinScoutingSneakSpeedBonus` (0.48, was 0).
- Scavenger fly size: `GoblinRotFliesSize` (0.15, client, was 0.035).
- Migration counter, not a setting to edit: `GoblinBuild4Revision` (0).

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- `GoblinBuild4Revision` (migration revision 1) moves a stored old default and leaves any value you changed: `GoblinRotFliesSize` 0.035 to 0.15 and `GoblinScoutingSneakSpeedBonus` 0 to 0.48.
- Stopped items: none.

## 1.10.0-dev.3 - 2026-12-05

Built on 1.10.0-dev.2. Goblin pass 2, build 3. Needs Race Framework 1.6.0-dev.1 and Diet Setup 1.6.

- Coat drip: a coated blade in the right hand drips a small dark drop from a random point along the blade, now and then in a quick burst. In first person the drops fall from the tip end by default. You and other players see it.
- Coat count: the race ability key no longer tops up a coat that still has hits. A coat ends after its hits, and the drip and the blade flies stop with it.
- Fester cue: a festering creature or player draws more flies in a wider swarm, visible from further away, and a quiet fly buzz sounds up close.
- Sun sizzle: the sizzle is much quieter. A steady hiss gives way to an occasional single hiss. The steam stays.
- Hidden Goblin behaviours changed again; their keys are in the default config file.
- Gnaw: hold the race ability key on a small dead creature to eat it whole. It leaves nothing to butcher, and a creature dead for longer feeds a little more.
- Panic run: a Goblin chased by a beast runs faster for a short while, unless the Goblin started the fight. It needs a rest before it comes again.

Config keys, with defaults (server unless noted; every Goblin key is sent to clients in memory only):
- Coat and drip: `GoblinCoatTopUp` (false), `GoblinCoatDripRate` (1.5, was 3), `GoblinCoatDripLifeSeconds` (0.65, was 0.9), `GoblinCoatDripColor` (`#E614220E`, was `#E6223014`), `GoblinCoatDripSizeBlocks` (0.045), `GoblinCoatDripBurstChance` (0.25), `GoblinCoatDripBurstGapSeconds` (0.12), `GoblinCoatDripBladeStart` (0.25), `GoblinCoatDripBladeBlocks` (0.7), `GoblinCoatDripFpStart` (0.22, -0.22, 0.5), `GoblinCoatDripFpEnd` (0.16, 0.05, 0.75), `GoblinCoatDripFpTipOnly` (true); all drip keys client.
- Fester cue (client): `EnableGoblinFesterCue` (true), `GoblinFesterFlyCount` (14), `GoblinFesterSwarmScale` (1.6), `GoblinFesterFlyRange` (16), `GoblinFesterFlySize` (0.12), `GoblinFesterBuzzRange` (6), `GoblinFesterBuzzVolume` (0.08), `GoblinFesterBuzzSound` (`game:sounds/creature/beemob`), `GoblinFesterBuzzPitch` (1.8), `GoblinFesterBuzzReferenceDistance` (2).
- Sun sizzle (client): `GoblinSunSizzleVolume` (0.05, was 0.15), `GoblinSunSizzleBedVolume` (0), `GoblinSunSizzleSpitSound` (`game:sounds/sizzle`), `GoblinSunSizzleSpitMinSeconds` (4), `GoblinSunSizzleSpitMaxSeconds` (9), `GoblinSunSizzleSpitPitchMin` (0.8), `GoblinSunSizzleSpitPitchMax` (1.2).
- Gnaw: `EnableGoblinGnaw` (true), `GoblinGnawHoldSeconds` (2, client), `GoblinGnawReach` (3, client), `GoblinGnawMaxVolume` (0.35, client), `GoblinGnawSatiety` (120), `GoblinGnawAgeBonusPerHour` (1.5), `GoblinGnawAgeBonusCap` (120), `GoblinGnawSound` (`game:sounds/player/eat_crunchy`).
- Panic run: `EnableGoblinPanicRun` (true), `GoblinPanicPollSeconds` (0.5), `GoblinPanicScanBlocks` (24), `GoblinPanicSpeedGain` (0.18), `GoblinPanicSeconds` (15), `GoblinPanicProvokedSeconds` (30), `GoblinPanicCooldownSeconds` (60).
- Migration counter, not a setting to edit: `GoblinBuild3Revision` (0).

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- `GoblinBuild3Revision` (migration revision 1) moves a stored old default and leaves any value you changed: `GoblinSunSizzleVolume` 0.15 to 0.05, `GoblinCoatDripRate` 3 to 1.5, `GoblinCoatDripLifeSeconds` 0.9 to 0.65, `GoblinCoatDripColor` to the new colour, and the hidden Goblin range value.
- Stopped items: none.

## 1.10.0-dev.2 - 2026-12-05

Built on 1.10.0-dev.1. Goblin pass 2, build 2. Needs Race Framework 1.6.0-dev.1 and Diet Setup 1.6.

- Sun steam: in direct sun a faint grey steam rises from a Goblin, and other players see it. It thickens when the sizzle starts.
- Sizzle: the sizzle is a softer, steady hiss. A sizzling Goblin loses one stored spit charge every 30 seconds, and the flies that show the spit leave one at a time.
- Skitter: only a blow from a creature or a player starts it, melee, arrow or thrown item. A fall, hunger, poison and other lingering harm no longer do. The burst now lasts 3 seconds, was 1.5.
- Scatter: the burst now lasts 3 seconds, was 2.
- Mining: ruin clutter breaks at the speed a Human gets. The slow stone mining does not apply to it.
- Rot cue: flies now mean rot everywhere. They gather round a Fester-marked target and a coated blade. The flies that show your spit charges grow a little larger as the charges fill.
- Coat drip: a coated blade drips a dark sludge from the hand, where it fell behind the player before. You and other players see it.
- Drop strike: a dagger hit made in mid-air, after falling the minimum distance, also counts. The window after landing is now 1 second, was 0.5.
- Wall leap: in the Clamber stance, gripping a wall, the race ability key pushes you off toward where you look. A leap needs a 3 second rest, a dagger hit within a second of a leap counts as a drop strike, and it does not work from a ceiling. Off a wall grip the key still does nothing in the stance. The server grants each leap.
- Spit replies: the coat line and the other spit replies now show even when another line was shown a moment before.
- Small animals: foxes, raccoons and the similar small animals listed in the config, including those from the Viverridae and Thylacinidae mods, are more likely to turn and fight a Goblin who hurts them.
- Start levels: with Almanac installed, a Goblin starts with some Panning.
- DodgeMaster: with DodgeMaster installed, only races in `GoblinDodgeRaces` (Goblin and Elf by default) can dodge. A player with no race cannot. Set `EnableGoblinDodgeRaceGate` to false to leave DodgeMaster alone.
- Hidden Goblin behaviours changed; their keys are in the default config file.
- The README config reference no longer lists the removed settings.
- The Harmony startup summary now counts applied, skipped and failed patch classes separately and names the skipped ones. A class that patches nothing, for example because its Prepare check is off, is skipped, not applied.

Config keys, with defaults (server unless noted; every Goblin key is sent to clients in memory only):
- Sun and sizzle: `EnableGoblinSunSteam` (true, client), `GoblinSunSteamFaintPerSecond` (2, client), `GoblinSunSteamSizzlePerSecond` (8, client), `GoblinSunSteamSize` (0.2, client), `GoblinSunSteamAlpha` (60, client), `GoblinSunSteamSizzleSize` (0.28, client), `GoblinSunSteamSizzleAlpha` (110, client), `GoblinSunSizzleSound` (`game:sounds/environment/fire`, client), `GoblinSunSizzleVolume` (0.15, was 0.35, client), `EnableGoblinSunSpitLoss` (true), `GoblinSunSpitLossSeconds` (30).
- Skitter and scatter: `GoblinSkitterAttackersOnly` (true), `GoblinSkitterSeconds` (3, was 1.5), `GoblinScatterSeconds` (3, was 2).
- Mining: `EnableGoblinMiningClutterExempt` (true), `GoblinMiningExemptCodePrefixes` (`clutter`).
- Rot cue and drip: `EnableGoblinRotFlyCue` (true, client), `GoblinRotFlySizeMin` (0.06, client), `GoblinRotFlySizeMax` (0.084, client), `EnableGoblinCoatDrip` (true, client), `GoblinCoatDripColor` (`#E6223014`, client).
- Drop strike: `EnableGoblinDropStrikeInAir` (true), `GoblinDropStrikeWindowSeconds` (1, was 0.5).
- Wall leap: `EnableGoblinWallLeap` (true), `GoblinWallLeapUp` (0.15), `GoblinWallLeapForward` (0.14), `GoblinWallLeapPitchUpRange` (0.05), `GoblinWallLeapMaxPitchDegrees` (45), `GoblinWallLeapCooldownSeconds` (3), `GoblinWallLeapGripReleaseMs` (400), `GoblinWallLeapStrikeWindowSeconds` (1).
- Small animals: `EnableGoblinSmallAnimalsFightBack` (true), `GoblinSmallAnimalCodes` (`game:fox-*-adult-*`, `game:raccoon-*-adult-*`, `viverridae:viverridae-adult-*`, `viverridae:nandiniidae-adult-*`, `thylacinidae:dasyuridae-adult-*`), `GoblinSmallAnimalRaces` (`Goblin`), `GoblinSmallAnimalChanceFactor` (1.5), `GoblinSmallAnimalChanceCap` (0.95).
- Dodge: `EnableGoblinDodgeRaceGate` (true), `GoblinDodgeRaces` (`goblin`, `elf`).
- Migration counters, not settings to edit: `GoblinBuild2Revision` (0), `GoblinPanStartRevision` (0).

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- `GoblinBuild2Revision` (migration revision 1) moves a stored old default and leaves any value you changed: `GoblinSkitterSeconds` 1.5 to 3, `GoblinScatterSeconds` 2 to 3, `GoblinDropStrikeWindowSeconds` 0.5 to 1 and `GoblinSunSizzleVolume` 0.35 to 0.15.
- `GoblinPanStartRevision` (migration revision 1): `MigrateGoblinPanStart` adds the Goblin PAN 5 Almanac start row to a stored `RaceStartLevels` once, when the list has no Goblin PAN row. If you remove the row afterwards it stays removed. A new config has the row.
- `GoblinDodgeRaces` holds RFM race names in any case. An empty list means nobody may dodge while the gate is on.
- Stopped items: none.

## 1.10.0-dev.1 - 2026-12-05

Built on 1.9.0. Goblin pass 2, build 1. Needs Race Framework 1.6.0-dev.1 and Diet Setup 1.6.

- Spit key: the race ability key now repairs a damaged placed block or coats a held melee weapon. In the Clamber stance the key does nothing. `/rfgoblinspit repair` is removed. A new line, "Your spit slicks the blade.", shows on a coat.
- Weapon coat: a coated blade lasts a few hits and drips from the hand, and other players see the drip. A full coat takes no more spit. Coated and clean weapons do not stack.
- Fester: a coated hit marks its target. A marked creature or player heals at half the usual rate for a time, and flies gather round it.
- Drop strike: a dagger strike after a fall of a few blocks hits a creature harder. It adds nothing against a player, but a coated drop strike keeps the mark on a player much longer.
- Scatter, with Combat Overhaul: a Goblin's dagger hit gives a burst of speed to the Goblin and a smaller one to Goblins near them. Speed bonuses never add; the largest applies. A hit in the dark reveals the Goblin for a shorter time than one in the light.
- Skitter: a Goblin that is hurt gets a short burst of speed, then must rest before it comes again.
- Dagger hands: a dagger in a hand counts as a free hand for Clamber.
- Trees: climbing a tree now needs the Clamber stance, like rock and dry earth.
- Sun: direct sun withers the aura and its flies faster, and a long stay in the sun brings a hiss and a sizzle. Flies now thin out one at a time.
- Aura: the aura now strengthens dark healing and dark stealth, and a nearby Goblin shares their aura's strength.
- The Goblin sneak and darkness walking speed bonuses are now zero by default. The rot aura's greatest radius is now 8 blocks.
- Hidden Goblin behaviours were added; their keys are in the default config file.
- The Goblin handbook page is rewritten for all of the above.
- Race Framework 1.6.0-dev.1 adds Goblin poison resistance.
- A Harmony patch class that fails to apply no longer stops the others. The log names each failed class and its target, then gives an "N of M patch classes applied" summary.
- The server now warns at startup when a configured trait code is not a loaded trait.
- A player with an empty character class no longer passes the mining-speed race check, the same as a player with no class.
- Removes 54 config settings that nothing read: the old Orc Smell jet and range settings, the Elf cardinal-sense bar, elf step-height toggles and wisp circle time, the old Goblin rot-aura and fly settings, the Ore-Song v1 settings and the old Dwarf creak and stone-sense reach settings. A server's config file drops the removed keys on its next start when the file is well-formed.

Config keys, with defaults (server unless noted; every Goblin key is sent to clients in memory only):
- Hands and trees: `EnableGoblinDaggerFreeHand` (true), `EnableGoblinTreeClimbStanceOnly` (true), `GoblinDaggerCodes` (`tag:dagger`, `tool:Knife`, `igniscustomstuff:bf-dagger-`, `weaponpacka:spikedagger-`, `weaponpacka:harvestknife-`).
- Spit and coat: `EnableGoblinSpitKeyPacket` (true), `EnableGoblinWeaponCoat` (true), `GoblinCoatHits` (5), `GoblinCoatDripRate` (3.0), `GoblinCoatDripColorRgb` ([120, 150, 40]), `GoblinCoatDripLifeSeconds` (0.9).
- Fester and drop strike: `EnableGoblinFester` (true), `GoblinFesterSeconds` (60), `GoblinFesterHealFactor` (0.5), `GoblinFesterDropStrikeSeconds` (120), `EnableGoblinDropStrike` (true), `GoblinDropStrikeBonus` (0.5), `GoblinDropStrikeMinFallBlocks` (3), `GoblinDropStrikeWindowSeconds` (0.5).
- Scatter and skitter: `EnableGoblinScatter` (true), `GoblinScatterSelfSpeedBonus` (0.3), `GoblinScatterAllySpeedBonus` (0.15), `GoblinScatterSeconds` (2), `GoblinScatterAllyRange` (8), `EnableGoblinDarkReveal` (true), `GoblinDarkRevealSeconds` (15), `EnableGoblinSkitter` (true), `GoblinSkitterSpeedBonus` (0.3), `GoblinSkitterSeconds` (1.5), `GoblinSkitterCooldownSeconds` (10).
- Sun: `EnableGoblinSunDecay` (true), `EnableGoblinSunSizzle` (true), `GoblinSunProbeSeconds` (2), `GoblinSunDecayFactor` (4), `GoblinSunSizzleAfterSeconds` (60), `GoblinSunSizzleRange` (6), `GoblinSunSizzleVolume` (0.35), `GoblinFlyStepDownSeconds` (0.5).
- Aura: `EnableGoblinAuraLevelBonuses` (true), `EnableGoblinSharedSmell` (true), `GoblinRotAuraRadiusMax` (8, was 15), `GoblinScoutingSneakSpeedBonus` (0, was 0.40), `GoblinScoutingDarknessWalkSpeedBonus` (0, was 0.30).

Server owners:
- An existing `rfmechanics.json` keeps its old values for keys it already has. The new keys are added at their defaults on the first start.
- Three migrations move a stored old default and leave any value you changed: the Goblin stealth revision 3 zeroes the two scouting speed bonuses, the Goblin aura revision 4 lowers the greatest aura radius from 15 to 8, and the Goblin climb revision 2 repairs the stone-brick climb prefixes (`mossystonebricks-`, `lichenstonebricks-`).
- Add the Goblin row to `RaceStartLevels` by hand: `{ "Race": "Goblin", "Domain": "FOR", "Level": 5 }`. A new config has it.
- `/rfgoblinspit` is gone. Players press the race ability key instead.
- Stopped items: none.

## 1.9.0 - 3 December 2026

The Elf release, built on 1.8.1. It needs Race Framework 1.5 and Diet Setup 1.6. The 1.9.0-dev sections below list each test build and its config keys.

- Elf songs: while an Elf keeps Watchfulness, they sing to living things with an empty hand. The take song (sneak and hold right-click on a living trunk) gives a log, and a bigger tree gives more. The move song (stand and hold on a log to mark it, then on a log's side that faces an open spot or leaves) moves the marked log there whole. The growth song (stand and hold on a crop or a sapling) grows it; each plant takes one song a day. Players nearby hear the song.
- A log of the same wood that an Elf places against a living tree joins it.
- Log turning: outside Watchfulness, tap the race ability key with an empty hand on a living log to turn it.
- Animal calm: animals keep calm company with an Elf until the Elf draws blood.
- Watchfulness: the direction bar is gone, and the stance shows wisps instead.
- Start levels: with Almanac installed, an Elf starts with some Foraging, Ranged and Arcana.
- Elf bow aim under Combat Overhaul is steadier, and the Elf zoom also narrows the Combat Overhaul view.
- The Elf handbook page names the three songs and log turning.
- Server owners: an existing `rfmechanics.json` keeps its old values. Add the three Elf rows to `RaceStartLevels` by hand. The wisp debug commands stay off unless `ElfWatchDebugCommands` is true.

## 1.9.0-dev.9 - 2026-12-03

Built on 1.9.0-dev.8. Release candidate for the Elf pass: fixes and text only, no new features.

- Elf move song: a moved log may now land in leaves and replaces that leaf block; every other block and any liquid still refuses it. Claim rules for moving a placed log already match breaking it, unchanged.
- Elf handbook page: it now names only the take song (sneak and hold on a living trunk), and the diet line reads "An Elf eats meat and fish only when fresh and cooked. Preserved or spoiled food does an Elf little good." The README config section keeps the key list only.

## 1.9.0-dev.8 - 2026-12-02

Built on 1.9.0-dev.7. The Elf wisp tidy: no fast spinners, wisps stay while you zoom, and a quieter look by default, wisp jobs, and no wisps while the animal calm is broken.

- Elf glimpse reaches further, sooner and in greater number: at full patience the Watchfulness radius is 128 blocks (was 64; `ElfPatienceMaxRadius`, and the radius ceiling is now 128) and up to 12 creatures can be outlined at once (was 4; `ElfPatienceMaxGlimpses`, ceiling 12). The aim time needed for an outline now falls with patience: 3 s with none (`WatchfulnessObservationSeconds`, was 2) down to 1 s at full patience (new `ElfPatienceObservationSeconds`, synced to the client with the other patience keys). Creatures beyond about 128 blocks are not sent to the client by the server, so 128 is also the practical limit. Ambient wisps keep their cap of 8. Client only.
- Wisps no longer spin fast. Cause: the awareness wisp circled a ring of about 1.1 blocks once per `ElfWispCircleSeconds` (2 s) while chasing it at `awarenessSpeed` 6, about 180 degrees per second. Now any circle is at least 2 blocks wide and takes at least 4 s a lap, and no wisp path turns faster than 90 degrees per second about its centre, whatever `awarenessOrbit`, `awarenessSpeed`, `wispCurveSpeed` or `ElfWispCircleSeconds` say; the old 0.6 and 6 still load and are clamped by the rule. The lazy drift is unchanged.
- Wisps stay visible while you zoom. Cause: holding the Elf zoom cleared every ambient wisp and reset the spawn timers (`UpdateAmbient` treated `Zooming` like switching wisps off), so they vanished and came back later; zoom now only enlarges them.
- Wisps look subtle by default: `activePreset` in elfwisps.json is now `subtle`. `.rfwisppreset bright` and `.rfwisppreset default` still switch to the other two.
- New debug command `.rfwispanchor` (same gate as the other `.rfwisp*` commands) places a test wisp fixed 4 blocks ahead at eye height: `[hover|drift]` (drift wanders within 2 blocks), `light` toggles point light on the test wisps, `clear` removes them. Up to 8; they use the natural wisps' look, tint, light, rain behaviour and live `.rfwispreload` values, never fade out, and do not count toward the wisp cap.
- Elf wisps scale with the season: spring is the fullest and brightest, winter stays as it was, and values slide linearly in between with no jump at a season boundary (each key is the mid-season value, hemisphere-aware). `ElfWispSeasonCount` is now 3.0 / 2.1 / 1.2 / 0.25 (spring / summer / autumn / winter). `ElfWispMaxCount` is replaced by `ElfWispMaxCountSpring/Summer/Autumn/Winter` (24 / 20 / 16 / 13, 0..32) and `ElfWispLightCount` by `ElfWispLightCountSpring/Summer/Autumn/Winter` (8 / 6 / 5 / 3, 0..12). Light chance is now 1.0 / 0.65 / 0.35 / 0 and light radius 4-6 / 3-4 / 1.5-2.5 / 0. A spring patience peak on a full-moon night reaches the 24 cap. Old `rfmechanics.json` overrides of the removed keys are ignored; the rest of a custom file still applies.
- Elf calm: a creature fleeing a calm Elf now stops once it is past the Elf's calm notice range plus a small margin (`EnableElfCalmFleeStop`, `ElfCalmFleeStopMargin`, default 2 blocks), instead of running its full flee distance.
- Elf wisps now have jobs, assigned when a wisp spawns; the season count stays the total budget. Tree-keepers behave as before. Creature seekers (first pick) drift to a spot 3-5 blocks from a nearby creature, 1.5-3 up, follow it slowly while it stays within `ElfWispSeekerRange` (32), then return to the pool; at most one per creature, `ElfWispSeekerMax` (4) at once and no more than half the budget, day and night. They skip players, anything the calm does not count as a creature, entries in `ElfCalmIgnoredBy`, and creatures (or an Elf) more than 3 blocks below the surface. Field wanderers drift slowly over open sky-exposed ground 8-24 blocks out, away from trees.
- Walking lantern: while the Elf walks on the ground, each 10 s of walking rolls `ElfWispLanternChanceSpring/Summer/Autumn/Winter` (1.0 / 0.6 / 0.3 / 0.1); on success one wisp stays 2-4 blocks ahead or beside the Elf, 1.5-2.5 up, and carries a light of `ElfWispLanternLightRadiusSpring/Summer/Autumn/Winter` (5 / 4.5 / 3.5 / 3). It takes a light slot first and counts against the season light count. The model still fades and reappears at new spots ahead, but its light never blinks. It returns to the pool after 3 s standing still, its light fading over 1 s. The look and motion numbers are `wispSeeker*`, `wispWanderer*`, `wispLantern*` and `wispCalmFadeSeconds` in elfwisps.json (live reload).
- While the animal calm is broken (after the Elf wounds a creature), every wisp, wisp light and chime fades out over 1 s and none spawn; they return over 1 s when the calm comes back. A non-Elf, or `EnableElfCalm` false, never hides wisps. `.rfwispstats` now shows the job counts and whether the calm hides the wisps.
- Leaving the Watchfulness stance now fades every wisp (ambient, job, lantern, awareness and `.rfwispanchor`) and every wisp light out over about 1 s (`wispCalmFadeSeconds`) instead of clearing at once, and nothing new spawns while it fades. Entering the stance again mid-fade brings them back. Glimpse outlines are cleared at once. With `EnableElfAmbientWisps` or `EnableElfWispRedesign` off the wisps still clear at once.
- Wisp lights no longer flicker. Causes: the leaf-cover test was one instant yes/no sample taken ten times a second, so the light and day fade stepped between full and none under leaves in daylight; the nearest lights were re-picked every frame with no memory, so a light hopped between wisps as distances crossed; the 0.05 minimum-range cut-off toggled a light on and off with no margin; and the storm shimmer was applied to the light as well as the halo, so the light strobed. Now the leaf cover must hold 0.5 s before it counts and is blended in, a light keeps its wisp and its slot (a rival has to be about twice as near to take it, and a held light stays down to half the minimum range), each light eases in and out over `wispLightEaseSeconds` (default 1, never under 0.5 s), and the light ignores the storm shimmer.
- The Elf zoom outline now holds for as long as you stay zoomed on the creature. While you are zoomed and aiming at it (the `glimpseAimTolerance` ellipse) it never expires. The `glimpseLife` countdown (about 1 s) starts at the first release of zoom or look-away, then it fades out as before; zooming back onto it during the countdown holds it again, and the next release starts a fresh full countdown. Off-screen, range, teleport and invalid-entity endings are unchanged, and a creature that still shows an outline is not outlined again. `glimpseLookAwayFade` (the old 0.36 s attention fade) is gone.
- The same creature can be outlined again as soon as its previous outline ends, without looking away first. Mechanism changed: the zoom outline's look-away latch (a creature had to leave the aim ellipse for 0.3 s after an outline before it could be seen again) is gone. A creature that still has an outline is not triggered again, and the two seconds of fresh observation are still required. The awareness-cue cadence (`NextCue`) is unchanged.
- The zoomed outline's aim tolerance is 1.5 times wider: the observation ellipse is 0.72 / 0.825 and the glimpse grace 0.93 / 1.02, set by the new `glimpseAimTolerance` (default 1.5, 0.5 to 3).
- A creature seeker now traces a slow figure-8 once it reaches its creature: a wide lemniscate 2.5 blocks above it (`wispSeekerFigureHeight`, 2 to 3), lobes 2.5 blocks long (`wispSeekerFigureLobe`, 2 to 3), one loop every 14 s (`wispSeekerFigureSeconds`, never under 12 s, so a lobe takes 6 s or more). It follows the creature, its turn rate is at most 90 degrees per second (the SQ-453 spin cap), and the seek range stays 32.
- The wisp alarm chime is now candidate 15, `game:sounds/tutorialstepsuccess.ogg` (the default `chimeSound` in the default preset). It is a stereo clip, so the engine does not place it at the wisp; the season semitones and volumes are unchanged. `.rfwispchime list` numbers it 15. The code fallback when `chimeSound` cannot be found stays the mono altoflute voice.
- Each alarm now picks a fresh phrase of 2-4 notes (`chimeNotesMin` 2, `chimeNotes` 4) from the Elf song's own scale walk, still opening on the season note, with uneven gaps (`chimeGapSpread`, default 0.5 of `chimeNoteGap`) and a per-note volume spread (`chimeVolumeSpread`, default 0.3). The alarm still lasts about 2 s.
- Wisps now sing quietly to themselves. Only the nearest live ambient or job wisp within `wispSongRange` (16) of the Elf sings, a 2-6 note ditty (`wispSongNotesMin/Max`) at volume 0.1-0.5 with an uneven rhythm, every 20-40 s (`wispSongIntervalMin/Max`), placed at the wisp on the mono `wispSongSound` voice (default `game:sounds/voice/harp`) at the season pitch. It stays silent while the animal calm is broken, while leaving the stance, while the alarm phrase plays and while the Elf's own song plays. `wispSongRange` 0 switches it off.
- Wisps now join the Elf's own song (growth and move songs; client only, nothing new goes on the network, and the hook is the song-start packet the client already receives). Up to 3 existing keeper or wanderer wisps within 12 blocks (`wispJoinMax`, `wispJoinRange`) leave their job and roam the song's site instead of circling the Elf: the target of the song when the packet names one (the growth song's log, a move or nurture song's site), else a point 4 to 6 blocks ahead of the Elf where it faces when the song starts. Each wanders a loose path 1.5 to 5 blocks out and 0.5 to 4 up (`wispJoinRoamRadiusMin/Max`, `wispJoinRoamHeightMin/Max`) with slow drifts (`wispJoinDriftSpeed`, `wispJoinDriftSeconds`) and occasional short darts (`wispJoinDartReach`, `wispJoinDartChance`), never faster than the 90 degrees per second spin cap. They add a sparse harmony note in the song's scale and seed from their own position, at most half the song's volume (`wispHarmonyShare`), on the self-song voice. No wisp is spawned; with none near, nothing happens. `wispJoinMax` 0 switches it off. The song packet only reaches the client when the Elf song voice or flow is on.
- Wisps no longer show through leaves. Cause: wisps draw after the world with the depth test off (the leaves pass leaves no usable depth there), and the wisp line-of-sight rays treated leaves as clear, so a core, halo, tail or sparkle drew over any leaf in front of it. A depth-correct draw is not possible at that stage, so each ambient, job, song and awareness wisp and each alarm cue now tests a ray from the camera that counts leaves as blocking, cached and rate-limited (`wispLeafVeilCheckSeconds`, 0.2 s), and eases its drawn alpha to nothing while hidden (`wispLeafVeilSeconds`, 0.5 s). `wispLeafVeil` (default 1, on) turns it off with 0. Point lights are unaffected.
- Song wisps stay until the song ends. A wisp that has joined the Elf's song never expires, fades, is trimmed by the season count or over-target rule, or is culled by terrain or distance while the song plays; only the calm breaking or leaving the stance lets it go at once. After the song ends each lingers `wispJoinLingerMin` to `wispJoinLingerMax` (2 to 4 s), then goes back to its job with at least its normal fade-out. If the song-end packet never arrives the join times out after 300 s.
- Move song: a grown log now moves on distance alone. The tree's own reach (song scaling, unchanged) is the only limit; the connectivity rules are gone, so a branch held by an edge, a trunk log, a log in a floating tree or a lone log all move the same way, and the tree can end up split. A log buried in solid wood can still jump out to the surface. The sung log must still be a living trunk, the stance, both claims, a free dry spot the log may stand on and the song count of the tree still apply. Marking a log no longer scans for an open spot, so a mark never refuses for want of a spot. `ElfMoveSongMaxLogs` is removed (an old value in `rfmechanics.json` is ignored).
- Move song: placed logs (`log-placed-`, `logsection-placed-`, `lognarrow-placed-`) can be marked and moved, and their reach follows the season at the log: `ElfMoveSongPlacedReachSpring/Summer/Autumn/Winter` (64 / 24 / 12 / 4 blocks; a value below 1 uses 1). The season is the one song scaling reads (always the summer value when `EnableElfSeasonFeel` is off). These keys are separate from song scaling and are not capped by `ElfSongReachMax` or `ReachLimit`, and the reach is fixed when the log is marked. They move alone on distance and the spot checks (free, claim on both ends, stance): no tree is read, no reach cube is scanned, no song is spent, and the block keeps its exact kind. Take and growth songs still need a living trunk, and a placed log offers only the move song.
- Move song: a refused move now says why, as one line in the log's block info box (on the sung log and on the marked one): out of reach, something stands there, wood will not go into water, a claim on either end, the wood cannot rest there, the tree has moved enough, or the wood no longer lives. The line clears after `ElfMoveSongHintSeconds` (client key, default 8), at the next song, or when the mark ends. An unloaded chunk or leaving the stance shows nothing. The move song packet gains the reason as additive members 10 to 13.
- Wisps no longer zip or circle over nothing (second fix). Causes: the awareness wisp still flew at `awarenessSpeed` 6 onto a ring whose centre followed a running creature, and the turn cap limited only its bearing, not the ring's travel, so a fleeing animal dragged it round at speed; when its creature went out of range or despawned it kept circling the last point. Creature seekers traced their figure-8 over creatures hidden in cover or underground, the walking lantern swung round the Elf under the turn cap, and song wisps darted round an empty join site. Now seekers hover over their creature, and seekers, the lantern and song wisps drift at no more than 1.5 blocks a second (the lantern adds the Elf's own pace); a wisp whose creature is gone drifts off and fades.
- Awareness wisps only point out creatures you have not yet spotted. A creature counts as spotted once the Elf zoom outline has appeared on it this session. A spotted creature never calls a wisp or raises a cue again. If a wisp is hovering over a creature when you spot it, the wisp brightens and dips gently once (about 0.5 s; `awarenessAckSeconds`, `awarenessAckBrighten`, `awarenessAckDip`), with no chime and no loop, then drifts off.
- New awareness motion: the wisp drifts to the creature at up to 1.5 blocks a second (`awarenessSpeed`, now 1.5 and capped there), makes one short loop just above the top of the creature (`awarenessLoopSeconds` 1.2, `awarenessLoopSize` 1) only if the creature is in plain sight, then hovers 1.5-3 blocks above it (`awarenessHoverHeight` 2) with a gentle bob for 15-30 s (`awarenessHoverMin`, `awarenessHoverMax`), following at the same capped speed so a fleeing animal leaves it behind. It then drifts away and fades over `awarenessFade` (2 s). A creature that outruns the approach for 20 s is dropped. `awarenessOrbit` and `awarenessFlightMax` are gone.
- The awareness chime plays once, when the wisp starts its loop over an unspotted creature. That creature then stays silent for its whole hover, whichever wisp comes to it, and a spotted creature never chimes again this session.
- The chime is quieter and more varied: `chimeVolume` is 0.18 (was 0.35; the season volumes are unchanged). `chimeSound` is replaced by a `chimeSounds` pool, and each chime takes one clip from it, never the same one twice in a row: the existing `game:sounds/tutorialstepsuccess.ogg` plus the quartz, diamond and emerald clear notes from Ore-Song. A phrase now has 1-4 notes (`chimeNotesMin` 1) and can open up to one scale step either side of the season note. `.rfwispchime use` replaces the whole pool for the session, and `.rfwispchime volume` still applies.
- The walking lantern only comes at full patience (the patience ramp at 1, or `.rfwispforce patience 1`); below it no lantern starts and a live one fades out. It now sits 30-50 degrees to one side of the walking direction, 2-2.5 blocks up (`wispLanternHeightMin` now 2), and within 6 blocks it slides aside, at no more than 60 degrees a second, whenever it would come within 20 degrees of where you look. A camera turned faster than that can briefly catch it.
- `wispSeekerFigureSeconds` and `wispSeekerFigureLobe` are removed from elfwisps.json; `wispSeekerFigureHeight` now sets the seeker's hover height. The synced server key `ElfWispCircleSeconds` is still accepted and sent, but nothing uses it. The wisp verifiers check the spotted gate, the loop staying above the creature, the hover window, the per-creature quiet, the chime pool's no-repeat, the lantern's patience gate and the eye-line cone.
- Storm-foreboding wisps now wander slowly and wide instead of jittering fast. The storm drift is 0.5 to 1.2 blocks wide (`stormJitterAmplitudeMin` 0.5, `stormJitterAmplitudeSpan` 0.7, was 0.15 and 0.45) at 0.06 to 0.12 Hz per axis (`stormJitterHz` 0.06, `stormJitterHzSpan` 0.06, was 1.5 and 2.5), so a sway takes 8 to 16 s and no axis moves faster than about 0.9 blocks a second. The vertical sway is half the horizontal. The storm alpha flicker is unchanged. Client only.
- An awareness wisp now breathes while it loops and hovers over a creature you have not spotted: its drawn size swells and shrinks by `awarenessPulseAmount` (0.12, range 0 to 0.3) at `awarenessPulseHz` (0.6, range 0.1 to 2, about 1.7 s a breath). The pulse eases in and out over about 0.3 s, starts with the loop, and is gone by the time the wisp leaves, whether you spot the creature or the hover runs out. Only the size changes, not the light or brightness. Client only.

## 1.9.0-dev.7 - 2026-12-02

Built on 1.9.0-dev.6. The Elf wisp chime is now a quiet phrase instead of a bell.

- Elf wisps sing only when they answer awareness: the ambient approach chime is gone (`chimeApproach` and `chimeAwarenessSemitones` are removed from elfwisps.json). When a wisp flies to an animal or player, it plays a soft phrase of 2-4 notes on the tree song's scale, using a tree song voice (alto flute by default), a little quieter with each note; the season sets the register, higher in spring and lower and quieter in winter. New look keys: `chimeSound` (any sound asset path; one that does not resolve falls back to the default and is named in the `.rfwispreload` reply), `chimeNotes` (2-4), `chimeNoteGap` (0.1-1 s); `chimeVolume` now defaults to 0.35 and `chimeCooldown` to 4 s.
- Debug command `.rfwispchime` (same gate as the other `.rfwisp*` commands) lists the `chimeCandidates` sounds in elfwisps.json and plays the phrase with any of them 4 blocks ahead: `list`, `<n|path> [volume]`, `use <n|path>`, `volume <0..1>`, `clear`.

## 1.9.0-dev.6 - 2026-12-02

Built on 1.9.0-dev.5. The Elf pass: the server decides every Elf watch value, the Elf's ambient wisps are redesigned, and the Elf hears soft chimes.

- Elf watch values come from the server: on join the server sends its Watchfulness, patience, moon, foresight, season-feel, cardinal hide-radius and ambient wisp values, plus the new wisp keys below, and the client uses them instead of its own `rfmechanics.json`. Until they arrive the client uses the built-in defaults. Singleplayer takes the same path. A changed server file reaches players when they next join. Purely visual keys (the patience sign, the cardinal bar, `WatchfulnessDiagnostics`) stay with each client. New `ElfWatchDebugCommands` (default `false`): unless the server turns it on, `.rfwatchtest`, `.rfwatchpreview`, `.rfwatchglimpse` and every `.rfwisp*` command refuse with one short message. New wisp count and light keys (`ElfWispBaseCount`, `ElfWispSeasonCount*`, `ElfWispPatienceCountMax`, `ElfWispMoonCountMax`, `ElfWispDayCountFactor`, `ElfWispMaxCount`, `ElfWispLightCount`, `ElfWispLightChance*`, `ElfWispLightRadiusMin*`/`Max*`, `ElfWispFollowLag`, `ElfWispCircleSeconds`) tune the wisps described below. `WatchfulnessGlimpseLife` (1.05 s) is replaced by `ElfGlimpseBaseLife` (2.5 s), so glimpses last longer; an old file's value is dropped.
- Elf wisps redesigned: each wisp is now a soft glowing core inside a round halo, with a flame tail that trails its movement and grows longer when it moves faster, and a few rising sparkles (none when particles are off). Colours follow the season: pale green in spring, white and blue in summer, violet in autumn, and a dim grey in winter. A full moon whitens the core and makes the wisp up to 1.4 times bigger. Wisps are faint in daylight and full strength at dusk, at night and under leaves. With season feel off they use the summer colours. New client key `EnableElfWispRedesign` (default `true`) changes only the look; `false` draws the 1.9.0-dev.5 wisps.
- Elf wisps can shine: at birth an ambient wisp may become a small light in its halo colour (spring 70%, 3-5 blocks; summer 50%, 2-4; autumn 25%, 1-3; winter never). Only the nearest `ElfWispLightCount` shining wisps (default 3) light the world, only at dusk, at night and under leaves, and the light fades in and out with the wisp. The redesigned look only. `elfwisps.json` gains light presets `soft`, `strong` and `off`, chosen with `.rfwisppreset`. New debug commands: `.rfwisplight <n>` forces lights on the nearest n wisps, `.rfwisplighttest` places a red test light ahead for 10 seconds, and `.rfwispstats` shows lights in use.
- Elf wisps live and move: with the redesigned look, the number of ambient wisps follows the season, the Elf's patience, the moon and the time of day (at most 13), and wisps over that number fade out instead of vanishing. Wisps gather near leaves and living trunks; how far they roam from them shrinks from spring to winter, and in autumn and winter they keep closer to trunks. Wisps fly in soft curves, and the flame tail follows their real movement. A wisp caught inside terrain fades out over 0.3 seconds. When the Elf stands still for a few seconds, wisps drift closer and stop short of the camera; when the Elf sprints, they scatter. Rain makes wisps droop, slow, dim and drip sparkles downward without changing their colour; storms still flicker and jitter them. `elfwisps.json` gains the curve, fade, drift, scatter, rain and roam keys, and `.rfwispstats` shows the wisp target and known anchors. `.rfwispspawn` still adds wisps beyond the target.
- Elf wisps answer awareness: with the redesigned look, when a creature catches the Elf's awareness the nearest ambient wisp (within `awarenessReach`, default 16 blocks) flies to it; if none is near, a new wisp comes in from the edge of the view on the creature's side. It steers to the middle of the creature's body, trailing it by `ElfWispFollowLag` (0.15 s), circles it once over `ElfWispCircleSeconds` (2 s) and then fades out. This works in every season; winter only makes it fainter. If ambient wisps are off, the awareness wisp stays where it appeared, as before. The zoom glimpse becomes a wavy outline of the creature in the wisp's season colour, with no faces or textures. The outline has its own shader (`rfwispoutline`), and the 1.9.0-dev.5 band glimpse shader (`rfwatchglimpse`) is unchanged; if a graphics driver rejects the outline shader, the zoom glimpse falls back to the dev.5 bands and the client log says so once per load, and a failing band shader no longer takes the outline with it. New `elfwisps.json` keys: `awarenessReach`, `awarenessSpeed`, `awarenessOrbit`, `awarenessFlightMax`, `awarenessFade`, `outlineWidth`, `outlineRim`, `outlineWaveAmplitude`, `outlineWaveSpeed`, `outlineWaveFrequency`, `outlineAlpha`. The client log says once which outline method this computer uses (`Elf glimpse outline: stencil` or `rim`). Without the redesign the awareness wisp and glimpse are as in 1.9.0-dev.5.
- Elf wisps chime: with the redesigned look, the first time an ambient wisp comes within 14 blocks of the Elf it plays one glassy chime from where the wisp is, on the tree song's scale and reusing a sound the mod already ships (the ore song's clear quartz note, pitched to the note). Spring is high and bright, summer in the middle, autumn lower and winter low, thin and quieter. A wisp that flies to a creature plays its own fixed note as it sets off. At most one chime plays per 1.5 seconds across all wisps. Only the Elf hears them, and nothing is sent to the server. New client key `ElfWispChimes` (default `true`) turns them off. New `elfwisps.json` keys: `chimeVolume`, `chimeVolumeSpring`/`Summer`/`Autumn`/`Winter`, `chimeSpringSemitones`/`SummerSemitones`/`AutumnSemitones`/`WinterSemitones`, `chimeAwarenessSemitones`, `chimeRange`, `chimeApproach` and `chimeCooldown`.
- Elf: a subtle sign of coming rain. Up to 24 game hours before rain or snow reaches the Elf, the Watchfulness shows a faint sign of it, growing from nothing at the edge of that lead to a gentle sign just before the rain arrives; storms are not foretold. It uses the redesigned look only. New server keys `ElfWispRainForesight` (default `true`) and `ElfWispRainForesightHours` (default 24, 0 to 72; 0 turns it off), sent to players on join. New `elfwisps.json` keys: `wispForetellSeconds` (120), `wispForetellSamples` (12), `wispForetellMoveBlocks` (64), `wispForetellMaxStrength` (0.6) and `wispDripDroop` (0.75).
- Elf text: the handbook now says an Elf eats meat and fish only when fresh and cooked, and that preserved or spoiled food makes an Elf sick. The README has one list of every Elf config key with its default, marking the server keys that are sent to players on join and the client-only keys, and its debug-command lines now say they need `ElfWatchDebugCommands`.

## 1.9.0-dev.5 - 2026-12-02

Built on 1.9.0-dev.4. The Elf pass, stage T: tools for tuning how the wisps look. No change to the look or gameplay: with the shipped file every wisp, cue and glimpse draws as in 1.9.0-dev.4. No new `rfmechanics.json` keys.

- Wisp look file: every visual number of the creature cues, ambient wisps and glimpses (season tints, the off and rain tints, glimpse colour, sizes, alphas, fades, drift, bob, storm flicker and the shader shapes) is now in `assets/rfmechanics/config/elfwisps.json`, with a `default` preset and a `bright` preset. A missing file, key or a bad value logs one warning and uses the built-in defaults. Client only.

- Test commands, client only and not gated yet: `.rfwispreload` re-reads `elfwisps.json` (a folder mod shows file edits; a ZIP mod reloads its packed copy), `.rfwisppreset <name>` switches preset, `.rfwispspawn [n]` puts 1 to 64 ambient wisps 6 to 12 blocks ahead in the stance, `.rfwispstats` shows wisp counts and frame timings, and `.rfwispforce season|moon|patience|clear` overrides those inputs until you leave the world.

## 1.9.0-dev.4 - 2026-12-02

Built on 1.9.0-dev.3 (22b51cb). The Elf pass, stage 4: patience keeps building while you walk, songs feel less abrupt and refuse when they cannot work, living logs, song reach and daily counts that follow the tree and the season, and a tap of R that turns a living log. Needs Race Framework 1.5.0-dev.1. Every number is a config key with its default in `RFMechanicsConfig`.

- Patience while walking: walking, sneaking and jumping in the Watchfulness stance no longer start patience over; sprinting does. Sitting on the floor in the stance fills patience in about 30 seconds. Client only. `EnableElfPatienceWhileMoving` (true; false restores reset on any move or jump), `ElfPatienceSittingSeconds` (30; clamped 5 to `ElfPatienceSeconds`).

- Song feel: the mark song takes 2 seconds and the move song 5 (server). After a song ends with right-click still held, nothing is placed or used until you let go and press again, after a short delay, so a fresh log is not set straight back down (client). Crops, saplings and other blocks that are not full cubes show flecks only, with no glow box. `ElfMoveSongMarkSongSeconds` (2), `ElfMoveSongMoveSongSeconds` (5), `EnableElfSongPlaceGuard` (true), `ElfSongPlaceGuardSeconds` (0.5; clamped 0 to 3).

- Tap R to turn a log: outside the stance, with an empty hand, a tap of `rfraceability` at a living log in reach turns it one step, the way a wrench would. Holding R still zooms, but the zoom now waits a little longer to start and eases in more slowly. The server checks land claims and that the log is living. `EnableElfLogRotate` (true, server), `ElfZoomEngageDelayMs` (client; default 120 becomes 250), `ElfZoomInTransitionMs` (client, 700). An existing `rfmechanics.json` keeps `ElfZoomEngageDelayMs` at 120 until you edit it to 250.

- Futile song sign: a song that cannot have any effect is refused as it starts, with a low note and a few grey flecks, and does not run the full song. `EnableElfFutileSongSign` (true, server).

- Living logs: a log of the same wood that an Elf places against a living tree, inside its canopy, becomes a living log of that tree: it can be sung, moved and turned. Logs of a log house, or of a tree built only from placed blocks, stay dead. `EnableElfLivingLogs` (true, server).

- Song scaling: how far the move song reaches, and how many logs an Elf can take or move from one tree per day, now grow with the tree's size and the season: high in spring, low in winter. The daily count replaces the per-tree cooldown and the grove budget while scaling is on; scars and regrowth stay. All server. `EnableElfSongScaling` (true), `ElfSongScaleRefLogs` (60), `ElfSongScaleCapLogs` (600), `ElfSongReachBase` (1.5), `ElfSongReachMax` (6), `ElfSongLogsPerDayBase` (4), `ElfSongLogsPerDayMax` (16), `ElfSongScaleSpring` (1.5), `ElfSongScaleSummer` (1.0), `ElfSongScaleAutumn` (0.75), `ElfSongScaleWinter` (0.5), `ElfSongBudgetWindowHours` (24).

Host config: a live `rfmechanics.json` needs these keys, each at its default unless you want otherwise: `EnableElfPatienceWhileMoving`, `ElfPatienceSittingSeconds`, `ElfMoveSongMarkSongSeconds`, `ElfMoveSongMoveSongSeconds`, `EnableElfSongPlaceGuard`, `ElfSongPlaceGuardSeconds`, `EnableElfLogRotate`, `ElfZoomEngageDelayMs` (250), `ElfZoomInTransitionMs`, `EnableElfFutileSongSign`, `EnableElfLivingLogs`, `EnableElfSongScaling`, `ElfSongScaleRefLogs`, `ElfSongScaleCapLogs`, `ElfSongReachBase`, `ElfSongReachMax`, `ElfSongLogsPerDayBase`, `ElfSongLogsPerDayMax`, `ElfSongScaleSpring`, `ElfSongScaleSummer`, `ElfSongScaleAutumn`, `ElfSongScaleWinter`, `ElfSongBudgetWindowHours`.

## 1.9.0-dev.3 - 2026-12-01

Built on 1.9.0-dev.2 (b9fd41d). The Elf pass, stage 3: the song moves into the Watchfulness stance with an empty hand, gains a move song and a growth song, and shows where it has sung; Watchfulness gains ambient wisps and a patience sign; Elves aim bows steadily and sit calmly among creatures. Needs Race Framework 1.5.0-dev.1. Every number is a config key with its default in `RFMechanicsConfig`.

- Stance song: the tree song works only while the Elf holds the Watchfulness stance (Ctrl+H) with an empty hand; outside the stance right-click is ordinary. In the stance, sneak and hold on a living trunk harvests: the tree gives a fresh log, as before. A standing hold (no sneak) is the move song. `ElfSongStanceOnly` (true); false restores out-of-stance singing with the same empty-hand controls.

- No chop sounds: the song no longer plays any axe or chop sound; the voice and the song flow carry it.

- Sing-back removed: singing a log back onto a tree is gone, and the growth song replaces it. Outside the stance, placing leaves or logs against a trunk is ordinary placement, with no sneak rule.

- Sung-spot sign: when a song finishes, a short burst of pale flecks and a glow that fades over about 2 seconds show on the sung face, to Elves within `ElfSongHearRange` (16). In the stance, a block still regrowing after a harvest shimmers faintly within `ElfSongSignShimmerRadius` (12; 0 is off; clamped 0..16; at most 12 faces shown). `EnableElfSongSign` (true).

- Move song: the first standing hold marks a living log and shows it as a hologram. A second hold aimed at a free spot within one block (Chebyshev) of the mark moves the log there, whole, with no wood lost. The move is refused if any log that was joined to the tree's base before is not joined after, or if the tree is bigger than the search cap. The server checks land claims at both positions. The mark ends after `ElfMoveSongMarkSeconds` (60), on leaving the stance, when the marked block changes, and on disconnect or death. `EnableElfMoveSong` (true), `ElfMoveSongMarkSeconds` (60), `ElfMoveSongMaxLogs` (4096).

- Growth song: a standing hold in the stance on a growing crop or a sapling sings it forward. A crop gains one growth stage through its farmland; a sapling loses `ElfGrowthSongSaplingHours` (24) game hours of its remaining growth time. Ripe crops, cold or dry crops and dormant saplings refuse. Each block answers one song per `ElfGrowthSongCooldownDays` (1) game days, kept across save and reload. `EnableElfGrowthSong` (true), `ElfGrowthSongSaplingHours` (24), `ElfGrowthSongCooldownDays` (1).

- Ambient wisps: in the stance, small wisps drift in the open air 6 to 24 blocks around the Elf with no creature needed. They carry the season colour, moon, tree drift, foresight and patience signs. Creature glimpses are unchanged. This is client only. `EnableElfAmbientWisps` (true), `ElfAmbientWispIntervalMin` (3), `ElfAmbientWispIntervalMax` (6), `ElfAmbientWispMax` (4), `ElfAmbientWispMinRange` (6), `ElfAmbientWispMaxRange` (24).

- Patience sign: as patience builds over `ElfPatienceSeconds`, the screen edges slowly soften and darken, with no text and no sudden step; one quiet exhale plays when patience is full. On a reset the sign fades out over about a second. This is client only and needs `EnableElfPatience`. `EnableElfPatienceSign` (true), `ElfPatienceSignMaxAlpha` (0.35), `ElfPatienceSignFadeSeconds` (1.0), `ElfPatienceExhaleVolume` (0.3).

- Elf bow aim: Combat Overhaul bows draw steadier for an Elf: fresh-draw drift and twitch are a fraction of a Human's, and the tire step comes later and is gentler. Crossbows are untouched, and nothing changes without Combat Overhaul. The server sends these values to the client. `EnableElfBowAim` (true), `ElfBowAimSway` (0.1), `ElfBowTireDelayMult` (3.0), `ElfBowTiredSway` (1.0).

- Calm while sitting: creatures notice an Elf sitting on the floor (the vanilla sit key, not a mount or seat) only within `ElfCalmSittingRange` (1.0) blocks. `ElfCalmIgnoredBy` lists entity-code wildcards (domain:path; no domain means game) for creatures that ignore every Elf calm, the shared calm included; the provisional default holds vanilla lore creatures (drifters, bowtorn, shivers, bells, locusts, eidolons, erels) plus golems and dragons from the test rig's mods. `EnableElfCalmSitting` (true), `ElfCalmSittingRange` (1.0), `ElfCalmIgnoredBy` (the list).

Host config: a live `rfmechanics.json` needs these keys, each at its default unless you want otherwise: `ElfSongStanceOnly`, `EnableElfSongSign`, `ElfSongSignShimmerRadius`, `EnableElfMoveSong`, `ElfMoveSongMarkSeconds`, `ElfMoveSongMaxLogs`, `EnableElfGrowthSong`, `ElfGrowthSongSaplingHours`, `ElfGrowthSongCooldownDays`, `EnableElfAmbientWisps`, `ElfAmbientWispIntervalMin`, `ElfAmbientWispIntervalMax`, `ElfAmbientWispMax`, `ElfAmbientWispMinRange`, `ElfAmbientWispMaxRange`, `EnableElfPatienceSign`, `ElfPatienceSignMaxAlpha`, `ElfPatienceSignFadeSeconds`, `ElfPatienceExhaleVolume`, `EnableElfBowAim`, `ElfBowAimSway`, `ElfBowTireDelayMult`, `ElfBowTiredSway`, `EnableElfCalmSitting`, `ElfCalmSittingRange`, `ElfCalmIgnoredBy`.

## 1.9.0-dev.2 - 2026-12-01

Built on 1.9.0-dev.1 (965b646). The Elf pass, stage 2: a lullaby in the singer's own voice, a visible song flow, patience, the moon and foresight in Watchfulness, and a zoom fix for Combat Overhaul bows. Needs Race Framework 1.5.0-dev.1. Every number is a config key with its default in `RFMechanicsConfig`.

- A1 Song voice: the looping flute becomes a lullaby of short notes, one about every `ElfSongNoteSeconds` (0.8), sung in the singer's own seraph voice (`ElfSongUsePlayerVoice`, true; off, or a voice the game cannot find, falls back to the alto flute). Every listener hears the same line. Season pitch and the choir work as before, and a note fades out when the song stops. The `ElfSongVolume` default drops from 0.35 to 0.25; a config that already stores 0.35 keeps it.

- B1 Patience: an Elf who holds the Watchfulness stance without moving for `ElfPatienceSeconds` (120) sees further and longer: the glimpse range grows toward `ElfPatienceMaxRadius` (64), with up to `ElfPatienceMaxGlimpses` (4) glimpses that last `ElfPatienceGlimpseLifeMult` (2.0) times longer. Moving, jumping, taking damage or leaving the stance starts the wait again. The base glimpse cap and life are now keys: `WatchfulnessGlimpseCap` (2) and `WatchfulnessGlimpseLife` (1.05). `EnableElfPatience` (true).

- B3 Moon: Watchfulness wisps follow the moon. `EnableElfMoon` (true), `ElfMoonFullBrightness` (1.6), `ElfMoonFullGlimpseLife` (1.5).

- B2 Foresight: Watchfulness wisps respond to the weather to come. This is client only. `EnableElfForesight` (true), `ElfForesightRainHours` (12), `ElfForesightStormDays` (2).

- B4 Zoom aim: an Elf's zoom now also narrows the Combat Overhaul field of view, so the aim follows the zoomed view. `EnableElfZoomAimFix` (true).

- B6 Song flow: during the tree song, particles flow between the log and the singer's hands, growing denser over the hold. Players in range see the flow. It uses the existing `rfmechanics:elf-song-v1` message, and a server with the voice off still sends the flow. `EnableElfSongFlow` (true).

Config:

- Added: `ElfSongUsePlayerVoice`, `ElfSongNoteSeconds`, `EnableElfSongFlow`, `EnableElfPatience`, `ElfPatienceSeconds`, `ElfPatienceMaxRadius`, `ElfPatienceMaxGlimpses`, `ElfPatienceGlimpseLifeMult`, `WatchfulnessGlimpseCap`, `WatchfulnessGlimpseLife`, `EnableElfMoon`, `ElfMoonFullBrightness`, `ElfMoonFullGlimpseLife`, `EnableElfForesight`, `ElfForesightRainHours`, `ElfForesightStormDays`, `EnableElfZoomAimFix`.
- Changed default: `ElfSongVolume` 0.35 to 0.25.

## 1.9.0-dev.1 - 2026-12-01

Built on 1.8.1 (27ddfe1). The Elf pass, stage 1: tree song, animal calm, a song voice, leaf rustle and quiet steps, with the cardinal-sense bar replaced by drifting wisps. Needs Race Framework 1.5.0-dev.1. Every number is a config key with its default in `RFMechanicsConfig`.

- A3 Elf start levels: `RaceStartLevels` gains Elf Foraging 5, Ranged 5 and Arcana 1.

- A4 Dead yield keys: `ElfHarvestYieldPoor` and `ElfHarvestYieldFull` are removed; nothing read them. The step-height keys stay because the config migration reads them.

- B1 Animal calm: animals notice an Elf at 40% of the usual range until the Elf wounds a creature; the calm then breaks for `ElfCalmBreakSeconds` (300) from the last wound. The record survives a relog and death (a server restart forgets it); a dead Elf carries no break while dead and gets it back on respawn while the window is open. Calm also lends companions within `ElfCalmShareRadius` (8) `ElfCalmShareValue` (-0.6). Creatures are animals; untagged modded fauna and fish do not count. `EnableElfCalm` (true).

- B2 Tree song: hold right-click without sneaking on a living trunk for `ElfSongSeconds` (10, times a season factor). With branchy leaves in hand the tree gives a log; with a log in hand the Elf grows one onto the tree, and the grown log is living (climbable, takeable). Growing spends no scar or budget. An axe is no longer needed or damaged. A song ends cleanly if the singer dies, logs off, lets go or the trunk is felled, and a grown log only spends the log if it is placed. `EnableElfTreeSong` (true).

- B2 Behaviour change: sneak and right-click is now how leaves and logs are placed against a living trunk; the plain hold belongs to the song.

- B3 Song voice: while an Elf holds the tree song, a soft looping voice (the alto flute) plays at the Elf, heard within `ElfSongHearRange` (16) by players in range when the song starts, with pitch following the season (`ElfSong*Semitones`). A second Elf singing within `ElfSongChoirRange` (8) sings `ElfSongHarmonySemitones` (7) higher, and both hold for `ElfSongChoirHoldFactor` (0.75) of the time. A server with `EnableElfSongVoice` off still counts singers for the choir but sends no voice packets. One new channel, `rfmechanics:elf-song-v1`.

- B4 Cardinal sense: the bar is removed. Some wisps (every third) drift along the direction of the configured point at 1.2 blocks a second (`EnableElfCardinalSense`, `ElfSenseTargetX`, `ElfSenseTargetZ`). The target reaches clients at join, so a host edit needs a restart and a rejoin.

- B5 Wisp tint: the Watchfulness wisp tint follows the season (`EnableElfSeasonFeel`, true; off uses the summer tint).

- B6 Leaf rustle: moving through branchy leaves gives a soft rustle and a few leaf flecks, heard within 16 blocks, at most once per `ElfLeafRustleSeconds` (0.6). `EnableElfLeafRustle` (true). One new channel, `rfmechanics:elf-rustle-v1`.

- B7 Quiet steps: an Elf's steps on logs and leaves are quiet to others, and the water splash under such a step is muted too. `EnableElfTreeSilentSteps` (true).

- B8 Text: the Elf handbook page and overview line are rewritten for the new mechanics in plain words, and the README Elf section lists the new keys.

Config:

- Added: `EnableElfCalm`, `ElfCalmBreakSeconds`, `ElfCalmShareRadius`, `ElfCalmShareValue`, `ElfSongSpringFactor`, `ElfSongSummerFactor`, `ElfSongAutumnFactor`, `ElfSongWinterFactor`, `EnableElfSongVoice`, `ElfSongHearRange`, `ElfSongVolume`, `ElfSongSpringSemitones`, `ElfSongSummerSemitones`, `ElfSongAutumnSemitones`, `ElfSongWinterSemitones`, `ElfSongChoirRange`, `ElfSongHarmonySemitones`, `ElfSongChoirHoldFactor`, `EnableElfSeasonFeel`, `EnableElfLeafRustle`, `ElfLeafRustleSeconds`, `EnableElfTreeSilentSteps`.
- Renamed: `EnableElfWoodHarvest` to `EnableElfTreeSong`; `ElfWoodHarvestSeconds` (3.0) to `ElfSongSeconds` (10, a different meaning, so the old value is not carried).
- Removed: `ElfWoodHarvestDurability`, `ElfHarvestYieldPoor`, `ElfHarvestYieldFull`.
- No longer read: `CardinalSenseBarWidth`, `CardinalSenseTopOffset`, `CardinalSenseAlpha`.

## 1.8.1 - 2026-11-30

Built on 1.8.0 (66bc918). One Stonebrace request and the race handbook rewritten; no other code changes. Needs Race Framework 1.4 like 1.8.0.

- Stonebrace Sure-Foot: a braced Dwarf will not walk off a drop of `DwarfSureFootMinDrop` (2, read as 1 to 8) blocks or more, jumping still works; `EnableDwarfSureFoot` (true). No crouch is set. Both keys are read from the player's own client `rfmechanics.json`, not the server's; a server turns the feature off by disabling Stonebrace.

- The race handbook page is now an overview page, "The Races", with one page per race, Halfling and Gnome included. The race pages sit under their own "Races" tab, so the Guide tab lists only "The Races". Every page is written in plain words: keys show as the player's current bindings, and numbers, percentages and config names are gone. The Dwarf page covers the whole Dwarf pass.

## 1.8.0 - 2026-11-29

The Dwarf pass: Ore-Song, cave-in creak, stone-sense, trail, forge-hands, forge heat, calm the stone, heavy and planted
feet, start levels and sun thirst. It needs Race Framework 1.4. Every number is a config key with its default in
`RFMechanicsConfig`. This release has had limited in-game testing; please report problems on the ModDB page.

- `.oresongtest` is now off unless the server's `EnableOreSongTestCommand` is true. The server sends the setting to each client at join, like the creak keys. Off, the command answers one line and plays nothing. `.oresongtest reload` no longer reads the key.

- C1 Quern creak: the cave-in creak is one held quern loop at the most unstable block overhead, silent at `DwarfCreakMinInstability` (0.5) and rising to `DwarfCreakMaxVolume` (0.9) at instability 1, fading in and out over `DwarfCreakFadeMs` (300) at `DwarfCreakPitch` (0.85); it stops when the Dwarf moves. The repeat timers and the high threshold are gone: `DwarfCreakHighInstability`, `DwarfCreakRepeatSeconds`, `DwarfCreakHighRepeatSeconds`, `DwarfCreakVolume` and `DwarfCreakHighVolume` are kept only for configuration round-tripping.

- C2 Creak scan 3 by 3: the creak scan covers the columns within `DwarfCreakScanRadius` (1, so 3 by 3; 0 to 3) of the Dwarf, each up to `DwarfCreakScanHeight` (4) blocks, and the loop plays at the highest-instability block found, ties to the centre column.

- S1 North fog removed: the F4 cool north fog and its `DwarfNorthFogFaces`, `DwarfNorthFogColor`, `DwarfNorthFogCount`, `DwarfNorthFogSize` and `DwarfNorthFogGlow` keys are gone; the warm fog trail stays, and `DwarfStoneSenseReach` is now unused.

- O1 Rotation reset: knocking at a wall more than `OreSongRotationResetBlocks` (4) blocks from the last answered wall, or in another dimension, starts the rotation over.

- O2 Score: Ore-Song voices rank by material weight and a gentler distance penalty; new server keys `OreSongMaterialWeights` (default `{ "quartz": 0 }`, a missing material weighs 1) and `OreSongBandPenalty` (default 0.25, was 0.45), so plain quartz no longer sings.

- O3 One note per ore: each voice plays at one fixed pitch from `OreSongMaterialSemitones` (snapped to a five-note scale; unknown ores at 0) instead of a random detune, and a phrase plays its voices from low to high.

- O4 One voice at a time: voices start `OreSongVoiceSpacingMs` (3500) apart and the previous one fades over `OreSongVoiceFadeMs` (500); the listen time follows the voice count, capped by `OreSongListenMaxMs` (30000); `OreSongListenMs` is dead; captions and `OreSongCaptions` are removed.

- O5 Stone hum: a quiet stone loop plays under the phrase at `OreSongBedVolume` (0.16) and `OreSongBedSemitones` (0).

- O6 End cue: a knock closes the phrase, at `OreSongEndOpenSemitones` (7) when more remains to hear and `OreSongEndClosedSemitones` (-12) when nothing does.

- O7 Choir gather: a knock with another Dwarf free to join within `OreSongChoirRange` opens a choir that waits up to `OreSongGatherSeconds` (6, clamped 0 to 30) for the others to knock; it answers when everyone in range has joined or the wait ends, every member in the same tick, each with their own wall and two or more members hearing `OreSongChoirVoices` voices. A knock with nobody free to join answers alone as before. Server keys; notes in docs/dwarf-pass3/o7-o8-choir.md.

- O8 Choir harmony: choir members hear up to `OreSongChoirMaxPartners` (3, server) nearest partners' phrases a fifth up, `OreSongChoirHarmonySemitones` (7) and not snapped, at `OreSongChoirPartnerVolume` (0.5) of the near voice volume, with no chorus layer and fading with the phrase. Only sound data crosses the network (voice, grade, note and start time). `EnableOreSongChoirHarmony` (true) is read by server and client; both must run this build.

- O9 Tuning command: the client chat command `.oresongtest` (no keybind) tunes the notes by ear. `.oresongtest <code> [semitones]` plays one voice, `phrase [closed] <code> ...` plays a test phrase with the hum and the end cue, `end open|closed` plays the end cue alone, `list` prints the codes with their notes, and `reload` re-reads the client keys from ModConfig/rfmechanics.json. It plays at the player, sends nothing to the server, and stays idle during a real knock. Client key `EnableOreSongTestCommand` (true); notes in docs/dwarf-pass3/o9-test-command.md.

- H1 Forge heat: with warmweathereffects loaded, a Dwarf alone in their block takes half the heat from forges, bloomeries, pit kilns, coal piles and lava; firepits, fire, embers, torches, lamps, sun and climate are unchanged. Server keys `EnableDwarfForgeHeat` (true), `DwarfForgeHeatFactor` (0.5, clamped 0 to 1), `DwarfForgeHeatSources` (["BlockEntityForge","BlockEntityBloomery","BlockEntityPitKiln","BlockEntityCoalPile","BlockLava"]).

- Ore-Song geology equivalents: a modded ore whose nugget smelts to the same output as a vanilla ore sings that ore's voice (AdvancedGeology, Geology Additions; names only, no dependency). Copper: chalcopyrite, chalcocite, bornite, azurite, tetrahedrite; iron: siderite, pyrite, bogiron; cassiterite: stannite, franckeite, teallite; sphalerite: smithsonite, hemimorphite; galena: cerussite, vanadinite, wulfenite; native silver: acanthite, freibergite; bismuthinite: nativebismuth. Nickel, platinum, electrum, gems and other minerals keep the unknown voice. Server key `OreSongModdedEquivalents` (true); off restores the unknown voice for all of them.

- F1 Race change: after `.charsel` the new race takes effect at once on both sides (stance, creak, client race features, B1 start levels) instead of after a relog; start levels stay raise-only. Key `EnableRaceChangeRefresh`.

- F2 Creak sync and stand-still rule: the server sends the creak settings to each player at join (not on config reload, no hook exists; a client on an older server keeps its own values), and a Dwarf creaks only after standing still `DwarfCreakStillSeconds` (2) or while in the Stonebrace stance, which counts as still.

- F3 Stone-sense in the stance: a Dwarf underground now gets stone-sense while holding the Stonebrace stance and for `DwarfStoneSenseLingerSeconds` (8) after, instead of during the Ore-Song settle; the client learns the stance from the existing Stonebrace status packet (new accessor, no new packet or keybind). The gold last-open-sky glitter is removed (a trail replaces it); `DwarfStoneSenseSeconds`, `DwarfStoneSenseSilverColor`, `DwarfStoneSenseGoldColor` and `DwarfStoneSenseGlow` are gone. `EnableDwarfStoneSense` and `DwarfStoneSenseReach` stay; `DwarfStoneSenseRefreshSeconds` (2) sets the respawn. Client only.

- F4 North as cool fog: true north shows as slow, faint cool-white fog on up to `DwarfNorthFogFaces` (3) solid faces within `DwarfStoneSenseReach`, no sparkle; tune with `DwarfNorthFogColor` (0xFFD8E6F0), `DwarfNorthFogCount` (2), `DwarfNorthFogSize` (0.35) and `DwarfNorthFogGlow` (60). Client only.

- F5 Trail: a Dwarf trail replaces the gold "last open sky" glitter. A point is recorded every `DwarfTrailSpacing` (4) blocks below the rain map height, starting at the last open-sky position; a loop back to an older point cuts the shortcut, the list is thinned at `DwarfTrailMaxPoints` (512) and cleared under open sky. It is saved per server, world and player under `ModData/rfmechanics/trails` on leaving the world and every `DwarfTrailSaveSeconds` (60), and discarded on join when the player is farther than `DwarfTrailJoinDiscardDistance` (16) from its newest point. While stone-sense is active the next `DwarfTrailShowPoints` (6) points toward the exit show as warm floor fog. Client only; keys `EnableDwarfTrail`, `DwarfTrailSpacing`, `DwarfTrailLoopRadius` (3), `DwarfTrailMaxPoints`, `DwarfTrailShowPoints`, `DwarfTrailJoinDiscardDistance`, `DwarfTrailSaveSeconds`, `DwarfTrailFogColor` (0xFFF0DCC0), `DwarfTrailFogCount` (2), `DwarfTrailFogSize` (0.35) and `DwarfTrailFogGlow` (60).

- F6 Tick-loop join guards: the Dwarf Stonebrace (`DwarfStonebraceModSystem.cs`) and Orc hunt (`OrcHuntModSystem.cs`) server ticks now skip a player whose entity is not initialised yet, as the other join guards do; the audit note `docs/dwarf-pass2-fix-2026-11-29/f6-tick-audit.md` lists every other `AllOnlinePlayers` loop and why it needs nothing, and which commits a 1.7.1 hotfix would take.

- A2 Ore yield: `OreCeiling` now defaults to 0, so depth gives no extra ore. Mining speed by depth is unchanged.

- B1 Almanac start rank: with almanactcm loaded, a player's Almanac domain is raised to the start level for their race, never lowered; Dwarf starts at MET 5 and MIN 5 (`EnableRaceStartLevels`, `RaceStartLevels` rows of Race, Domain, Level).

- B2 Forge-hands: a Dwarf keeps a hot stack in hand without tongs up to `DwarfBareHandMaxTemp` (default 700, enough for bronze but not iron); the crafting grid still refuses hot items. Toggle `EnableDwarfForgeHands`.

- B3 Sun-thirst: with Hydrate or Diedrate loaded, a Dwarf's thirst rate is multiplied by 1.5 while HoD's hot-weather check is active and its shade check says open sun (`EnableDwarfSunThirst`, `DwarfSunThirstFactor`). It rides HoD's `HoD:ThirstRateMul` stat; nothing is patched in HoD.

- B4 Cave-in creak: a Dwarf hears loose stone creak from unstable rock up to a few blocks overhead, client only, louder and more often as the rock nears failure (`EnableDwarfCreak`, `DwarfCreakCheckSeconds`, `DwarfCreakScanHeight`, `DwarfCreakCacheSeconds`, `DwarfCreakMinInstability`, `DwarfCreakHighInstability`, `DwarfCreakRepeatSeconds`, `DwarfCreakHighRepeatSeconds`, `DwarfCreakVolume`, `DwarfCreakHighVolume`).

- B5 Stone-sense: while a Dwarf listens with the Ore-Song underground, silver glitter shows true north and gold shows where they last stood under open sky (silver only until they have). Client only (`EnableDwarfStoneSense`, `DwarfStoneSenseReach`, `DwarfStoneSenseSeconds`, `DwarfStoneSenseSilverColor`, `DwarfStoneSenseGoldColor`, `DwarfStoneSenseGlow`).

- B6 Ore-Song direction: the knock and stone bed sound from the wall you knocked, and each voice from its bearing at a distance that grows with its band, so far ore is quieter and stays put when you turn your head; voices within 12 blocks now carry a real bearing and elevation too instead of sounding all around (`EnableOreSongWorldAnchor`, `OreSongBandDistances`, `OreSongReferenceDistance`).

- B7 Ore-Song range by depth: the Ore-Song search radius is 16 blocks at the surface and grows with the wall's depth below the rain map, to 64 at depth 64 and 96 at depth 128, never above `OreSongListeningRadius` (`EnableOreSongDepthRange`, `OreSongRadiusMid`, `OreSongDepthMid`, `OreSongRadiusDeep`, `OreSongDepthDeep`). `OreSongRadius` is marked dead.

- B8 Ore-Song choir: with a second Dwarf within 32 blocks the Ore-Song answers with five voices instead of three, and with a third the per-voice caption line shows even when captions are off (`EnableOreSongChoir`, `OreSongChoirRange`, `OreSongChoirVoices`).

- B9 Heavy footsteps: a Dwarf's footsteps sound deeper, and other players hear each step once instead of twice (`EnableDwarfHeavyFeet`, `DwarfStepPitch`).

- B10 Planted feet: when a Dwarf's knockback resistance cancels a push from a hit, a thud sounds and a small dust puff rises at the feet, at most once a second per Dwarf; damage is unchanged (`EnableDwarfPlantedFeet`, `DwarfPlantedFeetCooldownSeconds`, `DwarfPlantedFeetSound`, `DwarfPlantedFeetRange`, `DwarfPlantedFeetVolume`).

- B11 Calm the stone: a Dwarf who sneaks and holds right mouse with a hammer in the main hand on unstable rock or cracked rock for two seconds turns it into a chiseled block that no longer collapses, at one hammer durability, and mining a calmed block drops a chiseled block of that rock, not stone; it does nothing in worlds where `microblockChiseling` is off (`EnableDwarfCalmStone`, `DwarfCalmStoneSeconds`, `DwarfCalmStoneHammerDamage`, `DwarfCalmStoneAllowPrefixes`, `DwarfCalmStoneSound`, `DwarfCalmStoneRange`).

Fix found on the pass 2 rig:

- Gnome charm fill no longer throws on a player whose join is still being delayed by the spawn search (fresh world, no pregeneration); the tick loop ran into the 100,000-error shutdown. Present in 1.7.0 too.

For Vintage Story 1.22.6.

## 1.7.0 - 2026-11-24

Halflings and Gnomes are new playable races. They need Race Framework 1.3 and Racial Equality Expanded; the gnome
charm also needs Can Jewelry and Can Jewelry Adornments on the server, and Diet Setup 1.5 adds the halfling diet.
This release has had limited in-game testing; please report problems on the ModDB page.

### Halflings

Every number is a `Halfling*` config key with its default in `RFMechanicsConfig`.

- State: halflings are Hungry, Fed or Well-Fed from their nutrition levels. Hungry lowers max health and Tox
  tolerance, Fed lowers Tox tolerance less, and Well-Fed raises max health, warmth and Tox tolerance. Going barefoot
  adds a small walk-speed bonus, and barefoot Well-Fed halflings make animals notice them from less far away.
- Cues: a hungry halfling's stomach growls at random intervals around mealtimes (`EnableHalflingGrowl`), and Hungry
  feet thud loudly for everyone but the walker, barefoot or shod, with sneaking halving the volume
  (`EnableHalflingLoudFeet`).
- Growl split: the halfling hears the long low grumble (`HalflingGrowlSound`), and everyone else in range hears a
  short pitched-down gulp (`HalflingGrowlOthersSound`, `HalflingGrowlOthersPitch`, `HalflingGrowlOthersVolume`).
- Hearth rule: eating away from a hearth gives less nutrition (`EnableHalflingHearthRule`, `HalflingHearthRadius`).
- Silent feet: a Harmony prefix on `EntityPlayer.PlayStepSound` silences Well-Fed and barefoot halflings for
  themselves and for others; wearable footstep sounds and the loud-feet cue are skipped with it.
- Packed lunch: holding Race Ability on a food item wraps it so it spoils more slowly
  (`EnableHalflingPackedLunch`). Pressing R with an empty hand while looking at a meal bowl on the ground picks it up
  and packs it in one motion, with refusal lines for an occupied hand and for no bowl in reach. A packed bowl placed
  on the ground loses its mark (vanilla keeps only contents and servings), so packed lunches stay in inventory. A
  held or shown packed lunch renders as a flattened bag tinted by the wrap it was packed in.
- Floating lines: halflings get lines through the race feedback channel for hungry, fed and well fed, quiet feet and
  loud feet, and a hearth line; any two halfling lines are at least a minute apart.

### Gnomes

Every number is a `Gnome*` config key with its default in `RFMechanicsConfig`.

- Charm: gnome tricks are paid for with durability from a charm, a simple necklace from Can Jewelry Adornments worn
  in a character slot or held in the left hand. Tap Race Ability (default R) to perform the selected trick and hold
  it to open the trick grid. Keys: `GnomeTraitCode` (`rf-gnome-positive`), `GnomeCharmItemCodes`
  (`canjewelry:cansimplenecklace-*`), `GnomeNoiseCharmCost` (1), `GnomeFalseWallCharmCost` (5),
  `GnomeTrickCooldownSeconds` (2), `GnomeTrickGridHoldMs` (400). Tricks refuse before the charm would break, so the
  charm never shatters, and refused tricks are logged at debug level with the reason.
- Charm fill: a gnome sitting under a low ceiling refills the charm over time (`GnomeCharmFillSeconds` 10 per point,
  `GnomeBurrowCeiling` 1.0 blocks above the sitting box), with a soft cue when full.
- Noise trick: plays a chosen sound at an aimed spot that creatures can hear, and the casting gnome always hears the
  chime (`GnomeChimeEnabled`, true). `GnomeNoiseAimRange` is 30 blocks, including blocks beyond arm's reach, and
  `GnomeNoiseHearRange` is 24. `GnomeNoiseSparkle` (true) spawns a faint short sparkle at the aimed point.
  `GnomeNoiseSounds` holds nine sounds: footsteps, door, chest, creak, knock, wolf, bear, drifter and the gnome call.
- False Wall trick: puts up a wall that looks like one of the nearby blocks (`rfmechanics:falsewall-{look}`; the aimed
  block's look is used first, else the most common look among the six touching blocks, from 99 looks: rock 24,
  cobblestone 20, planks 17, soil 5, brick 20, log 13). Gnomes see a faint see-through version of the real look,
  can walk through it, and it collapses in smoke with one hit from anyone else.
- False Wall maximum: `GnomeFalseWallMax` (6 per gnome). Placing beyond it collapses the oldest. The list persists on
  the player, and a wall broken by anyone leaves it.
- Prop stance (Ctrl+H): the gnome takes the look of the aimed plain block. Non-gnome players see only that block (no
  body, held item, armour, shadow or name tag), gnome players see the gnome, and the propped gnome sees a light
  vignette and a see-through copy of the prop block on themselves in third person. The block info overlay shows no
  player name or info text when a non-gnome aims at a disguised gnome. It costs `GnomePropCharmCost` (1) every
  `GnomePropCostSeconds` (10), scales walk speed by `GnomePropWalkFactor` (0.4) and refuses blocks matching
  `GnomePropDenyBlocks` (empty, wildcards allowed). It ends on sprinting while moving, jumping, attacking, item use,
  damage or Ctrl+H again.
- Burst: when damage ends the prop, or another player breaks the gnome's false wall within `GnomeBurstWallRange` (8),
  the gnome gets a short walk bonus `GnomeBurstBonus` (1.0) fading over `GnomeBurstSeconds` (5), once per
  `GnomeBurstCooldownSeconds` (60), and hears a short sound as it starts. Breaking your own wall never bursts.
  There is no permanent speed.
- Gnome call: a short gnome call is the ninth Noise sound. It also plays for everyone around when a gnome
  bursts while a nearby non-gnome player already has it in the centre of their view, in the open and not disguised
  (`GnomeBurstCallSeenRange` 12 blocks, `GnomeBurstCallConeDegrees` 30 from the centre of view; hear range is
  `GnomeNoiseHearRange`).
- Floor-sit fix: `assets/rfmechanics/patches/gnome-floorsit.json` lowers the Racial Equality Expanded gnome LowerTorso
  offset in the sitflooridle and sitdownfloor keyframes so legs and boots sit above the ground. It depends on
  `racialequalityexpanded`.

### Other changes

- Every new number is a `Halfling*` or `Gnome*` config key with its default in `RFMechanicsConfig`.
- The README lists Halflings and Gnomes and their requirements, and the mod's author credit now reads Question.

For Vintage Story 1.22.6.

## 1.6.0-test.2 - 2026-11-02 (local test build, not published)

- FrogWaterDrinkPatch's finalizer now returns a caught exception instead of swallowing it (SQ-257).
- Dwarf Stonebrace and Orc natural protection now reduce a hit before Downed decides whether it downs the player,
  so a hit they cut below the remaining health no longer downs; they still apply after armour and shields (SQ-256).

## 1.6.0-test.1 - 2026-10-25 (local test build, not published)

Frog with Glider Revamp (Question, 2026-11-01; SQ-254):

- The Frog crouch jump and Bog's client no-sprint now work alongside Glider Revamp 1.0.5, whose control-send
  replacement skipped them.

Elf direction sense (Question, 2026-10-27; SQ-235):

- Elves can use the cardinal-sense bar to point toward a server-chosen spot
  (`EnableElfCardinalSense`, off by default; `ElfSenseTargetX`, `ElfSenseTargetZ`,
  `ElfSenseHideRadius`).
- README: one line; no elf handbook text while the sense stays off.

Elf wood harvest (Question, 2026-10-24; SQ-168; the 1.6.0-test.1 build re-packaged under the same version):

- An Elf with an axe in the active hand sneaks (Shift) and holds right-click on a living trunk for
  `ElfWoodHarvestSeconds` (3.0, timed on the server clock) to take one log without felling the tree. The output is
  the block's own first drop as one item (`log-placed-{wood}-ud` for vanilla logs; falls back to that code in the
  block's domain when it has no drop), given or dropped at the trunk, with an audit line and `onitemcollected`; the
  axe loses `ElfWoodHarvestDurability` (3). Non-Elves, other tools and no-sneak clicks pass through untouched.
- The behaviour (`RfElfWoodHarvest`) is attached at startup to every block `TreeBlockClassifier.IsLivingTrunkPath`
  matches, in any domain; one log line reports the count and domains. No JSON patch; trunk blocks are never
  removed or changed. `EnableElfWoodHarvest` (true) false attaches nothing.
- Server rules (`ElfWoodHarvestRules`): land-claim use access; at least `ElfWoodHarvestMinTreeBlocks` (8) wood
  blocks in the tree (`ItemAxe.FindTree` from the trunk base); the same tree, keyed by its base, only every
  `ElfWoodHarvestTreeDays` (2.0); and a per-map-chunk budget of `ElfWoodHarvestChunkBudget` (6) harvests, one
  recovering every `ElfWoodHarvestChunkRecoverDays` (1.5). Refusals show "recovering", "too small", "grove
  exhausted" or "no access". `ElfWoodHarvestWinterPause` (false) refuses recovery while the base is below 0 °C.
- The harvested face gets a `rfmechanics:barkscar` decor (no drops, no block entity) that is removed when the
  tree's cooldown ends, by a column-load sweep and a 5-minute timer; records for trunks that are gone are dropped.
  The ledger is `rfmechanics:woodharvest` map-chunk moddata (`ChunkScarTracker`), removed once empty.
- `/rfwood here` (controlserver) reports the targeted tree's base, wood count, cooldown, chunk budget and the next
  verdict; `/rfwood reset` clears the caller's map-chunk record and its scars.
- Handbook: one sentence under Elf.

Cleanup pass (2026-10-27; SQ-230):

- Removed the temporary `.rfflycheck` client command (its diagnostic ModSystem was marked for deletion once
  verified).

## 1.5.1 - 2026-10-25

Frog Bog camouflage (Question, 2026-10-24):

- A Bog Frog that keeps still (no movement, jump, hand use or mouse button) is flagged by the server through one
  transient watched bool `rfmechanics:bogcamo`, written only when stillness starts or ends; melee, damage, leaving
  Bog and item use clear it. `FrogBogSeekingRangeDelta` is unchanged.
- Every client fades such a Frog's body alpha from 1.0 to `FrogCamouflageMinAlpha` (0.55) over
  `FrogCamouflageFadeSeconds` (10) and back over `FrogCamouflageRecoverSeconds` (1) through `Entity.RenderColor`,
  keeping the hurt flash's colour, and tints it toward the average map colour of the solid floor blocks under and
  around its feet by `FrogCamouflageTintStrength` (0.6) scaled with the fade (resampled every 0.5 s). The nametag
  is hidden while alpha is below `FrogCamouflageNametagAlpha` (0.8). `EnableFrogCamouflage` (true) turns all of it
  off. Held items, shadows and overlapping limbs at low alpha stay as the engine draws them.
- Sneak-walking in Bog with quiet hands (Question, 2026-10-25) holds whatever fade has built up instead of recovering:
  the server sets a second transient bool `rfmechanics:bogcamohold`, the client neither fades nor recovers while it is
  set and keeps resampling the ground tint. Jumping, item use or leaving Bog still recovers.
- Client command `.rfcamo <minAlpha> [tintStrength]` overrides the two values on that client until relaunch;
  `.rfcamo reset` restores the config.
- Handbook: one sentence under Frog Bog.

Fix (2026-10-25):

- With Hydrate or Diedrate installed, the Frog water-refill server tick read a joining player's behaviours before
  the entity finished initialising (a delayed join while the spawn chunk loads) and threw every tick until the
  server shut down with "Too many errors detected". It now skips players without behaviour state, like the other
  per-player ticks. Present since 1.5.0.

## 1.5.0 - 2026-10-24

Frog (new race, Question, 2026-10-19 to 2026-10-24):

- New race `PlayerRace.Frog`, detected by `FrogTraitCode` (`rf-amphitari-positive`, Race Framework's trait on the
  Racial Equality Expanded `amphitari` model). The handbook races page has a Frog section covering wading, both
  jumps, water, pressure and Bog, and its Controls line describes the running jump.
- A Frog wades in water one block deep instead of swimming. Vanilla starts swimming at 0.66 x the body's height,
  which for the Frog's 1.0-block body is inside the feet block; the Frog now swims only once water reaches
  `FrogSwimLineAboveFeet` (1.08) above its feet, and its swim-up stroke aims at the same line, as the Half-Giant's
  does. 1.08 keeps the swimming eye 0.03 under Race Framework's 1.05 Frog eye, clear of the surface-tint flicker a
  line exactly at the eye would cause.
- A Frog wades at about 0.8 x its land walk speed: while its feet are in water and it is not swimming, its walk speed
  is multiplied by `FrogWadingSpeedFactor` (2.25), the same seam as the Half-Giant's wading factor. Vanilla divides
  any walk in liquid by 2.5 and adds water drag, which would leave it at about 0.36 x land. `EnableFrogWading` turns
  off both the swim line and the wading speed. Like the Half-Giant water keys, these are read on each client and the
  server and are not synced.
- A wading Frog stirs up no silt cloud from sand, gravel or soil underfoot. Splash and ripple particles stay. Client
  key `EnableFrogWadingNoSilt`; applies to every Frog that client draws.
- Fish do not notice a wading Frog, so they do not flee from it. Underwater creatures' flee tasks skip it; a Frog
  that hurts a fish is still fled from, and a swimming Frog is noticed as usual. Server key
  `EnableFrogWadingCalmsFish`.
- Running jump: while sprinting, hold Race Ability (R) and let go. The charge starts at 30% and fills in 0.7 s; at
  full charge it goes about 2.6 blocks high and 9 far, by a model of vanilla physics. Its forward push eases in after
  135 ms, once vanilla's 0.15 s of post-takeoff ground friction is over. A tap of R while not sprinting does nothing
  and passes to other mods.
- Crouch jump: Sneak and hold Space. The Frog squats and cannot move; the charge fills in 1.4 s and holds while Space
  stays down. Letting go of Space launches at 45 degrees (0.385 up and forward), about 18 blocks far and 8.6 high:
  twice the running jump's distance. During it, ground friction does not apply at takeoff and the air drag is
  vanilla's Space-held drag. The charge reads the Space key itself, because vanilla never registers Jump while Sneak
  is held; letting go of Sneak first does not matter, and opening a dialog cancels.
- Sneak + Space does not also do a vanilla hop for a Frog. A plain Space jump, including while sprinting, is the
  vanilla jump at the Frog's raised height.
- The server checks each charge (living Frog, on the ground, not swimming, Hydrate or Diedrate thirst at least
  `FrogJumpMinThirst` 150) and sends the jump's numbers; the client launches on release. No cooldown.
- RF Mechanics' own poses: a squat while crouch-charging, a forward lean while run-charging and a leap pose until
  landing, visible to other players. Seen in third person only, as vanilla first person draws no body.
- SaltyWater's Charged Jump is the inspiration only and is not needed; its 1.2.3 numbers are the running jump's
  defaults. If it is still installed, RF Mechanics turns its charge and sprint-jump suppression off while
  `EnableFrogChargedJumps` is true.
- Jump keys: `EnableFrogChargedJumps`, `FrogJumpMinThirst`, `FrogRunChargeSeconds`, `FrogRunChargeStartFraction`,
  `FrogRunJumpBaseUp`, `FrogRunJumpUp`, `FrogRunJumpForward`, `FrogRunJumpForwardDelayMs`,
  `FrogRunJumpForwardEaseMs`, `FrogRunJumpForwardMaxMs`, `FrogCrouchChargeSeconds`, `FrogCrouchJumpBaseUp`,
  `FrogCrouchJumpUp`, `FrogCrouchJumpForward`. The server's values apply.
- Wading or swimming in fresh water raises a Frog's Hydrate or Diedrate thirst: 12.5/s swimming, 10/s wading,
  against the worst-case 7.5/s drain in the hottest biome, so thirst goes from empty to full in 5 real minutes
  swimming or 10 wading there, faster in milder weather. Salt water (by item/block identity, not just satiety value)
  and boiling hot springs (a different `LiquidCode`) give no refill. No-op without Hydrate or Diedrate. Keys:
  `EnableFrogWaterRefill`, `FrogWaterRefillSwimRate`, `FrogWaterRefillWadeRate`.
- Drinking non-salt water costs a Frog no hunger at all: a `Priority.First` prefix zeroes
  `EntityBehaviorHunger.OnEntityReceiveSaturation`'s negative `NoNutrition` saturation for a Frog, so neither
  vanilla's satiety-bar drop nor HoD's nutrition deficit applies. Salt water keeps every HoD effect.
  `EnableFrogFreshWaterNoHunger`.
- A Frog's premier hydration is being in water: drinking fresh water (from a container or Shift+right-click) gives it
  only `FrogDrinkHydrationMul` (default 0.5) of Hydrate or Diedrate's usual hydration. Salt water, milk, juice,
  cider, spirits, broth, blood and every other liquid keep their full HoD hydration.
- With Abyssal Depths installed, a Frog takes x0.25 pressure damage in the first pressure layer and full damage
  deeper. The layer is measured in Abyssal Depths' depthOver, water from the head up minus its `BaseSafeDepth`
  (default 10); Abyssal Depths only hurts above depthOver 10, so the default reduced layer (depthOver 10 to 30) is 21
  to 40 blocks of water. Keys: `EnableFrogPressureResist`, `FrogPressureLayerOneMin`, `FrogPressureLayerOneMax`,
  `FrogPressureLayerOneMul`. No Harmony patch: it uses the health behavior's damage event.
- Race Stance (Ctrl+H) toggles Bog stance, a server-owned `rfmechanics:bog` flag that persists across rejoin: walk
  speed `FrogBogWalkSpeedDelta` (-0.35), no sprint, and `animalSeekingRange` `FrogBogSeekingRangeDelta` (-0.5) while
  the Frog has no movement input. Taking damage, a melee attack or death ends it. Wake and swim particles are
  unchanged. Keys: `EnableFrogBogStance`, `FrogBogWalkSpeedDelta`, `FrogBogSeekingRangeDelta`,
  `FrogBogToggleDebounceMs` (200).
- Bog's sprint block runs on the local client too: it clears Sprint before vanilla physics runs and before the
  controls go to the server, since player movement is client-authoritative. A bogged Frog therefore cannot charge the
  running jump (it needs a sprint); the crouch jump stays available in Bog.
- `FrogWadingRevision` migrates a config from an earlier 1.5.0 test build still at the old defaults: revision 1 lifts
  the wading factor 1.1 -> 2.25, and `FrogWadingRevision` 1 -> 2 moves the swim line 1.05 -> 1.08. A hand-tuned
  value is kept.

Dwarf:

- Dwarves cannot be knocked back by any hit or push: the server sets `KnockbackResistance` to 1 on each dwarf.
- Stonebrace cut = `DwarfStonebraceBase` 0.15 + `DwarfStonebraceEnclosureWeight` 0.15 x enclosure +
  `DwarfStonebraceDepthWeight` 0.30 x depth under the worldgen surface (full at `DwarfStonebraceFullDepthBlocks` 64),
  cap 0.60; rock and ore faces count 1.0, other stone `DwarfStonebracePlacedStoneWeight` 0.5.
- Stonebrace feedback: stone sounds and floor dust on enter and exit, and a stone-edge vignette that follows the cut
  (`DwarfStonebraceFeedbackEnabled`, `DwarfStonebraceVignetteMaxAlpha` 0.35). The vignette is normalised by the 0.60
  stance cap (`DwarfStonebraceRules.ReductionCap`), so a full stance draws at 0.35 and the 0.15 base is visible.
- Stonebrace text stays alongside the vignette, sounds and dust: `dwarf-stonebrace-on` (fallback) and
  `dwarf-stonebrace-off` keep their wording and rejoin/first-status suppression.
- Stonebrace cannot be taken where the sampled cut is 0 (sunlight, open sky, unloaded ground): no stance, no slowdown
  and no enter cue; the dwarf sees `dwarf-stonebrace-sunlit`. A stance already up that later samples 0 still fades.
  The status packet gains `Refused` (ProtoMember 2).
- The on-line is graded by the cut at activation, carried as `Band` (ProtoMember 3): up to 0.30
  `dwarf-stonebrace-on-shallow`, above 0.30 `dwarf-stonebrace-on-deep`, so a fully enclosed tunnel at the surface
  (base plus enclosure, exactly 0.30) reads as shallow.
- One depth model: mining speed, ore yield, the `depth-1..3` lines and `/dwarfdepth` now measure depth from the
  worldgen surface above the block over `DwarfStonebraceFullDepthBlocks` (64), as Stonebrace does, instead of
  `(SeaLevel - y) / SeaLevel`. An absent map chunk counts as depth 0. Full mining bonus at 64 blocks under the
  surface, ore bonus from 26, depth lines at 16/32/48. The altitude term still uses sea level, so a deep mine under a
  mountain can now combine both up to `MiningBonusCap`. The key keeps its Stonebrace name so existing configs carry over.

All races:

- The server clamps the player's `entitySize` to their PlayerModelLib model's `SizeRange`
  (`EnableEntitySizeClamp`, default on). PML's size packet handler accepted any client value. Checked on
  every write and once on join. An orc with `EnableBands` on may also span the `BandSizes` range.
- The Race Stance hotkey label lists all five stances: "Race Stance (Stonebrace / Watchfulness / Hunt / Clamber /
  Bog)". Its code `rfclamber` is unchanged, so existing bindings carry over.
- Orcs, Goblins, Half-Giants and Elves have no other changes in 1.5.0.

Config:

- Every Frog number is in `rfmechanics.json`.
- Removed Dwarf keys: `DwarfStonebraceKnockbackReduction`, `DwarfStonebraceOpenDamageReduction`,
  `DwarfStonebraceEnclosedDamageReduction`, `DwarfStonebraceDepthFloorY`. Old values in a live `rfmechanics.json`
  are ignored.
- Keys that existed only in unpublished 1.5.0 test builds are deleted with no migration or dormant copies (Question's
  2026-10-24 exception to the keep-keys convention; ModDB RF Mechanics is 1.2.0): the dormant Frog Leap keys
  `EnableFrogLeap`, `FrogLeapForwardForce`, `FrogLeapUpForce`, `FrogLeapCooldownSeconds`, `FrogLeapPressWindowMs`
  and `FrogLeapMinThirst`, `ChargedJumpFrogOnly`, and the old pressure names `BogPressureLayerOneMin`,
  `BogPressureLayerOneMax` and `BogPressureLayerOneMul` (now `FrogPressureLayerOne*`, same defaults).

## 1.4.1 - 2026-10-18 (archived candidate, not published)

Orcs:

- Rend now bleeds in proportion to the carcass. The blood burst is spawned by the server so
  everyone nearby sees it, and its count, spread and speed scale with the carcass's collision
  volume relative to `RendStandardMaxVolume` (a hare about 0.14, a wolf 0.72, a moose 1.15, a
  male polar bear 1.67; clamped to `RendBloodScaleMin` 0.1 .. `RendBloodScaleMax` 2.0). Keys:
  `EnableRendBloodBurst`, `RendBloodParticlesBase` (150 at scale 1), `RendBloodParticlesMax` (300),
  `RendBloodColorRgb`, `RendBloodParticleSeconds` (4).
- Blooded now lasts longer after a big meal: `RendBloodedMinutes` times the blood scale clamped to
  `RendBloodedScaleMin` 0.5 .. `RendBloodedScaleMax` 1.5 (a hare about 5 minutes, a moose about
  11.5, a polar bear 15).
- Rend plays the vanilla slash sound, and when the Downed mod is present also its splatter sound
  for carcasses at or above `RendSplatterSoundMinScale` (0.4). `EnableRendSplatterSound`.
- Rend leaves blood on the ground and nearby low walls. New decor block `rfmechanics:bloodsplatter`
  (three red variants) is painted by downward-biased raycasts from the carcass: none below
  `RendBloodDecalMinScale` (0.3, so small game leaves no marks), `RendBloodDecalRaysBase` (300)
  times the scale up to `RendBloodDecalRaysMax` (600), out to `RendBloodDecalRangeBase` +
  `RendBloodDecalRangePerScale` x scale, capped at `RendBloodDecalRangeMax` (3 blocks), at most
  `RendBloodDecalMaxPerFace` per block face. Decals fade after `RendBloodDecalDays` in-game days
  (20), checked when a chunk loads and every `RendBloodDecalCleanupMinutes` (30); a watering can
  washes them off; `/rfrend decals clear [radius]` (controlserver, default 8, max 32) removes them.
  Only this mod's own decor is ever removed; Downed's blood scribbles are left alone.
  `EnableRendBloodDecals`.

## 1.4.0 - 2026-10-18 (Test server)

Orcs:

- The orc band now follows the vanilla protein bar directly, instead of the old hidden Thew
  reserve. Keep protein above two thirds to grow Bulky; let it fall below a third to go Lean.
  A Lean orc is no longer shrunk below normal size.
- Burn (healing from bad wounds) and Frenzy (running hungry) now spend protein directly instead
  of running up a separate debt. Both still gate on the vanilla satiety/protein bar, not a
  hidden stat.
- The smoke cue is replaced by a haze that drifts like vanilla smoke: a glowing red haze while
  Burn is active, a pale haze while Frenzy is active.
- `/rfthew` is replaced by `/rfband dump|setband [player]`; the dump now also reports `blooded=`
  and `bloodedSecondsLeft=`.
- Existing worlds permanently lose their saved Thew value on load; nothing carries it forward.
- Tuning: Burn now starts once health falls below half (`BurnHealthFracStart`, a new key
  replacing the removed `BurnActivationHealthFracGap`), Frenzy now starts below a quarter
  satiety (`FrenzySatietyGate`, down from half), and Burn's protein cost per HP healed rose
  from 0.005 to 0.03 (`BurnProteinPerHp`). A one-time migration (`OrcTuningRevision`) carries
  existing configs still at the old defaults to the new ones.
- Rend: hold Race Ability at a fresh carcass (within about five minutes of death) to rend it.
  A Lean orc manages only small game, a Standard orc sheep and deer, and a Bulky orc anything
  (collision-box volume thresholds). The carcass is consumed and its protein credited directly;
  nothing is left for the knife.
- Blooded: rending a carcass leaves an orc Blooded for about ten minutes. A lingering red haze
  and dripping blood mark them, and other orcs using Hunt can smell them out like a wounded
  animal.
- Removed config keys: `OrcQuickSniffMs`, `OrcQuickRange`, `OrcStomachMultiplier`,
  `StomachStackingMode`, `BulkyJumpHeightReduction_UNWIRED`,
  `StandardKnockbackTakenReduction_UNWIRED`, `BurnHealthFraction`, `BurnHealPerSecond`,
  `FrenzyCurveExponent`, `FrenzyStatWriteThreshold`, `OrcWildResistActivationHealthFracGap`,
  `OrcWildResistMaxBonus`, `OrcWildResistCurveExponent`, `OrcWildResistRequiresNoArmor`,
  `OrcBraceFrontalArcDegrees`, `OrcBraceInitialSatietyPerSecond`, `OrcBraceMaxSatietyPerSecond`,
  `OrcBraceRampSeconds`, `OrcBraceRecoverySeconds`, `OrcBraceLowFoodFraction`,
  `OrcBraceRestartFoodMargin`, `EnableOrcWildAnimalResist` and `EnableOrcBracing`.
- The Orc handbook entry again describes Hunt (Ctrl+H) and thick skin.

Half-Giants:

- Half-Giants wade faster: the wading speed factor default rises from 1.2 to 1.6, about twice a
  human's wading speed. Configs still at the old 1.2 default pick up the new value; a
  hand-tuned value is left alone.
- Pulling a corner rock loose is now a hold instead of a tap: hold the Race Ability key at the
  rock with an empty hand for `HalfGiantRockPullSeconds` (default 3 s). The quern grinding sound
  and a placeholder hand animation play while you pull; releasing early cancels. A tap no
  longer pulls a rock (it still captures or releases a carried animal).
- Holding the Race Ability key no longer floods the chat with "Look at a living animal or
  drifter to carry it." The carry/release command now fires once per physical press (key
  auto-repeat is ignored), and not at all when the press starts a rock pull.
- The throw's shrinking aim reticle now reaches its minimum at the full-charge time
  (`HalfGiantThrowFullChargeSeconds`, 2 s) instead of about half a second. The reticle is the
  throw's real accuracy, so a quick throw is less accurate than before.
- A Half-Giant now picks up items at its feet. Vanilla searches a fixed 1.5-block sphere around
  the body's midpoint, which a Half-Giant's height lifts clear of the ground; for Half-Giants the
  vertical reach is `HalfGiantPickupVerticalRadius` (default 2.5). Other races are unchanged.
- Sprinting costs a Half-Giant twice the vanilla sprint surcharge (`HalfGiantSprintHungerMultiplier`,
  default 2.0; `EnableHalfGiantSprintHunger`). Formula: vanilla charges `0.96 x seconds + 1.5 x
  sprint seconds` per hunger tick, then the trait's `saturationLossFactor` (x5.31) multiplies the
  whole; the patch doubles only the sprint share. Per second at default config: walking about
  0.51 satiety, sprinting about 2.10 (was 1.31). Thirty seconds of sprinting costs about 63.
- Cone-assist pickup of a nearby animal (the fallback when you are not looking straight at it)
  now needs line of sight: a block-only ray from the eye to the animal that ignores grass and
  plants but is stopped by fences and walls. Looking straight at the animal works as before.

Dwarves:

- Moving, standing, swinging or changing hands after the stone answers now ends the listen,
  and the voices fade out over `OreSongFadeOutSeconds` (default 1 s) instead of cutting off.
  The "connection fades" message is gone, and the two duck settings
  (`OreSongMovementDuckLevel`, `OreSongDuckSeconds`) were removed before release.

Goblins:

- Stealth now has limits. Hitting a creature reveals the goblin to that creature for
  `GoblinRevealSeconds` (8 s, reset by every hit); any creature within `GoblinAlwaysDetectBlocks`
  (1.5) notices the goblin; and however stealth sources stack (trait, sneaking, darkness, other
  mods), a creature keeps at least 5% of its detection range (`GoblinMaxStealth` 0.95). These
  rules now reach every creature, not only drifters and the bear/hyena/wolf list, and all of them
  combine in one place. `GoblinScoutingContactRevealRange` is replaced by `GoblinAlwaysDetectBlocks`
  (a custom value is carried over once).
- In the dark, drifters, shivers, bells and bellminis notice a goblin at fixed distances instead
  of a share of their own range: 1.5 blocks crouched on the ground, 3 climbing a wall with both
  hands free, 5 standing or walking, 9 sprinting (`GoblinDarkRangeCrouched`,
  `GoblinDarkRangeEmptyHandClimb`, `GoblinDarkRangeStanding`, `GoblinDarkRangeSprinting`). Bowtorn
  (`GoblinScoutingRangedRotFamilyCodes`) use their own, longer table at the same stances: 2, 4, 8
  and 20 blocks (`GoblinDarkRangeRangedCrouched`, `...RangedEmptyHandClimb`, `...RangedStanding`,
  `...RangedSprinting`). `bell` and `bellmini` joined the rot family
  (`GoblinScoutingDrifterFamilyCodes`), alongside the existing drifter, shiver and bowtorn.
- A strong rot aura narrows the dark-range table toward the always-detect floor as the goblin's
  own rot intensity rises, by up to half at full intensity (`GoblinRotSmellRangeFactor`, 0.5), and
  never below `GoblinAlwaysDetectBlocks` (1.5).
- In light, the rot family no longer gets the racial seeking-range trait or the goblin's own
  per-stance factor; only vanilla's native crouch slowdown applies, same as any other player, and
  the 5% stealth floor (`GoblinMaxStealth`) no longer applies to the rot family (it still floors
  the animal family).
- Sight reveals: a genuine sighting inside stance range now reveals the goblin to that creature
  for `GoblinSightRevealSeconds` (8 s) on its own, separate from a hit reveal. Hitting a creature
  still reveals the goblin for `GoblinRevealSeconds`, now 30 s (up from 8 s; migrated for existing
  configs still at the old default) and resets on every hit; a sight reveal can never shorten an
  active hit reveal. The old sticky `TargetEntity` bypass (a reveal that kept renewing itself off
  the AI task's own target pointer) is removed in favor of the new `GoblinReveal` registry.
- `MigrateGoblinStealth` now carries two revisions for untouched configs: revision 1 raises the
  crouched/sprinting dark ranges (1 -> 1.5, 7 -> 9) and adds `bell`/`bellmini` to the family list;
  revision 2 raises `GoblinRevealSeconds` from 8 to 30.
- Goblins heal faster or slower by light band: twice the vanilla rate in the dark
  (`GoblinRegenDarkMultiplier`, 2.0, below `GoblinRegenDarkMaxLight` light 4), the vanilla rate
  under a lamp (`GoblinRegenLampMultiplier`, 1.0), and half the vanilla rate in daylight
  (`GoblinRegenSunMultiplier`, 0.5, at or above `GoblinRegenSunLight` light 8). A strong rot aura
  adds up to half again on top of the band's own multiplier (`GoblinRegenRotFactor`, 0.5). Only
  the extra HP the rescale adds above vanilla's own heal costs extra saturation, at the usual
  satiety-per-HP rate; the sun band's reduced heal is never refunded. Toggle with
  `EnableGoblinRegen`.

General:

- The Chunk Scar diagnostic no longer records block breaks: `ChunkScarTrackingEnabled` now
  defaults to `false`, and a one-time migration (`ChunkScarRevision`) turns it off in existing
  configs. Saved counters and the `/rfscar` read subcommands are untouched.

Tooling:

- `Verify-HalfGiantAnimalCarry.ps1` runs under Windows PowerShell 5.1 without the external shim.

## 1.3.1 - 2026-10-07

First public release of the 1.3 line. It replaces 1.3.0, which was withdrawn before release, and lists every change since
1.2.0.

Half-Giants (requires Race Framework 1.1.0 or later):

- Longer picking reach in Survival, for working at a distance. Melee reach is unchanged.
- With an empty main hand, a Half-Giant quarries natural rock and cracked rock faster. Drops are normal, and each
  block costs some satiety. Tools, ore and worked stone are unaffected.
- Carry animals: with an empty offhand, press Race Ability (default R) while looking at an animal up to 7 blocks
  away. Anything smaller than an adult brown bear can be carried; bears cannot. Aim is forgiving for moving animals.
- Drifters can be carried too, from up to 3 blocks away. Bowtorn and shivers cannot. A released drifter is still
  hostile and may come back standing or crawling.
- Press Race Ability while looking at clear ground to set the creature down. For 1 second after a pickup, presses
  are ignored so the creature is not dropped again by accident.
- A carried creature can move between hands (X, or drag it). Left-click does nothing while it is in the main hand.
  It keeps its saved state through drops and transfers, and only a Half-Giant can release or throw it.
- Throw: with a creature or rock in the main hand, hold right-click for at least 0.35 s and let go. Holding for
  2 seconds gives a charged throw at twice the speed; the arm pulls back further as the charge builds. Aim works
  like a thrown stone.
- Thrown creatures land alive, with normal fall damage only, and smaller ones fly further. A thrown creature hits
  each creature it touches once, for 1 to 6 blunt damage by size. PvP and creature-attack permissions apply.
- A thrown drifter that lands in a claim where you cannot build is removed without drops, and you are told.
- Pull a rock loose: with an empty main hand and nothing carried, press Race Ability at an edge or corner of natural
  rock or cracked rock. Flat ground, wall faces, reinforced rock, unsupported rock and claims where you cannot build
  are refused. A pull costs the same satiety as quarrying a block.
- A pulled rock cannot be placed. Thrown, it hits each creature once for 6 blunt damage with knockback, then breaks
  into its normal loose stones. It never gives back a rock block.
- Carried creatures and pulled rocks show at their real size in third person.

Dwarves:

- Stonebrace on Race Stance (default Ctrl+H): slower movement and much less knockback, and less damage from physical
  attacks. Protection grows with depth and nearby stone, and fades over 2 seconds after leaving them. Falls, fire,
  poison, starvation and other environmental harm are unchanged. No extra hunger cost. Ore-Song stays on R.

Goblins:

- Dark scouting: in darkness, without a held light, drifters, shivers and bowtorn notice a goblin later. Crouching on
  the ground hides best, empty-handed wall climbing less, and sprinting least. Bears, hyenas and wolves are less
  affected. Close contact and existing hostility are not cleared.
- Crouching in darkness without a held light is faster.
- Clamber wall climbing needs free hands: full speed with both, half speed with one, and no grip with neither.
  Ladders behave as in the base game while Clamber is on.
- Goblin crop stunting now merges with other mods' crop behaviors (for example Almanac farming practice) instead of
  replacing them.

Everyone:

- A "Races and abilities" handbook page explains each race's controls, active and passive abilities, limits and Diet
  Setup guidance. It does not turn on any diet.
- New settings in `ModConfig/rfmechanics.json` for all of the above. Existing files keep their values and gain the
  new keys with their defaults.
- Keeps all 1.2.0 mechanics, including Half-Giant wading and camera memory, Elf Watchfulness, Orc mechanics and the
  retired-dwarf-class migration.

Known limitations:

- Protection against duplicating a carried creature lasts only while the game or server runs; it is not kept across
  a restart.
- First-person sizes of carried creatures and pulled rocks are not tuned yet.
- Rock throw speed, damage and knockback have had little gameplay testing.
- The arm pull-back animation is timed for the default 2-second charge. If a server changes the full-charge time,
  the animation no longer lines up with full charge; throw power still follows the setting.
- Movement settings (step height and Half-Giant water) are still not synced from the server. Keep them the same on
  the server and every client; the defaults match.

For Vintage Story 1.22.6.

## 1.3.0 - 2026-10-07 (withdrawn)

Not released. Its handbook page still contained test-build wording and missed several abilities. Use 1.3.1.

## 1.2.0 - 2026-10-04

- Adds Half-Giant support (requires Race Framework 1.1.0, which adds the race): step height 2.1 blocks.
- Half-Giants wade and breathe in water up to about 3 blocks deep and wade about 1.5× as fast as a Human.
  They swim up heavily with Space and sink when idle.
- The Half-Giant third-person camera starts two zoom steps further out the first time. After that, the
  player's own distance is remembered between sessions (client file
  `ModConfig/rfmechanics-halfgiant-camera.json`), because the game resets it each session. A failed save of
  that file keeps the distance in memory and no longer interrupts play.
- Existing Mountain and Hill Dwarf characters (retired classes `rf-mountain-dwarf` and `rf-hill-dwarf`) become
  Commoners at login, before initialization, keeping their race model, inventory and gear. Pair this with Race
  Framework 1.1.0, which removes those classes.
- Fixes racial feedback errors while a player is still loading in: feedback waits until the player's entity
  state is ready, then resumes normally.
- Keeps all 1.1.2 mechanics, thresholds and notifications.

Known limitations:

- Movement settings in `ModConfig/rfmechanics.json` (step height and Half-Giant water) are read separately by
  the server and each client and are not synced. Keep them the same on both; the defaults already match.
- Half-Giant multiplayer and armor-interaction testing remain limited.

For Vintage Story 1.22.6.

## 1.1.2 - 2026-09-24

- Cumulative repair based on 1.1.0; restores the accepted mechanics omitted by the
  non-cumulative 1.1.1 candidate, including Orc mechanics and Elf Watchfulness.
- Adds shared exact-prefix classification for standard living trunks, redwood trunk
  sections and narrow living trunks, retaining separate Elf/Goblin permissions.
- Keeps branch foliage classification separate and excludes placed trunk variants.
- Redwood climbing gameplay acceptance remains pending.


## 1.1.0 - 2026-09-17

- All races can step up one block; Elves can step up two.
- Improved Elf tree climbing and Goblin wall climbing around corners; added Goblin Clamber stance and dry-earth climbing.
- Added Elf Watchfulness with subtle movement cues and brief silhouettes during focused observation.
- Improved Orc scent focus and tracking, including blood pursuit with supported bleeding mods.
- Orcs gain passive Tier 2 thick skin regardless of equipment; refined Frenzy and Thew expenditure feedback.
- Added subtle racial feedback messages. Race Ability now defaults to R; existing key bindings are preserved.

For Vintage Story 1.22.6. Cumulative from the locally tested 0.1.3-orcskin.2 build;
armor interaction and broader multiplayer checks remain incomplete.
Earlier entries below preserve development history, including superseded trials.

## 0.1.3-orcskin.2 - Thick skin regardless of equipment

- Removes the chest armor, shirt and coat gate: all Orcs receive passive Tier 2 skin.
- Preserves protection arithmetic and normal armor/shield-first damage order.
- Updates /rfskin diagnostics; armor interaction gameplay testing remains deferred.


## 0.1.3-orcskin.1 - Bare-torso protection, unpublished local trial

- Replaces Orc bracing with passive vanilla Tier 2 tin-bronze lamellar protection.
- Requires empty chest armor, shirt and coat slots, checked on each physical hit.
- Removes bracing input, drain, recovery, HUD and announcement lines; preserves
  its historical prototype for future Dwarf design, with no Dwarf implementation.
- Adds short `/rfskin` diagnostics without chat-markup arrows.
- Retains feedback/Thew/Frenzy, smell, Watchfulness and movement from feedback.1.
- Adds production rules, slot eligibility and regression-preservation checks.




## 0.1.3-feedback.1 - Racial feedback and Thew/Frenzy prototype, not installed

- Adds localized, race-themed ephemeral feedback with no historical queue.
- Retains Oresong; adds three sparse Dwarf mining-depth lines.
- Makes Thew smoke mean actual net metabolic reserve loss, never growth or debt alone.
- Smooths hunger-driven Frenzy, charges additional debt only for qualified exertion,
  and retains maximum bonuses, exhaustion safeguard and combined pursuit cap.
- Preserves delivered bracing protection/economy, smell and Watchfulness.
- Adds offline arithmetic/preservation checks and diagnostic rates for player testing.

## 0.1.3-orcbrace.1 - Orc combat prototype, unpublished and not installed

- Replaces health-dependent wild-animal resistance with Tier 1 natural skin, and
  Tier 3 frontal protection while braced, using vanilla jerkin/iron-lamellar profiles.
- Adds server-owned Race Ability toggle, escalating satiety cost, gradual exertion
  recovery, low-food release and restart hysteresis. Supports saved mouse/key rebindings.
- Keeps attacks and movement available, validates direction per hit, and clears
  active state on lifecycle/identity changes. Equipment calculation precedes skin.
- Adds a single discovery-style feedback line and read-only `/rfbrace` diagnostics.
- Preserves accepted smell stance, Watchfulness, movement, Thew, Burn and Frenzy.
- Includes offline checks of production protection, direction and food rules.

## 0.1.3-orchunt.2 ? automatic smell stance, unpublished local trial

- Removes Orc held Race Ability sniffing and its hotbar input blocker; reserves R
  for separate bracing work, preserving other races' input behavior.
- Adds natural standing/sitting/slow-movement concentration and tunable ambient fade,
  smooth movement/off vision recovery and immediate stance-on whiff.
- Gates blood visuals on stance while retaining independent pursuit and acknowledgement.
- Preserves learned scent shapes and raises the bounded source limit for crowded scenes.
- Leaves Thew, Burn, Frenzy, protection, pursuit tuning and bleeding providers unchanged.

## 0.1.3-orchunt.1 ? local hunting prototype, unpublished

- Retains Watchfulness revision 9 and accepted dev.11 movement.
- Adds Orc stance whiffs, quick sniffing, slower walking concentration and automatic
  recovery from deep-focus loss; removes the speed/ground-contact cancellation latch.
- Adds small learned scent shapes, ordinary player scent and directional blood droplets.
- Adds server-owned, real-bleeding-gated pursuit with direction, switching, grace,
  decay, Frenzy stacking limit and a restrained discovery acknowledgement.
- Connects BloodTrail 1.2.5 state and The Hunter 0.2.58 active bleeding effects.
  Neither provider is installed in sparse Diet; pursuit stays inactive there.
- Bounds spatial scans and live wisps; restores incoming renderer state.
- No game/server launch, save migration, profile expansion or publication.

## 0.1.3-watchfulness.9 — local discovery pacing trial, unpublished

- Sets focused silhouette peak opacity to 30% and extends natural fade-out from
  0.15 to 0.45 seconds, with smooth easing; quick onset and peak hold are retained.
- Extends attention-loss fade from 0.12 to 0.36 seconds. Terrain still blocks immediately.
- Prevents repeated glimpses during continuous attention. Each target needs 0.3 seconds
  outside the wider focus area and a fresh observation period before reappearing.
- Explicit glimpse preview bypasses observation and the look-away gate once.

## 0.1.3-watchfulness.8 — local opacity trial, unpublished

- Lowers focused glimpse peak opacity from 80% to 65% at Question's request.
- Player retest pending; all other Watchfulness behavior remains as in revision 7.

## 0.1.3-watchfulness.7 — local awareness/discovery prototype, unpublished

- Replaces the tiny awareness dot with a wider, feathered pale wisp and minimum
  projected width; preserves independent movement triggers outside racial zoom.
- Adds two-second focused observation while Watchfulness and racial zoom are active,
  including stationary living agents. Brief broken silhouettes borrow actual entity
  meshes and current animation poses, with no permanent material changes.
- Conservatively tests the viewing volume against solid voxels, clips glimpses to
  that checked volume, and fails closed on missing chunks or budget exhaustion.
- Uses the engine's saved perspective projection for both admission and rendering;
  extends scoped state restoration to the new texture, culling and animation bindings.
- Adds labelled previews and bounded emission/retirement/submission/projection traces.
- Build verification is separate from pending player acceptance. No remote deployment.

## 0.1.3-dev.11 — combined local test, unpublished

- Integrates elf two-block stepping and the default-R racial hotkey with the existing
  elf/goblin corner traversal and persistent goblin Clamber stance.
- Preserves saved hotkey bindings; players using X should rebind Race Ability in Controls
  because vanilla's hand-swap action also uses X.
- Explicitly excludes the preserved, unapproved retired-dwarf migration source from compilation.
- The dev.9/dev.10 entries below describe source increments, not separately deployed packages.
- Local player acceptance remains pending. No server deployment or public release.

## 0.1.3-dev.10 — race ability hotkey default, unpublished

- The Race Ability hotkey now defaults to **R**. It defaulted to C, which vanilla already binds to
  the character inventory, so on a fresh install the press opened that dialog and never reached
  Ore-Song or goblin spit. X is not an alternative: vanilla binds it to flip hand slots, which
  reports every press as handled.
- The hotkey identifier is unchanged, so any existing rebind is kept exactly as it was. Only a
  player with no saved binding for Race Ability picks up the new default; anyone already rebound
  has to change it in Settings -> Controls, or use Restore Defaults.
- Ctrl+H Clamber is unchanged, and no retired hotkey identifier was revived.
- Local build only; in-game acceptance pending.

## 0.1.3-dev.9 — elf two-block stepping, unpublished

- Elves step up two blocks instead of one. It is automatic and stance-independent: no new toggle,
  no hotkey, and nothing to hold. Every other race, humans included, keeps one-block stepping.
- Vanilla clearance is unchanged, so a two-block ledge with a block above it still refuses the
  step, and openings too small to fit through still stop you.
- Add `ElfStepHeightOverride` (2.0). `StepHeightValue` (1.0) is now the baseline for every race
  without an override rather than a universal value; `EnableStepHeight` still turns the whole
  system off and restores each entity's own original step height, elves included.
- Existing configs pick up the elf default simply by not having the new key. A config from before
  universal stepping that tuned the old `ElfStepHeightValue` has that number carried onto
  `ElfStepHeightOverride`, where it was always meant to apply, instead of onto everyone.
- Local build only; in-game acceptance pending.

## 0.1.3-dev.8 — elf trunk corner traversal, unpublished

- Elves climbing a tree now wrap around the outside edge of the trunk instead of dropping when
  the gripped column goes diagonal, the same way goblins wrap a building corner.
- Elf climbing also picks its face by preference rather than scan order: the face already held
  wins, then the one best matching the direction of travel, so moving around a trunk no longer
  snaps back to the north face.
- Add `EnableElfCornerTraversal` and `ElfCornerGraceTicks` (6 ticks, about 0.2s). Turning it off
  restores the previous elf scan exactly, north-first face pick included. Goblin trunk climbing
  keeps using the goblin keys.
- Goblin and elf climbing now share one implementation of the scan, face scoring and corner
  window; only the list of grippable blocks differs between them. No change to goblin behaviour
  is intended.
- Local build only; in-game acceptance pending.

## 0.1.3-dev.7 — goblin outside-corner traversal, unpublished

- Climb around outside (convex) building corners instead of dropping off them. When the wall a
  goblin is holding runs out, gravity stays suspended briefly while a second scan looks at the
  four diagonal columns for the wall continuing around the corner.
- Pick the climbing face by preference rather than by scan order: the face already held wins,
  then the one best matching the direction of travel. Inside corners no longer snap the goblin
  to the north face regardless of which way it is going.
- The window suspends gravity only — it never holds a face whose block has gone — and is cleared
  on landing, so stepping away from a wall still falls immediately.
- Add `EnableGoblinCornerTraversal` and `GoblinCornerGraceTicks` (6 ticks, about 0.2s). Turning
  corner traversal off restores the previous scan exactly, north-first face pick included.
- Accepted in game on a local client; not published.

## 0.1.3-dev.4 — goblin Clamber stance and dry earth climbing, unpublished

- Add the Clamber stance on Ctrl+H (goblins only): a sticky per-player mode that gates wall
  climbing. Off by default on a new character, and kept across rejoin and death until toggled
  off. Tree trunks and vanilla ladders are never gated, and other races are unaffected.
- The stance lives on the player's watched attributes and is only ever written by the server;
  the client asks for a state and never sets race state itself.
- Climb dry earth with Clamber on: soil, packed dirt, trampled earth, dry packed dirt, bony
  soil, cob and forest floor. Sand, gravel, dirty/muddy/sludgy gravel, farmland, raw clay and
  peat stay unclimbable, and there is no all-material wildcard.
- Repair four rock entries that matched no block in 1.22.6 and so never granted climbing:
  `mossybrick-`/`lichenbrick-` (really `mossystonebricks`/`lichenstonebricks`) and
  `peatbrick-`/`refractorybrick-` (really bare `peatbrick` and plural `refractorybricks`).
  A one-time migration repairs existing configs; other customizations are left alone.
- Add `EnableGoblinClamberStance`, `EnableGoblinEarthClimbing` and `GoblinEarthClimbCodes`.
  Earth entries match a bare code or that code plus a variant, so `cob` does not also catch
  the cobblestone family.
- Local build only; in-game acceptance pending for the earth surfaces and the stance.

## 0.1.3-dev.3 — universal one-block stepping, unpublished

- Step over a full block as any race, humans included; the elf-only gate and the per-player
  step-height toggle are gone. Vanilla clearance still blocks low ceilings and tight openings.
- Retire the Ctrl+H elf toggle hotkey and the `/rfelfstepheight` command, reserving Ctrl+H
  for the planned stance control. Old saved toggles can no longer disable stepping.
- Replace `EnableElfStepHeight`/`ElfStepHeightValue`/`ElfStepHeightDefaultEnabled` with
  `EnableStepHeight`/`StepHeightValue`; a one-time migration carries a customized value across.
- Local build only; in-game acceptance pending.

## 0.1.3-dev.1 — seated Ore-Song, unpublished

- Replace the instant dwarf scan with seated, empty-hand stone contact, a settling period,
  a knock, ten seconds of listening and three seconds of recovery.
- Search loaded server terrain out to 96 blocks using a shared work budget and bounded
  chunk-summary cache. No terrain loading/generation; incomplete searches are identified.
- Play staggered mineral voices with coarse bearings, nearby enveloping sound, average
  grade harmonics and size-dependent chorus. Add optional sensory captions.
- Replace the ten legacy cues with sixteen original synthesized material voices,
  including separate gem and bismuth voices, three variations and rough/clear layers.
- Local build only; multiplayer performance and in-game audio acceptance pending.

## 0.1.2-rc.2 ? candidate, unpublished

- Remove the crop-stunting patch for the absent vanilla bellpepper asset, fixing its 1.22.6 startup error.

## 0.1.2-rc.1 ? candidate, unpublished

- Snapshot of current development for gameplay acceptance; not an approved stable release.
- Include MIT licensing for original work, credits and applicable third-party notices in packages.
- Add safe build/package commands, full source identity and immutable Release ZIPs.
- Document AI-assisted development, existing-save limitations and the development/stable release workflow.
