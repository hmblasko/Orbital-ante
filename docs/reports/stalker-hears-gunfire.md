# The Blind stalker hears the camps' guns (Ralph loop pass 13, 3 Dec 2026)

Pass 10 let the creatures and the camps notice each other. Pass 11 put the Blind stalker in the worlds' cave networks
and gave it pass 10's camp rules, but blind, it noticed nobody: it only ever went for a soldier who had shot it. Pass
11's design review asked for more, "so a player can plan to lure it into a camp" (its finding 3, gap 12 on the
scorecard).

This pass lets it hear the camps' soldiers fire:

- a soldier's shot in its cave is as loud to it as the player's own shot, and heard as long;
- it goes for the nearest sound it hears, a soldier firing or the player;
- it goes on to where it last heard a gunfight that pauses;
- it bites the soldier it finds, by pass 10's rules;
- it hears only soldiers in its own cave's air;
- and, from the three reviews: it clicks only for the player, someone touching it is whom it is after, and one line
  over the crosshair names the rule the first time the player sees it happen.

So the player has a second answer to it besides keeping quiet: be quieter than someone else. Draw it with a noise, go
quiet, and let a squad's guns call it on.

**Nothing here has been run in Unity.**

## What changed

| | |
|---|---|
| Problem | In a cave the stalker went only for soldiers who had shot it. A gunfight in the next room meant nothing to an animal that hunts by ear, so a player could not set it on a camp on purpose. Gap 12 on the scorecard; pass 11's design review. |
| Hypothesis | If a gunfight in its cave is a sound it goes to, by the same sums as the player's own noise, the player can learn to use it: let it hear you, go quiet near a camp, and let the guns do the rest. A stalker's cave then asks two things of the player: keep quiet, and know who is louder than you. |
| Principle | **Agency (2):** a plan made with the world's own rules. **Learnable challenge (3):** no new rule to learn; a shot is a shot to it, whoever fires it. **Legible risk and reward (5):** a gunfight is loud to it exactly as the player's own shot is. **Varied intensity (8):** a fight between two of the game's threats that the player starts and watches. Part B section 8 (stealth) and section 10 (creatures "each with unique properties"). |
| Smallest test | `CaveEarTests.cs` (7 tests, in the same class as `CaveCreatureTests`, on the real networks), and additions to `CampFightRulesTests` (4), `CampFightWiringTests` (2), `PlaytestLogTests` (2) and `WhereToShootTests` (1). |
| Acceptance (offline, met) | All of the tests below pass. The runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## The rules

The dials are on the CreatureConfig asset, under `caves` (`CaveFieldRules`): `soldierNoise` (1.5) and the new
`soldierMemory` (6 s). How loud a shot is and how long it is heard are the suit's own `StanceRules.shotHeard` (2.0) and
`shotLoudFor` (1.5 s), on the SuitConfig asset: the numbers that already say how loud the player's own shot is to it.

1. **What it hears.** It hears a noise of 1 from 20 m (`hearRange`); with a gill shot off 0.6 of that, with both off 0.2.
   So with both gills it hears:

   | | Loudness | From |
   |---|---|---|
   | a soldier's shot, for 1.5 s after it | 2.0 | 40 m |
   | a soldier between shots | 1.5 | 30 m |
   | the player's own shot, for 1.5 s after it | 2.0 | 40 m |
   | the player on their jets | 1.6 | 32 m |
   | the player walking | 1.0 | 20 m |
   | the player crouched, sneaking, prone | 0.3, 0.2, 0.1 | 6, 4, 2 m |

   It hears in the round, through the rock between rooms, as it hears the player, but only soldiers standing in its
   cave's air. A gunfight on the ground over its roof, or outside a way in, is never heard.
2. **Whom it goes for.** Pass 10's three rules (`Quarry`), unchanged:
   - whoever hurt it last, for 8 s after each hurt;
   - at most one turn every 4 s while it can still go after the one it is after;
   - otherwise the nearest.

   For an animal that hunts by ear, "sees" now reads "hears". It may pick out the nearest soldier it hears who has fired
   in the last 1.5 s. It goes for them only if they are at least 3 m nearer than the player when it hears the player,
   and always when it does not hear the player. So the nearest sound wins.
3. **A gunfight that pauses.** After a soldier it has stopped hearing, it goes on for 6 s to where it last heard them,
   silently, as it goes on to where it last heard the player. A squad's pause between bursts (0.6 to 1.3 s) and a lone
   marksman's between shots never lose it the gunfight.
4. **Its bite and its warning.** Pass 10's rules, unchanged. Its jaws land on whoever is in them as they shut. Its
   warning at a soldier is heard and goes on the visor only once its jaws could reach the player where they stand.
5. **Back to the player.** When it turns from the soldiers back to the player, its brain forgets the soldiers' place.
   It keeps only what the player's own hit told it, as in pass 10.
6. **Its tell is the player's.** It clicks each time it takes a new place of the player's, and only then. Going for a
   soldier its gills still kick at every new place, silently. So a click always means "it has your place", gunfight or
   not (the design and Unity reviews).
7. **Touch beats every hold.** Someone against its body (inside its feel, 1.5 m) is whom it is after, whatever its hold
   (one turn every 4 s) or grudge (8 s after a soldier shot it). Only a strike already under way finishes as it began.
   So a player crouched in its path to a gunfight is bitten every time, never brushed past by a hidden timer (the design
   review).
8. **The rule, named once.** The first time it is lured off the player (a turn by ear to a soldier, not for a hurt,
   within 5 s of having the player in its ears) with the player within 40 m, one line shows over the crosshair in the
   aim lines' place: IT GOES FOR THE NEAREST SOUND · THEIRS TOO. It has the aim lines' limits: only with the new-player
   tips on, twice ever, 40 s from any other line, remembered with them and forgotten with the tips. The player sees the
   rule work first; the words confirm it (the design review).
9. **A soldier outside its cave is never heard**, even one who shoots it from outside a way in: it is judged by ear,
   and its ears are in the cave's air. Pass 11 went for any soldier who shot it within its hearing's range. Kept on
   purpose (the design review): a blind animal in a cave answers what it hears in the cave.
10. **Unchanged:** the practice range (no cave, so no ears for soldiers), the Cave hunter (it sees soldiers, pass 12)
    and the land creatures (they see, pass 10).

## How it is built

- `CampEar` (plain C#, in `Creatures/CampFightRules.cs`): how loud a soldier is now (`Loudness`), whether one fired
  lately (`FiredLately`), whether one is in earshot by the brain's own sum (`InEarshot`), how far it may notice one
  (`Reach`), whether it goes on after one (`StillAfter`, with `Memory`), and whether a turn was a lure (`Lured`,
  `LureWindow` 5 s).
- `QuarryView.NoticeRange`: how far rule 3 may notice someone. 0 keeps the sight range of pass 10; the stalker gives
  `CampEar.Reach`. `QuarryView.PlayerFelt`: the player touching it, which `Quarry.Step` takes before every other rule
  but a strike under way.
- `StalkerBrain.Hears`: whether its brain hears whoever its senses are about, the very sum its think uses for `Aware`.
  `StalkerBrain.Feels`: whether it feels them, the same sum's feel. Both asked of the player's senses every frame,
  whomever it is after.
- `LureLine` (plain C#, beside `CampEar`): the words, how near the player must be (`Within` 40 m) and its key among the
  aim lines (`AimLines.Tell`, the aim lines' limits for a line that is not a creature's).
- `MannequinCombat.LastShotAt`: when a soldier last fired, stamped just before the round flies, so a creature it hurts
  judges the hurt as a shot.
- `CampSide` (in `Creatures/CampFight.cs`): an `Ear` and `HeardIn` (is someone's place in its cave's air), set only
  for a stalker standing on a cave network. Its look four times a second listens instead of looking (`Listen`, inside
  the profiler marker `OA.Cave.Ear`): the soldier it is after is kept while it hears them or remembers them; any other
  soldier is noticed only if they fired lately and are in earshot and in its cave; one who is both hurter and quarry
  is summed once. Every shot that hurts it is judged by ear at once, a repeat shooter's too. Between looks a soldier
  picked out at the last look is let go once their shot is no longer heard, so a turn held back by its hold or a
  strike never lands on a shot it no longer hears (the Unity review). On a turn that is a lure it raises
  `CombatWorld.CreatureLured` with the player's distance.
- `Stalker`: gives the ear its dials each frame, passes "it hears the player" and "it feels the player" to the camp
  side, feeds its brain the soldier's place, as loud as their last shot while it is heard and silent while it is only
  remembered, and clicks only while the camp side says it is after the player.
- `HitMarker`: shows the lure line in the aim line's place on `CombatWorld.CreatureLured`, under `LureLine.Shows` and
  `AimLines.Tell`, and stores the aim lines' memory (`SetString` only, never a save mid-fight).
- `CaveCreatures`: hands the stalker the suit's shot numbers and `soldierMemory` as it wakes it.
- Playtest log: a turn on a soldier it heard fire is counted (`TurnsByEar`), and a fight with the camps that began
  that way says so (`BeganByEar`, "it heard a soldier fire"). Lures are counted per animal (`Lures`), with how each
  ended (`LuresOnSoldier`: its next blow landed on a soldier; `LuresBack`: it came back for the player first; or still
  on), the player's hurts by its kind within 10 s of a lure (`HurtAfterLure`) and the times the lure line showed
  (`LureLinesShown`); the report's "CREATURES AND THE CAMPS" says them in one line, counts only.

## Checked

- `dotnet test tools/rules-tests`: 3,378 tests, 3,377 passed, 0 failed, 1 skipped (the cabin bake check).
- `CaveEarTests`, on the real networks of Earth, the Moon, Mars and Ganymede (three seeds, six for the lure and the
  nearer player), with the player and the soldiers given to the test world as the game's `Stalker.Update` and
  `CampSide` take them:
  - **a gunfight in its cave:** a soldier firing bursts (0.6 s in every 2.5 s) in another room within its earshot
    (20.8 to 37.2 m off) draws it from its lair on its first look (at 0.00 s) and it bites them, 32 of 32, at 4.7 to
    10.2 s, never turning back, never in the rock, the player (quiet over its lair, outside the cave) never bitten. It
    never clicked: every new place it took on the way was taken silently;
  - **over its roof:** the same gunfight outside its cave, 8 to 28 m over its lair, is never heard (16 of 16): it lies
    still for 10 s;
  - **a short gunfight** (two bursts and over, as when the soldiers lose sight of the player): it is drawn all the same
    and bites, 32 of 32, at 4.7 to 10.2 s; 18 of them from past where it hears a soldier between shots (30 m), where
    only its memory of the last shot carries it there;
  - **a lone marksman:** one shot every 3.5 s, from 30.5 to 37.5 m, past where it hears a soldier between shots: it
    goes on to where it last heard them, never losing them between shots (one turn to them, none back), and bites,
    18 of 18, at 6.1 to 10.2 s;
  - **the lure:** it hears the player in the room next to its lair (20.1 to 37.4 m off) and comes, clicking; at 1.5 s
    they go quiet and a short gunfight (two bursts and over) starts in another room off its lair (17.9 to 37.4 m
    off). It bites a soldier, not the player, 46 of 46, at 5.4 to 9.5 s; each is counted as one lure, as the game
    counts it, and it never clicked again once it went for the soldiers. In 5 more the gunfight was out of its
    earshot by the time it began (it had come 1.5 s toward the player, away from the gunfight's room); those are not
    lures and go on as before;
  - **a player it hears nearer:** the player shooting in the room next to its lair, a gunfight further off behind it: it
    never turns to the gunfight and bites the player, 12 of 12, at 4.1 to 6.9 s;
  - **a player in its way:** the player standing still and silent on its path to a gunfight, 6.7 to 11.8 m along,
    where it is 2.5 s after it turned on the soldiers (inside its 4 s hold): it feels them, turns, clicks once and
    bites them, 32 of 32, at 3.4 s, never the soldier. The same runs without the touch rule (the hold alone, as before
    the review): it walked past every one of the 32 and bit the soldier at 4.7 to 10.2 s. So the test tells the two
    rules apart;
  - **its hearing is its brain's own sum:** `StalkerBrain.Hears` gives the same answer as its think's `Aware` for 1,800
    random places and noises, with 2, 1 and 0 gills, on the flat and through a cave.
- `CampFightRulesTests`: a soldier's shot is the player's own shot to its ears (as loud and as long, read from the
  suit's numbers), then they are as loud as a soldier; with a gill off it hears less; it goes on after a soldier for
  6 s, longer than a squad's longest pause; the nearest sound wins, a soldier it hears over a player it does not, a
  player it hears 3 m nearer over a soldier; the player touching it beats its hold and a soldier's grudge but never a
  strike under way, and keeps the player's own grudge as it was; a lure is a turn by ear to a soldier, not for a hurt,
  within 5 s of having the player in its ears; the lure line shows only within 40 m and with the tips on, in capitals,
  no longer than an aim line, under a key that is no creature's.
- `WhereToShootTests`: the lure line shares the aim lines' limits (twice ever, 40 s from any line in either order,
  remembered across sessions) and is never taken for a creature's aim line.
- `CampFightWiringTests`: the stalker hears soldiers only on a cave network (the ear is set by its footing); a soldier's
  shot is stamped before the round flies; the shot's numbers are the suit's; the camp side listens instead of looking
  when it has an ear, inside `OA.Cave.Ear`, sums one who is both hurter and quarry once, judges every hurt by ear at
  once and gives rule 3 its reach; no other creature has an ear; the click is played in one place, only while it is
  after the player; the touch reaches the rules; a candidate whose shot is no longer heard is let go between looks; the
  player in its ears is stamped before the turn; a lure raises the line's event; the line is shown with the aim lines'
  limits, stored with `SetString` only and logged; the event outlives a world's reset.
- `PlaytestLogTests`: a turn on a soldier it heard fire is counted apart from one on a soldier who shot it, and the
  fight it begins says so; lures are counted with how each ended, a hurt by its kind within 10 s of a lure is counted
  against it and one later is not, a creature that sees is never lured, the line's showings are counted, and the
  report says all of it in counts with no lure line when there was none.
- Runtime compile check (`/home/claude/cc`): clean apart from the two known `PlayerBurstFx` `excludeLayers` lines.

## Reviews

The three specialist reviews (unity-reviewer, game-designer, deck-performance) read the pass before it was committed.

**Unity review.** No certain bug; five likely ones, low to medium.

1. The tests' gunfights went on for up to a minute at nobody, but the game's soldiers fire only at what they see: a
   real lure is the player provoking a camp and then hiding, and the shooting stops within moments. **Applied:** a
   short gunfight (two bursts and over) in a test of its own, with 18 gunfights from past where it hears a soldier
   between shots, and in the lure test; both pass every case. The hide-and-wait case is now step 2 of the protocol.
2. The click went off for soldiers too. **Applied** (with the design review's 1): it clicks only while after the
   player.
3. A turn could mark a soldier as heard on a shot it no longer heard (the turn lands up to a quarter of a second after
   the look that picked them out). **Applied, another way:** between looks a soldier picked out is let go once their
   shot is no longer heard, so a turn never lands on a stale shot.
4. A soldier who shot it before was judged a quarter of a second late when they shot again. **Applied:** by ear every
   shot that hurts it is judged at once.
5. Nits (a parameter described twice, a summary on the wrong class in the test world). **Applied.**

**Design review.** The rule is right and small: "it is blind, it goes for the nearest sound, and their guns are as
loud as yours". A tactic, not a farm (no new pay). Two things to fix before the Deck, one to add, and the protocol.

1. The click no longer meant "it has your place": going for a gunfight it took a new place every second, so a lure
   was a click every second, and a player it heard nearer could take the clicks for the soldiers'. **Applied:** the
   click is the player's alone.
2. Touching it during a lure was a coin flip: its hold and grudge could carry it past a player crouched in its path.
   **Applied:** touch beats every hold and grudge (not a strike under way); the network test above bites every one.
3. Nothing named the rule. **Applied:** the lure line, with the aim lines' limits.
4. Numbers: keep all. **Kept.**
5. The trade-off (a lure costs being seen once, or shooting from behind the camp; a lure right after hurting it fails
   on its grudge; an assist needs the player's own hit). **Kept;** the protocol asks why players did what they did.
6. A soldier outside the cave who shoots it is now ignored. **Kept on purpose,** and written down (rule 9 above and
   CLAUDE.md).
7. What the protocol should count. **Applied in part:** lures, how each ended (on a soldier, back for the player, or
   still on) and the player's hurts by its kind within 10 s of a lure, and the line's showings. Not counted: why it
   came back for the player (nearer noise, a hit or a touch), the player's stance when bitten, lures that looked
   planned (fired, then silent), and assist points from fights begun by ear. Those are read off the event lines.

**Deck review.** No garbage per frame or per look, under 1 µs a frame averaged.

1. Its bites now land on squads more often (pass 10's `StrikeAt`, 1.5 to 5 ms guessed for three bunched soldiers).
   **Kept;** past 3 ms on the Deck, pass 10's fallback (one soldier a frame).
2. A look by ear asks at most 13 times whether a place is in the cave's air, typically 3 to 6; 0.75 to 1 µs each in a
   bench; a guessed 0.04 to 0.08 ms a look on the Deck at worst. **Kept;** revisit past 0.2 ms.
3. No garbage. **Kept.**
4. The hurter and the quarry were summed apart though often the same soldier. **Applied:** one sum.
5. One sum for each new shooter that hurts it. **Kept** (now every shot, review 4 above: at most a sum a shot).
6. Its looks can land on the frame of other looks. **Kept** (about 0.1 ms at worst).
7. No profiler marker covered the new work. **Applied:** `OA.Cave.Ear`.

## Playtest protocol

On the Deck, in a development build. The playtest log's "CREATURES AND THE CAMPS" says how many of a creature's turns
on a soldier were to one it heard fire, which fights with the camps began that way, how many were lures and how each
ended, the player's hurts by its kind within 10 s of a lure, and how often the lure line showed.

1. **Find one.** Most stalkers live in Earth's karst and Ganymede's ice (most lava tubes are the Cave hunter's). Find a
   network with a camp in it.
2. **Hide and wait.** Get the camp's soldiers to fire at you, then go prone and still out of their sight. Does the
   stalker come for them from past 30 m (the log: a turn "heard firing", the soldier it bit), and does its bite land in
   the built cave? This is the case the tests can only stand in for.
3. **Lure it.** Without being told how, try to get it to fight the camp. Count from the log: lures, how they ended,
   fights that began with "it heard a soldier fire", soldiers it killed, and assists. Ask: "Did the blind creature go
   for the soldiers? Why?" (acceptance: 2 of 3 players say their guns, or the nearest sound) and "Did you make it
   happen on purpose?" (acceptance: 1 of 3 by their third stalker cave).
4. **The tell.** Ask: "When it clicked, was it after you?" Acceptance: no player says it found them without a warning
   during a gunfight (the log's unwarned hurts at others and at the player).
5. **Caught in the middle.** Fight the camp yourself while it is awake. Count how often it bit the player and how often
   a soldier. Ask: "Were you bitten when you thought it was busy?" Any yes: read the log's hurts within 10 s of a lure.
6. **The line.** Note whether the lure line showed (the log counts it) and whether the player had already worked the
   rule out before it did.
7. **Cost.** In the Profiler, with it awake and a squad firing in its cave: `OA.Cave.Ear` on look frames, the frame its
   bite lands on the squad, `MannequinCombat.Update` while the squad fires on it, and GC Alloc (0 B). Then a camp on
   the ground fighting over the network with the stalker awake below: `Stalker.Update` on look frames.

## Still unverified

Nothing here has run in Unity or on a Deck. The numbers are first guesses: the 6 s it goes on after a soldier, 1.5 for a
soldier between shots, a soldier's shot taken as the player's, the 5 s that makes a turn a lure and the line's 40 m.

Check first in Unity (the Unity review): in a cave camp, provoke the squad and go prone out of sight: does the stalker
come from past 30 m and does its bite get past `StrikeAt`'s wall check against the built cave walls? While it hunts the
squad, listen for clicks and watch the visor: nothing should say it knows where you are. A soldier in a way in's
passage counts as in the cave's air; one at a skylight's rim or over the roof does not.

Not built:

- the Cave hunter or the land creatures hearing soldiers (they see them);
- the stalker hearing soldiers who are not fighting (it hears only gunfire, then the soldier who fired);
- the log's split of why a lure ended with it coming back for the player, the stance a player was bitten in, and
  planned lures;
- the Ambusher on soft ground (gap 13);
- the hunter's drop from a cave roof and a skitter of its legs (the brief).
