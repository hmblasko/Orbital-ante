using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Planets;
using OrbitalAnte.Space;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The ground shader's fine relief (OA_Ground in OA_Terrain.shader) and its C# twin <see cref="GroundRelief"/>, and
    /// the sand's look of its own (Ralph loop pass 18): the ground mesh carries the share of sand at every corner, the
    /// shader leaves its stones off sand and draws the wind's ripples on it, and the C# does the same sums.
    /// </summary>
    public class GroundReliefTests
    {
        // ------------------------------------------------------------------ the shader and the C# agree

        [Test]
        public void TheShader_UsesTheSameNumbers_AsTheseSums()
        {
            string shader = ShaderText();
            var defines = new Dictionary<string, double>();
            foreach (Match m in Regex.Matches(shader, @"#define\s+OA_SAND_([A-Z_]+)\s+([0-9.]+)"))
                defines[m.Groups[1].Value] = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            var want = new Dictionary<string, double>
            {
                ["WAVE"] = GroundRelief.Wave, ["HEIGHT"] = GroundRelief.Height, ["SKEW"] = GroundRelief.Skew,
                ["WANDER"] = GroundRelief.Wander, ["BEND"] = GroundRelief.Bend, ["TONE"] = GroundRelief.Tone,
                ["HUMMOCKS"] = GroundRelief.HummocksOnSand, ["FULL_DOTS"] = GroundRelief.FullDots, ["GONE_DOTS"] = GroundRelief.GoneDots,
                ["SLIP_FROM"] = GroundRelief.SlipFrom, ["SLIP_TO"] = GroundRelief.SlipTo, ["POLE_FROM"] = GroundRelief.PoleFrom,
                ["POLE_TO"] = GroundRelief.PoleTo, ["PATCH_LEAST"] = GroundRelief.PatchLeast, ["PATCH_SWING"] = GroundRelief.PatchSwing,
                ["EDGE_FROM"] = GroundRelief.EdgeFrom, ["EDGE_TO"] = GroundRelief.EdgeTo,
                ["SKEW_GONE_DOTS"] = GroundRelief.SkewGoneDots, ["SKEW_FULL_DOTS"] = GroundRelief.SkewFullDots,
                ["BREAK_FROM"] = GroundRelief.BreakFrom, ["BREAK_TO"] = GroundRelief.BreakTo,
            };
            foreach (KeyValuePair<string, double> pair in want)
            {
                Assert.IsTrue(defines.ContainsKey(pair.Key), "the shader defines OA_SAND_" + pair.Key);
                Assert.AreEqual(pair.Value, defines[pair.Key], 1e-9, "OA_SAND_" + pair.Key);
            }
            Assert.AreEqual(want.Count, defines.Count, "every OA_SAND_ number has its C# twin");

            // The layers every ground has: the shader's own literals, as the C# names them.
            string ground = GroundFunction(shader);
            HasNumbers(ground, "OA_Noise(place * #)", GroundRelief.BroadScale);
            HasNumbers(ground, "OA_Noise(place * # + #)", GroundRelief.MidScale, GroundRelief.MidShift);
            HasNumbers(ground, "OA_Noise(turned * # + #)", GroundRelief.FineScale, GroundRelief.FineShift);
            HasNumbers(ground, "half nearMid = saturate(1.0 - range / #) * saturate(1.5 - footprint * #)", GroundRelief.MidReach, GroundRelief.MidFootprint);
            HasNumbers(ground, "half nearFine = saturate(1.0 - range / #)", GroundRelief.FineReach);
            HasNumbers(ground, "nearFine *= nearFine * saturate(1.5 - footprint * #)", GroundRelief.FineFootprint);
            HasNumbers(ground, "relief = ((mid - 0.5) * # * nearMid * hummocks + stone * # * nearFine", GroundRelief.MidRelief, GroundRelief.StoneRelief);
            HasNumbers(ground, "half value = (broad - 0.5) * # + (mid - 0.5) * # * nearMid + (fine - 0.5) * # * nearFine * rock", GroundRelief.BroadValue, GroundRelief.MidValue, GroundRelief.FineValue);
            HasNumbers(ground, "albedo * half3(#, 1.0, #)", GroundRelief.DriftR, GroundRelief.DriftB);
            HasNumbers(ground, "stone * nearFine * #)", GroundRelief.StoneGrey);
            foreach (string piece in new[]
            {
                "saturate(fine * 1.6 - 0.55)",
                "stone *= stone * rock",
                "float3(0.36, 0.48, -0.8)", "float3(-0.8, 0.6, 0.0)", "float3(0.48, 0.64, 0.6)",
                "place.y / OA_SAND_WAVE + (mid - 0.5) * (2.0 * OA_SAND_WANDER) + (broad - 0.5) * (2.0 * OA_SAND_BEND)",
                "frac(phase) * 6.2831853",
                "half skew = OA_SAND_SKEW * saturate((dots - OA_SAND_SKEW_GONE_DOTS) / (OA_SAND_SKEW_FULL_DOTS - OA_SAND_SKEW_GONE_DOTS))",
                "sin(turn + skew * sin(turn)) * (OA_SAND_PATCH_LEAST + OA_SAND_PATCH_SWING * broad) * rippleOn",
                "smoothstep(OA_SAND_BREAK_FROM, OA_SAND_BREAK_TO, mid)",
                "half hummocks = 1.0 - sand * (1.0 - OA_SAND_HUMMOCKS)",
                "ripple * (0.5 * OA_SAND_HEIGHT)",
                "ripple * (0.5 * OA_SAND_TONE)",
                "smoothstep(OA_SAND_SLIP_FROM, OA_SAND_SLIP_TO, level)",
                "smoothstep(OA_SAND_POLE_FROM, OA_SAND_POLE_TO, length(up.xz))",
                "float dots = OA_SAND_WAVE / max(footprint, 1e-4)",
                "saturate((dots - OA_SAND_GONE_DOTS) / (OA_SAND_FULL_DOTS - OA_SAND_GONE_DOTS))",
            })
                StringAssert.Contains(piece, ground, "OA_Ground has " + piece);
            // The stones' noise is only read off the sand, the ripples' sums only on it: pure sand pays for no stones,
            // and (pass 18's Deck review) ground with no sand pays for no ripples, the strength's sums included.
            StringAssert.Contains("if (nearFine * rock > 0.0)", ground);
            StringAssert.Contains("if (rippleOn > 0.0)", ground);
            int gate = ground.IndexOf("[branch] if (sand > 0.0)", StringComparison.Ordinal);
            Assert.Greater(gate, 0, "the ripples are behind a branch on the sand");
            Assert.Greater(ground.IndexOf("half rippleOn = sand", StringComparison.Ordinal), gate, "their strength is worked out inside it");
            Assert.Greater(ground.IndexOf("if (rippleOn > 0.0)", StringComparison.Ordinal), gate);
            Assert.Greater(ground.IndexOf("half skew = ", StringComparison.Ordinal), ground.IndexOf("if (rippleOn > 0.0)", StringComparison.Ordinal), "the skew only where ripples are drawn");
        }

        [Test]
        public void TheShader_ReadsTheSand_TheWayTheTilesWriteIt()
        {
            string shader = ShaderText();
            StringAssert.Contains("float4 direction : TEXCOORD0;", shader, "the ground's up carries a fourth number");
            StringAssert.Contains("float4 direction : TEXCOORD2;", shader, "and hands it on to the dots");
            // Only a world's own ground has sand: anything else drawn with the ground's material reads as none.
            StringAssert.Contains("half sand = grounded * smoothstep(OA_SAND_EDGE_FROM, OA_SAND_EDGE_TO, saturate(1.0 - input.direction.w));", shader);
            StringAssert.Contains("OA_Ground(albedo, input.positionOS, upOS, sand, dot(normal, up), range", shader);
            // Never a reserved word of the shading languages the shader is turned into for the Deck.
            foreach (string word in new[] { " flat ", " smooth ", " sample ", " patch ", " real " })
                StringAssert.DoesNotContain(word, GroundFunction(shader).Replace("(", " ").Replace(")", " ").Replace(",", " ").Replace(";", " "), "a variable named" + word);

            string surface = RuntimeText("Planets", "PlanetSurface.cs");
            StringAssert.Contains("static readonly List<Vector4> DirectionBuffer", surface);
            StringAssert.Contains("GroundRelief.Packed(chunk.Sand != null ? chunk.Sand[i] : 0f)", surface);
            StringAssert.Contains("n.Mesh.SetUVs(0, DirectionBuffer);", surface);

            // What the mesh carries is how much is not sand, so one with no fourth number (read as 1) is no sand.
            Assert.AreEqual(0.0, GroundRelief.Unpacked(1.0), 1e-9);
            for (double sand = 0; sand <= 1.0001; sand += 0.125)
                Assert.AreEqual(sand, GroundRelief.Unpacked(GroundRelief.Packed(sand)), 1e-6, "sand " + sand);
            Assert.AreEqual(1f, GroundRelief.Packed(-0.2), 1e-9, "never less than no sand");
            Assert.AreEqual(0f, GroundRelief.Packed(1.3), 1e-9, "never more than all sand");
        }

        // ------------------------------------------------------------------ the tiles carry it

        [Test]
        public void EveryCornerOfATile_CarriesTheSandThere_AndTheSkirtItsEdgesSand()
        {
            int checkedTiles = 0, sandy = 0, bare = 0;
            foreach (string id in new[] { "Mars", "Titan", "Earth" })
            {
                PlanetTerrain terrain = Terrain(id, 7);
                // Tiles at the finest level the game draws near the eye round places at the sand's edge.
                foreach (Vec3d at in EdgesOfTheSand(terrain, 3))
                {
                    int level = FinestLevel(terrain.Radius);
                    CubeSphere.Locate(at, out int face, out double u, out double v);
                    int cells = 1 << level;
                    int ix = Math.Min(cells - 1, (int)((u + 1) * 0.5 * cells)), iy = Math.Min(cells - 1, (int)((v + 1) * 0.5 * cells));
                    ChunkData chunk = TerrainMesher.Build(terrain, face, level, ix, iy, false);
                    Assert.IsNotNull(chunk.Sand, "the tile carries the sand");
                    Assert.AreEqual(chunk.VertexCount, chunk.Sand.Length, "one share a corner");
                    int side = TerrainMesher.Quads + 1, surface = side * side;
                    for (int i = 0; i < surface; i++)
                    {
                        var corner = new Vec3d(chunk.Positions[i * 3], chunk.Positions[i * 3 + 1], chunk.Positions[i * 3 + 2]).Normalized;
                        Assert.AreEqual(terrain.Sand(corner), chunk.Sand[i], 2e-5, id + " corner " + i + ": the same share the ground's colour is made from");
                        if (chunk.Sand[i] > 0.9f) sandy++;
                        if (chunk.Sand[i] < 0.1f) bare++;
                    }
                    for (int i = surface; i < chunk.VertexCount; i++)
                    {
                        // A skirt hangs straight down from an edge corner: it carries that corner's sand.
                        var down = new Vec3d(chunk.Positions[i * 3], chunk.Positions[i * 3 + 1], chunk.Positions[i * 3 + 2]).Normalized;
                        Assert.AreEqual(terrain.Sand(down), chunk.Sand[i], 2e-5, id + " skirt corner " + i);
                    }
                    checkedTiles++;
                }
            }
            Assert.GreaterOrEqual(checkedTiles, 6);
            Assert.Greater(sandy, 500, "the tiles at the sand's edge have sand in them");
            Assert.Greater(bare, 500, "and ground with none");
            TestContext.WriteLine($"{checkedTiles} tiles at the sand's edge: {sandy} corners of sand, {bare} with none");
        }

        // ------------------------------------------------------------------ what it draws

        [Test]
        public void NoStone_EverLiesOnSand_AndOffItStonesStillDo()
        {
            var random = new SeededRandom(18);
            int stonesOff = 0, stonesOn = 0;
            for (int i = 0; i < 4000; i++)
            {
                Vec3d place = Near(random, 180.0);
                Vec3d up = place.Normalized;
                GroundRelief.Relief(place, up, 1.0, 1.0, 4.0, 0.01, 1.0, out GroundRelief.Layers sand);
                Assert.AreEqual(0.0, sand.Stone, 1e-12, "no stone on sand");
                Assert.AreEqual(0.5, sand.Fine, 1e-12, "the stones' noise is not even read on sand");
                if (sand.Stone > 0) stonesOn++;
                GroundRelief.Relief(place, up, 0.0, 1.0, 4.0, 0.01, 1.0, out GroundRelief.Layers rock);
                Assert.AreEqual(0.0, rock.Ripple, 1e-12, "no ripple off sand");
                if (rock.Stone > 0.2) stonesOff++;
            }
            Assert.AreEqual(0, stonesOn);
            Assert.Greater(stonesOff, 200, "stones still lie on the ground that is not sand");
        }

        [Test]
        public void Ripples_AreDrawnOnlyOnSand_OnlyWhileAWaveSpansEnoughDots_OffSlipFaces_AndAwayFromThePoles()
        {
            Vec3d equator = new Vec3d(1, 0, 0);
            Assert.AreEqual(1.0, GroundRelief.RippleStrength(1.0, 0.01, 1.0, equator, 0.5), 1e-9, "full on level sand close by");
            Assert.AreEqual(0.0, GroundRelief.RippleStrength(0.0, 0.01, 1.0, equator, 0.5), 1e-9, "none off the sand");
            Assert.AreEqual(0.5, GroundRelief.RippleStrength(0.5, 0.01, 1.0, equator, 0.5), 1e-9, "half on half sand");
            // A wave spanning four dots or fewer would shimmer: none. Eight or more: full.
            Assert.AreEqual(0.0, GroundRelief.RippleStrength(1.0, GroundRelief.Wave / GroundRelief.GoneDots, 1.0, equator, 0.5), 1e-9);
            Assert.AreEqual(0.0, GroundRelief.RippleStrength(1.0, GroundRelief.Wave / 3.0, 1.0, equator, 0.5), 1e-9);
            Assert.AreEqual(1.0, GroundRelief.RippleStrength(1.0, GroundRelief.Wave / GroundRelief.FullDots, 1.0, equator, 0.5), 1e-9);
            // A dune's slip face (steeper than about 35 degrees) keeps none.
            Assert.AreEqual(0.0, GroundRelief.RippleStrength(1.0, 0.01, Math.Cos(36 * Math.PI / 180), equator, 0.5), 1e-9);
            Assert.AreEqual(1.0, GroundRelief.RippleStrength(1.0, 0.01, Math.Cos(20 * Math.PI / 180), equator, 0.5), 1e-9);
            // Crests run round the axis, so near a pole they would close into rings: none past about 70 degrees.
            Assert.AreEqual(0.0, GroundRelief.RippleStrength(1.0, 0.01, 1.0, FromLatitude(70), 0.5), 1e-9);
            Assert.AreEqual(1.0, GroundRelief.RippleStrength(1.0, 0.01, 1.0, FromLatitude(50), 0.5), 1e-9);
            Assert.AreEqual(1.0, GroundRelief.RippleStrength(1.0, 0.01, 1.0, FromLatitude(-50), 0.5), 1e-9);

            // On the Deck's picture (1280 x 800, the eye 1.6 m up), how far off they still show along the ground.
            double dot = 2 * Math.Tan(DeckFieldOfView * Math.PI / 360) / 800;
            double gone = 0;
            for (double d = 1; d < 200; d += 0.25)
            {
                double slant = 1.6 / Math.Sqrt(d * d + 1.6 * 1.6);
                double footprint = d * dot * Math.Sqrt(1 + 1 / (slant * slant));
                if (GroundRelief.RippleStrength(1, footprint, 1, equator, 0.5) <= 0) { gone = d; break; }
            }
            TestContext.WriteLine($"Looking along level sand from 1.6 m on the Deck, the ripples are gone by {gone:0.0} m");
            StringAssert.Contains("public float fieldOfView = 80f;", RuntimeText("Ship", "ShipConfig.cs"), "the suit's eye sees 80 degrees top to bottom");
            Assert.That(gone, Is.InRange(6.0, 30.0), "underfoot detail, gone well before the hummocks are");
        }

        [Test]
        public void ARipple_IsSteepOnOneSide_GentleOnTheOther_AndNeverACliff()
        {
            // Along a line north across the crests, on level sand near the equator of a Mars-sized world.
            const double radius = 3389.5 * 0.06;
            double steepUp = 0, steepDown = 0;
            const double step = 0.004;
            for (int line = 0; line < 12; line++)
            {
                double lon = line * 0.7;
                double previous = double.NaN;
                for (double s = 0; s < 12; s += step)
                {
                    Vec3d up = FromLatLon(5 + s / radius * 180 / Math.PI, lon);
                    double h = GroundRelief.Relief(up * radius, up, 1.0, 1.0, 3.0, 0.005, 1.0, out _);
                    if (!double.IsNaN(previous))
                    {
                        double slope = (h - previous) / step;
                        steepUp = Math.Max(steepUp, slope);
                        steepDown = Math.Max(steepDown, -slope);
                    }
                    previous = h;
                }
            }
            double steep = Math.Max(steepUp, steepDown), gentle = Math.Min(steepUp, steepDown);
            TestContext.WriteLine($"steepest slopes across the crests: {steep:0.000} one way, {gentle:0.000} the other");
            Assert.Greater(steep / gentle, 1.8, "a ripple leans: a gentle side to the wind, a steep side away");
            Assert.Less(steep, 0.5, "never steeper than about 27 degrees: a ripple, not a step");
            Assert.Greater(gentle, 0.04, "and both sides catch a low Sun");
        }

        [Test]
        public void TheCrests_WanderAndTurn_SoNoTwoStretchesAreAlike()
        {
            // Crests found along lines north on level sand: about a wave apart, never evenly, and not lined up from one
            // line to the next.
            const double radius = 3389.5 * 0.06;
            var spacing = new List<double>();
            var firstCrest = new List<double>();
            for (int line = 0; line < 24; line++)
            {
                double lon = line * 1.3;
                double previous = double.NaN, before = double.NaN, lastCrest = double.NaN;
                for (double s = 0; s < 30; s += 0.01)
                {
                    Vec3d up = FromLatLon(8 + s / radius * 180 / Math.PI, lon);
                    GroundRelief.Relief(up * radius, up, 1.0, 1.0, 3.0, 0.005, 1.0, out GroundRelief.Layers l);
                    // Where the crests are, whatever their strength (a break would skip one).
                    double h = GroundRelief.Ripple(up * radius, l.Mid, l.Broad, 0.005);
                    if (!double.IsNaN(before) && previous > before && previous >= h && previous > 0.2)
                    {
                        if (!double.IsNaN(lastCrest)) spacing.Add(s - 0.01 - lastCrest);
                        else firstCrest.Add(s - 0.01);
                        lastCrest = s - 0.01;
                    }
                    before = previous;
                    previous = h;
                }
            }
            double mean = 0;
            foreach (double d in spacing) mean += d;
            mean /= spacing.Count;
            double spread = 0;
            foreach (double d in spacing) spread += (d - mean) * (d - mean);
            spread = Math.Sqrt(spread / spacing.Count);
            double firstMean = 0, firstSpread = 0;
            foreach (double f in firstCrest) firstMean += f;
            firstMean /= firstCrest.Count;
            foreach (double f in firstCrest) firstSpread += (f - firstMean) * (f - firstMean);
            firstSpread = Math.Sqrt(firstSpread / firstCrest.Count);
            TestContext.WriteLine($"{spacing.Count} crest gaps: {mean:0.000} m on average, spread {spread:0.000} m; the first crest of each line {firstMean:0.00} m in, spread {firstSpread:0.00} m");
            Assert.That(mean, Is.InRange(GroundRelief.Wave * 0.8, GroundRelief.Wave * 1.35), "about a wave apart (a little more off the equator)");
            Assert.Greater(spread / mean, 0.08, "never evenly: no machine-made corduroy");
            Assert.Greater(firstSpread, GroundRelief.Wave * 0.15, "crests a few metres apart east and west are not lined up");
        }

        [Test]
        public void TheSandsHummocks_AreLower_AndItsCrestsPalerThanItsTroughs()
        {
            var random = new SeededRandom(81);
            double rockSwing = 0, sandSwing = 0;
            double crestTone = 0, troughTone = 0;
            int crests = 0, troughs = 0;
            for (int i = 0; i < 3000; i++)
            {
                Vec3d place = Near(random, 180.0);
                Vec3d up = place.Normalized;
                // Far enough that only the hummocks show (no stones, no ripples).
                double rock = GroundRelief.Relief(place, up, 0.0, 1.0, 60.0, 0.4, 1.0, out _);
                double sand = GroundRelief.Relief(place, up, 1.0, 1.0, 60.0, 0.4, 1.0, out _);
                rockSwing = Math.Max(rockSwing, Math.Abs(rock));
                sandSwing = Math.Max(sandSwing, Math.Abs(sand));
                // Close, on sand: the colour of a crest against a trough.
                GroundRelief.Relief(place, up, 1.0, 1.0, 3.0, 0.005, 1.0, out GroundRelief.Layers l);
                double r = 0.5, g = 0.4, b = 0.3;
                GroundRelief.Colour(l, 1.0, ref r, ref g, ref b);
                if (l.Ripple > 0.6) { crestTone += g; crests++; }
                if (l.Ripple < -0.6) { troughTone += g; troughs++; }
            }
            Assert.AreEqual(GroundRelief.HummocksOnSand, sandSwing / rockSwing, 0.02, "the hummocks on sand are that share of the soil's");
            Assert.Greater(crests, 50);
            Assert.Greater(troughs, 50);
            Assert.Greater(crestTone / crests, troughTone / troughs * 1.02, "a crest is paler than a trough");
        }

        // ------------------------------------------------------------------ pass 18's design and Deck reviews

        [Test]
        public void TheSand_IsDrawnAsSand_OverTheBandWhereItsColourTurns_RoundTheWormsSand()
        {
            // No sand under the band, all sand over it, rising evenly through it.
            Assert.AreEqual(0.0, GroundRelief.Shown(-0.3), 1e-12);
            Assert.AreEqual(0.0, GroundRelief.Shown(0.0), 1e-12);
            Assert.AreEqual(0.0, GroundRelief.Shown(GroundRelief.EdgeFrom), 1e-12);
            Assert.AreEqual(1.0, GroundRelief.Shown(GroundRelief.EdgeTo), 1e-12);
            Assert.AreEqual(1.0, GroundRelief.Shown(1.0), 1e-12);
            Assert.AreEqual(1.0, GroundRelief.Shown(1.3), 1e-12);
            double last = -1;
            for (double share = 0; share <= 1.0001; share += 0.01)
            {
                double shown = GroundRelief.Shown(share);
                Assert.GreaterOrEqual(shown, last, "never less sand for more");
                last = shown;
            }

            // Its middle is where the Ambusher's sand begins, and it holds the band the ground's colour turns over.
            double worm = new OrbitalAnte.Creatures.LandFieldRules().sandAtLeast;
            Assert.AreEqual(worm, (GroundRelief.EdgeFrom + GroundRelief.EdgeTo) * 0.5, 1e-6, "the band's middle is where the worm's sand begins");
            Assert.LessOrEqual(GroundRelief.EdgeFrom, PlanetTerrain.SandEdgeFrom, "the colour turns inside the band");
            Assert.GreaterOrEqual(GroundRelief.EdgeTo, PlanetTerrain.SandEdgeTo);
            Assert.LessOrEqual(GroundRelief.EdgeTo - GroundRelief.EdgeFrom, 0.25, "a narrow band: one edge, not a smear");
            // Where the colour has hardly begun to turn the ground is hardly sand underfoot, and where it has turned, it is.
            Assert.Less(GroundRelief.Shown(PlanetTerrain.SandEdgeFrom), 0.25);
            Assert.Greater(GroundRelief.Shown(PlanetTerrain.SandEdgeTo), 0.75);

            // On the real worlds, in metres across the edges of their sand: how far the ground goes from stones to ripples
            // (a tenth to nine tenths drawn as sand), against how far it went before the band (the share itself a tenth
            // to nine tenths).
            double lowShown = ShareFor(0.1), highShown = ShareFor(0.9);
            var now = new List<double>();
            var before = new List<double>();
            foreach (string id in new[] { "Mars", "Titan" })
            {
                PlanetTerrain terrain = Terrain(id, 7);
                foreach (Vec3d at in EdgesOfTheSand(terrain, 6))
                {
                    double width = Across(terrain, at, lowShown, highShown), old = Across(terrain, at, 0.1, 0.9);
                    if (width > 0) now.Add(width);
                    if (old > 0) before.Add(old);
                }
            }
            Assert.GreaterOrEqual(now.Count, 8, "edges measured");
            Assert.GreaterOrEqual(before.Count, 8);
            now.Sort();
            before.Sort();
            double nowMiddle = now[now.Count / 2], beforeMiddle = before[before.Count / 2];
            TestContext.WriteLine($"across {now.Count} edges of Mars's and Titan's sand the stones give way to ripples over {nowMiddle:0.0} m (half of them), {now[0]:0.0} to {now[now.Count - 1]:0.0} m; before the band, over {beforeMiddle:0.0} m ({before[0]:0.0} to {before[before.Count - 1]:0.0} m)");
            Assert.Less(nowMiddle, beforeMiddle / 4, "the edge underfoot is where the colour's is, not spread over the share's whole climb");
        }

        [Test]
        public void TheSteepSide_EasesOutFirst_SoNoPartOfARippleFinerThanFourDotsIsDrawn()
        {
            Assert.AreEqual(GroundRelief.Skew, GroundRelief.SkewAt(0.001), 1e-9, "lopsided close by");
            Assert.AreEqual(GroundRelief.Skew, GroundRelief.SkewAt(GroundRelief.Wave / GroundRelief.SkewFullDots), 1e-9);
            Assert.AreEqual(0.0, GroundRelief.SkewAt(GroundRelief.Wave / GroundRelief.SkewGoneDots), 1e-9, "plain waves from there out");
            Assert.AreEqual(0.0, GroundRelief.SkewAt(GroundRelief.Wave / GroundRelief.GoneDots), 1e-9);
            Assert.GreaterOrEqual(GroundRelief.SkewGoneDots, GroundRelief.FullDots, "the skew is gone before the ripples begin to fade");
            Assert.GreaterOrEqual(GroundRelief.SkewGoneDots / 2, GroundRelief.GoneDots, "so its sharpness, twice as fine as the wave, is never drawn finer than a wave may be");

            // The ripple at every distance taken apart into waves one, two, three ... times finer than itself: what is drawn
            // finer than four dots of the picture (the least a ripple's wave may span), as a share of the ripple's height.
            Vec3d equator = new Vec3d(1, 0, 0);
            double worst = 0, worstAt = 0, oldWorst = 0, oldWorstAt = 0;
            double[] old = Harmonics(GroundRelief.Skew);
            for (double dots = GroundRelief.GoneDots; dots <= 40; dots += 0.05)
            {
                double footprint = GroundRelief.Wave / dots;
                double strength = GroundRelief.RippleStrength(1, footprint, 1, equator, 0.5);
                double[] parts = Harmonics(GroundRelief.SkewAt(footprint));
                if (dots / 2 < GroundRelief.GoneDots) Assert.Less(parts[2], 1e-9, "no steep side at all where it would span under four dots (" + dots.ToString("0.00") + " dots)");
                double fine = 0, oldFine = 0;
                for (int k = 2; k < parts.Length; k++)
                {
                    if (dots / k >= GroundRelief.GoneDots) continue;
                    fine += parts[k];
                    oldFine += old[k];
                }
                fine *= strength / parts[1];
                oldFine *= strength / old[1];
                if (fine > worst) { worst = fine; worstAt = dots; }
                if (oldFine > oldWorst) { oldWorst = oldFine; oldWorstAt = dots; }
            }
            TestContext.WriteLine($"finer than four dots, at most {worst:0.000} of a ripple's height (where a wave spans {worstAt:0.0} dots); with the skew drawn at every distance, as before pass 18's review, {oldWorst:0.000} (at {oldWorstAt:0.0} dots)");
            Assert.Less(worst, 0.06, "nothing finer than four dots but a trace of the steep side's third harmonic");
            Assert.Greater(oldWorst, 0.25, "the old way drew the steep side finer than four dots, a third of the ripple's height");
        }

        [Test]
        public void TheCrests_BreakAndEnd_InTheHummocksHollows_ButMostOfTheSandIsRippled()
        {
            // How strong the ripples are by the hummocks' noise alone (level sand close by on the equator), at places on a world.
            Vec3d equator = new Vec3d(1, 0, 0);
            var random = new SeededRandom(29);
            int none = 0, full = 0;
            const int count = 6000;
            for (int i = 0; i < count; i++)
            {
                Vec3d place = Near(random, 180.0);
                GroundRelief.Relief(place, place.Normalized, 1.0, 1.0, 3.0, 0.005, 1.0, out GroundRelief.Layers l);
                double strength = GroundRelief.RippleStrength(1.0, 0.005, 1.0, equator, l.Mid);
                if (strength < 0.05) none++;
                if (strength > 0.95) full++;
            }
            double noneShare = none / (double)count, fullShare = full / (double)count;

            // Along lines over the sand, how long each break is.
            var breaks = new List<double>();
            double walked = 0;
            for (int line = 0; line < 120; line++)
            {
                Vec3d start = Near(random, 180.0), way = Vec3d.Cross(start, new Vec3d(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5)).Normalized;
                bool inBreak = false;
                double from = 0;
                for (double s = 0; s < 60; s += 0.05)
                {
                    Vec3d place = start + way * s;
                    GroundRelief.Relief(place, place.Normalized, 1.0, 1.0, 3.0, 0.005, 1.0, out GroundRelief.Layers l);
                    bool here = GroundRelief.RippleStrength(1.0, 0.005, 1.0, equator, l.Mid) < 0.05;
                    if (here && !inBreak) { inBreak = true; from = s; }
                    if (!here && inBreak) { inBreak = false; if (from > 0) breaks.Add(s - from); }
                }
                walked += 60;
            }
            double mean = 0;
            foreach (double b in breaks) mean += b;
            mean /= Math.Max(1, breaks.Count);
            TestContext.WriteLine($"no ripples on {noneShare:P0} of the sand, full ripples on {fullShare:P0}; {breaks.Count} breaks over {walked:0} m of lines, {mean:0.0} m long on average");
            Assert.That(noneShare, Is.InRange(0.05, 0.25), "some stretches have no ripples: the crests end");
            Assert.Greater(fullShare, 0.45, "most of the sand is rippled in full");
            Assert.Greater(breaks.Count / walked * 100, 3.0, "a break every few tens of metres, not one in a field");
            Assert.That(mean, Is.InRange(0.5, 4.0), "a break is a hummock's hollow, a metre or two: never a speck, never a field");
        }

        [Test]
        public void TheAverageDrift_IsTheSoilsDriftAtTheMiddleOfItsNoise()
        {
            double r = 0.4, g = 0.3, b = 0.2;
            GroundRelief.AverageDrift(ref r, ref g, ref b);
            double cr = 0.4, cg = 0.3, cb = 0.2;
            var l = new GroundRelief.Layers { Broad = 0.5, Mid = 0.5, Fine = 0.5 };
            GroundRelief.Colour(l, 1.0, ref cr, ref cg, ref cb);
            Assert.AreEqual(cr, r, 1e-12);
            Assert.AreEqual(cg, g, 1e-12);
            Assert.AreEqual(cb, b, 1e-12);
        }

        [Test]
        public void TheNoise_IsTheShadersNoise()
        {
            string look = File.ReadAllText(Path.Combine(ShaderFolder(), "OA_Look.hlsl"));
            StringAssert.Contains("p = frac(p * 0.3183099 + 0.1);", look);
            StringAssert.Contains("p *= 17.0;", look);
            StringAssert.Contains("return frac(p.x * p.y * p.z * (p.x + p.y + p.z));", look);
            StringAssert.Contains("f = f * f * (3.0 - 2.0 * f);", look);
            var random = new SeededRandom(3);
            for (int i = 0; i < 2000; i++)
            {
                double n = GroundRelief.Noise(random.NextDouble() * 400 - 200, random.NextDouble() * 400 - 200, random.NextDouble() * 400 - 200);
                Assert.That(n, Is.InRange(0.0, 1.0));
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>The camera's field of view top to bottom on foot, in degrees (<c>PlayerConfig.fieldOfView</c>, <c>ShipConfig.fieldOfView</c>).</summary>
        const double DeckFieldOfView = 80.0;

        /// <summary>The share of sand at which the ground is drawn as this much sand (<see cref="GroundRelief.Shown"/> turned round).</summary>
        static double ShareFor(double shown)
        {
            double low = 0, high = 1;
            for (int i = 0; i < 60; i++)
            {
                double mid = (low + high) * 0.5;
                if (GroundRelief.Shown(mid) < shown) low = mid; else high = mid;
            }
            return (low + high) * 0.5;
        }

        /// <summary>
        /// Metres across a place at the edge of a world's sand, along the way its share climbs fastest, from where the
        /// share is <paramref name="low"/> to where it is <paramref name="high"/>; 0 where it does not reach both within 150 m.
        /// </summary>
        static double Across(PlanetTerrain terrain, Vec3d at, double low, double high)
        {
            Vec3d east = Vec3d.Cross(new Vec3d(0, 1, 0), at).Normalized, north = Vec3d.Cross(at, east).Normalized;
            double e = 1.0 / terrain.Radius;
            double ge = terrain.Sand((at + east * e).Normalized) - terrain.Sand((at - east * e).Normalized);
            double gn = terrain.Sand((at + north * e).Normalized) - terrain.Sand((at - north * e).Normalized);
            if (Math.Abs(ge) + Math.Abs(gn) < 1e-9) return 0;
            Vec3d way = (east * ge + north * gn).Normalized;
            double down = double.NaN, up = double.NaN;
            for (double x = 0; x > -150 && double.IsNaN(down); x -= 0.25)
                if (terrain.Sand((at + way * (x / terrain.Radius)).Normalized) <= low) down = x;
            for (double x = 0; x < 150 && double.IsNaN(up); x += 0.25)
                if (terrain.Sand((at + way * (x / terrain.Radius)).Normalized) >= high) up = x;
            return double.IsNaN(down) || double.IsNaN(up) ? 0 : up - down;
        }

        /// <summary>The heights of a ripple's waves one, two, three ... times finer than itself (index = how many times), for a skew.</summary>
        static double[] Harmonics(double skew)
        {
            const int n = 512;
            var parts = new double[8];
            for (int k = 1; k < parts.Length; k++)
            {
                double re = 0, im = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = i * 2 * Math.PI / n;
                    double w = Math.Sin(t + skew * Math.Sin(t));
                    re += w * Math.Cos(k * t);
                    im += w * Math.Sin(k * t);
                }
                parts[k] = 2 * Math.Sqrt(re * re + im * im) / n;
            }
            return parts;
        }

        /// <summary>The shader's text has this line, its numbers (each # in it) equal to these.</summary>
        static void HasNumbers(string text, string template, params double[] want)
        {
            string pattern = Regex.Escape(template).Replace(@"\#", @"([0-9]*\.?[0-9]+)");
            Match m = Regex.Match(text, pattern);
            Assert.IsTrue(m.Success, "OA_Ground has " + template);
            Assert.AreEqual(want.Length, m.Groups.Count - 1, template);
            for (int i = 0; i < want.Length; i++)
                Assert.AreEqual(want[i], double.Parse(m.Groups[i + 1].Value, CultureInfo.InvariantCulture), 1e-9, template + ", number " + (i + 1));
        }

        static Vec3d FromLatitude(double latitude) => FromLatLon(latitude, 20);

        static Vec3d FromLatLon(double latitude, double longitude)
        {
            double a = latitude * Math.PI / 180, o = longitude * Math.PI / 180;
            return new Vec3d(Math.Cos(a) * Math.Cos(o), Math.Sin(a), Math.Cos(a) * Math.Sin(o));
        }

        static Vec3d Near(SeededRandom random, double radius)
        {
            Vec3d d;
            do d = new Vec3d(random.NextDouble() * 2 - 1, random.NextDouble() * 1.2 - 0.6, random.NextDouble() * 2 - 1);
            while (d.SqrMagnitude > 1 || d.SqrMagnitude < 0.05);
            return d.Normalized * radius;
        }

        static int FinestLevel(double radius)
        {
            int level = 0;
            while (TerrainMesher.CellSize(radius, level) > 1.8 && level < 20) level++;
            return level;
        }

        /// <summary>Places on a world where its sand ends (sand on one side within a few metres, none on the other).</summary>
        static List<Vec3d> EdgesOfTheSand(PlanetTerrain terrain, int count)
        {
            var found = new List<Vec3d>();
            var random = new SeededRandom(5);
            for (int tries = 0; tries < 200000 && found.Count < count; tries++)
            {
                Vec3d d = new Vec3d(random.NextDouble() * 2 - 1, random.NextDouble() * 1.4 - 0.7, random.NextDouble() * 2 - 1);
                if (d.SqrMagnitude > 1 || d.SqrMagnitude < 0.05) continue;
                d = d.Normalized;
                double here = terrain.Sand(d);
                if (here < 0.2 || here > 0.8) continue;
                if (terrain.HasSea && terrain.Height(d) < terrain.SeaLevel + 1) continue;
                found.Add(d);
            }
            if (found.Count < count) Assert.Inconclusive(terrain.BodyId + ": fewer sand edges than asked for");
            return found;
        }

        static readonly object Lock = new object();
        static readonly Dictionary<string, PlanetTerrain> Built = new Dictionary<string, PlanetTerrain>();

        static PlanetTerrain Terrain(string id, int seed)
        {
            string key = id + "/" + seed;
            lock (Lock)
            {
                if (Built.TryGetValue(key, out PlanetTerrain built)) return built;
                PlanetProfile profile = PlanetProfiles.Defaults().Find(p => p.bodyId == id);
                Assert.IsNotNull(profile, id);
                double radius = 0;
                foreach (BodySpec body in SolarSystemDefaults.Bodies()) if (body.id == id) radius = body.radius;
                var terrain = new PlanetTerrain(profile, id, radius, seed);
                Built[key] = terrain;
                return terrain;
            }
        }

        static string ShaderFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int up = 0; up < 12 && !string.IsNullOrEmpty(dir); up++)
            {
                foreach (string head in new[] { Path.Combine("unity", "Assets", "OrbitalAnte"), Path.Combine("Assets", "OrbitalAnte") })
                {
                    string candidate = Path.Combine(dir, head, "Resources", "Shaders");
                    if (Directory.Exists(candidate)) return candidate;
                }
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Resources", "Shaders");
        }

        static string ShaderText() => File.ReadAllText(Path.Combine(ShaderFolder(), "OA_Terrain.shader"));

        /// <summary>OA_Ground's own text, from its signature to the end of its body.</summary>
        static string GroundFunction(string shader)
        {
            int start = shader.IndexOf("half3 OA_Ground(", StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, "the shader has OA_Ground");
            int end = shader.IndexOf("struct Attributes", start, StringComparison.Ordinal);
            Assert.Greater(end, start);
            return shader.Substring(start, end - start);
        }

        static string RuntimeText(string folder, string file)
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int up = 0; up < 12 && !string.IsNullOrEmpty(dir); up++)
            {
                foreach (string head in new[] { Path.Combine("unity", "Assets", "OrbitalAnte"), Path.Combine("Assets", "OrbitalAnte") })
                {
                    string candidate = Path.Combine(dir, head, "Scripts", "Runtime", folder, file);
                    if (File.Exists(candidate)) return File.ReadAllText(candidate);
                }
                dir = Path.GetDirectoryName(dir);
            }
            return File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Scripts", "Runtime", folder, file));
        }
    }
}
