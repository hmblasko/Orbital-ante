# The Ambusher and the camps (Ralph loop pass 15, 3 Dec 2026)

Pass 10 set the four land creatures and the camps on each other, and passes 11 to 13 brought in the two cave creatures,
the Blind stalker by ear. The Ambusher (the bobbit worm), which pass 14 put in the sand of Mars, Titan, Saturn and
Earth, was the one creature on the worlds left out: soldiers' bullets passed through it, its strike was only for the
player, and a squad could walk across its sand untouched while the player could not. Pass 14's design review (finding 4)
asked for it, and so did the scorecard (gap 13, the last piece of line 4 that could be built in the cloud).

This pass gives it pass 10's rules, read by feel:

- **it feels the camps' soldiers as it feels the player**: their steps through the ground (a soldier walking is as loud
  to it as the player walking) and their shots (as loud as the player's), measured to their feet; a soldier standing
  still is silent, as the player standing still is, unless right at its hole; a soldier off their feet for good (crawling
  with a leg gone) is left alone;
- **whom it is after** is pass 10's choice with "sees" read as "feels": the nearest steps win, it never changes its mind
  while it rears, strikes or holds, and the player right at its hole beats every grudge;
- **its jaws and its hold land on soldiers**: a soldier it takes is held by the piece its jaws closed on (low along the
  ground, a shin or a foot), dragged to its hole and chewed, and loses that leg below the knee on the third beat, unless
  the squad's fire makes it let go first;
- **after a hold, or after eight goes at soldiers that took nobody, it gives the camps up for 20 s** and lies in wait
  for the player alone: walking into its sand costs a squad one man at most, and no fight with it drags on;
- **soldiers' bullets stop at it**, they turn their guns on it as the sand breaks over its head, and squads turn on it by
  pass 10's rules; a kill a soldier makes pays the player an assist as for the other creatures;
- **its warning at a soldier** is heard and shown on the visor only once its jaws could reach the player;
- **it feels only soldiers standing where it could come up and strike them**, so a squad on the rock beside its sand
  never draws it into a fight it can only lose;
- the restless squads sent to look for the player, who walk into its sand unaware, are taken;
- and, with both places among the land creatures taken, **a worm lying in wait far off gives its place** to a haunt
  nearer the player, out of their sight, as a cave's animal does.

The three rules that keep its fights with the camps short and only sometimes costly (the rest, leaving a downed soldier
alone, and being seen as the sand breaks) were chosen with a model of the game's own soldiers fighting its real brain on
the real sand, as the design review asked: in it a lone soldier who fights it is taken on its first ambush about half
the time, a squad of three loses a man in about a third of its fights, and no fight goes past 45 s. So the dunes are
dangerous to everyone who walks on them, and a player who knows where a worm lies can lead a squad across its sand.
**A model, never a playtest: nothing here has been run in Unity.**

## What changed

| | |
|---|---|
| Problem | Pass 14's design review, finding 4: the worm took no part in the camps' fight. Soldiers' bullets passed through it (its hitboxes on `Layers.Hitbox`), its strike and hold were the player's alone, and nothing told it a soldier was there. A squad crossing its sand, or a restless squad sent to look for the player, was safe where the player was not, a hidden rule (constitution 3). And with both land-creature places taken, a worm lying in wait far off kept one while the player walked toward an empty haunt. |
| Hypothesis | If it feels soldiers by the very rules it feels the player by (steps and shots, the same ranges, the nearest wins), the player can predict it and use it: walk a squad into its sand, or fire near it to draw it, and it takes them as it would take the player. If it goes only for soldiers it could come up and strike, it is never seen trying for ever at a squad on the rock. If it costs a squad a man only some of the time and then leaves the camps alone for a while, a squad's fight with it is a short event the player can use, never a massacre that empties a camp or a duel that drags on. |
| Principle | **Learnable challenge (3):** one rule for everyone who walks on its sand. **Agency and meaningful trade-offs (2):** a known danger the player can turn on the camps. **Legible risk and reward (5):** an assist when it is killed by soldiers after the player hurt it. **Varied intensity (8):** a short fight between a squad and a worm, near the player but not at them. |
| Smallest test | `AmbusherAndTheCampsTests.cs` (10 tests, on the worm's real brain and the real sand of Mars, Titan, Saturn and Earth), `AmbusherAndASquadTests.cs` (3: the game's soldiers, alone and in a squad of three, 256 fights each), four in `CampFightRulesTests`, one in `CampFightWiringTests` (it reads the game's code where the engine is needed), one in `LandRulesTests`, one in `PlaytestLogTests`, and changes to the pass 10, 12 and 14 wiring tests. |
| Acceptance (offline, met) | The design review's, in the squad model: a lone soldier who fights it taken on its first ambush a third to two thirds of the time (121 of 256), a squad of three losing a man in a quarter to two thirds of its fights (93 of 256), no fight over 45 s (the longest 40.9 s). All of the tests below pass, with the rest of the rule tests, and the runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## The rules

The camps' dials are on the CreatureConfig asset under `camps` (`CampFightRules`: `jaws`, `chew`, `campRestSeconds`,
`campGoes`), the worm's under `ambusher`, and giving way under `land` (`giveWayBy`).

1. **By feel.** Its camp side has a `CampEar` with `Feet` set: a soldier walking is `SoldierNoise` (the suit's
   `walkHeard`, 1), a shot `ShotNoise` (`shotHeard`, 2) for `LoudFor` (`shotLoudFor`, 1.5 s), the same figures the suit
   hands it for the player; its range is its brain's `huntRange` (26 m) cut by the feelers it has lost, so a walking
   soldier is followed from 26 m and a shot from 52 m, exactly as the player is. How a soldier moves is their `Gait`
   (`MannequinCombat.Gait`): `Still` (standing, knocked down or held), `Walking`, or `Down` (off their feet for good:
   crawling or wriggling with a leg gone, or a head alone). A soldier standing still and not firing is silent except
   within `closeRange` (1.6 m), as the player is; a soldier who is `Down` is left alone, shots and all
   (`CampEar.LeavesAlone`): one who lost a shin in its jaws is done with, never fought to the end. Soldiers are measured
   to their feet (`CampSide.ByFeet`), as its brain measures the player. By ear (the Blind stalker) nothing changed:
   walking and crawling are nothing to it, and a soldier who has not fired lately is passed over with no sum.
2. **Whom it is after** (pass 10's `Quarry`, "sees" read as "feels"): whoever hurt it last while it feels them; else, on
   a world, the nearest soldier it feels who is 3 m nearer than a player it follows; else the player. It never changes
   while it rears, strikes or holds, and the player within its close range beats every hold and grudge. While it is
   after a soldier its senses are theirs: where their feet are, how they move, as loud as their steps or shot while it
   feels them and silent while it only remembers them (for 3 s, its brain's own memory); it tunnels to them, comes up
   where they are going and rears at them. A turn to a soldier within 5 s of following the player is a lure: it shows
   the stalker's lure line, "IT GOES FOR THE NEAREST SOUND · THEIRS TOO", under the same limits (twice ever, 40 s from
   any line, tips on, the player within 40 m), because steps through the ground are sounds to it, and the playtest log
   counts it.
3. **Only where it could come up and strike.** On a world it feels a soldier only if they stand where it could come up
   and strike them: the player's own test (`BurrowGround.CannotCome`: its sand within its rear range, 4.3 m, of their
   feet, within where it roams plus that, and not up on something over 1 m), a soldier taken as standing and never on
   jets (`Ambusher.CanComeTo`, handed to its camp side as `HeardIn`, as the stalker's cave air is). A shot that hurts it
   is judged the same way at once, so a soldier it could never reach never turns it by a grudge either, and their squad
   never turns on it (pass 10: soldiers turn on a creature that is after them or struck one of them). The cheap test
   (beyond where it roams) comes first; a place off its sand, once judged, holds for anyone within 1 m of it for as
   long as the worm lives (its sand and its hole never change; 16 places, the oldest giving way); and the worms share 66
   looks at the sand a frame (two places off the sand), so a soldier the frame has no looks left for is not felt until
   its next look, a quarter of a second on, and an answer cut short is never kept.
4. **Its jaws** (`CampFightRules.jaws`): 20 to the piece they close on (low along the ground: a shin, 50, or a foot, 30)
   and 30% to every other piece within 0.45 m (the other leg); no cut, it seizes; knocked down 0.8 s. Anyone else in its
   jaws is bitten and knocked off their feet; the player in its jaws while it strikes at a soldier is bitten by its own
   reach (`BiteHits`). Never through a wall (pass 10's line).
5. **Its hold** on a soldier: held by the piece its jaws closed on, kept knocked down (they cannot walk or shoot) and
   dragged toward its hole by its pull (`MannequinCombat.HeldByCreature`, `MannequinLocomotion.Drag`); every beat (0.5 s)
   the piece it holds takes 10 (`chew`) and nothing else does, so a shin comes off on the third beat (20 + 30 = 50),
   1.5 s into the hold, and it lets go. The squad's fire makes it let go first at 40 (`letGoDamage`, six of a rifle's
   rounds at a fifth of their damage), and its hold ends at 3 s, when the soldier is gone, and when it is put away or
   dies. It frees them at once (`LetGoByCreature`); a hold not said again lapses only after Unity's longest frame
   (`HeldFor`). A soldier put away or destroyed while held is let go, never taken for the player (the hold and the one
   it is after are compared with `ReferenceEquals`, because a destroyed soldier equals null in Unity). Being held never
   gives the player away.
6. **It gives the camps up for a while** (`CampRest`): after its hold on a soldier ends, however it ends, and after eight
   goes at soldiers that took nobody (`campGoes`; a go is each time it goes back under at one: a miss, a duck, a wait or
   a warning that came to nothing), it feels no soldier for 20 s (`campRestSeconds`, `CampSide.RestUntil`) and lies in
   wait for the player alone. A go while it rests is not counted and never makes the rest longer; a hold starts the count
   again. The player is never rested from: anything the player does to it is felt as ever.
7. **Soldiers' bullets stop at it.** Its hitboxes are on `Layers.Creature` (15), which soldiers' rounds see; it is an
   `ICampFoe`; it calls `CampFight.Died` before it bursts; a soldier's round does a fifth of the gun's torso damage and
   is never the player's (no marker, ding, pay, gun ladder or Focus). Squads turn on it by pass 10's rules (it is after
   them or struck one of them): stand and shoot, step back once inside 4.5 m. Wholly under the ground it shows them
   nothing to aim at. Rising, they turn their guns on it as the sand breaks over its head (the top of its head at the
   ground, `AmbusherLayout.SandBreaks`; aimed 0.1 m over the ground), though nothing reaches it until its head is out;
   once out, they aim at the middle of what shows of it (every length above the ground, the line its hits are refused
   by). Only the player's hits count toward its pay judgement.
8. **Its warning at a soldier** plays its sounds, and goes on the visor, the fight hold, the music and the playtest log,
   only once its jaws could reach the player where they stand (`WarningAim`, by `JawsAhead`, its brain's own reach).
9. **Assists**, as for every creature in the camps' fight: a worm a soldier kills pays the player if they hit it within
   10 s with a hit that did more than knock on its head, and it could answer them there.
10. **Giving way** (`LandField.GivesWay`, `Ambusher.Idle`): with both places among the land creatures taken, a worm lying
    in wait after nobody (waiting at its hole, feeling nobody, after no soldier, holding nobody, never hurt since it
    woke), 20 m further from the player than the nearest haunt there is to wake (`giveWayBy`), and out of their sight,
    is put away and that haunt woken. Out of sight is the live camera's corner of the view plus 5 degrees, never under 75
    (`LandField.OutOfSightFor`): the corner is 57.7 degrees off on the Deck's screen, 59.7 on a 16:9 one and 72 on a
    32:9 one (74.9 with the rover's widening), and a haunt is never woken nearer than 70 m, so none is seen to go, as
    none is seen to appear. A worm once hurt keeps its place, so one whose jaws were shot off never goes and comes back
    whole. The others (the Strider, Sprinter, Roller and Screamer) keep their places as before.
11. **The playtest log** counts its turns to a soldier by feel (`TurnsByFeel`), its lures, the soldiers it took in its
    jaws (`SoldiersHeld`, and of them those a restless camp had sent to look for the player, `HeldOnTheirWay`), how each
    hold ended (`HoldEnds`: the piece came off, it was hurt into letting go, its time, they or it were gone) and the times
    it gave the camps up (`RestsAfterHold`, `RestsAfterGoes`).

## How it is built

- `Creatures/CampFightRules.cs`: `Gait`; `CampEar.Feet`, `Close`, `Loudness(since, gait)`, `InEarshot(distance, since,
  gait)`, `Noticeable`, `LeavesAlone`, `Reach`; `CampRest`; `CampFightRules.jaws`, `chew`, `campRestSeconds`,
  `campGoes`.
- `Creatures/CampFight.cs`: `CampSide.ByFeet`, `Mark` (feet or chest), the look by feel (`Listen` with each soldier's
  gait, `StillNoticed` between looks, inside `OA.Sand.Feel`), `HeardIn` asked of anyone felt, `RestUntil` (no look and
  no hurter while it rests; `LooksNow` says so); `CampFight.StrikeAt` with someone to leave out, `StrikePerson` that
  says which piece it landed on, `Chew`.
- `Creatures/Ambusher.cs`: `ICampFoe`, hitboxes on layer 15, `AimPoint` (the sand breaking, then what shows), its camp
  side and ear, its senses swapped to the soldier it is after, `Land`, `Hold`, `EndHold`, `Rested`, `JawsReach`,
  `CanComeTo` (its places, the frame's shared looks, `OA.Sand.Reach`), `Idle`; the player's reach test and a soldier's
  share one set of sums, and its own reach look runs on its quarter-second clock, never on the camp look's frame.
  `AmbusherBrain`: `LetGo`, `LetGoBy` (`AmbusherLetGo`), `JawsAhead`, `LoseAfter`, `Calm`. `AmbusherLayout.SandBreaks`.
  `BurrowRules.cs`: `BurrowReach.Busy`, `BurrowGround`'s looks with a limit and a sure answer.
- `AI/MannequinCombat.Beasts.cs`: `Gait`, `Walking`, `HeldByCreature`, `HeldFor`, `LetGoByCreature`;
  `Dismemberment/MannequinLocomotion.cs`: `Drag`, `StopDrag`.
- `Creatures/LandCreatures.cs`: the worm's noises from the suit's `StanceRules`; `PutAway`, `AnyIdle`, `GiveWay`.
  `Creatures/LandRules.cs`: `LandFieldRules.giveWayBy`, `LandField.OutOfSight`, `SightMargin`, `CornerAngle`,
  `OutOfSightFor`, `GivesWay`.
- `Playtest/`: `TurnsByFeel`, `SoldiersHeld`, `HeldOnTheirWay`, `HoldEnds` (`HoldEnd`), `RestsAfterHold`,
  `RestsAfterGoes`, the hooks `SoldierHeld`, `HoldOnSoldierEnded` and `CampRest`, and the report's lines.

## Checked

`dotnet test tools/rules-tests`: 3,418 tests; one failed on the first full run (pass 12's wiring test pinned the camp
side's `LooksNow` line, which now also waits out a rest), was brought up to date and passed on its re-run, so 3,417 pass,
0 fail, 1 skipped (the cabin bake check). The runtime compile check is clean apart from the two known `excludeLayers`
errors. The tests that matter here:

- **By feel** (`CampFightRulesTests`): to its feel a soldier walking is the player walking (followed from 26 m, less
  for feelers lost), a shot is the player's shot (52 m for 1.5 s), one standing still is felt only within 1.6 m of its
  hole, and one off their feet for good is never felt, at any distance, shots and all; by ear (the stalker) nothing
  changed.
- **Its jaws and its hold** (`CampFightRulesTests`, `AmbusherAndTheCampsTests`): a soldier is held by the shin, the bite
  takes nothing off and never disarms, the chew takes the shin and foot off as one chain on the third beat and leaves
  them alive, armed and crawling; freed after two beats they walk away on both legs. Its brain lets go when told and
  says why each hold ended.
- **On the real sand, with its real brain** (`AmbusherAndTheCampsTests`): soldiers walking into its sand are felt as
  far as the player walking, tunnelled to and held until the shin comes off (128 of 128, on four worlds, from eight
  sides and two offsets); one standing still is never felt until they fire; the nearest steps win (a squad walking in
  lures it off a player keeping still, but not off one walking nearer); a soldier firing from where it could never come
  up is never gone after, and one just off its sand is struck from its edge (8 of 8); soldiers who step back and shoot
  with every round hitting keep out of its reach (0 of 64 taken, 62 kill it, 2 step off its sand and are let go); its
  pay keeps what was judged while it fights a soldier; the sand's sums are one look on its sand and at most 33 off it,
  and a limit stops them short and unsure.
- **The rest** (`CampFightRulesTests`): 20 s after a hold, and after the eighth go that took nobody; a go while it rests
  is not counted and never makes the rest longer; a hold starts the count again.
- **The squad model** (`AmbusherAndASquadTests`): below.
- **Giving way** (`LandRulesTests`, `AmbusherAndTheCampsTests`): only 20 m further than the haunt, only out of sight
  (the corner of the view measured on the Deck, 16:9 and 32:9 screens, with the rover's widening), only while it lies
  in wait after nobody and was never hurt since it woke.
- **The wiring**, read from the game's code (`CampFightWiringTests`, `AmbusherInTheSandTests`, `CaveHunterTests`): its
  layer, `ICampFoe`, `Died` before it bursts, the look by feel, the hold and its lapse, the frame's shared looks, the rest,
  the sand break, the gait, the give-way, the playtest hooks.
- **The playtest log** (`PlaytestLogTests`): a turn by feel, a soldier held on their way, holds ended by a piece off and
  by fire, and rests after a hold and after goes are counted and written as counts, never percentages.

## Reviews

The three specialist reviews (unity-reviewer, game-designer, deck-performance) read the pass before the squad model was
built; the model and its three rules were then held by their own tests.

**Unity review.** Four findings, low to medium; all applied, each held by a test that reads the code or runs the rule.

1. A held soldier who was destroyed (a camp is put away 230 m from its anchor, and a soldier who followed the player can
   be held far from it) turned the hold onto the player: dragged and bitten every half second for up to 3 s with no
   strike and no warning, because a destroyed soldier equals null in Unity. **Applied:** `ReferenceEquals` for the hold
   and the one it is after; such a soldier is let go and the hold closed in the log.
2. Feeling the camps asked the sand's sums for every soldier felt (a guess of about 200 sand looks a frame for six
   soldiers by dune country). **Applied** with the Deck review's fixes (below).
3. A frame over 0.15 s let a held soldier think unheld for a frame, fire, and be knocked down again with a stumble.
   **Applied:** the hold and the drag lapse only after Unity's longest frame and a twentieth of a second more, and the
   worm lets go at once when its hold ends.
4. Whether soldiers saw a worm lying in wait hung on rounding (its head waits at 0.10 m and the line was 0.1).
   **Applied:** the line is the ground, the line its hits are refused by.

**Design review.** The rule is right: soldiers felt by the player's own figures, the nearest steps win, a held soldier
loses a shin, a kill from the rock pays nothing (3, 5, 8). Six findings; all applied, the first in its own way.

1. The first model's soldier was stronger than the game's in four ways (every round hit, no reaction beat, firing while
   stepping back, a round every 0.35 s), so it said nothing about a real squad. The reviewer asked for the game's
   soldier, alone and in a squad of three, with acceptance: a lone soldier taken on a first ambush a third to two thirds
   of the time, a squad losing a man in a quarter to two thirds of its fights, no fight over 45 s. **Done**
   (`AmbusherAndASquadTests`). It came out on the other side from the reviewer's guess: the worm was too strong for the
   camps (four lone soldiers in five taken on its first ambush, a squad losing a man in nearly nine fights in ten, lone
   fights past a minute). The reviewer's fixes were for a worm too weak (`ambushOff` 3.2 to 2.6 m) and for chained
   ducks; `ambushOff` would also change the player's fight, so it is **kept**. Three rules of its camp side, the
   player's fight unchanged, brought it inside the range: soldiers see it as the sand breaks over its head; it leaves a
   soldier off their feet for good alone; and it gives the camps up for 20 s after a hold, or after eight goes that took
   nobody. Two to four goes made it harmless to them (with a squad, killed once in 256 fights; the longest fight 26.1 s);
   ten let a lone fight past 45 s.
2. The rounding (Unity review 4). **Applied.**
3. A crawling soldier was felt as walking: from 26 m, where a crawling (prone) player is felt from 2.6 m. **Applied, then
   replaced:** first felt at the prone figure; the squad model then showed a downed soldier's shots still drew it back to
   them, so a soldier off their feet for good is now left alone, shots and all.
4. A turn by feel to a soldier was a hidden rule without the lure line. **Applied:** the lure line is shown for it, words
   kept (steps through the ground are sounds to it).
5. Giving its place: 20 m kept; 75 degrees is right for the Deck and 16:9 but not safe on 32:9; and 8 s unhurt was too
   short (a worm with its jaws shot off could be put away from 90 m and come back whole). **Applied, all three:** the
   live camera's corner plus 5 degrees, never under 75; never once hurt since it woke.
6. The chew's comment said eight rifle rounds make it let go; at 6.8 a round it is six. **Applied.**

**Deck review.** No garbage a frame; nothing measured (times guessed from pass 14's off-engine sand figures).

1. Feeling a squad moving off its sand could cost 1 to 2 ms a look (about 3 at worst), because every soldier felt asked
   the sand's reach sums (up to 33 looks) and the eight-place, 3 s memory missed for anyone moving. **Applied:** (a) the
   cheap test before the memory, and only answers that took the rings kept; (b) a place's answer kept as long as the
   worm lives (its sand and hole never change), 16 places; (c) 66 sand looks a frame between every worm (two places off
   the sand), a soldier with none left waiting for its next look, an answer cut short never kept. (d) A grid of reach
   baked round each hole: **not built** (the last resort, if `OA.Sand.Reach` reads high on the Deck).
2. Its own reach look (the player's 33 looks) could fall on the camp look's frame and ran on every frame of a strike.
   **Applied:** only on its quarter-second clock and never on the camp look's frame (the line to the player still every
   frame of a strike).
3. Its feel was timed inside the stalker's marker. **Applied:** `OA.Sand.Feel` and `OA.Sand.Reach`.
4. A hold's sync and drag ray each frame (0.03 to 0.12 ms for up to 3 s), and giving way's put-away and wake in one think
   (2.5 to 4.5 ms). **Kept:** bounded (one held soldier a worm, one give-way a think); rows in the budget.

## What the model says about the camps' fight with it

`AmbusherAndASquadTests` runs the worm's real brain, animator and body on the real sand of Mars, Titan, Saturn and Earth
(eight burrows, eight ways in each, four rounds: 256 fights) against the camps' soldiers as the game runs them: each
thinks five to eight times a second, turns its gun on the worm only once it can see it and it is after one of them or
struck one of them, gives itself a reaction beat on a new foe, steps back once within 4.5 m and then stands at least
2.5 s, turns at its own rate, brings its gun round (55 degrees either side, steady within 9), and fires the rifle's
bursts with their spread, bloom and aim error; every round is traced against the worm's real pose, piece by piece, and
stops at the ground. `TheSquadModel_HasTheGamesFigures` holds its figures to the game's.

| | a lone soldier | a squad of three |
|---|---|---|
| Fights | 256 | 256 |
| Taken on its first ambush | 121 | 106 (one of them) |
| Lost a man (a shin) | 194 | 93 |
| Held, and freed by the squad's fire | 194, 0 | 183, 90 |
| Killed it | 2 | 89 |
| Times it gave the camps up | 256 (62 after its goes) | 197 |
| Longest fight | 40.9 s | 36.5 s |

Before the three rules, a lone soldier was taken on its first ambush four times in five, a squad of three lost a man in
nearly nine fights in ten, and lone fights went past a minute. The figures are knife-edge: where soldiers first see it
decides most of the lone figure (198 of 256 taken on the first ambush when they see it only once its head is out of
the ground, 121 as the sand breaks over its head, 56 when they see it 0.4 m down). It is a model, never a playtest: flat ground, no
cover, nobody shooting at the soldiers, the player far off and still. In it a squad that walks into its sand loses a
man in about a third of its fights and kills the worm in about a third; a lone soldier usually loses a leg and crawls
away, and almost never kills it. Whether that reads well, and how often it happens to real squads on real dunes, is for
the Deck: the playtest log counts its holds, how each ended and its rests.

## Playtest protocol

On the Deck, in a development build. The playtest log counts, for each worm on a world: turns to a soldier by feel,
lures, soldiers held (and of them those sent to look for the player), how each hold ended, and its rests.

1. **Lead a squad in.** On Mars, find a worm's sand near a camp (`tools/terrain_view sand mars`). Stand on the rock past
   the sand's edge, fire to draw a restless squad and let it come to you across the sand. Count from the log:
   `SoldiersHeld`, `HeldOnTheirWay`, `HoldEnds`, rests. Ask: "What happened to that soldier?" and "Was that fair, to
   them or to you?" (acceptance: 2 of 3 say the worm took them because they walked on its sand). Ask: "How did the leg
   coming off feel?" (acceptance: no player calls it cruel or upsetting; the aim is a laugh).
2. **Squads free their man.** Over a session, `HoldEnds` shows both Hurt (the squad's fire made it let go) and PieceOff
   (design review). If only PieceOff appears after five holds, the squads' fire is too slow for `letGoDamage` (try 30).
3. **The lure.** Walk on its sand until it follows you (its feelers rise), then step off as a squad walks in: does it
   turn to them, does the lure line show (once, with tips on), and does it read? Ask: "Why did it go for them?"
   (acceptance: 2 of 3 say the nearest steps, or that it heard or felt them).
4. **A fight that ends.** Watch a squad fight it from 30 m. Acceptance: no fight between them over 45 s, a rest in the
   log after each hold, and a player who says it "went quiet" or "gave up" when asked what it did after.
5. **Unity checks first** (Unity review): walk 230 m off a camp's anchor while one of its soldiers is held (the hold ends
   in the log as Gone and the player is never dragged or bitten); a hitch of a fifth of a second while a soldier is held
   (no repeated stumble).
6. **Its place given way.** With two land creatures awake and a worm lying in wait far off, walk toward an empty haunt:
   the worm is never seen to go, and the haunt wakes out of sight. On a 32:9 screen too, if one is to hand.
7. **Cost** (Deck review read-offs, in the Profiler): (1) wait quietly at a Mars sand edge until a restless squad runs
   in: `OA.Sand.Feel`, `OA.Sand.Reach` and `Ambusher.Update` at their highest (act if over 0.3 ms), GC Alloc 0 B; (2)
   let it strike at a soldier while you stand on the rock: `Ambusher.Update` over the strike's frames; (3) during a hold,
   `Physics.SyncTransforms` calls a frame; (4) a give-way frame: `LandCreatures.Update` (act if over 3 ms).

## Still unverified

Nothing here has run in Unity or on a Deck. The numbers are first guesses set with a model: 20 s of rest, 8 goes, the
sand breaking at the head's half height, the jaws' 20 and the chew's 10, 40 to let go, 20 m to give way. The model is
flat ground, no cover, nobody shooting at the soldiers, the player far off and still, and its figures move a long way for
a small change in where soldiers first see the worm.

Check first in Unity (the Unity review): a camp put away during a hold; a slow frame during a hold; a soldier's rounds
stopping at the worm (layer 15) and never a soldier's at another.

Not built:

- the two swimmers in the camps' fight (they keep `Layers.Hitbox`; soldiers never meet them in the water);
- soldiers seeing the heap move over a tunnelling worm (they see it only as the sand breaks), soldiers taking cover from
  a creature, a squad's voices on meeting one (pass 10's list);
- the Cave hunter and the land creatures hearing soldiers (pass 13's list);
- a grid of reach baked round each hole (the Deck review's last resort);
- from pass 14: the ground shader's stones left off the sand, a tunnelling sound, the heap taking the ground's colour,
  the far copy brought down to about 4,800 triangles.
