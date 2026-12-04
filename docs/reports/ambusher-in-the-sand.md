# The Ambusher lives in the sand (Ralph loop pass 14, 3 Dec 2026)

The Ambusher (the bobbit worm) was built on 26 Nov 2026 for the practice range only: it waits under the ground, feels
for footsteps, rears and strikes, holds and drags. Pass 8 put four of the creatures on the worlds' ground and passes 11
and 12 put two in the cave networks, but the Ambusher waited for "soft ground", which the terrain did not know about
(gap 13 on the scorecard, the last piece of line 4 that could be built in the cloud).

This pass finds the soft ground in the terrain's own sums and puts the worm in it:

- **sand is where the dunes are drawn**: the dune country of Mars, Titan and the ground inside Saturn, and the dune
  fields and sand seas stamped on Earth, Mars, Titan and inside Saturn;
- each sandy world has burrows, seeded per world from a stream of their own, on gentle dry sand, well apart and clear
  of caves, the pad, the camps, the bases and the other creatures' haunts;
- a worm is woken buried and comes up out of its burrow; it goes under, tunnels and comes up only in its sand, so the
  edge of the sand is the edge of its world;
- its kill pays by the land creatures' rule, with its own sense of reach: someone it could never come up and strike is
  out of its reach, and the note says why (IT CANNOT LEAVE ITS SAND · NO PAY OUT OF REACH);
- and, from the three reviews: its hold lets go of someone driven off or lifted clear, a worm that comes up by itself is
  after nobody, and **the sand has a colour of its own**, so where it can get you is plain from the ship and from the
  edge of the dunes.

So the dunes are a choice of route: cross them and something may come up under you; go round, or keep to the rock, and
nothing can. A third kind of animal now lives on Titan and inside Saturn, where only the Roller and the Screamer did.

**Nothing here has been run in Unity.** Its fights with the camps are the first item of pass 15.

## What changed

| | |
|---|---|
| Problem | The Ambusher lived only in the practice range: the worlds had no ground it could be said to live in. Gap 13 on the scorecard; the brief puts it in "soft ground" (`docs/briefs/alien-creatures.md`, row 6). |
| Hypothesis | If sand is exactly where the dunes are drawn, a player can learn at a glance where it lives (the dunes can be seen from the ship), and the worm's own rules (it never leaves the ground it lives in) make the edge of the dunes a line that means something: a choice of route with a known danger on one side. |
| Principle | **Learnable challenge (3):** the edge of its world is the edge of something the player can see. **Discovery that matters (4):** the dunes of three worlds hold something. **Legible risk and reward (5):** cross the sand and be struck, or go round; a kill from where it could never reach pays nothing, and says why. **Varied intensity (8):** a waiting threat on worlds that had only walkers and a flier. Part B section 10 (creatures "each with unique properties") and section 6 (dunes, "menacing geography"). |
| Smallest test | `AmbusherInTheSandTests.cs` (16 tests, on the real terrain of Mars, Titan, Saturn and Earth at three seeds), three more in `AmbusherRulesTests`, and additions to `CreatureKillTests` and `PlaytestLogTests`. |
| Acceptance (offline, met) | All of the tests below pass, and the rest of the rule tests with them. The runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## The rules

The dials are on the CreatureConfig asset, under `land` (`LandFieldRules`): `burrowsInSand` (on), `sandPerBurrow`
(60,000 square metres), `mostBurrows` (12), `sandAtLeast` (0.5), `sandAround` (8 m), `burrowSlope` (0.5),
`burrowSpacing` (70 m) and `burrowClear` (60 m). Its fight's own numbers are the arena's, under `ambusher`.

1. **Where the sand is.** `PlanetTerrain.Sand(direction)` is the share of their height the dunes are drawn at there:
   the dune country of a world's profile (`duneHeight`, which `Standouts` draws) or a stamped field of sand
   (`IsSandField`: barchan, linear and star dunes and sand seas), whichever is more. It is handed out of the height
   sum itself (`TerrainPoint.Sand`), so the sand and the dunes can never disagree (a rule test compares the two over
   1,500 directions on each world). Plain C#, safe on any thread, no garbage. Mars, Titan and inside Saturn have dune
   country (a quarter to a third of their ground is sand); Earth has only its stamped dune fields (about a twentieth).
   The Moon, the icy moons and the rest have none.
2. **Burrows.** `BurrowField` gives a sandy world one burrow for every 60,000 square metres of sand, at most 12: Mars 6
   or 7, Titan 2, Saturn 12, Earth 1 to 3 on the three seeds tried. A burrow is on sand at least 0.5 deep, with sand 8 m
   off on four sides, no steeper than 0.5 within 4 m, dry, 10 m from a cave's air, 70 m from the next burrow (each
   worm's sand is its own; it roams 30 m from its hole), 60 m from the other creatures' haunts, 80 m from camps and bases
   and 250 m from the pad. Burrows have a seeded stream of their own (`land.burrows.<world>`) and come after the other
   haunts in the list, so every other haunt is where it was, with the same number and claim. They are lived in by the
   same rule as every haunt: half at ante 1, all from ante 3.
3. **Waking.** `LandCreatures` wakes a burrow as it wakes any haunt (the nearest within 110 m, never nearer than 70 m,
   two awake at most between all the land creatures), but the worm is woken wholly under the ground (`StartUnder`): its
   heap swells up from the flat sand, and it comes up out of its burrow 1.6 s later, so it is never seen to appear. It is
   dug in at its burrow, or the nearest spot within 3 or 6 m that is still its sand, above the water, with nothing
   standing a metre up.
4. **In its sand.** It moves only under the ground. A step that would take it out of its sand (or into the water, or a
   cave's mouth) is refused, and its brain is told. It comes up only where the ground is its sand, no steeper than 0.5
   over the length of its strike, with nothing solid standing a metre up (a rock, a tree, a crate), by the terrain's own
   sums (no colliders, so this holds however far from the player it is). It lies along the built ground. Tunnelling
   after someone who has left its sand, it comes up at the edge (refused for 0.4 s counts as as near as it can come);
   stopped for 2 s where it cannot come up, it gives up on them and goes home to come up there.
5. **Its fight** is the arena's: it feels footsteps, rears for 0.9 s with the warning on the visor, takes aim, strikes,
   and holds with both jaws, biting in beats and dragging toward its hole. From the first sound of it coming up to a
   strike is never under 2.2 s. On a world the suit is dragged (`Astronaut.Carry`, in the air too, never upward), and the
   hold lets go of someone driven off (1.5 m past its reach) or lifted clear (their feet 1.5 m over its ground).
6. **Its pay** (`BurrowReach`, on `LandReach`). It is after the player while it feels them, comes for them, or for 8 s
   after they hurt it, so going down its hole never clears what was judged. Someone it could never come up and strike is
   somewhere it cannot follow: none of its sand within 4.3 m of their feet (its rear range, the brain's own number,
   looked for under them and at 32 places round them), further from its hole than it roams plus that, or up on something
   (a rock, a crate, the rover) or on their jets more than 1 m over the ground (a jump never counts). After 4 s of that
   they are out of its reach: a kill pays nothing and the note says IT CANNOT LEAVE ITS SAND · NO PAY OUT OF REACH. Only
   its own fight answers them (rearing at, striking at or holding them, or tunnelling toward them); being near is never
   an answer by itself, because a worm stopped at its sand's edge is near someone it cannot reach.
7. **The colour of the sand.** The ground takes a colour of its own where the sand is at least 0.5, coming in over a
   short way (sand 0.46 to 0.54, 0.3 to 4 m on the ground at most edges): the colours the world's own fields of sand are
   drawn in, at their strengths (0.35 to 0.6), and at least 0.2 lighter or darker than the ground it lies on. Paler on
   Mars and Earth; darker on Titan (its dunes are dark, as the real ones are) and inside Saturn (whose ground is pale sand
   already); where pale sand cannot be made paler under the brightest the realism rule allows, it is bleached toward a
   pale grey (Earth's dune fields). It flows to everything that colours the ground: the tiles, the far ball from orbit,
   a cave mouth's lip and the launch dust. On the 23 edges the test walks (four worlds, three seeds) the sand stands out
   from the same ground without it by a colour difference of 9 to 32 typically (2 can just be told apart side by side;
   5 is plain).
8. **The music, the fight hold and the death words** hear it as they do in the arena, but only while it could answer
   the player (`AwareOfPlayer` is `Hunting && InReach`); one that comes up by itself, after nobody, is not hunting.
9. **The playtest log** knows its footing, never sees it while it is under, counts its notice by `Hunting` (whether or
   not it can reach them) and says for each worm on a world how many times it came up at its sand's edge, stopped there
   by the end of the sand.

## How it is built

- `Planets/PlanetTerrain.cs`: `Sand`, `IsSandField`, the dune weight out of `Standouts` and `Base`, `TerrainPoint.Sand`
  from `Sample`, and the sand's colour in `ColorAt` (`SandColour`, `SandFields`, `SandEdgeFrom`, `SandEdgeTo`,
  `SandLightApart`, `SandBrightest`). `Planets/TerrainTypes.cs`: `TerrainPoint.Sand`, `Stamp.SandField`.
  `PlanetProfiles.Version` is unchanged: no profile value changed.
- `Creatures/BurrowRules.cs` (new, plain C#): `BurrowField` (share, count, fit, build, find), `BurrowGround` (sandy,
  `SandWithin`, `CannotCome`, `HeldBack`, `Perched`), `BurrowReach`.
- `Creatures/LandRules.cs`: `LandKind.Ambusher` (on the end), the dials, and `LandReach`'s `cannotFollow` and
  `nearAnswers` used by the worm.
- `Creatures/LandCreatures.cs`: the burrows found with the haunts on the same patient job; the wake (`StartUnder`,
  `ClearSand`); its pictures loaded only when `burrowsInSand` is on.
- `Creatures/Ambusher.cs`: `Footing`, `Burrow`, `Steepest`, `Credit`, `InReach`, `Hunting`, `Move` in its sand,
  `ClearAbove` by the terrain, `Watch` and `CannotCome` for its pay, the drag through the suit, the player's place held in
  its parent's space, hitboxes kept in step only within 30 m. `Creatures/AmbusherBrain.cs`: `Blocked`, `RearRange`,
  `AfterPlayer`, `Answering`, `StartUnder`, the hold's limits, coming up at a refused edge and giving up there.
  `Creatures/AmbusherAnimator.cs`: `StartUnder` (the heap from flat).
- `Ship/Astronaut.cs`: `Carry` holds in the air too, never upward. `Tasks/TaskRules.cs`: `CreatureTiers.SandBound`.
- `Playtest/`: `EdgeStops` on the animal record and its line; the worm's footing, sight and notice in the recorder.
- `tools/terrain_view`: `sand <body> [seed]` lists places on the edge of a world's sand, to point a camera at.

## Checked

`dotnet test tools/rules-tests`: 3,398 tests, 3,397 passed, 0 failed, 1 skipped (the cabin bake check), after the pass's
last fixes. The runtime compile check is clean apart from the two known `excludeLayers` errors. The tests that matter here:

- **The sand.** It is exactly where the dunes are drawn (the height sum's own weight, to 1e-5), every dune field is sand
  and no other formation is, only worlds with dunes have it, and it is the same on every thread.
- **Burrows.** On gentle dry sand with sand all round, clear of caves, the pad, the camps and the haunts; the same for a
  seed; no other haunt moves or is renumbered for them; lived in by the haunts' rule; none where the rules say none.
  Counts: Mars 7, 7, 6; Titan 2, 2, 2; Saturn 12, 12, 12; Earth 2, 1, 3 (seeds 4242, 7, 1999).
- **On the real ground, with its real brain.** A player standing just off the sand (2.2 m and 4 m past its edge) is
  felt, tunnelled to, and struck on all four worlds, 5.4 to 8.7 s in, and it never leaves the sand (the 4 m cases have
  25 refused steps each). A player on the rock 4.5, 5.0, 5.5 and 7.6 m past the edge is never reared at or struck,
  and is out of its reach from 4.00 s (it comes up at the edge 4 or 5 times in 30 s). A player perched 1.5 m up over its
  sand is never struck and out of reach from 4.00 s; a jump is no perch.
- **Its pay.** What was judged is kept down its hole; only rearing, striking, holding or ground gained answers. Its
  no-pay note is the sand's own.
- **Its hold.** Driven off at 8 m/s, it lets go; lifted at 3 m/s, it lets go; held still on the level, it keeps them
  its full hold. Coming up by itself it is after nobody; coming up to meet someone it is. Stopped where it cannot come
  up, it gives up, goes home and comes up there.
- **The colour.** The sand the ground is coloured by is the worm's sand (edge midpoint 0.5); ground off the sand keeps
  its colour exactly; at every edge the sand stands out by a typical colour difference of at least 5 (measured 9.0 to
  32.2), and the colour comes in over at most 25 m at 22 of 23 edges (most 0.3 to 4 m; one Mars edge where the sand
  beyond stays just under 0.5). The realism rules still hold (no coloured ground brighter than pale sand; average
  saturation under the limit).
- **The wiring**, read from the game's code: the wake's lines, the buried start, the boots from the stance, the drag,
  the pay's order (the cheap test first), the pause holding the hold, the parent's space, the heap from flat, the
  pictures' gate, the suit's air carry, the recorder's notice.

Pictures from `tools/terrain_view` (not Unity screenshots: the game's own ground colours and shape, a simpler light),
before and after, on the edge of the sand on Mars, Titan and Earth, are with this report in the project's files
(`ralph/pass14/`).

## Reviews

The three specialist reviews (unity-reviewer, game-designer, deck-performance) read the pass before the colour was
added; the colour was then measured by its own rule tests and the realism tests.

**Unity review.** Five findings, low to medium; all applied, each held by a test that reads the code or runs the rule.

1. A worm that came up by itself (as every one does when a world wakes it) counted as hunting the player, so the music
   went to Hunted and the readout held a fight for two seconds. **Applied:** `AfterPlayer` (coming up to meet someone
   only), in `Hunting` and in the recorder.
2. The player's last place was kept in world space, so a re-centre of the solar system looked like a dash of 1e5 m/s.
   **Applied:** kept in its parent's space, as the Screamer does.
3. The heap over its burrow showed at full size on the wake frame. **Applied:** `AmbusherAnimator.StartUnder`.
4. The drag worked only while the suit was on the ground, so a low-gravity slope made it hop. **Applied:** while held,
   the suit is carried in the air too, and never upward.
5. A pause could drop the hold for a step. **Applied:** the last drag is said again while paused.

The far copy (6,395 triangles against the budget's 4,800 for creatures outside the arena) is **kept** and written down
under "Not built".

**Design review.** The rule is right: the dunes can be seen from the ship, so where the worm lives is a choice of
route. Its warning holds (2.2 s at least). Three things broke rules 3 or 5 and were fixed:

1. The hold never let go for distance or height (a rover driver was bitten at any range; a jump left the suit floating
   in its jaws). **Applied:** the hold's limits and the carry in the air (above).
2. The pay rule paid for kills it could never have answered: it judged reach by its strike and a metre more, so a player
   on the rock 4.3 to 5.6 m off was in reach and never struck, and anyone more than 1 m up was in reach too. **Applied:**
   one number for its rear range (4.3 m) in the brain and the pay rule, 16 looks a ring and no slack, perched players,
   and tests at 4.5, 5.0 and 5.5 m off a real edge and 1.5 m up.
3. The edge of its world could not be seen. **Applied:** the sand's colour (above). Not built: leaving the shader's
   stones off the sand (it needs a channel the ground mesh does not carry yet).

And three that can wait:

4. Its fights with the camps (the strike landing on soldiers, soldiers' bullets stopping at it). **Next:** the first
   item of pass 15.
5. The shared cap of two: a worm lying in wait keeps its slot until the player is 180 m away. **Not built:** giving way
   as the caves do. The loop it found (tunnelling for ever at an edge where it could not come up, counted as a fight) is
   **applied**: it gives up after 2 s and goes home, and it counts as a fight only while it could answer the player.
6. A player hopping across Titan's sand spends most of each hop above its reach. **A Deck question** (protocol step 5).

The no-pay note's words are the design review's.

**Deck review.** No garbage a frame; the sand is 0.1 to 2.7 µs a look off-engine and the height sum is unchanged to the
last digit.

1. A dying worm throws up to 26 pieces in one frame, now reachable in real play (guessed 2 to 4 ms). **Kept;** past 3 ms,
   throw the lengths over two frames or cap loose pieces at 16 on worlds.
2. Its pictures (about 12 MB) were read at every run's start even with no sand. **Applied:** only when `burrowsInSand`.
3. Its reach look (`CannotCome`, up to 17 sand looks four times a second within 34.6 m of its hole) is small. **Applied
   in part:** the cheap test (beyond where it roams) before any ground read. Keeping the answer while the player stands
   still is the fallback.
4. Buried, every frame, a few ground reads and one sphere check (guessed 0.06 to 0.18 ms). **Kept** (it can come up on
   any frame).
5. Waiting with nobody near, it is posed every frame. **Kept;** past 0.1 ms, pose it five times a second as the stalker.
6. The burrow search (0.6 to 2.5 ms off-engine, on the haunts' patient job). **Applied:** the sand looked at before the
   height (Earth's search 1.26 to 0.15 ms off-engine).
7. Hitboxes synced every frame while it rose far off. **Applied:** only within 30 m.

## Playtest protocol

On the Deck, in a development build. The playtest log says for each worm on a world how often it came up at its sand's
edge, stopped there, and counts its warnings, strikes, holds, hurts and kills as for every creature.

1. **Find it.** Fly over Mars's dune country (or Titan, or inside Saturn; Earth's dune fields are few). Ask before
   landing: "Where could something live here?" Then: "Can you see where the sand ends?" (acceptance: 2 of 3 point to
   the sand's edge from the ship).
2. **Cross the sand.** Walk across it to a task on the far side. Count from the log: warnings, strikes, holds, hurts.
   Ask: "Did you see it coming?" (acceptance: no player says they were struck without a warning).
3. **Keep to the rock.** Stand on the rock a few metres past the sand's edge and shoot it as it comes up there. Does
   the kill pay nothing, and does the note read as fair? Ask: "Why did that one pay nothing?" (acceptance: 2 of 3 say
   it could not reach them).
4. **Be held.** Let it hold you on a slope on Titan (low gravity) and on Mars: does the drag hop? Drive off in the rover
   while held, and jet up: does it let go?
5. **Hop across Titan.** Cross Titan's sand in long hops. Is a hopper struck, and does it feel fair? (Design review 6.)
6. **Its waking.** From about 80 m, land near a burrow: no fight music or readout at its first rise. Watch a burrow
   wake in view: the heap swells from flat.
7. **Cost.** In the Profiler: on Titan, standing on the rock within 30 m of a burrow, `Ambusher.Update` at its highest on
   look frames (under 0.3 ms) and GC Alloc (0 B); while it tunnels after you (under 0.2 ms); the frame one dies (act if
   over 3 ms); texture memory at a run's start, before and after (about 12 MB more on a run with sand).

## Still unverified

Nothing here has run in Unity or on a Deck. The numbers are first guesses: 60,000 square metres of sand a burrow, 70 m
apart, sand 0.5 deep, 0.5 the steepest, the hold's 1.5 m, the 2 s it gives up after, the sand's 0.2 of lightness and its
strengths.

Check first in Unity (the Unity review): wake a worm on Mars from about 80 m (no fight at its first rise); be held on a
Titan dune slope (does the drag hop); watch a worm wake in view (no heap popping in).

Not built:

- its fights with the camps (pass 10's rules: its strike on soldiers, soldiers' bullets stopping at it, `ICampFoe`,
  layer 15): the first item of pass 15;
- giving way within the shared cap of two (a worm lying in wait keeps its slot);
- the ground shader's stones left off the sand;
- a tunnelling sound, and the heap over its burrow taking the ground's colour (it keeps its model's colour on every
  world, Titan's dark sand too);
- the far copy brought down to about 4,800 triangles before the worms are many;
- the hunter's drop from a cave roof and the skitter of its legs (the brief).
