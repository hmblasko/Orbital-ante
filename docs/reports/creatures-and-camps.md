# Creatures and the camps notice each other (Ralph loop pass 10, 3 Dec 2026)

Matthew asked for "enjoyable gameplay". Since pass 8 the Strider, the Sprinter, the Roller and the Screamer live on the
ground of the worlds. Pass 8's design review measured that most of their haunts have a camp within a shot's hearing,
so in a run a fight with a creature often brings a squad.

Until now the two sides ignored each other. A claw passed through a soldier, a soldier's bullet passed through a
creature, and each only ever went for the player. This pass makes them notice each other, by rules a player can learn.

**Nothing here has been run in Unity.**

## What changed

| | |
|---|---|
| Problem | Two kinds of danger shared the ground and the same fights but never touched. A soldier stood in a Strider's claw unharmed. A squad fired through a Roller at the player. A creature walked past a soldier to reach the player. The world broke its own rules where the player can see it, and wasted the fights that the placement makes likely. Milestone 12 asks for "a moment worth laughing about" in every fight. |
| Hypothesis | Make a creature's strike land on whoever stands in it, and make soldiers' bullets stop at a creature. Let a creature go after whoever hurt it, and let a squad answer a creature that is after it. Then a fight with both turns into a three-way fight the player can use: lead an animal into a camp, let a squad soften it, or keep out of the way. The rules are ones the player already knows (the same warning, the same reach, the same weak places), so nothing new has to be taught. |
| Principle | **Fun core gameplay first (1).** **Agency and meaningful trade-offs (2):** drawing a creature onto a squad, or a squad onto a creature, is a choice with a cost, and the squad still answers the player's own shots. **Learnable challenge (3):** one rule for every strike (it lands on whoever is in it), and no strike that can hurt the player comes without its warning. **Legible risk and reward (5):** a kill someone else makes pays only as the player's ASSIST, for a real hit in the last 10 s, and never from a tower over the fight. **Varied intensity (8).** Part B section 9 ("very satisfying destruction"), section 10 ("unaligned threats") and Milestone 12's "moment worth laughing about". |
| Smallest test | The rule tests below: `CampFightRulesTests` (24), `CampFightWiringTests` (6, reading the game's code where the engine is needed), four in `PlaytestLogTests`, one in `LandRulesTests`; `CreatureFightTests` follows the land spawner's new fight stamp. |
| Acceptance (offline, met) | All of the tests below pass. The runtime compiles apart from the two known `excludeLayers` errors. |
| Acceptance (Deck, not yet run) | See "Playtest protocol". |

## The rules

All in `Creatures/CampFightRules.cs` (plain C#, dials on the CreatureConfig asset under `camps`).

**A strike lands on whoever stands in it.**

- Each creature's strike is judged against every soldier by the same reach it uses for the player, and never through a
  wall.
- What it does to a person is a `PersonBlow`, spread over the fourteen pieces of a person by `PersonBlows`.
- The people's own rules do the rest: a piece at no hit points comes off with everything beyond it, a gun goes with its
  hand, and only the head going kills.

| Strike | Lands on | Damage | Cuts | Shove, down |
|---|---|---|---|---|
| Strider's claw | the piece nearest where it lands; 20% (24) to every other piece within 0.8 m | 120 | the arm or leg piece it lands on | 4 m/s, 1.2 s |
| Sprinter's bite | as the claw; 35% within 0.6 m | 80 | as the claw (it bites low, so mostly a leg) | 2.5 m/s, 0.8 s |
| Roller's roll | every piece lower than 0.62 m above the feet: the legs | 70 each | no, but 70 takes a thigh (68), so a leg goes whole | 7 m/s, 1.5 s |
| Roller's butt | the piece nearest its head; 30% within 0.7 m | 30 | no | 5 m/s, 1.0 s |
| Screamer's scream | the head, each beat | 3 x what the beat does to the player's armour there | no | floored on the first beat that reaches them, 0.8 s |

What that does to a soldier (head 90, torso 240, upper arm 60, forearm 45, hand 30, thigh 68, shin 50, foot 30):

- **One claw** takes off the arm or leg it lands on. One to the chest leaves the arms that hold the gun on: in a rifle's
  pose they are 0.2 to 0.5 m from the chest, and a claw's 24 is under a hand's 30. So a soldier struck once can still
  shoot back.
- **Two claws to the chest** destroy the torso and leave a head on its own, which is out of the fight. Only the head
  going kills, as Part B's Milestone 1 says.
- **A roll** takes both legs at the thigh and leaves the soldier crawling.
- **A whole scream close in** bursts a head. From its usual perch it does not. The first beat that reaches a soldier
  floors them for 0.8 s; then they may shoot back or get out of its way, as the player can.
- A struck soldier is knocked down and slides. Nothing in that knock tells it where the player is.

**Soldiers' bullets stop at the four land creatures.**

- Their hitboxes moved to their own layer (15, `Layers.Creature`). Enemy fire sees that layer, and people's hitboxes are
  not on it, so soldiers still never shoot each other.
- A soldier's bullet does 0.2 of its gun's torso damage: a rifle does 6.8 a hit, against a Strider's 240 belly and 360
  lid. That is low because a squad fires far more than the player and never at the weak place. Four Troopers take a
  Strider's belly or lid in about 6 to 12 s, time for two or three claws (worked out from the dials, not measured).
- The hit says who fired it (`HitInfo.By`). Nothing of it is the player's: no marker, ding, pay, gun ladder or Focus.
- The other five creatures (the Cave hunter, the Blind stalker, the Ambusher, the Drifting maw and the Pack biter) take
  no part. Their hitboxes stay on the people's layer and soldiers' bullets pass through them, as before.

**Whom a creature is after** (`Quarry`, each frame, never in the middle of a strike):

1. **Whoever hurt it last**, for 8 s after each hurt (`grudgeSeconds`), while it can still go after them.
   - The player's shot counts the same as a soldier's, so the player can always draw it back.
   - A soldier it went for because they shot it is kept while it can go after them, however many of their squad shoot
     it meanwhile.
2. **At most one turn every 4 s** (`holdSeconds`), while the one it is after can still be gone after. That is longer
   than a Strider takes to turn half round (2.4 s), so the player and a squad trading shots on it cannot turn it to and
   fro for ever, striking neither.
3. **Otherwise, out on a world, a soldier it can see** within 14 m (`noticeRange`) who is at least 3 m nearer than the
   player (`nearerBy`). The one it is after already is kept while they are no further than the player. In the practice
   range only a hurt turns it.
4. **Otherwise the player**, as before.

Two more rules hold whomever it is after:

- **Only the player's own hit tells it where the player is.** A soldier's bullet does not alert its brain. When it leaves
  the soldiers for the player, its brain keeps only the alert the player's own hit gave it (`WalkerBrain.Calm` and the
  others).
- **It pays nothing from a tower over the fight.** While it is after a soldier, what pass 8 judged of its reach is kept,
  and a player standing higher above it than it could climb in the ground between is out of its reach (`LandReach.Busy`).

**Whom a squad shoots** (`SquadFoes`, `AI/MannequinCombat.Beasts.cs`):

- **It turns on a creature** that is after it or its squad, or whose strike landed on one of them in the last 8 s
  (`struckSeconds`), while it can see it within its own engage range.
- **Against a creature it stands and shoots.** It steps back once when one comes within 4.5 m. It takes no cover, sends
  nobody round the side and waits for no squad turn.
- **A heavy shot still shows its aim line**, drawn to the creature. Its round stops at whatever it meets first, the
  player too, and Part A says a heavy single shot must be announced.
- **While it fights a creature it does not look for the player**, so a creature can draw a squad off. Its squad still
  remembers where the player was.
- **The player is always answered.** A soldier the player hurts leaves the creature for 4 s to answer them
  (`answerSeconds`), unless the creature is after that very soldier and within 8 m (`answerUnlessWithin`).
- **Out on a world, only near the player.** Camp fights happen only on the solid ground round the player (90 m less
  10, the same limit as a soldier's reach for the player). Past it, shots and sight lines would pass through hills and
  the pieces would sink (`CampFightRules.InPlay`).

**Warnings** (`WarningAim`):

- **A warning at a soldier is heard.** It plays its own wind-up and aim sounds.
- **It goes on the visor the moment its strike could reach the player.** Each kind judges this by its own reach with a
  metre to spare: the claw's reach, the Sprinter's lunge, the Roller's line as far as it will roll (while it curls up
  too), the Screamer's cone.
- **From then until it is over**, it is a warning at the player: the amber arc, the fight hold, the danger music and
  the playtest log.
- **One that never could reach the player** stays off the visor, so the visor still means "at you".

**A fight with the camps is a fight.** A creature fighting soldiers within 46 m of the player (`nearFight`) counts as a
fight for the whole game: tips, unlock banners and the restless camps wait, and the music holds its tension.

**Assists.** A kill someone else makes is the player's ASSIST if the player hit it within 10 s
(`TaskRules.AssistSeconds`, which was 20).

- **For a creature**, the hit must have done more than glance off its armour, and the creature must have been able to
  answer the player there (`ICreature.InReach`).
- **For a soldier a creature finished**, the hit must not have been the killing one.
- **What it pays:** the kill's tier, the streak and a bounty, labelled ASSIST, never with a feat.
- One round off a Strider's lid and a long wait while a squad finishes it pays nothing.

**While the player is aboard** (in the lift, the cabin or the seat), the camps and the creatures stop fighting each
other, as every fight on a world waits for the player to come out. This is by design: the fights are for the player to
see and use.

## How it is built

- **`Creatures/CampFightRules.cs`** (plain C#): `CampFightRules` (dials), `PersonBlow`, `PersonBlows` (`Spread`,
  `Rolled`, `Order`, `ScreamBeat`), `QuarryView`, `Quarry`, `SquadFoes` (`TurnsOn`, `AnswersPlayer`), `WarningAim`
  (`Step`, `ClawReaches`, `BiteReaches`, `ConeReaches`).
- **`Creatures/CampFight.cs`** (Unity side):
  - `ICampFoe`: the Strider and Sprinter, the Roller and the Screamer.
  - `CampFight`: the list of creatures the soldiers can fight; the strikes on soldiers (`StrikeAt`, `RollOver`,
    `StrikePerson`, `ScreamBeat`), all through `Mannequin.ApplyHit` after one `Physics.SyncTransforms`; `InPlayAt`;
    `Died` and the event `KilledByOthers`.
  - `CampSide`, one per creature: four looks a second for soldiers about it, staggered between creatures; the hurter,
    judged at once when a new one shoots; the last soldier struck.
- **`AI/MannequinCombat.Beasts.cs`** (a partial): every `MannequinCombat` in one list (`All`), `KnockedByCreature`,
  `OnStruck` (the player's hit, to answer), `ThinkBeast`, `PickBeast`, `LetBeastGo`. A creature killed or put away
  between two thinks is let go the next frame (`BeastThere`). `MannequinCombat.ThinkArmed` asks it first;
  `UpdateShooting`, `PoseWeapon` and the aim line aim at `AimPoint`.
- **`Walker`, `Roller`, `Screamer`:**
  - `ICampFoe` and a `CampSide`; their senses come from the soldier they are after.
  - Their strikes on soldiers: `ClawLanded`, `RollOverPeople` (each soldier once a roll), `ButtPeople`, `ScreamAtPeople`.
  - `WarningAim` and their reach (`StrikeReaches`, `RollerBrain.LineReaches`, the cone); `AwareOfPlayer` only while after
    the player.
  - `HurtBy` and `Brain.Alert` only for the player's hits in `TakeHit`; `CampFight.Died` before they burst; labels built
    only for the player's hits.
- **`Creatures/WalkerBody.cs`** hands back one reused `WalkerHit`, so a squad's fire makes no garbage.
- **`Weapons/Ballistics.FireFromEnemy`** takes its shooter and hurts one of the four in the line of fire. `Core/Layers.cs`
  adds layer 15.
- **`Creatures/IWindup.cs`**: `WindupTell.Tell(..., WarningAim)`.
- **`Tasks/TaskDirector`** pays assists (`OnCreatureKilledByOthers`, `OnEnemyDown` with `HitRecord.Beat`). `TaskRules`
  holds `AssistSeconds` 10 and `AssistLabel`.
- **`Creatures/LandCreatures.FightNear`** stamps `CombatWorld.CreatureAwareAt`, and `Audio/GameAudioHooks` hears it.
  `Core/GameBootstrap` clears the new statics.
- **Playtest log** (`PlaytestLog`, `PlaytestRecorder`, `PlaytestReport`), section "CREATURES AND THE CAMPS":
  - Per creature: its turns on soldiers and every change of whom it is after (and how many came within 4 s of the one
    before); its blows on soldiers, the pieces they took off and the soldiers they killed; soldiers' hits on it; a
    soldier's kill, whether it was the player's assist and what it paid.
  - Each fight with the camps (how it began, how it ended, its length, the nearest the player came).
  - Soldiers the player hurt while they fought a creature (left it within 4 s, later, kept on it by the rule, never).
  - Soldiers' rounds meant for a creature that hit the player (and how many were heavy shots).
  - Points from the player's own creature kills against assists.
  - A strike at a soldier that hurt the player with no warning on the visor is counted as an unwarned hurt.

## Checked

- `dotnet test tools/rules-tests`:
  - The last full run: 3,303 tests, 3,301 passed, 1 skipped (the cabin bake check, which needs the baked file), 1
    failed. The failure was `CreatureFightTests.EverythingThatWaitsOutAFight_AsksTheSameTest`, which reads the land
    spawner's fight stamp; this pass changed that line on purpose. The test was corrected and its class re-run: 3 passed.
  - One test was added after that run (`LandRulesTests`). It ran with this pass's classes: `CampFightRulesTests`,
    `CampFightWiringTests`, `PlaytestLogTests` and `LandRulesTests`, 98 passed.
- Runtime compile check (`/home/claude/cc`, the runtime against Unity's reference assemblies): clean apart from the two
  known `PlayerBurstFx` `excludeLayers` lines.

## Reviews

The three specialist reviews read this pass's first build. What each found and what was done:

**unity-reviewer**

1. Soldiers' bullets hurt all eight creature kinds, and five of them took any hit as the player's (the Blind stalker
   rushed the player's exact place, the Ambusher let go of a held player). **Applied:** only the four land creatures moved
   to layer 15, and `FireFromEnemy` hurts only an `ICampFoe`.
2. A soldier's hit alerted a creature's brain, which then knew where the player was. **Applied:** only the player's hit
   alerts it. A new shooter is judged at once, not on the next look.
3. Heavy shots at a creature skipped the aim line, though the round can hit the player. **Applied:** the line shows, drawn
   to the creature.
4. A camp fight stops while the player is aboard. **Kept, documented:** every fight on a world waits for the player to
   come out.
5. Strikes on soldiers judged against hitboxes a frame old. **Applied:** one `Physics.SyncTransforms` before each claw
   or bite, butt and scream beat.
6. Small ones:
   - The assist list grew with creatures put away. **Applied:** pruned on insert.
   - Destroyed soldiers were held a frame. **Applied:** let go at once.
   - `LastStruck` holds one soldier. **Applied:** documented.
   - `Quarry.Reset` unused. **Kept:** it is tested.
   - A destroyed soldier's last place. **Declined:** harmless, since the player is beyond the sleep range then.

**game-designer**

1. Soldiers fighting a creature never answered the player. **Applied:** `SquadFoes.AnswersPlayer`.
2. A strike at a soldier could hurt the player with no arc. **Applied:** `WarningAim` for all four.
3. The aim line. **Applied:** as Unity's 3.
4. Pay from a tower over a fight. **Applied:** `LandReach.Busy`.
5. An assist for a glance, labelled KILL, with feats, in a 20 s window. **Applied:** a hit that did more than glance,
   10 s, labelled ASSIST, no feats, for soldiers too.
6. A 2 s hold turned a Strider to and fro for ever. **Applied:** 4 s, and a soldier must be 3 m nearer than the player.
7. Every claw to the chest disarmed. **Applied:** splash 0.2.
8. A squad killed a Strider too fast. **Applied:** soldiers' share 0.2.
9. A camp fight beside the player was not a fight. **Applied:** `FightNear`.
10. A scream pinned a squad down for its whole length. **Applied:** floored on the first beat only, for 0.8 s.
11. **Applied:** its protocol additions, counted by the playtest log (below).

**deck-performance**

1. A blow on three bunched soldiers is guessed at 1.5 to 5 ms in its frame. **Kept with a plan:** in the budget, deliver
   one soldier a frame if it measures over 3 ms.
2. About 125 B of garbage a walker hit under a squad's fire. **Applied:** one `WalkerHit` reused, and labels built only
   for the player's hits. Now 0 B.
3. Camp fights out past the solid ground. **Applied:** the `InPlay` limit.
4. A Roller over a soldier behind a wall checked every frame. **Applied:** each soldier once a roll.
5. Every creature in the practice range looked on the same frame. **Applied:** staggered.

## Playtest protocol

On the Deck, with a development build (the playtest log), play five runs that land on worlds with both camps and
creature haunts (the Moon, Mars, Venus, Titan). Count from the log's "CREATURES AND THE CAMPS" and "CREATURES MET"
sections, never by impression:

1. Each fight with the camps: its length, how it began (the player led it in, a stray bullet, a creature noticing), how
   it ended (the creature dead, by whom; apart; put away), and the nearest the player came.
2. Every change of whom a creature is after, and how many came within 4 s of the one before.
3. Blows that landed on soldiers, pieces off, soldiers killed by creatures. Creatures killed by soldiers, and of those
   how many were the player's assists and what they paid, against the points from the player's own creature kills.
4. Soldiers the player hurt while they fought a creature: how many left it for the player within 4 s.
5. Soldiers' rounds meant for a creature that hit the player, and how many were heavy shots after their aim line.
6. Hurts from a creature's strike at a soldier with no warning on the visor (counted among the unwarned hurts).
7. After each run, ask the player whom each creature was after, unprompted. Write their words down; do not summarise them.

Acceptance targets. These are the design review's first guesses, to be revised by the first playtest, not results:

- The median fight lasts 6 to 15 s.
- Under one in ten changes of whom a creature is after come within 4 s of the one before.
- No hurt from a strike at a soldier comes without its arc, and no heavy shot hits the player without its aim line.
- Assists bring in under a quarter of the points from creatures.
- Every soldier the player hurts leaves the creature for them within 4 s, unless the creature is upon it.
- The player can say, unprompted, that the creature went after the soldiers or the soldiers shot the creature.

## Still unverified

Nothing here has run in Unity or on a Deck. The numbers are first guesses, worked out from the dials: 0.2 of a gun's
damage on a creature, a claw's 120 and its 20% share, the 14 m notice, the 4 s hold, the 3 m margin, the 8 s grudge,
the 4 s answer.

Not built:

- soldiers using cover against a creature;
- a creature noticing a soldier it cannot see (by hearing);
- the Cave hunter, the Ambusher, the Blind stalker and the swimmers fighting soldiers;
- voices or sounds of a squad meeting a creature.
