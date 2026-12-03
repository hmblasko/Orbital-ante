using System;
using System.Collections.Generic;
using OrbitalAnte.Core;
using OrbitalAnte.Planets;

namespace OrbitalAnte.Creatures
{
    /// <summary>The creatures that live in the worlds' cave networks (Ralph loop pass 11): so far the Blind stalker.</summary>
    public enum CaveKind { Stalker }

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
        /// How loud one of the camps' soldiers is to it, once that soldier has hurt it and it goes after them (a walk is 1,
        /// a shot 2.2): they shoot and do not sneak, so it hears them a little further than someone walking.
        /// </summary>
        public float soldierNoise = 1.5f;
    }

    /// <summary>What became of a step on a cave network's floor (<see cref="CaveStep.Try"/>).</summary>
    public enum CaveStepResult { Taken, Wall, NoFloor, TooSteep }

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
        /// (held up on jets). A jump is all of these for a moment; whoever asks judges how long it lasts.
        /// </summary>
        public static bool OffFloor(CaveNetwork network, Vec3d feet, double above)
        {
            if (network == null) return false;
            if (!InCave(network, feet)) return true;
            if (!network.FeetAt(feet, out Vec3d floor, FloorReach)) return true;
            return Vec3d.Dot(feet - floor, feet.Normalized) > above;
        }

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
    /// Where the creatures of the cave networks live (Ralph loop pass 11). Plain C#: no Unity types, safe on any thread.
    ///
    /// - One haunt per network, in a room of its own: never a camp's room (it would be fighting the camp before the player
    ///   ever came), never a room a way in opens into (the first room is the player's) and never one under a skylight
    ///   (it lives in the dark). The deepest such room first; between rooms as deep, the haunt's own seed decides.
    /// - A network with no such room has no haunt.
    /// - More haunts are lived in each ante, by the same rule as the land's (<see cref="LandField.AnteShare"/>).
    /// </summary>
    public static class CaveField
    {
        public static string ModelOf(CaveKind kind) => StalkerLayout.Model;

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
                haunts.Add(new CaveHaunt { Network = n, Room = room, Kind = CaveKind.Stalker, Lot = LandField.LotOf(seed), Seed = seed });
            }
            return haunts;
        }
    }
}
