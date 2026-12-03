using System;
using OrbitalAnte.Core;

namespace OrbitalAnte.Creatures
{
    public struct HunterAnimInput
    {
        /// <summary>Creature space, metres a second: what it really moved, not what it wanted to.</summary>
        public Vec3d Velocity;
        public double TurnRate;
        public HunterMode Mode;
        public double T;
        /// <summary>
        /// In a cave network (Ralph loop pass 12's Unity review): every segment lies on the very path its head took, not
        /// drawn along behind the one in front (which cuts the inside of every bend, and in a passage a few metres wide
        /// drew lengths of its body in the rock). Elsewhere it is drawn along, as it always was.
        /// </summary>
        public bool FollowPath;
    }

    /// <summary>Where every piece of a Cave hunter is, in creature space. Only the first <see cref="Nodes"/> nodes are filled.</summary>
    public sealed class HunterPose
    {
        /// <summary>How many nodes are in use: the head and the segments still joined to it.</summary>
        public int Nodes;
        public readonly Vec3d[] NodePosition = new Vec3d[HunterLayout.Nodes];
        public readonly QuatD[] NodeRotation = new QuatD[HunterLayout.Nodes];
        public readonly Vec3d[] LegPosition = new Vec3d[HunterLayout.Legs];
        public readonly QuatD[] LegRotation = new QuatD[HunterLayout.Legs];
        public readonly Vec3d[] FangPosition = new Vec3d[2];
        public readonly QuatD[] FangRotation = new QuatD[2];
        public readonly Vec3d[] FeelerPosition = new Vec3d[2];
        public readonly QuatD[] FeelerRotation = new QuatD[2];
        public readonly Vec3d[] TailPosition = new Vec3d[2];
        public readonly QuatD[] TailRotation = new QuatD[2];
        /// <summary>0 flat on the ground, 1 reared as high as it goes.</summary>
        public double Rear;
        /// <summary>0 shut, 1 wide.</summary>
        public double Fangs;
    }

    /// <summary>
    /// A Cave hunter's movement, worked out every frame with no clips and no Unity types.
    ///
    /// - The body follows its head: every node is drawn along behind the one in front at a fixed distance, over the
    ///   ground it has really covered, so the body lies along the path the head took and a turn runs down it.
    /// - To strike, the front of the body is lifted joint by joint (steep at the bottom, curling over at the top),
    ///   which pulls the head back as well as up; the strike lays it flat again as the whole animal lunges.
    /// - Legs step in a wave that runs up the body, opposite sides out of step; lifted, they spread and grasp.
    /// - Just cut in two, it thrashes from side to side.
    /// - Out on a world (Ralph loop pass 12: a cave network) its floor climbs and falls: the head's height is kept along
    ///   the way it came, every segment lies at the height its head went over there and is <see cref="HunterLayout.Spacing"/>
    ///   long however steep the way, and it rears from the slope it lies on. On flat ground every height is 0 and the pose
    ///   is what it always was.
    /// </summary>
    public sealed class HunterAnimator
    {
        const double Stride = 0.55;
        /// <summary>How steeply the lowest lifted joint and the highest stand when it is reared, in radians.</summary>
        const double RearBase = 1.48, RearTop = -0.15;

        // The ground chain, in a frame of its own that does not turn with the animal.
        readonly double[] _gx = new double[HunterLayout.Nodes], _gz = new double[HunterLayout.Nodes];
        double _px, _pz, _heading;
        bool _laid;
        double _phase, _time, _moving, _rear, _slam, _writhe, _fangs;
        Vec3d _flinch, _flinchSpeed;
        // Heights (Ralph loop pass 12, as the Blind stalker's since pass 11): the head's height kept along the way it came
        // (metres travelled, height); each segment lies at the height its head went over there.
        const int Trail = 96;
        const double TrailStep = 0.1;
        readonly double[] _trailS = new double[Trail], _trailY = new double[Trail], _trailX = new double[Trail], _trailZ = new double[Trail];
        int _trailCount, _trailLast;
        double _py, _travelled;
        readonly double[] _ny = new double[HunterLayout.Nodes];

        public void Flinch(Vec3d push) => _flinchSpeed += push;

        /// <summary>How high its head has climbed since it was made (metres; down is negative): 0 on flat ground.</summary>
        public double Climbed => _py;

        /// <summary>The height of the ground its head went over, <paramref name="back"/> metres back along the way it came.</summary>
        public double HeightBack(double back)
        {
            if (back <= 0.0 || _trailCount == 0) return _py;
            double s = _travelled - back, laterS = _travelled, laterY = _py;
            for (int k = 0; k < _trailCount; k++)
            {
                int i = (_trailLast - k + Trail) % Trail;
                double si = _trailS[i], yi = _trailY[i];
                if (si <= s)
                {
                    double span = laterS - si;
                    return span > 1e-9 ? yi + (laterY - yi) * ((s - si) / span) : yi;
                }
                laterS = si;
                laterY = yi;
            }
            // Further back than anything kept: as high as the oldest.
            return laterY;
        }

        /// <summary>
        /// How far along the ground the segment that starts <paramref name="back"/> metres behind the head (at height
        /// <paramref name="height"/>) reaches, for it to be <see cref="HunterLayout.Spacing"/> long over the rise of the way it
        /// came: Spacing itself on the level.
        /// </summary>
        double RunFrom(double back, double height)
        {
            double run = HunterLayout.Spacing;
            for (int k = 0; k < 3; k++)
            {
                double rise = HeightBack(back + run) - height;
                if (rise == 0.0) break;
                run = HunterLayout.Spacing / Math.Sqrt(1.0 + rise * rise / (run * run));
            }
            return run;
        }

        void Remember()
        {
            if (_trailCount > 0 && _travelled - _trailS[_trailLast] < TrailStep) return;
            Keep(_travelled, _px, _py, _pz);
        }

        void Keep(double s, double x, double y, double z)
        {
            _trailLast = (_trailLast + 1) % Trail;
            _trailS[_trailLast] = s;
            _trailX[_trailLast] = x;
            _trailY[_trailLast] = y;
            _trailZ[_trailLast] = z;
            if (_trailCount < Trail) _trailCount++;
        }

        /// <summary>
        /// Where along the ground its head was, <paramref name="back"/> metres back along the way it came (the chain's own
        /// frame); past the oldest point kept, on along the line from the two oldest.
        /// </summary>
        void PointBack(double back, out double x, out double z)
        {
            double s = _travelled - back, laterS = _travelled, laterX = _px, laterZ = _pz;
            for (int k = 0; k < _trailCount; k++)
            {
                int i = (_trailLast - k + Trail) % Trail;
                double si = _trailS[i];
                if (si <= s)
                {
                    double span = laterS - si, f = span > 1e-9 ? (s - si) / span : 0.0;
                    x = _trailX[i] + (laterX - _trailX[i]) * f;
                    z = _trailZ[i] + (laterZ - _trailZ[i]) * f;
                    return;
                }
                if (k == _trailCount - 1)
                {
                    // Further back than anything kept: straight on from the oldest.
                    double ox = _trailX[i], oz = _trailZ[i], dx = ox - laterX, dz = oz - laterZ, run = laterS - si;
                    double d = Math.Sqrt(dx * dx + dz * dz);
                    if (d < 1e-9 || run < 1e-9)
                    {
                        dx = -Math.Sin(_heading);
                        dz = -Math.Cos(_heading);
                        d = 1.0;
                    }
                    x = ox + dx / d * (si - s);
                    z = oz + dz / d * (si - s);
                    return;
                }
                laterS = si;
                laterX = _trailX[i];
                laterZ = _trailZ[i];
            }
            x = _px - Math.Sin(_heading) * back;
            z = _pz - Math.Cos(_heading) * back;
        }

        static double Smooth(double x)
        {
            x = Math.Max(0.0, Math.Min(1.0, x));
            return x * x * (3.0 - 2.0 * x);
        }

        /// <summary>How far it is reared, 0 to 1, at a point in a mode.</summary>
        public static double RearOf(HunterMode mode, double t)
        {
            switch (mode)
            {
                // Up to nine tenths of its height while it still follows; the moment it has taken aim it draws
                // back to full height (and its fangs fly wide): that is the sign to move.
                case HunterMode.Rear: return t < HunterBrain.LockAt ? 0.88 * Smooth(t / (HunterBrain.LockAt * 0.9)) : 0.88 + 0.12 * Smooth((t - HunterBrain.LockAt) / 0.12);
                // It hangs for an instant, then comes down faster and faster.
                case HunterMode.Strike: return 1.0 - t * t;
                default: return 0.0;
            }
        }

        /// <summary>How wide the fangs are, 0 to 1.</summary>
        public static double FangsOf(HunterMode mode, double t)
        {
            switch (mode)
            {
                case HunterMode.Rear: return t < HunterBrain.LockAt ? 0.45 * Smooth(t / 0.3) : 1.0;
                case HunterMode.Strike: return 1.0 - Smooth((t - 0.6) / 0.4);
                case HunterMode.Writhe: return 0.6;
                default: return 0.0;
            }
        }

        /// <summary>How steeply lifted joint <paramref name="j"/> of <paramref name="count"/> stands (0 the lowest), fully reared.</summary>
        public static double RearPitch(int j, int count)
        {
            // It leaves the ground in a curve, not a corner: steeper joint by joint to upright two fifths of the way
            // up, then over forward to the head. With fewer joints to share the bend it stands less steeply.
            double u = (j + 0.5) / count;
            double steep = RearBase * Math.Min(1.0, 0.6 + 0.4 * count / 6.0);
            if (u < 0.4) return steep * (0.35 + 0.65 * Smooth(u / 0.4));
            return steep + (RearTop - steep) * Math.Pow((u - 0.4) / 0.6, 1.5);
        }

        void LayOut()
        {
            // Straight out behind the head; and the way it came, the same line (so a body that follows its head's path has
            // one to lie on from the first frame; its heights are the head's, as they always were).
            for (int i = 0; i < HunterLayout.Nodes; i++)
            {
                _gx[i] = _px - Math.Sin(_heading) * i * HunterLayout.Spacing;
                _gz[i] = _pz - Math.Cos(_heading) * i * HunterLayout.Spacing;
            }
            int behind = Math.Min(Trail, (int)Math.Ceiling(HunterLayout.Nodes * HunterLayout.Spacing / TrailStep) + 2);
            for (int k = behind - 1; k >= 1; k--)
                Keep(_travelled - k * TrailStep, _px - Math.Sin(_heading) * k * TrailStep, _py, _pz - Math.Cos(_heading) * k * TrailStep);
            _laid = true;
        }

        public void Update(HunterBody body, in HunterAnimInput input, double dt, HunterPose pose)
        {
            if (!_laid) LayOut();
            _time += dt;
            HunterMode mode = input.Mode;
            int nodes = body.Kept + 1;
            pose.Nodes = nodes;

            // ---- the ground chain follows the head
            _heading += input.TurnRate * dt;
            double sin = Math.Sin(_heading), cos = Math.Cos(_heading);
            double vx = cos * input.Velocity.X + sin * input.Velocity.Z, vz = -sin * input.Velocity.X + cos * input.Velocity.Z;
            _px += vx * dt;
            _pz += vz * dt;
            // How far it has come along the ground, and how high: the heights of the way it came.
            _travelled += Math.Sqrt(vx * vx + vz * vz) * dt;
            _py += input.Velocity.Y * dt;
            Remember();
            _gx[0] = _px;
            _gz[0] = _pz;
            _ny[0] = _py;
            double behind = 0.0;
            for (int i = 1; i < HunterLayout.Nodes; i++)
            {
                // Every segment is Spacing long however steep the way it lies on, so on a slope its links are shorter along
                // the ground (on the level, Spacing).
                double run = RunFrom(behind, _ny[i - 1]);
                behind += run;
                _ny[i] = HeightBack(behind);
                if (input.FollowPath)
                {
                    PointBack(behind, out _gx[i], out _gz[i]);
                    continue;
                }
                double dx = _gx[i] - _gx[i - 1], dz = _gz[i] - _gz[i - 1];
                double d = Math.Sqrt(dx * dx + dz * dz);
                if (d < 1e-9)
                {
                    dx = -sin;
                    dz = -cos;
                    d = 1.0;
                }
                _gx[i] = _gx[i - 1] + dx / d * run;
                _gz[i] = _gz[i - 1] + dz / d * run;
            }

            double speed = input.Velocity.Z;
            bool running = mode == HunterMode.Run;
            _moving += ((running ? Math.Min(1.0, Math.Abs(speed) / 0.8) : 0.0) - _moving) * Math.Min(1.0, dt * 8.0);
            _phase += speed * dt / Stride * 2.0 * Math.PI;
            double writheTarget = mode == HunterMode.Writhe ? Math.Sin(Math.PI * Math.Max(0.0, Math.Min(1.0, input.T))) : 0.0;
            _writhe += (writheTarget - _writhe) * Math.Min(1.0, dt * 14.0);
            // Standing with nothing to do it lifts its head a little and tastes the air.
            double idle = running ? (1.0 - _moving) * (0.10 + 0.04 * Math.Sin(_time * 1.3)) : 0.0;
            double rearTarget = Math.Max(RearOf(mode, input.T), idle);
            _rear += (rearTarget - _rear) * Math.Min(1.0, dt * 30.0);
            double slamTarget = mode == HunterMode.Strike ? input.T * input.T * input.T : mode == HunterMode.Recover ? 1.0 - Smooth((input.T - 0.6) / 0.4) : 0.0;
            _slam += (slamTarget - _slam) * Math.Min(1.0, dt * 30.0);
            _fangs += (Math.Max(FangsOf(mode, input.T), 0.08 + 0.06 * Math.Sin(_time * 3.1)) - _fangs) * Math.Min(1.0, dt * 25.0);
            pose.Rear = _rear;
            pose.Fangs = _fangs;

            // A knock: a small spring.
            _flinchSpeed += (_flinch * -120.0 - _flinchSpeed * 14.0) * dt;
            _flinch += _flinchSpeed * dt;
            var knock = new Vec3d(_flinch.X * 0.04, Math.Max(0.0, _flinch.Y) * 0.03, 0);

            // ---- flat on the ground, in creature space, with the running wave and the thrash from side to side
            for (int i = 0; i < nodes; i++)
            {
                double dx = _gx[i] - _px, dz = _gz[i] - _pz;
                var flat = new Vec3d(cos * dx - sin * dz, HunterLayout.RideHeight + (_ny[i] - _py), sin * dx + cos * dz);
                int a = Math.Max(0, i - 1), b = Math.Min(nodes - 1, i + 1);
                double ax = _gx[a] - _gx[b], az = _gz[a] - _gz[b];
                double al = Math.Sqrt(ax * ax + az * az);
                // To the animal's right of the line of the body here.
                var side = al > 1e-9 ? new Vec3d((cos * az + sin * ax) / al, 0, (sin * az - cos * ax) / al) : Vec3d.Right;
                double taper = i == 0 ? 0.3 : i == 1 ? 0.65 : 1.0;
                double wave = 0.045 * _moving * Math.Sin(_phase - i * 0.75) + 0.20 * _writhe * Math.Sin(_time * 17.0 - i * 0.9);
                // A knock is felt most in the middle of what is left of it.
                double mid = Math.Sin(Math.PI * i / Math.Max(1.0, nodes - 1.0));
                pose.NodePosition[i] = flat + side * (wave * taper) + knock * (0.4 + 0.6 * mid);
            }

            // ---- the front lifted joint by joint from the last node left on the ground
            int lifted = Math.Min(body.RearSegs + 1, nodes - 1);
            Vec3d above = pose.NodePosition[lifted];
            for (int i = lifted - 1; i >= 0; i--)
            {
                Vec3d along = pose.NodePosition[i] - pose.NodePosition[i + 1];
                double run = Math.Sqrt(along.X * along.X + along.Z * along.Z), length = along.Magnitude;
                // It rears from the slope it lies on: at rest each joint lies along the ground (on the level, flat), fully
                // reared it stands as steeply as on the level, whatever the slope.
                double slope = Math.Atan2(along.Y, run);
                double pitch = slope + _rear * (RearPitch(lifted - 1 - i, lifted) - slope);
                Vec3d level = run > 1e-9 ? new Vec3d(along.X / run, 0, along.Z / run) : Vec3d.Forward;
                // (Node i + 1 has not been moved yet when its flat place is read here: the loop goes head-ward.)
                var raised = above + level * (length * Math.Cos(pitch)) + Vec3d.Up * (length * Math.Sin(pitch));
                above = raised;
                _lift[i] = raised;
            }
            for (int i = 0; i < lifted; i++) pose.NodePosition[i] = _lift[i];
            // The head comes down on the ground and lies there.
            pose.NodePosition[0] += new Vec3d(0, -0.15 * _slam, 0);
            if (nodes > 1) pose.NodePosition[1] += new Vec3d(0, -0.06 * _slam, 0);

            // ---- which way each piece faces
            for (int i = 0; i < nodes; i++)
            {
                int a = Math.Max(0, i - 1), b = Math.Min(nodes - 1, i + 1);
                Vec3d f = (pose.NodePosition[a] - pose.NodePosition[b]).Normalized;
                var level = new Vec3d(f.X, 0, f.Z);
                level = level.SqrMagnitude > 1e-9 ? level.Normalized : Vec3d.Forward;
                // The back of a piece that stands on end faces back the way the body came.
                Vec3d up = Vec3d.Up - level * f.Y;
                QuatD r = WalkerAnimator.Look(f, up);
                if (i == 0) r = r * QuatD.AngleAxis(Vec3d.Right, 0.75 * _rear - 0.10 * _slam);
                pose.NodeRotation[i] = r.Normalized;
            }

            // ---- head parts
            QuatD head = pose.NodeRotation[0];
            for (int side = 0; side < 2; side++)
            {
                double s = side == HunterLayout.RightSide ? 1.0 : -1.0;
                var root = new Vec3d(s * HunterLayout.FangRoot.X, HunterLayout.FangRoot.Y, HunterLayout.FangRoot.Z);
                pose.FangPosition[side] = pose.NodePosition[0] + head.Rotate(root);
                QuatD open = QuatD.AngleAxis(Vec3d.Up, s * 0.75 * _fangs);
                // The left fang is the right one rolled half a turn.
                if (side == HunterLayout.LeftSide) open = open * QuatD.AngleAxis(Vec3d.Forward, Math.PI);
                pose.FangRotation[side] = (head * open).Normalized;

                root = new Vec3d(s * HunterLayout.FeelerRoot.X, HunterLayout.FeelerRoot.Y, HunterLayout.FeelerRoot.Z);
                pose.FeelerPosition[side] = pose.NodePosition[0] + head.Rotate(root);
                double yaw = s * (0.50 + 0.22 * Math.Sin(_time * 2.3 + side * 1.9) + 0.45 * _rear + 0.3 * _writhe * Math.Sin(_time * 13.0 + side));
                double pitch = -0.10 + 0.16 * Math.Sin(_time * 1.7 + side * 2.6) - 0.5 * _rear;
                pose.FeelerRotation[side] = (head * QuatD.AngleAxis(Vec3d.Up, yaw) * QuatD.AngleAxis(Vec3d.Right, pitch)).Normalized;
            }

            // ---- legs
            for (int leg = 0; leg < body.Kept * 2; leg++)
            {
                int seg = HunterLayout.SegOf(leg), node = seg + 1, sideOf = HunterLayout.SideOf(leg);
                double s = HunterLayout.Sign(leg);
                double inAir = Math.Max(0.0, Math.Min(1.0, (pose.NodePosition[node].Y - (HunterLayout.RideHeight + _ny[node] - _py) - 0.05) / 0.25));
                double wave = _phase - seg * 0.8 + (sideOf == HunterLayout.LeftSide ? Math.PI : 0.0);
                double thrash = _writhe * Math.Sin(_time * 21.0 - seg * 1.3 + sideOf * 2.0);
                var walking = new Vec3d(s * 0.80, -0.50 + 0.30 * Math.Max(0.0, Math.Cos(wave)) * _moving + 0.35 * Math.Max(0.0, thrash), 0.50 * Math.Sin(wave) * _moving + 0.3 * thrash);
                var grasping = new Vec3d(s * 0.75, -0.10 + 0.22 * Math.Sin(_time * 7.0 - seg * 0.9 + sideOf * Math.PI), 0.30);
                Vec3d way = (walking + (grasping - walking) * inAir).Normalized;
                QuatD frame = pose.NodeRotation[node];
                pose.LegPosition[leg] = pose.NodePosition[node] + frame.Rotate(HunterLayout.HipOf(leg));
                pose.LegRotation[leg] = (frame * WalkerAnimator.Look(way, new Vec3d(s * 0.4, 0.9, 0))).Normalized;
            }

            // ---- the two long legs it trails
            if (body.HasTail)
            {
                int last = nodes - 1;
                QuatD frame = pose.NodeRotation[last];
                for (int side = 0; side < 2; side++)
                {
                    double s = side == HunterLayout.RightSide ? 1.0 : -1.0;
                    var root = new Vec3d(s * HunterLayout.TailRoot.X, HunterLayout.TailRoot.Y, HunterLayout.TailRoot.Z);
                    pose.TailPosition[side] = pose.NodePosition[last] + frame.Rotate(root);
                    var way = new Vec3d(s * (0.30 + 0.10 * Math.Sin(_time * 2.1 + side * 2.0) + 0.3 * _writhe * Math.Sin(_time * 15.0 + side)), 0.10 + 0.06 * Math.Sin(_time * 1.6 + side), -1.0);
                    pose.TailRotation[side] = (frame * WalkerAnimator.Look(way, Vec3d.Up)).Normalized;
                }
            }
        }

        readonly Vec3d[] _lift = new Vec3d[HunterLayout.Nodes];
    }
}
