using System;
using System.Collections.Generic;
using OrbitalAnte.Core;
using OrbitalAnte.Planets;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// Where the Ambusher (the bobbit worm) lives on the worlds (Ralph loop pass 14): in the sand. Sand is where the
    /// dunes are drawn (<see cref="PlanetTerrain.Sand"/>): the dune country of Mars, Titan and the ground inside Saturn,
    /// and the dune fields and sand seas stamped on Earth, Mars, Titan and inside Saturn. So what lives where can be
    /// learned at a glance: something waits under the dunes, and off them nothing does. Burrows are seeded per world from
    /// a stream of their own (the other land creatures' haunts are where they always were), one for every
    /// <see cref="LandFieldRules.sandPerBurrow"/> square metres of sand, each on gentle dry sand with sand all round it,
    /// clear of caves, the launch pad, the camps, the bases and the other land creatures' haunts, and well apart, so each
    /// worm's sand is its own. Plain C#, no Unity types; safe on a background thread.
    /// </summary>
    public static class BurrowField
    {
        /// <summary>How many directions are looked at to judge how much of a world is sand: an even spread, the same every time.</summary>
        public const int ShareSamples = 768;
        /// <summary>A burrow's ground is gentle this far round it (metres), as a land creature's haunt is.</summary>
        public const double GentleReach = 4.0;
        /// <summary>A burrow is at least this far from a cave's air (metres): the built ground spans the hole cut for its mouth.</summary>
        public const double CaveClear = 10.0;
        /// <summary>A burrow is this far above the sea at least (metres), as a land creature's haunt is.</summary>
        public const double AboveSea = 1.0;

        /// <summary>
        /// Whether a world has any sand at all: dune country (<see cref="PlanetProfile.duneHeight"/>) or a stamped sand
        /// field (<see cref="PlanetTerrain.IsSandField"/>). Cheap: no sums of the ground, so a world with none is never searched.
        /// </summary>
        public static bool MayHaveSand(PlanetTerrain terrain)
        {
            if (terrain == null) return false;
            if (terrain.Profile.duneHeight > 0) return true;
            for (int i = 0; i < terrain.Stamps.Count; i++)
            {
                Stamp s = terrain.Stamps[i];
                if (s.Kind == StampKind.Region && PlanetTerrain.IsSandField(s.Formation)) return true;
            }
            return false;
        }

        /// <summary>
        /// The share of a world's ground that is sand at least <paramref name="least"/>, judged at <paramref name="samples"/>
        /// directions spread evenly over the ball (a Fibonacci spiral), so the same world and seed always give the same share.
        /// </summary>
        public static double SandShare(PlanetTerrain terrain, double least, int samples = ShareSamples)
        {
            if (terrain == null || samples <= 0) return 0;
            int sandy = 0;
            double turn = Math.PI * (3.0 - Math.Sqrt(5.0));
            for (int i = 0; i < samples; i++)
            {
                double y = 1.0 - (i + 0.5) * 2.0 / samples, r = Math.Sqrt(Math.Max(0.0, 1.0 - y * y)), a = turn * i;
                if (terrain.Sand(new Vec3d(r * Math.Cos(a), y, r * Math.Sin(a))) >= least) sandy++;
            }
            return (double)sandy / samples;
        }

        /// <summary>How many burrows a world of this radius has, with this share of its ground sand. None on a world too small for land creatures.</summary>
        public static int Count(LandFieldRules rules, double radius, double sandShare)
        {
            if (rules == null || !rules.burrowsInSand || radius < rules.leastRadius || sandShare <= 0) return 0;
            double sand = 4 * Math.PI * radius * radius * Math.Min(1.0, sandShare);
            int wanted = (int)Math.Round(sand / Math.Max(1000f, rules.sandPerBurrow));
            return Math.Max(0, Math.Min(rules.mostBurrows, wanted));
        }

        /// <summary>
        /// A burrow's ground: sand (at least <see cref="LandFieldRules.sandAtLeast"/>) at it and <see cref="LandFieldRules.sandAround"/>
        /// off it on four sides, dry (clear of the sea and every pond), no steeper than <see cref="LandFieldRules.burrowSlope"/>
        /// for <see cref="GentleReach"/> round it, and not by a cave. Safe on a background thread.
        /// </summary>
        public static bool Fits(PlanetTerrain terrain, LandFieldRules rules, Vec3d d)
        {
            if (terrain == null || rules == null) return false;
            double radius = terrain.Radius, least = rules.sandAtLeast;
            // The sand first: most places tried are not sand, and the sand is quicker to work out than the ground's height.
            if (terrain.Sand(d) < least) return false;
            for (int p = 0; p < terrain.Ponds.Count; p++)
            {
                Pond pond = terrain.Ponds[p];
                if (Vec3d.Dot(d, pond.Direction.Normalized) > Math.Cos(Math.Min(Math.PI, (pond.Radius + 6.0) / radius))) return false;
            }
            double here = terrain.Height(d);
            if (terrain.HasSea && here < terrain.SeaLevel + AboveSea) return false;
            Vec3d east = Vec3d.Cross(Math.Abs(d.Y) < 0.9 ? Vec3d.Up : Vec3d.Right, d).Normalized, north = Vec3d.Cross(d, east);
            for (int k = 0; k < 4; k++)
            {
                Vec3d way = (k & 1) == 0 ? east : north;
                double sign = k < 2 ? 1 : -1;
                double gentle = terrain.Height((d + way * (sign * GentleReach / radius)).Normalized);
                if (Math.Abs(gentle - here) > rules.burrowSlope * GentleReach) return false;
                if (terrain.Sand((d + way * (sign * rules.sandAround / radius)).Normalized) < least) return false;
            }
            Vec3d point = d * (radius + here);
            for (int c = 0; c < terrain.Caves.Count; c++)
                if (TerrainCollision.InsideCave(terrain.Caves[c], point, CaveClear)) return false;
            return true;
        }

        /// <summary>
        /// A world's burrows, for a seed: up to <paramref name="count"/>, on ground that <paramref name="fits"/>,
        /// <see cref="LandFieldRules.burrowSpacing"/> apart, clear of the launch pad (<paramref name="keepClear"/>, zero for
        /// none) by <see cref="LandFieldRules.padClear"/>, of the camps and bases by <see cref="LandFieldRules.campClear"/>
        /// and of the other land creatures' haunts by <see cref="LandFieldRules.burrowClear"/>. Each is a
        /// <see cref="LandHaunt"/> of the kind <see cref="LandKind.Ambusher"/>, lived in by the same rule as every haunt
        /// (<see cref="LandField.Inhabited"/>).
        /// </summary>
        public static List<LandHaunt> Build(LandFieldRules rules, SeededRandom random, double radius, int count, Func<Vec3d, bool> fits,
                                            Vec3d keepClear, IReadOnlyList<Vec3d> camps, IReadOnlyList<LandHaunt> haunts)
        {
            var burrows = new List<LandHaunt>();
            if (rules == null || random == null || radius <= 0 || count <= 0) return burrows;
            // On a small world the distances asked for may not fit, as for the land creatures' haunts.
            double apart = Math.Cos(Math.Min(rules.burrowSpacing, radius * Math.PI / 3) / radius);
            double pad = keepClear.SqrMagnitude > 0.5 ? Math.Cos(Math.Min(rules.padClear, radius * Math.PI / 2) / radius) : 2;
            double clear = Math.Cos(Math.Min(rules.campClear, radius * Math.PI / 6) / radius);
            double others = Math.Cos(Math.Min(rules.burrowClear, radius * Math.PI / 6) / radius);
            Vec3d padDirection = keepClear.SqrMagnitude > 0.5 ? keepClear.Normalized : Vec3d.Zero;
            // Sand is a share of a world, so more places are tried for each burrow than for a haunt.
            int tries = count * 120;
            while (burrows.Count < count && tries-- > 0)
            {
                Vec3d dir = RandomDirection(random);
                // The seed is drawn whatever becomes of the place, so the stream goes the same way for every outcome.
                int seed = random.Next();
                if (Vec3d.Dot(dir, padDirection) > pad) continue;
                bool crowded = false;
                for (int i = 0; i < burrows.Count && !crowded; i++) crowded = Vec3d.Dot(dir, burrows[i].Direction) > apart;
                for (int i = 0; camps != null && i < camps.Count && !crowded; i++) crowded = Vec3d.Dot(dir, camps[i]) > clear;
                for (int i = 0; haunts != null && i < haunts.Count && !crowded; i++) crowded = Vec3d.Dot(dir, haunts[i].Direction) > others;
                if (crowded) continue;
                if (fits != null && !fits(dir)) continue;
                burrows.Add(new LandHaunt { Direction = dir, Seed = seed, Kind = LandKind.Ambusher, Lot = LandField.LotOf(seed) });
            }
            return burrows;
        }

        /// <summary>
        /// A world's burrows on its real ground: the share of it that is sand, the count from that, and the burrows on
        /// ground that fits (<see cref="Fits"/>). What the game's background search runs, and what the rule tests run.
        /// </summary>
        public static List<LandHaunt> Find(LandFieldRules rules, SeededRandom random, PlanetTerrain terrain, Vec3d keepClear,
                                           IReadOnlyList<Vec3d> camps, IReadOnlyList<LandHaunt> haunts)
        {
            if (rules == null || terrain == null || !rules.burrowsInSand || terrain.Radius < rules.leastRadius || !MayHaveSand(terrain)) return new List<LandHaunt>();
            int count = Count(rules, terrain.Radius, SandShare(terrain, rules.sandAtLeast));
            return Build(rules, random, terrain.Radius, count, d => Fits(terrain, rules, d), keepClear, camps, haunts);
        }

        static Vec3d RandomDirection(SeededRandom random)
        {
            double y = random.NextDouble() * 2 - 1, a = random.NextDouble() * Math.PI * 2, r = Math.Sqrt(Math.Max(0.0, 1.0 - y * y));
            return new Vec3d(r * Math.Cos(a), y, r * Math.Sin(a));
        }
    }

    /// <summary>
    /// What a burrowing Ambusher may move through on a world: sand, where the dunes are drawn (Ralph loop pass 14). It
    /// goes under the ground, comes up and strikes only where the ground is sandy enough (<see cref="LandFieldRules.sandAtLeast"/>);
    /// the edge of the sand is the edge of its world, so off the dunes nobody is in its reach. The terrain's own sums, no
    /// colliders, so it holds however far from the player it is awake. Plain C#.
    /// </summary>
    public sealed class BurrowGround
    {
        readonly PlanetTerrain _terrain;
        readonly double _least;

        public BurrowGround(PlanetTerrain terrain, double least)
        {
            _terrain = terrain;
            _least = least;
        }

        public PlanetTerrain Terrain => _terrain;
        public double Least => _least;

        /// <summary>Whether the ground in a direction from the world's middle is sand it can be in.</summary>
        public bool Sandy(Vec3d direction) => _terrain != null && _terrain.Sand(direction) >= _least;

        /// <summary>Looks a ring in <see cref="SandWithin"/>: the gap between two is under a tenth of a metre at its rear range along a straight edge.</summary>
        public const int LooksARing = 16;

        /// <summary>
        /// Whether there is sand it can be in within <paramref name="rear"/> (metres) of someone's feet, given in the world's
        /// own space (metres from its middle, on the ground under them): under them, or at <see cref="LooksARing"/> places
        /// on each of two rings round them, at half that and at that, the second ring turned half a step against the first.
        /// Ask it with its rear range (<see cref="AmbusherBrain.RearRange"/>), the distance it rears at someone from: sand
        /// further off than that is no use to it (Ralph loop pass 14's design review: with its strike and a metre more, a
        /// player on the rock 4.3 to 5.6 m off the sand was judged in its reach and never struck). Thirty-three looks at
        /// most; one when they stand on sand.
        /// </summary>
        public bool SandWithin(Vec3d feet, double rear) => SandWithin(feet, rear, MostLooks, out _, out _);

        /// <param name="mostLooks">
        /// The most places it may look at, never fewer than the one under them (Ralph loop pass 15: a caller that judges many
        /// places, the camps' soldiers, keeps its sums to a number of looks a frame).
        /// </param>
        /// <param name="looks">How many places it looked at: 1 for someone on its sand, at most <see cref="MostLooks"/>.</param>
        /// <param name="sure">False when it stopped at <paramref name="mostLooks"/> before it knew; the answer is then false.</param>
        public bool SandWithin(Vec3d feet, double rear, int mostLooks, out int looks, out bool sure)
        {
            looks = 0;
            sure = true;
            double r = feet.Magnitude;
            if (_terrain == null || r < 1e-6) return false;
            Vec3d d = feet / r;
            looks = 1;
            if (Sandy(d)) return true;
            Vec3d east = Vec3d.Cross(Math.Abs(d.Y) < 0.9 ? Vec3d.Up : Vec3d.Right, d).Normalized, north = Vec3d.Cross(d, east);
            rear = Math.Max(0.0, rear);
            for (int ring = 0; ring < 2; ring++)
            {
                double off = (ring == 0 ? rear * 0.5 : rear) / r;
                for (int k = 0; k < LooksARing; k++)
                {
                    if (looks >= mostLooks)
                    {
                        sure = false;
                        return false;
                    }
                    double a = (k + ring * 0.5) * Math.PI * 2.0 / LooksARing;
                    looks++;
                    if (Sandy((d + (east * Math.Cos(a) + north * Math.Sin(a)) * off).Normalized)) return true;
                }
            }
            return false;
        }

        /// <summary>The most places <see cref="SandWithin"/> looks at: under someone, and two rings round them.</summary>
        public const int MostLooks = 1 + 2 * LooksARing;

        /// <summary>
        /// Someone it could never come up and strike: further from its hole than it ever tunnels and rears at someone from
        /// (<see cref="HeldBack"/>), or with none of its sand within its rear range of their feet (<see cref="SandWithin"/>).
        /// </summary>
        public bool CannotCome(Vec3d feet, double playerFromHome, double roam, double rear)
            => CannotCome(feet, playerFromHome, roam, rear, MostLooks, out _, out _);

        /// <param name="mostLooks">The most places of sand it may look at (<see cref="SandWithin(Vec3d,double,int,out int,out bool)"/>).</param>
        /// <param name="looks">How many it looked at (0 when they are beyond where it roams).</param>
        /// <param name="sure">False when it ran out of looks before it knew; the answer is then "cannot come".</param>
        public bool CannotCome(Vec3d feet, double playerFromHome, double roam, double rear, int mostLooks, out int looks, out bool sure)
        {
            looks = 0;
            sure = true;
            return HeldBack(playerFromHome, roam, rear) || !SandWithin(feet, rear, mostLooks, out looks, out sure);
        }

        /// <summary>
        /// Someone it could never come to: further from its hole than it ever tunnels (<see cref="AmbusherRules.roamRadius"/>)
        /// and rears at someone from (<see cref="AmbusherBrain.RearRange"/>). Such a frame counts as kept from them
        /// (<see cref="LandReach"/>), as a cave creature's territory does.
        /// </summary>
        public static bool HeldBack(double playerFromHome, double roam, double rear) => playerFromHome > roam + rear;

        /// <summary>
        /// Someone up where its strike can never rise to (Ralph loop pass 14's design review): their feet higher above the
        /// ground under them than <see cref="AmbusherBrain.TooHigh"/>, standing on something there (a rock, a crate, the
        /// rover) or held up on their jets. A jump's arc never counts: they come down again.
        /// </summary>
        public static bool Perched(double feetAboveGround, bool onJets, bool standing)
            => feetAboveGround > AmbusherBrain.TooHigh && (onJets || standing);
    }

    /// <summary>
    /// Whether an Ambusher on a world could answer the player, for its pay (Ralph loop pass 14): <see cref="LandReach"/> as
    /// the land creatures are judged, with what a worm in its sand adds. It counts as after the player while it feels them,
    /// comes for them, or was hurt by them within <see cref="HuntMemory"/> seconds, so going down its hole between tries never
    /// clears what was judged. Someone standing where it could never come up and strike them (<see cref="BurrowGround.CannotCome"/>,
    /// or up out of its strike, <see cref="BurrowGround.Perched"/>) is somewhere it cannot follow: out of its reach after
    /// <see cref="LandReach.KeptSeconds"/>, whatever it does. Only its own fight answers them: rearing at, striking at or
    /// holding them, or tunnelling toward them (ground gained, as the land creatures'). Being near them is never an answer by
    /// itself, as it is for the land creatures: a worm stopped under its sand's edge, or lying at it, is near someone a few
    /// metres off on the rock or on a patch of sand it cannot get to, and cannot reach them (Ralph loop pass 14: with near an
    /// answer a second after its last refused step, a worm resting at its edge was judged in reach of them). Plain C#.
    /// </summary>
    public sealed class BurrowReach
    {
        /// <summary>Seconds it goes on counting as after the player once it no longer feels them, comes for them or is hurt by them.</summary>
        public const double HuntMemory = 8.0;

        readonly LandReach _reach = new LandReach();
        double _sinceHunted = double.PositiveInfinity;
        bool _busyOut;

        /// <summary>
        /// It could answer the player: not kept from them <see cref="LandReach.KeptSeconds"/>, and, while it is after one of
        /// the camps' soldiers, they stand where it could come up and strike them (<see cref="Busy"/>).
        /// </summary>
        public bool InReach => _reach.InReach && !_busyOut;
        /// <summary>Seconds it has been kept from the player so far.</summary>
        public double KeptFor => _reach.KeptFor;

        /// <summary>The player hurt it: it is after them for a while yet, wherever it goes meanwhile.</summary>
        public void Hurt() => _sinceHunted = 0.0;

        /// <param name="hostile">There is a player to be after (out of the ship, alive, and no hold on the fighting).</param>
        /// <param name="canBite">It has a jaw left to hurt them with.</param>
        /// <param name="aware">It feels them, or is coming for them, this frame.</param>
        /// <param name="answering">It rears at them, strikes at them or holds them this frame: in its reach, whatever else is judged.</param>
        /// <param name="refused">A step it took under the ground was refused this frame (the edge of its sand).</param>
        /// <param name="cannotCome">They stand where it could never come up and strike them.</param>
        /// <param name="across">How far the player is along the ground (metres).</param>
        /// <param name="rise">How far the player is above it, below negative (metres).</param>
        /// <param name="gained">How far it went toward the player this frame (metres; away is negative).</param>
        /// <param name="reach">How far along the ground its strike reaches (metres).</param>
        /// <param name="climb">How far above or below it its strike reaches (metres).</param>
        public void Step(bool hostile, bool canBite, bool aware, bool answering, bool refused, bool cannotCome, double across, double rise,
                         double gained, double reach, double climb, double dt)
        {
            _busyOut = false;
            dt = Math.Max(0.0, dt);
            _sinceHunted = aware ? 0.0 : _sinceHunted + dt;
            // No player to be after, or it is rearing at, striking at or holding them: it answers them (the second is the
            // truth the sand's looks can only guess at, so a lobe of sand they missed never keeps its pay from them).
            if (!hostile || (answering && canBite))
            {
                _reach.Reset();
                return;
            }
            bool after = canBite && _sinceHunted < HuntMemory;
            _reach.Step(after, refused, across, rise, gained, reach, climb, dt, cannotFollow: cannotCome, nearAnswers: false);
        }

        /// <summary>
        /// A frame in which it is after one of the camps' soldiers (Ralph loop pass 15, as <see cref="LandReach.Busy"/> for the
        /// land creatures): what was judged of the player is kept, its own strike at the soldier is no answer to them, and the
        /// player is out of its reach outright while they stand where it could never come up and strike them
        /// (<paramref name="cannotCome"/>: off its sand, beyond where it roams, perched) or higher above it than it could
        /// tunnel up a slope of <paramref name="steepest"/> and strike (<paramref name="climb"/>). So a kill from a rock beside
        /// its fight with a squad pays nothing, at once: the kept count, which needs it to be after the player, never would.
        /// </summary>
        public void Busy(bool cannotCome, double across, double rise, double climb, double steepest)
        {
            _busyOut = cannotCome;
            _reach.Busy(across, rise, climb, steepest);
        }
    }
}
