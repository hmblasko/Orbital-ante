# Sounds the game asked for but never had (Ralph loop pass 16, 3 Dec 2026)

Line 3 of the scorecard (strong aesthetics) has stood at 6 since pass 0, held there by things the cloud cannot do (the
guns wait on Matthew's downloads, the seat view on PR 72's card, and nothing of the realism passes has been seen in
Unity). Gap 14 listed what is left for it in the cloud, the first piece being the Ambusher's tunnelling sound: the worm
could be seen coming, by its heap, but not heard.

Before building that sound this pass asked a wider question: does every sound the game asks for exist? The game's audio
plays nothing, and says nothing, for a name its manifest does not have (`AudioDirector.PlayInternal` returns false), so
a missing sound is silent in play and invisible in the code. A rule test now reads every sound name in the game's code
and looks each one up. It found three holes:

- **creature pieces that came off in silence.** The Blind stalker, the Drifting maw, the Pack biter and the Ambusher
  asked for `gore.pop.limb`, which was never made: the stalker's legs and tail, the maw's fins, tail and jaw and the
  biter's fins and jaw came off without a sound (the Ambusher's jaw fell back to a torso's pop);
- **the prize envelope had no sounds of its own.** Its thirteen cues fell back to other sounds or to nothing: the run's
  sealed envelope played the discovery phrase, the nine stars the point tick, the seal menu clicks, and the envelope
  straining, its flap and the card sliding out made no sound at all; the reveal was the loot jingle for the rarity, with
  nothing for the kind of prize (Part B section 14 asks for "distinct reward sounds for art, cosmetics, ammo and new
  weapons");
- **the worm tunnelling** (gap 14).

This pass makes all of them, from code, measured by `tools/audio/qa.py` and held by rule tests, and then puts right what
the three reviews found (see "Reviews"). **Nothing here has been heard: every number below is a measurement of the files,
not a listening result, and nothing has been run in Unity.**

## What changed

| | |
|---|---|
| Problem | Sounds the code names that were never made play nothing (`gore.pop.limb`, the envelope's thirteen cues); the worm tunnelling after the player makes no sound, so it is noticed only by someone looking at its heap. |
| Hypothesis | If every named sound exists, pieces coming off creatures read as they do on people (the pop is half of the dismemberment's feedback), the envelope's opening builds to its prize in sounds of its own and says what kind of prize it is, and a tunnelling worm is heard coming from where it starts after the player, so the player can turn, stop or step off its line before it comes up. |
| Principle | **Legible risk and reward (5)** and **learnable challenge (3):** the worm's approach is announced in sound as well as sight, by one rule (heard while it moves under the ground, silent while it waits; as it comes up its grind falls away quickly so its own heave, the tell, is heard clear). **Manage cognitive load (7):** one tunnelling sound however many worms. **Ethical design (9):** every envelope builds up the same, to the frame and the sound, until the seal cracks; only then, with the prize already fixed and saved, do the crack's colour and the reveal say its rarity; no near miss, nothing staged on chance. |
| Smallest test | `SoundCoverageTests.cs` (8 tests), `TunnelSoundTests.cs` (13), one in `PlaytestLogTests`, eight new in `EnvelopeLookTests` (20 in all); `tools/audio/qa.py`'s sections "The prize envelope" (with every kind of prize over every reveal) and "The worm tunnelling". |
| Acceptance (offline, met) | Every sound name in the code is in the manifest (the test reads more than 100 names); every envelope cue exists for every rarity and kind of prize; every envelope looks and sounds the same until its seal cracks; the kind of prize stands clear of every reveal at its cue; the audio QA passes with no failure (its eight older warnings stand, see below); the worm's sound is at full level all the way it tunnels to someone, from at least 2 s before it comes up, silent while it waits and waits under the ground, and under a quarter of its level 0.1 s into its rise; all the rule tests pass and the runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## 1. Every sound the game names is made

`Tests/EditMode/SoundCoverageTests.cs` reads every quoted name in a sound family (`creature.`, `envelope.`, `gore.`,
`hit.`, `melee.`, `reward.`, `ui.` and the rest) in the game's runtime and editor code, leaves out comments, `StartsWith`
prefixes and names of seeded number streams, and looks each one up in `Resources/Audio/audio_manifest.json`. A name
put together from parts (`"reward.tier" + rung`, `"gore.pop." + size`) must be listed in `BuiltFrom` with a test of its
own that builds every name it can make: the gun ladder's four fanfares, the showcase's pops, every envelope cue for every
rarity and kind of prize, every melee sound for every weapon that can ask for it, and every hit's ding. A new built name
without such a test fails `EveryNameTheCodeBuilds_HasATestThatBuildsItsNames`.

## 2. Creature pieces pop

The four creatures now ask for a person's pop of the piece's size (`gore.pop.small`, `.medium`, `.big`, as a hand, a
forearm and a thigh): a fish's fin or a gill as a hand's; a leg, a small fish's tail fin or its jaw as a forearm's; a
shark's fins, tail or jaw, or a length of the stalker's tail, as a thigh's. Rule test
`ACreaturesPiece_PopsLikeAPersonsPieceOfItsSize`. The walkers, the Roller, the Cave hunter and the Screamer already did.

## 3. The prize envelope's own sounds

`tools/audio/sfx/envelope.py`, eighteen designs in two families that never mix:

- **paper, wax and card are dry foley**, with no note in them, so they are never taken for a reward or a warning, and
  none rings like the ante clock's wood (measured at 979, 1629 and 640 Hz: all under 10, the rule the creature warnings
  keep): the envelope straining in the hands (three variants, louder each time while the seal holds), the wax seal
  cracking (two) and breaking, the flap swinging open, the card sliding out;
- **the stars and the reveals are musical**, in D, on the theme's notes, like every reward. The nine stars climb the D
  major pentatonic, the point ticks' ladder. Each reveal has a palette no other reward uses (a music box doubled by
  glass, with the gold foil's glint), and grows with the rarity:

| Reveal | What it is | Length | As played | Nearest other reward |
|---|---|---|---|---|
| Common | the music box's two notes (A, D) | 1.4 s | -27.4 LUFS | 5.2 (the points rack's end) |
| Uncommon | the ante cell (A, B, D) high on music box and glass, answered by a glass fifth | 1.8 s | -26.1 | 8.0 (the same) |
| Rare | a harp up the pentatonic into the cell's top, over a glass chord, with points of light | 2.4 s | -23.2 | 4.0 (target met) |
| Exotic | the harp's run, then the music box and glass turning over the top (A, F#, B, A), doubled an octave down on the harp, a low D and a choir's breath | 3.0 s | -20.4 | 3.3 (the third gun-ladder fanfare) |
| Legendary | brass swelling under a struck low drum, the harp, the theme's first phrase on music box, glass, harp and glockenspiel over a D major ninth, a choir and a cymbal | 3.8 s | -19.1 | 6.0 (the fourth fanfare) |
| Celestial | a glass chord struck high with the flash, the air drawn in, a choir opening on D with the theme's sharpened fourth leaning up and resolving, the cell high on glass, a ring of light circling twice | 4.8 s | -16.8 | 6.3 (the third fanfare) |

  Each rarer reveal is longer than the one below and at least 1 LU louder as played, and each, with the run's envelope,
  measures at least 2.5 from every other reward on the gunshots' measure of difference (the last column), so a prize is
  never taken for a kill, a cleared ante or the target (`qa.py` checks all three).
- **after the reveal, the kind of prize** (0.28 s later): cloth and a clip fastening for something to wear, a gun case's
  two latches and its lid for a skin, a motor whirring up and a part locking home for an upgrade, a spray can's bead and
  a hiss for paint, a canvas set on its hook for a painting. It plays louder over a louder reveal, by as much as that
  reveal is louder as played than a common one (`EnvelopeScene.KindLiftDb`: 0, 1.3, 4.2, 7.0, 8.3 and 10.6 dB), so it
  is as clear over a Celestial's as over a Common's. `qa.py` keeps a copy of the lifts, checks they still follow the
  reveals, and plays every kind over every reveal at its cue: in the kind's own main octave bands it stands at least
  6 dB over the reveal everywhere (the closest, a cosmetic over a common reveal, 8.9 dB), and above 200 Hz it is never
  more than 6 dB under it (the closest, paint over a Celestial, 4.9 dB under). The rule test
  `TheKindOfPrize_IsLiftedOverEachReveal_ByTheNumbersQaChecks` holds the game's lifts to the copy.

How the screen plays them:

- **every envelope builds up the same.** The nine stars, then 1.0 s of strain (`EnvelopeScene.Anticipation`) with the
  same shake (`ShakeStrength`) and three rattles, then the crack, whatever the prize: every frame and every cue up to
  the crack is the same for every rarity apart from the card hidden inside (rule test
  `EveryPrize_BuildsUpTheSame_UntilTheSealCracks`). Before this pass a rarer prize strained longer and shook harder (since
  16 Nov), and with sounds that would have been heard: a Legendary was a Celestial's build-up one rattle short.
- `Items/EnvelopeScene.Cues` plays them, each with the sound it used before as its fallback, played only when the game
  does not have the envelope's own (`EnvelopeScene.SoundFor`, asked with `AudioDirector.Has`): a sound refused for a
  moment (its cooldown, no voice free) stays silent, never replaced by another reward.
- **a press that skips the build-up** (`EnvelopeScene.Skip`) drops the build-up's sounds and plays the reveal as the
  result shows and its kind 0.28 s after; a press just after the reveal leaves its kind the wait it had left, so the two
  are never heard in one frame.
- **loaded when needed.** The six reveals and five kinds (3.7 MB unpacked) are left out of the start-up warm-up
  (`AudioManifest.WarmsAtStart`); the screen loads its show's two as it opens (`AudioDirector.Warm`), seconds before
  they play. The envelope's tonal files (the stars, the reveals, the run's envelope) are kept uncompressed on import
  (`AudioImportRules.EnvelopeTonal`), like the rewards; the foley takes ADPCM.
- **to hear them** (editor and development builds): F6 on the Collection page shows the next reveal of every rarity
  with every kind of prize an envelope can give at it, 27 in all, the Celestials with each effect in turn on the next
  rounds (`EnvelopeScene.PreviewSteps`, `EnvelopeDirector.HearReveal`). Nothing is won or saved, and the reveal says so
  ("Preview only: nothing was added to your collection."). A Celestial is one envelope in two hundred, so without it the
  top reveal could not be judged.

## 4. The worm heard coming

**The sound** (`creature.ambusher.tunnel`, `tools/audio/sfx/creature.py`): a 2.4 s loop of the sand churning over its
back: a seethe of grains, sand pouring off its back, the ground giving in small crunches, and six slow heaves over the
loop (its body's waves, two and a half a second, so the loop's seam falls in step), over a low rumble. It is the ground,
never wood or a tone (rings at 979 / 1629 / 640 Hz: 6 / 7 / 4), and 59% of it lies between 250 Hz and 1.75 kHz, which both
the Deck's speakers and Mars's thin air keep (`AcousticsModel`); 21% is the rumble under 250 Hz, for headphones. At full
level and within 10 m it plays at about -24 LUFS; further off it is about half as loud for each doubling of the distance
and silent from 60 m: about 9 dB down at 26 m, where it starts after someone walking.

**The rules** (`Creatures/TunnelSound.cs`, plain C#):

- heard only while it tunnels; silent lying in wait and while it waits under the ground; as it comes up its grind falls
  away over `RiseFadeOut` (0.12 s, under a quarter of its level a tenth of a second in), so its own heave, the tell to
  look down, is heard clear;
- its level follows how fast it moves under the ground, from `Least` (0.45) held still (refused at the edge of its sand,
  or turning) to 1 at its pace (4.2 m/s); it rises over `FadeIn` (0.25 s) and falls over `FadeOut` (0.35 s), so it never
  clicks on or off; its pitch rises a little with its speed, 0.92 to 1.06;
- one sound however many worms tunnel (two land creatures can be awake): it goes to the one nearest the listener and
  moves to another only once that one is `SwitchNearer` (2 m) nearer, and only once that one's own fade-in has come up
  to the level being heard (`TunnelSound.Takes`), so two worms passing never flick it back and forth and the grind never
  dips as it changes worm.

**The wiring** (`Creatures/Ambusher.cs`): `HearTunnel` every frame after its move, from the move it really made (in the
practice range a move was never counted: it is now); `QuietTunnel` in `OnDisable` (put away or killed); the static voice
forgotten at a new world (`ResetStatics`). `AudioDirector.ListenerAt` says where the listener is. The dial
`AmbusherRules.tunnelHeard` (on the CreatureConfig asset, on by default) turns it off for the comparison in the protocol.

**Every looping sound in the world** (`AudioDirector.SetLoop`, from the reviews): a loop placed in the world now falls
off with distance exactly as the one-shots do and is silent past its far distance (it used Unity's default roll-off,
which stops getting quieter at the far distance, so a worm tunnelling after a soldier 100 m off would have been a faint
grind in the helmet); and a loop asked to fade out with nothing to follow fades out where it was
(`MixMath.LoopKeepsPlace`), never in the player's head at full strength (a worm put away while it tunnelled, the
Screamer's scream ending).

**The log** (development builds): each worm counts its runs tunnelling after the player and what came of them, and
whether the sound was on: "tunnelled after you 3 times (heard): came up at you in 2 (then bit you 1 time, missed 1),
lost you in 1, you looked its way first in 2". A look its way (within 30 degrees along the ground, within 30 m) is
counted the moment it happens, and the bite or miss is that of the strike that follows the run.

## Reviews

Three reviews read the pass (unity-reviewer, game-designer, deck-performance; their findings in short):

| Finding | What was done |
|---|---|
| Loops in the world never fall silent with distance (Unity's default roll-off) (Unity, design) | Loops take the one-shots' roll-off (above) |
| A fade-out with no place jumps into the helmet (Unity, design, Deck) | `MixMath.LoopKeepsPlace` (above) |
| The grind dips as it changes worm (Unity) | `TunnelSound.Takes` (above) |
| A refused envelope sound plays its fallback instead (Unity) | `EnvelopeScene.SoundFor` with `AudioDirector.Has` |
| A skip plays the reveal and its kind in one frame (Unity, design) | `EnvelopeScene.Skip` |
| The envelope's sounds stay in memory all session (Unity, Deck) | The reveals and kinds load as a show opens; at the start 1.28 MiB, not 4.94 |
| The log counts a look its way only as a run ends, and never says whether the sound was on (Unity, design, Deck) | Counted at once; the dial, the run's end and the strike after it are logged |
| A rarer prize builds up longer and shakes harder: a near miss on a chance result (design, rule 9) | Every prize builds up the same until the crack |
| The tunnelling is heard only in the last few metres, when the rise already warns (design) | Full level to 10 m (from 4) and 6 dB louder; it gives way to the rise's heave within 0.12 s |
| The kind of prize is lost under the rarer reveals (design) | Lifted per rarity, checked by `qa.py` |
| The Celestial's reveal is near silent as the flash goes off (design) | A glass chord struck with the flash |
| The Exotic reveal's figure is the gun ladder's new-gun fanfare on the same vibraphone (design) | Music box, glass and harp; no vibraphone in any reveal |
| The envelope protocol cannot be run: F8 rolls by the printed odds (design) | The F6 preview |
| Write the foley, kind and star sounds in mono, saving 0.76 MiB (Deck, optional) | Not done: with the reveals and kinds loaded only when needed the saving is small, and the paper and wax are placed in stereo on purpose |

Each fix is held by a rule test (`TunnelSoundTests`, `EnvelopeLookTests`, `PlaytestLogTests`).

## What was tested

- `dotnet test tools/rules-tests`: see the scorecard for the count after the pass's last fixes. The rules project had
  been leaving the envelope's test file out of the cloud run without a word, because a string in one of its checks
  named the engine's namespace, which the project takes as the mark of a Unity file. With the string rewritten its 20
  tests (eight of them new) ran and pass; CLAUDE.md ("Verifying without the editor") now says how to check that new
  tests really ran.
- The new tests run the worm's real brain (`AmbusherBrain`) on flat ground: someone standing 15 m off (it waits, goes
  under, tunnels and comes up short of them: the sound is at over 0.9 all the way it tunnels, for at least 2 s before it
  comes up, and 0 while it waits); someone walking past (never under `Least` while it tunnels); held at the edge of its
  sand (it still grinds, quieter); no frame's change bigger than its fade allows; under a quarter of its level 0.1 s into
  its rise; one voice for two worms passing each other with ±0.9 m of jitter (exactly two hand-overs, never a dip).
- The envelope's tests draw every frame of every rarity's reveal up to the crack and compare them, and play every skip.
- `tools/audio/qa.py`: PASS, 0 failed checks, 8 warnings (all eight older than this pass: sounds mostly under 250 Hz,
  see below).
- The runtime compiles against the reference assemblies apart from the two known `excludeLayers` errors. The editor
  script (`AudioImportRules`) is not compiled in the cloud.

## Not done, and why

- **The eight older warnings** (Focus going in, the butterfly knife's takedown, a melee hit on a wall, the laser sword
  coming ready, the two landings, the two engine ignitions: most of their energy under 250 Hz). This pass tried the two
  worst (the takedown and the wall knock) and measured them before and after through a 250 Hz high-pass: they already
  had their upper parts at about -22 and -20 dB as played, and the changes moved that by under 2 dB, so they were put
  back. Whether they carry on the Deck's own speakers is a listening question for the Deck.
- **The rest of gap 14** is pictures, not sound: the worm's heap taking the ground's colour, the ground shader's stones
  left off the sand, the worm's far copy brought to about 4,800 triangles. And Part B Milestone 8's heat shimmer at
  launch (`LaunchModel` works out how much; nothing draws it). They stay on the scorecard for a later pass.

## Playtest protocol (Deck)

Record the screen with sound; play with the Deck's own speakers first, then headphones. A development build keeps the
playtest log (`Logs/Playtest`, F3 shows where).

1. **The worm heard coming.** On Mars's dune country (`tools/terrain_view sand mars` finds the edge of its sand), stand
   on the rock 10 to 20 m from a worm's sand, then walk across it, as a player would. Play sessions in turn with
   `tunnelHeard` on and off (CreatureConfig > ambusher), on, off, on, off, so that learning the worm does not favour
   either. From each run's log, for each worm: "tunnelled after you N times (heard / tunnelling sound off): came up at
   you in A (then bit you B, missed C), lost you in D, you looked its way first in E". Acceptance: with the sound on,
   fewer bites for each run that came up at you than with it off, and more runs where you looked its way first; but
   not none, so the worm still catches someone who ignores it. On the speakers, the grind is heard over the wind from
   where it starts after you (about 26 m), its heave is heard clear as it comes up, and it is never taken for the clock
   or a reward.
2. **Pieces popping.** In the practice range, shoot the legs and tail off a Blind stalker and the fins and jaw off a
   Drifting maw and a Pack biter: each piece should pop like a person's piece of its size.
3. **The envelope.** On the Collection page press F6 again and again (development builds): every rarity with every kind
   of prize, 27 reveals, then the Celestials again with the next effect. Acceptance: every build-up sounds the same until
   the crack; the rattle and seal never sound like the ante clock or a warning; a rarer reveal always sounds bigger; a
   skin, an upgrade, a paint, a painting and something to wear can be told apart with the eyes closed over every
   reveal, a Celestial's too; a press during the build-up still plays the reveal and then its kind, never both at once.
