using System;
using OrbitalAnte.Items;
using OrbitalAnte.Ship;

namespace OrbitalAnte.Launch
{
    /// <summary>The dials of the heat shimmer, held on the LaunchConfig asset.</summary>
    [Serializable]
    public sealed class ShimmerRules
    {
        /// <summary>Off draws no shimmer and asks the cameras for no copies of the scene.</summary>
        public bool on = true;
        /// <summary>
        /// Also drawn for a pole camera while its picture fills the view. It films the whole ship and the ground round it,
        /// so the shimmer shows best there, and costs most: the camera stands in the hot air, so every pixel of its picture
        /// is worked out. Never for the landing camera, which must stay clear for setting down.
        /// </summary>
        public bool onPoleCameras = true;
        /// <summary>
        /// The furthest the hot air bends a line of sight, in radians, at full heat (never reached: the air a view looks
        /// through bends it about two thirds as far at most). 0.016 is at most 7.6 pixels on the Deck's screen from the
        /// seat (80 degrees up and down, 800 pixels high); through the front window at a real lift-off the horizon swims
        /// about two and a half pixels at the height of it (rule test <c>AtARealLiftOff_TheSeatSeesIt_...</c>). Half
        /// that was about a pixel there, lost in the shake and read as a crawling edge more than as heat.
        /// </summary>
        public float mostAngle = 0.016f;
        /// <summary>
        /// The share of <see cref="mostAngle"/> for an eye outside the cabin: a pole camera, or someone on foot. They stand
        /// in the hot air itself and look through the exhaust, which bends their view about half as much again as the
        /// seat's through the window, so they are held to about what the seat sees.
        /// </summary>
        public float outsideShare = 0.6f;
        /// <summary>How far across the ground the hot air spreads from under the engines, in metres (there it is a third as hot).</summary>
        public float spread = 16f;
        /// <summary>How high it stands over the ground, in metres (there it is a third as hot).</summary>
        public float layer = 4f;
        /// <summary>The radius of the column of exhaust between the engine bells and the ground, in metres (round all four engines).</summary>
        public float coreRadius = 1.8f;
        /// <summary>How much hotter that column is than the air over the ground.</summary>
        public float coreHeat = 2.5f;
        /// <summary>
        /// Metres of the hottest air along a line of sight that bend it about two thirds as far as it can go. Smaller
        /// makes thin hot air count for more; the bend never passes <see cref="mostAngle"/>.
        /// </summary>
        public float hotPath = 4f;
        /// <summary>The size of the ripples, in metres.</summary>
        public float eddy = 1.2f;
        /// <summary>The size of the fine ripples on top, in metres.</summary>
        public float fineEddy = 0.45f;
        /// <summary>How fast the ripples rise, in metres a second.</summary>
        public float rise = 2.6f;
        /// <summary>
        /// How fast the fine ripples rise. Faster than the big ones, so the two never move as one and the air seems to boil;
        /// but never more than a quarter of a fine ripple in a frame at 30 frames a second (3.4 m/s at 0.45 m), or on a
        /// slow frame they step instead of boil.
        /// </summary>
        public float fineRise = 3.0f;
        /// <summary>
        /// Seconds for the heat to build (two thirds of the way) once the engines blast the ground. Short: the exhaust is the
        /// hot air, so it is at its height while the cabin is still down in it, before the ship has climbed out.
        /// </summary>
        public float warmSeconds = 0.3f;
        /// <summary>Seconds for it to die away (to a third) once they stop: hot air lingers a moment.</summary>
        public float coolSeconds = 1.6f;
        /// <summary>Heat at which the shimmer starts to be drawn and the cameras are asked for the scene's copies.</summary>
        public float showFrom = 0.03f;
        /// <summary>Heat below which it stops being drawn. Lower than <see cref="showFrom"/>, so it never flickers on and off.</summary>
        public float hideBelow = 0.012f;
        /// <summary>
        /// Drawn for a camera only while the hot air could move some pixel of its picture by at least this many pixels
        /// (<see cref="HeatShimmer.MostPixels"/>), and until that falls under <see cref="hidePixels"/>: a bend under half a
        /// pixel shows nothing, and the Deck is spared the work (the ship climbing out of the hot air, a thin-air world, the
        /// first moments of the build-up). It also makes the playtest log's seconds the seconds it was seen.
        /// </summary>
        public float showPixels = 0.5f;
        /// <summary>Pixels under which it stops being drawn for the camera. Lower than <see cref="showPixels"/>, so it never flickers.</summary>
        public float hidePixels = 0.3f;
        /// <summary>Seconds for the hot spot to catch up with the ground under the engines while they heat it.</summary>
        public float followSeconds = 0.5f;
    }

    /// <summary>
    /// The numbers the shimmer's shader is given each frame: six vectors, packed exactly as OA_Shimmer.shader reads them.
    /// </summary>
    public struct ShimmerUniforms
    {
        /// <summary>xyz the hot spot on the ground, w how strong the shimmer is (the heat, 0 to 1).</summary>
        public float SpotX, SpotY, SpotZ, Strength;
        /// <summary>xyz up from the ground at the spot, w the engine bells' height above it in metres.</summary>
        public float UpX, UpY, UpZ, Bells;
        /// <summary>x 1/spread², y 1/layer, z 1/coreRadius², w coreHeat.</summary>
        public float InvSpread2, InvLayer, InvCore2, CoreHeat;
        /// <summary>x the bound's radius, y its height, z the cabin's reach squared, w 1/hotPath.</summary>
        public float BoundRadius, BoundHeight, CabinReach2, InvHotPath;
        /// <summary>xyz the cabin's middle measured from the spot, w the most angle in radians.</summary>
        public float CabinX, CabinY, CabinZ, MostAngle;
        /// <summary>x 1/eddy, y 1/fineEddy, z how far the ripples have risen, w how far the fine ripples have.</summary>
        public float InvEddy, InvFine, Scroll, FineScroll;

        public P3 Spot => new P3(SpotX, SpotY, SpotZ);
        public P3 Up => new P3(UpX, UpY, UpZ);
        public P3 CabinFromSpot => new P3(CabinX, CabinY, CabinZ);
    }

    /// <summary>
    /// Heat shimmer: the view bent a few pixels by the air the engines heat over the ground, at a lift-off, a
    /// landing or a hover where there is air (Part B Milestone 8: "smoke, debris, heat shimmer, light, camera shake").
    /// Plain C#, no Unity types.
    ///
    /// The hot air is a layer on the ground round the point under the engines (thickest there, thinning across the
    /// ground and with height) plus the column of exhaust between the engine bells and the ground. For each pixel the
    /// shader marches its line of sight through that air, from the eye (or from the cabin wall, for an eye inside the
    /// cabin) to whatever the pixel shows, adding up the hot air. Air near the eye counts for more than air near the
    /// thing seen, because it has longer to throw the line off (the lever, (1 - t / distance)²): the far hills and
    /// the horizon swim and the ground right under a flame barely moves, as through real heat haze. The bend is the
    /// square root of that sum, eased so it never passes <see cref="ShimmerRules.mostAngle"/>, in a direction given by
    /// rising noise read where the hot air on that line is (so the ripples belong to the air, not the screen). The
    /// pixel then takes the scene's colour from where the bent line lands, unless something nearer is there.
    ///
    /// The heat builds over <see cref="ShimmerRules.warmSeconds"/> while the engines blast the ground and lingers over
    /// <see cref="ShimmerRules.coolSeconds"/> after; how hot they make it is <see cref="LaunchModel.Shimmer"/> (the burn,
    /// how near the ground is, how thick the air is: none on the Moon). Every sum here is the shader's, step for step:
    /// change the two together (rule tests <c>HeatShimmerTests</c> hold them to each other).
    /// </summary>
    public sealed class HeatShimmer
    {
        /// <summary>Points along a line of sight where the hot air is added up (the shader's OA_SHIM_STEPS).</summary>
        public const int Steps = 6;
        /// <summary>Where the second big ripple (up and down the screen) is read, so it does not repeat the first (OA_SHIM_SECOND).</summary>
        public const float SecondAt = 17.3f;
        /// <summary>Where the fine ripples are read (OA_SHIM_FINE_AT).</summary>
        public const float FineAt = 41.7f;
        /// <summary>How much of the fine ripple goes into the bend across the screen (OA_SHIM_FINE_X) and up it (OA_SHIM_FINE_Y): heat haze boils up and down more than side to side.</summary>
        public const float FineIntoX = 0.3f, FineIntoY = 0.7f;
        /// <summary>
        /// A bent line that lands on something nearer than this share of the pixel's own depth, less these metres, takes
        /// nothing from it (OA_SHIM_LEAK_SHARE, OA_SHIM_LEAK_METRES): a near edge is never smeared over what lies behind it.
        /// </summary>
        public const float LeakShare = 0.85f, LeakMetres = 0.3f;
        /// <summary>A pixel bent less than this share of the most is left as it is (OA_SHIM_FAINTEST): no work for nothing.</summary>
        public const float Faintest = 0.002f;
        /// <summary>The hot air is followed out to where it is a thousandth as hot: e^-6.9, in spreads (√6.9) and in layers.</summary>
        public const float BoundSpreads = 2.63f, BoundLayers = 6.9f;
        /// <summary>The cabin's middle in ship space and the reach of a ball round it that holds its walls and windows. The air inside is never bent.</summary>
        public static readonly P3 CabinMiddle = new P3(0f, 1.0f, 0f);
        public const float CabinReach = 2.9f;

        public readonly ShimmerRules Rules;
        /// <summary>How hot the air under the engines is now, 0 to 1.</summary>
        public float Heat { get; private set; }
        /// <summary>True while the shimmer is drawn. Turns on at <see cref="ShimmerRules.showFrom"/> and off below <see cref="ShimmerRules.hideBelow"/>.</summary>
        public bool Showing { get; private set; }
        /// <summary>True on the tick it began to show: start its ripples at a place of their own then (<see cref="Scatter"/>).</summary>
        public bool JustShown { get; private set; }
        /// <summary>True while it is drawn for the camera it was last judged for (<see cref="Judge"/>).</summary>
        public bool Seen { get; private set; }
        /// <summary>How far the ripples have risen, in metres (from where they were scattered as it began to show).</summary>
        public float Scroll { get; private set; }
        /// <summary>How far the fine ripples have risen.</summary>
        public float FineScroll { get; private set; }

        /// <summary>The ripples start somewhere in this many metres of rising air (<see cref="Scatter"/>): far more than any showing rises through.</summary>
        public const float ScatterMetres = 400f;

        public HeatShimmer(ShimmerRules rules = null)
        {
            Rules = rules ?? new ShimmerRules();
        }

        /// <param name="dt">Seconds of game time since the last call (none while paused: then nothing moves).</param>
        /// <param name="target">How hot the engines are making the air under them now, 0 to 1 (<see cref="LaunchModel.Shimmer"/>,
        /// or 0 when the shimmer is switched off).</param>
        public void Tick(float dt, float target)
        {
            JustShown = false;
            if (dt <= 0f) return;
            target = Clamp01(target);
            float seconds = Math.Max(0.02f, target > Heat ? Rules.warmSeconds : Rules.coolSeconds);
            Heat += (target - Heat) * (1f - (float)Math.Exp(-dt / seconds));
            if (target <= 0f && Heat < 1e-4f) Heat = 0f;
            if (!Showing && Heat >= Rules.showFrom)
            {
                Showing = true;
                JustShown = true;
            }
            else if (Showing && Heat < Rules.hideBelow)
            {
                Showing = false;
                Seen = false;
            }
            if (Showing)
            {
                Scroll += Rules.rise * dt;
                FineScroll += Rules.fineRise * dt;
            }
            else Scroll = FineScroll = 0f;
        }

        /// <summary>
        /// Starts the ripples at a place of their own, <paramref name="a"/> and <paramref name="b"/> (each 0 to 1) of
        /// <see cref="ScatterMetres"/> up the rising air, so no two showings ripple alike, not even a lift-off after a
        /// restart from the same pad. The game hands it Unity's random numbers as it begins to show: this is only how the
        /// air looks, never anything a seed must repeat.
        /// </summary>
        public void Scatter(float a, float b)
        {
            Scroll = Clamp01(a) * ScatterMetres;
            FineScroll = Clamp01(b) * ScatterMetres;
        }

        /// <summary>
        /// Whether the camera filling the screen sees it, from the most it could move a pixel of that camera's picture
        /// (<see cref="MostPixels"/>): from <see cref="ShimmerRules.showPixels"/> until under
        /// <see cref="ShimmerRules.hidePixels"/>, so it never flickers. A new camera is judged afresh; nothing is seen
        /// while it does not show.
        /// </summary>
        public bool Judge(float mostPixels, bool newCamera)
        {
            if (!Showing || newCamera) Seen = false;
            if (!Showing) return false;
            if (!Seen) Seen = mostPixels >= Rules.showPixels;
            else if (mostPixels < Rules.hidePixels) Seen = false;
            return Seen;
        }

        /// <summary>
        /// The share of <see cref="ShimmerRules.mostAngle"/> for an eye here (in the same space as the cabin): all of it
        /// from inside the cabin, <see cref="ShimmerRules.outsideShare"/> from outside it.
        /// </summary>
        public float AngleShare(P3 eye, P3 cabin)
        {
            P3 d = eye - cabin;
            return P3.Dot(d, d) < CabinReach * CabinReach ? 1f : Clamp01(Rules.outsideShare);
        }

        /// <summary>True while the engines are heating the air (the hot spot follows the ground under them only then; cooling air stays where it was left).</summary>
        public bool Heating(float target) => target > Rules.hideBelow;

        /// <summary>The share of the way the hot spot moves toward the ground under the engines in <paramref name="dt"/> seconds.</summary>
        public float FollowShare(float dt) => dt <= 0f ? 0f : 1f - (float)Math.Exp(-dt / Math.Max(0.02f, Rules.followSeconds));

        /// <summary>
        /// The numbers for the shader this frame, for an eye at <paramref name="eye"/> (the bend's most is
        /// <see cref="AngleShare"/> of the dial's).
        /// </summary>
        public ShimmerUniforms Uniforms(P3 spot, P3 up, P3 bells, P3 cabin, P3 eye)
        {
            ShimmerUniforms u = Uniforms(spot, up, bells, cabin);
            u.MostAngle *= AngleShare(eye, cabin);
            return u;
        }

        /// <summary>
        /// The numbers for the shader this frame, for an eye inside the cabin. <paramref name="spot"/> is the hot spot on
        /// the ground, <paramref name="up"/> up from the ground there, <paramref name="bells"/> the engine bells,
        /// <paramref name="cabin"/> the cabin's middle (all in the same space, the world's).
        /// </summary>
        public ShimmerUniforms Uniforms(P3 spot, P3 up, P3 bells, P3 cabin)
        {
            up = up.Unit();
            float bellsHeight = Math.Max(0f, P3.Dot(bells - spot, up));
            P3 cabinFromSpot = cabin - spot;
            ShimmerRules r = Rules;
            float spread = Math.Max(0.5f, r.spread), layer = Math.Max(0.2f, r.layer), core = Math.Max(0.1f, r.coreRadius);
            return new ShimmerUniforms
            {
                SpotX = spot.X, SpotY = spot.Y, SpotZ = spot.Z, Strength = Heat,
                UpX = up.X, UpY = up.Y, UpZ = up.Z, Bells = bellsHeight,
                InvSpread2 = 1f / (spread * spread), InvLayer = 1f / layer, InvCore2 = 1f / (core * core), CoreHeat = Math.Max(0f, r.coreHeat),
                BoundRadius = Math.Max(spread * BoundSpreads, core * BoundSpreads),
                BoundHeight = Math.Max(layer * BoundLayers, bellsHeight + 1f),
                CabinReach2 = CabinReach * CabinReach, InvHotPath = 1f / Math.Max(0.05f, r.hotPath),
                CabinX = cabinFromSpot.X, CabinY = cabinFromSpot.Y, CabinZ = cabinFromSpot.Z, MostAngle = Math.Max(0f, r.mostAngle),
                InvEddy = 1f / Math.Max(0.05f, r.eddy), InvFine = 1f / Math.Max(0.05f, r.fineEddy), Scroll = Scroll, FineScroll = FineScroll,
            };
        }

        // ------------------------------------------------------------------ the shader's sums, step for step

        /// <summary>
        /// The stretch of a line of sight the hot air is added up over: inside the bound (a round column about the spot,
        /// from the ground up), beyond the near plane and the cabin's wall when the eye is inside the cabin, and short of
        /// whatever the pixel shows. False when there is none (the shader leaves the pixel as it is).
        /// </summary>
        /// <param name="rel">The eye, measured from the spot.</param>
        /// <param name="dir">The line of sight, of length 1.</param>
        /// <param name="distance">How far along it the pixel's surface is (the sky is the far plane).</param>
        public static bool Stretch(in ShimmerUniforms u, P3 rel, P3 dir, float near, float distance, out float t0, out float t1)
        {
            P3 up = u.Up;
            t0 = near;
            t1 = distance;
            // From inside the cabin, nothing nearer than its wall: the hot air is all outside. Asked first, as the
            // shader asks it: from the seat most of the view is the cabin, and those pixels go no further.
            P3 fromCabin = rel - u.CabinFromSpot;
            float cb = P3.Dot(fromCabin, dir), cc = P3.Dot(fromCabin, fromCabin) - u.CabinReach2;
            if (cc < 0f)
            {
                t0 = Math.Max(t0, -cb + (float)Math.Sqrt(cb * cb - cc));
                if (t1 <= t0) return false;
            }
            float h0 = P3.Dot(rel, up), hd = P3.Dot(dir, up);
            P3 relFlat = rel - up * h0, dirFlat = dir - up * hd;
            float a = P3.Dot(dirFlat, dirFlat), b = P3.Dot(relFlat, dirFlat), c = P3.Dot(relFlat, relFlat) - u.BoundRadius * u.BoundRadius;
            if (a > 1e-6f)
            {
                float disc = b * b - a * c;
                if (disc <= 0f) return false;
                float root = (float)Math.Sqrt(disc);
                t0 = Math.Max(t0, (-b - root) / a);
                t1 = Math.Min(t1, (-b + root) / a);
            }
            else if (c > 0f) return false;
            if (Math.Abs(hd) > 1e-6f)
            {
                float ta = -h0 / hd, tb = (u.BoundHeight - h0) / hd;
                t0 = Math.Max(t0, Math.Min(ta, tb));
                t1 = Math.Min(t1, Math.Max(ta, tb));
            }
            else if (h0 < 0f || h0 > u.BoundHeight) return false;
            return t1 > t0;
        }

        /// <summary>How hot the air is at a point measured from the spot: the layer over the ground and the column of exhaust.</summary>
        public static float Density(in ShimmerUniforms u, P3 p) => Layer(u, p) + Core(u, p);

        /// <summary>The layer of hot air over the ground, thickest under the engines, thinning across the ground and with height.</summary>
        public static float Layer(in ShimmerUniforms u, P3 p)
        {
            P3 up = u.Up;
            float h = P3.Dot(p, up);
            float r2 = Math.Max(P3.Dot(p, p) - h * h, 0f);
            return (float)Math.Exp(-(r2 * u.InvSpread2 + h * u.InvLayer));
        }

        /// <summary>The column of exhaust between the engine bells and the ground: narrow and hotter than the layer.</summary>
        public static float Core(in ShimmerUniforms u, P3 p)
        {
            P3 up = u.Up;
            float h = P3.Dot(p, up);
            float r2 = Math.Max(P3.Dot(p, p) - h * h, 0f);
            return u.CoreHeat * (float)Math.Exp(-r2 * u.InvCore2) * Clamp01(u.Bells - h);
        }

        /// <summary>Steps across the column of exhaust where a line of sight passes it (the shader's OA_SHIM_CORE_STEPS).</summary>
        public const int CoreSteps = 4;
        /// <summary>
        /// The column is added up within this many of its widths either side of where a line passes nearest its middle
        /// (OA_SHIM_CORE_REACH): two widths hold all but a two-hundredth of it.
        /// </summary>
        public const float CoreReach = 2f;
        /// <summary>
        /// A line that never comes nearer the column's middle than the square root of this many of its widths squared
        /// passes air at most e^-9 of the column's heat, and is not stepped across it (OA_SHIM_CORE_FAR).
        /// </summary>
        public const float CoreFar = 9f;

        /// <summary>
        /// The hot air along the stretch from <paramref name="t0"/> to <paramref name="t1"/>, each step weighed by the
        /// lever (1 - t / distance)², in metres of the hottest air; and where along the line it mostly is. The layer over
        /// the ground is broad and smooth, so <see cref="Steps"/> along the whole stretch add it up. The column of
        /// exhaust is under two metres across, which steps metres apart would hit on one pixel and miss on the next (the
        /// picture would sparkle where the line passes it), so it is added up in <see cref="CoreSteps"/> across the
        /// stretch where the line passes it (<see cref="CoreSpan"/>).
        /// </summary>
        public static float HotAir(in ShimmerUniforms u, P3 rel, P3 dir, float distance, float t0, float t1, out float centre)
        {
            float hot = 0f, moment = 0f, weight = 0f;
            float stride = (t1 - t0) / Steps;
            for (int i = 0; i < Steps; i++)
            {
                float t = t0 + (i + 0.5f) * stride;
                float lever = 1f - t / distance;
                float w = Layer(u, rel + dir * t) * lever * lever * stride;
                float near = Near(t);
                hot += w;
                moment += w * near * t;
                weight += w * near;
            }
            if (CoreSpan(u, rel, dir, t0, t1, out float c0, out float c1))
            {
                float across = (c1 - c0) / CoreSteps;
                for (int i = 0; i < CoreSteps; i++)
                {
                    float t = c0 + (i + 0.5f) * across;
                    float lever = 1f - t / distance;
                    float w = Core(u, rel + dir * t) * lever * lever * across;
                    float near = Near(t);
                    hot += w;
                    moment += w * near * t;
                    weight += w * near;
                }
            }
            centre = moment / Math.Max(weight, 1e-9f);
            return hot;
        }

        /// <summary>Metres (OA_SHIM_NEAR): the ripples are read in the hot air within about this of the eye.</summary>
        public const float NearReach = 12f;

        /// <summary>
        /// How much the hot air this far along a line counts toward where its ripples are read: 1 at the eye, a quarter
        /// at <see cref="NearReach"/>, under a fiftieth at three times that. It never depends on what the pixel shows, so
        /// where the ground's distance runs quickly from row to row (looking along it), neighbouring rows read their
        /// ripples in the same air and swim together instead of each on its own.
        /// </summary>
        public static float Near(float t)
        {
            float k = t / NearReach;
            float d = 1f + k * k;
            return 1f / (d * d);
        }

        /// <summary>
        /// The stretch of a line of sight (inside <paramref name="t0"/> to <paramref name="t1"/>) where it passes the
        /// column of exhaust: within <see cref="CoreReach"/> of the column's widths either side of where it comes
        /// nearest the column's middle, and below the bells. False when it passes nowhere near.
        /// </summary>
        public static bool CoreSpan(in ShimmerUniforms u, P3 rel, P3 dir, float t0, float t1, out float c0, out float c1)
        {
            c0 = t0;
            c1 = t1;
            P3 up = u.Up;
            float h0 = P3.Dot(rel, up), hd = P3.Dot(dir, up);
            P3 relFlat = rel - up * h0, dirFlat = dir - up * hd;
            float a = P3.Dot(dirFlat, dirFlat), b = P3.Dot(relFlat, dirFlat);
            float nearest2 = P3.Dot(relFlat, relFlat);
            if (a > 1e-4f)
            {
                float mid = -b / a;
                float reach = CoreReach / (float)Math.Sqrt(u.InvCore2 * a);
                c0 = Math.Max(c0, mid - reach);
                c1 = Math.Min(c1, mid + reach);
                nearest2 = Math.Max(0f, nearest2 - b * b / a);
            }
            if (nearest2 * u.InvCore2 > CoreFar) return false;
            if (Math.Abs(hd) > 1e-6f)
            {
                float tb = (u.Bells - h0) / hd;
                if (hd > 0f) c1 = Math.Min(c1, tb);
                else c0 = Math.Max(c0, tb);
            }
            else if (h0 >= u.Bells) return false;
            return c1 > c0;
        }

        /// <summary>How strongly a line of sight with this much hot air is bent, 0 to the heat (never more): the square root, eased.</summary>
        public static float Strength(float hotAir, float heat, float invHotPath) =>
            heat * (1f - (float)Math.Exp(-Math.Sqrt(Math.Max(0f, hotAir) * invHotPath)));

        /// <summary>
        /// Which way the hot air at <paramref name="q"/> (measured from the spot) throws a line of sight, as shares of the
        /// most across and up the screen; never longer than 1. Rising noise on a turned grid (the game's OA_Noise), so
        /// the ripples climb with the air and never pulse as they cross the grid.
        /// </summary>
        public static void Ripple(in ShimmerUniforms u, P3 q, out float x, out float y)
        {
            P3 up = u.Up;
            P3 m = (q - up * u.Scroll) * u.InvEddy;
            P3 f = (q - up * u.FineScroll) * u.InvFine;
            float fine = Turned(f.X + FineAt, f.Y + FineAt, f.Z + FineAt) * 2f - 1f;
            x = Turned(m.X, m.Y, m.Z) * 2f - 1f + fine * FineIntoX;
            y = Turned(m.X + SecondAt, m.Y + SecondAt, m.Z + SecondAt) * 2f - 1f + fine * FineIntoY;
            float length = (float)Math.Sqrt(x * x + y * y);
            if (length > 1f)
            {
                x /= length;
                y /= length;
            }
        }

        /// <summary>
        /// What the shader does for one pixel: how far its line of sight is bent, in radians across and up the screen.
        /// False when the pixel is left as it is. <paramref name="eye"/> is in the same space as the uniforms (the world's).
        /// </summary>
        public static bool Bend(in ShimmerUniforms u, P3 eye, P3 dir, float near, float distance, out float across, out float upward)
        {
            across = upward = 0f;
            // Too faint to bend anything anywhere (the warm-up's frames): left before any work, as the shader leaves.
            if (u.Strength < Faintest) return false;
            P3 rel = eye - u.Spot;
            if (!Stretch(u, rel, dir, near, distance, out float t0, out float t1)) return false;
            float hot = HotAir(u, rel, dir, distance, t0, t1, out float centre);
            float s = Strength(hot, u.Strength, u.InvHotPath);
            if (s < Faintest) return false;
            Ripple(u, rel + dir * centre, out float x, out float y);
            across = x * s * u.MostAngle;
            upward = y * s * u.MostAngle;
            return true;
        }

        /// <summary>Lines of sight <see cref="MostPixels"/> looks along: columns and rows across the picture, corner to corner, and the horizon in each column.</summary>
        public const int LookColumns = 5, LookRows = 5;
        /// <summary>
        /// From the pilot's seat, the sine of the steepest a line of sight can point below the ship's own level and still
        /// leave the cabin through its glass: the front window's sill is about 11 degrees under the seated eye, and this
        /// allows a few degrees more. From the seat a steeper line ends inside the cabin, so <see cref="MostPixels"/>
        /// takes the steepest the glass shows in its place. Measured against the ship's up, so a ship leaning at lift-off needs no allowance. Held to the
        /// cabin's shape by the rule test <c>FromTheSeat_NoLineThroughTheGlass_PointsFurtherDownThanSeatDownmost</c>.
        /// Anywhere else every line counts: standing, a side window shows the ground nearly 50 degrees down, and from the
        /// lift's well an open hatch shows it straight down.
        /// </summary>
        public const float SeatDownmost = 0.23f;
        /// <summary>An eye this near the pilot's seated eye (metres, in ship space) is the seat's: seated, the eye is exactly there (the launch's shake only turns it).</summary>
        public const float SeatReach = 0.02f;

        /// <summary>
        /// The sine of the steepest line of sight below the ship's level that can leave the cabin from an eye here (in
        /// ship space): <see cref="SeatDownmost"/> from the seat, otherwise 1 (every line counts).
        /// </summary>
        public static float Downmost(P3 eyeInShip) => (eyeInShip - ShipLayout.SeatedEye).Length < SeatReach ? SeatDownmost : 1f;
        /// <summary>How far a line of sight that meets no ground runs: to the sky, at the eye camera's far plane.</summary>
        public const float SkyDistance = 300000f;

        /// <summary>
        /// The most the hot air could move a pixel of a camera's picture now, in pixels: the strength of the bend (at the
        /// most the ripples make of it) along lines of sight across the picture, corner to corner, and along the horizon in
        /// each column (from an eye in the hot air the most bent line is near it), each ending on the flat ground through
        /// the spot or at the sky. It does not see the scene, so it errs on the large side (from the cabin, a line that
        /// really ends on a wall is taken on through it into the hot air; from the seat, a line steeper than the glass
        /// shows is lifted to the steepest it shows, <paramref name="downmost"/>); and it is cheap, 30 lines. The
        /// shimmer is drawn for a camera only while this is at least <see cref="ShimmerRules.showPixels"/> (<see cref="Judge"/>).
        /// </summary>
        /// <param name="eye">The camera, in the uniforms' space; <paramref name="forward"/>, <paramref name="right"/> and
        /// <paramref name="viewUp"/> its axes, each of length 1.</param>
        /// <param name="fovDegrees">Its field of view top to bottom; <paramref name="aspect"/> its width over its height.</param>
        /// <param name="shipUp">The ship's up, in the uniforms' space, and <paramref name="downmost"/> the sine of the
        /// steepest line under the ship's level the eye can see out along (<see cref="Downmost"/>): a steeper one is lifted
        /// to it, the same way round. 1, the default, takes every line as it is.</param>
        public static float MostPixels(in ShimmerUniforms u, P3 eye, P3 forward, P3 right, P3 viewUp, float fovDegrees, float aspect, float near, int pictureHeight,
            P3 shipUp = default, float downmost = 1f)
        {
            if (u.Strength < Faintest || u.MostAngle <= 0f) return 0f;
            float tanY = (float)Math.Tan(fovDegrees * Math.PI / 360.0), tanX = tanY * aspect;
            P3 rel = eye - u.Spot, up = u.Up;
            downmost = Math.Max(0f, downmost);
            if (downmost < 1f) shipUp = shipUp.Unit();
            float h0 = P3.Dot(rel, up);
            float forwardUp = P3.Dot(forward, up), rightUp = P3.Dot(right, up), viewUpUp = P3.Dot(viewUp, up);
            float most = 0f;
            for (int i = 0; i < LookColumns; i++)
            {
                float x = LookColumns > 1 ? -1f + 2f * i / (LookColumns - 1) : 0f;
                for (int j = 0; j <= LookRows; j++)
                {
                    float y;
                    if (j < LookRows) y = LookRows > 1 ? -1f + 2f * j / (LookRows - 1) : 0f;
                    else
                    {
                        // Where this column of the picture meets the horizon, if it does.
                        if (Math.Abs(viewUpUp * tanY) < 1e-5f) continue;
                        y = -(forwardUp + x * tanX * rightUp) / (viewUpUp * tanY);
                        if (y < -1f || y > 1f) continue;
                    }
                    P3 dir = (forward + right * (x * tanX) + viewUp * (y * tanY)).Unit();
                    if (downmost < 1f)
                    {
                        // Only the glass looks out: the steepest line it shows, the same way round, stands for this one.
                        float down = P3.Dot(dir, shipUp);
                        if (down < -downmost)
                        {
                            P3 flat = dir - shipUp * down;
                            float flatLength = flat.Length;
                            if (flatLength < 1e-4f) continue;
                            dir = flat * ((float)Math.Sqrt(1f - downmost * downmost) / flatLength) - shipUp * downmost;
                        }
                    }
                    float hd = P3.Dot(dir, up);
                    float distance = hd < -1e-4f && h0 > 0f ? Math.Min(SkyDistance, h0 / -hd) : SkyDistance;
                    if (!Stretch(u, rel, dir, near, distance, out float t0, out float t1)) continue;
                    float s = Strength(HotAir(u, rel, dir, distance, t0, t1, out _), u.Strength, u.InvHotPath);
                    if (s > most) most = s;
                }
            }
            return Pixels(most * u.MostAngle, fovDegrees, pictureHeight);
        }

        /// <summary>
        /// True when the scene's colour where the bent line lands may be used: never from something nearer than the
        /// pixel's own surface (eye depths, in metres).
        /// </summary>
        public static bool TakesFrom(float depthHere, float depthThere) => !(depthThere < depthHere * LeakShare - LeakMetres);

        /// <summary>Pixels a bend of this many radians moves the middle of a picture this many pixels high, at this field of view (degrees, top to bottom).</summary>
        public static float Pixels(float radians, float fovDegrees, int pictureHeight) =>
            radians * pictureHeight * 0.5f / (float)Math.Tan(fovDegrees * Math.PI / 360.0);

        /// <summary>
        /// The column the shader is drawn on: a prism round a circle one unit in radius (its flat sides touch the circle,
        /// so the whole round column lies inside it) and one high, standing on its origin (+Y up), closed top and bottom,
        /// every triangle wound to face out (Unity's front face: clockwise seen from outside). Drawn with its front faces
        /// culled, it covers each pixel whose line of sight passes through it exactly once, from inside or out. The
        /// shader works out the true round column; the mesh only has to cover it.
        /// </summary>
        public static void Column(int sides, out P3[] corners, out int[] triangles)
        {
            sides = Math.Max(3, sides);
            corners = new P3[sides * 2 + 2];
            triangles = new int[sides * 12];
            // The corners stand out past the circle so the middle of each flat side touches it.
            double reach = 1.0 / Math.Cos(Math.PI / sides);
            for (int i = 0; i < sides; i++)
            {
                double a = i * Math.PI * 2.0 / sides;
                float x = (float)(Math.Cos(a) * reach), z = (float)(Math.Sin(a) * reach);
                corners[i] = new P3(x, 0f, z);
                corners[sides + i] = new P3(x, 1f, z);
            }
            int bottom = sides * 2, top = bottom + 1;
            corners[bottom] = new P3(0f, 0f, 0f);
            corners[top] = new P3(0f, 1f, 0f);
            int k = 0;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                // The side: (b_i, t_i, b_j) and (b_j, t_i, t_j).
                triangles[k++] = i; triangles[k++] = sides + i; triangles[k++] = j;
                triangles[k++] = j; triangles[k++] = sides + i; triangles[k++] = sides + j;
                // The top faces up, the bottom down.
                triangles[k++] = top; triangles[k++] = sides + j; triangles[k++] = sides + i;
                triangles[k++] = bottom; triangles[k++] = i; triangles[k++] = j;
            }
        }

        /// <summary>The game shader's noise on the turned grid (OA_ShimTurned, the same turn as the Celestial effects' OA_FxTurned).</summary>
        public static float Turned(float x, float y, float z) => CelestialLooks.TurnedNoise(x, y, z);

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
