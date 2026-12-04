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
    /// fewer triangles, never a cruder one. Ralph loop pass 18 found the worm's far copy had kept every foot, bristle and
    /// tooth whole and taken the whole cut out of its body (each length a 16-triangle tube, its skull a box). Pass 19
    /// measured all nine and found the same kinds of fault in the others: the Roller's head and the Cave hunter's lengths
    /// blotched (the pictures read from the wrong places), hard lines of light down legs, fangs and fins that are smooth on
    /// the full model. Every far copy is now cut shape by shape to fit its piece, and wears the full model's shading, and
    /// each is judged here from where the game first shows it (<see cref="CreatureDetail"/>, <see cref="DetailRule"/>):
    /// its triangles as drawn; its surface on the full model's and the full model's on it; no hard lines of light the full
    /// model does not have; its pictures laid at the full model's size; and the same colours where they are seen.
    /// </summary>
    public class CreatureFarCopyTests
    {
        static readonly string[] Kinds =
        {
            WalkerLayout.Strider.Model, WalkerLayout.Sprinter.Model, RollerLayout.Model, HunterLayout.Model, ScreamerLayout.Model,
            AmbusherLayout.Model, StalkerLayout.Model, MawLayout.Model, BiterLayout.Model,
        };

        /// <summary>docs/performance_budget.md: a creature's far copy as drawn, the same as a person's.</summary>
        const int MostDrawn = 4800;
        /// <summary>build_creatures.py cuts a far copy to FAR_SHARE (0.30) of its full model as drawn; a hundredth to spare.</summary>
        const double MostShare = 0.31;
        /// <summary>How far either surface may lie from the other, as a share of the piece's half-width (95th per cent by area).</summary>
        const double MostOff = 0.1;
        /// <summary>
        /// And in pixels where the copy is first shown: half a pixel, the usual limit for a change of detail nobody sees. A
        /// tenth of a big piece's half-width is more than that (the Drifting maw's head 78 mm, 1.8 pixels at 21 m).
        /// </summary>
        const double MostOffPixels = 0.5;
        /// <summary>
        /// Metres of hard light lines a square metre a far copy may draw beyond its full model's, where it is first shown: a
        /// line every two metres, 37 pixels apart on the Strider where it changes and 75 on the Pack biter. Pass 19's far
        /// copies draw none beyond their full models' on any piece (pass 18's up to 6.2).
        /// </summary>
        const double MostHardLines = 0.5;
        /// <summary>
        /// Light this far from a triangle's own facing is light from another side of the shape. A thin shape cut to three
        /// sides is lit round, 60 degrees from its faces, on purpose.
        /// </summary>
        const double AskewDegrees = 70.0;
        /// <summary>A surface of the full model facing within this of a far triangle is that triangle's own side.</summary>
        const double SideDegrees = 60.0;
        /// <summary>How near a corner its own side must be for the corner to owe it its light: twice the corner's distance from the full model, and this.</summary>
        const double SideNear = 0.005;
        /// <summary>The full model's light turns there (an edge, not a smooth bend) when its own side's light is this far from the corner's.</summary>
        const double TurnsDegrees = 30.0;
        /// <summary>The share of a far copy's area (by its triangles' corners) that may be lit from another side.</summary>
        const double MostAskew = 0.01;
        /// <summary>
        /// The share of a far copy's area whose pictures may be laid at under half or over twice the full model's size. Pass
        /// 19's far copies are at most 1.6% (the Sprinter's jaws, the Cave hunter's lengths); the rest is for Blender's
        /// run-to-run differences.
        /// </summary>
        const double MostStretched = 0.03;
        /// <summary>How far a far copy's colour may be from the full model's (largest of red, green and blue, 0 to 1 as stored), 95th per cent by area.</summary>
        const double MostColour = 0.2;
        /// <summary>
        /// And on average over the piece: a copy whose colours are all a little off (lighter or darker all over) shows as a
        /// change of shade where it changes, even with no blotch past <see cref="MostColour"/>. Pass 19's far copies are
        /// at most 0.036 (the Screamer's fore wings).
        /// </summary>
        const double MostColourMean = 0.06;

        [TestCaseSource(nameof(Kinds))]
        public void AFarCopy_AsDrawn_IsUnderTheBudget_AndHasEveryPiece(string model)
        {
            ModelFile full = Load(model), far = Load(ModelFile.FarOf(model));
            Assert.AreEqual(full.TextureSet, far.TextureSet, model + ": the far copy wears the full model's pictures");
            var drawn = new HashSet<string>(DrawnPieces(model));
            var wounds = new HashSet<string>(Wounds(model));
            foreach (ModelPart piece in full.Parts)
            {
                if (wounds.Contains(piece.Name))
                    Assert.IsNull(far.Part(piece.Name), model + ": the wound and the meat are always drawn from the full model, so the far copy leaves them out: " + piece.Name);
                else
                    Assert.IsTrue(drawn.Contains(piece.Name) && far.Part(piece.Name) != null, model + ": the far copy has every piece the game draws: " + piece.Name);
            }
            foreach (string piece in drawn) Assert.IsNotNull(full.Part(piece), model + " has the piece " + piece);
            int drawnFull = AsDrawn(full, model), drawnFar = AsDrawn(far, model);
            int cornersFull = AsDrawn(full, model, true), cornersFar = AsDrawn(far, model, true);
            TestContext.WriteLine($"{model} as drawn: {drawnFull} triangles in full, {drawnFar} in its far copy ({drawnFar / (double)drawnFull:P0}); {cornersFull} corners in full, {cornersFar} in the far copy ({cornersFar / (double)cornersFull:P0}); it changes at {SwitchDistance(model):0.0} m");
            Assert.LessOrEqual(drawnFar, MostDrawn, model + ": docs/performance_budget.md caps a creature's far copy, as drawn");
            Assert.LessOrEqual(drawnFar, drawnFull * MostShare, model + ": a far copy saves most of the triangles");
            // Corners are what the graphics card works on first: a far copy must save those too (as for a person's, ModelFileTests).
            Assert.Less(cornersFar, cornersFull * 0.62, model + ": the far copy has nearly as many corners as the full model");
        }

        /// <summary>
        /// Every part of the far copy lies near the full model's surface (no box corners, no tubes) and every part of the
        /// full model near the far copy's (nothing cut off or flattened): each within a tenth of the piece's half-width and
        /// within half a pixel where the copy is first shown, whichever is less. The full model's shapes under a pixel across
        /// there (fittings, bristles, the build's FAR_DROP) and what nobody can see from outside the piece (sockets buried in
        /// the body) may be missing from the far copy.
        /// </summary>
        [TestCaseSource(nameof(Kinds))]
        public void AFarCopysSurface_LiesOnTheFullModels_AndTheFullModelsOnIt(string model)
        {
            var faults = new List<string>();
            foreach (string piece in DrawnPieces(model))
            {
                double pixel = PixelIn(model, piece);
                Shape full = ShapeOf(model, piece), far = ShapeOf(ModelFile.FarOf(model), piece);
                double most = Math.Min(MostOff * full.HalfWidth, MostOffPixels * pixel);
                double outward = Off(far, full, most, null, pixel, out _, out _);
                double inward = Off(full, far, most, model, pixel, out double small, out double hidden);
                TestContext.WriteLine($"{model} {piece}: {far.Count} of {full.Count} triangles; the far copy is {outward * 1000:0.0} mm off the full model, the full model {inward * 1000:0.0} mm off it (95th per cent; at most {most * 1000:0.0}; {Math.Max(outward, inward) / pixel:0.00} of a pixel where it changes){(small > 0 ? $"; {small:P1} of the full model is too small to see there" : "")}{(hidden > 0 ? $"; {hidden:P1} is hidden inside it" : "")}");
                if (outward > most) faults.Add($"{piece}: the far copy's surface stands {outward * 1000:0.0} mm off the full model's ({outward / full.HalfWidth:0.00} of its half-width, {outward / pixel:0.00} of a pixel)");
                if (inward > most) faults.Add($"{piece}: the full model's surface is {inward * 1000:0.0} mm from the far copy's ({inward / full.HalfWidth:0.00} of its half-width, {inward / pixel:0.00} of a pixel)");
            }
            Assert.IsEmpty(faults, model + ":\n" + string.Join("\n", faults));
        }

        /// <summary>
        /// A far copy draws no hard lines of light the full model does not draw: where two of its triangles meet and the
        /// light changes by more than 30 degrees across the line, a line at least two pixels long between faces at least half
        /// a pixel across, where the copy is first shown. A fold sharper than a right angle is an outline and is left out
        /// (it shows one face at a time). The far copies before pass 19 drew 2.3 to 6.2 metres of such lines a square metre
        /// on the Strider's feet, the Roller's legs, the Cave hunter's fangs and tail legs and the Pack biter's back fin,
        /// where the full models draw none.
        /// </summary>
        [TestCaseSource(nameof(Kinds))]
        public void AFarCopy_DrawsNoHardLinesOfLight_TheFullModelDoesNot(string model)
        {
            var faults = new List<string>();
            foreach (string piece in DrawnPieces(model))
            {
                double pixel = PixelIn(model, piece);
                double full = HardLines(Load(model).Part(piece), pixel), far = HardLines(Load(ModelFile.FarOf(model)).Part(piece), pixel);
                if (full > 0 || far > 0) TestContext.WriteLine($"{model} {piece}: {full:0.00} m of hard lines a square metre in full, {far:0.00} in the far copy (a pixel is {pixel * 1000:0} mm)");
                if (far > full + MostHardLines) faults.Add($"{piece}: {far:0.00} m of hard lines of light a square metre against the full model's {full:0.00}");
            }
            Assert.IsEmpty(faults, model + ":\n" + string.Join("\n", faults));
        }

        /// <summary>
        /// A far copy keeps each side of a thin shape lit as that side. Every corner of a far triangle carries the full
        /// model's light at its place (build_creatures.py carries it over), and on the edge of a thin shape (a wing, a fin,
        /// a lip) that place is where the top, the rim and the underside meet: the triangles of each side there must take
        /// the light of their own side, which the full model has right there, never the rim's or the other side's.
        /// Counted: a corner whose light is more than 70 degrees from the facing of its stretch of surface there (its
        /// triangles round that corner that meet without folding past a right angle) where the full model, a few
        /// millimetres off (within twice the corner's distance from the full model, and 5 mm), is lit within 60 degrees of
        /// the stretch by a light more than 30 degrees from the corner's (its light turns there: an edge). At most 1% of a
        /// far copy's area (a third of a triangle a corner) may be so lit. Where the full model's light only bends (a
        /// rounded fillet), the far copy cuts across the bend and the full model's light at the corner is the right one;
        /// a thin shape cut to three sides is lit round, 60 degrees from its faces, on purpose; and the faces fanning to a
        /// leg's tip are one stretch, lit round (lit face by face they drew a crease down every edge from the tip). The
        /// far copies of pass 19's first cut had 38% of the Screamer's forewing and 52% of its hindwing lit from their
        /// rims (the design review's finding); the hard lines above never showed it, because the light ran smoothly the
        /// wrong way.
        /// </summary>
        [TestCaseSource(nameof(Kinds))]
        public void AFarCopy_KeepsEachSideOfAThinShapeLitAsThatSide(string model)
        {
            var faults = new List<string>();
            foreach (string piece in DrawnPieces(model))
            {
                double far = LitFromTheOtherSide(Load(ModelFile.FarOf(model)).Part(piece), ShapeOf(model, piece));
                if (far > 0.0005) TestContext.WriteLine($"{model} {piece}: {far:P1} of the far copy lit from another side");
                if (far > MostAskew) faults.Add($"{piece}: {far:P1} of it lit more than {AskewDegrees:0} degrees from its own faces where the full model has their side within a few millimetres");
            }
            Assert.IsEmpty(faults, model + ":\n" + string.Join("\n", faults));
        }

        /// <summary>
        /// The share of a far piece's area (a third of a triangle a corner) lit from another side of the shape (see the test
        /// above). The triangles round a corner are taken in stretches, as the build lights them: two that share an edge
        /// there and fold by less than a right angle are one stretch of surface with one light, and a stretch's facing is
        /// its triangles' together (the faces fanning to a leg's tip are one stretch, lit round).
        /// </summary>
        static double LitFromTheOtherSide(ModelPart p, Shape full)
        {
            double askew = Math.Cos(AskewDegrees * Math.PI / 180.0), side = Math.Cos(SideDegrees * Math.PI / 180.0);
            double turns = Math.Cos(TurnsDegrees * Math.PI / 180.0), total = 0, wrong = 0;
            int[] spot = Welded(p, 20000.0);
            var round = new Dictionary<int, List<int>>();          // a corner's place: the triangles there
            var thirds = new double[p.TriangleCount];
            var faces = new Vec3d[p.TriangleCount];
            for (int t = 0; t < p.TriangleCount; t++)
            {
                faces[t] = FaceNormal(p, t);
                Vec3d a = Corner(p, p.Triangles[t * 3]), b = Corner(p, p.Triangles[t * 3 + 1]), c = Corner(p, p.Triangles[t * 3 + 2]);
                thirds[t] = Vec3d.Cross(b - a, c - a).Magnitude / 6.0;
                total += 3 * thirds[t];
                for (int k = 0; k < 3; k++)
                {
                    int s = spot[p.Triangles[t * 3 + k]];
                    if (!round.TryGetValue(s, out List<int> list)) round[s] = list = new List<int>();
                    list.Add(t);
                }
            }
            foreach (KeyValuePair<int, List<int>> place in round)
            {
                List<int> here = place.Value;
                var group = new int[here.Count];
                for (int i = 0; i < here.Count; i++) group[i] = i;
                int Top(int i) { while (group[i] != i) i = group[i] = group[group[i]]; return i; }
                for (int i = 0; i < here.Count; i++)
                    for (int j = i + 1; j < here.Count; j++)
                        if (Shared(p, spot, here[i], here[j]) >= 2 && Vec3d.Dot(faces[here[i]], faces[here[j]]) > 0) group[Top(i)] = Top(j);
                var facing = new Dictionary<int, Vec3d>();
                for (int i = 0; i < here.Count; i++)
                {
                    int g = Top(i);
                    facing.TryGetValue(g, out Vec3d f);
                    facing[g] = f + faces[here[i]] * thirds[here[i]];
                }
                for (int i = 0; i < here.Count; i++)
                {
                    int t = here[i];
                    if (faces[t].SqrMagnitude < 0.5) continue;                             // a sliver
                    Vec3d stretch = facing[Top(i)];
                    if (stretch.SqrMagnitude <= 0) continue;
                    stretch = stretch / stretch.Magnitude;
                    int corner = -1;
                    for (int k = 0; k < 3; k++) if (spot[p.Triangles[t * 3 + k]] == place.Key) corner = p.Triangles[t * 3 + k];
                    Vec3d light = Normal(p, corner);
                    if (Cosine(light, stretch) >= askew) continue;
                    Vec3d at = Corner(p, corner);
                    full.Nearest(at, out double off, out _, out _, out _);
                    if (full.LitLike(at, stretch, side, light, turns, 2.0 * off + SideNear)) wrong += thirds[t];
                }
            }
            return total > 0 ? wrong / total : 0;
        }

        /// <summary>How many places two triangles share (two: an edge).</summary>
        static int Shared(ModelPart p, int[] spot, int a, int b)
        {
            int count = 0;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    if (spot[p.Triangles[a * 3 + i]] == spot[p.Triangles[b * 3 + j]]) { count++; break; }
            return count;
        }

        /// <summary>
        /// A far copy's pictures are laid on it at the full model's size: hardly any of it (at most 3% by area) has them at
        /// under half or over twice the size, which shows as a smear or a squeeze where it changes. Shapes the build draws
        /// in one colour (all their corners at one place on the pictures) are not counted.
        /// </summary>
        [TestCaseSource(nameof(Kinds))]
        public void AFarCopysPictures_AreLaidAtTheFullModelsSize(string model)
        {
            var faults = new List<string>();
            foreach (string piece in DrawnPieces(model))
            {
                Shape full = ShapeOf(model, piece), far = ShapeOf(ModelFile.FarOf(model), piece);
                double stretched = 0, counted = 0;
                for (int t = 0; t < far.Count; t++)
                {
                    if (far.Area[t] <= 0) continue;
                    double mine = far.Density(t);
                    int k = full.NearestFacing((far.A[t] + far.B[t] + far.C[t]) / 3.0, far.Face[t], out _, out _, out _, out _);
                    double theirs = full.Density(k);
                    if (mine <= 0 || theirs <= 0) continue;
                    counted += far.Area[t];
                    double ratio = mine / theirs;
                    if (ratio > 2.0 || ratio < 0.5) stretched += far.Area[t];
                }
                double share = counted > 0 ? stretched / counted : 0;
                if (share > 0) TestContext.WriteLine($"{model} {piece}: {share:P1} of the far copy has its pictures at under half or over twice the full model's size");
                if (share > MostStretched) faults.Add($"{piece}: {share:P1} of it has its pictures stretched or squeezed");
            }
            Assert.IsEmpty(faults, model + ":\n" + string.Join("\n", faults));
        }

        /// <summary>
        /// Where its pictures are seen at the size the game draws them where the copy changes, a far copy shows the full
        /// model's colours: the colour at a point of it against the colour at the nearest point of the full model that faces
        /// the same way, 95th per cent by area, and on average. Pass 18's far copies had the Roller's plates out by 0.40,
        /// its head by 0.27 and the Cave hunter's lengths by 0.24 (blotches: the pictures read from the wrong places); pass
        /// 19's are within 0.15.
        /// </summary>
        [TestCaseSource(nameof(Kinds))]
        public void AFarCopysColours_AreTheFullModels_AsSeenWhereItChanges(string model)
        {
            Seen seen = SeenAt(model);
            var faults = new List<string>();
            double[] mine = new double[3], theirs = new double[3];
            foreach (string piece in DrawnPieces(model))
            {
                Shape full = ShapeOf(model, piece), far = ShapeOf(ModelFile.FarOf(model), piece);
                var differences = new List<Sample>();
                double total = 0;
                for (int t = 0; t < far.Count; t++)
                {
                    if (far.Area[t] <= 0) continue;
                    foreach (double[] w in Spread)
                    {
                        Vec3d p = far.A[t] * w[0] + far.B[t] * w[1] + far.C[t] * w[2];
                        far.Uv(t, w[0], w[1], w[2], out double u, out double v);
                        seen.Sample(u, v, mine);
                        int k = full.NearestFacing(p, far.Face[t], out _, out double wa, out double wb, out double wc);
                        full.Uv(k, wa, wb, wc, out u, out v);
                        seen.Sample(u, v, theirs);
                        double d = Math.Max(Math.Abs(mine[0] - theirs[0]), Math.Max(Math.Abs(mine[1] - theirs[1]), Math.Abs(mine[2] - theirs[2])));
                        differences.Add(new Sample(d, far.Area[t] / Spread.Length));
                        total += far.Area[t] / Spread.Length;
                    }
                }
                double off = Percentile(differences, total, 0.95), mean = 0;
                foreach (Sample d in differences) mean += d.Value * d.Weight;
                mean = total > 0 ? mean / total : 0;
                TestContext.WriteLine($"{model} {piece}: colours within {off:0.000} of the full model's (95th per cent; {mean:0.000} on average; the pictures at 1/{seen.Down})");
                if (off > MostColour) faults.Add($"{piece}: its colours are {off:0.000} from the full model's");
                if (mean > MostColourMean) faults.Add($"{piece}: its colours are {mean:0.000} from the full model's on average");
            }
            Assert.IsEmpty(faults, model + ":\n" + string.Join("\n", faults));
        }

        /// <summary>
        /// A Pack biter asks for its turn to strike only from where it is drawn in full, so its warning (the jaws flared,
        /// the silver flank rolled to the light) is never shown on its far copy: it comes back to its full model at its
        /// range less the slack, beyond the ring's radius times <see cref="BiterBrain.BidWithin"/> (pass 19's design
        /// review: at half a body's range it came back at 10.6 m and could ask from 11.25 m). The ring's radius is the
        /// code's default; a CreatureConfig asset that widens it must keep it so.
        /// </summary>
        [Test]
        public void APackBiter_AsksForItsTurnOnlyWhereItIsDrawnInFull()
        {
            double asks = new BiterRules().ringRadius * BiterBrain.BidWithin, full = SwitchDistance(BiterLayout.Model);
            TestContext.WriteLine($"A Pack biter asks for its turn within {asks:0.00} m and is drawn in full again within {full:0.00} m");
            Assert.Less(asks, full);
        }

        [Test]
        public void EveryCreatureClass_ChangesToItsFarCopy_WhereTheTestsJudgeIt()
        {
            // The tests judge a far copy from CreatureDetail's range; the creature classes hand ModelDetail the same.
            string folder = Path.Combine(AssetsFolder(), "Scripts", "Runtime", "Creatures");
            foreach (string file in new[] { "Walker.cs", "Roller.cs", "Hunter.cs", "Screamer.cs", "Ambusher.cs", "Stalker.cs", "Maw.cs", "Biter.cs" })
            {
                string text = File.ReadAllText(Path.Combine(folder, file));
                StringAssert.Contains("ModelDetail.Attach(gameObject, ", text, file);
                int at = text.IndexOf("ModelDetail.Attach(gameObject, ", StringComparison.Ordinal);
                string call = text.Substring(at, text.IndexOf(';', at) - at);
                StringAssert.Contains("CreatureDetail.RangeOf(", call, file + " hands ModelDetail the range the far copy is judged at");
            }
            Assert.AreEqual(DetailRule.BodyRange * 1.6f, CreatureDetail.RangeOf(WalkerLayout.Strider.Model), 1e-4, "the Strider, seven metres across");
            Assert.AreEqual(DetailRule.BodyRange * 0.6f, CreatureDetail.RangeOf(BiterLayout.Model), 1e-4, "the Pack biter, drawn small, in full where it can take its turn");
            Assert.AreEqual(DetailRule.BodyRange, CreatureDetail.RangeOf(StalkerLayout.Model), 1e-4);
        }

        // ------------------------------------------------------------------ the pieces as the game draws them

        /// <summary>
        /// The pieces the game draws for each kind and how many of each: exactly the pieces <see cref="ModelDetail"/> swaps
        /// (a wound always wears the full model's piece). The same counts as build_creatures.py's DRAWN.
        /// </summary>
        static List<KeyValuePair<string, int>> Drawn(string model)
        {
            var drawn = new List<KeyValuePair<string, int>>();
            void Add(string piece, int times) => drawn.Add(new KeyValuePair<string, int>(piece, times));
            WalkerLayout walker = WalkerLayout.For(model);
            if (walker != null)
            {
                Add(walker.Armoured, 1);
                Add(walker.Soft, 1);
                foreach (string piece in walker.LegPieces) Add(piece, WalkerLayout.Limbs - 2);
                foreach (string piece in walker.ArmPieces) Add(piece, 2);
                Add(walker.FingerPiece, 2);
                if (walker.HasJaws) Add(walker.JawPiece, 2);
            }
            else if (model == RollerLayout.Model)
            {
                Add(RollerLayout.HeadPiece, 1);
                Add(RollerLayout.TailPiece, 1);
                Add(RollerLayout.SegPiece, RollerLayout.Segs);
                Add(RollerLayout.PlatePiece, RollerLayout.Segs);
                Add(RollerLayout.LegPiece, RollerLayout.Legs);
            }
            else if (model == HunterLayout.Model)
            {
                Add(HunterLayout.HeadPiece, 1);
                Add(HunterLayout.SegPiece, HunterLayout.Segs);
                Add(HunterLayout.LegPiece, HunterLayout.Legs);
                Add(HunterLayout.FangPiece, 2);
                Add(HunterLayout.FeelerPiece, 2);
                Add(HunterLayout.TailPiece, 2);
            }
            else if (model == ScreamerLayout.Model)
            {
                Add(ScreamerLayout.BodyPiece, 1);
                Add(ScreamerLayout.AbdomenPiece, 1);
                Add(ScreamerLayout.DrumPiece, ScreamerLayout.Drums);
                Add(ScreamerLayout.ForeWingPiece, ScreamerLayout.Wings / 2);
                Add(ScreamerLayout.HindWingPiece, ScreamerLayout.Wings / 2);
                Add(ScreamerLayout.LegPiece, ScreamerLayout.Legs);
                Add(ScreamerLayout.ShinPiece, ScreamerLayout.Legs);
            }
            else if (model == AmbusherLayout.Model)
            {
                Add(AmbusherLayout.HeadPiece, 1);
                Add(AmbusherLayout.RimPiece, 1);
                var lengths = new Dictionary<string, int>();
                for (int seg = 0; seg < AmbusherLayout.Segs; seg++)
                {
                    string piece = AmbusherLayout.PieceOf(seg);
                    lengths[piece] = lengths.TryGetValue(piece, out int n) ? n + 1 : 1;
                }
                foreach (KeyValuePair<string, int> length in lengths) Add(length.Key, length.Value);
                Add(AmbusherLayout.JawPiece, AmbusherLayout.Jaws);
                Add(AmbusherLayout.FeelerPiece, AmbusherLayout.Feelers);
            }
            else if (model == StalkerLayout.Model)
            {
                Add(StalkerLayout.HeadPiece, 1);
                Add(StalkerLayout.JawPiece, 1);
                for (int seg = 0; seg < StalkerLayout.Segs; seg++) Add(StalkerLayout.PieceOf(seg), 1);
                Add(StalkerLayout.GillPiece, StalkerLayout.Gills);
                Add(StalkerLayout.LegPiece, StalkerLayout.Legs);
                Add(StalkerLayout.ShinPiece, StalkerLayout.Legs);
            }
            else if (model == MawLayout.Model)
            {
                Add(MawLayout.HeadPiece, 1);
                Add(MawLayout.JawPiece, 1);
                for (int seg = 0; seg < MawLayout.Segs; seg++) Add(MawLayout.PieceOf(seg), 1);
                Add(MawLayout.FinPiece, MawLayout.Fins);
                Add(MawLayout.BackFinPiece, 1);
                Add(MawLayout.TailFinPiece, 1);
            }
            else if (model == BiterLayout.Model)
            {
                Add(BiterLayout.HeadPiece, 1);
                Add(BiterLayout.JawPiece, 1);
                for (int seg = 0; seg < BiterLayout.Segs; seg++) Add(BiterLayout.PieceOf(seg), 1);
                Add(BiterLayout.FinPiece, BiterLayout.Fins);
                Add(BiterLayout.BackFinPiece, 1);
                Add(BiterLayout.TailFinPiece, 1);
            }
            Assert.IsNotEmpty(drawn, model + " is one of the creatures");
            return drawn;
        }

        static IEnumerable<string> DrawnPieces(string model)
        {
            foreach (KeyValuePair<string, int> piece in Drawn(model)) yield return piece.Key;
        }

        /// <summary>The wound and the meat: drawn only where something has come off or the body bursts, always from the full model.</summary>
        static IEnumerable<string> Wounds(string model)
        {
            WalkerLayout walker = WalkerLayout.For(model);
            string stump; string[] meat;
            if (walker != null) { stump = walker.Stump; meat = walker.Meat; }
            else if (model == RollerLayout.Model) { stump = RollerLayout.Stump; meat = RollerLayout.Meat; }
            else if (model == HunterLayout.Model) { stump = HunterLayout.Stump; meat = HunterLayout.Meat; }
            else if (model == ScreamerLayout.Model) { stump = ScreamerLayout.Stump; meat = ScreamerLayout.Meat; }
            else if (model == AmbusherLayout.Model) { stump = AmbusherLayout.Stump; meat = AmbusherLayout.Meat; }
            else if (model == StalkerLayout.Model) { stump = StalkerLayout.Stump; meat = StalkerLayout.Meat; }
            else if (model == MawLayout.Model) { stump = MawLayout.Stump; meat = MawLayout.Meat; }
            else { stump = BiterLayout.Stump; meat = BiterLayout.Meat; }
            yield return stump;
            foreach (string piece in meat) yield return piece;
        }

        /// <summary>Triangles (or, with <paramref name="corners"/>, corners) of a kind as the game draws it.</summary>
        static int AsDrawn(ModelFile m, string model, bool corners = false)
        {
            int count = 0;
            foreach (KeyValuePair<string, int> piece in Drawn(model))
            {
                ModelPart part = m.Part(piece.Key);
                Assert.IsNotNull(part, model + " has the piece " + piece.Key);
                count += piece.Value * (corners ? part.VertexCount : part.TriangleCount);
            }
            return count;
        }

        /// <summary>The nearest a far copy is shown: its range (shortened for a fine body, as ModelDetail does), less the slack it changes back at.</summary>
        static double SwitchDistance(string model)
        {
            return DetailRule.RangeFor(CreatureDetail.RangeOf(model), AsDrawn(Load(model), model)) * (1.0 - DetailRule.Slack);
        }

        /// <summary>A pixel's size at a distance on the Deck's screen (800 pixels tall) at the game's 80 degrees of view.</summary>
        static double Pixel(double distance) => 2.0 * distance * Math.Tan(40.0 * Math.PI / 180.0) / 800.0;

        /// <summary>
        /// A pixel where the copy changes, in the piece's own metres (with no piece, the body's): a piece the game draws
        /// bigger than it is modelled shows its faults bigger. Only the walkers are: the whole Strider at 1.3, a leg at its
        /// kind's leg scale on top (the Sprinter's hind legs 1.3); every other creature's pieces are drawn at their size or
        /// narrower (the Roller's and the Cave hunter's lengths).
        /// </summary>
        static double PixelIn(string model, string piece) => Pixel(SwitchDistance(model)) / DrawnScale(model, piece);

        static double DrawnScale(string model, string piece)
        {
            WalkerLayout walker = WalkerLayout.For(model);
            if (walker == null) return 1.0;
            if (piece == null || Array.IndexOf(walker.LegPieces, piece) < 0) return walker.Size;
            double most = 0;
            foreach (double leg in walker.LegScale) most = Math.Max(most, leg);
            return walker.Size * most;
        }

        /// <summary>build_creatures.py's FAR_DROP: shapes smaller than this across are left out of a far copy (about a pixel where it changes).</summary>
        static double DropSize(string model) => model == BiterLayout.Model ? 0.025 : 0.05;

        // ------------------------------------------------------------------ measuring

        static readonly double[][] Spread =
        {
            new[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 },
            new[] { 0.6, 0.2, 0.2 }, new[] { 0.2, 0.6, 0.2 }, new[] { 0.2, 0.2, 0.6 },
            new[] { 0.45, 0.45, 0.1 }, new[] { 0.1, 0.45, 0.45 },
        };

        /// <summary>
        /// How far one shape's surface lies from another's: the 95th per cent by area of the distance from points spread over
        /// the first (six a triangle) to the nearest point of the second. With <paramref name="spareFor"/> (the full model's
        /// kind) a point further than <paramref name="most"/> is not counted when it lies on a shape of its own too small to
        /// see where the copy changes (<see cref="Shape.Small"/>), or where nobody can see it from outside the piece
        /// (<see cref="Shape.Seen"/>): <paramref name="small"/> and <paramref name="hidden"/> are those shares of the piece.
        /// </summary>
        static double Off(Shape from, Shape to, double most, string spareFor, double pixel, out double small, out double hidden)
        {
            var distances = new List<Sample>();
            double total = 0, all = 0, tooSmall = 0, unseen = 0;
            for (int t = 0; t < from.Count; t++)
            {
                if (from.Area[t] <= 0) continue;
                double weight = from.Area[t] / Spread.Length;
                foreach (double[] w in Spread)
                {
                    Vec3d p = from.A[t] * w[0] + from.B[t] * w[1] + from.C[t] * w[2];
                    to.Nearest(p, out double distance, out _, out _, out _);
                    all += weight;
                    if (spareFor != null && distance > most)
                    {
                        if (from.Small(from.Component[t], DropSize(spareFor), pixel)) { tooSmall += weight; continue; }
                        if (!from.Seen(p, t)) { unseen += weight; continue; }
                    }
                    distances.Add(new Sample(distance, weight));
                    total += weight;
                }
            }
            small = all > 0 ? tooSmall / all : 0;
            hidden = all > 0 ? unseen / all : 0;
            return Percentile(distances, total, 0.95);
        }

        /// <summary>A measure at one point and the share of the area it stands for.</summary>
        struct Sample
        {
            public readonly double Value, Weight;
            public Sample(double value, double weight) { Value = value; Weight = weight; }
        }

        static double Percentile(List<Sample> samples, double total, double share)
        {
            if (samples.Count == 0) return 0;
            samples.Sort((x, y) => x.Value.CompareTo(y.Value));
            double below = 0;
            foreach (Sample s in samples)
            {
                below += s.Weight;
                if (below >= total * share) return s.Value;
            }
            return samples[samples.Count - 1].Value;
        }

        /// <summary>
        /// Metres of hard lines of light a square metre of a piece draws (see <see cref="AFarCopy_DrawsNoHardLinesOfLight_TheFullModelDoesNot"/>):
        /// a line where two triangles meet whose corner normals there differ by more than 30 degrees at either end.
        /// </summary>
        static double HardLines(ModelPart p, double pixel)
        {
            int[] spot = Welded(p, 20000.0);
            var edges = new Dictionary<long, List<int[]>>();
            double area = 0;
            for (int t = 0; t < p.TriangleCount; t++)
            {
                int[] c = { p.Triangles[t * 3], p.Triangles[t * 3 + 1], p.Triangles[t * 3 + 2] };
                area += Vec3d.Cross(Corner(p, c[1]) - Corner(p, c[0]), Corner(p, c[2]) - Corner(p, c[0])).Magnitude * 0.5;
                for (int e = 0; e < 3; e++)
                {
                    int a = c[e], b = c[(e + 1) % 3];
                    int sa = spot[a], sb = spot[b];
                    if (sa == sb) continue;
                    long key = sa < sb ? ((long)sa << 32) | (uint)sb : ((long)sb << 32) | (uint)sa;
                    if (!edges.TryGetValue(key, out List<int[]> list)) edges[key] = list = new List<int[]>();
                    // The triangle, then its corner at the lower of the two places, then the one at the higher.
                    list.Add(sa < sb ? new[] { t, a, b } : new[] { t, b, a });
                }
            }
            double cos = Math.Cos(30.0 * Math.PI / 180.0), length = 0;
            foreach (List<int[]> pair in edges.Values)
            {
                if (pair.Count != 2) continue;
                int[] x = pair[0], y = pair[1];
                Vec3d fx = FaceNormal(p, x[0]), fy = FaceNormal(p, y[0]);
                if (fx.SqrMagnitude < 0.5 || fy.SqrMagnitude < 0.5) continue;           // a sliver
                if (Vec3d.Dot(fx, fy) < 0.0) continue;                                    // a fold past a right angle: an outline
                Vec3d e0 = Corner(p, x[1]), e1 = Corner(p, x[2]);
                double along = (e1 - e0).Magnitude;
                if (along < 2.0 * pixel) continue;                                        // under two pixels long
                if (Height(p, x[0], e0, e1) < 0.5 * pixel || Height(p, y[0], e0, e1) < 0.5 * pixel) continue;
                double d0 = Cosine(Normal(p, x[1]), Normal(p, y[1])), d1 = Cosine(Normal(p, x[2]), Normal(p, y[2]));
                if (Math.Min(d0, d1) < cos) length += along;
            }
            return area > 0 ? length / area : 0;
        }

        /// <summary>How far a triangle reaches from one of its edges.</summary>
        static double Height(ModelPart p, int t, Vec3d e0, Vec3d e1)
        {
            Vec3d along = e1 - e0;
            double l = along.Magnitude;
            if (l <= 0) return 0;
            Vec3d u = along / l;
            double best = 0;
            for (int k = 0; k < 3; k++)
            {
                Vec3d r = Corner(p, p.Triangles[t * 3 + k]) - e0;
                best = Math.Max(best, (r - u * Vec3d.Dot(r, u)).Magnitude);
            }
            return best;
        }

        static Vec3d FaceNormal(ModelPart p, int t)
        {
            Vec3d a = Corner(p, p.Triangles[t * 3]), b = Corner(p, p.Triangles[t * 3 + 1]), c = Corner(p, p.Triangles[t * 3 + 2]);
            Vec3d n = Vec3d.Cross(b - a, c - a);
            double m = n.Magnitude;
            return m > 1e-14 ? n / m : Vec3d.Zero;
        }

        static double Cosine(Vec3d a, Vec3d b)
        {
            double m = a.Magnitude * b.Magnitude;
            return m > 0 ? Vec3d.Dot(a, b) / m : 1.0;
        }

        static Vec3d Corner(ModelPart part, int i) => new Vec3d(part.Positions[i * 3], part.Positions[i * 3 + 1], part.Positions[i * 3 + 2]);
        static Vec3d Normal(ModelPart part, int i) => new Vec3d(part.Normals[i * 3], part.Normals[i * 3 + 1], part.Normals[i * 3 + 2]);

        /// <summary>A number for every corner, the same for corners at the same place (to <paramref name="perMetre"/>).</summary>
        static int[] Welded(ModelPart p, double perMetre)
        {
            var places = new Dictionary<(long, long, long), int>();
            var spot = new int[p.VertexCount];
            for (int i = 0; i < p.VertexCount; i++)
            {
                var key = ((long)Math.Round(p.Positions[i * 3] * perMetre), (long)Math.Round(p.Positions[i * 3 + 1] * perMetre), (long)Math.Round(p.Positions[i * 3 + 2] * perMetre));
                if (!places.TryGetValue(key, out int s)) places[key] = s = places.Count;
                spot[i] = s;
            }
            return spot;
        }

        /// <summary>The closest point of a triangle to a point, as weights of its corners (Ericson, Real-Time Collision Detection, 5.1.5).</summary>
        static void Closest(Vec3d p, Vec3d a, Vec3d b, Vec3d c, out double wa, out double wb, out double wc)
        {
            Vec3d ab = b - a, ac = c - a, ap = p - a;
            double d1 = Vec3d.Dot(ab, ap), d2 = Vec3d.Dot(ac, ap);
            if (d1 <= 0 && d2 <= 0) { wa = 1; wb = 0; wc = 0; return; }
            Vec3d bp = p - b;
            double d3 = Vec3d.Dot(ab, bp), d4 = Vec3d.Dot(ac, bp);
            if (d3 >= 0 && d4 <= d3) { wa = 0; wb = 1; wc = 0; return; }
            double vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0) { double s = d1 / (d1 - d3); wa = 1 - s; wb = s; wc = 0; return; }
            Vec3d cp = p - c;
            double d5 = Vec3d.Dot(ab, cp), d6 = Vec3d.Dot(ac, cp);
            if (d6 >= 0 && d5 <= d6) { wa = 0; wb = 0; wc = 1; return; }
            double vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0) { double s = d2 / (d2 - d6); wa = 1 - s; wb = 0; wc = s; return; }
            double va = d3 * d6 - d5 * d4;
            if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) { double s = (d4 - d3) / ((d4 - d3) + (d5 - d6)); wa = 0; wb = 1 - s; wc = s; return; }
            double denom = 1.0 / (va + vb + vc);
            wb = vb * denom;
            wc = vc * denom;
            wa = 1 - wb - wc;
        }

        /// <summary>
        /// One piece's triangles in a tree of boxes, so that the nearest point and a line of sight are found without trying
        /// every triangle, and the shapes it is made of (triangles joined by corners at the same place).
        /// </summary>
        sealed class Shape
        {
            public readonly ModelPart Part;
            public readonly int Count;
            public readonly Vec3d[] A, B, C, Face;
            public readonly double[] Area;
            public readonly int[] Component;
            public readonly double HalfWidth;
            readonly double[] _largestWidth, _componentArea;
            readonly int _largest;
            readonly double _reach;
            readonly List<Node> _nodes = new List<Node>();
            readonly int[] _order;

            struct Node
            {
                public Vec3d Min, Max;
                public int Left, Right, First, Count;
            }

            public Shape(ModelPart part)
            {
                Part = part;
                Count = part.TriangleCount;
                A = new Vec3d[Count]; B = new Vec3d[Count]; C = new Vec3d[Count]; Face = new Vec3d[Count];
                Area = new double[Count];
                for (int t = 0; t < Count; t++)
                {
                    A[t] = Corner(part, part.Triangles[t * 3]);
                    B[t] = Corner(part, part.Triangles[t * 3 + 1]);
                    C[t] = Corner(part, part.Triangles[t * 3 + 2]);
                    Vec3d n = Vec3d.Cross(B[t] - A[t], C[t] - A[t]);
                    double m = n.Magnitude;
                    Area[t] = m * 0.5;
                    Face[t] = m > 1e-14 ? n / m : Vec3d.Zero;
                    if (m <= 1e-14) Area[t] = 0;
                }

                // Half the piece's middle size: across a leg, across a body.
                var min = new Vec3d(double.MaxValue, double.MaxValue, double.MaxValue);
                var max = new Vec3d(double.MinValue, double.MinValue, double.MinValue);
                for (int i = 0; i < part.VertexCount; i++) Grow(ref min, ref max, Corner(part, i));
                HalfWidth = 0.5 * Middle(max - min);
                _reach = 2.0 * (max - min).Magnitude + 0.1;

                // The shapes: triangles that share a corner's place.
                int[] spot = Welded(part, 20000.0);
                int places = 0;
                foreach (int s in spot) places = Math.Max(places, s + 1);
                var parent = new int[places];
                for (int i = 0; i < places; i++) parent[i] = i;
                int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
                for (int t = 0; t < Count; t++)
                {
                    int a = Find(spot[part.Triangles[t * 3]]), b = Find(spot[part.Triangles[t * 3 + 1]]), c = Find(spot[part.Triangles[t * 3 + 2]]);
                    parent[b] = a;
                    parent[Find(c)] = a;
                }
                var number = new Dictionary<int, int>();
                Component = new int[Count];
                for (int t = 0; t < Count; t++)
                {
                    int root = Find(spot[part.Triangles[t * 3]]);
                    if (!number.TryGetValue(root, out int n)) number[root] = n = number.Count;
                    Component[t] = n;
                }
                var cMin = new Vec3d[number.Count];
                var cMax = new Vec3d[number.Count];
                _componentArea = new double[number.Count];
                for (int k = 0; k < number.Count; k++)
                {
                    cMin[k] = new Vec3d(double.MaxValue, double.MaxValue, double.MaxValue);
                    cMax[k] = new Vec3d(double.MinValue, double.MinValue, double.MinValue);
                }
                for (int t = 0; t < Count; t++)
                {
                    int k = Component[t];
                    Grow(ref cMin[k], ref cMax[k], A[t]);
                    Grow(ref cMin[k], ref cMax[k], B[t]);
                    Grow(ref cMin[k], ref cMax[k], C[t]);
                    _componentArea[k] += Area[t];
                }
                _largestWidth = new double[number.Count];
                for (int k = 0; k < number.Count; k++)
                {
                    Vec3d size = cMax[k] - cMin[k];
                    _largestWidth[k] = Math.Max(size.X, Math.Max(size.Y, size.Z));
                    if (_componentArea[k] > _componentArea[_largest]) _largest = k;
                }

                _order = new int[Count];
                for (int t = 0; t < Count; t++) _order[t] = t;
                if (Count > 0) Build(0, Count);
            }

            /// <summary>
            /// A shape of its own (not the piece's largest) too small to see where the copy changes: smaller every way than
            /// <paramref name="drop"/> (the build's FAR_DROP, about a pixel there), or with less surface than a pixel has (a
            /// bristle, a hair-thin spine), so it cannot cover a pixel whichever way it is turned.
            /// </summary>
            public bool Small(int component, double drop, double pixel) => component != _largest && (_largestWidth[component] < drop || _componentArea[component] < pixel * pixel);

            static double Middle(Vec3d size)
            {
                double a = size.X, b = size.Y, c = size.Z;
                return Math.Max(Math.Min(a, b), Math.Min(Math.Max(a, b), c));
            }

            static void Grow(ref Vec3d min, ref Vec3d max, Vec3d p)
            {
                min = new Vec3d(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
                max = new Vec3d(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
            }

            int Build(int first, int count)
            {
                var node = new Node { First = first, Count = count, Left = -1, Right = -1 };
                node.Min = new Vec3d(double.MaxValue, double.MaxValue, double.MaxValue);
                node.Max = new Vec3d(double.MinValue, double.MinValue, double.MinValue);
                Vec3d cMin = node.Min, cMax = node.Max;
                for (int i = first; i < first + count; i++)
                {
                    int t = _order[i];
                    Grow(ref node.Min, ref node.Max, A[t]);
                    Grow(ref node.Min, ref node.Max, B[t]);
                    Grow(ref node.Min, ref node.Max, C[t]);
                    Grow(ref cMin, ref cMax, (A[t] + B[t] + C[t]) / 3.0);
                }
                int index = _nodes.Count;
                _nodes.Add(node);
                if (count <= 4) return index;
                Vec3d size = cMax - cMin;
                int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
                var keys = new double[count];
                var items = new int[count];
                for (int i = 0; i < count; i++)
                {
                    int t = items[i] = _order[first + i];
                    Vec3d m = A[t] + B[t] + C[t];
                    keys[i] = axis == 0 ? m.X : axis == 1 ? m.Y : m.Z;
                }
                Array.Sort(keys, items);
                Array.Copy(items, 0, _order, first, count);
                int half = count / 2;
                node.Left = Build(first, half);
                node.Right = Build(first + half, count - half);
                _nodes[index] = node;
                return index;
            }

            static double BoxDistance2(Vec3d p, Vec3d min, Vec3d max)
            {
                double dx = Math.Max(0, Math.Max(min.X - p.X, p.X - max.X));
                double dy = Math.Max(0, Math.Max(min.Y - p.Y, p.Y - max.Y));
                double dz = Math.Max(0, Math.Max(min.Z - p.Z, p.Z - max.Z));
                return dx * dx + dy * dy + dz * dz;
            }

            /// <summary>The nearest point of the piece: its triangle and the weights of its corners.</summary>
            public int Nearest(Vec3d p, out double distance, out double wa, out double wb, out double wc)
            {
                return Search(p, Vec3d.Zero, double.MaxValue, out distance, out wa, out wb, out wc);
            }

            /// <summary>
            /// The nearest point of the piece on a triangle facing the same way as <paramref name="face"/> (a thin plate's top is
            /// not taken for its underside), unless that is much further than the nearest point of all.
            /// </summary>
            public int NearestFacing(Vec3d p, Vec3d face, out double distance, out double wa, out double wb, out double wc)
            {
                int any = Search(p, Vec3d.Zero, double.MaxValue, out double nearest, out wa, out wb, out wc);
                distance = nearest;
                if (face.SqrMagnitude <= 0) return any;
                double within = Math.Max(2.0 * nearest, nearest + 0.01);
                int same = Search(p, face, within * (1 + 1e-9), out double d, out double a, out double b, out double c);
                if (same < 0) return any;
                distance = d; wa = a; wb = b; wc = c;
                return same;
            }

            /// <summary>
            /// Whether the piece is lit within <paramref name="least"/> (a cosine) of <paramref name="face"/>, and further than
            /// <paramref name="apart"/> (a cosine) from <paramref name="light"/>, at the nearest point of some triangle within
            /// <paramref name="within"/> of the point: whether another light, that side's, is right there.
            /// </summary>
            public bool LitLike(Vec3d p, Vec3d face, double least, Vec3d light, double apart, double within)
            {
                double most = within * within;
                int[] stack = Stack();
                int top = 0;
                stack[top++] = 0;
                while (top > 0)
                {
                    Node n = _nodes[stack[--top]];
                    if (BoxDistance2(p, n.Min, n.Max) > most) continue;
                    if (n.Left < 0)
                    {
                        for (int i = n.First; i < n.First + n.Count; i++)
                        {
                            int t = _order[i];
                            Closest(p, A[t], B[t], C[t], out double x, out double y, out double z);
                            if ((p - (A[t] * x + B[t] * y + C[t] * z)).SqrMagnitude > most) continue;
                            Vec3d there = Normal(Part, Part.Triangles[t * 3]) * x + Normal(Part, Part.Triangles[t * 3 + 1]) * y + Normal(Part, Part.Triangles[t * 3 + 2]) * z;
                            if (Cosine(there, face) > least && Cosine(there, light) < apart) return true;
                        }
                        continue;
                    }
                    stack[top++] = n.Left;
                    stack[top++] = n.Right;
                }
                return false;
            }

            // One stack a thread for every search and every line (the box tree is at most a few dozen deep): a new one each
            // time made hundreds of megabytes of garbage over the tests.
            [ThreadStatic] static int[] _stack;
            static int[] Stack() => _stack ?? (_stack = new int[96]);

            int Search(Vec3d p, Vec3d facing, double within, out double distance, out double wa, out double wb, out double wc)
            {
                bool anyWay = facing.SqrMagnitude <= 0;
                double best = within == double.MaxValue ? double.MaxValue : within * within;
                int found = -1;
                wa = wb = wc = 0;
                int[] stack = Stack();
                int top = 0;
                stack[top++] = 0;
                while (top > 0)
                {
                    Node n = _nodes[stack[--top]];
                    if (BoxDistance2(p, n.Min, n.Max) >= best) continue;
                    if (n.Left < 0)
                    {
                        for (int i = n.First; i < n.First + n.Count; i++)
                        {
                            int t = _order[i];
                            if (!anyWay && Vec3d.Dot(Face[t], facing) <= 0) continue;
                            Closest(p, A[t], B[t], C[t], out double x, out double y, out double z);
                            double d2 = (p - (A[t] * x + B[t] * y + C[t] * z)).SqrMagnitude;
                            if (d2 < best) { best = d2; found = t; wa = x; wb = y; wc = z; }
                        }
                        continue;
                    }
                    Node l = _nodes[n.Left], r = _nodes[n.Right];
                    if (BoxDistance2(p, l.Min, l.Max) < BoxDistance2(p, r.Min, r.Max))
                    {
                        stack[top++] = n.Right;
                        stack[top++] = n.Left;
                    }
                    else
                    {
                        stack[top++] = n.Left;
                        stack[top++] = n.Right;
                    }
                }
                distance = found >= 0 ? Math.Sqrt(best) : double.MaxValue;
                return found;
            }

            /// <summary>
            /// Whether a point on triangle <paramref name="t"/> can be seen from outside the piece: whether any of 24 lines out
            /// of its face's side (spread over the half of the sky it faces) gets clear of the piece.
            /// </summary>
            public bool Seen(Vec3d p, int t)
            {
                Vec3d n = Face[t];
                if (n.SqrMagnitude <= 0) return true;
                Vec3d side = n.AnyPerpendicular().Normalized, up = Vec3d.Cross(n, side);
                Vec3d from = p + n * 0.0005;
                for (int i = 0; i < 24; i++)
                {
                    // A spiral over the half sphere, from nearly along the face to straight out of it.
                    double z = 0.05 + 0.95 * (i + 0.5) / 24.0, ring = Math.Sqrt(1.0 - z * z), turn = i * 2.399963229728653;
                    Vec3d way = side * (ring * Math.Cos(turn)) + up * (ring * Math.Sin(turn)) + n * z;
                    if (!Blocked(from, way, t)) return true;
                }
                return false;
            }

            bool Blocked(Vec3d from, Vec3d way, int skip)
            {
                double ix = Math.Abs(way.X) > 1e-12 ? 1.0 / way.X : 1e12, iy = Math.Abs(way.Y) > 1e-12 ? 1.0 / way.Y : 1e12, iz = Math.Abs(way.Z) > 1e-12 ? 1.0 / way.Z : 1e12;
                int[] stack = Stack();
                int top = 0;
                stack[top++] = 0;
                while (top > 0)
                {
                    Node n = _nodes[stack[--top]];
                    if (!Crosses(from, ix, iy, iz, n.Min, n.Max, _reach)) continue;
                    if (n.Left < 0)
                    {
                        for (int i = n.First; i < n.First + n.Count; i++)
                        {
                            int t = _order[i];
                            if (t != skip && Area[t] > 0 && Hits(from, way, A[t], B[t], C[t], _reach)) return true;
                        }
                        continue;
                    }
                    stack[top++] = n.Left;
                    stack[top++] = n.Right;
                }
                return false;
            }

            static bool Crosses(Vec3d o, double ix, double iy, double iz, Vec3d min, Vec3d max, double reach)
            {
                double t1 = (min.X - o.X) * ix, t2 = (max.X - o.X) * ix;
                double near = Math.Min(t1, t2), far = Math.Max(t1, t2);
                t1 = (min.Y - o.Y) * iy; t2 = (max.Y - o.Y) * iy;
                near = Math.Max(near, Math.Min(t1, t2)); far = Math.Min(far, Math.Max(t1, t2));
                t1 = (min.Z - o.Z) * iz; t2 = (max.Z - o.Z) * iz;
                near = Math.Max(near, Math.Min(t1, t2)); far = Math.Min(far, Math.Max(t1, t2));
                return far >= Math.Max(near, 0.0) && near <= reach;
            }

            /// <summary>Whether a line from <paramref name="o"/> along <paramref name="d"/> crosses a triangle within <paramref name="reach"/> (either side).</summary>
            static bool Hits(Vec3d o, Vec3d d, Vec3d a, Vec3d b, Vec3d c, double reach)
            {
                Vec3d e1 = b - a, e2 = c - a, h = Vec3d.Cross(d, e2);
                double det = Vec3d.Dot(e1, h);
                if (Math.Abs(det) < 1e-16) return false;
                double inv = 1.0 / det;
                Vec3d s = o - a;
                double u = Vec3d.Dot(s, h) * inv;
                if (u < 0 || u > 1) return false;
                Vec3d q = Vec3d.Cross(s, e1);
                double v = Vec3d.Dot(d, q) * inv;
                if (v < 0 || u + v > 1) return false;
                double t = Vec3d.Dot(e2, q) * inv;
                return t > 1e-7 && t < reach;
            }

            /// <summary>Picture units a metre on triangle <paramref name="t"/>; 0 where it is drawn in one colour.</summary>
            public double Density(int t)
            {
                if (t < 0 || Part.TexCoords == null || Area[t] <= 0) return 0;
                float[] uv = Part.TexCoords;
                int i0 = Part.Triangles[t * 3], i1 = Part.Triangles[t * 3 + 1], i2 = Part.Triangles[t * 3 + 2];
                double area = Math.Abs((uv[i1 * 2] - uv[i0 * 2]) * (uv[i2 * 2 + 1] - uv[i0 * 2 + 1]) - (uv[i2 * 2] - uv[i0 * 2]) * (uv[i1 * 2 + 1] - uv[i0 * 2 + 1])) * 0.5;
                return area > 1e-14 ? Math.Sqrt(area / Area[t]) : 0;
            }

            public void Uv(int t, double wa, double wb, double wc, out double u, out double v)
            {
                float[] uv = Part.TexCoords;
                int i0 = Part.Triangles[t * 3], i1 = Part.Triangles[t * 3 + 1], i2 = Part.Triangles[t * 3 + 2];
                u = uv[i0 * 2] * wa + uv[i1 * 2] * wb + uv[i2 * 2] * wc;
                v = uv[i0 * 2 + 1] * wa + uv[i1 * 2 + 1] * wb + uv[i2 * 2 + 1] * wc;
            }
        }

        /// <summary>
        /// A model's colour pictures as the graphics card samples them where its far copy is first shown: the mip level at
        /// which a texel of the full model is about a pixel there (the full model's typical picture size a metre), filtered
        /// in linear light and read back as stored.
        /// </summary>
        sealed class Seen
        {
            public int Down;
            int _w, _h;
            double[] _linear;

            public static Seen From(TestPicture picture, int down)
            {
                var seen = new Seen { Down = down, _w = Math.Max(1, picture.Width / down), _h = Math.Max(1, picture.Height / down) };
                seen._linear = new double[seen._w * seen._h * 3];
                var decode = new double[256];
                for (int i = 0; i < 256; i++) decode[i] = TestPicture.ToLinear(i / 255.0);
                for (int y = 0; y < seen._h; y++)
                    for (int x = 0; x < seen._w; x++)
                        for (int c = 0; c < 3; c++)
                        {
                            double sum = 0;
                            for (int yy = 0; yy < down; yy++)
                                for (int xx = 0; xx < down; xx++)
                                    sum += decode[picture.Pixels[((y * down + yy) * picture.Width + x * down + xx) * picture.Channels + c]];
                            seen._linear[(y * seen._w + x) * 3 + c] = sum / (down * down);
                        }
                return seen;
            }

            public void Sample(double u, double v, double[] into)
            {
                double x = u * _w - 0.5, y = (1.0 - v) * _h - 0.5;
                int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
                double fx = x - x0, fy = y - y0;
                for (int c = 0; c < 3; c++)
                {
                    double t00 = Texel(x0, y0, c), t10 = Texel(x0 + 1, y0, c), t01 = Texel(x0, y0 + 1, c), t11 = Texel(x0 + 1, y0 + 1, c);
                    into[c] = ToStored((t00 * (1 - fx) + t10 * fx) * (1 - fy) + (t01 * (1 - fx) + t11 * fx) * fy);
                }
            }

            double Texel(int x, int y, int c)
            {
                x = ((x % _w) + _w) % _w;
                y = ((y % _h) + _h) % _h;
                return _linear[(y * _w + x) * 3 + c];
            }

            static double ToStored(double c) => c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
        }

        static Seen SeenAt(string model)
        {
            lock (Cache)
            {
                string key = "seen:" + model;
                if (Cache.TryGetValue(key, out object known)) return (Seen)known;
                ModelFile full = Load(model);
                Assert.IsTrue(full.Textured, model + " has pictures");
                TestPicture picture = TestPicture.Read(Path.Combine(ModelsFolder(), "Textures", full.TextureSet + "_Color.png"));
                // Texels a pixel where the copy changes, from the full model's typical picture size a metre (by area).
                var densities = new List<Sample>();
                double total = 0;
                foreach (string piece in DrawnPieces(model))
                {
                    Shape shape = ShapeOf(model, piece);
                    for (int t = 0; t < shape.Count; t++)
                    {
                        double d = shape.Density(t);
                        if (d <= 0) continue;
                        densities.Add(new Sample(d, shape.Area[t]));
                        total += shape.Area[t];
                    }
                }
                double perPixel = Percentile(densities, total, 0.5) * picture.Width * PixelIn(model, null);
                int down = 1;
                while (down * 2 <= perPixel && down < 16) down *= 2;
                var seen = Seen.From(picture, down);
                Cache[key] = seen;
                return seen;
            }
        }

        // ------------------------------------------------------------------ files

        static readonly Dictionary<string, object> Cache = new Dictionary<string, object>();

        /// <summary>The models, shapes and pictures (about 22 MB) are let go once the tests here are done, not kept until the editor reloads.</summary>
        [OneTimeTearDown]
        public void LetGoOfTheModels()
        {
            lock (Cache) Cache.Clear();
        }

        static Shape ShapeOf(string id, string piece)
        {
            lock (Cache)
            {
                string key = "shape:" + id + "/" + piece;
                if (Cache.TryGetValue(key, out object known)) return (Shape)known;
                ModelPart part = Load(id).Part(piece);
                Assert.IsNotNull(part, id + " has the piece " + piece);
                var shape = new Shape(part);
                Cache[key] = shape;
                return shape;
            }
        }

        static ModelFile Load(string id)
        {
            lock (Cache)
            {
                string key = "model:" + id;
                if (Cache.TryGetValue(key, out object known)) return (ModelFile)known;
                ModelFile model = ModelFile.Parse(File.ReadAllBytes(Path.Combine(ModelsFolder(), id + ".bytes")), out string problem);
                Assert.IsNotNull(model, problem);
                Cache[key] = model;
                return model;
            }
        }

        /// <summary>The game's models, or the folder named by OA_MODELS (a trial build's, with its pictures in Textures).</summary>
        static string ModelsFolder()
        {
            string folder = Environment.GetEnvironmentVariable("OA_MODELS");
            if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder)) return folder;
            folder = Path.Combine(AssetsFolder(), "Resources", "Models");
            Assert.IsTrue(Directory.Exists(folder), "Resources/Models");
            return folder;
        }

        static string AssetsFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 12 && dir != null; i++)
            {
                foreach (string candidate in new[] { Path.Combine(dir, "unity", "Assets", "OrbitalAnte"), Path.Combine(dir, "Assets", "OrbitalAnte") })
                    if (Directory.Exists(Path.Combine(candidate, "Resources", "Models"))) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            Assert.Fail("unity/Assets/OrbitalAnte");
            return null;
        }
    }
}
