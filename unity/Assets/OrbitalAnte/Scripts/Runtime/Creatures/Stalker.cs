using System.Collections.Generic;
using OrbitalAnte.AI;
using OrbitalAnte.Core;
using OrbitalAnte.Dismemberment;
using OrbitalAnte.Enemies;
using OrbitalAnte.Gore;
using OrbitalAnte.Look;
using OrbitalAnte.Planets;
using OrbitalAnte.Player;
using OrbitalAnte.Space;
using UnityEngine;

namespace OrbitalAnte.Creatures
{
    /// <summary>One hitbox of a Blind stalker: its head, a length of body or tail, a leg (either bone) or a gill.</summary>
    public sealed class StalkerPart : MonoBehaviour, IHittable
    {
        [System.NonSerialized] public Stalker Owner;
        [System.NonSerialized] public StalkerPiece Piece;
        /// <summary>Which length (0 to 10), which leg (0 to 3) or which gill (0 or 1).</summary>
        [System.NonSerialized] public int Index;

        public HitOutcome Hit(in HitInfo hit) => Owner != null ? Owner.TakeHit(this, hit) : new HitOutcome { Hit = true };

        public string DescribeForDebug()
        {
            if (Owner == null) return "Creature piece";
            StalkerBody body = Owner.Body;
            switch (Piece)
            {
                case StalkerPiece.Head: return "Stalker skull " + Mathf.CeilToInt((float)body.Head);
                case StalkerPiece.Seg: return StalkerLayout.IsTail(Index) ? "Stalker tail" : "Stalker body " + Mathf.CeilToInt((float)body.Trunk);
                case StalkerPiece.Gill: return "Stalker gill";
                default: return "Stalker leg";
            }
        }
    }

    /// <summary>
    /// The Blind stalker in the world: an alien from the olm (Matthew, 17 Nov 2026). The rules are plain C#
    /// (<see cref="StalkerBody"/>, <see cref="StalkerAnimator"/>, <see cref="StalkerBrain"/>); this turns them into
    /// objects, and works out how loud the player is.
    ///
    /// - Its head, eleven lengths, four legs (two bones each) and two gills are each an object and a hitbox. The tail
    ///   comes off where it is shot through; legs and gills come off whole (<see cref="WalkerChunk"/>, shared with the
    ///   other creatures).
    /// - It is not a physics object while alive: its brain moves its head over the ground and the body follows. "Up"
    ///   is its own transform's up, never +Y.
    /// - It is blind: no sight line is ever traced for it. What it gets is how loud the player is and where they are,
    ///   and its brain decides from those what it can hear and feel.
    /// - In a cave network (Ralph loop pass 11, given a <see cref="CaveFooting"/> by <see cref="CaveCreatures"/>) it walks
    ///   the network's own floor, felt for as it goes, and finds its way along the passages anywhere in the network; it
    ///   hears only someone in the cave with it. In the practice range it walks and hunts as it always did.
    /// - It takes part in the camps' fight (pass 10's rules), in a cave and in the practice range alike: a soldier who
    ///   hurts it is the one it goes after, by ear, its bite lands on whoever stands in its jaws, and soldiers' bullets stop
    ///   at it. In its cave it also goes for the nearest sound (Ralph loop pass 13, <see cref="CampEar"/>): a soldier's shot
    ///   in the cave's air is as loud to it as the player's own, so a gunfight it hears draws it unless it hears the player
    ///   nearer. In the practice range it never picks a soldier out itself.
    /// - The player's feet are their eye less its real height over them (<see cref="CombatWorld.PlayerEyeHeight"/>), so a
    ///   player lying flat is bitten where they lie.
    /// </summary>
    public sealed class Stalker : MonoBehaviour, IWindup, ICreature, ICampFoe, ICaveDweller
    {
        /// <summary>Who pays for it, given by whatever woke it; null in the practice range.</summary>
        public CreatureCredit Credit { get; set; }
        /// <summary>Its kind, its model's name, for the aim line (<see cref="WhereToShoot"/>).</summary>
        public string Kind => "Stalker";
        /// <summary>
        /// Whether it could answer the player: in the practice range always; in a cave, until it has been kept from them a
        /// while (<see cref="LandReach"/>): somewhere it cannot follow (out of the cave, held up off its floor) or will not go
        /// on to (beyond a territory the dial gives it, straight over it on another level), so a kill from there pays nothing.
        /// </summary>
        public bool InReach => !(_footing is CaveFooting) || _reach.InReach;
        public StalkerBody Body { get; private set; }
        public StalkerBrain Brain { get; private set; }
        /// <summary>Where its strike comes from, for the visor (UI/WindupCues): its head.</summary>
        public Vector3 WindupPoint => HeadPoint();
        /// <summary>
        /// A lunge at one of the camps' soldiers is no warning to the player until its jaws could reach them too
        /// (<see cref="WarningAim"/>): the visor shows only one at them (its sounds always play).
        /// </summary>
        public WindupStage Windup => isActiveAndEnabled && Alive && _aim.AtPlayer ? _windup.Stage : WindupStage.None;
        public float WindupProgress => _windup.Progress;
        /// <summary>Its lunge is over too soon to step out of part-way, so it always threatens.</summary>
        public bool Threatens => true;
        readonly WindupTrack _windup = new WindupTrack();
        public bool Alive => Body != null && Body.Alive;
        /// <summary>
        /// True while it is after the player: it has heard or felt them (or, hurt, knows where they were) and is listening,
        /// going there, warning, lunging, or getting over one. For the music, the readout and the playtest log. Casting
        /// about for someone it has lost is not.
        /// </summary>
        public bool AwareOfPlayer => Alive && _camp.AfterPlayer && Brain != null && Hunting(Brain.Mode);
        /// <summary>Lying still with nothing to hear and after nobody (a cave may give its place to a lair nearer the player).</summary>
        public bool Idle => Alive && Brain != null && Brain.Mode == StalkerMode.Still && _camp.Person == null;
        /// <summary>Whom it is after, the player or one of the camps' soldiers, and whom its bite last landed on (Ralph loop pass 11).</summary>
        public CampSide Camp => _camp;
        readonly CampSide _camp = new CampSide();
        /// <summary>Whether the warning under way is one at the player (it is after them, or its jaws could reach them).</summary>
        readonly WarningAim _aim = new WarningAim();
        /// <summary>Where a soldier aims at it: the middle of its trunk.</summary>
        public Vector3 AimPoint
        {
            get
            {
                Transform middle = Body != null ? _node[Mathf.Clamp(Body.Kept, 0, 4)] : null;
                return middle != null ? middle.position : HeadPoint();
            }
        }
        public event System.Action<Stalker> Died;

        /// <summary>
        /// What it walks on: flat ground in the practice range (the old rule), a cave network's own floor out on a world
        /// (<see cref="CaveFooting"/>, given by <see cref="CaveCreatures"/>), where its brain finds its way along the passages.
        /// </summary>
        public Footing Footing
        {
            get => _footing;
            set
            {
                _footing = value ?? Footing.Flat;
                if (Brain != null) Brain.Ground = _footing is CaveFooting cave ? new CaveGround(transform, cave, () => Steepest, BiteClimb) : null;
                // In its cave it hears the camps' soldiers fire, in the cave's air (Ralph loop pass 13); the practice range keeps
                // the old rule (only a hurt turns it).
                bool inCave = _footing is CaveFooting;
                _camp.Ear = inCave ? _ear : null;
                _camp.HeardIn = inCave ? InItsAir : null;
            }
        }
        Footing _footing = Footing.Flat;
        /// <summary>The steepest floor it walks in a cave (rise over run, <see cref="CaveStep"/>).</summary>
        public float Steepest { get; set; } = 1.6f;
        /// <summary>
        /// How far from its home it goes after a sound, along the ground (metres): its rules' <c>roamRadius</c> in the
        /// practice range; in a cave whatever woke it says (infinity: anywhere in its network).
        /// </summary>
        public double Roam
        {
            get => Brain != null ? Brain.Roam : double.PositiveInfinity;
            set { if (Brain != null) Brain.Roam = value; }
        }
        /// <summary>How loud a soldier it is after sounds to it between shots (<see cref="CaveFieldRules.soldierNoise"/>).</summary>
        public float SoldierNoise { get; set; } = 1.5f;
        /// <summary>
        /// How loud a soldier's shot is to it, and for how long (Ralph loop pass 13): the player's own shot's figures, the
        /// suit's <c>StanceRules.shotHeard</c> and <c>shotLoudFor</c>, given by whatever woke it.
        /// </summary>
        public float ShotNoise { get; set; } = 2f;
        public float ShotLoudFor { get; set; } = 1.5f;
        /// <summary>Seconds it goes on after a soldier it has stopped hearing, to where it last heard them (<see cref="CaveFieldRules.soldierMemory"/>).</summary>
        public float SoldierMemory { get; set; } = 6f;
        /// <summary>What it hears of the camps' soldiers in its cave (<see cref="CampEar"/>); its hearing set each frame.</summary>
        readonly CampEar _ear = new CampEar();
        readonly LandReach _reach = new LandReach();
        /// <summary>A bite reaches someone standing no more than this above or below where it lands (metres): <see cref="StalkerBrain.BiteHits"/>.</summary>
        const float BiteClimb = 1.2f;
        /// <summary>In a cave: where the player's boots are, to a walker on its floor (<see cref="CaveStep.FootOf"/>), looked at four times a second.</summary>
        CaveFoot _playerFoot;
        float _awayLookedAt = -1f;
        const float AwayLookEvery = 0.25f;
        /// <summary>When a step of its was last refused, or it last gave a place up (game time): for a second after, being near the player is no answer.</summary>
        float _thwartedAt = -1000f;

        static readonly List<Stalker> Everyone = new List<Stalker>();
        public static IReadOnlyList<Stalker> All => Everyone;
        public static void ResetStatics() => Everyone.Clear();

        const string HearSound = "creature.stalker.hear", GapeSound = Windups.StalkerWarning, AimSound = Windups.StalkerAim, LungeSound = "creature.stalker.lunge", ClickSound = "creature.stalker.click";

        StalkerRules _rules;
        readonly StalkerAnimator _animator = new StalkerAnimator();
        readonly StalkerPose _pose = new StalkerPose();
        readonly Transform[] _node = new Transform[StalkerLayout.Nodes];
        readonly Transform[] _leg = new Transform[StalkerLayout.Legs], _shin = new Transform[StalkerLayout.Legs];
        readonly Transform[] _gill = new Transform[StalkerLayout.Gills];
        Transform _jaw;
        // Where it lives and which way is north, in its parent's space (its world's, out on one), so they stay put as the world turns.
        Vector3 _home, _north, _playerWas;
        bool _blocked, _playerKnown, _lookedForPlayer;
        float _playerSpeed, _restedFor, _unposed;
        FpsController _walker;
        PlayerWeapons _guns;
        StalkerMode _lastMode = StalkerMode.Still;
        Material _material;

        /// <summary>Makes a Blind stalker with its head at a place. Null if its model is not in the game.</summary>
        public static Stalker Create(Vector3 position, Quaternion rotation, Transform parent, CreatureConfig config, string name = null)
        {
            if (ModelLibrary.Find(StalkerLayout.Model) == null)
            {
                Debug.LogWarning("Orbital Ante: the Blind stalker's model (Resources/Models/" + StalkerLayout.Model + ") is missing, so none was made.");
                return null;
            }
            var go = new GameObject(name ?? StalkerLayout.Model);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var stalker = go.AddComponent<Stalker>();
            stalker.Build(config != null ? config.stalker : new StalkerRules());
            return stalker;
        }

        void Build(StalkerRules rules)
        {
            _rules = rules;
            Body = new StalkerBody(rules.hp);
            Brain = new StalkerBrain(rules);
            Transform parent = transform.parent;
            _home = parent != null ? parent.InverseTransformPoint(transform.position) : transform.position;
            // "North" for the places it keeps in mind: any fixed direction along the ground will do.
            _north = parent != null ? parent.InverseTransformDirection(transform.forward) : transform.forward;
            _material = ModelLibrary.MaterialFor(StalkerLayout.Model);

            // Its hitboxes move with it every frame: a kinematic body tells the physics so.
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            for (int i = 0; i < StalkerLayout.Nodes; i++)
            {
                bool head = i == 0, tail = !head && StalkerLayout.IsTail(i - 1);
                var node = new GameObject(head ? "Head" : tail ? "Tail " + (i - 1) : "Body " + (i - 1));
                // On the creatures' layer, which soldiers' bullets see too (Ralph loop pass 11: it is in the camps' fight).
                node.layer = Layers.Creature;
                node.transform.SetParent(transform, false);
                _node[i] = node.transform;
                Mesh(head ? StalkerLayout.HeadPiece : StalkerLayout.PieceOf(i - 1), node.transform);
                var box = node.AddComponent<BoxCollider>();
                if (head)
                {
                    box.center = new Vector3(0f, 0f, ((float)StalkerLayout.HeadLength - (float)StalkerLayout.Spacing) * 0.5f);
                    box.size = new Vector3((float)StalkerLayout.HeadHalfWidth * 2f, (float)StalkerLayout.HeadHalfHeight * 2f, (float)StalkerLayout.HeadLength);
                    Tag(node, StalkerPiece.Head, 0);
                }
                else
                {
                    float w = (float)StalkerLayout.Scale(i - 1);
                    float h = (float)StalkerLayout.Tall(i - 1);
                    float halfWide = (float)(tail ? StalkerLayout.TailHalfWidth : StalkerLayout.SegHalfWidth), halfTall = (float)(tail ? StalkerLayout.TailHalfHeight : StalkerLayout.SegHalfHeight);
                    // A length of tail is thin: its box is a little wider than it is drawn, so it can be hit on purpose.
                    box.size = new Vector3(Mathf.Max(0.12f, halfWide * 2f * w), halfTall * 2f * h, (float)StalkerLayout.Spacing);
                    Tag(node, StalkerPiece.Seg, i - 1);
                }
            }
            for (int leg = 0; leg < StalkerLayout.Legs; leg++)
            {
                // Both bones are the same either side (their upper side is turned by the pose), so nothing is mirrored.
                _leg[leg] = Limb(StalkerLayout.LegPiece, "Leg " + leg, (float)StalkerLayout.LegLength, StalkerPiece.Leg, leg);
                _shin[leg] = Limb(StalkerLayout.ShinPiece, "Shin " + leg, (float)StalkerLayout.ShinLength, StalkerPiece.Leg, leg);
            }
            for (int side = 0; side < StalkerLayout.Gills; side++)
            {
                Transform gill = Mesh(StalkerLayout.GillPiece, transform);
                gill.name = side == StalkerLayout.RightSide ? "Right gill" : "Left gill";
                var ball = gill.gameObject.AddComponent<SphereCollider>();
                // The whole tuft, and a little more: it is what you shoot to deafen it.
                ball.center = new Vector3(0f, 0.04f, (float)StalkerLayout.GillLength * 0.55f);
                ball.radius = (float)StalkerLayout.GillLength * 0.5f;
                Tag(gill.gameObject, StalkerPiece.Gill, side);
                _gill[side] = gill;
            }
            // The jaw is only drawn: a hit on it lands on the skull behind it or passes.
            _jaw = Mesh(StalkerLayout.JawPiece, transform, false);
            ModelDetail.Attach(gameObject, StalkerLayout.Model, CreatureDetail.RangeOf(StalkerLayout.Model), true);
            Everyone.Add(this);
            Pose(0.0001f, new StalkerOrders(), Vector3.zero);
        }

        Transform Limb(string piece, string name, float length, StalkerPiece kind, int index)
        {
            Transform limb = Mesh(piece, transform);
            limb.name = name;
            var capsule = limb.gameObject.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            // Thicker than the leg is drawn, so a leg can be picked off on purpose.
            capsule.radius = 0.075f;
            capsule.height = length + 0.08f;
            capsule.center = new Vector3(0f, 0f, length * 0.5f);
            Tag(limb.gameObject, kind, index);
            return limb;
        }

        Transform Mesh(string piece, Transform parent, bool hitbox = true)
        {
            var go = new GameObject(piece);
            go.layer = hitbox ? Layers.Creature : Layers.Gib;
            go.transform.SetParent(parent, false);
            UnityEngine.Mesh shape = ModelLibrary.PartMesh(StalkerLayout.Model, piece);
            // An old model file has no piece of this name: say so, or the body would be hittable and not drawn.
            if (shape == null) Debug.LogWarning("The " + StalkerLayout.Model + " model has no piece called " + piece + ". Build the model again (tools/blender/build_creatures.py).");
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            Quiet(go.AddComponent<MeshRenderer>());
            return go.transform;
        }

        void Quiet(MeshRenderer renderer)
        {
            renderer.sharedMaterial = _material;
            // Like the other enemies, it casts no real-time shadow: on a Deck that would draw it again per cascade.
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        void Tag(GameObject go, StalkerPiece piece, int index)
        {
            var part = go.AddComponent<StalkerPart>();
            part.Owner = this;
            part.Piece = piece;
            part.Index = index;
        }

        void OnEnable() => CampFight.Join(this);
        void OnDisable() => CampFight.Leave(this);
        void OnDestroy() => Everyone.Remove(this);

        static bool Hunting(StalkerMode mode) =>
            mode == StalkerMode.Listen || mode == StalkerMode.Stalk || mode == StalkerMode.Rush || mode == StalkerMode.Gape
            || mode == StalkerMode.Lunge || mode == StalkerMode.Recover || mode == StalkerMode.Reel;

        static Vector3 V(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        static Quaternion Q(QuatD q) => new Quaternion((float)q.X, (float)q.Y, (float)q.Z, (float)q.W);
        static Vec3d D(Vector3 v) => new Vec3d(v.x, v.y, v.z);

        // ------------------------------------------------------------------ every frame

        /// <summary>
        /// How loud the player is to it. In the suit that is the game's own figure (stance, jets, shots). The arena's
        /// player has no stances, so there it is worked out from how fast they move and whether they have just fired:
        /// standing still is silent, a walk is 1, a sprint more, a shot most.
        /// </summary>
        float Noise(Transform eye, float dt)
        {
            if (!_lookedForPlayer)
            {
                _lookedForPlayer = true;
                _walker = eye.GetComponentInParent<FpsController>();
                _guns = eye.GetComponentInChildren<PlayerWeapons>();
                if (_guns == null) _guns = eye.GetComponentInParent<PlayerWeapons>();
            }
            if (_walker == null) return CombatWorld.PlayerHeardFrom;
            Vector3 at = eye.position;
            if (_playerKnown)
            {
                // Along the ground only: a jump or a fall is not a footstep.
                float speed = Vector3.ProjectOnPlane(at - _playerWas, transform.up).magnitude / dt;
                // Eased, so a single odd frame is not a noise.
                _playerSpeed = Mathf.Lerp(_playerSpeed, speed, Mathf.Min(1f, dt * 10f));
            }
            _playerWas = at;
            _playerKnown = true;
            float noise = _playerSpeed < 0.4f ? 0f : Mathf.Clamp(_playerSpeed / 5f, 0.3f, 1.3f);   // a sprint carries further but is not "loud"
            if (_guns != null && Time.time - _guns.LastShotTime < 0.35f) noise = Mathf.Max(noise, 2.2f);
            return noise;
        }

        void Update()
        {
            if (!Alive || GameSession.Paused) return;
            // A long frame is taken as a short one, so a lunge never steps past thin cover or past the player.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            // (Noise is worked out over the frame's real length, or a slow frame would make a walk a sprint.)
            StalkerSenses senses = Senses(Time.deltaTime, out Transform eye, out bool hostile);
            // Whom it is after (Ralph loop pass 11, the camps' rules of pass 10): whoever hurt it last, while it can hear
            // where they are; in its cave the nearest sound, a soldier it hears firing or the player it hears (pass 13, so a
            // player can lure it into a camp); else the player, as before. Never changed in the middle of a warning or a
            // lunge. Whether it hears the player is its brain's own sum on the player's senses, whomever it is after now.
            Vector3 head = HeadPoint();
            bool inCave = _footing is CaveFooting;
            MannequinCombat person = null;
            if (hostile)
            {
                _ear.Hearing = StalkerBrain.HearRange(_rules, Body, 1.0);
                _ear.SoldierNoise = SoldierNoise;
                _ear.ShotNoise = ShotNoise;
                _ear.LoudFor = ShotLoudFor;
                _ear.Memory = SoldierMemory;
                // The player touching it is whom it is after, whatever hold or grudge (pass 13's design review).
                person = _camp.Think(this, head, (float)StalkerBrain.HearRange(_rules, Body, SoldierNoise), _windup.Stage != WindupStage.None,
                                     Brain.Hears(Body, senses), Vector3.Distance(head, eye.position), inCave, inCave, Time.time, Brain.Feels(Body, senses));
            }
            // Back from the soldiers: their bullets told its brain where they were, never where the player is.
            if (_camp.LeftPeople) Brain.Calm(Time.time - _camp.PlayerHurtAt);
            if (person != null)
            {
                // Its ears are on the soldier now: where their feet are, and as loud as a soldier is. In its cave, as loud as a
                // shot while their last one is heard, and silent while it only remembers them (it goes on to where it last
                // heard them, as for the player).
                senses.Hostile = true;
                senses.Player = D(transform.InverseTransformPoint(CampFight.FeetOf(person)));
                senses.Noise = !inCave ? SoldierNoise : _camp.SeesPerson ? _ear.Loudness(Time.time - person.LastShotAt) : 0.0;
                senses.Aloft = false;
            }
            StalkerOrders orders = Brain.Think(Body, senses, dt);
            if (orders.Mode != _lastMode)
            {
                Vector3 at = HeadPoint();
                // Each change the player must notice is heard, in its own sounds (never another creature's or an enemy's).
                if (orders.Mode == StalkerMode.Listen) Audio.AudioDirector.Play(HearSound, at);
                if (orders.Mode == StalkerMode.Lunge) Audio.AudioDirector.Play(LungeSound, at);
                _lastMode = orders.Mode;
            }
            // Each time it takes a new place it clicks, quietly: where you are now is known. Only a place of the player's (pass
            // 13's design review): after a soldier its gills still kick, silently, so the click never lies to someone hiding
            // beside a gunfight it is after.
            else if (orders.Took && orders.Mode != StalkerMode.Still && _camp.AfterPlayer) Audio.AudioDirector.Play(ClickSound, HeadPoint(), 0.5f, 1f);
            // Its warning is heard and seen (UI/WindupCues) until the lunge is over: its own wind-up as its jaw drops, and
            // its mark the very frame it takes aim. One at a soldier is heard, and put on the visor only once its jaws could
            // reach the player where they stand.
            WindupChange change = _windup.Step(Windups.Stalker(orders));
            bool reaches = hostile && !_camp.AfterPlayer && _windup.Stage != WindupStage.None && JawsReach(orders, eye);
            _aim.Step(_windup.Stage, _camp.AfterPlayer, reaches);
            WindupTell.Tell(this, change, GapeSound, AimSound, HeadPoint(), _aim);
            Vector3 moved = Move(orders, dt);
            if (_footing is CaveFooting caveNow) Watch(caveNow, hostile ? eye : null, transform.TransformDirection(moved), _blocked || Brain.HeldBack, dt);
            // Lying still with nothing to hear (most of its life) it is posed five times a second, not every frame:
            // only the tip of its tail and its gills drift then.
            bool resting = orders.Mode == StalkerMode.Still && !orders.Aware;
            _restedFor = resting ? _restedFor + dt : 0f;
            _unposed += dt;
            bool pose = _restedFor < 3f || _unposed >= 0.2f;
            if (pose)
            {
                Pose(_unposed, orders, moved / dt);
                _unposed = 0f;
            }
            // Near the player, on a frame it has changed, its hitboxes must be where it is drawn when their shot is
            // traced: its legs and gills are thin.
            bool changed = moved != Vector3.zero || orders.TurnRate != 0.0 || (pose && !resting);
            // (Whether or not it is after them: in the arena's calm it can still be shot.)
            Transform near = CombatWorld.PlayerEye;
            if (changed && near != null && (near.position - transform.position).sqrMagnitude < 900f) Physics.SyncTransforms();
            if (orders.Snap) Snap(eye, hostile);
        }

        /// <summary>
        /// Whether it is kept from the player (in a cave): how far off they are along the ground and above it, whether its
        /// step was refused or it will not go on (beyond where it roams, under them on another level), and whether it gained
        /// on them. Routed along the passages it may go away from them for a while: a second of that neither counts nor clears.
        /// A player somewhere it cannot follow at all (out of the cave, or held up off its floor) is out of its reach however
        /// near and whatever it is doing, and a second spent wholly there counts as kept (<see cref="LandReach.Step"/>).
        /// </summary>
        void Watch(CaveFooting cave, Transform eye, Vector3 moved, bool refused, float dt)
        {
            if (eye == null)
            {
                _reach.Reset();
                return;
            }
            Vector3 up = transform.up, to = PlayerFeet(eye, up) - transform.position;
            float rise = Vector3.Dot(to, up);
            Vector3 flat = to - up * rise;
            float across = flat.magnitude;
            float gained = across > 1e-3f ? Vector3.Dot(moved, flat / across) : 0f;
            // After a soldier, its steps say nothing about the player: its judgement is kept, and a player high above it is
            // out of its reach.
            if (!_camp.AfterPlayer) _reach.Busy(across, rise, BiteClimb, Steepest);
            else
            {
                // Hunting them or holding a place it will not go on from: judged as on the land. Somewhere it cannot follow:
                // kept, whatever it is doing.
                // Casting about since it gave up a place it could not get to is still being kept from them: no ground it gains
                // then counts, and every second of it is kept (each search used to reset the count). Stopped within the last
                // second, being near them is no answer (a shaft's mouth between them).
                bool gaveUp = Brain.GaveUp;
                if (refused || gaveUp) _thwartedAt = Time.time;
                bool after = AwareOfPlayer || Brain.HeldBack || gaveUp;
                _reach.Step(after, refused || gaveUp, across, rise, gaveUp ? Mathf.Min(0f, gained) : gained, _rules.lungeReach, BiteClimb, dt, CaveStep.CannotFollow(PlayerFoot(cave, eye), CombatWorld.PlayerOnJets),
                            Time.time - _thwartedAt > (float)LandReach.Window);
            }
        }

        /// <summary>
        /// Where its jaws will shut (<see cref="StalkerOrders.JawsAhead"/> along its heading) could reach the player standing
        /// where they are, by its bite's own reach and <see cref="WarningAim.Margin"/>: for the visor, while it lunges at
        /// someone else.
        /// </summary>
        bool JawsReach(in StalkerOrders orders, Transform eye)
        {
            Vector3 up = transform.up, at = transform.position + transform.forward * (float)orders.JawsAhead;
            Vector3 apart = PlayerFeet(eye, up) - at;
            float high = Vector3.Dot(apart, up);
            return WarningAim.BiteReaches((apart - up * high).magnitude, high, _rules.biteRadius, BiteClimb, BiteClimb);
        }

        /// <summary>
        /// Its jaws shut: whoever of the camps stands in them is bitten (Ralph loop pass 11, by the same reach and never
        /// through a wall), whomever it was after; and the player is, if their feet are in its jaws, as always.
        /// </summary>
        void Snap(Transform eye, bool hostile)
        {
            Vector3 up = transform.up, jaws = transform.position + transform.forward * (float)StalkerLayout.Mouth + up * 0.25f;
            CampFight.StrikeAt(this, _camp, jaws, HeadPoint(), CampFight.Rules.bite, _rules.biteRadius);
            if (hostile && Brain.BiteHits(D(transform.InverseTransformPoint(PlayerFeet(eye, up))))) Bite(eye, _rules.biteDamage);
        }

        /// <summary>Where the player's boots are: their eye less its real height over them (low when they crouch or lie flat).</summary>
        static Vector3 PlayerFeet(Transform eye, Vector3 up) => eye.position - up * CombatWorld.PlayerEyeHeight;

        /// <summary>
        /// In a cave: whether the player is somewhere it cannot follow (out of the cave's air, over no floor it could reach,
        /// or held up more than its bite's climb over the floor under them), looked at four times a second.
        /// </summary>
        CaveFoot PlayerFoot(CaveFooting cave, Transform eye)
        {
            if (_awayLookedAt >= 0f && Time.time - _awayLookedAt < AwayLookEvery) return _playerFoot;
            _awayLookedAt = Time.time;
            _playerFoot = CaveStep.FootOf(cave.Network, Held(cave, PlayerFeet(eye, cave.Up(eye.position))), BiteClimb);
            return _playerFoot;
        }

        bool PlayerAway(CaveFooting cave, Transform eye) => PlayerFoot(cave, eye) != CaveFoot.OnFloor;

        /// <summary>Whether someone whose boots are here is in its cave's air, where it hears them (the soldiers; Ralph loop pass 13).</summary>
        bool InItsAir(Vector3 feet) => _footing is CaveFooting cave && CaveStep.InCave(cave.Network, Held(cave, feet));

        StalkerSenses Senses(float dt, out Transform eye, out bool hostile)
        {
            Transform parent = transform.parent;
            Vector3 home = parent != null ? parent.TransformPoint(_home) : _home, north = parent != null ? parent.TransformDirection(_north) : _north;
            var senses = new StalkerSenses { Blocked = _blocked, Home = D(transform.InverseTransformPoint(home)), North = D(transform.InverseTransformDirection(north)) };
            eye = CombatWorld.PlayerPresent ? CombatWorld.PlayerEye : null;
            hostile = eye != null && !CombatWorld.EnemiesHoldFire;
            if (hostile)
            {
                senses.Hostile = true;
                Vector3 feet = PlayerFeet(eye, transform.up);
                senses.Player = D(transform.InverseTransformPoint(feet));
                // (Asked with no time passed, by a hit, it is only wanted for where the player is.)
                if (dt > 0f)
                {
                    senses.Noise = Noise(eye, dt);
                    if (_footing is CaveFooting cave)
                    {
                        // In a cave it hears only someone in the cave's air with it: footsteps on the ground over it, or outside
                        // a way in, are not its to hear. (Pain still tells it where they were: see TakeHit.)
                        if (!CaveStep.InCave(cave.Network, Held(cave, feet))) senses.Noise = 0.0;
                        // Held up off its floor (jets) or out of the cave, they are where its jaws cannot follow.
                        senses.Aloft = PlayerAway(cave, eye);
                    }
                }
            }
            else if (dt > 0f)
            {
                _playerKnown = false;
                _playerSpeed = 0f;
            }
            return senses;
        }

        Vector3 HeadPoint() => _node[0] != null ? _node[0].position : transform.position;

        /// <summary>
        /// Where its bite is checked for a wall: the chest of someone standing or crouched, the back of someone lying flat,
        /// never the floor under them, which any lump of a cave's floor would hide (Ralph loop pass 12's Unity review).
        /// </summary>
        static Vector3 BitePoint(Transform eye, Vector3 up) => PlayerFeet(eye, up) + up * Mathf.Clamp(CombatWorld.PlayerEyeHeight - 0.35f, 0.3f, 1.3f);

        void Bite(Transform eye, float damage)
        {
            Vector3 from = HeadPoint() + transform.up * 0.2f, chest = BitePoint(eye, transform.up);
            // Never through a wall.
            if (Physics.Linecast(from, chest, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            Audio.AudioDirector.Play("gore.splat", chest, 0.5f, 1.0f);
            PlayerHealth player = CombatWorld.Player;
            Vector3 way = chest - from;
            if (player != null) player.TakeDamage(damage, way.sqrMagnitude > 0.0001f ? way.normalized : transform.forward, StrikeWords.Heard);
        }

        /// <summary>Moves the head; the answer is how far it really went, in its own frame after the turn.</summary>
        Vector3 Move(in StalkerOrders orders, float dt)
        {
            if (_footing is CaveFooting cave) return MoveInCave(cave, orders, dt);
            Vector3 up = transform.up;
            if (orders.TurnRate != 0.0) transform.rotation = Quaternion.AngleAxis((float)orders.TurnRate * Mathf.Rad2Deg * dt, up) * transform.rotation;
            Vector3 local = V(orders.Velocity) * dt;
            // What stopped it last frame is asked about again only when it next tries to move, so it can turn away.
            if (local.sqrMagnitude <= 0f) { _blocked = false; return Vector3.zero; }
            Vector3 to = transform.position + transform.TransformDirection(local);
            // Stopped by anything in front of its head; the check is kept clear of the ground it is on.
            // The whole step is swept, so a long frame of a lunge never carries it through thin cover.
            Vector3 step = to - transform.position, probe = up * 0.46f + transform.forward * 0.36f;
            if (Physics.CheckSphere(to + probe, 0.24f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                || Physics.SphereCast(transform.position + probe, 0.24f, step.normalized, out _, step.magnitude, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                _blocked = true;
                return Vector3.zero;
            }
            // Stay on the ground: look for it from above where it is going.
            if (Physics.Raycast(to + up * 3f, -up, out RaycastHit ground, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                // A step up or down of more than a shin is a wall to it for now (it is placed on level ground).
                if (Mathf.Abs(Vector3.Dot(ground.point - to, up)) > 0.3f)
                {
                    _blocked = true;
                    return Vector3.zero;
                }
                to = ground.point;
            }
            _blocked = false;
            transform.position = to;
            return local;
        }

        /// <summary>
        /// In a cave network (Ralph loop pass 11): its floor and walls are the network's own shape, felt for as it goes
        /// (<see cref="CaveGround.Walk"/>, shared with the Cave hunter). The answer is how far it really went, in its own frame
        /// after the turn, the climb included, so its body follows the floor up and down.
        /// </summary>
        Vector3 MoveInCave(CaveFooting cave, in StalkerOrders orders, float dt) => CaveGround.Walk(transform, cave, V(orders.Velocity), orders.TurnRate, dt, Steepest, out _blocked);

        /// <summary>A point in world space in its world's own space (the network's), as the network's sums want it.</summary>
        static Vec3d Held(CaveFooting cave, Vector3 world) => CaveGround.Held(cave, world);

        void Pose(float dt, in StalkerOrders orders, Vector3 velocity)
        {
            var input = new StalkerAnimInput { Velocity = D(velocity), TurnRate = orders.TurnRate, Mode = orders.Mode, T = orders.T, HasPlace = orders.HasPlace, Place = orders.Place, Aware = orders.Aware, Took = orders.Took, FollowPath = _footing is CaveFooting };
            _animator.Update(Body, input, dt, _pose);
            for (int i = 0; i < _pose.Nodes; i++)
                if (_node[i] != null) _node[i].SetLocalPositionAndRotation(V(_pose.NodePosition[i]), Q(_pose.NodeRotation[i]));
            for (int leg = 0; leg < StalkerLayout.Legs; leg++)
            {
                if (_leg[leg] != null) _leg[leg].SetLocalPositionAndRotation(V(_pose.LegPosition[leg]), Q(_pose.LegRotation[leg]));
                if (_shin[leg] != null) _shin[leg].SetLocalPositionAndRotation(V(_pose.ShinPosition[leg]), Q(_pose.ShinRotation[leg]));
            }
            for (int side = 0; side < StalkerLayout.Gills; side++)
                if (_gill[side] != null) _gill[side].SetLocalPositionAndRotation(V(_pose.GillPosition[side]), Q(_pose.GillRotation[side]));
            if (_jaw != null) _jaw.SetLocalPositionAndRotation(V(_pose.JawPosition), Q(_pose.JawRotation));
        }

        // ------------------------------------------------------------------ being hit

        public HitOutcome TakeHit(StalkerPart part, in HitInfo hit)
        {
            var outcome = new HitOutcome { Hit = true };
            if (!Alive) return outcome;
            outcome.Enemy = true;
            outcome.Target = this;
            // A soldier's bullet turns it on that soldier; the player's, on the player (CampSide). Only the player's hit
            // tells its brain where the player is.
            bool byPlayer = hit.By == null;
            _camp.HurtBy(hit.By, Time.time);
            StalkerHit result;
            bool soft = false;
            switch (part.Piece)
            {
                case StalkerPiece.Leg:
                    result = Body.HitLeg(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Stalker leg";
                    if (result.LegLost >= 0) LoseLeg(result.LegLost, hit.Direction);
                    break;
                case StalkerPiece.Gill:
                    result = Body.HitGill(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Stalker gill";
                    if (result.GillLost >= 0)
                    {
                        LoseGill(result.GillLost, hit.Direction);
                        // Its ear torn off: it reels, and a warning under way is over (not twice running).
                        if (Brain.Reel()) _animator.Flinch(new Vec3d(-StalkerLayout.Sign(result.GillLost) * 2.0, 1.0, -1.5));
                    }
                    break;
                case StalkerPiece.Seg:
                    result = Body.HitSeg(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = StalkerLayout.IsTail(part.Index) ? "Stalker tail" : "Stalker body";
                    soft = !StalkerLayout.IsTail(part.Index);
                    if (result.TailCutAt >= 0) CutTail(result.TailCutAt, hit);
                    break;
                default:
                    result = Body.HitHead(hit.Damage);
                    outcome.Label = "Stalker skull";
                    break;
            }
            outcome.Severed = result.Lost;
            bool killed = result.Killed;
            // A one-hit-kill gun kills wherever it lands, after the struck piece has taken its hit.
            if (hit.Lethal && !killed) killed = Body.HitHead(0, lethal: true).Killed;
            // Where it landed, for the hit marker: the trunk rings gold, the skull only knocks (WhereToShoot).
            outcome.Zone = WhereToShoot.Stalker(part.Piece, part.Index);
            bool armour = outcome.Zone == HitZone.Armour;
            if (!killed)
            {
                // Pain tells it where, as a shot's noise would: it comes at whoever did it. (A soldier's shot is answered by
                // ear: the next frame it is after that soldier, if it can hear where they are.)
                StalkerSenses senses = Senses(0f, out Transform eye, out bool hostile);
                if (byPlayer && hostile) Brain.Hurt(senses, senses.Player);
            }
            Vector3 push = transform.InverseTransformDirection(hit.Direction);
            _animator.Flinch(new Vec3d(push.x, 0.4, push.z) * (outcome.Severed ? 1.5 : 0.4));
            _restedFor = 0f;
            GoreFx gore = GoreFx.Instance;
            // The skull says it is bone: no blood, a dull knock, until it breaks. Everything else bleeds.
            if (armour && !killed) Audio.AudioDirector.Play("impact.armor", hit.Point, 0.7f, 0.8f);
            else if (gore != null) gore.Burst(hit.Point, -hit.Direction, outcome.Severed ? 16 : soft ? 9 : 4, outcome.Severed ? 6f : soft ? 4.5f : 3f);
            if (killed)
            {
                outcome.Killed = true;
                // Killed by a soldier's bullet: still the player's kill if they hurt it lately (Tasks.TaskDirector).
                CampFight.Died(this, hit);
                Burst(hit);
            }
            // Hitstop and shake only when something came off or it died, as for people (Part B: on a limb popping): a hit
            // that takes nothing off is 0, or every shot on a creature froze the game for 50 ms (pass 7).
            outcome.Juice = outcome.Killed ? 1f : outcome.Severed ? (part.Piece == StalkerPiece.Seg ? 0.8f : 0.5f) : 0f;
            return outcome;
        }

        Transform LooseParent => CombatWorld.DropParent != null ? CombatWorld.DropParent : transform.parent;

        void LoseLeg(int index, Vector3 direction)
        {
            Transform leg = _leg[index], shin = _shin[index];
            if (leg == null) return;
            _leg[index] = _shin[index] = null;
            Transform seg = _node[StalkerLayout.NodeOf(index)];
            float s = (float)StalkerLayout.Sign(index);
            Vector3 up = transform.up, outward = seg != null ? seg.TransformDirection(new Vector3(s, 0.2f, 0f).normalized) : up;
            // The wound on the body, looking out along where the leg was, and on the leg, looking back.
            if (seg != null) Wound(seg, V(StalkerLayout.HipOf(index)), Quaternion.LookRotation(new Vector3(s, -0.3f, 0f), Vector3.up), (float)StalkerLayout.LegRadius * 1.4f);
            WalkerChunk chunk = Throw(leg, "Stalker leg", 2f, direction * 3f + outward * Random.Range(3f, 5f) + up * Random.Range(2f, 4f));
            // The lower leg goes with the upper, still joined at the knee.
            if (shin != null) Loosen(shin, chunk.transform);
            Wound(leg, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), (float)StalkerLayout.LegRadius * 1.4f);
            Pop(chunk.transform.position, outward, 10, "gore.pop.medium");
        }

        void LoseGill(int side, Vector3 direction)
        {
            Transform gill = _gill[side];
            if (gill == null) return;
            _gill[side] = null;
            Transform head = _node[0];
            float s = (float)StalkerLayout.Sign(side);
            Vector3 up = transform.up, outward = head != null ? head.TransformDirection(new Vector3(s, 0.3f, -0.3f).normalized) : up;
            if (head != null) Wound(head, V(StalkerLayout.GillRootOf(side)), Quaternion.LookRotation(new Vector3(s, 0.2f, -0.6f), Vector3.up), 0.06f);
            WalkerChunk chunk = Throw(gill, "Stalker gill", 0.8f, direction * 2f + outward * Random.Range(3f, 5f) + up * Random.Range(2f, 4f));
            Pop(chunk.transform.position, outward, 12, "gore.pop.small");
        }

        /// <summary>The tail comes off at a length: everything from there back leaves in one stiff piece.</summary>
        void CutTail(int from, in HitInfo hit)
        {
            Vector3 up = transform.up;
            Transform kept = _node[from];
            float cutWide = (float)StalkerLayout.WoundSize(from), cutAt = (float)(StalkerLayout.Spacing * 0.5 + StalkerLayout.WoundOut);
            if (kept != null) Wound(kept, new Vector3(0f, 0f, -cutAt), Quaternion.Euler(0f, 180f, 0f), Mathf.Max(0.05f, from > 0 ? (float)StalkerLayout.WoundSize(from - 1) : cutWide));
            WalkerChunk chunk = null;
            for (int seg = from; seg < StalkerLayout.Segs; seg++)
            {
                Transform node = _node[seg + 1];
                if (node == null) continue;
                _node[seg + 1] = null;
                if (chunk == null)
                {
                    chunk = Throw(node, "Stalker tail", 4f, hit.Direction * 2f + node.right * Random.Range(-2.5f, 2.5f) + up * Random.Range(3f, 5f) - node.forward * Random.Range(1f, 2.5f));
                    Wound(node, new Vector3(0f, 0f, cutAt), Quaternion.identity, Mathf.Max(0.05f, cutWide));
                }
                else Loosen(node, chunk.transform);
            }
            Vector3 at = kept != null ? kept.position : transform.position;
            Pop(at, hit.Direction, 24, "gore.pop.big");
        }

        void Pop(Vector3 at, Vector3 way, int drops, string sound)
        {
            GoreFx gore = GoreFx.Instance;
            if (gore != null) gore.Burst(at, way, drops, 5f);
            Audio.AudioDirector.Play(sound, at, 0.9f, Random.Range(0.85f, 1.05f));
        }

        /// <summary>A piece leaves the animal as a loose physics object.</summary>
        WalkerChunk Throw(Transform piece, string name, float mass, Vector3 velocity)
        {
            WalkerChunk chunk = WalkerChunk.Make(name, piece.position, piece.rotation, LooseParent, mass, _rules.pieceLife, _rules.maxLoosePieces);
            Loosen(piece, chunk.transform);
            chunk.Body.linearVelocity = velocity;
            chunk.Body.angularVelocity = Random.onUnitSphere * Random.Range(3f, 8f);
            return chunk;
        }

        static void Loosen(Transform piece, Transform chunk, bool solid = true)
        {
            // What only rides along has its collider switched off before it is moved, so the physics never takes it up.
            if (!solid) foreach (Collider collider in piece.GetComponents<Collider>()) collider.enabled = false;
            piece.SetParent(chunk, true);
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Gib;
            var part = piece.GetComponent<StalkerPart>();
            if (part != null)
            {
                // Destroy waits for the end of the frame; a second pellet this frame must not find the animal through it.
                part.Owner = null;
                Destroy(part);
            }
            GibManager gibs = GibManager.Instance;
            if (solid && gibs != null) foreach (Collider collider in piece.GetComponents<Collider>()) collider.sharedMaterial = gibs.BouncyMaterial;
        }

        void Wound(Transform on, Vector3 at, Quaternion facing, float size)
        {
            Mesh mesh = ModelLibrary.PartMesh(StalkerLayout.Model, StalkerLayout.Stump);
            if (mesh == null) return;
            var go = new GameObject("Wound");
            go.layer = on.gameObject.layer;
            go.transform.SetParent(on, false);
            go.transform.SetLocalPositionAndRotation(at, facing);
            go.transform.localScale = Vector3.one * (size / (float)StalkerLayout.StumpRadius);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Quiet(go.AddComponent<MeshRenderer>());
        }

        /// <summary>It dies: it comes apart at every joint, legs and gills thrown off, and what was inside comes out.</summary>
        void Burst(in HitInfo hit)
        {
            Vector3 up = transform.up;
            int nodes = Body.Kept + 1;
            Vector3 middle = _node[Mathf.Min(nodes - 1, 3)] != null ? _node[Mathf.Min(nodes - 1, 3)].position : transform.position;
            for (int leg = 0; leg < StalkerLayout.Legs; leg++)
                if (_leg[leg] != null) LoseLeg(leg, hit.Direction);
            for (int side = 0; side < StalkerLayout.Gills; side++)
                if (_gill[side] != null) LoseGill(side, hit.Direction);
            for (int i = 0; i < nodes; i++)
            {
                Transform node = _node[i];
                if (node == null) continue;
                _node[i] = null;
                Vector3 away = node.position - middle;
                away = away.sqrMagnitude > 0.0001f ? away.normalized : up;
                Vector3 velocity = away * Random.Range(2f, 5f) + node.right * Random.Range(-3f, 3f) + up * Random.Range(3f, 7f) + hit.Direction * 2f;
                WalkerChunk chunk = Throw(node, i == 0 ? "Stalker head" : "Stalker body", i == 0 ? 8f : 6f, velocity);
                if (i > 0)
                {
                    // Torn apart at every joint: a length has a wound at each end.
                    float size = (float)StalkerLayout.WoundSize(i - 1), out_ = (float)(StalkerLayout.Spacing * 0.5 + StalkerLayout.WoundOut);
                    Wound(node, new Vector3(0f, 0f, out_), Quaternion.identity, size);
                    if (i < nodes - 1) Wound(node, new Vector3(0f, 0f, -out_), Quaternion.Euler(0f, 180f, 0f), size);
                }
                if (i == 0 && _jaw != null)
                {
                    Loosen(_jaw, chunk.transform, false);
                    _jaw = null;
                }
            }
            for (int k = 0; k < StalkerLayout.Meat.Length; k++)
            {
                Mesh mesh = ModelLibrary.PartMesh(StalkerLayout.Model, StalkerLayout.Meat[k]);
                if (mesh == null) continue;
                WalkerChunk chunk = WalkerChunk.Make("Stalker meat", middle + Random.insideUnitSphere * 0.15f, Random.rotation, LooseParent, 3f, _rules.pieceLife, _rules.maxLoosePieces);
                chunk.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                Quiet(chunk.gameObject.AddComponent<MeshRenderer>());
                var ball = chunk.gameObject.AddComponent<SphereCollider>();
                ball.radius = 0.09f;
                chunk.Body.linearVelocity = (Random.onUnitSphere + up).normalized * Random.Range(4f, 8f);
                chunk.Body.angularVelocity = Random.onUnitSphere * 8f;
            }
            GoreFx gore = GoreFx.Instance;
            if (gore != null)
            {
                gore.Burst(middle, up, 50, 9f);
                gore.Burst(middle, hit.Direction, 25, 7f);
            }
            Audio.AudioDirector.Play("gore.pop.torso", middle, 1f, 0.9f);
            ModelDetail.LetGo(gameObject);
            Died?.Invoke(this);
            Everyone.Remove(this);
            Destroy(gameObject);
        }
    }
}
