using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OrbitalAnte.Cockpit;
using OrbitalAnte.Launch;
using OrbitalAnte.Playtest;
using OrbitalAnte.Ship;

namespace OrbitalAnte.Tests
{
    /// <summary>
    /// The launch's heat shimmer (Ralph loop pass 17, 4 Dec 2026; Launch/HeatShimmer.cs, OA_Shimmer.shader and
    /// Launch/HeatShimmerFx.cs; Part B Milestone 8: "smoke, debris, heat shimmer, light, camera shake"). On the real
    /// lander's numbers and from the views it is drawn for: the shader and the C# are one sum; six steps along a line of
    /// sight add up the hot air as a fine march does; nothing in the cabin is ever bent; the view swims a few pixels,
    /// never past its dial and never torn; it shows only while the engines blast the ground where there is air, warms
    /// and cools without flicker and stops with a pause; the column it is drawn on covers the hot air from inside and
    /// out; nothing see-through is drawn before it; and the cameras are asked for the scene's copies only while it shows,
    /// never the landing camera. Plain C#.
    /// </summary>
    public class HeatShimmerTests
    {
        /// <summary>What the sky's depth reads as: the eye camera's far plane (SolarSystem.FarClip).</summary>
        const float Sky = 300000f;
        /// <summary>The near planes of the pilot's eye (Astronaut) and of the dash's cameras.</summary>
        const float EyeNear = 0.12f, CameraNear = 0.1f;
        /// <summary>The Deck's screen.</summary>
        const int Wide = 1280, High = 800;
        /// <summary>Top to bottom: the pilot's field of view (ShipConfig) and the pole cameras' (CockpitConfig).</summary>
        const float EyeFov = 80f, PoleFov = 66f;

        static HeatShimmer Hot(ShimmerRules rules = null) => Warmed(1f, rules);

        /// <summary>The shimmer held at this heat until it has settled there.</summary>
        static HeatShimmer Warmed(float heat, ShimmerRules rules = null)
        {
            var s = new HeatShimmer(rules);
            for (int i = 0; i < 600; i++) s.Tick(0.02f, heat);
            return s;
        }

        /// <summary>The quickest way from the seat to the ground, in seconds: unbuckling and stepping into the lift (about
        /// 0.8 s), then its quickest ride down the legs (1.4 s, Ship.LiftSpeedOf).</summary>
        const float QuickestWayDown = 2.2f;

        /// <summary>
        /// The most heat someone on foot can see: the engines stop once nobody is aboard (the autopilot lets go), so it is
        /// what a landing at full heat leaves by the time they can be on the ground (about a quarter).
        /// </summary>
        static float OnFootHeat() => (float)Math.Exp(-QuickestWayDown / new ShimmerRules().coolSeconds);

        /// <summary>The lander standing level on flat ground, in ship space, with the hot spot under its middle.</summary>
        static ShimmerUniforms OnThePad(HeatShimmer s) =>
            s.Uniforms(new P3(0f, ShipLayout.GroundY, 0f), P3.Up, new P3(0f, ShipLayout.EngineExitY, 0f), HeatShimmer.CabinMiddle);

        /// <summary>As the shimmer is drawn for a view: the lander <paramref name="climb"/> metres over the pad, in ship space, for that view's eye.</summary>
        static ShimmerUniforms ForView(HeatShimmer s, View v, float climb = 0f) =>
            s.Uniforms(new P3(0f, ShipLayout.GroundY - climb, 0f), P3.Up, new P3(0f, ShipLayout.EngineExitY, 0f), HeatShimmer.CabinMiddle, v.Eye);

        // ------------------------------------------------------------------ the views it is drawn for

        sealed class View
        {
            public readonly string Name;
            public readonly P3 Eye, Forward, Right, Up;
            public readonly float Fov, Near;
            public readonly bool InCabin;

            public View(string name, P3 eye, P3 lookAt, float fov, float near, bool inCabin)
            {
                Name = name; Eye = eye; Fov = fov; Near = near; InCabin = inCabin;
                Forward = (lookAt - eye).Unit();
                Right = P3.Cross(P3.Up, Forward).Unit();
                Up = P3.Cross(Forward, Right);
            }

            /// <summary>The line of sight through the middle of a pixel of the Deck's screen.</summary>
            public P3 Ray(float px, float py)
            {
                float tan = (float)Math.Tan(Fov * Math.PI / 360.0);
                float x = ((px + 0.5f) / Wide * 2f - 1f) * tan * Wide / High;
                float y = (1f - (py + 0.5f) / High * 2f) * tan;
                return (Forward + Right * x + Up * y).Unit();
            }

            public override string ToString() => Name;
        }

        static readonly P3 OnFootEye = new P3(0f, ShipLayout.GroundY + ShipLayout.EyeHeight, -14f);

        /// <summary>
        /// The pilot from the seat (eyes front, and looking out and down at the ground ahead), both pole cameras as their
        /// pictures fill the view, and someone on foot 14 m off, looking under the ship (the air lingers after a landing).
        /// </summary>
        static IEnumerable<View> Views()
        {
            P3 seat = ShipLayout.SeatedEye;
            yield return new View("the seat", seat, seat + new P3(0f, 0f, 10f), EyeFov, EyeNear, true);
            yield return new View("the seat, looking down", seat, seat + new P3(0f, -4f, 10f), EyeFov, EyeNear, true);
            for (int i = 1; i <= 2; i++)
            {
                CameraSpot spot = CameraRig.Spot(i);
                Assert.IsFalse(spot.Landing);
                yield return new View(spot.Name.ToLowerInvariant() + " camera", spot.Lens, spot.LookAt, PoleFov, CameraNear, false);
            }
            yield return new View("on foot", OnFootEye, new P3(0f, OnFootEye.Y, 0f), EyeFov, EyeNear, false);
        }

        enum Seen { Cabin, Ship, Ground, Sky }

        /// <summary>
        /// What a pixel shows and how far along its line of sight: from inside the cabin, its walls, floor and the shut
        /// hatch at the foot of the lift's well; through a window or from outside, the ship's body (a round base and
        /// cabin wall under a dome), the flat ground or the sky.
        /// </summary>
        static Seen Scene(View v, P3 dir, out float distance, float climb = 0f)
        {
            P3 eye = v.Eye;
            if (v.InCabin)
            {
                if (!ShipLayout.CabinExit(eye, dir, out float d, out _, out ShipLayout.CabinExitKind kind, out _))
                    throw new InvalidOperationException(v.Name + ": the eye is not inside the cabin");
                if (kind == ShipLayout.CabinExitKind.Shaft)
                {
                    distance = ShaftEnd(eye, dir);
                    return Seen.Cabin;
                }
                if (kind != ShipLayout.CabinExitKind.Window)
                {
                    distance = d;
                    return Seen.Cabin;
                }
            }
            else if (HitsShip(eye, dir, out float ship))
            {
                distance = ship;
                return Seen.Ship;
            }
            if (dir.Y < -1e-4f)
            {
                distance = (ShipLayout.GroundY - climb - eye.Y) / dir.Y;
                return Seen.Ground;
            }
            distance = Sky;
            return Seen.Sky;
        }

        /// <summary>Down the lift's well from the cabin: to the well's wall or to the shut hatch in the belly, whichever is first.</summary>
        static float ShaftEnd(P3 eye, P3 dir)
        {
            float toHatch = (ShipLayout.BellyY - eye.Y) / dir.Y;
            float a = dir.X * dir.X + dir.Z * dir.Z, b = eye.X * dir.X + eye.Z * dir.Z;
            float c = eye.X * eye.X + eye.Z * eye.Z - ShipLayout.ShaftRadius * ShipLayout.ShaftRadius;
            float disc = b * b - a * c;
            if (a < 1e-8f || disc <= 0f) return toHatch;
            return Math.Min(toHatch, (-b + (float)Math.Sqrt(disc)) / a);
        }

        const float HullOut = ShipLayout.CabinRadius + ShipLayout.HullThickness;

        /// <summary>The ship's body seen from outside: a round wall from the belly to the top of the cabin's wall, the belly, and a dome over it.</summary>
        static bool HitsShip(P3 eye, P3 dir, out float distance)
        {
            distance = float.MaxValue;
            float a = dir.X * dir.X + dir.Z * dir.Z, b = eye.X * dir.X + eye.Z * dir.Z, c = eye.X * eye.X + eye.Z * eye.Z - HullOut * HullOut;
            if (a > 1e-8f)
            {
                float disc = b * b - a * c;
                if (disc > 0f)
                {
                    float t = (-b - (float)Math.Sqrt(disc)) / a;
                    float y = eye.Y + dir.Y * t;
                    if (t > 0f && y >= ShipLayout.BellyY && y <= ShipLayout.WallTop) distance = t;
                }
            }
            if (dir.Y > 1e-6f)
            {
                float t = (ShipLayout.BellyY - eye.Y) / dir.Y;
                P3 p = eye + dir * t;
                if (t > 0f && p.X * p.X + p.Z * p.Z <= HullOut * HullOut) distance = Math.Min(distance, t);
            }
            float dome = ShipLayout.CeilingPeak + ShipLayout.HullThickness - ShipLayout.WallTop;
            var e = new P3(eye.X / HullOut, (eye.Y - ShipLayout.WallTop) / dome, eye.Z / HullOut);
            var d = new P3(dir.X / HullOut, dir.Y / dome, dir.Z / HullOut);
            float qa = P3.Dot(d, d), qb = P3.Dot(e, d), qc = P3.Dot(e, e) - 1f, qd = qb * qb - qa * qc;
            if (qd > 0f)
            {
                float t = (-qb - (float)Math.Sqrt(qd)) / qa;
                if (t > 0f && eye.Y + dir.Y * t >= ShipLayout.WallTop) distance = Math.Min(distance, t);
            }
            return distance < float.MaxValue;
        }

        /// <summary>The same sum as <see cref="HeatShimmer.HotAir"/>, with many more steps: what the six steps stand for.</summary>
        static float FineHotAir(in ShimmerUniforms u, P3 rel, P3 dir, float distance, float t0, float t1, int steps)
        {
            double stride = (t1 - t0) / (double)steps, sum = 0.0;
            for (int i = 0; i < steps; i++)
            {
                float t = (float)(t0 + (i + 0.5) * stride);
                double lever = 1.0 - t / (double)distance;
                sum += HeatShimmer.Density(u, rel + dir * t) * lever * lever;
            }
            return (float)(sum * stride);
        }

        static P3 Sphere(int i, int count)
        {
            double y = 1.0 - (i + 0.5) * 2.0 / count, r = Math.Sqrt(Math.Max(0.0, 1.0 - y * y)), a = i * Math.PI * (3.0 - Math.Sqrt(5.0));
            return new P3(Math.Cos(a) * r, y, Math.Sin(a) * r);
        }

        // ------------------------------------------------------------------ the sums

        /// <summary>The six numbers it is drawn with, on the real lander: the bound holds all the air hotter than a thousandth, the bells and the cabin where they are.</summary>
        [Test]
        public void OnTheLander_TheNumbersFitTheShip()
        {
            HeatShimmer s = Hot();
            ShimmerUniforms u = OnThePad(s);
            Assert.AreEqual(1f, s.Heat, 1e-3, "full heat");
            Assert.AreEqual(ShipLayout.EngineExitY - ShipLayout.GroundY, u.Bells, 1e-4, "the bells stand 3.25 m over the ground");
            Assert.AreEqual(16f * HeatShimmer.BoundSpreads, u.BoundRadius, 1e-3);
            Assert.AreEqual(4f * HeatShimmer.BoundLayers, u.BoundHeight, 1e-3);
            Assert.Greater(u.BoundHeight, u.Bells + 1f, "the whole column of exhaust is inside the bound");
            Assert.AreEqual(HeatShimmer.CabinReach * HeatShimmer.CabinReach, u.CabinReach2, 1e-4);
            Assert.AreEqual(HeatShimmer.CabinMiddle.Y - ShipLayout.GroundY, u.CabinY, 1e-4);
            Assert.AreEqual(0f, u.CabinX, 1e-6);
            Assert.AreEqual(1f, u.Up.Length, 1e-5);

            // At the bound's side and top the air is about a thousandth as hot as under the engines: nothing left out matters.
            float under = HeatShimmer.Density(u, new P3(0f, 0.01f, 0f));
            Assert.AreEqual(1f + u.CoreHeat, under, 0.02f, "the layer and the column of exhaust both at their hottest on the ground under the engines");
            Assert.Less(HeatShimmer.Density(u, new P3(u.BoundRadius, 0f, 0f)), 0.0011f);
            Assert.Less(HeatShimmer.Density(u, new P3(0f, u.BoundHeight, 0f)), 0.0011f);
            Assert.Less(HeatShimmer.Density(u, new P3(0f, u.Bells + 0.5f, 0f)), HeatShimmer.Density(u, new P3(0f, u.Bells - 0.5f, 0f)) * 0.5f,
                "the column of exhaust ends at the bells");

            // A tilted world's up is made a unit long, and bells under the spot (a ship on its side) are no height at all.
            ShimmerUniforms tilted = s.Uniforms(P3.Zero, new P3(0f, 3f, 4f), new P3(0f, 3f, 4f), P3.Zero);
            Assert.AreEqual(1f, tilted.Up.Length, 1e-5);
            Assert.AreEqual(5f, tilted.Bells, 1e-4);
            Assert.AreEqual(0f, s.Uniforms(P3.Zero, P3.Up, new P3(0f, -2f, 0f), P3.Zero).Bells, 1e-6);
            // 0.016 radians is at most 7.6 pixels of the Deck's screen from the seat (the dial's words).
            Assert.AreEqual(7.63f, HeatShimmer.Pixels(new ShimmerRules().mostAngle, EyeFov, High), 0.02f);
        }

        /// <summary>
        /// Six steps along each line of sight add up the hot air as 400 do, from every view it is drawn for: the strength
        /// of the bend never differs by more than a fiftieth of the most (under a tenth of a pixel).
        /// </summary>
        [Test]
        public void SixStepsAlongEachLine_AddUpTheHotAirAsAFineMarchDoes_FromEveryViewItIsDrawnFor()
        {
            HeatShimmer hot = Hot();
            foreach (View v in Views())
            {
                ShimmerUniforms u = ForView(hot, v);
                float worst = 0f;
                int lines = 0;
                P3 rel = v.Eye - u.Spot;
                for (int py = 5; py < High; py += 10)
                    for (int px = 5; px < Wide; px += 10)
                    {
                        P3 dir = v.Ray(px, py);
                        Scene(v, dir, out float distance);
                        if (!HeatShimmer.Stretch(u, rel, dir, v.Near, distance, out float t0, out float t1)) continue;
                        float six = HeatShimmer.Strength(HeatShimmer.HotAir(u, rel, dir, distance, t0, t1, out float centre), u.Strength, u.InvHotPath);
                        float fine = HeatShimmer.Strength(FineHotAir(u, rel, dir, distance, t0, t1, 400), u.Strength, u.InvHotPath);
                        worst = Math.Max(worst, Math.Abs(six - fine));
                        Assert.That(centre >= t0 - 1e-3f && centre <= t1 + 1e-3f, v.Name + ": the ripples are read where the hot air on the line is");
                        lines++;
                    }
                TestContext.Out.WriteLine(v.Name + ": " + lines + " lines through the hot air, the worst strength off by " + worst.ToString("0.0000", CultureInfo.InvariantCulture));
                Assert.Greater(lines, 300, v.Name + ": lines of sight through the hot air");
                Assert.Less(worst, 0.02f, v.Name);
            }
        }

        /// <summary>
        /// From the seat and from anywhere you can stand in the cabin, nothing nearer than the cabin's walls is bent (the
        /// hot air is all outside): every line that ends on a wall, the floor, the ceiling or the shut hatch is left as it
        /// is, so the console, the comforts and the lamps never swim. Lines out through the glass are bent.
        /// </summary>
        [Test]
        public void NothingInTheCabin_IsEverBent_FromTheSeatOrWhereverYouStand()
        {
            ShimmerUniforms u = OnThePad(Hot());
            var eyes = new List<P3> { ShipLayout.SeatedEye };
            float[,] standing = { { 0f, 0f }, { 1.2f, 0.4f }, { -1.6f, -0.6f }, { 0.5f, -1.7f }, { -0.4f, 1.8f }, { 1.9f, 0f }, { 0f, -1.9f } };
            for (int i = 0; i < standing.GetLength(0); i++) eyes.Add(new P3(standing[i, 0], ShipLayout.EyeHeight, standing[i, 1]));
            int walls = 0, glass = 0, bentThroughGlass = 0;
            foreach (P3 eye in eyes)
            {
                Assert.IsTrue(ShipLayout.InsideCabin(eye), "standing in the cabin: " + eye);
                for (int i = 0; i < 2500; i++)
                {
                    P3 dir = Sphere(i, 2500);
                    Assert.IsTrue(ShipLayout.CabinExit(eye, dir, out float d, out _, out ShipLayout.CabinExitKind kind, out _));
                    if (kind == ShipLayout.CabinExitKind.Window)
                    {
                        glass++;
                        float outside = dir.Y < -1e-4f ? (ShipLayout.GroundY - eye.Y) / dir.Y : Sky;
                        if (HeatShimmer.Bend(u, eye, dir, EyeNear, outside, out _, out _)) bentThroughGlass++;
                        continue;
                    }
                    float distance = kind == ShipLayout.CabinExitKind.Shaft ? ShaftEnd(eye, dir) : d;
                    Assert.IsFalse(HeatShimmer.Stretch(u, eye - u.Spot, dir, EyeNear, distance, out _, out _),
                        "the cabin is bent: from " + eye + " toward " + dir + " (" + kind + " at " + distance.ToString("0.00", CultureInfo.InvariantCulture) + " m)");
                    Assert.IsFalse(HeatShimmer.Bend(u, eye, dir, EyeNear, distance, out _, out _));
                    walls++;
                }
            }
            TestContext.Out.WriteLine(walls + " lines ended in the cabin, " + glass + " went out through the glass, " + bentThroughGlass + " of them bent");
            Assert.Greater(walls, 10000);
            Assert.Greater(bentThroughGlass, 100, "the hot air outside the windows does bend the view");
        }

        /// <summary>
        /// At full heat with the ship standing on the pad (never seen: by the time the heat is up the ship is climbing,
        /// see <see cref="AtARealLiftOff_TheSeatSeesItAsTheShipLeaves_AndItIsDrawnOnlyWhileItCanBeSeen"/>) the view swims a
        /// few pixels on the Deck's screen, never more than its dial: four or five from the seat (the front window's
        /// horizon and ground), and from a pole camera (it films the hot air round the legs) and on foot (looking under
        /// the ship, through the exhaust) about as much, those views standing in the hot air being held to their share.
        /// </summary>
        [Test]
        public void AtFullHeat_TheViewSwimsAFewPixels_NeverMoreThanItsDial()
        {
            HeatShimmer s = Hot();
            var most = new Dictionary<string, float>();
            foreach (View v in Views())
            {
                ShimmerUniforms u = ForView(s, v);
                float limit = u.MostAngle * s.Heat;
                Assert.AreEqual(v.InCabin ? s.Rules.mostAngle : s.Rules.mostAngle * s.Rules.outsideShare, u.MostAngle, 1e-6, v.Name + ": its share of the most");
                float largest = 0f;
                for (int py = 2; py < High; py += 4)
                    for (int px = 2; px < Wide; px += 4)
                    {
                        P3 dir = v.Ray(px, py);
                        Scene(v, dir, out float distance);
                        if (!HeatShimmer.Bend(u, v.Eye, dir, v.Near, distance, out float across, out float upward)) continue;
                        float bend = (float)Math.Sqrt(across * across + upward * upward);
                        Assert.LessOrEqual(bend, limit * 1.0001f, v.Name + ": past the dial");
                        largest = Math.Max(largest, bend);
                    }
                most[v.Name] = HeatShimmer.Pixels(largest, v.Fov, High);
                TestContext.Out.WriteLine(v.Name + ": the most a pixel moves is " + most[v.Name].ToString("0.00", CultureInfo.InvariantCulture) + " px");
            }
            Assert.That(most["the seat"], Is.InRange(3f, 6f), "from the seat the horizon swims a few pixels, never a smear");
            Assert.That(most["the seat, looking down"], Is.InRange(3f, 6f));
            Assert.That(most["left pole camera"], Is.InRange(3f, 6f), "a pole camera shows it plainly, held to about what the seat sees");
            Assert.That(most["right pole camera"], Is.InRange(3f, 6f));
            Assert.That(most["on foot"], Is.InRange(3f, 6f));
        }

        /// <summary>
        /// Neighbouring pixels on the same surface bend alike: the picture is stretched and squeezed, never folded over
        /// (a pixel never moves a pixel further than its neighbour), so it swims and never tears or sparkles. Looking
        /// along the ground from a standing eye (the hardest case: each row of ground is metres further than the last;
        /// on foot it is only ever seen as the air cools after a landing) the ripples are read in the air near the eye,
        /// not at the ground, so the rows swim together.
        /// </summary>
        [Test]
        public void NeighbouringPixels_BendAlike_SoThePictureSwimsAndNeverTears()
        {
            HeatShimmer hot = Hot();
            HeatShimmer tail = Warmed(OnFootHeat());
            foreach (View v in Views())
            {
                // On foot sees only what a landing leaves (OnFootHeat); the ship's own views see it at full heat.
                ShimmerUniforms u = ForView(v.Name == "on foot" ? tail : hot, v);
                float worst = 0f;
                int pairs = 0;
                float perRadian = HeatShimmer.Pixels(1f, v.Fov, High);
                for (int py = 3; py < High - 1; py += 6)
                    for (int px = 3; px < Wide - 1; px += 6)
                    {
                        P3 dir = v.Ray(px, py);
                        Seen here = Scene(v, dir, out float distance);
                        if (here == Seen.Cabin) continue;
                        HeatShimmer.Bend(u, v.Eye, dir, v.Near, distance, out float ax, out float ay);
                        for (int k = 0; k < 2; k++)
                        {
                            P3 next = v.Ray(px + (k == 0 ? 1 : 0), py + (k == 1 ? 1 : 0));
                            Seen there = Scene(v, next, out float nextDistance);
                            if (there != here || Math.Abs(nextDistance - distance) > 0.05f * distance) continue;
                            HeatShimmer.Bend(u, v.Eye, next, v.Near, nextDistance, out float bx, out float by);
                            float apart = (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by)) * perRadian;
                            worst = Math.Max(worst, apart);
                            pairs++;
                        }
                    }
                TestContext.Out.WriteLine(v.Name + ": " + pairs + " pairs, neighbours' bends at most " + worst.ToString("0.000", CultureInfo.InvariantCulture) + " px apart");
                Assert.Greater(pairs, 1000);
                Assert.Less(worst, 1f, v.Name + ": the picture folds over");
                // The picture only ever stretches a little.
                Assert.Less(worst, v.Name == "on foot" ? 0.5f : 0.25f, v.Name);
            }
        }

        /// <summary>A bent line that lands on something nearer than the pixel's own surface takes nothing from it: a near edge (a leg, the console) is never smeared over what lies behind it.</summary>
        [Test]
        public void ABentLine_NeverTakesColourFromSomethingNearer()
        {
            Assert.IsFalse(HeatShimmer.TakesFrom(30f, 4f), "a leg in front of far ground");
            Assert.IsFalse(HeatShimmer.TakesFrom(10f, 8.19f));
            Assert.IsTrue(HeatShimmer.TakesFrom(10f, 8.21f), "the same surface a little nearer, as on sloping ground");
            Assert.IsTrue(HeatShimmer.TakesFrom(10f, 10f));
            Assert.IsTrue(HeatShimmer.TakesFrom(30f, Sky), "further is always fine: the sky over a hill's edge");
            Assert.IsTrue(HeatShimmer.TakesFrom(Sky, Sky));
            Assert.IsTrue(HeatShimmer.TakesFrom(0.25f, 0f), "nothing is refused within a few centimetres of the eye");
        }

        /// <summary>With no heat nothing is bent anywhere, and the pixels it leaves alone it never even marches.</summary>
        [Test]
        public void WithNoHeat_NothingIsBent()
        {
            var s = new HeatShimmer();
            ShimmerUniforms u = OnThePad(s);
            Assert.AreEqual(0f, u.Strength);
            foreach (View v in Views())
            {
                Assert.AreEqual(0f, Estimate(v, ForView(s, v)), v.Name);
                for (int py = 5; py < High; py += 20)
                    for (int px = 5; px < Wide; px += 20)
                    {
                        P3 dir = v.Ray(px, py);
                        Scene(v, dir, out float distance);
                        Assert.IsFalse(HeatShimmer.Bend(u, v.Eye, dir, v.Near, distance, out float x, out float y), v.Name);
                        Assert.AreEqual(0f, x);
                        Assert.AreEqual(0f, y);
                    }
            }
        }

        // ------------------------------------------------------------------ heat over time

        [Test]
        public void TheHeat_BuildsInWarmSeconds_AndLingersForCoolSeconds()
        {
            var rules = new ShimmerRules();
            var s = new HeatShimmer(rules);
            for (int i = 0; i < 15; i++) s.Tick(0.02f, 1f);
            Assert.AreEqual(rules.warmSeconds, 0.3f, 1e-6, "the dial as written");
            Assert.AreEqual(1f - Math.Exp(-1.0), s.Heat, 0.005, "two thirds of the way in warmSeconds");
            s = Hot(rules);
            for (int i = 0; i < 80; i++) s.Tick(0.02f, 0f);
            Assert.AreEqual(Math.Exp(-1.0), s.Heat, 0.005, "a third left after coolSeconds");
            for (int i = 0; i < 2000 && s.Heat > 0f; i++) s.Tick(0.02f, 0f);
            Assert.AreEqual(0f, s.Heat, "it comes to nothing, so the cameras are given back");
            Assert.IsFalse(s.Showing);
            Assert.AreEqual(0f, s.Scroll);
        }

        [Test]
        public void ItShowsFromOneHeat_AndHidesOnlyBelowALowerOne_SoItNeverFlickers()
        {
            var rules = new ShimmerRules();
            Assert.Less(rules.hideBelow, rules.showFrom);
            var s = new HeatShimmer(rules);
            int changes = 0;
            bool was = false;
            float hiddenAt = -1f;
            // The engines' heat wobbling round where it turns on (a hover at the edge of the ground's reach), at 60 frames a second.
            for (int i = 0; i < 3600; i++)
            {
                float target = 0.026f + 0.012f * (float)Math.Sin(i * 0.37) + 0.006f * (float)Math.Sin(i * 1.71);
                s.Tick(1f / 60f, target);
                if (s.Showing != was)
                {
                    changes++;
                    was = s.Showing;
                    if (!was) hiddenAt = s.Heat;
                }
                if (s.Showing) Assert.GreaterOrEqual(s.Heat, rules.hideBelow);
            }
            Assert.LessOrEqual(changes, 1, "it came on once and stayed");
            Assert.AreEqual(-1f, hiddenAt);
        }

        [Test]
        public void APause_ChangesNothing()
        {
            HeatShimmer s = Hot();
            float heat = s.Heat, scroll = s.Scroll, fine = s.FineScroll;
            s.Tick(0f, 0f);
            s.Tick(-0.5f, 1f);
            Assert.AreEqual(heat, s.Heat);
            Assert.AreEqual(scroll, s.Scroll);
            Assert.AreEqual(fine, s.FineScroll);
            Assert.IsTrue(s.Showing);
            Assert.AreEqual(0f, s.FollowShare(0f), "the hot spot stays put too");
        }

        [Test]
        public void TheRipplesRise_OnlyWhileItShows_TheFineOnesFaster()
        {
            var rules = new ShimmerRules();
            var s = new HeatShimmer(rules);
            s.Tick(0.02f, 0.001f);
            Assert.IsFalse(s.Showing);
            Assert.AreEqual(0f, s.Scroll);
            s = Hot(rules);
            float before = s.Scroll, fineBefore = s.FineScroll;
            s.Tick(0.5f, 1f);
            Assert.AreEqual(rules.rise * 0.5f, s.Scroll - before, 1e-3);
            Assert.AreEqual(rules.fineRise * 0.5f, s.FineScroll - fineBefore, 1e-3);
            Assert.Greater(rules.fineRise, rules.rise, "the two never move as one, so the air seems to boil");
            Assert.Greater(rules.eddy, rules.fineEddy);
            // At 30 frames a second neither moves more than a quarter of its own size in a frame: they boil, never step.
            Assert.LessOrEqual(rules.fineRise / rules.fineEddy / 30f, 0.25f, "the fine ripples");
            Assert.LessOrEqual(rules.rise / rules.eddy / 30f, 0.25f, "the big ripples");
        }

        /// <summary>
        /// No two showings ripple alike: each starts its ripples where the game scatters them as it begins to show (Unity's
        /// random, handed in), so a lift-off after a restart from the same pad never repeats the last; between showings
        /// they are put back, and the moment it begins is said once.
        /// </summary>
        [Test]
        public void NoTwoShowings_RippleAlike()
        {
            var s = new HeatShimmer();
            int began = 0;
            for (int i = 0; i < 30; i++)
            {
                s.Tick(0.02f, 1f);
                if (s.JustShown) began++;
            }
            Assert.AreEqual(1, began, "it began once");
            s.Scatter(0.25f, 0.8f);
            Assert.AreEqual(0.25f * HeatShimmer.ScatterMetres, s.Scroll, 1e-3);
            Assert.AreEqual(0.8f * HeatShimmer.ScatterMetres, s.FineScroll, 1e-3);
            s.Scatter(-3f, 9f);
            Assert.AreEqual(0f, s.Scroll);
            Assert.AreEqual(HeatShimmer.ScatterMetres, s.FineScroll, 1e-3, "kept to the range");

            // The same place in the same air, scattered two ways, ripples two ways.
            var a = new HeatShimmer();
            var b = new HeatShimmer();
            for (int i = 0; i < 30; i++)
            {
                a.Tick(0.02f, 1f);
                b.Tick(0.02f, 1f);
            }
            a.Scatter(0.1f, 0.6f);
            b.Scatter(0.7f, 0.2f);
            ShimmerUniforms ua = OnThePad(a), ub = OnThePad(b);
            int differ = 0;
            for (int k = 0; k < 20; k++)
            {
                var q = new P3(k * 0.7f - 7f, 1f + k * 0.1f, 3f - k * 0.3f);
                HeatShimmer.Ripple(ua, q, out float ax, out float ay);
                HeatShimmer.Ripple(ub, q, out float bx, out float by);
                if (Math.Abs(ax - bx) + Math.Abs(ay - by) > 0.05f) differ++;
            }
            Assert.Greater(differ, 15, "two showings over the same pad ripple differently");

            // Once it hides the ripples are put back, and the next showing is a new beginning.
            for (int i = 0; i < 600 && a.Showing; i++) a.Tick(0.02f, 0f);
            Assert.IsFalse(a.Showing);
            Assert.AreEqual(0f, a.Scroll);
            bool again = false;
            for (int i = 0; i < 30; i++)
            {
                a.Tick(0.02f, 1f);
                again |= a.JustShown;
            }
            Assert.IsTrue(again);
            a.Tick(0f, 1f);
            Assert.IsFalse(a.JustShown, "said on the tick it began only");
        }

        [Test]
        public void TheHotSpot_FollowsTheGround_OnlyWhileTheEnginesHeatIt()
        {
            var rules = new ShimmerRules();
            var s = new HeatShimmer(rules);
            Assert.AreEqual(1f - Math.Exp(-1.0), s.FollowShare(rules.followSeconds), 1e-5);
            Assert.IsTrue(s.Heating(0.5f));
            Assert.IsFalse(s.Heating(rules.hideBelow), "cooling air stays where it was left");
            Assert.IsFalse(s.Heating(0f));
        }

        /// <summary>
        /// On the real launch rules: it shows within moments of the engines blasting the pad where there is air, and is
        /// gone a few seconds after the ship climbs past the ground's reach; on the Moon, with no air, never.
        /// </summary>
        [Test]
        public void ItShows_AsTheEnginesBlastTheGroundWhereThereIsAir_AndIsGoneOnceTheShipIsWellUp()
        {
            foreach (float air in new[] { 1f, 0f })
            {
                var launch = new LaunchModel();
                var s = new HeatShimmer();
                float height = 0f, firstShown = -1f, leftReach = -1f, lastShown = -1f, most = 0f;
                const float dt = 1f / 60f;
                for (int i = 0; i < 60 * 40; i++)
                {
                    float t = i * dt;
                    launch.Tick(dt, 1f, false, height <= 0f, height, air, 1f);
                    if (launch.State == EngineState.Running) height += 8f * dt;
                    s.Tick(dt, launch.Shimmer);
                    most = Math.Max(most, s.Heat);
                    if (s.Showing)
                    {
                        if (firstShown < 0f) firstShown = t;
                        lastShown = t;
                    }
                    if (leftReach < 0f && height > launch.Rules.groundEffectHeight) leftReach = t;
                }
                if (air <= 0f)
                {
                    Assert.AreEqual(-1f, firstShown, "no air on the Moon: no shimmer");
                    continue;
                }
                TestContext.Out.WriteLine("Earth: shown from " + firstShown.ToString("0.00", CultureInfo.InvariantCulture) + " s, most heat "
                                          + most.ToString("0.00", CultureInfo.InvariantCulture) + ", gone " + (lastShown - leftReach).ToString("0.0", CultureInfo.InvariantCulture)
                                          + " s after passing " + launch.Rules.groundEffectHeight + " m");
                Assert.That(firstShown, Is.InRange(0f, 0.3f), "as the engines light on the pad");
                Assert.Greater(most, 0.5f);
                Assert.Greater(leftReach, 0f);
                Assert.Less(lastShown - leftReach, 6f, "gone a few seconds after the ship is well up");
            }
        }

        // ------------------------------------------------------------------ a real lift-off, and drawn only while it can be seen

        /// <summary>The craft's push and Earth's pull on a real lift-off (TestCraftConfig.thrust; no drag).</summary>
        const float Thrust = 30f, Gravity = 9.8f;

        /// <summary>What one view shows of the shimmer at a moment: the most a pixel really moves, the game's estimate, and whether it is drawn.</summary>
        struct Sample
        {
            public float Time, Climb, Heat, Moved, Estimate;
            public bool Drawn;
        }

        /// <summary>The most any pixel of the view moves, in pixels, looking at every <paramref name="every"/>th pixel of the Deck's screen.</summary>
        static float MostMoved(View v, in ShimmerUniforms u, float climb, int every)
        {
            if (u.Strength < HeatShimmer.Faintest) return 0f;
            float largest = 0f;
            for (int py = every / 2; py < High; py += every)
                for (int px = every / 2; px < Wide; px += every)
                {
                    P3 dir = v.Ray(px, py);
                    Scene(v, dir, out float distance, climb);
                    if (!HeatShimmer.Bend(u, v.Eye, dir, v.Near, distance, out float across, out float upward)) continue;
                    largest = Math.Max(largest, (float)Math.Sqrt(across * across + upward * upward));
                }
            return HeatShimmer.Pixels(largest, v.Fov, High);
        }

        /// <summary>The game's estimate for a view (the ship stands level here, so its up is +Y; from the seat only lines the glass shows count).</summary>
        static float Estimate(View v, in ShimmerUniforms u) =>
            HeatShimmer.MostPixels(u, v.Eye, v.Forward, v.Right, v.Up, v.Fov, (float)Wide / High, v.Near, High, P3.Up, HeatShimmer.Downmost(v.Eye));

        /// <summary>
        /// A real lift-off from the pad, as one view sees it: the engines' build-up (LaunchModel), then the ship's climb at
        /// the craft's full push against Earth's pull, the shimmer's heat following. Every tenth of a second: the most a
        /// pixel really moves (every 16th pixel), the game's estimate, and whether it is drawn (judged ten times a second,
        /// as HeatShimmerFx does).
        /// </summary>
        static List<Sample> LiftOff(View v, float air, float seconds = 10f)
        {
            var launch = new LaunchModel();
            var s = new HeatShimmer();
            var samples = new List<Sample>();
            float climb = 0f, speed = 0f;
            const float dt = 1f / 60f;
            int steps = (int)(seconds * 60f);
            for (int i = 1; i <= steps; i++)
            {
                launch.Tick(dt, 1f, false, climb <= 0f, climb, air, 1f);
                if (launch.State == EngineState.Running)
                {
                    speed += (Thrust - Gravity) * dt;
                    climb += speed * dt;
                }
                s.Tick(dt, launch.Shimmer);
                if (i % 6 != 0) continue;
                ShimmerUniforms u = ForView(s, v, climb);
                float estimate = Estimate(v, u);
                samples.Add(new Sample { Time = i * dt, Climb = climb, Heat = s.Heat, Moved = MostMoved(v, u, climb, 16), Estimate = estimate, Drawn = s.Judge(estimate, false) });
            }
            return samples;
        }

        static View ViewNamed(string name)
        {
            foreach (View v in Views()) if (v.Name == name) return v;
            throw new InvalidOperationException(name);
        }

        static string F(float x) => x.ToString("0.00", CultureInfo.InvariantCulture);

        /// <summary>
        /// At a real lift-off on Earth the seat sees it (Part B Milestone 8: "heat shimmer" in a launch that "feels
        /// intense"): the horizon through the front window swims two or three pixels as the ship leaves the pad, for more
        /// than a second over three quarters of a pixel; then the ship climbs out of the hot air and it is gone. It is
        /// drawn whenever a pixel visibly moves, and not long after none can (the game's estimate errs large, never
        /// small). A pole camera sees about as much; on Mars, with its thin air, less; on the Moon nothing at all. Every
        /// figure is printed, for the report: none of it has been seen in Unity.
        /// </summary>
        [Test]
        public void AtARealLiftOff_TheSeatSeesItAsTheShipLeaves_AndItIsDrawnOnlyWhileItCanBeSeen()
        {
            var peaks = new Dictionary<string, float>();
            string[] views = { "the seat", "left pole camera", "the seat", "the seat" };
            float[] airs = { 1f, 1f, 0.65f, 0f };
            string[] worlds = { "Earth", "Earth", "Mars", "the Moon" };
            for (int w = 0; w < views.Length; w++)
            {
                string view = views[w], world = worlds[w];
                float air = airs[w];
                View v = ViewNamed(view);
                List<Sample> samples = LiftOff(v, air);
                float peak = 0f, peakAt = 0f, peakClimb = 0f, over = 0f, drawn = 0f, seen = 0f, firstDrawn = -1f, lastDrawn = -1f;
                int missed = 0;
                foreach (Sample x in samples)
                {
                    if (x.Moved > peak)
                    {
                        peak = x.Moved;
                        peakAt = x.Time;
                        peakClimb = x.Climb;
                    }
                    if (x.Moved >= 0.75f) over += 0.1f;
                    if (x.Moved >= 0.2f) seen += 0.1f;
                    if (x.Drawn)
                    {
                        drawn += 0.1f;
                        if (firstDrawn < 0f) firstDrawn = x.Time;
                        lastDrawn = x.Time;
                    }
                    // A visible bend not drawn: only ever the tenth of a second it takes to be judged.
                    if (x.Moved >= new ShimmerRules().showPixels && !x.Drawn) missed++;
                    Assert.GreaterOrEqual(x.Estimate, x.Moved * 0.9f - 0.05f, view + " on " + world + " at " + F(x.Time) + " s: the estimate is never much under what a pixel really moves");
                }
                peaks[view + " " + world] = peak;
                TestContext.Out.WriteLine(view + " on " + world + ": at most " + F(peak) + " px, " + F(peakAt) + " s after the engines lit and "
                                          + F(peakClimb) + " m up; over 0.75 px for " + F(over) + " s; a pixel moves 0.2 px or more for " + F(seen)
                                          + " s; drawn for " + F(drawn) + " s (from " + F(firstDrawn) + " s to " + F(lastDrawn) + " s); visible but not drawn in "
                                          + missed + " tenths");
                if (air <= 0f)
                {
                    Assert.AreEqual(0f, peak, "no air on the Moon: nothing bends");
                    Assert.AreEqual(0f, drawn, "and nothing is drawn");
                    continue;
                }
                Assert.LessOrEqual(missed, 1, view + " on " + world + ": drawn whenever a pixel visibly moves");
                Assert.LessOrEqual(drawn, seen + 1.5f, view + " on " + world + ": not drawn long after nothing can be seen");
            }
            Assert.That(peaks["the seat Earth"], Is.InRange(1.8f, 4f), "the seat sees it: two or three pixels as the ship leaves the pad");
            Assert.That(peaks["left pole camera Earth"], Is.InRange(1.5f, 5f), "a pole camera about as much");
            Assert.LessOrEqual(peaks["the seat Mars"], peaks["the seat Earth"] * 0.7f, "thin air, less");
        }

        /// <summary>
        /// The seat sees it for more than a second over three quarters of a pixel at a real Earth lift-off: the build-up
        /// heats the ground while the cabin is still in the hot air (warmSeconds), and the pixel is not lost in the shake
        /// that comes with the ship being let go.
        /// </summary>
        [Test]
        public void AtARealLiftOff_TheSeatSeesItForMoreThanASecond()
        {
            List<Sample> samples = LiftOff(ViewNamed("the seat"), 1f, 6f);
            float over = 0f;
            foreach (Sample x in samples) if (x.Moved >= 0.75f) over += 0.1f;
            Assert.GreaterOrEqual(over, 1.0f);
        }

        /// <summary>
        /// Hovering a few metres over the pad (setting down) at the push that holds the ship up, the seat sees it too: the
        /// heat of a landing is about a quarter of a lift-off's.
        /// </summary>
        [Test]
        public void HoveringOverThePad_TheSeatSeesItToo()
        {
            var launch = new LaunchModel();
            var s = new HeatShimmer();
            const float dt = 1f / 60f, hover = 3f;
            float up = Gravity / Thrust;
            for (int i = 0; i < 300; i++)
            {
                launch.Tick(dt, up, false, false, hover, 1f, 1f);
                s.Tick(dt, launch.Shimmer);
            }
            View v = ViewNamed("the seat");
            ShimmerUniforms u = ForView(s, v, hover);
            float moved = MostMoved(v, u, hover, 16);
            TestContext.Out.WriteLine("hovering " + hover + " m over the pad: heat " + F(s.Heat) + ", at most " + F(moved) + " px from the seat");
            Assert.That(s.Heat, Is.InRange(0.15f, 0.35f));
            Assert.GreaterOrEqual(moved, new ShimmerRules().showPixels, "a landing shows it");
            Assert.IsTrue(s.Judge(Estimate(v, u), true), "and it is drawn");
        }

        /// <summary>
        /// From the seat no line of sight leaves the cabin through its glass further under the ship's level than
        /// <see cref="HeatShimmer.SeatDownmost"/>, and the figure is no looser than it needs to be (within five degrees of
        /// the steepest such line): the estimate lifts only lines that end inside the cabin. Anywhere else in the
        /// cabin every line counts.
        /// </summary>
        [Test]
        public void FromTheSeat_NoLineThroughTheGlass_PointsFurtherDownThanSeatDownmost()
        {
            float r = HeatShimmer.SeatReach * 0.99f;
            P3 seat = ShipLayout.SeatedEye;
            P3[] eyes =
            {
                seat, seat + new P3(r, 0f, 0f), seat + new P3(-r, 0f, 0f), seat + new P3(0f, r, 0f),
                seat + new P3(0f, -r, 0f), seat + new P3(0f, 0f, r), seat + new P3(0f, 0f, -r),
            };
            float steepest = 0f;
            int through = 0;
            foreach (P3 eye in eyes)
            {
                Assert.AreEqual(HeatShimmer.SeatDownmost, HeatShimmer.Downmost(eye));
                for (float yaw = -180f; yaw < 180f; yaw += 3f)
                    for (float pitch = -30f; pitch <= -4f; pitch += 0.25f)
                    {
                        double a = yaw * Math.PI / 180.0, b = pitch * Math.PI / 180.0;
                        var dir = new P3((float)(Math.Sin(a) * Math.Cos(b)), (float)Math.Sin(b), (float)(Math.Cos(a) * Math.Cos(b)));
                        Assert.IsTrue(ShipLayout.CabinExit(eye, dir, out _, out _, out ShipLayout.CabinExitKind kind, out _), "the seat's eye is in the cabin");
                        if (kind != ShipLayout.CabinExitKind.Window) continue;
                        through++;
                        steepest = Math.Min(steepest, dir.Y);
                    }
            }
            TestContext.Out.WriteLine(through + " lines leave through the glass; the steepest " +
                                      (Math.Asin(-steepest) * 180.0 / Math.PI).ToString("0.0", CultureInfo.InvariantCulture) + " degrees down; lifted from " +
                                      (Math.Asin(HeatShimmer.SeatDownmost) * 180.0 / Math.PI).ToString("0.0", CultureInfo.InvariantCulture));
            Assert.Greater(through, 100, "the seat sees out and down");
            Assert.Greater(steepest, -HeatShimmer.SeatDownmost, "a line the glass shows that the estimate would lift");
            Assert.Less(steepest, -HeatShimmer.SeatDownmost + 0.09f, "no looser than it needs to be");
            Assert.AreEqual(1f, HeatShimmer.Downmost(seat + new P3(0f, 0.3f, 0f)), "standing up from the seat");
            Assert.AreEqual(1f, HeatShimmer.Downmost(new P3(0f, ShipLayout.EyeHeight, 0f)), "standing over the lift's well");
            Assert.AreEqual(1f, HeatShimmer.Downmost(CameraRig.Spot(1).Lens), "a pole camera");
        }

        /// <summary>
        /// The game's estimate of the most a pixel moves (MostPixels, 30 lines) is never much under what any pixel of the
        /// picture really moves, from every view it is drawn for, on the pad and climbing; and from outside the cabin, where
        /// it sees what the camera sees, never far over it.
        /// </summary>
        [Test]
        public void TheEstimate_IsNeverMuchUnderWhatAnyPixelMoves_AndFromOutsideNotFarOver()
        {
            HeatShimmer s = Hot();
            foreach (View v in Views())
                foreach (float climb in new[] { 0f, 2f, 6f, 12f, 25f })
                {
                    ShimmerUniforms u = ForView(s, v, climb);
                    float moved = MostMoved(v, u, climb, 8), estimate = Estimate(v, u);
                    TestContext.Out.WriteLine(v.Name + ", " + climb + " m up: moves " + F(moved) + " px, estimated " + F(estimate) + " px");
                    Assert.GreaterOrEqual(estimate, moved * 0.9f - 0.05f, v.Name + ", " + climb + " m up");
                    if (!v.InCabin) Assert.LessOrEqual(estimate, moved * 1.6f + 0.3f, v.Name + ", " + climb + " m up: not far over");
                    else Assert.LessOrEqual(estimate, moved * 2.5f + 0.5f, v.Name + ", " + climb + " m up: a line from the cabin is taken on through its wall");
                }
        }

        /// <summary>
        /// It is drawn for a camera from showPixels and until under hidePixels, so it never flickers; a new camera is judged
        /// afresh; nothing is drawn while it does not show, and a showing that ends forgets its judgement.
        /// </summary>
        [Test]
        public void ItIsDrawnForACamera_FromHalfAPixel_UntilUnderAThird_AndANewCameraIsJudgedAfresh()
        {
            var rules = new ShimmerRules();
            Assert.Less(rules.hidePixels, rules.showPixels);
            Assert.AreEqual(0.5f, rules.showPixels);
            Assert.AreEqual(0.3f, rules.hidePixels);
            var s = new HeatShimmer(rules);
            Assert.IsFalse(s.Judge(5f, false), "not showing: never drawn");
            for (int i = 0; i < 30; i++) s.Tick(0.02f, 1f);
            Assert.IsTrue(s.Showing);
            Assert.IsFalse(s.Judge(0.4f, false));
            Assert.IsTrue(s.Judge(0.5f, false));
            Assert.IsTrue(s.Judge(0.31f, false), "kept until under hidePixels");
            Assert.IsFalse(s.Judge(0.29f, false));
            Assert.IsFalse(s.Judge(0.45f, false), "and needs showPixels again");
            Assert.IsTrue(s.Judge(0.6f, false));
            Assert.IsFalse(s.Judge(0.4f, true), "a new camera is judged afresh");
            Assert.IsTrue(s.Judge(0.7f, true));
            for (int i = 0; i < 2000 && s.Showing; i++) s.Tick(0.02f, 0f);
            Assert.IsFalse(s.Seen, "a showing that ends forgets its judgement");
            for (int i = 0; i < 30; i++) s.Tick(0.02f, 1f);
            Assert.IsFalse(s.Judge(0.4f, false), "a new showing needs showPixels");
        }

        /// <summary>
        /// From inside the cabin the bend can reach the whole dial; from outside it (a pole camera, someone on foot) only
        /// its share, because those views stand in the hot air and look through the exhaust.
        /// </summary>
        [Test]
        public void OutsideTheCabin_TheBendIsHeldToItsShare()
        {
            var rules = new ShimmerRules();
            Assert.That(rules.outsideShare, Is.InRange(0.4f, 0.8f));
            var s = new HeatShimmer(rules);
            P3 cabin = HeatShimmer.CabinMiddle;
            Assert.AreEqual(1f, s.AngleShare(ShipLayout.SeatedEye, cabin));
            foreach (View v in Views()) Assert.AreEqual(v.InCabin ? 1f : rules.outsideShare, s.AngleShare(v.Eye, cabin), 1e-6, v.Name);
            Assert.AreEqual(rules.outsideShare, s.AngleShare(cabin + new P3(0f, 0f, HeatShimmer.CabinReach + 0.01f), cabin), 1e-6);
            Assert.AreEqual(1f, s.AngleShare(cabin + new P3(0f, 0f, HeatShimmer.CabinReach - 0.01f), cabin));
        }

        // ------------------------------------------------------------------ the mesh

        [Test]
        public void TheColumn_IsClosed_FacesOut_AndHoldsTheWholeRoundColumn()
        {
            HeatShimmer.Column(24, out P3[] corners, out int[] triangles);
            Assert.AreEqual(24 * 2 + 2, corners.Length);
            Assert.AreEqual(24 * 12, triangles.Length);
            var edges = new HashSet<long>();
            var middle = new P3(0f, 0.5f, 0f);
            for (int k = 0; k < triangles.Length; k += 3)
            {
                int a = triangles[k], b = triangles[k + 1], c = triangles[k + 2];
                P3 n = P3.Cross(corners[b] - corners[a], corners[c] - corners[a]);
                P3 centroid = (corners[a] + corners[b] + corners[c]) * (1f / 3f);
                Assert.Greater(n.Length, 1e-4f, "no flat triangle");
                Assert.Greater(P3.Dot(n, centroid - middle), 0f, "faces out, so culling front faces leaves the far side");
                Assert.IsTrue(edges.Add(a * 1000L + b) && edges.Add(b * 1000L + c) && edges.Add(c * 1000L + a), "each edge once each way");
            }
            foreach (long edge in edges) Assert.IsTrue(edges.Contains(edge % 1000 * 1000 + edge / 1000), "closed: every edge is shared");
            for (int i = 0; i < 24; i++)
            {
                P3 side = (corners[i] + corners[(i + 1) % 24]) * 0.5f;
                Assert.GreaterOrEqual(Math.Sqrt(side.X * side.X + side.Z * side.Z), 0.99999, "the round column is inside the mesh");
                Assert.AreEqual(0f, corners[i].Y);
                Assert.AreEqual(1f, corners[24 + i].Y);
            }
        }

        // ------------------------------------------------------------------ the shader is the same sum

        static string RepoPath(params string[] path)
        {
            string tail = Path.Combine(path);
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int up = 0; up < 10 && dir != null; up++)
            {
                foreach (string head in new[] { Path.Combine("unity", "Assets", "OrbitalAnte"), Path.Combine("Assets", "OrbitalAnte") })
                {
                    string candidate = Path.Combine(dir, head, tail);
                    if (File.Exists(candidate) || Directory.Exists(candidate)) return candidate;
                }
                dir = Path.GetDirectoryName(dir);
            }
            string fromHere = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", tail);
            return File.Exists(fromHere) || Directory.Exists(fromHere) ? fromHere : null;
        }

        static string Text(params string[] path)
        {
            string file = RepoPath(path);
            Assert.IsNotNull(file, "not found: " + Path.Combine(path));
            return File.ReadAllText(file);
        }

        /// <summary>Whitespace runs made single spaces, so a line can be looked for whatever its indent.</summary>
        static string Squeezed(string text) => Regex.Replace(text, @"\s+", " ");

        static string Shader() => Squeezed(Text("Resources", "Shaders", "OA_Shimmer.shader"));

        static float Defined(string shader, string name)
        {
            Match m = Regex.Match(shader, @"#define OA_SHIM_" + name + @" ([0-9.]+)");
            Assert.IsTrue(m.Success, "OA_SHIM_" + name + " is not defined");
            return float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        [Test]
        public void TheShader_UsesTheSameNumbers_AsTheCSharp()
        {
            string shader = Shader();
            Assert.AreEqual(HeatShimmer.Steps, (int)Defined(shader, "STEPS"));
            Assert.AreEqual(HeatShimmer.CoreSteps, (int)Defined(shader, "CORE_STEPS"));
            Assert.AreEqual(HeatShimmer.CoreReach, Defined(shader, "CORE_REACH"));
            Assert.AreEqual(HeatShimmer.CoreFar, Defined(shader, "CORE_FAR"));
            Assert.AreEqual(HeatShimmer.NearReach, Defined(shader, "NEAR"));
            Assert.AreEqual(HeatShimmer.SecondAt, Defined(shader, "SECOND"));
            Assert.AreEqual(HeatShimmer.FineAt, Defined(shader, "FINE_AT"));
            Assert.AreEqual(HeatShimmer.FineIntoX, Defined(shader, "FINE_X"));
            Assert.AreEqual(HeatShimmer.FineIntoY, Defined(shader, "FINE_Y"));
            Assert.AreEqual(HeatShimmer.LeakShare, Defined(shader, "LEAK_SHARE"));
            Assert.AreEqual(HeatShimmer.LeakMetres, Defined(shader, "LEAK_METRES"));
            Assert.AreEqual(HeatShimmer.Faintest, Defined(shader, "FAINTEST"));

            // The ripples' noise is read on the Celestial effects' turned grid, which their tests hold to the C#.
            string model = Squeezed(Text("Resources", "Shaders", "OA_Model.shader"));
            Match ours = Regex.Match(shader, @"float OA_ShimTurned\(float3 p\) \{ (return OA_Noise\(.*?\);) \}");
            Match theirs = Regex.Match(model, @"float OA_FxTurned\(float3 p\) \{ (return OA_Noise\(.*?\);) \}");
            Assert.IsTrue(ours.Success && theirs.Success);
            Assert.AreEqual(theirs.Groups[1].Value, ours.Groups[1].Value);
            for (int i = 0; i < 50; i++)
            {
                float x = i * 0.73f - 9f, y = i * 0.41f + 2f, z = 5f - i * 0.29f;
                Assert.AreEqual(OrbitalAnte.Items.CelestialLooks.TurnedNoise(x, y, z), HeatShimmer.Turned(x, y, z));
            }
        }

        /// <summary>
        /// No variable is named with a word the Deck's translation of the shader takes for something else: a type
        /// ("half", which the offline check's compiler let through), "real" (URP defines it), or "smooth", "point",
        /// "sample", "lit" (as OrbitLookTests asks of the far looks' shaders).
        /// </summary>
        [Test]
        public void TheShader_NamesNoVariableWithAWordTheDeckReserves()
        {
            string shader = Shader();
            foreach (string word in new[] { "half", "half2", "half3", "half4", "real", "smooth", "point", "sample", "lit", "line", "linear", "centroid" })
                Assert.IsFalse(Regex.IsMatch(shader, @"\b(float|float2|float3|float4|half|half2|half3|half4|int|uint|bool) " + word + @"\s*[=;,)]"),
                    "OA_Shimmer names a variable '" + word + "', which is not a safe name once the shader is translated for the Deck");
        }

        /// <summary>Each step of the C# sum is in the shader, line for line (the C# is what these tests judge).</summary>
        [Test]
        public void TheShader_WorksItOutStepForStep_AsTheCSharpDoes()
        {
            string shader = Shader();
            foreach (string line in new[]
                     {
                         // No strength, no work: the first thing it does.
                         "half4 frag(Varyings input) : SV_Target { // Too faint to bend anything anywhere (the warm-up's frames before the first lift-off): no work at all. if (_ShimSpot.w < OA_SHIM_FAINTEST) discard;",
                         // The cabin first, then the round bound and the slab of air over the ground.
                         "float3 fromCabin = rel - _ShimCabin.xyz;", "float cc = dot(fromCabin, fromCabin) - _ShimBound.z;",
                         "if (cc < 0.0) { t0 = max(t0, -cb + sqrt(cb * cb - cc)); if (t1 <= t0) discard; }",
                         "float c = dot(relFlat, relFlat) - _ShimBound.x * _ShimBound.x;", "float tb = (_ShimBound.y - h0) / hd;",
                         // The density: the layer and the column of exhaust.
                         "return exp(-(r2 * _ShimShape.x + h * _ShimShape.y));",
                         "return _ShimShape.w * exp(-r2 * _ShimShape.z) * saturate(_ShimUp.w - h);",
                         // The layer's march, the lever and the strength.
                         "float stride = (t1 - t0) / OA_SHIM_STEPS;", "float t = t0 + (i + 0.5) * stride;", "float lever = 1.0 - t / seen;",
                         "float w = OA_ShimLayer(rel + dir * t, up) * lever * lever * stride;",
                         // The column of exhaust, stepped across where the line passes it.
                         "float reach = OA_SHIM_CORE_REACH * rsqrt(_ShimShape.z * a);", "c0 = max(c0, mid - reach);", "c1 = min(c1, mid + reach);",
                         "nearest2 = max(0.0, nearest2 - b * b / a);", "float tb = (_ShimUp.w - h0) / hd;",
                         "if (hd > 0.0) c1 = min(c1, tb); else c0 = max(c0, tb);", "else if (h0 >= _ShimUp.w) c1 = c0;",
                         "[branch] if (nearest2 * _ShimShape.z <= OA_SHIM_CORE_FAR && c1 > c0)",
                         "float across = (c1 - c0) / OA_SHIM_CORE_STEPS;", "float t = c0 + (j + 0.5) * across;",
                         "float w = OA_ShimCore(rel + dir * t, up) * lever * lever * across;",
                         "float strength = _ShimSpot.w * (1.0 - exp(-sqrt(max(hot, 0.0) * _ShimBound.w)));",
                         "if (strength < OA_SHIM_FAINTEST) discard;",
                         // The ripples.
                         "float k = t * (1.0 / OA_SHIM_NEAR);", "float d = 1.0 + k * k;", "return 1.0 / (d * d);",
                         "float near = OA_ShimNear(t);", "moment += w * near * t;", "weight += w * near;",
                         "float3 q = rel + dir * (moment / max(weight, 1e-9));", "float3 m = (q - up * _ShimFlow.z) * _ShimFlow.x;",
                         "float3 f = (q - up * _ShimFlow.w) * _ShimFlow.y;", "float fine = OA_ShimTurned(f + OA_SHIM_FINE_AT) * 2.0 - 1.0;",
                         "OA_ShimTurned(m) * 2.0 - 1.0 + fine * OA_SHIM_FINE_X", "OA_ShimTurned(m + OA_SHIM_SECOND) * 2.0 - 1.0 + fine * OA_SHIM_FINE_Y",
                         "v /= max(1.0, length(v));", "v * (strength * _ShimCabin.w)",
                         // Never from something nearer.
                         "if (depthThere < depth * OA_SHIM_LEAK_SHARE - OA_SHIM_LEAK_METRES) there = uv;",
                         // Drawn first of the see-through things, over everything, from inside the column.
                         "\"Queue\" = \"Transparent-499\"", "Blend Off", "ZWrite Off", "ZTest Always", "Cull Front",
                     })
                StringAssert.Contains(line, shader);
            Assert.IsFalse(Regex.IsMatch(shader, @"\b(smooth|real)\b"), "words the Deck's or URP's shader compilers take for their own");
            // The C# leaves as early: no strength, nothing bent and nothing marched.
            StringAssert.Contains("if (u.Strength < Faintest) return false; P3 rel = eye - u.Spot;", Squeezed(Text("Scripts", "Runtime", "Launch", "HeatShimmer.cs")));
            foreach (char c in Text("Resources", "Shaders", "OA_Shimmer.shader"))
                Assert.Less((int)c, 128, "plain text only: tools that read the shader choke on anything else");
        }

        /// <summary>The six vectors the shader reads are filled from the uniforms exactly as the shader reads them.</summary>
        [Test]
        public void TheShimmerOnTheShip_HandsTheShaderItsNumbers_InTheOrderTheShaderReadsThem()
        {
            string fx = Squeezed(Text("Scripts", "Runtime", "Launch", "HeatShimmerFx.cs"));
            foreach (string line in new[]
                     {
                         "SetVector(SpotId, new Vector4(u.SpotX, u.SpotY, u.SpotZ, u.Strength));",
                         "SetVector(UpId, new Vector4(u.UpX, u.UpY, u.UpZ, u.Bells));",
                         "SetVector(ShapeId, new Vector4(u.InvSpread2, u.InvLayer, u.InvCore2, u.CoreHeat));",
                         "SetVector(BoundId, new Vector4(u.BoundRadius, u.BoundHeight, u.CabinReach2, u.InvHotPath));",
                         "SetVector(CabinId, new Vector4(u.CabinX, u.CabinY, u.CabinZ, u.MostAngle));",
                         "SetVector(FlowId, new Vector4(u.InvEddy, u.InvFine, u.Scroll, u.FineScroll));",
                         "t.localScale = new Vector3(u.BoundRadius, u.BoundHeight, u.BoundRadius);",
                     })
                StringAssert.Contains(line, fx);
            foreach (string name in new[] { "_ShimSpot", "_ShimUp", "_ShimShape", "_ShimBound", "_ShimCabin", "_ShimFlow" })
            {
                StringAssert.Contains("PropertyToID(\"" + name + "\")", fx);
                StringAssert.Contains("float4 " + name + ";", Shader());
            }
        }

        // ------------------------------------------------------------------ drawn first of the see-through things

        static int Queue(string tag)
        {
            Match m = Regex.Match(tag.Trim(), @"^(Background|Geometry|AlphaTest|GeometryLast|Transparent|Overlay)\s*(?:([+-])\s*(\d+))?$");
            Assert.IsTrue(m.Success, "a queue to work out: " + tag);
            int at = m.Groups[1].Value == "Background" ? 1000 : m.Groups[1].Value == "Geometry" ? 2000 : m.Groups[1].Value == "AlphaTest" ? 2450
                : m.Groups[1].Value == "GeometryLast" ? 2500 : m.Groups[1].Value == "Transparent" ? 3000 : 4000;
            if (m.Groups[2].Success) at += (m.Groups[2].Value == "-" ? -1 : 1) * int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            return at;
        }

        /// <summary>
        /// It is the first see-through thing drawn (queue 2501, the first after URP copies the scene): anything
        /// see-through drawn before it would be painted over where it shows. Every other shader of the game's and every
        /// queue the code sets keeps clear of 2501.
        /// </summary>
        [Test]
        public void NothingSeeThrough_IsDrawnBeforeIt()
        {
            string folder = RepoPath("Resources", "Shaders");
            Assert.IsNotNull(folder);
            int shaders = 0;
            foreach (string file in Directory.GetFiles(folder, "*.shader"))
            {
                Match tag = Regex.Match(File.ReadAllText(file), "\"Queue\"\\s*=\\s*\"([^\"]+)\"");
                if (!tag.Success) continue;
                int queue = Queue(tag.Groups[1].Value);
                bool ours = Path.GetFileName(file) == "OA_Shimmer.shader";
                if (ours) Assert.AreEqual(2501, queue);
                else Assert.AreNotEqual(2501, queue, Path.GetFileName(file));
                shaders++;
            }
            Assert.Greater(shaders, 8);

            string scripts = RepoPath("Scripts");
            int set = 0;
            foreach (string file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(file), @"renderQueue\s*=\s*([^;]+);"))
                {
                    string expression = m.Groups[1].Value.Trim();
                    Match named = Regex.Match(expression, @"RenderQueue\.(\w+)\s*(?:([+-])\s*(\d+))?$");
                    int queue = named.Success
                        ? Queue(named.Groups[1].Value + (named.Groups[2].Success ? named.Groups[2].Value + named.Groups[3].Value : ""))
                        : int.Parse(expression, CultureInfo.InvariantCulture);
                    Assert.AreNotEqual(2501, queue, Path.GetFileName(file) + ": " + expression);
                    set++;
                }
            Assert.Greater(set, 0, "the glass's queues were read");
        }

        // ------------------------------------------------------------------ the wiring

        /// <summary>
        /// The cameras are asked for the scene's copies only while it shows (given back as it hides, as the camera
        /// changes and when it is switched off), only the camera it is drawn for draws it, never the landing camera, and
        /// the pipeline is set up for it by the project's setup.
        /// </summary>
        [Test]
        public void TheCamerasAreAskedForCopies_OnlyWhileItShows_AndNeverTheLandingCamera()
        {
            string fx = Squeezed(Text("Scripts", "Runtime", "Launch", "HeatShimmerFx.cs"));
            foreach (string line in new[]
                     {
                         "if (CockpitDash.FullScreenIsLanding) { why = \"not drawn: the landing camera fills the view\"; return null; }",
                         "if (!rules.onPoleCameras) {",
                         // Asked once as a camera starts to show it; a refusal is kept for that camera, not asked again every frame.
                         "if (cam == _copiesFor) return null; if (cam == _refusedFor) return _copiesProblem; Release(); string problem = post.SceneCopies(cam, true);",
                         "HideColumn(_refusedWords);",
                         "PostFx.Instance.SceneCopies(_copiesFor, false);",
                         "if (_copiesFor != null) Release(); _refusedFor = null;",
                         "bool draw = DrawnFor != null && cam == DrawnFor;",
                         // The player's setting is read only while there is heat about.
                         "bool playerOn = (heat <= 0f && Shimmer.Heat <= 0f) || FeelSettings.HeatShimmer;",
                         "float target = rules.on && playerOn && !_noShader ? heat : 0f;",
                         // Drawn for a camera only while it could move a pixel of its picture (judged ten times a second, a new camera at once).
                         "if (!Sees(cam, u)) {",
                         "float downmost = HeatShimmer.Downmost(ToP3(ship.InverseTransformPoint(t.position)));",
                         "MostPixels = HeatShimmer.MostPixels(u, ToP3(t.position), ToP3(t.forward), ToP3(t.right), ToP3(t.up), cam.fieldOfView, cam.aspect, cam.nearClipPlane, cam.pixelHeight, ToP3(ship.up), downmost); Shimmer.Judge(MostPixels, newCamera);",
                         "return Shimmer.Uniforms(ToP3(spot), ToP3(up), ToP3(bells), ToP3(cabin), ToP3(cam.transform.position));",
                         // Each showing's ripples start somewhere of their own.
                         "if (Shimmer.JustShown) Began();", "Shimmer.Scatter(Random.value, Random.value);",
                     })
                StringAssert.Contains(line, fx);
            Assert.IsFalse(fx.Contains("_copiesAgainAt"), "the pipeline is not looked at again every second while it shows");
            Assert.AreEqual(1, Regex.Matches(fx, @"post\.SceneCopies\(cam, true\)").Count, "one place asks");
            Assert.AreEqual(2, Regex.Matches(fx, @"beginCameraRendering -= OnBeginCamera;").Count, "let go when switched off and when destroyed");
            Assert.IsTrue(CameraRig.Spot(0).Landing && !CameraRig.Spot(1).Landing && !CameraRig.Spot(2).Landing);
            StringAssert.Contains("FullScreenIsLanding = watching && CameraRig.Spot(View.Camera).Landing;",
                Squeezed(Text("Scripts", "Runtime", "Cockpit", "CockpitDash.cs")));

            // The picture finish switching off never takes the shimmer's request back: a camera's Restore leaves it.
            string post = Squeezed(Text("Scripts", "Runtime", "Look", "PostFx.cs"));
            Match restore = Regex.Match(post, @"public void Restore\(\) \{ Hdr\.Restore\(\);[^}]*\}");
            Assert.IsTrue(restore.Success);
            StringAssert.DoesNotContain("Colour", restore.Value);
            StringAssert.DoesNotContain("Depth", restore.Value);
            StringAssert.Contains("Colour = new MemberOverride(_owner, _data, \"requiresColorOption\");", post);
            StringAssert.Contains("Depth = new MemberOverride(_owner, _data, \"requiresDepthOption\");", post);
            // Both copies or neither: a member a later URP lacks is a refusal in words, never a picture bent from nothing.
            StringAssert.Contains("bool colour = state.Colour.Set(\"On\"); bool depth = state.Depth.Set(\"On\"); if (!colour || !depth) { state.Colour.Restore(); state.Depth.Restore(); return \"", post);
            StringAssert.Contains("public bool Set(object value) { if (!Alive || (_property == null && _field == null)) return false;", post);
            StringAssert.Contains("if (!ReferenceEquals(value, _askedFor) || _askedFor == null)", post);

            // The pipeline keeps a full-size copy of the scene and copies the depth before see-through things.
            string setup = Squeezed(Text("Scripts", "Editor", "ProjectSetup.cs"));
            StringAssert.Contains("Step(\"heat shimmer copies\", problems, SetUpSceneCopies);", setup);
            StringAssert.Contains("m_OpaqueDownsampling", setup);
            StringAssert.Contains("m_CopyDepthMode", setup);
            StringAssert.Contains("\"opaqueDownsampling\"", post);
            StringAssert.Contains("\"copyDepthMode\"", post);
        }

        /// <summary>It comes with every ship's launch effects, the player can turn it off, F3 says what it is doing, and simple shaders leave it out.</summary>
        [Test]
        public void ItComesWithTheShip_ThePlayerCanTurnItOff_AndF3SaysWhatItIsDoing()
        {
            StringAssert.Contains("fx.Shimmer = HeatShimmerFx.Attach(fx);", Squeezed(Text("Scripts", "Runtime", "Launch", "LaunchFx.cs")));
            StringAssert.Contains("public ShimmerRules shimmer = new ShimmerRules();", Squeezed(Text("Scripts", "Runtime", "Launch", "LaunchConfig.cs")));
            StringAssert.Contains("Toggle(card, \"Heat shimmer under the engines\", () => FeelSettings.HeatShimmer, v => { FeelSettings.HeatShimmer = v; OrbitalAnte.Playtest.PlaytestHooks.ShimmerSetting(v); });",
                Squeezed(Text("Scripts", "Runtime", "UI", "PauseMenu.cs")));
            StringAssert.Contains("Heat shimmer: \" + OrbitalAnte.Launch.HeatShimmerFx.Status", Squeezed(Text("Scripts", "Runtime", "UI", "Hud.cs")));
            StringAssert.Contains("OrbitalAnte.Launch.HeatShimmerFx.ResetStatics();", Squeezed(Text("Scripts", "Runtime", "Core", "GameBootstrap.cs")));
            string materials = Squeezed(Text("Scripts", "Runtime", "Planets", "PlanetMaterials.cs"));
            StringAssert.Contains("_shimmer = _simple ? null : Find(\"OA_Shimmer\", \"OrbitalAnte/Shimmer\");", materials);
            string recorder = Squeezed(Text("Scripts", "Runtime", "Playtest", "PlaytestRecorder.cs"));
            foreach (string hook in new[] { "log.ShimmerBegan(", "log.ShimmerShowing(", "log.ShimmerEnded(", "log.ShimmerFrame(", "log.ShimmerWarmedUp(" }) StringAssert.Contains(hook, recorder);
            StringAssert.Contains("bool showing = fx != null && fx.DrawnFor != null && !fx.Warming;", recorder);
        }

        /// <summary>
        /// As the run starts, before any lift-off, it is drawn twice at no strength for the pilot's eyes with the copies
        /// asked for, so the shader and URP's copies are first made on the pad and not on the frame the engines light;
        /// with no strength the shader leaves every pixel at once. Not while it is switched off or already showing.
        /// </summary>
        [Test]
        public void ItIsWarmedUpOnThePad_BeforeTheFirstLiftOff()
        {
            string fx = Squeezed(Text("Scripts", "Runtime", "Launch", "HeatShimmerFx.cs"));
            foreach (string line in new[]
                     {
                         "public const int WarmFrames = 2;",
                         "int _warmLeft = WarmFrames;",
                         "if (WarmUp(rules)) return; if (!rules.on) {",
                         "if (!rules.on || _noShader || Shimmer.Showing || !FeelSettings.HeatShimmer) { _warmLeft = 0; return false; }",
                         "Camera eye = _launch.Ship.Flight != null ? _launch.Ship.Flight.Eye : null;",
                         "if (Copies(eye) != null) { _warmLeft = 0;",
                         "_material.SetVector(SpotId, new Vector4(at.position.x, at.position.y - 1f, at.position.z, 0f));",
                         "DrawnFor = eye; ForShipCamera = false; Warming = true;",
                         "_warmLeft--; return true;",
                     })
                StringAssert.Contains(line, fx);
            Assert.Less(fx.IndexOf("if (WarmUp(rules)) return;", StringComparison.Ordinal), fx.IndexOf("if (!Shimmer.Showing || !_hasSpot)", StringComparison.Ordinal));
            // At no strength the C# and the shader bend nothing, anywhere.
            var cold = new HeatShimmer();
            ShimmerUniforms u = OnThePad(cold);
            Assert.AreEqual(0f, u.Strength);
            Assert.IsFalse(HeatShimmer.Bend(u, ShipLayout.SeatedEye, new P3(0f, -0.2f, 1f).Unit(), EyeNear, 30f, out _, out _));
        }

        // ------------------------------------------------------------------ the playtest log

        static PlaytestLog NewLog()
        {
            var log = new PlaytestLog();
            log.Begin("solar system", 12345, "2026-12-04 10:02:15", "test build", null, null, true);
            return log;
        }

        /// <summary>
        /// The playtest log keeps each showing (where, a lift-off or a landing, shake on or off, how long, for whose view,
        /// how hot, how many pixels and for how long half a pixel or more) and its frames: the middle while it showed against
        /// the second before, the worst of its first ten (where a shader or copy made for the first time would show), the
        /// worst, and how many were over 20 and 34 ms. Also the warm-up's worst frame and the player's changes to the setting:
        /// the Deck protocol's measures.
        /// </summary>
        [Test]
        public void ThePlaytestLog_KeepsEachShowing_AndItsFrames()
        {
            PlaytestLog log = NewLog();
            log.ShimmerShowing(1f, false, 1f);
            log.ShimmerFrame(50f);
            Assert.AreEqual(0, log.Shimmers.Count, "nothing open to count into");
            log.ShimmerWarmedUp(new Moment(2f, 1.5f), 41f, 8f);
            log.ShimmerBegan(new Moment(12f, 11f), "Earth", 8.2f, true, true);
            for (int i = 0; i < 120; i++)
            {
                log.ShimmerShowing(0.025f, i >= 80, i < 60 ? i / 60f : 0.9f, i < 40 ? 0.27f + i * 0.06f : 0.4f);
                log.ShimmerFrame(i == 3 ? 31f : i == 50 ? 22f : i == 70 ? 36f : 8.5f);
            }
            log.ShimmerShowing(0f, true, 1f, 9f);
            log.ShimmerFrame(0f);
            log.ShimmerEnded(new Moment(15.5f, 14.5f), 9.6f);
            Assert.AreEqual(1, log.Shimmers.Count);
            ShimmerRecord r = log.Shimmers[0];
            Assert.AreEqual(3f, r.Seconds, 1e-3);
            Assert.AreEqual(2f, r.EyeSeconds, 1e-3);
            Assert.AreEqual(1f, r.CameraSeconds, 1e-3);
            Assert.AreEqual(0.983f, r.MostHeat, 1e-3);
            Assert.AreEqual(2.61f, r.MostPixels, 1e-3);
            Assert.AreEqual(36 * 0.025f, r.HalfPixelSeconds, 1e-3, "the frames that could move a pixel half a pixel or more");
            Assert.AreEqual(8.2f, r.BeforeMs);
            Assert.AreEqual(9.6f, r.WhileMs);
            Assert.AreEqual(120, r.Frames, "a frame of no length is no frame");
            Assert.AreEqual(31f, r.FirstMs, "the worst of its first ten");
            Assert.AreEqual(36f, r.WorstMs);
            Assert.AreEqual(3, r.Over20);
            Assert.AreEqual(1, r.Over34);
            Assert.IsTrue(r.FromTheGround && r.ShakeOn);
            Assert.IsTrue(r.Ended);
            Assert.AreEqual("Earth", r.World);
            Assert.AreEqual(41f, log.ShimmerWarmUpMs);
            Assert.AreEqual(8f, log.ShimmerWarmUpBeforeMs);

            // A second showing begun before the first was closed closes it, untimed; one still showing at a write says so.
            log.ShimmerBegan(new Moment(40f, 39f), "Mars", -1f, false, false);
            log.ShimmerShowing(0.5f, false, 0.4f, 0.6f);
            log.ShimmerBegan(new Moment(41f, 40f), "", 7.9f);
            log.ShimmerShowing(1.5f, false, 0.2f);
            log.ShimmerSetting(new Moment(50f, 49f), false);
            log.ShimmerSetting(new Moment(52f, 51f), true);
            Assert.AreEqual(3, log.Shimmers.Count);
            Assert.IsTrue(log.Shimmers[1].Ended);
            Assert.AreEqual(-1f, log.Shimmers[1].WhileMs);
            Assert.AreEqual(2, log.ShimmerSettingChanges);
            Assert.IsTrue(log.ShimmerSettingOn);
            string report = PlaytestReport.Write(log);
            StringAssert.Contains("HEAT SHIMMER", report);
            StringAssert.Contains("Shown 3 times, 5.0 s in all (drawn for your eyes 4.0 s, for a pole camera filling the view 1.0 s; game seconds), 1.4 s of it able to move a pixel half a pixel or more (the game's estimate, which errs large).", report);
            StringAssert.Contains("Warmed up before the first lift-off: its worst frame 41.0 ms, 8.0 ms the second before.", report);
            StringAssert.Contains("The setting was changed 2 times (pause > Feel), and left on.", report);
            StringAssert.Contains("0:12.0 over Earth, a lift-off (shake on): 3.0 s, most heat 0.98 of full, at most 2.6 px (0.9 s of it half a pixel or more) (a pole camera 1.0 s)\n"
                                  + "    frames 9.6 ms while it showed, 8.2 ms the second before; worst of its first 10 31.0 ms, worst 36.0 ms; 3 of 120 over 20 ms, 1 over 34 ms", report);
            StringAssert.Contains("0:40.0 over Mars, a landing or a hover (shake off): 0.5 s, most heat 0.40 of full, at most 0.6 px (0.5 s of it half a pixel or more)\n"
                                  + "    frames ? ms while it showed, ? ms the second before; worst of its first 10 ? ms, worst ? ms; 0 of 0 over 20 ms, 0 over 34 ms", report);
            StringAssert.Contains("0:41.0, a lift-off (shake on): 1.5 s so far, most heat 0.20 of full", report);
            Assert.IsFalse(report.Contains("%"), "counts, never percentages");
            bool shows = false, gone = false, warmed = false, off = false;
            foreach (LogLine line in log.Lines)
            {
                shows |= line.Text == "the heat shimmer shows over Earth (a lift-off)";
                gone |= line.Text == "the heat shimmer is gone after 3.0 s";
                warmed |= line.Text == "the heat shimmer was warmed up before the first lift-off";
                off |= line.Text == "the heat shimmer was turned off (pause > Feel)";
            }
            Assert.IsTrue(shows && gone && warmed && off);
        }

        [Test]
        public void ThePlaytestLog_KeepsAtMostItsShare_AndCountsTheRest()
        {
            PlaytestLog log = NewLog();
            for (int i = 0; i < PlaytestLog.MostShimmers + 3; i++)
            {
                log.ShimmerBegan(new Moment(i, i), "Earth", 8f);
                log.ShimmerShowing(0.1f, false, 0.5f);
                log.ShimmerEnded(new Moment(i + 0.5f, i + 0.5f), 8.5f);
            }
            Assert.AreEqual(PlaytestLog.MostShimmers, log.Shimmers.Count);
            Assert.AreEqual(3, log.ShimmersDropped);
            StringAssert.Contains("3 more showings were not kept.", PlaytestReport.Write(log));
            Assert.IsFalse(PlaytestReport.Write(NewLog()).Contains("HEAT SHIMMER"), "a run with none has no section");
        }
    }
}
