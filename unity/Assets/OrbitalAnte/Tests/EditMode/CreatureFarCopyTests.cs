using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Look;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// A creature's far copy (<c>XFar.bytes</c>, written by <c>tools/blender/build_creatures.py</c>) is the same animal in
    /// fewer triangles, never a cruder shape: every surface of it lies on the full model's and every surface of the full
    /// model on it. Ralph loop pass 18 found the worm's far copy had kept every foot, finger, bristle and tooth whole (small
    /// shapes are kept whole) and taken the whole cut out of the body: each length of it was a 16-triangle tube and its
    /// skull a box, a few centimetres off the full model all round. Its far copy is now cut evenly and comes to about 4,800
    /// triangles as the game draws it.
    /// </summary>
    public class CreatureFarCopyTests
    {
        [Test]
        public void TheWormsFarCopy_AsDrawn_IsUnderTheBudget_AndCutFromEveryShapeAlike()
        {
            ModelFile full = Load(AmbusherLayout.Model), far = Load(AmbusherLayout.Model + "Far");
            int drawnFull = Drawn(full), drawnFar = Drawn(far);
            TestContext.WriteLine($"the worm as drawn: {drawnFull} triangles in full, {drawnFar} in its far copy");
            Assert.LessOrEqual(drawnFar, 4800, "docs/performance_budget.md: a far copy of a creature on the worlds, as drawn");
            Assert.Less(drawnFar, drawnFull * 0.35, "a far copy saves most of the triangles");
            foreach (ModelPart piece in full.Parts)
                Assert.IsNotNull(far.Part(piece.Name), "the far copy has every piece: " + piece.Name);
        }

        // No more than a tenth of the piece's half-width either way. The worm's old far copy (a box for a skull, a tube of
        // sixteen triangles for each length) was off by 0.15 to 0.24 of it (head 47 mm, lengths 25 to 29 mm) and fails here;
        // the new one is off by at most 0.08 (the head's teeth, 16 mm), its lengths by 0.04.
        [TestCase(AmbusherLayout.Model, "Head", 0.1 * AmbusherLayout.HeadHalfWidth)]
        [TestCase(AmbusherLayout.Model, "Seg", 0.1 * AmbusherLayout.SegHalfWidth)]
        [TestCase(AmbusherLayout.Model, "Seg0", 0.1 * AmbusherLayout.SegHalfWidth)]
        [TestCase(AmbusherLayout.Model, "Seg2", 0.1 * AmbusherLayout.SegHalfWidth)]
        [TestCase(AmbusherLayout.Model, "Jaw", 0.1 * AmbusherLayout.SegHalfWidth)]
        public void AFarCopysSurface_LiesOnTheFullModels_AndTheFullModelsOnIt(string model, string piece, double most)
        {
            ModelPart full = Load(model).Part(piece), far = Load(model + "Far").Part(piece);
            Assert.IsNotNull(full, piece);
            Assert.IsNotNull(far, piece);
            double outward = Off(far, full), inward = Off(full, far);
            TestContext.WriteLine($"{model} {piece}: {far.TriangleCount} of {full.TriangleCount} triangles; the far copy's surface is {outward * 1000:0.0} mm off the full model's (95th per cent), the full model's {inward * 1000:0.0} mm off it");
            Assert.LessOrEqual(outward, most, "every part of the far copy lies near the full model's surface (no box corners)");
            Assert.LessOrEqual(inward, most, "and every part of the full model lies near the far copy's (nothing cut off or flattened)");
        }

        /// <summary>Triangles of the worm as the game draws it: the head, three lengths of their own and twelve of the shared one, two jaws, five feelers, the heap.</summary>
        static int Drawn(ModelFile m)
        {
            int count = m.Part(AmbusherLayout.HeadPiece).TriangleCount + m.Part(AmbusherLayout.RimPiece).TriangleCount;
            for (int seg = 0; seg < AmbusherLayout.Segs; seg++) count += m.Part(AmbusherLayout.PieceOf(seg)).TriangleCount;
            count += AmbusherLayout.Jaws * m.Part(AmbusherLayout.JawPiece).TriangleCount;
            count += AmbusherLayout.Feelers * m.Part(AmbusherLayout.FeelerPiece).TriangleCount;
            return count;
        }

        /// <summary>
        /// How far one shape's surface lies from another's: the 95th per cent by area of the distance from points spread over
        /// the first (six a triangle, area weighted) to the nearest triangle of the second.
        /// </summary>
        static double Off(ModelPart from, ModelPart to)
        {
            var distances = new List<double[]>();
            double total = 0;
            for (int t = 0; t < from.TriangleCount; t++)
            {
                Vec3d a = Corner(from, from.Triangles[t * 3]), b = Corner(from, from.Triangles[t * 3 + 1]), c = Corner(from, from.Triangles[t * 3 + 2]);
                double area = Vec3d.Cross(b - a, c - a).Magnitude * 0.5;
                if (area <= 1e-12) continue;
                foreach (double[] w in Spread)
                {
                    Vec3d p = a * w[0] + b * w[1] + c * w[2];
                    distances.Add(new[] { Nearest(p, to), area / Spread.Length });
                    total += area / Spread.Length;
                }
            }
            distances.Sort((x, y) => x[0].CompareTo(y[0]));
            double below = 0;
            foreach (double[] d in distances)
            {
                below += d[1];
                if (below >= total * 0.95) return d[0];
            }
            return distances[distances.Count - 1][0];
        }

        static readonly double[][] Spread =
        {
            new[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 },
            new[] { 0.6, 0.2, 0.2 }, new[] { 0.2, 0.6, 0.2 }, new[] { 0.2, 0.2, 0.6 },
            new[] { 0.45, 0.45, 0.1 }, new[] { 0.1, 0.45, 0.45 },
        };

        static double Nearest(Vec3d p, ModelPart to)
        {
            double best = double.MaxValue;
            for (int t = 0; t < to.TriangleCount; t++)
            {
                double d = PointTriangle(p, Corner(to, to.Triangles[t * 3]), Corner(to, to.Triangles[t * 3 + 1]), Corner(to, to.Triangles[t * 3 + 2]));
                if (d < best) best = d;
            }
            return Math.Sqrt(best);
        }

        /// <summary>The squared distance from a point to a triangle (Ericson, Real-Time Collision Detection, 5.1.5).</summary>
        static double PointTriangle(Vec3d p, Vec3d a, Vec3d b, Vec3d c)
        {
            Vec3d ab = b - a, ac = c - a, ap = p - a;
            double d1 = Vec3d.Dot(ab, ap), d2 = Vec3d.Dot(ac, ap);
            if (d1 <= 0 && d2 <= 0) return ap.SqrMagnitude;
            Vec3d bp = p - b;
            double d3 = Vec3d.Dot(ab, bp), d4 = Vec3d.Dot(ac, bp);
            if (d3 >= 0 && d4 <= d3) return bp.SqrMagnitude;
            double vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0) return (ap - ab * (d1 / (d1 - d3))).SqrMagnitude;
            Vec3d cp = p - c;
            double d5 = Vec3d.Dot(ab, cp), d6 = Vec3d.Dot(ac, cp);
            if (d6 >= 0 && d5 <= d6) return cp.SqrMagnitude;
            double vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0) return (ap - ac * (d2 / (d2 - d6))).SqrMagnitude;
            double va = d3 * d6 - d5 * d4;
            if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0)
            {
                double w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return (bp - (c - b) * w).SqrMagnitude;
            }
            double denom = 1.0 / (va + vb + vc);
            double v = vb * denom, wc = vc * denom;
            return (ap - ab * v - ac * wc).SqrMagnitude;
        }

        static Vec3d Corner(ModelPart part, int i) => new Vec3d(part.Positions[i * 3], part.Positions[i * 3 + 1], part.Positions[i * 3 + 2]);

        static readonly Dictionary<string, ModelFile> Loaded = new Dictionary<string, ModelFile>();

        static ModelFile Load(string id)
        {
            lock (Loaded)
            {
                if (Loaded.TryGetValue(id, out ModelFile known)) return known;
                string folder = Environment.GetEnvironmentVariable("OA_MODELS");
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                {
                    folder = null;
                    string dir = TestContext.CurrentContext.TestDirectory;
                    for (int i = 0; i < 12 && dir != null && folder == null; i++)
                    {
                        foreach (string candidate in new[] { Path.Combine(dir, "unity", "Assets", "OrbitalAnte", "Resources", "Models"), Path.Combine(dir, "Assets", "OrbitalAnte", "Resources", "Models") })
                            if (Directory.Exists(candidate)) folder = candidate;
                        dir = Path.GetDirectoryName(dir);
                    }
                }
                Assert.IsNotNull(folder, "Resources/Models");
                ModelFile model = ModelFile.Parse(File.ReadAllBytes(Path.Combine(folder, id + ".bytes")), out string problem);
                Assert.IsNotNull(model, problem);
                return Loaded[id] = model;
            }
        }
    }
}
