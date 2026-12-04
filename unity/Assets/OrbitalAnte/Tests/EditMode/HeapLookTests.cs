using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Look;
using OrbitalAnte.Planets;
using OrbitalAnte.Space;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Ambusher's heap in the colour of the ground it is made of (Ralph loop pass 18, <see cref="HeapLook"/>): the
    /// paint the tint divides by is measured here from the model's own files, the tint is checked at sand on the worlds the
    /// worm lives on, and the wiring that hands it to the heap's one renderer is read from the game's code.
    /// </summary>
    public class HeapLookTests
    {
        // ------------------------------------------------------------------ the paint, from the model's own files

        [Test]
        public void TheHeapsPaint_IsMeasuredFromTheModelsOwnFiles()
        {
            Paint paint = MeasuredPaint();
            TestContext.WriteLine($"the heap's open faces on its pictures: {paint.PicturesR:0.0000} {paint.PicturesG:0.0000} {paint.PicturesB:0.0000} (linear, {paint.OpenShare:P0} of the heap outside its pit is open)");
            TestContext.WriteLine($"the heap's open faces by its corners: {paint.CornersR:0.0000} {paint.CornersG:0.0000} {paint.CornersB:0.0000} (linear)");
            Assert.Greater(paint.OpenShare, 0.3, "most of the heap is open ground, not folds");
            Near(paint.PicturesR, HeapLook.PicturesR, "PicturesR");
            Near(paint.PicturesG, HeapLook.PicturesG, "PicturesG");
            Near(paint.PicturesB, HeapLook.PicturesB, "PicturesB");
            Near(paint.CornersR, HeapLook.CornersR, "CornersR");
            Near(paint.CornersG, HeapLook.CornersG, "CornersG");
            Near(paint.CornersB, HeapLook.CornersB, "CornersB");
            TestContext.WriteLine($"their brightest (99th per cent): pictures {paint.PicturesTop[0]:0.0000} {paint.PicturesTop[1]:0.0000} {paint.PicturesTop[2]:0.0000}, corners {paint.CornersTop[0]:0.0000} {paint.CornersTop[1]:0.0000} {paint.CornersTop[2]:0.0000}; the very brightest speck is {paint.PicturesMost:0.00} times that on the pictures, {paint.CornersMost:0.00} times by the corners");
            Near(paint.PicturesTop[0], HeapLook.PicturesTopR, "PicturesTopR");
            Near(paint.PicturesTop[1], HeapLook.PicturesTopG, "PicturesTopG");
            Near(paint.PicturesTop[2], HeapLook.PicturesTopB, "PicturesTopB");
            Near(paint.CornersTop[0], HeapLook.CornersTopR, "CornersTopR");
            Near(paint.CornersTop[1], HeapLook.CornersTopG, "CornersTopG");
            Near(paint.CornersTop[2], HeapLook.CornersTopB, "CornersTopB");
        }

        [Test]
        public void OnTheSandOfEveryWorldTheWormLivesOn_TheHeapIsTheGroundsHue_AShadeDarker_AndNeverPastWhite()
        {
            Paint paint = MeasuredPaint();
            int worldsItDiffered = 0;
            var heldOn = new Dictionary<string, double>();
            foreach (string id in new[] { "Mars", "Titan", "Saturn", "Earth" })
            {
                PlanetTerrain terrain = Terrain(id, 11);
                List<Vec3d> places = SandPlaces(terrain, 24);
                double before = 0, beforeHue = 0, after = 0, ground = 0;
                int held = 0;
                foreach (Vec3d place in places)
                {
                    GroundColour(terrain, place, out double r, out double g, out double b);
                    double gr = r, gg = g, gb = b;
                    GroundRelief.AverageDrift(ref gr, ref gg, ref gb);
                    foreach (HeapPaint kind in new[] { HeapPaint.Pictures, HeapPaint.Corners })
                    {
                        HeapLook.Tint(r, g, b, kind, out float tr, out float tg, out float tb);
                        bool pictures = kind == HeapPaint.Pictures;
                        // The heap's open faces as drawn: its paint times the tint.
                        double hr = (pictures ? HeapLook.PicturesR : HeapLook.CornersR) * tr;
                        double hg = (pictures ? HeapLook.PicturesG : HeapLook.CornersG) * tg;
                        double hb = (pictures ? HeapLook.PicturesB : HeapLook.CornersB) * tb;
                        // The ground's own hue, exactly.
                        Assert.AreEqual(gr / gg, hr / hg, gr / gg * 1e-5, id + ": red over green as the ground's");
                        Assert.AreEqual(gb / gg, hb / hg, gb / gg * 1e-5, id + ": blue over green as the ground's");
                        // Its brightest open faces, tinted the same way, no brighter than the most it may be.
                        double most = Math.Max((pictures ? HeapLook.PicturesTopR : HeapLook.CornersTopR) * tr,
                            Math.Max((pictures ? HeapLook.PicturesTopG : HeapLook.CornersTopG) * tg, (pictures ? HeapLook.PicturesTopB : HeapLook.CornersTopB) * tb));
                        Assert.LessOrEqual(most, HeapLook.MostLight + 1e-6, id + ": its brightest open faces stay under white (" + kind + ")");
                        // A shade darker than the ground, or darker still where that would take its brightest past the most.
                        double shade = hg / gg;
                        if (most < HeapLook.MostLight - 1e-6) Assert.AreEqual(HeapLook.Fresh, shade, 1e-5, id + ": a fresh heap is that much darker");
                        else Assert.Less(shade, HeapLook.Fresh, id + ": held down on pale sand");
                        if (pictures)
                        {
                            after += shade;
                            if (most >= HeapLook.MostLight - 1e-6) held++;
                        }
                    }
                    // Before: the heap as the model painted it, against the ground (by brightness, and by hue: red over blue).
                    double gl = Luma(gr, gg, gb), hl = Luma(HeapLook.PicturesR, HeapLook.PicturesG, HeapLook.PicturesB);
                    ground += gl;
                    before += Math.Abs(Math.Log(hl / gl));
                    beforeHue += Math.Abs(Math.Log((HeapLook.PicturesR / HeapLook.PicturesB) / (gr / Math.Max(gb, 1e-4))));
                }
                before /= places.Count;
                beforeHue /= places.Count;
                after /= places.Count;
                ground /= places.Count;
                heldOn[id] = held / (double)places.Count;
                TestContext.WriteLine($"{id}: {places.Count} places of sand, the ground {ground:0.000} bright (linear); the untinted heap was {Math.Exp(before):0.00} times off its brightness and {Math.Exp(beforeHue):0.00} times off its red over blue; tinted it is the ground's hue at {after:0.00} of its brightness, held down at {held} places");
                if (before > Math.Log(1.25) || beforeHue > Math.Log(1.25)) worldsItDiffered++;
            }
            Assert.GreaterOrEqual(worldsItDiffered, 3, "the heap the model paints is not the colour of most worlds' sand: the tint is needed");
            Assert.AreEqual(0.0, heldOn["Titan"], "on dark sand it is simply a shade darker than the ground");
        }

        // ------------------------------------------------------------------ the tint's rules

        [Test]
        public void TheTint_IsWhiteForAShaderOfSomeoneElses_AndForAColourThatIsNotOne_AndHeldUnderWhiteForAnyGround()
        {
            HeapLook.Tint(0.3, 0.2, 0.1, HeapPaint.None, out float r, out float g, out float b);
            Assert.AreEqual(1f, r); Assert.AreEqual(1f, g); Assert.AreEqual(1f, b);
            HeapLook.Tint(double.NaN, 0.2, 0.1, HeapPaint.Pictures, out r, out g, out b);
            Assert.AreEqual(1f, r); Assert.AreEqual(1f, g); Assert.AreEqual(1f, b);
            HeapLook.Tint(double.PositiveInfinity, 0.2, 0.1, HeapPaint.Corners, out r, out g, out b);
            Assert.AreEqual(1f, r); Assert.AreEqual(1f, g); Assert.AreEqual(1f, b);
            HeapLook.Tint(-1, 0, 0, HeapPaint.Corners, out r, out g, out b);
            Assert.AreEqual(0f, r); Assert.AreEqual(0f, g); Assert.AreEqual(0f, b);
            // Snow, paint, anything: never past the most, hue kept.
            var random = new SeededRandom(4);
            for (int i = 0; i < 2000; i++)
            {
                double gr = random.NextDouble() * 1.2, gg = random.NextDouble() * 1.2, gb = random.NextDouble() * 1.2;
                foreach (HeapPaint kind in new[] { HeapPaint.Pictures, HeapPaint.Corners })
                {
                    HeapLook.Tint(gr, gg, gb, kind, out r, out g, out b);
                    bool pictures = kind == HeapPaint.Pictures;
                    Assert.LessOrEqual(r * (pictures ? HeapLook.PicturesTopR : HeapLook.CornersTopR), HeapLook.MostLight + 1e-6);
                    Assert.LessOrEqual(g * (pictures ? HeapLook.PicturesTopG : HeapLook.CornersTopG), HeapLook.MostLight + 1e-6);
                    Assert.LessOrEqual(b * (pictures ? HeapLook.PicturesTopB : HeapLook.CornersTopB), HeapLook.MostLight + 1e-6);
                }
            }
            Assert.That(HeapLook.Fresh, Is.InRange(0.6, 0.9), "a shade darker, never a different stuff");
            // Pass 18's design review: never paler than the palest coloured ground the realism rule allows (0.86 as the
            // tiles store it, TerrainRealismTests.GroundColours_AreNeverGarish_...), made linear as the tiles' colours are.
            Assert.LessOrEqual(HeapLook.MostLight, TilesLinear(0.86) + 1e-3, "no paler than the palest sand");
            Assert.Greater(HeapLook.MostLight, 0.5);
        }

        [Test]
        public void TheGround_IsLookedAtAgain_AsTheHeapMoves_AndNowAndThenWhileItLiesStill_NeverMoreThanFourTimesASecond()
        {
            Assert.IsTrue(HeapLook.LookAgain(false, 0, 0), "never looked at: look");
            // Pass 18's Unity review: a heap first tinted from the coarse tile a worm wakes on kept that colour while it
            // lay still, after the tile under it was built finer.
            Assert.IsFalse(HeapLook.LookAgain(true, 0.0, HeapLook.RestLookAfter * 0.9), "lying still: not before its rest's look");
            Assert.IsTrue(HeapLook.LookAgain(true, 0.0, HeapLook.RestLookAfter), "lying still: looked at again now and then");
            Assert.GreaterOrEqual(HeapLook.RestLookAfter, 1.0, "a heap lying still costs at most one look a second");
            Assert.IsFalse(HeapLook.LookAgain(true, HeapLook.LookAgainAfter * 0.9, HeapLook.RestLookAfter * 0.9));
            Assert.IsFalse(HeapLook.LookAgain(true, 5.0, 0.1), "moving fast: at most four times a second");
            Assert.IsTrue(HeapLook.LookAgain(true, HeapLook.LookAgainAfter, 1.0 / HeapLook.LooksASecond));
            // At a worm's quickest under the ground the colour is never more than its look's distance behind.
            Assert.LessOrEqual(HeapLook.LookAgainAfter, 1.0);
        }

        // ------------------------------------------------------------------ the wiring

        [Test]
        public void TheHeap_IsTinted_ThroughItsOneRenderer_ByTheGroundsOwnColourUnderIt()
        {
            string worm = RuntimeText("Creatures", "Ambusher.cs");
            StringAssert.Contains("_rimDrawn = _rim.GetComponent<MeshRenderer>();", worm);
            StringAssert.Contains("_heapPaint = PaintOf(_material);", worm);
            StringAssert.Contains("TintHeap();", worm, "the heap is tinted as it is shown and moved");
            StringAssert.Contains("_rimTint.SetVector(BaseColorId, new Vector4(r, g, b, 1f));", worm, "a linear tint: SetColor would convert it again");
            StringAssert.DoesNotContain("_rimTint.SetColor(", worm);
            StringAssert.Contains("_rimDrawn.SetPropertyBlock(_rimTint);", worm);
            StringAssert.Contains("HeapLook.LookAgain(_rimTinted,", worm);
            StringAssert.Contains("land.GroundColour(", worm);
            StringAssert.Contains("PlanetMaterials.TexturedKeyword", worm, "pictures or corners, by the material it is drawn with");
            // Pass 18's Unity review: the paint's numbers are linear light; in gamma colour the tint would turn it near white.
            StringAssert.Contains("QualitySettings.activeColorSpace != ColorSpace.Linear) return HeapPaint.None;", worm);
            // And the look is inside a profiler marker of its own, to be read on the Deck.
            StringAssert.Contains("new ProfilerMarker(\"OA.Sand.Tint\")", worm);
            StringAssert.Contains("using (TintMarker.Auto())", worm);
            // Only out on a world: the practice range has no ground of a world to take the colour of.
            StringAssert.Contains("is LandFooting land", worm);
            // Pass 18's design review: behind a dial, to compare on the Deck, and the playtest log says which paint it was.
            StringAssert.Contains("public bool heapTakesGround = true;", RuntimeText("Creatures", "AmbusherBrain.cs"));
            StringAssert.Contains("if (_rules != null && !_rules.heapTakesGround)", worm);
            StringAssert.Contains("_rimDrawn.SetPropertyBlock(null);", worm, "turned off while a heap is tinted, its tint is taken off");
            StringAssert.Contains("counts.HeapOwnPaint = (_rules != null && !_rules.heapTakesGround)", worm);
            StringAssert.Contains(", its heap in its own paint)", RuntimeText("Playtest", "PlaytestReport.cs"));

            string footing = RuntimeText("Creatures", "CreatureGround.cs");
            StringAssert.Contains("public bool GroundColour(", footing);
            StringAssert.Contains("_surface.GroundColour(", footing);

            string surface = RuntimeText("Planets", "PlanetSurface.cs");
            StringAssert.Contains("public bool GroundColour(Vec3d direction, out float r, out float g, out float b)", surface);
            StringAssert.Contains("terrain.ColorAt(dir, terrain.Sample(dir, minWavelength), 0.0, out r, out g, out b);", surface);
            StringAssert.Contains("if (_linear) { r = SkyGlobals.ToLinear(r); g = SkyGlobals.ToLinear(g); b = SkyGlobals.ToLinear(b); }", surface,
                "the same conversion the tiles' colours are given");
            // And the conversion this test makes is that one.
            StringAssert.Contains("return x * (x * (x * 0.305306011f + 0.682171111f) + 0.012522878f);", RuntimeText("Planets", "SkyGlobals.cs"));
            // The model's shader multiplies both paints by the tint.
            string model = File.ReadAllText(Path.Combine(AssetsFolder(), "Resources", "Shaders", "OA_Model.shader"));
            StringAssert.Contains("SAMPLE_TEXTURE2D(_ColorMap, sampler_ColorMap, input.uv).rgb * _BaseColor.rgb", model);
            StringAssert.Contains("half3 albedo = input.color.rgb * _BaseColor.rgb;", model);
            StringAssert.Contains("lerp(1.0, hollow, 0.6)", model, "the pictures' hollows darken the light by this, which the paint is measured with");
        }

        // ------------------------------------------------------------------ measuring

        sealed class Paint
        {
            public double PicturesR, PicturesG, PicturesB, CornersR, CornersG, CornersB, OpenShare, PicturesMost, CornersMost;
            public double[] PicturesTop = new double[3], CornersTop = new double[3];
        }

        static Paint _paint;

        /// <summary>
        /// The heap's open faces (outside its pit, where the pictures' hollow mask says open), area weighted at 36 places
        /// a triangle: by its pictures (sRGB decoded exactly as the GPU does, sampled between texels, with the light the
        /// mask's hollows take away) and by its corners (each corner made linear as <c>ModelLibrary</c> does, then blended
        /// across the triangle as the GPU does). The top is each channel's 99th per cent by area.
        /// </summary>
        static Paint MeasuredPaint()
        {
            if (_paint != null) return _paint;
            string models = Path.Combine(AssetsFolder(), "Resources", "Models");
            ModelFile model = ModelFile.Parse(File.ReadAllBytes(Path.Combine(models, "Ambusher.bytes")), out string problem);
            Assert.IsNotNull(model, problem);
            ModelPart rim = null;
            foreach (ModelPart part in model.Parts) if (part.Name == AmbusherLayout.RimPiece) rim = part;
            Assert.IsNotNull(rim, "the model has its heap");
            Assert.IsNotNull(rim.TexCoords, "the heap is on the pictures");
            Picture colour = Picture.Read(Path.Combine(models, "Textures", "Ambusher_Color.png"));
            Picture mask = Picture.Read(Path.Combine(models, "Textures", "Ambusher_Mask.png"));

            const int n = 6;
            double pit = AmbusherLayout.HoleRadius * HeapLook.PitShare;
            double outside = 0, open = 0;
            double pr = 0, pg = 0, pb = 0, cr = 0, cg = 0, cb = 0;
            var pictureSamples = new List<double[]>();
            var cornerSamples = new List<double[]>();
            var texel = new double[3];
            var corners = new double[3, 3];
            for (int t = 0; t < rim.TriangleCount; t++)
            {
                int i0 = rim.Triangles[t * 3], i1 = rim.Triangles[t * 3 + 1], i2 = rim.Triangles[t * 3 + 2];
                Vec3d p0 = Corner(rim.Positions, i0), p1 = Corner(rim.Positions, i1), p2 = Corner(rim.Positions, i2);
                double area = Vec3d.Cross(p1 - p0, p2 - p0).Magnitude * 0.5;
                if (area <= 0) continue;
                for (int k = 0; k < 3; k++)
                {
                    int i = k == 0 ? i0 : k == 1 ? i1 : i2;
                    for (int c = 0; c < 3; c++) corners[k, c] = Exact(rim.Colors[i * 3 + c]);
                }
                double share = area / (n * n);
                for (int j = 0; j < n; j++)
                {
                    for (int i = 0; i + j < n; i++)
                    {
                        for (int half = 0; half < 2; half++)
                        {
                            if (half == 1 && i + j > n - 2) continue;
                            double a = (i + (half == 0 ? 1.0 / 3 : 2.0 / 3)) / n, b = (j + (half == 0 ? 1.0 / 3 : 2.0 / 3)) / n;
                            double w0 = 1 - a - b;
                            Vec3d place = p0 * w0 + p1 * a + p2 * b;
                            if (Math.Sqrt(place.X * place.X + place.Z * place.Z) < pit) continue;
                            outside += share;
                            double u = rim.TexCoords[i0 * 2] * w0 + rim.TexCoords[i1 * 2] * a + rim.TexCoords[i2 * 2] * b;
                            double v = rim.TexCoords[i0 * 2 + 1] * w0 + rim.TexCoords[i1 * 2 + 1] * a + rim.TexCoords[i2 * 2 + 1] * b;
                            mask.Sample(u, v, false, texel);
                            double hollow = texel[0];
                            if (hollow < HeapLook.OpenFrom) continue;
                            open += share;
                            double light = 1.0 + (hollow - 1.0) * 0.6;
                            colour.Sample(u, v, true, texel);
                            pr += texel[0] * light * share; pg += texel[1] * light * share; pb += texel[2] * light * share;
                            pictureSamples.Add(new[] { texel[0] * light, texel[1] * light, texel[2] * light, share });
                            double r = corners[0, 0] * w0 + corners[1, 0] * a + corners[2, 0] * b;
                            double g = corners[0, 1] * w0 + corners[1, 1] * a + corners[2, 1] * b;
                            double bl = corners[0, 2] * w0 + corners[1, 2] * a + corners[2, 2] * b;
                            cr += r * share; cg += g * share; cb += bl * share;
                            cornerSamples.Add(new[] { r, g, bl, share });
                        }
                    }
                }
            }
            Assert.Greater(open, 0, "some of the heap is open");
            var paint = new Paint
            {
                PicturesR = pr / open, PicturesG = pg / open, PicturesB = pb / open,
                CornersR = cr / open, CornersG = cg / open, CornersB = cb / open,
                OpenShare = open / outside,
            };
            for (int c = 0; c < 3; c++)
            {
                paint.PicturesTop[c] = Top(pictureSamples, c, open);
                paint.CornersTop[c] = Top(cornerSamples, c, open);
                foreach (double[] sample in pictureSamples) paint.PicturesMost = Math.Max(paint.PicturesMost, sample[c] / paint.PicturesTop[c]);
                foreach (double[] sample in cornerSamples) paint.CornersMost = Math.Max(paint.CornersMost, sample[c] / paint.CornersTop[c]);
            }
            return _paint = paint;
        }

        static double Top(List<double[]> samples, int channel, double total)
        {
            samples.Sort((x, y) => x[channel].CompareTo(y[channel]));
            double below = 0;
            foreach (double[] s in samples)
            {
                below += s[3];
                if (below >= total * 0.99) return s[channel];
            }
            return samples[samples.Count - 1][channel];
        }

        static Vec3d Corner(float[] positions, int i) => new Vec3d(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);

        /// <summary>sRGB to linear, exactly (the GPU's decode of an sRGB picture, and <c>LightBake.ToLinear</c>).</summary>
        static double Exact(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

        /// <summary>The tiles' conversion (<c>SkyGlobals.ToLinear</c>), which the wiring test holds to the game's.</summary>
        static double TilesLinear(double x) => x * (x * (x * 0.305306011 + 0.682171111) + 0.012522878);

        static double Luma(double r, double g, double b) => 0.2126 * r + 0.7152 * g + 0.0722 * b;

        static void Near(double measured, double constant, string name)
        {
            Assert.AreEqual(measured, constant, measured * 0.02, "HeapLook." + name + " is the paint measured from the model's files (" + measured.ToString("0.0000") + ")");
        }

        /// <summary>The ground's colour at a place as the tile near the player carries it, as <c>PlanetSurface.GroundColour</c> works it out.</summary>
        static void GroundColour(PlanetTerrain terrain, Vec3d place, out double r, out double g, out double b)
        {
            int level = 0;
            while (TerrainMesher.CellSize(terrain.Radius, level) > 1.8 && level < 20) level++;
            double minWavelength = TerrainMesher.CellSize(terrain.Radius, level) * 1.6;
            terrain.ColorAt(place, terrain.Sample(place, minWavelength), 0.0, out float fr, out float fg, out float fb);
            r = TilesLinear(fr); g = TilesLinear(fg); b = TilesLinear(fb);
        }

        /// <summary>Places where the worm could dig in: sand of at least the burrows' share, above any sea.</summary>
        static List<Vec3d> SandPlaces(PlanetTerrain terrain, int count)
        {
            var found = new List<Vec3d>();
            var random = new SeededRandom(29);
            for (int tries = 0; tries < 400000 && found.Count < count; tries++)
            {
                var d = new Vec3d(random.NextDouble() * 2 - 1, random.NextDouble() * 1.4 - 0.7, random.NextDouble() * 2 - 1);
                if (d.SqrMagnitude > 1 || d.SqrMagnitude < 0.05) continue;
                d = d.Normalized;
                if (terrain.Sand(d) < 0.5) continue;
                if (terrain.HasSea && terrain.Height(d) < terrain.SeaLevel + 1) continue;
                found.Add(d);
            }
            Assert.GreaterOrEqual(found.Count, count / 2, terrain.BodyId + ": places of sand");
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

        static string AssetsFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int up = 0; up < 12 && !string.IsNullOrEmpty(dir); up++)
            {
                foreach (string candidate in new[] { Path.Combine(dir, "unity", "Assets", "OrbitalAnte"), Path.Combine(dir, "Assets", "OrbitalAnte") })
                    if (Directory.Exists(Path.Combine(candidate, "Resources", "Models"))) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte");
        }

        static string RuntimeText(string folder, string file) => File.ReadAllText(Path.Combine(AssetsFolder(), "Scripts", "Runtime", folder, file));

        /// <summary>
        /// An 8-bit RGB or RGBA picture read from a PNG with no interlacing, as the game's pictures are written (enough to
        /// measure them; not a general reader). Rows are kept top to bottom, as the file holds them.
        /// </summary>
        sealed class Picture
        {
            public int Width, Height, Channels;
            public byte[] Pixels;

            public static Picture Read(string path)
            {
                byte[] file = File.ReadAllBytes(path);
                Assert.AreEqual(0x89, file[0], path + " is a PNG");
                int at = 8, depth = 0, kind = 0, interlace = 0;
                var picture = new Picture();
                var data = new MemoryStream();
                while (at + 8 <= file.Length)
                {
                    int length = BigEndian(file, at);
                    string type = Encoding.ASCII.GetString(file, at + 4, 4);
                    int body = at + 8;
                    if (type == "IHDR")
                    {
                        picture.Width = BigEndian(file, body);
                        picture.Height = BigEndian(file, body + 4);
                        depth = file[body + 8];
                        kind = file[body + 9];
                        interlace = file[body + 12];
                    }
                    else if (type == "IDAT") data.Write(file, body, length);
                    else if (type == "IEND") break;
                    at = body + length + 4;
                }
                Assert.AreEqual(8, depth, path + ": 8 bits a channel");
                Assert.AreEqual(0, interlace, path + ": not interlaced");
                Assert.IsTrue(kind == 2 || kind == 6, path + ": RGB or RGBA");
                int channels = kind == 2 ? 3 : 4;
                picture.Channels = channels;
                int stride = picture.Width * channels;
                var raw = new byte[(stride + 1) * picture.Height];
                // Past the two bytes of the zlib header the rest is a plain deflate stream (its check sum is not read).
                data.Position = 2;
                using (var inflate = new DeflateStream(data, CompressionMode.Decompress))
                {
                    int read = 0;
                    while (read < raw.Length)
                    {
                        int got = inflate.Read(raw, read, raw.Length - read);
                        if (got <= 0) break;
                        read += got;
                    }
                    Assert.AreEqual(raw.Length, read, path + ": every row");
                }
                var pixels = new byte[stride * picture.Height];
                for (int y = 0; y < picture.Height; y++)
                {
                    int filter = raw[y * (stride + 1)];
                    int from = y * (stride + 1) + 1, to = y * stride, above = to - stride;
                    for (int x = 0; x < stride; x++)
                    {
                        int left = x >= channels ? pixels[to + x - channels] : 0;
                        int up = y > 0 ? pixels[above + x] : 0;
                        int corner = x >= channels && y > 0 ? pixels[above + x - channels] : 0;
                        int value = raw[from + x];
                        switch (filter)
                        {
                            case 0: break;
                            case 1: value += left; break;
                            case 2: value += up; break;
                            case 3: value += (left + up) >> 1; break;
                            case 4: value += Paeth(left, up, corner); break;
                            default: Assert.Fail(path + ": row filter " + filter); break;
                        }
                        pixels[to + x] = (byte)value;
                    }
                }
                picture.Pixels = pixels;
                return picture;
            }

            static int BigEndian(byte[] b, int at) => (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];

            static int Paeth(int a, int b, int c)
            {
                int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
            }

            /// <summary>
            /// The picture at (u, v), v up from the bottom, between the four nearest texels as a GPU samples it (wrapping
            /// round), each texel decoded from sRGB first when <paramref name="srgb"/> is set, as the GPU decodes an sRGB
            /// picture before filtering.
            /// </summary>
            public void Sample(double u, double v, bool srgb, double[] into)
            {
                double x = u * Width - 0.5, y = (1.0 - v) * Height - 0.5;
                int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
                double fx = x - x0, fy = y - y0;
                for (int c = 0; c < 3; c++)
                {
                    double t00 = Texel(x0, y0, c, srgb), t10 = Texel(x0 + 1, y0, c, srgb);
                    double t01 = Texel(x0, y0 + 1, c, srgb), t11 = Texel(x0 + 1, y0 + 1, c, srgb);
                    into[c] = (t00 * (1 - fx) + t10 * fx) * (1 - fy) + (t01 * (1 - fx) + t11 * fx) * fy;
                }
            }

            double Texel(int x, int y, int c, bool srgb)
            {
                x = ((x % Width) + Width) % Width;
                y = ((y % Height) + Height) % Height;
                double value = Pixels[(y * Width + x) * Channels + c] / 255.0;
                return srgb ? Exact(value) : value;
            }
        }
    }
}
