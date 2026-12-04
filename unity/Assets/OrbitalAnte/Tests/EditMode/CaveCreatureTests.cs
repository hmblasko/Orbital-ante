using System;
using System.Collections.Generic;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Planets;
using OrbitalAnte.Space;
using OrbitalAnte.Spacewalk;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The creatures of the cave networks (Ralph loop pass 11, gap 13): the Blind stalker's lair, how many are lived in at
    /// each ante, the rock between an eye and a room, its step on a network's own floor, and the stalker finding its way
    /// along real networks' passages, up and down their banks, to someone it hears in the next room, and biting them.
    /// </summary>
    public partial class CaveCreatureTests
    {
        const double Dt = 1.0 / 60.0;
        static readonly int[] Seeds = { 4242, 7, 1999 };
        /// <summary>More seeds for the chase: six give 38 walks between a lair and its next rooms.</summary>
        static readonly int[] ChaseSeeds = { 4242, 7, 1999, 31, 555, 90210 };
        static readonly string[] WithNetworks = { "Earth", "Moon", "Mars", "Ganymede" };
        static Dictionary<string, BodySpec> _bodies;
        static List<PlanetProfile> _profiles;
        static readonly Dictionary<string, PlanetTerrain> _worlds = new Dictionary<string, PlanetTerrain>();

        [OneTimeSetUp]
        public void Load()
        {
            _profiles = PlanetProfiles.Defaults();
            _bodies = new Dictionary<string, BodySpec>();
            foreach (BodySpec b in SolarSystemDefaults.Bodies()) _bodies[b.id] = b;
        }

        static PlanetTerrain World(string id, int seed)
        {
            string key = id + "/" + seed;
            if (_worlds.TryGetValue(key, out PlanetTerrain t)) return t;
            PlanetProfile p = _profiles.Find(x => x.bodyId == id);
            t = new PlanetTerrain(p, id, _bodies[id].radius, seed);
            _worlds[key] = t;
            return t;
        }

        static List<CaveNetwork> Networks(PlanetTerrain t)
        {
            var list = new List<CaveNetwork>();
            foreach (Cave c in t.Caves) if (c.Network != null) list.Add(c.Network);
            return list;
        }

        /// <summary>Every network of the worlds that have them, with a seed of its own for its lair.</summary>
        static IEnumerable<(string what, CaveNetwork net, int seed)> AllNetworks(params int[] seeds)
        {
            foreach (int seed in seeds)
                foreach (string id in WithNetworks)
                {
                    List<CaveNetwork> nets = Networks(World(id, seed));
                    for (int n = 0; n < nets.Count; n++) yield return (id + " seed " + seed + " network " + n, nets[n], seed + n * 7919);
                }
        }

        // ------------------------------------------------------------------ where it lives

        [Test]
        public void ItsLair_IsADarkRoomOfItsOwn_TheDeepestThereIs()
        {
            int lairs = 0;
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int room = CaveField.PickRoom(net, seed);
                if (room < 0)
                {
                    for (int r = 0; r < net.Chambers.Count; r++) Assert.IsFalse(CaveField.Lair(net, r), what + ": a free room was left without its animal.");
                    continue;
                }
                lairs++;
                CaveChamber c = net.Chambers[room];
                Assert.IsFalse(c.Camp, what + ": it lives in a camp's room, and would be fighting the camp before the player came.");
                Assert.IsFalse(c.Skylight, what + ": it lives in the dark, never under a skylight.");
                Assert.IsFalse(CaveField.IsEntranceRoom(net, room), what + ": a way in opens into its room.");
                for (int r = 0; r < net.Chambers.Count; r++)
                    if (CaveField.Lair(net, r)) Assert.LessOrEqual(net.Chambers[r].Tier, c.Tier, what + ": a deeper free room was passed over.");
                Assert.AreEqual(room, CaveField.PickRoom(net, seed), what + ": the same seed must give the same room.");
            }
            Assert.Greater(lairs, 6, "Most networks should have a room for it.");
        }

        [Test]
        public void TheHaunts_AreOnePerNetwork_FromTheWorldsOwnStream_AndTheSameWhateverTheOthersHold()
        {
            var rules = new CaveFieldRules();
            foreach (string id in WithNetworks)
            {
                List<CaveNetwork> nets = Networks(World(id, Seeds[0]));
                List<CaveHaunt> a = CaveField.Build(rules, new SeededRandom(99), nets);
                List<CaveHaunt> b = CaveField.Build(rules, new SeededRandom(99), nets);
                Assert.AreEqual(a.Count, b.Count);
                var seen = new HashSet<int>();
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a[i].Network, b[i].Network);
                    Assert.AreEqual(a[i].Room, b[i].Room);
                    Assert.AreEqual(a[i].Lot, b[i].Lot);
                    Assert.IsTrue(seen.Add(a[i].Network), id + ": two animals in one network.");
                    Assert.IsTrue(CaveField.Lair(nets[a[i].Network], a[i].Room));
                    Assert.That(a[i].Lot, Is.InRange(0.0, 1.0));
                }
                // Without the first network the others keep their rooms: one seed is drawn for every network.
                if (nets.Count < 2) continue;
                var lessOne = new List<CaveNetwork>(nets);
                lessOne[0] = null;
                foreach (CaveHaunt h in CaveField.Build(rules, new SeededRandom(99), lessOne))
                    foreach (CaveHaunt full in a)
                        if (full.Network == h.Network) Assert.AreEqual(full.Room, h.Room, id + ": a network's lair moved because another network changed.");
            }
            var off = new CaveFieldRules { creaturesInCaves = false };
            Assert.AreEqual(0, CaveField.Build(off, new SeededRandom(1), Networks(World("Mars", Seeds[0]))).Count, "Unticked, the caves are left to the camps.");
        }

        [Test]
        public void MoreAreLivedIn_EachAnte_AndOnceLivedIn_Always()
        {
            var rules = new CaveFieldRules();
            Assert.AreEqual(0.0, CaveField.ShareAt(rules, 0));
            Assert.AreEqual(rules.firstAnteShare, CaveField.ShareAt(rules, 1), 1e-6);
            Assert.AreEqual(1.0, CaveField.ShareAt(rules, rules.allFromAnte), 1e-9);
            Assert.AreEqual(LandField.AnteShare(rules.firstAnteShare, rules.allFromAnte, 2), CaveField.ShareAt(rules, 2), 1e-12, "The caves fill by the land's rule.");
            var land = new LandFieldRules();
            Assert.AreEqual(LandField.AnteShare(land.firstAnteShare, land.allFromAnte, 2), LandField.ShareAt(land, 2), 1e-12, "The land's own share is unchanged.");
            int livedInAtFirst = 0, haunts = 0;
            var random = new SeededRandom(1234);
            for (int i = 0; i < 400; i++)
            {
                var haunt = new CaveHaunt { Lot = LandField.LotOf(random.Next()) };
                haunts++;
                if (CaveField.Inhabited(rules, haunt, 1)) livedInAtFirst++;
                bool was = false;
                for (int ante = 1; ante <= 6; ante++)
                {
                    bool now = CaveField.Inhabited(rules, haunt, ante);
                    Assert.IsTrue(!was || now, "A lair lived in at one ante is lived in at every later one.");
                    was = now;
                }
                Assert.IsTrue(was, "Every lair is lived in by ante " + rules.allFromAnte + ".");
            }
            Assert.That(livedInAtFirst / (double)haunts, Is.InRange(0.35, 0.65), "About half are lived in at the first ante.");
        }

        [Test]
        public void SomeoneInItsRoom_SeesIt_SomeoneOnTheGroundAbove_DoesNot()
        {
            int rooms = 0;
            foreach ((string what, CaveNetwork net, int _) in AllNetworks(Seeds[0]))
                for (int r = 0; r < net.Chambers.Count; r++)
                {
                    CaveChamber c = net.Chambers[r];
                    Vec3d eye = c.Floor + c.Up * 1.6 + c.Long * (c.FloorReach(c.Long) * 0.4);
                    if (net.Air(eye) > -0.3) continue;   // a pillar or a low roof there
                    rooms++;
                    Assert.IsTrue(CaveField.InView(net, eye, r), what + " room " + r + ": someone standing in the room does not see its middle.");
                    // A room under a skylight is open to the sky: seen from above, rightly. No lair is under one.
                    if (c.Skylight) continue;
                    Vec3d above = c.Up * (c.Centre.Magnitude + c.Height + 30.0);
                    Assert.IsFalse(CaveField.InView(net, above, r), what + " room " + r + ": seen through its roof.");
                    Assert.IsTrue(CaveField.RockBetween(net, above, c.Floor + c.Up), what + " room " + r + ": out of the cave must count as rock.");
                }
            Assert.Greater(rooms, 20);
            Assert.IsTrue(CaveField.RockBetween(null, Vec3d.Zero, Vec3d.Up), "No network: nothing is seen.");
        }

        [Test]
        public void EveryCaveClaim_IsItsOwn()
        {
            var claims = new HashSet<string>();
            foreach (string id in WithNetworks)
                for (int n = 0; n < 4; n++)
                {
                    Assert.IsTrue(claims.Add(Tasks.TaskIds.CaveCreature(id, n)));
                    Assert.IsTrue(claims.Add(Tasks.TaskIds.LandCreature(id, n)), "A cave creature's claim must never be a land creature's.");
                    Assert.IsTrue(Tasks.TaskIds.CaveCreature(id, n).StartsWith("creature:"), "Paid as a creature (the playtest log matches the prefix).");
                }
        }

        // ------------------------------------------------------------------ its step on the network's floor

        [Test]
        public void ItsStep_KeepsToTheFloor_StopsAtWalls_AndNeverGoesDownAShaft()
        {
            int walls = 0, shafts = 0, floors = 0;
            double steepest = new CaveFieldRules().steepest;
            foreach ((string what, CaveNetwork net, int _) in AllNetworks(Seeds[0]))
            {
                for (int r = 0; r < net.Chambers.Count; r++)
                {
                    CaveChamber c = net.Chambers[r];
                    if (!net.FeetAt(c.Floor, out Vec3d middle, 3.0)) continue;
                    // A small step across a room's floor is taken and stays on it.
                    Vec3d up = middle.Normalized, along = (c.Long - up * Vec3d.Dot(c.Long, up)).Normalized;
                    Assert.AreEqual(CaveStepResult.Taken, CaveStep.Try(net, middle, along * 0.1, steepest, out Vec3d floor), what + " room " + r);
                    Assert.Less(net.Air(floor + up * 0.3), 0.0, what + ": its feet were put in the rock.");
                    Assert.Less(Math.Abs(Vec3d.Dot(floor - middle, up)), 0.2, what + ": a room's floor is level.");
                    floors++;
                    // Walked straight at the room's wall, it is stopped before its head goes into the rock.
                    Vec3d at = middle;
                    CaveStepResult result = CaveStepResult.Taken;
                    for (int i = 0; i < 400 && result == CaveStepResult.Taken; i++)
                    {
                        result = CaveStep.Try(net, at, along * 0.1, steepest, out Vec3d next);
                        if (result != CaveStepResult.Taken) break;
                        Assert.Less(net.Air(next + next.Normalized * 0.3), 0.0, what + " room " + r + ": walked into the rock.");
                        at = next;
                    }
                    Assert.AreNotEqual(CaveStepResult.Taken, result, what + " room " + r + ": walked on for 40 m.");
                    if (result == CaveStepResult.Wall) walls++;
                }
                // At the top of a shaft between levels, walking out over it is never taken down it.
                foreach (CaveTunnel t in net.Tunnels)
                {
                    if (!t.Shaft || t.Entrance) continue;
                    bool fromIsTop = net.Chambers[t.From].Floor.Magnitude > net.Chambers[t.To].Floor.Magnitude;
                    CaveChamber top = net.Chambers[fromIsTop ? t.From : t.To], bottom = net.Chambers[fromIsTop ? t.To : t.From];
                    Vec3d up = top.Floor.Normalized, down = bottom.Floor - top.Floor;
                    Vec3d level = (down - up * Vec3d.Dot(down, up)).Normalized;
                    if (!net.FeetAt(top.Floor, out Vec3d at, 3.0)) continue;
                    double start = at.Magnitude;
                    for (int i = 0; i < 300; i++)
                    {
                        if (CaveStep.Try(net, at, level * 0.1, steepest, out Vec3d next) != CaveStepResult.Taken) break;
                        at = next;
                    }
                    Assert.Greater(at.Magnitude, start - 2.0, what + ": it went down a shaft between levels.");
                    shafts++;
                }
            }
            TestContext.Out.WriteLine($"{floors} rooms walked across, {walls} stopped by the wall, {shafts} shafts not taken");
            Assert.Greater(floors, 20);
            Assert.Greater(walls, floors / 2, "Mostly a room's wall is what stops it.");
        }

        // ------------------------------------------------------------------ finding its way along the passages

        /// <summary>One of the camps' soldiers in a cave, to a stalker's ears and jaws (Ralph loop pass 13).</summary>
        sealed class Soldier
        {
            public int Id;
            /// <summary>Where their boots are (the network's body's space).</summary>
            public Vec3d Feet;
            /// <summary>When they last fired, on the stalker's clock (long ago for never).</summary>
            public double LastShot = -1000.0;
            /// <summary>Alive and able to fight (the game's <c>CampFight.Fighter</c>).</summary>
            public bool Fighting = true;
            /// <summary>Times its jaws shut on them.</summary>
            public int Bitten;
            /// <summary>The middle of their body, where its ears measure them from (the game's <c>CampFight.ChestOf</c>).</summary>
            public Vec3d Chest => Feet + Feet.Normalized * 1.15;
        }

        /// <summary>
        /// A Blind stalker on a real network, moved as the game moves it (<c>Stalker.MoveInCave</c>, through
        /// <see cref="CaveStep"/>): upright to its world, its places kept on the network's floor (<c>Stalker.CaveGround</c>),
        /// its way found along the passages (<see cref="CaveNetwork.NextStep"/>, planned again as the game's footing does for
        /// a lone walker, <see cref="Enemies.CaveFooting.OneWalker"/>), the whole network its range (<see cref="CaveFieldRules.roam"/>
        /// 0), hearing only someone in the cave, told when the player is somewhere it cannot follow four times a second, and its
        /// pay judged as the game's <c>Stalker.Watch</c> judges it.
        /// </summary>
        sealed class CaveWorld : ICaveGround
        {
            public readonly CaveNetwork Net;
            public readonly StalkerRules Rules = new StalkerRules();
            public readonly StalkerBody Body;
            public readonly StalkerBrain Brain;
            public readonly StalkerAnimator Animator = new StalkerAnimator();
            public readonly StalkerPose Pose = new StalkerPose();
            public Vec3d At, Forward, Home, PlayerFeet;
            public double Noise = 2.2, Steepest = new CaveFieldRules().steepest;
            public bool Blocked, Hostile = true, InRock, LeftTheCave, Away;
            /// <summary>Where the player's boots are, to it (<see cref="CaveStep.FootOf"/>); and whether their jets hold them up (the game's <c>CombatWorld.PlayerOnJets</c>).</summary>
            public CaveFoot Foot;
            public bool OnJets = true;
            public int Refusals, Steps, Bites, Snaps;
            /// <summary>Frames times lengths of its body (past the head) drawn more than 10 cm into the rock, and the deepest.</summary>
            public int NodeFrames, NodesInRock;
            /// <summary>Whether its body lies on the ground its head went over (<c>Stalker</c> in a cave), as the game draws it.</summary>
            public bool FollowPath = true;
            public double DeepestNode = double.NegativeInfinity;
            public readonly int[] Why = new int[4];
            public StalkerOrders Last;
            /// <summary>Whether a kill would pay (<c>Stalker.InReach</c>).</summary>
            public readonly LandReach Reach = new LandReach();
            Vec3d _routeTo, _routeStep, _routeFrom;
            double _routeAt = -10.0, _awayAt = -10.0, _thwartedAt = -10.0, _time;

            /// <summary>Seconds since it was laid down: a soldier's shots are stamped on this clock (the game's Time.time).</summary>
            public double Time => _time;
            /// <summary>
            /// The camps' soldiers in its cave (Ralph loop pass 13). With none, nothing below runs and every older test is as it
            /// was. With some, whom it goes for is worked out as the game's <c>Stalker.Update</c> and its <c>CampSide</c> do it
            /// by ear: a look four times a second at the soldiers it hears (<see cref="CampEar"/>), <see cref="Quarry"/> on the
            /// nearest of them against the player it hears (its brain's own <see cref="StalkerBrain.Hears"/>), and its senses
            /// on the soldier it is after, as loud as a shot while their last one is heard.
            /// </summary>
            public readonly List<Soldier> Soldiers = new List<Soldier>();
            public readonly Quarry Quarry = new Quarry();
            public readonly CampFightRules CampRules = new CampFightRules();
            public readonly CampEar Ear = new CampEar
            {
                SoldierNoise = new CaveFieldRules().soldierNoise, ShotNoise = new StanceRules().shotHeard, LoudFor = new StanceRules().shotLoudFor,
                Memory = new CaveFieldRules().soldierMemory,
            };
            /// <summary>The soldier it is after now (null: the player); its turns to soldiers and back; its jaws shutting on the player.</summary>
            public Soldier Person;
            public int TurnsToSoldiers, TurnsBack, PlayerBitten;
            /// <summary>Its turns to a soldier by ear that left the player (<see cref="CampEar.Lured"/>), as the game counts them.</summary>
            public int Lures;
            /// <summary>Frames it took a new place while after a soldier (its gills kick, and since pass 13's design review it is silent), and while after the player (its click).</summary>
            public int SilentTakes, Clicks;
            /// <summary>Whether the player touching it is whom it is after whatever its hold or grudge (pass 13's design review); false is the rule before it.</summary>
            public bool Touch = true;
            Soldier _nearest;
            double _nearestDistance, _nextLook, _personHeardAt = -1000.0, _playerSensedAt = -1000.0;
            bool _currentValid, _hearsPerson;

            public CaveWorld(CaveNetwork net, Vec3d at, Vec3d facing, Vec3d player)
            {
                Net = net;
                Body = new StalkerBody(Rules.hp);
                Brain = new StalkerBrain(Rules) { Ground = this, Roam = double.PositiveInfinity };
                At = at;
                Home = at;
                Vec3d up = at.Normalized;
                Forward = (facing - up * Vec3d.Dot(facing, up)).Normalized;
                PlayerFeet = player;
            }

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
                if (_time - _routeAt >= 1.0 || reached || moved)
                {
                    // As CaveFooting.TowardAlone: a fresh plan that turns it back while it gains on its step is not taken.
                    Vec3d step = Net.NextStep(At, to);
                    bool planned = _routeAt > -10.0;
                    if (!planned || reached || moved || !CaveStep.KeepsStep(At, _routeFrom, _routeStep, step)) _routeStep = step;
                    _routeAt = _time;
                    _routeTo = to;
                    _routeFrom = At;
                }
                // As CaveFooting.StraightThere (Ralph loop pass 12): nothing between when it was planned, the place as it is now.
                return ToLocal((_routeStep - _routeTo).Magnitude < 1e-6 ? to : _routeStep);
            }

            public bool Straight(Vec3d place) => CaveStep.LungeClear(Net, At, ToWorld(place), Steepest, 1.2);

            public StalkerOrders Step()
            {
                // Somewhere it cannot follow (out of the cave, held up off its floor): looked at four times a second.
                if (_time - _awayAt >= 0.25)
                {
                    _awayAt = _time;
                    Foot = CaveStep.FootOf(Net, PlayerFeet, 1.2);
                    Away = Foot != CaveFoot.OnFloor;
                }
                var senses = new StalkerSenses
                {
                    Hostile = Hostile, Player = ToLocal(PlayerFeet), Noise = CaveStep.InCave(Net, PlayerFeet) ? Noise : 0.0,
                    Home = ToLocal(Home), North = Vec3d.Forward, Blocked = Blocked, Aloft = Away,
                };
                if (Soldiers.Count > 0 && Hostile) senses = ByEar(senses);
                StalkerOrders orders = Brain.Think(Body, senses, Dt);
                Vec3d was = At;
                Vec3d moved = Move(orders);
                Animator.Update(Body, new StalkerAnimInput { Velocity = moved * (1.0 / Dt), TurnRate = orders.TurnRate, Mode = orders.Mode, T = orders.T, HasPlace = orders.HasPlace, Place = orders.Place, Aware = orders.Aware, Took = orders.Took, FollowPath = FollowPath }, Dt, Pose);
                // Every length of its body, not only its head (Ralph loop pass 12's Unity review, for the hunter).
                for (int i = 1; i < StalkerLayout.Nodes; i++)
                {
                    double air = Net.Air(ToWorld(Pose.NodePosition[i]));
                    NodeFrames++;
                    if (air > DeepestNode) DeepestNode = air;
                    if (air >= 0.1) NodesInRock++;
                }
                Judge(At - was);
                if (orders.Snap)
                {
                    Snaps++;
                    // As the game's Snap: whoever stands in its jaws as they shut, after its move, whomever it was after.
                    if (Hostile && Brain.BiteHits(ToLocal(PlayerFeet))) PlayerBitten++;
                    foreach (Soldier c in Soldiers)
                        if (c.Fighting && Brain.BiteHits(ToLocal(c.Feet))) c.Bitten++;
                }
                if (orders.Bite > 0.0) Bites++;
                // The game's click (Stalker.Update): only for a place of the player's; after a soldier its gills kick silently.
                if (orders.Took && orders.Mode != StalkerMode.Still)
                {
                    if (Person == null) Clicks++;
                    else SilentTakes++;
                }
                // Its body's middle in the rock (more than a stone spike's needle tip brushing its belly): in a wall.
                if (Net.Air(At + Up * 0.3) >= 0.1) InRock = true;
                if (!CaveStep.InCave(Net, At)) LeftTheCave = true;
                _time += Dt;
                Last = orders;
                return orders;
            }

            /// <summary>
            /// The game's <c>Stalker.Update</c> and <c>CampSide.Think</c> by ear (Ralph loop pass 13): whom it goes for, and its
            /// senses for them.
            /// </summary>
            StalkerSenses ByEar(StalkerSenses player)
            {
                // Whether it hears the player is its brain's own sum on their senses, whomever it is after; and whether it feels
                // them against its body, which beats every hold and grudge (pass 13's design review).
                bool hearsPlayer = Brain.Hears(Body, player), feelsPlayer = Brain.Feels(Body, player);
                if (Quarry.Kind == QuarryKind.Player && hearsPlayer) _playerSensedAt = _time;
                Ear.Hearing = StalkerBrain.HearRange(Rules, Body, 1.0);
                // Its head (its origin is under it) and the player's eye.
                Vec3d head = At + Up * 0.3, eye = PlayerFeet + PlayerFeet.Normalized * 1.6;
                double playerDistance = Vec3d.Distance(head, eye);
                // The camps' fight only on the solid ground round the player (90 m less 10).
                bool inPlay = CampFightRules.InPlay(true, playerDistance, 90.0);
                if (Person != null && !Person.Fighting)
                {
                    _currentValid = false;
                    _hearsPerson = false;
                }
                if (!inPlay)
                {
                    _currentValid = false;
                    _nearest = null;
                }
                else if (_time >= _nextLook)
                {
                    // CampSide.LookEvery.
                    _nextLook = _time + 0.25;
                    Look(head);
                }
                else if (_nearest != null && _nearest != Person && !Ear.FiredLately(_time - _nearest.LastShot))
                {
                    // CampSide.Think between looks (pass 13's Unity review): a new soldier is picked only while their shot is heard.
                    _nearest = _currentValid ? Person : null;
                    _nearestDistance = _nearest != null ? Vec3d.Distance(head, _nearest.Chest) : double.MaxValue;
                    if (_nearestDistance > Ear.Reach) _nearest = null;
                }
                var view = new QuarryView
                {
                    Now = _time, Striking = Last.Mode == StalkerMode.Gape || Last.Mode == StalkerMode.Lunge,
                    NearestId = _nearest != null ? _nearest.Id : 0, NearestDistance = _nearest != null ? _nearestDistance : double.MaxValue,
                    SeesPlayer = hearsPlayer, PlayerDistance = playerDistance, CurrentValid = _currentValid, Notices = inPlay, NoticeRange = Ear.Reach,
                    PlayerFelt = Touch && feelsPlayer,
                };
                bool was = Quarry.Kind == QuarryKind.Person;
                bool changed = Quarry.Step(view, CampRules);
                if (changed && was && Quarry.Kind == QuarryKind.Player)
                {
                    // Back from the soldiers: their place says nothing of the player's.
                    Brain.Calm(_time - Quarry.PlayerHurtAt);
                    TurnsBack++;
                }
                if (Quarry.Kind == QuarryKind.Player) Person = null;
                else if (changed)
                {
                    Person = _nearest != null && _nearest.Id == Quarry.PersonId ? _nearest : Person;
                    _currentValid = true;
                    _hearsPerson = true;
                    _personHeardAt = _time;
                    TurnsToSoldiers++;
                    if (CampEar.Lured(true, true, Quarry.ByHurt, _time - _playerSensedAt)) Lures++;
                }
                if (Person == null) return player;
                StalkerSenses s = player;
                s.Hostile = true;
                s.Player = ToLocal(Person.Feet);
                // As loud as a shot while their last one is heard; silent while it only remembers them.
                s.Noise = _hearsPerson ? Ear.Loudness(_time - Person.LastShot) : 0.0;
                s.Aloft = false;
                return s;
            }

            /// <summary>The game's <c>CampSide.Listen</c>: a look by ear.</summary>
            void Look(Vec3d head)
            {
                bool heard = Person != null && Hears(Person, head);
                if (heard) _personHeardAt = _time;
                _currentValid = Person != null && Person.Fighting && Ear.StillAfter(heard, _time - _personHeardAt);
                _hearsPerson = heard;
                _nearest = null;
                _nearestDistance = double.MaxValue;
                double reach = Ear.Reach;
                foreach (Soldier c in Soldiers)
                {
                    if (!c.Fighting) continue;
                    bool current = c == Person;
                    double since = _time - c.LastShot;
                    if (current ? !_currentValid : !Ear.FiredLately(since)) continue;
                    double d = Vec3d.Distance(head, c.Chest);
                    if (d > reach || d >= _nearestDistance) continue;
                    if (!current && !(Ear.InEarshot(d, since) && CaveStep.InCave(Net, c.Feet))) continue;
                    _nearest = c;
                    _nearestDistance = d;
                }
            }

            bool Hears(Soldier c, Vec3d head) => c.Fighting && Ear.InEarshot(Vec3d.Distance(head, c.Chest), _time - c.LastShot) && CaveStep.InCave(Net, c.Feet);

            /// <summary>The player's shot hits it: pain tells it where they are (<c>Stalker.TakeHit</c>).</summary>
            public void Hurt()
            {
                var senses = new StalkerSenses { Hostile = Hostile, Player = ToLocal(PlayerFeet), Home = ToLocal(Home), North = Vec3d.Forward };
                Brain.Hurt(senses, senses.Player);
            }

            /// <summary>The game's <c>Stalker.Watch</c>: whether it is kept from the player, for the pay.</summary>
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
                StalkerMode m = Brain.Mode;
                bool hunting = m == StalkerMode.Listen || m == StalkerMode.Stalk || m == StalkerMode.Rush || m == StalkerMode.Gape
                               || m == StalkerMode.Lunge || m == StalkerMode.Recover || m == StalkerMode.Reel;
                bool gaveUp = Brain.GaveUp, refused = Blocked || Brain.HeldBack;
                if (refused || gaveUp) _thwartedAt = _time;
                Reach.Step(hunting || Brain.HeldBack || gaveUp, refused || gaveUp, across, rise, gaveUp ? Math.Min(0.0, gained) : gained,
                           Rules.lungeReach, 1.2, Dt, CaveStep.CannotFollow(Foot, OnJets), _time - _thwartedAt > LandReach.Window);
            }

            /// <summary>The game's <c>MoveInCave</c>, in its world's space: the answer is the move in its own frame after the turn.</summary>
            Vec3d Move(in StalkerOrders orders)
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

        [Test]
        public void HearingSomeoneInTheNextRoom_ItFindsItsWayAlongThePassages_UpAndDownItsBanks_AndBitesThem()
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
                    // From its lair to the next room, and back the other way (up the bank it came down, or down it).
                    foreach (bool back in new[] { false, true })
                    {
                        CaveChamber a = net.Chambers[back ? other : lair], b = net.Chambers[back ? lair : other];
                        Assert.IsTrue(net.FeetAt(a.Floor, out Vec3d start, 3.0), what + ": no floor in a room.");
                        Assert.IsTrue(net.FeetAt(b.Floor, out Vec3d player, 3.0), what + ": no floor in a room.");
                        double apart = Vec3d.Distance(start, player);
                        tried++;
                        // It lies facing away from them; they shoot (loud enough to be heard from where it lies).
                        var w = new CaveWorld(net, start, start - player, player) { Noise = Math.Max(2.2, apart / 15.0) };
                        double t = 0;
                        for (; t < 30.0 && w.Bites == 0; t += Dt) w.Step();
                        double rise = b.Floor.Magnitude - a.Floor.Magnitude;
                        string line = $"{what}: rooms {(back ? other : lair)} to {(back ? lair : other)}, {apart:0.0} m apart, rise {rise:0.0} m, "
                                      + (w.Bites > 0 ? $"bit at {t:0.0} s" : $"no bite, left {Vec3d.Distance(w.At, player):0.0} m off")
                                      + $", {w.Refusals} of {w.Steps} steps refused (wall {w.Why[(int)CaveStepResult.Wall]}, no floor {w.Why[(int)CaveStepResult.NoFloor]}, steep {w.Why[(int)CaveStepResult.TooSteep]})"
                                      + $", body in the rock {w.NodesInRock} node-frames of {w.NodeFrames}, deepest {w.DeepestNode:0.00} m";
                        log.AppendLine(line);
                        Assert.IsFalse(w.InRock, line + ": it stood in the rock.");
                        Assert.AreEqual(0, w.NodesInRock, line + ": its body was drawn in the rock, where it cannot be shot.");
                        if (w.Bites == 0) continue;
                        bit++;
                        Assert.IsTrue(w.Reach.InReach, line + ": it got at them, so a kill there pays.");
                        Assert.AreEqual(1, w.Snaps, line + ": one lunge, one snap of its jaws.");
                        if (rise > 1.5) climbs++;
                        if (rise < -1.5) drops++;
                        // Its body lies along the floor it came over: from head to tail no more than the way rose or fell.
                        double headToTail = w.Pose.NodePosition[StalkerLayout.Nodes - 1].Y - w.Pose.NodePosition[0].Y;
                        Assert.Less(Math.Abs(headToTail), 3.0, line + ": its body is drawn far off the floor it came over.");
                    }
                }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 20, "Too few lairs with a room next door to try.");
            Assert.AreEqual(tried, bit, "It must find its way to someone it hears in the next room every time.\n" + log);
            Assert.Greater(climbs, 2, "Some of the walks must climb a bank between levels.");
            Assert.Greater(drops, 2, "Some of the walks must go down one.");
        }

        [Test]
        public void FromItsLair_ItFindsItsWayToSomeoneInAnyRoomOfItsNetwork()
        {
            // The whole network is its range (pass 11's design review): from its lair it must be able to get to every room,
            // and home from there.
            int tried = 0, bit = 0, homed = 0;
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
                    // Shooting where they stand, and heard in its lair (louder than a shot for the furthest rooms: the way
                    // there is this test's question, not its ears).
                    var w = new CaveWorld(net, start, start - player, player) { Noise = Math.Max(2.2, apart / 15.0 + 0.5) };
                    double t = 0;
                    for (; t < 90.0 && w.Bites == 0; t += Dt) w.Step();
                    log.AppendLine($"{what}: lair {lair} to room {room}, {apart:0.0} m apart: "
                                   + (w.Bites > 0 ? $"bit at {t:0.0} s" : $"no bite, left {Vec3d.Distance(w.At, player):0.0} m off ({w.Brain.Mode})")
                                   + $", {w.Refusals} of {w.Steps} steps refused (wall {w.Why[(int)CaveStepResult.Wall]}, no floor {w.Why[(int)CaveStepResult.NoFloor]}, steep {w.Why[(int)CaveStepResult.TooSteep]})"
                                   + $", body in the rock {w.NodesInRock} node-frames of {w.NodeFrames}, deepest {w.DeepestNode:0.00} m");
                    Assert.IsFalse(w.InRock, what + ": it stood in the rock.\n" + log);
                    if (w.Bites == 0) continue;
                    bit++;
                    Assert.IsTrue(w.Reach.InReach, what + ": it got at them, so a kill there pays.");
                    // They go (or are dead): it casts about, lies still, and goes home along the passages.
                    w.Hostile = false;
                    double back = 0;
                    for (; back < 90.0 && !(w.Brain.Mode == StalkerMode.Still && Vec3d.Distance(w.At, w.Home) < 6.5); back += Dt) w.Step();
                    bool home = Vec3d.Distance(w.At, w.Home) < 6.5;
                    log.AppendLine(home ? $"   home after {back:0.0} s" : $"   NOT HOME: {Vec3d.Distance(w.At, w.Home):0.0} m off after {back:0.0} s ({w.Brain.Mode})");
                    if (home) homed++;
                    Assert.IsFalse(w.InRock, what + ": it stood in the rock on its way home.\n" + log);
                    Assert.AreEqual(0, w.NodesInRock, what + ": its body was drawn in the rock, where it cannot be shot.\n" + log);
                }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 40, "Too few rooms to try.");
            Assert.AreEqual(tried, bit, "From its lair it must find its way to someone it hears in any room of its network.\n" + log);
            Assert.AreEqual(bit, homed, "And from anywhere in its network it must find its way home.\n" + log);
        }

        [Test]
        public void GivenATerritory_ItIsNeverLedOutOfIt_AndIsHeldBack()
        {
            // The dial (CaveFieldRules.roam) over 0 gives it a territory round its lair in place of the whole network.
            int tried = 0;
            var rules = new StalkerRules();
            const double Territory = 28.0;
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0) continue;
                // Someone shooting in the room of the network furthest from its lair, and heard there.
                int far = -1;
                double furthest = 0;
                for (int r = 0; r < net.Chambers.Count; r++)
                {
                    double d = Vec3d.Distance(net.Chambers[r].Floor, net.Chambers[lair].Floor);
                    if (d > furthest) { furthest = d; far = r; }
                }
                if (furthest < Territory + 8.0) continue;
                if (!net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0) || !net.FeetAt(net.Chambers[far].Floor, out Vec3d player, 3.0)) continue;
                tried++;
                var w = new CaveWorld(net, start, player - start, player) { Noise = furthest / 15.0 + 0.5 };
                w.Brain.Roam = Territory;
                bool heldBack = false;
                double furthestFromHome = 0;
                for (double t = 0; t < 30.0; t += Dt)
                {
                    w.Step();
                    if (w.Brain.HeldBack) heldBack = true;
                    furthestFromHome = Math.Max(furthestFromHome, Vec3d.Distance(w.At, w.Home));
                }
                TestContext.Out.WriteLine($"{what}: at most {furthestFromHome:0.0} m from its lair, after someone {furthest:0.0} m from it");
                // The place it goes to is kept within its territory; the passages there may wind further out (on three seeds,
                // at most 9.5 m past it), but never on toward the shooter.
                Assert.Less(furthestFromHome, Territory + 12.0, what + ": led out of its territory.");
                Assert.IsTrue(heldBack, what + ": someone beyond its territory must count as kept from it (for the pay).");
                Assert.AreEqual(0, w.Bites, what + ": it bit someone it could not have reached.");
            }
            Assert.Greater(tried, 2);
        }

        [Test]
        public void SomeoneJustOutsideAWayIn_IsOutOfItsReach_ItNeverStepsOut_AndAKillFromThereNeverPays()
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
                        Vec3d outward = (end - before) - up * Vec3d.Dot(end - before, up);
                        outward = outward.Normalized;
                        // On the ground a few metres beyond where the passage comes out, in the open.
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
                        Assert.IsTrue(CaveStep.OffFloor(net, player, 1.2), "out of the cave is somewhere it cannot follow");
                        // In the room the way in leaves from; they shoot it from out there every two seconds.
                        var w = new CaveWorld(net, start, player - start, player);
                        double furthestOut = double.NegativeInfinity, nearestEnd = double.MaxValue;
                        for (int f = 0; f < 24 * 60; f++)
                        {
                            if (f % 120 == 0) w.Hurt();
                            w.Step();
                            furthestOut = Math.Max(furthestOut, Vec3d.Dot(w.At - end, outward));
                            nearestEnd = Math.Min(nearestEnd, Vec3d.Distance(w.At, end));
                        }
                        string what = $"{id} seed {seed} network {n}";
                        // The same, with its body dragged along behind its head as it was before (Ralph loop pass 12): turning
                        // about at the mouth for 24 s, the body swept through the passage's walls.
                        var old = new CaveWorld(net, start, player - start, player) { FollowPath = false };
                        for (int f = 0; f < 24 * 60; f++)
                        {
                            if (f % 120 == 0) old.Hurt();
                            old.Step();
                        }
                        dragged += old.NodesInRock;
                        log.AppendLine($"{what}: came within {nearestEnd:0.0} m of the mouth, at most {furthestOut:0.0} m past it, {w.Refusals} of {w.Steps} steps refused, kept {w.Reach.KeptFor:0.0} s"
                                       + $", body in the rock {w.NodesInRock} node-frames of {w.NodeFrames}, deepest {w.DeepestNode:0.00} m (dragged: {old.NodesInRock}, deepest {old.DeepestNode:0.00} m)");
                        if (nearestEnd < 8.0) came++;
                        Assert.AreEqual(0, w.Bites, what + ": it bit someone out of its cave.");
                        Assert.IsFalse(w.InRock, what + ": it stood in the rock.");
                        Assert.AreEqual(0, w.NodesInRock, what + ": its body was drawn in the rock, where it cannot be shot.");
                        // (The passage's floor runs on into its round end, at most its radius past the end of its line.)
                        Assert.Less(furthestOut, way.Radii[way.Radii.Length - 1] + 0.25, what + ": it stepped out past the end of the way in.");
                        Assert.IsFalse(w.Reach.InReach, what + ": someone it cannot follow is out of its reach, and a kill from there pays nothing.");
                    }
                }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 5);
            // Every way in is walkable from its room since pass 11 (before, a ledge at its foot kept it in the room).
            Assert.AreEqual(tried, came, "Shot from outside, it must come up to the mouth.\n" + log);
            Assert.Greater(dragged, 0, "A body dragged along behind its head swept through the walls here: the measure must see that.");
        }

        [Test]
        public void ALoneWalker_KeepsItsStep_WhileItGainsOnIt_WhenAFreshPlanWouldTurnItBack()
        {
            // On top of a world of 300 m: up is +Y, the step it has is 3 m east.
            Vec3d up = new Vec3d(0, 1, 0), east = new Vec3d(1, 0, 0), north = new Vec3d(0, 0, 1);
            Vec3d at = up * 300.0, step = at + east * 3.0;
            Vec3d planned = at - east * 1.0;   // where it stood when the step was planned: it has come a metre nearer
            // A fresh plan behind it is not taken while it gains on its step, even one a little up or down.
            Assert.IsTrue(CaveStep.KeepsStep(at, planned, step, at - east * 2.0));
            Assert.IsTrue(CaveStep.KeepsStep(at, planned, step, at - east * 2.0 + north * 0.5 + up * 1.0));
            // One further on or off to the side is: only a turn back is refused.
            Assert.IsFalse(CaveStep.KeepsStep(at, planned, step, at + east * 6.0 + up * 0.5));
            Assert.IsFalse(CaveStep.KeepsStep(at, planned, step, at + north * 3.0));
            // Stopped (refused at the foot of a bank), it takes the fresh plan, back or not: it is no longer gaining.
            Assert.IsFalse(CaveStep.KeepsStep(at, at, step, at - east * 2.0));
            Assert.IsFalse(CaveStep.KeepsStep(at, at - east * (CaveStep.Gaining * 0.5), step, at - east * 2.0));
            // Gone past its step without reaching it, it takes the fresh plan, though it is nearer the step than it was.
            Vec3d past = at + east * 3.9;
            Assert.IsFalse(CaveStep.KeepsStep(past, at, step, past + east * 2.0));
            // Climbing to a step up a bank, only the way along the ground counts.
            Assert.IsTrue(CaveStep.KeepsStep(at, planned, at + east * 1.0 + up * 3.0, at - east * 2.0));
        }

        [Test]
        public void ALoneWalkersPlans_KeepItsStepAsTheRuleSays_InTheGameAndHere()
        {
            // The game's lone walker (CaveFooting.TowardAlone) and this file's stand-in for it both ask KeepsStep before
            // they take a fresh plan for the same place, and neither asks it once the step is reached or the place moved.
            string game = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Enemies", "CaveFooting.cs"));
            int alone = game.IndexOf("Vector3 TowardAlone(", StringComparison.Ordinal);
            Assert.Greater(alone, 0, "CaveFooting.TowardAlone is gone.");
            string body = game.Substring(alone, game.IndexOf("\n        }", alone, StringComparison.Ordinal) - alone);
            StringAssert.Contains("CaveStep.KeepsStep(", body);
            StringAssert.Contains("!reached", body);
            StringAssert.Contains("(toHere - _routeTo[0]).sqrMagnitude < 4f", body);
            StringAssert.Contains("_routeFrom[0] = fromHere;", body);
            Assert.Less(body.IndexOf("CaveStep.KeepsStep(", StringComparison.Ordinal), body.IndexOf("_routeFrom[0] = fromHere;", StringComparison.Ordinal),
                "It must judge the gain from where it stood at the last plan, before it writes where it stands now.");
        }

        [Test]
        public void SomeoneLyingFlat_IsBittenWhereTheyLie_TheirBootsAreTheirEyeLessItsRealHeight()
        {
            // Pass 11's Unity review: the stalker put the player's boots 1.6 m under their eye, so someone lying prone (an eye
            // 0.38 m up) had boots 1.22 m under the floor, and the bite, which reaches 1.2 m up and down, never landed on them.
            var rules = new StalkerRules();
            var brain = new StalkerBrain(rules);
            var stances = new StanceRules();
            Vec3d up = new Vec3d(0, 1, 0);
            // Lying on the floor at the point its jaws shut, the eye just over it.
            Vec3d eye = new Vec3d(0, stances.proneEye, StalkerLayout.Mouth);
            Assert.IsTrue(brain.BiteHits(eye - up * stances.proneEye), "the boots on the floor, in its jaws");
            Assert.IsFalse(brain.BiteHits(eye - up * 1.6), "the old guess: boots a metre under the floor, never bitten");
            Assert.IsTrue(brain.BiteHits(new Vec3d(0, stances.crouchEye, StalkerLayout.Mouth) - up * stances.crouchEye), "crouched too");

            // The game asks the eye's real height, and the suit says it from its stance.
            string stalker = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Creatures", "Stalker.cs"));
            StringAssert.Contains("static Vector3 PlayerFeet(Transform eye, Vector3 up) => eye.position - up * CombatWorld.PlayerEyeHeight;", stalker);
            StringAssert.DoesNotContain("up * 1.6f", stalker, "no other guess at where the boots are");
            string suit = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "Ship", "Astronaut.cs"));
            StringAssert.Contains("CombatWorld.PlayerEyeHeight = Stances.Eye > 0f ? Stances.Eye : ShipLayout.EyeHeight;", suit);
            string world = System.IO.File.ReadAllText(System.IO.Path.Combine(RuntimeFolder(), "AI", "CombatWorld.cs"));
            int reset = world.IndexOf("public static void Reset()", StringComparison.Ordinal);
            Assert.Greater(reset, 0);
            StringAssert.Contains("PlayerEyeHeight = 1.6f;", world.Substring(reset), "a new world starts standing");
        }

        [Test]
        public void SomeoneAtAShaftsMouth_IsBittenWhereItCanGetThere_AndAKillFromAcrossTheHoleNeverPays()
        {
            // Pass 11's last review point, measured: someone at the mouth of a shaft between levels, shooting down it. Where
            // the passages lead round to them it comes up and bites (it used to stand a metre off and never lunge: the
            // planner's straight line asks a person's headroom and solid rock under the floor, and the lip round a shaft's
            // mouth has the shaft under it). Where the hole is between them it comes to the edge and is kept there, and a kill
            // from there never pays (every search it made used to start the count again, and so did being within a few metres).
            int tried = 0, bit = 0, kept = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int _) in AllNetworks(ChaseSeeds))
            {
                for (int s = 0; s < net.Tunnels.Count; s++)
                {
                    CaveTunnel shaft = net.Tunnels[s];
                    if (!shaft.Shaft || shaft.Entrance) continue;
                    Vec3d top = shaft.Points[shaft.Points.Length - 1], bottom = shaft.Points[0];
                    if (!MouthOf(net, shaft, top, bottom, out Vec3d spot)) continue;
                    Assert.IsTrue(net.FeetAt(net.Chambers[shaft.From].Floor, out Vec3d start, 3.0), what + ": no floor in the room under the shaft.");
                    tried++;
                    // Shooting it all the while: loud, and every second a hit, which tells it where they are.
                    var w = new CaveWorld(net, start, spot - start, spot) { Noise = 2.2 };
                    double t = 0, nextHit = 1.0;
                    for (; t < 45.0 && w.Bites == 0; t += Dt)
                    {
                        w.Step();
                        if (t >= nextHit) { w.Hurt(); nextHit += 1.0; }
                    }
                    string line = $"{what}: shaft {s}, {spot.Magnitude - start.Magnitude:0.0} m up, "
                                  + (w.Bites > 0 ? $"bit at {t:0.0} s" : $"kept {w.Reach.KeptFor:0} s, {Vec3d.Distance(w.At, spot):0.0} m off")
                                  + $", {w.Refusals} of {w.Steps} steps refused";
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
                    }
                }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 4, "Too few shafts with a mouth to stand at.");
            Assert.Greater(bit, 0, "Some mouths it can get round to.\n" + log);
            Assert.Greater(kept, 0, "Some have the hole between.\n" + log);
        }

        /// <summary>
        /// Somewhere to stand at a shaft's mouth on the upper level, in the cave, at the upper room's height, with nothing
        /// between the eye and the shaft's foot (so a shot goes down it).
        /// </summary>
        static bool MouthOf(CaveNetwork net, CaveTunnel shaft, Vec3d top, Vec3d bottom, out Vec3d spot)
        {
            double radius = shaft.Radii[shaft.Radii.Length - 1];
            Vec3d up = top.Normalized;
            Vec3d e1 = Vec3d.Cross(up, new Vec3d(0.3, 0.9, 0.1)).Normalized, e2 = Vec3d.Cross(up, e1).Normalized;
            for (int k = 0; k < 24; k++)
            {
                double a = k * Math.PI * 2 / 24;
                foreach (double off in new[] { radius + 0.6, radius + 1.2, radius + 2.0 })
                {
                    Vec3d probe = top + (e1 * Math.Cos(a) + e2 * Math.Sin(a)) * off;
                    if (!net.FeetAt(probe, out Vec3d floor, 4.0) || !CaveStep.InCave(net, floor)) continue;
                    if (Math.Abs(floor.Magnitude - net.Chambers[shaft.To].Floor.Magnitude) > 3.0) continue;
                    if (CaveField.RockBetween(net, floor + floor.Normalized * 1.6, bottom)) continue;
                    spot = floor;
                    return true;
                }
            }
            spot = Vec3d.Zero;
            return false;
        }

        static string RuntimeFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string candidate in new[] { System.IO.Path.Combine(dir, "Assets", "OrbitalAnte", "Scripts", "Runtime"), System.IO.Path.Combine(dir, "unity", "Assets", "OrbitalAnte", "Scripts", "Runtime") })
                    if (System.IO.Directory.Exists(candidate)) return candidate;
                dir = System.IO.Path.GetDirectoryName(dir);
            }
            return System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Scripts", "Runtime");
        }

        [Test]
        public void SomeoneJustInsideAWayIn_ItClimbsAllTheWayUpTo_AndBites()
        {
            // Pass 11 found that every way in left its room by a ledge one to three metres high, which nothing walking could
            // climb: shot from inside the mouth, it came to the foot of it and walked circles there. Now the floor leaves the
            // room level and climbs evenly, and it comes all the way up.
            int tried = 0, bit = 0;
            var log = new System.Text.StringBuilder();
            foreach ((string what, CaveNetwork net, int _) in AllNetworks(Seeds))
                foreach (CaveTunnel way in net.Tunnels)
                {
                    if (!way.Entrance || way.Shaft || way.From < 0) continue;
                    Assert.IsTrue(net.FeetAt(net.Chambers[way.From].Floor, out Vec3d start, 3.0), what);
                    // On the floor a few metres in from the mouth, in the cave.
                    Assert.IsTrue(net.FeetAt(way.Points[way.Points.Length - 3], out Vec3d player, 6.0), what + ": no floor inside the way in.");
                    Assert.IsTrue(CaveStep.InCave(net, player), what + ": a few metres in is in the cave.");
                    tried++;
                    var w = new CaveWorld(net, start, player - start, player);
                    double nearest = double.MaxValue;
                    for (int f = 0; f < 40 * 60 && w.Bites == 0; f++)
                    {
                        if (f % 120 == 0) w.Hurt();
                        w.Step();
                        nearest = Math.Min(nearest, Vec3d.Distance(w.At, player));
                    }
                    log.AppendLine($"{what}: {Vec3d.Distance(start, player):0.0} m up the way in, came within {nearest:0.0} m, {w.Bites} bites, {w.Refusals} of {w.Steps} steps refused");
                    Assert.IsFalse(w.InRock, what + ": it stood in the rock.");
                    if (w.Bites > 0) bit++;
                }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 5);
            Assert.AreEqual(tried, bit, "It must climb every way in to whoever shoots it from just inside the mouth.\n" + log);
        }

        [Test]
        public void SomeoneHeldUpOverIt_IsNeverLungedAt_AndAKillFromThereNeverPays_TillTheyComeDown()
        {
            int tried = 0;
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int room = CaveField.PickRoom(net, seed);
                if (room < 0 || !net.FeetAt(net.Chambers[room].Floor, out Vec3d floor, 3.0)) continue;
                Vec3d up = floor.Normalized;
                // Room over the floor for someone on their jets 2.2 m up.
                if (!net.InsideAir(floor + up * 4.2, 0.3)) continue;
                if (!net.FeetAt(net.RoomFloorPoint(room, 0.7, 0.6), out Vec3d start, 3.0) || Vec3d.Distance(start, floor) < 3.0) continue;
                tried++;
                var w = new CaveWorld(net, start, floor - start, floor + up * 2.2) { Noise = 2.2 };
                for (double t = 0; t < 12.0; t += Dt) w.Step();
                Assert.AreEqual(0, w.Snaps, what + ": it lunged at the floor under someone it could not reach.");
                Assert.IsFalse(w.Reach.InReach, what + ": held up over it for long, a kill from there pays nothing.");
                // They come down: it warns and lunges, and a kill pays again.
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
        public void InTheCaveAndOnItsFloor_IsWhereItCanFollow_HeldUpOrOutsideIsNot()
        {
            int rooms = 0, raised = 0, covered = 0;
            foreach (int seed in Seeds)
                foreach (string id in WithNetworks)
                {
                    PlanetTerrain t = World(id, seed);
                    foreach (CaveNetwork net in Networks(t))
                        for (int r = 0; r < net.Chambers.Count; r++)
                        {
                            CaveChamber c = net.Chambers[r];
                            if (!net.FeetAt(c.Floor, out Vec3d floor, 3.0)) continue;
                            rooms++;
                            Vec3d up = floor.Normalized;
                            Assert.IsTrue(CaveStep.InCave(net, floor), id + ": standing in a room is in the cave.");
                            Assert.IsFalse(CaveStep.OffFloor(net, floor, 1.2), id + ": standing on its floor.");
                            Assert.IsFalse(CaveStep.OffFloor(net, floor + up * 0.3, 1.2), id + ": a hand over its floor (lying flat, a hop).");
                            if (net.InsideAir(floor + up * 3.2, 0.3))
                            {
                                raised++;
                                Assert.IsTrue(CaveStep.OffFloor(net, floor + up * 2.0, 1.2), id + ": held up 2 m over its floor.");
                            }
                            if (c.Skylight) continue;
                            // On the ground over the room, in the open air.
                            Vec3d above = up * (t.Radius + t.Height(up));
                            if (above.Magnitude < floor.Magnitude + 3.0) continue;
                            covered++;
                            Assert.IsFalse(CaveStep.InCave(net, above), id + ": the ground over a room is not in the cave.");
                            Assert.IsTrue(CaveStep.OffFloor(net, above, 1.2), id + ": out of the cave is somewhere it cannot follow.");
                        }
                }
            Assert.Greater(rooms, 30);
            Assert.Greater(raised, 10);
            Assert.Greater(covered, 20);
            Assert.IsFalse(CaveStep.InCave(null, Vec3d.Up));
            Assert.IsFalse(CaveStep.OffFloor(null, Vec3d.Up, 1.2), "with no cave there is nothing to judge");
        }

        [Test]
        public void SomewhereItCannotFollow_CountsAsKept_HoweverNear_ButOnlyWholeSecondsOfIt()
        {
            const double Reach = 3.2, Climb = 1.2;
            // A metre off, but out of its cave (or held up over it): no step brings it to them, whatever it is doing.
            var after = new LandReach();
            var idle = new LandReach();
            for (double t = 0; t < 4.2; t += Dt)
            {
                after.Step(true, false, 1.0, 0.0, 0.0, Reach, Climb, Dt, cannotFollow: true);
                idle.Step(false, false, 1.0, 0.0, 0.0, Reach, Climb, Dt, cannotFollow: true);
            }
            Assert.IsFalse(after.InReach, "four seconds where it cannot follow: a kill pays nothing");
            Assert.IsFalse(idle.InReach, "nor when it was not after them");
            // Back on its floor within its reach: judged afresh at once.
            after.Step(true, false, 1.0, 0.0, 0.0, Reach, Climb, Dt);
            Assert.IsTrue(after.InReach);
            // A second with a moment it could follow them in it (a hop that came down) neither counts nor clears.
            var hops = new LandReach();
            for (int f = 0; f < 600; f++) hops.Step(true, false, 8.0, 0.0, 0.0, Reach, Climb, Dt, cannotFollow: f % 60 >= 3);
            Assert.IsTrue(hops.InReach, "hops that come down every second are not kept");
            Assert.AreEqual(0.0, hops.KeptFor, 1e-12);
            // The land's rule is unchanged: a metre off on the same ground is always in reach.
            var land = new LandReach();
            for (double t = 0; t < 10.0; t += Dt) land.Step(true, true, 1.0, 0.0, 0.0, Reach, Climb, Dt);
            Assert.IsTrue(land.InReach);
        }

        // ------------------------------------------------------------------ the brain's new rules

        [Test]
        public void LeavingASoldier_ItForgetsWhereTheSoldierWas_UnlessThePlayerHurtItJustNow()
        {
            var rules = new StalkerRules();
            var body = new StalkerBody(rules.hp);
            // A soldier shooting 12 m in front (its ears were on them): it goes after them.
            var soldier = new StalkerSenses { Hostile = true, Player = new Vec3d(0, 0, 12), Noise = 2.2, North = Vec3d.Forward };
            // The player, somewhere quiet and far off: nothing to hear.
            var quiet = new StalkerSenses { Hostile = true, Player = new Vec3d(30, 0, -30), Noise = 0.0, North = Vec3d.Forward };

            StalkerBrain Chasing()
            {
                var brain = new StalkerBrain(rules);
                for (int i = 0; i < 120; i++) brain.Think(body, soldier, Dt);
                Assert.IsTrue(brain.Mode == StalkerMode.Rush || brain.Mode == StalkerMode.Stalk, "it went after the noise: " + brain.Mode);
                return brain;
            }

            // The player hurt it a moment ago (that is what turned it back to them): what it has in mind stays.
            StalkerBrain kept = Chasing();
            StalkerMode before = kept.Mode;
            kept.Calm(0.2);
            Assert.AreEqual(before, kept.Mode, "the player's own hurt just now is kept");
            Assert.IsTrue(kept.Think(body, quiet, Dt).HasPlace, "it still has the place it was going to");

            // Long after any hurt of the player's: the soldier's place is let go, and it casts about.
            StalkerBrain calmed = Chasing();
            calmed.Calm(100.0);
            Assert.AreEqual(StalkerMode.Search, calmed.Mode);
            StalkerOrders after = calmed.Think(body, quiet, Dt);
            Assert.IsFalse(after.Aware);
            for (int i = 0; i < 60; i++) Assert.AreNotEqual(StalkerMode.Rush, calmed.Think(body, quiet, Dt).Mode, "nothing it hears sends it running");
        }

        [Test]
        public void ItsJaws_SayWhereTheyWillShut_ThroughTheWarningAndTheLunge_AndSnapOnceWhoeverIsInThem()
        {
            var rules = new StalkerRules();
            var body = new StalkerBody(rules.hp);
            var brain = new StalkerBrain(rules);
            // Someone 2.5 m in front, loud: it gapes, aims, lunges and snaps.
            var senses = new StalkerSenses { Hostile = true, Player = new Vec3d(0, 0, 2.5), Noise = 2.2, North = Vec3d.Forward };
            int snaps = 0;
            double atLock = -1;
            bool gaped = false;
            for (int i = 0; i < 600 && snaps == 0; i++)
            {
                StalkerOrders o = brain.Think(body, senses, Dt);
                if (o.Mode == StalkerMode.Gape)
                {
                    gaped = true;
                    Assert.That(o.JawsAhead, Is.InRange(StalkerLayout.Mouth, StalkerLayout.Mouth + rules.lungeReach + 1e-9));
                    // Where it aims is where the player stands, along its heading.
                    Assert.AreEqual(2.5, o.JawsAhead, 0.6, "while it winds up its jaws are aimed at where they stand");
                    if (o.T >= StalkerBrain.LockAt) atLock = o.JawsAhead;
                }
                else if (o.Mode == StalkerMode.Lunge) Assert.LessOrEqual(o.JawsAhead, atLock + 1e-9, "what is left of the lunge only shrinks");
                else Assert.AreEqual(0.0, o.JawsAhead, "no warning, no jaws ahead");
                if (o.Snap) snaps++;
            }
            Assert.IsTrue(gaped);
            Assert.AreEqual(1, snaps);
            // The jaws shut whoever is in them: someone who stepped aside after it took aim is missed, and it still snaps.
            var brain2 = new StalkerBrain(rules);
            var moving = senses;
            int snaps2 = 0;
            bool locked = false;
            for (int i = 0; i < 600 && snaps2 == 0; i++)
            {
                StalkerOrders o = brain2.Think(body, moving, Dt);
                if (o.Mode == StalkerMode.Gape && o.T >= StalkerBrain.LockAt) locked = true;
                if (locked) moving.Player = new Vec3d(4, 0, 0);
                if (!o.Snap) continue;
                snaps2++;
                Assert.AreEqual(0.0, o.Bite, "stepped aside after it aimed: a miss");
            }
            Assert.AreEqual(1, snaps2);
        }

        [Test]
        public void InThePracticeRange_ItKeepsPlacesOnTheFlat_AsBefore()
        {
            var rules = new StalkerRules();
            var body = new StalkerBody(rules.hp);
            // No ground given: a place hurt from has no height, and only one beyond where it roams holds it back.
            var brain = new StalkerBrain(rules);
            var senses = new StalkerSenses { Hostile = true, Player = new Vec3d(0, 3, 10), Noise = 0, North = Vec3d.Forward };
            brain.Hurt(senses, senses.Player);
            StalkerOrders o = brain.Think(body, senses, Dt);
            Assert.AreEqual(0.0, o.Place.Y, 1e-9, "on the flat a place has no height");
            Assert.IsFalse(brain.HeldBack);
            var far = new StalkerSenses { Hostile = true, Player = new Vec3d(0, 0, rules.roamRadius + 10), Noise = 0, North = Vec3d.Forward };
            var brain2 = new StalkerBrain(rules);
            brain2.Hurt(far, far.Player);
            Assert.IsTrue(brain2.HeldBack, "someone hurting it from beyond where it roams is kept from it");
        }

        [Test]
        public void ItsBody_LiesAlongTheFloorItCameOver_AndOnTheFlat_AsItAlwaysDid()
        {
            var rules = new StalkerRules();
            var body = new StalkerBody(rules.hp);
            var flat = new StalkerAnimator();
            var climbing = new StalkerAnimator();
            var a = new StalkerPose();
            var b = new StalkerPose();
            // Up a bank of 0.6 for 4 m, then on level ground for two metres.
            for (int i = 0; i < 360; i++)
            {
                bool bank = i < 240;
                flat.Update(body, new StalkerAnimInput { Velocity = new Vec3d(0, 0, 1.0), Mode = StalkerMode.Stalk }, Dt, a);
                climbing.Update(body, new StalkerAnimInput { Velocity = new Vec3d(0, bank ? 0.6 : 0.0, 1.0), Mode = StalkerMode.Stalk }, Dt, b);
            }
            Assert.AreEqual(0.0, flat.Climbed, 1e-12);
            Assert.AreEqual(2.4, climbing.Climbed, 0.01);
            // On the level its head rides as it does on the flat; the end of its tail is still down the bank.
            Assert.AreEqual(a.NodePosition[0].Y, b.NodePosition[0].Y, 0.02, "its head rides at the same height over the floor");
            double tailDrop = b.NodePosition[StalkerLayout.Nodes - 1].Y - a.NodePosition[StalkerLayout.Nodes - 1].Y;
            Assert.Less(tailDrop, -0.2, "the end of its tail lies lower, back down the bank it came up");
            Assert.Greater(tailDrop, -0.6 * StalkerLayout.Spacing * StalkerLayout.Nodes - 0.1, "but never lower than the bank goes");
            // The trail of heights: what its head went over, back along the way it came.
            Assert.AreEqual(climbing.Climbed, climbing.HeightBack(0.0), 1e-12);
            Assert.AreEqual(2.4, climbing.HeightBack(1.0), 0.05, "a metre back it was already on the level");
            Assert.AreEqual(2.4 - 0.6 * 1.0, climbing.HeightBack(3.0), 0.08, "three metres back, a metre down the bank");
        }

        [Test]
        public void ItsBody_KeepsItsSkinWhole_UpASteepBank()
        {
            // Two lengths meet at the joint between them however steep the way (pass 11's Unity review: up a bank out of a
            // room the joints parted by a fifth of a metre): along a passage (0.6), out of a room (1.3) and the steepest it
            // takes (1.6), and over the bank's foot and lip no wider than its rounded ends hide.
            foreach (double slope in new[] { 0.6, 1.3, 1.6 })
            {
                var body = new StalkerBody(new StalkerRules().hp);
                var animator = new StalkerAnimator();
                var pose = new StalkerPose();
                double widest = 0, widestOnTheBank = 0;
                // Level for 2 m, up the bank for 6 m along the ground, then level for 4 m, at a metre a second.
                for (int f = 0; f < 720; f++)
                {
                    double t = f * Dt;
                    bool bank = t >= 2.0 && t < 8.0;
                    animator.Update(body, new StalkerAnimInput { Velocity = new Vec3d(0, bank ? slope : 0.0, 1.0), Mode = StalkerMode.Stalk }, Dt, pose);
                    double gap = WidestJoint(pose);
                    widest = Math.Max(widest, gap);
                    // The whole of it on the bank.
                    if (t >= 6.0 && t < 8.0) widestOnTheBank = Math.Max(widestOnTheBank, gap);
                }
                TestContext.Out.WriteLine($"slope {slope}: widest joint {widest * 100:0.0} cm, on the bank {widestOnTheBank * 100:0.0} cm");
                Assert.Less(widestOnTheBank, 0.02, $"slope {slope}: on a bank its lengths meet");
                Assert.Less(widest, StalkerLayout.WoundOut, $"slope {slope}: over the foot and lip of the bank too, within what its rounded ends hide");
            }
            // On the level, exactly as it always was.
            var a = new StalkerAnimator();
            var level = new StalkerPose();
            var bodyA = new StalkerBody(new StalkerRules().hp);
            for (int f = 0; f < 300; f++) a.Update(bodyA, new StalkerAnimInput { Velocity = new Vec3d(0, 0, 1.0), Mode = StalkerMode.Stalk }, Dt, level);
            for (int i = 1; i < level.Nodes; i++)
            {
                Vec3d d = level.NodePosition[i] - level.NodePosition[i - 1];
                Assert.Less(Math.Abs(d.Y), 0.05, "level ground lies level");
            }
        }

        /// <summary>The widest a joint between two lengths opens: the back end of one from the front end of the next.</summary>
        static double WidestJoint(StalkerPose pose)
        {
            double widest = 0;
            for (int i = 1; i + 1 < pose.Nodes; i++)
            {
                Vec3d backEnd = pose.NodePosition[i] - pose.NodeRotation[i].Rotate(Vec3d.Forward) * (StalkerLayout.Spacing * 0.5);
                Vec3d frontEnd = pose.NodePosition[i + 1] + pose.NodeRotation[i + 1].Rotate(Vec3d.Forward) * (StalkerLayout.Spacing * 0.5);
                widest = Math.Max(widest, Vec3d.Distance(backEnd, frontEnd));
            }
            return widest;
        }

        /// <summary>Level floor under it, everything in plain view; it never moves, so a place is kept as it is.</summary>
        sealed class LevelGround : ICaveGround
        {
            public Vec3d Hold(Vec3d here) => new Vec3d(here.X, 0, here.Z);
            public Vec3d Recall(Vec3d held) => held;
            public Vec3d Way(Vec3d place) => place;
            public bool Straight(Vec3d place) => true;
        }

        [Test]
        public void ItNeverGapesAtTheFloorUnderSomeoneHeldUpOverIt_ButDoesTheMomentTheyComeDown()
        {
            var rules = new StalkerRules();
            var body = new StalkerBody(rules.hp);
            var brain = new StalkerBrain(rules) { Ground = new LevelGround(), Roam = double.PositiveInfinity };
            // On their jets 2 m over the floor just in front of its jaws, and loud.
            var aloft = new StalkerSenses { Hostile = true, Player = new Vec3d(0, 2.0, 2.0), Noise = 2.2, North = Vec3d.Forward, Aloft = true };
            for (int i = 0; i < 600; i++)
            {
                brain.Think(body, aloft, Dt);
                Assert.AreNotEqual(StalkerMode.Gape, brain.Mode, "it waits under them");
                Assert.AreNotEqual(StalkerMode.Lunge, brain.Mode);
            }
            // Down on the floor where they were: it warns at once.
            StalkerSenses down = aloft;
            down.Player = new Vec3d(0, 0, 2.0);
            down.Aloft = false;
            bool gaped = false;
            for (int i = 0; i < 60 && !gaped; i++)
            {
                brain.Think(body, down, Dt);
                gaped = brain.Mode == StalkerMode.Gape;
            }
            Assert.IsTrue(gaped, "down within its reach, it warns");
        }
    }
}
