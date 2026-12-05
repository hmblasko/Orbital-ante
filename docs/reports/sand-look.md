# Sand that looks like sand (Ralph loop pass 18, 4 Dec 2026)

Why now: the Ralph loop (Matthew, 27 Nov 2026) asks for strong aesthetics among its six lines, and on 27 Nov Matthew
handed the loop's choices to Claude ("You make the executive decisions"). Line 3 of the scorecard (strong aesthetics)
has stood at 6 since pass 0, held there by things the cloud cannot do (the guns wait on Matthew's downloads, the seat
view on PR 72's card, and nothing of the realism passes has been seen in Unity). After pass 17 drew the launch's heat
shimmer, the last pieces of line 3 the cloud could still build were gap 14's three, all left over from the Ambusher's
passes (14 and 15): the ground shader's stones left off the sand, the worm's heap taking the ground's colour, and the
worm's far copy brought down to about 4,800 triangles. They are one piece of work: the sand where the worm lives, and
the worm's mark on it, drawn as sand.

Since pass 14 the sand has been exactly where the dunes are drawn (`PlanetTerrain.Sand`), and the ground's colour has
shown its edge. Near the eye, though, the ground shader drew the same grit, stones and hummocks on a dune as on a gravel
plain, because the ground's mesh did not say where the sand was; and the heap the worm pushes along over itself while
it tunnels, the thing the player watches for, was one dark brown earth on every world: on Mars's red sand, Titan's dark
sand and Earth's pale dunes alike, a brown patch laid on the ground rather than the ground pushed up. Its far copy, shown
beyond 24 m, had kept every foot, bristle and tooth whole and taken the whole cut out of its body.

This pass carries the sand in the ground's mesh, draws it without stones and with the wind's ripples, tints the heap to
the ground under it, and cuts the far copy again, each from sums in plain C# that the rule tests judge, and puts right
what the three reviews found (see "Reviews"). **Nothing here has been seen in Unity or on a Deck: the pictures are the
terrain tool's and Blender's, drawn with the game's own sums and pictures; the costs are offline measurements of the
shader and estimates, not frame times.**

## What changed

| | |
|---|---|
| Problem | Walking from rock onto the worm's sand, the ground underfoot did not change: the same stones and grit lay on a dune as on gravel, so up close sand did not look like sand, and the place the worm can be did not look like a place. Its heap, the moving mark of a worm under the sand, was the model's brown on every world, two to five and a half times off the sand's brightness and up to twice as red. Beyond 24 m its body was drawn as sixteen-sided tubes with a box for a skull. |
| Hypothesis | If sand loses its stones and gains fine wind ripples near the eye, and they change where its colour does, it reads as sand the moment the player looks down at it, and the edge of the worm's ground can be read underfoot as well as from the ground's colour. If the heap is the sand's own colour, a shade darker, it reads as the ground pushed up from below, so its movement is what the eye catches. A far copy cut evenly keeps the animal's shape at the distance a worm is first seen. |
| Principle | **Legible risk and reward (5)** and **learnable challenge (3):** the worm lives only in sand, and sand now looks like sand underfoot, its edge where its colour's is and where the worm's world ends: no hidden rule about where it can be. The heap's colour serves the art direction's realism (Matthew, 14 Nov 2026: not "cartoony goofy and blocky") rather than legibility: a heap in the sand's own colour is harder to see than a brown one, so what keeps the worm readable is the heap's movement, its tunnelling sound (pass 16) and a heap kept a shade darker than the sand (`Fresh`, darkened in this pass by the design review); the protocol below checks that. Part B section 3 (the world's colours "interesting rather than bland"). |
| Smallest test | `GroundReliefTests` (13: the tiles carry the sand exactly, the shader's numbers and sums are the C#'s, no stone on sand, ripples only where they can be drawn, the sand drawn over the band where its colour turns, no part of a ripple finer than four dots, crests that break), `HeapLookTests` (5: the heap's paint measured from the model's own files, its colour on the sand of all four worlds the worm lives on, its wiring and its dial), `CreatureFarCopyTests` (6: the far copy's triangles as drawn and its surface against the full model's), a `PlaytestLogTests` case, the offline shader check, the Deck cost measured offline, and pictures. |
| Acceptance (offline, met) | Every tile corner carries the sand the terrain gives there, and every skirt its edge's (9 tiles at the sand's edge: 637 corners of sand, 1,544 with none); the shader's numbers and sums are the C#'s and it reads the sand the way the tiles write it; no stone lies on sand and stones lie off it as before; across 12 edges of Mars's and Titan's sand the stones give way to ripples over 8.8 m (half of them; 2.8 to 24.5 m), where before the band they did over 46.5 m (18.5 to 67 m); ripples are drawn only on sand, only while a wave spans at least four dots of the picture (gone by 11.5 m looking along level sand from 1.6 m on the Deck), never on a slip face or near a pole, and nothing of them finer than four dots is drawn at more than 0.054 of their height (0.391 with the steep side drawn at every distance); a ripple's steep side is 0.35 and its gentle side 0.13, never a cliff; crests are 0.71 m apart on average and wander (spread 0.085 m), and break in the hummocks' hollows (no ripples on 13% of the sand, full ripples on 56%, a break 1.3 m long every 10 m or so along a line); on the sand of Mars, Titan, Saturn and Earth (24 places each) the heap is the ground's hue at 0.7 of its brightness (0.68 on Earth), held down at its brightest on the palest sand (2, 0, 1 and 6 places of 24) and never paler than the palest coloured ground the realism rule allows; the far copy is 4,656 triangles as drawn (was 6,395) and its surface within a tenth of each piece's half-width of the full model's both ways (head 16 mm, lengths 4 to 7 mm; the old copy 25 to 47 mm); the ground shader keeps its registers (56) and occupancy (18 waves) on the Deck's GPU, about 2.4% more estimated work a dot; all the rule tests pass and the runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

Pictures (offline, not Unity screenshots), in `/mnt/project-files/orbital-ante/ralph/pass18/`:
`mars_before_after.png` (Mars's dune country from 1.6 m, before and after, drawn again with the reviews' changes),
`edge_before_after.png` (a channel at the edge of Mars's sand from 8 m up: before, stones and grit on the sand bank;
after, ripples in their place, fading out with distance), `four.png` (Titan, Earth's dune field, Mars in a high sun, Saturn's inside,
drawn before the reviews' changes), `heap_colours.png` (the heap on each world's sand in its own paint and tinted,
drawn in Blender with the game's pictures, not its shader, at the first `Fresh` of 0.8; it is a shade darker now) and
`cmp5.png` (the worm: full model, old far copy, new far copy, from 5 m).

## 1. The sand in the ground's mesh (`TerrainMesher`, `PlanetSurface`)

- `TerrainMesher.Build` (on the ground's background jobs) keeps each corner's share of sand, `TerrainPoint.Sand`, the
  share the ground's colour is already made from, in `ChunkData.Sand`; a skirt corner (the strip hung under a tile's
  edge to hide cracks) carries its edge corner's.
- `PlanetSurface` hands it to the shader as the fourth number of the tile's first UV set, which already carried the
  world's up at each corner, written as how much is **not** sand (`GroundRelief.Packed`, 1 − sand). A mesh whose first
  UV set has three numbers or fewer reads 1 there (no sand), and the shader takes sand only where the mesh carries the
  world's up at all (`grounded`), so rocks, trees, buildings and the ship, which use the same shader, never get it.
- **The sand is drawn as sand over a narrow band of its share** (`GroundRelief.Shown`, `smoothstep(0.4, 0.6, share)` in
  the shader; the design review's change): the share climbs from nothing to all sand over tens of metres in places,
  and drawing it linearly put weak ripples up to 70 m outside the worm's sand and weak stones over most of it. The band
  is centred on where the worm's sand begins (`LandFieldRules.sandAtLeast`, 0.5) and holds the band the ground's colour
  turns over (0.46 to 0.54), a little wider so the 1.7 m triangles never draw a straight line of stones.
- The colour of the ground for anything made of it: `PlanetSurface.GroundColour(direction)` gives the colour the
  tile's corners carry for level ground there (`PlanetTerrain.ColorAt` with no slope or hollow, at the detail of the
  tile showing there, turned linear as the corners are); `LandFooting.GroundColour` asks it from world space.

## 2. Stones off the sand, ripples on it (`OA_Ground` in `OA_Terrain.shader`, `Planets/GroundRelief.cs`)

The same sums are plain C# in `GroundRelief`, number for number; the rule tests read the shader's text and hold the two
together, and `tools/terrain_view` now draws with `GroundRelief` instead of its own copy (which had drifted: it left out
the fade by a dot's footprint).

- **Off the sand nothing changes.** On sand the finest layer (stones and their grit) is not worked out at all, and the
  hummocks keep `HummocksOnSand` (0.4) of their height: dunes are smoother than soil.
- **Ripples.** Crests `Wave` (0.7 m) apart, `Height` 4 cm from trough to crest at full strength, run round the world's
  axis. Each is lopsided (`Skew` 0.6: the steep side about three times the gentle one's slope, as wind ripples are),
  wanders back and forth over the hummocks' noise (`Wander`, a third of a wave over a couple of metres) and turns a
  little from patch to patch over the soils' noise (`Bend`), and some patches are rippled more than others
  (`PatchLeast` 0.55 to 1.45). A crest is a little paler than a trough (`Tone` 4%), so they show in flat light too.
- **Crests that break** (the design review's change: unbroken crests read as combed, which Part A's "handmade feel"
  rules out): the ripples fade out in the hummocks' hollows (`BreakFrom` 0.25 to `BreakTo` 0.5 of their noise), so on
  13% of the sand there are none and a crest line ends every ten metres or so for a metre or two.
- **Where they are drawn.** Only on sand; faded out on slopes steeper than a dune keeps ripples on (`SlipFrom` 0.82
  to `SlipTo` 0.93, the mesh's up against the world's: a slip face is smooth); faded out toward the poles, where crests
  drawn round the world's axis would close into rings (`PoleFrom`, `PoleTo`); and drawn only while a wave spans at
  least `GoneDots` (4) dots of the picture, at full strength from `FullDots` (8), so they never shimmer. On the Deck,
  looking along level sand from 1.6 m, they are gone by 11.5 m; from the air they are never drawn. The steep side is a
  finer pattern than the wave (most of it in a wave half as long), so it eases out first, between `SkewFullDots` (12)
  and `SkewGoneDots` (8) dots (the design review's change): further off the ripples are plain waves, and what is drawn
  finer than four dots is at most 0.054 of a ripple's height (a trace of its third harmonic), where with the steep side
  drawn at every distance it was 0.391.
- **Cost.** The ripples are behind a branch on the sand drawn (the Deck review's change: without it the compiler ran
  their sums on every pixel of every world), so ground drawn with no sand, which is everything under a share of 0.4,
  skips them in whole waves; the stones' branch is skipped on full sand. Offline on the Deck's GPU (glslang and Mesa's
  compiler for Van Gogh, a null device: not a frame time), the ground's pixel shader keeps 56 vector registers and 18
  waves; its estimated work a dot rises 2.4% (832 to 852 with the Sun's soft shadows, 824 to 844 without), counting
  every instruction whether a branch skips it or not. (The first figures in this report, 40 registers and 24 waves,
  were wrong: that compiler turned the matrix swizzle `UNITY_MATRIX_M._m00_m10_m20` into nonsense and dropped the
  ground's noise. `OA_Model` and `OA_Water` use the same swizzle, so pass 6's figures for `OA_Model` are suspect too.)

## 3. The heap in the ground's colour (`Creatures/HeapLook.cs`, `Ambusher.TintHeap`)

- **The paint it is tinted from** is measured from the model's own files by the rule tests: the heap's open faces
  (outside its pit, where its pictures' hollow mask says open, which is 94% of it) are a dark brown, 0.077, 0.059,
  0.041 in linear light on its pictures and 0.106, 0.078, 0.051 by its corners (drawn without pictures), and their
  brightest (the 99th per cent by area) about twice that. `HeapLook` keeps these numbers and the test fails if the model
  is rebuilt and they drift by more than 2%.
- **The tint** is the ground's colour under the heap (with the ground shader's soil drift at its average,
  `GroundRelief.AverageDrift`) over that paint, times `Fresh` (0.7): the heap's open faces come out in the ground's own
  hue at seven tenths of its brightness in linear light (about 0.85 as the screen shows it): sand just turned over is a
  shade darker than its sunned crust, and the heap stays a mark. The design review took `Fresh` from 0.8: a worm's heap
  first comes 15 to 26 m off, a few dots high on the Deck (22 by 3 at 26 m), and at 0.8 it was only 2.7 to 5.8 points
  of lightness (CIE L*) darker than the sand; at 0.7 it is 4.3 (Titan) to 9.1 (Earth). Its folds and its pit stay as
  much darker as the paint made them. The paint is far darker and more varied than pale sand, so where matching it would
  push the heap's brightest faces past `MostLight` (0.71, the palest any coloured ground may be: 0.86 as the screen
  shows it, by the realism rule's test) the tint is held down with its hue kept (Earth's palest dunes, the lightest of
  Mars's and Saturn's): there it is darker, like wet sand, and never paler than the sand.
- **In the game** the tint is the model shader's `_BaseColor`, set on the heap's one renderer through a property block
  (`SetVector`, since the number is already in linear light), on the frames the heap shows, before it is drawn. The
  ground is looked at again once the heap has moved `LookAgainAfter` (0.5 m), and every `RestLookAfter` (2 s) while it
  lies still (the Unity review: a worm wakes 70 to 110 m off, on a coarse tile, and the tile built finer as the player
  comes can differ a little), at most `LooksASecond` (4) times a second; the place is kept in the world's space so a
  re-centre of the solar system is not taken for a move, and the look is inside the profiler marker `OA.Sand.Tint`.
  Under Unity's own shaders (simple shaders) it keeps its paint, and in the practice range, which has no world's ground,
  too; and only in linear colour (the Unity review: the paint's numbers are linear light, and in a project set to gamma
  colour the tint would turn the heap near white).
- **A dial** (the design review's change): `heapTakesGround` on the Ambusher's rules (the Creature asset) leaves the
  heap in its own paint, and takes the tint off a heap that has it, to compare on the Deck; the playtest log says which
  paint each worm's heap was in ("its heap in its own paint").
- **Before and after** on the sand of the four worlds the worm lives on (24 places each): untinted the heap was 3.95
  (Mars), 2.05 (Titan, where it was too pale), 3.13 (Saturn) and 5.51 (Earth) times off the ground's brightness and 1.5
  to 2.2 times off its red over blue; tinted it is the ground's hue at 0.70 of its brightness (0.68 on Earth, where it
  is held down at 6 places of 24, Mars at 2, Saturn at 1, Titan at none).

## 4. The worm's far copy (`AmbusherFar.bytes`, `tools/blender/build_creatures.py`)

`oa.thin` thins every shape of a piece by one share, found by halving until the piece is under its budget, and keeps
shapes of 64 triangles or fewer whole. The worm's lengths each carry a pair of feet with bristles, and its head teeth:
dozens of small shapes kept whole, so the share bottomed out at its least (0.010) and the tube of each length was cut to
sixteen sides and its skull to a box. The worm's line in `FAR_HOW` now thins its small shapes too (lobes, fingers,
bristles and teeth), keeps at least six triangles of each, and takes 0.365 of everything: 4,656 triangles as the game
draws it (head, three neck lengths of their own, twelve of the shared length, two jaws, five feelers and the heap,
which is kept whole), down from 6,395 and under the budget's 4,800. Its surface is within a few millimetres of the full
model's, both ways (the full model's on it, so nothing is cut off; it on the full model's, so nothing sticks out):
head 5.8 and 16.1 mm (its teeth), lengths 3.8 to 6.7 mm, jaws about 5 mm; the old copy was 25 to 29 mm off along its
lengths and 47 mm round its head. Seen from inside: 0.00% (no holes). `CreatureFarCopyTests` holds both to within a
tenth of each piece's half-width, and fails the old copy.

The same fault is in two other creatures' far copies (`sprinter.png`, `roller.png`): the Sprinter's abdomen goes from
704 triangles to 40 and its jaws from 380 to 40, and the Roller's tail from 944 to 102 with its pictures stretched in
zigzags across its head's rim and plates. That is the next gap (scorecard gap 16).

## Reviews

The three reviews read the work as built before these changes (the repository's agents `unity-reviewer`,
`game-designer` and `deck-performance`). Each change applied has a rule test.

**Unity** (nothing that must be fixed; nothing run in Unity):
- *In gamma colour the heap would turn near white* (the paint's numbers are linear; the project's colour space is not
  forced by `ProjectSetup`). Applied: `PaintOf` answers "none" unless the active colour space is linear (wiring test).
- *A heap lying still is never looked at again*, so a worm woken on a coarse tile keeps its colour after the tile is
  built finer. Applied: `RestLookAfter` 2 s (test).
- *The look samples the terrain on the main thread*: safe (the terrain never changes after it is built), 5.6 to 7.6 µs
  a look off-engine. Applied: the profiler marker `OA.Sand.Tint` and the budget line (wiring test).
- *The tinted heap is drawn outside the SRP Batcher* (a property block): one draw a worm, trivial. Noted in the budget.
- Checked and sound: nothing else reads a tile's UVs; the shadow and depth passes; a short or missing UV set reads as
  no sand; nothing swaps the heap's material; the order of calls; float precision.

**Design** (scores unchanged; line 2 keeps its 8 once the edge is fixed):
- *The edge is in the wrong place*: the stones and ripples faded with the share of sand over tens of metres, putting
  ripples a median 6.5 to 70 m outside the worm's sand. Applied: the band `smoothstep(0.4, 0.6, share)` (test, with the
  edge measured in metres on Mars and Titan).
- *The heap is right for realism but its contrast at range is too low*, and it serves realism, not rule 7. Applied:
  `Fresh` 0.7, `MostLight` 0.71 (the palest ground the realism rule allows), the dial `heapTakesGround` with its
  playtest log line, the principle above reworded, and the protocol's step 3 made an absolute bar (tests).
- *The steep side shimmers first*: its second harmonic carries two thirds of the fundamental's slope and spans 4 down to
  2 dots where the ripples fade. Applied: the skew eases out between 12 and 8 dots (test).
- *The crests never end*, so the sand reads as combed. Applied: the breaks in the hummocks' hollows (test).
- *Drift*: Part A still listed the stones, the heap's colour and the far copy as not built, and still said
  `terrain_view` keeps its own copy of `OA_Ground`; the comment on `Skew` said "about four times". Fixed.
- Next: gap 16 (other creatures' far copies; the Roller's worst, 0.14 to 0.17 of a half-width, with facet and picture
  stretch checks to add), then the Deck playtest and Matthew's two line-3 decisions.

**Deck** (nothing ran on a Deck):
- *The offline figures left out the ground's noise* (the swizzle above). Applied: measured again with it written out
  in a scratch copy: 56 registers and 18 waves before and after.
- *Ground with no sand paid for the ripples* (about 50 instructions on every pixel of every world: the compiler put no
  jump round the block). Applied: the branch on the sand (test reads it from the shader).
- *Fading sand runs both layers*: with the band only the share between 0.4 and 0.6 does.
- *Vertex memory* 52 to 56 bytes a corner, about 1.5 MB more on the GPU; garbage 78 KB a piece on the workers. In the
  budget. Not applied: carrying the sand in the colour's alpha instead (free on the ground, but in the ground shader that
  alpha already means "glow here" for the other meshes it draws, `_VertexGlow`, so it would mean two things by mesh;
  1.5 MB is small beside the Deck's shared memory, and the budget's memory reading on the Deck decides).
- *The heap's look is safe* (13 to 30 µs guessed on a Deck at most 4 times a second a worm, 0 B). Kept.
- *Gain*: the far copy 6,395 to 4,656 triangles, 231 to 182 KB.

## What was tested

- `dotnet test tools/rules-tests` after the pass's last fixes: see the scorecard. New in this pass: `GroundReliefTests`
  (13), `HeapLookTests` (5), `CreatureFarCopyTests` (6) and a `PlaytestLogTests` case, all confirmed to run in the
  cloud project.
- The offline shader check (glslang, URP's headers stood in by our own, never committed): every pass and keyword set,
  no failures. The Deck figures above (RADV for Van Gogh, a null device, the swizzle written out in a scratch copy).
- The runtime compiles against the reference assemblies apart from the two known `excludeLayers` errors.
- Pictures: `tools/terrain_view` (the ground, drawn with `GroundRelief`, before with `OA_SAND=0`) and Blender (the heap
  with the game's pictures, the far copies).

## Not done, and why

- **Seen in Unity.** How the ripples look under the game's own light, bloom and tone mapping, whether they crawl at
  the Deck's 1280 x 800 in motion, and how the tinted heap reads against the sand around it in play: all for the Deck.
- **A wind direction.** Crests run round each world's axis everywhere on it; real ripples lie across the wind. A
  world's prevailing wind could turn them, at a small cost, if the Deck playtest finds them too regular.
- **The heap's shading.** It takes the ground's colour, not its slope shading or its hollows (`TerrainMesher`'s hollow
  term): those come from the heap's own shape and pictures.
- **The worm's body** keeps its own colour (it is an animal, not the ground).
- **The Sprinter's and the Roller's far copies** (gap 16).
- **Sand in the colour's alpha** (the Deck review's free option for the 1.5 MB): not done, see "Reviews".

## Playtest protocol (Deck)

A development build with the playtest log on, one seed, the Mars run's dune country (`tools/terrain_view sand Mars`
gives places). Two sets: **A** as built; **B** the pass 17 build (a branch from before this pass), so that the sand,
the heap and the far copy can be compared as a whole.

1. **Does sand read as sand?** Walk from rock onto the sand on Mars, Titan and Earth's dune fields, in a low and a high
   Sun. Ask "What is the ground here?" and "Where could something be buried?". Pass: sand is named, and its edge is
   pointed to, more often in A than in B.
2. **Do the ripples hold still?** Walk and turn on level sand, then on a dune's flank, looking down and along: no
   crawling, flicker or moire at 1280 x 800; they fade before the distance where dots would shimmer.
3. **Is the heap still the tell?** With the worm's tunnelling sound off (`AmbusherRules.tunnelHeard`), five worms on
   each world in A, Titan first (the darkest sand, where the heap's lightness differs least): count how often the
   player sees the heap coming before the worm rears (the playtest log's tunnel counts give the runs and the strikes).
   Pass: seen before the rear in at least 4 of 5 approaches on each world. If it fails, turn `heapTakesGround` off and
   run the same: if the heap in its own paint passes where the tinted one fails, lower `Fresh` before anything else.
   (The design review: comparing with B would likely fail against a heap three to five and a half times darker, which
   says nothing about whether the tint is readable.)
4. **Is the far copy seen?** Watch a worm tunnel and rear from 25 to 60 m: no box shapes or pops where it changes.
5. **What does it cost?** Deck Performance overlay, GPU clock held: the GPU share standing on Mars's sand looking
   along it in A and B; the Profiler for `Ambusher.Update` (GC Alloc 0 B) while a worm tunnels.
