# Ralph loop log

One entry per pass, newest last. What each pass scored, built, checked and left open. Nothing here is a playtest
result.

## Pass 0 (27 Nov 2026): setting up

- Wrote the checklist and the scale (`README.md`), and how the runtime is compiled in the cloud (`compile-check.md`).
- Scored the game from the code: clear goal 7, understandable 6, aesthetics 6, gameplay 6, unlockables 2, all-round 5
  (`scorecard.md`, pass 0).
- The biggest gap was the unlockables line. Part B section 5 asks for Balatro-style goal unlocks and the game had
  none. The prize envelopes open only after ante 9, while a new player is expected to die around ante 3 or 4, and
  nothing inside them changes the game yet.

## Pass 1 (27 Nov 2026): goal unlocks

**Gap closed:** there was nothing to unlock, so no run changed what later runs could be.

**Built** (report `docs/reports/goal-unlocks.md`):

- Ten unlocks, each earned by one feat inside a single run, listed easiest first (`Ante/Unlocks.cs`, plain C#). Every
  goal says how to meet it, with the player's own keys where a key is needed.
  - Six perks start locked out of the perk drafts. The first draft after one is unlocked shows it once, in its last
    place, marked NEW · UNLOCKED on the star chart.
  - Four starting kits (Gunner, Ghost, Pilot, Daredevil) are earned. A kit is a sidegrade: two perks of one family at
    the start, chosen for you, for one fewer over the run (the first pick is ante 4's). The price is written wherever
    it applies.
- Unlocks are written to the save the frame after the goal is met (save layout 5).
- A perk unlocked mid-run joins the drafts from the next ante, so the offers already on screen never change.
- The moment: a green stencil banner, UNLOCKED: and the name, over a note that nothing can write over, saying what
  earned it and where it turns up, and a new sound, `reward.unlock` (lock pins, a latch, a rising harp run, in D like
  every reward). It waits out a fight (20 s at most), an important note and the gun ladder's banner.
  - At a cleared ante, the break page and the victory page say what was unlocked instead.
  - The recap lists the run's unlocks and names the next two to earn.
- The five ways to score are named by what really pays them (`Ante/ScoreWays.cs`), for Change of Pace's goal, the
  chain perk's card and the recap. A rule test reads the game's code to keep the words true.
- Title screen:
  - The next unlock is named under the records.
  - The Unlocks page lists every goal and marks new ones.
  - New run asks for a kit once one is earned.
  - How to play says how unlocks work.
- The pause menu's pages now fit the screen (`UI/MenuFit`). Before, six rows at full height were taller than the
  Deck's 800 units, and every break was taller than a 16:9 monitor's 759. Bodies are measured with Unity's own text
  generator, and the canvas height is worked out from the screen.

**Checked:**

- `dotnet test tools/rules-tests`: 3,063 run, 1 skipped. One new test failed on the first run (a wrong expected
  number) and passed when fixed; its two classes were run again, 44 of 44. About 45 of the tests are new
  (`UnlockTests`, `MenuFitTests`).
- Runtime compile check: clean apart from the two known `excludeLayers` lines.
- `reward.unlock` was measured, not listened to: 2.9 s, -11.7 LUFS, centroid 1,380 Hz, nothing below 200 Hz.
- The run simulator now plays each kit against Standard (`1000 kits`; a made-up player). Average and Skilled: every
  kit within 0.21 antes and 6% of Standard's score. First-time: Gunner, Pilot and Daredevil reach ante 4 more often
  (56%, 60%, 57% against 50%), so for that player the kits fail the review's acceptance line. Part of it is the model
  (its Standard player picks its first perk at random and values seven perks at nothing). Perks at ante 1's target
  instead of the start took only 2 or 3 points off, so the kits stay as built and the playtest checks it.
- Every new on-screen string was dumped from the rules and measured offline with the game's fonts (B612, Saira
  Stencil One) against the box it lands in. All fit. The longest unlock notes come out at 15 px in the 640-wide note
  line, the smallest of its 13 to 20.

**Specialist reviews** (each run on this pass's code, each finding checked before it was applied):

- deck-performance: a kill that met three goals wrote the save three times on the kill's own frame. Now one write, the
  frame after. `SaveSystem.Save` has a profiler marker.
- game-designer: kits held as many perks as a picking run, so they were straight upgrades. Now they cost one perk.
  Goals did not say how (no keys, no "where is the rover"). The four-ways goal named kinds of points the game never
  pays. A rare unlock could go unseen for many runs. The moment was a note that a fight would bury. The recap named one
  goal. The Daredevil kit's goal (bank with a minute left) and In Your Face's (any melee kill) did not fit them: the
  Daredevil kit now comes from a kill under 30% armour, and a melee kill unlocks Heavy Swing (In Your Face is open from
  the start). All applied.
- unity-reviewer: a mouse resting over a button took the selection back from the stick every frame; menu bodies were
  measured by a character count, not the real text; the canvas height assumed the Deck's screen; the unlock sound
  could play over the envelope's reveal; `ReachedTop` was not reset between play sessions; the field note could be
  lost when an ante was banked during the wait. All applied. Not changed: save layout 5 stops older branches saving
  over it until this is merged (written into the report), and unlocking changes a seed's later drafts (by design).

**Scores after:** see `scorecard.md`, pass 1. Unlockables 2 to 6, all-round 5 to 6, the rest unchanged.

**Left open:** nothing here has run in Unity. The kit page, the Unlocks page, the banner and the break with unlock lines
need looking at on the Deck's screen. Next pass: creature tells (gap 2).

## Pass 2 (27 Nov 2026): creature tells

**Gap closed:** six of the nine creatures borrowed the Faction A Scout's flare as their warning (and the maw's draw-in
the Heavy's spin-up), so one sound meant six dangers; the visor's arcs stayed at the screen angle they fired at, so
turning toward a danger left its arc pointing the old way; and a creature winding up out of view showed nothing.

**Built** (report `docs/reports/creature-tells.md`):

- One rule for every creature that strikes (`Creatures/Windups.cs`, plain C#): it winds up while it still follows the
  player (Winding), takes aim at its brain's own lock (Aimed: a step aside now is a miss), then strikes (Striking). The
  stage, and while it winds up how near the lock it is, are read from each brain's orders; nothing about any fight
  changed.
- Each warning is two sounds of the creature's own, made from code in `tools/audio/sfx/creature.py`: a wind-up, played
  as the warning starts, and an aim, one hard mark at the very front of its file (a clack, a snick, a clunk, a fang
  click, a thoom, a crack, a drum click, a jaw scrape, a pop), played by the game the frame the creature takes aim
  (`WindupTrack`, `WindupTell`). So the mark is on the lock whatever a dial, Focus, a hitstop or a long frame does, and
  a warning called off before it takes aim never gives its mark. 20 new clips (12.1 s, 1.1 MiB): six new wind-ups,
  nine aims, the maw's draw-in and choke, the biter's dart. The Screamer's, Ambusher's and Blind stalker's older
  warnings were cut in two the same way. Every stand-in is gone: creatures play only their own sounds.
- Two older sounds were nearly all below what the Deck's speakers play (the Ambusher coming up, 95% of its weight under
  250 Hz, and the Blind stalker's lunge, 91%): the rise now crackles as the ground strains (47%), and the lunge's thump
  sits under its clap (59%).
- The visor (`UI/DamageFeedback.cs`, rules `UI/WindupCues.cs`): every arc keeps its danger's direction in the world and
  turns as the player turns, so turning toward an arc brings it to the top of the ring, and it turns smoothly as a
  danger passes overhead (`DamageCues.MarkerAngle`). A creature's warning is an amber arc on the gunman's ring that
  follows the creature: steady and closing from 44 to 30 degrees as the lock comes nearer, snapping to 15 degrees at
  full brightness the same frame as the sound's mark, dimmed once a strike can no longer reach the player (a scream
  that missed, a pull that let go, a ball that rolled past: `IWindup.Threatens`), then fading. The nearest three show;
  a gunman's arc beside a creature that has taken aim is dimmed so the snap is not lost; amber arcs hide while paused
  or dead.

**Checked:**

- `dotnet test tools/rules-tests`: 3,081 run, 3,080 passed, 1 skipped (the cabin bake check, as before). `WindupTests`
  is 18 tests, among them four real brains (a Strider and a Sprinter, a Sprinter with no arms, a Cave hunter, a Roller)
  run through warnings frame by frame: one wind-up and one mark each, the mark within a frame and a half of the lock,
  the brain following before it and not after.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.
- `tools/audio/qa.py`: pass, 0 failed checks; 8 warnings, none of them a creature sound (there were 12, and the 4
  removed were the Ambusher's rise and the Blind stalker's lunge). New creature table: every mark in its first 8 ms and
  8.0 to 19.0 dB over its wind-up above 200 Hz; every wind-up's loudest 100 ms -24.8 to -31.7 dB; no creature sound
  stands 10 dB over its neighbours at the clock's tick or warning (the clock's own tick stands 37 to 55 dB over).
- The sounds were measured, not listened to.

**Specialist reviews** (each run on this pass's first build, each finding checked before it was applied):

- unity-reviewer: the mark landed on the lock only when nothing went wrong (Focus slows sounds to 0.7 against the
  game's 0.35, a hitstop stops the game but not a sound, a call-off still played the mark), and a second Strider or
  Sprinter within the 250 to 400 ms cooldown warned in silence. This changed the design: the mark is now its own sound,
  played on the stage change, with a 60 ms cooldown; `AudioEventDef.LockAt`, `AudioDirector.LockMark` and the
  warnings' pitch stretch are gone. Also applied: a new warning could steal the arc of a creature still mid-strike; the
  arena's arcs could use last frame's view (`DefaultExecutionOrder(100)`); arcs flipped top to bottom looking up
  steeply; creature arcs froze under the pause and death pages; an armless Sprinter gave a false mark.
- game-designer: the Roller's curl (even knocks at 615 to 668 Hz) and the biter's tock (879 and 1617 Hz, 20 ms) sounded
  like the ante clock's wood: re-voiced as noise, and `qa.py` now fails any creature sound that rings by the clock. The
  flicker looked most urgent exactly when moving is useless: replaced by the countdown and the snap. A full arc held
  through a dodged strike read as "still coming": now it dims. A sighting arc could swallow the snap: now dimmed beside
  it. Asked for, and added: every other mode of every brain reads None (so ambushes keep their surprise), the mark at
  least 5 dB over its wind-up measured above 200 Hz, a false claim about 250 Hz taken out of `creature.py`, and the repo
  notes brought up to date. Its Deck acceptance criteria and playtest protocol are in the report.
- deck-performance: fits the budget (budget rows written for the split and the countdown). Each showing arc re-read
  the eye's axes: now read once a frame.

**Scores after:** see `scorecard.md`, pass 2. Understandable 6 to 7, the rest unchanged.

**Left open:** nothing here has run in Unity, and no sound has been listened to. Known limits: in Focus a wind-up ends
early, leaving a quiet gap before the mark; an aim's tail is cut to the default dials; on two half-lines overhead and
underfoot an arc can swap sides of the ring; the Roller's "still in its way" is measured along its line. The Deck
acceptance needs a per-strike log (kind, on screen, first sideways move against the lock, hit or miss), not built.
Next pass: gap 3, creature kills pay toward the ante and the music hears the player being hurt and hunted.

## Pass 3 (28 Nov 2026): creature kills pay, and the music hears danger

**Gap closed:** a creature fight paid nothing toward the ante (the task director scored only the camps' soldiers), so
the seas were a detour from the goal; and in the solar system the music heard only gunfire. Being seen, hunted, hurt
(the suit's armour was never watched there) or set on by a creature (which never shoots) left it where the place put it.

**Built** (report `docs/reports/creature-kills-and-danger-music.md`):

- Creature kills pay like a camp's (`TaskDirector.OnCreatureHit`, through the same `PayKill`): the tier
  (`CreatureTiers`: the Pack biter 1, the Drifting maw and the Strider 3, the rest 2), the style feats, ON A ROLL, the
  Ghost set's time back, a bonus mission's bounty or style, and the kill unlocks. Every creature names itself as the
  target of its hits and carries a `CreatureCredit` given by whatever woke it; only the seas do so today, so the maw and
  the biters pay and the practice range never does. Only from within its reach (`ICreature.InReach`): a swimmer killed
  from the shore or from over the sea pays nothing, and the note says what does.
- Claims are one per world, haunt and place. The seas remember a pack's dead fish one by one: a pack woken again comes
  back without them, and still counts them toward its size, so its last fish makes off as it would have.
- A kill made while swimming is no longer AIRBORNE (it was, for camp kills too: a floating suit is "not grounded").
- The music's steady level follows how things stand (`Audio/MusicDanger.cs`): calm (fuller each ante, 4 an ante up to
  8, so it is heard by ante 3; flying, the lift goes with the engines and coasting stays quiet), hunted (the tension
  layer while an armed enemy knows where you are or holds a place to look for you, from a sound, an alarm or a restless
  squad's call, or a swimmer has noticed you), a fight (the readout's six seconds after a sighting by an armed enemy,
  or a creature's warning, held up to 24 s between a creature's strikes). On the last plates in a fight the music
  thins (its top layers held off, 4 dB down) so the suit's pulse is heard. No rests while someone is after you; a fight
  back within a minute comes in on the hit at a later entry point; the fight music's exit is now 48, so a search after
  a fight is heard as tension. The suit's armour is watched in the solar system, except a crash's own hurt (Part B
  wants no crash music). Out on foot, which piece plays is read where the player is, not where the ship is. A new world
  (a restart) starts the music calm.

**Checked:**

- `dotnet test tools/rules-tests`: 3,104 run, 3,103 passed, 1 skipped (the cabin bake check, as before), after the
  reviews' fixes; 23 tests are new (`CreatureKillTests` 8, `MusicDangerTests` 12, three in `AudioRulesTests`) and one
  was changed (a fight flaring up as the ending is counted in now comes back on the hit). The first build had 3,094 of
  3,095 passing.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.
- The music's rules in the manifest were refreshed from `tools/audio/music/__init__.py` with `build.py music --only
  none` (no sound was rendered again); only `combatExit` changed.
- Nothing was listened to.

**Specialist reviews** (each run on this pass's first build, each finding checked before it was applied):

- unity-reviewer: a rover crash would have brought fight music (the knock is now kept out); a creature's warning just
  before dying carried into the next run's pad, because "Try again" goes straight from one world to the next with the
  clock stopped (a new world now starts calm, and the old fight's heat goes too); the creature-kill path read a
  destroyed creature's position if a hit were ever heard late (now it still pays, never as a long shot); an all-dead
  pack could be made empty and block the world's other packs (refused now). The destroy order, one payment per animal,
  the dead fish's memory, the sea test's frame and the subscriptions were confirmed safe. Not changed: the creature
  code asks `TaskIds` for its claims (every claim's form in one place).
- game-designer: sea creatures paid full price to a player they could not hurt (shots pass the sea's surface; the
  swimmers ignore anyone out of the water), so a maw shot from a hover paid Tier 3 at no risk: kills from out of reach
  now pay nothing, with a note (its first choice, shots that stop at the surface, would change every fight near water
  and is left as a design question). Most ways enemies come looking were silent in the music (only a restless squad's
  call counted, and it stopped counting as the squad closed in): every way is counted now, held by a test that reads
  the code. Rests muted being hunted; creature fights would have flapped between strikes; a fight back soon opened with
  the same riser; a disarmed enemy's sighting held the fight music; the last plates' chaos layer would have buried the
  pulse; the ante's lift came after most first runs end and filled the coast. All applied as in the report. It found
  the tiers fair. Its Deck acceptance criteria and playtest protocol are in the report.
- deck-performance: fits the budget. The sea test asked for a full ground reading on every airborne hit, which high
  above a world could cost a full-detail height: it now asks only the sea's radius. Budget rows written.

**Scores after:** see `scorecard.md`, pass 3. Clear goal 7 to 8, enjoyable gameplay 6 to 7, the rest unchanged.

**Left open:** nothing here has run in Unity, and the music has not been listened to. Known limits: an animal put away
and woken again comes back healed; sea creatures killed from out of reach still count toward the gun ladder and Focus,
as before; the land creatures pay nothing until a spawner brings them onto a world; whether shots should stop at the
sea's surface is a design question for later. The Deck acceptance needs a per-event log of the music's band, piece
and layers beside shots and points (not built). Next pass: gap 4, envelope prizes that do something in the game, and
more unlocks.

## Pass 4 (28 Nov 2026): the Locker, envelope prizes that do something

**Gap closed:** the prize envelope (Matthew, 16 Nov 2026: "an item system like tf2") gave upgrades, ship paints, gun
skins and suit pieces that were only listed in the collection. Nothing in the game used them, so the envelope promised
nothing.

**Built** (report `docs/reports/locker.md`):

- The Locker (`Items/Locker.cs`, plain C#): one prize in use per place (upgrade, ship paint, a skin for every gun and
  one of a gun's own per gun, helmet, visor, suit, jetpack, badge), saved in layout 6. A won cosmetic, skin or paint
  goes to work by itself only where its place is empty; an upgrade never does, because each has a cost.
- Upgrades are sidegrades (`UpgradeEffects`): a gain and a cost on two different numbers, multiplied into the run's
  build on top of the perks, clamped to 0.5 to 2. New numbers the run can change: jet fuel, ship fuel, reload time.
  The cost is written wherever the upgrade is named: the reveal, the Collection page, a note as the run starts, the
  break and the UPGRADES page.
- Looks (`Items/PrizeLooks.cs`): six hull paints that keep the lander's dark panels and window bands; seven gun skin
  patterns in the model shader that keep the pictures' wear; helmet edge shade, a gentle visor tint, suit plate
  colours held to 7:1 contrast for the plate's words, jet colours that are never a damage red, and a badge.
- The reveal says where the prize went, what is in its place, or how to put an upgrade to use. The Collection page
  (six rows a page, grouped by place) puts a prize to use or takes it off in one press and says what each does.
- Fixed on the way: the suit plate's air time ignored a bigger tank bought in the shop.

**Checked:**

- `dotnet test tools/rules-tests`: 3,142 run, 3,141 passed, 1 skipped (the cabin bake check, as before), after the
  reviews' fixes. 38 tests are new (`LockerTests` 17, `PrizeLookTests` 21); `UnlockTests` no longer pins the save
  layout, and two older tests take the perks' word "max armour". The first full run after the fixes had one failure (a
  test still holding Heavy Hands' first numbers); it was fixed and re-run with every test that reads the changed files.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.
- Offline shader check: all 30 model shader programs pass glslang (the same count as before the skins).
- `tools/envelope_view` draws the reveal as the game does; the upgrade, helmet and Celestial reveals were looked at.

**Specialist reviews** (each run on this pass's first build, each finding checked before it was applied):

- game-designer: three upgrades were weak or cost in the wrong place (retuned; no upgrade costs gun or melee damage,
  held by a test; older item assets follow the catalogue through `ItemCatalog.Version`); the stat words differed from
  the perks'; "Locker" on screen promised Part B's base locker (kept off screen); the cost was first seen at the
  break (now a note at the run's start); "Choose" became "Press"; the reveal names what is already in a place;
  paintings say KEPT; a Celestial effect says it is not shown yet. Its next gap: reach.
- deck-performance: the skin keyword would have doubled the model shader's forward programs and stalled on first
  use (now a branch on a material value); skins were looked up in the save every time a gun came into the hand (now
  once a world); the visor tint used reflection every frame (setter bound once). Not changed: a save on every
  Collection press (title screen only). Budget rows written.
- unity-reviewer: B did nothing on the Collection page and a stray click left the D-pad with nothing to move (both
  fixed); the flake and star patterns would likely crawl on the held gun (now faded by the pixel's footprint, the fine
  wood grain with them); the save layout change means older builds will not write the save (said in the report).

**Scores after:** see `scorecard.md`, pass 4. Fun unlockables 6 to 7, the rest unchanged.

**Left open:** nothing here has run in Unity. Prizes open only after ante 9, so a new player meets the Collection
late; Celestial effects are not drawn; paintings wait for frames on the cabin wall and the five public-domain
pictures; the ticket's cosmetic token is still used by nothing. Next pass: gap 5, reach (goal unlocks that give a
cosmetic, and more goals).

## Pass 5 (28 Nov 2026): earned looks, within a new player's reach

**Gap closed:** reach. Envelopes open only after ante 9 (Matthew's rule, kept), and a first-time player is expected
to die around ante 3 or 4, so the looks pass 4 made to work stayed out of a new player's hands for many runs.

**Built** (report `docs/reports/earned-looks.md`):

- Eight goal unlocks give a look instead of a perk or a kit (`UnlockKind.Look`; eighteen unlocks in all), each in a
  place no other look takes: a ship paint for the first landing away from Earth, a gun skin for a disarm, a badge for
  a leg shot off, then a visor tint (a kill in Focus), a helmet shade (a salvage crate brought home), a jet flame
  colour (an AIRBORNE kill), a readout plate colour (a bonus mission) and a pistol skin (a kill in the sea, from in
  the water). The first three lead the catalogue, within a first run's reach.
- Each goal is one feat in one run (`UnlockTracker`; feats from `TaskDirector`: `HitOutcome.Disarmed`,
  `MannequinCombat.DisarmedFrame` for an arm shot off with its gun, `HitRecord.Legs` for a leg off, `KillFacts.inFocus`
  and `seaCreature`). Nothing counts across runs, and there are no meters.
- A look goes on as its moment shows: `LockerLook.Refresh` raises `LockerLook.Changed`, and the hull, the suit plate
  and visor, the jet flames and the gun in hand take it there and then.
- Kept out of the envelopes: `PrizeRoll.InEnvelopes` leaves earned looks out of every pool while the roll draws the
  same numbers, so every envelope gives what it gave before. An envelope's prize takes an earned look's place
  (`Locker.GivesWay`), and the reveal names it.
- On screen: the unlock moment says what the look is and where ("A SHIP PAINT, NOW ON YOUR LANDER"); the next unlocks
  carry a look's kind beside its name; an empty Collection names the next look before the envelope; earned looks are
  "Earned", with a cream stripe and the word on the row; the title screen's Unlocks page has two lists; the practice
  range says once that goals count only in a run (`PracticeNote`).
- The save for a goal met in a fight waits for the fight to end, a pause, or 20 s at most (`UnlockMoment.SaveNow`).

**Checked:**

- `dotnet test tools/rules-tests`, after the first reviews' fixes: 3,164 run, 3,163 passed, 1 skipped (the cabin
  bake check, as before). New: `EarnedLookTests` (7, then 8 after the second look below), fourteen in `UnlockTests`,
  one in `LockerTests`; older tests follow the new order and words.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.

**Specialist reviews** (on this pass's first build; each finding checked before it was applied):

- game-designer: the looks showed only from the next run (now at once); the landing should lead, as the first tips
  point at the Moon and the practice range cannot meet it; "a jetpack", "a helmet" and "a suit" read as gear (now
  what they change: "a jet flame colour" and so on); a look's name says nothing of what it is (its kind beside it);
  the earned stripe was the IN USE green (now cream, and the word "earned"); stripes on every gun looked like a toy
  (muted enamel); the visor's blue was the Focus rim's (smoke grey); the sea goal did not say where sea creatures
  live; the practice range would leave a new player wondering where the unlocks went (the note). Its view was 8 for
  unlockables once the first three were done; scored 7 here because the Celestial effects are still undrawn and can
  be done in the cloud.
- unity-reviewer: an envelope prize won after the earned looks would never go to work (now an earned look gives way);
  a torso blown off counted as a leg shot off (now the torso must still be on); checked that the arm-sever disarm
  reaches the director in the same frame; a dead field on the Unlocks page.
- deck-performance: a goal's save mid-fight could be felt (now it waits). Budget rows written.
- Second look (the code that puts a look on at its moment and the practice note were built after the reviews, so
  unity-reviewer and deck-performance read them again): every refresh built the hull again, a few ms on the Deck,
  whatever look changed (now only a new paint does); a refresh could share a frame with the save, or run twice in
  one at a break (now one, on the next frame that writes no save); the suit plate, badge and jet material were
  remade unchanged; the practice note read the save on every arena hit (now only for a disarm, a limb or a kill); a
  note cut short by a restart came back on the next world; and the retuned colours of the two earliest looks would
  never reach item assets made before them (now earned looks follow the catalogue, `ItemCatalog.Version` 3).
  Checked sound: every listener leaves on every way its object is destroyed, the old hull mesh is freed once, the
  visor tint never outlives the suit.
- After the fixes: `dotnet test tools/rules-tests` 3,165 run, 3,164 passed, 1 skipped; compile check clean apart
  from the two known lines.

**Scores after:** see `scorecard.md`, pass 5. All-round fun 6 to 7; Fun unlockables stays at 7 until the Celestial
effects are drawn (the design review would have given 8).

**Left open:** nothing here has run in Unity. Celestial effects are not drawn (the words say "not shown yet"), the
one part of the unlockables line the cloud can still close; paintings wait for frames and the five public-domain
pictures; the ticket's cosmetic token is still used by nothing. Next pass: gap 6, the Celestial effects.

## Pass 6 (28 Nov 2026): Celestial effects drawn

**Gap closed:** the top tier's effects. Part B section 12 asks for "an Unusual-like top tier featuring special effects
(e.g. fire)"; since pass 4 a Celestial prize went to work as an ordinary skin, paint or suit piece and its effect said
"not shown yet".

**Built** (report `docs/reports/celestial-effects.md`):

- Six effects drawn where the item shows: moving light on the gun in the player's hands and on the lander's painted
  hull (`OA_Fx` in `OA_Model.shader`, a branch on a material value, no keyword), pale beads of light just outside the
  suit's readout plate for a helmet, visor, suit, jetpack or badge (`SuitHud.BuildBeads`, `LightBeads`), and the same
  beads round the prize card on the envelope's reveal (`EnvelopeScene.EffectBeads`). Solar Flare (rising tongues,
  white-hot cores, on the gun; slow clouds in fire colours on the hull, which never rise), Aurora (swaying curtains),
  Comet Tail (heads running from the muzzle back to the hand), Nebula Drift (slow clouds), Starfall (stars lit one at
  a time, sliding down), Event Horizon (turning dark bands with bright rims).
- The sums are plain C# (`Items/CelestialLooks.cs`: `CelestialLooks.Surface`, `Lift`, `TurnedNoise`, `Face`,
  `RunScale`, `HullDamageShare`, `BloomShare`, the shader's hash and noise; `CelestialPlate` for the beads), so the
  tests and the offline previews judge what the GPU draws; a rule test compares the two sets of numbers.
- Never mistaken for damage, a warning or an aim tell: light on the item's surface only, never past white (under 1%
  of it reaches the bloom at the default threshold), steady from one second to the next (flames first swelled
  together about once a second; the noise is now read on a grid turned against the item), no reaction to anything in
  a fight, no star lit in under 0.48 s, comets never run toward the muzzle, the hull's dark trim left plain
  (`ShipShell.PaintedCorners` in the mesh's colour alpha), the hull's effect faded by its damage and gone from a
  broken panel, Event Horizon only 20% dark on the hull, no seam, cut or sparkle round the cabin, never on an enemy's
  gun (`MannequinCombat.TryPickUp` takes the skin off) or on a gun that can blow up (the Wildcard wears the skin, not
  its effect), and the beads outside the plate, at most 0.7 alpha, never lit from dark in under a quarter second,
  paler than the readout's orange, green and blue.
- The plate is quiet when it matters: the beads go dark beside a warning on the plate or the notice strip and in a
  fight (the readout's own fight, or a creature's warning), show off for 3 s as the plate comes up and then idle at
  0.45, and with several suit effects the next one shows each time the plate comes up. The speed lines moved up 8 px
  and the notice strip 12 px right to stay clear of them.
- Words: "Effect: Aurora (on every gun)", "(on that gun)", "(on your lander)", "(round your suit's readout)" on the
  reveal and in the Collection (`Locker.EffectWhere`, `EffectWords`); "not shown yet" is gone.
- A test button for Unity: the Collection's test row, "Try the next effect" (`Locker.TryNextEffect`, editor and
  development builds), puts the next effect on a test gun skin, ship paint and badge, in use; Celestial is one
  envelope in two hundred.
- Fixed on the way: `tools/envelope_view` had not compiled since pass 5 (`Unlocks.cs` reads `LaunchSite`); it now
  picks its files the way the rule tests do, and draws what a group puts outside its bounds unless the group clips.

**Checked:**

- `dotnet test tools/rules-tests`, on the first build: 3,182 run, 3,181 passed, 1 skipped (the cabin bake check, as
  before). New: `CelestialLooksTests` (17); `LockerTests` and `PrizeLookTests` follow the new words.
- Runtime compile check: clean apart from the two known `excludeLayers` lines (one slip fixed first: the cabin's
  `ShipMeshes.SetBaked` had been given the hull's new alpha, which it does not take).
- Offline shader check of `OA_Model.shader` (glslang, every pass and keyword set): no failures; no reserved names.
- Offline pictures of every effect on a gun, round the hull and round the plate, from the C# sums, and of the reveal
  with each effect's beads (`tools/envelope_view`).

**Specialist reviews** (on this pass's first build; each finding checked before it was applied):

- game-designer: the beads moved through the plate's own warnings and touched the speed line (hushed, and the lines
  moved); Solar Flare's rising flames on the hull read as thrust or fire (clouds there); Event Horizon darkened the
  hull like damage (20% there, and every hull effect fades with the damage); the reveal's sparks were the same for
  every effect and the plate's idle was a faint dotted frame (the effect's own beads on the reveal, a 3 s flourish,
  then 0.45); two fast comet heads read as "claim me" (one slow head); turns every 10 s changed the plate in a fight
  (a turn on each step outside); the words should name the gun ("on every gun", "on that gun"); the Wildcard wore an
  effect (never now); Starfall lit too many stars a second on a rifle (half speed); "never blooms" rested on the
  default threshold (held by a test). Its view: this meets section 12 on the gun and the hull.
- unity-reviewer: only the first motion had `[branch]` (each has its own now); no budget line (written); Starfall's
  cells cut stars along four upright lines on the hull (two faces there, cells round the turn); a sparkle at the dome's
  top (the pattern fades toward the axis); the words said the light does not slow with Focus, which it does
  (corrected); the longest reveal line nearly wrapped (a size smaller past 44 letters, and tested).
- deck-performance (an offline compile for the Deck's GPU, not Unity's compiler): the effect's share came after the
  whole sum (now first, with an early return, and the hull's `atan2` on the hull alone); the effect adds about 200 to
  390 steps a pixel where it is drawn; every model pixel now needs 64 registers instead of 56, worn or not (measured
  again after the change: still 64); a model pipeline builds in about 40 to 52 ms on a cold cache instead of 22 to 33.
  Kept a material value, not a keyword, so a gun ladder step never builds a program mid-fight; the budget says to make
  it a keyword and warm it if the register cost measures over 0.1 ms. Budget rows written from it.
- After the fixes: `dotnet test tools/rules-tests` 3,189 run, 3,188 passed, 1 skipped (`CelestialLooksTests` now 24);
  compile check clean apart from the two known lines; offline shader check of `OA_Model.shader`: no failures.

**Scores after:** see `scorecard.md`, pass 6. Fun unlockables 7 to 8: with pass 5's reach, the top tier now does what
section 12 asks.

**Left open:** nothing here has run in Unity or on a Deck. Warming the model shader at a run's start (owed since the
shine; now 40 to 52 ms a pipeline on a cold cache); making the effect a keyword only if its register cost measures
over 0.1 ms; the Collection's rows name an effect but do not show its beads; paintings wait for frames and the five
public-domain pictures. Next pass: gap 7, where to shoot a creature.

## Pass 7 (28 Nov 2026): where to shoot a creature

**Gap closed:** where to shoot a creature. Every creature has one weak place that kills it quickest, armour that is
the slow way and pieces it fights with that can be shot off, but only a knock and blood told them apart, and the hit
bell rang the same on the Strider's lid as on its belly. The Pack biter's weak place, its head, even played the armour
knock.

**Built** (report `docs/reports/where-to-shoot.md`):

- Every hit on a creature says where it landed (`Core/HitZone`, carried by `HitOutcome.Zone`): armour that held,
  the weak place, or a piece it strikes with shot off, from one function per kind in `Creatures/WhereToShoot.cs`
  (plain C#), set in each creature's `TakeHit`; its armour knock now plays exactly when the zone says armour. The
  seven creatures' piece enums moved into their plain layout files so the rules can name them.
- The marker says it in the language players learn on people (`UI/HitConfirm.cs`): a glance is a small, thin, grey X
  that does not pop, with the new `hit.glance` in place of the bell; the weak place is the head's gold and bell a fifth
  up, and a kill through it the headshot kill's marker, chime and slow-mo (`HitZones.BestKill`); a claw, jaw or drum
  shot off is the disarm's cyan and bell a fourth up (never the disarm unlock goal). People are marked exactly as
  before.
- The first time a kind's armour turns a shot, until the player has hit its weak place, one line over the crosshair
  names the piece and where to aim ("LID · AIM UNDER IT, AT THE BELLY"; `Creatures/AimLines`): at most twice a kind
  ever, 40 s apart, only with the new-player tips on, remembered per profile, forgotten with the tips.
- Fixed on the way: every hit on a creature asked for a 50 ms hitstop and a limb's shake, armour included, because the
  creatures gave every hit some juice; now only a piece off, a choke or a kill does, as for people. The creatures'
  shell knock (`impact.armor`) was struck metal that rang at the ante clock's pitches at most of the pitches the
  creatures play it at; it is now noise with no ring.

**Checked:**

- `dotnet test tools/rules-tests`, on the first build: 3,199 run, 3,198 passed, 1 skipped (the cabin bake check), after
  one line was shortened to fit its 44 letters. New: `WhereToShootTests` (10).
- Runtime compile check: clean apart from the two known `excludeLayers` lines (one slip fixed first: `Walker` already
  had a `Kind`, so its `ICreature.Kind` is written out for the interface).
- `tools/audio/qa.py`: PASS, the 8 warnings it had before.

**Specialist reviews** (on this pass's first build; each finding checked before it was applied):

- game-designer: the glance's crack measured like the marks of the four creatures that face the player armour-first
  while they wind up (remade soft-fronted and dull, and `qa.py` now holds the glance and the shell knock to every
  creature's mark, which is how the knock's clock ring was found); "ARMOUR" is the player's own suit on the suit plate
  (each kind names its piece: LID, HEAD, SHELL, SKULL); three lines reworded (the Ambusher's pointed at a body usually
  underground, the Roller's "flips" fitted its curl, the Screamer's named two places); the Ambusher's jaw was grey while
  it holds, though shooting it off frees the player (plain now, with a rule test); the line under the crosshair covered
  what it names (moved over it; not proven with offline frames). Its answers: gold on the Blind stalker's and Ambusher's
  bodies, the maw's throat, and no bell on armour, all yes. Its view: line 2 reaches 8 with these and a
  development-only playtest log.
- unity-reviewer: a line held still under the death page showed again on the launch pad (put away at every run's
  start); the line's memory was not reset between Play sessions with domain reload off (`HitMarker.ResetStatics`); the
  Ambusher and the Screamer read the zone after a one-hit-kill gun's follow-up had reset their shared result (moved
  above it); the line met the arena's pick-up prompt (moved); a wrong comment about hitstop. Its design question, that
  the headshot slow-mo never fired for creatures, is answered: it fires for a kill through the weak place.
- deck-performance: nothing blocks, no garbage a hit; the line's alpha is now set only on the frames it changes. Budget
  rows written from it.
- After the fixes: `dotnet test tools/rules-tests` 3,202 run, 3,201 passed, 1 skipped (`WhereToShootTests` now 13);
  compile check clean apart from the two known lines; `qa.py` PASS with the new section (the glance 0.10 of its loudest
  1 ms in where the bright marks are 0.6 to 1, centred at 1.3 kHz, 6.4 dB under the quietest mark; the knock under
  2 kHz and ringing under 10 dB at every pitch from 0.42 to 1.06).

**Scores after:** see `scorecard.md`, pass 7. No line moves: line 2's listed gap is closed in design, and the design
review's last cloud item for 8 is a playtest log (gap 9).

**Left open:** nothing here has run in Unity or on a Deck, and no sound has been listened to. Whether the line ever
covers the place it names (from standing height a body behind a head shows a little above it, about 30 px at 8 m);
the Ambusher's body lengths do not share damage, so a burst can ring gold without killing (accepted); a
development-only playtest log (gap 9). Next pass: gap 8, land creatures on the real worlds.


## Pass 8 (28 Nov 2026): land creatures on the worlds

**Gap closed:** gap 8, land creatures on the real worlds. The four creatures that walk and fly (the Strider, the
Sprinter, the Roller and the Screamer) lived only in the practice range, so what a player learned of their warnings
(pass 2) and weak places (pass 7) never paid in a run (pass 3), and every fight on a world's ground was a camp's.

**Built** (report `docs/reports/land-creatures.md`):

- Where they live (`Creatures/LandRules.cs`, plain C#): each world's own animals from the brief (`LandHabitats`), each
  kind of world led by its own animal (the hot, dry worlds by the Sprinter, the airless moons by the Strider, the
  worlds under air by the Screamer, the Roller everywhere at most a third, the Screamer only under air); haunts seeded
  per world on dry, gentle ground with room to fight round it, well apart and clear of the pad, the camps, the bases,
  ponds and caves (`LandField`); half of them lived in at ante 1, three quarters at ante 2, all from ante 3, and a
  haunt lived in once is lived in for the rest of the run.
- On the solar world (`Creatures/LandCreatures.cs`): the haunts worked out on a background job after the world's camps
  are known; the nearest lived-in haunt woken at 110 m, never within 70 m, two at once at most, put away beyond 180 m;
  the dead remembered for the run; every animal given its credit and a claim per haunt.
- Keeping to a round, hilly world (`Creatures/CreatureGround.cs`): the built ground found without colliders, "up" away
  from the world's middle, places kept in the world's space; a step refused by ground steeper than the kind takes
  (measured over the half metre ahead), the water's edge (the sea and ponds) and cave mouths, and stopped by anything
  standing higher than it steps over (30 cm, the Strider 1.2 m); the Roller and the Screamer lie with the ground, the
  Screamer's flight eased onto what is below it and never drawn inside a cliff; the practice range kept line for line.
- The walkers' legs on slopes (`WalkerAnimator`, only when given the ground): feet follow the ground, a foot steps once
  its leg is stretched past 90% of its reach, is put down within 86%, the body comes down so every foot that is down is
  within 88%, and a foot still out of reach slips along the ground toward its leg. Measured offline with a probe: walking
  straight, no foot is drawn more than 3 cm off on either walker (it was 7,831 frames of about 55,000 for the Sprinter).
- A kill pays only when the animal could answer the player (`LandReach`): kept from them for 4 s with its steps refused
  and no ground gained, it cannot, until it gains ground or they come within reach; its own opening never counts against
  it; the note says KILLS PAY ONLY WHEN IT CAN GET AT YOU.
- From the design review, for every creature: a creature's fight is a fight for the whole game (`ReadoutFocus` with
  the creature stamps: no tips, no unlock banner or save, no restless squad's radio call in the middle of one); a
  creature's kill names its strike on the death page in plain words (`StrikeWords`: "Caught in a giant claw.", and nine
  more); an animal with nothing left to hurt the player with is not after them, so the music lets go; ground the Roller
  cannot roll up ends its roll like any other opening, and only something solid is a crash.

**Checked:**

- `dotnet test tools/rules-tests`, on the first build: 3,214 run, 3,213 passed, 1 skipped (the cabin bake check). New:
  `LandRulesTests` (12).
- Runtime compile check: clean apart from the two known `excludeLayers` lines.

**Specialist reviews** (on this pass's first build; each finding checked before it was applied; the report's "Reviews"
section has all of them by number):

- game-designer (measured with a Python copy of the placement rules over 20 seeds a world, geometry only): the four
  findings that broke rules 3, 5 or 7 (a creature's fight not a fight, the death words, kills it could never answer,
  the Roller's unseen crash threshold), all applied; the world mixes could not be told apart (each kind of world now led
  by its own animal, tested on proportions); the music tense over a harmless animal; never wake within 70 m, room to
  fight round a haunt, the Strider's 1.2 m step-over and the slope test at each kind's steepest, all applied. Its
  finding that camps will join most creature fights (83 to 100% of haunts have a camp within a shot's hearing) is kept
  as it is and said in the report; the two sides noticing each other is the new gap 12.
- unity-reviewer: slopes judged over one frame's run (tile seams read as cliffs), a flying Screamer sinking into steep
  ground, walking on air over cave mouths, feet sliding on refused steps, take-off snapping upright, ponds ignored, a
  ball crashing at a downhill lip and no budget row: all applied. It checked by reading that the practice range is the
  same line for line.
- deck-performance: the plane cache was the largest cost (now 1,024 places, the slot from the hash's top 10 bits); the
  Sprinter's hitbox sync now only near or seen; the wake frame (guessed 2 to 4 ms), loose pieces and reading planted
  feet once are left to be measured. Budget section written from it.
- After the fixes: `dotnet test tools/rules-tests` 3,222 run, 3,221 passed, 1 skipped (`LandRulesTests` now 16,
  `CreatureFightTests` 3 new, one more in `RollerRulesTests`); compile check clean apart from the two known lines.

**Scores after:** see `scorecard.md`, pass 8. No line moves: gameplay stays 7 because creatures and the camps ignore
each other in the fights the placement makes likely (gap 12), and line 2 still waits on a development-only playtest
log (gap 9).

**Left open:** nothing here has run in Unity or on a Deck. Whether a foot slipping on the steepest ground at full pace,
or a Strider walking crouched on a steep slope, looks right; whether an animal can be trapped among rocks; whether the
worlds feel alive without crowding the camps. Not built: the Ambusher, the Cave hunter and the Blind stalker on the
worlds (they need soft ground and caves); an animal held below a ledge backing off home; creatures and the camps
noticing each other (gap 12). Next pass: gap 9 or gap 12, by re-scoring.

## Pass 9 (28 Nov 2026): a playtest log for the Deck

**Gap closed:** gap 9, a development-only playtest log. Every protocol of passes 1 to 8 asked a Deck playtest to count
things the game already knows (a warning's mark and whether it hurt, where a shot landed, whether a kill paid, the
music's bands), by eye or from a screen recording. That is slow, misses what happens off screen, and was the last
thing line 2 could gain in the cloud.

**Built** (report `docs/reports/playtest-log.md`):

- The records and the text (`Playtest/PlaytestLog.cs`, `PlaytestReport.cs`, `PlaytestFiles.cs`, `PlaytestRules.cs`,
  plain C#): one plain text file a run, written at its end (a death, the run-over page, a restart, the title screen,
  quitting or stopping Play), on pausing at most every 30 s, and on F7; `latest.txt` beside it; the 40 newest kept.
  Sections per protocol: the antes, points (by what paid, refusals by why, notes offered and shown), unlocks, creature
  warnings (marked, hurt, missed, stopped, killed during, called off), the dodge, hits on creatures (and where the aim
  line lay), creatures met (a count table and an entry per animal or pack), people and guns, the player's hurt and
  deaths, the music, every warning one row each, every event. Counts only, never a percentage or a judgment.
- Two clocks (`Moment`): lines on real time from the run's start, so they line up with a recording; windows and
  durations on game time, so Focus and a pause never stretch them.
- The dodge (`DodgeRules`), every frame while a warning is open: the player's speed across the line to the creature,
  along the ground, smoothed over 0.08 s, over 2 m/s (a first guess) counted as moving out of its way, kept against the
  mark and the strike.
- Seen (`SightLine`): on a world, an animal counts as in view only once the ground (hills and the horizon, from the
  ground really built) is not between the eye and it.
- Unity side (`Playtest/PlaytestRecorder.cs`): `PlaytestHooks` (static, one null check each in a release build) and
  `PlaytestRecorder` on the game's root, added only in the editor and development builds. One-line hooks in
  `GameBootstrap`, `PauseMenu`, `AnteLoop`, `HitMarker`, `WindupTell`, `LandCreatures`, `SeaCreatures`, `TestArena`,
  `PlayerWeapons` and `Hud` (F3 shows the file's path); `Biter.Shoal`, `NoteBoard.Showings`, `HitMarker.AimLineSpan`.

**Checked:**

- `dotnet test tools/rules-tests`: 3,269 run, 3,268 passed, 1 skipped (the cabin bake check). New: `PlaytestLogTests`
  (32 on the first build, 47 after the reviews).
- Runtime compile check: clean apart from the two known `excludeLayers` lines.
- An off-engine bench of the log's plain C# (.NET 8), run again after the reviews: numbers in the budget section.

**Specialist reviews** (on this pass's first build; the report's "Reviews" section has all of them by number):

- unity-reviewer: Pack biters never grouped (a fish stands beside its shoal, not under it), a death in the burst's 2.6 s
  logged as leaving, the aim line's creature heard too late, "missed" counting strikes that never came, F10 being the
  Windows menu key, put-away creatures held: all applied.
- game-designer: the dodge not counted and too coarse at four times a second, animals counted as seen over the horizon
  (the two that held line 2 at 7), "a camp joined" saying more than was seen, "left alone" mixing cases, one clock,
  practice range creatures met late, pay predicted instead of heard, notes counted when offered, the music's band ahead
  of what is heard, the hold's grace on every kind, a wake with no baseline, and eleven smaller ones: all applied. Its
  pass 7 question (does the aim line cover the piece it names) is answered by five rays along the line.
- deck-performance: nothing to fix in a release build; in a development build a wake timed through a pause or a write,
  the longest frame being an upper bound, the report walking every warning for every animal, garbage per hit and a full
  log still building words, put-away creatures held, two hooks not guarded: all applied. A plain hit on a creature is
  now 0.07 µs and no garbage off-engine (it was 1.2 to 1.6 µs and 0.7 KB).

**Scores after:** see `scorecard.md`, pass 9. Line 2 moves to 8: what each protocol asks can now be counted from the
game itself, and only a playtest can say more. The others stay.

**Left open:** nothing here has run in Unity or on a Deck. The log must be checked once against a recording before its
counts are trusted (the report's protocol), and 2 m/s is a guess at what a dodge is. "In view" does not check rocks,
trees, buildings, night or water; the Cave hunter's notice is not read. Not logged: the seat (flight, landings and
crashes), the suit's air and jet fuel over time, the restless camps' quiet clock, the envelope's reveal. Next pass:
gap 12, creatures and the camps noticing each other (line 4).

## Pass 10 (3 Dec 2026): creatures and the camps notice each other

**Gap closed:** gap 12. Since pass 8 the Strider, the Sprinter, the Roller and the Screamer live on the worlds' ground,
mostly within a shot's hearing of a camp, but the two sides ignored each other: claws passed through soldiers and
soldiers' bullets through creatures.

**Built** (report `docs/reports/creatures-and-camps.md`):

- The rules (`Creatures/CampFightRules.cs`, plain C#): a creature's strike lands on whoever stands in it, soldiers too,
  by the same reach and never through a wall, spread over a person's fourteen pieces (`PersonBlows`) and handed to the
  people's own rules (a claw takes the arm or leg it lands on, a roll both legs, two claws to the chest leave a head, a
  scream close in bursts one); whom a creature is after (`Quarry`: whoever hurt it last, at most one turn every 4 s,
  out on a world a soldier clearly nearer than the player, else the player); when a squad turns on a creature and when
  it answers the player first (`SquadFoes`); when a warning at a soldier becomes one at the player (`WarningAim`); and
  the solid-ground limit (`InPlay`).
- The Unity side: `CampFight` and `CampSide`, `MannequinCombat.Beasts`, the four creatures' strikes on soldiers and
  their warnings, soldiers' bullets stopping at them (`Layers.Creature`, `Ballistics.FireFromEnemy`), assists paid as
  ASSIST (`TaskDirector`), a camp fight beside the player counting as a fight (`LandCreatures.FightNear`).
- The playtest log counts the design review's protocol: fights with the camps, changes of whom a creature is after,
  soldiers who answered the player, stray rounds, assist points against the player's own.

**Checked:**

- `dotnet test tools/rules-tests`: the last full run 3,303 tests, 3,301 passed, 1 skipped (the cabin bake check), 1
  failed (a test reading the land spawner's fight stamp, which this pass changed on purpose); corrected and its class
  re-run; the one test added after it ran with this pass's classes, 98 passed. New: `CampFightRulesTests` (24),
  `CampFightWiringTests` (6), four in `PlaytestLogTests`, one in `LandRulesTests`.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.

**Specialist reviews** (on this pass's first build; the report's "Reviews" section has all of them by number):

- unity-reviewer: soldiers' bullets hurt all eight kinds and five took them as the player's, a soldier's hit told a
  creature where the player was, heavy shots at creatures skipped the aim line, hitboxes a frame old, and small ones:
  applied. A camp fight stopping while the player is aboard is kept and documented.
- game-designer: squads busy with a creature never answered the player, strikes at soldiers could hurt the player with
  no arc, pay from a tower over a fight, assists for a glance, a hold too short to strike in, every claw disarming, a
  squad too quick to kill, a camp fight beside the player not counting as one, a scream pinning a squad: all applied,
  with its protocol.
- deck-performance: garbage per walker hit, fights past the solid ground, a Roller checking a walled soldier every frame,
  every practice range creature looking on one frame: applied. A blow on three bunched soldiers (guessed 1.5 to 5 ms)
  has its fix in the budget if it measures over 3 ms.

**Scores after:** see `scorecard.md`, pass 10. All stay: line 4 still has gap 13 to close in the cloud.

**Left open:** nothing here has run in Unity or on a Deck, and every number is a first guess. Not built: soldiers
taking cover from a creature, a creature hearing a soldier, the other five creatures fighting soldiers, a squad's
voices on meeting one. Next pass: gap 13, the cave and burrow creatures on the worlds (line 4).


## Pass 11 (3 Dec 2026): the Blind stalker in the cave networks

**Gap closed:** gap 13 in part. The worlds' cave networks had camps and darkness but no animal; the Blind stalker,
built from the olm for the caves, fought only in the practice range.

**Built** (report `docs/reports/cave-creatures.md`):

- The rules (`Creatures/CaveRules.cs`, plain C#): where it lives (`CaveField`: the deepest dark room of each network
  with no camp, no skylight and no way in; one number a network from the world's own stream; half the lairs lived in at
  ante 1, all from ante 3); a step on the network's own floor (`CaveStep.Try`: no floor, a wall, too steep, a lip too
  deep); whether someone is in the cave (`InCave`) or somewhere it cannot follow (`OffFloor`); a lunge's straight line
  by its own room (`LungeClear`); and when a lone walker keeps its step (`KeepsStep`).
- The Unity side: `CaveCreatures` wakes the nearest lived-in lair within 70 m once its walls are built, never in the
  player's view, never while they are aboard, one at a time (one lying still gives way to a lair 20 m nearer), puts it
  away beyond 110 m and gives it its credit (tier 2, `TaskIds.CaveCreature`). The stalker walks the cave with a footing
  of its own (`CaveFooting.OneWalker`), its whole network its range, hears only someone in the cave's air, bites someone
  lying flat (`CombatWorld.PlayerEyeHeight`), never lunges at the floor under someone held up, and joins pass 10's camp
  fight (`Layers.Creature`, `CampSide`, its bite on soldiers). Its kill pays only while it could answer the player
  (`LandReach`, with `cannotFollow`, `StalkerBrain.GaveUp` and `nearAnswers` for the caves). The music and the fight
  hold hear it; the playtest log counts it like the land creatures.
- Found while testing, in the networks themselves (`Planets/CaveNetwork.cs`): every way in left its room by a ledge of 1
  to 3 m (the climb began in the room's middle, and every stretch's round end kept a level floor under the next one's
  climb); a fifth of the ways in ran over or under another passage. Both fixed: a way in stays level under its room's
  dome, a round end's floor follows the passage's planned floor (`PlannedFloor`), and ways in are clash-checked like
  every other passage. This changes the caves of old seeds (37 of 173 networks on 40 seeds got a different way in, 6
  moved).
- The route planner: the same answers with no garbage and fewer sums (the start and the look-ahead tried in order, the
  first answer taken), fields let go one at a time, and every plan inside `OA.Cave.Plan`.

**Checked:**

- `dotnet test tools/rules-tests`: 3,331 tests, 3,330 passed, 1 skipped (the cabin bake check). New: `CaveCreatureTests`
  (24), three in `CaveNetworkTests`, and additions to `CampFightWiringTests`, `CreatureKillTests` and
  `CreatureFightTests`.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.

**Specialist reviews** (the report's "Reviews" section has all of them by number):

- game-designer: the 28 m leash (the whole network is its range now), the pay just outside a way in, hovering over it,
  the view check at every distance and giving way to a nearer lair: applied. A stalker hearing soldiers who fire: deferred
  (pass 10's open item).
- unity-reviewer: a player lying prone never bitten, the pay's count never finishing at a shaft or a way in, the skin
  parting on banks, laid off the real floor, no budget line, a stale comment: applied. The second was found to need more
  once a test walked it to six shafts' mouths.
- deck-performance: plan spikes, plans for its own moves, garbage on plan frames, waking for a fly-over: applied. Its
  pictures read at a run's start: kept (no first-wake stall; the practice range already holds them).
- The networks' fixes and the shaft's mouth came after the reviews and were measured and tested rather than reviewed
  again.

**Scores after:** see `scorecard.md`, pass 11. All stay: line 4 still has the Cave hunter and the Ambusher to bring to
the worlds.

**Left open:** nothing here has run in Unity or on a Deck, and every number is a first guess. Not built: the Cave hunter
in the networks and the Ambusher on soft ground (gap 13), the stalker hearing soldiers who fire, a stalker in the old
single caves. Next pass: the Cave hunter in the cave networks, on pass 11's cave rules (line 4).

## Pass 12 (3 Dec 2026): the Cave hunter in the cave networks

**Gap closed:** gap 13 in part. The cave networks had one animal, the Blind stalker, which hunts by ear; the Cave
hunter, built from the giant centipede and the brief's cave animal, fought only in the practice range.

**Built** (report `docs/reports/cave-hunter.md`):

- Which animal lives in a network (`CaveField.KindOf`, from the haunt's own seed, apart from the room's pick and the
  lot, so a stalker's lair, lot and seed are what they were): the hunter in most lava tubes (the Moon and Mars, 0.8), in
  few karst or ice caves (Earth 0.3, Ganymede 0.2). A lair too small for its body whichever way it lies is the
  stalker's. A woken animal is laid where its whole body lies in the cave's air (`LieIn`, `BodyFits`).
- The shared ground (`Creatures/CaveGround.cs`, `ICaveGround`): places held on the floor, the way along the passages,
  the strike's straight line inside `OA.Cave.Line`, and one step for both kinds that writes nothing when nothing is
  asked. A stale straight plan is never trusted (`CaveFooting.StraightThere`).
- The hunter's brain in a cave (`HunterBrain` with a `Ground`): it sees through no rock, from nearer in the dark and from
  nearer still a crouched or prone player until it has spotted them; calls once as it sees someone afresh
  (`creature.hunter.spot`, a dry chitter, held to the marks by `qa.py`'s new `calls`); strikes only along a straight
  line at someone on its own level and never at the floor under someone held up; goes round by the passages to someone
  over or under it on another level, waiting only where no way leads round; goes on to where it last saw someone, looks
  about 2.5 s and gives up; takes a shot as one place, where the shot came from; runs back 4 m after a strike and comes
  again; prowls round its lair, and lies still while nobody is in its cave.
- Both cave animals' bodies lie on the very path their heads took (`FollowPath`), never dragged through a bend's rock.
- Its pay follows the stalker's: held up counts only on the jets, for both kinds (`CannotFollow`, `PlayerOnJets`), so a
  kill late in a jump over it pays. The camps: it sees soldiers through the network's rock and its looks never fall on
  its own look's frame. The playtest log counts its calls and the time from a call to its warning.

**Checked:**

- `dotnet test tools/rules-tests`: 3,362 tests, 3,361 passed, 1 skipped (the cabin bake check), before the pass's two
  last fixes; after them the classes they touch were run again, 144 of 144. New: `CaveHunterTests` (30, in the same
  class as `CaveCreatureTests`, on the real networks), and additions to `CaveCreatureTests` (every length of the
  stalker's body checked against the rock), `CampFightWiringTests`, `CreatureKillTests` and `PlaytestLogTests`.
- `tools/audio/qa.py`: PASS, the call against every mark.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.

**Specialist reviews** (the report's "Reviews" section has all of them by number):

- game-designer: a hit gave it the player's live place through the rock (now one place, where the shot came from), it
  was silent until it reared (its call), which kind lives where was a coin flip (by the kind of cave), it stopped looking
  on arrival (it looks about), a jump on the Moon could cost a kill's pay (only the jets count): applied. A skitter of its
  legs: deferred (a voice that follows it, judged against the music on the Deck). Its aim and the stalker's tell, both a
  double click, are 7.8 to 8.4 apart by `qa.py`: for the ear on the Deck. Shot from outside a way in, it paces in the
  mouth for 24 s: a question for the playtest.
- unity-reviewer: a prone player never bitten, its body in the rock, the game and the tests disagreeing on its sight in
  the dark, a stale straight plan, a resting root written every frame, hitboxes lagging in the dark, a rear at its own
  feet in the practice range: applied (the first measured with no fault on the walls as built, and kept as the safer
  line).
- deck-performance: it never rested cheaply, four quarter-second checks on one frame, wake checks with the slot full:
  applied. The run-back search, a wake in one frame and up to four plans a second: kept, each with its marker and what
  to try if the Deck says it is dear (the budget's "Cave creatures").
- Two faults came after the reviews and were measured and tested rather than reviewed again: under a shaft it stared up
  at someone for good where the stalker went round and bit (now it bites at the same three shafts' mouths as the
  stalker, and is kept at the same three), and 4 of 520 lairs on six seeds were too small for its body (now the
  stalker's).

**Scores after:** see `scorecard.md`, pass 12. All stay: line 4 still has the Ambusher on soft ground and the stalker
hearing soldiers who fire.

**Left open:** nothing here has run in Unity or on a Deck, and every number is a first guess. Not built: the hunter's
drop from a cave roof and the skitter of its legs (the brief), the Ambusher on soft ground (gap 13), the stalker hearing
soldiers who fire (gap 12), either kind in the old single caves. Next pass: the stalker hearing soldiers who fire (a
plan to lure it into a camp, pass 11's design review), or the Ambusher on soft ground if the terrain can say where the
ground is soft; whichever can be finished properly in one pass.

## Pass 13 (3 Dec 2026): the Blind stalker hears the camps' guns

**Gap closed:** gap 12 for the stalker. Blind, it went only for a soldier who had shot it: a gunfight in the next room
meant nothing to an animal that hunts by ear, so a player could not set it on a camp on purpose (pass 11's design
review: "so a player can plan to lure it into a camp").

**Built** (report `docs/reports/stalker-hears-gunfire.md`):

- `CampEar` (plain C#): a soldier's shot in its cave is as loud to it as the player's own and heard as long (the suit's
  `StanceRules.shotHeard` 2.0 and `shotLoudFor` 1.5 s, one dial for both); between shots a soldier is as loud as
  `soldierNoise` 1.5; it goes on after a soldier it has stopped hearing for `soldierMemory` 6 s, to where it last heard
  them. Pass 10's `Quarry` decides with "sees" read as "hears", so the nearest sound wins (`QuarryView.NoticeRange`).
- `CampSide` by ear (`Ear`, `HeardIn`, `Listen` inside `OA.Cave.Ear`), set only for a stalker on a cave network; only
  soldiers in its cave's air are heard, through the rock between rooms. `MannequinCombat.LastShotAt` is stamped before
  the round flies. `StalkerBrain.Hears` and `Feels` are its think's own sums, asked of the player's senses every frame.
- From the reviews: the click is the player's alone (after a soldier its gills kick silently); the player touching it
  beats every hold and grudge (`QuarryView.PlayerFelt`), never a strike under way; the first lure names the rule once
  over the crosshair (`LureLine`, `AimLines.Tell`, `CombatWorld.CreatureLured`, `HitMarker`), with the aim lines'
  limits; between looks a soldier picked out is let go once their shot is no longer heard; every shot that hurts it is
  judged by ear at once; one sum for one who is both hurter and quarry.
- The playtest log counts turns by ear (`TurnsByEar`), fights begun that way (`BeganByEar`), lures and how each ended
  (`Lures`, `LuresOnSoldier`, `LuresBack`), hurts by its kind within 10 s of a lure (`HurtAfterLure`) and the line's
  showings (`LureLinesShown`).

**Checked:**

- `dotnet test tools/rules-tests`: 3,378 tests, 3,377 passed, 0 failed, 1 skipped (the cabin bake check), after the pass's last fixes. New: `CaveEarTests` (7, in the same class as `CaveCreatureTests`, on the real
  networks: 32 of 32 gunfights bitten, 16 of 16 over a roof never heard, 32 of 32 short gunfights bitten (18 from past
  30 m), 18 of 18 lone marksmen, 46 of 46 lures, 12 of 12 nearer players kept, 32 of 32 players in its way bitten where
  the hold alone walked past all 32, its hearing its brain's own sum on 1,800 senses), and additions to
  `CampFightRulesTests` (4), `CampFightWiringTests` (2), `PlaytestLogTests` (2) and `WhereToShootTests` (1).
- Runtime compile check: clean apart from the two known `excludeLayers` lines.

**Specialist reviews** (the report's "Reviews" section has all of them by number):

- unity-reviewer: the tests' gunfights went on at nobody where the game's soldiers fire only at what they see (now
  short gunfights too, in their own test and the lure test, and hide-and-wait in the protocol); the click went off for
  soldiers; a turn could land on a shot no longer heard; a repeat shooter was judged late; two nits: all applied.
- game-designer: the rule is right and small, a tactic not a farm. The click no longer meant "it has your place", a
  touch during a lure was a coin flip, nothing named the rule: applied. Numbers and the trade-off: kept. A soldier
  outside the cave who shoots it is now ignored: kept on purpose and written down. The protocol's counts: applied in
  part (lures, how they ended, hurts soon after, the line); why a lure ended, the stance and planned lures are read off
  the event lines.
- deck-performance: no garbage, under 1 µs a frame; one sum for one soldier who is both, and the marker `OA.Cave.Ear`:
  applied. Bites on squads more often, up to 13 sums a look, a sum a hurting shot, looks sharing frames: kept, each with
  what to try if the Deck says it is dear (the budget's "Cave creatures").

**Scores after:** see `scorecard.md`, pass 13. All stay: line 4 still has the Ambusher on soft ground, now the last
piece of it that can be built in the cloud.

**Left open:** nothing here has run in Unity or on a Deck, and every number is a first guess. Not built: the Cave
hunter or the land creatures hearing soldiers (they see them), the stalker hearing soldiers who are not fighting, the
Ambusher on soft ground (gap 13), the hunter's drop from a cave roof and the skitter of its legs. Next pass: the Ambusher
on soft ground, if the terrain's own sums (its soil on gentle ground, its dunes) can say where the ground is soft within
one pass; otherwise the biggest piece of line 3 or 6 that can be closed without the Deck, or the report that the loop
has done what it can on paper.

## Pass 14 (3 Dec 2026): the Ambusher lives in the sand

**Gap closed:** gap 13 for the Ambusher. It lived only in the practice range, because the worlds had no "soft ground"
(the brief) for it to live in. The terrain's own sums can say where it is: sand is where the dunes are drawn.

**Built** (report `docs/reports/ambusher-in-the-sand.md`):

- `PlanetTerrain.Sand` and `TerrainPoint.Sand`: the share of their height the dunes are drawn at, from the dune country
  of a world's profile (handed out of the height sum, so the sand and the dunes never disagree) or a stamped field of
  sand (`IsSandField`: barchan, linear and star dunes, sand seas); plain C#, safe on any thread, no garbage. Mars,
  Titan and inside Saturn have dune country (a quarter to a third of their ground), Earth only its dune fields.
- `BurrowField` (plain C#): one burrow for every `sandPerBurrow` 60,000 square metres of sand, at most `mostBurrows` 12,
  on sand at least `sandAtLeast` 0.5 with sand `sandAround` 8 m off on four sides, no steeper than `burrowSlope` 0.5,
  dry, clear of caves, 70 m apart, 60 m from the other haunts, 80 m from camps and bases, 250 m from the pad; a seeded
  stream of their own (`land.burrows.<world>`), after the other haunts in the list so none moves or is renumbered; lived
  in by the haunts' rule. Found on the haunts' patient job by `LandCreatures`, which wakes a worm buried
  (`StartUnder`, `ClearSand`).
- `BurrowGround`: it moves, comes up and strikes only in its sand, so the edge of the sand is the edge of its world;
  tunnelling after someone off its sand it comes up at the edge, and stopped where it cannot come up it gives up and
  goes home. `Ambusher` on a world: `Footing`, `Burrow`, `Steepest`, `Credit`, `Move` in its sand, `ClearAbove` by the
  terrain's sums, the drag through `Astronaut.Carry`.
- `BurrowReach` (its pay, on `LandReach`): someone it could never come up and strike (no sand within its rear range,
  4.3 m, of their feet; beyond where it roams; perched over 1 m up on something or on their jets) is somewhere it cannot
  follow; only its own fight answers; out of reach after 4 s, and the note says IT CANNOT LEAVE ITS SAND · NO PAY OUT
  OF REACH (`CreatureTiers.SandBound`).
- From the reviews: the hold lets go of someone driven off or lifted clear, and the suit is carried in the air too
  (never upward); one rear range for its warning and its pay; a worm that comes up by itself is after nobody
  (`AfterPlayer`, `Hunting`); the player's place in its parent's space; the heap swells from flat; the hold survives a
  pause; its pictures only when it lives in the sand; hitboxes synced only within 30 m; the sand looked at first in the
  burrow search. And the sand's colour (`ColorAt`): the world's own sand-field colours at their strengths, at least 0.2
  lighter or darker than the ground it lies on, bleached toward a pale grey where pale sand cannot be made paler, coming
  in over a few metres round sand 0.5, so the edge of its world can be seen from the ship and from the dunes' edge.
- The playtest log: its footing and sight, its notice by `Hunting`, and for each worm on a world how often it came up at
  its sand's edge, stopped there (`EdgeStops`).
- `tools/terrain_view sand <body> [seed]`: places on the edge of a world's sand to point a camera at.

**Checked:**

- `dotnet test tools/rules-tests`: 3,398 tests, 3,397 passed, 0 failed, 1 skipped (the cabin bake check), after the pass's last fixes. New: `AmbusherInTheSandTests` (16, on the real terrain of Mars, Titan,
  Saturn and Earth at three seeds: the sand is the dunes to 1e-5; burrows Mars 7, 7, 6, Titan 2, 2, 2, Saturn 12, 12, 12,
  Earth 2, 1, 3; a player 2.2 m and 4 m past the edge struck on all four worlds, 5.4 to 8.7 s in, and it never leaves its
  sand; a player on the rock 4.5 to 7.6 m past the edge, or perched 1.5 m up, never struck and out of reach from
  4.00 s; the sand's colour a typical colour difference of 9.0 to 32.2 at 23 edges, coming in over 0.3 to 4 m at most),
  three in `AmbusherRulesTests` (coming up by itself is after nobody; driven off or lifted clear it lets go; stopped
  where it cannot come up it gives up and goes home), and additions to `CreatureKillTests` and `PlaytestLogTests`. The
  realism rules still hold with the sand's colour.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.
- `tools/terrain_view`: before and after pictures of the sand's edge on Mars, Titan and Earth (`ralph/pass14/` in the
  project's files; not Unity screenshots).

**Specialist reviews** (the report's "Reviews" section has all of them by number):

- unity-reviewer: rising by itself counted as hunting; the player's place in world space; the heap popped in; the drag
  only on the ground; a pause could drop the hold: all applied. The far copy over budget (6,395 against 4,800): kept and
  written down.
- game-designer: the rule is right (the dunes are a visible choice of route), the warning holds. The hold never let go,
  the pay judged reach by its strike and a metre more (a player 4.3 to 5.6 m off on the rock, or 1 m up, was in reach and
  never struck), the edge of its world could not be seen: all applied (the edge by the sand's colour; stones left off
  the sand in the shader not built). The camps: pass 15's first item. The shared cap: giving way not built; the endless
  tunnelling at a blocked edge fixed. Hopping on Titan: a Deck question.
- deck-performance: no garbage a frame; the sand 0.1 to 2.7 µs; the height sum unchanged. Pictures gated, hitbox sync
  within 30 m, the sand before the height in the search, the cheap reach test first: applied. The death's 26 pieces, the
  pose while waiting, the buried checks and keeping the reach answer: kept, each with what to try if the Deck says it is
  dear (the budget's "The Ambusher in the sand").

**Scores after:** see `scorecard.md`, pass 14. Line 2 stays 8: the design review would have taken a point for an edge
the player could not see, and the sand's colour closes it. Line 4 stays 7 until the worm fights the camps.

**Left open:** nothing here has run in Unity or on a Deck, and every number is a first guess. Not built: its fights with
the camps, giving way within the shared cap, the shader's stones left off the sand, a tunnelling sound, the heap taking
the ground's colour, the far copy brought to budget, the hunter's drop from a cave roof and the skitter of its legs.
Next pass: the Ambusher and the camps (pass 10's rules: its strike landing on soldiers, soldiers' bullets stopping at it,
`ICampFoe`, layer 15), then the report that line 4 is done on paper, or the biggest piece of line 3 or 6 that can be
closed without the Deck.

## Pass 15 (3 Dec 2026): the Ambusher and the camps

**Gap closed:** gap 13's last cloud piece. The Ambusher was the one creature on the worlds left out of the camps' fight
(pass 14's design review, finding 4): soldiers' bullets passed through it, its strike and hold were the player's alone,
and a squad could cross its sand untouched where the player could not. And with both land places taken, a worm lying
in wait far off kept one while the player walked toward an empty haunt.

**Built** (report `docs/reports/ambusher-and-the-camps.md`):

- Pass 10's rules read by feel: its camp side has a `CampEar` with `Feet` (a soldier walking is the player walking, a
  shot the player's shot, one standing still silent but at its hole; measured to their feet, `CampSide.ByFeet`); a
  soldier's `Gait` (`Still`, `Walking`, `Down`), and one off their feet for good is left alone (`CampEar.LeavesAlone`).
  It feels only soldiers standing where it could come up and strike them (`Ambusher.CanComeTo` as `HeardIn`: the
  player's own reach test, as standing, never on jets), so a squad on the rock never draws it.
- Its jaws (`CampFightRules.jaws`) land on whoever is in them; the soldier it struck at is held by the piece they closed
  on, dragged (`MannequinCombat.HeldByCreature`, `MannequinLocomotion.Drag`) and chewed (`chew`: the shin off on the
  third beat), let go at `letGoDamage` (six rifle rounds), at 3 s, or when they are gone. Its hitboxes on layer 15,
  `ICampFoe`, `CampFight.Died`; its warning at a soldier on the visor only once its jaws could reach the player
  (`JawsAhead`); assists; the lure line; the restless squads that walk into its sand are taken.
- The squad model (`AmbusherAndASquadTests`, the design review's first finding): the game's soldier, alone and in a
  squad of three, 256 fights each on the real sand, against its real brain. Before: a lone soldier taken on its first
  ambush four times in five, a squad losing a man in nearly nine fights in ten, lone fights past a minute. Three rules of
  its camp side, the player's fight unchanged: soldiers see it as the sand breaks over its head
  (`AmbusherLayout.SandBreaks`, `AimPoint`); a downed soldier is left alone; it gives the camps up for 20 s after a hold
  or after eight goes that took nobody (`CampRest`, `campRestSeconds`, `campGoes`, `CampSide.RestUntil`). After: 121 of
  256 lone soldiers taken on its first ambush, 93 of 256 squads lose a man, no fight over 45 s (the longest 40.9 s).
- Giving way (`LandField.GivesWay`, `LandCreatures.GiveWay`): with both places taken, a worm lying in wait after nobody,
  never hurt since it woke, 20 m further than the nearest haunt to wake and out of sight (the live camera's corner of the
  view plus 5 degrees, never under 75), is put away for it.
- The playtest log: turns by feel, soldiers held and those on their way, how each hold ended, its rests.

**Checked:**

- `dotnet test tools/rules-tests`: 3,418 tests; on the first full run one failed (pass 12's wiring test pinned the camp
  side's `LooksNow` line, which now also waits out a rest); brought up to date and re-run with the playtest log tests,
  57 of 57 passed; so 3,417 pass, 0 fail, 1 skipped (the cabin bake check). New: `AmbusherAndTheCampsTests` (10, on the
  worm's real brain and the real sand of Mars, Titan, Saturn and Earth: 128 of 128 soldiers walking in taken; one
  standing still never felt until they fire; the nearest steps win; a soldier firing from where it could never come up
  never gone after, one just off its sand struck from its edge, 8 of 8; idealised soldiers who step back and shoot never
  taken, 62 of 64 kill it), `AmbusherAndASquadTests` (3: the lone soldier, the squad of three, the model's figures held to
  the game's), four in `CampFightRulesTests` (by feel, by ear unchanged, the jaws and the chew, the rest), one in
  `CampFightWiringTests`, one in `LandRulesTests` (giving way out of sight on the Deck, 16:9 and 32:9), one in
  `PlaytestLogTests`, and changes to the pass 10, 12 and 14 wiring tests.
- Runtime compile check: clean apart from the two known `excludeLayers` lines.

**Specialist reviews** (the report's "Reviews" section has all of them by number):

- unity-reviewer: a destroyed held soldier turned the hold onto the player (Unity's fake null); the sand sums for every
  soldier felt; a slow frame let a held soldier think unheld; the aim point on a rounding edge: all applied.
- game-designer: the rule is right. The first model's soldier was too strong to say anything: the squad model was built
  with the game's soldier, came out the other way (the worm too strong), and three camp-side rules brought it inside the
  reviewer's acceptance; `ambushOff` kept (it would change the player's fight). A crawling soldier felt as walking
  (applied, then replaced by leaving downed soldiers alone), the lure line shown for it, giving way by the live corner and
  never once hurt, the chew's six rounds: applied.
- deck-performance: no garbage a frame. The cheap test before the memory, places kept for the worm's life (16), 66 sand
  looks a frame between every worm, its own reach look off the camp look's frame, `OA.Sand.Feel` and `OA.Sand.Reach`:
  applied. A baked grid of reach round each hole: not built (the last resort). The hold's sync and drag ray and giving
  way's one-think swap: kept (the budget's "The Ambusher and the camps").

**Scores after:** see `scorecard.md`, pass 15. Line 4 goes to 8: every land and cave creature now lives where the brief
puts it and fights the camps, and what is left for the line waits on the Deck or a playtest's answer (the hunter's drop
and skitter, soldiers taking cover from creatures, a squad's voices, the sea's surface). Lines now 8/8/6/8/8/7.

**Left open:** nothing here has run in Unity or on a Deck; every number is a first guess set with a model of flat ground
and no cover, and the model's figures move a long way for a small change in where soldiers first see the worm. Not
built: the swimmers in the camps' fight, soldiers seeing the heap of a tunnelling worm, a baked reach grid, and pass
14's list (the shader's stones off the sand, a tunnelling sound, the heap's colour, the far copy to budget). Next pass:
the biggest piece of line 3 or 6 that can be closed without the Deck (gap 14), or, if none, the report and a request to
Matthew for a Deck playtest.

## Pass 16 (3 Dec 2026): the sounds the game asked for but never had

**Gap closed:** gap 14's sound, and a wider hole found on the way. Re-scored from the code first: 8/8/6/8/8/7, line 3
held at 6 by what the cloud cannot do. Before making the worm's tunnelling sound this pass asked whether every sound the
game names exists. The game plays nothing, and says nothing, for a name its manifest lacks: four creatures asked for
`gore.pop.limb`, which was never made, so their pieces came off in silence, and the prize envelope's thirteen cues fell
back to other sounds or to nothing.

**Built** (report `docs/reports/missing-sounds.md`):

- `SoundCoverageTests`: every quoted sound name in the runtime and editor code is looked up in the manifest; a name
  built from parts needs a test that builds every name it can make (`BuiltFrom`).
- Creature pieces pop with a person's pop of the piece's size.
- The prize envelope's eighteen sounds (`tools/audio/sfx/envelope.py`): dry paper, wax and card foley that never rings
  at the clock's 979, 1629 or 640 Hz; stars on the D pentatonic and six reveals in D, each longer and at least 1 LU louder
  than the one below, each at least 2.5 from every other reward; a short sound for each kind of prize. Played by
  `EnvelopeScene.Cues` with the old sounds as fallbacks; a skip plays the prize's own two.
- The worm heard coming: `creature.ambusher.tunnel` (a 2.4 s loop of churning sand, 59% between 250 Hz and 1.75 kHz)
  and `Creatures/TunnelSound.cs` (level by its real move from 0.45 held to 1 at pace, eased in and out, pitch with speed,
  one voice for every worm on the nearest), wired in `Ambusher.HearTunnel` and `QuietTunnel`; the dial
  `AmbusherRules.tunnelHeard`; the playtest log counts its runs after the player.

**Checked:** the full rule tests after the pass's last fixes: 3,449 tests, 3,448 passed, 0 failed, 1 skipped (the cabin
bake check); new in this pass: `SoundCoverageTests` (8), `TunnelSoundTests` (13), eight in `EnvelopeLookTests` and one
in `PlaytestLogTests`. The rules project had been leaving `EnvelopeLookTests` out of the cloud run without a word,
because a string in one of its source checks named the engine's namespace; rewritten, its 20 tests ran, and CLAUDE.md
("Verifying without the editor") now says how to see that new tests really ran. The runtime compiles apart from the
two known `excludeLayers` errors. `tools/audio/qa.py`: PASS, 0 failed, the eight older warnings.

**Specialist reviews** (the report's "Reviews" section has all of them):

- unity-reviewer: loops kept Unity's default roll-off and never fell silent with distance; a fade-out with no place
  jumped into the helmet; the grind dipped as it changed worm; a refused envelope sound played its fallback; a skip played
  the reveal and its kind in one frame; the envelope's sounds stayed in memory all session; the log counted a look only
  as a run ended. All applied: loops take the one-shots' roll-off and keep their place fading out
  (`MixMath.LoopKeepsPlace`), `TunnelSound.Takes` hands over by level, `EnvelopeScene.SoundFor` asks
  `AudioDirector.Has`, `EnvelopeScene.Skip` keeps the gap, the reveals and kinds load as a show opens
  (`AudioManifest.WarmsAtStart`, `AudioDirector.Warm`), a look is counted at once.
- game-designer: a rarer prize strained longer and shook harder, so a Legendary was a Celestial's build-up one rattle
  short (rule 9): every prize now builds up the same until the crack (`Anticipation` 1.0 s, `ShakeStrength`). The
  tunnelling was heard only in its last metres: full level to 10 m and 6 dB louder, falling away over 0.12 s as it comes
  up (`RiseFadeOut`) so the heave is heard clear. The kind of prize was lost under the rarer reveals: lifted per rarity
  (`KindLiftDb`, checked by `qa.py` over every reveal). The Celestial was near silent at its flash: a glass chord struck
  with it. The Exotic's figure was the new-gun fanfare on the same vibraphone: music box, glass and harp, no vibraphone
  in any reveal. The protocol could not be run: the F6 preview on the Collection page (27 reveals, nothing won or saved),
  and the log now says whether the sound was on and what came of each run. Scores: no line moves.
- deck-performance: no garbage a frame, voices within their caps; the envelope's 4.94 MiB at the start became 1.28
  (its two prize sounds load as a show opens); a fade-out with no place, the log's faces: applied. Mono foley (0.76 MiB):
  not done (small once the reveals load when needed, and the paper and wax are placed in stereo).

**Scores after:** see `scorecard.md`, pass 16. No line moves: everything is measured, nothing heard, and line 3's
blockers stand (the guns, the seat view, nothing of the realism passes seen in Unity). Lines 8/8/6/8/8/7.

**Left open:** nothing here has been heard, in Unity or on a Deck. Gap 14's pictures (the heap's colour, the stones off
the sand, the far copy) and gap 15 (the launch's heat shimmer, which `LaunchModel.Shimmer` already works out) can still
be built in the cloud, so the loop goes on. The eight older low-sound warnings wait for the Deck's speakers.

## Pass 17 (4 Dec 2026): the launch's heat shimmer

**Gap closed:** gap 15. Re-scored from the code first: 8/8/6/8/8/7, line 3 held at 6 by what the cloud cannot do. Of
what the cloud can still do for line 3, the largest piece was Part B Milestone 8's heat shimmer: the last of the six
launch pieces it names, worked out by `LaunchModel.Shimmer` since Milestone 8 and never drawn, in the first minute of
every run. Weighed against the rest of gap 14 (each one creature on a few worlds).

**Built** (report `docs/reports/heat-shimmer.md`):

- `Launch/HeatShimmer.cs` (plain C#): the hot air (a layer over the ground and the exhaust column under the bells, in a
  round bound, never inside the cabin), how far a line of sight is bent (six steps weighed by the lever, the column's
  four only where the line passes it, the strength as a random walk through stirred air), which way (two sizes of rising
  ripple read in the air near the eye, so neighbouring pixels swim together), never a colour from something nearer,
  warming and cooling on game time, each showing's ripples from a place of their own, and the pixel gate: the most it
  could move a pixel of a camera's picture (`MostPixels`), drawn from half a pixel until under a third (`Judge`).
- `OA_Shimmer.shader`: the same sums step for step, as the first see-through draw, from URP's copies of the scene.
- `HeatShimmerFx` on the ship: a column about the hot spot drawn from inside, only for the camera filling the screen
  (the pilot's eyes or a pole camera; never the landing camera), the copies asked for once as it starts to show and
  given back as it stops (`PostFx.SceneCopies`, both or neither), warmed up on the pad before the first lift-off.
- The setting (pause > Feel, "Heat shimmer under the engines"), F3's words, the playtest log's HEAT SHIMMER section,
  `ProjectSetup`'s "heat shimmer copies" step, the budget row, sign-off line E4.
- `tools/terrain_view shimmer <view>`: the view at Earth's pad at the Deck's 1280 x 800, bent frame by frame by the
  game's own C# (pictures in `/mnt/project-files/orbital-ante/ralph/pass17/`; not Unity screenshots).

**Checked:** the full rule tests after the pass's last fixes: 3,481 tests, 3,480 passed, 0 failed, 1 skipped (the cabin bake check). New in this pass: `HeatShimmerTests` (32),
on the real ship's numbers at the Deck's screen size, following a real lift-off from the pad (the seat on Earth 2.6 px
at most, over 0.75 px for 1.9 s; a pole camera 2.7 px for 4.4 s; Mars 1.7 px; the Moon nothing; never visible and not
drawn). The offline shader check: no failures. Offline Deck figures (RADV, Van Gogh): pixel shader 898 instructions,
32 registers, no spills. The runtime compiles apart from the two known `excludeLayers` errors.

**Specialist reviews** (the report's "Reviews" section has all of them):

- game-designer: as first tuned the seat barely saw it (about a pixel for under a second at a real lift-off, inside the
  heaviest shake), and the report's timings came from an 8 m/s climb. Applied: `mostAngle` 0.016 and `warmSeconds` 0.3
  with the pole cameras held to 0.6 of it; a real lift-off in the rule tests; the pixel gate; `fineRise` 3.0 so the fine
  ripples never step at 30 frames a second; every showing scattered; the setting renamed; principle 8, not 1. Scores: no
  line moves.
- unity-reviewer: no blockers. The first ignition would build the shader's program, URP's copy passes and a texture on
  one frame (warmed up on the pad, and the log keeps each showing's worst early frames); a refused camera was asked
  again every frame (kept); `SceneCopies` said yes when nothing was set (both or neither, with words); a "²" in the
  shader (plain ASCII now).
- deck-performance: no blockers. A pole camera filling the view is the dearest (1.2 to 1.9 ms with the copy): On Pole
  Cameras is the first dial to lower; the seat paid full while the bend was under half a pixel (the pixel gate); the
  first showing (the warm-up); per-frame reads and once-a-second conversions (gone); the log could not see the cost (it
  keeps the worst frames and counts over 20 and 34 ms). Not applied: one noise call for both ripple directions (the
  next lever), the copy's texture made afresh at each showing.

**Scores after:** see `scorecard.md`, pass 17. No line moves: line 3 is held by the guns, the seat view and nothing of
the realism passes seen in Unity, and the shimmer is judged only offline. Lines 8/8/6/8/8/7.

**Left open:** nothing here has been seen in Unity or on a Deck. Gap 14's pictures (the heap's colour, the stones off
the sand, the far copy) can still be built in the cloud, so the loop goes on.

## Pass 18 (4 Dec 2026): sand that looks like sand

**Gap closed:** gap 14. Re-scored from the code first: 8/8/6/8/8/7, line 3 held at 6 by what the cloud cannot do. Of
what the cloud could still build for line 3, gap 14's three pieces were left (the stones off the sand, the worm's heap
in the ground's colour, the worm's far copy), all from passes 14 and 15, and one piece of work: the sand where the worm
lives, and its mark on it, drawn as sand. Line 6 had nothing larger.

**Built** (report `docs/reports/sand-look.md`):

- The ground's mesh carries the sand: `TerrainMesher` keeps each corner's `TerrainPoint.Sand` (`ChunkData.Sand`; a skirt
  corner its edge's) and `PlanetSurface` hands it to the shader as UV0's fourth number, written as how much is not sand
  (`GroundRelief.Packed`), so a mesh without it is no sand.
- `OA_Ground` in `OA_Terrain.shader` and its C# twin `Planets/GroundRelief.cs` (the same sums, held together by the rule
  tests; `tools/terrain_view` now draws with it instead of its own drifted copy): sand drawn as sand over a narrow band
  of its share round the worm's sand and the colour's edge (`Shown`); on it no stones, lower hummocks and the wind's
  ripples (0.7 m apart, 4 cm high, lopsided while a wave spans enough dots, wandering, turning, stronger in patches,
  broken in the hummocks' hollows, off slip faces and the poles, gone before they could shimmer), behind a branch so
  ground with no sand pays nothing for them.
- `Creatures/HeapLook.cs` and `Ambusher.TintHeap`: the heap takes the colour of the ground under it, a shade darker,
  over its paint as measured from the model's own files, held under the palest ground the realism rule allows, looked
  at again as it moves and while it lies still (`OA.Sand.Tint`), only in linear colour; the dial
  `AmbusherRules.heapTakesGround` and the playtest log's "its heap in its own paint".
- The worm's far copy: `FAR_HOW` in `build_creatures.py` thins its small shapes too; 4,656 triangles as drawn (was
  6,395), within a few millimetres of the full model both ways (`CreatureFarCopyTests`).
- Pictures in `/mnt/project-files/orbital-ante/ralph/pass18/` (terrain_view and Blender, not Unity screenshots).

**Checked:** the full rule tests after the pass's last fixes: 3,505 tests, 3,504 passed, 0 failed, 1 skipped (the cabin bake check). New in this pass: `GroundReliefTests` (13),
`HeapLookTests` (5), `CreatureFarCopyTests` (6) and a `PlaytestLogTests` case, confirmed to run in the cloud. Across 12
edges of Mars's and Titan's sand the stones give way to ripples over 8.8 m (half of them), against 46.5 m had they
followed the share; nothing of a ripple finer than four dots is drawn at more than 0.054 of its height (0.391 before
the review); 13% of the sand has no ripples and 56% full ones; the heap is the ground's hue at 0.7 of its brightness on
Mars, Titan and Saturn (0.68 on Earth). The offline shader check: no failures. Offline Deck figures (RADV, Van Gogh,
the matrix swizzle written out in a scratch copy): 56 registers and 18 waves before and after, 2.4% more estimated work
a pixel. The runtime compiles apart from the two known `excludeLayers` errors.

**Specialist reviews** (the report's "Reviews" section has all of them):

- unity-reviewer: nothing that must be fixed. In gamma colour the heap would turn near white (only in linear colour
  now); a heap lying still was never looked at again (every 2 s); the look on the main thread is safe (a profiler
  marker and a budget line); one draw outside the SRP Batcher (noted).
- game-designer: the edge was in the wrong place, ripples up to 70 m outside the worm's sand (the band); the heap is
  right for realism but too faint at range, and serves realism, not rule 7 (`Fresh` 0.7, `MostLight` 0.71, the dial,
  the protocol's absolute bar); the steep side would shimmer first (eased out from 12 to 8 dots); the crests never
  ended (breaks); CLAUDE.md drift (fixed). Scores: no line moves; next is gap 16, then the Deck playtest.
- deck-performance: the first offline figures were wrong (glslang turned the matrix swizzle into nonsense and the
  ground's noise was dropped: 56 registers and 18 waves, not 40 and 24; `OA_Model` and `OA_Water` use the same swizzle,
  so pass 6's figures for `OA_Model` are suspect); ground with no sand paid for the ripples (the branch); 1.5 MB more
  vertex memory (in the budget; the colour's alpha not used, see the report).

**Scores after:** see `scorecard.md`, pass 18. No line moves: line 3 is held by the guns, the seat view and nothing of
the realism passes seen in Unity, and the design review found the other creatures' far copies (gap 16) open. Lines
8/8/6/8/8/7.

**Left open:** nothing here has been seen in Unity or on a Deck. Gap 16 (every creature's far copy measured as the
worm's is, with checks for facets and picture stretch, the Roller and the Sprinter cut again) can be built in the cloud,
so the loop goes on; after it, the design review says to ask for the Deck playtest and Matthew's two line-3 decisions.

## Pass 19 (4 Dec 2026): every creature's far copy

**Gap closed:** gap 16. Re-scored from the code first: 8/8/6/8/8/7, line 3 held at 6 by what the cloud cannot do. Gap
16 was the last piece of line 3 the cloud could build, and pass 18's design review said to stop after it.

**Built** (report `docs/reports/creature-far-copies.md`):

- `CreatureFarCopyTests` grew from the worm's 6 checks to 56 cases over all nine kinds, each judged from where the game
  first shows the far copy and at the size each piece is drawn (`PixelIn`): triangles and corners as drawn, no wound
  piece; the surface both ways within the lesser of a tenth of a piece's half-width and half a pixel; no more hard
  lines of light than the full model plus 0.5 m a square metre (the facet check, as it is seen); each side of a thin
  shape lit as that side; pictures at the full model's size (the stretch check); colours as the Deck sees them (95th
  per cent and average); every creature class changing where the tests judge it; the Pack biter's turn.
- `oa.thin(..., fit=True)` in `oa_blender.py`: every shape cut to the fewest triangles that keep it within one error,
  the same share of its piece's half-width for every shape, found by halving to fit `FAR_SHARE` 0.30 of the full
  model as drawn; what is left over goes to the shape furthest off; shading carried from the full model a stretch of
  faces at a time; places on the pictures from the full model's file (`oa.pictures_from`). `FAR_HOW` is empty. All nine
  far copies cut again (far copies only); the wound pieces are out of them.
- `Creatures/CreatureDetail.cs`: one function for each kind's range, which the eight creature classes and the tests
  share. The Pack biter's range is 0.6 of a body's, so it is drawn in full before it can ask for its turn
  (`BiterBrain.BidWithin`).
- `DetailRule.Pick`: full places go nearest for its size (distance over range), not nearest.
- `Tests/EditMode/TestPicture.cs`: the PNG reading shared with `HeapLookTests`.
- Pictures in `/mnt/project-files/orbital-ante/ralph/pass19/` (Blender with the game's pictures, not Unity screenshots).

**Checked:** the full rule tests after the pass's last fixes: 3,556 tests, 3,555 passed, 0 failed, 1 skipped (the cabin
bake check); the 51 new ones (50 far copy cases and a `DetailRuleTests` case) confirmed to run in the cloud. Pass 18's
far copies fail 31 of the 56. The new ones: 27 to 30% of the full models' triangles as drawn, 19 to 43% of their
corners; within 0.32 of a pixel where they change; no piece draws more hard lines than its full model; at most 0.2%
lit from another side; pictures stretched on at most 1.6%; colours within 0.141 (0.036 on average); seen from inside
0.00%; 1,017 KB on disk (1,360 before). The runtime compiles apart from the two known `excludeLayers` errors.

**Specialist reviews** (the report's "Reviews" section has all of them):

- deck-performance: neutral on the Deck. The far files kept the wound pieces, never drawn (left out now, and tested);
  the tests' garbage and cache in Unity's runner (one stack a thread, structs, the cache let go).
- game-designer: the Screamer's far wings lit from their rims, 38% and 52% (shading carried a stretch of faces at a
  time, and a test); the belly and the hunter's head thinnest (declined as a rule: the same error for every shape, and
  both are within a third of a pixel; the head took the leftover); bars a player would not see (pixels at the drawn
  size, an average colour bar, hard lines 0.5); full places by size; the Pack biter's turn on its far copy; the stretch
  bar (3%). Line 3 stays 6; nothing for it left in the cloud.
- unity-reviewer: the Cave hunter's far legs drew 5.4 m of hard lines a square metre (fixed by the same shading); the
  docs' old figures (updated); pixels in the model's metres (`PixelIn`); the crowd putting a far copy closer (the
  protocol); `AssetsFolder` (kept); the run time under Mono (not measured).

**Scores after:** see `scorecard.md`, pass 19. No line moves: line 3 is held by the guns, the seat view and nothing of
the realism passes seen in Unity. Lines 8/8/6/8/8/7.

**Left open:** nothing here has been seen in Unity or on a Deck. **The loop stops**: nothing more that matters closes
in the cloud. It asks Matthew for a Deck playtest (the protocols of passes 8 to 19's reports) and his two line-3
decisions (the gun packs, PR 72). The one cloud step left, the people's far copies measured the creatures' way, is
gap 17.
