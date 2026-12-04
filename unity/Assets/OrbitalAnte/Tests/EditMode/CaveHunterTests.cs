using System;
using System.Collections.Generic;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Planets;
using OrbitalAnte.Spacewalk;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Cave hunter in the cave networks (Ralph loop pass 12, the rest of gap 13): which networks it lives in, and the
    /// hunter finding its way along real networks' passages, up and down their banks, to someone it sees or who shot it,
    /// striking only along a line it could take, never at someone it cannot follow, running back after a strike, going to
    /// where it last saw someone, prowling its lair, and its pay judged as the game judges it.
    /// </summary>
    public partial class CaveCreatureTests
    {
        // ------------------------------------------------------------------ which networks it lives in

        [Test]
        public void WhichKindLivesInANetwork_FollowsTheKindOfCave_AndEachHauntsOwnSeed()
        {
            var rules = new CaveFieldRules();
            // The lava tubes of the Moon and Mars mostly the hunter's; Earth's karst (the olm's own home) and Ganymede's ice
            // mostly the stalker's (the design review of Ralph loop pass 12: what lives where can be learnt).
            Assert.AreEqual(0.8f, rules.HunterShare(CaveStyle.LavaTube));
            Assert.AreEqual(0.3f, rules.HunterShare(CaveStyle.Karst));
            Assert.AreEqual(0.2f, rules.HunterShare(CaveStyle.Ice));
            foreach (CaveStyle style in new[] { CaveStyle.LavaTube, CaveStyle.Karst, CaveStyle.Ice })
            {
                int hunters = 0, all = 0;
                for (int seed = 1; seed <= 4000; seed++)
                {
                    CaveKind kind = CaveField.KindOf(rules, style, seed * 7919);
                    all++;
                    if (kind == CaveKind.Hunter) hunters++;
                    Assert.AreEqual(kind, CaveField.KindOf(rules, style, seed * 7919), "the same seed gives the same kind");
                }
                Assert.AreEqual(rules.HunterShare(style), hunters / (double)all, 0.03, style + ": the share the dial gives");
                var none = new CaveFieldRules { hunterShareLavaTube = 0f, hunterShareKarst = 0f, hunterShareIce = 0f };
                var every = new CaveFieldRules { hunterShareLavaTube = 1f, hunterShareKarst = 1f, hunterShareIce = 1f };
                Assert.AreEqual(CaveKind.Stalker, CaveField.KindOf(none, style, 12345), "none at 0");
                Assert.AreEqual(CaveKind.Hunter, CaveField.KindOf(every, style, 12345), "all at 1");
                Assert.AreEqual(CaveKind.Stalker, CaveField.KindOf(null, style, 12345), "with no rules, the stalker, as before");
            }
            Assert.AreEqual(1f, new CaveFieldRules { hunterShareKarst = 3f }.HunterShare(CaveStyle.Karst), "a share is never over all of them");
            Assert.AreEqual(HunterLayout.Model, CaveField.ModelOf(CaveKind.Hunter));
            Assert.AreEqual(StalkerLayout.Model, CaveField.ModelOf(CaveKind.Stalker));

            // The kind is a draw of its own: the rooms, the lots and the claims are what they were with only stalkers; and
            // each world's networks are the kind of cave the dial is named for.
            var styleOf = new Dictionary<string, CaveStyle> { { "Earth", CaveStyle.Karst }, { "Moon", CaveStyle.LavaTube }, { "Mars", CaveStyle.LavaTube }, { "Ganymede", CaveStyle.Ice } };
            var noHunters = new CaveFieldRules { hunterShareLavaTube = 0f, hunterShareKarst = 0f, hunterShareIce = 0f };
            var allHunters = new CaveFieldRules { hunterShareLavaTube = 1f, hunterShareKarst = 1f, hunterShareIce = 1f };
            int asked = 0, given = 0;
            foreach (int seed in ChaseSeeds)
                foreach (string id in WithNetworks)
                {
                    List<CaveNetwork> nets = Networks(World(id, seed));
                    foreach (CaveNetwork net in nets) Assert.AreEqual(styleOf[id], net.Style, id + ": its networks' kind of cave");
                    for (int stream = 5; stream < 25; stream++)
                    {
                        List<CaveHaunt> none = CaveField.Build(noHunters, new SeededRandom(stream), nets);
                        List<CaveHaunt> some = CaveField.Build(rules, new SeededRandom(stream), nets);
                        List<CaveHaunt> every = CaveField.Build(allHunters, new SeededRandom(stream), nets);
                        Assert.AreEqual(none.Count, some.Count);
                        Assert.AreEqual(none.Count, every.Count);
                        for (int i = 0; i < some.Count; i++)
                        {
                            Assert.AreEqual(none[i].Network, some[i].Network);
                            Assert.AreEqual(none[i].Room, some[i].Room, id + ": a lair moved because of its kind");
                            Assert.AreEqual(none[i].Lot, some[i].Lot, id + ": a lair's lot moved because of its kind");
                            Assert.AreEqual(none[i].Seed, some[i].Seed);
                            Assert.AreEqual(CaveKind.Stalker, none[i].Kind);
                            // The kind its seed drew, unless the lair is too small for the hunter's body whichever way it
                            // lies: then the stalker's.
                            CaveNetwork net = nets[some[i].Network];
                            var asHunter = some[i];
                            asHunter.Kind = CaveKind.Hunter;
                            CaveField.LieIn(net, asHunter, out _, out bool fits);
                            CaveKind drew = CaveField.KindOf(rules, net.Style, some[i].Seed);
                            Assert.AreEqual(drew == CaveKind.Hunter && fits ? CaveKind.Hunter : CaveKind.Stalker, some[i].Kind,
                                $"{id} seed {seed} network {some[i].Network}: drew {drew}, its body {(fits ? "fits" : "fits no way")}");
                            // Every lair asked of the hunter: it is the hunter's exactly where its body fits.
                            asked++;
                            Assert.AreEqual(fits ? CaveKind.Hunter : CaveKind.Stalker, every[i].Kind, $"{id} seed {seed} network {every[i].Network}");
                            if (!fits) given++;
                        }
                    }
                }
            TestContext.Out.WriteLine($"{asked} lairs asked of the hunter: {given} too small for its body whichever way it lies, the stalker's");
            Assert.Greater(asked, 400);
            Assert.Greater(given, 0, "These seeds hold lairs too small for it (the rule is tried, not only written).");
            Assert.LessOrEqual(given * 50, asked, "Only the odd lair is too small for it.");
        }

        [Test]
        public void TheCaves_WakeTheKindTheirNetworkDrew_AndAskEitherKindTheSameThings()
        {
            string caves = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Creatures", "CaveCreatures.cs"));
            StringAssert.Contains("if (haunt.Kind == CaveKind.Hunter)", caves);
            StringAssert.Contains("Hunter.Create(place, facing, w.Root, _config, haunt.Seed,", caves);
            StringAssert.Contains("hunter.Footing = footing;", caves);
            StringAssert.Contains("Stalker.Create(place, facing, w.Root, _config,", caves);
            // Either kind is asked through ICaveDweller: whether it is after the player, idle, fighting the camps.
            StringAssert.Contains("l.Dweller.AwareOfPlayer", caves);
            StringAssert.Contains("l.Dweller.Idle", caves);
            StringAssert.DoesNotContain("StalkerMode", caves, "nothing in waking and giving way may be the stalker's alone");
            // Both kinds' models are read while the run is got ready.
            StringAssert.Contains("ModelLibrary.MaterialFor(CaveField.ModelOf(CaveKind.Hunter))", caves);
            // The playtest log reads where either stands (a cave's rock hides it from view) and when either is after the player.
            string recorder = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Playtest", "PlaytestRecorder.cs"));
            StringAssert.Contains("case Hunter hunter: return hunter.Footing;", recorder);
            StringAssert.Contains("case Hunter hunter: return hunter.AwareOfPlayer;", recorder);
            foreach (string kind in new[] { "Stalker", "Hunter" })
            {
                string file = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Creatures", kind + ".cs"));
                StringAssert.Contains("ICaveDweller", file, kind + " must be a cave creature");
                StringAssert.Contains("public bool Idle =>", file);
                StringAssert.Contains("Brain.Ground = ", file, kind + " must give its brain the cave's ground");
                StringAssert.Contains("CaveGround.Walk(transform, cave, ", file, kind + " must walk the network's own floor");
            }
        }

        // ------------------------------------------------------------------ the hunter on a real network

        /// <summary>
        /// A Cave hunter on a real network, moved as the game moves it (<see cref="CaveGround"/>.Walk, through
        /// <see cref="CaveStep"/>): upright to its world, its places kept on the network's floor, its way found along the
        /// passages as the game's lone walker plans it (<see cref="Enemies.CaveFooting.OneWalker"/>; with nothing between, the
        /// place as it is now, <see cref="Enemies.CaveFooting.StraightThere"/>), seeing only along lines the network's rock
        /// leaves open (<see cref="CaveField.Sees"/>, four looks a second, as <c>Hunter.Sees</c>), told when the player is
        /// somewhere it cannot follow four times a second, and its pay judged as <c>Hunter.Watch</c> judges it.
        /// </summary>
        sealed class HunterCave : ICaveGround
        {
            public readonly CaveNetwork Net;
            public readonly HunterRules Rules = new HunterRules();
            public readonly HunterBody Body;
            public readonly HunterBrain Brain;
            public readonly HunterAnimator Animator = new HunterAnimator();
            public readonly HunterPose Pose = new HunterPose();
            public Vec3d At, Forward, Home, PlayerFeet;
            public double EyeHeight = 1.6, Steepest = new CaveFieldRules().steepest;
            public bool Blocked, Hostile = true, InRock, LeftTheCave, Away, Sees;
            /// <summary>Where the player's boots are, to it (<see cref="CaveStep.FootOf"/>); and whether their jets hold them up (the game's <c>CombatWorld.PlayerOnJets</c>).</summary>
            public CaveFoot Foot;
            public bool OnJets = true;
            public int Refusals, Steps, Bites, Landings, Rears, Frames, SeenFrames, RestingFrames, MovingFrames, LookingFrames, NodesInRock, Looks;
            /// <summary>How deep in the rock the deepest length of its body has been drawn (metres; below 0 it was always in the air).</summary>
            public double DeepestNode = double.NegativeInfinity;
            public readonly int[] RockByMode = new int[5], RockByNode = new int[HunterLayout.Nodes];
            /// <summary>Its calls as it saw the player afresh (<c>Hunter.Update</c>'s <see cref="SpotCall"/>), and when the first call and the first rear came.</summary>
            public int Calls;
            public double FirstCallAt = -1.0, FirstRearAt = -1.0;
            SpotCall _spot;
            public readonly int[] Why = new int[4];
            public HunterOrders Last;
            /// <summary>Whether a kill would pay (<c>Hunter.InReach</c>).</summary>
            public readonly LandReach Reach = new LandReach();
            Vec3d _routeTo, _routeStep, _routeFrom;
            double _routeAt = -10.0, _awayAt = -10.0, _lookAt = -10.0, _thwartedAt = -10.0, _time;

            public HunterCave(CaveNetwork net, Vec3d at, Vec3d facing, Vec3d player, int seed = 3)
            {
                Net = net;
                Body = new HunterBody(Rules.hp);
                Brain = new HunterBrain(Rules, seed) { Ground = this };
                At = at;
                Home = at;
                Vec3d up = at.Normalized;
                Forward = (facing - up * Vec3d.Dot(facing, up)).Normalized;
                PlayerFeet = player;
            }

            public double Time => _time;
            Vec3d Up => At.Normalized;
            Vec3d Right => Vec3d.Cross(Up, Forward).Normalized;

            public Vec3d ToLocal(Vec3d world)
            {
                Vec3d d = world - At;
                return new Vec3d(Vec3d.Dot(d, Right), Vec3d.Dot(d, Up), Vec3d.Dot(d, Forward));
            }

            public Vec3d ToWorld(Vec3d local) => At + Right * local.X + Up * local.Y + Forward * local.Z;

            public Vec3d Hold(Vec3d here)
            {
                Vec3d held = ToWorld(here);
                return Net.FeetAt(held, out Vec3d floor, 4.0) ? floor : held;
            }

            public Vec3d Recall(Vec3d held) => ToLocal(held);

            public Vec3d Way(Vec3d place)
            {
                Vec3d to = ToWorld(place);
                bool reached = (_routeStep - At).Magnitude <= 0.8;
                bool moved = (to - _routeTo).Magnitude > 2.0;
                bool planned = _routeAt > -10.0;
                // With no plan free on the frame (CaveFooting.TakePlan: two a frame, shared with every walker in every cave),
                // the old step is handed back.
                bool putOff = planned && PlansPutOff > 0.0 && _planDice.NextDouble() < PlansPutOff;
                if ((_time - _routeAt >= 1.0 || reached || moved) && !putOff)
                {
                    // As CaveFooting.TowardAlone: a fresh plan that turns it back while it gains on its step is not taken.
                    Vec3d step = Net.NextStep(At, to);
                    if (!planned || reached || moved || !CaveStep.KeepsStep(At, _routeFrom, _routeStep, step)) _routeStep = step;
                    _routeAt = _time;
                    _routeTo = to;
                    _routeFrom = At;
                }
                // As CaveFooting.StraightThere: nothing between when it was planned, and that plan still fresh (a second old
                // at most, for a place within 2 m of where it is now): the place as it is now.
                bool straightPlan = (_routeStep - _routeTo).Magnitude < 1e-6;
                bool fresh = _time - _routeAt < 1.0 && (to - _routeTo).Magnitude < 2.0;
                if (straightPlan && !fresh && OldStraight) StalePlansUsed++;
                return ToLocal(straightPlan && (fresh || OldStraight) ? to : _routeStep);
            }

            /// <summary>The share of its route plans put off for want of a plan free on the frame (a camp in the same cave using them).</summary>
            public double PlansPutOff;
            /// <summary>The rule before Ralph loop pass 12's Unity review: a straight plan let it head for the place as it is now, however old.</summary>
            public bool OldStraight;
            /// <summary>Frames it headed for a place as it was then on a plan that no longer said anything about it (only under the old rule).</summary>
            public int StalePlansUsed;
            readonly SeededRandom _planDice = new SeededRandom(77);
            /// <summary>Its body on the very path its head took, as the game draws it in a cave (false: drawn along behind, the old way).</summary>
            public bool FollowPath = true;
            /// <summary>The player's own say in how far it sees them (the game's <c>CombatWorld.PlayerSeenFrom</c>: the dark of a cave, their stance).</summary>
            public double SeenFrom = 1.0;

            public bool Straight(Vec3d place) => CaveStep.LungeClear(Net, At, ToWorld(place), Steepest, 1.2);

            /// <summary>Its head, where it looks from (<c>Hunter.Sees</c>: the head's node, 0.15 m up).</summary>
            public Vec3d HeadEye => ToWorld(Pose.NodePosition[0]) + Up * 0.15;

            public Vec3d PlayerEye => PlayerFeet + PlayerFeet.Normalized * EyeHeight;

            public HunterOrders Step()
            {
                // Somewhere it cannot follow (out of the cave, held up off its floor): looked at four times a second; and four
                // looks a second for the player, along lines the network's rock leaves open.
                if (_time - _awayAt >= 0.25)
                {
                    _awayAt = _time;
                    Foot = CaveStep.FootOf(Net, PlayerFeet, 1.2);
                    Away = Foot != CaveFoot.OnFloor;
                }
                if (_time - _lookAt >= 0.25)
                {
                    _lookAt = _time;
                    Looks++;
                    // In the dark (or someone crouched) it sees them from nearer, till it has spotted them (Hunter.Sees).
                    Sees = Hostile && CaveField.Sees(Net, HeadEye, PlayerEye, Rules.sightRange * (Brain.Spotted ? 1.0 : SeenFrom));
                }
                if (!Hostile) Sees = false;
                if (_spot.Step(Hostile && Sees, _time))
                {
                    Calls++;
                    if (FirstCallAt < 0.0) FirstCallAt = _time;
                }
                var senses = new HunterSenses { Home = ToLocal(Home), Blocked = Blocked };
                if (Hostile)
                {
                    senses.Player = ToLocal(PlayerFeet);
                    senses.SeesPlayer = Sees;
                    senses.Aloft = Away;
                }
                else Brain.Calm(double.PositiveInfinity);
                // Nobody anywhere in its cave (Hunter.Update): with nobody after it, it lies still.
                senses.Elsewhere = !Sees && (!Hostile || Foot == CaveFoot.OutOfCave);
                HunterOrders orders = Brain.Think(Body, senses, Dt);
                if (orders.Mode == HunterMode.Rear && Last.Mode != HunterMode.Rear)
                {
                    Rears++;
                    if (FirstRearAt < 0.0) FirstRearAt = _time;
                }
                Vec3d was = At;
                Vec3d moved = Move(orders);
                Animator.Update(Body, new HunterAnimInput { Velocity = moved * (1.0 / Dt), TurnRate = orders.TurnRate, Mode = orders.Mode, T = orders.T, FollowPath = FollowPath }, Dt, Pose);
                // Every length of its body, not only its head: one drawn in the rock cannot be shot (Ralph loop pass 12's
                // Unity review).
                for (int i = 1; i < Pose.Nodes; i++)
                {
                    double air = Net.Air(ToWorld(Pose.NodePosition[i]));
                    if (air > DeepestNode) DeepestNode = air;
                    if (air >= 0.1)
                    {
                        NodesInRock++;
                        RockByMode[(int)orders.Mode]++;
                        RockByNode[i]++;
                    }
                }
                Judge(At - was);
                if (orders.Landed)
                {
                    Landings++;
                    if (Hostile && Brain.BiteHits(ToLocal(PlayerFeet))) Bites++;
                }
                Frames++;
                if (Sees) SeenFrames++;
                if (Brain.Resting) RestingFrames++;
                if (Brain.Looking)
                {
                    LookingFrames++;
                    Assert.AreNotEqual(HunterMode.Rear, orders.Mode, "looking about is never a rear, which means only its warning");
                    Assert.AreEqual(0.0, orders.Velocity.Magnitude, 1e-12, "it looks about where it stands");
                }
                if ((At - was).Magnitude > 1e-6) MovingFrames++;
                // Its middle in the rock (more than a stone spike's needle tip brushing its belly): in a wall.
                if (Net.Air(At + Up * 0.3) >= 0.1) InRock = true;
                if (!CaveStep.InCave(Net, At)) LeftTheCave = true;
                _time += Dt;
                Last = orders;
                return orders;
            }

            /// <summary>The player's shot hits it: it knows where they are (<c>Hunter.TakeHit</c>, the player's own hit).</summary>
            public void Hurt() => Brain.Alert();

            /// <summary>The game's <c>Hunter.Watch</c>: whether it is kept from the player, for the pay.</summary>
            void Judge(Vec3d moved)
            {
                if (!Hostile)
                {
                    Reach.Reset();
                    return;
                }
                Vec3d up = Up, to = PlayerFeet - At;
                double rise = Vec3d.Dot(to, up);
                Vec3d flat = to - up * rise;
                double across = flat.Magnitude;
                double gained = across > 1e-3 ? Vec3d.Dot(moved, flat * (1.0 / across)) : 0.0;
                bool gaveUp = Brain.GaveUp, refused = Blocked || Brain.HeldBack;
                if (refused || gaveUp) _thwartedAt = _time;
                Reach.Step(Brain.AfterPrey || Brain.HeldBack || gaveUp, refused || gaveUp, across, rise, gaveUp ? Math.Min(0.0, gained) : gained,
                           HunterBrain.Reach(Body), 1.2, Dt, CaveStep.CannotFollow(Foot, OnJets), _time - _thwartedAt > LandReach.Window);
            }

            /// <summary>The game's <c>CaveGround.Walk</c>, in its world's space: the answer is the move in its own frame after the turn.</summary>
            Vec3d Move(in HunterOrders orders)
            {
                Forward = (Forward - Up * Vec3d.Dot(Forward, Up)).Normalized;
                if (orders.TurnRate != 0.0)
                {
                    double a = orders.TurnRate * Dt;
                    Forward = (Forward * Math.Cos(a) + Right * Math.Sin(a)).Normalized;
                }
                Vec3d step = (Right * orders.Velocity.X + Forward * orders.Velocity.Z) * Dt;
                if (step.Magnitude <= 1e-9)
                {
                    Blocked = false;
                    return Vec3d.Zero;
                }
                Steps++;
                CaveStepResult result = CaveStep.Try(Net, At, step, Steepest, out Vec3d floor);
                if (result != CaveStepResult.Taken)
                {
                    Why[(int)result]++;
                    Blocked = true;
                    Refusals++;
                    return Vec3d.Zero;
                }
                Blocked = false;
                Vec3d local = ToLocal(floor);
                At = floor;
                return local;
            }
        }

        /// <summary>
        /// The way the game would lay it out from <paramref name="head"/> facing about <paramref name="facing"/>: turned by
        /// twelfths of a turn, nearest first, until its whole body lies in the cave's air (<see cref="CaveField.LieIn"/>,
        /// <see cref="CaveField.BodyFits"/>); <paramref name="facing"/> itself where nothing fits.
        /// </summary>
        static Vec3d LaidFacing(CaveNetwork net, Vec3d head, Vec3d facing)
        {
            Vec3d up = head.Normalized;
            Vec3d f = (facing - up * Vec3d.Dot(facing, up)).Normalized, side = Vec3d.Cross(up, f).Normalized;
            for (int k = 0; k <= 6; k++)
                foreach (int sign in k == 0 || k == 6 ? new[] { 1 } : new[] { 1, -1 })
                {
                    double a = sign * k * Math.PI / 6.0;
                    Vec3d turned = f * Math.Cos(a) + side * Math.Sin(a);
                    if (CaveField.BodyFits(net, head, up, turned, CaveField.BodyLength(CaveKind.Hunter), CaveField.BodyHeight(CaveKind.Hunter))) return turned;
                }
            return f;
        }

        static string Refused(HunterCave w) =>
            $"{w.Refusals} of {w.Steps} steps refused (wall {w.Why[(int)CaveStepResult.Wall]}, no floor {w.Why[(int)CaveStepResult.NoFloor]}, steep {w.Why[(int)CaveStepResult.TooSteep]})"
            + $", body in the rock {w.NodesInRock} node-frames of {w.Frames * (HunterLayout.Nodes - 1)}, deepest {w.DeepestNode:0.00} m"
            + (w.NodesInRock > 0 ? $" (running {w.RockByMode[0]}, rearing {w.RockByMode[1]}, striking {w.RockByMode[2]}, lying {w.RockByMode[3]}, thrashing {w.RockByMode[4]}; by node {string.Join(" ", w.RockByNode)})" : "");

        [Test]
        public void ShotFromTheNextRoom_TheHunterFindsItsWayAlongThePassages_UpAndDownItsBanks_AndBites()
        {
            int tried = 0, bit = 0, climbs = 0, drops = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(ChaseSeeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0) continue;
                foreach (CaveTunnel tunnel in net.Tunnels)
                {
                    if (tunnel.Shaft || tunnel.Entrance) continue;
                    int other = tunnel.From == lair ? tunnel.To : tunnel.To == lair ? tunnel.From : -1;
                    if (other < 0) continue;
                    foreach (bool back in new[] { false, true })
                    {
                        CaveChamber a = net.Chambers[back ? other : lair], b = net.Chambers[back ? lair : other];
                        Assert.IsTrue(net.FeetAt(a.Floor, out Vec3d start, 3.0), what + ": no floor in a room.");
                        Assert.IsTrue(net.FeetAt(b.Floor, out Vec3d player, 3.0), what + ": no floor in a room.");
                        double apart = Vec3d.Distance(start, player);
                        tried++;
                        // It lies facing away from them (turned, as the game lays it out, till its whole body is in the cave's
                        // air); they shoot it every two seconds (a hit tells it where they are) until it comes into their
                        // view, and then it sees them.
                        var w = new HunterCave(net, start, LaidFacing(net, start, start - player), player, seed);
                        double t = 0;
                        for (; t < 40.0 && w.Bites == 0; t += Dt)
                        {
                            if (w.Frames % 120 == 0) w.Hurt();
                            w.Step();
                        }
                        double rise = b.Floor.Magnitude - a.Floor.Magnitude;
                        string line = $"{what}: rooms {(back ? other : lair)} to {(back ? lair : other)}, {apart:0.0} m apart, rise {rise:0.0} m, "
                                      + (w.Bites > 0 ? $"bit at {t:0.0} s" : $"no bite, left {Vec3d.Distance(w.At, player):0.0} m off ({w.Brain.Mode})")
                                      + $", {w.Rears} rears, " + Refused(w);
                        log.AppendLine(line);
                        Assert.IsFalse(w.InRock, line + ": it stood in the rock.");
                        Assert.IsFalse(w.LeftTheCave, line + ": it left the cave.");
                        Assert.AreEqual(0, w.NodesInRock, line + ": its body was drawn in the rock.");
                        if (w.Bites == 0) continue;
                        bit++;
                        Assert.IsTrue(w.Reach.InReach, line + ": it got at them, so a kill there pays.");
                        if (rise > 1.5) climbs++;
                        if (rise < -1.5) drops++;
                        // Its body lies along the floor it came over: from head to tail no more than the way rose or fell.
                        double headToTail = w.Pose.NodePosition[w.Pose.Nodes - 1].Y - w.Pose.NodePosition[w.Pose.Nodes - 1 > 0 ? 1 : 0].Y;
                        Assert.Less(Math.Abs(headToTail), 3.5, line + ": its body is drawn far off the floor it came over.");
                    }
                }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 20, "Too few lairs with a room next door to try.");
            Assert.AreEqual(tried, bit, "It must find its way to whoever shoots it from the next room every time.\n" + log);
            Assert.Greater(climbs, 2, "Some of the walks must climb a bank between levels.");
            Assert.Greater(drops, 2, "Some of the walks must go down one.");
        }

        [Test]
        public void FromItsLair_TheHunterFindsItsWayToSomeoneInAnyRoomOfItsNetwork_AndHomeAgain()
        {
            int tried = 0, bit = 0, homed = 0;
            var callToRear = new List<double>();
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0) continue;
                Assert.IsTrue(net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0), what + ": no floor in its lair.");
                for (int room = 0; room < net.Chambers.Count; room++)
                {
                    if (room == lair || !net.FeetAt(net.Chambers[room].Floor, out Vec3d player, 3.0)) continue;
                    double apart = Vec3d.Distance(start, player);
                    tried++;
                    var w = new HunterCave(net, start, LaidFacing(net, start, start - player), player, seed + room);
                    double t = 0;
                    for (; t < 90.0 && w.Bites == 0; t += Dt)
                    {
                        if (w.Frames % 120 == 0) w.Hurt();
                        w.Step();
                    }
                    log.AppendLine($"{what}: lair {lair} to room {room}, {apart:0.0} m apart: "
                                   + (w.Bites > 0 ? $"bit at {t:0.0} s" : $"no bite, left {Vec3d.Distance(w.At, player):0.0} m off ({w.Brain.Mode})")
                                   + ", " + Refused(w)
                                   + (w.FirstCallAt >= 0.0 && w.FirstRearAt > w.FirstCallAt ? $", called {w.Calls}x, the first {w.FirstRearAt - w.FirstCallAt:0.0} s before its first rear" : $", called {w.Calls}x"));
                    if (w.FirstCallAt >= 0.0 && w.FirstRearAt > w.FirstCallAt) callToRear.Add(w.FirstRearAt - w.FirstCallAt);
                    Assert.IsFalse(w.InRock, what + ": it stood in the rock.\n" + log);
                    Assert.AreEqual(0, w.NodesInRock, what + ": its body was drawn in the rock.\n" + log);
                    if (w.Bites == 0) continue;
                    bit++;
                    Assert.IsTrue(w.Reach.InReach, what + ": it got at them, so a kill there pays.");
                    // They go (or are dead): it gives up, and goes home along the passages to prowl its lair.
                    w.Hostile = false;
                    double home = 0;
                    for (; home < 90.0 && !(!w.Brain.AfterPrey && w.Brain.Mode == HunterMode.Run && Vec3d.Distance(w.At, w.Home) < w.Rules.prowlRadius + 0.5); home += Dt) w.Step();
                    bool there = Vec3d.Distance(w.At, w.Home) < w.Rules.prowlRadius + 0.5;
                    log.AppendLine(there ? $"   home after {home:0.0} s" : $"   NOT HOME: {Vec3d.Distance(w.At, w.Home):0.0} m off after {home:0.0} s ({w.Brain.Mode})");
                    if (there) homed++;
                    Assert.IsFalse(w.InRock, what + ": it stood in the rock on its way home.\n" + log);
                }
            }
            callToRear.Sort();
            if (callToRear.Count > 0)
                TestContext.Out.WriteLine($"its first call came before its first rear in {callToRear.Count} chases: soonest {callToRear[0]:0.0} s, middle {callToRear[callToRear.Count / 2]:0.0} s, longest {callToRear[callToRear.Count - 1]:0.0} s");
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 40, "Too few rooms to try.");
            Assert.AreEqual(tried, bit, "From its lair it must find its way to whoever shoots it from any room of its network.\n" + log);
            Assert.AreEqual(bit, homed, "And from anywhere in its network it must find its way home.\n" + log);
        }

        [Test]
        public void TheHunter_SeesSomeoneAcrossItsRoom_UnShot_ButNeverThroughTheRock_NorOutOfTheCave()
        {
            int tried = 0, struck = 0, hidden = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                // Someone standing across its room, in plain view: never shot at it, it sees them, comes and strikes.
                if (net.FeetAt(net.RoomFloorPoint(lair, 1.1, 0.75), out Vec3d across, 3.0) && Vec3d.Distance(across, start) > 3.0)
                {
                    var probe = new HunterCave(net, start, across - start, across);
                    if (CaveField.Sees(net, probe.ToWorld(new Vec3d(0, HunterLayout.RideHeight + 0.15, 0)), across + across.Normalized * 1.6, probe.Rules.sightRange))
                    {
                        tried++;
                        var w = new HunterCave(net, start, across - start, across, seed);
                        double t = 0;
                        for (; t < 20.0 && w.Landings == 0; t += Dt) w.Step();
                        log.AppendLine($"{what}: across its room {Vec3d.Distance(start, across):0.0} m, " + (w.Landings > 0 ? $"struck at {t:0.0} s, {w.Bites} bites" : "never struck"));
                        Assert.Greater(w.SeenFrames, 0, what + ": someone across its room in plain view is seen.");
                        Assert.Greater(w.Landings, 0, what + ": seen, they are struck at.\n" + log);
                        Assert.IsFalse(w.InRock, what);
                        struck++;
                    }
                }
                // Someone on the ground straight over its lair, out of the cave: never seen, never gone for.
                CaveChamber c = net.Chambers[lair];
                Vec3d up = start.Normalized;
                PlanetTerrain terrain = null;
                foreach (string id in WithNetworks) if (what.StartsWith(id + " ", StringComparison.Ordinal)) terrain = World(id, int.Parse(what.Split(' ')[2]));
                if (terrain == null) continue;
                Vec3d above = up * (terrain.Radius + terrain.Height(up));
                if (above.Magnitude < start.Magnitude + 4.0 || CaveStep.InCave(net, above)) continue;
                hidden++;
                var unseen = new HunterCave(net, start, up, above, seed);
                for (double t = 0; t < 15.0; t += Dt) unseen.Step();
                Assert.AreEqual(0, unseen.SeenFrames, what + ": seen through the rock from the ground over its lair.");
                Assert.AreEqual(0, unseen.Rears, what + ": it went for someone it cannot see or reach.");
                Assert.IsFalse(unseen.Brain.AfterPrey, what + ": after someone it never saw.");
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 5, "Too few lairs with someone in plain view across them.");
            Assert.AreEqual(tried, struck);
            Assert.Greater(hidden, 5, "Too few lairs under open ground.");
        }

        [Test]
        public void SomeoneWhoGoesOutOfSight_IsLookedForWhereItLastSawThem_NeverFollowedUnseen()
        {
            int tried = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                // Where they are seen: across its room, as far off as its floor goes, in plain view of where it lies.
                Vec3d seen = start;
                var looking = new HunterCave(net, start, net.Chambers[lair].Long, start);
                Vec3d lairEye = looking.ToWorld(new Vec3d(0, HunterLayout.RideHeight + 0.15, 0));
                for (double angle = 0; angle < 2 * Math.PI; angle += 0.4)
                    if (net.FeetAt(net.RoomFloorPoint(lair, angle, 0.85), out Vec3d spot, 3.0) && Vec3d.Distance(spot, start) > Vec3d.Distance(seen, start)
                        && CaveField.Sees(net, lairEye, spot + spot.Normalized * 1.6, looking.Rules.sightRange))
                        seen = spot;
                if (Vec3d.Distance(seen, start) < 4.0) continue;
                // Where they go: a room out of its view, as far off as there is.
                int far = -1;
                double furthest = 0;
                for (int r = 0; r < net.Chambers.Count; r++)
                {
                    if (r == lair || CaveField.InView(net, seen + seen.Normalized * 1.6, r)) continue;
                    double d = Vec3d.Distance(net.Chambers[r].Floor, net.Chambers[lair].Floor);
                    if (d > furthest) { furthest = d; far = r; }
                }
                if (far < 0 || furthest < 15.0 || !net.FeetAt(net.Chambers[far].Floor, out Vec3d gone, 3.0)) continue;
                var w = new HunterCave(net, start, seen - start, seen, seed);
                // A moment in its view: it sees them and comes.
                for (int f = 0; f < 45; f++) w.Step();
                if (w.SeenFrames == 0) continue;
                tried++;
                Assert.IsTrue(w.Brain.AfterPrey, what + ": it saw them and is after them.");
                // Then they are gone, somewhere out of its view, unhurt by them: it goes to where it last saw them, looks a
                // while, and goes home: it never follows them there.
                w.PlayerFeet = gone;
                double nearestSeen = double.MaxValue, lostAt = -1, furthestFromHome = 0;
                for (double t = 0; t < 40.0; t += Dt)
                {
                    w.Step();
                    nearestSeen = Math.Min(nearestSeen, Vec3d.Distance(w.At, seen));
                    furthestFromHome = Math.Max(furthestFromHome, Vec3d.Distance(w.At, w.Home));
                    if (lostAt < 0 && !w.Brain.AfterPrey) lostAt = t;
                }
                log.AppendLine($"{what}: seen {Vec3d.Distance(start, seen):0.0} m off, gone {furthest:0.0} m: came within {nearestSeen:0.0} m of where it saw them, "
                               + (lostAt >= 0 ? $"gave up at {lostAt:0.0} s" : "never gave up") + $", ended {Vec3d.Distance(w.At, w.Home):0.0} m from home");
                Assert.AreEqual(0, w.Bites, what + ": it bit someone out of its sight.");
                Assert.Less(nearestSeen, HunterBrain.Arrive + 1.5, what + ": it must go to where it last saw them.\n" + log);
                Assert.GreaterOrEqual(lostAt, 0.0, what + ": it must give them up.\n" + log);
                Assert.Less(lostAt, w.Rules.searchSeconds + w.Rules.lookSeconds + 1.0, what + ": no longer than its search and a look about.\n" + log);
                Assert.GreaterOrEqual(w.LookingFrames * Dt, w.Rules.lookSeconds - 0.1, what + ": there it looks about before it gives them up.\n" + log);
                Assert.Less(furthestFromHome, Vec3d.Distance(start, seen) + HunterBrain.Arrive + 2.0, what + ": it never went off after them unseen.\n" + log);
                Assert.Less(Vec3d.Distance(w.At, w.Home), w.Rules.prowlRadius + 1.0, what + ": and it is home again.\n" + log);
                Assert.IsFalse(w.InRock, what);
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 4, "Too few lairs to try.");
        }

        [Test]
        public void AfterAStrike_ItRunsBackAlongALineItCanTake_ThenComesAgain()
        {
            int tried = 0, again = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                if (!net.FeetAt(net.RoomFloorPoint(lair, 0.4, 0.45), out Vec3d player, 3.0) || Vec3d.Distance(player, start) < 3.0) continue;
                var w = new HunterCave(net, start, player - start, player, seed);
                // They stand still and shoot it: it comes, strikes, and its head lies still.
                double t = 0;
                for (; t < 20.0 && w.Landings == 0; t += Dt)
                {
                    if (w.Frames % 120 == 0) w.Hurt();
                    w.Step();
                }
                if (w.Landings == 0) continue;
                tried++;
                // They step back out of reach the moment it lands (a miss): it lies still, then runs back, then comes again.
                Vec3d up = player.Normalized;
                Vec3d away = (player - w.At) - up * Vec3d.Dot(player - w.At, up);
                if (away.Magnitude > 1e-6 && net.FeetAt(player + away.Normalized * 1.5, out Vec3d stepBack, 2.0) && CaveStep.InCave(net, stepBack)) w.PlayerFeet = stepBack;
                double furthest = 0, ranAt = -1, cameAt = -1;
                int rearsBefore = w.Rears;
                for (double s = 0; s < 15.0 && cameAt < 0; s += Dt)
                {
                    if (w.Frames % 120 == 0) w.Hurt();
                    w.Step();
                    double d = Vec3d.Distance(w.At, w.PlayerFeet);
                    if (w.Brain.Looping)
                    {
                        if (ranAt < 0) ranAt = s;
                        furthest = Math.Max(furthest, d);
                    }
                    if (w.Rears > rearsBefore) cameAt = s;
                }
                log.AppendLine($"{what}: " + (ranAt >= 0 ? $"ran back from {ranAt:0.0} s, at most {furthest:0.0} m off" : "never ran back")
                               + ", " + (cameAt >= 0 ? $"came again at {cameAt:0.0} s" : "never came again") + ", " + Refused(w));
                Assert.IsFalse(w.InRock, what + ": it stood in the rock.\n" + log);
                Assert.GreaterOrEqual(ranAt, 0.0, what + ": after its head has lain still it runs back.\n" + log);
                Assert.GreaterOrEqual(ranAt, w.Rules.recoverSeconds - 2 * Dt, what + ": not before its head has lain still (the opening).");
                if (cameAt >= 0) again++;
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 5, "Too few lairs to try.");
            Assert.AreEqual(tried, again, "It must come again after running back.\n" + log);
        }

        [Test]
        public void WithNobodyAbout_ItProwlsItsLair_AndLiesStill_NeverStraying()
        {
            int tried = 0;
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                // Someone in its cave, as far from its lair as the network goes, lying still in the dark (seen from 4.5 m:
                // the design review's figure), so never seen: nobody about, but someone in its cave.
                if (!FarthestRoom(net, lair, start, out Vec3d far)) continue;
                tried++;
                var w = new HunterCave(net, start, net.Chambers[lair].Long, far, seed) { SeenFrom = 4.5 / new HunterRules().sightRange };
                double furthest = 0;
                for (double t = 0; t < 120.0; t += Dt)
                {
                    w.Step();
                    furthest = Math.Max(furthest, Vec3d.Distance(w.At, w.Home));
                }
                TestContext.Out.WriteLine($"{what}: at most {furthest:0.0} m from where it lay, resting {w.RestingFrames * 100.0 / w.Frames:0}% of the time, moving {w.MovingFrames * 100.0 / w.Frames:0}%");
                Assert.AreEqual(0, w.SeenFrames, what + ": the test's someone must stay unseen.");
                Assert.Less(furthest, w.Rules.prowlRadius + 2.0, what + ": it strayed from its lair with nobody about.");
                Assert.Greater(w.RestingFrames, w.Frames / 5, what + ": it lies still a good part of the time.");
                Assert.Greater(w.MovingFrames, w.Frames / 10, what + ": and prowls some of it.");
                Assert.IsFalse(w.InRock, what);
                Assert.AreEqual(0, w.Rears, what + ": it struck at nobody.");
                Assert.IsTrue(w.Reach.InReach, what);
            }
            Assert.Greater(tried, 10);
        }

        /// <summary>The floor of the room of a network furthest from a lair (as the crow flies), if there is another room.</summary>
        static bool FarthestRoom(CaveNetwork net, int lair, Vec3d start, out Vec3d far)
        {
            far = start;
            double best = 0;
            for (int r = 0; r < net.Chambers.Count; r++)
            {
                if (r == lair || !net.FeetAt(net.Chambers[r].Floor, out Vec3d f, 3.0)) continue;
                double d = Vec3d.Distance(f, start);
                if (d <= best) continue;
                best = d;
                far = f;
            }
            return best > 0;
        }

        [Test]
        public void WithNobodyInItsCave_ItLiesStillWhereItIs_AndTakesUpItsProwlWhenSomeoneComesIn()
        {
            // Ralph loop pass 12's Deck review: prowling for nobody cost about eight times the stalker's lying still. With the
            // player out of its cave (or gone) it lies still where it is, posed five times a second (Hunter.Update), and
            // nobody can tell: nobody is there to see it.
            int tried = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                if (!FarthestRoom(net, lair, start, out Vec3d far)) continue;
                tried++;
                // Out of the cave altogether: high over the ground above its lair.
                Vec3d outside = start.Normalized * (start.Magnitude + 60.0);
                var w = new HunterCave(net, start, net.Chambers[lair].Long, outside, seed) { SeenFrom = 4.5 / new HunterRules().sightRange };
                for (double t = 0; t < 60.0; t += Dt) w.Step();
                Assert.AreEqual(CaveFoot.OutOfCave, w.Foot, what + ": the test's someone must be out of the cave.");
                Assert.AreEqual(0, w.MovingFrames, what + ": with nobody in its cave it lies still.");
                Assert.AreEqual(w.Frames, w.RestingFrames, what + ": all the while.");
                Assert.AreEqual(0.0, Vec3d.Distance(w.At, start), 1e-9, what);
                // Gone altogether (the game: no player present): the same.
                var gone = new HunterCave(net, start, net.Chambers[lair].Long, start, seed) { Hostile = false };
                for (double t = 0; t < 30.0; t += Dt) gone.Step();
                Assert.AreEqual(0, gone.MovingFrames, what + ": with nobody at all it lies still.");
                // Someone comes into its cave (far off, unseen): it takes up its prowl again.
                int before = w.Frames;
                w.PlayerFeet = far;
                double tookUp = -1;
                for (double t = 0; t < 60.0 && tookUp < 0; t += Dt)
                {
                    int moving = w.MovingFrames;
                    w.Step();
                    if (w.MovingFrames > moving) tookUp = t;
                }
                log.AppendLine($"{what}: lay still 60 s with nobody in its cave; took up its prowl {tookUp:0.0} s after someone came in");
                Assert.GreaterOrEqual(tookUp, 0.0, what + ": someone came into its cave and it never stirred.\n" + log);
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 10);
        }

        [Test]
        public void SomeoneJustOutsideAWayIn_IsOutOfTheHuntersReach_ItNeverStepsOut_AndAKillFromThereNeverPays()
        {
            int tried = 0, came = 0, dragged = 0;
            var log = new System.Text.StringBuilder();
            foreach (int seed in Seeds)
                foreach (string id in WithNetworks)
                {
                    PlanetTerrain t = World(id, seed);
                    List<CaveNetwork> nets = Networks(t);
                    for (int n = 0; n < nets.Count; n++)
                    {
                        CaveNetwork net = nets[n];
                        CaveTunnel way = null;
                        foreach (CaveTunnel tunnel in net.Tunnels) if (tunnel.Entrance && !tunnel.Shaft && tunnel.From >= 0) { way = tunnel; break; }
                        if (way == null) continue;
                        Vec3d end = way.Points[way.Points.Length - 1], before = way.Points[way.Points.Length - 2];
                        Vec3d up = end.Normalized;
                        Vec3d outward = ((end - before) - up * Vec3d.Dot(end - before, up)).Normalized;
                        Vec3d player = Vec3d.Zero;
                        bool open = false;
                        for (double k = 4.0; k < 16.0 && !open; k += 1.0)
                        {
                            Vec3d dir = (end + outward * k).Normalized;
                            Vec3d feet = dir * (t.Radius + t.Height(dir));
                            if (CaveStep.InCave(net, feet)) continue;
                            player = feet;
                            open = true;
                        }
                        if (!open) continue;
                        Assert.IsTrue(net.FeetAt(net.Chambers[way.From].Floor, out Vec3d start, 3.0));
                        tried++;
                        // In the room the way in leaves from; they shoot it from out there every two seconds.
                        var w = new HunterCave(net, start, LaidFacing(net, start, player - start), player, seed + n);
                        double furthestOut = double.NegativeInfinity, nearestEnd = double.MaxValue;
                        for (int f = 0; f < 24 * 60; f++)
                        {
                            if (f % 120 == 0) w.Hurt();
                            w.Step();
                            furthestOut = Math.Max(furthestOut, Vec3d.Dot(w.At - end, outward));
                            nearestEnd = Math.Min(nearestEnd, Vec3d.Distance(w.At, end));
                        }
                        string what = $"{id} seed {seed} network {n}";
                        // The same, with its body dragged along behind its head as the practice range draws it (Ralph loop
                        // pass 12's Unity review): turning about at the mouth, the body swept through the passage's walls.
                        var old = new HunterCave(net, start, LaidFacing(net, start, player - start), player, seed + n) { FollowPath = false };
                        for (int f = 0; f < 24 * 60; f++)
                        {
                            if (f % 120 == 0) old.Hurt();
                            old.Step();
                        }
                        dragged += old.NodesInRock;
                        log.AppendLine($"{what}: came within {nearestEnd:0.0} m of the mouth, at most {furthestOut:0.0} m past it, {w.Rears} rears, kept {w.Reach.KeptFor:0.0} s, " + Refused(w)
                                       + $" (dragged: {old.NodesInRock}, deepest {old.DeepestNode:0.00} m)");
                        if (nearestEnd < 8.0) came++;
                        Assert.AreEqual(0, w.SeenFrames, what + ": it saw someone out of its cave.");
                        Assert.AreEqual(0, w.Bites, what + ": it bit someone out of its cave.");
                        Assert.AreEqual(0, w.Rears, what + ": it struck at someone it cannot follow.");
                        Assert.IsFalse(w.InRock, what + ": it stood in the rock.");
                        Assert.AreEqual(0, w.NodesInRock, what + ": its body was drawn in the rock.");
                        Assert.Less(furthestOut, way.Radii[way.Radii.Length - 1] + 0.25, what + ": it stepped out past the end of the way in.");
                        Assert.IsFalse(w.Reach.InReach, what + ": someone it cannot follow is out of its reach, and a kill from there pays nothing.");
                    }
                }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 5);
            Assert.AreEqual(tried, came, "Shot from outside, it must come up to the mouth.\n" + log);
            Assert.Greater(dragged, 0, "A body dragged along behind its head swept through the walls here: the measure must see that.");
        }

        [Test]
        public void AtAShaftsMouth_TheHunterBitesWhereItCanGetRound_AndAKillFromAcrossTheHoleNeverPays()
        {
            int tried = 0, bit = 0, kept = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(ChaseSeeds))
            {
                for (int s = 0; s < net.Tunnels.Count; s++)
                {
                    CaveTunnel shaft = net.Tunnels[s];
                    if (!shaft.Shaft || shaft.Entrance) continue;
                    Vec3d top = shaft.Points[shaft.Points.Length - 1], bottom = shaft.Points[0];
                    if (!MouthOf(net, shaft, top, bottom, out Vec3d spot)) continue;
                    Assert.IsTrue(net.FeetAt(net.Chambers[shaft.From].Floor, out Vec3d start, 3.0), what + ": no floor in the room under the shaft.");
                    tried++;
                    // Shooting it all the while, a hit every second.
                    var w = new HunterCave(net, start, spot - start, spot, seed + s);
                    double t = 0;
                    for (; t < 45.0 && w.Bites == 0; t += Dt)
                    {
                        if (w.Frames % 60 == 0) w.Hurt();
                        w.Step();
                    }
                    string line = $"{what}: shaft {s}, {spot.Magnitude - start.Magnitude:0.0} m up, "
                                  + (w.Bites > 0 ? $"bit at {t:0.0} s" : $"kept {w.Reach.KeptFor:0} s, {Vec3d.Distance(w.At, spot):0.0} m off")
                                  + $", {w.Rears} rears, " + Refused(w);
                    // The Blind stalker, the same way: where it finds its way round, so must the hunter, which sees them all
                    // the while (it once stood under the shaft staring up at them for good, Mars seed 1999, where the stalker
                    // went round and bit at 22 s).
                    var stalker = new CaveWorld(net, start, spot - start, spot) { Noise = 2.2 };
                    double ts = 0, nextHit = 1.0;
                    for (; ts < 45.0 && stalker.Bites == 0; ts += Dt)
                    {
                        stalker.Step();
                        if (ts >= nextHit) { stalker.Hurt(); nextHit += 1.0; }
                    }
                    line += stalker.Bites > 0 ? $"; the stalker bit at {ts:0.0} s" : "; the stalker kept too";
                    log.AppendLine(line);
                    Assert.IsFalse(w.InRock, line + ": it stood in the rock.");
                    Assert.IsFalse(w.LeftTheCave, line + ": it left the cave.");
                    if (w.Bites > 0)
                    {
                        bit++;
                        Assert.IsTrue(w.Reach.InReach, line + ": it got at them, so a kill there pays.");
                    }
                    else
                    {
                        kept++;
                        Assert.IsFalse(w.Reach.InReach, line + ": it never got at them, so a kill from there must not pay.");
                        Assert.AreEqual(0, stalker.Bites, line + ": the stalker found its way round to them, and the hunter, which sees them, did not.");
                    }
                }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 4, "Too few shafts with a mouth to stand at.");
            Assert.Greater(bit, 0, "Some mouths it can get round to.\n" + log);
            Assert.Greater(kept, 0, "Some have the hole between.\n" + log);
        }

        [Test]
        public void SomeoneHeldUpOverTheHunter_IsNeverStruckAt_AndAKillFromThereNeverPays_TillTheyComeDown()
        {
            int tried = 0;
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int room = CaveField.PickRoom(net, seed);
                if (room < 0 || !net.FeetAt(net.Chambers[room].Floor, out Vec3d floor, 3.0)) continue;
                Vec3d up = floor.Normalized;
                if (!net.InsideAir(floor + up * 4.2, 0.3)) continue;
                if (!net.FeetAt(net.RoomFloorPoint(room, 0.7, 0.6), out Vec3d start, 3.0) || Vec3d.Distance(start, floor) < 3.0) continue;
                tried++;
                // On their jets 2.2 m over the floor, in plain view, shooting it.
                var w = new HunterCave(net, start, floor - start, floor + up * 2.2, seed);
                for (double t = 0; t < 12.0; t += Dt)
                {
                    if (w.Frames % 120 == 0) w.Hurt();
                    w.Step();
                }
                Assert.AreEqual(0, w.Rears, what + ": it struck at the floor under someone it could not reach.");
                Assert.IsFalse(w.Reach.InReach, what + ": held up over it for long, a kill from there pays nothing.");
                Assert.Less(Vec3d.Distance(w.At, floor), 4.0, what + ": it waits under them.");
                // They come down: it rears and strikes, and a kill pays again.
                w.PlayerFeet = floor;
                double bitAt = -1;
                for (double t = 0; t < 12.0 && bitAt < 0; t += Dt)
                {
                    w.Step();
                    if (w.Bites > 0) bitAt = t;
                }
                TestContext.Out.WriteLine($"{what}: down, bitten after {bitAt:0.0} s");
                Assert.Greater(bitAt, 0.0, what + ": once they came down it must get at them.");
                Assert.IsTrue(w.Reach.InReach, what);
            }
            Assert.Greater(tried, 5);
        }

        [Test]
        public void SomeoneLyingFlat_IsStruckAtByTheHunter_TheirBootsAreTheirEyeLessItsRealHeight()
        {
            // Pass 12's own find, as pass 11's Unity review found for the stalker: the hunter put the player's boots 1.6 m
            // under their eye, so someone lying prone (an eye 0.38 m up) had boots 1.2 m under the floor, and it struck only at
            // someone within 1.2 m of its own level: it would lie in front of them and never strike.
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            var stances = new StanceRules();
            // Their eye less their real eye height: their boots on its floor.
            var flat = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 0, 1.6) };
            var brain = new HunterBrain(rules, 1) { Ground = new FlatCave() };
            Assert.AreEqual(HunterMode.Rear, brain.Think(body, flat, Dt).Mode, "lying in front of it, their boots on its floor: struck at");
            var guessed = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, stances.proneEye - 1.6, 1.6) };
            var old = new HunterBrain(rules, 1) { Ground = new FlatCave() };
            for (int i = 0; i < 300; i++) Assert.AreNotEqual(HunterMode.Rear, old.Think(body, guessed, Dt).Mode, "the old guess: never struck at");
            Assert.IsTrue(brain.BiteHits(new Vec3d(0, 0, HunterBrain.BiteAhead)), "and where its head comes down, bitten");
            string hunter = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Creatures", "Hunter.cs"));
            StringAssert.Contains("static Vector3 PlayerFeet(Transform eye, Vector3 up) => eye.position - up * CombatWorld.PlayerEyeHeight;", hunter);
            StringAssert.DoesNotContain("up * 1.6f", hunter, "no other guess at where the boots are");
        }

        [Test]
        public void ShotFromOutOfItsSight_ItGoesToWhereTheShotCameFrom_LooksAbout_AndNeverFollowsSomeoneWhoMovedOn()
        {
            // The design review of Ralph loop pass 12: a hit used to keep it after the player where they were, through the
            // rock, for eight seconds. Now a hit tells it once where the shot came from; only sight tells it more.
            int tried = 0, met = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(ChaseSeeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                var probe = new HunterCave(net, start, net.Chambers[lair].Long, start);
                Vec3d lairEye = probe.ToWorld(new Vec3d(0, HunterLayout.RideHeight + 0.15, 0));
                double range = probe.Rules.sightRange;
                foreach (CaveTunnel tunnel in net.Tunnels)
                {
                    if (tunnel.Shaft || tunnel.Entrance) continue;
                    int next = tunnel.From == lair ? tunnel.To : tunnel.To == lair ? tunnel.From : -1;
                    if (next < 0 || !net.FeetAt(net.Chambers[next].Floor, out Vec3d shotFrom, 3.0)) continue;
                    // Shot from the next room, out of its sight...
                    if (CaveField.Sees(net, lairEye, shotFrom + shotFrom.Normalized * 1.6, range)) continue;
                    // ...by someone who then goes on to a room out of sight of both, within the distance the old alert ran.
                    int gone = -1;
                    double best = 0;
                    for (int r = 0; r < net.Chambers.Count; r++)
                    {
                        if (r == lair || r == next || !net.FeetAt(net.Chambers[r].Floor, out Vec3d f, 3.0)) continue;
                        double d = Vec3d.Distance(f, shotFrom);
                        if (d < 12.0 || d > 45.0 || d < best) continue;
                        Vec3d eye = f + f.Normalized * 1.6;
                        if (CaveField.Sees(net, shotFrom + shotFrom.Normalized * 1.6, eye, range) || CaveField.Sees(net, lairEye, eye, range)) continue;
                        best = d;
                        gone = r;
                    }
                    if (gone < 0 || !net.FeetAt(net.Chambers[gone].Floor, out Vec3d away, 3.0)) continue;
                    tried++;
                    var w = new HunterCave(net, start, start - shotFrom, shotFrom, seed);
                    w.Hurt();
                    w.Step();
                    w.PlayerFeet = away;
                    double nearestShot = double.MaxValue, nearestAway = double.MaxValue, seenAt = -1.0;
                    for (double t = 0; t < 40.0; t += Dt)
                    {
                        w.Step();
                        // Its way to where the shot came from may bring them into its sight: from then on it hunts them by
                        // sight, as it may. What this test judges is what it did before it saw them.
                        if (seenAt < 0.0 && w.Sees) seenAt = t;
                        if (seenAt >= 0.0) continue;
                        nearestShot = Math.Min(nearestShot, Vec3d.Distance(w.At, shotFrom));
                        nearestAway = Math.Min(nearestAway, Vec3d.Distance(w.At, away));
                    }
                    double from = Vec3d.Distance(start, away);
                    string line = $"{what}: shot from {Vec3d.Distance(start, shotFrom):0.0} m off out of sight, they went {best:0.0} m on: it came within {nearestShot:0.0} m "
                                  + $"of where the shot came from, {nearestAway:0.0} m of them (from {from:0.0} m), looked about {w.LookingFrames * Dt:0.0} s, ended {Vec3d.Distance(w.At, w.Home):0.0} m from home";
                    Assert.IsFalse(w.InRock, line);
                    if (seenAt >= 0.0)
                    {
                        // Met on its way: it was going to where the shot came from, not to them, until it saw them.
                        met++;
                        log.AppendLine(line + $" (before it saw them at {seenAt:0.0} s on its way)");
                        Assert.Greater(nearestAway, 1.0, line + ": it reached them before it saw them.");
                        break;
                    }
                    log.AppendLine(line);
                    Assert.AreEqual(0, w.Bites, line + ": it bit someone it never found.");
                    Assert.Less(nearestShot, HunterBrain.Arrive + 1.5, line + ": it must go to where the shot came from.");
                    Assert.GreaterOrEqual(w.LookingFrames * Dt, w.Rules.lookSeconds - 0.1, line + ": and look about there.");
                    Assert.Greater(nearestAway, Math.Min(best, from) - 6.0, line + ": it never went on after them unseen.");
                    Assert.Less(Vec3d.Distance(w.At, w.Home), w.Rules.prowlRadius + 1.0, line + ": then it goes home.");
                    break;
                }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried - met, 4, "Too few lairs with a room next door out of sight, and the room they went on to out of its way.\n" + log);
        }

        [Test]
        public void SomeoneJumpingOverACaveCreature_IsInItsReach_ButSomeoneHeldUpOnTheirJets_IsNot()
        {
            // The design review of Ralph loop pass 12: on Ganymede a jump keeps the boots more than the creatures' 1.2 m up for
            // about four and a half seconds, longer than LandReach.KeptSeconds, and comes down where it waits. A kill late in a
            // jump over it must still pay; someone their jets hold up over it is kept from it, as before.
            const double v0 = 3.706, g = 1.428;
            double flight = 2 * v0 / g;
            var jump = new LandReach();
            var jets = new LandReach();
            bool jumpEverOut = false, jetsOut = false;
            for (double t = 0; t < 3 * flight; t += Dt)
            {
                double h = Math.Max(0.0, v0 * (t % flight) - 0.5 * g * (t % flight) * (t % flight));
                CaveFoot foot = h > 1.2 ? CaveFoot.HeldUp : CaveFoot.OnFloor;
                // Straight over it: it waits (no step refused, no ground gained).
                jump.Step(true, false, 0.3, h, 0.0, 2.2, 1.2, Dt, CaveStep.CannotFollow(foot, onJets: false));
                jets.Step(true, false, 0.3, h, 0.0, 2.2, 1.2, Dt, CaveStep.CannotFollow(foot, onJets: true));
                jumpEverOut |= !jump.InReach;
                jetsOut |= !jets.InReach;
            }
            Assert.IsFalse(jumpEverOut, "a jump over it never keeps the player from it");
            Assert.IsTrue(jetsOut, "the same height held on the jets does (the old rule did it to a jump)");
            Assert.IsTrue(CaveStep.CannotFollow(CaveFoot.OutOfCave, false));
            Assert.IsTrue(CaveStep.CannotFollow(CaveFoot.NoFloor, false));
            Assert.IsFalse(CaveStep.CannotFollow(CaveFoot.OnFloor, true));

            // On the real networks, both cave creatures: someone jumping again and again in front of it (Ganymede's pull, as
            // high as the room lets them) is never out of its reach for the pay.
            int tried = 0;
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int room = CaveField.PickRoom(net, seed);
                if (room < 0 || !net.FeetAt(net.Chambers[room].Floor, out Vec3d floor, 3.0)) continue;
                Vec3d up = floor.Normalized;
                if (!net.FeetAt(net.RoomFloorPoint(room, 0.7, 0.6), out Vec3d start, 3.0) || Vec3d.Distance(start, floor) < 3.0) continue;
                Vec3d spot = start + (floor - start).Normalized * 1.8;
                if (!net.FeetAt(spot, out spot, 2.0)) continue;
                // As high as the room lets them: their boots stay in the cave's air.
                double ceiling = 0;
                while (ceiling < v0 * v0 / (2 * g) && CaveStep.InCave(net, spot + up * (ceiling + 0.1))) ceiling += 0.1;
                if (ceiling < 2.0) continue;
                tried++;
                Assert.AreEqual(CaveFoot.HeldUp, CaveStep.FootOf(net, spot + up * Math.Min(ceiling, 3.5), 1.2), what + ": high over its floor is held up, not over a pit");
                var hunter = new HunterCave(net, start, spot - start, spot, seed) { OnJets = false };
                var stalker = new CaveWorld(net, start, spot - start, spot) { Noise = 2.2, OnJets = false };
                double hunterOut = 0, stalkerOut = 0, hv = 0, hh = 0;
                for (double t = 0; t < 25.0; t += Dt)
                {
                    // A jump, up to the roof at most, and another the moment they land.
                    if (hh <= 0.0 && hv <= 0.0) hv = v0;
                    hv -= g * Dt;
                    hh += hv * Dt;
                    if (hh > ceiling) { hh = ceiling; hv = Math.Min(hv, 0.0); }
                    if (hh < 0.0) { hh = 0.0; hv = 0.0; }
                    hunter.PlayerFeet = stalker.PlayerFeet = spot + up * hh;
                    if (hunter.Frames % 120 == 0) { hunter.Hurt(); stalker.Hurt(); }
                    hunter.Step();
                    stalker.Step();
                    if (!hunter.Reach.InReach) hunterOut += Dt;
                    if (!stalker.Reach.InReach) stalkerOut += Dt;
                }
                TestContext.Out.WriteLine($"{what}: jumps up to {ceiling:0.0} m: the hunter out of reach {hunterOut:0.0} s ({hunter.Bites} bites), the stalker {stalkerOut:0.0} s ({stalker.Bites} bites)");
                Assert.AreEqual(0.0, hunterOut, what + ": the hunter: a kill while they jump over it must pay.");
                Assert.AreEqual(0.0, stalkerOut, what + ": the stalker: a kill while they jump over it must pay.");
            }
            Assert.Greater(tried, 5);
        }

        // ------------------------------------------------------------------ its brain's cave rules, on level ground

        /// <summary>Level floor under it, everything in plain view or nothing straight (as the test says); it never moves.</summary>
        sealed class FlatCave : ICaveGround
        {
            public bool Clear = true;
            /// <summary>Where the passages lead first, if not straight to the place (a way round to another level).</summary>
            public Vec3d? RoundBy;
            public Vec3d Hold(Vec3d here) => new Vec3d(here.X, 0, here.Z);
            public Vec3d Recall(Vec3d held) => held;
            public Vec3d Way(Vec3d place) => RoundBy ?? place;
            public bool Straight(Vec3d place) => Clear;
        }

        [Test]
        public void InACave_ItStrikesOnlyAlongALineItCouldTake_AndNeverAtSomeoneOnAnotherLevel()
        {
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            // Right in front, within reach, seen.
            var senses = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 0, 1.6) };

            var blocked = new HunterBrain(rules, 1) { Ground = new FlatCave { Clear = false } };
            for (int i = 0; i < 300; i++) Assert.AreNotEqual(HunterMode.Rear, blocked.Think(body, senses, Dt).Mode, "a wall or a pit between: no strike");

            var clear = new HunterBrain(rules, 1) { Ground = new FlatCave() };
            Assert.AreEqual(HunterMode.Rear, clear.Think(body, senses, Dt).Mode, "nothing between: it rears at once");

            // On a ledge 1.5 m over it, or on their jets: never struck at, it waits under them.
            var ledge = new HunterBrain(rules, 1) { Ground = new FlatCave() };
            var over = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 1.5, 1.0) };
            for (int i = 0; i < 300; i++)
            {
                HunterOrders o = ledge.Think(body, over, Dt);
                Assert.AreNotEqual(HunterMode.Rear, o.Mode);
            }
            var jets = new HunterBrain(rules, 1) { Ground = new FlatCave() };
            var aloft = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 1.0, 1.4), Aloft = true };
            for (int i = 0; i < 300; i++)
            {
                HunterOrders o = jets.Think(body, aloft, Dt);
                Assert.AreNotEqual(HunterMode.Rear, o.Mode, "held up over it");
                Assert.AreEqual(0.0, o.Velocity.Magnitude, 1e-12, "it waits under them, not circling");
            }
            // Straight over it on another level with no way round: held back (for the pay), and waiting.
            var under = new HunterBrain(rules, 1) { Ground = new FlatCave() };
            var straightOver = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0.5, 3.0, 0.5) };
            under.Think(body, straightOver, Dt);
            Assert.IsTrue(under.HeldBack);
            Assert.AreEqual(0.0, under.Think(body, straightOver, Dt).Velocity.Magnitude, 1e-12);
            // Where the passages lead round to them, it goes round, for it sees them (it once stood under a shaft staring up
            // for good), and on its way it is not held back; right under them too.
            foreach (Vec3d otherLevel in new[] { new Vec3d(0.5, 3.0, 0.5), new Vec3d(0.1, 3.0, 0.2), new Vec3d(0.4, -2.5, -0.3) })
            {
                var roundAbout = new HunterBrain(rules, 1) { Ground = new FlatCave { RoundBy = new Vec3d(3.0, 0, 6.0) } };
                var senses2 = new HunterSenses { SeesPlayer = true, Player = otherLevel };
                HunterOrders goes = default;
                for (int i = 0; i < 30; i++)
                {
                    goes = roundAbout.Think(body, senses2, Dt);
                    Assert.AreNotEqual(HunterMode.Rear, goes.Mode, "never a strike at someone on another level");
                }
                Assert.Greater(goes.Velocity.Z, 0.3 * rules.pace, otherLevel + ": a way round, and it takes it");
                Assert.Greater(goes.TurnRate, 0.0, otherLevel + ": toward the way round (to its right), not toward them");
                Assert.IsFalse(roundAbout.HeldBack, otherLevel + ": on its way round to them it is not held back");
            }
        }

        [Test]
        public void InACave_AHitTellsItOnceWhereTheShotCameFrom_NeverWhereTheyGoAfter_ButInThePracticeRangeItFollowsThem()
        {
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            var right = new HunterSenses { Player = new Vec3d(10, 0, 0) };
            var left = new HunterSenses { Player = new Vec3d(-10, 0, 0) };
            var cave = new HunterBrain(rules, 3) { Ground = new FlatCave() };
            cave.Alert();
            cave.Think(body, right, Dt);
            for (int i = 0; i < 120; i++)
            {
                HunterOrders o = cave.Think(body, left, Dt);
                Assert.Greater(o.TurnRate, 0.0, "it turns toward where the shot came from, not toward where they went unseen");
            }
            Assert.IsTrue(cave.AfterPrey, "it is after them, at where the shot came from");
            var range = new HunterBrain(rules, 3);
            range.Alert();
            range.Think(body, right, Dt);
            HunterOrders followed = range.Think(body, left, Dt);
            Assert.Less(followed.TurnRate, 0.0, "in the practice range a hit keeps it after them where they are, as it always did");
        }

        [Test]
        public void WhereItLostSomeone_ItLooksAbout_ItsHeadSwingingBothWays_ThenGivesThemUp()
        {
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            // Seen just in front, behind something it cannot strike through, then gone.
            var brain = new HunterBrain(rules, 5) { Ground = new FlatCave { Clear = false } };
            brain.Think(body, new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 0, 0.8) }, Dt);
            var gone = new HunterSenses { Player = new Vec3d(30, 0, 30) };
            double left = 0, right = 0, looked = 0;
            int frames = 0;
            for (; frames < 600 && brain.AfterPrey; frames++)
            {
                HunterOrders o = brain.Think(body, gone, Dt);
                Assert.AreNotEqual(HunterMode.Rear, o.Mode);
                if (!brain.Looking) continue;
                looked += Dt;
                Assert.AreEqual(0.0, o.Velocity.Magnitude, 1e-12);
                if (o.TurnRate > 0) right += o.TurnRate * Dt; else left -= o.TurnRate * Dt;
            }
            Assert.AreEqual(rules.lookSeconds, looked, 2 * Dt, "it looks about for its dial's time");
            Assert.Greater(left, 0.8, "its head swings to one side");
            Assert.Greater(right, 0.8, "and the other");
            Assert.IsFalse(brain.AfterPrey, "then it gives them up");
        }

        [Test]
        public void ItsStrike_SaysWhereItsHeadWillComeDown_ThroughTheWarningAndTheStrike()
        {
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            var brain = new HunterBrain(rules, 2);
            var senses = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 0, 1.8) };
            bool reared = false, landed = false;
            double atLock = -1;
            for (int i = 0; i < 300 && !landed; i++)
            {
                HunterOrders o = brain.Think(body, senses, Dt);
                if (o.Mode == HunterMode.Rear)
                {
                    reared = true;
                    Assert.AreEqual(1.8, o.StrikeAhead, 0.1, "while it rears its head is aimed at where they stand");
                    if (o.T >= HunterBrain.LockAt) atLock = o.StrikeAhead;
                }
                else if (o.Mode == HunterMode.Strike) Assert.LessOrEqual(o.StrikeAhead, atLock + 1e-9, "what is left of the lunge only shrinks");
                else if (!o.Landed) Assert.AreEqual(0.0, o.StrikeAhead);
                landed = o.Landed;
            }
            Assert.IsTrue(reared);
            Assert.IsTrue(landed);
        }

        [Test]
        public void LeavingASoldier_TheHunterForgetsWhereTheSoldierWas_UnlessThePlayerHurtItJustNow()
        {
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            var soldier = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 0, 12) };
            var nobody = new HunterSenses { Player = new Vec3d(30, 0, -30) };
            HunterBrain Chasing()
            {
                var brain = new HunterBrain(rules, 4) { Ground = new FlatCave() };
                brain.Alert();
                for (int i = 0; i < 30; i++) brain.Think(body, soldier, Dt);
                Assert.IsTrue(brain.AfterPrey);
                return brain;
            }
            HunterBrain kept = Chasing();
            kept.Calm(0.2);
            Assert.IsTrue(kept.Alerted, "the player's own hurt just now is kept");
            HunterBrain calmed = Chasing();
            calmed.Calm(100.0);
            Assert.IsFalse(calmed.Alerted);
            calmed.Think(body, nobody, Dt);
            Assert.IsFalse(calmed.AfterPrey, "where the soldier was is let go: it is after nobody");
        }

        [Test]
        public void InThePracticeRange_TheHunterWandersAndHuntsAsItAlwaysDid()
        {
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            // With no ground it never rests, never routes, and is held back by nothing.
            var brain = new HunterBrain(rules, 9);
            for (int i = 0; i < 1200; i++)
            {
                HunterOrders o = brain.Think(body, new HunterSenses { Player = new Vec3d(40, 0, 40), Home = new Vec3d(0, 0, 3) }, Dt);
                Assert.IsFalse(brain.Resting);
                Assert.IsFalse(brain.HeldBack);
                Assert.Greater(o.Velocity.Z, 0.0, "it wanders on");
            }
            // A strike's run out and round is the old loop: it keeps them to one side and behind for its loop's time.
            var hunt = new HunterBrain(rules, 9);
            var near = new HunterSenses { SeesPlayer = true, Player = new Vec3d(0, 0, 1.5) };
            int frames = 0;
            while (!hunt.Looping && frames++ < 600) hunt.Think(body, near, Dt);
            Assert.IsTrue(hunt.Looping);
            int looped = 0;
            while (hunt.Looping && looped < 600)
            {
                hunt.Think(body, near, Dt);
                looped++;
            }
            Assert.AreEqual(rules.loopSeconds, looped * Dt, 3 * Dt, "the loop is its dial's length, as before");
        }

        // ------------------------------------------------------------------ its body on a bank

        [Test]
        public void TheHuntersBody_LiesAlongTheFloorItCameOver_KeepsItsJointsClosed_AndOnTheFlat_AsItAlwaysDid()
        {
            var body = new HunterBody(new HunterRules().hp);
            foreach (double slope in new[] { 0.6, 1.3, 1.6 })
            {
                var animator = new HunterAnimator();
                var pose = new HunterPose();
                double widestOnTheBank = 0;
                // Level for 2 m, up the bank for 6 m along the ground, then level for 4 m, at a metre a second.
                for (int f = 0; f < 720; f++)
                {
                    double t = f * Dt;
                    bool bank = t >= 2.0 && t < 8.0;
                    animator.Update(body, new HunterAnimInput { Velocity = new Vec3d(0, bank ? slope : 0.0, 1.0), Mode = HunterMode.Run }, Dt, pose);
                    if (t >= 7.0 && t < 8.0) widestOnTheBank = Math.Max(widestOnTheBank, HunterJointGap(pose));
                }
                TestContext.Out.WriteLine($"slope {slope}: widest joint on the bank {widestOnTheBank * 100:0.0} cm, climbed {animator.Climbed:0.00} m");
                Assert.AreEqual(6.0 * slope, animator.Climbed, 0.02);
                Assert.Less(widestOnTheBank, 0.03, $"slope {slope}: on a bank its segments meet");
                // On the level at the top its head rides as on the flat.
                Assert.AreEqual(HunterLayout.RideHeight, pose.NodePosition[0].Y, 0.12);
            }
            // On the level: every segment at its ride height and Spacing apart, as it always was.
            var flat = new HunterAnimator();
            var level = new HunterPose();
            for (int f = 0; f < 300; f++) flat.Update(body, new HunterAnimInput { Velocity = new Vec3d(0, 0, 1.0), Mode = HunterMode.Run }, Dt, level);
            Assert.AreEqual(0.0, flat.Climbed, 1e-12);
            for (int i = 1; i < level.Nodes; i++)
            {
                Vec3d d = level.NodePosition[i] - level.NodePosition[i - 1];
                Assert.Less(Math.Abs(d.Y), 0.02, "level ground lies level");
                Assert.AreEqual(HunterLayout.Spacing, Math.Sqrt(d.X * d.X + d.Z * d.Z), 0.05, "and its segments are their length apart");
            }
            // Reared on a bank it stands as it does on the level: its head as high over where it rears from.
            var climbing = new HunterAnimator();
            var reared = new HunterPose();
            var levelRear = new HunterAnimator();
            var levelPose = new HunterPose();
            for (int f = 0; f < 360; f++)
            {
                climbing.Update(body, new HunterAnimInput { Velocity = new Vec3d(0, 0.8, 1.0), Mode = HunterMode.Run }, Dt, reared);
                levelRear.Update(body, new HunterAnimInput { Velocity = new Vec3d(0, 0, 1.0), Mode = HunterMode.Run }, Dt, levelPose);
            }
            for (int f = 0; f < 60; f++)
            {
                double t = Math.Min(1.0, f / 45.0);
                climbing.Update(body, new HunterAnimInput { Mode = HunterMode.Rear, T = t }, Dt, reared);
                levelRear.Update(body, new HunterAnimInput { Mode = HunterMode.Rear, T = t }, Dt, levelPose);
            }
            int lifted = Math.Min(body.RearSegs + 1, reared.Nodes - 1);
            double onBank = reared.NodePosition[0].Y - reared.NodePosition[lifted].Y, onLevel = levelPose.NodePosition[0].Y - levelPose.NodePosition[lifted].Y;
            Assert.AreEqual(onLevel, onBank, 0.1, "reared on a bank it stands as tall over its base as on the level");
        }

        /// <summary>The widest a joint between two segments opens: the back end of one from the front end of the next.</summary>
        static double HunterJointGap(HunterPose pose)
        {
            double widest = 0;
            for (int i = 1; i + 1 < pose.Nodes; i++)
            {
                Vec3d backEnd = pose.NodePosition[i] - pose.NodeRotation[i].Rotate(Vec3d.Forward) * (HunterLayout.Spacing * 0.5);
                Vec3d frontEnd = pose.NodePosition[i + 1] + pose.NodeRotation[i + 1].Rotate(Vec3d.Forward) * (HunterLayout.Spacing * 0.5);
                widest = Math.Max(widest, Vec3d.Distance(backEnd, frontEnd));
            }
            return widest;
        }

        // ------------------------------------------------------------------ Ralph loop pass 12's Unity and Deck reviews

        [Test]
        public void AWokenAnimal_LiesWithItsWholeBodyInTheCavesAir_TurnedFromItsSeededFacingIfItMust()
        {
            // The Cave hunter is five and a half metres long and is laid out straight behind its head when it is made; the
            // smallest rooms' floors are about five metres across. Its seeded facing is kept wherever its body fits. Where it
            // fits no way, the lair is the stalker's (CaveField.Build, tried in WhichKindLivesInANetwork_...).
            int lairs = 0, seededFit = 0, fit = 0, stalkers = 0, stalkerFit = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(ChaseSeeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0) continue;
                for (int k = 0; k < 6; k++)
                {
                    var haunt = new CaveHaunt { Room = lair, Kind = CaveKind.Hunter, Seed = seed * 97 + k * 13 + 1 };
                    Vec3d place = CaveField.LieIn(net, haunt, out Vec3d facing, out bool fits);
                    lairs++;
                    // The facing it was always given (the haunt's second number).
                    var random = new SeededRandom(haunt.Seed);
                    random.NextDouble();
                    double facingAngle = random.NextDouble() * Math.PI * 2.0;
                    Vec3d up = place.Normalized;
                    CaveChamber room = net.Chambers[lair];
                    Vec3d seeded = room.Long * Math.Cos(facingAngle) + room.Short * Math.Sin(facingAngle);
                    seeded = (seeded - up * Vec3d.Dot(seeded, up)).Normalized;
                    bool seededFits = CaveField.BodyFits(net, place, up, seeded, CaveField.BodyLength(CaveKind.Hunter), CaveField.BodyHeight(CaveKind.Hunter));
                    if (seededFits)
                    {
                        seededFit++;
                        Assert.Less(Vec3d.Distance(facing, seeded), 1e-9, what + ": where its body fits it faces the way it always did.");
                    }
                    if (!fits)
                    {
                        log.AppendLine($"{what}: lair {lair} seed {haunt.Seed}: no way fits");
                        continue;
                    }
                    fit++;
                    // As the game lays it out (the animator, one frame): no length of its body in the rock.
                    var w = new HunterCave(net, place, facing, place, seed) { Hostile = false };
                    w.Step();
                    Assert.AreEqual(0, w.NodesInRock, $"{what}: lair {lair} seed {haunt.Seed}: laid out with its body in the rock (deepest {w.DeepestNode:0.00} m).");
                    // The stalker in the same lair.
                    haunt.Kind = CaveKind.Stalker;
                    CaveField.LieIn(net, haunt, out _, out bool stalkerFits);
                    stalkers++;
                    if (stalkerFits) stalkerFit++;
                }
            }
            string summary = $"{lairs} wakes: {seededFit} fit as seeded, {fit} after turning ({fit - seededFit} turned), stalkers {stalkerFit} of {stalkers}";
            TestContext.Out.WriteLine(summary);
            TestContext.Out.Write(log.ToString());
            Assert.Greater(lairs, 60);
            Assert.GreaterOrEqual(fit, seededFit);
            Assert.GreaterOrEqual(fit * 100, lairs * 97, "Nearly every lair must have a way its whole body fits.\n" + summary + "\n" + log);
            Assert.AreEqual(stalkers, stalkerFit, "The stalker, two thirds as long, fits in every lair.\n" + summary);
        }

        /// <summary>
        /// Where a line between two points first crosses a network's walls as the game builds them (the colliders: surface
        /// nets, <see cref="CaveNetworkMesher"/>), as a share of the way from <paramref name="a"/>; false if it never does.
        /// </summary>
        static bool CrossesWalls(List<CaveChunk> walls, Vec3d a, Vec3d b, out double first)
        {
            first = double.MaxValue;
            Vec3d d = b - a;
            Vec3d lo = new Vec3d(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z)) - new Vec3d(0.05, 0.05, 0.05);
            Vec3d hi = new Vec3d(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z)) + new Vec3d(0.05, 0.05, 0.05);
            foreach (CaveChunk chunk in walls)
            {
                if (chunk.Max.X < lo.X || chunk.Min.X > hi.X || chunk.Max.Y < lo.Y || chunk.Min.Y > hi.Y || chunk.Max.Z < lo.Z || chunk.Min.Z > hi.Z) continue;
                float[] p = chunk.Shape.Positions;
                int[] tri = chunk.Shape.Triangles;
                for (int q = 0; q < tri.Length; q += 3)
                {
                    int i0 = tri[q] * 3, i1 = tri[q + 1] * 3, i2 = tri[q + 2] * 3;
                    var v0 = new Vec3d(p[i0], p[i0 + 1], p[i0 + 2]);
                    var v1 = new Vec3d(p[i1], p[i1 + 1], p[i1 + 2]);
                    var v2 = new Vec3d(p[i2], p[i2 + 1], p[i2 + 2]);
                    // Moller-Trumbore, either side.
                    Vec3d e1 = v1 - v0, e2 = v2 - v0, h = Vec3d.Cross(d, e2);
                    double det = Vec3d.Dot(e1, h);
                    if (Math.Abs(det) < 1e-12) continue;
                    double inv = 1.0 / det;
                    Vec3d sv = a - v0;
                    double u = inv * Vec3d.Dot(sv, h);
                    if (u < 0.0 || u > 1.0) continue;
                    Vec3d qv = Vec3d.Cross(sv, e1);
                    double v = inv * Vec3d.Dot(d, qv);
                    if (v < 0.0 || u + v > 1.0) continue;
                    double t = inv * Vec3d.Dot(e2, qv);
                    if (t > 0.0 && t < 1.0 && t < first) first = t;
                }
            }
            return first < double.MaxValue;
        }

        [Test]
        public void SomeoneLyingFlat_IsBitten_TheBitesLineEndsOverTheirBack_NeverAtTheFloorUnderThem()
        {
            // Ralph loop pass 12's Unity review: a bite is checked for a wall along a line from its head to a third of a metre
            // under the eye: for someone lying flat (their eye 0.38 m up) that is 3 cm over the floor they lie on, which the
            // walls' own lumps hide, so a bite that came down on them did nothing. Measured against the walls as the game
            // builds them (the colliders the player lies on and the line is cast against): its head come down 0.6 m from
            // their boots on its own level (within its bite's reach), on the network's own floor, its head's point 0.3 m up.
            var stances = new StanceRules();
            int lines = 0, oldBlocked = 0, newBlocked = 0;
            foreach (string id in WithNetworks)
            {
                PlanetTerrain t = World(id, Seeds[0]);
                foreach (CaveNetwork net in Networks(t))
                {
                    List<CaveChunk> walls = CaveNetworkMesher.Build(net, t);
                    for (int room = 0; room < net.Chambers.Count; room++)
                        for (int a = 0; a < 12; a++)
                        {
                            double angle = a * Math.PI / 6.0;
                            Vec3d point = net.RoomFloorPoint(room, angle, 0.45);
                            Vec3d up = point.Normalized;
                            // The floor they lie on: the walls under them.
                            if (!CrossesWalls(walls, point + up * 1.0, point - up * 1.5, out double down)) continue;
                            Vec3d feet = point + up * 1.0 + (point - up * 1.5 - (point + up * 1.0)) * down;
                            CaveChamber c = net.Chambers[room];
                            Vec3d across = c.Long * Math.Cos(angle + 1.0) + c.Short * Math.Sin(angle + 1.0);
                            across = (across - up * Vec3d.Dot(across, up)).Normalized;
                            if (!net.FeetAt(feet + across * 0.6 + up * 0.5, out Vec3d headFloor, 2.5)) continue;
                            if (Math.Abs(Vec3d.Dot(headFloor - feet, up)) > 0.3) continue;
                            Vec3d from = headFloor + up * 0.3;
                            Vec3d eye = feet + up * stances.proneEye;
                            lines++;
                            if (CrossesWalls(walls, from, eye - up * 0.35, out _)) oldBlocked++;
                            if (CrossesWalls(walls, from, feet + up * Math.Max(0.3, Math.Min(1.3, stances.proneEye - 0.35)), out _)) newBlocked++;
                        }
                }
            }
            // Measured, the walls never hid someone lying flat from either line (the floors are smooth at this size): the
            // review's case did not show. The point over their back is kept all the same, so nothing lying on the floor
            // lower than a third of a metre can save someone lying flat, and both lines are held clear here.
            string summary = $"{lines} bites on someone lying flat: the old line crossed the walls {oldBlocked} times, the new {newBlocked}";
            TestContext.Out.WriteLine(summary);
            Assert.Greater(lines, 200);
            Assert.LessOrEqual(newBlocked * 100, lines, "On the walls the game builds, someone lying flat is bitten where its head came down on them.\n" + summary);
            Assert.LessOrEqual(newBlocked, oldBlocked, summary);
            // Both cave creatures check the same point, and standing or crouched it is the chest, as before.
            foreach (string kind in new[] { "Hunter", "Stalker" })
            {
                string file = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Creatures", kind + ".cs"));
                StringAssert.Contains("static Vector3 BitePoint(Transform eye, Vector3 up) => PlayerFeet(eye, up) + up * Mathf.Clamp(CombatWorld.PlayerEyeHeight - 0.35f, 0.3f, 1.3f);", file, kind);
                StringAssert.Contains("chest = BitePoint(eye, transform.up);", file, kind);
                StringAssert.DoesNotContain("chest = eye.position - transform.up * 0.35f", file, kind);
            }
            Assert.AreEqual(1.6 - 0.35, Math.Max(0.3, Math.Min(1.3, 1.6 - 0.35)), 1e-9, "standing: the chest, as before");
            Assert.AreEqual(stances.crouchEye - 0.35, Math.Max(0.3, Math.Min(1.3, stances.crouchEye - 0.35)), 1e-9, "crouched: the chest, as before");
        }

        [Test]
        public void InTheDark_ItSeesSomeoneOnlyFromNearer_TillItHasSpottedThem_ThenAsFarAsEver()
        {
            // Ralph loop pass 12's Unity review: its sight shrank in the dark on every look, mid-chase too, so someone it was
            // after was lost at 14 m in a dark lair. As the soldiers (MannequinCombat.SightRange): once spotted, hunted.
            const double dark = 0.35;
            var rules = new HunterRules();
            int judgedSpotted = 0, judgedFresh = 0, tried = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(ChaseSeeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                Vec3d facing = net.Chambers[lair].Long;
                var probe = new HunterCave(net, start, facing, start, seed);
                Vec3d eye0 = probe.ToWorld(new Vec3d(0, HunterLayout.RideHeight + 0.15, 0));
                // Someone in plain view between 16 and 36 m off (seen in the light, not in the dark), and someone 5 m in front.
                Vec3d far = start;
                bool found = false;
                for (int r = 0; r < net.Chambers.Count && !found; r++)
                    for (int a = 0; a < 12 && !found; a++)
                        for (int f = 0; f < 2 && !found; f++)
                        {
                            if (!net.FeetAt(net.RoomFloorPoint(r, a * Math.PI / 6.0, f == 0 ? 0.3 : 0.7), out Vec3d p, 3.0)) continue;
                            double d = Vec3d.Distance(p, start);
                            if (d < rules.sightRange * dark + 2.0 || d > rules.sightRange - 4.0) continue;
                            if (!CaveField.Sees(net, eye0, p + p.Normalized * 1.6, rules.sightRange)) continue;
                            far = p;
                            found = true;
                        }
                Vec3d up = start.Normalized;
                Vec3d ahead = (facing - up * Vec3d.Dot(facing, up)).Normalized;
                if (!found || !net.FeetAt(start + ahead * 5.0 + up * 0.5, out Vec3d near, 2.5)) continue;
                if (!CaveField.Sees(net, eye0, near + near.Normalized * 1.6, rules.sightRange * dark)) continue;
                tried++;

                // Never spotted: from out there, in the dark, it never sees them.
                var fresh = new HunterCave(net, start, facing, far, seed) { SeenFrom = dark };
                for (double t = 0; t < 3.0; t += Dt)
                {
                    Vec3d eye = fresh.HeadEye;
                    int looks = fresh.Looks;
                    fresh.Step();
                    if (fresh.Looks == looks) continue;
                    bool inLight = CaveField.Sees(net, eye, fresh.PlayerEye, rules.sightRange);
                    bool inDark = CaveField.Sees(net, eye, fresh.PlayerEye, rules.sightRange * dark);
                    if (!inLight || inDark) continue;
                    judgedFresh++;
                    Assert.IsFalse(fresh.Sees, what + ": in the dark it saw someone it had never spotted from out of its dark sight.");
                }
                // Spotted close by, then off they go: it keeps them in sight as far as in the light.
                var w = new HunterCave(net, start, facing, near, seed) { SeenFrom = dark };
                for (double t = 0; t < 1.0 && w.SeenFrames == 0; t += Dt) w.Step();
                Assert.Greater(w.SeenFrames, 0, what + ": someone 5 m in front of it, seen even in the dark.");
                w.PlayerFeet = far;
                int judged = 0;
                for (double t = 0; t < 4.0 && w.Bites == 0; t += Dt)
                {
                    Vec3d eye = w.HeadEye;
                    int looks = w.Looks;
                    w.Step();
                    if (w.Looks == looks) continue;
                    bool inLight = CaveField.Sees(net, eye, w.PlayerEye, rules.sightRange);
                    bool inDark = CaveField.Sees(net, eye, w.PlayerEye, rules.sightRange * dark);
                    if (!inLight || inDark) continue;
                    judged++;
                    Assert.IsTrue(w.Sees, what + ": once it had spotted them, the dark hid them from it again.");
                }
                judgedSpotted += judged;
                log.AppendLine($"{what}: someone {Vec3d.Distance(far, start):0.0} m off: {judged} looks beyond its dark sight after spotting them, all seeing them");
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 5, "Too few lairs with someone in plain view far off.\n" + log);
            Assert.Greater(judgedFresh, 10, "Too few looks at someone beyond its dark sight it had never spotted.\n" + log);
            Assert.Greater(judgedSpotted, 10, "Too few looks at someone beyond its dark sight it had spotted.\n" + log);
            // The game's own look.
            string hunter = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Creatures", "Hunter.cs"));
            StringAssert.Contains("float range = _rules.sightRange * (cave != null && _camp.AfterPlayer && Brain.Spotted ? 1f : CombatWorld.PlayerSeenFrom);", hunter);
        }

        [Test]
        public void WithItsPlansPutOff_ItNeverHeadsStraightForAPlaceItsPlanNeverLookedAt()
        {
            // Ralph loop pass 12's Unity review: with no plan free on a frame (two a frame for every walker in every cave), the
            // old plan is handed back, and a straight one let it head for where the player is now however far they had gone
            // since. Someone runs off from in front of it to another room, and half its plans are put off (a camp in the
            // same cave using them).
            int chases = 0, staleOld = 0, staleNew = 0, bitOld = 0, bitNew = 0, refusedOld = 0, refusedNew = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                if (!FarthestRoom(net, lair, start, out Vec3d goal)) continue;
                Vec3d facing = net.Chambers[lair].Long;
                Vec3d up = start.Normalized;
                Vec3d ahead = (facing - up * Vec3d.Dot(facing, up)).Normalized;
                if (!net.FeetAt(start + ahead * 5.0 + up * 0.5, out Vec3d near, 2.5)) continue;
                chases++;
                foreach (bool old in new[] { true, false })
                {
                    var w = new HunterCave(net, start, facing, near, seed) { PlansPutOff = 0.5, OldStraight = old };
                    Vec3d player = near, step = near;
                    double stepAt = -10.0;
                    for (double t = 0; t < 30.0 && w.Bites == 0; t += Dt)
                    {
                        // They run along the passages at 4.5 m/s, their way planned twice a second.
                        if (t - stepAt >= 0.5 || Vec3d.Distance(step, player) < 0.5)
                        {
                            step = net.NextStep(player, goal);
                            stepAt = t;
                        }
                        Vec3d to = step - player;
                        Vec3d pu = player.Normalized;
                        to -= pu * Vec3d.Dot(to, pu);
                        if (to.Magnitude > 1e-6) player += to.Normalized * Math.Min(to.Magnitude, 4.5 * Dt);
                        if (net.FeetAt(player + pu * 0.5, out Vec3d floor, 2.5)) player = floor;
                        w.PlayerFeet = player;
                        w.Step();
                    }
                    if (old) { staleOld += w.StalePlansUsed; refusedOld += w.Refusals; if (w.Bites > 0) bitOld++; }
                    else { staleNew += w.StalePlansUsed; refusedNew += w.Refusals; if (w.Bites > 0) bitNew++; }
                    Assert.IsFalse(w.InRock, what);
                }
            }
            string summary = $"{chases} chases with half the plans put off: the old rule headed for a place on a stale plan {staleOld} frames, bit {bitOld}, "
                             + $"{refusedOld} steps refused; the new {staleNew} frames, bit {bitNew}, {refusedNew} steps refused";
            TestContext.Out.WriteLine(summary);
            Assert.Greater(chases, 10);
            Assert.Greater(staleOld, 0, "The old rule must show the fault, or this test proves nothing.\n" + summary);
            Assert.AreEqual(0, staleNew, summary);
            Assert.GreaterOrEqual(bitNew, bitOld - 1, "It must catch them as often as it did.\n" + summary);
            string footing = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Enemies", "CaveFooting.cs"));
            StringAssert.Contains("&& Time.time - _routeAt[0] < 1f && (_askedTo - _routeTo[0]).sqrMagnitude < 4f;", footing);
            StringAssert.Contains("_askedTo = toHere;", footing);
        }

        [Test]
        public void WithNobodyToHunt_ItForgetsThem_NeverRearingAtItsOwnFeet()
        {
            // Ralph loop pass 12's Unity review (the practice range's hold fire, or no player): the game hands it no player, so
            // where they are reads as its own feet; an alert still running had it rear at them, with its sounds.
            var rules = new HunterRules();
            var body = new HunterBody(rules.hp);
            var nobody = new HunterSenses();
            var old = new HunterBrain(rules, 1);
            old.Alert();
            bool reared = false;
            for (int i = 0; i < 120; i++) reared |= old.Think(body, nobody, Dt).Mode == HunterMode.Rear;
            Assert.IsTrue(reared, "without the calm it reared at its own feet: this test would prove nothing");
            var brain = new HunterBrain(rules, 1);
            brain.Alert();
            for (int i = 0; i < 600; i++)
            {
                // As Hunter.Update: with nobody to hunt it is calmed every frame.
                brain.Calm(double.PositiveInfinity);
                Assert.AreNotEqual(HunterMode.Rear, brain.Think(body, nobody, Dt).Mode);
            }
            Assert.IsFalse(brain.Alerted);
            Assert.IsFalse(brain.AfterPrey);
        }

        [Test]
        public void ItsCall_ComesOnceAsItSeesThePlayerAfresh_AndAgainOnlyOnceTheyHaveBeenOutOfSightThreeSeconds()
        {
            // Its looks come four times a second; in sight all the while, it calls once however long that lasts.
            var call = new SpotCall();
            int calls = 0;
            for (int look = 0; look < 4 * 60; look++) if (call.Step(true, look * 0.25)) calls++;
            Assert.AreEqual(1, calls, "a minute in sight: one call");
            // Out of sight for under three seconds and back: no call; for three: a call.
            double now = 60.0;
            Assert.IsFalse(call.Step(false, now));
            Assert.IsFalse(call.Step(true, 59.75 + SpotCall.After - 0.25), "back in sight within three seconds: no call");
            Assert.IsTrue(call.Step(true, 59.75 + SpotCall.After - 0.25 + SpotCall.After), "back after three seconds unseen: a call");
            // Never while it does not see them (or is after a soldier: the game passes false then).
            var other = new SpotCall();
            for (int look = 0; look < 40; look++) Assert.IsFalse(other.Step(false, look * 0.25));
            Assert.IsTrue(other.Step(true, 10.0), "the first sight of them calls");
        }

        [Test]
        public void SeeingSomeoneAcrossItsRoom_ItCallsOnce_BeforeItRears()
        {
            int tried = 0;
            var gaps = new List<double>();
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                if (!net.FeetAt(net.RoomFloorPoint(lair, 1.1, 0.75), out Vec3d across, 3.0) || Vec3d.Distance(across, start) <= 3.0) continue;
                var probe = new HunterCave(net, start, across - start, across);
                if (!CaveField.Sees(net, probe.ToWorld(new Vec3d(0, HunterLayout.RideHeight + 0.15, 0)), across + across.Normalized * 1.6, probe.Rules.sightRange)) continue;
                tried++;
                var w = new HunterCave(net, start, across - start, across, seed);
                for (double t = 0; t < 20.0 && w.Landings == 0; t += Dt) w.Step();
                log.AppendLine($"{what}: across its room {Vec3d.Distance(start, across):0.0} m: {w.Calls} calls, the first at {w.FirstCallAt:0.00} s, its first rear at {w.FirstRearAt:0.00} s");
                Assert.AreEqual(1, w.Calls, what + ": one call for one sighting.\n" + log);
                Assert.Greater(w.FirstRearAt, w.FirstCallAt, what + ": its call comes before its warning.\n" + log);
                gaps.Add(w.FirstRearAt - w.FirstCallAt);
            }
            gaps.Sort();
            TestContext.Out.Write(log.ToString());
            TestContext.Out.WriteLine($"call to rear: soonest {gaps[0]:0.00} s, middle {gaps[gaps.Count / 2]:0.00} s");
            Assert.Greater(tried, 5, "Too few lairs with someone in plain view across them.");
        }

        [Test]
        public void TheReviewsFixes_AreWiredIntoTheGame()
        {
            string Runtime(string folder, string file) => System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), folder, file));
            string hunter = Runtime("Creatures", "Hunter.cs");
            // With nobody in its cave it lies still, posed five times a second from half a second in.
            StringAssert.Contains("senses.Elsewhere = cave != null && !_sees && (!hostile || _playerFoot == CaveFoot.OutOfCave);", hunter);
            StringAssert.Contains("bool posed = _restedFor < (senses.Elsewhere ? 0.5f : 3f) || _unposed >= 0.2f;", hunter);
            // It gives up its place only while it lies still after nobody, as the stalker does.
            StringAssert.Contains("public bool Idle => Alive && Brain != null && Brain.Mode == HunterMode.Run && !Brain.AfterPrey && Brain.Resting && _camp.Person == null;", hunter);
            // Its sight through the rock never on the frame of its look for the camps' soldiers, nor on the frame of its look at where the player stands.
            StringAssert.Contains("if (Time.time >= _nextLook && !_camp.LooksNow(Time.time))", hunter);
            StringAssert.Contains("_footAt = Time.time + FootAfterLook;", hunter);
            StringAssert.Contains("if (!(_footDue && Time.time >= _footAt) && Time.time - _footLookedAt < 0.3f) return _playerFoot;", hunter);
            string camps = Runtime("Creatures", "CampFight.cs");
            // (Pass 15: nor while it gives the camps up for a while, which only the Ambusher does.)
            StringAssert.Contains("public bool LooksNow(float now) => InPlay && now >= RestUntil && now >= _nextLook;", camps);
            // Nobody to hunt: calmed.
            StringAssert.Contains("Brain.Calm(double.PositiveInfinity);", hunter);
            // Its hitboxes synced near the player on a frame it changed, as the stalker's.
            StringAssert.Contains("|| changed && near != null && (near.position - transform.position).sqrMagnitude < 900f) Physics.SyncTransforms();", hunter);
            // Nothing written for a creature asked to do nothing.
            string ground = Runtime("Creatures", "CaveGround.cs");
            int idle = ground.IndexOf("if (turnRate == 0.0 && velocity.sqrMagnitude <= 1e-12f) return Vector3.zero;", StringComparison.Ordinal);
            int write = ground.IndexOf("me.rotation = facing;", StringComparison.Ordinal);
            Assert.Greater(idle, 0);
            Assert.Greater(write, idle, "the early way out comes before anything is written");
            // Every line it tries for a strike or a run back is counted in the Profiler.
            StringAssert.Contains("using (LineMarker.Auto())", ground);
            StringAssert.Contains("new Unity.Profiling.ProfilerMarker(\"OA.Cave.Line\")", ground);
            // A full slot with nobody to give way builds nothing for the new lair; a woken body lies where it fits.
            string caves = Runtime("Creatures", "CaveCreatures.cs");
            int giveWay = caves.IndexOf("idle = GiveWay(body, here, at, eye, Mathf.Sqrt(nearest), rules);", StringComparison.Ordinal);
            int footing = caves.IndexOf("var footing = new CaveFooting(world, surface, network, haunt.Room) { OneWalker = true };", StringComparison.Ordinal);
            Assert.Greater(giveWay, 0);
            Assert.Greater(footing, giveWay, "the slot is asked about before anything is built for the new lair");
            StringAssert.Contains("Vec3d at = CaveField.LieIn(network, haunt, out Vec3d way, out _);", caves);
            // In a cave each body lies on the very ground its head went over (the rule tests above: never in the rock).
            StringAssert.Contains("FollowPath = _footing is CaveFooting };", hunter);
            StringAssert.Contains("FollowPath = _footing is CaveFooting };", Runtime("Creatures", "Stalker.cs"));
            // Its call as it sees the player afresh, only while it is after them; counted by the playtest log.
            StringAssert.Contains("if (_spot.Step(hostile && person == null && _sees, Time.time))", hunter);
            StringAssert.Contains("Audio.AudioDirector.Play(SpotSound, head);", hunter);
            StringAssert.Contains("const string SpotSound = \"creature.hunter.spot\";", hunter);
            StringAssert.Contains("Playtest.PlaytestHooks.Spotted(this, Vector3.Distance(head, eye.position));", hunter);
        }
    }
}
