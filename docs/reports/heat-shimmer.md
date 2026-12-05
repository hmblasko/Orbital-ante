# The launch's heat shimmer (Ralph loop pass 17, 4 Dec 2026)

Why now: the Ralph loop (Matthew, 27 Nov 2026) asks for strong aesthetics among its six lines, and on 27 Nov Matthew
handed the loop's choices to Claude ("You make the executive decisions"). Line 3 of the scorecard (strong aesthetics)
has stood at 6 since pass 0, held there by things the cloud cannot do (the guns wait on Matthew's downloads, the seat
view on PR 72's card, and nothing of the realism passes has been seen in Unity). Of what the cloud can still do for it,
the largest piece was gap 15: Part B Milestone 8 asks for a takeoff "that feels intense and immersive like a real
launch: smoke, debris, heat shimmer, light, camera shake, heavy thruster sound", and of those six only the heat shimmer
was missing. `LaunchModel` has worked out how much shimmer each moment of a launch gets since Milestone 8
(`Shimmer = burn x ground effect x air`), and nothing drew it (Part A: "Heat shimmer is not built yet"). Every run starts
with a launch from Earth's pad, so it is the first thing every run shows.

It was weighed against the rest of gap 14 (the worm's heap taking the ground's colour, the ground shader's stones left
off the sand, the worm's far copy brought to about 4,800 triangles): each of those is one creature on a few worlds, and
the far copy is a cost saving the Deck has not yet asked for. The shimmer is in every run's first minute.

This pass draws it, from the same sums in C# and in the shader, judged offline on the Deck's own screen size and over a
real lift-off, and puts right what the three reviews found (see "Reviews"). **Nothing here has been seen in Unity or on
a Deck: the pictures are the terrain tool's, with stand-in shapes, bent by the game's own sums in C#; the costs are
offline measurements of the shader and estimates, not frame times.**

## What changed

| | |
|---|---|
| Problem | At lift-off the engines' heat is worked out and never seen: the launch has smoke, grit, glow, shake and the roar, and the air the engines heat over the pad does nothing to the picture. Part B Milestone 8 lists heat shimmer by name, and its bar is "every launch gives a little rush, even the tenth time". |
| Hypothesis | If the view through the hot air over the pad swims two or three pixels for the second or two the engines blast the ground (broad, rising waves, strongest where the line of sight passes low over the hot ground, never on the cabin's own walls), the launch reads as heat and power, and the moment the ship climbs out of it, as the swim fades, reads as leaving the ground behind. |
| Principle | **Varied intensity (8):** the launch is the run's first peak; the swim marks the blast and its fading marks the climb away. Part B's own bar for Milestone 8. **Manage cognitive load (7):** it never touches the cabin, the console or the readouts, never the landing camera, and is gone a few seconds after lift-off; it is not a signal and carries no meaning to learn. A player setting turns it off (pause > Feel), for the comfort of anyone it unsettles. |
| Smallest test | `HeatShimmerTests` (32 rule tests on the real ship's numbers: the views from the seat, both pole cameras and on foot, at the Deck's 1280 x 800, and a real lift-off from the pad), the offline shader check, the Deck cost measured offline, and pictures from `tools/terrain_view shimmer`. |
| Acceptance (offline, met) | At a real lift-off on Earth it can be seen from the seat (at most 2.6 px, over 0.75 px for 1.9 s) and on a pole camera (2.7 px, 4.4 s), weaker on Mars, never on the Moon; it is drawn for a camera only while it can move a pixel of its picture at least half a pixel, and never left undrawn while it could; neighbouring pixels move together (at most 0.22 px apart from the seat and the pole cameras, 0.42 px on foot), so it is waves, never grain; no line that ends in the cabin is bent; no bent line takes its colour from something nearer than its own surface; six steps along a line agree with four hundred; with no heat nothing is bent; no two showings ripple alike; it is warmed up on the pad before the first lift-off; the shader is the C# line for line; no see-through thing is drawn before it; all the rule tests pass and the runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## 1. The hot air, and how far it bends a line of sight (`Launch/HeatShimmer.cs`)

Plain C#, safe anywhere; the shader does the same sums step for step and the rule tests hold the two together.

- **The hot air** is a layer over the ground, thickest under the engines and thinning across the ground (`spread` 16 m)
  and with height (`layer` 4 m), and the column of exhaust between the engine bells and the ground (`coreRadius` 1.8 m,
  `coreHeat` 2.5 times the layer). It is all in a round bound about the hot spot (2.63 spreads across, 6.9 layers high:
  about 42 m by 28 m), and from inside the cabin nothing nearer than its wall counts (a ball of 2.9 m about the cabin's
  middle that holds its walls and windows): the hot air is all outside.
- **How far a line of sight is bent.** Along the stretch of the line inside the bound, past the camera's near plane and
  short of whatever the pixel shows, the hot air is added up in six steps, each weighed by the lever `(1 - t / d)²`: air
  near the eye throws the line further, air at the surface seen does nothing. The exhaust column is under two metres
  across, so steps metres apart would hit it on one pixel and miss it on the next (the rule tests found exactly that: on
  foot neighbouring pixels moved 2.9 px apart); it is stepped four times across only where the line passes it, within
  two of its widths of where the line comes nearest its middle (`CoreSpan`), and lines further off skip it. The strength
  is `heat x (1 - e^-sqrt(hot / hotPath))`: bending through stirred air grows as the square root of how much of it the
  line crosses (a random walk), and levels off.
- **Which way.** Two sizes of rising ripple (`eddy` 1.2 m rising 2.6 m/s, `fineEddy` 0.45 m rising 3.0 m/s), the game's
  value noise read on the Celestial effects' turned grid (`OA_FxTurned`: ripples rising along an axis never cross the
  grid's cells all at once). They are read where the hot air on the line mostly is, counting air near the eye most
  (`Near`, 12 m): read where the pixel's own surface is, rows of ground running quickly away read their ripples in air
  metres apart and tore (2 px between neighbouring rows on foot). At 30 frames a second no ripple moves more than a
  quarter of its own size between frames, so it never steps. Each showing starts its ripples at a place of its own
  (`Scatter`: Unity's random numbers, 400 m of rising air; this is only how the air looks, never anything a seed must
  repeat), so no two lift-offs ripple alike, not even after a restart from the same pad.
- **How far at most.** `mostAngle` 0.016 radians: on the Deck at most 7.6 px from the seat (80 degrees top to bottom),
  never reached, because the air a view looks through is never all at full heat. From outside the cabin (a pole camera,
  someone on foot) the bend is held to `outsideShare` 0.6 of that: those views look through more of the hot air, and for
  longer, than the pilot does.
- **Never from something nearer.** A bent line that lands on something nearer than its own surface keeps its own colour
  (`TakesFrom`: nearer than 0.85 of its depth less 0.3 m), so a leg or the tower's edge never smears over what is behind
  it.
- **Warming and cooling.** The heat follows `LaunchModel.Shimmer` up over `warmSeconds` 0.3 and down over `coolSeconds`
  1.6; it shows from 0.03 and hides below 0.012, so it never blinks at its edge. The ripples rise on game time: they
  slow with Focus and stop with a pause, like the world. The hot spot follows the ground under the engines while they
  heat it, held in the ground's own space, and stays where it was left while the air cools.
- **Only while it can be seen.** `MostPixels` estimates the most the hot air could move a pixel of a camera's picture
  now, from 30 lines across the picture (a 5 x 5 grid corner to corner and the horizon in each column, each ending on the
  flat ground or the sky). It does not see the scene, so it errs large: a line from the cabin is taken on through its
  wall, except that from the seat a line steeper than the glass shows (`SeatDownmost`: the front window's sill is 11.5
  degrees under the pilot's eyes; lines are lifted to 13.3, measured against the ship's own up, so a ship leaning at
  lift-off needs no allowance) is lifted to the steepest it shows. The shimmer is drawn for a camera from 0.5 px
  (`showPixels`) until under 0.3 px (`hidePixels`), judged ten times a second and at once for a new camera (`Judge`).
  Across the five views at five heights (every eighth pixel of the Deck's screen each way) the estimate is never under
  0.97 of the most any pixel really moves, nor more than 1.14 times it from outside the cabin; from the seat it is within
  a tenth, but for 0.22 px against 0.15 px at 25 m up.

## 2. Drawn by the game

- **`Launch/HeatShimmerFx.cs`** (on the ship beside `LaunchFx`) stands a round column about the hot spot (a 24-sided
  prism whose flat sides touch the circle, `HeatShimmer.Column`) and draws it from inside (`Cull Front`, `ZTest
  Always`) as the first see-through thing (queue `Transparent-499`), so the shader runs only on pixels whose line of
  sight passes through the hot air, from inside the column or out. It is drawn only for the camera that fills the
  screen: the pilot's own eyes, or a pole camera whose picture fills the view (`CockpitDash.FullScreen`); never the
  landing camera (`FullScreenIsLanding`: setting down needs a clear picture), the dash's small screen or any other
  camera (`forceRenderingOff`, set in `RenderPipelineManager.beginCameraRendering`); and for that camera only while it
  can be seen (above).
- **Warmed up on the pad.** The first time a session draws it, Unity makes the shader's program and URP adds its copy
  passes and a full-size texture, all on one frame, which would land on the frame the engines light, with the smoke's,
  grit's and flame's own first draws. So for the first two frames on the pad (`WarmFrames`) it is drawn for the pilot's
  eyes at no heat, on a small column about the eye: the copies are asked for, everything is made, and every pixel
  stops at the shader's first line (`if (_ShimSpot.w < OA_SHIM_FAINTEST) discard;`). F3 says "warming up for the first
  lift-off" meanwhile, and the playtest log keeps the worst frame of the warm-up.
- **`Resources/Shaders/OA_Shimmer.shader`**: no heat first (nothing to do at all), then the cabin's ball (from the seat
  most of the screen is the cabin, and those pixels go no further), then the bound, the six steps, the column's four
  where the line passes it (a `[branch]`), the ripples, and the scene's own colour taken from where the bent line lands
  (`Blend Off`: nothing to blend). It reads URP's copies of the scene's colour and depth.
- **`Look/PostFx.SceneCopies`** asks that one camera for the copies once, as it starts to show there, and gives the
  request back when it stops (the copies cost nothing the rest of the time). It asks for both or neither: if URP would
  not take either request it puts both back and says so, and the camera is not asked again while it stays the one
  filling the screen (the words are kept for F3). The colour copy must be full size (a half-size one would blur the
  whole bent picture) and the depth copied before see-through things: `ProjectSetup` saves both into the pipeline (a
  new step, "heat shimmer copies"), and `PostFx.SceneCopiesProblem` checks a machine that was not set up and draws no
  shimmer there, saying why on F3.
- **No stand-in.** Under the simple shaders, or without its shader, there is no shimmer (`PlanetMaterials.Shimmer`).
- **The player's setting**: pause > Feel, "Heat shimmer under the engines", on until turned off
  (`FeelSettings.HeatShimmer`), read only while there is heat about.
- **F3** says what it is doing ("Heat shimmer: showing for your eyes", "not drawn: too faint to see from here", "not
  drawn: the landing camera fills the view", "off (pause > Feel)", "waiting (no engine heating the ground in air)" and
  the rest).
- **The playtest log** (development builds) has a HEAT SHIMMER section: each showing, over which world, a lift-off or a
  landing or hover, with the shake on or off; how long, for the pilot's eyes or a pole camera; its most heat, the most
  the game estimated it could move a pixel and for how long that was half a pixel or more; and its frames (the middle
  frame while it showed against the second before, the worst of its first ten frames, the worst, and how many were over
  20 ms and over 34 ms); the warm-up's worst frame; and each time the setting was changed. All of it is for the protocol
  below.

## 3. A real lift-off (rule test `AtARealLiftOff_TheSeatSeesItAsTheShipLeaves_...`)

The test follows a lift-off from the pad: the engines' build-up from the real `LaunchModel` (1.1 s), then the craft's
full push (30 m/s²) against Earth's pull (9.8), the shimmer's heat following and, every tenth of a second, the most a
pixel of each view really moves (every 16th pixel of the Deck's screen, against the cabin's own walls and glass), the
game's estimate, and whether it is drawn.

| View | Most a pixel moves | When | Over 0.75 px | A pixel moves 0.2 px or more | Drawn |
|---|---|---|---|---|---|
| The seat, Earth | 2.57 px | 1.3 s after the engines light, 0.4 m up | 1.9 s | 2.5 s | 2.3 s (0.3 s to 2.5 s) |
| Left pole camera, Earth | 2.70 px | 2.4 s, 17 m up | 4.4 s | 6.9 s | 6.1 s (0.3 s to 6.3 s) |
| The seat, Mars | 1.67 px | 1.3 s, 0.4 m up | 1.4 s | 2.4 s | 2.1 s (0.4 s to 2.4 s) |
| The seat, the Moon | none | | | | never |

In no tenth of a second was it visible (a pixel moving half a pixel or more) and not drawn. Hovering 3 m over the pad
at a third of full push the air holds about a quarter of full heat and the seat sees 0.69 px (rule test
`HoveringOverThePad_TheSeatSeesItToo`). Someone on foot only ever sees the cooling tail of a landing: the engines blast
only with someone aboard, and by the time the lift can set them down the air holds about a quarter of its heat.

## 4. Pictures (`tools/terrain_view shimmer`)

The terrain tool stands the lander on the pad at Earth's launch site (`LaunchSite.Find`, facing north as `LaunchBase`
stands it) with the air under it at full heat (on foot, what a landing leaves), draws the view once at the Deck's
1280 x 800 (the real ground; balls and rods for the pad, its tower and the lander; the cabin as flat colours) and bends
it frame by frame by `HeatShimmer.Bend`, taking each pixel's colour from where its line lands as the shader does. Full
heat is more than a real lift-off reaches (section 3), so these show the most it can do. Flames, smoke, grit, the
launch's light and the shake are not drawn, so the pictures show only what the shimmer does. They are not Unity
screenshots.

In `/mnt/project-files/orbital-ante/ralph/pass17/`: `shimmer_bend_sheet.jpg` (where and how far pixels move, the most
over two seconds, all five views), `shimmer_hot_sheet.jpg` (one bent frame of each), the plain pictures, a video of
each view (`shimmer_<view>.mp4`, 15 frames a second for two seconds) and a GIF of the 640 x 400 box that moves most
(`shimmer_<view>_crop.gif`, one to one).

| View (two seconds) | Most a pixel moved | Share of the screen that moved over 0.5 px | over 1 px | over 2 px |
|---|---|---|---|---|
| The seat, eyes front (full heat) | 4.64 px | 58.5% (all of the window) | 58.5% | 56.8% |
| The seat, looking out and down (full heat) | 4.63 px | 36.0% (all of the window) | 36.0% | 35.9% |
| Left pole camera, full screen (full heat) | 3.99 px | 100% | 89.1% | 66.2% |
| Right pole camera, full screen (full heat) | 3.83 px | 100% | 95.6% | 66.2% |
| On foot, 14 m off (0.25 of full heat, a landing's tail) | 1.07 px | 60.7% | 1.0% | none |

From the seat the window shows the horizon and the sky (the cabin's wall fills the view below it), so what swims is the
far hills' edges; the sky moves too but shows nothing. At full heat that is 3 to 4.6 px, more than a real lift-off
reaches (2.6 px at most, section 3). On a pole camera the far ground and hills move most and the ship's own hull, three
or four metres from the lens, about a pixel. On foot, in what a landing leaves, everything moves half a pixel to a
pixel.

## 5. What it costs (offline)

Measured with Mesa's Deck driver (RADV, `RADV_FORCE_FAMILY=vangogh`) on the shader translated by glslang, not Unity's
own compile, so these are estimates: pixel shader 898 instructions, 32 vector registers (full occupancy), no spills;
vertex shader 264. The exhaust column's four steps are about a fifth of it and run only for lines within three core
widths of the column's middle. Cabin pixels from the seat stop at the second test; with no heat (the warm-up) every
pixel stops at the first. While it shows, URP makes a full-size copy of the scene's colour for the one camera it is drawn
for (its depth copy is the blood decals' own, made every frame already).

The Deck review's estimates from the code and those figures (not measured):

| | Shader | With the colour copy |
|---|---|---|
| The seat (the window is a third to three fifths of the screen; the cabin's pixels cost about 0.04 ms in all) | 0.4 to 0.9 ms | 0.6 to 1.3 ms |
| A pole camera filling the view (every pixel through the hot air) | 1.0 to 1.5 ms | 1.2 to 1.9 ms |
| The first showing of a session | 5 to 20 ms once on a fresh install, 1 to 3 ms later | now on the pad, not on the frame the engines light |
| CPU | under 0.02 ms a frame, no garbage per frame | |

It is drawn for a camera only while it can move a pixel half a pixel, so the long faint tail of a climb costs nothing
now: the seat draws it 2.3 s at a lift-off, where the first build drew it about 8.7 s, most of that under a sixth of a
pixel (the design review's estimate). The first dial to lower if the pole camera is
over its budget on the Deck is On Pole Cameras (the Launch asset), then the shimmer itself.

## Reviews

Three reviews read the built pass: Unity (things that compile but break in Unity 6), game design (against the build
prompt and the constitution) and Deck performance. Each finding that held up was applied and is held by a rule test.

**Design: as first tuned, the seat barely saw it.** At the first guesses (`mostAngle` 0.008, `warmSeconds` 0.6) a real
lift-off reached about one pixel from the seat for under a second, inside the heaviest shake, and the report's timings
came from an 8 m/s climb, not the real one.

- `mostAngle` 0.016 and `warmSeconds` 0.3: the seat sees 2.6 px at most and over 0.75 px for 1.9 s
  (`AtARealLiftOff_TheSeatSeesItAsTheShipLeaves_...`, `AtARealLiftOff_TheSeatSeesItForMoreThanASecond`).
- The pole cameras see more of the hot air and for longer: from outside the cabin the bend is held to `outsideShare`
  0.6 (`OutsideTheCabin_TheBendIsHeldToItsShare`).
- It stops being drawn for a camera once it is under a third of a pixel (the pixel gate, section 1:
  `ItIsDrawnForACamera_FromHalfAPixel_UntilUnderAThird_AndANewCameraIsJudgedAfresh`,
  `TheEstimate_IsNeverMuchUnderWhatAnyPixelMoves_AndFromOutsideNotFarOver`,
  `FromTheSeat_NoLineThroughTheGlass_PointsFurtherDownThanSeatDownmost`; over a real lift-off it is drawn no more than
  1.5 s longer than a pixel moves 0.2 px, and never left undrawn while one moves half a pixel).
- The fine ripples, changing about nine times a second, could step at 30 to 40 frames a second: `fineRise` 3.0, and no
  ripple moves more than a quarter of its size between frames at 30 frames a second
  (`TheRipplesRise_OnlyWhileItShows_...`).
- Every lift-off rippled alike after a restart: each showing starts at a place of its own (`Scatter`,
  `NoTwoShowings_RippleAlike`).
- The landing hover is covered (`HoveringOverThePad_TheSeatSeesItToo`).
- The setting is renamed "Heat shimmer under the engines"; the report cites principle 8, not 1, and the setting as
  comfort, not rule 9; the sign-off checklist has a line for it (E4).
- Checked and fine: it is never mistaken for damage, a warning, an aim tell or Focus, and never meets a fight; the
  landing camera stays clear; nothing is third person; no Phase 2 creep.

**Unity: no blockers.**

- The first ignition would make the shader's program, URP's copy passes and a new texture on one frame: warmed up on
  the pad (section 2, `ItIsWarmedUpOnThePad_BeforeTheFirstLiftOff`), and the log keeps each showing's worst early frame.
- A camera whose copies were refused was asked again every frame: a refusal is kept for that camera and asked once
  (`TheCamerasAreAskedForCopies_OnlyWhileItShows_AndNeverTheLandingCamera`).
- `SceneCopies` said yes when nothing had been set (a missing URP member, a failed conversion): it now asks for both
  copies or neither and says why (the same test; `MemberOverride.Set` says whether it wrote).
- The Properties' display names used "²": the shader file is plain ASCII now (`^2`; the step-for-step test checks it).
- Checked and fine: URP 17 takes a camera's request the frame it is made; the draw order (the colour copy after the
  sky, the depth copy before see-through things, queue 2501 the first see-through draw); the column's winding with
  `Cull Front`; the shader's sums on reversed depth and either way up; one variant; SRP Batcher layout; no NaN paths.
- Left for the editor: whether URP's Render Graph shows the copy passes only while it shows; whether screen-space
  decals are drawn before the copy (see "Not done"); FXC's compile for Direct3D 11; the cost and the first showing on the
  Deck.

**Deck: no blockers.**

- A pole camera filling the view is the dearest view (1.2 to 1.9 ms with the copy, twice the first placeholder): On
  Pole Cameras is the first dial to lower (the budget row). It is kept on until measured, because the pole cameras show
  the plume best.
- The seat paid full price while the bend was under half a pixel (at heat under about 0.13, on thin-air worlds and
  through the build-up): the pixel gate (above).
- The first showing of a session: the warm-up (above).
- Per frame: the setting is read only while there is heat; the conversion of URP's option is kept, not made again;
  the pipeline is checked once as a camera starts to show, not every second; no garbage per frame.
- The playtest log could not see the cost (with vsync the middle frame stays 16.7 ms): it keeps the worst of the first
  ten frames, the worst, and counts over 20 and 34 ms.
- Not applied, and why: one noise call giving both ripple directions (about a tenth of the shader; the next lever if
  the Deck asks), and URP making the copy's texture afresh at each showing (0.1 to 1 ms once a lift-off; left unless the
  Profiler shows a spike).

## What was tested

- `dotnet test tools/rules-tests` after the pass's last fixes: 3,481 tests, 3,480 passed, 0 failed, 1 skipped (the cabin
  bake check). `HeatShimmerTests` (32 tests) runs on the real ship's numbers
  (`ShipLayout`, `CameraRig`, the cabin's own exits) at the Deck's 1280 x 800: the views from the seat (eyes front and
  looking down), both pole cameras and on foot; a real lift-off on Earth, Mars and the Moon and a hover; every pixel's
  bend against four hundred steps; neighbouring pixels; the cabin (17,690 lines that end in it, none bent; 2,310 that
  leave through its glass, all bent); the steepest line the seat sees out along (11.5 degrees down); the estimate
  against every pixel at five heights; the leak guard; warming, cooling, the pause; the ripples' steps and scatter; the
  real `LaunchModel`; the column's mesh; the shader's numbers and steps against the C#; no see-through thing before it
  (every shader's queue and every queue set in code); the cameras' copies asked for only while it shows and never for
  the landing camera; the warm-up; the setting, F3 and the playtest log.
- The offline shader check (glslang, URP's headers stood in by our own, never committed): no failures.
- The runtime compiles against the reference assemblies apart from the two known `excludeLayers` errors. The editor
  step in `ProjectSetup` is not compiled in the cloud.

## Not done, and why

- **Seen in Unity.** Whether URP 17 hands this camera its copies the frame they are asked for, how the bent picture
  looks with the flames, smoke and light over it, and what it costs on the Deck: all for Matthew's machine.
- **Bent on a landing camera, the dash's small screen, in the cabin.** Kept off on purpose (above).
- **Known limits**, each small and short-lived: near a coast a bent pixel can take the seabed's colour (the sea is drawn
  after the copy); screen-space decals are most likely drawn before the colour copy, so they bend with the ground, but
  anything drawn between the copy and the shimmer's queue would be wiped inside the hot air (it writes the copy's
  colour, `Blend Off`), which the Frame Debugger should confirm; stars and particles drawn after it are not bent; the
  hot layer's floor is the ground's plane at the spot, so ground falling away from it is not bent and ground rising is
  in cooler air; in the lift's well the walls can wobble under a pixel while the air cools; through the roof window
  the sky can swim about a pixel at full heat.
- **Next levers**, if the Deck asks: On Pole Cameras off (the first dial), one noise call for both directions (about a
  tenth of the shader), four layer steps in place of six (the tests measure what that costs in accuracy).

## Playtest protocol (Deck)

A development build with the playtest log on, a 60 frames a second recording, one seed. Three sets: **A** as built;
**B** half the bend (`mostAngle` 0.008 on the Launch asset, the first guess), to learn whether the stronger one is
needed; **C** off (pause > Feel). Play them in the order A, B, C, B, A, C, so tiredness and learning fall evenly.

0. **In the editor first** (Matthew's machine): the Frame Debugger at a pad launch shows exactly one CopyColor and the
   shimmer's draw as the first see-through thing (queue 2501), the depth copy the decals already ask for and no depth
   prepass; switch to a pole camera and back (F3 says "showing for your eyes", "showing for a pole camera"); on Vulkan
   and on Direct3D 11 the bent picture is not upside down or offset, has no garbage at its edges or the window's frame,
   and the blood decals near the pad are still there.
1. **Is it read as heat?** Per set: 10 lift-offs from Earth (half with the camera shake off), 5 landings on Earth,
   3 on Titan or Venus, 3 on Mars and 2 on the Moon; sit 5 s in the seat after each landing; one lift-off watched from
   each pole camera. After each, ask "Did anything in the picture change?" and count the answers that name heat or haze
   against glitch, jitter or dizziness. The log's HEAT SHIMMER section gives each showing's seconds over half a pixel,
   the shake, lift-off or landing, and any setting change. Pass: in the weaker of A and B heat or haze is named
   unprompted most times; nobody calls it a glitch or turns it off; the Moon shows nothing.
2. **Does it make landing harder?** Per set, 5 landings on Earth ending on a pole camera and 5 on the landing camera:
   no more hard landings with it on.
3. **Bad frames?** Step through the recording of every ignition and every switch to a pole camera: no blank or stale
   frame, the window's frame never moves, no two lift-offs ripple alike.
4. **What does it cost?** Deck Performance overlay at level 4 with the GPU clock held at 1600 MHz: the GPU share at a
   seat lift-off with A and with C on the same seed, then the same from a pole camera. The Profiler on a session's first
   lift-off and its second: frame time, `Shader.CreateGPUProgram`, `RenderTexture.Create`, and `HeatShimmerFx.LateUpdate`
   making 0 B of garbage. The log's frames: the warm-up's worst frame, each showing's worst of its first ten, the worst,
   and the counts over 20 and 34 ms. Pass: within the budget row (seat 0.6 to 1.3 ms with the copy, pole camera 1.2 to
   1.9 ms); a pole camera over it is answered by unticking On Pole Cameras first.
