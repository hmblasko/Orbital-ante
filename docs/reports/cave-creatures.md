# The Blind stalker in the cave networks (Ralph loop pass 11, 3 Dec 2026)

Matthew asked for "enjoyable gameplay", and his list of creatures put the olm in the caves. The worlds' cave networks
(Earth's karst, the lava tubes of the Moon and Mars, Ganymede's ice caves) have had camps since 16 Nov 2026. Until now
no animal lived there: the Blind stalker, built from the olm, fought only in the practice range.

This pass puts it in the networks. Each network has one, in a dark room of its own. It walks the cave's own floor,
finds its way along the passages anywhere in the network and hears whoever comes into the cave. It also joins the
camps' fight of pass 10.

The tests that walked it through the networks also found faults in the networks themselves: every way in left its
room by a ledge, a fifth of the ways in ran over or under another passage, and a walker could circle for ever at the
foot of a bank. Those are fixed too (see "Found while testing").

**Nothing here has been run in Unity.**

## What changed

| | |
|---|---|
| Problem | The caves had soldiers and darkness, but nothing in the dark that hunts by ear. The game's stealth (crouch, prone, sneak, a dark cave hiding you) was only ever used against soldiers who see. The one creature built for it, blind and listening, was kept in the practice range, so a run never met it. Gap 13 on the scorecard. |
| Hypothesis | A blind hunter in the deepest dark room of each network gives the caves a fight that stealth decides. The player learns from its tell (a click and a kick of its gills every time it takes a new place) that standing still away from where they were heard is safe, and that a shot is heard. Led into a camp, it gives the player another way to use the caves. |
| Principle | **Fun core gameplay first (1).** **Learnable challenge (3):** one tell, the same as in the practice range, and the same warning, aim and lunge. **Discovery that matters (4):** what lives in the deep rooms. **Legible risk and reward (5):** a kill from where it could never reach pays nothing, and says so. **Varied intensity (8):** a quiet, tense fight between the gunfights. Part B section 10 (aliens "each with unique properties") and Matthew's 17 Nov 2026 creature list ("olm (caves)"). |
| Smallest test | `CaveCreatureTests` (24 tests) on the real networks of Earth, the Moon, Mars and Ganymede; `CaveNetworkTests` for the networks' own fixes. `CampFightWiringTests`, `CreatureKillTests` and `CreatureFightTests` follow the stalker into the camps' fight, its pay and the fight hold. |
| Acceptance (offline, met) | All of the tests below pass. The runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## The rules

The dials are on the CreatureConfig asset under `caves` (`CaveFieldRules`). The animal's own dials (hearing, paces,
warning, lunge) are its practice range ones, unchanged.

**Where it lives** (`CaveField`, plain C#)

- One per network, in the deepest room that is a lair: no camp in it, no skylight over it, and no way in opening into
  it. Between rooms as deep, the network's own seed decides. A network with no such room has none.
- The haunts come from the world's own stream (`cave.creatures.<world>`). One number is drawn for every network
  whatever becomes of it, so each network's haunt stays the same whatever the others hold.
- More of them each ante, by the land's rule (`LandField.AnteShare`): half the lairs are lived in at ante 1, every one
  from ante 3, and a lair lived in once is lived in for the rest of the run.

**Waking** (`CaveCreatures`, on the solar world)

- Woken when the player is within 70 m of its room (`wakeRange`, the cave camps' own range), and only once the
  network's walls are built.
- Never woken where the player could watch it appear, however near or far: rock must stand between their eye and both
  the middle of its room and where it will lie (`CaveField.InView`, `RockBetween`, rock looked for every 0.75 m).
- Never woken while the player is in the ship: nobody aboard can reach it, and a fly-over used to wake one and put it
  away again.
- Laid on the floor as it really is (the room's planned floor keeps a tenth of a metre or so of the walls' lumps).
- Put away beyond 110 m (`sleepRange`) or when the player leaves the world. At most one awake (`liveCap`, the Deck's
  limit). One lying still and after nobody gives its place to a lair at least 20 m nearer the player (`giveWayBy`),
  where neither can be seen: a world can hold two networks, and one woken as the player went by on the surface must not
  keep the other's animal asleep. A killed one stays dead for the run.
- Each one gets its credit: tier 2, like the other creatures with one weak place, claimed once a run per network
  (`TaskIds.CaveCreature`).

**Its range**

- The whole network (`roam` 0, the default). It goes after a sound anywhere in it and goes home along the passages when
  it loses the player.
- A figure over 0 gives it a territory round its lair instead: it goes no further than that toward a sound, and a
  player beyond it counts as kept from it.

**Walking the cave** (`CaveStep`, plain C#)

- It walks the network's own shape, felt for as it goes, so it needs none of the walls' colliders (they are only made
  near the player). It works however far off it is awake.
- A step is refused for:
  - no floor within 2.5 m below (a pit, or the shaft between levels);
  - rock in front of its head both low (0.46 m up) and high (0.9 m up), which is a wall (low only is a bank it climbs);
  - floor steeper than 1.6 (`steepest`), measured over the step and, if that looks too steep, again over the half metre
    ahead, so a bump in the floor is not a wall;
  - going down, a lip deeper than 1.2 m (`DropMost`): it pours itself down a bank it would climb back more carefully.
- It finds its way round the walls along the passages with a route planner of its own (`CaveFooting.OneWalker`): it
  plans again each second, on reaching its step, or when the place it is going to moves 2 m. Its plans share the cave
  soldiers' limit of two a frame between them all, and each is inside the profiler marker `OA.Cave.Plan`.
- A fresh plan that would turn it back while it is still gaining on the step it has is not taken (`CaveStep.KeepsStep`).
  The planner judges a climb by its whole rise, so at the foot of a bank it once turned back, came on again a metre
  later, and walked circles for ever. Kept on, it walks into what stops it, is refused and gives the place up.
- Its body lies along the floor it came over, up and down banks, its lengths spaced along the slope so the skin never
  parts (`StalkerAnimator`'s height trail and `RunFrom`).

**Hearing and the hunt**

- It hears only someone in the cave's air with it. Footsteps on the ground over its roof, or outside a way in, are not
  its to hear. Pain still tells it where the shooter was.
- It hears in the round: someone on the level above is further off than they are along the ground.
- Its tell is unchanged: each time it takes a new place (at most once a second) its gills kick and it clicks.
- It lunges only at a place on its own level that it could walk to in a straight line (`CaveStep.LungeClear`: every
  0.4 m of the line is a step it would take). A lunge never goes through rock, over a pit or off a drop.
- It never lunges at the floor under someone held up over it on their jets (`StalkerSenses.Aloft`). It waits under
  them, and the moment they come down it gapes.
- The player's boots are their eye less its real height over them (`CombatWorld.PlayerEyeHeight`, from the suit's
  stance), so a player lying flat is bitten where they lie.

**What a kill pays** (`LandReach`, as for the land creatures)

- Its kill pays while it could answer the player.
- Kept from them for 4 s, it could not, and a kill from there pays nothing. The note says KILLS PAY ONLY WHEN IT CAN GET
  AT YOU.
- Kept means one of:
  - its steps refused, or a place it will not go on to (beyond a territory, straight over or under it on another level),
    with under half a metre gained in a second;
  - casting about after it gave up a place it could not get to (`StalkerBrain.GaveUp`);
  - the player somewhere it cannot follow at all, however near and whatever it is doing: out of the cave, over no floor
    it could reach, or more than 1.2 m above the floor under them (`CaveStep.OffFloor`, looked at four times a second).
- Being within a few metres of the player counts as answering them only if nothing has stopped it in the last second:
  at a shaft's mouth the hole can be between them.
- A second of walking away along the passages to get round a wall neither counts nor clears.

**The camps** (pass 10's rules)

- It is blind, so it never picks a soldier out itself.
- A soldier who hurts it (a stray round meant for the player, or a squad answering its bite) is the one it goes after,
  by ear: a soldier sounds like noise 1.5 to it (a walk is 1, a shot 2.2), so it rushes them from 30 m.
- Its bite lands on whoever stands in its jaws, soldiers too, by pass 10's bite (80 to the piece it lands on, which it
  takes off; 35% to the pieces within 0.6 m).
- Soldiers' bullets stop at it: its hitboxes are on `Layers.Creature` now, in the caves and in the practice range
  alike. A squad turns its guns on it once it is after them or its bite landed on one of them.
- Its warning at a soldier is heard. It goes on the visor only once its jaws could reach the player where they stand
  (`WarningAim.BiteReaches`).
- Leaving the soldiers for the player, it forgets where the soldier was (`StalkerBrain.Calm`), unless the player hurt it
  in the last 0.9 s, which is what turned it.
- While it is after a soldier, its pay judgement is kept and a player high above it is out of its reach
  (`LandReach.Busy`).

**A fight for the whole game**

- While it listens, stalks, rushes, warns, lunges, recovers or reels after the player, it is a fight (the readout, the
  tips, the restless camps) and the music hears it as being hunted (`CaveCreatures.AnyAware`).
- A fight with the camps within 46 m of the player counts too (`FightNear`).

## Found while testing

The chase tests walk the stalker along real networks exactly as the game moves it. They found four faults, three of
them in the networks themselves, which the camps' soldiers and the player walk too.

1. **Every way in left its room by a ledge.** On three seeds, 23 of 30 ways in rose more than 0.9 m within half a metre,
   6 to 11 m from the room, up to 2.65 m; one rose 3.3 m in 2 m. Nothing that walks could leave the cave that way, and
   nothing could come in. Two causes, both fixed in `CaveNetwork`:
   - the way in climbed straight from the room's middle and met the room's wall two or three metres up. It now stays
     level under the room's dome (`KeepLevelInRooms`, as the passages between rooms already did) and makes its whole
     climb from there;
   - the round end of each stretch of a passage kept a level floor under the next stretch's climb, a lip up to 1.6 m
     at the foot of every ramp. A round end's floor is now never below the passage's own planned floor that far along
     (`PlannedFloor`; each piece knows its passage's walked distances and floor heights).
   Now no half metre of any way in rises more than 0.31 m (17 ways in on Earth, the Moon, Mars and Ganymede, seed
   4242). Of all 308 passages on six seeds, 9 still have a half metre rising or falling more than 0.45 m, at most
   0.85 m, where two passages meet: under the stalker's 1.6 and its 1.2 m lip. Soldiers, the player and the stalker can
   now walk out of every way in.
2. **A fifth of the ways in ran over or under another passage** with less than a step of rock between, opening one
   into the other (36 of 181 on 40 seeds). They are now kept off the other passages and rooms as those are kept off each
   other (`Clashes`): none of 37 on eight seeds is nearer another passage than 1.5 m. This changes the caves of old
   seeds: on 40 seeds, 37 of 173 networks got a different way in (and so different later draws for the skylight, the
   camps and the stone spikes) and 6 moved to another site. Nothing in the game keeps a cave from one build to the next.
3. **A walker circled at the foot of a bank.** Fixed by `CaveStep.KeepsStep` (above).
4. **At a shaft's mouth** (found while checking the Unity review's second finding):
   - where the passages lead round, it came up to someone standing on the thin lip round the mouth and stood a metre off
     for ever. A lunge was judged straight by the planner's test, which asks a person's headroom and solid rock under
     the floor, and the shaft is under that lip. It now asks its own (`CaveStep.LungeClear`);
   - where the hole was between them, every search it made after giving up started the pay's count again, and so did
     being within a few metres of the player. A kill from across the hole paid. Now it does not (above).
   Of six shafts' mouths on six seeds, it bites at three and is kept at the other three, where a kill pays nothing.

The planner's `Air` sums cost the same with the new floor rule (5.86 to 5.91 µs a call near the passages in the rules
project's build on a cloud machine, against 5.64 to 6.16 µs without it).

## How it is built

- **`Creatures/CaveRules.cs`** (plain C#): `CaveKind`, `CaveFieldRules` (dials), `CaveStep` (`Try`, `InCave`,
  `OffFloor`, `LungeClear`, `KeepsStep`) and `CaveStepResult`, `CaveHaunt`, `CaveField` (`Lair`, `PickRoom`,
  `RockBetween`, `InView`, `ShareAt`, `Inhabited`, `Build`).
- **`Creatures/CaveCreatures.cs`** (Unity side): finds a world's haunts once its ground is built, wakes, gives way,
  puts away, remembers the dead, gives credit; `AnyAware` and `FightNear`. Built by `SolarSystemWorld` after
  `LandCreatures`.
- **`Creatures/StalkerBrain.cs`**: `IStalkerGround` (places held where the world keeps them, the way along the
  passages, whether a lunge goes straight); `Roam`, `HeldBack`, `GaveUp`, `Calm`; `StalkerSenses.Aloft`;
  `StalkerOrders.Snap` and `JawsAhead`. With no ground (the practice range) every rule is as it was.
- **`Creatures/Stalker.cs`**:
  - `ICampFoe` and a `CampSide`; `Footing`, `Steepest`, `SoldierNoise`, `Roam`.
  - `MoveInCave` through `CaveStep`; the nested `CaveGround` for the brain.
  - `Watch` (the pay judgement); `JawsReach` and `Snap` (its bite on soldiers); hearing only in the cave's air.
  - Its home and north kept in its parent's space, so they turn with the world.
- **`Creatures/StalkerAnimator.cs`**: the height trail and `RunFrom`.
- **`Creatures/LandRules.cs`**: `LandField.AnteShare`, shared with the caves; `LandReach.Step`'s `cannotFollow` and
  `nearAnswers` (the land creatures never use either).
- **`Enemies/CaveFooting.cs`**: `OneWalker` and `TowardAlone`; the `OA.Cave.Plan` marker.
- **`Planets/CaveNetwork.cs`**: the ways in (above); `PlannedFloor`; the nearest waypoint and the next step found
  without making anything, with the same answers; walk fields let go one at a time, 32 kept.
- **`AI/CombatWorld.cs`** and **`Ship/Astronaut.cs`**: `PlayerEyeHeight`.
- **`Creatures/CampFight.cs`**: a `CampSide.Think` that keeps "out on a world" apart from "notices soldiers".
- **`Tasks/TaskRules.cs`**: `TaskIds.CaveCreature`.
- **`Audio/GameAudioHooks.cs`**: the music hears the caves' creatures.
- **Playtest log**: a cave stalker is met, watched and counted like the land creatures (`PlaytestRecorder.FootingOf`),
  and seen only once no rock is between (`CaveField.RockBetween`).

## Checked

- `dotnet test tools/rules-tests`: see the scorecard's pass 11 row for the last full run.
- `CaveCreatureTests`, on the real networks (three seeds for each of the four worlds with networks, six for the chases):
  - every lair is the deepest dark room of its own; one haunt per network, from the world's own stream;
  - the share lived in rises each ante, and a lair once lived in stays lived in;
  - someone in its room sees it appear and someone on the ground over its roof does not;
  - every claim is its own;
  - its step keeps to the floor (30 rooms walked across), stops at the walls (28 of the 30 walks ended at a wall) and
    never goes down a shaft (3 shafts not taken);
  - heard from the next room, it finds its way there and back the other way, up and down the banks between levels, and
    bites: 130 of 130 chases, with no step refused;
  - from its lair it reaches someone in every other room of its network and bites (85 of 85), then goes home (85 of 85);
  - given a territory of 28 m, it is never led on toward a shooter beyond it (the passages wind at most 10.2 m past it,
    38.2 m from its lair in a straight line) and is held back (16 networks);
  - someone just inside a way in, from 30 to 101 m up it, is reached and bitten (17 of 17);
  - someone just outside a way in: it comes within 1.5 to 2.2 m of the mouth, never steps out, is kept for 24 s and a
    kill from there pays nothing (16 of 16);
  - someone at a shaft's mouth: bitten where the passages lead round (3), kept where the hole is between, with no pay
    (3);
  - someone held up over it on their jets is never lunged at and a kill from there never pays, until they come down:
    then it bites within 1.3 s (12 of 12);
  - someone lying flat or crouched is bitten where they lie, and the game asks the stance's eye height;
  - a lone walker keeps its step while it gains on it, in the game's footing and in the test's;
  - its body's skin stays whole up a bank: the widest gap at a joint is 1.2 cm at a slope of 0.6, 3.0 cm at 1.3 and 3.6
    cm at 1.6 (the review worked out 5.6, 15.6 and 30 cm before);
  - leaving a soldier it forgets where the soldier was, unless the player hurt it just now;
  - its jaws say where they will shut, through the warning and the lunge, and snap once;
  - in the practice range it keeps its places on the flat and its body lies as it always did.
- `CaveNetworkTests`: every way in leaves its room at its floor and climbs with no ledge; every way in keeps off the
  other passages; the next step and the nearest waypoint are the ones the old search chose (960 plans and 687 nearest
  waypoints, all the same); every room can still be walked to from the way in, and someone following the next step
  still walks from the way in to every camp.
- Runtime compile check (`/home/claude/cc`): clean apart from the two known `PlayerBurstFx` `excludeLayers` lines.

## Reviews

Three specialist reviews read the pass's code (game-designer, unity-reviewer, deck-performance). What each found and
what became of it:

**Game designer**

1. *The 28 m circle round the lair was the wrong leash for a cave.* Most of a network's rooms lay beyond it, the line
   was one nobody could see, and a player just past it was never bitten yet was paid. **Applied:** the whole network is
   its range by default (`roam` 0), and a territory is a dial. Tested from its lair to every room (85 of 85).
2. *The pay must not reset where it cannot follow* (just outside a way in). **Applied** (`LandReach.Step`'s
   `cannotFollow`, `CaveStep.OffFloor`), and later extended to a shaft's mouth (below).
3. *It ignores the loudest thing in the cave, a firing squad,* so a player cannot plan to lure it into a camp.
   **Deferred** as pass 10's open item, "a creature hearing a soldier". Today the camps' fight starts only when a
   soldier hurts it or stands in its jaws.
4. *Hovering over it on jets* made it lunge at empty floor every 2.3 s, and the kill paid. **Applied:** no gape at the
   floor under someone held up, and held up counts as kept.
5. *The numbers.* The 70 m wake, the 110 m sleep, one awake, the 1.6 slope, half the lairs at ante 1 and tier 2 were
   judged right and kept. **Applied:** the view check runs at every wake distance (`wakeNoNearer` 22 m is gone), and a
   still, unaware stalker gives way to a nearer lair (`giveWayBy` 20 m).

**Unity reviewer**

1. *A player lying prone was never bitten* (the boots were put 1.6 m under the eye, 1.22 m under the floor for a prone
   eye). **Applied:** `CombatWorld.PlayerEyeHeight`, set from the suit's stance. Tested.
2. *The pay's count could never finish at a shaft or a way in:* every search reset it. **Applied** in two steps: the way
   in through `cannotFollow`; then, once a test walked it to six shafts' mouths and found the reviewer's mechanism
   there, a search after giving up counts as kept (`StalkerBrain.GaveUp`), and nearness is no answer within a second of
   being stopped (`LandReach.Step`'s `nearAnswers`). Tested both ways.
3. *The skin parted on steep banks* (up to 30 cm at a slope of 1.6). **Applied:** `StalkerAnimator.RunFrom`. Tested.
4. *It was laid on the planned floor, not the real one.* **Applied** (`CaveNetwork.FeetAt` when it is laid).
5. *No line in the performance budget.* **Applied** (the "Cave creatures" section), with the profiler marker
   `OA.Cave.Plan`.
6. *A class comment said the practice range was unchanged*, though soldiers' bullets now stop at it there and its bite
   lands on the arena's soldiers. **Applied.**

**Deck performance** (from a bench of the rules off the engine; the Deck guessed at 2.5 to 4 times slower)

1. *Route plans make the frame spikes* (191 `Air` sums a plan on average, 729 at most, guessed up to 4 ms on the Deck).
   **Applied:** the start and the look-ahead are tried in order and stop at the first answer, with the same answers
   (tested on 960 plans). The reviewer's bench of the same change: 116 on average, 386 at most.
2. *It planned again because it moved, not because its route changed* (60% of its plans in a rush). **Applied:**
   `CaveFooting.OneWalker`.
3. *Its ordinary frames* (8 to 16 `Air` sums while moving, guessed 40 to 100 µs). Fine at one awake. **Kept,** with the
   reviewer's two savings noted in the budget for if `liveCap` ever rises.
4. *Garbage on plan frames* (1.5 KB a plan). **Applied:** the nearest waypoint and the next step make nothing; walk
   fields are let go one at a time. Only a goal not planned toward before still makes its field.
5. *A wake builds about 36 objects in one frame, and a fly-over woke one.* **Applied:** none is woken while the player is
   aboard. The one-frame build is kept, as for the land creatures; if a wake measures over 3 ms, build it over frames.
6. *`InView`, the playtest log's sight line, `WorldOf` and the height trail* were judged fine.
7. *Its pictures (about 12 MB) are read at every run's start.* **Declined:** read then, the first wake in a cave never
   stalls on them; the practice range already holds them, so the session's model picture total does not grow.

The fixes to the networks' ways in and the shaft's mouth came after the reviews and were not sent for a second
review. They were measured and tested instead (above).

## Playtest protocol

On the Deck, in a development build (the playtest log records cave stalkers like the land creatures: met, noticed,
warnings and dodges, hurts, kills and whether they paid). No new counts are needed.

1. **Meet it.** Start a run, reach ante 3 (every lair lived in) or pick a seed whose log shows one woken at ante 1, and
   go into a network on the Moon or Mars. Count from the log: time from entering the cave to meeting it, and whether it
   was ever seen appearing (it must not be).
2. **Lose it.** Once it hunts you, try to get away without shooting. Ask afterwards: "What did the click mean?" and "How
   did you get away?" Acceptance: at least 2 of 3 players say it means it heard them, and keep still at least once.
3. **Fight it.** Kill it. Count the warnings, dodges and hurts ("Caught by something that heard you."). Acceptance: no
   player says it bit them through a wall or from below a ledge.
4. **The pay.** Shoot it from somewhere it cannot follow (outside a way in, across a shaft's mouth, up on your jets).
   Acceptance: the kill pays nothing, the note shows, and the player can say why.
5. **The camps.** Lead it into a camp. Count from the log: fights with the camps and assists. Ask: "Did you mean that
   to happen?"
6. **Cost.** In the Profiler, with it awake and hunting: `Stalker.Update` typical and worst, and GC Alloc;
   `OA.Cave.Plan` at most (drop the planner savings if it stays under 1 ms); `CaveCreatures.Update` on the frame one
   wakes (under 3 ms).

## Still unverified

Nothing here has run in Unity or on a Deck. The numbers are first guesses: the 70 and 110 m, the 20 m to give way, the
1.6 slope and 1.2 m lip, a soldier's 1.5, the half share at ante 1.

Not built:

- the Cave hunter in the caves (dropping from a roof, the brief's place for it) and the Ambusher on soft ground;
- the stalker hearing soldiers who fire (design finding 3);
- the Blind stalker in caves without a network (the old single caves);
- a look down a skylight counted as seeing it, in the playtest log;
- a straight-over-it place (someone on the level above within 1.5 m along the ground) is given up within a third of a
  second rather than gone round to; it counts as kept, which matches what the player sees.
