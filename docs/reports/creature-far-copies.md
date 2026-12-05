# Every creature's far copy (Ralph loop pass 19, 4 Dec 2026)

Why now: the Ralph loop (Matthew, 27 Nov 2026) asks for strong aesthetics among its six lines, and on 27 Nov Matthew
handed the loop's choices to Claude ("You make the executive decisions"). Line 3 of the scorecard (strong aesthetics)
has stood at 6 since pass 0, held there by things the cloud cannot do (the guns wait on Matthew's downloads, the seat
view on PR 72's card, and nothing of the realism passes has been seen in Unity). Pass 18 cut the worm's far copy again
and found the same fault in others (scorecard gap 16): building every kind's far copy again, the Sprinter's and the
Roller's cut bottomed out at its least share, the Sprinter's abdomen came out at 40 triangles and its jaws at 40, and
the Roller's pictures were stretched in zigzags across its head's rim and plates. A far copy is what a creature is
first seen as: every creature in the game is shown as its far copy from 21 to 34 m out (13 m for the Pack biter), which
is where a creature is spotted and judged. Gap 16 was the last piece of line 3 the cloud could build.

This pass measures every creature's far copy against its full model six ways, from where the game first shows it,
cuts all nine again by a new method that keeps every shape within the same distance of itself, and holds them to it
with rule tests. **Nothing here has been seen in Unity or on a Deck: the measures are taken from the model files and
the game's own pictures, and the pictures in this report are Blender's, drawn with the game's pictures, not its
shader.**

## What changed

| | |
|---|---|
| Problem | Five of the nine far copies were cruder than they needed to be, each in its own way: the Roller's segments 50 mm off the full model's surface (a pixel where it changes), its head and plates with their pictures laid in zigzags (17.7% and 48.6% of them stretched or squeezed over twofold), so its colours there were 0.27 and 0.40 off; the Cave hunter over the far copies' budget (5,121 triangles as drawn) and its lengths' pictures stretched (20.5%); hard lines of light down legs, feet, fangs and a fin that are smooth on the full models (the Strider's feet 6.2 metres of them a square metre, the Cave hunter's tail legs 6.0); the Strider's limbs and claws 0.11 to 0.20 of their width off the full model; the Pack biter's jaw 16 mm off (0.73 of a pixel where it changes); the Screamer's over the share a far copy may keep. The old way cut every rounded shape of a creature by one share of its triangles, so thin limbs were cut as hard as bodies, and small shapes were either kept whole (taking the budget) or crumpled; a far copy rebuilt by itself took its places on the pictures from a fresh unwrap that does not match the baked pictures. |
| Hypothesis | If every shape keeps the fewest triangles that leave it within the same small share of its piece's width of itself, the far copy spends its triangles where the shape needs them (a thin leg keeps its round, a big body loses its flat stretches), and it reads as the same animal where it changes: no pop of shape, colour or light as a creature comes nearer or goes away. |
| Principle | Part B section 3 ("simple doesn't mean cheap ... colours/lighting should keep the world interesting") and the realism direction of 14 Nov 2026 (not "cartoony goofy and blocky"); Matthew, 26 Nov 2026: the aliens must not look "blocky and cheaply made in blender". **Legible risk and reward (5):** a creature is read from its far copy first (its kind, its armour, where it is turned), so the far copy must be the animal. The Deck's budget (Part B section 2): the far copies stay at the budget's 4,800 triangles as drawn and save corners as well as triangles. |
| Smallest test | `CreatureFarCopyTests` (56 cases, nine kinds): triangles and corners as drawn under the budget; the surface both ways within a tenth of each piece's half-width and half a pixel where it changes, at the size the piece is drawn; no hard lines of light the full model does not draw; each side of a thin shape lit as that side; the pictures laid at the full model's size; the same colours as seen where it changes; every creature class changing over where the tests judge it (`CreatureDetail`); and a Pack biter asking for its turn only where it is drawn in full. `DetailRuleTests`: the full places go to what is drawn largest. Pictures from Blender with the game's pictures. |
| Acceptance (offline, met) | All 56 pass on the new far copies; 31 fail on the far copies as they were (pass 18's; nine of those because each carried the wound pieces it never draws), and the worm's far copy before pass 18 fails 4 of the 5 kinds of check it was first run through. Every far copy is 27 to 30% of its full model's triangles as drawn (1,641 to 4,772) and 19 to 43% of its corners (was up to 58%); every piece's surface lies within 0.32 of a pixel of the full model's where it changes, both ways, at the size it is drawn (95th per cent by area; was up to 1.03); no piece of any far copy draws more hard lines of light than its full model's (pass 18's drew up to 6.2 metres a square metre more); at most 0.2% of a far copy is lit from its other side (a draft of this pass lit 38% and 52% of the Screamer's wings so); at most 1.6% has its pictures stretched over twofold (was up to 48.6%); its colours are within 0.141 of the full model's as seen where it changes, 0.036 on average (was up to 0.398). Seen from inside: 0.00% for every kind (no holes). All the rule tests pass and the runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

Pictures (Blender, not Unity screenshots), in `/mnt/project-files/orbital-ante/ralph/pass19/`: `roller.png`,
`sprinter.png`, `hunter.png` and `strider.png`, each the full model, the far copy as it was and the new far copy side by
side, from 4.4 to 6 m: far closer than the copy is ever shown by distance, so every facet shows. Blender draws them
with its own shading, not the files' (the wing fix of the design review shows in the tests, not in a picture).

## 1. What the old far copies got wrong

Measured with the tests below on the far copies as they were after pass 18 (14 of 46 checks fail):

| Kind | What fails |
|---|---|
| Strider | Hard lines of light down its feet (6.2 m a square metre, none on the full model); its limbs and claws 0.11 to 0.20 of their half-width off the full model (its forearm 20 mm) |
| Sprinter | Nothing: its abdomen of 40 triangles is 24 mm off (0.07 of its half-width, 0.48 of a pixel where it changes), just inside both limits. It was cut again with the rest, and is now 108 triangles and 7.6 mm off (0.16 of a pixel) |
| Roller | Its segments 50 mm off (0.17, a pixel), its head 41 mm and tail 36 mm; its head's and plates' pictures laid in zigzags (17.7% and 48.6% stretched or squeezed over twofold), so their colours 0.27 and 0.40 off; hard lines of light down its legs (3.4 m a square metre) |
| Cave hunter | 5,121 triangles as drawn, over the 4,800 a far copy may have; its fangs and feelers cut to 16 triangles (0.21 to 0.33 of their half-width off); hard lines down its fangs and tail legs (2.3 and 6.0 m a square metre); its lengths' and feelers' pictures stretched (20.5% and 16.5%), so its lengths' colours 0.24 off |
| Screamer | 3,594 triangles as drawn, 32% of its full model's (a far copy keeps at most 31%) |
| Ambusher | Nothing since pass 18 (its far copy before pass 18 fails 4 of the 5 kinds of check) |
| Stalker, Drifting maw | Nothing |
| Pack biter | Its jaw 16 mm off where it is first shown (0.16 of its half-width, 0.73 of a pixel); hard lines of light down its back fin (3.1 m a square metre) |

Three causes:

- **One share for every shape.** `oa.thin` cut every rounded shape of a creature by the same share of its triangles,
  found by halving until the piece fitted its budget. A leg of a few hundred triangles was cut as hard as a body of
  thousands, so the legs and claws came out hexagonal while the bulky shapes kept more than they needed; and small
  shapes were either kept whole (taking the budget from the body: the Sprinter's and the worm's) or, when thinned,
  crumpled with dark creases.
- **Hard lines where a thinned shape lost its shading.** A thinned shape took new corner normals from its new faces,
  which split the light along some of its edges (the lines above).
- **Pictures read from the wrong places.** A far copy built by itself (`--far-only`, `--reuse`) took its places on the
  pictures from a fresh unwrap of the low model, and Blender's unwrap does not lay the patches out the same way every
  run, so a patch could be laid on the far copy where the pictures hold another (the Roller's head and plates, the Cave
  hunter's lengths).

## 2. How a far copy is cut now (`tools/blender/oa_blender.py`, `build_creatures.py`)

`oa.thin(..., fit=True)` cuts each shape by the surface it must keep rather than all by one share. For each shape it
tries shares of its triangles from 0.8 down (`_cuts`) and measures how far each cut lies from the shape itself (the
95th per cent of the distance, both ways, as the tests measure it, `_off`); then it finds by halving the smallest
error, as a share of the piece's half-width (`_half_width`), whose cuts fit the far copy's allowance as drawn, and
gives every shape the fewest triangles that keep it within that error (`_thin_to_fit`). The same error for every shape
is the fairest way to spend a fixed allowance: no shape is left visibly cruder than the rest. What the halving leaves
unspent (a cut is a step, so the shapes seldom add up to the allowance exactly) then goes, a step at a time, to the
shape furthest off whose next finer cut still fits, counted as many times as that shape is drawn (`_thin_to_fit`'s
last loop; the Cave hunter's head, which the first cut left boxy at 110 triangles, takes 132 this way). A shape is
never cut below `FAR_LEAST` (8) triangles.

The allowance is `FAR_SHARE` (0.30) of the full model's triangles as drawn, never more than `FAR_MOST` (4,800, the
budget's figure for a far copy, the same as a person's). "As drawn" counts each piece as many times as the game draws
it (`DRAWN`: a Strider's leg is one mesh drawn eight times, a Cave hunter's length sixteen, its leg thirty-two), and the
wound pieces not at all (`WOUND`: the stump is drawn only where something has come off, the meat only when the body
bursts, and they always wear the full model's mesh, so the far copy leaves them out).

The error each kind came out at (a share of each piece's half-width): the Drifting maw 0.010, the Pack biter 0.013,
the Stalker 0.024, the Screamer 0.026, the Sprinter 0.027, the Ambusher 0.029, the Roller 0.038, the Strider 0.045 and
the Cave hunter 0.085 (it has the most pieces drawn many times, and was already lean in full).

The rest of the method:

- **Shading carried over, a stretch of faces at a time.** A thinned shape takes the full shape's light at each
  corner's place (`_carry_pictures`, `shading=True`): its light is the full model's, so it draws no line of light the
  full model does not, and a small shape no longer crumples into dark creases, so every shape can be cut (`whole=0`).
  At each corner, the faces that share an edge and face the same side are one stretch, and each stretch takes the
  light of the full surface at that place that faces most its way; where that light is more than a crease off the
  stretch's own facing, it looks a little further for the full surface that faces within a crease of it and takes
  that light if the two turn apart (a fold). So where a thin wing's rim meets its membrane, the membrane is lit as the
  membrane and the rim as the rim. Until the design review the light was taken a corner at a time, and the rim's
  sideways light was carried onto 38% of the Screamer's fore wing and 52% of its hind wing; the same fault made the
  Cave hunter's legs draw 5.4 metres of hard lines a square metre where the full model draws none (the Unity review).
- **Pictures from the model they were baked for.** A far copy built by itself takes every triangle's places on the
  pictures from the full model's file, which the pictures were baked with (`oa.pictures_from`), never from a fresh
  unwrap; the thinned shape then carries them over corner by corner as it does the shading.
- **No wounds.** The stump and the meat are drawn from the full model wherever they show
  (`ModelLibrary.PartMesh(XLayout.Model, ...)`), and `ModelDetail` leaves a piece with no far mesh alone, so a far copy
  carries none of them (until this pass every far copy carried both, unused; the Deck review's finding).
- **Fittings dropped by size where they are first seen** (`FAR_DROP`): under 50 mm across (about a pixel at 24 m), and
  for the Pack biter, which changes over nearer, under 25 mm (a pixel at 12.7 m is 27 mm).
- **`FAR_HOW` is empty.** It still gives a kind its own share and least triangles if one ever needs more than
  `FAR_SHARE`, but none does now: the per-kind shares that pass 18 and earlier set (the Roller 0.20, the Sprinter 0.40,
  the worm 0.365, the Stalker 0.30, each with a list of small shapes to thin) are gone, because the fit gives every
  kind the same treatment. The pass asked for the Roller and the Sprinter to be cut again through `FAR_HOW`; the
  better fix was the method, so every kind was cut again.

Rebuild the far copies alone (about two minutes for all nine; the full models and their pictures are untouched):
`blender -b -P tools/blender/build_creatures.py -- --game --only Strider,Sprinter,Roller,Hunter,Screamer,Ambusher,Stalker,Maw,Biter --far-only`.
It needs the full model files and their pictures in place (it reads the places on the pictures from the full model).

## 3. Where a far copy is judged from (`Creatures/CreatureDetail.cs`, `Look/DetailRule.cs`)

Each creature class handed `ModelDetail.Attach` its own range written out in place (the Strider 1.6 of a body's 24 m,
the Sprinter, Roller and Cave hunter 1.1, the Pack biter 0.5, the rest 1). They are now one function,
`CreatureDetail.RangeOf(model)`, so the rule tests judge each far copy from exactly where the game first shows it:
the range shortened for a body over 16,000 triangles (`DetailRule.RangeFor`), less the 12% slack the game keeps before
it changes back (`DetailRule.Far`). That is 33.6 m for the Strider (a pixel on the Deck's screen is 70 mm there),
23.2 m for the Sprinter, the Roller and the Cave hunter (49 mm), 21.1 m for the Screamer, the Ambusher, the Stalker and
the Drifting maw (44 mm) and 12.7 m for the Pack biter (27 mm). The rule test
`EveryCreatureClass_ChangesToItsFarCopy_WhereTheTestsJudgeIt` reads the eight classes' code and fails if one hands
`ModelDetail` anything else.

Two changes from the design review:

- **The Pack biter comes back to its full model before it can take its turn.** At half a body's range it came back at
  10.6 m, but a fish asks for its turn to strike from 1.5 times the ring's radius, 11.25 m, so its warning (the jaws
  flared, the silver flank rolled to the light) could be shown on its far copy. Its range is now 0.6 of a body's (full
  again within 12.7 m), the bid's reach is named (`BiterBrain.BidWithin`), and the rule test
  `APackBiter_AsksForItsTurnOnlyWhereItIsDrawnInFull` holds the one inside the other.
- **When the full places run out, they go to what is drawn largest.** `DetailRule.Pick` handed the 12 full places
  (and 180,000 triangles) out nearest first, so with eight troopers about, a Strider at 25 m, three times a trooper's
  size on screen, went to its far copy before a trooper at 20 m. It now ranks by distance over range (nearest for its
  size); bodies of one range still go nearest first, so nothing changes among the people. Rule test
  `TheFullPlaces_GoToWhatIsDrawnLargest_NotToWhatIsNearest`.

A far copy can still be shown nearer than its range when the full places are taken; see the protocol.

## 4. The measures (`Tests/EditMode/CreatureFarCopyTests.cs`)

Every measure is taken piece by piece, on the pieces the game swaps (never the wound), and by area. A pixel where the
copy changes is taken at the size the piece is drawn (`PixelIn`): the whole Strider is drawn at 1.3 times its file's
size and its legs up to 1.38, the Sprinter's hind legs at 1.3, every other creature's pieces at their size or
narrower, so a walker's pieces are held to a pixel that much smaller in their own metres (the Unity review).

1. **Triangles and corners as drawn.** At most 4,800 triangles as drawn and at most 0.31 of the full model's; fewer
   than 0.62 of its corners as drawn (corners are what the graphics card works on first; the people's far copies have
   the same limit). Every piece the game swaps is there, no wound piece is, and the far copy wears the full model's
   pictures.
2. **The surface, both ways.** Points spread over every triangle of the far copy (six a triangle) lie near the full
   model's surface (nothing sticks out: no box corners), and points spread over the full model lie near the far copy's
   (nothing cut off or flattened): the 95th per cent within a tenth of the piece's half-width and within half a pixel
   where the copy changes, whichever is less. Half a pixel is the usual limit for a change of detail nobody sees; a tenth
   of a big piece's half-width is more than that (the Drifting maw's head 78 mm, 1.8 pixels). Shapes of the full model
   too small to see where it changes (under the build's `FAR_DROP` across, or less than a pixel's area) and what can
   never be seen from outside the piece (sockets buried in the body: 24 rays from the point, none escaping) may be
   missing from the far copy.
3. **No hard lines of light.** An edge where two triangles meet and the light changes by more than 30 degrees across it
   draws a line; counted where the line is at least two pixels long between faces at least half a pixel across where
   the copy changes, and folds sharper than a right angle left out (they are outlines). The far copy may draw at most
   0.5 metres of such lines a square metre more than its full model: a line every two metres, 37 pixels apart on the
   Strider where it changes and 75 on the Pack biter (it was 2 metres until the design review asked for a bar a player
   would not see; no far piece now draws any more than its full model).
4. **Each side of a thin shape lit as that side.** A corner of a far triangle whose light is more than 70 degrees from
   the facing of its stretch of surface there, where the full model a few millimetres off is lit within 60 degrees of
   that stretch by a light more than 30 degrees from the corner's (the full model's light turns there, an edge, and
   that side's light was right there): at most 1% of a far copy's area. Where the full model's light only bends (a
   rounded fillet) the corner's light is the right one, and a thin shape cut to three sides is lit round on purpose, so
   neither is counted. The hard lines (3) never showed the wings' fault, because the light ran smoothly the wrong way.
5. **Pictures at the full model's size.** The pictures' stretch on each triangle (how many units of picture a metre)
   against the full model's at the same place: at most 3% of the far copy's area at under half or over twice (5% until
   the design review; the worst piece now is 1.6%, and Blender's runs differ a little).
6. **The same colours, as seen.** The far copy's colour at each point, from its own places on the pictures, against the
   full model's at the nearest point, both read from the colour picture at the size the Deck shows it where the copy
   changes (a box-filtered copy of the picture at 1/2 to 1/16, from the texels a pixel holds there): the 95th per cent
   of the largest of red, green and blue's difference at most 0.2, which catches a blotch (pass 18's Roller plates were
   0.40), and on average at most 0.06, which catches a piece a shade off all over (added after the design review; now
   at most 0.036, the Screamer's fore wings).

The PNG reading shared by these and `HeapLookTests` is `Tests/EditMode/TestPicture.cs`.

## 5. Before and after

As drawn, from the files (the far copies before are pass 18's; the surface at the size the piece is drawn):

| Kind | Changes over at | Triangles in full | Far before | Far now | Corners in full | Far before | Far now | Worst surface now (95th per cent) |
|---|---|---|---|---|---|---|---|---|
| Strider | 33.6 m | 16,212 | 4,285 | 4,772 | 15,265 | 5,638 | 5,545 | belly 16.1 mm, 0.30 px |
| Sprinter | 23.2 m | 10,516 | 2,934 | 3,087 | 19,059 | 3,468 | 3,588 | abdomen 7.6 mm, 0.16 px |
| Roller | 23.2 m | 15,428 | 3,920 | 4,569 | 12,212 | 5,903 | 4,593 | plate 14.3 mm, 0.29 px |
| Cave hunter | 23.2 m | 14,962 | 5,121 | 4,472 | 13,759 | 7,976 | 5,754 | lengths 15.6 mm, 0.32 px |
| Screamer | 21.1 m | 11,192 | 3,594 | 3,074 | 9,815 | 3,877 | 3,380 | body 8.1 mm, 0.18 px |
| Ambusher | 21.1 m | 15,742 | 4,656 | 4,625 | 15,000 | 6,060 | 6,444 | head 6.7 mm, 0.15 px |
| Stalker | 21.1 m | 15,868 | 4,631 | 4,525 | 13,147 | 5,037 | 4,899 | head 4.6 mm, 0.10 px |
| Drifting maw | 21.1 m | 9,232 | 2,648 | 2,551 | 6,278 | 2,181 | 2,108 | tail fin 7.9 mm, 0.18 px |
| Pack biter | 12.7 m (was 10.6) | 5,844 | 1,612 | 1,641 | 4,520 | 1,553 | 1,621 | length 2.7 mm, 0.10 px |
| All nine | | 114,996 | 33,401 | 33,316 | 109,055 | 41,693 | 37,932 | |

The nine far copies together keep about the same triangles (33,316, was 33,401) and 9% fewer corners (37,932, was
41,693): the triangles went where they were missing (the Roller's segments, the Strider's limbs, the Sprinter's
abdomen) and came off where they were not (the Cave hunter's and the Screamer's bodies). On disk they are 1,017 KB (were
1,360): the wound pieces are gone from them.

## Reviews

The three specialist reviews ran on the far copies of the first cut (the unity-reviewer partly on a tree still being
changed). What they found, and what became of it:

**Deck performance** (counted from the files; neutral on the Deck, no cap needs a new number):

- *Should-fix:* the far files kept the stump and the meat whole, though every creature draws them from its full model
  (5,120 triangles, 6,108 corners, about 0.46 MB on the graphics card and 376 KB on disk, never drawn). **Applied:** the
  far copies carry no wound piece (`WOUND` counts them as drawn 0 times and the build thins the body without them), and
  the test asserts there is none, as `ModelFileTests` does for the people.
- *Nit:* the tests made about 280 MB of small garbage and kept a 22 MB cache until the editor reloads; Unity's runner
  is slower and its collector worse. **Applied:** one search stack a thread, the samples kept as structs, and the cache
  let go once the tests are done (`[OneTimeTearDown]`). Their run time under Unity is not measured.
- Its budget row is in `docs/performance_budget.md` ("Creature far copies", with the figures of the final cut).

**Design** (game-designer):

- *Must-fix:* the Screamer's far wings were lit from their rims (38% of the fore wing, 52% of the hind wing lit more
  than 60 degrees off their own faces; every full model 0%), and no test caught it. **Applied:** the shading is carried
  over a stretch of faces at a time (section 2), and the new measure 4 holds every piece of every far copy to 1% (now at
  most 0.2%, the Strider's claw; the wings 0.0%). The reviewer's form of the test (no more corners off their face than
  the full model has, plus 1%) also counted shapes lit round on purpose; the test counts only a corner whose own side's
  light is right there in the full model.
- *Should-fix:* the cut fell hardest on pieces the player is told to read (the Strider's belly, its weak place, keeps
  9% of its triangles; the Cave hunter's head 12%); take the triangles from the legs. **Declined as a rule, partly met.**
  A share of triangles is not what is seen: the belly is a big smooth shell and lies within 16 mm of the full model
  where it changes (0.30 of a pixel at the size it is drawn), its colours within 0.125 (0.030 on average). Taking
  triangles from the legs would make the legs the crude pieces, and they are what is seen moving against the sky. The
  same error for every shape is what spends a fixed allowance fairly. The Cave hunter's head took the triangles the
  fit left over (132, 15%) and is within 0.25 of a pixel, its colours 0.087.
- *Should-fix:* bars that show a player would not see the change. **Applied:** every pixel measure at the size the
  piece is drawn; an average bar for colour (0.06) beside the 95th per cent (kept at 0.2, which catches blotches);
  hard lines down from 2 to 0.5 metres a square metre. The surface bar was already the lesser of a tenth of the
  half-width and half a pixel.
- *Should-fix:* full places went to the nearest body, so a Strider could drop to its far copy before a smaller
  trooper nearer by. **Applied:** `DetailRule.Pick` ranks by distance over range, with a rule test (section 3).
- *Nits:* the Pack biter could ask for its turn from 11.25 m but came back to its full model only at 10.6 m:
  **applied** (section 3). The stretch bar to 2%: **applied at 3%**, since the worst piece is 1.6% and Blender's runs
  differ a little. CLAUDE.md and the budget: **updated**.
- Its re-score: line 3 stays at 6 (the gun packs, PR 72 and nothing seen in Unity hold it), and after these nothing
  for line 3 is left to do in the cloud.

**Unity** (unity-reviewer):

- *Must-fix:* the Cave hunter's far legs drew 5.41 metres of hard lines a square metre where the full model draws
  none (the files of the first cut). **Fixed** by the shading carried a stretch at a time; the legs now draw none, and
  no piece of any far copy draws more than its full model.
- *Should-fix:* the budget and CLAUDE.md still gave the old figures and `FAR_HOW`'s shares. **Updated.**
- *Nit:* the pixel limits were in the model's metres though the Strider is drawn at 1.3. **Applied** (`PixelIn`: a
  pixel divided by the drawn scale, which tightens a walker's limits by up to 28%; the review wrote "multiply", which
  would loosen them).
- *Nit:* the full places can put a far copy nearer than where it changes. In the protocol (step 3); the ranking by size
  above now sends the bodies drawn smallest far first.
- *Nit:* `AssetsFolder` does not read `OA_MODELS`. **Kept:** the models and pictures are read from `OA_MODELS` when it is
  set; `AssetsFolder` only finds the game's code, which a trial build does not change.
- *Nit:* run time under Mono: not measured (the garbage fix above).
- The reviewer also checked, and found sound: the swap by piece name skips a missing far piece safely; normals and
  tangents of unit length, with no flips against the frame the bumps were baked in; 16-bit indices (the largest far
  piece has 1,052 corners); nothing Unity's NUnit 3.5 or C# 9 lacks.

## What was tested

- `dotnet test tools/rules-tests` after the pass's last fixes: 3,556 tests, 3,555 passed, 0 failed, 1 skipped (the
  cabin bake check); `CreatureFarCopyTests` again after its last bar was tightened: 56 of 56. `CreatureFarCopyTests` has 56 cases, all confirmed to run in the cloud
  project; run on pass 18's far copies (with `OA_MODELS` pointed at a folder of the old files) 31 of them fail, nine
  of those because each carried the wound pieces it never draws.
  `DetailRuleTests` has the new ranking case.
- The runtime compiles against the reference assemblies apart from the two known `excludeLayers` errors.
- Every far copy's build line says it is seen from inside 0.00% of the time (no holes).
- Pictures: Blender, drawn with the game's pictures (not its shader or the files' shading), full model, old and new far
  copy side by side.

## Not done, and why

- **Seen in Unity.** Whether a creature pops where it changes over, in the game's own light and at 1280 x 800 in
  motion: for the Deck.
- **A far copy for the wounds.** The stump and the meat always wear the full model's mesh; they are small and drawn
  only where something has come off or the body bursts, nearly always close.
- **The people's far copies** (`EnemyFar` and the other three) are cut by the old way and measured by `ModelFileTests`
  only for their triangles, corners and holes. They were judged by eye from 5 m when they were made; measuring them the
  way the creatures' are measured now is a step for the next pass that touches them (they are Matthew's Tripo models
  and Fable's work).
- **Facets as angles.** The design review of pass 18 asked for a facet check comparing the angles between neighbouring
  faces with the full model's. A facet is seen three ways, and each is measured where it is seen: as a hard line where
  the light breaks (measure 3), as light from the wrong side (measure 4) and as a corner in the outline (measure 2, in
  pixels). The angle itself is not seen while the corners carry the full model's shading, which every far copy now does.

## Playtest protocol (Deck)

A development build, one seed, the practice range with every creature laid out, then a world with land creatures
(Mars: Sprinters and Rollers) and the caves of the Moon (the Cave hunter). Two sets: **A** as built; **B** the pass 18
build, so the far copies can be compared as a whole.

1. **Does a creature pop where it changes?** Walk slowly toward each kind from 40 m (60 m for the Strider) and back,
   standing still where it changes: it goes far 12% beyond its range and comes back 12% inside it (the Strider at 43 m
   and 34 m, the Sprinter, Roller and Cave hunter at 30 m and 23 m, the other land and cave kinds at 27 m and 21 m, the
   Pack biter at 16 m and 13 m; F3 shows which bodies are full). Pass: no jump of shape, colour or light that the player
   points to in A, in at least 4 of 5 approaches for each kind; count the same in B.
2. **Is it the same animal from far off?** From 30 to 50 m, ask "What is that, and which way is it facing?" for each
   kind. Pass: named and its facing told as often in A as up close.
3. **In a crowd.** Near a camp of eight soldiers with a Strider and a Roller in view (the full places fill, so a
   creature may wear its far copy nearer than its range): note any creature that looks cruder than the rest at under
   15 m.
4. **A Screamer flying in.** Watch one fly in from 40 m in low sunlight: its wings as it crosses 27 m and 21 m. Pass:
   no flash or dark flicker on the wings as it changes, in A; in B count the same.
5. **Close up, on purpose.** Set `Full Bodies` to 0 on the Look asset (every body wears its far copy) and look at each
   kind from 5 m in the practice range: note any piece with creases of light, dark flecks or smeared pictures (the
   Cave hunter's legs, the Strider's belly, the Roller's head and plates first). Not a pass or fail: what to fix next.
6. **What does it cost?** Deck Performance overlay, GPU clock held, the practice range with every creature beyond its
   change distance: frame time in A and B (expected the same within noise: the far copies have the same triangles and
   fewer corners).
