using System;
using System.Collections.Generic;
using OrbitalAnte.Core;
using OrbitalAnte.Planets;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// The creatures that live in the worlds' cave networks: the Blind stalker (Ralph loop pass 11) and the Cave hunter
    /// (pass 12). A new kind goes at the end.
    /// </summary>
    public enum CaveKind { Stalker, Hunter }

    /// <summary>
    /// The ground a cave creature walks out on a world (a cave network), for its brain: every place is in its own space now
    /// (creature space). Given to the Blind stalker's brain since Ralph loop pass 11 and to the Cave hunter's since pass 12;
    /// null in the practice range, where both keep to their old rules (flat open ground, nothing in the way but what stops
    /// them).
    /// </summary>
    public interface ICaveGround
    {
        /// <summary>A place in its own space now, kept where the world keeps it (on the floor under it), so it stays put however it moves and the world turns.</summary>
        Vec3d Hold(Vec3d here);
        /// <summary>A kept place, in its own space now.</summary>
        Vec3d Recall(Vec3d held);
        /// <summary>Where to head next for a place: the place itself if it can walk there straight, else the next turn of the passages.</summary>
        Vec3d Way(Vec3d place);
        /// <summary>Whether it could strike straight at a place from where it stands: no wall, pit or other level between (<see cref="CaveStep.LungeClear"/>).</summary>
        bool Straight(Vec3d place);
    }

    /// <summary>
    /// The dials for the creatures of the cave networks (Ralph loop pass 11, gap 13), on <c>CreatureConfig.caves</c>.
    /// </summary>
    [Serializable]
    public sealed class CaveFieldRules
    {
        /// <summary>Untick to leave the caves to the camps.</summary>
        public bool creaturesInCaves = true;
        /// <summary>
        /// Its animal is woken when the player is this near its room (metres, straight through the rock, which in a cave is
        /// about a room or two away) and put away beyond the second. The camps in a cave wake at the same 70 m. It is never
        /// woken where the player could watch it appear, however near or far: rock must stand between their eye and both the
        /// middle of its room and where it will lie (<see cref="CaveField.RockBetween"/>).
        /// </summary>
        public float wakeRange = 70f, sleepRange = 110f;
        /// <summary>The most cave creatures awake at once. The Steam Deck's limit (each one feels the cave's shape as it walks), not the design's.</summary>
        public int liveCap = 1;
        /// <summary>
        /// One lying still, after nobody, gives up its place (<see cref="liveCap"/>) to a lair this much nearer the player
        /// (metres), where neither can be seen from where they stand: a world can hold two networks, and one woken as the
        /// player went by on the surface must not keep the other's animal asleep.
        /// </summary>
        public float giveWayBy = 20f;
        /// <summary>
        /// How far from its lair along the ground it goes after a sound (metres). 0, the default, is the whole network: the
        /// cave is its range, and it goes home when it loses the player (pass 11's design review: a circle round the lair
        /// was a line nobody could see, and most of a network's rooms lay beyond it). A territory is a figure over 0.
        /// </summary>
        public float roam = 0f;
        /// <summary>
        /// More of them each ante, as on the land: this share of the networks' haunts is lived in at the first ante, and
        /// every one from <see cref="allFromAnte"/> (a haunt lived in at one ante is lived in at every later one).
        /// </summary>
        public float firstAnteShare = 0.5f;
        public int allFromAnte = 3;
        /// <summary>
        /// The steepest floor it walks (rise over run, over the half metre ahead: <see cref="CaveStep"/>). A network's
        /// passages are cut no steeper than about 0.6, but where two meet one floor can stand most of a metre over the other
        /// (on six seeds, 9 of 308 passages have a half metre rising or falling more than 0.45 m, at most 0.85 m, since
        /// pass 11 put the floor under every stretch's round end on the passage's own; before, the foot of every ramp was
        /// a lip, and 38 chases between lairs and their next rooms got through at 1.6, 36 at 1.2). No shaft is ever
        /// walked: its floor is out of reach.
        /// </summary>
        public float steepest = 1.6f;
        /// <summary>
        /// How loud one of the camps' soldiers is to the Blind stalker between shots, once it goes after them (a walk is 1,
        /// the player's shot 2): they fight and do not sneak, so it hears them a little further than someone walking. A
        /// soldier's shot is as loud to it as the player's own, from the suit's dials (Ralph loop pass 13).
        /// </summary>
        public float soldierNoise = 1.5f;
        /// <summary>
        /// Seconds the Blind stalker goes on after a soldier it has stopped hearing, to where it last heard them (Ralph loop
        /// pass 13, <see cref="CampEar.Memory"/>). A squad's pause between bursts (0.6 to 1.3 s) and a marksman's between
        /// shots fall well inside it, so a gunfight that pauses is not lost; a gunfight that ends lets it go within it.
        /// </summary>
        public float soldierMemory = 6f;
        /// <summary>
        /// The share of the networks the Cave hunter lives in, by the kind of cave (Ralph loop pass 12); the Blind stalker
        /// lives in the rest. Both are animals of the brief's caves: the stalker hunts by ear and the hunter by sight, so a
        /// network is either a place to keep quiet in or one to keep out of sight in, and which it is can be learnt from the
        /// cave, as each world's ground is led by its own animal (pass 8; the design review's ask): the wide, dark lava tubes
        /// of the Moon and Mars are mostly the hunter's, the wet karst of Earth (where the olm really lives) and the ice of
        /// Ganymede mostly the stalker's. Which one a network holds comes from its haunt's own seed, so it is the same for a
        /// seed whatever the ante, and the lair and its lot are the same whichever kind lives there.
        /// </summary>
        public float hunterShareLavaTube = 0.8f;
        /// <summary>The share of Earth's karst networks the Cave hunter lives in (see <see cref="hunterShareLavaTube"/>).</summary>
        public float hunterShareKarst = 0.3f;
        /// <summary>The share of Ganymede's ice networks the Cave hunter lives in (see <see cref="hunterShareLavaTube"/>).</summary>
        public float hunterShareIce = 0.2f;

        /// <summary>The share of networks of a kind of cave that the Cave hunter lives in (0 to 1).</summary>
        public float HunterShare(CaveStyle style) =>
            Math.Max(0f, Math.Min(1f, style == CaveStyle.LavaTube ? hunterShareLavaTube : style == CaveStyle.Ice ? hunterShareIce : hunterShareKarst));
    }

    /// <summary>What became of a step on a cave network's floor (<see cref="CaveStep.Try"/>).</summary>
    public enum CaveStepResult { Taken, Wall, NoFloor, TooSteep }

    /// <summary>Where someone's boots are, to a walker on a cave network's floor (<see cref="CaveStep.FootOf"/>).</summary>
    public enum CaveFoot { OnFloor, OutOfCave, NoFloor, HeldUp }

    /// <summary>
    /// A step on a cave network's own floor (Ralph loop pass 11): the walls and floor are the network's shape, felt for,
    /// so no collider is needed (the walls are solid only near the player). Plain C#, in the network's body's space,
    /// "up" away from the body's middle. Refused for no floor within reach (a pit, a shaft between levels), for rock in
    /// front of its head both low and at <see cref="SnoutHigh"/> (a wall; low only is a bank it climbs), and for floor
    /// steeper than it walks, measured over the step and, if that looks too steep, again over the half metre ahead (a
    /// bump in the floor is not a wall); going down, only for a lip deeper than <see cref="DropMost"/>. The network's
    /// passages are cut no steeper than about 0.6, but where two meet one floor can stand a metre over the other; an
    /// animal that pours itself over a bank takes that, and no shaft.
    /// </summary>
    public static class CaveStep
    {
        /// <summary>How far above the floor its head is looked for (low, then high), and how far ahead of its feet (metres).</summary>
        public const double SnoutLow = 0.46, SnoutHigh = 0.9, SnoutAhead = 0.36;
        /// <summary>Rock is this near (the signed distance, metres; negative is air): touching counts.</summary>
        public const double SnoutClear = -0.05;
        /// <summary>The floor is felt for this far down from a little over its feet (<see cref="CaveNetwork.FeetAt"/>).</summary>
        public const double FloorReach = 2.5;
        /// <summary>A slope that looks too steep over the step is looked at again over this run ahead (metres).</summary>
        public const double SlopeRun = 0.5;
        /// <summary>A step too short to measure a slope over is measured as this long (metres), so a creep is held to the same slope.</summary>
        public const double ShortestRun = 0.05;

        /// <summary>
        /// A step from <paramref name="at"/> (its feet on the floor) by <paramref name="step"/> (along the floor), both in
        /// the network's body's space; <paramref name="floor"/> is where its feet are put if it is taken.
        /// </summary>
        public static CaveStepResult Try(CaveNetwork network, Vec3d at, Vec3d step, double steepest, out Vec3d floor)
        {
            floor = at;
            double run = step.Magnitude;
            if (network == null || run <= 1e-9) return CaveStepResult.Taken;
            Vec3d up = at.Normalized, way = step * (1.0 / run);
            if (!network.FeetAt(at + step, out Vec3d found, FloorReach)) return CaveStepResult.NoFloor;
            if (network.Air(found + up * SnoutLow + way * SnoutAhead) > SnoutClear && network.Air(found + up * SnoutHigh + way * SnoutAhead) > SnoutClear)
                return CaveStepResult.Wall;
            double here = Vec3d.Dot(found - at, up);
            if (LandStep.TooSteep(here, Math.Max(run, ShortestRun), steepest))
            {
                if (!network.FeetAt(at + way * SlopeRun, out Vec3d ahead, FloorReach)) return CaveStepResult.NoFloor;
                double rise = Vec3d.Dot(ahead - at, up);
                // Down a lip it pours itself over as far as DropMost; up, no steeper than it walks.
                bool over = rise < 0.0 ? Math.Min(rise, here) < -DropMost : LandStep.TooSteep(rise, (ahead - at - up * rise).Magnitude, steepest);
                if (over) return CaveStepResult.TooSteep;
            }
            floor = found;
            return CaveStepResult.Taken;
        }

        /// <summary>
        /// The furthest it goes down a lip at once (metres, over the half metre ahead): further than the steepest floor it
        /// climbs allows, as an animal pours itself down a bank it would climb back up more carefully. (Pass 11's chases to
        /// every room of a network found lips falling 0.86 m in half a metre that it climbed, measured from their foot, but
        /// would not go down.) A shaft's floor is out of reach either way.
        /// </summary>
        public const double DropMost = 1.2;

        /// <summary>How far over someone's boots the cave's air is looked for, and how near it counts (metres).</summary>
        public const double InCaveAbove = 1.0, InCaveMargin = 0.5;

        /// <summary>
        /// True if someone whose boots are at <paramref name="feet"/> (the network's body's space) is in the cave: the air a
        /// metre over their boots is the cave's, or within half a metre of it. Someone on the ground over its roof, or outside
        /// a way in, is not.
        /// </summary>
        public static bool InCave(CaveNetwork network, Vec3d feet)
        {
            if (network == null) return false;
            return network.InsideAir(feet + feet.Normalized * InCaveAbove, InCaveMargin);
        }

        /// <summary>
        /// True if someone whose boots are at <paramref name="feet"/> (the network's body's space) is somewhere a walker on
        /// the network's floor cannot follow, however near: out of the cave (<see cref="InCave"/>), over no floor within
        /// reach (a pit, the shaft between levels) or more than <paramref name="above"/> metres over the floor under them
        /// (held up on jets, or in a jump). Which of these it is: <see cref="FootOf"/>.
        /// </summary>
        public static bool OffFloor(CaveNetwork network, Vec3d feet, double above) => FootOf(network, feet, above) != CaveFoot.OnFloor;

        /// <summary>
        /// How far under someone's boots a floor is looked for before they are said to be over none (metres): much further
        /// than a step, so someone high in a jump over a floor is held up over it, not over a pit.
        /// </summary>
        public const double HighReach = 8.0;

        /// <summary>
        /// Where someone whose boots are at <paramref name="feet"/> (the network's body's space) stands, to a walker on the
        /// network's floor (Ralph loop pass 12): on its floor, out of the cave (<see cref="InCave"/>), over no floor
        /// (a pit, the shaft between levels) or held up more than <paramref name="above"/> metres over the floor under them
        /// (on their jets, or in a jump). Anything but the floor is somewhere it cannot follow while it lasts.
        /// </summary>
        public static CaveFoot FootOf(CaveNetwork network, Vec3d feet, double above)
        {
            if (network == null) return CaveFoot.OnFloor;
            if (!InCave(network, feet)) return CaveFoot.OutOfCave;
            if (network.FeetAt(feet, out Vec3d floor, FloorReach))
                return Vec3d.Dot(feet - floor, feet.Normalized) > above ? CaveFoot.HeldUp : CaveFoot.OnFloor;
            // Nothing within a step under them: high over a floor further down, or over none at all.
            return network.FeetAt(feet, out _, HighReach) ? CaveFoot.HeldUp : CaveFoot.NoFloor;
        }

        /// <summary>
        /// Whether being there keeps someone from it, for a kill's pay (<see cref="LandReach.Step"/>'s cannotFollow): out of
        /// the cave and over no floor always, held up only while their jets hold them up (Ralph loop pass 12's design review:
        /// on the Moon and Ganymede a jump keeps the boots over its reach for about four seconds, the whole of
        /// <see cref="LandReach.KeptSeconds"/>, and comes down where it waits, so a kill late in a jump over it must still
        /// pay). It still never strikes at the floor under someone in the air.
        /// </summary>
        public static bool CannotFollow(CaveFoot foot, bool onJets) =>
            foot == CaveFoot.OutOfCave || foot == CaveFoot.NoFloor || foot == CaveFoot.HeldUp && onJets;

        /// <summary>How far apart a lunge's line is felt along (metres): a little over its snout's reach ahead, so no wall is missed.</summary>
        public const double LungeStep = 0.4;

        /// <summary>
        /// Whether it could lunge straight from <paramref name="from"/> (its feet on the floor) to <paramref name="to"/> (a
        /// place on the floor), both in the network's body's space: every <see cref="LungeStep"/> of the straight line along
        /// the ground is a step it would take (<see cref="Try"/>: floor under it, no wall, no lip too steep or too deep), and
        /// it ends within <paramref name="climb"/> of the place's height. Its own room, not a person's: the planner's
        /// <see cref="CaveNetwork.ClearBetween"/> asks a person's headroom and solid rock a metre and a half under the floor,
        /// and so refused every lunge on the thin lip round a shaft's mouth, where it stood a metre from someone it never
        /// bit (Ralph loop pass 11). Across the mouth itself there is no floor, so no lunge.
        /// </summary>
        public static bool LungeClear(CaveNetwork network, Vec3d from, Vec3d to, double steepest, double climb)
        {
            if (network == null) return false;
            Vec3d up = from.Normalized;
            Vec3d apart = to - from;
            Vec3d level = apart - up * Vec3d.Dot(apart, up);
            double run = level.Magnitude;
            Vec3d at = from;
            int steps = (int)Math.Ceiling(run / LungeStep);
            for (int i = 1; i <= steps; i++)
            {
                Vec3d step = from + level * (i / (double)steps) - at;
                Vec3d u = at.Normalized;
                step -= u * Vec3d.Dot(step, u);
                if (Try(network, at, step, steepest, out Vec3d floor) != CaveStepResult.Taken) return false;
                at = floor;
            }
            return Math.Abs(Vec3d.Dot(to - at, at.Normalized)) <= climb;
        }

        /// <summary>How much nearer a lone walker must have come to its step since it was planned to keep it (metres).</summary>
        public const double Gaining = 0.1;

        /// <summary>
        /// Whether a lone walker keeps the step it was given when a fresh plan for the same place would turn it back (the
        /// two steps on opposite sides of it along the ground): it does while it is still gaining on the step it has (nearer
        /// to it along the ground than where it stood when that was planned, by <see cref="Gaining"/>, and not gone past
        /// it). The planner judges a climb by its whole rise, so a waypoint up a bank it cannot climb is clear from four
        /// metres off and not from one: at the bank's foot the fresh plan turned it back, a metre back on again, and it
        /// walked circles there for ever (pass 11). Kept on, it walks into what stops it, is refused, and gives the place
        /// up. All in the network's body's space.
        /// </summary>
        public static bool KeepsStep(Vec3d from, Vec3d plannedFrom, Vec3d step, Vec3d fresh)
        {
            Vec3d up = from.Normalized;
            Vec3d toStep = Level(step - from, up), toFresh = Level(fresh - from, up), wasToStep = Level(step - plannedFrom, up);
            if (Vec3d.Dot(toStep, toFresh) >= 0.0) return false;
            if (Vec3d.Dot(toStep, wasToStep) <= 0.0) return false;
            return toStep.Magnitude < wasToStep.Magnitude - Gaining;
        }

        static Vec3d Level(Vec3d v, Vec3d up) => v - up * Vec3d.Dot(v, up);
    }

    /// <summary>Where one cave creature lives: a room of one of its world's networks.</summary>
    public struct CaveHaunt
    {
        /// <summary>Which network of its world: counted over the world's caves in order, only those that are networks.</summary>
        public int Network;
        /// <summary>The room it lives in (<see cref="CaveNetwork.Chambers"/>).</summary>
        public int Room;
        public CaveKind Kind;
        /// <summary>Its lot, 0 to 1: lived in once the ante's share is over it (<see cref="CaveField.Inhabited"/>).</summary>
        public double Lot;
        public int Seed;
    }

    /// <summary>
    /// Where the creatures of the cave networks live (Ralph loop pass 11; the Cave hunter since pass 12). Plain C#: no Unity
    /// types, safe on any thread.
    ///
    /// - One haunt per network, the Blind stalker's or the Cave hunter's (<see cref="KindOf"/>; a room too small for the
    ///   hunter's body whichever way it lies is the stalker's), in a room of its own: never a camp's room (it would be
    ///   fighting the camp before the player ever came), never a room a way in opens into (the first room is the
    ///   player's) and never one under a skylight (it lives in the dark). The deepest such room first; between rooms as
    ///   deep, the haunt's own seed decides.
    /// - A network with no such room has no haunt.
    /// - More haunts are lived in each ante, by the same rule as the land's (<see cref="LandField.AnteShare"/>).
    /// </summary>
    public static class CaveField
    {
        /// <summary>A cave kind's model, which is also its kind's name (for the credit and the playtest log).</summary>
        public static string ModelOf(CaveKind kind) => kind == CaveKind.Hunter ? HunterLayout.Model : StalkerLayout.Model;

        /// <summary>
        /// Which kind lives in a network of this kind of cave whose haunt has this seed (Ralph loop pass 12): the Cave hunter
        /// in <see cref="CaveFieldRules.HunterShare"/> of them. Its own roll from the seed, apart from the room's and the lot's.
        /// </summary>
        public static CaveKind KindOf(CaveFieldRules rules, CaveStyle style, int seed)
        {
            double share = rules != null ? rules.HunterShare(style) : 0.0;
            return KindRoll(seed) < share ? CaveKind.Hunter : CaveKind.Stalker;
        }

        /// <summary>A number 0 to 1 from a haunt's seed for its kind, unlike the room's pick and the lot (<see cref="LandField.LotOf"/>).</summary>
        public static double KindRoll(int seed) => new SeededRandom(seed ^ 0x2C1B3C6D).NextDouble();

        /// <summary>
        /// Whether a creature whose eye is at <paramref name="from"/> sees someone whose eye is at <paramref name="eye"/> in a
        /// network (both in its body's space): nearer than <paramref name="range"/>, with no rock between, and out of the
        /// cave counting as rock (Ralph loop pass 12, the Cave hunter's look in the dark: its look reads the network's own
        /// shape, so a wall stops it whether or not its colliders are built).
        /// </summary>
        public static bool Sees(CaveNetwork network, Vec3d from, Vec3d eye, double range)
        {
            if (network == null || range <= 0.0 || (eye - from).SqrMagnitude >= range * range) return false;
            return !RockBetween(network, eye, from);
        }

        /// <summary>True if a walk-in way in (not a shaft) opens into this room.</summary>
        public static bool IsEntranceRoom(CaveNetwork network, int room)
        {
            if (network == null) return false;
            for (int i = 0; i < network.Tunnels.Count; i++)
            {
                CaveTunnel t = network.Tunnels[i];
                if (!t.Entrance) continue;
                if (t.From == room || t.To == room) return true;
            }
            return false;
        }

        /// <summary>A room a creature may live in: no camp, no skylight, no way in opening into it.</summary>
        public static bool Lair(CaveNetwork network, int room)
        {
            if (network == null || room < 0 || room >= network.Chambers.Count) return false;
            CaveChamber c = network.Chambers[room];
            return !c.Camp && !c.Skylight && !IsEntranceRoom(network, room);
        }

        /// <summary>The room a network's creature lives in, from its seed: the deepest free room, or -1 for none.</summary>
        public static int PickRoom(CaveNetwork network, int seed)
        {
            if (network == null) return -1;
            int deepest = -1, count = 0;
            for (int r = 0; r < network.Chambers.Count; r++)
            {
                if (!Lair(network, r)) continue;
                int tier = network.Chambers[r].Tier;
                if (tier > deepest)
                {
                    deepest = tier;
                    count = 0;
                }
                if (tier == deepest) count++;
            }
            if (count == 0) return -1;
            int pick = (int)(((uint)seed >> 3) % (uint)count);
            for (int r = 0; r < network.Chambers.Count; r++)
            {
                if (!Lair(network, r) || network.Chambers[r].Tier != deepest) continue;
                if (pick-- == 0) return r;
            }
            return -1;
        }

        /// <summary>
        /// The distance between looks for rock along a line of sight (metres). No rock between two of a network's
        /// passages or rooms is thinner than 1.5 m (<see cref="CaveNetwork"/>'s own rule), so a wall is never stepped over.
        /// </summary>
        public const double SightStep = 0.75;

        /// <summary>
        /// True if rock lies on the straight line from an eye to a point (both in the network's body's space; the point
        /// itself is not looked at). Out of the cave counts as rock: someone on the ground above, or outside a way in, does
        /// not see into its rooms (a look down a skylight is missed). Stops at the first rock it finds.
        /// </summary>
        public static bool RockBetween(CaveNetwork network, Vec3d eye, Vec3d point)
        {
            if (network == null) return true;
            Vec3d line = point - eye;
            int steps = Math.Max(1, (int)Math.Ceiling(line.Magnitude / SightStep));
            for (int i = 0; i < steps; i++)
                if (network.Air(eye + line * (i / (double)steps)) > 0.0) return true;
            return false;
        }

        /// <summary>
        /// True if nothing of the rock stands between an eye and the air a metre over the middle of a room's floor (both
        /// in the network's body's space): someone there would see an animal appear in it.
        /// </summary>
        public static bool InView(CaveNetwork network, Vec3d eye, int room)
        {
            if (network == null || room < 0 || room >= network.Chambers.Count) return false;
            CaveChamber c = network.Chambers[room];
            return !RockBetween(network, eye, c.Floor + c.Up * 1.0);
        }

        /// <summary>How long a kind's body is from its head's node to its tail's (metres), laid out straight.</summary>
        public static double BodyLength(CaveKind kind) =>
            kind == CaveKind.Hunter ? (HunterLayout.Nodes - 1) * HunterLayout.Spacing : (StalkerLayout.Nodes - 1) * StalkerLayout.Spacing;

        /// <summary>How high a kind's body is carried over its floor (metres).</summary>
        public static double BodyHeight(CaveKind kind) => kind == CaveKind.Hunter ? HunterLayout.RideHeight : StalkerLayout.RideHeight;

        /// <summary>The ways a woken animal is turned from its seeded facing until its body fits (radians: a twelfth of a turn at a time, either way in turn).</summary>
        static readonly double[] LieTurns = { 0.0, 0.5236, -0.5236, 1.0472, -1.0472, 1.5708, -1.5708, 2.0944, -2.0944, 2.618, -2.618, Math.PI };

        /// <summary>
        /// Where a haunt's animal lies when it is woken, and which way it faces (in the network's body's space): a place on
        /// its room's floor and a facing, both from the haunt's own seed (the numbers drawn as they always were), the facing
        /// turned a twelfth of a turn at a time, either way in turn, until its body, laid out straight behind its head
        /// (<see cref="BodyFits"/>), lies wholly in the cave's air over its floor (Ralph loop pass 12's Unity review: the
        /// Cave hunter is five and a half metres long, and the smallest rooms' floors are about five across). Where no turn
        /// fits, the seeded facing.
        /// </summary>
        public static Vec3d LieIn(CaveNetwork network, in CaveHaunt haunt, out Vec3d facing, out bool fits)
        {
            var random = new SeededRandom(haunt.Seed);
            double angle = random.NextDouble() * Math.PI * 2.0, facingAngle = random.NextDouble() * Math.PI * 2.0;
            Vec3d place = network.RoomFloorPoint(haunt.Room, angle, 0.15 + 0.35 * random.NextDouble());
            if (network.FeetAt(place, out Vec3d floor)) place = floor;
            Vec3d up = place.Normalized;
            CaveChamber room = network.Chambers[haunt.Room];
            double length = BodyLength(haunt.Kind), height = BodyHeight(haunt.Kind);
            Vec3d seeded = Flat(room.Long * Math.Cos(facingAngle) + room.Short * Math.Sin(facingAngle), up);
            facing = seeded;
            fits = false;
            for (int k = 0; k < LieTurns.Length; k++)
            {
                Vec3d f = Turned(seeded, up, LieTurns[k]);
                if (!BodyFits(network, place, up, f, length, height)) continue;
                facing = f;
                fits = true;
                break;
            }
            return place;
        }

        /// <summary>
        /// Whether a body <paramref name="length"/> metres long, laid out straight behind a head on the floor at
        /// <paramref name="head"/> facing <paramref name="facing"/> and carried <paramref name="height"/> over it (as the
        /// animators lay it out when the animal is made), lies in the cave's air all along (a point every 0.3 m with a little
        /// room round it), over floor no more than 0.35 m above or below where it is drawn.
        /// </summary>
        public static bool BodyFits(CaveNetwork network, Vec3d head, Vec3d up, Vec3d facing, double length, double height)
        {
            int points = Math.Max(1, (int)Math.Ceiling(length / 0.3));
            Vec3d over = head + up * height;
            for (int i = 1; i <= points; i++)
            {
                Vec3d p = over - facing * (length * i / points);
                if (network.Air(p) > -0.05) return false;
                if (!network.FeetAt(p, out Vec3d under, height + 1.0)) return false;
                if (Math.Abs(Vec3d.Dot(p - under, up) - height) > 0.35) return false;
            }
            return true;
        }

        static Vec3d Flat(Vec3d v, Vec3d up)
        {
            Vec3d flat = v - up * Vec3d.Dot(v, up);
            if (flat.SqrMagnitude > 1e-12) return flat.Normalized;
            // Straight up or down: any way along the floor.
            Vec3d any = Math.Abs(up.X) < 0.9 ? new Vec3d(1, 0, 0) : new Vec3d(0, 0, 1);
            return (any - up * Vec3d.Dot(any, up)).Normalized;
        }

        /// <summary><paramref name="f"/> turned about <paramref name="up"/> by <paramref name="angle"/> radians.</summary>
        static Vec3d Turned(Vec3d f, Vec3d up, double angle)
        {
            if (angle == 0.0) return f;
            Vec3d side = Vec3d.Cross(up, f);
            return (f * Math.Cos(angle) + side * Math.Sin(angle)).Normalized;
        }

        /// <summary>The share of the haunts lived in at an ante (0 before the first).</summary>
        public static double ShareAt(CaveFieldRules rules, int ante) => rules == null ? 0 : LandField.AnteShare(rules.firstAnteShare, rules.allFromAnte, ante);

        /// <summary>Whether a haunt's animal is there at an ante. Once it is, it is at every later ante.</summary>
        public static bool Inhabited(CaveFieldRules rules, in CaveHaunt haunt, int ante) => haunt.Lot < ShareAt(rules, ante);

        /// <summary>
        /// The haunts of one world's networks (in the order given), from its own stream: one seed is drawn for every
        /// network, whatever becomes of it, so each network's haunt is the same whatever the others hold.
        /// </summary>
        public static List<CaveHaunt> Build(CaveFieldRules rules, SeededRandom random, IReadOnlyList<CaveNetwork> networks)
        {
            var haunts = new List<CaveHaunt>();
            if (rules == null || !rules.creaturesInCaves || random == null || networks == null) return haunts;
            for (int n = 0; n < networks.Count; n++)
            {
                int seed = random.Next();
                int room = PickRoom(networks[n], seed);
                if (room < 0) continue;
                var haunt = new CaveHaunt { Network = n, Room = room, Kind = KindOf(rules, networks[n].Style, seed), Lot = LandField.LotOf(seed), Seed = seed };
                // A lair too small for the Cave hunter's body whichever way it lies is the stalker's (Ralph loop pass 12:
                // 3 of 156 hunters' wakes on six seeds found no way it fits, all in one small room, and there it would
                // lie with its tail in the rock until it had moved its own length). The stalker fits in every lair.
                if (haunt.Kind == CaveKind.Hunter)
                {
                    LieIn(networks[n], haunt, out _, out bool fits);
                    if (!fits) haunt.Kind = CaveKind.Stalker;
                }
                haunts.Add(haunt);
            }
            return haunts;
        }
    }
}
