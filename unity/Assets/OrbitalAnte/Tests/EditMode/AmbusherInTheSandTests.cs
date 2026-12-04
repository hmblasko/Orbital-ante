using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Launch;
using OrbitalAnte.Planets;
using OrbitalAnte.Space;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Ambusher on the worlds (Ralph loop pass 14): it lives in the sand, which is exactly where the dunes are drawn;
    /// its burrows on the real worlds; how it keeps to its sand, comes up at the sand's edge and strikes someone just off
    /// it; and its pay, which a worm shot from the rock out of its reach never gives.
    /// </summary>
    public partial class AmbusherInTheSandTests
    {
        const double Dt = 1.0 / 60.0;
        static readonly int[] Seeds = { 4242, 7, 1999 };
        /// <summary>The worlds whose ground has sand: dune country on Mars, Titan and inside Saturn, stamped dune fields on Earth.</summary>
        static readonly string[] SandWorlds = { "Mars", "Titan", "Saturn", "Earth" };

        // ------------------------------------------------------------------ the sand

        /// <summary>
        /// The sand is exactly where the dunes are drawn: wherever a world's ground with its dunes stands apart from the same
        /// world with none, the sand rule says sand. On Titan, which has a sea, the dunes keep off the shore by the height of
        /// the ground they are laid on, and the rule reads that very ground (it read the ground's own height less the dunes'
        /// greatest at first, which disagreed with the dunes as drawn on about a seventh of Titan).
        /// </summary>
        [Test]
        public void TheSand_IsExactlyWhereTheDunesAreDrawn()
        {
            foreach (string id in new[] { "Mars", "Titan", "Saturn" })
                foreach (int seed in new[] { 4242, 7 })
                {
                    PlanetTerrain dunes = Terrain(id, seed), none = Terrain(id, seed, false);
                    var random = new SeededRandom(seed + 11);
                    int drawn = 0, sandy = 0;
                    for (int i = 0; i < 1500; i++)
                    {
                        Vec3d d = RandomDirection(random);
                        double sand = dunes.Sand(d);
                        Assert.That(sand, Is.InRange(0.0, 1.0));
                        if (sand >= 0.5) sandy++;
                        if (Math.Abs(dunes.Height(d) - none.Height(d)) <= 1e-6) continue;
                        drawn++;
                        Assert.Greater(sand, 0.0, id + " " + seed + ": dunes are drawn at " + d + " and the sand rule says none there");
                    }
                    Assert.Greater(drawn, 300, id + ": its dune country is a good share of the world");
                    Assert.Greater(sandy, 150, id + ": and a good share of it is sand enough to burrow in");
                }
        }

        /// <summary>Every field of dunes in the formation index is sand, and nothing else is: a new dune field added to the index must be named a sand field.</summary>
        [Test]
        public void EveryDuneField_IsSand_AndNoOtherFormation()
        {
            var sandFields = new HashSet<string> { "barchan_dunes", "linear_dunes", "star_dunes", "sand_sea" };
            foreach (string id in sandFields)
            {
                Formation f = FormationIndex.Get(id);
                Assert.IsNotNull(f, id);
                Assert.AreEqual(Technique.Region, f.Technique, id + " is stamped as a region, which is how its sand is measured");
                Assert.IsTrue(PlanetTerrain.IsSandField(f), id);
            }
            foreach (Formation f in FormationIndex.All)
            {
                bool dunes = f.Technique == Technique.Region && (f.Texture == RegionTexture.Dunes || f.Texture == RegionTexture.StarDunes);
                if (dunes) Assert.IsTrue(PlanetTerrain.IsSandField(f), f.Id + " is drawn as dunes, so it is sand");
                Assert.AreEqual(sandFields.Contains(f.Id), PlanetTerrain.IsSandField(f), f.Id);
            }
            Assert.IsFalse(PlanetTerrain.IsSandField(null));
        }

        /// <summary>
        /// Only the worlds with dunes have sand (and so burrows): Mars, Titan and Saturn on every seed, Earth from its
        /// stamped dune fields; no other world ever, and a world that cannot have any is never even searched.
        /// </summary>
        [Test]
        public void OnlyTheWorldsWithDunes_HaveSand_AndOnlyThoseHaveBurrows()
        {
            var rules = new LandFieldRules();
            var withSand = new HashSet<string>();
            foreach (PlanetProfile profile in PlanetProfiles.Defaults())
            {
                string id = profile.bodyId;
                if (!Radii().ContainsKey(id)) continue;
                PlanetTerrain terrain = Terrain(id, 4242);
                bool may = BurrowField.MayHaveSand(terrain);
                double share = BurrowField.SandShare(terrain, 0.01, 384);
                if (!may)
                {
                    Assert.AreEqual(0.0, share, id + " has no dunes, so no sand anywhere");
                    CollectionAssert.IsEmpty(BurrowField.Find(rules, new SeededRandom(1), terrain, Vec3d.Zero, null, null), id);
                }
                if (share > 0) withSand.Add(id);
            }
            foreach (string id in new[] { "Mars", "Titan", "Saturn" })
                foreach (int seed in Seeds)
                {
                    Assert.Greater(Terrain(id, seed).Profile.duneHeight, 0.0, id + " has a dune country");
                    Assert.Greater(BurrowField.SandShare(Terrain(id, seed), rules.sandAtLeast), 0.1, id + " " + seed);
                }
            Assert.AreEqual(0.0, Terrain("Earth", 4242).Profile.duneHeight, "Earth's sand is its stamped dune fields only");
            Assert.IsTrue(withSand.IsSubsetOf(SandWorlds), "sand on " + string.Join(", ", withSand));
            Assert.IsTrue(withSand.IsSupersetOf(new[] { "Mars", "Titan", "Saturn" }));
        }

        /// <summary>The sand is the same answer on any thread, as every rule of the ground is: the burrows are found on a background thread.</summary>
        [Test]
        public void TheSand_IsTheSameOnEveryThread()
        {
            PlanetTerrain titan = Terrain("Titan", 7);
            var random = new SeededRandom(5);
            var directions = new Vec3d[600];
            for (int i = 0; i < directions.Length; i++) directions[i] = RandomDirection(random);
            var alone = new double[directions.Length];
            for (int i = 0; i < directions.Length; i++) alone[i] = titan.Sand(directions[i]);
            var together = new double[directions.Length];
            Parallel.For(0, directions.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => together[i] = titan.Sand(directions[i]));
            CollectionAssert.AreEqual(alone, together);
            double share = BurrowField.SandShare(titan, 0.5);
            var shares = new double[4];
            Parallel.For(0, 4, i => shares[i] = BurrowField.SandShare(titan, 0.5));
            foreach (double s in shares) Assert.AreEqual(share, s);
        }

        // ------------------------------------------------------------------ the burrows

        /// <summary>
        /// On the real worlds, three seeds each: every burrow is on dry, gentle sand with sand all round it, clear of the
        /// caves, the launch pad, the camps (here placed in the sand on purpose, to be kept clear of) and the other land
        /// creatures' haunts, and well apart from the other burrows; Mars, Titan and Saturn always have some.
        /// </summary>
        [Test]
        public void Burrows_AreOnGentleDrySand_WithSandAllRound_ClearOfCavesThePadTheCampsAndTheHaunts()
        {
            var rules = new LandFieldRules();
            int earth = 0;
            foreach (string id in SandWorlds)
                foreach (int seed in Seeds)
                {
                    PlanetTerrain terrain = Terrain(id, seed);
                    double radius = terrain.Radius;
                    Vec3d pad = id == "Earth" ? LaunchSite.Find(terrain).Up : Vec3d.Zero;
                    List<Vec3d> camps = SandyPlaces(terrain, rules.sandAtLeast, 6, seed);
                    List<LandHaunt> haunts = LandField.Build(rules, new SeededRandom(seed), radius, LandHabitats.For(id), d => true, pad, camps);
                    List<LandHaunt> burrows = BurrowField.Find(rules, new SeededRandom(seed + 1), terrain, pad, camps, haunts);
                    double share = BurrowField.SandShare(terrain, rules.sandAtLeast);
                    int most = BurrowField.Count(rules, radius, share);
                    TestContext.Out.WriteLine($"{id} {seed}: {burrows.Count} burrows of at most {most}; sand on {share:0.000} of the ground; {haunts.Count} other haunts");
                    Assert.LessOrEqual(burrows.Count, most, id + " " + seed);
                    if (id == "Earth") earth += burrows.Count;
                    else Assert.Greater(burrows.Count, 0, id + " " + seed + ": a world with a dune country has burrows");
                    double apart = Math.Min(rules.burrowSpacing, radius * Math.PI / 3);
                    for (int b = 0; b < burrows.Count; b++)
                    {
                        LandHaunt burrow = burrows[b];
                        Vec3d d = burrow.Direction;
                        string where = id + " " + seed + " burrow " + b;
                        Assert.AreEqual(LandKind.Ambusher, burrow.Kind, where);
                        Assert.AreEqual(LandField.LotOf(burrow.Seed), burrow.Lot, where);
                        Assert.IsTrue(BurrowField.Fits(terrain, rules, d), where);
                        Assert.GreaterOrEqual(terrain.Sand(d), rules.sandAtLeast, where + ": in the sand");
                        double here = terrain.Height(d);
                        if (terrain.HasSea) Assert.GreaterOrEqual(here, terrain.SeaLevel + BurrowField.AboveSea, where + ": dry");
                        Vec3d east = Vec3d.Cross(Math.Abs(d.Y) < 0.9 ? Vec3d.Up : Vec3d.Right, d).Normalized, north = Vec3d.Cross(d, east);
                        foreach (Vec3d way in new[] { east, north, -east, -north })
                        {
                            Assert.GreaterOrEqual(terrain.Sand((d + way * (rules.sandAround / radius)).Normalized), rules.sandAtLeast, where + ": sand all round");
                            double rise = terrain.Height((d + way * (BurrowField.GentleReach / radius)).Normalized) - here;
                            Assert.LessOrEqual(Math.Abs(rise), rules.burrowSlope * BurrowField.GentleReach + 1e-9, where + ": gentle");
                        }
                        foreach (Cave cave in terrain.Caves)
                            Assert.IsFalse(TerrainCollision.InsideCave(cave, d * (radius + here), BurrowField.CaveClear), where + ": by a cave");
                        if (pad.SqrMagnitude > 0.5) Assert.GreaterOrEqual(Apart(d, pad, radius), Math.Min(rules.padClear, radius * Math.PI / 2) - 1e-6, where + ": by the pad");
                        foreach (Vec3d camp in camps) Assert.GreaterOrEqual(Apart(d, camp, radius), Math.Min(rules.campClear, radius * Math.PI / 6) - 1e-6, where + ": by a camp");
                        foreach (LandHaunt haunt in haunts) Assert.GreaterOrEqual(Apart(d, haunt.Direction, radius), Math.Min(rules.burrowClear, radius * Math.PI / 6) - 1e-6, where + ": by a haunt");
                        for (int o = 0; o < b; o++) Assert.GreaterOrEqual(Apart(d, burrows[o].Direction, radius), apart - 1e-6, where + ": by burrow " + o);
                    }
                }
            Assert.Greater(earth, 0, "Earth's dune fields have burrows on some seeds");
        }

        /// <summary>
        /// The burrows are the same for a seed every time and others for another seed; they have a stream of their own and
        /// come after the other animals' haunts in a world's list, so no haunt moves or changes its number (its claim) for them.
        /// </summary>
        [Test]
        public void TheBurrows_AreTheSameForASeed_AndNoHauntMovesOrIsRenumberedForThem()
        {
            var rules = new LandFieldRules();
            PlanetTerrain mars = Terrain("Mars", 4242);
            List<LandHaunt> first = BurrowField.Find(rules, new SeededRandom(99), mars, Vec3d.Zero, null, null);
            List<LandHaunt> again = BurrowField.Find(rules, new SeededRandom(99), mars, Vec3d.Zero, null, null);
            List<LandHaunt> other = BurrowField.Find(rules, new SeededRandom(100), mars, Vec3d.Zero, null, null);
            Assert.AreEqual(first.Count, again.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Direction, again[i].Direction);
                Assert.AreEqual(first[i].Seed, again[i].Seed);
            }
            Assert.IsTrue(other.Count != first.Count || other.Count == 0 || !other[0].Direction.Equals(first[0].Direction), "another seed, other burrows");

            string land = Read("Creatures", "LandCreatures.cs");
            StringAssert.Contains("var burrowRandom = GameSession.Stream(\"land.burrows.\" + id);", land, "a stream of their own");
            StringAssert.Contains("var random = GameSession.Stream(\"land.creatures.\" + id);", land, "the haunts' stream is as it was");
            int haunts = land.IndexOf("var result = new Found { Haunts = LandField.Build(rules, random,", Ordinal);
            int burrows = land.IndexOf("result.Haunts.AddRange(BurrowField.Find(rules, burrowRandom, terrain, pad, clear, result.Haunts));", Ordinal);
            Assert.GreaterOrEqual(haunts, 0);
            Assert.Greater(burrows, haunts, "the burrows go after the haunts, clear of them");
        }

        /// <summary>A burrow is lived in by the same rule as every haunt: half of them at ante 1, all from ante 3, and once lived in, always.</summary>
        [Test]
        public void TheBurrows_AreLivedInByTheSameRuleAsEveryHaunt()
        {
            var rules = new LandFieldRules();
            var burrows = new List<LandHaunt>();
            foreach (string id in new[] { "Mars", "Saturn" })
                foreach (int seed in Seeds) burrows.AddRange(BurrowField.Find(rules, new SeededRandom(seed), Terrain(id, seed), Vec3d.Zero, null, null));
            Assert.Greater(burrows.Count, 30);
            int first = 0;
            foreach (LandHaunt burrow in burrows)
            {
                bool one = LandField.Inhabited(rules, burrow, 1);
                if (one) first++;
                for (int ante = 2; ante <= 8; ante++)
                {
                    if (one) Assert.IsTrue(LandField.Inhabited(rules, burrow, ante), "once lived in, always");
                    if (ante >= rules.allFromAnte) Assert.IsTrue(LandField.Inhabited(rules, burrow, ante));
                }
            }
            Assert.That(first, Is.InRange(burrows.Count / 5, burrows.Count * 4 / 5), "about half at ante 1");
        }

        /// <summary>
        /// The Ambusher is never one of a world's mix (it lives wherever the sand is, not by weight), is drawn with its own
        /// model, and has no burrows where the rules say none: a world too small for land creatures, or with burrowing off.
        /// </summary>
        [Test]
        public void TheAmbusher_IsNotSpreadByAWorldsMix_AndHasNoBurrowsWhereTheRulesSayNone()
        {
            var rules = new LandFieldRules();
            foreach (PlanetProfile profile in PlanetProfiles.Defaults())
            {
                LandMix mix = LandHabitats.For(profile.bodyId);
                Assert.AreEqual(0, mix.Of(LandKind.Ambusher), profile.bodyId);
                Assert.AreNotEqual(LandKind.Ambusher, LandHabitats.Leader(mix) ?? LandKind.Roller);
                for (int seed = 0; seed < 4000; seed += 7)
                    if (mix.Any) Assert.AreNotEqual(LandKind.Ambusher, mix.Pick(seed * 7919), profile.bodyId);
            }
            Assert.AreEqual(AmbusherLayout.Model, LandHabitats.ModelOf(LandKind.Ambusher));
            Assert.IsFalse(LandHabitats.Flies(LandKind.Ambusher));
            Assert.AreEqual(0, BurrowField.Count(rules, rules.leastRadius - 1, 0.5), "too small a world");
            Assert.AreEqual(0, BurrowField.Count(rules, 400, 0), "no sand");
            Assert.AreEqual(rules.mostBurrows, BurrowField.Count(rules, 5000, 1), "never more than the most");
            var off = new LandFieldRules { burrowsInSand = false };
            Assert.AreEqual(0, BurrowField.Count(off, 400, 0.5));
            CollectionAssert.IsEmpty(BurrowField.Find(off, new SeededRandom(3), Terrain("Mars", 4242), Vec3d.Zero, null, null));
        }

        // ------------------------------------------------------------------ in its sand

        /// <summary>
        /// On the real sand of the worlds, someone standing on the rock just off the sand: the worm feels them, tunnels to
        /// them (every step in the sand, none refused but at the sand's edge), comes up at the edge, and strikes and holds
        /// them. A step out of the sand is refused, and refused for a moment while tunnelling it comes up where it is.
        /// </summary>
        [Test]
        public void SomeoneJustOffItsSand_IsFeltTunnelledToAndStruck_AndItNeverLeavesTheSand()
        {
            var rules = new LandFieldRules();
            int tried = 0, struck = 0, blocked = 0;
            foreach (Edge edge in Edges(rules, 8, Near))
            {
                // Twice: far enough off that it must come up at the very edge (refused there first), and nearer, where it
                // comes up in the sand short of them.
                foreach (double off in new[] { 4.0, 2.2 })
                {
                    var worm = new SandWorm(edge, rules);
                    worm.PlaceOnLine(edge.Distance + off);
                    worm.Run(40.0, w => w.Last.Mode == AmbusherMode.Hold);
                    tried++;
                    string where = edge + " +" + off + " m";
                    Assert.IsFalse(worm.LeftTheSand, where + ": it went out of its sand");
                    Assert.Contains(AmbusherMode.Tunnel, worm.Modes, where + ": it tunnelled to them");
                    Assert.Contains(AmbusherMode.Rise, worm.Modes, where);
                    Assert.Greater(worm.Hurt, 0.0, where + ": it struck them");
                    Assert.AreEqual(AmbusherMode.Hold, worm.Last.Mode, where + ": and holds them");
                    if (worm.Refusals > 0) blocked++;
                    struck++;
                    TestContext.Out.WriteLine($"{where}: struck {worm.FirstBite:0.0} s in, {worm.Refusals} steps refused; {string.Join(" > ", worm.Modes)}");
                }
            }
            Assert.GreaterOrEqual(tried, 6, "edges were found on the real worlds");
            Assert.AreEqual(tried, struck);
            Assert.Greater(blocked, 0, "some were come to at the very edge of the sand, after a refused step");
        }

        /// <summary>
        /// Someone on the rock further off its sand than it rears at someone from (<see cref="AmbusherBrain.RearRange"/>):
        /// it never rears at them or strikes them and cannot come out to them; a kill of it from there pays nothing once it
        /// has been kept from them <see cref="LandReach.KeptSeconds"/>, however it comes and goes (it comes up at the edge,
        /// lies there, sinks, tunnels and rises again), while they stay there. Just past its rear range as well as well off it
        /// (pass 14's design review: judged by its strike and a metre more, someone 4.3 to 5.6 m off the sand was in its
        /// reach and never struck, and a worm lying at its edge was near enough to count as answering them).
        /// </summary>
        [Test]
        public void SomeoneOnTheRock_OutOfItsStrikeOfTheSand_IsNeverStruck_AndItsKillPaysNothing()
        {
            var rules = new LandFieldRules();
            double rear = AmbusherBrain.RearRange(new AmbusherRules());
            int tried = 0, justPast = 0;
            foreach (Edge edge in Edges(rules, 8, Near))
            {
                foreach (double off in new[] { 4.5, 5.0, 5.5, 7.6 })
                {
                    var worm = new SandWorm(edge, rules);
                    worm.PlaceOnLine(edge.Distance + off);
                    if (!worm.PlayerCannotBeCome) continue;   // more sand within its rear range of them another way
                    tried++;
                    if (off < rear + 1.5) justPast++;
                    string where = edge + ", someone " + off.ToString("0.0") + " m off it";
                    // Shot at once, from there.
                    worm.ShootIt();
                    double outOfReachFrom = -1;
                    for (double t = 0; t < 30.0; t += Dt)
                    {
                        worm.Step(Dt);
                        if (!worm.Reach.InReach && outOfReachFrom < 0) outOfReachFrom = worm.Time;
                        if (worm.Time > LandReach.KeptSeconds + 0.5) Assert.IsFalse(worm.Reach.InReach, where + ": in reach again at " + worm.Time.ToString("F1") + " s in " + worm.Last.Mode);
                    }
                    TestContext.Out.WriteLine($"{where}: out of reach from {outOfReachFrom:0.00} s; came up {worm.Modes.FindAll(m => m == AmbusherMode.Rise).Count} times in 30 s, {worm.Refusals} steps refused, nearest {worm.Nearest:0.00} m");
                    Assert.That(outOfReachFrom, Is.InRange(LandReach.KeptSeconds - 0.01, LandReach.KeptSeconds + LandReach.Window + 0.01), where);
                    Assert.AreEqual(0.0, worm.Hurt, where + ": never struck");
                    Assert.IsFalse(worm.Modes.Contains(AmbusherMode.Coil), where + ": never reared at them");
                    Assert.IsFalse(worm.LeftTheSand, where);
                    Assert.Contains(AmbusherMode.Rise, worm.Modes, where + ": it came and went meanwhile");
                }
            }
            Assert.GreaterOrEqual(tried, 12, "rock beyond the sand was found on the real worlds");
            Assert.GreaterOrEqual(justPast, 6, "just past its rear range too");
        }

        /// <summary>
        /// Someone up where its strike can never rise to (pass 14's design review): standing on something 1.5 m over its sand
        /// well inside where it rears, it never rears at them or strikes them, and a kill from there pays nothing once it has
        /// been kept from them <see cref="LandReach.KeptSeconds"/>. Held up on the jets counts the same; a jump's arc never
        /// counts (they come down again), and neither does anything lower than it strikes.
        /// </summary>
        [Test]
        public void SomeonePerchedOverItsSand_IsNeverStruck_AndItsKillPaysNothing_ButAJumpIsNoPerch()
        {
            Assert.IsTrue(BurrowGround.Perched(1.5, false, true), "standing on a rock 1.5 m up");
            Assert.IsTrue(BurrowGround.Perched(1.5, true, false), "held up on the jets");
            Assert.IsFalse(BurrowGround.Perched(1.5, false, false), "a jump's arc: they come down again");
            Assert.IsFalse(BurrowGround.Perched(AmbusherBrain.TooHigh - 0.05, true, true), "low enough to be struck");
            var rules = new LandFieldRules();
            int tried = 0;
            foreach (Edge edge in Edges(rules, 4, Near))
            {
                var worm = new SandWorm(edge, rules) { PlayerUp = 1.5, PlayerStanding = true };
                worm.PlaceOnLine(3.0);
                string where = edge + ", someone 1.5 m up 3 m from its hole";
                worm.ShootIt();
                double outOfReachFrom = -1;
                for (double t = 0; t < 30.0; t += Dt)
                {
                    worm.Step(Dt);
                    if (!worm.Reach.InReach && outOfReachFrom < 0) outOfReachFrom = worm.Time;
                    if (worm.Time > LandReach.KeptSeconds + LandReach.Window) Assert.IsFalse(worm.Reach.InReach, where + ": in reach again at " + worm.Time.ToString("F1") + " s in " + worm.Last.Mode);
                }
                tried++;
                TestContext.Out.WriteLine($"{where}: out of reach from {outOfReachFrom:0.00} s; {string.Join(" > ", worm.Modes)}");
                Assert.AreEqual(0.0, worm.Hurt, where + ": never struck");
                Assert.IsFalse(worm.Modes.Contains(AmbusherMode.Coil), where + ": never reared at them");
                Assert.That(outOfReachFrom, Is.InRange(LandReach.KeptSeconds - 0.01, LandReach.KeptSeconds + LandReach.Window + 0.01), where);
                // Come down onto the sand there, it rears at them and strikes: in its reach again at once.
                worm.PlayerUp = 0.0;
                Assert.IsTrue(worm.RunUntil(10.0, w => w.Hurt > 0.0), where + ": come down, they are struck");
                Assert.IsTrue(worm.Reach.InReach, where + ": and its kill pays again");
            }
            Assert.GreaterOrEqual(tried, 3);
        }


        // ------------------------------------------------------------------ its pay

        /// <summary>
        /// The looks for sand round someone reach as far as it rears at someone from (<see cref="AmbusherBrain.RearRange"/>,
        /// the one number the brain's wait uses too) and no further: off a real edge, sand within that is never missed
        /// between the looks (but for the sliver a straight edge can hide between two looks of the outer ring), and sand
        /// further off is not counted. Further from its hole than it roams and rears is out of its reach wherever they stand.
        /// </summary>
        [Test]
        public void SandWithin_LooksUnderSomeone_AndAllRoundThemToWhereItRears()
        {
            var rules = new LandFieldRules();
            var worm = new AmbusherRules();
            double rear = AmbusherBrain.RearRange(worm);
            Assert.AreEqual(worm.strikeRange - AmbusherBrain.RearShort, rear, 1e-9);
            // Along a straight edge, the most a ring of looks can miss by.
            double sure = rear * Math.Cos(Math.PI / BurrowGround.LooksARing);
            Assert.Greater(sure, rear - 0.1, "the looks miss no more than a tenth of a metre");
            int tried = 0;
            foreach (Edge edge in Edges(rules, 8, 25.0))
            {
                BurrowGround ground = edge.Ground;
                Assert.IsTrue(ground.SandWithin(edge.Feet(edge.Distance - 1.0), rear), edge + ": standing on the sand");
                // Off the sand, within its rear range of it: never missed between the looks.
                for (double off = 0.25; off <= sure - 0.15; off += 0.25)
                    Assert.IsTrue(ground.SandWithin(edge.Feet(edge.Distance + off), rear), edge + ": " + off + " m off the sand, within its rear range of it");
                if (!ground.SandWithin(edge.Feet(edge.Distance + rear + 0.2), rear)) tried++;
                Assert.IsFalse(ground.CannotCome(edge.Feet(edge.Distance + 1.0), edge.Distance + 1.0, 30, rear));
                Assert.IsTrue(ground.CannotCome(edge.Feet(edge.Distance - 1.0), 30 + rear + 0.1, 30, rear), "beyond where it ever goes and rears");
                Assert.IsFalse(ground.CannotCome(edge.Feet(edge.Distance - 1.0), 30 + rear - 0.1, 30, rear), "just inside it");
            }
            Assert.GreaterOrEqual(tried, 3, "sand just past its rear range is not counted");
            Assert.IsFalse(new BurrowGround(null, 0.5).SandWithin(new Vec3d(0, 300, 0), rear));
        }

        /// <summary>
        /// Its pay, judged as the land creatures' (<see cref="LandReach"/>) with what a worm adds: after the player while it
        /// feels them or comes for them, and for <see cref="BurrowReach.HuntMemory"/> after (down its hole between tries,
        /// what was judged is kept); somewhere it cannot come is out of reach whatever it does; only its own fight answers
        /// them (rearing at, striking at or holding them, or tunnelling toward them), and being near them never does by itself
        /// (pass 14's design review: a worm lying at its sand's edge, near someone on the rock or on a patch of sand it could
        /// not get to, was judged in reach a second after it stopped).
        /// </summary>
        [Test]
        public void ItsPay_KeepsWhatWasJudged_DownItsHole_AndOnlyItsOwnFightAnswers()
        {
            const double reach = 4.6, climb = AmbusherBrain.TooHigh;
            // Kept at its sand's edge, 6 m from someone on the rock or on another patch of sand: refused, near by the land
            // rule (within its reach and the margin), which a worm must not count.
            var r = new BurrowReach();
            for (double t = 0; t < 5.0; t += Dt) r.Step(true, true, true, false, true, false, 6, 0, 0, reach, climb, Dt);
            Assert.IsFalse(r.InReach, "refused at the edge, near is no answer");
            // Lying at its edge after, feeling them 5 m off and refused no more: still no answer.
            for (double t = 0; t < 10.0; t += Dt) r.Step(true, true, true, false, false, false, 5, 0, 0, reach, climb, Dt);
            Assert.IsFalse(r.InReach, "lying near them at its edge is no answer either");
            // It goes down its hole and comes up again, feeling nobody: what was judged is kept while it remembers them.
            for (double t = 0; t < BurrowReach.HuntMemory - 0.5; t += Dt) r.Step(true, true, false, false, false, false, 12, 0, 0, reach, climb, Dt);
            Assert.IsFalse(r.InReach, "down its hole between tries, still out of reach");
            for (double t = 0; t < 1.0; t += Dt) r.Step(true, true, false, false, false, false, 12, 0, 0, reach, climb, Dt);
            Assert.IsTrue(r.InReach, "after the memory, a worm minding its own hole can be hunted for its pay");

            // Hurt keeps it after the player too.
            var h = new BurrowReach();
            for (double t = 0; t < 5.0; t += Dt) h.Step(true, true, true, false, true, false, 6, 0, 0, reach, climb, Dt);
            h.Hurt();
            for (double t = 0; t < BurrowReach.HuntMemory - 0.5; t += Dt) h.Step(true, true, false, false, false, false, 12, 0, 0, reach, climb, Dt);
            Assert.IsFalse(h.InReach);

            // Somewhere it can never come: out of reach after the kept time whatever it does, near or not, after them or not.
            var c = new BurrowReach();
            for (double t = 0; t < LandReach.KeptSeconds - 0.5; t += Dt) c.Step(true, true, false, false, false, true, 6, 0, 0, reach, climb, Dt);
            Assert.IsTrue(c.InReach);
            for (double t = 0; t < 1.6; t += Dt) c.Step(true, true, false, false, false, true, 6, 0, 0, reach, climb, Dt);
            Assert.IsFalse(c.InReach);
            // Rearing at them answers them whatever the looks for sand said (a lobe of sand they missed): in reach at once.
            c.Step(true, true, true, true, false, true, 3, 0, 0, reach, climb, Dt);
            Assert.IsTrue(c.InReach, "it rears at them");

            // Tunnelling toward them answers them, a judgement at a time.
            var g = new BurrowReach();
            for (double t = 0; t < 5.0; t += Dt) g.Step(true, true, true, false, true, false, 6, 0, 0, reach, climb, Dt);
            Assert.IsFalse(g.InReach);
            for (double t = 0; t < 2 * LandReach.Window + Dt; t += Dt) g.Step(true, true, true, false, false, false, 6, 0, 4.2 * Dt, reach, climb, Dt);
            Assert.IsTrue(g.InReach, "coming for them under the ground, it can answer them");

            // No player to be after (aboard, dead), or no jaws to hurt them with: the land creatures' rule, nothing kept.
            var gone = new BurrowReach();
            for (double t = 0; t < 5.0; t += Dt) gone.Step(true, true, true, false, true, false, 12, 0, 0, reach, climb, Dt);
            gone.Step(false, true, false, false, false, false, 0, 0, 0, reach, climb, Dt);
            Assert.IsTrue(gone.InReach);
            var harmless = new BurrowReach();
            for (double t = 0; t < 5.0; t += Dt) harmless.Step(true, false, false, false, true, false, 12, 0, 0, reach, climb, Dt);
            Assert.IsTrue(harmless.InReach, "a worm with no jaws left is no danger, and finishing it pays");
        }

        // ------------------------------------------------------------------ the Unity side

        // ------------------------------------------------------------------ the sand's colour

        /// <summary>
        /// The sandiness the ground's colour is worked out from (<see cref="TerrainPoint.Sand"/>, carried out of the height
        /// sum) is the worm's own sand (<see cref="PlanetTerrain.Sand"/>), everywhere on every world with sand, and carrying
        /// it changes no height.
        /// </summary>
        [Test]
        public void TheSandTheGroundIsColouredBy_IsTheWormsSand()
        {
            int sandy = 0;
            foreach (string id in SandWorlds)
            {
                PlanetTerrain terrain = Terrain(id, Seeds[0]);
                var random = new SeededRandom(91);
                for (int i = 0; i < 1500; i++)
                {
                    Vec3d d = RandomDirection(random);
                    TerrainPoint point = terrain.Sample(d);
                    double sand = terrain.Sand(d);
                    Assert.AreEqual(sand, point.Sand, 1e-5, id + " at " + d);
                    if (sand >= 0.5) sandy++;
                }
            }
            Assert.Greater(sandy, 300, "sand was met");
            Assert.AreEqual(0.5, (PlanetTerrain.SandEdgeFrom + PlanetTerrain.SandEdgeTo) * 0.5, 1e-9, "the colour's edge is centred on where its sand begins");
            Assert.AreEqual(0.5, new LandFieldRules().sandAtLeast, 1e-9);
        }

        /// <summary>
        /// The edge of the worm's sand can be seen (pass 14's design review: its world's edge had no colour of its own, and it
        /// struck from what looked like rock): across real edges by burrows, ground short of the sand's colour band is coloured
        /// exactly as it was, ground in the sand takes the world's sand colour, at least half shown where its sand begins, and
        /// the band from none to all is a short way across.
        /// </summary>
        [Test]
        public void TheEdgeOfItsSand_CanBeSeen_InTheGroundsColour()
        {
            var rules = new LandFieldRules();
            int tried = 0, slow = 0;
            var differences = new List<double>();
            foreach (Edge edge in Edges(rules, 40, 25.0))
            {
                PlanetTerrain terrain = edge.Terrain;
                // Walking out from the burrow across the edge: the last place the sand's colour is all there, and the first
                // where it is all gone.
                double full = 0, gone = double.PositiveInfinity;
                for (double along = 0; along <= edge.Distance + 30; along += 0.25)
                {
                    Vec3d d = edge.Direction(Math.Cos(edge.Bearing) * along, Math.Sin(edge.Bearing) * along);
                    TerrainPoint point = terrain.Sample(d);
                    terrain.ColorAt(d, point, 0.1, out float r, out float g, out float b);
                    TerrainPoint bare = point;
                    bare.Sand = 0;
                    terrain.ColorAt(d, bare, 0.1, out float r0, out float g0, out float b0);
                    double moved = Math.Sqrt((r - r0) * (r - r0) + (g - g0) * (g - g0) + (b - b0) * (b - b0));
                    if (point.Sand <= PlanetTerrain.SandEdgeFrom) Assert.AreEqual(0.0, moved, 1e-6, edge + ": ground off the sand keeps its colour");
                    // How plainly the sand stands out from the same ground without it (CIE 1976 colour difference: about 2
                    // can just be told apart side by side, 5 or more is plain).
                    if (point.Sand >= PlanetTerrain.SandEdgeTo) differences.Add(ColourDifference(r, g, b, r0, g0, b0));
                    if (along <= edge.Distance && point.Sand >= PlanetTerrain.SandEdgeTo) full = along;
                    if (along >= edge.Distance && point.Sand <= PlanetTerrain.SandEdgeFrom && double.IsPositiveInfinity(gone)) gone = along;
                }
                tried++;
                differences.Sort();
                double typical = differences.Count > 0 ? differences[differences.Count / 2] : 0, least = differences.Count > 0 ? differences[differences.Count / 10] : 0;
                differences.Clear();
                TestContext.Out.WriteLine($"{edge}: in the sand it stands out by {typical:0.0} typically, {least:0.0} at the least of nine in ten");
                Assert.GreaterOrEqual(typical, PlainColourDifference, edge + ": in the sand its colour is plain to see");
                double band = gone - full;
                TestContext.Out.WriteLine($"{edge}: its colour all there to {full - edge.Distance:+0.0;-0.0} m, all gone from {gone - edge.Distance:+0.0;-0.0} m about the edge ({band:0.0} m)");
                if (band > 25.0) slow++;
            }
            Assert.GreaterOrEqual(tried, 12);
            Assert.LessOrEqual(slow, tried / 8, "the edge is a short way across, not a slow fade");
        }

        /// <summary>
        /// The world wakes it in its sand under the ground with its footing, its sand, its credit and its pay; it measures
        /// the player's boots from their stance; its hold drags the suit; a step out of its sand is refused and said to its
        /// brain; the suit is held while said; the playtest log knows its footing and never sees it while it is under.
        /// </summary>
        [Test]
        public void TheGame_WakesItBuriedInItsSand_DragsTheSuit_AndLogsItsFootingAndSight()
        {
            string land = Read("Creatures", "LandCreatures.cs");
            string wake = Body(land, "void Wake(World w, PlanetSurface surface, int body, int index)");
            string theCase = wake.Substring(wake.IndexOf("case LandKind.Ambusher:", Ordinal));
            theCase = theCase.Substring(0, theCase.IndexOf("break;", Ordinal));
            foreach (string line in new[] { "ambusher.Footing = footing;", "ambusher.Burrow = w.Burrow;", "ambusher.Steepest = rules.burrowSlope;",
                                            "ambusher.Credit = Credit(haunt, body, w.Id, hauntIndex);", "ambusher.Died += _ => there.Gone[hauntIndex] = true;",
                                            "ambusher.StartUnder();" })
                StringAssert.Contains(line, theCase);
            StringAssert.Contains("haunt.Kind == LandKind.Ambusher", wake);
            StringAssert.Contains("ClearSand(footing, w.Burrow, world,", wake, "dug in only where it is still its sand");
            StringAssert.Contains("if (who is Ambusher ambusher && ambusher.AwareOfPlayer) return true;", land, "the music and the fight hold hear it");
            StringAssert.Contains("Burrow = new BurrowGround(surface.Terrain, rules.sandAtLeast)", land);

            string worm = Read("Creatures", "Ambusher.cs");
            StringAssert.Contains("eye.position - (land != null ? land.Up(eye.position) : up) * CombatWorld.PlayerEyeHeight", worm, "the player's boots from their stance, down the world's up");
            string drag = Body(worm, "void Drag(Transform eye, Vector3 velocity)");
            StringAssert.Contains("OrbitalAnte.Ship.Astronaut suit = OrbitalAnte.Ship.Astronaut.Current;", drag);
            StringAssert.Contains("suit.Carry(velocity);", drag);
            string move = Body(worm, "void Move(in AmbusherOrders orders, float dt, LandFooting land, out bool refused, out Vector3 moved)");
            StringAssert.Contains("if (InSand(land, to))", move);
            StringAssert.Contains("else refused = true;", move);
            StringAssert.Contains("Blocked = _blocked", worm, "a refused step is said to its brain");
            StringAssert.Contains("_blocked = refused;", worm);
            StringAssert.Contains("public bool InReach => !(Footing is LandFooting) || _reach.InReach;", worm);
            StringAssert.Contains("readonly BurrowReach _reach = new BurrowReach();", worm);
            StringAssert.Contains("if (hit.By == null) _reach.Hurt();", worm, "hurt by the player, it is after them");
            StringAssert.Contains("Burrow.CannotCome(", worm);
            StringAssert.Contains("Hunting && InReach", LineWith(worm, "public bool AwareOfPlayer =>"), "the music hears it only while it could answer them");
            string hunting = LineWith(worm, "public bool Hunting =>");
            StringAssert.Contains("Body.CanBite", hunting, "aware only with the means to hurt");
            StringAssert.Contains("Brain.AfterPlayer", hunting, "never a worm that only comes up by itself");
            StringAssert.Contains("_reach.Step(hostile, Body.CanBite, Hunting, Brain.Answering,", worm, "rearing, striking and holding answer them");
            // The player's test (and, since pass 15, a soldier's: Ambusher.CanComeTo) is one set of sums.
            string player = Body(worm, "bool CannotCome(LandFooting land, Vector3 feet, Vector3 home)");
            string cannot = Body(worm, "bool CannotCome(LandFooting land, Vector3 feet, Vector3 home, bool onJets, bool standing, int mostLooks, out int looks, out bool sure)");
            StringAssert.Contains("AmbusherBrain.RearRange(_rules)", cannot, "judged at the range it rears from, the brain's own number");
            StringAssert.Contains("BurrowGround.Perched(Vector3.Dot(feet - ground, radial), onJets, standing)", cannot, "up out of its strike");
            StringAssert.Contains("!suit.Airborne", player, "standing on something there, never a jump");
            StringAssert.Contains("CombatWorld.PlayerOnJets", player);
            Assert.Less(cannot.IndexOf("BurrowGround.HeldBack(", Ordinal), cannot.IndexOf("Burrow.CannotCome(", Ordinal), "the cheap test first");
            StringAssert.Contains("Drag(CombatWorld.PlayerEye, _dragging)", worm, "a pause never drops the hold for a step");
            StringAssert.Contains("parent.InverseTransformPoint(feet)", worm, "the player's last place kept in its parent's space");
            StringAssert.Contains("_animator.StartUnder(_pose)", Body(worm, "public void StartUnder()"), "its heap swells up from flat");
            StringAssert.Contains("if (kind == LandKind.Ambusher && !config.land.burrowsInSand) continue;", land, "its pictures only when it lives in the sand");

            string suit = Read("Ship", "Astronaut.cs");
            string fixedUpdate = suit.Substring(suit.IndexOf("bool held = Held;", Ordinal));
            StringAssert.Contains("move = Vector2.zero;", fixedUpdate.Substring(0, 200));
            StringAssert.Contains("&& live && !held;", LineWith(suit, "bool jumpNow = "));
            StringAssert.Contains("Vector3 level = held ? Vector3.ProjectOnPlane(_carry, _up)", suit);
            StringAssert.Contains("if (Vector3.Dot(rising, _up) > 0f) rising = Vector3.zero;", suit, "held off the ground, carried along and never up");

            string recorder = Read("Playtest", "PlaytestRecorder.cs");
            StringAssert.Contains("case Ambusher ambusher: return ambusher.Footing;", Body(recorder, "internal static Footing FootingOf(Component who)"));
            StringAssert.Contains("case Ambusher ambusher: return ambusher.Brain != null && ambusher.Hunting;", Body(recorder, "static bool AwareOfPlayer(Component who)"), "the log's notice is the game's");
            StringAssert.Contains("if (who is Ambusher worm && !worm.Showing) continue;", Body(recorder, "void PollCreatures(PlaytestLog log, Moment t)"));
        }

        // ------------------------------------------------------------------ a worm in real sand

        /// <summary>A burrow on a real world, and the way from it along which its sand ends soonest.</summary>
        sealed class Edge
        {
            public string World;
            public int Seed;
            public PlanetTerrain Terrain;
            public BurrowGround Ground;
            public Vec3d Burrow, East, North;
            /// <summary>
            /// How far the ground at the burrow is from the world's middle: metres along the ground are measured there, as the
            /// game measures them, not on the world's listed radius (Mars's dunes stand some 40 m above it, a tenth more).
            /// </summary>
            public double LocalRadius;
            /// <summary>Which way from the burrow, as an angle from east toward north.</summary>
            public double Bearing;
            /// <summary>How far from the burrow the sand ends that way (metres).</summary>
            public double Distance;

            public Vec3d Direction(double x, double z) => (Burrow + (East * x + North * z) * (1.0 / LocalRadius)).Normalized;
            public Vec3d Way => East * Math.Cos(Bearing) + North * Math.Sin(Bearing);
            /// <summary>Someone's feet this far from the burrow along the bearing, on the ground.</summary>
            public Vec3d Feet(double along)
            {
                Vec3d d = Direction(Math.Cos(Bearing) * along, Math.Sin(Bearing) * along);
                return d * (Terrain.Radius + Terrain.Height(d));
            }
            public override string ToString() => World + " " + Seed + " (sand ends " + Distance.ToString("F1") + " m off)";
        }

        /// <summary>
        /// How far from a burrow its sand's edge may be for someone just off it to be followed (the worm hunts only so far by
        /// footsteps, <see cref="AmbusherRules.huntRange"/>): with room for them to stand a strike and more off the edge.
        /// </summary>
        const double Near = 18.0;

        /// <summary>
        /// Burrows on the real worlds whose sand ends within <paramref name="within"/> metres one way, sand all the way to
        /// there: up to <paramref name="most"/>, shared out between the worlds with sand so each world's sand is tried.
        /// </summary>
        static IEnumerable<Edge> Edges(LandFieldRules rules, int most, double within)
        {
            int found = 0, each = Math.Max(1, (most + SandWorlds.Length - 1) / SandWorlds.Length);
            foreach (string id in SandWorlds)
            {
                int here = 0;
                foreach (int seed in Seeds)
                {
                    if (here >= each) break;
                    PlanetTerrain terrain = Terrain(id, seed);
                    var ground = new BurrowGround(terrain, rules.sandAtLeast);
                    foreach (LandHaunt burrow in BurrowField.Find(rules, new SeededRandom(seed), terrain, Vec3d.Zero, null, null))
                    {
                        Vec3d d = burrow.Direction;
                        Vec3d east = Vec3d.Cross(Math.Abs(d.Y) < 0.9 ? Vec3d.Up : Vec3d.Right, d).Normalized, north = Vec3d.Cross(d, east);
                        var edge = new Edge { World = id, Seed = seed, Terrain = terrain, Ground = ground, Burrow = d, East = east, North = north, Distance = double.MaxValue,
                                              LocalRadius = terrain.Radius + terrain.Height(d) };
                        for (int k = 0; k < 16; k++)
                        {
                            double bearing = k * Math.PI / 8;
                            Vec3d way = east * Math.Cos(bearing) + north * Math.Sin(bearing);
                            for (double s = 0.25; s <= 25; s += 0.25)
                            {
                                if (ground.Sandy((d + way * (s / edge.LocalRadius)).Normalized)) continue;
                                // Found within a quarter of a metre: narrowed down to a centimetre, so a test can stand
                                // someone a known distance off the sand.
                                double sandy = s - 0.25, bare = s;
                                for (int i = 0; i < 5; i++)
                                {
                                    double mid = (sandy + bare) * 0.5;
                                    if (ground.Sandy((d + way * (mid / edge.LocalRadius)).Normalized)) sandy = mid;
                                    else bare = mid;
                                }
                                if (bare < edge.Distance)
                                {
                                    edge.Distance = bare;
                                    edge.Bearing = bearing;
                                }
                                break;
                            }
                        }
                        if (edge.Distance > within) continue;
                        yield return edge;
                        if (++found >= most) yield break;
                        if (++here >= each) break;
                    }
                }
            }
        }

        /// <summary>
        /// The worm's brain on a world's real sand, as the game runs it: positions are metres east and north of its burrow,
        /// taken onto the ball for the sand; a step under the ground that would leave the sand is refused and said to its
        /// brain the next frame; its pay is judged as the game judges it. The ground is taken as level for the strike (the
        /// game lays it along a dune's slope).
        /// </summary>
        sealed class SandWorm
        {
            public readonly AmbusherRules Rules = new AmbusherRules();
            public readonly AmbusherBody Body;
            public readonly AmbusherBrain Brain;
            public readonly BurrowReach Reach = new BurrowReach();
            readonly Edge _edge;
            public double X, Z, Heading, PlayerX, PlayerZ, Time, Hurt, FirstBite = -1, Nearest = double.MaxValue;
            /// <summary>How high the player's feet are over the ground under them (metres), standing on something or on their jets.</summary>
            public double PlayerUp;
            public bool PlayerStanding = true, PlayerOnJets;
            public bool Refused, LeftTheSand;
            public int Refusals;
            public AmbusherOrders Last;
            public readonly List<AmbusherMode> Modes = new List<AmbusherMode> { AmbusherMode.Under };
            double _nextLook;
            bool _cannotCome;

            public SandWorm(Edge edge, LandFieldRules rules)
            {
                _edge = edge;
                Body = new AmbusherBody(Rules.hp);
                Brain = new AmbusherBrain(Rules);
                Brain.StartUnder();
                Last.Mode = AmbusherMode.Under;
            }

            public void PlaceOnLine(double along)
            {
                PlayerX = Math.Cos(_edge.Bearing) * along;
                PlayerZ = Math.Sin(_edge.Bearing) * along;
            }

            bool Sandy(double x, double z) => _edge.Ground.Sandy(_edge.Direction(x, z));

            Vec3d PlayerFeet()
            {
                Vec3d d = _edge.Direction(PlayerX, PlayerZ);
                return d * (_edge.Terrain.Radius + _edge.Terrain.Height(d));
            }

            /// <summary>As the game judges it (<c>Ambusher.CannotCome</c>): up out of its strike, or none of its sand within its rear range.</summary>
            public bool PlayerCannotBeCome
                => BurrowGround.Perched(PlayerUp, PlayerOnJets, PlayerStanding)
                || _edge.Ground.CannotCome(PlayerFeet(), Math.Sqrt(PlayerX * PlayerX + PlayerZ * PlayerZ), Rules.roamRadius, AmbusherBrain.RearRange(Rules));

            Vec3d Local(double x, double z, double y = 0.0)
            {
                double dx = x - X, dz = z - Z, s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(dx * c - dz * s, y, dx * s + dz * c);
            }

            public void ShootIt()
            {
                Brain.Hurt(24, Body);
                Reach.Hurt();
            }

            public void Run(double seconds, Func<SandWorm, bool> done) => RunUntil(seconds, done);

            public bool RunUntil(double seconds, Func<SandWorm, bool> done)
            {
                for (double t = 0; t < seconds; t += Dt)
                {
                    Step(Dt);
                    if (done(this)) return true;
                }
                return false;
            }

            public void Step(double dt)
            {
                double distance = Math.Sqrt((PlayerX - X) * (PlayerX - X) + (PlayerZ - Z) * (PlayerZ - Z));
                var senses = new AmbusherSenses
                {
                    Hostile = true, Player = Local(PlayerX, PlayerZ, PlayerUp), Noise = 1.0, ClearLine = true,
                    ClearAbove = Sandy(X, Z), Home = Local(0, 0), Blocked = Refused,
                };
                AmbusherOrders orders = Brain.Think(Body, senses, dt);
                Heading += orders.TurnRate * dt;
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                double mx = (orders.Velocity.X * c + orders.Velocity.Z * s) * dt, mz = (-orders.Velocity.X * s + orders.Velocity.Z * c) * dt;
                Refused = false;
                double gained = 0;
                if (mx != 0 || mz != 0)
                {
                    Assert.IsTrue(Brain.Buried, "it only moves under the ground");
                    if (Sandy(X + mx, Z + mz))
                    {
                        X += mx;
                        Z += mz;
                        gained = distance - Math.Sqrt((PlayerX - X) * (PlayerX - X) + (PlayerZ - Z) * (PlayerZ - Z));
                    }
                    else
                    {
                        Refused = true;
                        Refusals++;
                    }
                }
                if (!Sandy(X, Z)) LeftTheSand = true;
                if (orders.Holding)
                {
                    PlayerX += (orders.Pull.X * c + orders.Pull.Z * s) * dt;
                    PlayerZ += (-orders.Pull.X * s + orders.Pull.Z * c) * dt;
                }
                if (orders.Bite > 0.0)
                {
                    if (Hurt <= 0.0) FirstBite = Time;
                    Hurt += orders.Bite;
                }
                if (Time >= _nextLook)
                {
                    _nextLook = Time + 0.25;
                    _cannotCome = PlayerCannotBeCome;
                }
                bool felt = distance < AmbusherBrain.FeelRange(Rules, Body, 1.0);
                bool aware = Body.CanBite && (felt || Brain.AfterPlayer);
                Reach.Step(true, Body.CanBite, aware, Brain.Answering, Refused, _cannotCome, distance, PlayerUp, gained, Rules.strikeRange, AmbusherBrain.TooHigh, dt);
                Nearest = Math.Min(Nearest, Math.Sqrt((PlayerX - X) * (PlayerX - X) + (PlayerZ - Z) * (PlayerZ - Z)));
                if (orders.Mode != Modes[Modes.Count - 1]) Modes.Add(orders.Mode);
                Last = orders;
                Time += dt;
            }
        }

        // ------------------------------------------------------------------ helpers

        static readonly object Lock = new object();
        static readonly Dictionary<string, PlanetTerrain> Built = new Dictionary<string, PlanetTerrain>();
        static Dictionary<string, double> _radii;

        static Dictionary<string, double> Radii()
        {
            if (_radii != null) return _radii;
            var radii = new Dictionary<string, double>();
            foreach (BodySpec body in SolarSystemDefaults.Bodies()) radii[body.id] = body.radius;
            return _radii = radii;
        }

        /// <summary>A world's real ground for a seed (built once a test run), or the same world with its dunes taken away.</summary>
        static PlanetTerrain Terrain(string id, int seed, bool dunes = true)
        {
            string key = id + "/" + seed + (dunes ? "" : "/flat");
            lock (Lock)
            {
                if (Built.TryGetValue(key, out PlanetTerrain built)) return built;
                PlanetProfile profile = PlanetProfiles.Defaults().Find(p => p.bodyId == id);
                Assert.IsNotNull(profile, id);
                if (!dunes) profile.duneHeight = 0;
                var terrain = new PlanetTerrain(profile, id, Radii()[id], seed);
                Built[key] = terrain;
                return terrain;
            }
        }

        /// <summary>Some places in a world's sand, to stand camps in on purpose.</summary>
        static List<Vec3d> SandyPlaces(PlanetTerrain terrain, double least, int count, int seed)
        {
            var places = new List<Vec3d>();
            var random = new SeededRandom(seed + 77);
            for (int tries = 0; tries < 4000 && places.Count < count; tries++)
            {
                Vec3d d = RandomDirection(random);
                if (terrain.Sand(d) >= least) places.Add(d);
            }
            return places;
        }

        static Vec3d RandomDirection(SeededRandom random)
        {
            double y = random.NextDouble() * 2 - 1, a = random.NextDouble() * Math.PI * 2, r = Math.Sqrt(Math.Max(0.0, 1.0 - y * y));
            return new Vec3d(r * Math.Cos(a), y, r * Math.Sin(a));
        }

        /// <summary>A colour difference (CIE 1976) that can be seen at a glance, not only side by side.</summary>
        const double PlainColourDifference = 5.0;

        /// <summary>The CIE 1976 difference between two of the ground's colours (sRGB, as the meshes carry them, D65 white).</summary>
        static double ColourDifference(float r1, float g1, float b1, float r2, float g2, float b2)
        {
            Lab(r1, g1, b1, out double l1, out double a1, out double bb1);
            Lab(r2, g2, b2, out double l2, out double a2, out double bb2);
            return Math.Sqrt((l1 - l2) * (l1 - l2) + (a1 - a2) * (a1 - a2) + (bb1 - bb2) * (bb1 - bb2));
        }

        static void Lab(double r, double g, double b, out double l, out double a, out double bb)
        {
            r = Linear(r); g = Linear(g); b = Linear(b);
            double x = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047, y = 0.2126 * r + 0.7152 * g + 0.0722 * b, z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883;
            double fx = F(x), fy = F(y), fz = F(z);
            l = 116 * fy - 16;
            a = 500 * (fx - fy);
            bb = 200 * (fy - fz);
        }

        static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static double F(double t) => t > 0.008856 ? Math.Pow(t, 1.0 / 3.0) : 7.787 * t + 16.0 / 116.0;

        static double Apart(Vec3d a, Vec3d b, double radius) => Math.Acos(Math.Max(-1, Math.Min(1, Vec3d.Dot(a, b.Normalized)))) * radius;

        const StringComparison Ordinal = StringComparison.Ordinal;

        static string Read(string folder, string file) => File.ReadAllText(Path.Combine(RuntimeFolder(), folder, file));

        static string LineWith(string text, string start)
        {
            int at = text.IndexOf(start, Ordinal);
            Assert.GreaterOrEqual(at, 0, start);
            int end = text.IndexOf('\n', at);
            return end < 0 ? text.Substring(at) : text.Substring(at, end - at);
        }

        /// <summary>A method's text, from its signature to the closing brace at its own indent.</summary>
        static string Body(string text, string signature)
        {
            int at = text.IndexOf(signature, Ordinal);
            Assert.GreaterOrEqual(at, 0, signature);
            int lineStart = text.LastIndexOf('\n', at) + 1;
            string indent = text.Substring(lineStart, at - lineStart);
            int end = text.IndexOf("\n" + indent + "}", at, Ordinal);
            Assert.Greater(end, at, signature + ": its closing brace");
            return text.Substring(at, end - at);
        }

        static string RuntimeFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string candidate in new[] { Path.Combine(dir, "Assets", "OrbitalAnte", "Scripts", "Runtime"), Path.Combine(dir, "unity", "Assets", "OrbitalAnte", "Scripts", "Runtime") })
                    if (Directory.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Scripts", "Runtime");
        }
    }
}
