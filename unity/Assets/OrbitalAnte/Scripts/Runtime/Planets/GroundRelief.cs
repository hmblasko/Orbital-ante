using System;
using OrbitalAnte.Core;

namespace OrbitalAnte.Planets
{
    /// <summary>
    /// The fine relief and break-up of colour the ground shader lays on a world's ground near the eye (OA_Ground in
    /// OA_Terrain.shader), as plain sums: the shader's own numbers, step for step, so <c>tools/terrain_view</c> can draw
    /// them and the rule tests can judge them. Change the two together (rule test
    /// <c>GroundReliefTests.TheShader_UsesTheSameNumbers_AsTheseSums</c>).
    ///
    /// The ground mesh is squares 1.7 m across at its finest, far too coarse for the grit, stones and small hummocks that
    /// make ground look like ground, so they are worked out for every dot of the picture: soils a few tens of metres
    /// across, hummocks a couple of metres across, stones underfoot. Each layer fades out before its bumps would be
    /// smaller than what one dot covers, or light would crawl over far ground seen at a low angle.
    ///
    /// Sand (Ralph loop pass 18): the dunes' sand, the share <see cref="PlanetTerrain.Sand"/> gives (the same share the
    /// ground's colour and the Ambusher's world are made from), reaches the shader as the fourth number of the ground's
    /// "up" (TEXCOORD0.w), written as how much is <i>not</i> sand (<see cref="Packed"/>), so a mesh that carries no fourth
    /// number reads as no sand and looks as it always did. It is drawn as sand over a narrow band of that share
    /// (<see cref="Shown"/>, <see cref="EdgeFrom"/> to <see cref="EdgeTo"/>), round the share where the ground's colour
    /// turns to sand and the Ambusher's sand begins, so the stones end and the ripples begin where the colour changes,
    /// not over the tens of metres the share can take to climb. Stones and their grit lie only on ground that is not
    /// sand, and the hummocks are lower on it (<see cref="HummocksOnSand"/>); in their place the wind's ripples run
    /// across the sand: crests about <see cref="Wave"/> apart, a steep side and a gentle one (<see cref="Skew"/>, eased
    /// out first as the wave spans fewer dots, <see cref="SkewGoneDots"/>), wandering a little (<see cref="Wander"/>),
    /// stronger in some patches than others and broken in the hummocks' hollows (<see cref="BreakFrom"/>), left off
    /// slopes too steep to keep them (a dune's slip face, <see cref="SlipFrom"/>) and near a world's poles, where crests
    /// drawn round its axis would close into rings (<see cref="PoleFrom"/>), and drawn only while a wave spans enough
    /// dots of the picture not to shimmer (<see cref="GoneDots"/>, <see cref="FullDots"/>). Walking onto sand, the ground
    /// underfoot says so: no stones, ripples.
    /// </summary>
    public static class GroundRelief
    {
        // ------------------------------------------------------------------ the layers every ground has

        /// <summary>Soils a few tens of metres across: the noise's scale, per metre.</summary>
        public const double BroadScale = 0.043;
        /// <summary>Hummocks a couple of metres across: scale per metre, and where the noise is read from.</summary>
        public const double MidScale = 0.62, MidShift = 7.0;
        /// <summary>Stones underfoot: scale per metre on the turned grid, and where the noise is read from.</summary>
        public const double FineScale = 3.4, FineShift = 23.0;
        /// <summary>Beyond these ranges (metres) the hummocks and the stones are not drawn.</summary>
        public const double MidReach = 150.0, FineReach = 42.0;
        /// <summary>The hummocks and stones fade as one dot of the picture covers more ground: 1.5 less this times the dot's size in metres.</summary>
        public const double MidFootprint = 1.24, FineFootprint = 6.8;
        /// <summary>Metres of height a hummock's and a stone's noise gives at full swing.</summary>
        public const double MidRelief = 0.16, StoneRelief = 0.05;
        /// <summary>How much each layer lightens or darkens the ground's colour at full swing.</summary>
        public const double BroadValue = 0.12, MidValue = 0.11, FineValue = 0.10;
        /// <summary>How far a stone's colour goes toward a pale grey.</summary>
        public const double StoneGrey = 0.45;
        /// <summary>Where the soils' noise is high, the ground's red and blue are multiplied by these (it drifts warmer).</summary>
        public const double DriftR = 1.05, DriftB = 0.93;

        // ------------------------------------------------------------------ sand

        /// <summary>Metres from one ripple's crest to the next (on the equator; a little more toward the poles).</summary>
        public const double Wave = 0.7;
        /// <summary>Metres from a ripple's trough to its crest at full strength.</summary>
        public const double Height = 0.04;
        /// <summary>How lopsided a ripple is: at 0.6 its steep side is about three times as steep as its gentle one (0.35 against 0.12).</summary>
        public const double Skew = 0.6;
        /// <summary>How many waves the crests wander back and forth by over the hummocks' noise (a couple of metres).</summary>
        public const double Wander = 0.35;
        /// <summary>How many waves the crests are pushed by over the soils' noise (tens of metres): they turn a little from patch to patch.</summary>
        public const double Bend = 3.0;
        /// <summary>How much paler a crest is than a trough, at full strength (a share of the colour).</summary>
        public const double Tone = 0.04;
        /// <summary>The share of the hummocks' height kept on sand: dunes are smoother than soil.</summary>
        public const double HummocksOnSand = 0.4;
        /// <summary>Ripples are drawn at full strength while a wave spans this many dots of the picture, and gone at <see cref="GoneDots"/>.</summary>
        public const double FullDots = 8.0, GoneDots = 4.0;
        /// <summary>The ground's slope (its mesh's up against the world's) between which ripples fade out: a dune's slip face keeps none.</summary>
        public const double SlipFrom = 0.82, SlipTo = 0.93;
        /// <summary>How far from the world's axis (the length of up across it) ripples fade in: crests run round the axis, so they would close into rings at a pole.</summary>
        public const double PoleFrom = 0.35, PoleTo = 0.6;
        /// <summary>Ripples are this strong at the least of the broad noise, and stronger by this over its swing: some patches are rippled more than others.</summary>
        public const double PatchLeast = 0.55, PatchSwing = 0.9;
        /// <summary>
        /// The share of sand over which the ground is drawn from no sand to all sand: round the worm's sand
        /// (<c>LandFieldRules.sandAtLeast</c>, 0.5) and wider than the band the ground's colour turns over
        /// (<see cref="PlanetTerrain.SandEdgeFrom"/> to <see cref="PlanetTerrain.SandEdgeTo"/>), so the relief never
        /// changes much where the colour does not.
        /// </summary>
        public const double EdgeFrom = 0.4, EdgeTo = 0.6;
        /// <summary>
        /// A ripple's steep side is a finer pattern than the wave (its sharpness is in harmonics two and three times
        /// finer), so it is drawn in full while a wave spans this many dots of the picture and gone at
        /// <see cref="SkewGoneDots"/>, before the wave itself fades (<see cref="FullDots"/>): from there out the ripples
        /// are plain waves, and nothing finer than four dots is ever drawn.
        /// </summary>
        public const double SkewFullDots = 12.0, SkewGoneDots = 8.0;
        /// <summary>
        /// Ripples fade out where the hummocks' noise is low (the hollows between them), from none at the first to full at
        /// the second: the crests break and end, as real ripple fields' do, never one unbroken corduroy.
        /// </summary>
        public const double BreakFrom = 0.25, BreakTo = 0.5;

        /// <summary>How much of the ground is drawn as sand for a share of sand (the shader's <c>smoothstep(OA_SAND_EDGE_FROM, OA_SAND_EDGE_TO, ...)</c>).</summary>
        public static double Shown(double sand) => Smooth(EdgeFrom, EdgeTo, Clamp01(sand));

        /// <summary>What the ground mesh carries for a share of sand: how much is not sand, so a mesh with no fourth number (read as 1) is no sand.</summary>
        public static float Packed(double sand) => (float)(1.0 - Clamp01(sand));

        /// <summary>The share of sand back from what the mesh carries, as the shader reads it (<c>saturate(1.0 - direction.w)</c>).</summary>
        public static double Unpacked(double carried) => Clamp01(1.0 - carried);

        /// <summary>The noise layers at one place, as <see cref="Relief"/> works them out, for <see cref="Colour"/>.</summary>
        public struct Layers
        {
            public double Broad, Mid, Fine, Stone, NearMid, NearFine, Ripple, RippleOn, Sand;
        }

        /// <summary>
        /// How far the fine relief lifts the ground at a place, in metres (OA_Ground's <c>relief</c>), and the layers it
        /// worked out. <paramref name="place"/> is the place in metres in the ground's own space (a world's: its middle at
        /// the origin, its axis along y); <paramref name="up"/> the world's up there; <paramref name="sand"/> how much of
        /// the ground is drawn as sand (<see cref="Shown"/> of the share the mesh carries, as the shader hands it to
        /// OA_Ground); <paramref name="flat"/> the ground mesh's own up against it (1 level); <paramref name="footprint"/>
        /// how much ground one dot of the picture covers (the shader's <c>length(fwidth(place))</c>);
        /// <paramref name="amount"/> the Ground Relief dial, less where the far-away picture has taken over.
        /// </summary>
        public static double Relief(Vec3d place, Vec3d up, double sand, double flat, double range, double footprint, double amount, out Layers l)
        {
            l = new Layers { Mid = 0.5, Fine = 0.5, Sand = Clamp01(sand) };
            if (amount < 0.004) return 0.0;
            l.NearMid = Clamp01(1.0 - range / MidReach) * Clamp01(1.5 - footprint * MidFootprint);
            double nearFine = Clamp01(1.0 - range / FineReach);
            l.NearFine = nearFine * nearFine * Clamp01(1.5 - footprint * FineFootprint);
            l.Broad = Noise(place.X * BroadScale, place.Y * BroadScale, place.Z * BroadScale);
            if (l.NearMid > 0.0) l.Mid = Noise(place.X * MidScale + MidShift, place.Y * MidScale + MidShift, place.Z * MidScale + MidShift);
            double rock = 1.0 - l.Sand;
            if (l.NearFine * rock > 0.0)
            {
                // The finest layer is looked up on a turned grid, so its pattern never lines up with the others.
                double tx = place.X * 0.36 + place.Y * 0.48 - place.Z * 0.8, ty = -place.X * 0.8 + place.Y * 0.6, tz = place.X * 0.48 + place.Y * 0.64 + place.Z * 0.6;
                l.Fine = Noise(tx * FineScale + FineShift, ty * FineScale + FineShift, tz * FineScale + FineShift);
            }
            // Stones are rounded lumps with flatter ground between them, not an even ripple, and lie only off the sand.
            double stone = Clamp01(l.Fine * 1.6 - 0.55);
            l.Stone = stone * stone * rock;
            l.RippleOn = RippleStrength(l.Sand, footprint, flat, up, l.Mid);
            if (l.RippleOn > 0.0) l.Ripple = Ripple(place, l.Mid, l.Broad, footprint) * l.RippleOn;
            double hummocks = 1.0 - l.Sand * (1.0 - HummocksOnSand);
            return ((l.Mid - 0.5) * MidRelief * l.NearMid * hummocks + l.Stone * StoneRelief * l.NearFine + l.Ripple * (0.5 * Height)) * amount;
        }

        /// <summary>
        /// How strongly the ripples are drawn at a place, 0 to 1 before the patches: the share drawn as sand, while a wave
        /// spans enough dots of the picture, off slopes too steep to keep them, away from the world's poles, and out of the
        /// hummocks' hollows (<paramref name="mid"/>, their noise; 0.5 where they are not worked out).
        /// </summary>
        public static double RippleStrength(double sand, double footprint, double flat, Vec3d up, double mid)
        {
            double dots = Dots(footprint);
            double across = Math.Sqrt(up.X * up.X + up.Z * up.Z);
            return Clamp01(sand) * Clamp01((dots - GoneDots) / (FullDots - GoneDots)) * Smooth(SlipFrom, SlipTo, flat) * Smooth(PoleFrom, PoleTo, across)
                * Smooth(BreakFrom, BreakTo, mid);
        }

        /// <summary>How lopsided the ripples are drawn where one dot of the picture covers <paramref name="footprint"/> metres: <see cref="Skew"/> close by, none from <see cref="SkewGoneDots"/> out.</summary>
        public static double SkewAt(double footprint) => Skew * Clamp01((Dots(footprint) - SkewGoneDots) / (SkewFullDots - SkewGoneDots));

        /// <summary>How many dots of the picture one wave spans where one dot covers <paramref name="footprint"/> metres.</summary>
        public static double Dots(double footprint) => Wave / Math.Max(footprint, 1e-4);

        /// <summary>
        /// The ripples' height at a place, -1 (a trough) to 1 (a crest), times how strong its patch is: crests run round the
        /// world's axis (along its lines of latitude), wander by the hummocks' noise and are steeper on one side where a
        /// wave spans dots enough for that to show (<see cref="SkewAt"/>).
        /// </summary>
        public static double Ripple(Vec3d place, double mid, double broad, double footprint)
        {
            double phase = place.Y / Wave + (mid - 0.5) * (2.0 * Wander) + (broad - 0.5) * (2.0 * Bend);
            double turn = (phase - Math.Floor(phase)) * 6.2831853;
            return Math.Sin(turn + SkewAt(footprint) * Math.Sin(turn)) * (PatchLeast + PatchSwing * broad);
        }

        /// <summary>
        /// The ground's colour with the layers' break-up on it (OA_Ground's return): soil drifts a little toward brown or
        /// grey from place to place, stones are paler and greyer, ripples' crests a little paler than their troughs.
        /// </summary>
        public static void Colour(in Layers l, double amount, ref double r, ref double g, ref double b)
        {
            if (amount < 0.004) return;
            double rock = 1.0 - l.Sand;
            double value = (l.Broad - 0.5) * BroadValue + (l.Mid - 0.5) * MidValue * l.NearMid + (l.Fine - 0.5) * FineValue * l.NearFine * rock + l.Ripple * (0.5 * Tone);
            double grey = r * 0.3 + g * 0.5 + b * 0.2;
            double sr = r + (r * DriftR - r) * l.Broad, sg = g, sb = b + (b * DriftB - b) * l.Broad;
            double k = l.Stone * l.NearFine * StoneGrey;
            sr += (grey * 1.12 - sr) * k; sg += (grey * 1.1 - sg) * k; sb += (grey * 1.06 - sb) * k;
            double t = Clamp01(amount);
            r += (sr * (1.0 + value) - r) * t;
            g += (sg * (1.0 + value) - g) * t;
            b += (sb * (1.0 + value) - b) * t;
        }

        /// <summary>
        /// The ground's colour as the soils' drift leaves it on average (the noise's middle, 0.5): the colour something
        /// made of the ground, like the Ambusher's heap, should come out (<see cref="Creatures.HeapLook"/>).
        /// </summary>
        public static void AverageDrift(ref double r, ref double g, ref double b)
        {
            r *= 1.0 + (DriftR - 1.0) * 0.5;
            b *= 1.0 + (DriftB - 1.0) * 0.5;
        }

        /// <summary>The shader's hash (OA_Hash in OA_Look.hlsl), in doubles.</summary>
        public static double Hash(double x, double y, double z)
        {
            x = Frac(x * 0.3183099 + 0.1) * 17.0; y = Frac(y * 0.3183099 + 0.1) * 17.0; z = Frac(z * 0.3183099 + 0.1) * 17.0;
            return Frac(x * y * z * (x + y + z));
        }

        /// <summary>The shader's smooth lumpy noise between 0 and 1 (OA_Noise in OA_Look.hlsl), in doubles.</summary>
        public static double Noise(double x, double y, double z)
        {
            double ix = Math.Floor(x), iy = Math.Floor(y), iz = Math.Floor(z);
            double fx = x - ix, fy = y - iy, fz = z - iz;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            double a = Lerp(Hash(ix, iy, iz), Hash(ix + 1, iy, iz), fx);
            double b = Lerp(Hash(ix, iy + 1, iz), Hash(ix + 1, iy + 1, iz), fx);
            double c = Lerp(Hash(ix, iy, iz + 1), Hash(ix + 1, iy, iz + 1), fx);
            double d = Lerp(Hash(ix, iy + 1, iz + 1), Hash(ix + 1, iy + 1, iz + 1), fx);
            return Lerp(Lerp(a, b, fy), Lerp(c, d, fy), fz);
        }

        static double Frac(double x) => x - Math.Floor(x);
        static double Lerp(double a, double b, double t) => a + (b - a) * t;
        static double Clamp01(double x) => x < 0 ? 0 : x > 1 ? 1 : x;

        static double Smooth(double from, double to, double x)
        {
            double t = Clamp01((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }
    }
}
