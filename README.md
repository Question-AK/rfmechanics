# RF Mechanics

RF Mechanics **1.10.0** for Vintage Story **1.22.6**.

Adds Halflings and Gnomes: halflings run on appetite states, hearth meals and quiet feet, and gnomes play tricks paid
from a charm. Also carries Frog wading, charged jumps, water hydration and Bog stance; Half-Giant reach, empty-hand
quarrying, creature carrying and throwing, and rock pulling; Dwarf Stonebrace; Goblin dark scouting and free-hand
Clamber; Orc Rend; and race handbook pages, one per race under a Races tab. Retains every earlier mechanic: Half-Giant stepping, wading, swimming
and camera memory, Orc mechanics, Elf Watchfulness, climbing/stepping and redwood trunk support. See CHANGELOG.md. Half-Giant multiplayer, redwood gameplay and armor interaction checks remain limited; the
detailed notes below retain their original prototype context.

Movement settings in `ModConfig/rfmechanics.json` (step height, Half-Giant water and Frog wading) are not synced
from the server; keep them the same on the server and every client. The defaults already match.

The Chunk Scar diagnostic (`/rfscar`) is a passive data collector with no gameplay consumer.
Since 1.4.0, `ChunkScarTrackingEnabled` defaults to `false`, so new breaks are no longer recorded;
existing saved counters and `/rfscar`'s read subcommands are unaffected.

Admin command `/rfresetlevels <player> <oldrace> [confirm]` (controlserver, Almanac): after a race change, lists the
Almanac levels that still equal the old race's start level and, with `confirm`, lowers them to the higher of the
present race's and the class's start level. Earned levels above the old start stay. A level earned to exactly the
old start level cannot be told apart and is lowered too. Off with `EnableRaceLevelResetCommand=false`.

With Race Framework 1.1.0, which removes the dwarf subrace classes, saved `rf-mountain-dwarf` and
`rf-hill-dwarf` characters migrate to `commoner` at login without replacing their race model, inventory or gear.

Brief racial messages use one noninteractive fading line, distinct race colors and
built-in fonts. Goblin rot consumption/repair and Clamber, Elf Watchfulness/woodland
movement, Dwarf mining-depth milestones, and Orc scent/Mending/Frenzy use confirmed
outcomes and restrained transitions. No panel or counter. Oresong is unchanged.
Messages are localized in assets/rfmechanics/lang/en.json. EnableRacialFeedback
controls these new lines. Rapid stance changes replace the previous line, with no
historical queue. Passive messages yield to deliberate actions. Blood pursuit shares the line so simultaneous Orc messages cannot overlap.

Dwarf lines follow the depth fraction already used by the mining curve and
Stonebrace, measured down from the worldgen surface above the mined block (not sea level)
over `DwarfStonebraceFullDepthBlocks` (default 64): 25%, 50%, 75%, i.e. 16, 32 and 48
blocks under the ground by default. They require breaking stone/ore,
only the deepest newly reached band is announced, at most once per band per life/join.
These are depth fractions, not a claim of a 25/50/75% speed bonus.

A red haze shows around an orc while Mending heals.
A pale haze shows while Frenzy runs.
EnableHaze and the other Haze* settings set range, opacity, size, lifetime, density, colors and wind.

Frenzy begins below 25% satiety (FrenzySatietyGate, changed from 50% in 1.4.0) and
reaches its 25% maximum at 0%. Below FrenzyDebtSatietyThreshold (25%) it spends
FrenzyProteinPerGameHour × MaxSaturation protein per game hour of sprinting. Walking
costs FrenzyWalkingDebtMultiplier (35%) of that; standing costs nothing. The gate and
FrenzyDebtSatietyThreshold now coincide at 25% by default, so there is no longer a
free-speed band above the cost threshold. New FrenzyResponseExponent=1.5 and
FrenzyResponseWriteThreshold=0.0025 replace the old saved cubic curve/write threshold
without editing installed configuration. Gate, maximum and cost settings remain
active. Updates are normally every 500 ms, not every frame.

| Food | Speed bonus | Sprint protein/game-hour | Walk protein/game-hour |
| --- | --- | --- | --- |
| 25% | 0% | 0 | 0 |
| 20% | 2.24% | 0.05 | 0.0175 |
| 15% | 6.32% | 0.05 | 0.0175 |
| 12.5% | 8.84% | 0.05 | 0.0175 |
| 10% | 11.62% | 0.05 | 0.0175 |
| 5% | 17.89% | 0.05 | 0.0175 |
| 0% | 25% | 0.05 | 0.0175 |

Protein costs are fractions of MaxSaturation at default settings and assume the benefit
is available throughout qualifying movement. Ordinary starvation/Burn costs still apply.
Sprinting and walking count only with input and measured displacement aligned
with intended travel at both sample endpoints. Blocked input, riding, swimming,
climbing, flying, airborne motion, hurt/knockback, vanilla agent repulsion, stale intervals and detected
teleports are excluded. Teleport version changes reject even short same-dimension
teleports between samples; push/knockback observations provide a 1.5-second grace. This conservative rule may undercount obstacle-rich movement;
unrecognised external mod pushes concurrent with aligned input remain a limitation.

Pursuit retains its configured 35% Frenzy/pursuit combined cap.
BurnProteinPerHp changed in 1.4.0 (0.005 -> 0.03) and can dominate costs. Burn now
starts once health falls below BurnHealthFracStart (50%, a new key replacing the
removed BurnActivationHealthFracGap) and stops once healing brings health back to
that fraction; there is no separate stop hysteresis.
/rfband dump reports band, size, protein fraction and the Burn/Frenzy/Blooded state;
it does not report exertion or the Frenzy protein rate. Read-only diagnostics do
not replace player observation.

Orc Rend (1.4.0): hold Race Ability at a fresh carcass (dead no more than
RendFreshMinutes game-minutes, converted at the calendar's own speed) within
RendReach blocks to rend it, consuming the carcass and crediting its Protein
satiety directly instead of leaving it to the knife. `EnableRend` gates the whole
feature (default true); `RendHoldSeconds` (1.5) is the hold time, `RendSaturationFactor`
(1.0) and `RendMaxSaturation` (1500) scale and cap the credited satiety, and
`RendMeatKeptFraction` (0) is the share left behind for manual harvesting. The
carcass's alive collision-box volume sorts it into a band: `RendLeanMaxVolume` (0.35)
and `RendStandardMaxVolume` (2.1) are the Lean/Standard/Bulky cutoffs (chicken, hare,
raccoon and fox are Lean; boar, deer, wolf, sheep, sun bear and the brown and black
bear are Standard; moose, muskox and the polar bear are Bulky), and Bulky carcasses
refuse rending.

Orc Rend blood (1.4.1): a rend now spawns a server-side blood burst and leaves blood
decals on the ground and nearby low walls, both scaled to the carcass's collision
volume against `RendStandardMaxVolume`. `EnableRendBloodBurst` gates the particle
burst and `EnableRendBloodDecals` gates the decals (small game below
`RendBloodDecalMinScale` leaves no marks, and decals fade after a number of in-game
days or wash off with a watering can); `EnableRendSplatterSound` plays the Downed
mod's splatter sound for large enough carcasses (no vanilla slash sound plays).
`RendBloodDecalRedShare` (0.67) is the share of marks that are red splatter covering the
block face; the rest are the small pale marks.
`/rfrend decals clear [radius]` removes this mod's own decals around the caller.

Orc Blooded (1.4.0): a successful rend starts a `RendBloodedMinutes` (10) window.
While it runs, `HazeBloodedDensity` (0 by default, no haze) can layer the same red haze Burn uses, plus a
dripping-blood particle (`HazeBloodDripColorRgb` [140, 10, 10], `HazeBloodDripLifeSeconds`
0.8, `HazeBloodDripDensity` 1.5) that Burn does not have. Other orcs' Hunt can pick up
a Blooded player as a blood source the same way it picks up a bleeding creature.
`OrcTuningRevision` is the migration counter that carries `FrenzySatietyGate` and
`BurnProteinPerHp` from their old defaults to the 1.4.0 values on existing configs
without touching a hand-tuned value; it only runs once per config. `/rfband dump` now
also reports `blooded=` and `bloodedSecondsLeft=`.

Future direction only: a sharp/vivid Frenzy screen effect, preserving learned scent
colors/shapes, a clear center, smooth recovery and compatibility with smell-focus
fade. The engine has PsychedelicStrength shader plumbing worth investigating later;
no screen shader, color grading or psychedelic behavior is added here.

Orc natural skin uses the complete vanilla tin-bronze lamellar Tier 2 profile,
from every direction, regardless of clothing or armor. All Orcs have this passive
perk by default. Armor interaction gameplay testing is deferred. Normal equipment
and shields resolve first, then one natural layer. Standard 8 HP tier-2 wolf damage
becomes approximately 2.094 HP before other mitigation. Tier is not a
percentage: .6 flat, .77 relative with vanilla weapon-tier losses apply.

Entity/unknown-source blunt, piercing and slashing attacks qualify; attacks caused by
another player, other damage types, environmental sources and duration-bearing damage
bypass protection.
Source-less physical ticks that vanilla recreates without duration also qualify.
Mods bypassing vanilla health delegates require separate compatibility testing.

Orc bracing, its Race Ability binding, food drain, recovery, HUD and announcements
are retired. Prior prototype history is preserved for future Dwarf consideration,
not enabled for Dwarves. The inert `EnableOrcBracing` and `EnableOrcWildAnimalResist`
settings were removed in 1.4.0. EnableOrcNaturalProtection still controls skin. No player-config migration is needed.
The old health-dependent wild-animal protection remains retired.

Use `/rfskin` for a short current-state and last-hit report; `/rfband dump` does not include it.
Run `./Verify-OrcSkin.ps1`, `./Verify-RacialFeedback.ps1` and the existing
`./Build.ps1 -Configuration Release -ReleaseCandidate` package workflow.
Gameplay acceptance remains a player check.

Retained Orc smell **0.1.3-orchunt.2** behavior:
Orc Ctrl+H (saved stance rebind retained) enables all scent visuals. The first whiff
arrives on the next 50 ms sample. Moving/sprinting gives occasional whiffs; stopping
or sitting automatically builds concentration in four seconds, extending base range
from 20 to 64 blocks. Body size scales range 0.7-1.2, capped at 64. Sneaking/slow
movement below 1.5 blocks/s can build partial focus. Smell uses no Race Ability input;
Orc Race Ability is currently unassigned.

Standing/sitting also fades the surrounding world over six seconds, to maximum 0.90
ambient weight. Scent shaders keep their own color/alpha so they remain readable.
Moving eases concentration down over up to two seconds and restores vision over up
to one second. Stance off resets concentration and stops all scent emission and vision
returns within one second. Stance remains
session-only. Death/race exit/world exit clear the effect.

New tuning: OrcFocusFadeSeconds=6, OrcFocusMaximumDarkness=0.90,
OrcFocusVisionRecoverySeconds=1, OrcFocusRecoverySeconds=2,
OrcSlowFocusLevel=0.35, OrcSlowFocusMaxSpeed=1.5, OrcSmellSourceLimit=12 (cap 16).
Existing OrcDeepFocusSeconds=4, OrcPassiveRange=20, OrcDeepRange=64,
OrcWhiffIntervalSeconds=4 and OrcWhiffDurationSeconds=0.65 remain adjustable.
Moving whiffs repeat every 3.4-4.6 seconds; concentration lengthens/joins them into
continuous scent from 75% focus.
No configuration migration or save change is needed.

Pursuit physics/acknowledgement, blood adapters and tuning are unchanged: server-owned
actual bleeding detection, 40-block radius, six-second ramp to +20%, two-second grace,
three-second decay and +35% combined Frenzy/pursuit cap. Blood visuals now require
stance; the physical benefit and brief engagement impression do not. Target swimming
still interrupts eligibility until it surfaces bleeding. Orc swimming is separate.
Diet still has neither BloodTrail nor The Hunter: blood gameplay cannot be tested
there without a separately authorized provider setup. No dependency/profile expansion.

Distinct scent shapes, body-size differences and close-range blood direction are
preserved. Terrain remains unresolved: no scent obstruction/attenuation through walls.
The source limit is raised to 12 for crowded scenes; scans remain bounded at 256 visits,
64 candidates, with particle-setting limits. `.rfhunttest` reports
stance, resting/sitting, measured speed, concentration, darkness and real blood status;
it does not create bleeding or identify targets in ordinary gameplay.

Retained Watchfulness trial: elf Ctrl+H enables the stance.
Hold Race Ability (default R, existing rebind retained) and observe a living agent
near the centre for two seconds for a 1.05-second broken glimpse of its animated shape,
with peak opacity 30% before texture, band and fade masks. Fade-in is 0.08 seconds;
the smooth fade-out lasts 0.45 seconds.
Leaves permit detection; solid occupied voxels conservatively suppress the full effect.
Looking away fades a glimpse within 0.36 seconds. Continued viewing never repeats it:
leave the wider attention area for 0.3 seconds, then observe again for two seconds.
Releasing/re-holding zoom alone does not rearm it. No hearing, night-vision or goblin Clamber changes.

Client commands (dot prefix), all refused with one line unless the server sets `ElfWatchDebugCommands=true` (default false): `.rfwatchtest` is moving-target testing only;
`.rfwatchpreview` arms synthetic awareness at 10/25/38 metres; `.rfwatchglimpse`
arms a real focused-target glimpse with observation time and look-away gate skipped once. Close chat
within ten seconds; hold racial zoom for the glimpse. Previews are not normal
detection validation. Commands write bounded rendering traces to the client log.
Visual tuning commands for the Elf watchfulness effect, client only and gated by the same `ElfWatchDebugCommands`: `.rfwispreload` re-reads the look file;
`.rfwisppreset <name>` switches preset; `.rfwispspawn [n]` puts 1–64 ambient wisps 6–12 blocks
ahead (stance needed); `.rfwispstats` shows wisp counts and frame timings over 120 frames;
`.rfwispforce season <spring|summer|autumn|winter|off> | moon <0..1|off> | patience <0..1|off> | clear`
overrides the inputs until you leave the world.
Every wisp, cue and glimpse colour, size, fade and motion number lives in `assets/rfmechanics/config/elfwisps.json`
(presets `default` and `bright`); edit it in a folder mod and run `.rfwispreload` to see the change.
New keys: `awarenessLoopSeconds`, `awarenessLoopSize`, `awarenessHoverHeight`,
`awarenessHoverMin`, `awarenessHoverMax`, `awarenessAckSeconds`, `awarenessAckBrighten`, `awarenessAckDip`
and `chimeSounds`; `awarenessOrbit`, `awarenessFlightMax`, `wispSeekerFigureSeconds`,
`wispSeekerFigureLobe` and `chimeSound` are gone.
Disable with Ctrl+H, or `EnableElfWatchfulness=false` in existing config and relaunch.
Default radius 40, movement cooldown independently 5–15 seconds per target,
`WatchfulnessObservationSeconds=3` (falling to `ElfPatienceObservationSeconds=1` at full patience). Visual acceptance and performance are unverified.

**Summary:** Race-specific abilities and survival mechanics, from elven climbing and dwarven Ore-Song to orc bulk, goblin scavenging, frog wading, halfling appetite and gnome tricks.

### Development and AI use

**I've been a developer for about five years, and for the last two years I've worked closely with advanced AI models.** C# is a language I have much less experience with, so I use LLM coding tools to supplement my knowledge of the language and Vintage Story's modding API.

That includes generating and explaining code, researching implementation options, investigating errors and helping with documentation. AI has a substantial role in this project's development. I choose what goes into the mod, playtest as development progresses, and handle release decisions and maintenance. That does not mean every situation has been tested. The source is available for anyone who wants to inspect it, contribute or make their own version.

### What it does

RF Mechanics is the gameplay companion to Race Framework. It gives races different ways to explore, gather and survive.

- **Every race, including humans:** step up a full block without jumping — two for elves. Low ceilings and openings too small to fit through still stop you.
- **Dwarves:** cannot be knocked back. They mine faster the deeper they go, measured from the ground above them (depth gives no extra ore), **Stonebrace** on Race Stance (default Ctrl+H) against physical attacks underground, out of sunlight (it cannot be taken while the sun is on you; its 0.60 cap is of the stance alone, and the racial blunt/crushing trait factors and armour apply separately; while braced they will not walk off an edge of two blocks or more (`DwarfSureFootMinDrop`), though they can still jump), plus **Ore-Song**. Sit beside stone or ore, empty your main hand, and press Race Ability (default R) while aiming at a wall within two blocks. Settle, knock, and listen: a low stone hum, then one voice at a time from its bearing and distance, closed by a single knock. Which voice belongs to which mineral is for the Dwarf to learn by digging; the mod never names one. Standing or moving ends the listen. Placed ore sings too. **Forge-hands** let them hold hot metal up to bronze heat bare-handed, though the crafting grid still refuses it. With Hydrate or Diedrate, thirst runs faster in open sun. Unstable rock overhead creaks, louder as it nears failure. While they hold Stonebrace underground, and for a few seconds after, stone-sense shows a warm fog trail along the floor toward the way they came in from open sky. Ore-Song reaches further the deeper the wall. Dwarves who knock near each other within a few seconds listen together, hear more voices, and hear each other's lines a fifth up at half volume. The client chat command `.oresongtest` (`.oresongtest list` first) auditions voices and notes for tuning and may print numbers; it is off unless the server sets `EnableOreSongTestCommand`. Footsteps fall heavy, and a hit that fails to move them lands with a thud and a puff of dust. **Calm the stone:** sneak and hold right-click with a hammer on unstable rock or cracked rock to leave it as a chiseled block that will not fall (needs chiseling enabled in the world). With Almanac, a Dwarf starts at a higher Metallurgy and Mining rank.
- **Elves:** step up two blocks rather than one (always on, no key to press), move through branchy leaves, climb living and log-grown trunks (carried around the outside edge rather than dropped), gain tree-proximity movement, reduced fall damage, leaf gathering, zoom, and 15% lower hunger. Elf mechanics added in 1.9.0:
  - **Tree song:** in the Watchfulness stance, with an empty hand, sneak and hold right-click on a living trunk and the tree gives up a log; a standing hold marks a log, and a second hold aimed at a free spot near it moves the log there while the tree stays joined (the reach and the logs a tree gives or moves per day grow with its size and the season, see the 1.9.0-dev.4 changelog); a standing hold on a young crop or sapling sings it forward. No axe is needed or damaged, and the tree is not felled. A tree shows a bark scar while it recovers, and each tree gives only so many logs per day before it needs rest. Outside the stance, placement is ordinary. The song ends cleanly if the singer dies, logs off, lets go or the trunk is felled. A soft looping voice follows the singer within hearing range, its pitch following the season; two Elves singing close together sing a fifth apart and each hold for a shorter time.
  - **Animal calm:** animals notice an Elf at a fraction of the usual range until the Elf wounds a creature; the calm then breaks for `ElfCalmBreakSeconds` after the last wound, even across a relog or death (a server restart forgets it). Calm also lends companions within `ElfCalmShareRadius` a smaller share.
  - **Cardinal sense:** the bar is gone. Server-configured spot keys: `EnableElfCardinalSense` (off by default), `ElfSenseTargetX`, `ElfSenseTargetZ`.
  - **Leaf rustle:** moving through branchy leaves gives a soft rustle and a few leaf flecks, heard nearby. An Elf's steps on logs and leaves are quiet to others.
  - **Start levels:** a new Elf starts with Foraging 5, Ranged 5 and Arcana 1 (`RaceStartLevels`).
  - **Race Framework 1.5.0 traits:** better bow handling and steadier aim, a longer fishing cast, a slower crossbow, poor mining speed. Elves no longer lose ore.

  Elf config keys (key, default: effect). The server's config applies to every key marked server; keys marked client are read from each player's own config file. Server keys sent to every client on join in the `rfmechanics:elf-watch-v1` packet are marked "server, in packet"; a client's own file is ignored for them.
  - Watchfulness (server, in packet): `EnableElfWatchfulness` (true), `WatchfulnessRadius` (40), `WatchfulnessCooldownMinimumSeconds` (5), `WatchfulnessCooldownMaximumSeconds` (15), `WatchfulnessMinimumSpeed` (0.2), `WatchfulnessObservationSeconds` (3), `WatchfulnessGlimpseCap` (2), `ElfGlimpseBaseLife` (2.5): glimpse life in seconds, `ElfSenseHideRadius` (3), `EnableElfSeasonFeel` (true; also in the stage 1 list).
  - Patience (server, in packet): `EnableElfPatience` (true), `ElfPatienceSeconds` (120), `ElfPatienceMaxRadius` (128), `ElfPatienceMaxGlimpses` (12), `ElfPatienceObservationSeconds` (1): aim time for an outline at full patience, `ElfPatienceGlimpseLifeMult` (2.0), `EnableElfPatienceWhileMoving` (true), `ElfPatienceSittingSeconds` (30).
  - Moon (server, in packet): `EnableElfMoon` (true), `ElfMoonFullBrightness` (1.6), `ElfMoonFullGlimpseLife` (1.5).
  - Foresight (server, in packet): `EnableElfForesight` (true), `ElfForesightRainHours` (12), `ElfForesightStormDays` (2). `ElfWispRainForesight` (true) and `ElfWispRainForesightHours` (24): Elf: subtle sign of coming rain; hours of lead.
  - Visual tuning for the Elf watchfulness effect (server, in packet): `EnableElfAmbientWisps` (true), `ElfAmbientWispIntervalMin` (3), `ElfAmbientWispIntervalMax` (6), `ElfAmbientWispMax` (4), `ElfAmbientWispMinRange` (6), `ElfAmbientWispMaxRange` (24), `ElfWispBaseCount` (3), `ElfWispSeasonCountSpring` (3.0), `ElfWispSeasonCountSummer` (2.1), `ElfWispSeasonCountAutumn` (1.2), `ElfWispSeasonCountWinter` (0.25), `ElfWispPatienceCountMax` (2.0), `ElfWispMoonCountMax` (1.5), `ElfWispDayCountFactor` (0.35), `ElfWispMaxCountSpring` (24), `ElfWispMaxCountSummer` (20), `ElfWispMaxCountAutumn` (16), `ElfWispMaxCountWinter` (13), `ElfWispLightCountSpring` (8), `ElfWispLightCountSummer` (6), `ElfWispLightCountAutumn` (5), `ElfWispLightCountWinter` (3), `ElfWispLightChanceSpring` (1.0), `ElfWispLightChanceSummer` (0.65), `ElfWispLightChanceAutumn` (0.35), `ElfWispLightChanceWinter` (0), `ElfWispLightRadiusMinSpring` (4), `ElfWispLightRadiusMaxSpring` (6), `ElfWispLightRadiusMinSummer` (3), `ElfWispLightRadiusMaxSummer` (4), `ElfWispLightRadiusMinAutumn` (1.5), `ElfWispLightRadiusMaxAutumn` (2.5), `ElfWispLightRadiusMinWinter` (0), `ElfWispLightRadiusMaxWinter` (0), `ElfWispSeekerRange` (32): how far a creature seeker looks, `ElfWispSeekerMax` (4): most creature seekers at once, `ElfWispLanternChanceSpring` (1.0), `ElfWispLanternChanceSummer` (0.6), `ElfWispLanternChanceAutumn` (0.3), `ElfWispLanternChanceWinter` (0.1): chance per 10 s of walking at full patience that a wisp becomes the walking lantern, `ElfWispLanternLightRadiusSpring` (5), `ElfWispLanternLightRadiusSummer` (4.5), `ElfWispLanternLightRadiusAutumn` (3.5), `ElfWispLanternLightRadiusWinter` (3), `ElfWispFollowLag` (0.15): still accepted, no longer used.
  - Debug commands (server, in packet): `ElfWatchDebugCommands` (false): allows the `.rfwatch*` and `.rfwisp*` test commands; off, each refuses with one line.
  - Cardinal sense (server, not in this packet; `EnableElfCardinalSense` reaches clients in its own packet): `EnableElfCardinalSense` (false), `ElfSenseTargetX` (0), `ElfSenseTargetZ` (0).
  - Client only: `WatchfulnessDiagnostics` (false), `EnableElfWispRedesign` (true): look only, false draws the 1.9.0-dev.5 look; `ElfWispChimes` (true): soft chimes for the Elf watchfulness effect, heard only by you; `EnableElfPatienceSign` (true), `ElfPatienceSignMaxAlpha` (0.35), `ElfPatienceSignFadeSeconds` (1.0), `ElfPatienceExhaleVolume` (0.3).
  - `EnableElfCalm` (true): animal calm. `ElfCalmBreakSeconds` (300): calm breaks this long after the last wound. `ElfCalmShareRadius` (8): blocks within which companions share the calm. `ElfCalmShareValue` (-0.6): the share lent to them. `EnableElfCalmFleeStop` (true) and `ElfCalmFleeStopMargin` (2): a creature fleeing a calm Elf stops once it is past the Elf's calm notice range plus this many blocks.
  - `EnableElfTreeSong` (true): tree song (renamed from `EnableElfWoodHarvest`). `ElfSongSeconds` (10): hold time (replaces `ElfWoodHarvestSeconds`, a different meaning; the old 3.0 is not carried). `ElfSongSpringFactor` (0.75), `ElfSongSummerFactor` (1.0), `ElfSongAutumnFactor` (1.0), `ElfSongWinterFactor` (1.5): hold-time multipliers by season. `ElfWoodHarvestMinTreeBlocks`, `ElfWoodHarvestTreeDays`, `ElfWoodHarvestChunkBudget`, `ElfWoodHarvestChunkRecoverDays`, `ElfWoodHarvestWinterPause` keep their meaning and defaults.
  - `EnableElfSongVoice` (true): song voice, on the server (packets) and each client (playback). `ElfSongHearRange` (16): blocks. `ElfSongVolume` (0.25). `ElfSongSpringSemitones` (2), `ElfSongSummerSemitones` (0), `ElfSongAutumnSemitones` (-2), `ElfSongWinterSemitones` (-4): pitch by season. `ElfSongChoirRange` (8): blocks within which a second singer joins. `ElfSongHarmonySemitones` (7): the second voice's lift. `ElfSongChoirHoldFactor` (0.75): hold-time factor for each choir singer.
  - More tree song keys (server): `ElfSongStanceOnly` (true), `EnableElfMoveSong` (true), `ElfMoveSongMarkSeconds` (60), `ElfMoveSongMarkSongSeconds` (2), `ElfMoveSongMoveSongSeconds` (5), `ElfMoveSongPlacedReachSpring` (64), `ElfMoveSongPlacedReachSummer` (24), `ElfMoveSongPlacedReachAutumn` (12), `ElfMoveSongPlacedReachWinter` (4), `EnableElfGrowthSong` (true), `ElfGrowthSongSaplingHours` (24), `ElfGrowthSongCooldownDays` (1), `EnableElfFutileSongSign` (true), `EnableElfSongPlaceGuard` (true), `ElfSongPlaceGuardSeconds` (0.5), `EnableElfLivingLogs` (true), `EnableElfSongScaling` (true), `ElfSongScaleRefLogs` (60), `ElfSongScaleCapLogs` (600), `ElfSongReachBase` (1.5), `ElfSongReachMax` (6), `ElfSongLogsPerDayBase` (4), `ElfSongLogsPerDayMax` (16), `ElfSongScaleSpring` (1.5), `ElfSongScaleSummer` (1.0), `ElfSongScaleAutumn` (0.75), `ElfSongScaleWinter` (0.5), `ElfSongBudgetWindowHours` (24). Client drawing and playback: `EnableElfSongSign` (true), `ElfSongSignShimmerRadius` (12), `ElfSongUsePlayerVoice` (true), `ElfSongNoteSeconds` (0.8), `EnableElfSongFlow` (true).
  - Move song reach: a grown log moves within its tree's song-scaling reach, on distance alone. A placed log moves within `ElfMoveSongPlacedReachSpring/Summer/Autumn/Winter` of the season at the log (the season song scaling reads, so always the summer value with `EnableElfSeasonFeel` off); a value below 1 uses 1, and neither `ElfSongReachMax` nor `ReachLimit` caps it.
  - Other Elf keys, each read where its feature runs (zoom and bow aim on the client, the rest on the server): `ElfTraitCode` ("rf-elf-positive"), `EnableElfHungerDrainReduction` (true), `ElfHungerRateMult` (0.85), `EnableElfCornerTraversal` (true), `ElfCornerGraceTicks` (6), `EnableElfZoom` (true), `ElfZoomFovMult` (0.5), `ElfZoomTransitionMs` (400), `ElfZoomEngageDelayMs` (250), `EnableElfZoomAimFix` (true), `ElfZoomInTransitionMs` (700), `EnableElfLogRotate` (true), `EnableElfBowAim` (true), `ElfBowAimSway` (0.1), `ElfBowTireDelayMult` (3.0), `ElfBowTiredSway` (1.0), `ElfIdentityTickInterval` (2.0), `ElfStepHeightOverride` (2.0), `EnableElfLeafGathering` (true), `EnableElfCalmSitting` (true), `ElfCalmSittingRange` (1.0), `ElfCalmIgnoredBy` (a list of creature codes that ignore the calm). `ElfStepHeightValue` is legacy and kept only so old configs load.
  - `EnableElfSeasonFeel` (true): season pitch, hold factor and tint; off uses the summer values.
  - `EnableElfLeafRustle` (true): leaf rustle. `ElfLeafRustleSeconds` (0.6): minimum gap between rustles.
  - `EnableElfTreeSilentSteps` (true): quiet steps on logs and leaves.
  - Removed: `EnableElfWoodHarvest`, `ElfWoodHarvestSeconds`, `ElfWoodHarvestDurability`, `ElfHarvestYieldPoor`, `ElfHarvestYieldFull`.
- **Orcs:** keep your protein bar up to grow to Standard; only rending a fresh kill makes you Bulky, and Bulky fades without more rends. Frenzy starts on blood (your own hit, or something bleeding nearby) and gives a sprint burst that burns the hunger bar. Mending heals fast at low health and spends the hunger bar. A bare chest gives thicker skin as you grow, fists hit harder as you grow, and Rend (hold Race Ability on a fresh carcass for about a breath) feeds you by the size of the body. Hold scent to locate creatures: walking retains a weaker partial sense, while standing still builds full quality. Tap Race Ability for a roar that nearby players hear and that can start Frenzy in nearby Orcs. Two or more Orcs can rend one kill, and the largest gets the full meal; a carcass stays for others only when another Orc is near at the first rend. One Orc at a time can earn Da Biggest by rending a grizzly-sized beast or larger as a Bulky Orc, and a kill never moves the title. The holder has more health and a heavier run than a Bulky Orc. An Orc no longer burns food faster than a Human; the big stomach stays.
- **Goblins:** eat rot to build an aura that accelerates nearby food spoilage, earn spit charges, and show the aura as a dark haze, as wide as its reach, and the spit charges as quick flies. Direct sun withers the aura and its haze faster, and a faint grey steam rises from a Goblin in direct sun, thicker once it sizzles; a sizzling Goblin's spit charges dry away slowly. Race Ability (default R) spends a charge to repair a damaged placed block or, with a melee weapon in hand, to coat the blade. A coat lasts a few hits and drips from the blade, and a coat with hits left takes no more spit; stabbing a coated blade into dirt, sand or gravel with Race Ability wipes off one hit of the coat; a coated hit festers its target, which heals at half rate for a time (a coated weapon thrown with Combat Overhaul that hits spends one coat use and marks the same way, and a marked creature that flees runs slower), and a dagger drop strike after a fall hits creatures harder. With Combat Overhaul, a dagger hit gives the Goblin and nearby Goblins a short burst of speed (the largest speed bonus applies, they never add), and a hit in the dark reveals the Goblin for a shorter time. A Goblin struck by a creature or player skitters in a short burst of speed, then must rest; falls, hunger and poison do not set it off. A Goblin hunted by a beast runs faster for a short while unless it started the fight. Holding Race Ability on a small dead creature eats it whole and leaves one bone on the ground, which it cannot pick up for a moment. A dagger hit made in mid-air after a fall also counts as a drop strike. Foxes, raccoons and similar small animals are more likely to fight back against a Goblin who hurts them. Goblins tunnel, take less fall damage, mine stone/Ore at 0.4x (ruin clutter at normal speed) and resist poison. Trees, rock and dry earth (soil, packed dirt, bony soil, cob, forest floor) need the Clamber stance on Ctrl+H, which starts off and stays as you leave it. Clamber climbing needs free hands, and a dagger in a hand counts as free. In the Clamber stance, gripping a wall, Race Ability leaps off the wall toward where you look; leaps need a rest, a dagger hit soon after one counts as a drop strike, and a ceiling cannot be pushed off; sneaking in the stance steps you down a one-block drop. In darkness, drifters, shivers and bowtorn notice a goblin later, the aura strengthens dark healing and dark stealth, and in the dark a goblin sneaks almost as fast as it walks and crawls faster. Darkvision is optional and disabled by default.
- **Half-Giants:** step up 2.1 blocks, wade and breathe in deeper water, and work at a longer reach. With an empty hand they quarry natural rock faster, pull single rocks loose, and carry animals or drifters with Race Ability. Hold right-click to throw a carried creature or rock; hold longer for a stronger throw.
- **Frogs:** wade through water a block deep instead of swimming, at about 0.8x their walking speed, stirring up no silt and leaving fish calm. While sprinting, hold Race Ability (default R) and let go for a running jump; Sneak and hold Space for a crouch jump about twice as far. With Hydrate or Diedrate, wading or swimming in fresh water refills thirst, and drinking fresh water costs no hunger but hydrates only half as much as usual. **Bog** on Race Stance (default Ctrl+H) makes you slow, stops sprinting, and lets prey notice you later while you keep still; keep still long enough and your body fades and takes on the colour of the ground, hiding your name tag, and creeping while sneaking keeps that hiding instead of undoing it. With Abyssal Depths, the first pressure band (about 21 to 40 blocks of water) hurts a Frog a quarter as much.
- **Halflings:** (needs Race Framework 1.3 and Racial Equality Expanded) run on their stomach and are Hungry, Fed or Well-Fed depending on their nutrition. Hungry costs health and Slow Tox tolerance, makes their feet thud for everyone nearby, and makes their stomach growl around mealtimes. Well-Fed gives extra health, warmth and tolerance. Barefoot, they walk a little faster, animals notice a barefoot Well-Fed halfling later, and their steps make no sound at all for anyone. Eating near a hearth (a lit firepit or similar heat source) feeds them properly, while eating away from one feeds them less. Holding Race Ability (default R) on a bowl of food packs it as a lunch that spoils more slowly. The toggles and values are `Halfling*` config keys.
- **Gnomes:** (needs Race Framework 1.3 and Racial Equality Expanded) play tricks paid for with durability from a charm, a simple necklace worn in a character slot or held in the left hand (the charm needs Can Jewelry and Can Jewelry Adornments on the server). Tap Race Ability (default R) to perform the selected trick and hold it to open the trick grid. Noise plays a chosen sound at an aimed spot that nearby players can hear, and False Wall raises a wall that looks like nearby blocks, looks faint and see-through to gnomes, lets them walk through, and collapses in smoke with one hit from anyone else. The toggles and values are `Gnome*` config keys.

Elf attunement and goblin digging/spit-packed material conversion are not active mechanics. Mechanics and balance values are configurable; development and in-game acceptance are ongoing.

### Installation

For the standard setup, install Race Framework 1.6.0-dev.1 or later and its dependencies, then RF Mechanics on both server and client. Halflings and Gnomes also need Racial Equality Expanded. The gnome charm needs Can Jewelry and Can Jewelry Adornments on the server. Mechanics activate through the relevant race traits. Look for the race ability binding in the game's Controls menu.

Diet Setup 1.6 is an optional companion for race-specific food rules, and it adds the halfling diet.

With DodgeMaster installed, only races in `GoblinDodgeRaces` (Goblin, Elf by default) can dodge.

### Existing worlds — untested

I have not tested adding this mod to an existing world. No new-world requirement is currently known, but compatibility is not guaranteed.

**Installing on an existing save is at your own risk. I am not responsible for problems, lost progress or save damage resulting from doing so.** Make a full backup and test on a separate copy first. Keep the original backup: removing the mod does not necessarily undo saved changes.

RF Mechanics saves character state and can change food freshness and repaired objects. Uninstalling does not restore those changes. Custom blocks already present in a save also depend on the mod's definitions.

### Ideas for future updates

These are directions I would like to explore, subject to design work and playtesting:

- **Goblin reclamation:** recovering useful parts from worn-out tools, damaged objects and picked-over ruins.
- **Dwarven hearths and feasts:** making settled homes and shared meals part of dwarven life.
- **Elven cultivation:** selecting and growing plants across generations.
- **Gnomish mechanisms:** compact devices, traps, timers and controls.
- **Life around water:** wetlands and fishing for Frogs; diving and underwater exploration for Merpeople.
- **Dragon-kin windworks:** capturing wind power and building around exposed terrain.

These are not features in the current download or promises for the next update. More work on existing mechanics will continue alongside new features and races.

### Source, permissions and credits

Original work is MIT-licensed. Forks, modifications and contributions are welcome; retain the included copyright and license notices. Vintage Story-derived textures and sound material remain under Anego Studios' applicable terms. See the included third-party notices for the details.

Thanks to **Fuami's Spyglass** for the FOV implementation reference, **123Gurkensalat's Scaffolding** for climbing/collision research, **Algorytmiczny's More Bugs** for rot-fly inspiration, **SaltyWater's Charged Jump** for Frog jump inspiration, and **Xandu and El_Neuman's xSkills work** for mechanics references. Thanks also to **Anego Studios** for Vintage Story and its modding tools. Detailed attribution is included with the mod.

[Source code](https://github.com/Question-AK/rfmechanics) · [Report a problem](https://github.com/Question-AK/rfmechanics/issues)


## Build and contribute

Use `Build.ps1` to build/package locally without installing. See [RELEASING.md](RELEASING.md) for development branches, clean candidate builds, testing and the explicit publication gate. Original work is MIT; retain the [third-party notices](THIRD_PARTY_NOTICES.md).
