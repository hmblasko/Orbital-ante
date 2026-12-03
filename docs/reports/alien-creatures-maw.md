# Alien creatures: the Drifting maw, review follow-up (3 Dec 2026)

The Drifting maw and the Pack biter went into the playtest branch on 27 Nov 2026 (`alien-creatures-swimmers.md`). This is the follow-up: the fixes from the three agent reviews of the Maw that were not in that merge, and its sounds. The description below is the Maw as it now stands.

The eighth of Matthew's nine: the **Drifting maw** (placeholder name), from the megamouth shark. It is the first creature that swims, and the first that lives outside the combat arena: it is seeded into the deep seas of the worlds that have one.

**Nothing here has been run in Unity.** The pictures are Blender's, drawn from the game's model and the game's own movement rules; they are not Unity screenshots.

## What it is

A dark, soft-bodied shark about 7.5 m long whose whole front is mouth: a broad blunt head, a lower jaw that drops away, a pale ribbed mouth inside, long front fins, a back fin and a long-topped tail. Its body is one outline cut at its joints (Matthew, 26 Nov 2026: not "blocky and cheaply made in blender"), so every length has its own piece and bends without a seam. The roof of the mouth and the scoop of the jaw are hollows in the skull and jaw, not shapes stuck on.

- **It only cares about someone in the water.** It cruises a slow circle about its haunt. Hurt by someone who is not in the water, it swims off and down.
- **It warns for 1.4 s.** It comes slowly, level with you, and opens its mouth with a long low groan. Part way through the mouth falls wide: from then on it is aimed and no longer follows you.
- **It draws you in for 2.6 s.** A cone in front of the mouth, 13 m long, pulls hardest at the mouth and least at the edge. Pale rings race in along the cone, so where the rings are is where the pull is. It can only swing round slowly while it pulls, so the way out is sideways. A rule test shows the suit's own jets get out of the side of the cone in time.
- **Reach its mouth and it holds you**, bites three times for 10 each and spits you out. Then it hangs spent for 2.4 s. That is the opening.
- **A shot down its open throat does two and a half times the damage,** and two rifle shots there in one go make it choke and let go. The throat can only be hit while it is pulling or holding, and only from in front, so the reward is for facing the pull.
- **Fins come off.** A front fin (60) steers, the back fin (45) steadies, the tail fin (90) drives; each one lost makes it slower or clumsier. The jaw (100) seals the mouth and bites: with no jaw it makes off once and after that only drifts.
- **It dies two ways:** through its body (320) or its skull (420). Dead, it comes apart at every joint.

## In the seas

`SeaField` picks seeded haunts over deep water on each world with a sea (at least 16 m deep, 240 m apart, as many as that world's share of deep sea asks for, 1 to 30). `SeaCreatures` wakes the nearest haunt's animal when the player comes within 170 m, puts it away past 260 m, keeps at most two alive at once and remembers the dead for the run. The search for haunts runs on a background thread.

In the combat arena there is no water, so one swims in the air just over the ground as a stand-in, and slides the player over the ground instead of pulling them through water.

## Sounds

Its own, made by code in `tools/audio/sfx/creature.py`: `creature.maw.gape`, `creature.maw.inhale`, `creature.maw.choke`.

## What changed

- `Scripts/Runtime/Creatures/`: `MawLayout`, `MawBody`, `MawAnimator`, `MawBrain`, `SeaRules` (plain C#); `Maw`, `SeaCreatures` (Unity side); `CreatureConfig.maw`, `seas`, `arenaMaws`; `ScreamRings.Inward`.
- `Astronaut.Draw` (a pull on someone standing on the sea floor) and `FpsController.Push` (a slide on top of the arena player's own walking).
- `tools/blender/build_creatures.py`: the Drifting maw, textured at 2048, and its far copy; `oa_materials.py`: `sharkskin`. `tools/blender/creature_dump`: its scenes (`MawDump.cs`).
- `Resources/Models/Maw.bytes`, `MawFar.bytes`, `Textures/Maw_*.png`; four sound files.
- Rule tests `MawRulesTests`, `SeaRulesTests`.

## Constitution

- **1, fun core:** a new verb: get out of the way sideways, or turn and shoot down its throat.
- **2, agency:** flee the cone, face it for the throat shot, cut its fins so it cannot follow, or stay out of the water.
- **3, learnable challenge:** nothing is random. The mouth falling wide says it is aimed; the rings show the pull. No hidden health.
- **4, discovery:** the seas now hold something.
- **5, legible risk and reward:** the best damage is in the most dangerous place.

## Tested

- `dotnet test tools/rules-tests`: 3,018 passed, 1 skipped, 0 failed, including the Maw's rules, the model file against the layout, and the sea haunts.
- The Unity-side code compiles against reference assemblies with no errors.
- The model, far copy and poses were looked at in Blender stills (swim, open mouth, losing fins). The far copy is seen from inside 0.00% of the time.

## Agent review

- **game-designer:** the throat hitbox was open all the time, which rewarded shooting a closed mouth; it is now there only while it pulls or holds. The warning could start from above or below, where the cone would miss; it now needs the player level. The jaw was too cheap to shoot off (now 100). Haunts per world now follow the share of deep sea. The escape test now uses the suit's real numbers.
- **unity-reviewer:** the held player was sent to the wrong point (now the chest to the mouth); someone standing on the sea floor was not pulled (`Astronaut.Draw`); the arena used a second `CharacterController.Move` (now `Push`); shallows now count as blocked; a throat hit from the side counts as skull; the hold is skipped while the tether is taut; the model and far copy are checked and warmed before a spawn.
- **deck-performance:** the haunt search moved to a `PlanetJobs` job; the sea floor is read five times a second, not every frame; the flow is read once; the throat collider is written only when it changes.

## Unverified and not built

- Not run in Unity: the look in water, the pull's feel in the suit, the hold and spit, shooting the throat while held, frame times.
- A Maw put away because the player left comes back whole.
- Overdraw while held inside its mouth is not measured.
- `steadySeconds` (no second choke too soon) rarely applies with the present numbers.
- Titan's seas get none (too shallow by the present rule).
- Bubbles, the water darkening near it and luring by its glowing lip (the brief) are not built.
- The Pack biter (tigerfish) has no sounds of its own yet.
