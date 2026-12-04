using System;
using OrbitalAnte.Core;

namespace OrbitalAnte.Creatures
{
    public enum HunterMode
    {
        /// <summary>On its legs: wandering, weaving in, running a loop out and back after a strike.</summary>
        Run,
        /// <summary>The front of its body lifts off the ground, fangs wide: the warning.</summary>
        Rear,
        /// <summary>The head whips forward and down.</summary>
        Strike,
        /// <summary>Its head lies where it landed for a moment: the time to shoot it.</summary>
        Recover,
        /// <summary>It has just been cut in two: it thrashes on the spot.</summary>
        Writhe,
    }

    /// <summary>How the Cave hunter behaves: every number a designer may want to change. On the CreatureConfig asset.</summary>
    [Serializable]
    public sealed class HunterRules
    {
        /// <summary>Metres a second: quicker than the player walks, slower than they sprint (8).</summary>
        public float pace = 5.6f;
        public float wanderPace = 1.1f;
        /// <summary>Radians a second, whole. With its pace this is the tightest circle it can run (about 2.3 m).</summary>
        public float turnRate = 2.4f;
        /// <summary>Cut right down it turns this many times quicker (in between, in proportion).</summary>
        public float shortTurn = 1.6f;
        /// <summary>With someone inside its reach it all but stops and swings its head round this many times quicker, so it cannot be out-circled.</summary>
        public float closeTurn = 2.6f;
        public float sightRange = 40f;
        /// <summary>Further off than this it weaves from side to side as it comes.</summary>
        public float weaveBeyond = 5f;
        /// <summary>Radians a second, and seconds for one whole weave.</summary>
        public float weave = 0.9f;
        public float weaveSeconds = 1.6f;
        /// <summary>Seconds it stands reared before it strikes: the warning.</summary>
        public float rearSeconds = 0.75f;
        public float strikeSeconds = 0.2f;
        /// <summary>Seconds its head lies still after a strike, hit or miss.</summary>
        public float recoverSeconds = 0.8f;
        /// <summary>Seconds it runs out and round before it comes in again.</summary>
        public float loopSeconds = 1.8f;
        public float biteDamage = 22f;
        /// <summary>How near the head must land to bite (a person is about 0.4 m across).</summary>
        public float biteRadius = 0.8f;
        /// <summary>Seconds it thrashes after being cut in two.</summary>
        public float writheSeconds = 0.9f;
        /// <summary>Seconds after a thrash in which another cut does not stop it again.</summary>
        public float steadySeconds = 2.5f;
        public float wanderRadius = 18f;
        public HunterHp hp = HunterHp.Default;
        /// <summary>Seconds a loose piece lies before it fades.</summary>
        public float pieceLife = 30f;
        /// <summary>Shared with the other creatures' loose pieces.</summary>
        public int maxLoosePieces = 34;
        /// <summary>
        /// In a cave network (Ralph loop pass 12): seconds it goes on to where it last saw someone it has lost sight of
        /// (round a corner, behind a pillar), or to where a shot that hurt it came from, before it gives them up and goes
        /// home. Out in the open it never did, and still does not: there it forgets at once.
        /// </summary>
        public float searchSeconds = 6f;
        /// <summary>
        /// In a cave network: seconds it goes on to where a shot that hurt it came from before it gives up. Longer than
        /// <see cref="searchSeconds"/>, because a shot can come from across the network, out of its sight; it gives up
        /// sooner only where it cannot get further.
        /// </summary>
        public float shotSearchSeconds = 16f;
        /// <summary>
        /// In a cave network: seconds it looks about where it last saw someone (or where a shot came from) once it gets
        /// there, its head swinging from side to side, before it gives them up: the moment to slip past it.
        /// </summary>
        public float lookSeconds = 2.5f;
        /// <summary>In a cave network: how far from where it lies in its lair it prowls (metres along the ground); further off and nobody about, it goes home.</summary>
        public float prowlRadius = 6f;
        /// <summary>
        /// In a cave network there is no room to run a loop out and round: after a strike it runs this far back (metres),
        /// away from where it struck along a line it can take, then comes in again.
        /// </summary>
        public float loopBack = 4f;
        /// <summary>In a cave network: seconds of refused steps (counted up quickly, down slowly) before it gives up a place it cannot get to.</summary>
        public float stuckSeconds = 0.8f;
    }

    public struct HunterSenses
    {
        public bool SeesPlayer;
        /// <summary>The player's feet in creature space (x right, z ahead; the origin is under its head).</summary>
        public Vec3d Player;
        public Vec3d Home;
        /// <summary>Something solid is in the way of the last move.</summary>
        public bool Blocked;
        /// <summary>
        /// In a cave network (Ralph loop pass 12): the player is somewhere it cannot follow (out of the cave, over no floor,
        /// held up off its floor on their jets). It never strikes at the floor under them: it waits.
        /// </summary>
        public bool Aloft;
        /// <summary>
        /// In a cave network: the player is nowhere in its cave (out of its air, or there is no player), so nobody can come
        /// upon it or see it. With nobody after it, it lies still where it is until someone comes in (Ralph loop pass 12's
        /// Deck review: prowling for nobody cost about eight times what the stalker's lying still does).
        /// </summary>
        public bool Elsewhere;
    }

    /// <summary>
    /// When a creature that hunts by sight calls (Ralph loop pass 12's design review: the Cave hunter was silent from seeing
    /// someone until it reared within reach, and could not be told from the Blind stalker by ear): the first look at which
    /// it sees the player after not seeing them for <see cref="After"/> seconds. Only sightings while it is after the
    /// player count: one while it is after a soldier neither calls nor keeps it from calling when it turns to them. Plain C#.
    /// </summary>
    public struct SpotCall
    {
        /// <summary>Seconds unseen after which seeing them again is a fresh sighting.</summary>
        public const double After = 3.0;

        double _seenAt;
        bool _ever;

        /// <summary>Whether it calls now: it <paramref name="sees"/> the player at <paramref name="now"/>, while it is after them.</summary>
        public bool Step(bool sees, double now)
        {
            if (!sees) return false;
            bool call = !_ever || now - _seenAt >= After;
            _ever = true;
            _seenAt = now;
            return call;
        }
    }

    public struct HunterOrders
    {
        /// <summary>Creature space, metres a second. It never backs up: a long body cannot.</summary>
        public Vec3d Velocity;
        public double TurnRate;
        public HunterMode Mode;
        /// <summary>How far through the mode it is, 0 to 1 (0 while running).</summary>
        public double T;
        /// <summary>True on the one step the head lands.</summary>
        public bool Landed;
        /// <summary>
        /// While it rears and strikes, how far ahead of its origin along its heading its head will land (metres): where it
        /// would aim now while it follows, where it aimed once it has, what is left of the lunge after that; 0 otherwise. For
        /// the visor, when the strike is at someone else (<see cref="WarningAim"/>).
        /// </summary>
        public double StrikeAhead;
    }

    /// <summary>
    /// What a Cave hunter decides, with no Unity types. It weaves in on its legs, and within reach it rears (the
    /// warning), follows the player until <see cref="LockAt"/> of the way through, then whips its head down on where
    /// they stood: a step back or aside after that is a miss (constitution rule 3). Its head then lies still for a
    /// moment, and it runs a loop out and round before it comes in again (rule 8). How far it reaches goes with how
    /// much of it is left (<see cref="Reach"/>), and cutting it in two stops whatever it was doing while it thrashes
    /// (<see cref="Stagger"/>): a cut during the warning is a strike that never comes.
    ///
    /// In a cave network (Ralph loop pass 12, given a <see cref="Ground"/>) it finds its way along the passages to whoever
    /// it sees or was hurt by, strikes only along a line it could take (no wall, pit or other level between) and never at
    /// the floor under someone it cannot follow, runs back a few metres after a strike in place of its loop, goes on to
    /// where it last saw someone it has lost, and with nobody about prowls its lair and rests. With no ground (the practice
    /// range) every rule is as it was.
    /// </summary>
    public sealed class HunterBrain
    {
        /// <summary>The share of the rear after which it no longer follows the player.</summary>
        public const double LockAt = 0.65;
        /// <summary>Where the bite is, ahead of its origin, once the head has landed.</summary>
        public const double BiteAhead = 0.3;
        /// <summary>Seconds a hit keeps it after whoever hurt it, knowing where they are.</summary>
        public const double AlertSeconds = 8.0;
        /// <summary>In a cave: how near a place along the ground counts as there (metres).</summary>
        public const double Arrive = 1.2;
        /// <summary>In a cave: how often it takes note of where it sees someone (seconds).</summary>
        const double NoteEvery = 0.25;
        /// <summary>In a cave: how far its head swings to either side as it looks about (radians).</summary>
        public const double LookSwing = 1.0;
        /// <summary>
        /// In a cave: leaving one of the camps' soldiers for the player within this many seconds of the player's hit (the hit
        /// that turned it), it takes note of where the player is, as the hit would have told it.
        /// </summary>
        const double TurnedByHitWithin = 1.0;

        readonly HunterRules _rules;
        readonly SeededRandom _random;
        double _t, _alert, _lunge, _loop, _loopSide = 1.0, _weave, _wanderFor, _wanderTurn, _steady;
        // In a cave network (Ralph loop pass 12): where it last saw them and where it runs back to after a strike, kept
        // where the world keeps them (Ground.Hold), and how long its steps have been refused.
        Vec3d _seen, _loopTo;
        double _sinceSeen = 100.0, _sinceNoted = 100.0, _stuck;
        bool _hasSeen, _hasLoopTo, _gaveUp, _under, _goingRound, _resting, _restingNow, _goingHome, _after, _hunted, _hurtNote, _fromShot;
        double _lookFor;

        public HunterBrain(HunterRules rules, int seed)
        {
            _rules = rules ?? new HunterRules();
            _random = new SeededRandom(seed);
            _weave = _random.NextDouble() * 6.0;
        }

        public HunterMode Mode { get; private set; } = HunterMode.Run;
        public bool Alerted => _alert > 0.0;
        /// <summary>Running out and round after a strike or a cut.</summary>
        public bool Looping => Mode == HunterMode.Run && _loop > 0.0;

        /// <summary>
        /// Out on a world (Ralph loop pass 12: a cave network), the ground it walks: where places are kept and how it finds
        /// its way round walls to them. Null in the practice range, where every rule is as it was.
        /// </summary>
        public ICaveGround Ground;

        /// <summary>
        /// After someone: it sees them, was hurt lately, is going to where it last saw them (in a cave), or is in a strike
        /// and the run that follows it. For the music, the readout and the playtest log (whom is the Unity side's to say).
        /// </summary>
        public bool AfterPrey => _after;

        /// <summary>In a cave, lying still in its lair with nobody about: it may be posed less often, and may give its place to a lair nearer the player.</summary>
        public bool Resting => _restingNow;

        /// <summary>
        /// In a cave, the one it is after is straight over or under it on another level with no way round by the passages:
        /// out of its reach, and it waits there. For the pay's judgement (<see cref="LandReach"/>): a step it will not take
        /// counts as one refused. On its way round to them it is not held back.
        /// </summary>
        public bool HeldBack => _under && !_goingRound;

        /// <summary>
        /// In a cave, it gave up where it last saw someone because it could not get there, and is on its way home: still
        /// kept from them, for the pay's judgement. Over as it sees them again, is hurt again or is home.
        /// </summary>
        public bool GaveUp => _gaveUp && Mode == HunterMode.Run;

        /// <summary>In a cave, looking about where it last saw someone (or where a shot came from), before it gives them up.</summary>
        public bool Looking => _lookFor > 0.0 && Mode == HunterMode.Run;

        /// <summary>
        /// In a cave: it has seen the one it is after lately (it is after them, and where it last took note of them it saw
        /// them, not only where a shot came from). Its sight then reaches as far as it ever does, whatever the dark and
        /// their stance: once spotted you are hunted (as the soldiers, <c>MannequinCombat.SightRange</c>).
        /// </summary>
        public bool Spotted => _after && _hasSeen && !_fromShot;

        /// <summary>
        /// The player's own hit. In the practice range it keeps it after them, knowing where they are, for
        /// <paramref name="seconds"/>. In a cave it tells it once where the shot came from, and it goes there; only sight
        /// tells it where they are after that (Ralph loop pass 12's design review: an alert that followed the player round
        /// corners and through the rock for eight seconds was a rule nobody could see).
        /// </summary>
        public void Alert(double seconds = AlertSeconds)
        {
            _alert = Math.Max(_alert, seconds);
            _hurtNote = true;
        }

        /// <summary>
        /// Keeps only what the player's own hit told it (as the other creatures of the camps' fight do): leaving one of the
        /// camps' soldiers for the player, the alert a soldier's fight left is cut to what the player's last hit
        /// (<paramref name="sincePlayersHurt"/> seconds ago) would have left, and where it last saw the soldier is let go.
        /// </summary>
        public void Calm(double sincePlayersHurt)
        {
            _alert = Math.Min(_alert, Math.Max(0.0, AlertSeconds - sincePlayersHurt));
            _hasSeen = false;
            _gaveUp = false;
            _lookFor = 0.0;
            // In a cave, the player's hit that turned it just now still tells it where they are (taken on its next think,
            // when the player is the one it is told about).
            _hurtNote = sincePlayersHurt < TurnedByHitWithin;
        }

        /// <summary>From how far it strikes: a little less for every segment cut away (2.2 m whole, 1 m cut right down).</summary>
        public static double Reach(HunterBody body) => 1.0 + 1.2 * body.LengthShare;

        /// <summary>
        /// It has been cut in two: whatever it was doing stops and it thrashes. Not twice running: while it thrashes
        /// and for a while after, another cut shortens it but does not stop it, so it cannot be held still for good.
        /// </summary>
        public bool Stagger()
        {
            if (Mode == HunterMode.Writhe || _steady > 0.0) return false;
            Mode = HunterMode.Writhe;
            _t = 0.0;
            return true;
        }

        /// <summary>Is someone whose feet are here (creature space, after the head has landed) bitten?</summary>
        public bool BiteHits(Vec3d playerFeet)
        {
            double z = playerFeet.Z - BiteAhead;
            return Math.Sqrt(playerFeet.X * playerFeet.X + z * z) < _rules.biteRadius && playerFeet.Y < 1.2 && playerFeet.Y > -1.5;
        }

        void Enter(HunterMode mode)
        {
            Mode = mode;
            _t = 0.0;
        }

        public HunterOrders Think(HunterBody body, in HunterSenses senses, double dt)
        {
            var orders = new HunterOrders { Mode = Mode };
            if (!body.Alive) return orders;
            _alert = Math.Max(0.0, _alert - dt);
            double pace = _rules.pace * body.SpeedShare;
            _steady = Math.Max(0.0, _steady - dt);
            double turn = _rules.turnRate * (1.0 + (_rules.shortTurn - 1.0) * (1.0 - body.LengthShare));
            var toPlayer = new Vec3d(senses.Player.X, 0, senses.Player.Z);
            double distance = toPlayer.Magnitude;
            double bearing = Math.Atan2(toPlayer.X, toPlayer.Z);
            bool routed = Ground != null;
            // In a cave only sight keeps it after someone where they are (a hit tells it once where the shot came from:
            // Note); in the practice range a hit keeps it after them for a while, as it always did.
            bool hunting = senses.SeesPlayer || Alerted && !routed;
            double reach = Reach(body);
            _restingNow = false;
            if (routed) Note(senses, hunting, dt);
            _hurtNote = false;

            switch (Mode)
            {
                case HunterMode.Rear:
                    _t += dt / Math.Max(0.2, _rules.rearSeconds);
                    if (_t < LockAt && hunting)
                    {
                        orders.TurnRate = Toward(bearing, turn * 1.3);
                        _lunge = Math.Max(0.2, Math.Min(reach + 0.4, distance - (BiteAhead - 0.05)));
                    }
                    if (_t >= 1.0) Enter(HunterMode.Strike);
                    break;

                case HunterMode.Strike:
                {
                    double step = dt / Math.Max(0.05, _rules.strikeSeconds);
                    // The last step is cut short, so it lunges exactly as far as it aimed.
                    double share = Math.Min(step, 1.0 - _t);
                    if (!senses.Blocked && dt > 0.0) orders.Velocity = new Vec3d(0, 0, _lunge * share / dt);
                    _t += step;
                    if (_t >= 1.0)
                    {
                        orders.Landed = true;
                        Enter(HunterMode.Recover);
                    }
                    break;
                }

                case HunterMode.Recover:
                    _t += dt / Math.Max(0.1, _rules.recoverSeconds);
                    if (_t >= 1.0) LoopAway(1.0, senses);
                    break;

                case HunterMode.Writhe:
                    _t += dt / Math.Max(0.1, _rules.writheSeconds);
                    if (_t >= 1.0)
                    {
                        _steady = _rules.steadySeconds;
                        LoopAway(0.6, senses);
                    }
                    break;

                default:
                    if (routed) RunInCave(senses, ref orders, hunting, distance, bearing, pace, turn, reach, dt);
                    else if (hunting) Hunt(senses, ref orders, distance, bearing, pace, turn, reach, dt);
                    else Wander(senses, ref orders, pace, turn, dt);
                    break;
            }
            orders.Mode = Mode;
            orders.T = Mode == HunterMode.Run ? 0.0 : Math.Min(1.0, _t);
            if (Mode == HunterMode.Rear) orders.StrikeAhead = _lunge + BiteAhead;
            else if (Mode == HunterMode.Strike) orders.StrikeAhead = _lunge * Math.Max(0.0, 1.0 - _t) + BiteAhead;
            _after = Mode != HunterMode.Run || hunting || _loop > 0.0 || routed && _hasSeen;
            return orders;
        }

        void LoopAway(double share, in HunterSenses senses)
        {
            Enter(HunterMode.Run);
            _loop = _rules.loopSeconds * share;
            _loopSide = _random.NextDouble() < 0.5 ? -1.0 : 1.0;
            _hasLoopTo = false;
            if (Ground == null) return;
            // In a cave there is no room to run out and round: it runs back a few metres, away from where it struck and to
            // one side if it can, along a line it can take, with time to turn round first. Nowhere clear, it comes straight
            // in again.
            _loop = share * Math.Max(_rules.loopSeconds, 1.0 + _rules.loopBack / Math.Max(1.0, _rules.pace) + Math.PI / Math.Max(0.5, _rules.turnRate));
            double away = senses.Player.X * senses.Player.X + senses.Player.Z * senses.Player.Z > 1e-9 ? Math.Atan2(-senses.Player.X, -senses.Player.Z) : Math.PI;
            for (int k = 0; k < LoopTurns.Length; k++)
            {
                double angle = away + LoopTurns[k] * _loopSide;
                for (int d = 0; d < 2; d++)
                {
                    double far = _rules.loopBack * (d == 0 ? 1.0 : 0.55);
                    var place = new Vec3d(Math.Sin(angle) * far, 0.0, Math.Cos(angle) * far);
                    if (!Ground.Straight(place)) continue;
                    _loopTo = Ground.Hold(place);
                    _hasLoopTo = true;
                    _stuck = 0.0;
                    return;
                }
            }
            _loop = 0.0;
        }

        /// <summary>The ways it tries to run back after a strike in a cave, turned from straight away from the player (radians; to its chosen side first).</summary>
        static readonly double[] LoopTurns = { 0.5, -0.5, 0.0, 1.2, -1.2 };

        // ------------------------------------------------------------------ in a cave network (Ralph loop pass 12)

        /// <summary>The bearing of a point to head for (creature space), 0 straight ahead.</summary>
        static double Steer(Vec3d to) => to.X * to.X + to.Z * to.Z > 1e-12 ? Math.Atan2(to.X, to.Z) : 0.0;

        static double Across(Vec3d v) => Math.Sqrt(v.X * v.X + v.Z * v.Z);

        /// <summary>
        /// Where it sees the one it is after is taken note of, a few times a second, and where a shot that hurt it came from
        /// at once; and whether they stand over or under it on another level.
        /// </summary>
        void Note(in HunterSenses senses, bool hunting, double dt)
        {
            _sinceSeen += dt;
            _sinceNoted += dt;
            if (hunting || _hurtNote)
            {
                if (!_hasSeen || _hurtNote || _sinceNoted >= NoteEvery)
                {
                    _seen = Ground.Hold(senses.Player);
                    _sinceNoted = 0.0;
                }
                _hasSeen = true;
                _sinceSeen = 0.0;
                _gaveUp = false;
                _lookFor = 0.0;
                // A place it saw them at, or only where a shot came from (which may be across the network).
                _fromShot = !hunting;
            }
            // Standing straight over or under it on another level: no step of its takes it there from here. (Someone held
            // up over its floor, on their jets or in a jump, is not on another level: it waits under them, Aloft.)
            _under = hunting && !senses.Aloft && Across(senses.Player) < 1.5 && Math.Abs(senses.Player.Y) > 1.6;
        }

        void RunInCave(in HunterSenses senses, ref HunterOrders orders, bool hunting, double distance, double bearing, double pace, double turn, double reach, double dt)
        {
            // Losing sight of them starts the search afresh.
            if (_hunted && !hunting) _stuck = 0.0;
            _hunted = hunting;
            _goingRound = false;
            // Something solid in the way: the Unity side says so on the frames it refused a step, so the time is counted up
            // quickly and down slowly (and never past the dial, so a long hunt against a wall is not a search given up at once).
            _stuck = Math.Min(_rules.stuckSeconds, Math.Max(0.0, _stuck + (senses.Blocked || _under ? dt : -0.25 * dt)));
            bool stuck = _stuck >= _rules.stuckSeconds * 0.375;

            if (_loop > 0.0)
            {
                // Back along a line it can take, then in again.
                _loop -= dt;
                Vec3d to = _hasLoopTo ? Ground.Recall(_loopTo) : Vec3d.Zero;
                if (!_hasLoopTo || to.Magnitude < Arrive || distance > 9.0 || stuck) _loop = 0.0;
                else
                {
                    Go(to, pace, turn, senses.Blocked, ref orders);
                    return;
                }
            }
            if (hunting)
            {
                bool inReach = distance < reach;
                // Only along a line it could take, at someone on its own level it can follow: never through a wall, over a
                // pit or at the floor under someone held up over it.
                if (inReach && Math.Abs(bearing) < 0.4 && !senses.Aloft && Math.Abs(senses.Player.Y) < 1.2 && Ground.Straight(senses.Player))
                {
                    Enter(HunterMode.Rear);
                    _lunge = Math.Max(0.2, distance - (BiteAhead - 0.05));
                    return;
                }
                Vec3d way = distance > 0.5 || _under ? Ground.Way(senses.Player) : senses.Player;
                // Straight over or under it on another level (at a shaft's mouth): round by the passages if they lead
                // there, for it sees them (Ralph loop pass 12: under a shaft it once stared up at someone for good, where
                // the stalker found its way round and bit). With no way round, it waits there, as under someone held up.
                bool round = _under && Across(way - senses.Player) > 1.5;
                _goingRound = round;
                if (inReach && senses.Aloft || _under && !round)
                {
                    // Held up over it, or over it with no way round: it waits there, its head on them.
                    orders.TurnRate = Math.Max(-turn * _rules.closeTurn, Math.Min(turn * _rules.closeTurn, bearing * 14.0));
                    return;
                }
                bool straight = (way - senses.Player).SqrMagnitude < 0.09;
                if (!straight || senses.Blocked)
                {
                    Go(way, pace, turn, senses.Blocked, ref orders);
                    return;
                }
                // In the open of a room, as in the practice range: someone inside its reach cannot walk round it faster than
                // its head comes round, and further off it weaves as it comes.
                orders.TurnRate = inReach ? Math.Max(-turn * _rules.closeTurn, Math.Min(turn * _rules.closeTurn, bearing * 14.0)) : Toward(bearing, turn);
                if (distance > _rules.weaveBeyond)
                {
                    _weave += dt;
                    orders.TurnRate += _rules.weave * Math.Sin(_weave * 2.0 * Math.PI / Math.Max(0.3, _rules.weaveSeconds));
                }
                double facing = Math.Abs(bearing) < 0.8 ? 1.0 : 0.55;
                if (inReach) facing = 0.2;
                orders.Velocity = new Vec3d(0, 0, pace * facing);
                return;
            }
            if (_hasSeen)
            {
                // Lost sight of them (or hurt by someone it cannot see): to where it last saw them, or where the shot came
                // from, by the passages, for a while; there it looks about before it gives them up.
                Vec3d place = Ground.Recall(_seen);
                if (_lookFor > 0.0 || place.Magnitude < Arrive)
                {
                    if (_lookFor <= 0.0) _lookFor = Math.Max(dt, _rules.lookSeconds);
                    double t = Math.Max(0.1, _rules.lookSeconds) - _lookFor;
                    _lookFor -= dt;
                    if (_lookFor <= 0.0) _hasSeen = false;
                    else
                    {
                        // Its head swings to one side and the other and back, once over the look: never a rear, which
                        // means only its warning.
                        double period = Math.Max(0.1, _rules.lookSeconds);
                        double rate = LookSwing * 2.0 * Math.PI / period * Math.Cos(2.0 * Math.PI * t / period);
                        orders.TurnRate = Math.Max(-turn, Math.Min(turn, rate * _loopSide));
                        return;
                    }
                }
                else if (_sinceSeen > (_fromShot ? Math.Max(_rules.searchSeconds, _rules.shotSearchSeconds) : _rules.searchSeconds))
                {
                    _hasSeen = false;
                }
                else if (stuck)
                {
                    // It cannot get there: it gives them up.
                    _hasSeen = false;
                    _gaveUp = true;
                }
                else
                {
                    Go(Ground.Way(place), pace, turn, senses.Blocked, ref orders);
                    return;
                }
            }
            WanderInCave(senses, ref orders, pace, turn, dt);
        }

        /// <summary>Heads for a point (creature space): slower the more it must turn, so it turns in less room; turning on the spot toward it when something is in front.</summary>
        void Go(Vec3d way, double speed, double turn, bool blocked, ref HunterOrders orders)
        {
            double heading = Steer(way);
            if (blocked)
            {
                // It cannot back up: it turns on the spot toward where it is going, until the way is clear.
                orders.TurnRate = (heading >= 0 ? 1.0 : -1.0) * turn;
                orders.Velocity = new Vec3d(0, 0, 0.15 * speed);
                return;
            }
            orders.TurnRate = Toward(heading, turn);
            double facing = Math.Max(0.15, Math.Cos(Math.Min(Math.PI * 0.5, Math.Abs(heading) * 1.3)));
            orders.Velocity = new Vec3d(0, 0, speed * facing);
        }

        /// <summary>
        /// Nobody about, in a cave: it goes home by the passages at a walk, then prowls its lair, now and then lying still a
        /// while, and turns from the walls.
        /// </summary>
        void WanderInCave(in HunterSenses senses, ref HunterOrders orders, double pace, double turn, double dt)
        {
            _loop = 0.0;
            Vec3d home = senses.Home;
            // (Measured with the height: a room straight over or under its lair is not home.)
            double homeAcross = home.Magnitude;
            if (homeAcross > _rules.prowlRadius || _goingHome && homeAcross > _rules.prowlRadius * 0.5)
            {
                _goingHome = true;
                Go(homeAcross > Arrive ? Ground.Way(home) : home, Math.Min(pace, _rules.wanderPace * 2.0), turn, senses.Blocked, ref orders);
                return;
            }
            _goingHome = false;
            _gaveUp = false;
            if (senses.Elsewhere)
            {
                // Nobody in its cave: it lies still where it is, and takes up its prowl again a little after someone comes in.
                _resting = true;
                _wanderFor = Math.Max(_wanderFor, 1.0);
                _restingNow = true;
                return;
            }
            _wanderFor -= dt;
            if (_wanderFor <= 0.0)
            {
                // Lie still a while, or prowl a while.
                _resting = _random.NextDouble() < 0.45;
                _wanderFor = _resting ? 3.0 + 4.0 * _random.NextDouble() : 2.0 + 3.0 * _random.NextDouble();
                _wanderTurn = (_random.NextDouble() - 0.5) * 1.2;
            }
            if (_resting)
            {
                _restingNow = true;
                return;
            }
            if (senses.Blocked) orders.TurnRate = turn * 0.8;
            else if (homeAcross > _rules.prowlRadius * 0.7) orders.TurnRate = Toward(Steer(home), turn * 0.6);
            else orders.TurnRate = _wanderTurn;
            orders.Velocity = new Vec3d(0, 0, Math.Min(_rules.wanderPace, pace) * (senses.Blocked ? 0.15 : 1.0));
        }

        void Hunt(in HunterSenses senses, ref HunterOrders orders, double distance, double bearing, double pace, double turn, double reach, double dt)
        {
            bool inReach = distance < reach;
            if (inReach && Math.Abs(bearing) < 0.4 && _loop <= 0.0)
            {
                Enter(HunterMode.Rear);
                _lunge = Math.Max(0.2, distance - (BiteAhead - 0.05));
                return;
            }
            if (senses.Blocked)
            {
                // It cannot back up: it turns on the spot, toward the player's side, until the way is clear.
                orders.TurnRate = (bearing >= 0 ? 1.0 : -1.0) * turn;
                orders.Velocity = new Vec3d(0, 0, 0.15 * pace);
                return;
            }
            if (_loop > 0.0)
            {
                // Out and round: it keeps the player off to one side and behind until the loop is run.
                _loop -= dt;
                if (distance > 9.0) _loop = 0.0;
                orders.TurnRate = Toward(Wrap(bearing + _loopSide * 2.4), turn);
                orders.Velocity = new Vec3d(0, 0, pace);
                return;
            }
            // Someone inside its reach cannot walk round it faster than its head comes round.
            orders.TurnRate = inReach ? Math.Max(-turn * _rules.closeTurn, Math.Min(turn * _rules.closeTurn, bearing * 14.0)) : Toward(bearing, turn);
            if (distance > _rules.weaveBeyond)
            {
                _weave += dt;
                orders.TurnRate += _rules.weave * Math.Sin(_weave * 2.0 * Math.PI / Math.Max(0.3, _rules.weaveSeconds));
            }
            // Facing away it slows, so it turns in less room; inside its reach and not yet facing, it all but stops.
            double facing = Math.Abs(bearing) < 0.8 ? 1.0 : 0.55;
            if (inReach) facing = 0.2;
            orders.Velocity = new Vec3d(0, 0, pace * facing);
        }

        void Wander(in HunterSenses senses, ref HunterOrders orders, double pace, double turn, double dt)
        {
            _loop = 0.0;
            _wanderFor -= dt;
            if (_wanderFor <= 0.0)
            {
                _wanderFor = 2.0 + 3.0 * _random.NextDouble();
                _wanderTurn = (_random.NextDouble() - 0.5) * 1.2;
                if (_random.NextDouble() < 0.25) _wanderTurn = 0.0;
            }
            var home = new Vec3d(senses.Home.X, 0, senses.Home.Z);
            if (senses.Blocked) orders.TurnRate = turn * 0.8;
            else if (home.Magnitude > _rules.wanderRadius) orders.TurnRate = Toward(Math.Atan2(home.X, home.Z), turn * 0.6);
            else orders.TurnRate = _wanderTurn;
            orders.Velocity = new Vec3d(0, 0, Math.Min(_rules.wanderPace, pace) * (senses.Blocked ? 0.15 : 1.0));
        }

        static double Wrap(double angle)
        {
            while (angle > Math.PI) angle -= 2.0 * Math.PI;
            while (angle < -Math.PI) angle += 2.0 * Math.PI;
            return angle;
        }

        /// <summary>A turn rate that closes a bearing without swinging past it.</summary>
        static double Toward(double bearing, double rate) => Math.Max(-rate, Math.Min(rate, bearing * 3.0));
    }
}
