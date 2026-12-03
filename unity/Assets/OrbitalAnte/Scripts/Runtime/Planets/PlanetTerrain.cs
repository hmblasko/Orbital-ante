using System;
using System.Collections.Generic;
using OrbitalAnte.Core;

namespace OrbitalAnte.Planets
{
    /// <summary>
    /// The ground of one body as pure rules: how high it is and what colour it is in any direction from the
    /// centre, plus the lists of things placed on it (rocks, ponds, plumes, caves). No Unity types, so it is unit
    /// tested outside the engine, and nothing changes after it is built, so several threads can ask it questions
    /// at once.
    ///
    /// The broad shape of each body depends only on its name, so Mars is always Mars. Landmark formations are
    /// also fixed. Everything else is placed by the run seed.
    /// </summary>
    public sealed class PlanetTerrain
    {
        const int Grid = 20;

        public PlanetProfile Profile { get; }
        public string BodyId { get; }
        /// <summary>Radius of the ground where height is zero, in metres.</summary>
        public double Radius { get; }
        public int Seed { get; }
        /// <summary>How much formations are shrunk on this body compared with an Earth-sized one.</summary>
        public double Scale { get; }
        /// <summary>No ground is lower or higher than these, in metres. Generous estimates, not exact.</summary>
        public double MinHeight { get; private set; }
        public double MaxHeight { get; private set; }
        public bool HasSea => Profile.hasSea;
        public double SeaLevel => Profile.seaLevel;

        public List<Stamp> Stamps { get; } = new List<Stamp>();
        public List<Placement> Placements { get; } = new List<Placement>();
        public List<Pond> Ponds { get; } = new List<Pond>();
        public List<PlumeSite> Plumes { get; } = new List<PlumeSite>();
        public List<Cave> Caves { get; } = new List<Cave>();
        public List<TerrainHole> Holes { get; } = new List<TerrainHole>();

        readonly uint _s;
        int[][] _cells;
        readonly float[] _low, _mid, _high, _cliff, _peak, _shore, _pole, _seaDeep, _sand;
        readonly float _sandShown;
        readonly double _sandLight;
        readonly bool _sandPaler;
        readonly bool _hasShore, _hasPole, _iceShelf;
        readonly float[][] _zoneColors;

        public PlanetTerrain(PlanetProfile profile, string bodyId, double bodyRadius, int seed)
        {
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            BodyId = bodyId ?? profile.bodyId;
            Radius = profile.surfaceRadius > 0 ? profile.surfaceRadius : bodyRadius;
            Seed = seed;
            Scale = Math.Max(0.3, Math.Min(1.15, Math.Sqrt(Radius / 500.0)));
            _s = Noise3.SeedFrom(BodyId);

            _low = ColorUtil.Parse(profile.lowColor);
            _mid = ColorUtil.Parse(profile.midColor);
            _high = ColorUtil.Parse(profile.highColor);
            _cliff = ColorUtil.Parse(profile.cliffColor);
            _peak = ColorUtil.Parse(profile.peakColor);
            _hasShore = !string.IsNullOrEmpty(profile.shoreColor);
            _shore = ColorUtil.Parse(_hasShore ? profile.shoreColor : profile.lowColor);
            _hasPole = !string.IsNullOrEmpty(profile.poleColor);
            _pole = ColorUtil.Parse(_hasPole ? profile.poleColor : "#FFFFFF");
            _seaDeep = ColorUtil.Parse(profile.seaDeepColor);
            _iceShelf = profile.hasSea && _hasPole && profile.seaLiquid == Liquid.Water;
            _zoneColors = new float[profile.zones.Count][];
            for (int i = 0; i < _zoneColors.Length; i++) _zoneColors[i] = ColorUtil.Parse(profile.zones[i].color);

            _sand = SandColour(profile, _low, _mid, out _sandShown, out _sandPaler);
            _sandLight = Lightness(_sand);

            _cells = new int[CubeSphere.Faces * Grid * Grid][];
            FormationGenerator.PlaceStamps(this);
            foreach (Stamp s in Stamps) s.SandField = s.Kind == StampKind.Region && IsSandField(s.Formation);
            BuildCells();
            EstimateBounds();
            FormationGenerator.PlaceTheRest(this);
        }

        // ------------------------------------------------------------------ height

        /// <summary>
        /// Height of the ground in a direction, in metres above <see cref="Radius"/>. Bumps smaller than
        /// <paramref name="minWavelength"/> are left out, for cheap far-away ground.
        /// </summary>
        public double Height(Vec3d direction, double minWavelength = 0) => Sample(direction, minWavelength).Height;

        public TerrainPoint Sample(Vec3d direction, double minWavelength = 0)
        {
            Vec3d p = direction * Radius;
            var point = new TerrainPoint();
            ApplyStamps(direction, p, minWavelength, ref point);
            point.Height += Base(direction, p, minWavelength, point.Flatten, out double dunes) + point.Cut;
            if (dunes > point.Sand) point.Sand = (float)Math.Min(1.0, dunes);
            return point;
        }

        /// <summary>The broad lie of the land with no formations and no small hills. Used to decide what goes where.</summary>
        public double CoarseHeight(Vec3d direction)
        {
            return Base(direction, direction * Radius, Profile.hillWavelength * 0.9, 1.0 / 0.85, out _);
        }

        public Vec3d SurfacePoint(Vec3d direction) => direction * (Radius + Height(direction));

        /// <summary>The roughest country's hills, next to the hill height on the profile.</summary>
        const double RoughMost = 1.25;

        /// <summary>
        /// Worn mountains come out lower than plain ridged ones (their finer layers are held back on the flanks),
        /// by about a quarter at Earth's wear. This puts the height back, so wear changes their shape, not their size.
        /// </summary>
        static double MountainGain(double erosion) => 1.0 + 0.3 * Noise3.Clamp01(erosion * 1.5);

        /// <summary>
        /// The landforms you steer toward: great canyons, knife-edged ridges, fields of rock towers and seas of
        /// dunes. Each world has its own mix (the dials on its profile). Two broad patterns divide a world into
        /// kinds of country, so towers gather in tower country and dunes in dune country, with ordinary land between.
        /// </summary>
        /// <param name="dunes">How much of their height the dune country's dunes are drawn at here (<see cref="DuneCountry"/>), for the colour.</param>
        /// <param name="duneBed">Stop short of the dunes: the ground they are laid on (for <see cref="Sand"/>'s shore).</param>
        double Standouts(Vec3d p, Vec3d q, double height, double minW, double keep, out double dunes, bool duneBed = false)
        {
            PlanetProfile f = Profile;
            dunes = 0;
            // Each kind of landform keeps to its own country.
            double countryA = f.ridgeHeight > 0 || f.spireHeight > 0 || f.duneHeight > 0 ? Noise3.Perlin(p, CountrySize, _s + 31) : 0;

            if (f.canyonDepth > 0)
            {
                // Cut down toward a bed that is never below the canyon floor of the world, so no canyon floods
                // or bottoms out, and lower ground is never left standing above higher ground beside it.
                double floor = f.hasSea ? f.seaLevel + 2.5 : f.continentBias - f.continentHeight * 0.7;
                double room = Math.Min(f.canyonDepth, height - floor);
                if (room > 0)
                {
                    double d = Math.Abs(Noise3.Perlin(q, f.canyonWavelength, _s + 33)) / f.canyonWidth;
                    if (d < 1)
                    {
                        // A level floor, then walls that rise in two steep pitches with a ledge between.
                        double wall = Noise3.Smooth(0.4, 0.62, d) * 0.55 + Noise3.Smooth(0.72, 0.95, d) * 0.45;
                        height -= (1 - wall) * room * keep;
                    }
                }
            }

            if (f.ridgeHeight > 0)
            {
                double where = Noise3.Smooth(0.08, 0.3, countryA) * keep;
                if (where > 0)
                {
                    double d = Math.Abs(Noise3.Perlin(q, f.ridgeWavelength, _s + 34)) / 0.085;
                    if (d < 1)
                    {
                        // A knife edge on top flaring to a broad foot, its crest rising in teeth and dropping to
                        // gaps along its length, its flanks ribbed where rock has fallen away.
                        double crest = 1 - d;
                        double shape = crest * crest * (0.3 + 0.7 * crest);
                        double along = 0.6 + 0.4 * Noise3.Perlin(p, f.ridgeWavelength * 0.23, _s + 35);
                        // The teeth fade out, never switch off, as the ground gets too coarse to carry them.
                        double fine = 1 - Noise3.Smooth(12, 30, minW);
                        double teeth = fine > 0 ? Noise3.Lerp(0.45, Noise3.Ridged(p, 30, 2, _s + 39, minW), fine) : 0.45;
                        height += shape * along * (0.72 + 0.6 * teeth * crest) * f.ridgeHeight * where;
                    }
                }
            }

            if (f.spireHeight > 0 && minW < f.spireSpacing * 1.34)
            {
                double away = 1 - Noise3.Smooth(0.05, 0.25, countryA);
                double where = away > 0 ? Noise3.Smooth(0.12, 0.3, Noise3.Perlin(p, CountrySize * 0.8, _s + 32)) * away * keep : 0;
                if (where > 0)
                {
                    double near = Noise3.Cells(p, f.spireSpacing, _s + 36, out _, out uint id);
                    // A little over half the cells carry a tower; each has its own height and girth.
                    double pick = (id & 1023u) / 1023.0;
                    if (pick < 0.55)
                    {
                        double tall = 0.45 + 0.55 * ((id >> 10) & 1023u) / 1023.0;
                        double girth = 0.22 + 0.18 * ((id >> 20) & 1023u) / 1023.0;
                        // No tower is round: its outline bulges, bites in and is cut by gullies. It is never
                        // pulled in to less than 0.47 of its plain size, which turns most ground away at once.
                        double d = 2;
                        if (near * 0.47 < girth)
                        {
                            double edge = 1 + 0.3 * Noise3.Perlin(p, f.spireSpacing * 0.3, _s + 40)
                                            + 0.16 * Noise3.Perlin(p, f.spireSpacing * 0.1, _s + 41)
                                            + (minW < 3 ? 0.07 * (1 - Noise3.Smooth(1.2, 3, minW)) * Noise3.Perlin(p, 2.6, _s + 43) : 0);
                            d = near / girth * edge;
                        }
                        if (d < 1)
                        {
                            // A butte: a long apron of fallen rock at the angle loose stone lies at, a cliff
                            // band of hard rock standing out of it, sometimes a second, narrower one above,
                            // and a top that is broken, never level.
                            double apron = Math.Min(1, (1 - d) / 0.45) * 0.34;
                            double cliffAt = 0.52 + 0.08 * Noise3.Perlin(p, f.spireSpacing * 0.17, _s + 44);
                            double cliff = 1 - Noise3.Smooth(cliffAt - 0.05, cliffAt + 0.05, d);
                            double step = ((id >> 5) & 31u) / 31.0;
                            double upper = 1 - Noise3.Smooth(cliffAt * 0.5, cliffAt * 0.5 + 0.09, d);
                            double firstBand = 0.66 - 0.3 * step;
                            double top = 0.82 + 0.18 * Noise3.Perlin(p, 5.5, _s + 42) + 0.1 * (1 - d / cliffAt);
                            double rise = apron + (1 - 0.34) * (cliff * firstBand + upper * (1 - firstBand) * top);
                            // They fade in as the ground gets fine enough to carry them.
                            double carried = Noise3.Smooth(minW * 0.6, minW * 1.6, f.spireSpacing * girth * 2);
                            height += rise * tall * f.spireHeight * where * carried;
                        }
                    }
                }
            }

            if (f.duneHeight > 0 && !duneBed)
            {
                double where = DuneCountry(countryA, keep, height);
                dunes = where;
                double carried = Noise3.Smooth(minW * 0.6, minW * 1.6, f.duneSpacing * 0.5);
                if (where > 0 && carried > 0)
                {
                    // Crests run across the wind, which blows round a tilted pole; they waver and fork.
                    double phase = (p.X * 0.42 + p.Y * 0.31 + p.Z * 0.85) / f.duneSpacing + Noise3.Perlin(p, f.duneSpacing * 3.5, _s + 37) * 1.4;
                    double part = phase - Math.Floor(phase);
                    // A long windward slope and a short steep slip face.
                    double wave = part < 0.72 ? Noise3.Smooth(0, 0.72, part) : 1 - Noise3.Smooth(0.72, 1, part);
                    double size = 0.55 + 0.45 * Noise3.Perlin(p, f.duneSpacing * 6, _s + 38);
                    height += wave * size * f.duneHeight * where * carried;
                }
            }
            return height;
        }

        /// <summary>The size of one kind of country (tower country, dune country, ridge country), in metres.</summary>
        double CountrySize => Math.Max(260, Profile.hillWavelength * 4.5);

        /// <summary>
        /// How much of their height the dunes of the dune country are drawn at, 0 to 1, from the pattern that divides the
        /// world into kinds of country (<paramref name="countryA"/>), what the formations there leave of the land's own
        /// relief (<paramref name="keep"/>) and, on a world with a sea, the land's height: sand lies in the low country,
        /// not on the heights or under the sea. One sum for the dunes drawn and for <see cref="Sand"/>.
        /// </summary>
        double DuneCountry(double countryA, double keep, double height)
        {
            PlanetProfile f = Profile;
            double where = Noise3.Smooth(0.1, 0.32, -countryA) * keep;
            if (f.hasSea) where *= Noise3.Smooth(f.seaLevel + 1.5, f.seaLevel + 4, height);
            return where;
        }

        /// <summary>The cross-section of a valley: 1 on its line, 0 at its edge, with a flat floor and steepening sides.</summary>
        static double Channel(double value, double width)
        {
            double d = Math.Abs(value) / width;
            if (d >= 1) return 0;
            double side = 1 - Noise3.Smooth(0.12, 1, d);
            return side * (0.6 + 0.4 * side);
        }

        /// <param name="duneBed">
        /// Stop short of the dunes and return the ground they are laid on, there (Ralph loop pass 14, for <see cref="Sand"/>:
        /// the dunes keep off a sea's shore by its height). Only asked where the dunes of the dune country could lie.
        /// </param>
        double Base(Vec3d direction, Vec3d p, double minW, double flatten, out double dunes, bool duneBed = false)
        {
            PlanetProfile f = Profile;
            dunes = 0;
            double cw = f.continentWavelength;
            double ww = cw * 0.7;
            // Pushing the sample point about bends coastlines and ridges so they do not follow the noise's grid.
            var q = new Vec3d(
                p.X + Noise3.Perlin(p, ww, _s + 11) * cw * 0.18,
                p.Y + Noise3.Perlin(p, ww, _s + 12) * cw * 0.18,
                p.Z + Noise3.Perlin(p, ww, _s + 13) * cw * 0.18);

            double height = Noise3.Fbm(q, cw, 4, _s + 1, minW) * f.continentHeight * 1.6 + f.continentBias;

            double keep = 1.0 - 0.85 * flatten;
            if (keep > 0.001)
            {
                double relief = 0;
                // Some regions are rougher than others: calm plains, rolling country, broken hills. Nowhere is dead flat.
                double province = Noise3.Clamp01(0.5 + Noise3.Fbm(p, f.hillWavelength * 6, 2, _s + 2) * 1.2);
                double rough = Noise3.Lerp(1.0 - 0.75 * f.plains, RoughMost, Noise3.Smooth(0.2, 0.85, province));
                relief += Noise3.Eroded(p, f.hillWavelength, 4, _s + 3, f.erosion, minW) * f.hillHeight * 1.6 * rough;
                double mountains = 0;
                if (f.mountainHeight > 0 && f.mountainCoverage > 0)
                {
                    double start = 0.45 - f.mountainCoverage * 0.9;
                    double mask = Noise3.Smooth(start, start + 0.25, Noise3.Fbm(q, f.mountainWavelength * 3.5, 2, _s + 4));
                    if (mask > 0)
                    {
                        mountains = Noise3.ErodedRidged(q, f.mountainWavelength, 5, _s + 5, f.erosion * 0.6, minW) * mask;
                        relief += mountains * f.mountainHeight * 1.5 * MountainGain(f.erosion);
                    }
                }
                if (f.cragHeight > 0 && minW < 26)
                {
                    // Broken rock in the mountains and the rough country; the plains stay smooth (and cost nothing here).
                    double where = Math.Max(mountains * 1.6, Noise3.Smooth(0.45, 0.95, province) * 0.7);
                    if (where > 0.02) relief += (Noise3.Ridged(p, 26, 3, _s + 7, minW) - 0.3) * f.cragHeight * Math.Min(1, where);
                }
                height += relief * keep;

                if (f.valleyDepth > 0)
                {
                    // Winding valleys follow the lines where a broad pattern crosses zero. They cut deepest into
                    // high ground and die away toward the lowlands, the way rivers leave the hills.
                    double floor = f.hasSea ? f.seaLevel + 1.5 : f.continentBias - f.continentHeight * 0.5;
                    double room = Noise3.Smooth(floor, floor + f.valleyDepth * 1.6, height);
                    if (room > 0)
                    {
                        double vw = f.valleyWavelength;
                        double cut = Channel(Noise3.Perlin(q, vw, _s + 9), f.valleyWidth);
                        // Side valleys, narrower and shallower, joining the main ones.
                        // They fade in as the ground gets fine enough to carry them, so none pops into being.
                        double carried = Noise3.Smooth(minW * 0.5, minW * 2, vw * 0.4 * f.valleyWidth * 2);
                        if (carried > 0)
                        {
                            cut = Math.Max(cut, 0.5 * carried * Channel(Noise3.Perlin(q, vw * 0.4, _s + 10), f.valleyWidth * 1.3));
                        }
                        height -= cut * f.valleyDepth * room * keep;
                    }
                }

                if (f.terraceStep > 0 && f.terraceCoverage > 0)
                {
                    double start = 0.42 - f.terraceCoverage * 0.9;
                    double stepped = Noise3.Smooth(start, start + 0.2, Noise3.Perlin(p, f.hillWavelength * 6, _s + 14) * 0.8) * keep;
                    if (stepped > 0)
                    {
                        // Benches do not run dead level: the layers tilt and wander a little.
                        double t = (height + Noise3.Perlin(p, f.hillWavelength * 2.2, _s + 15) * f.terraceStep * 0.8) / f.terraceStep;
                        double whole = Math.Floor(t), part = t - whole;
                        // A flat tread, then a steep riser.
                        double riser = Noise3.Smooth(0.62, 0.95, part);
                        double bench = (whole + 0.5 + (riser - 0.5) * 0.9 + (part - 0.5) * 0.1) * f.terraceStep;
                        height += (bench - t * f.terraceStep) * stepped;
                    }
                }
                if (f.canyonDepth > 0 || f.ridgeHeight > 0 || f.spireHeight > 0 || f.duneHeight > 0)
                {
                    height = Standouts(p, q, height, minW, keep, out dunes, duneBed);
                }
            }
            if (duneBed) return height;

            if (f.detailHeight > 0) height += Noise3.Fbm(p, f.detailWavelength, 2, _s + 6, minW) * f.detailHeight * 1.6;

            if (_iceShelf)
            {
                // Polar seas freeze over: a shelf of ice a little above the water, so the cap is one white sheet.
                double cap = Noise3.Smooth(f.poleLatitude, f.poleLatitude + 0.04, Math.Abs(direction.Y));
                if (cap > 0)
                {
                    double shelf = f.seaLevel + 1.4 + 0.5 * Noise3.Perlin(p, 30, _s + 8);
                    if (height < shelf) height += (shelf - height) * cap;
                }
            }
            return height;
        }

        /// <summary>
        /// How steep the ground is: 0 flat, 1 a vertical wall. Bumps smaller than <paramref name="minWavelength"/>
        /// are left out, for a cheap answer about the broad lie of far-away ground.
        /// </summary>
        public double SlopeAt(Vec3d direction, double step = 2.0, double minWavelength = 0)
        {
            Vec3d u = direction.AnyPerpendicular();
            Vec3d v = Vec3d.Cross(direction, u);
            double angle = step / Radius;
            double h0 = Height(direction, minWavelength);
            double hu = Height((direction + u * angle).Normalized, minWavelength);
            double hv = Height((direction + v * angle).Normalized, minWavelength);
            double gu = (hu - h0) / step, gv = (hv - h0) / step;
            double g2 = gu * gu + gv * gv;
            return Math.Sqrt(g2 / (1.0 + g2));
        }

        // ------------------------------------------------------------------ stamps

        static int CellIndex(Vec3d direction)
        {
            CubeSphere.Locate(direction, out int face, out double u, out double v);
            int cx = (int)((u + 1.0) * 0.5 * Grid);
            int cy = (int)((v + 1.0) * 0.5 * Grid);
            if (cx < 0) cx = 0; else if (cx >= Grid) cx = Grid - 1;
            if (cy < 0) cy = 0; else if (cy >= Grid) cy = Grid - 1;
            return (face * Grid + cy) * Grid + cx;
        }

        void BuildCells()
        {
            // Straight-line reach of one cell from its middle, on a ball of radius 1. Deliberately generous.
            const double cellReach = 1.6 / Grid;
            var lists = new List<int>[_cells.Length];
            var middles = new Vec3d[_cells.Length];
            for (int face = 0; face < CubeSphere.Faces; face++)
            {
                for (int cy = 0; cy < Grid; cy++)
                {
                    for (int cx = 0; cx < Grid; cx++)
                    {
                        middles[(face * Grid + cy) * Grid + cx] =
                            CubeSphere.Direction(face, (cx + 0.5) / Grid * 2 - 1, (cy + 0.5) / Grid * 2 - 1);
                    }
                }
            }
            for (int i = 0; i < Stamps.Count; i++)
            {
                Stamp s = Stamps[i];
                double reach = s.BoundRadius / Radius + cellReach;
                double reach2 = reach * reach;
                for (int c = 0; c < middles.Length; c++)
                {
                    if ((middles[c] - s.Center).SqrMagnitude > reach2) continue;
                    if (lists[c] == null) lists[c] = new List<int>();
                    lists[c].Add(i);
                }
            }
            for (int c = 0; c < lists.Length; c++) _cells[c] = lists[c] != null ? lists[c].ToArray() : null;
        }

        void ApplyStamps(Vec3d direction, Vec3d p, double minW, ref TerrainPoint point)
        {
            int[] list = _cells[CellIndex(direction)];
            if (list == null) return;
            for (int i = 0; i < list.Length; i++)
            {
                Stamp s = Stamps[list[i]];
                Vec3d d = direction - s.Center;
                double bound = s.BoundRadius / Radius;
                if (d.SqrMagnitude > bound * bound) continue;
                switch (s.Kind)
                {
                    case StampKind.Crater: Crater(s, d, p, ref point); break;
                    case StampKind.Cone: Cone(s, d, p, minW, ref point); break;
                    case StampKind.Dome: Dome(s, d, p, minW, ref point); break;
                    case StampKind.Plateau: Plateau(s, d, p, ref point); break;
                    case StampKind.Curve: Curve(s, direction, p, minW, ref point); break;
                    default: Region(s, d, p, minW, ref point); break;
                }
            }
        }

        static void Tint(ref TerrainPoint point, Stamp s, double amount)
        {
            if (amount <= 0.001 || s.TintStrength <= 0) return;
            float a = (float)Math.Min(1.0, amount * s.TintStrength);
            float total = 1f - (1f - point.TintAmount) * (1f - a);
            float keep = point.TintAmount * (1f - a);
            point.TintR = (point.TintR * keep + s.TintR * a) / total;
            point.TintG = (point.TintG * keep + s.TintG * a) / total;
            point.TintB = (point.TintB * keep + s.TintB * a) / total;
            point.TintAmount = total;
        }

        void Crater(Stamp s, Vec3d d, Vec3d p, ref TerrainPoint point)
        {
            Formation f = s.Formation;
            double dx = Vec3d.Dot(d, s.U) * Radius, dy = Vec3d.Dot(d, s.V) * Radius;
            if (f.Elongation != 1) dx /= f.Elongation;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist >= s.Extent) return;
            double rc = s.Size;
            // No crater is a perfect circle: broad lobes and scallops in its outline, a rim that stands higher on
            // one side and has slumped on another, and rings and terraces that come and go round the bowl
            // (from far off, perfect rings were the first thing that looked machine made).
            double dn = dist / rc * (1.0 + CraterLobes * Noise3.Perlin(p, rc * 1.1, s.Seed) + CraterScallops * Noise3.Perlin(p, rc * 0.34, s.Seed + 19));
            double uneven = 1.0 + CraterRimUneven * Noise3.Perlin(p, rc * 1.25, s.Seed + 21);
            double broken = 0.5 + 0.5 * Noise3.Perlin(p, rc * 0.8, s.Seed + 23);
            double depth = s.Height, rim = f.Rim * rc * uneven;
            double h;
            if (dn < 1)
            {
                double t = dn <= f.Floor ? 0 : (dn - f.Floor) / (1 - f.Floor);
                double shape = f.Floor > 0 ? Math.Pow(t, 1.6) : t * t;
                h = -depth + (depth + rim) * shape;
                if (f.Peak > 0)
                {
                    if (f.Ring > 0)
                    {
                        double q = (dn - f.Ring) / 0.075;
                        h += f.Peak * depth * Math.Exp(-q * q) * (0.35 + 0.9 * broken);
                    }
                    else
                    {
                        double q = dn / 0.2;
                        if (q < 1) h += f.Peak * depth * (1 - q * q) * (1 - q * q);
                    }
                }
                // Stepped walls on the big flat-floored ones.
                if (f.Floor > 0 && t > 0) h += Math.Sin(t * Math.PI * 3 + 2.2 * (broken - 0.5)) * depth * 0.035 * (1 - t);
                double d4 = dn * dn * dn * dn;
                point.Flatten = Math.Max(point.Flatten, Math.Max(0.9, f.Flatten) * (1 - d4));
            }
            else
            {
                double fade = 1 - Noise3.Smooth(0.8, 1, dist / s.Extent);
                h = rim * Math.Pow(dn, -3.2) * fade;
                if (f.Rampart > 0)
                {
                    double edge = 1.7 + 0.28 * Noise3.Perlin(p, rc * 0.6, s.Seed + 5);
                    h += f.Rampart * depth * (1 - Noise3.Smooth(edge - 0.1, edge, dn)) * fade;
                }
                for (int k = 1; k <= f.OuterRings; k++)
                {
                    double q = (dn - (1 + 0.45 * k)) / 0.07;
                    if (q > -3 && q < 3) h += rim * 0.75 / k * Math.Exp(-q * q) * fade * (0.3 + 1.0 * broken);
                }
                if (f.Flatten > 0) point.Flatten = Math.Max(point.Flatten, f.Flatten * fade * 0.6);
            }
            if (f.Pedestal > 0) h += f.Pedestal * depth * (1 - Noise3.Smooth(1.45, 1.8, dn));
            point.Height += h;

            if (s.TintStrength <= 0) return;
            if (f.Rays > 0 && dn > 1.15)
            {
                double angle = Math.Atan2(dy, dx);
                double streak = 0.5 + 0.5 * Math.Cos(angle * f.Rays + 2.5 * Noise3.Perlin(angle * 1.7, s.Seed * 1e-6, 0.5, s.Seed));
                streak = streak * streak * streak;
                streak *= streak;
                double reach = 1 - dist / s.Extent;
                Tint(ref point, s, streak * reach * 1.4);
            }
            else
            {
                Tint(ref point, s, 1 - Noise3.Smooth(0.8, 1.5, dn));
            }
        }

        /// <summary>How far a crater's outline strays from a circle (broad lobes, then scallops) and how uneven its rim's height is.</summary>
        public const double CraterLobes = 0.10, CraterScallops = 0.045, CraterRimUneven = 0.42;

        void Cone(Stamp s, Vec3d d, Vec3d p, double minW, ref TerrainPoint point)
        {
            Formation f = s.Formation;
            double dx = Vec3d.Dot(d, s.U) * Radius, dy = Vec3d.Dot(d, s.V) * Radius;
            double dn = Math.Sqrt(dx * dx + dy * dy) / s.Size * (1.0 + 0.06 * Noise3.Perlin(p, s.Size * 0.8, s.Seed));
            if (dn >= 1) return;
            double h = s.Height * Math.Pow(1 - dn, f.Power);
            bool inPit = f.Summit > 0 && dn < f.Summit;
            if (inPit)
            {
                double top = s.Height * Math.Pow(1 - f.Summit, f.Power);
                double q = dn / f.Summit;
                h = top - f.SummitDepth * s.Height * (1 - q * q);
            }
            else if (f.Rugged > 0)
            {
                double ridged = Noise3.Ridged(p, s.Size * 0.5, 3, s.Seed + 3, minW);
                h *= Noise3.Lerp(1, 0.55 + 0.9 * ridged, f.Rugged * Noise3.Smooth(0, 0.3, 1 - dn));
            }
            point.Height += h;
            point.Flatten = Math.Max(point.Flatten, Math.Max(f.Flatten, inPit ? 0.9 : 0) * Math.Min(1, (1 - dn) * 3));
            Tint(ref point, s, Math.Sqrt(1 - dn));
        }

        void Dome(Stamp s, Vec3d d, Vec3d p, double minW, ref TerrainPoint point)
        {
            Formation f = s.Formation;
            double dn = d.Magnitude * Radius / s.Size;
            if (f.EdgeNoise > 0) dn *= 1.0 + f.EdgeNoise * 0.6 * Noise3.Fbm(p, s.Size * 0.7, 2, s.Seed + 1);
            if (dn >= 1) return;
            double w = (1 - dn * dn) * (1 - dn * dn);
            double h = s.Height * w;
            if (f.Rugged > 0) h *= Noise3.Lerp(1, 0.5 + Noise3.Ridged(p, s.Size * 0.45, 4, s.Seed + 3, minW), f.Rugged);
            point.Height += h;
            point.Flatten = Math.Max(point.Flatten, f.Flatten * Math.Sqrt(w));
            Tint(ref point, s, Noise3.Smooth(0, 0.35, w));
        }

        void Plateau(Stamp s, Vec3d d, Vec3d p, ref TerrainPoint point)
        {
            Formation f = s.Formation;
            double dn = d.Magnitude * Radius / s.Size;
            if (f.EdgeNoise > 0) dn *= 1.0 + f.EdgeNoise * 0.6 * Noise3.Fbm(p, s.Size * 0.8, 3, s.Seed + 1);
            if (dn >= 1) return;
            double w = 1 - Noise3.Smooth(1 - 2 * f.Steepness, 1, dn);
            point.Height += s.Height * w;
            point.Flatten = Math.Max(point.Flatten, f.Flatten * w);
            Tint(ref point, s, w);
        }

        /// <summary>How faint a broken line (a ridge pair, a scarp) gets between its strong stretches.</summary>
        public const double CurveLeast = 0.12;

        /// <summary>Where the wandering centre line of a curve is at a point along it, as a sideways offset in metres.</summary>
        static double MeanderAt(Stamp s, double along)
        {
            double offset = 0;
            // A slow bend over the whole length, so nothing natural is ruler-straight.
            // Two bends, a long one and a shorter one across it: one alone drew every long line as the same arc
            // round the globe. Together they never pass Bow x 1.8, which the bounds allow for.
            if (s.Bow > 0)
                offset += s.Bow * (1.25 * Noise3.Perlin(along * 2.3, 0.71, s.Seed * 1e-6, s.Seed + 8) + 0.55 * Noise3.Perlin(along * 6.1, 0.29, s.Seed * 1e-6, s.Seed + 14));
            if (s.MeanderAmount > 0)
                offset += s.MeanderAmount * Noise3.Perlin(along * s.Length / (s.Size * 12.0), s.Seed * 1e-6, 0.37, s.Seed + 9) * 1.6;
            return offset;
        }

        /// <summary>A point on a curve's centre line. <paramref name="along"/> runs from 0 at the start to 1 at the end.</summary>
        public static Vec3d CurvePoint(Stamp s, double along, double radius)
        {
            double angle = along * s.ArcAngle;
            Vec3d on = s.Start * Math.Cos(angle) + s.Along * Math.Sin(angle);
            return (on + s.Normal * (MeanderAt(s, along) / radius)).Normalized;
        }

        void Curve(Stamp s, Vec3d direction, Vec3d p, double minW, ref TerrainPoint point)
        {
            Formation f = s.Formation;
            double side = Vec3d.Dot(direction, s.Normal);
            double cross = Math.Asin(side < -1 ? -1 : side > 1 ? 1 : side) * Radius;
            if (Math.Abs(cross) > s.Extent + s.MeanderAmount * 1.7 + s.Bow * 1.9) return;
            double along = Math.Atan2(Vec3d.Dot(direction, s.Along), Vec3d.Dot(direction, s.Start)) / s.ArcAngle;
            if (along <= 0 || along >= 1) return;
            cross -= MeanderAt(s, along);
            // Narrow and shallow at both ends, so it starts and stops gently.
            double taper = Noise3.Smooth(0, 0.1, along) * (1 - Noise3.Smooth(0.9, 1, along));
            // The width swells and pinches along the way.
            double half = s.Size * (0.55 + 0.45 * taper) * (1.0 + 0.28 * Noise3.Perlin(along * s.Length / (s.Size * 7.0), 0.13, s.Seed * 1e-6, s.Seed + 10));
            double sx = cross / half;
            double x = Math.Abs(sx);
            double w;
            switch (f.Profile)
            {
                case CurveProfile.V:
                    if (x >= 1) return;
                    w = 1 - x;
                    break;
                case CurveProfile.U:
                    if (x >= 1) return;
                    w = 1 - Noise3.Smooth(Math.Max(0.25, f.Floor), 1, x);
                    break;
                case CurveProfile.Ridge:
                    if (x >= 1.6) return;
                    w = 1 - x * x / 2.56;
                    w *= w;
                    if (f.Rugged > 0)
                    {
                        w *= Noise3.Lerp(1, 0.4 + 1.1 * Noise3.Ridged(p, half * 2.4, 4, s.Seed + 3, minW), f.Rugged);
                        // Peaks and passes along the chain.
                        w *= 0.7 + 0.5 * Noise3.Perlin(along * s.Length / (s.Size * 3.0), 0.9, s.Seed * 1e-6, s.Seed + 11);
                    }
                    break;
                case CurveProfile.DoubleRidge:
                {
                    if (x >= 1.5) return;
                    double a = (x - 0.62) / 0.26, b = x / 0.22;
                    w = Math.Exp(-a * a) - 0.45 * Math.Exp(-b * b);
                    break;
                }
                case CurveProfile.Scarp:
                    if (sx <= -1 || sx >= 8) return;
                    w = Noise3.Smooth(-1, 1, sx) * (1 - Noise3.Smooth(2, 8, sx));
                    break;
                default:
                    if (x >= 1) return;
                    w = 1 - Noise3.Smooth(0.75, 1, x);
                    break;
            }
            // Ridges, scarps and troughs made by the crust breaking run in stretches: strong for a while, fading
            // out, picking up again a little to one side. Water-cut valleys (anything with a floor to follow) do not.
            double stretch = 1.0;
            if (f.Profile == CurveProfile.DoubleRidge || f.Profile == CurveProfile.Scarp)
                stretch = CurveLeast + (1 - CurveLeast) * Noise3.Smooth(-0.35, 0.2, Noise3.Perlin(along * s.Length / (s.Size * 26.0) + 3.7, 0.53, s.Seed * 1e-6, s.Seed + 15));
            double h = s.Height * w * taper * stretch;
            if (h < 0) point.Cut = Math.Min(point.Cut, h);
            else point.Height += h;
            double flat = s.Height < 0 ? Math.Max(f.Flatten, 0.6) : f.Flatten;
            point.Flatten = Math.Max(point.Flatten, flat * Math.Min(1, Math.Abs(w)) * taper);
            Tint(ref point, s, Math.Min(1, Math.Abs(w)) * taper);
        }

        /// <summary>
        /// How much of a region formation lies at a spot, 0 (beyond its edge) to 1 (well inside it): its edge is worn
        /// ragged where the formation says so. One sum for the region drawn and for <see cref="Sand"/>.
        /// </summary>
        double RegionWeight(Stamp s, Vec3d d, Vec3d p)
        {
            Formation f = s.Formation;
            double dn = d.Magnitude * Radius / s.Size;
            if (f.EdgeNoise > 0) dn *= 1.0 + f.EdgeNoise * 0.6 * Noise3.Fbm(p, s.Size * 0.6, 3, s.Seed + 1);
            return dn >= 1 ? 0 : 1 - Noise3.Smooth(0.6, 1, dn);
        }

        void Region(Stamp s, Vec3d d, Vec3d p, double minW, ref TerrainPoint point)
        {
            Formation f = s.Formation;
            double w = RegionWeight(s, d, p);
            if (w <= 0) return;
            double scale = f.TextureScale * Math.Max(0.6, Scale);
            double tex = 0;
            double tint = 1;
            bool fine = scale < minW * 0.5;
            if (!fine || f.Texture == RegionTexture.Streaks)
            {
                switch (f.Texture)
                {
                    case RegionTexture.Dunes:
                    {
                        // A gentle slope up the windward side, a steep drop down the lee side.
                        double phase = Vec3d.Dot(p, s.U) / scale + 1.2 * Noise3.Perlin(p, scale * 3, s.Seed + 2);
                        double t = phase - Math.Floor(phase);
                        double v = t < 0.72 ? t / 0.72 : (1 - t) / 0.28;
                        v = v * v * (3 - 2 * v);
                        tex = v * (0.55 + 0.45 * Noise3.Perlin(p, scale * 2.5, s.Seed + 7));
                        break;
                    }
                    case RegionTexture.StarDunes:
                    {
                        double near = Noise3.Cells(p, scale, s.Seed + 2, out double edge, out _);
                        double v = Math.Max(0, 1 - near * 1.5);
                        tex = Math.Pow(v, 1.4) + 0.25 * Noise3.Smooth(0.25, 0, edge) * (1 - v);
                        break;
                    }
                    case RegionTexture.Yardangs:
                    {
                        // Squeeze the pattern along the wind so the ridges come out long and thin.
                        Vec3d q = p - s.U * (Vec3d.Dot(p, s.U) * 0.78);
                        tex = Noise3.Ridged(q, scale, 2, s.Seed + 2, minW);
                        break;
                    }
                    case RegionTexture.Badlands:
                        tex = Noise3.Ridged(p, scale, 3, s.Seed + 2, minW) - 0.3;
                        break;
                    case RegionTexture.Chaos:
                    {
                        Noise3.Cells(p, scale, s.Seed + 2, out double edge, out uint id);
                        double block = (id & 255u) / 255.0 - 0.45;
                        double solid = Noise3.Smooth(0, 0.14, edge);
                        tex = block * solid * 1.6 - (1 - solid) * 0.7;
                        break;
                    }
                    case RegionTexture.Pits:
                    {
                        double near = Noise3.Cells(p, scale, s.Seed + 2, out _, out _);
                        double bowl = Math.Max(0, 1 - near * 2.3);
                        double q = (near - 0.46) / 0.09;
                        tex = -bowl * bowl + 0.22 * Math.Exp(-q * q);
                        break;
                    }
                    case RegionTexture.Polygons:
                    {
                        double near = Noise3.Cells(p, scale, s.Seed + 2, out double edge, out _);
                        tex = -(1 - Noise3.Smooth(0, 0.1, edge)) + 0.3 * (1 - near);
                        break;
                    }
                    case RegionTexture.Cracks:
                    {
                        Noise3.Cells(p, scale, s.Seed + 2, out double edge, out _);
                        tex = -(1 - Noise3.Smooth(0, 0.07, edge));
                        break;
                    }
                    case RegionTexture.Spikes:
                        tex = Math.Pow(Math.Abs(Noise3.Perlin(p, scale, s.Seed + 2)), 0.6);
                        break;
                    case RegionTexture.Hummocks:
                    {
                        double near = Noise3.Cells(p, scale, s.Seed + 2, out _, out _);
                        double v = Math.Max(0, 1 - near * 1.4);
                        tex = v * v;
                        break;
                    }
                    case RegionTexture.Grooves:
                    {
                        double phase = Vec3d.Dot(p, s.U) / scale + 0.5 * Noise3.Perlin(p, scale * 4, s.Seed + 2);
                        tex = 0.5 + 0.5 * Math.Cos(phase * Math.PI * 2);
                        break;
                    }
                    case RegionTexture.Crosshatch:
                    {
                        double warp = 0.4 * Noise3.Perlin(p, scale * 4, s.Seed + 2);
                        double a = 0.5 + 0.5 * Math.Cos((Vec3d.Dot(p, s.U) / scale + warp) * Math.PI * 2);
                        double b = 0.5 + 0.5 * Math.Cos((Vec3d.Dot(p, s.V) / scale - warp) * Math.PI * 2);
                        tex = Math.Max(a * a * a, b * b * b);
                        break;
                    }
                    case RegionTexture.Streaks:
                    {
                        double phase = Vec3d.Dot(p, s.V) / scale + 1.5 * Noise3.Perlin(p, scale * 3, s.Seed + 2);
                        double v = 0.5 + 0.5 * Math.Cos(phase * Math.PI * 2);
                        tint = v * v * v * v;
                        break;
                    }
                }
            }
            point.Height += (s.Height + tex * f.TextureHeight * Math.Max(0.6, Scale)) * w;
            point.Flatten = Math.Max(point.Flatten, f.Flatten * w);
            Tint(ref point, s, w * tint);
            if (s.SandField && w > point.Sand) point.Sand = (float)Math.Min(1.0, w);
        }

        void EstimateBounds()
        {
            PlanetProfile f = Profile;
            double swing = f.continentHeight * 1.6 + f.hillHeight * 1.6 * RoughMost + f.detailHeight * 1.6 + f.terraceStep * 1.3 + f.cragHeight;
            double up = 0, down = 0;
            for (int i = 0; i < Stamps.Count; i++)
            {
                Stamp s = Stamps[i];
                Formation g = s.Formation;
                double tex = g.TextureHeight * 1.6;
                switch (s.Kind)
                {
                    case StampKind.Crater:
                        up = Math.Max(up, g.Rim * s.Size * (1 + CraterRimUneven) * 1.3 + g.Pedestal * s.Height);
                        down = Math.Max(down, s.Height);
                        break;
                    case StampKind.Curve:
                        if (s.Height > 0) up = Math.Max(up, s.Height * 1.5);
                        else down = Math.Max(down, -s.Height);
                        break;
                    case StampKind.Region:
                        up = Math.Max(up, Math.Max(0, s.Height) + tex);
                        down = Math.Max(down, Math.Max(0, -s.Height) + tex);
                        break;
                    default:
                        if (s.Height > 0) up = Math.Max(up, s.Height * 1.5);
                        else down = Math.Max(down, -s.Height);
                        if (s.Kind == StampKind.Cone) down = Math.Max(down, g.SummitDepth * s.Height);
                        break;
                }
            }
            // Formations overlap now and then, so leave room for two of the biggest.
            MaxHeight = f.continentBias + swing + f.mountainHeight * 1.5 * MountainGain(f.erosion) + f.ridgeHeight * 1.35 + f.spireHeight * 1.1 + f.duneHeight + up * 2;
            MinHeight = f.continentBias - swing - f.valleyDepth - f.canyonDepth - down * 2;
        }

        // ------------------------------------------------------------------ soft ground

        /// <summary>The formations that are fields of sand: barchan, linear and star dunes, and the sand seas (Ralph loop pass 14).</summary>
        public static bool IsSandField(Formation f) =>
            f != null && (f.Id == "barchan_dunes" || f.Id == "linear_dunes" || f.Id == "star_dunes" || f.Id == "sand_sea");

        /// <summary>
        /// How sandy the ground is in a direction, 0 to 1 (Ralph loop pass 14: the soft ground the Ambusher burrows in): the
        /// share of their height the dunes are drawn at there, so the sand is exactly where the dunes are. Two kinds: the
        /// dune country of a world with dunes (<see cref="PlanetProfile.duneHeight"/>: Mars, Titan, inside Saturn), by the
        /// very sum <see cref="Standouts"/> lays its dunes by (<see cref="DuneCountry"/>), with what the formations there
        /// flatten and, on a world with a sea, the height of the ground the dunes are laid on, which keeps them off the
        /// shore; and the dune fields and sand seas stamped on a world (<see cref="IsSandField"/>: Earth, Mars, Titan, inside
        /// Saturn), to the same edge <see cref="Region"/> draws them to. The ideal ground's sand, as every tile's dunes are
        /// (a far tile only leaves the dunes' fine shape out, never their country). Cheap: one noise sum and the formations
        /// of one cell, and only where the dunes could lie on a world with a sea the ground under them (about what one
        /// height costs). Safe on background threads, as everything here is.
        /// </summary>
        public double Sand(Vec3d direction)
        {
            PlanetProfile f = Profile;
            double sand = 0, flatten = 0;
            Vec3d p = direction * Radius;
            int[] list = _cells[CellIndex(direction)];
            if (list != null)
            {
                for (int i = 0; i < list.Length; i++)
                {
                    Stamp s = Stamps[list[i]];
                    if (!s.SandField) continue;
                    Vec3d d = direction - s.Center;
                    double bound = s.BoundRadius / Radius;
                    if (d.SqrMagnitude > bound * bound) continue;
                    sand = Math.Max(sand, RegionWeight(s, d, p));
                }
                if (f.duneHeight > 0 && sand < 1)
                {
                    // What the formations here leave of the land's own relief, the dunes of the dune country among it.
                    var point = new TerrainPoint();
                    ApplyStamps(direction, p, 0, ref point);
                    flatten = point.Flatten;
                }
            }
            if (f.duneHeight > 0 && sand < 1)
            {
                double keep = 1.0 - 0.85 * flatten;
                if (keep > 0.001)
                {
                    double countryA = Noise3.Perlin(p, CountrySize, _s + 31);
                    // The ground the dunes are laid on is worked out only where they could lie and would add to the sand,
                    // and only for the shore of a sea.
                    if (Noise3.Smooth(0.1, 0.32, -countryA) * keep > sand)
                        sand = Math.Max(sand, DuneCountry(countryA, keep, f.hasSea ? Base(direction, p, 0, flatten, out _, true) : 0));
                }
            }
            return Math.Min(1, sand);
        }

        /// <summary>
        /// The sand's own colour comes in on the ground between these two sandinesses (<see cref="TerrainPoint.Sand"/>),
        /// centred on where the Ambusher's sand begins (<c>LandFieldRules.sandAtLeast</c>, 0.5): over some fifteen metres
        /// at the edge of a world's dune country, so the edge of the ground it lives in can be seen (Ralph loop pass 14's
        /// design review: its world's edge had no colour of its own, and it struck from what looked like rock).
        /// </summary>
        public const double SandEdgeFrom = 0.46, SandEdgeTo = 0.54;

        /// <summary>How strongly the sand's colour is laid over the ground, at least and at most: a world's own fields of sand are drawn at 0.45 to 0.6.</summary>
        public const float SandShownLeast = 0.35f, SandShownMost = 0.6f;

        /// <summary>
        /// How far the sand's colour stands from the ground it lies on in lightness (0 to 1, as <see cref="Lightness"/>
        /// measures it), at the least, before it is laid over it at <see cref="SandStrength"/>: so its edge shows even where
        /// the ground is the colour of sand already (inside Saturn, Earth's dune fields). Pale sand that cannot be made that
        /// much paler under <see cref="SandBrightest"/> is bleached toward a pale grey; only ground paler than the brightest
        /// less this keeps it from standing that far apart.
        /// </summary>
        public const double SandLightApart = 0.2;

        /// <summary>Whether a world's sand is paler than its ground (Mars, Earth) or darker (Titan's dark dunes; inside Saturn, whose ground is pale sand already).</summary>
        public bool SandPaler => _sandPaler;

        /// <summary>The brightest a channel of the sand's colour is ever made: under the brightest coloured ground the realism rule allows (0.86).</summary>
        public const float SandBrightest = 0.84f;

        /// <summary>Lightness of a colour, 0 to 1: the share each channel gives to how bright it looks.</summary>
        public static double Lightness(float[] c) => 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2];

        /// <summary>The colour a world's sand is drawn in, red, green and blue (<see cref="SandColour"/>).</summary>
        public float[] SandTone => (float[])_sand.Clone();

        /// <summary>How strongly a world's sand colour is laid over its ground where it is all sand.</summary>
        public float SandStrength => _sandShown;

        /// <summary>
        /// The colour of a world's sand (Ralph loop pass 14): the colours its own fields of sand are drawn in (<see cref="IsSandField"/>),
        /// as many of each as it lists, so its dune country and its dune fields read as one kind of ground; and how strongly,
        /// their own strengths the same way. A world with no field of sand listed takes its lowland's colour, a little paler.
        /// It is paler than the ground it lies on (<paramref name="paler"/>) if its fields are paler than the lowland and it can
        /// be made <see cref="SandLightApart"/> paler than the midland under <see cref="SandBrightest"/>; else darker. Worked
        /// out from what the profile already holds, so no world's Planets asset needs making again.
        /// </summary>
        static float[] SandColour(PlanetProfile profile, float[] low, float[] mid, out float shown, out bool paler)
        {
            float[] tone = SandFields(profile, low, out shown);
            for (int i = 0; i < 3; i++) tone[i] = Math.Min(SandBrightest, tone[i]);
            double sand = Math.Max(1e-4, Lightness(tone));
            // As pale as it can be made with no channel past the brightest.
            double palest = sand * SandBrightest / Math.Max(1e-4, Math.Max(tone[0], Math.Max(tone[1], tone[2])));
            paler = sand >= Lightness(low) && palest >= Math.Max(Lightness(low), Lightness(mid)) + SandLightApart;
            return tone;
        }

        /// <summary>The colours a world's fields of sand are drawn in, as many of each as it lists, and how strongly.</summary>
        static float[] SandFields(PlanetProfile profile, float[] low, out float shown)
        {
            double r = 0, g = 0, b = 0, strength = 0, count = 0;
            if (profile.formations != null)
            {
                foreach (FormationUse use in profile.formations)
                {
                    if (use == null || use.count <= 0) continue;
                    Formation f = FormationIndex.Get(use.formation);
                    if (!IsSandField(f) || string.IsNullOrEmpty(f.Tint)) continue;
                    float[] c = ColorUtil.Parse(f.Tint);
                    r += c[0] * use.count;
                    g += c[1] * use.count;
                    b += c[2] * use.count;
                    strength += f.TintStrength * use.count;
                    count += use.count;
                }
            }
            if (count <= 0)
            {
                shown = SandShownLeast;
                return new[] { Math.Min(1f, low[0] * 1.12f), Math.Min(1f, low[1] * 1.12f), Math.Min(1f, low[2] * 1.12f) };
            }
            shown = (float)Math.Max(SandShownLeast, Math.Min(SandShownMost, strength / count));
            return new[] { (float)(r / count), (float)(g / count), (float)(b / count) };
        }

        // ------------------------------------------------------------------ holes

        /// <summary>True if this spot is inside a cave opening, where the ground is cut away.</summary>
        public bool InHole(Vec3d direction, double margin)
        {
            for (int i = 0; i < Holes.Count; i++)
            {
                double reach = (Holes[i].Radius + margin) / Radius;
                if ((direction - Holes[i].Direction).SqrMagnitude < reach * reach) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ colour

        /// <summary>
        /// The colour of the ground at a spot. <paramref name="slope"/> is how steep it is there (0 flat, 1 a wall)
        /// and <paramref name="hollow"/> says whether the spot sits in a dip (toward 1) or on a crest (toward -1);
        /// the caller works both out from the shape it has already built.
        ///
        /// The colours aim at how real ground looks from the air: soil and plants on gentle ground, loose stone
        /// where it steepens, bare layered rock on faces, damp dark creases, pale dry crests, and broad patches of
        /// slightly different tone so no hillside is one flat paint.
        /// </summary>
        public void ColorAt(Vec3d direction, in TerrainPoint point, double slope, out float r, out float g, out float b, double hollow = 0)
        {
            PlanetProfile f = Profile;
            Vec3d p = direction * Radius;
            double latitude = Math.Abs(direction.Y);
            double height = point.Height;
            double n = Noise3.Perlin(p, 37, _s + 20) * 0.6 + Noise3.Perlin(p, 9, _s + 21) * 0.4;
            // Broad patches a few hundred metres across: different soils, wetter and drier country.
            double broad = Noise3.Perlin(p, 170, _s + 22);
            double h = height + n * 3 + broad * 5;

            float cr, cg, cb;
            if (h < f.midHeight)
            {
                double span = Math.Max(4, (f.highHeight - f.midHeight) * 0.5);
                Mix(_low, _mid, Noise3.Smooth(f.midHeight - span, f.midHeight, h), out cr, out cg, out cb);
            }
            else
            {
                Mix(_mid, _high, Noise3.Smooth(f.midHeight, f.highHeight, h), out cr, out cg, out cb);
            }

            for (int i = 0; i < _zoneColors.Length; i++)
            {
                ColorZone z = f.zones[i];
                if (latitude < z.minLatitude - 0.06 || latitude > z.maxLatitude + 0.06) continue;
                if (height < z.minHeight - 3 || height > z.maxHeight + 3) continue;
                double m = Noise3.Smooth(z.threshold, z.threshold + 0.18, Noise3.Fbm(p, z.wavelength, 3, _s + 40 + (uint)i * 7));
                if (m <= 0) continue;
                m *= Noise3.Smooth(z.minLatitude - 0.06, z.minLatitude + 0.02, latitude) * (1 - Noise3.Smooth(z.maxLatitude - 0.02, z.maxLatitude + 0.06, latitude));
                m *= Noise3.Smooth(z.minHeight - 3, z.minHeight + 1, height) * (1 - Noise3.Smooth(z.maxHeight - 1, z.maxHeight + 3, height));
                Blend(ref cr, ref cg, ref cb, _zoneColors[i], m * z.strength);
            }

            if (f.hasSea)
            {
                double above = height - f.seaLevel;
                if (_hasShore && above < 1.8) Blend(ref cr, ref cg, ref cb, _shore, 1 - Noise3.Smooth(0.5, 1.8, above + n * 0.4));
                if (above < 0)
                {
                    // The sea bed darkens and takes on the colour of deep water.
                    double deep = Noise3.Smooth(0, 18, -above);
                    cr *= (float)(1 - 0.45 * deep);
                    cg *= (float)(1 - 0.45 * deep);
                    cb *= (float)(1 - 0.45 * deep);
                    Blend(ref cr, ref cg, ref cb, _seaDeep, deep * 0.5);
                }
            }

            if (point.TintAmount > 0)
            {
                cr += (point.TintR - cr) * point.TintAmount;
                cg += (point.TintG - cg) * point.TintAmount;
                cb += (point.TintB - cb) * point.TintAmount;
            }

            // The sand (Ralph loop pass 14): its own colour, coming in over a short way centred on where the Ambusher's sand
            // begins, so the edge of the ground it lives in can be seen from where it can strike, and from the ship.
            double sandShown = point.Sand > SandEdgeFrom ? Noise3.Smooth(SandEdgeFrom, SandEdgeTo, point.Sand) * _sandShown : 0;
            if (sandShown > 0)
            {
                // It stands apart from the ground it lies on by its lightness, paler or darker as the world's sand is, so its
                // edge shows on ground of any colour; never brighter than the brightest coloured ground.
                double ground = 0.2126 * cr + 0.7152 * cg + 0.0722 * cb;
                double want = _sandPaler ? Math.Max(_sandLight, ground + SandLightApart) : Math.Min(_sandLight, Math.Max(0.03, ground - SandLightApart));
                float k = (float)(want / Math.Max(1e-4, _sandLight));
                float top = Math.Max(_sand[0], Math.Max(_sand[1], _sand[2])) * k;
                if (top > SandBrightest) k *= SandBrightest / top;
                float tr = _sand[0] * k, tg = _sand[1] * k, tb = _sand[2] * k;
                double reached = 0.2126 * tr + 0.7152 * tg + 0.0722 * tb;
                if (_sandPaler && reached < want)
                {
                    // Paler than its colour can be made under the brightest (over ground that is pale sand already, as in
                    // Earth's dune fields): bleached toward a pale grey, as sand is by the sun.
                    float bleach = (float)Math.Min(1.0, (want - reached) / Math.Max(1e-4, SandBrightest - reached));
                    tr += (SandBrightest - tr) * bleach;
                    tg += (SandBrightest - tg) * bleach;
                    tb += (SandBrightest - tb) * bleach;
                }
                Blend3(ref cr, ref cg, ref cb, tr, tg, tb, sandShown);
            }

            // Dips hold damp, fine, darker ground; crests are scoured pale and dry.
            if (hollow != 0)
            {
                float k = (float)(1.0 - 0.16 * Math.Max(-1.0, Math.Min(1.0, hollow)));
                cr *= k; cg *= k; cb *= k;
            }

            // Formations keep most of their own colour even where they are steep, and so does sand on a dune's slip face.
            double own = 1 - 0.65 * Math.Max(point.TintAmount, sandShown);
            double edge = slope + n * 0.05;
            double steep = Noise3.Smooth(0.46, 0.72, edge) * own;
            // Loose stone gathers on the slopes below the faces.
            double scree = Noise3.Smooth(0.26, 0.46, edge) * (1 - steep) * own * 0.55;
            if (scree > 0)
            {
                Blend3(ref cr, ref cg, ref cb, (_cliff[0] + _high[0]) * 0.5f, (_cliff[1] + _high[1]) * 0.5f, (_cliff[2] + _high[2]) * 0.5f, scree);
            }
            if (steep > 0)
            {
                // Bare rock, never one flat colour: blotches of weathering, and where the profile says so, beds of
                // unequal thickness that tilt and wander instead of ruled stripes.
                float k = (float)(0.92 + 0.12 * Noise3.Perlin(p, 14, _s + 23) + 0.08 * broad);
                float lr = _cliff[0] * k, lg = _cliff[1] * k, lb = _cliff[2] * k;
                if (f.strata > 0)
                {
                    double bed = (height + Noise3.Perlin(p, 120, _s + 24) * f.strata * 2.5) / f.strata;
                    double band = Noise3.Perlin(bed, 0.37, 0.71, _s + 25) * 0.65 + Noise3.Perlin(bed * 2.9, 1.3, 0.2, _s + 26) * 0.35;
                    float toMid = (float)Noise3.Clamp01(0.22 + band * 0.5);
                    float light = (float)(1.0 + band * 0.16);
                    lr = (lr + (_mid[0] - lr) * toMid) * light;
                    lg = (lg + (_mid[1] - lg) * toMid) * light;
                    lb = (lb + (_mid[2] - lb) * toMid) * light;
                }
                Blend3(ref cr, ref cg, ref cb, lr, lg, lb, steep);
            }

            // Snow and ice lie on gentle ground, linger in hollows and blow off crests, so the snow line is ragged.
            double gentle = 1 - Noise3.Smooth(0.5, 0.74, slope);
            double drift = hollow * 5 + broad * 5 + n * 4;
            if (height + drift > f.peakHeight - 4)
            {
                Blend(ref cr, ref cg, ref cb, _peak, Noise3.Smooth(f.peakHeight - 4, f.peakHeight + 3, height + drift) * gentle);
            }
            if (_hasPole && (!f.hasSea || height > f.seaLevel))
            {
                double rim = f.poleLatitude + n * 0.03 - hollow * 0.01;
                Blend(ref cr, ref cg, ref cb, _pole, Noise3.Smooth(rim, rim + 0.035, latitude) * gentle);
            }

            float shade = (float)(0.93 + 0.11 * n + 0.07 * broad);
            r = Clamp(cr * shade);
            g = Clamp(cg * shade);
            b = Clamp(cb * shade);
        }

        static void Blend3(ref float r, ref float g, ref float b, float tr, float tg, float tb, double amount)
        {
            float k = (float)Math.Min(1.0, amount);
            r += (tr - r) * k;
            g += (tg - g) * k;
            b += (tb - b) * k;
        }

        static void Mix(float[] a, float[] b, double t, out float r, out float g, out float bl)
        {
            float k = (float)t;
            r = a[0] + (b[0] - a[0]) * k;
            g = a[1] + (b[1] - a[1]) * k;
            bl = a[2] + (b[2] - a[2]) * k;
        }

        static void Blend(ref float r, ref float g, ref float b, float[] to, double amount)
        {
            if (amount <= 0) return;
            float k = (float)Math.Min(1.0, amount);
            r += (to[0] - r) * k;
            g += (to[1] - g) * k;
            b += (to[2] - b) * k;
        }

        static float Clamp(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
    }

    /// <summary>Reads web colours such as "#C1440E" without needing Unity.</summary>
    public static class ColorUtil
    {
        public static float[] Parse(string hex)
        {
            var result = new[] { 0.5f, 0.5f, 0.5f };
            if (string.IsNullOrEmpty(hex)) return result;
            string s = hex[0] == '#' ? hex.Substring(1) : hex;
            if (s.Length < 6) return result;
            for (int i = 0; i < 3; i++)
            {
                int hi = Digit(s[i * 2]), lo = Digit(s[i * 2 + 1]);
                if (hi < 0 || lo < 0) return new[] { 0.5f, 0.5f, 0.5f };
                result[i] = (hi * 16 + lo) / 255f;
            }
            return result;
        }

        static int Digit(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }
    }
}
