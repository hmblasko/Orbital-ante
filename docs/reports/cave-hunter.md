# The Cave hunter in the cave networks (Ralph loop pass 12, 3 Dec 2026)

Matthew asked for "enjoyable gameplay", and his list of creatures had the giant centipede in it. The Cave hunter,
built from it, fought only in the practice range. Pass 11 put the Blind stalker in the worlds' cave networks, one to a
network.

This pass puts the Cave hunter there too. A network now holds one or the other:

- the hunter mostly in the wide, dark lava tubes of the Moon and Mars;
- the stalker mostly in Earth's karst (where the olm really lives) and in Ganymede's ice.

The stalker hunts by ear, so a stalker's cave is a place to keep quiet in. The hunter hunts by sight, so a hunter's
cave is a place to keep out of sight in. The hunter:

- sees along whatever lines the network's rock leaves open, and the dark hides the player until it has spotted them;
- calls once as it spots them;
- finds its way along the passages to them, and fights the duel it fights in the practice range: rear, aim, whip;
- goes to where it last saw someone it has lost, looks about, and gives them up;
- joins the camps' fight of pass 10.

Writing this report turned up two more faults, fixed before it was finished (see "Found while testing", 2 and 3).

**Nothing here has been run in Unity.**

## What changed

| | |
|---|---|
| Problem | The caves had one kind of animal, and it hunts by ear, so every cave fight asked the same thing of the player: keep quiet. The Cave hunter, the brief's other cave animal, was kept in the practice range. Gap 13 on the scorecard. |
| Hypothesis | A sight hunter in some networks gives the caves a second kind of fight: keep out of its sight. The dark hides you until it has spotted you, a corner breaks its sight, and when it loses you it goes to where it last saw you, looks about and gives up. Caught, you get a duel with a warning, an opening and a run back. Which animal lives in a network follows the kind of cave, so the player can learn what to expect. |
| Principle | **Fun core gameplay first (1).** **Learnable challenge (3):** its warning, aim and whip are the practice range's; it calls as it spots you; it never follows anyone it cannot see. **Discovery that matters (4):** what lives in which caves. **Legible risk and reward (5):** a kill from where it could never reach pays nothing, and says so. **Varied intensity (8):** a second kind of cave fight. Part B section 10 (aliens "each with unique properties") and Matthew's 17 Nov 2026 creature list (the giant centipede). |
| Smallest test | `CaveHunterTests.cs` (30 tests, in the same class as pass 11's `CaveCreatureTests`), on the real networks of Earth, the Moon, Mars and Ganymede. `CampFightWiringTests`, `CreatureKillTests` and `PlaytestLogTests` follow the hunter into the camps' fight, its pay and the playtest log. |
| Acceptance (offline, met) | All of the tests below pass. The runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## The rules

The dials are on the CreatureConfig asset:

- under `caves` (`CaveFieldRules`): the hunter's shares;
- under `hunter` (`HunterRules`): its cave dials (`searchSeconds`, `shotSearchSeconds`, `lookSeconds`, `prowlRadius`,
  `loopBack`, `stuckSeconds`).

Its practice range dials (pace, sight, warning, strike) are unchanged.

**Which networks it lives in** (`CaveField`, plain C#)

- One animal to a network, in the lair pass 11 chose, with the same lot, whichever kind lives there.
- Which kind comes from the haunt's own seed (`KindOf`, a roll of its own). The hunter lives in:
  - 80% of the lava tubes (Moon, Mars);
  - 30% of Earth's karst;
  - 20% of Ganymede's ice.
- A lair too small for the hunter's body whichever way it lies is the stalker's (`Build`). That is 4 of 520 lairs on six
  seeds.

**Waking** (`CaveCreatures`, pass 11's rules for both kinds)

- Both are an `ICaveDweller`. Woken within 70 m, never in the player's view, never while they are aboard, and one at a
  time.
- One lying still after nobody gives way to a lair 20 m nearer. It counts as lying still only while it really lies
  still, not while it prowls.
- Laid where its whole body lies in the cave's air (`CaveField.LieIn`, `BodyFits`). It keeps its seeded facing where its
  body fits, and is otherwise turned a twelfth of a turn at a time. On six seeds, 86 of 156 wakes fit as seeded and 153
  after turning. The other 3 were all in one small room, and such a room is now the stalker's (above).

**Walking the cave** (`CaveGround`, shared with the stalker)

- The stalker's step on the network's own floor (`CaveGround.Walk`, `CaveStep`), its steepest 1.6. It needs none of the
  walls' colliders.
- Its own route planner (`CaveFooting.OneWalker`).
- With nothing between it and someone, it heads for where they are now only while that plan is fresh: a second old, for
  a place within 2 m of where it asked to go (`CaveFooting.StraightThere`).
- Its body lies on the very path its head took (`HunterAnimInput.FollowPath`). So does the stalker's now
  (`StalkerAnimInput.FollowPath`). See "Found while testing", 1.

**Sight** (`Hunter.Sees`, `CaveField.Sees`)

- Four times a second, from its head, up to 40 m, along lines the network's own rock leaves open. Out of the cave counts
  as rock, so it never sees someone outside a way in or on the ground over its roof.
- In the dark it sees the player from nearer, by the game's own rule for the dark and their stance
  (`CombatWorld.PlayerSeenFrom`): in a dark lair about 14 m standing, 7.3 m crouched and still, 4.5 m prone and still.
- Once it has spotted them it sees them as far as ever (`HunterBrain.Spotted`), as the soldiers do: once spotted, you
  are hunted. In 24 chases it looked 5 to 15 times past its dark range after spotting someone 21 to 36 m off, and saw
  them every time.
- **Its call** (`creature.hunter.spot`): a dry chitter of its jaws and many feet, 0.32 s, with no hard front (only its
  aim is a mark).
  - Played once each time it sees the player after not seeing them for 3 s (`SpotCall`).
  - From its lair the call came 1.5 to 7.7 s before its first rear (middle 5.0 s) in 85 chases, one call each.
  - Across a small room (3 to 6 m) it came 0.18 to 0.70 s before.
  - The playtest log counts it (below).

**The hunt** (`HunterBrain`, given an `ICaveGround`)

- It finds its way along the passages to someone it sees. In the open of a room it weaves in as in the practice range.
- It strikes only along a line it could take (`CaveStep.LungeClear`: no wall, pit or other level between), at someone on
  its own level.
- It never strikes at the floor under someone held up over it, on their jets or in a jump (`HunterSenses.Aloft`). It
  waits under them with its head on them, and rears the moment they come down.
- Someone straight over or under it on another level (at a shaft's mouth): it goes round by the passages if they lead
  there. Where none does, it waits there (`HeldBack`).
- **Lost sight of someone:**
  - it goes on to where it last saw them for up to 6 s (`searchSeconds`);
  - there it looks about for 2.5 s (`lookSeconds`), its head swinging a radian to each side. That is never a rear, which
    means only its warning, and it is the moment to slip past it;
  - then it gives them up and goes home. It never follows anyone it cannot see.
- **Hurt by someone it cannot see:**
  - the hit tells it once where the shot came from (`Alert`), and it goes there for up to 16 s (`shotSearchSeconds`: a
    shot can come from across the network);
  - it looks about there and gives up, as above;
  - in the practice range a hit still keeps it after the player for 8 s.
- **After a strike** it runs back up to 4 m along a line it can take (`loopBack`), in place of the practice range's loop
  out and round, then comes again.
- **With nobody about** it prowls within 6 m of where it lay (`prowlRadius`), lying still between. With nobody in its
  cave at all (`HunterSenses.Elsewhere`) it lies still where it is, posed five times a second from half a second in.
- Its bite reaches someone lying flat (`CombatWorld.PlayerEyeHeight`). The check for a wall ends over their back
  (`BitePoint`), in both kinds.

**What a kill pays** (`LandReach`, as for the stalker)

- Its kill pays while it could answer the player. Kept from them for 4 s, it could not, and the kill pays nothing. The
  note says KILLS PAY ONLY WHEN IT CAN GET AT YOU.
- Kept means one of:
  - its steps refused, or waiting under someone it has no way round to (`HeldBack`), with under half a metre gained in a
    second;
  - casting about after it gave up a place it could not get to (`HunterBrain.GaveUp`);
  - the player somewhere it cannot follow (`CaveStep.FootOf`, `CannotFollow`): out of the cave, over no floor, or held
    up off the floor on their jets.
- A jump is not "held up" for the pay (`CombatWorld.PlayerOnJets`, from `PlayerJetLiftAt`, set by the suit). Under the
  light pull of Ganymede or the Moon, the suit's jump keeps the boots more than 1.2 m off the floor for 4.6 s or 3.9 s,
  about the whole of the count, and comes down where it waits, so a kill late in a jump over it pays. The same holds
  for the stalker.

**The camps** (pass 10's rules)

- It sees soldiers as the land creatures do, through the network's rock (`CampSide.Sight`): the nearest soldier it can
  see within 14 m who is at least 3 m nearer than the player.
- Whoever hurt it last is whom it goes after, while it can.
- So it can be led into a camp: run past a camp with it behind you, and the soldiers are nearer.
- Its strike lands on whoever its head comes down on, soldiers too (pass 10's bite: 80 to the piece it lands on, which
  it takes off; 35% to the pieces within 0.6 m). Soldiers' bullets stop at it (`Layers.Creature`), in the caves and in
  the practice range.
- Its warning sounds always play, at a soldier too (`WindupTell.Tell` plays them before anything is judged). Only the
  visor arc, the fight hold and the playtest log wait until its strike could reach the player where they stand
  (`WarningAim`).
- Leaving a soldier for the player it forgets where the soldier was (`HunterBrain.Calm`), unless the player hurt it in
  the last second, which is what turned it.
- Its looks for soldiers never fall on the frame of its own look for the player (`CampSide.LooksNow`).

**A fight for the whole game**

- While it is after the player (`AwareOfPlayer`: it sees them, goes to where it last saw them, strikes or runs back), it
  is a fight for the readout, the tips and the restless camps, and the music hears it as being hunted.
- A fight with the camps within 46 m of the player counts too (`CaveCreatures.FightNear`).

## Found while testing

1. **Its body lay in the rock, and so did the stalker's.**
   - The Unity review found it for the hunter. The tests now check every length of the body every frame, not only the
     head.
   - Each body was dragged along behind its head, which cuts the inside of every bend.
   - At a way in's mouth, where it turns about in a narrow passage: the hunter had up to 2,737 of 23,040 node-frames in
     the rock, up to 1.34 m deep; the stalker up to 2,037 of 15,840, up to 1.7 m.
   - Now in a cave every length lies on the very path its head took, on the head's own trail (`FollowPath`, both
     kinds). The same tests show 0 node-frames in the rock, and the deepest point of either body is 3 cm inside a wall's
     surface.
   - The practice range keeps the dragged body, which has no walls to cut.
2. **Under a shaft it stared up at someone for good.** At a shaft's mouth on Mars (seed 1999) the stalker went round by
   the passages and bit at 22 s; the hunter stood under the shaft looking up for 44 s. Being straight under someone it
   sees meant only "wait". It now goes round where the passages lead, and is not held back on the way. At the six shafts'
   mouths it bites at the same three as the stalker, and is kept at the same three, where the hole is between them.
3. **A small lair:** see "Which networks it lives in".
4. **The prone bite's wall check** (Unity review 1) was measured against the walls as the game builds them: 360 bites on
   someone lying flat, and neither the old line nor the new crossed a wall. The fault the review reasoned out was not
   found. The new line, which ends over their back, is kept because it is the safer of the two on lumpier floors.
5. **Stale straight plans** (Unity review 4). With half its route plans put off for want of a plan free on the frame
   (as with a busy camp in the same cave), the old rule headed for a place its plan never looked at for 245 frames in 16
   chases. The new rule: 0.

## How it is built

- **`Creatures/CaveRules.cs`** (plain C#):
  - `CaveKind.Hunter`;
  - `ICaveGround`, which replaces the stalker's own `IStalkerGround`;
  - the shares on `CaveFieldRules`;
  - `CaveField.KindOf`, `KindRoll`, `Sees`, `LieIn`, `BodyFits`, `BodyLength`, `BodyHeight`, and the small lair in
    `Build`;
  - `CaveStep.FootOf`, `CannotFollow`, `HighReach` and `CaveFoot`.
- **`Creatures/CaveGround.cs`** (new; it replaces the stalker's nested one): places kept on the floor, the way along the
  passages, the strike's straight line (inside `OA.Cave.Line`) and `Walk`, the one step for both kinds.
- **`Creatures/CaveCreatures.cs`**: `ICaveDweller`, both kinds woken and put away alike, `GiveWay` asked first when the
  slot is full, `LieIn`.
- **`Creatures/HunterBrain.cs`**:
  - `Ground`, `AfterPrey`, `Resting`, `HeldBack`, `GaveUp`, `Looking`, `Spotted`, `Alert`, `Calm`;
  - `HunterSenses.Aloft` and `Elsewhere`;
  - the cave dials;
  - `SpotCall`.
  With no ground (the practice range) every rule is as it was, except that there too it joins the camps' fight and,
  with nobody to hunt, forgets a hit (Unity review 7).
- **`Creatures/Hunter.cs`**:
  - `ICaveDweller`, `ICampFoe` and a `CampSide`; `Footing`, `Steepest`;
  - sight through the network's rock; where the player stands (`FootOf`, a sixteenth of a second after each look);
  - `Watch` (the pay), `Land` and `BitePoint`;
  - the call; posing while it rests; the hitbox sync of the stalker's rule.
- **`Creatures/HunterAnimator.cs`** and **`StalkerAnimator.cs`**: `FollowPath`, the head's trail kept every 0.1 m
  (`PointBack`). The hunter's height trail is the stalker's.
- **`Creatures/Stalker.cs`** and **`StalkerBrain.cs`**: the shared `CaveGround` and `ICaveGround`; `BitePoint`;
  `CannotFollow`.
- **`Enemies/CaveFooting.cs`**: `StraightThere`.
- **`Creatures/CampFight.cs`**: `CampSide.Sight` (rock between, for a cave creature that sees), `LooksNow`.
- **`AI/CombatWorld.cs`** and **`Ship/Astronaut.cs`**: `PlayerJetLiftAt`, `PlayerOnJets`.
- **Sound**: `creature.hunter.spot` in `tools/audio/sfx/creature.py`, two variants. `tools/audio/qa.py` has a new list,
  `calls`, that holds a creature's call to the marks.
- **Playtest log**: `PlaytestHooks.Spotted`, `PlaytestLog.Spotted`; an animal's record keeps its calls and the time from
  a call to the warning after it (`PlaytestReport.CallWords`).

## Checked

- `dotnet test tools/rules-tests`: see the scorecard's pass 12 row for the last full run.
- `CaveHunterTests`, on the real networks (three seeds for each of the four worlds with networks, six for the chases):
  - **which kind:** the share follows the kind of cave (4,000 seeds each); the lair, its lot and its seed are what they
    were with only stalkers; a lair too small for it is the stalker's (4 of 520);
  - **waking:** both kinds are woken, given way and put away alike; a woken animal lies with its whole body in the
    cave's air (153 of 156 hunters, 153 of 153 stalkers);
  - **chases** (every length of the body checked against the rock every frame):
    - shot from the next room, it finds its way there, up and down banks of up to 10.2 m, and bites: 130 of 130, at 5.2
      to 11.3 s, one rear each, at most 9 steps refused, its body never in the rock;
    - from its lair to someone in every other room of its network (21 to 80 m): 85 of 85 bite and go home;
  - **sight:**
    - across its room unshot, it calls, rears and strikes (14 rooms, struck at 1.2 to 1.7 s);
    - it never sees through the rock or out of the cave;
    - in the dark it sees from nearer till it has spotted someone, then as far as ever;
    - its call comes once as it sees someone afresh, and again only after 3 s unseen;
  - **lost and found:**
    - someone who goes out of sight is looked for where it saw them (it came within 1.0 m in 16 of 16), never followed,
      and given up 2.7 to 4.2 s after they went, its look about included;
    - shot from 29 to 49 m out of its sight, it came within 1.1 m of where the shot came from in 10 of 11 and looked
      about 2.5 s, ending 33 to 45 m from the player. The 11th saw them on its way and went after them;
    - its head swings both ways as it looks about, never a rear;
  - **after a strike:** it runs back from 0.8 s, at most 4.7 m, and comes again at 3.8 to 4.2 s (8 rooms);
  - **reach:**
    - someone just inside a way in, 30 to 101 m up it, is bitten (17 of 17);
    - someone just outside: it comes within 1.5 to 2.2 m of the mouth, never steps out, is kept for 24 s, and a kill from
      there pays nothing (16 of 16);
    - at a shaft's mouth: bitten at 3 (where the stalker is), kept at 3, with no pay;
    - held up over it on jets: never struck at, no pay, and bitten 1.2 to 1.3 s after coming down (12 of 12);
    - someone jumping again and again in front of it under Ganymede's pull (the boots up to 4.9 m up): never out of its
      reach, for it and for the stalker;
    - lying flat: struck where they lie, and the bite's line ends over their back;
    - straight over it on another level: round by the passages where they lead, waiting where none does;
  - **nobody about:** it prowls at most 5.7 m from where it lay, resting 38 to 53% of the time. With nobody in its cave
    it lies still for 60 s and takes up its prowl 1.2 to 7.6 s after someone comes in;
  - **the practice range:** it wanders and hunts as it always did; with nobody to hunt it never rears at its own feet;
  - **plans put off:** 16 chases with half its plans put off; it heads for no place its plan never looked at, and bites
    as often;
  - **its body** keeps its joints closed up a bank (the widest gap 1.1 cm at slopes of 0.6 to 1.6).
- Pass 11's stalker tests, now with every length of its body checked: 130 of 130 chases from the next room and 85 of 85
  from its lair, never in the rock; at a way in's mouth never in the rock.
- `PlaytestLogTests`: a sight hunter's calls are counted, with the time from a call to the warning after it.
- `CampFightWiringTests`, `CreatureKillTests`: the hunter is a camp foe on `Layers.Creature`, gives its credit and pays
  only within reach.
- `tools/audio/qa.py`: PASS. Its call against the marks:

  | Variant | Front | Loudest | Under its own aim | Nearest mark |
  |---|---|---|---|---|
  | 1 | 0.10 | at 99 ms | 10.2 dB | 3.3 apart (the Sprinter's) |
  | 2 | 0.15 | at 169 ms | 9.6 dB | 3.7 apart (the Sprinter's) |

  No ring at the clock's three pitches.
- Runtime compile check (`/home/claude/cc`): clean apart from the two known `PlayerBurstFx` `excludeLayers` lines.

## Reviews

Three specialist reviews read the pass's code (game-designer, unity-reviewer, deck-performance). What each found and
what became of it:

**Game designer**

1. *A player's hit gave it their live position, through the rock, for 8 s.* Shoot it, duck round a corner, and it
   walked straight to you: a hidden rule for a sight hunter. **Applied:** in a cave a hit tells it once where the shot
   came from. Tested (above). The practice range keeps the 8 s.
2. *It was silent from seeing you until it reared, and the two kinds could not be told apart by ear.*
   - **Applied:** its call (above), held by `qa.py` and counted in the playtest log.
   - **Deferred:** a skitter of legs while it moves. It needs a voice that follows it and a listen against the music on
     the Deck. The call already tells the two kinds apart by ear (a dry chitter against the stalker's wet clicks).
   - **For the Deck:** its aim, "a double click of its fangs", and the stalker's tell, "a quiet double click", mean
     opposite things in the same caves. They measure 7.8 to 8.4 apart, against the 1.5 under which two marks are taken
     for one; only listening can say whether the ear keeps them apart.
3. *Which kind lives in a network was a coin flip nobody could read.* **Applied:** the share follows the kind of cave.
4. *It stopped looking the moment it arrived.* **Applied:** it looks about for 2.5 s, never rearing.
5. *On the Moon and Ganymede a jump kept the boots over its reach for about 4 s*, so a kill late in a jump over it could
   fail to pay. **Applied:** held up counts for the pay only on the jets, for both kinds. Tested on the Moon.
6. *The numbers:* wake 70 m, sleep 110 m, prowl 6 m, run back 4 m, stuck 0.8 s, arrive 1.2 m, sight 40 m. Judged right
   and **kept**. The 0.46 s from its aim to its bite is for the Deck: count the dodges.
7. *Different enough from the stalker:* sight against ear; a duel with an opening and a run back; it can be cut to size;
   it can be led into a camp. **Named in this report.**
8. *Wording: its warning sounds always play.* **Applied** in this report.
- *For after the Deck:* shot from outside a way in, it paces in the mouth in plain view for 24 s, a free kill that pays
  nothing but clears the cave for its camps. It could back out of the line of fire after 4 s and wait in the dark. A
  question for the playtest.

**Unity reviewer**

1. *A player lying prone was struck at but never bitten:* the wall check ended 3 cm over the floor. **Applied** in both
   kinds (`BitePoint`). Measured: no fault found with the walls as built (see "Found while testing", 4).
2. *Its body lay inside the rock.* **Applied:** laid where it fits, its body on its head's path, every length checked
   (see "Found while testing", 1).
3. *In the dark the game and the tests disagreed on its sight* (the game shortened it on every look, mid-chase too).
   **Applied:** as far as ever once it has spotted them. Tested at the darkest setting (0.35).
4. *A stale straight plan could send it at a place no plan had looked at.* **Applied:** `StraightThere` asks for a fresh
   plan. Tested with half the plans put off.
5. *A resting creature's root was written every frame* (marking all its pieces as moved). **Applied:** `CaveGround.Walk`
   writes nothing when nothing is asked. *The run-back search's lines* are inside the marker `OA.Cave.Line`.
6. *Its hitboxes could lag its body in the dark, or while it fights a soldier.* **Applied:** the stalker's rule, synced
   on any frame it changed with the player within 30 m.
7. *In the practice range, with no player or the hold fire, an alert had it rear at its own feet.* **Applied:** with
   nobody to hunt it forgets them. Tested.

**Deck performance** (from a bench of the rules off the engine; the Deck guessed at 2.5 to 4 times slower)

1. *It never rested cheaply.* Prowling and posed every frame, about eight times the stalker's cost after nobody.
   **Applied:** with nobody in its cave it lies still where it is, posed five times a second from half a second in.
2. *The run-back search* (up to 10 lines, 127 `Air` sums at the median, 944 at most). **Kept**, inside `OA.Cave.Line`.
   If it reads over 1 ms on the Deck, try at most 3 lines a frame.
3. *A wake is built in one frame* (about 73 objects, guessed 3 to 6 ms). **Kept**, as for the stalker and the land
   creatures; it counts as lying still only while it really does, so it gives way less often. If a wake measures over 3
   ms, build its legs over the next two frames.
4. *Up to four plans a second against a sprinting player.* **Kept**; to change only if `OA.Cave.Plan` reads over 1 ms.
5. *Its four quarter-second checks could all fall on one frame.* **Applied:** where the player stands is read a
   sixteenth of a second after its look, and its looks for soldiers never share a frame with its look for the player.
6. *Wake checks ran even with the slot full and nobody to give way.* **Applied:** `GiveWay` is asked first.
7. *The animator's height trail, the sync, the pictures read at a run's start:* judged fine.

The two late faults ("Found while testing", 2 and 3) came after the reviews and were measured and tested rather than
reviewed again.

## Playtest protocol

On the Deck, in a development build. The playtest log records a cave hunter like the stalker: met, noticed, warnings
and dodges, hurts, kills and whether they paid. It also counts **its calls**: "saw you and called N times (the first X m
off)", and how long after a call its warning came.

1. **Meet it.** Go into a network on the Moon or Mars (most are the hunter's). Count from the log: the calls, how far
   off the first, and the time from a call to the warning. Acceptance: every warning comes after a call.
2. **Hide from it.** Once it has seen you, break its sight round a corner and keep still in the dark. Ask: "What did the
   chitter mean?" and "How did you lose it?" Acceptance: at least 2 of 3 players say it had seen them, and lose it at
   least once without a shot.
3. **Fight it.** Kill it. Count the warnings, dodges and hurts ("Struck down by a rearing head."). Acceptance: no player says it struck them through a wall, from another level, or at the floor under them in
   the air.
4. **Tell them apart.** Play a hunter's network and a stalker's. Ask: "Which one hunts by sight?" and "What did the
   double click mean, each time?" Acceptance: at least 2 of 3 answer both right.
5. **The pay.** Shoot it from somewhere it cannot follow (outside a way in, across a shaft's mouth, up on your jets) and
   once at the end of a jump over it. Acceptance: the first three pay nothing and the note shows; the jump pays.
6. **The camps.** Lead it into a camp. Count from the log: fights with the camps and assists. Ask: "Did you mean that
   to happen?"
7. **The way in.** Shoot it from outside a way in and watch what it does for 24 s. Ask whether it felt like a free kill
   (the design review's open question).
8. **Cost.** In the Profiler, with it awake: `Hunter.Update` lying still, prowling and chasing, and GC Alloc;
   `OA.Cave.Line` and `OA.Cave.Plan` at most; `CaveCreatures.Update` on the frame one wakes (under 3 ms, or build it over
   frames).

## Still unverified

Nothing here has run in Unity or on a Deck. The numbers are first guesses: the three shares, the 6 s, 16 s and 2.5 s, the
6 m prowl, the 4 m run back, the 3 s before a fresh call.

Not built:

- the hunter's drop from a cave roof (the brief) and a skitter of its legs as it comes;
- the Ambusher on soft ground;
- the stalker hearing soldiers who fire (pass 11's design finding 3);
- either kind in the old single caves.
