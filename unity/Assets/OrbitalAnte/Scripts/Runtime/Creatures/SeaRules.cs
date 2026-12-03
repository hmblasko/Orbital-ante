using System;
using System.Collections.Generic;
using OrbitalAnte.Core;

namespace OrbitalAnte.Creatures
{
    [Serializable]
    public sealed class SeaFieldRules
    {
        /// <summary>Untick to leave the seas empty.</summary>
        public bool creaturesInTheSeas = true;
        /// <summary>One haunt for every this many square metres of deep sea.</summary>
        public float areaPerHaunt = 220000f;
        public int leastHaunts = 1, mostHaunts = 30;
        /// <summary>A big swimmer only lives over water at least this deep, in metres.</summary>
        public float minDepth = 16f;
        /// <summary>No two haunts nearer than this, in metres.</summary>
        public float spacing = 240f;
        /// <summary>A haunt's animal is there when the player is this near (metres), and put away beyond the second.</summary>
        public float wakeRange = 170f, sleepRange = 260f;
        /// <summary>The most big swimmers present at once. The Steam Deck's limit, not the design's.</summary>
        public int liveCap = 2;
        /// <summary>The share of haunts that hold a pack of Pack biters instead of a Drifting maw.</summary>
        public float packShare = 0.6f;
        /// <summary>How many fish a pack has, fewest and most.</summary>
        public int packLeast = 3, packMost = 5;
    }

    public struct SeaHaunt
    {
        /// <summary>Which way from the middle of the world the haunt is (length 1).</summary>
        public Vec3d Direction;
        /// <summary>How far under the surface of the sea its animal lives, metres.</summary>
        public double Under;
        /// <summary>How deep the sea is there, metres.</summary>
        public double Depth;
        public int Seed;
    }

    /// <summary>
    /// Where the big swimmers live on a world with a sea: seeded places over deep water, well apart, the same for a
    /// seed every time. Plain C#, no Unity types.
    /// </summary>
    public static class SeaField
    {
        /// <summary>How many haunts a world of this size would have if all of it were deep sea.</summary>
        public static int HauntCount(SeaFieldRules rules, double radius)
        {
            double area = 4 * Math.PI * radius * radius;
            return Math.Max(1, (int)Math.Round(area / Math.Max(1000f, rules.areaPerHaunt)));
        }

        /// <summary>How far under the surface an animal lives over water of a depth: about the middle, never too near the top or the bottom.</summary>
        public static double UnderFor(double depth) => Math.Max(5.0, Math.Min(depth * 0.5, 14.0));

        /// <param name="radius">The radius of the sea's surface, metres.</param>
        /// <param name="depthAt">How deep the sea is in a direction, metres (0 or less: land).</param>
        public static List<SeaHaunt> Build(SeaFieldRules rules, SeededRandom random, double radius, Func<Vec3d, double> depthAt)
        {
            var haunts = new List<SeaHaunt>();
            if (rules == null || random == null || depthAt == null || radius <= 0) return haunts;
            // How many the whole world would hold if it were all deep sea; the share of it that is, is found by
            // trying places: so a world with a little sea gets few, and one that is all ocean gets them all.
            int whole = HauntCount(rules, radius);
            // On a small world the spacing asked for may not fit: never more than a third of the way round.
            double spacing = Math.Min(rules.spacing, radius * Math.PI / 3) / radius;
            int tries = Math.Max(60, whole * 12), deep = 0;
            var places = new List<SeaHaunt>();
            for (int t = 0; t < tries; t++)
            {
                Vec3d dir = RandomDirection(random);
                int seed = random.Next();
                double depth = depthAt(dir);
                if (depth < rules.minDepth) continue;
                deep++;
                places.Add(new SeaHaunt { Direction = dir, Depth = depth, Under = UnderFor(depth), Seed = seed });
            }
            if (deep == 0) return haunts;
            int count = Math.Max(rules.leastHaunts, Math.Min(rules.mostHaunts, (int)Math.Round(whole * (double)deep / tries)));
            for (int p = 0; p < places.Count && haunts.Count < count; p++)
            {
                Vec3d dir = places[p].Direction;
                bool crowded = false;
                for (int i = 0; i < haunts.Count && !crowded; i++) crowded = Angle(dir, haunts[i].Direction) < spacing;
                if (crowded) continue;
                haunts.Add(places[p]);
            }
            return haunts;
        }

        /// <summary>Whether a haunt holds a pack of Pack biters (otherwise a Drifting maw). From its own seed, so it draws nothing more from the stream.</summary>
        public static bool IsPack(SeaFieldRules rules, in SeaHaunt haunt) => rules != null && ((uint)haunt.Seed % 1000u) < (uint)Math.Round(Math.Max(0f, Math.Min(1f, rules.packShare)) * 1000f);

        /// <summary>How many fish a pack haunt has.</summary>
        public static int PackSize(SeaFieldRules rules, in SeaHaunt haunt)
        {
            int least = Math.Max(1, rules.packLeast), most = Math.Max(least, rules.packMost);
            return least + (int)(((uint)haunt.Seed / 1000u) % (uint)(most - least + 1));
        }

        static double Angle(Vec3d a, Vec3d b) => Math.Acos(Math.Max(-1, Math.Min(1, Vec3d.Dot(a, b))));

        static Vec3d RandomDirection(SeededRandom random)
        {
            // Even over the ball: height even, angle even.
            double y = random.NextDouble() * 2 - 1, a = random.NextDouble() * Math.PI * 2, r = Math.Sqrt(Math.Max(0.0, 1.0 - y * y));
            return new Vec3d(r * Math.Cos(a), y, r * Math.Sin(a));
        }
    }
}
