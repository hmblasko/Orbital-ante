using System;
using System.Collections.Generic;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Ambusher against the camps' soldiers as the game runs them (Ralph loop pass 15's design review, its first
    /// finding: the soldier of the first model hit with every round, saw it at once and never had to turn, aim or react, so
    /// it said nothing about a real squad's fight). Here each soldier thinks five to eight times a second, turns its gun on
    /// the worm only once it can see it and it is after one of them or struck one of them (<c>MannequinCombat.PickBeast</c>),
    /// gives itself a reaction beat on a new foe, steps back once within 4.5 m and then stands at least 2.5 s, turns at its
    /// own rate, brings its gun round (55 degrees either side of where it faces, steady within 9), and fires the rifle's
    /// bursts with its spread, bloom and aim error at the middle of what shows of the worm (<c>Ambusher.AimPoint</c>: the
    /// sand breaking over its head as it rises, <see cref="AmbusherLayout.SandBreaks"/>), and loses it a moment after it
    /// goes under; every round is traced against the worm's real pose, piece by piece, as the game lays its hitboxes on it,
    /// and stops at the ground. The worm is its real brain, animator and body on the real sand of the worlds, with its camp
    /// side's look by feel as the game runs it: it leaves a soldier off their feet alone (<see cref="CampEar.LeavesAlone"/>)
    /// and gives the camps up for a while after a hold or after its goes at them took nobody (<see cref="CampRest"/>). A
    /// model, never a playtest: flat ground, no cover, nobody shooting at the soldiers, the player far off and still. Without
    /// the three rules this model was built to judge (the first run of it), its first ambush took a lone soldier four times
    /// in five and a squad lost a man in nearly nine fights in ten, and lone fights went past a minute.
    /// </summary>
    public partial class AmbusherInTheSandTests
    {
        /// <summary>How many times each test goes round the burrows (eight burrows, eight ways each): 256 fights, a few per cent apart run to run.</summary>
        const int SquadRounds = 4;

        /// <summary>
        /// A lone soldier walking across its sand, who fights it as the game's soldiers fight every creature once it is up and
        /// after them: taken on the worm's first ambush (from its first coming up at them to its first going back under)
        /// only some of the time, between a third and two thirds (pass 15's design review): an ambush that never fails is a
        /// trap the camps walk into blind, one that never works is a worm nobody fears; and no fight drags on.
        /// </summary>
        [Test]
        public void ALoneSoldierWhoFightsItAsTheGamesSoldiersDo_IsTakenOnItsFirstAmbush_OnlySomeOfTheTime()
        {
            var rules = new LandFieldRules();
            int walked = 0, ambushed = 0, firstTaken = 0, taken = 0, shinOff = 0, killed = 0, longFights = 0, rests = 0, gaveUp = 0, n = 0;
            double longest = 0.0;
            for (int round = 0; round < SquadRounds; round++)
            foreach (Site site in Sites(rules, 8, 0.0))
            {
                n++;
                for (int k = 0; k < 8; k++)
                {
                    // Every fight its own: the ways turned and the soldiers' dice thrown afresh each round (the burrows repeat).
                    site.Bearing = k * Math.PI / 4 + n * 0.37;
                    var fight = new SquadFight(site, n * 1000 + k * 7 + 100000);
                    fight.Settle(3.0);
                    fight.Soldier(-30.0, 2.5);
                    fight.RunUntilOver(SquadFight.LongestRun);
                    walked++;
                    string where = site + " way " + k + ": " + fight.Story();
                    TestContext.Out.WriteLine(where);
                    Assert.IsFalse(fight.LeftTheSand, where + ": never out of its sand");
                    if (fight.FirstUp < 0.0) continue;
                    ambushed++;
                    if (fight.TakenOnFirstAmbush) firstTaken++;
                    if (fight.Holds > 0) taken++;
                    if (fight.ShinsOff > 0) shinOff++;
                    if (fight.Killed) killed++;
                    rests += fight.Rests;
                    gaveUp += fight.GaveUp;
                    longest = Math.Max(longest, fight.Length);
                    if (fight.Length > SquadFight.TooLong) longFights++;
                }
            }
            TestContext.Out.WriteLine($"{walked} walked in, {ambushed} ambushed: {firstTaken} taken on its first ambush, {taken} taken at all, {shinOff} lost a shin, "
                                      + $"{killed} killed it; it gave the camps up {rests} times ({gaveUp} after its goes); longest fight {longest:0.0} s, {longFights} over {SquadFight.TooLong} s");
            Assert.GreaterOrEqual(ambushed * 2, walked, "it comes up at most soldiers who walk across its sand");
            Assert.GreaterOrEqual(firstTaken * 3, ambushed, "its first ambush takes at least a third of lone soldiers who fight it");
            Assert.LessOrEqual(firstTaken * 3, ambushed * 2, "and at most two thirds: those who step back in time get away");
            Assert.AreEqual(0, longFights, "no fight goes on longer than " + SquadFight.TooLong + " s");
        }

        /// <summary>
        /// A squad of three walking across its sand in a wedge, every one of them fighting it as the game's soldiers do: the
        /// squad loses a man (a shin chewed off) in a quarter to two thirds of its fights (pass 15's design review: a worm
        /// that never costs a squad anything is scenery, one that always does is a hidden rule of its sand), the squad's fire
        /// frees some of those it takes before the shin comes off, and no fight lasts more than 45 s.
        /// </summary>
        [Test]
        public void ASquadOfThreeWalkingIntoItsSand_LosesAManInSomeOfItsFights_AndNoFightDragsOn()
        {
            var rules = new LandFieldRules();
            int walked = 0, fights = 0, lostAMan = 0, tookOne = 0, holds = 0, freed = 0, killed = 0, longFights = 0, struck = 0, rests = 0, n = 0;
            double longest = 0.0;
            for (int round = 0; round < SquadRounds; round++)
            foreach (Site site in Sites(rules, 8, 0.0))
            {
                n++;
                for (int k = 0; k < 8; k++)
                {
                    site.Bearing = k * Math.PI / 4 + n * 0.37;
                    var fight = new SquadFight(site, n * 1000 + k * 7 + 300000);
                    fight.Settle(3.0);
                    fight.Soldier(-30.0, 2.5);
                    fight.Soldier(-32.5, 0.5);
                    fight.Soldier(-32.5, 4.5);
                    fight.RunUntilOver(SquadFight.LongestRun);
                    walked++;
                    string where = site + " way " + k + ": " + fight.Story();
                    TestContext.Out.WriteLine(where);
                    Assert.IsFalse(fight.LeftTheSand, where + ": never out of its sand");
                    if (fight.FirstUp < 0.0) continue;
                    fights++;
                    if (fight.ShinsOff > 0) lostAMan++;
                    if (fight.Holds > 0) tookOne++;
                    holds += fight.Holds;
                    freed += fight.FreedByFire;
                    struck += fight.Bitten;
                    rests += fight.Rests;
                    if (fight.Killed) killed++;
                    longest = Math.Max(longest, fight.Length);
                    if (fight.Length > SquadFight.TooLong) longFights++;
                }
            }
            TestContext.Out.WriteLine($"{walked} squads walked in, {fights} fought it: {lostAMan} lost a man, {tookOne} had one taken ({holds} holds, {freed} freed by the squad's fire), "
                                      + $"{struck} bitten in all; {killed} killed it; it gave the camps up {rests} times; longest fight {longest:0.0} s, {longFights} over {SquadFight.TooLong} s");
            Assert.GreaterOrEqual(fights * 2, walked, "it comes up at most squads who walk across its sand");
            Assert.GreaterOrEqual(lostAMan * 4, fights, "a squad loses a man in at least a quarter of its fights");
            Assert.LessOrEqual(lostAMan * 3, fights * 2, "and in at most two thirds");
            Assert.AreEqual(0, longFights, "no fight goes on longer than " + SquadFight.TooLong + " s");
        }

        /// <summary>The model's soldier has the game's figures: each is read from the game's own code, so the model cannot drift from it.</summary>
        [Test]
        public void TheSquadModel_HasTheGamesFigures()
        {
            string combat = Read("AI", "MannequinCombat.cs"), beasts = Read("AI", "MannequinCombat.Beasts.cs");
            string config = Read("Dismemberment", "MannequinConfig.cs"), loco = Read("Dismemberment", "MannequinLocomotion.cs");
            string enemy = Read("Enemies", "EnemyRules.cs"), gun = Read("Weapons", "WeaponData.cs"), ambusher = Read("Creatures", "Ambusher.cs");
            StringAssert.Contains("_thinkTimer = Rand(0.12f, 0.22f);", combat);
            StringAssert.Contains("const float AimConeDegrees = 55f;", combat);
            StringAssert.Contains("Vector3.Slerp(_aimDirection, want, 1f - Mathf.Exp(-11f * dt))", combat);
            StringAssert.Contains("Vector3.Angle(_aimDirection, want) < 9f;", combat);
            StringAssert.Contains("Mathf.Lerp(0.75f, 0.25f,", combat, "the gun's low ready, in and out of the hunch");
            StringAssert.Contains("const float BeastMemory = 1.5f;", beasts);
            StringAssert.Contains("const float BackOffInside = 4.5f, BackOffSeconds = 1.1f, BackOffRest = 2.5f;", beasts);
            StringAssert.Contains("_loco.Destination = transform.position - flat.normalized * (4f * size);", beasts);
            StringAssert.Contains("_reactAt = now + ReactionTime;", beasts);
            StringAssert.Contains("public float reactionTime = 0.6f;", enemy);
            StringAssert.Contains("public float aimError = 3f;", enemy);
            StringAssert.Contains("public float engageRange = 45f;", enemy);
            StringAssert.Contains("public string weapon = \"Rifle\";", enemy, "the trooper's gun, whose figures are WeaponData's own");
            StringAssert.Contains("public float walkSpeed = 2.0f;", config);
            StringAssert.Contains("public float oneLegCrawlSpeed = 0.85f;", config);
            StringAssert.Contains("public float turnSpeed = 220f;", config);
            StringAssert.Contains("public Vector2 burstSeconds = new Vector2(0.45f, 0.9f);", config);
            StringAssert.Contains("public Vector2 burstPause = new Vector2(0.6f, 1.3f);", config);
            StringAssert.Contains("if (Vector3.Angle(transform.forward, heading) > 70f) speed *= 0.25f;", loco);
            StringAssert.Contains("case MovementState.Crawl: return 0.3f;", loco);
            StringAssert.Contains("public float shotsPerSecond = 10f;", gun);
            StringAssert.Contains("public float baseSpread = 0.35f;", gun);
            StringAssert.Contains("public float spreadPerShot = 0.22f;", gun);
            StringAssert.Contains("public float maxBloom = 2.6f;", gun);
            StringAssert.Contains("public float bloomRecovery = 7f;", gun);
            StringAssert.Contains("public int magazineSize = 30;", gun);
            StringAssert.Contains("public float reloadSeconds = 1.9f;", gun);
            StringAssert.Contains("public float torsoDamage = 34f;", gun);
            // The worm's hitboxes as the model lays them.
            StringAssert.Contains("box.center = new Vector3(0f, 0f, ((float)AmbusherLayout.HeadLength - (float)AmbusherLayout.Spacing) * 0.5f);", ambusher);
            StringAssert.Contains("box.size = new Vector3((float)AmbusherLayout.SegHalfWidth * 2f * w, (float)AmbusherLayout.SegHalfHeight * 2f * w, (float)AmbusherLayout.Spacing);", ambusher);
            StringAssert.Contains("box.center = new Vector3(-0.06f, 0f, (float)AmbusherLayout.JawLength * 0.5f);", ambusher);
            StringAssert.Contains("box.size = new Vector3(0.24f, 0.14f, (float)AmbusherLayout.JawLength);", ambusher);
            StringAssert.Contains("capsule.radius = 0.055f;", ambusher);
            StringAssert.Contains("const float JawsUp = 0.3f;", ambusher);
            StringAssert.Contains("Mathf.Max(0.15f, Time.maximumDeltaTime + 0.05f)", beasts, "a hold lapses this long after it was last said");
            Assert.AreEqual(34.0 * new CampFightRules().soldierShotShare, SoldierShot, 1e-9);
            // The three rules the model was built to judge, as the game has them: the sand breaking over its head is seen,
            // a soldier off their feet is left alone, and it rests from the camps after a hold and after its goes.
            StringAssert.Contains("return AmbusherLayout.SandBreaks(_pose.NodePosition[0].Y) ? transform.position + up * SandBreakAt : transform.position - up;", ambusher);
            StringAssert.Contains("const float SandBreakAt = 0.1f;", ambusher);
            StringAssert.Contains("public Gait Gait => _owner != null && _owner.State != MovementState.Intact && _owner.State != MovementState.OneLeg ? Gait.Down", beasts);
            StringAssert.Contains("if (orders.Mode == AmbusherMode.Withdraw && _lastMode != AmbusherMode.Hold && !ReferenceEquals(person, null)", ambusher);
            StringAssert.Contains("&& _rest.WentUnder(Time.time, CampFight.Rules)) Rested(false);", ambusher);
            StringAssert.Contains("_rest.HoldEnded(Time.time, CampFight.Rules);", ambusher);
            StringAssert.Contains("_hurterValid = InPlay && now >= RestUntil && (Ear != null ? Hears(c, _eye, now) : Within(c, _eye, _sight));", Read("Creatures", "CampFight.cs"));
        }

        /// <summary>
        /// The worm and the camps' soldiers as the game runs them (see the class's summary). The soldiers walk across its sand
        /// toward somewhere far beyond it (a restless squad walking in to look for the player) until it calls for their guns.
        /// </summary>
        sealed class SquadFight
        {
            /// <summary>Seconds a run lasts at most: a fight not over by then counts as longer than <see cref="TooLong"/>.</summary>
            public const double LongestRun = 120.0;
            /// <summary>No fight lasts longer than this (pass 15's design review).</summary>
            public const double TooLong = 45.0;
            /// <summary>A fight is over once nobody has fought it and it has been after nobody of the squad this long.</summary>
            const double Quiet = 10.0;

            // ------------------------------------------------------------ the game's figures (TheSquadModel_HasTheGamesFigures)
            const double ThinkLeast = 0.12, ThinkMost = 0.22;
            const double Reaction = 0.6, AimError = 3.0, EngageRange = 45.0;
            const double AimCone = 55.0, AimSettled = 9.0, AimRate = 11.0;
            const double BeastMemory = 1.5, BackOffInside = 4.5, BackOffSeconds = 1.1, BackOffRest = 2.5, BackOffTo = 4.0;
            const double TurnSpeed = 220.0, CrawlTurn = 0.3, Walk = 2.0, Crawl = 0.85, Sideways = 70.0, SidewaysPace = 0.25;
            const double BurstLeast = 0.45, BurstMost = 0.9, PauseLeast = 0.6, PauseMost = 1.3;
            const double ShotGap = 0.1, BaseSpread = 0.35, SpreadPerShot = 0.22, MaxBloom = 2.6, BloomRecovery = 7.0, Reload = 1.9;
            const int Magazine = 30;
            const double HeldLapse = 0.15, JawsUp = 0.3, SandBreakAt = 0.1;
            /// <summary>A shin's hitbox round the line of the leg (metres): a blow reaches it this much further than the leg's middle.</summary>
            const double ShinThick = 0.06;
            /// <summary>Heights of a trooper's eyes and gun (in the hunch), and of one down on the ground.</summary>
            const double EyeUp = 1.5, GunUp = 1.3, DownEye = 0.4, DownGun = 0.3;

            public readonly AmbusherRules Rules = new AmbusherRules();
            public readonly AmbusherBody Body;
            public readonly AmbusherBrain Brain;
            readonly AmbusherAnimator _animator = new AmbusherAnimator();
            readonly AmbusherPose _pose = new AmbusherPose();
            readonly CampFightRules _camp = new CampFightRules();
            readonly CampEar _ear;
            readonly Quarry _quarry = new Quarry();
            readonly Site _site;
            readonly SeededRandom _rng;
            readonly List<Man> _men = new List<Man>();
            readonly Dictionary<long, bool> _reachable = new Dictionary<long, bool>();
            double X, Z, Heading, Time;
            bool _refused, _clearAbove = true, _settling;

            // Its camp side (CampSide with an ear by feel).
            double _nextLook, _nearestDistance = double.MaxValue, _personHeardAt = -1000.0, _lastStruckAt = -1000.0;
            Man _person, _hurter, _nearest, _held, _lastStruck;
            bool _hurterValid, _currentValid, _seesPerson;
            AmbusherMode _lastMode = AmbusherMode.Under;

            // The player: far off and still, never felt.
            const double PlayerAside = 70.0;

            // What happened.
            public double FirstUp = -1.0, FirstUnderAgain = -1.0, FightFrom = -1.0, FightTo = -1.0;
            public bool TakenOnFirstAmbush, Killed, LeftTheSand;
            /// <summary>Times it gave the camps up after its goes at them took nobody (<see cref="CampRest.WentUnder"/>).</summary>
            public int GaveUp;
            public int Holds, ShinsOff, FreedByFire, Bitten, Rises, Coils, CalledOff, Misses, Ducks, Shots, Hits, Stopped, Turns;
            double _lastFighting = -1.0;
            /// <summary>Its rest from the camps, as <c>Ambusher</c> keeps one (<see cref="CampRest"/>).</summary>
            readonly CampRest _rest = new CampRest();
            /// <summary>Times it gave the camps up for a while, after a hold or after its goes.</summary>
            public int Rests => _rest.Rests;

            public SquadFight(Site site, int seed)
            {
                _site = site;
                _rng = new SeededRandom(seed);
                Body = new AmbusherBody(Rules.hp);
                Brain = new AmbusherBrain(Rules);
                Brain.StartUnder();
                _animator.StartUnder(_pose);
                var stances = new Spacewalk.StanceRules();
                _ear = new CampEar
                {
                    Feet = true, Hearing = Rules.huntRange, SoldierNoise = stances.walkHeard, ShotNoise = stances.shotHeard, LoudFor = stances.shotLoudFor,
                    Memory = AmbusherBrain.LoseAfter, Close = Rules.closeRange,
                };
            }

            /// <summary>Seconds from its first coming up at one of them to the end of the fight.</summary>
            public double Length => FightFrom < 0.0 ? 0.0 : (FightTo >= 0.0 ? FightTo : Time) - FightFrom;

            /// <summary>A soldier walking in from this far back along the way, this far to its side of the hole, toward far beyond it.</summary>
            public void Soldier(double from, double aside)
            {
                _site.Along(from, aside, out double x, out double z);
                _site.Along(from + 200.0, aside, out double gx, out double gz);
                double c = Math.Cos(_site.Bearing), s = Math.Sin(_site.Bearing);
                _men.Add(new Man
                {
                    Id = _men.Count + 1, X = x, Z = z, Fx = c, Fz = s, GoalX = gx, GoalZ = gz,
                    ThinkAt = Time + _rng.NextDouble() * 0.3, Aim = new Vec3d(c, -0.75, s).Normalized,
                });
            }

            /// <summary>Nobody about yet: it settles under its burrow as a world wakes it.</summary>
            public void Settle(double seconds)
            {
                _settling = true;
                for (double t = 0; t < seconds; t += Dt) Step(Dt);
                _settling = false;
            }

            public void RunUntilOver(double seconds)
            {
                for (double t = 0; t < seconds; t += Dt)
                {
                    Step(Dt);
                    if (FightTo >= 0.0) return;
                    // Never come up at them, and they are long gone by.
                    if (FirstUp < 0.0 && t > 60.0) return;
                }
            }

            void Step(double dt)
            {
                for (int i = 0; i < _men.Count; i++) Soldier(_men[i], dt);
                Worm(dt);
                // The fight: from its first coming up at one of them, until it is dead, or neither side has had anything to do
                // with the other for a while (they walked on, or it gave them up).
                bool fighting = Body.Alive && (_person != null || _held != null);
                for (int i = 0; i < _men.Count; i++) fighting |= _men[i].Engaged;
                if (fighting) _lastFighting = Time;
                if (FightFrom >= 0.0 && FightTo < 0.0 && (!Body.Alive || Time - _lastFighting > Quiet)) FightTo = Body.Alive ? _lastFighting : Time;
                Time += dt;
            }

            // ------------------------------------------------------------ a soldier

            sealed class Man
            {
                public int Id;
                public double X, Z, Fx, Fz, GoalX, GoalZ, Speed;
                public double ShinL = ShinHp, ShinR = ShinHp;
                public bool LegOff, Held;
                public double DownUntil = -1.0, ThinkAt;
                // The creature it fights (MannequinCombat.Beasts.cs).
                public bool Engaged, Sees, HasDest, HasFace;
                public double SeenAt = -1000.0, ReactAt, BackOffUntil = -1000.0, NextBackOff = -1000.0, DestX, DestZ;
                public Vec3d SeenWhere, FacePoint, Aim;
                public bool Aimed;
                // Its rifle (FirearmState).
                public bool TriggerHeld, Continuing, FiredSinceTick;
                public double TriggerUntil, NextTriggerAt = -1.0, ReloadLeft, Cooldown, ActualCooldown, Bloom, BurstBloom, LastShotAt = -1000.0;
                public int Ammo = Magazine;

                public bool Down(double now) => now < DownUntil;
                /// <summary>
                /// How it moves, to the worm (<c>MannequinCombat.Gait</c>): off its feet for good with a leg gone, moving or not;
                /// else still while knocked down, held or standing, else walking.
                /// </summary>
                public Gait GaitAt(double now) => LegOff ? Gait.Down : Down(now) || Speed <= 0.4 ? Gait.Still : Gait.Walking;
            }

            void Soldier(Man m, double dt)
            {
                GunTick(m, dt);
                if (Time >= m.ThinkAt)
                {
                    m.ThinkAt = Time + Rand(ThinkLeast, ThinkMost);
                    Think(m);
                }
                Shoot(m);
                Steer(m, dt);
                PoseGun(m, dt);
            }

            double Rand(double least, double most) => least + (most - least) * _rng.NextDouble();

            void Think(Man m)
            {
                if (m.Down(Time))
                {
                    // Knocked off its feet or held: nothing until it is up (MannequinCombat.Think).
                    m.HasDest = m.HasFace = false;
                    return;
                }
                if (!ThinkBeast(m))
                {
                    // Its squad's business: on to where it was going.
                    m.HasFace = false;
                    m.HasDest = true;
                    m.DestX = m.GoalX;
                    m.DestZ = m.GoalZ;
                }
            }

            bool ThinkBeast(Man m)
            {
                if (!PickBeast(m, out bool sees))
                {
                    if (m.Engaged)
                    {
                        m.Engaged = m.Sees = false;
                        m.BackOffUntil = -1000.0;
                        m.HasFace = m.HasDest = false;
                    }
                    return false;
                }
                if (!m.Engaged)
                {
                    m.Engaged = true;
                    m.ReactAt = Time + Reaction;
                    m.BackOffUntil = -1000.0;
                }
                m.Sees = sees;
                if (sees)
                {
                    m.SeenAt = Time;
                    m.SeenWhere = AimPoint();
                }
                bool onFeet = !m.LegOff;
                double fx = m.SeenWhere.X - m.X, fz = m.SeenWhere.Z - m.Z, flat = Math.Sqrt(fx * fx + fz * fz);
                if (onFeet && Time >= m.NextBackOff && flat < BackOffInside && flat * flat > 0.01)
                {
                    m.BackOffUntil = Time + BackOffSeconds;
                    m.NextBackOff = Time + BackOffSeconds + BackOffRest;
                    m.HasDest = true;
                    m.DestX = m.X - fx / flat * BackOffTo;
                    m.DestZ = m.Z - fz / flat * BackOffTo;
                }
                if (onFeet && Time < m.BackOffUntil)
                {
                    m.HasFace = false;
                    return true;
                }
                m.HasDest = false;
                m.HasFace = true;
                m.FacePoint = m.SeenWhere;
                return true;
            }

            bool PickBeast(Man m, out bool sees)
            {
                sees = false;
                if (!Body.Alive) return false;
                bool afterUs = _person != null;
                double since = _lastStruck != null ? Time - _lastStruckAt : -1.0;
                if (!afterUs && !(since >= 0.0 && since <= _camp.struckSeconds)) return false;
                Vec3d at = AimPoint();
                if ((Eye(m) - at).Magnitude > EngageRange) return false;
                bool seen = at.Y > 0.0;
                bool held = !seen && m.Engaged && Time - m.SeenAt <= BeastMemory;
                if (!SquadFoes.TurnsOn(afterUs, since, seen || held, (Eye(m) - at).Magnitude, EngageRange, _camp)) return false;
                sees = seen;
                return true;
            }

            void Steer(Man m, double dt)
            {
                m.Speed = 0.0;
                if (m.Down(Time)) return;
                double turn = TurnSpeed * (m.LegOff ? CrawlTurn : 1.0) * dt;
                if (m.HasFace)
                {
                    TurnToward(m, m.FacePoint.X - m.X, m.FacePoint.Z - m.Z, turn);
                    return;
                }
                if (!m.HasDest) return;
                double tx = m.DestX - m.X, tz = m.DestZ - m.Z, d = Math.Sqrt(tx * tx + tz * tz);
                if (d < 0.45) return;
                TurnToward(m, tx, tz, turn);
                double pace = m.LegOff ? Crawl : Walk;
                if (Degrees(m.Fx, m.Fz, tx / d, tz / d) > Sideways) pace *= SidewaysPace;
                m.Speed = pace;
                m.X += m.Fx * pace * dt;
                m.Z += m.Fz * pace * dt;
            }

            static void TurnToward(Man m, double x, double z, double mostDegrees)
            {
                double d = Math.Sqrt(x * x + z * z);
                if (d < 0.01) return;
                x /= d;
                z /= d;
                double angle = Math.Atan2(m.Fx * z - m.Fz * x, m.Fx * x + m.Fz * z), most = mostDegrees * Math.PI / 180.0;
                angle = Math.Max(-most, Math.Min(most, angle));
                double c = Math.Cos(angle), s = Math.Sin(angle), fx = m.Fx * c - m.Fz * s, fz = m.Fx * s + m.Fz * c;
                m.Fx = fx;
                m.Fz = fz;
            }

            static double Degrees(double ax, double az, double bx, double bz)
                => Math.Acos(Math.Max(-1.0, Math.Min(1.0, (ax * bx + az * bz) / Math.Max(1e-12, Math.Sqrt((ax * ax + az * az) * (bx * bx + bz * bz)))))) * 180.0 / Math.PI;

            Vec3d Eye(Man m) => new Vec3d(m.X, m.Down(Time) || m.LegOff ? DownEye : EyeUp, m.Z);
            Vec3d Gun(Man m) => new Vec3d(m.X, m.Down(Time) || m.LegOff ? DownGun : GunUp, m.Z);

            /// <summary>Where its gun points (<c>MannequinCombat.PoseWeapon</c>, LateUpdate): at the worm once it faces it within the cone, else low.</summary>
            void PoseGun(Man m, double dt)
            {
                double low = m.LegOff ? -0.05 : m.Engaged ? 0.25 : 0.75;
                Vec3d want = new Vec3d(m.Fx, -low, m.Fz).Normalized;
                bool aiming = false;
                if (m.HasFace)
                {
                    Vec3d to = Target(m) - Gun(m);
                    if (to.X * to.X + to.Z * to.Z > 0.01 && Degrees(to.X, to.Z, m.Fx, m.Fz) <= AimCone)
                    {
                        want = to.Normalized;
                        aiming = true;
                    }
                }
                m.Aim = Slerp(m.Aim, want, 1.0 - Math.Exp(-AimRate * dt));
                m.Aimed = aiming && Angle(m.Aim, want) < AimSettled;
            }

            static double Angle(Vec3d a, Vec3d b) => Math.Acos(Math.Max(-1.0, Math.Min(1.0, Vec3d.Dot(a.Normalized, b.Normalized)))) * 180.0 / Math.PI;

            static Vec3d Slerp(Vec3d a, Vec3d b, double t)
            {
                double dot = Math.Max(-1.0, Math.Min(1.0, Vec3d.Dot(a, b))), theta = Math.Acos(dot);
                if (theta < 1e-6) return b;
                double s = Math.Sin(theta);
                if (s < 1e-6) return (a * (1.0 - t) + b * t).Normalized;
                return (a * (Math.Sin((1.0 - t) * theta) / s) + b * (Math.Sin(t * theta) / s)).Normalized;
            }

            /// <summary>Where a soldier's rounds go: at the worm while it sees it, else where it last saw it.</summary>
            Vec3d Target(Man m) => m.Sees && Body.Alive ? AimPoint() : m.SeenWhere;

            /// <summary><c>MannequinCombat.UpdateShooting</c> at a creature: bursts once it sees it, faces it, has its gun on it and has had its beat.</summary>
            void Shoot(Man m)
            {
                bool wants = m.Engaged && Body.Alive && !m.Down(Time) && m.Sees && m.Aimed && m.HasFace && Time >= m.ReactAt;
                bool pressed = false;
                if (!wants) m.TriggerHeld = false;
                else if (m.TriggerHeld)
                {
                    if (Time >= m.TriggerUntil)
                    {
                        m.TriggerHeld = false;
                        m.NextTriggerAt = Time + Rand(PauseLeast, PauseMost);
                    }
                }
                else if (Time >= m.NextTriggerAt)
                {
                    m.TriggerHeld = pressed = true;
                    m.TriggerUntil = Time + Rand(BurstLeast, BurstMost);
                }
                if (!Fire(m, m.TriggerHeld, pressed, out double spread)) return;
                Vec3d from = Gun(m), to = Target(m) - from;
                if (to.SqrMagnitude < 1e-4) return;
                Vec3d way = Scatter(to.Normalized, spread + AimError);
                m.LastShotAt = Time;
                Shots++;
                Round(m, from, way);
            }

            /// <summary><c>Ballistics.SpreadDirection</c>: evenly over a cone this many degrees wide either side.</summary>
            Vec3d Scatter(Vec3d forward, double coneDegrees)
            {
                double radius = coneDegrees * Math.Sqrt(_rng.NextDouble()) * Math.PI / 180.0, around = _rng.NextDouble() * Math.PI * 2.0;
                Vec3d p = forward.AnyPerpendicular().Normalized, q = Vec3d.Cross(forward, p);
                return (forward * Math.Cos(radius) + (p * Math.Cos(around) + q * Math.Sin(around)) * Math.Sin(radius)).Normalized;
            }

            // FirearmState: one shot a frame at most, a burst's bloom kept between its shots and settling between bursts.
            static bool Fire(Man m, bool held, bool pressed, out double spread)
            {
                spread = 0.0;
                if (m.ReloadLeft > 0.0 || !(held || pressed))
                {
                    EndBurst(m);
                    return false;
                }
                if (!held || pressed || m.Ammo <= 0) EndBurst(m);
                if (m.FiredSinceTick || m.Cooldown > 0.0 || m.Ammo <= 0) return false;
                if (m.Continuing) m.Bloom = m.BurstBloom;
                spread = BaseSpread + m.Bloom;
                m.Ammo--;
                m.Cooldown = (m.Continuing ? m.Cooldown : 0.0) + ShotGap;
                m.ActualCooldown = ShotGap;
                m.FiredSinceTick = true;
                m.Bloom = m.BurstBloom = Math.Min(MaxBloom, m.Bloom + SpreadPerShot);
                m.Continuing = held && m.Ammo > 0;
                return true;
            }

            static void EndBurst(Man m)
            {
                m.Continuing = false;
                m.Cooldown = Math.Max(m.ActualCooldown, m.Cooldown);
            }

            static void GunTick(Man m, double dt)
            {
                m.FiredSinceTick = false;
                double quiet = Math.Max(0.0, dt - m.ActualCooldown);
                m.ActualCooldown = Math.Max(0.0, m.ActualCooldown - dt);
                m.Cooldown -= dt;
                if (m.Continuing)
                {
                    if (m.Cooldown <= -ShotGap) EndBurst(m);
                }
                else m.Cooldown = Math.Max(0.0, m.Cooldown);
                if (quiet > 0.0 && m.Bloom > 0.0) m.Bloom = Math.Max(0.0, m.Bloom - BloomRecovery * quiet);
                if (m.ReloadLeft > 0.0)
                {
                    m.ReloadLeft -= dt;
                    if (m.ReloadLeft <= 0.0)
                    {
                        m.ReloadLeft = 0.0;
                        m.Ammo = Magazine;
                    }
                }
                else if (m.Ammo == 0)
                {
                    EndBurst(m);
                    m.ReloadLeft = Reload;
                }
            }

            /// <summary>Knocked off its feet for this long (<c>MannequinCombat.KnockDown</c>): its trigger let go, nothing until it is up.</summary>
            void KnockDown(Man m, double seconds)
            {
                m.DownUntil = Math.Max(m.DownUntil, Time + seconds);
                m.TriggerHeld = false;
                m.HasDest = m.HasFace = false;
                m.ThinkAt = Math.Max(m.ThinkAt, Time + seconds + 0.02);
            }

            // ------------------------------------------------------------ its rounds against the worm

            /// <summary>
            /// A soldier's round: the first piece of the worm it meets before the ground (<c>Ballistics.FireFromEnemy</c>
            /// against its hitboxes as <c>Ambusher</c> lays them), and that piece's hit (<c>Ambusher.TakeHit</c>).
            /// </summary>
            void Round(Man m, Vec3d from, Vec3d way)
            {
                if (!Body.Alive || Brain.Buried) return;
                Vec3d o = ToCreature(from), d = ToCreatureWay(way);
                double best = d.Y < -1e-9 ? -o.Y / d.Y : double.PositiveInfinity;
                AmbusherPiece piece = AmbusherPiece.Head;
                int index = -1;
                for (int i = 0; i < AmbusherLayout.Nodes; i++)
                {
                    QuatD q = _pose.NodeRotation[i];
                    Vec3d centre, half;
                    if (i == 0)
                    {
                        centre = _pose.NodePosition[0] + q.Rotate(new Vec3d(0, 0, (AmbusherLayout.HeadLength - AmbusherLayout.Spacing) * 0.5));
                        half = new Vec3d(AmbusherLayout.HeadHalfWidth, AmbusherLayout.HeadHalfHeight, AmbusherLayout.HeadLength * 0.5);
                    }
                    else
                    {
                        double w = AmbusherLayout.Scale(i - 1);
                        centre = _pose.NodePosition[i];
                        half = new Vec3d(AmbusherLayout.SegHalfWidth * w, AmbusherLayout.SegHalfHeight * w, AmbusherLayout.Spacing * 0.5);
                    }
                    if (Box(o, d, centre, q, half, out double t) && t < best)
                    {
                        best = t;
                        piece = i == 0 ? AmbusherPiece.Head : AmbusherPiece.Seg;
                        index = i == 0 ? 0 : i - 1;
                    }
                }
                for (int j = 0; j < AmbusherLayout.Jaws; j++)
                {
                    if (!Body.JawOn(j)) continue;
                    QuatD q = _pose.JawRotation[j];
                    Vec3d centre = _pose.JawPosition[j] + q.Rotate(new Vec3d(-0.06, 0, AmbusherLayout.JawLength * 0.5));
                    if (Box(o, d, centre, q, new Vec3d(0.12, 0.07, AmbusherLayout.JawLength * 0.5), out double t) && t < best)
                    {
                        best = t;
                        piece = AmbusherPiece.Jaw;
                        index = j;
                    }
                }
                for (int f = 0; f < AmbusherLayout.Feelers; f++)
                {
                    if (!Body.FeelerOn(f)) continue;
                    QuatD q = _pose.FeelerRotation[f];
                    const double r = 0.055;
                    // The capsule as a row of balls a little closer together than they are wide.
                    for (int b = 0; b <= 12; b++)
                    {
                        Vec3d at = _pose.FeelerPosition[f] + q.Rotate(new Vec3d(0, 0.05, r + (AmbusherLayout.FeelerLength - 2 * r) * b / 12.0));
                        if (Ball(o, d, at, r, out double t) && t < best)
                        {
                            best = t;
                            piece = AmbusherPiece.Feeler;
                            index = f;
                        }
                    }
                }
                if (index < 0) return;
                TakeHit(m, piece, index, d);
            }

            static bool Box(Vec3d o, Vec3d d, Vec3d centre, QuatD rotation, Vec3d half, out double t)
            {
                t = 0.0;
                QuatD inverse = rotation.Normalized.Inverse;
                Vec3d lo = inverse.Rotate(o - centre), ld = inverse.Rotate(d);
                double near = 0.0, far = double.PositiveInfinity;
                if (!Slab(lo.X, ld.X, half.X, ref near, ref far) || !Slab(lo.Y, ld.Y, half.Y, ref near, ref far) || !Slab(lo.Z, ld.Z, half.Z, ref near, ref far)) return false;
                t = near;
                return true;
            }

            static bool Slab(double p, double v, double h, ref double near, ref double far)
            {
                if (Math.Abs(v) < 1e-12) return Math.Abs(p) <= h;
                double a = (-h - p) / v, b = (h - p) / v;
                if (a > b) (a, b) = (b, a);
                near = Math.Max(near, a);
                far = Math.Min(far, b);
                return near <= far;
            }

            static bool Ball(Vec3d o, Vec3d d, Vec3d centre, double r, out double t)
            {
                t = 0.0;
                Vec3d w = o - centre;
                double b = Vec3d.Dot(w, d), c = w.SqrMagnitude - r * r, disc = b * b - c;
                if (disc < 0.0) return false;
                double s = Math.Sqrt(disc);
                t = -b - s;
                if (t < 0.0) t = -b + s;
                return t >= 0.0;
            }

            /// <summary><c>Ambusher.TakeHit</c> for a soldier's round.</summary>
            void TakeHit(Man m, AmbusherPiece piece, int index, Vec3d way)
            {
                // Until its head is out of the ground nothing reaches it (the round stops at it).
                if (Brain.Mode == AmbusherMode.Rise && _pose.NodePosition[0].Y < 0.0)
                {
                    Stopped++;
                    return;
                }
                Hits++;
                // A soldier's bullet turns it on that soldier, judged at once (CampSide.HurtBy).
                _hurterValid = !_rest.Resting(Time) && Feels(m);
                _hurter = m;
                _quarry.HurtByPerson(Time);
                double damage = SoldierShot;
                AmbusherHit result;
                switch (piece)
                {
                    case AmbusherPiece.Jaw:
                        result = Body.HitJaw(index, damage);
                        if (result.JawLost >= 0 && Brain.Flinch(Body)) _animator.Flinch(new Vec3d(0, 0, -3.0));
                        break;
                    case AmbusherPiece.Feeler:
                        result = Body.HitFeeler(index, damage);
                        break;
                    case AmbusherPiece.Seg:
                        result = Body.HitSeg(index, damage);
                        break;
                    default:
                        result = Body.HitHead(damage);
                        break;
                }
                bool killed = result.Killed, severed = result.Lost || result.CutAt >= 0;
                AmbusherMode was = Brain.Mode;
                if (!killed) Brain.Hurt(damage, Body);
                if ((was == AmbusherMode.Lurk || was == AmbusherMode.Rise) && Brain.Mode == AmbusherMode.Withdraw) Ducks++;
                _animator.Flinch(new Vec3d(way.X, 0, way.Z) * (severed ? 1.5 : 0.5));
                if (killed) Killed = true;
            }

            // ------------------------------------------------------------ the worm (Ambusher.Update)

            /// <summary>Out of the ground where a round can reach it (<c>Ambusher.AimPoint</c>, <c>TakeHit</c>).</summary>
            bool Shows => Body.Alive && !Brain.Buried && !(Brain.Mode == AmbusherMode.Rise && _pose.NodePosition[0].Y < 0.0);

            /// <summary>
            /// <c>Ambusher.AimPoint</c>: the middle of what shows of it; rising with the sand breaking over its head
            /// (<see cref="AmbusherLayout.SandBreaks"/>), just over the ground where it comes up; else a metre under its hole.
            /// </summary>
            Vec3d AimPoint()
            {
                if (Body.Alive && Brain.Mode == AmbusherMode.Rise && _pose.NodePosition[0].Y < 0.0 && AmbusherLayout.SandBreaks(_pose.NodePosition[0].Y))
                    return new Vec3d(X, SandBreakAt, Z);
                if (!Shows) return new Vec3d(X, -1.0, Z);
                int shown = 1;
                while (shown < AmbusherLayout.Nodes && _pose.NodePosition[shown].Y > 0.0) shown++;
                return FromCreature(_pose.NodePosition[shown / 2]);
            }

            Vec3d ToCreature(Vec3d p)
            {
                double dx = p.X - X, dz = p.Z - Z, s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(dx * c - dz * s, p.Y, dx * s + dz * c);
            }

            Vec3d ToCreatureWay(Vec3d v)
            {
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c);
            }

            Vec3d FromCreature(Vec3d p)
            {
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(X + p.X * c + p.Z * s, p.Y, Z - p.X * s + p.Z * c);
            }

            double Across(Man m) => Math.Sqrt((m.X - X) * (m.X - X) + (m.Z - Z) * (m.Z - Z));

            /// <summary><c>Ambusher.CanComeTo</c>: they stand where it could come up and strike them (the player's own test, standing).</summary>
            bool CanComeTo(Man m)
            {
                long key = ((long)Math.Round(m.X * 4.0) << 32) ^ (uint)(int)Math.Round(m.Z * 4.0);
                if (_reachable.TryGetValue(key, out bool can)) return can;
                can = !_site.Ground.CannotCome(_site.Direction(m.X, m.Z) * _site.LocalRadius, Math.Sqrt(m.X * m.X + m.Z * m.Z), Rules.roamRadius, AmbusherBrain.RearRange(Rules));
                _reachable[key] = can;
                return can;
            }

            /// <summary>Its camp side feels them now: in reach of their steps or shot, where it could come to them (<c>CampSide.Hears</c> by feel).</summary>
            bool Feels(Man m) => _ear.InEarshot(Across(m), Time - m.LastShotAt, m.GaitAt(Time)) && CanComeTo(m);

            void Worm(double dt)
            {
                if (!Body.Alive) return;
                _ear.Hearing = Rules.huntRange * Body.FeelShare;
                _site.Along(0.0, PlayerAside, out double px, out double pz);
                var senses = new AmbusherSenses { Home = ToCreature(Vec3d.Zero), ClearAbove = _clearAbove, Blocked = _refused, ClearLine = true };
                if (!_settling)
                {
                    senses.Hostile = true;
                    senses.Player = ToCreature(new Vec3d(px, 0, pz));
                }
                if (Brain.Buried) _clearAbove = _site.Sandy(X, Z);
                Man person = _settling ? null : CampThink(Brain.Answering || _held != null);
                if (person != null)
                {
                    senses.Player = ToCreature(new Vec3d(person.X, 0, person.Z));
                    senses.PlayerVelocity = ToCreatureWay(new Vec3d(person.Fx * person.Speed, 0, person.Fz * person.Speed));
                    senses.Noise = _seesPerson ? _ear.Loudness(Time - person.LastShotAt, person.GaitAt(Time)) : 0.0;
                }

                AmbusherOrders orders = Brain.Think(Body, senses, dt);
                if (orders.Mode != _lastMode)
                {
                    if (person != null || _lastMode == AmbusherMode.Coil)
                    {
                        if (orders.Mode == AmbusherMode.Rise) Rises++;
                        if (orders.Mode == AmbusherMode.Coil) Coils++;
                        if (_lastMode == AmbusherMode.Coil && orders.Mode == AmbusherMode.Lurk) CalledOff++;
                        if (orders.Mode == AmbusherMode.Spent && _lastMode == AmbusherMode.Strike) Misses++;
                    }
                    bool up = orders.Mode == AmbusherMode.Rise || orders.Mode == AmbusherMode.Lurk || orders.Mode == AmbusherMode.Coil;
                    if (up && person != null && FirstUp < 0.0)
                    {
                        FirstUp = Time;
                        FightFrom = Time;
                    }
                    if (FirstUp >= 0.0 && FirstUnderAgain < 0.0 && orders.Mode == AmbusherMode.Under) FirstUnderAgain = Time;
                    // Going back under at a soldier with nobody taken: one more go at the camps for nothing (CampRest).
                    if (orders.Mode == AmbusherMode.Withdraw && _lastMode != AmbusherMode.Hold && person != null && _rest.WentUnder(Time, _camp)) GaveUp++;
                    _lastMode = orders.Mode;
                }
                if (_held != null && orders.Mode != AmbusherMode.Hold) EndHold(Brain.LetGoBy == AmbusherLetGo.Hurt);

                Heading += orders.TurnRate * dt;
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                double mx = (orders.Velocity.X * c + orders.Velocity.Z * s) * dt, mz = (-orders.Velocity.X * s + orders.Velocity.Z * c) * dt;
                _refused = false;
                if (mx != 0.0 || mz != 0.0)
                {
                    if (_site.Sandy(X + mx, Z + mz))
                    {
                        X += mx;
                        Z += mz;
                    }
                    else _refused = true;
                }
                if (!_site.Sandy(X, Z)) LeftTheSand = true;

                bool felt = senses.Hostile && senses.Player.Magnitude < AmbusherBrain.FeelRange(Rules, Body, senses.Noise);
                _animator.Update(Body, new AmbusherAnimInput { Mode = orders.Mode, T = orders.T, Out = orders.Out, Feels = felt, Player = senses.Player, Slack = orders.Slack }, dt, _pose);
                if (orders.Landed) Land(orders, person);
                if (orders.Holding) Hold(orders, person, dt);
            }

            /// <summary><c>CampSide.Think</c> with an ear by feel: whom it is after, the player (null) or one of the squad.</summary>
            Man CampThink(bool striking)
            {
                if (_rest.Resting(Time))
                {
                    // Resting from the camps (CampSide.Think): nobody of them is in its reach, and it spends no looks on them.
                    _hurterValid = _currentValid = _seesPerson = false;
                    _nearest = null;
                    _nearestDistance = double.MaxValue;
                }
                else if (Time >= _nextLook)
                {
                    _nextLook = Time + CampLook;
                    Look();
                }
                else if (_nearest != null && _nearest != _person && !_ear.InEarshot(Across(_nearest), Time - _nearest.LastShotAt, _nearest.GaitAt(Time)))
                {
                    _nearest = _currentValid ? _person : null;
                    _nearestDistance = _nearest != null ? Across(_nearest) : double.MaxValue;
                    if (_nearestDistance > _ear.Reach) _nearest = null;
                }
                _site.Along(0.0, PlayerAside, out double px, out double pz);
                var view = new QuarryView
                {
                    Now = Time, Striking = striking, HurterId = _hurter != null ? _hurter.Id : 0, HurterValid = _hurterValid,
                    NearestId = _nearest != null ? _nearest.Id : 0, NearestDistance = _nearestDistance, SeesPlayer = false,
                    PlayerDistance = Math.Sqrt((px - X) * (px - X) + (pz - Z) * (pz - Z)), CurrentValid = _currentValid, Notices = true,
                    NoticeRange = _ear.Reach, PlayerFelt = false,
                };
                bool wasPerson = _quarry.Kind == QuarryKind.Person;
                bool changed = _quarry.Step(view, _camp);
                if (changed && wasPerson && _quarry.Kind == QuarryKind.Player) Brain.Calm();
                if (_quarry.Kind == QuarryKind.Player) _person = null;
                else if (changed)
                {
                    int id = _quarry.PersonId;
                    if (_hurter != null && _hurter.Id == id) _person = _hurter;
                    else if (_nearest != null && _nearest.Id == id) _person = _nearest;
                    _currentValid = true;
                    _seesPerson = true;
                    _personHeardAt = Time;
                    Turns++;
                }
                return _person;
            }

            void Look()
            {
                _nearest = null;
                _nearestDistance = double.MaxValue;
                _hurterValid = _hurter != null && Feels(_hurter);
                bool heard = ReferenceEquals(_person, _hurter) ? _hurterValid : _person != null && Feels(_person);
                if (heard) _personHeardAt = Time;
                _currentValid = _person != null && _ear.StillAfter(heard, Time - _personHeardAt);
                _seesPerson = heard;
                for (int k = 0; k < _men.Count; k++)
                {
                    Man c = _men[k];
                    bool current = c == _person;
                    double since = Time - c.LastShotAt;
                    Gait gait = c.GaitAt(Time);
                    if (current ? !_currentValid : !_ear.Noticeable(since, gait)) continue;
                    double d = Across(c);
                    if (d > _ear.Reach || d >= _nearestDistance) continue;
                    if (!current && !(c == _hurter ? _hurterValid : _ear.InEarshot(d, since, gait) && CanComeTo(c))) continue;
                    _nearest = c;
                    _nearestDistance = d;
                }
            }

            /// <summary><c>Ambusher.Land</c>: its jaws close on the soldier it struck at if its brain judged them in them, and on anyone else standing in them.</summary>
            void Land(in AmbusherOrders orders, Man person)
            {
                Vec3d jaws = FromCreature(new Vec3d(0, JawsUp, orders.Out + AmbusherBrain.GripGap));
                bool took = person != null && orders.Bite > 0.0;
                if (took)
                {
                    int shin = Bite(person, jaws);
                    if (orders.Mode == AmbusherMode.Hold && !person.LegOff)
                    {
                        _held = person;
                        _heldShin = shin;
                        person.Held = true;
                        Holds++;
                        if (FirstUnderAgain < 0.0) TakenOnFirstAmbush = true;
                    }
                    else if (orders.Mode == AmbusherMode.Hold) Brain.LetGo();
                }
                for (int i = 0; i < _men.Count; i++)
                {
                    Man c = _men[i];
                    if (took && c == person) continue;
                    double dx = c.X - jaws.X, dz = c.Z - jaws.Z;
                    if (Math.Sqrt(dx * dx + dz * dz) <= Rules.biteRadius + ShinThick) Bite(c, jaws);
                }
            }

            int _heldShin;

            /// <summary>The jaws' blow (<see cref="CampFightRules.jaws"/>): on the shin nearer them, a share on the other leg, and off their feet.</summary>
            int Bite(Man m, Vec3d jaws)
            {
                Bitten++;
                // The shin on the side the jaws close from.
                double rx = m.Fz, rz = -m.Fx;
                int shin = (jaws.X - m.X) * rx + (jaws.Z - m.Z) * rz >= 0.0 ? 1 : 0;
                Hurt(m, shin, _camp.jaws.damage);
                Hurt(m, 1 - shin, _camp.jaws.damage * _camp.jaws.splash);
                KnockDown(m, _camp.jaws.downSeconds);
                _lastStruck = m;
                _lastStruckAt = Time;
                return shin;
            }

            void Hurt(Man m, int shin, double damage)
            {
                if (m.LegOff) return;
                if (shin == 1) m.ShinR -= damage;
                else m.ShinL -= damage;
                if (m.ShinL <= 0.0 || m.ShinR <= 0.0)
                {
                    m.LegOff = true;
                    ShinsOff++;
                }
            }

            /// <summary><c>Ambusher.Hold</c> on a soldier: kept down, dragged toward its hole, chewed each beat; the shin off, it lets go.</summary>
            void Hold(in AmbusherOrders orders, Man person, double dt)
            {
                if (_held == null)
                {
                    if (person != null) Brain.LetGo();
                    return;
                }
                if (_held != person)
                {
                    Brain.LetGo();
                    EndHold(false);
                    return;
                }
                KnockDown(_held, HeldLapse);
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                _held.X += (orders.Pull.X * c + orders.Pull.Z * s) * dt;
                _held.Z += (-orders.Pull.X * s + orders.Pull.Z * c) * dt;
                if (orders.Bite <= 0.0) return;
                Hurt(_held, _heldShin, _camp.chew.damage);
                _lastStruck = _held;
                _lastStruckAt = Time;
                if (!_held.LegOff) return;
                Brain.LetGo();
                EndHold(false);
            }

            void EndHold(bool byFire)
            {
                if (_held == null) return;
                if (byFire) FreedByFire++;
                // However it ends, it gives the camps up for a while (Ambusher.EndHold).
                _rest.HoldEnded(Time, _camp);
                _held.Held = false;
                _held = null;
            }

            public string Story()
            {
                string men = "";
                for (int i = 0; i < _men.Count; i++)
                {
                    Man m = _men[i];
                    men += $" [{m.Id}: shins {Math.Max(0, m.ShinL):0}/{Math.Max(0, m.ShinR):0}{(m.LegOff ? " leg off" : "")}]";
                }
                return $"up {FirstUp:0.0} s, under again {FirstUnderAgain:0.0} s, fight {Length:0.0} s; {Rises} rises, {Coils} coils ({CalledOff} called off, {Misses} missed), "
                       + $"{Holds} holds ({FreedByFire} freed by fire), {Bitten} bitten, {Ducks} ducks, {Turns} turns, {Rests} rests ({GaveUp} after its goes); "
                       + $"{Shots} shots, {Hits} hits, {Stopped} stopped"
                       + (Killed ? ", killed" : "") + (TakenOnFirstAmbush ? ", taken on its first ambush" : "") + ";" + men;
            }
        }
    }
}
