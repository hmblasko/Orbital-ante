using System.Collections.Generic;
using OrbitalAnte.AI;
using OrbitalAnte.Core;
using OrbitalAnte.Enemies;
using OrbitalAnte.Look;
using OrbitalAnte.Planets;
using OrbitalAnte.Space;
using OrbitalAnte.Tasks;
using UnityEngine;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// A creature of the cave networks (Ralph loop pass 12: the Blind stalker and the Cave hunter): what
    /// <see cref="CaveCreatures"/> asks of whichever kind it woke, beside the camps' fight (<see cref="ICampFoe"/>).
    /// </summary>
    public interface ICaveDweller : ICampFoe
    {
        /// <summary>After the player: the music hears it as being hunted, and the fight is held between its strikes.</summary>
        bool AwareOfPlayer { get; }
        /// <summary>After nobody and doing nothing much: it may give its place to a lair nearer the player.</summary>
        bool Idle { get; }
    }

    /// <summary>
    /// The creatures of the cave networks on the worlds of the solar system (Ralph loop pass 11, gap 13): the Blind stalker
    /// (pass 11), which hunts by ear, and the Cave hunter (pass 12), which hunts by sight, one to a network, in a dark room
    /// of its own (<see cref="CaveField"/>; which of the two is the network's own seeded draw, <see cref="CaveField.KindOf"/>).
    /// More of the networks are lived in at each ante, as on the land; this wakes a network's animal when the player comes
    /// near its room and its walls are up, puts it away when they leave, and remembers the ones that were killed for the
    /// rest of the run.
    ///
    /// - An animal is a child of its world, so it is carried round with it, and walks the network's own floor
    ///   (<see cref="CaveFooting"/>), which needs no colliders, so it keeps to the cave however far off it is awake.
    /// - Never woken where the player could see it appear, near or far: rock must stand between their eye and its room and
    ///   where it will lie. None is woken while they are in the ship.
    /// - At most <see cref="CaveFieldRules.liveCap"/> at once, one woken a think; one lying still far off gives its place
    ///   to a lair nearer the player (<see cref="CaveFieldRules.giveWayBy"/>).
    /// - The whole network is its range (<see cref="CaveFieldRules.roam"/>), and it walks with a footing of its own
    ///   (<see cref="CaveFooting.OneWalker"/>).
    /// - Every animal is told who pays for it (<see cref="CreatureCredit"/>): its kind, its world and a claim per network,
    ///   so a kill counts toward the ante once a run.
    /// </summary>
    public sealed class CaveCreatures : MonoBehaviour
    {
        sealed class World
        {
            public List<CaveHaunt> Haunts;
            /// <summary>Each world network, in the order the haunts count them.</summary>
            public List<CaveNetwork> Networks;
            /// <summary>The middle of each haunt's room's floor, in the world's own space.</summary>
            public Vector3[] Places;
            public bool[] Gone, Awake;
            public Transform Root;
            /// <summary>The world's id, for claims ("Mars").</summary>
            public string Id;
        }

        sealed class Live
        {
            /// <summary>The animal (Unity's own null says it was destroyed), and the same as a cave creature.</summary>
            public MonoBehaviour Who;
            public ICaveDweller Dweller;
            public int Body, Haunt;
        }

        SolarSystemWorld _world;
        CreatureConfig _config;
        readonly Dictionary<int, World> _worlds = new Dictionary<int, World>();
        readonly List<Live> _live = new List<Live>();
        float _nextThink;

        /// <summary>Cave creatures awake right now.</summary>
        public int LiveCount => _live.Count;

        /// <summary>
        /// True while a cave creature awake is after the player (it has heard them, or, hurt, knows where they were): the
        /// music hears it as being hunted, and holds its fight between its lunges.
        /// </summary>
        public bool AnyAware
        {
            get
            {
                for (int i = 0; i < _live.Count; i++)
                {
                    Live l = _live[i];
                    if (l.Who != null && l.Dweller.AwareOfPlayer) return true;
                }
                return false;
            }
        }

        /// <summary>
        /// One of its creatures is fighting the camps within <see cref="CampFightRules.nearFight"/> of the player: a fight
        /// beside them if not with them, as for the land's.
        /// </summary>
        public bool FightNear
        {
            get
            {
                Transform eye = CombatWorld.PlayerPresent ? CombatWorld.PlayerEye : null;
                if (eye == null) return false;
                float near = CampFight.Rules.nearFight;
                for (int i = 0; i < _live.Count; i++)
                {
                    Live l = _live[i];
                    if (l.Who == null || !l.Dweller.Alive || l.Dweller.Camp.Person == null) continue;
                    if ((l.Dweller.AimPoint - eye.position).sqrMagnitude <= near * near) return true;
                }
                return false;
            }
        }

        static readonly Planets.CaveStyle[] CaveStyles = { Planets.CaveStyle.LavaTube, Planets.CaveStyle.Karst, Planets.CaveStyle.Ice };

        public static CaveCreatures Build(SolarSystemWorld world, CreatureConfig config)
        {
            var go = new GameObject("Cave creatures");
            go.transform.SetParent(world.transform, false);
            var caves = go.AddComponent<CaveCreatures>();
            caves._world = world;
            caves._config = config;
            // Read the models while the run is being got ready, not on the frame the first one comes into range.
            if (config != null && config.caves.creaturesInCaves)
            {
                // (Whichever kinds the kinds of cave can hold: the lava tubes, the karst and the ice.)
                bool hunters = false, stalkers = false;
                foreach (Planets.CaveStyle style in CaveStyles)
                {
                    float share = config.caves.HunterShare(style);
                    hunters |= share > 0f;
                    stalkers |= share < 1f;
                }
                if (stalkers) ModelLibrary.MaterialFor(CaveField.ModelOf(CaveKind.Stalker));
                if (hunters) ModelLibrary.MaterialFor(CaveField.ModelOf(CaveKind.Hunter));
            }
            return caves;
        }

        /// <summary>The haunts on a body, once its ground is built. Null if it has no cave creatures.</summary>
        public IReadOnlyList<CaveHaunt> HauntsOn(int body) => WorldOf(body)?.Haunts;

        World WorldOf(int body)
        {
            if (_worlds.TryGetValue(body, out World w)) return w;
            PlanetSurface surface = _world.Planets != null ? _world.Planets.SurfaceOf(body) : null;
            if (surface == null)
            {
                _worlds[body] = null;
                return null;
            }
            if (!surface.Ready || surface.Terrain == null) return null;   // not built yet: ask again later
            var networks = new List<CaveNetwork>();
            PlanetTerrain terrain = surface.Terrain;
            for (int c = 0; c < terrain.Caves.Count; c++)
                if (terrain.Caves[c].Network != null) networks.Add(terrain.Caves[c].Network);
            string id = surface.Body.Spec.id;
            // A handful of rooms to look over: quick enough to do here, once a world.
            List<CaveHaunt> haunts = CaveField.Build(_config.caves, GameSession.Stream("cave.creatures." + id), networks);
            if (haunts.Count == 0)
            {
                _worlds[body] = null;
                return null;
            }
            w = new World { Haunts = haunts, Networks = networks, Id = id };
            w.Places = new Vector3[haunts.Count];
            for (int i = 0; i < haunts.Count; i++)
                w.Places[i] = SpaceConvert.ToVector3(networks[haunts[i].Network].Chambers[haunts[i].Room].Floor);
            w.Gone = new bool[haunts.Count];
            w.Awake = new bool[haunts.Count];
            var root = new GameObject("Cave creatures");
            root.transform.SetParent(surface.Body.transform, false);
            w.Root = root.transform;
            _worlds[body] = w;
            return w;
        }

        void Update()
        {
            if (_world == null || _config == null) return;
            // A cave creature after the player is a fight for the rest of the game too (the readout, the tips, the
            // restless camps), as a sighting is: said every frame one is.
            if (_live.Count > 0 && (AnyAware || FightNear)) CombatWorld.CreatureAwareAt = Time.time;
            if (Time.time < _nextThink) return;
            _nextThink = Time.time + 0.5f;
            Think();
        }

        void Think()
        {
            SolarSystem system = _world.System;
            GravityBody focus = system != null ? system.Focus : null;
            int body = focus != null ? focus.Neighbourhood : -1;
            PlanetSurface surface = body > 0 && _world.Planets != null ? _world.Planets.SurfaceOf(body) : null;
            CaveFieldRules rules = _config.caves;
            World w = rules.creaturesInCaves && surface != null && surface.Ready ? WorldOf(body) : null;
            Transform here = w != null ? surface.Body.transform : null;
            Vector3 at = here != null ? here.InverseTransformPoint(focus.transform.position) : Vector3.zero;

            // Put away whoever the player has left behind (or everyone, on leaving the world).
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Live l = _live[i];
                if (l.Who == null)
                {
                    _live.RemoveAt(i);
                    continue;
                }
                bool stay = here != null && l.Body == body && (here.InverseTransformPoint(l.Who.transform.position) - at).sqrMagnitude < rules.sleepRange * rules.sleepRange;
                if (!stay) PutAway(i);
            }
            // None is woken for a fly-past: nobody in the ship can reach one.
            if (w == null || rules.liveCap <= 0 || OrbitalAnte.Ship.Astronaut.PlayerInShip) return;

            // The nearest haunt in range that is lived in at this ante and whose walls are up, one a think.
            int ante = EnemySpawner.PressureAnte;
            int best = -1;
            float nearest = rules.wakeRange * rules.wakeRange;
            for (int h = 0; h < w.Haunts.Count; h++)
            {
                if (w.Awake[h] || w.Gone[h] || !CaveField.Inhabited(rules, w.Haunts[h], ante)) continue;
                float d = (w.Places[h] - at).sqrMagnitude;
                if (d >= nearest || !surface.NetworkReady(w.Networks[w.Haunts[h].Network])) continue;
                nearest = d;
                best = h;
            }
            if (best < 0) return;
            CaveHaunt haunt = w.Haunts[best];
            CaveNetwork network = w.Networks[haunt.Network];
            Vec3d eye = EyeIn(here, at);
            // The slot is the Deck's, not the design's: one lying still far off gives it up to a lair nearer by giveWayBy.
            // Asked first, so a full slot with nobody to give way costs nothing more (Ralph loop pass 12's Deck review).
            int idle = -1;
            if (_live.Count >= rules.liveCap)
            {
                idle = GiveWay(body, here, at, eye, Mathf.Sqrt(nearest), rules);
                if (idle < 0) return;
            }
            Transform world = surface.Body.transform;
            var footing = new CaveFooting(world, surface, network, haunt.Room) { OneWalker = true };
            Vector3 place = PlaceIn(world, network, footing, haunt, out Quaternion facing);
            // Never where the player could watch it appear, near or far: it waits until rock stands between their eye and
            // both the middle of its room and where it will lie.
            Vec3d lies = SpaceConvert.ToVec3d(here.InverseTransformPoint(place));
            if (CaveField.InView(network, eye, haunt.Room) || !CaveField.RockBetween(network, eye, lies + lies.Normalized * 0.5)) return;
            if (idle >= 0) PutAway(idle);
            Wake(w, surface, body, best, footing, place, facing);
        }

        /// <summary>Where the player's eye is, in their world's space (a standing eye over the place followed if there is none).</summary>
        static Vec3d EyeIn(Transform here, Vector3 at)
        {
            Transform eye = CombatWorld.PlayerPresent ? CombatWorld.PlayerEye : null;
            if (eye != null) return SpaceConvert.ToVec3d(here.InverseTransformPoint(eye.position));
            Vec3d feet = SpaceConvert.ToVec3d(at);
            return feet + feet.Normalized * 1.6;
        }

        /// <summary>
        /// The one awake that may give up its place to a lair <paramref name="nearer"/> metres from the player: after nobody
        /// (<see cref="ICaveDweller.Idle"/>), further off than that by <see cref="CaveFieldRules.giveWayBy"/>, with rock between
        /// it and the player's eye. -1 if none.
        /// </summary>
        int GiveWay(int body, Transform here, Vector3 at, Vec3d eye, float nearer, CaveFieldRules rules)
        {
            float least = nearer + Mathf.Max(0f, rules.giveWayBy);
            for (int i = 0; i < _live.Count; i++)
            {
                Live l = _live[i];
                if (l.Who == null || l.Body != body || !l.Dweller.Idle) continue;
                Vector3 its = here.InverseTransformPoint(l.Who.transform.position);
                if ((its - at).sqrMagnitude < least * least) continue;
                if (!_worlds.TryGetValue(l.Body, out World was) || was == null) continue;
                Vec3d lies = SpaceConvert.ToVec3d(its);
                if (!CaveField.RockBetween(was.Networks[was.Haunts[l.Haunt].Network], eye, lies + lies.Normalized * 0.5)) continue;
                return i;
            }
            return -1;
        }

        void PutAway(int i)
        {
            Live l = _live[i];
            if (_worlds.TryGetValue(l.Body, out World was) && was != null) was.Awake[l.Haunt] = false;
            Playtest.PlaytestHooks.PutAway(l.Who);
            Destroy(l.Who.gameObject);
            _live.RemoveAt(i);
        }

        /// <summary>
        /// Where a haunt's animal lies when woken (world space): somewhere on its room's floor, facing some seeded way, both
        /// from the haunt's own seed, on the floor as it really is (the room's planned floor keeps a little of the walls'
        /// lumps, a tenth of a metre or so either way), turned until its whole body lies in the cave's air
        /// (<see cref="CaveField.LieIn"/>).
        /// </summary>
        static Vector3 PlaceIn(Transform world, CaveNetwork network, CaveFooting footing, in CaveHaunt haunt, out Quaternion facing)
        {
            Vec3d at = CaveField.LieIn(network, haunt, out Vec3d way, out _);
            Vector3 place = world.TransformPoint(SpaceConvert.ToVector3(at));
            Vector3 up = footing.Up(place);
            Vector3 along = Vector3.ProjectOnPlane(world.TransformDirection(SpaceConvert.ToVector3(way)), up);
            if (along.sqrMagnitude < 1e-6f) along = Vector3.ProjectOnPlane(world.right, up);
            facing = Quaternion.LookRotation(along.normalized, up);
            return place;
        }

        void Wake(World w, PlanetSurface surface, int body, int index, CaveFooting footing, Vector3 place, Quaternion facing)
        {
            CaveHaunt haunt = w.Haunts[index];
            CaveFieldRules rules = _config.caves;
            string kind = CaveField.ModelOf(haunt.Kind);
            var credit = new CreatureCredit(kind, body, TaskIds.CaveCreature(w.Id, haunt.Network));
            World there = w;
            int hauntIndex = index;
            MonoBehaviour who;
            ICaveDweller dweller;
            if (haunt.Kind == CaveKind.Hunter)
            {
                // It hunts by sight, anywhere in its network (the stalker's territory dial is the stalker's).
                Hunter hunter = Hunter.Create(place, facing, w.Root, _config, haunt.Seed, "Hunter " + haunt.Network);
                if (hunter == null)
                {
                    // No model in this build: do not ask again.
                    w.Gone[index] = true;
                    return;
                }
                hunter.Footing = footing;
                hunter.Steepest = rules.steepest;
                hunter.Credit = credit;
                hunter.Died += _ => there.Gone[hauntIndex] = true;
                who = hunter;
                dweller = hunter;
            }
            else
            {
                Stalker stalker = Stalker.Create(place, facing, w.Root, _config, "Stalker " + haunt.Network);
                if (stalker == null)
                {
                    w.Gone[index] = true;
                    return;
                }
                stalker.Footing = footing;
                stalker.Steepest = rules.steepest;
                stalker.SoldierNoise = rules.soldierNoise;
                // A soldier's shot is as loud to it as the player's own and heard as long, from the one dial (Ralph loop pass
                // 13): a gunfight in its cave is a sound it goes to.
                Spacewalk.StanceRules stances = Spacewalk.SuitConfig.Load().stances ?? new Spacewalk.StanceRules();
                stalker.ShotNoise = stances.shotHeard;
                stalker.ShotLoudFor = stances.shotLoudFor;
                stalker.SoldierMemory = rules.soldierMemory;
                // The whole network is its range unless the dial gives it a territory.
                stalker.Roam = rules.roam > 0f ? rules.roam : double.PositiveInfinity;
                stalker.Credit = credit;
                stalker.Died += _ => there.Gone[hauntIndex] = true;
                who = stalker;
                dweller = stalker;
            }
            w.Awake[index] = true;
            _live.Add(new Live { Who = who, Dweller = dweller, Body = body, Haunt = index });
            if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.Woke(who, kind, surface.Body.Spec.displayName, body);
        }
    }
}
