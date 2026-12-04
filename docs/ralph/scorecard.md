# Ralph loop scorecard

Scores out of 10, read from the code, rule tests and offline pictures (see `README.md` for what each number means).
None of them is a playtest result. Bar: 8 on every line.

## Pass 0 (27 Nov 2026): where the game starts

| # | Criterion | Score | Evidence | Biggest gaps |
|---|---|---|---|---|
| 1 | Clear goal | 7 | First-run goal card and How to play say the goal in one screen (`Tasks/RunGuideRules.cs`); the ante plate shows clock, target, pace tick and NEED; one tip at a time; the world's task line; the map marks tasks left and the bonus mission; the recap ends on "Next mark" | Nothing to aim at beyond one run except records (no unlock goals); creature kills score nothing (`TaskDirector.OnPlayerHit` scores only `Mannequin` kills), so a fight in the seas does not count toward the goal |
| 2 | Easily understandable | 6 | Threat arcs and stings (round 1), readout focus in fights (round 2), hit markers and dings, death cause in plain words, controls page names both uses of a button, perk cards split gains and costs | Six creatures' warnings (Strider, Sprinter, Roller, Cave hunter, Drifting maw, Pack biter) fall back to the Faction A Scout's flare sound, and the maw's draw-in to the Heavy's spin-up: one sound, many meanings. The visor's threat and damage arcs stay at the screen angle they fired at, so turning toward the danger leaves them pointing the old way (`UI/DamageFeedback.cs`). A creature winding up out of view shows nothing on the visor |
| 3 | Strong aesthetics | 6 | Real sky (Bright Star Catalogue), planets from space with air, clouds and night side, Sun shadows, worn realistic ground, textured Tripo enemies, nine textured creatures, props and melee models, the Hull stencil plates and menus, deep house music | The five guns are still script-built (the realistic roster waits on Matthew downloading the CC0 packs); seat view (PR 72) unmerged; cloud picture flaws; none of the realism passes has been seen in Unity |
| 4 | Enjoyable gameplay | 6 | Gibs and disarms, cover and flanking, Faction A abilities, five melee weapons, rover splats, Focus, the gun ladder, restless camps, overtime hunts, nine creatures with tells | Land creatures live only in the practice range; creature fights pay nothing; in the real game the music never hears of the player being hurt or hunted (`GameAudioHooks` watches no health in space, threat fixed at 22 on foot), so it rises only with nearby enemy gunfire |
| 5 | Fun unlockables | 2 | Prize envelopes exist, but open only after ante 9 (`RunEnvelope.UnlockAnte`) while a first-time player is meant to die around ante 3 or 4 (Part B section 5); the paints, skins, upgrades and artworks inside are stored and never used by the game; there are no goal unlocks at all (Part B section 5 asks for Balatro-style ones); records are the only lasting progress | No goal unlocks; nothing to unlock in view; envelope prizes do nothing |
| 6 | All-round fun | 5 | On paper the loop holds: an ante to clear, tasks and fights to score from, build choices at the break, overtime instead of a hard fail, endless antes after the last | Moves with the other five, and with a playtest |

## Pass 1 (27 Nov 2026): after goal unlocks

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 7 | = | Now also a goal beyond the run: the title screen names the next unlock, the recap names the next two, and every goal says how to meet it with the player's own keys (`Ante/Unlocks.cs`) | Creature kills still score nothing, so a fight in the seas does not count toward the ante |
| 2 | Easily understandable | 6 | = | The five ways to score are named by what really pays them (`Ante/ScoreWays.cs`, held to the code by a rule test); a kit's price is written wherever it applies | Unchanged: six creatures share one warning sound, the visor arcs do not follow the danger as you turn, an unseen creature's wind-up shows nothing |
| 3 | Strong aesthetics | 6 | = | One new sound made for the unlock, a stencil banner | Unchanged |
| 4 | Enjoyable gameplay | 6 | = | Kits give a run a different opening | Unchanged: land creatures only in the practice range, the music never hears of being hurt or hunted |
| 5 | Fun unlockables | 6 | +4 | Ten one-run goals, easiest first, the first ones within a new player's reach (clear ante 2, a crouched kill, a rover splat); one always in view (title screen, recap, Unlocks page); each changes later runs (six perks out of the drafts until earned, four kits that are sidegrades); getting one is a moment (banner, note, its own sound, the new perk shown once marked NEW); saved the frame after | Envelope prizes still do nothing in the game; ten unlocks is a small catalogue; no ship parts (none exist yet); nothing seen in Unity |
| 6 | All-round fun | 6 | +1 | A run now ends looking at the next unlock as well as the next mark | Moves with the other five, and with a playtest |

## Pass 2 (27 Nov 2026): after creature tells

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 7 | = | Unchanged | Creature kills still score nothing, so a fight in the seas does not count toward the ante |
| 2 | Easily understandable | 7 | +1 | Each of the nine creatures warns in sounds of its own: a wind-up, then one hard mark played the frame it takes aim, when its amber arc on the visor snaps to half its width (`Creatures/Windups.cs`, held to each brain and to the sound files by `WindupTests` and `tools/audio/qa.py`); one rule for every creature (move on the mark); the arc counts down while it winds up and dims once a strike can no longer reach you, so a dodge that worked is seen to work; every arc on the visor, damage, seen and creature, follows its danger as the player turns, so a warning behind them is found by turning toward it | Where to shoot a creature is taught only by knocks, blood and the hit marker; nothing seen or heard in Unity |
| 3 | Strong aesthetics | 6 | = | Twenty new creature sounds made from code, none of them like the clock or a reward (measured, not listened to); two older ones now carry on the Deck's speakers | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 6 | = | A creature fight can now be read and dodged on the mark, from any side | Unchanged: creature fights pay nothing, land creatures only in the practice range, the music never hears of the player being hurt or hunted |
| 5 | Fun unlockables | 6 | = | Unchanged | Envelope prizes still do nothing in the game; ten unlocks is a small catalogue |
| 6 | All-round fun | 6 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 3 (28 Nov 2026): after creature kills pay and the danger music

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | +1 | Every fight now counts toward the ante: a creature kill pays on the camps' tier table with the same feats, streak, bonus missions and unlocks, once a run, and only from within its reach, with a note saying so (`TaskDirector.OnCreatureHit`, `CreatureTiers`, `TaskIds.Creature`, `ICreature.InReach`, held by `CreatureKillTests`); the gaps listed at pass 0 (nothing beyond one run, creature fights off the goal) are both closed | Nothing left that can be closed without the Deck: whether the goal reads at a glance in a fight is a playtest question |
| 2 | Easily understandable | 7 | = | The music now says where the player stands: calm; looked for (tension: heard, alarmed, searched for after a fight, a swimmer coming); a fight (the readout's six seconds after an armed enemy's sighting, or a creature's warning, held between its strikes); and on the last plates it thins so the suit's pulse is heard (`Audio/MusicDanger.cs`, `MusicBrain.Thin`, `MusicDangerTests`) | Where to shoot a creature is taught only by knocks, blood and the hit marker; nothing seen or heard in Unity |
| 3 | Strong aesthetics | 6 | = | The adaptive music Part B section 14 asks for now follows antes and danger, not only gunfire, never rests while the player is hunted, and a fight back soon opens on a later bar instead of the same riser (measured against the music's own model, never listened to) | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | +1 | A sea fight is now a way to score, not a detour, and only by getting in the water with them (no free points from a hover); the music rises when you are found, holds tension while anyone comes to look, and drops to tension when they have lost you | Land creatures live only in the practice range; nothing seen in Unity |
| 5 | Fun unlockables | 6 | = | Creature kills count toward the kill unlocks | Envelope prizes still do nothing in the game; ten unlocks is a small catalogue |
| 6 | All-round fun | 6 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 4 (28 Nov 2026): after the Locker (envelope prizes that do something)

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 7 | = | Every prize says where it went or how to put it to use, an upgrade's cost is written wherever it is named (reveal, Collection, a note at the run's start, the break), and the stats use the perks' own words (`Items/Locker.cs`, `CollectionRows`, held by `LockerTests`) | Where to shoot a creature is taught only by knocks, blood and the hit marker; nothing seen or heard in Unity |
| 3 | Strong aesthetics | 6 | = | Seven gun skin patterns that keep the pictures' wear and fade before they could crawl, six hull paints that keep the lander's dark panels and window bands, suit looks held to the plate's contrast (`Items/PrizeLooks.cs`, `OA_Skin`, `HullPaint`, held by `PrizeLookTests`); the reveal checked offline with the game's own fonts | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | Six upgrades that change a run's shape, each a sidegrade with its cost on another number, none on gun or melee damage | Land creatures live only in the practice range; nothing seen in Unity |
| 5 | Fun unlockables | 7 | +1 | Envelope prizes now do something (the gap listed since pass 0): one in use per place (upgrade, ship paint, gun skins, helmet, visor, suit, jetpack, badge), a won cosmetic goes to work by itself where its place is empty, one press on the Collection page puts a prize to use or takes it off, and older item assets follow retuned upgrades (`Items/Locker.cs`, `PrizeLooks.cs`, `ItemCatalog.Version`) | Reach: prizes open only after ante 9, so a new player meets none for many runs (the envelope rule is Matthew's, 16 Nov 2026); ten goal unlocks is a small catalogue; Celestial effects are not drawn; paintings wait for frames and Matthew's downloads |
| 6 | All-round fun | 6 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 5 (28 Nov 2026): after earned looks

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | An empty Collection now names the next look and how to earn it before the envelope; a look's kind is said beside its name wherever the next unlocks are named | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 7 | = | Every look says what it changes ("a visor tint", never "a visor"), where it went ("now on your lander"), and what an envelope prize took the place of; the practice range says once that goals count only in a run (`PracticeNote`) | Where to shoot a creature is taught only by knocks, blood and the hit marker; nothing seen or heard in Unity |
| 3 | Strong aesthetics | 6 | = | Eight looks made of numbers on the existing patterns and styles; the two earliest kept quiet (muted enamel on every gun, smoked glass on the visor) | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | The first looks are earned by the game's own best moments (a disarm, a leg shot off, the first landing away from Earth) | Land creatures live only in the practice range; nothing seen in Unity |
| 5 | Fun unlockables | 7 | = | Reach closed (the gap listed since pass 4): eighteen one-run goals, eight of them looks in places of their own, three within a first run's reach; each look goes on as its moment shows (`LockerLook.Refresh`), an envelope's prize takes an earned look's place, and the envelope's printed odds are unchanged (3,000 envelopes rolled both ways, `EarnedLookTests`) | Still short of 8: the Celestial tier's effects are not drawn (Part B section 12's "special effects (e.g. fire)"; the words say "not shown yet"), the one piece of this line the cloud can still close; paintings wait for frames and the five public-domain pictures |
| 6 | All-round fun | 7 | +1 | The reason for one more run now reaches a first-time player: a first run tends to end with a look on the lander or the guns and the next unlock named, where before a new player's Collection stayed empty for many runs | Moves with the other five, and with a playtest |

## Pass 6 (28 Nov 2026): after the Celestial effects are drawn

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 7 | = | Every effect says where it is seen ("on every gun", "on that gun", "on your lander", "round your suit's readout"), and none can be read as a hit, a warning, damage or an aim tell: light on the item only, never past white, steady second to second, faded by the hull's damage, never on an enemy's gun or on the gun that can blow up, the plate's beads outside the plate, paler than every readout colour that means something and dark in a fight or beside a warning (held by `CelestialLooksTests`) | Where to shoot a creature is taught only by knocks, blood and the hit marker; nothing seen or heard in Unity |
| 3 | Strong aesthetics | 6 | = | Six moving effects made from code, judged offline from the shader's own sums: flames, curtains, comets, clouds, falling stars and turning dark bands on the gun and the hull (fire as slow clouds on the hull), and beads round the suit plate and round the prize card on the reveal | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | Unchanged | Land creatures live only in the practice range; nothing seen in Unity |
| 5 | Fun unlockables | 8 | +1 | The top tier is no longer a name only (the gap listed since pass 4): each of the six effects is drawn where its item shows, on the gun in hand, on the lander's hull or round the suit's readout (`Items/CelestialLooks.cs`, `OA_Fx` in `OA_Model.shader`, `SuitHud` beads), and the words say where; with pass 5's reach this is what the design review asked for 8 | Nothing left that can be closed without the Deck: paintings wait for frames and the five public-domain pictures, ship parts for the ship's parts (Part B's own unlock targets), and whether the unlocks feel worth chasing is a playtest question |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 7 (28 Nov 2026): after where to shoot a creature

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 7 | = | Where to shoot a creature is taught (the gap listed since pass 2): every hit on one says where it landed in the marks players learn on people, armour that held a small grey X and a soft knock with no bell, the weak place the head's gold and bell (a kill through it the headshot kill's marker, chime and slow-mo), a claw, jaw or drum shot off the disarm's cyan; grey never marks a piece the player should shoot; the first time a kind's armour turns a shot, one line over the crosshair names the piece and where to aim, twice at most and never once it is found (`Creatures/WhereToShoot.cs`, `UI/HitConfirm.cs`, held by `WhereToShootTests`); the glance and the creatures' shell knock are held to every creature's mark by `tools/audio/qa.py` | The design review's last cloud item for 8: a development-only playtest log, so the protocols of passes 2 to 7 can be counted on the Deck (until then, from video); whether the line ever covers what it names; nothing seen or heard in Unity |
| 3 | Strong aesthetics | 6 | = | Two sounds remade from code: the glance, soft and dull, and the shell knock, which no longer rings at the ante clock's pitches (measured, not listened to) | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | Shooting a creature no longer stops time on every hit (only a piece off, a choke or a kill does, as for people), so full-auto fire at one stops stuttering; the best way to kill each creature now sounds and feels best | Land creatures live only in the practice range; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 8 (28 Nov 2026): after land creatures on the worlds

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 7 | = | A creature's kill names its strike on the death page in plain words, never a placeholder name (`StrikeWords`); a creature's fight is a fight for the whole game, so no tip, unlock banner or restless squad's radio call comes in the middle of one (`ReadoutFocus.CreatureFight`, held by `CreatureFightTests`); a kill that does not pay says why (KILLS PAY ONLY WHEN IT CAN GET AT YOU); what lives where can be learned at a glance, each kind of world led by its own animal | Unchanged: a development-only playtest log (gap 9); nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | The walkers' legs reach the ground they stand on, on any slope (measured offline: no foot drawn more than 3 cm off walking straight); creatures lie with the ground and fly over cliffs without passing through them | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | The Strider, the Sprinter, the Roller and the Screamer live on the worlds' ground, each kind of world with its own animals, more of them each ante, their kills paying toward the ante when they could answer the player (`LandCreatures`, `LandField`, `LandReach`, held by `LandRulesTests`); the Roller's crash only against something solid | Creatures and the camps ignore each other in the fights the placement makes likely (gap 12); the three cave and burrow creatures are not on the worlds yet; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 9 (28 Nov 2026): after the playtest log

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | +1 | The editor and development builds keep, for each run, what every protocol of passes 1 to 8 asks a playtest to count, and write it as plain text at the run's end (`PlaytestLog`, `PlaytestReport`, held by `PlaytestLogTests`): each creature's warning and whether the player moved across on its mark (checked every frame, `DodgeRules`), whether it hurt; whether an animal could really have been seen (the ground between, `SightLine`); hits by where they landed and where the aim line lay; what each kill paid by the ante's own answer; the notes really shown; the unlock moments; the music heard. Counts only, on two clocks. Only a playtest can now say whether the game is understood | A Deck playtest, counted from the log; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Unchanged | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | Unchanged | Creatures and the camps ignore each other in the fights the placement makes likely (gap 12); the three cave and burrow creatures are not on the worlds yet; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 10 (3 Dec 2026): after creatures and the camps

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | The new fights add no rule to learn: a creature's strike lands on whoever stands in it, by the warning and reach the player already knows, and a soldier's bullet stops at whatever it meets first; a warning at a soldier is heard, and goes on the visor the moment its strike could reach the player (`WarningAim`), so no strike that can hurt them comes without its arc; a heavy shot at a creature still shows its aim line; a creature a soldier finishes pays only as the player's ASSIST, for a hit that did more than glance in the last 10 s, the same rule as a soldier a creature finishes; the playtest log counts the new fights for the design review's protocol | A Deck playtest, counted from the log; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Unchanged | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | The four land creatures and the camps notice each other (`CampFightRules`, `CampFight`, `MannequinCombat.Beasts`, held by `CampFightRulesTests` and `CampFightWiringTests`): a claw, bite, roll or scream that lands on a soldier takes pieces off by the people's own rules (a claw the arm or leg it lands on, a roll both legs, two claws to the chest leave a head), soldiers' bullets stop at a creature, a creature goes after whoever hurt it last and, out on a world, after a soldier clearly nearer than the player, and a squad turns its guns on a creature that is after it, yet always answers the player's own shots; leading an animal into a camp, or a squad onto an animal, is a choice the player can make, and hiding on a tower over the fight pays nothing | The Ambusher, the Cave hunter and the Blind stalker are not on the worlds yet (gap 13); nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 11 (3 Dec 2026): after the Blind stalker in the cave networks

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | The caves add no rule to learn: the stalker warns, takes aim and strikes as it does in the practice range, its tell (a click and a kick of its gills each time it takes a new place) says when it has heard the player, it is never seen appearing, and a kill from somewhere it could never reach (outside a way in, across a shaft's mouth, up on the jets) pays nothing and says so, as on the land | A Deck playtest, counted from the log; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Unchanged | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | The cave networks have an animal that hunts by ear (`CaveField`, `CaveStep`, `CaveCreatures`, held by `CaveCreatureTests` on the real networks): one to a network, in its deepest dark room, more lived in each ante; it walks the network's own floor anywhere in it, finds its way along the passages and up and down their banks (130 of 130 chases from a lair to the next room bite, 85 of 85 from a lair to every room, and it goes home), bites someone lying flat, never lunges through rock or over a pit, and fights the camps by pass 10's rules; stealth now decides a fight with an animal, not only with soldiers. The tests also fixed the networks themselves: every way in left its room by a ledge of 1 to 3 m and a fifth ran over or under another passage | The Cave hunter (the brief's roof-dropper) and the Ambusher (soft ground) are still only in the practice range (gap 13); the stalker does not hear soldiers who fire (pass 11's design review); nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

## Pass 12 (3 Dec 2026): after the Cave hunter in the cave networks

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | The second cave animal adds one sound to learn and no rule: a dry chitter the moment it sees the player afresh (`creature.hunter.spot`, held to the marks by `qa.py`'s `calls`), which comes before every warning in the tests (1.5 to 7.7 s from its lair, 0.18 to 0.70 s across a small room); then the rear, the aim and the strike it has in the practice range. A shot from out of its sight tells it where the shot came from, not where the player is now, and a kill from somewhere it could never reach pays nothing and says so, as for the stalker | A Deck playtest, counted from the log (which counts its calls and the time from a call to its warning); nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Both cave animals' bodies now lie on the path their heads took, never in the rock (0 node-frames in 16 way-in tests where the dragged bodies had up to 2,737); otherwise unchanged | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | The cave networks have a sight hunter beside the ear hunter (`CaveField.KindOf`, `HunterBrain` with a `Ground`, held by `CaveHunterTests` on the real networks): which one lives in a network follows the kind of cave (most lava tubes, few karst or ice caves); it sees from nearer in the dark and from nearer still a crouched or prone player until it has spotted them, finds its way along the passages and round by them to a shaft's far side, bites (130 of 130 chases from the next room, 85 of 85 from its lair to every room), runs back after a strike and comes again, looks about where it lost someone and gives up, and fights the camps by pass 10's rules. Stealth against it is breaking its sight; against the stalker, keeping quiet | The Ambusher on soft ground and the stalker hearing soldiers who fire (gaps 12 and 13); the hunter's drop from a roof; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

The full rule tests ran before the pass's last two fixes (a lair too small for the hunter is the stalker's; under a
shaft it goes round by the passages): 3,361 passed, 0 failed, 1 skipped. After the fixes the classes they touch were run
again (the cave, stalker, hunter, camp, creature kill and playtest log tests): 144 of 144 passed. The runtime compiles
apart from the two known `excludeLayers` errors.

## Pass 13 (3 Dec 2026): after the Blind stalker hears the camps' guns

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | The stalker's new rule is the one the player already knows: a shot is a shot to it, whoever fires it, and it goes for the nearest sound. Its click now always means "it has your place" (only for the player's place; going for a soldier its gills kick silently), someone touching it is always whom it is after (never brushed past on a hidden timer), and the first lure names the rule once over the crosshair, in the aim lines' place and with their limits (IT GOES FOR THE NEAREST SOUND · THEIRS TOO) | A Deck playtest, counted from the log (lures, how each ended, hurts soon after one); nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Unchanged | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | The Blind stalker hears the camps' guns in its cave (`CampEar`, `CampSide.Listen`, held by `CaveEarTests` on the real networks): a soldier's shot is as loud to it as the player's own, it goes for the nearest sound, goes on to where it last heard a gunfight that pauses or stops, and bites the soldier it finds (32 of 32 gunfights, 32 of 32 gunfights of two bursts, 18 of 18 lone marksmen; never heard over its roof); a player who draws it and goes quiet leaves it the guns (46 of 46), and a player it hears nearer keeps it (12 of 12). So a player can plan to set it on a camp, and its cave asks two things: keep quiet, and know who is louder than you | The Ambusher on soft ground (gap 13); the hunter's drop from a roof; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

The full rule tests ran after the pass's last fixes: 3,378 tests, 3,377 passed, 0 failed, 1 skipped (the cabin bake
check). The runtime compiles apart from the two known `excludeLayers` errors.

## Pass 14 (3 Dec 2026): after the Ambusher lives in the sand

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | Where the worm can get you can be seen: the sand has a colour of its own (`PlanetTerrain.ColorAt`), paler or darker than the ground it lies on, coming in over a few metres where its sand begins (a typical colour difference of 9 to 32 at the 23 edges tested on four worlds; 5 is plain), from the ship and from the edge of the dunes; a kill from where it could never reach says why (IT CANNOT LEAVE ITS SAND · NO PAY OUT OF REACH). The design review would have taken a point for an edge the player could not see; the colour closes it | A Deck playtest; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Unchanged | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity |
| 4 | Enjoyable gameplay | 7 | = | The Ambusher lives in the sand of Mars, Titan, inside Saturn and Earth's dune fields (`BurrowField`, `BurrowGround`, `BurrowReach`, held by `AmbusherInTheSandTests` on the real terrain): sand is exactly where the dunes are drawn, burrows are seeded per world, a worm is woken buried and never leaves its sand; a player just off the sand is felt, tunnelled to and struck on all four worlds, one on the rock past its strike or perched over it never is and its kill pays nothing; its hold lets go of someone driven off or lifted clear. The dunes are a choice of route with a known danger, and Titan and Saturn have a third kind of animal | Its fights with the camps (next pass); giving way within the shared cap; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five | Moves with the other five, and with a playtest |

The full rule tests ran after the pass's last fixes: 3,398 tests, 3,397 passed, 0 failed, 1 skipped (the cabin bake
check). The runtime compiles apart from the two known `excludeLayers` errors.

## Pass 15 (3 Dec 2026): after the Ambusher and the camps

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | The worm's rule toward the camps is the player's own: whoever walks on its sand is felt by the same steps and shots, the nearest steps win, and the first turn to a soldier names the rule once over the crosshair (IT GOES FOR THE NEAREST SOUND · THEIRS TOO); its warning at a soldier reaches the visor only once its jaws could reach the player, so an amber arc still means "you"; soldiers turn their guns on it as the sand breaks, so their fire shows where it rises | A Deck playtest; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Unchanged | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity. In the cloud: the pieces in gap 14 |
| 4 | Enjoyable gameplay | 8 | +1 | The Ambusher fights the camps by feel (`docs/reports/ambusher-and-the-camps.md`, held by `AmbusherAndTheCampsTests` and `AmbusherAndASquadTests` on the real sand of four worlds): soldiers walking into its sand are taken as the player would be (128 of 128), it goes only for soldiers it could come up and strike, its hold costs a soldier a shin unless the squad shoots it loose, and then it gives the camps up for 20 s; in a model of the game's own soldiers (never a playtest) a lone soldier is taken on its first ambush about half the time and a squad of three loses a man in about a third of its fights, none longer than 45 s. A worm lying in wait far off gives its place to a nearer haunt, out of sight. Every land and cave creature now lives where the brief puts it and fights the camps (the swimmers never meet them), so a player can lead a squad into a worm's sand, a stalker's cave or a Strider's path. What is left for this line waits on the Deck or a playtest's answer: the Cave hunter's drop from a roof and the skitter of its legs (pass 12's design review), soldiers taking cover from a creature and a squad's voices (pass 10's), the sea's surface (gap 11) | A Deck playtest; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five; line 3 holds it | Moves with the other five, and with a playtest |

The full rule tests ran after the pass's last fixes: 3,418 tests, 3,417 passed, 0 failed, 1 skipped (the cabin bake
check); one old wiring test was brought up to date on the way (its pinned line now waits out the worm's rest). The
runtime compiles apart from the two known `excludeLayers` errors.

## Pass 16 (3 Dec 2026): after the sounds the game asked for but never had

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | The worm tunnelling after the player is heard coming, by one rule (`Creatures/TunnelSound.cs`): heard while it moves under the ground, silent while it waits, its grind falling away as it comes up so its heave, the tell, is heard clear; one sound however many worms. Every looping sound in the world now falls silent with distance and fades out where it was | A Deck playtest; nothing heard in Unity |
| 3 | Strong aesthetics | 6 | = | Every sound the game names now exists, held by a rule test that reads every name in the code (`SoundCoverageTests`): the creatures' pieces pop like a person's of their size, and the prize envelope has eighteen sounds of its own (`tools/audio/sfx/envelope.py`): dry paper, wax and card that never ring like the clock, stars and six reveals in D that grow with the rarity and stand apart from every other reward, and a sound for each kind of prize lifted clear of every reveal (`qa.py` plays each over each). Every envelope builds up the same until its seal cracks (constitution rule 9). All measured, none heard (`docs/reports/missing-sounds.md`) | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity. In the cloud: the pictures in gap 14 and Part B Milestone 8's heat shimmer (gap 15) |
| 4 | Enjoyable gameplay | 8 | = | The worm can be heard coming from where it starts after someone (about 26 m), so it can be turned to, waited for or stepped away from; the log counts what came of each run with the sound on and off | A Deck playtest; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | A prize's kind is heard as well as seen | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five; line 3 holds it | Moves with the other five, and with a playtest |

The full rule tests ran after the pass's last fixes: 3,449 tests, 3,448 passed, 0 failed, 1 skipped (the cabin bake
check). The envelope's test file had been left out of the cloud run without a word (a string in one of its checks named
the engine's namespace, which the rules project takes as the mark of a Unity file); rewritten, its 20 tests ran. The
runtime compiles apart from the two known `excludeLayers` errors. `tools/audio/qa.py`: PASS, 0 failed, the eight older
warnings.

## Pass 17 (4 Dec 2026): after the launch's heat shimmer

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | Unchanged: the shimmer carries no meaning to learn, and never touches the cabin, the console, the readouts or the landing camera | A Deck playtest; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | The last of Part B Milestone 8's six launch pieces: the view through the air the engines heat over the pad swims and fades as the ship climbs (`Launch/HeatShimmer.cs`, `OA_Shimmer.shader`, the same sums step for step). At a real lift-off on Earth the seat sees about 2.6 px for two seconds and a pole camera 2.7 px for four, Mars less, the Moon nothing; it is drawn for a camera only while it can move a pixel half a pixel, and warmed up on the pad so the first lift-off makes nothing new. Held by 32 rule tests on the real ship's numbers and judged in offline pictures at the Deck's 1280 x 800, none of it seen in Unity (`docs/reports/heat-shimmer.md`) | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity. In the cloud: the pictures in gap 14 |
| 4 | Enjoyable gameplay | 8 | = | Unchanged | A Deck playtest; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Every run's first moment now has all of the launch Part B asks for: smoke, grit, light, shake, the roar and the heat | Moves with the other five, and with a playtest |

Line 3 stays at 6: what holds it there is the guns, the seat view and nothing of the realism passes seen in Unity, and
the shimmer is one piece of one milestone, judged only offline. The full rule tests ran after the pass's last fixes:
3,481 tests, 3,480 passed, 0 failed, 1 skipped (the cabin bake check). The runtime compiles apart from the two known `excludeLayers` errors. The offline shader check: no failures.

## Pass 18 (4 Dec 2026): after sand that looks like sand

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | Where the worm can be is now seen underfoot as well as in the ground's colour: on its sand no stones and the wind's ripples, changing over a few metres where the colour does and where its world ends (8.8 m across half of the edges measured on Mars and Titan, against 46.5 m had the relief followed the share of sand). Its heap stays a shade darker than the sand it is made of, and can be turned back to its old paint to compare | A Deck playtest; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Gap 14's three pictures (`docs/reports/sand-look.md`): sand drawn as sand near the eye (`GroundRelief`, the shader's sums in C# step for step: no stones, lower hummocks, lopsided ripples that wander, turn and break, never finer than four dots of the Deck's picture); the worm's heap in the colour of the ground it is thrown up from, a shade darker, on Mars, Titan, Saturn and Earth alike (it was two to five and a half times off the sand's brightness); the worm's far copy cut evenly, 4,656 triangles as drawn (was 6,395) and within a few millimetres of the full model where the old one was a box and tubes. Judged only offline (`tools/terrain_view`, Blender with the game's pictures, the Deck's shader compiler) | Unchanged: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity. In the cloud: the other creatures' far copies (gap 16) |
| 4 | Enjoyable gameplay | 8 | = | Unchanged | A Deck playtest; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five; line 3 holds it | Moves with the other five, and with a playtest |

Line 3 stays at 6: gap 14 closes, but what holds the line is the guns, the seat view and nothing of the realism passes
seen in Unity, and the design review found gap 16 open. The full rule tests ran after the pass's last fixes:
3,505 tests, 3,504 passed, 0 failed, 1 skipped (the cabin bake check). The runtime compiles apart from the two known `excludeLayers` errors. The offline
shader check: no failures. The ground shader on the Deck's GPU (offline): 56 vector registers and 18 waves, unchanged,
2.4% more estimated work a pixel.

## Pass 19 (4 Dec 2026): after every creature's far copy

| # | Criterion | Score | Change | Evidence | Biggest gaps |
|---|---|---|---|---|---|
| 1 | Clear goal | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 2 | Easily understandable | 8 | = | A creature now reads as the same animal where it changes to its far copy (its armour, its weak place, which way it faces), and the Pack biter's warning is always shown on its full model, as every creature's already was | A Deck playtest; nothing seen in Unity |
| 3 | Strong aesthetics | 6 | = | Gap 16 (`docs/reports/creature-far-copies.md`): every creature's far copy measured six ways from where the game first shows it, at the size each piece is drawn (`CreatureFarCopyTests`, 56 cases: the surface both ways within half a pixel, no hard lines of light the full model does not draw, each side of a thin shape lit as that side, the pictures at the full model's size, the colours as the Deck sees them), and all nine cut again by one method that gives every shape the same error (`oa.thin(..., fit=True)`). Pass 18's far copies fail 31 of the 56 (nine for carrying wound pieces never drawn) and the new ones none: within 0.32 of a pixel where they change, no hard line the full model does not draw (was up to 6.2 m a square metre), pictures stretched on at most 1.6% (was 48.6% of the Roller's plates), colours within 0.141 (was 0.40), the same triangles, 9% fewer corners, a quarter less on disk. In a crowd the full places now go to what is drawn largest. Judged only offline, in Blender with the game's pictures | Unchanged and not the cloud's: the guns (Matthew's downloads), the seat view (PR 72), nothing of the realism passes seen in Unity. Nothing left for line 3 in the cloud |
| 4 | Enjoyable gameplay | 8 | = | Unchanged | A Deck playtest; nothing seen in Unity |
| 5 | Fun unlockables | 8 | = | Unchanged | Nothing left that can be closed without the Deck |
| 6 | All-round fun | 7 | = | Moves with the other five; line 3 holds it | Moves with the other five, and with a playtest |

Line 3 stays at 6: gap 16 closes, but what holds the line is the guns, the seat view and nothing of the realism passes
seen in Unity (the design review agrees, and says nothing for line 3 is left in the cloud). The full rule tests ran
after the pass's last fixes: 3,556 tests, 3,555 passed, 0 failed, 1 skipped (the cabin bake check), the 51 new ones
confirmed to run in the cloud. The runtime compiles apart from the two known `excludeLayers` errors.

**The loop stops here.** Every line that the cloud can move is at 8; line 3 waits on Matthew's two decisions (the gun
packs, PR 72) and, with line 6, on a Deck playtest. The one cloud step left is small next to those: measuring the
people's far copies the creatures' way (gap 17).

## Gaps, biggest first

1. ~~**Unlockables: goal unlocks.**~~ Done in pass 1.
2. ~~**Understandable: creature tells.**~~ Done in pass 2.
3. ~~**Goals and gameplay: creature kills pay; the music hears being hurt and hunted.**~~ Done in pass 3.
4. ~~**Unlockables: envelope prizes do something.**~~ Done in pass 4 (the Locker).
5. ~~**Unlockables: reach.**~~ Done in pass 5 (earned looks).
6. ~~**Unlockables: Celestial effects drawn.**~~ Done in pass 6. Paintings framed on the cabin wall stay blocked on
   the five public-domain pictures.
7. ~~**Understandable: where to shoot a creature.**~~ Done in pass 7.
8. ~~**Gameplay: land creatures on the real worlds.**~~ Done in pass 8 (the Strider, the Sprinter, the Roller and the
   Screamer; the Ambusher, the Cave hunter and the Blind stalker wait for soft ground and caves).
9. ~~**Understandable: a development-only playtest log.**~~ Done in pass 9 (`docs/reports/playtest-log.md`). It has to
   be checked once against a recording before its counts are trusted.
10. **Aesthetics: the guns** (blocked on Matthew's downloads) and the seat view (PR 72's card).
11. **Gameplay: shots and the sea's surface.** Bullets pass through the sea both ways; stopping them at the surface
   would make "get in the water with them" a rule you can see, but lets a swimmer dive out of gunfire (pass 3's design
   review). A design question to settle before the seas get more creatures.
12. ~~**Gameplay: creatures and the camps notice each other.**~~ Done in pass 10 for the four land creatures
   (`docs/reports/creatures-and-camps.md`), in pass 11 for the Blind stalker, in pass 12 for the Cave hunter (which
   sees soldiers through the network's rock as it sees the player) and in pass 13 for the stalker hearing soldiers who
   fire (`docs/reports/stalker-hears-gunfire.md`: a plan to lure it into a camp, pass 11's design review). Soldiers
   taking cover from a creature, a creature hearing a soldier who is not firing and a squad's voices on meeting one
   wait for a playtest to ask for them.
13. ~~**Gameplay: the cave and burrow creatures on the worlds.**~~ The Blind stalker is done in pass 11
   (`docs/reports/cave-creatures.md`), the Cave hunter in pass 12 (`docs/reports/cave-hunter.md`), the Ambusher in
   pass 14 (`docs/reports/ambusher-in-the-sand.md`: it lives in the sand, which is where the dunes are drawn, and the
   sand has a colour of its own) and the Ambusher and the camps, with giving way within the shared cap, in pass 15
   (`docs/reports/ambusher-and-the-camps.md`). Left for the Deck to judge first: the hunter's drop from a cave roof and
   the skitter of its legs (the brief; pass 12's design review). Line 4 has nothing more that can be built in the cloud.
14. ~~**Aesthetics in the cloud: line 3's pieces that need neither the Deck nor Matthew.**~~ The worm's tunnelling
   sound was done in pass 16 (`docs/reports/missing-sounds.md`), and the rest in pass 18 (`docs/reports/sand-look.md`):
   the ground's mesh carries the sand, the ground shader leaves its stones off it and draws the wind's ripples on it,
   the worm's heap takes the colour of the ground under it, and the worm's far copy is cut evenly to 4,656 triangles
   as drawn. Left for the Deck: whether the ripples hold still at 1280 x 800, and whether the heap is still seen coming.
15. ~~**Aesthetics in the cloud: the launch's heat shimmer.**~~ Done in pass 17 (`docs/reports/heat-shimmer.md`): drawn
   from `LaunchModel.Shimmer`, for the camera filling the screen and only while it can be seen, judged offline at the
   Deck's screen size over a real lift-off. Left for the Deck: whether it reads as heat, whether it makes landing
   harder, and what it costs (the report's protocol; On Pole Cameras is the first dial to lower).
16. ~~**Aesthetics in the cloud: the other creatures' far copies.**~~ Done in pass 19
   (`docs/reports/creature-far-copies.md`): every creature's far copy measured six ways from where it is first shown
   (the surface both ways in pixels at the size it is drawn, hard lines of light, each side of a thin shape lit as
   that side, picture stretch, colours as the Deck sees them; `CreatureFarCopyTests`) and all nine cut again by a fit
   that gives every shape the same error, the wounds left out and the shading carried a stretch of faces at a time.
   The Pack biter is drawn in full before it can take its turn, and full places in a crowd go to what is drawn largest.
   Left for the Deck: whether any creature pops where it changes (the report's protocol).
17. **Aesthetics in the cloud: the people's far copies measured the creatures' way.** The four soldiers' far copies
   (`EnemyFar` and the others; Matthew's Tripo trooper and the three script-built kinds) are cut by the old method and
   held only to their triangles, corners and holes (`ModelFileTests`). Measuring them as the creatures' are needs their
   own scales (0.85 to 1.3), ranges (20 to 31 m) and, for the three untextured kinds, corner colours in place of the
   pictures. Small next to the playtest: worth doing if the Deck shows far copies popping, or if the loop goes on while
   the playtest waits.
