using System.Collections.Generic;
using OrbitalAnte.AI;
using OrbitalAnte.Core;
using OrbitalAnte.Dismemberment;
using OrbitalAnte.Enemies;
using OrbitalAnte.Gore;
using OrbitalAnte.Look;
using OrbitalAnte.Player;
using OrbitalAnte.Space;
using UnityEngine;

namespace OrbitalAnte.Creatures
{
    /// <summary>One hitbox of a Cave hunter: its head, a segment or a leg.</summary>
    public sealed class HunterPart : MonoBehaviour, IHittable
    {
        [System.NonSerialized] public Hunter Owner;
        [System.NonSerialized] public HunterPiece Piece;
        /// <summary>Which segment (0 to 15) or which leg (0 to 31).</summary>
        [System.NonSerialized] public int Index;

        public HitOutcome Hit(in HitInfo hit) => Owner != null ? Owner.TakeHit(this, hit) : new HitOutcome { Hit = true };

        public string DescribeForDebug()
        {
            if (Owner == null) return "Creature piece";
            HunterBody body = Owner.Body;
            switch (Piece)
            {
                case HunterPiece.Head: return "Hunter head " + Mathf.CeilToInt((float)body.Head);
                case HunterPiece.Seg: return (Index < HunterBody.ForeSegs ? "Hunter fore body " : "Hunter segment ") + Mathf.CeilToInt((float)body.SegHp(Index));
                default: return "Hunter leg " + Mathf.CeilToInt((float)body.LegHp(Index));
            }
        }
    }

    /// <summary>
    /// The Cave hunter in the world: an alien from the giant centipede (Matthew, 17 Nov 2026). The rules are plain C#
    /// (<see cref="HunterBody"/>, <see cref="HunterAnimator"/>, <see cref="HunterBrain"/>); this turns them into
    /// objects.
    ///
    /// - Its head, sixteen segments and thirty-two legs are each an object and a hitbox. A segment that gives way cuts
    ///   it in two: everything from there back comes away as loose pieces (<see cref="WalkerChunk"/>, shared with the
    ///   other creatures) and the head end fights on, shorter.
    /// - It is not a physics object while alive: its brain moves its head over the ground and the body follows. "Up"
    ///   is its own transform's up, never +Y.
    /// - It dies only when its head or its fore body gives way; then it comes apart at every joint.
    /// - In a cave network (Ralph loop pass 12, given a <see cref="CaveFooting"/> by <see cref="CaveCreatures"/>) it walks
    ///   the network's own floor, felt for as it goes (<see cref="CaveGround.Walk"/>, shared with the Blind stalker), finds
    ///   its way along the passages, sees only along lines the network's rock leaves open, and never strikes at the floor
    ///   under someone it cannot follow. In the practice range it walks and hunts as it always did.
    /// - It takes part in the camps' fight (pass 10's rules), in a cave and in the practice range alike: whoever hurt it
    ///   last, and out on a world a soldier it sees much nearer than the player, is whom it goes after; its bite lands on
    ///   whoever stands where its head comes down; soldiers' bullets stop at it.
    /// - The player's feet are their eye less its real height over them (<see cref="CombatWorld.PlayerEyeHeight"/>), so a
    ///   player lying flat is bitten where they lie.
    /// </summary>
    public sealed class Hunter : MonoBehaviour, IWindup, ICreature, ICampFoe, ICaveDweller
    {
        /// <summary>Who pays for it, given by whatever woke it; null in the practice range.</summary>
        public CreatureCredit Credit { get; set; }
        /// <summary>Its kind, its model's name, for the aim line (<see cref="WhereToShoot"/>).</summary>
        public string Kind => "Hunter";
        /// <summary>
        /// Whether it could answer the player: in the practice range always; in a cave, until it has been kept from them a
        /// while (<see cref="LandReach"/>): somewhere it cannot follow (out of the cave, held up off its floor) or will not
        /// get to (straight over it on another level, a place it gave up), so a kill from there pays nothing.
        /// </summary>
        public bool InReach => !(_footing is CaveFooting) || _reach.InReach;
        public HunterBody Body { get; private set; }
        public HunterBrain Brain { get; private set; }
        /// <summary>Where its strike comes from, for the visor (UI/WindupCues): its head.</summary>
        public Vector3 WindupPoint => HeadPoint();
        /// <summary>
        /// A strike at one of the camps' soldiers is no warning to the player until where its head comes down could reach
        /// them too (<see cref="WarningAim"/>): the visor shows only one at them (its sounds always play).
        /// </summary>
        public WindupStage Windup => isActiveAndEnabled && Alive && _aim.AtPlayer ? _windup.Stage : WindupStage.None;
        public float WindupProgress => _windup.Progress;
        /// <summary>The whip of its head is over too soon to step out of part-way, so it always threatens.</summary>
        public bool Threatens => true;
        readonly WindupTrack _windup = new WindupTrack();
        // Its chitter as it sees the player afresh (Ralph loop pass 12's design review): heard long before any warning.
        const string SpotSound = "creature.hunter.spot";
        SpotCall _spot;
        public bool Alive => Body != null && Body.Alive;
        /// <summary>
        /// True while it is after the player (Ralph loop pass 12): it sees them or, hurt, knows where they are, is going to
        /// where it last saw them, or is in a strike and the run back after it. For the music, the readout and the playtest log.
        /// </summary>
        public bool AwareOfPlayer => Alive && _camp.AfterPlayer && Brain != null && Brain.AfterPrey;
        /// <summary>After nobody: wandering, prowling its lair or lying still in it (a cave may give its place to a lair nearer the player).</summary>
        public bool Idle => Alive && Brain != null && Brain.Mode == HunterMode.Run && !Brain.AfterPrey && Brain.Resting && _camp.Person == null;
        /// <summary>Whom it is after, the player or one of the camps' soldiers, and whom its bite last landed on.</summary>
        public CampSide Camp => _camp;
        readonly CampSide _camp = new CampSide();
        /// <summary>Whether the warning under way is one at the player (it is after them, or its head could come down on them).</summary>
        readonly WarningAim _aim = new WarningAim();
        /// <summary>Where a soldier aims at it: the middle of what is left of its body.</summary>
        public Vector3 AimPoint
        {
            get
            {
                Transform middle = Body != null ? _node[Mathf.Clamp((Body.Kept + 1) / 2, 0, HunterLayout.Nodes - 1)] : null;
                return middle != null ? middle.position : HeadPoint();
            }
        }
        public event System.Action<Hunter> Died;

        /// <summary>
        /// What it walks on: flat ground in the practice range (the old rule), a cave network's own floor out on a world
        /// (<see cref="CaveFooting"/>, given by <see cref="CaveCreatures"/>), where its brain finds its way along the passages
        /// and its sight, of the player and of the soldiers, stops at the network's own rock.
        /// </summary>
        public Footing Footing
        {
            get => _footing;
            set
            {
                _footing = value ?? Footing.Flat;
                CaveFooting cave = _footing as CaveFooting;
                if (Brain != null) Brain.Ground = cave != null ? new CaveGround(transform, cave, () => Steepest, BiteClimb) : null;
                // (The soldier's end is looked at, the creature's not: a soldier outside the cave is in rock to it.)
                _camp.Sight = cave != null ? (eye, at) => CampFight.ClearLine(eye, at) && !CaveField.RockBetween(cave.Network, Held(cave, at), Held(cave, eye)) : null;
            }
        }
        Footing _footing = Footing.Flat;
        /// <summary>The steepest floor it walks in a cave (rise over run, <see cref="CaveStep"/>).</summary>
        public float Steepest { get; set; } = 1.6f;
        readonly LandReach _reach = new LandReach();
        /// <summary>Its bite reaches someone standing no more than this above where its head comes down (metres): <see cref="HunterBrain.BiteHits"/>.</summary>
        const float BiteClimb = 1.2f;
        /// <summary>...and no more than this below it.</summary>
        const float BiteBelow = 1.5f;
        /// <summary>In a cave: where the player's boots are, to a walker on its floor (<see cref="CaveStep.FootOf"/>), looked at four times a second.</summary>
        CaveFoot _playerFoot;
        /// <summary>
        /// Where the player stands is looked at once after each of its looks for them, a sixteenth of a second later, so the
        /// two never fall on one frame (Ralph loop pass 12's Deck review); and at once if it has not been for 0.3 s.
        /// </summary>
        float _footAt, _footLookedAt = -1000f;
        bool _footDue = true;
        const float FootAfterLook = 1f / 16f;
        /// <summary>When a step of its was last refused, or it last gave a place up (game time): for a second after, being near the player is no answer.</summary>
        float _thwartedAt = -1000f;

        static readonly List<Hunter> Everyone = new List<Hunter>();
        public static IReadOnlyList<Hunter> All => Everyone;
        public static void ResetStatics() => Everyone.Clear();

        HunterRules _rules;
        readonly HunterAnimator _animator = new HunterAnimator();
        readonly HunterPose _pose = new HunterPose();
        readonly Transform[] _node = new Transform[HunterLayout.Nodes];
        readonly Transform[] _leg = new Transform[HunterLayout.Legs];
        readonly Transform[] _fang = new Transform[2], _feeler = new Transform[2], _tail = new Transform[2];
        // Where it lives, in its parent's space (its world's, out on one), so it stays put as the world turns.
        Vector3 _home;
        bool _blocked, _sees;
        float _nextLook, _restedFor, _unposed;
        Material _material;

        /// <summary>Makes a Cave hunter with its head at a place. Null if its model is not in the game.</summary>
        public static Hunter Create(Vector3 position, Quaternion rotation, Transform parent, CreatureConfig config, int seed, string name = null)
        {
            if (ModelLibrary.Find(HunterLayout.Model) == null)
            {
                Debug.LogWarning("Orbital Ante: the Cave hunter's model (Resources/Models/" + HunterLayout.Model + ") is missing, so none was made.");
                return null;
            }
            var go = new GameObject(name ?? HunterLayout.Model);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var hunter = go.AddComponent<Hunter>();
            hunter.Build(config != null ? config.hunter : new HunterRules(), seed);
            return hunter;
        }

        void Build(HunterRules rules, int seed)
        {
            _rules = rules;
            Body = new HunterBody(rules.hp);
            Brain = new HunterBrain(rules, seed);
            Transform parent = transform.parent;
            _home = parent != null ? parent.InverseTransformPoint(transform.position) : transform.position;
            // Not every creature looks for the player on the same frame.
            _nextLook = Time.time + (seed & 0xff) / 1024f;
            _material = ModelLibrary.MaterialFor(HunterLayout.Model);

            // Its hitboxes move with it every frame: a kinematic body tells the physics so.
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            for (int i = 0; i < HunterLayout.Nodes; i++)
            {
                bool head = i == 0;
                // The node itself is never scaled, so wounds and colliders on it keep their shape; its mesh is.
                var node = new GameObject(head ? "Head" : "Segment " + (i - 1));
                // On the creatures' layer, which soldiers' bullets see too (Ralph loop pass 12: it is in the camps' fight).
                node.layer = Layers.Creature;
                node.transform.SetParent(transform, false);
                _node[i] = node.transform;
                Transform mesh = Mesh(head ? HunterLayout.HeadPiece : HunterLayout.SegPiece, node.transform);
                var box = node.AddComponent<BoxCollider>();
                if (head)
                {
                    box.center = new Vector3(0f, 0f, ((float)HunterLayout.HeadLength - (float)HunterLayout.Spacing) * 0.5f);
                    box.size = new Vector3((float)HunterLayout.HeadHalfWidth * 2f, 0.20f, (float)HunterLayout.HeadLength);
                    Tag(node, HunterPiece.Head, 0);
                }
                else
                {
                    float w = (float)HunterLayout.Scale(i - 1);
                    mesh.localScale = new Vector3(w, w, 1f);
                    box.center = new Vector3(0f, ((float)HunterLayout.SegTop - (float)HunterLayout.SegBottom) * 0.5f * w, 0f);
                    box.size = new Vector3((float)HunterLayout.SegHalfWidth * 2f * w, ((float)HunterLayout.SegTop + (float)HunterLayout.SegBottom) * w, (float)HunterLayout.Spacing);
                    Tag(node, HunterPiece.Seg, i - 1);
                }
            }
            for (int leg = 0; leg < HunterLayout.Legs; leg++)
            {
                // A leg is the same either side (its upper side is turned by the pose), so nothing is mirrored.
                Transform piece = Mesh(HunterLayout.LegPiece, transform);
                piece.name = "Leg " + leg;
                var capsule = piece.gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 2;
                // Thicker than the leg is drawn, so a leg can be picked off on purpose.
                capsule.radius = 0.06f;
                capsule.height = (float)HunterLayout.LegLength + 0.06f;
                capsule.center = new Vector3(0f, 0.04f, (float)HunterLayout.LegLength * 0.5f);
                Tag(piece.gameObject, HunterPiece.Leg, leg);
                _leg[leg] = piece;
            }
            for (int side = 0; side < 2; side++)
            {
                // Fangs, feelers and the trailing legs are only drawn: hits on them land on the head or pass.
                _fang[side] = Mesh(HunterLayout.FangPiece, transform, false);
                _feeler[side] = Mesh(HunterLayout.FeelerPiece, transform, false);
                _tail[side] = Mesh(HunterLayout.TailPiece, transform, false);
            }
            ModelDetail.Attach(gameObject, HunterLayout.Model, CreatureDetail.RangeOf(HunterLayout.Model), true);
            Everyone.Add(this);
            Pose(0.0001f, new HunterOrders(), Vector3.zero);
        }

        Transform Mesh(string piece, Transform parent, bool hitbox = true)
        {
            var go = new GameObject(piece);
            go.layer = hitbox ? Layers.Creature : Layers.Gib;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ModelLibrary.PartMesh(HunterLayout.Model, piece);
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

        void Tag(GameObject go, HunterPiece piece, int index)
        {
            var part = go.AddComponent<HunterPart>();
            part.Owner = this;
            part.Piece = piece;
            part.Index = index;
        }

        void OnEnable() => CampFight.Join(this);
        void OnDisable() => CampFight.Leave(this);
        void OnDestroy() => Everyone.Remove(this);

        static Vector3 V(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        static Quaternion Q(QuatD q) => new Quaternion((float)q.X, (float)q.Y, (float)q.Z, (float)q.W);
        static Vec3d D(Vector3 v) => new Vec3d(v.x, v.y, v.z);

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (!Alive || GameSession.Paused) return;
            // A long frame is taken as a short one, so a lunge never steps past thin cover or past the player.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            CaveFooting cave = _footing as CaveFooting;
            Transform parent = transform.parent;
            Vector3 home = parent != null ? parent.TransformPoint(_home) : _home;
            var senses = new HunterSenses { Blocked = _blocked, Home = D(transform.InverseTransformPoint(home)) };
            Transform eye = CombatWorld.PlayerPresent ? CombatWorld.PlayerEye : null;
            Vector3 up = transform.up;
            bool hostile = eye != null && !CombatWorld.EnemiesHoldFire;
            if (hostile)
            {
                senses.Player = D(transform.InverseTransformPoint(PlayerFeet(eye, up)));
                if (Time.time >= _nextLook && !_camp.LooksNow(Time.time))
                {
                    // Four looks a second: near enough, and nothing solid between its head and the player. Never on the frame
                    // it looks about it for the camps' soldiers (a frame later instead), so the two never pile up on one frame.
                    _nextLook = Time.time + 0.25f;
                    _sees = Sees(eye, cave);
                    _footDue = true;
                    _footAt = Time.time + FootAfterLook;
                }
                senses.SeesPlayer = _sees;
                // In a cave: held up off its floor (jets) or out of the cave, they are where its head cannot come down on them.
                if (cave != null) senses.Aloft = PlayerAway(cave, eye);
            }
            else
            {
                _sees = false;
                // Nobody to hunt (dead, gone, or the practice range's hold fire): it forgets them, so an alert never has it
                // rear at its own feet (Ralph loop pass 12's Unity review).
                Brain.Calm(double.PositiveInfinity);
            }
            // Nobody anywhere in its cave: with nobody after it, it lies still (nobody can see it, or come upon it).
            senses.Elsewhere = cave != null && !_sees && (!hostile || _playerFoot == CaveFoot.OutOfCave);
            // Whom it is after (Ralph loop pass 12, the camps' rules of pass 10): whoever hurt it last while it can still
            // go after them, out on a world the nearest soldier it sees much nearer than the player, else the player, as
            // before. Never changed in the middle of a strike.
            Vector3 head = HeadPoint();
            MannequinCombat person = hostile
                ? _camp.Think(this, head + up * 0.15f, _rules.sightRange, Striking(Brain.Mode), _sees, Vector3.Distance(head, eye.position), cave != null, Time.time)
                : null;
            // Back from the soldiers: their bullets told its brain where they were, never where the player is.
            if (_camp.LeftPeople) Brain.Calm(Time.time - _camp.PlayerHurtAt);
            if (person != null)
            {
                senses.Player = D(transform.InverseTransformPoint(CampFight.FeetOf(person)));
                senses.SeesPlayer = _camp.SeesPerson;
                senses.Aloft = false;
            }
            // Seeing the player afresh while it is after them, it says so: its chitter, once (never a mark: only its aim is).
            if (_spot.Step(hostile && person == null && _sees, Time.time))
            {
                Audio.AudioDirector.Play(SpotSound, head);
                if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.Spotted(this, Vector3.Distance(head, eye.position));
            }

            HunterOrders orders = Brain.Think(Body, senses, dt);
            // Its warning is heard and seen (UI/WindupCues) until the strike is over: its own wind-up as it rears, and its
            // mark (the fangs flying wide) the very frame it takes aim. One at a soldier is heard, and put on the visor only
            // once where its head comes down could reach the player where they stand.
            WindupChange change = _windup.Step(Windups.Hunter(orders));
            bool reaches = hostile && !_camp.AfterPlayer && _windup.Stage != WindupStage.None && StrikeReaches(orders, eye);
            _aim.Step(_windup.Stage, _camp.AfterPlayer, reaches);
            WindupTell.Tell(this, change, Windups.HunterWarning, Windups.HunterAim, HeadPoint(), _aim);
            Vector3 moved = Move(orders, dt);
            if (cave != null) Watch(cave, hostile ? eye : null, transform.TransformDirection(moved), _blocked || Brain.HeldBack, dt);
            // Lying still in its lair with nobody about it is posed five times a second, not every frame: only its feelers
            // drift then. With nobody in its cave to see it, from half a second into lying still (its body settled).
            _restedFor = Brain.Resting ? _restedFor + dt : 0f;
            _unposed += dt;
            bool posed = _restedFor < (senses.Elsewhere ? 0.5f : 3f) || _unposed >= 0.2f;
            if (posed)
            {
                Pose(_unposed, orders, moved / dt);
                _unposed = 0f;
            }
            // While the player can see it, or is near on a frame it has changed (the stalker's rule: in the dark, or while
            // it fights a soldier, it can be shot by someone it does not see; Ralph loop pass 12's Unity review), its
            // hitboxes must be where it is drawn when their shot is traced: thin legs and a head that whips about are
            // missed otherwise.
            bool changed = moved != Vector3.zero || orders.TurnRate != 0.0 || posed && !Brain.Resting;
            Transform near = CombatWorld.PlayerEye;
            if (_sees || orders.Mode == HunterMode.Strike || orders.Mode == HunterMode.Rear
                || changed && near != null && (near.position - transform.position).sqrMagnitude < 900f) Physics.SyncTransforms();
            if (orders.Landed) Land(eye, hostile);
        }

        /// <summary>A strike of its own is under way: whom it is after is never changed then.</summary>
        static bool Striking(HunterMode mode) => mode == HunterMode.Rear || mode == HunterMode.Strike;

        /// <summary>
        /// Whether it sees the player: near enough (less in the dark, <see cref="CombatWorld.PlayerSeenFrom"/>) and nothing
        /// solid between its head and their eye; in a cave the network's own rock too, so it never sees out of its cave or
        /// through rock whose walls are not built yet.
        /// </summary>
        bool Sees(Transform eye, CaveFooting cave)
        {
            Vector3 from = HeadPoint() + transform.up * 0.15f;
            // Once it has spotted the player it keeps them in sight as far as ever, dark or not (as the soldiers do:
            // MannequinCombat.SightRange; Ralph loop pass 12's Unity review).
            float range = _rules.sightRange * (cave != null && _camp.AfterPlayer && Brain.Spotted ? 1f : CombatWorld.PlayerSeenFrom);
            if ((from - eye.position).sqrMagnitude >= range * range) return false;
            if (cave != null && !CaveField.Sees(cave.Network, Held(cave, from), Held(cave, eye.position), range)) return false;
            return !Physics.Linecast(from, eye.position, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Its head has come down: whoever of the camps stands there is bitten (Ralph loop pass 12, by the same reach and
        /// never through a wall), whomever it was after; and the player is, if their feet are where it landed, as always.
        /// </summary>
        void Land(Transform eye, bool hostile)
        {
            Vector3 up = transform.up, at = transform.position + transform.forward * (float)HunterBrain.BiteAhead + up * 0.25f;
            CampFight.StrikeAt(this, _camp, at, HeadPoint(), CampFight.Rules.bite, _rules.biteRadius);
            if (hostile && Brain.BiteHits(D(transform.InverseTransformPoint(PlayerFeet(eye, up))))) Bite(eye);
        }

        /// <summary>
        /// Where its head will come down (<see cref="HunterOrders.StrikeAhead"/> along its heading) could reach the player
        /// standing where they are, by its bite's own reach and <see cref="WarningAim.Margin"/>: for the visor, while it
        /// strikes at someone else.
        /// </summary>
        bool StrikeReaches(in HunterOrders orders, Transform eye)
        {
            Vector3 up = transform.up, at = transform.position + transform.forward * (float)orders.StrikeAhead;
            Vector3 apart = PlayerFeet(eye, up) - at;
            float high = Vector3.Dot(apart, up);
            return WarningAim.BiteReaches((apart - up * high).magnitude, high, _rules.biteRadius, BiteClimb, BiteBelow);
        }

        /// <summary>
        /// Whether it is kept from the player (in a cave), as the Blind stalker's is judged: how far off they are along the
        /// ground and above it, whether its step was refused or it will not go on (under them on another level, a place it
        /// gave up), and whether it gained on them. Somewhere it cannot follow at all (out of the cave, held up off its floor)
        /// is out of its reach however near, and a second spent wholly there counts as kept (<see cref="LandReach.Step"/>).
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
                // Giving up a place it could not get to is still being kept from them: no ground it gains then counts. Stopped
                // within the last second, being near them is no answer (a shaft's mouth between them).
                bool gaveUp = Brain.GaveUp;
                if (refused || gaveUp) _thwartedAt = Time.time;
                bool after = AwareOfPlayer || Brain.HeldBack || gaveUp;
                _reach.Step(after, refused || gaveUp, across, rise, gaveUp ? Mathf.Min(0f, gained) : gained, HunterBrain.Reach(Body), BiteClimb, dt,
                            CaveStep.CannotFollow(PlayerFoot(cave, eye), CombatWorld.PlayerOnJets), Time.time - _thwartedAt > (float)LandReach.Window);
            }
        }

        /// <summary>
        /// In a cave: whether the player is somewhere it cannot follow (out of the cave's air, over no floor it could reach,
        /// or held up more than its bite's climb over the floor under them), looked at four times a second.
        /// </summary>
        CaveFoot PlayerFoot(CaveFooting cave, Transform eye)
        {
            if (!(_footDue && Time.time >= _footAt) && Time.time - _footLookedAt < 0.3f) return _playerFoot;
            _footDue = false;
            _footLookedAt = Time.time;
            _playerFoot = CaveStep.FootOf(cave.Network, Held(cave, PlayerFeet(eye, cave.Up(eye.position))), BiteClimb);
            return _playerFoot;
        }

        bool PlayerAway(CaveFooting cave, Transform eye) => PlayerFoot(cave, eye) != CaveFoot.OnFloor;

        /// <summary>Where the player's boots are: their eye less its real height over them (low when they crouch or lie flat).</summary>
        static Vector3 PlayerFeet(Transform eye, Vector3 up) => eye.position - up * CombatWorld.PlayerEyeHeight;

        /// <summary>A point in world space in its world's own space (the network's), as the network's sums want it.</summary>
        static Vec3d Held(CaveFooting cave, Vector3 world) => CaveGround.Held(cave, world);

        Vector3 HeadPoint() => _node[0] != null ? _node[0].position : transform.position;

        /// <summary>
        /// Where its bite is checked for a wall: the chest of someone standing or crouched, the back of someone lying flat,
        /// never the floor under them, which any lump of a cave's floor would hide (Ralph loop pass 12's Unity review).
        /// </summary>
        static Vector3 BitePoint(Transform eye, Vector3 up) => PlayerFeet(eye, up) + up * Mathf.Clamp(CombatWorld.PlayerEyeHeight - 0.35f, 0.3f, 1.3f);

        void Bite(Transform eye)
        {
            Vector3 from = HeadPoint() + transform.up * 0.2f, chest = BitePoint(eye, transform.up);
            // Never through a wall.
            if (Physics.Linecast(from, chest, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            Audio.AudioDirector.Play("gore.splat", chest, 0.5f, 1.1f);
            PlayerHealth player = CombatWorld.Player;
            if (player != null) player.TakeDamage(_rules.biteDamage, (chest - from).normalized, StrikeWords.Rear);
        }

        /// <summary>Moves the head; the answer is how far it really went, in its own frame after the turn.</summary>
        Vector3 Move(in HunterOrders orders, float dt)
        {
            // In a cave network (Ralph loop pass 12): its floor and walls are the network's own shape, felt for as it goes;
            // the answer has the climb in it, so its body follows the floor up and down.
            if (_footing is CaveFooting cave) return CaveGround.Walk(transform, cave, V(orders.Velocity), orders.TurnRate, dt, Steepest, out _blocked);
            Vector3 up = transform.up;
            if (orders.TurnRate != 0.0) transform.rotation = Quaternion.AngleAxis((float)orders.TurnRate * Mathf.Rad2Deg * dt, up) * transform.rotation;
            Vector3 local = V(orders.Velocity) * dt;
            _blocked = false;
            if (local.sqrMagnitude <= 0f) return Vector3.zero;
            Vector3 to = transform.position + transform.TransformDirection(local);
            // Stopped by anything in front of its head; the check is kept clear of the ground it is on.
            // The whole step is swept, so a long frame of a lunge never carries it through thin cover.
            Vector3 step = to - transform.position, probe = up * 0.42f + transform.forward * 0.30f;
            if (Physics.CheckSphere(to + probe, 0.26f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                || Physics.SphereCast(transform.position + probe, 0.26f, step.normalized, out _, step.magnitude, Layers.WorldMask, QueryTriggerInteraction.Ignore))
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
            transform.position = to;
            return local;
        }

        void Pose(float dt, in HunterOrders orders, Vector3 velocity)
        {
            // In a cave its body lies on the very path its head took, so it never cuts a bend into the rock.
            var input = new HunterAnimInput { Velocity = D(velocity), TurnRate = orders.TurnRate, Mode = orders.Mode, T = orders.T, FollowPath = _footing is CaveFooting };
            _animator.Update(Body, input, dt, _pose);
            for (int i = 0; i < _pose.Nodes; i++)
                if (_node[i] != null) _node[i].SetLocalPositionAndRotation(V(_pose.NodePosition[i]), Q(_pose.NodeRotation[i]));
            int legs = (_pose.Nodes - 1) * 2;
            for (int leg = 0; leg < legs; leg++)
                if (_leg[leg] != null) _leg[leg].SetLocalPositionAndRotation(V(_pose.LegPosition[leg]), Q(_pose.LegRotation[leg]));
            for (int side = 0; side < 2; side++)
            {
                if (_fang[side] != null) _fang[side].SetLocalPositionAndRotation(V(_pose.FangPosition[side]), Q(_pose.FangRotation[side]));
                if (_feeler[side] != null) _feeler[side].SetLocalPositionAndRotation(V(_pose.FeelerPosition[side]), Q(_pose.FeelerRotation[side]));
                if (_tail[side] != null && Body.HasTail) _tail[side].SetLocalPositionAndRotation(V(_pose.TailPosition[side]), Q(_pose.TailRotation[side]));
            }
        }

        // ------------------------------------------------------------------ being hit

        public HitOutcome TakeHit(HunterPart part, in HitInfo hit)
        {
            var outcome = new HitOutcome { Hit = true };
            if (!Alive) return outcome;
            outcome.Enemy = true;
            outcome.Target = this;
            // A soldier's bullet turns it on that soldier; the player's, on the player (CampSide). Only the player's hit
            // tells its brain where the player is.
            bool byPlayer = hit.By == null;
            _camp.HurtBy(hit.By, Time.time);
            HunterHit result;
            bool soft = false;
            switch (part.Piece)
            {
                case HunterPiece.Leg:
                    result = Body.HitLeg(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Hunter leg";
                    if (result.LegLost >= 0) LoseLeg(result.LegLost, hit.Direction);
                    outcome.Severed = result.LegLost >= 0;
                    break;
                case HunterPiece.Seg:
                    result = Body.HitSeg(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = part.Index < HunterBody.ForeSegs ? "Hunter fore body" : "Hunter segment";
                    // The fore body is where it is killed: a hit there bleeds more and counts for more.
                    soft = part.Index < HunterBody.ForeSegs;
                    if (result.FromSeg >= 0)
                    {
                        Cut(result.FromSeg, result.HadSegs, hit);
                        outcome.Severed = true;
                    }
                    break;
                default:
                    result = Body.HitHead(hit.Damage);
                    outcome.Label = "Hunter head";
                    break;
            }
            bool killed = result.Killed;
            // A one-hit-kill gun kills wherever it lands, after the struck piece has taken its hit.
            if (hit.Lethal && !killed) killed = Body.HitHead(0, lethal: true).Killed;
            // Where it landed, for the hit marker: the fore body rings gold, the head only knocks (WhereToShoot).
            outcome.Zone = WhereToShoot.Hunter(part.Piece, part.Index);
            bool armour = outcome.Zone == HitZone.Armour;
            if (byPlayer) Brain.Alert();
            Vector3 push = transform.InverseTransformDirection(hit.Direction);
            _animator.Flinch(new Vec3d(push.x, 0.4, push.z) * (outcome.Severed ? 1.5 : 0.4));
            _restedFor = 0f;
            GoreFx gore = GoreFx.Instance;
            // The head's armour says it is armour: no blood, a dull knock, until it breaks. Everything else bleeds.
            if (armour && !killed) Audio.AudioDirector.Play("impact.armor", hit.Point, 0.7f, 0.9f);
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
            outcome.Juice = outcome.Killed ? 1f : outcome.Severed ? (part.Piece == HunterPiece.Seg ? 0.8f : 0.5f) : 0f;
            return outcome;
        }

        Transform LooseParent => CombatWorld.DropParent != null ? CombatWorld.DropParent : transform.parent;

        void LoseLeg(int index, Vector3 direction)
        {
            Transform leg = _leg[index];
            if (leg == null) return;
            _leg[index] = null;
            Transform seg = _node[HunterLayout.SegOf(index) + 1];
            float s = (float)HunterLayout.Sign(index);
            Vector3 up = transform.up, outward = seg != null ? seg.TransformDirection(new Vector3(s, 0.2f, 0f).normalized) : up;
            // The wound on the body, looking out along where the leg was, and on the leg, looking back.
            if (seg != null) Wound(seg, V(HunterLayout.HipOf(index)), Quaternion.LookRotation(new Vector3(s, -0.3f, 0f), Vector3.up), (float)HunterLayout.LegRadius * 1.4f);
            WalkerChunk chunk = Throw(leg, "Hunter leg", 1.5f, direction * 3f + outward * Random.Range(3f, 5f) + up * Random.Range(2f, 4f));
            Wound(leg, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), (float)HunterLayout.LegRadius * 1.4f);
            Pop(chunk.transform.position, outward, 8, "gore.pop.small");
        }

        /// <summary>
        /// Cut in two: every segment from <paramref name="from"/> back leaves as a loose piece with its legs still on,
        /// thrown apart a little so the length comes to bits as it lands. What is left thrashes.
        /// </summary>
        void Cut(int from, int had, in HitInfo hit)
        {
            Vector3 up = transform.up;
            Transform kept = _node[from];
            float cutWide = (float)(HunterLayout.SegHalfWidth * HunterLayout.Scale(from)) * 0.62f;
            if (kept != null) Wound(kept, new Vector3(0f, 0f, -(float)HunterLayout.Spacing * 0.5f), Quaternion.Euler(0f, 180f, 0f), cutWide);
            for (int seg = from; seg < had; seg++)
            {
                Transform node = _node[seg + 1];
                if (node == null) continue;
                _node[seg + 1] = null;
                Vector3 side = node.right * Random.Range(-2.5f, 2.5f);
                WalkerChunk chunk = Throw(node, "Hunter segment", 5f, hit.Direction * 2f + side + up * Random.Range(2.5f, 5.5f) - node.forward * Random.Range(0.5f, 2.5f));
                if (seg == from) Wound(node, new Vector3(0f, 0f, (float)HunterLayout.Spacing * 0.5f), Quaternion.identity, cutWide);
                Carry(seg, chunk.transform, seg == HunterLayout.Segs - 1);
            }
            Vector3 at = kept != null ? kept.position : transform.position;
            Pop(at, hit.Direction, 30, "gore.pop.torso");
            // The thrash that stops it (not twice running) is seen and felt: a harder knock.
            if (Brain.Stagger()) _animator.Flinch(new Vec3d(Random.Range(-1f, 1f), 1.2, -1.5));
        }

        /// <summary>A loose segment takes its legs with it (and the last one the two trailing legs): only drawn, not solid.</summary>
        void Carry(int seg, Transform chunk, bool tail)
        {
            for (int side = 0; side < 2; side++)
            {
                int index = HunterLayout.Leg(seg, side);
                if (_leg[index] != null) Loosen(_leg[index], chunk, false);
                _leg[index] = null;
                if (!tail || _tail[side] == null) continue;
                Loosen(_tail[side], chunk, false);
                _tail[side] = null;
            }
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
            var part = piece.GetComponent<HunterPart>();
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
            Mesh mesh = ModelLibrary.PartMesh(HunterLayout.Model, HunterLayout.Stump);
            if (mesh == null) return;
            var go = new GameObject("Wound");
            go.layer = on.gameObject.layer;
            go.transform.SetParent(on, false);
            go.transform.SetLocalPositionAndRotation(at, facing);
            go.transform.localScale = Vector3.one * (size / (float)HunterLayout.StumpRadius);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Quiet(go.AddComponent<MeshRenderer>());
        }

        /// <summary>It dies: it comes apart at every joint, each segment with its legs still on, and what was inside comes out.</summary>
        void Burst(in HitInfo hit)
        {
            Vector3 up = transform.up;
            int nodes = Body.Kept + 1;
            Vector3 middle = _node[Mathf.Min(nodes - 1, 2)] != null ? _node[Mathf.Min(nodes - 1, 2)].position : transform.position;
            for (int i = 0; i < nodes; i++)
            {
                Transform node = _node[i];
                if (node == null) continue;
                _node[i] = null;
                Vector3 away = node.position - middle;
                away = away.sqrMagnitude > 0.0001f ? away.normalized : up;
                Vector3 velocity = away * Random.Range(2f, 5f) + node.right * Random.Range(-3f, 3f) + up * Random.Range(3f, 7f) + hit.Direction * 2f;
                WalkerChunk chunk = Throw(node, i == 0 ? "Hunter head" : "Hunter segment", i == 0 ? 6f : 5f, velocity);
                if (i == 0)
                {
                    for (int side = 0; side < 2; side++)
                    {
                        if (_fang[side] != null) Loosen(_fang[side], chunk.transform, false);
                        if (_feeler[side] != null) Loosen(_feeler[side], chunk.transform, false);
                        _fang[side] = _feeler[side] = null;
                    }
                }
                else
                {
                    Carry(i - 1, chunk.transform, i - 1 == HunterLayout.Segs - 1);
                }
            }
            for (int k = 0; k < HunterLayout.Meat.Length; k++)
            {
                Mesh mesh = ModelLibrary.PartMesh(HunterLayout.Model, HunterLayout.Meat[k]);
                if (mesh == null) continue;
                WalkerChunk chunk = WalkerChunk.Make("Hunter meat", middle + Random.insideUnitSphere * 0.15f, Random.rotation, LooseParent, 3f, _rules.pieceLife, _rules.maxLoosePieces);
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
