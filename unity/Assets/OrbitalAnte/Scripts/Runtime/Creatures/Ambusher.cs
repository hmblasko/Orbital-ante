using System.Collections.Generic;
using OrbitalAnte.AI;
using OrbitalAnte.Core;
using OrbitalAnte.Dismemberment;
using OrbitalAnte.Gore;
using OrbitalAnte.Look;
using OrbitalAnte.Player;
using Unity.Profiling;
using UnityEngine;

namespace OrbitalAnte.Creatures
{
    /// <summary>One hitbox of an Ambusher: its head, a length of its body, a jaw or a feeler.</summary>
    public sealed class AmbusherPart : MonoBehaviour, IHittable
    {
        [System.NonSerialized] public Ambusher Owner;
        [System.NonSerialized] public AmbusherPiece Piece;
        /// <summary>Which length of body (0 to 14), which jaw (0 right, 1 left) or which feeler (0 to 4).</summary>
        [System.NonSerialized] public int Index;

        public HitOutcome Hit(in HitInfo hit) => Owner != null ? Owner.TakeHit(this, hit) : new HitOutcome { Hit = true };

        public string DescribeForDebug()
        {
            if (Owner == null) return "Creature piece";
            AmbusherBody body = Owner.Body;
            switch (Piece)
            {
                case AmbusherPiece.Head: return "Ambusher head " + Mathf.CeilToInt((float)body.Head);
                case AmbusherPiece.Seg: return "Ambusher body " + Mathf.CeilToInt((float)body.SegHp(Index));
                case AmbusherPiece.Jaw: return "Ambusher jaw " + Mathf.CeilToInt((float)body.JawHp(Index));
                default: return "Ambusher feeler " + Mathf.CeilToInt((float)body.FeelerHp(Index));
            }
        }
    }

    /// <summary>
    /// The Ambusher in the world: an alien from the bobbit worm (Matthew, 17 Nov 2026). The rules are plain C#
    /// (<see cref="AmbusherBody"/>, <see cref="AmbusherAnimator"/>, <see cref="AmbusherBrain"/>); this turns them into
    /// objects.
    ///
    /// - Its root is the mouth of its burrow, on the ground. Its head, fifteen lengths of body, two jaws and five
    ///   feelers are each an object and a hitbox; whatever is not out of the hole is under the ground, where the
    ///   ground itself keeps shots off it. Wholly under, its hitboxes are switched off.
    /// - It is not a physics object while alive, and under the ground nothing is in its way. It only comes up where the
    ///   ground above it is clear. "Up" is its own transform's up, never +Y.
    /// - Out on a world (Ralph loop pass 14, woken by <see cref="LandCreatures"/> in a burrow of <see cref="BurrowField"/>)
    ///   it lives in the sand: it goes under, comes up and strikes only where the dunes are (<see cref="Burrow"/>), keeps to
    ///   the world's built ground under it and lies along it (<see cref="Footing"/>), and a kill pays only while it could
    ///   answer the player (<see cref="LandReach"/>): off its sand, or beyond where it roams, nobody is in its reach.
    /// - Someone in its jaws is dragged: the practice range's player through <see cref="FpsController.Carry"/>, the suit
    ///   on a world through <see cref="OrbitalAnte.Ship.Astronaut.Carry"/>.
    /// - It dies when its head gives way or any length of its body is shot through; then whatever is out of the
    ///   ground comes apart.
    /// - The camps (Ralph loop pass 15, by pass 10's rules): it feels soldiers' steps and shots as it feels the player's
    ///   (<see cref="CampEar.Feet"/>), and goes after whoever hurt it last or, out on a world, the nearest it feels
    ///   (<see cref="CampSide"/>, <see cref="Quarry"/>). Its jaws close on whoever stands in them, soldiers too, and a soldier
    ///   it struck at is held as the player is: kept down, dragged to its hole and chewed on (<see cref="CampFightRules.jaws"/>,
    ///   <see cref="CampFightRules.chew"/>) until the piece it holds comes off or their squad's fire makes it let go.
    ///   Soldiers' bullets stop at it (its hitboxes are on <see cref="Layers.Creature"/>), and a warning at a soldier is on
    ///   the player's visor only once its jaws could reach them (<see cref="WarningAim"/>).
    /// </summary>
    public sealed class Ambusher : MonoBehaviour, IWindup, ICreature, ICampFoe
    {
        /// <summary>Who pays for it, given by whatever woke it; null in the practice range.</summary>
        public CreatureCredit Credit { get; set; }
        /// <summary>Its kind, its model's name, for the aim line (<see cref="WhereToShoot"/>).</summary>
        public string Kind => "Ambusher";
        /// <summary>
        /// Whether it could answer the player: always in the practice range; out on a world, until it has been kept from
        /// them for <see cref="LandReach.KeptSeconds"/> (off its sand, where it cannot come up, or further from its hole
        /// than it roams), so a kill from there pays nothing and the note says why.
        /// </summary>
        public bool InReach => !(Footing is LandFooting) || _reach.InReach;
        readonly BurrowReach _reach = new BurrowReach();
        /// <summary>What it lies on out on a world (given by whatever woke it): the world's own built ground. Flat in the practice range.</summary>
        public Footing Footing { get; set; } = Footing.Flat;
        /// <summary>The sand it may be in on a world (given by whatever woke it); null in the practice range, where any open ground will do.</summary>
        public BurrowGround Burrow { get; set; }
        /// <summary>The steepest ground it comes up through and lies along on a world (rise over run; <see cref="LandFieldRules.burrowSlope"/>).</summary>
        public float Steepest { get; set; } = 0.5f;
        /// <summary>
        /// It feels the player, or is coming for them (rearing, striking, holding, tunnelling after their footsteps or coming
        /// up to meet them), and has a jaw to hurt them with; out on a world, while it could still answer them
        /// (<see cref="InReach"/>: one kept from them at the edge of its sand is no danger to them). The music hears it as
        /// being hunted, and the readout holds a fight while it lasts. Never while it is after one of the camps' soldiers.
        /// </summary>
        public bool AwareOfPlayer => Hunting && InReach;
        /// <summary>
        /// It feels the player or is coming for them, and has a jaw to hurt them with, whether it can reach them or not
        /// (the playtest log's notice). A worm that comes up by itself, with nobody being followed, is not hunting; nor is one
        /// after a soldier (Ralph loop pass 15), whom its brain is following then.
        /// </summary>
        public bool Hunting => Alive && _hostile && Body.CanBite && _camp.AfterPlayer && (_felt || Brain.AfterPlayer);
        /// <summary>
        /// Lying in wait at the mouth of its hole after nobody (Ralph loop pass 15): it feels nobody, is after no soldier,
        /// holds nobody, and has never been hurt since it woke (pass 15's design review: one put away hurt would come back
        /// whole). Such a worm far from the player gives up its place among the land creatures awake to a haunt nearer them
        /// (<see cref="LandFieldRules.giveWayBy"/>).
        /// </summary>
        public bool Idle => Alive && Brain != null && Brain.Mode == AmbusherMode.Lurk && !_felt && _camp.Person == null && _held == null && !_hurtSinceWoke;
        bool _hurtSinceWoke;
        /// <summary>Whom it is after, the player or one of the camps' soldiers, and whom its jaws last closed on (Ralph loop pass 15).</summary>
        public CampSide Camp => _camp;
        readonly CampSide _camp = new CampSide();
        /// <summary>What it feels of the camps' soldiers: their steps and their shots, as it feels the player's (by feel, <see cref="CampEar.Feet"/>).</summary>
        readonly CampEar _ear = new CampEar { Feet = true };
        /// <summary>Whether the warning under way is one at the player (it is after them, or its jaws could reach them).</summary>
        readonly WarningAim _aim = new WarningAim();
        /// <summary>
        /// When it gives the camps up for a while (Ralph loop pass 15's squad model, <see cref="CampRest"/>): after a hold on a
        /// soldier ends, and after its goes at soldiers that took nobody. The player is never rested from.
        /// </summary>
        readonly CampRest _rest = new CampRest();
        /// <summary>
        /// Where a soldier aims at it: the middle of what is out of the ground. Wholly under the ground, or rising with its head
        /// still deeper than the sand breaks over it, a point a metre under its hole, which nobody can see (and its hits are
        /// refused there). Rising with the sand breaking over its head (the top of its head at the ground, Ralph loop pass 15's
        /// squad model), just over the ground where it comes up: a soldier who sees the sand break turns their gun on it then,
        /// though nothing reaches it until its head is out (<see cref="TakeHit"/>).
        /// </summary>
        public Vector3 AimPoint
        {
            get
            {
                Vector3 up = transform.up;
                if (!Alive || Brain == null || Brain.Buried || !_solid || _node[0] == null) return transform.position - up;
                if (Brain.Mode == AmbusherMode.Rise && _pose.NodePosition[0].Y < ShownAbove)
                    return AmbusherLayout.SandBreaks(_pose.NodePosition[0].Y) ? transform.position + up * SandBreakAt : transform.position - up;
                int shown = 1;
                while (shown < AmbusherLayout.Nodes && _pose.NodePosition[shown].Y > ShownAbove) shown++;
                Transform middle = _node[shown / 2];
                return middle != null ? middle.position : HeadPoint();
            }
        }
        /// <summary>
        /// A length counts as out of the ground for <see cref="AimPoint"/> above this (metres): the ground itself, the line
        /// <see cref="TakeHit"/> refuses hits by while it rises (Ralph loop pass 15's reviews: at 0.1, the height its head
        /// waits at, whether soldiers saw a worm lying in wait hung on rounding).
        /// </summary>
        const double ShownAbove = 0.0;
        /// <summary>How high over the ground a soldier who sees the sand break over its head aims (metres; <see cref="AmbusherLayout.SandBreaks"/>).</summary>
        const float SandBreakAt = 0.1f;
        /// <summary>
        /// How loud a soldier's steps and shots are to it (Ralph loop pass 15): the player's own figures, the suit's
        /// <c>StanceRules.walkHeard</c>, <c>shotHeard</c> and <c>shotLoudFor</c>, given by whatever woke it.
        /// </summary>
        public float SoldierNoise { get; set; } = 1f;
        public float ShotNoise { get; set; } = 2f;
        public float ShotLoudFor { get; set; } = 1.5f;
        /// <summary>The soldier in its jaws (Ralph loop pass 15), and the piece it closed on (<see cref="BodyPartId"/> as a number).</summary>
        MannequinCombat _held;
        int _heldPiece = -1;
        /// <summary>Nothing solid between its mouth and the soldier it is after (looked at with the player, four times a second).</summary>
        bool _personClear;
        MannequinCombat _personLooked;
        /// <summary>Where the soldier it is after last stood, in its parent's space (for one put away in the middle of its strike).</summary>
        Vector3 _personAt;
        /// <summary>
        /// Places off its sand judged for <see cref="CanComeTo"/>, in its world's space: the answer holds for anyone within
        /// <see cref="PlaceWithin"/> of one for as long as it lives (its sand and its hole never change), so a squad standing
        /// and firing beside its sand costs the sand's two rings of looks once each, not four times a second. Only answers
        /// that took the rings are kept (someone on its sand costs one look), the oldest giving way. No garbage.
        /// </summary>
        readonly JudgedPlace[] _places = new JudgedPlace[16];
        int _nextPlace, _placesKept;
        struct JudgedPlace { public Vector3 At; public bool Can; }
        const float PlaceWithin = 1f;
        /// <summary>
        /// Looks at the sand a frame for <see cref="CanComeTo"/>, between every worm (Ralph loop pass 15's Deck review): two
        /// places off its sand. Someone on its sand is always judged (the first look, under their feet); a place off it that
        /// the frame has no looks left for is not felt this time and is judged at its next look, a quarter of a second on.
        /// </summary>
        const int LooksAFrame = 2 * BurrowGround.MostLooks;
        static int _lookedOn = -1, _looked;
        static readonly ProfilerMarker ReachMarker = new ProfilerMarker("OA.Sand.Reach");
        // The heap's look at the colour of the ground under it (TintHeap).
        static readonly ProfilerMarker TintMarker = new ProfilerMarker("OA.Sand.Tint");
        /// <summary>Some of it is out of the ground, drawn and able to be hit.</summary>
        public bool Showing => Alive && _solid;
        /// <summary>On a world: times it came up at its sand's edge, stopped there by the end of the sand, for the playtest log.</summary>
        public int EdgeStops { get; private set; }
        /// <summary>
        /// For the playtest log (Ralph loop pass 16): its runs tunnelling after the player and what came of them, whether
        /// its tunnelling is heard (<see cref="AmbusherRules.tunnelHeard"/>, the dial the protocol turns off and on), and
        /// (pass 18) whether its heap is drawn in its own paint, not the ground's colour (<see cref="AmbusherRules.heapTakesGround"/>
        /// off, a material that cannot take the tint, or the practice range). Counted only while the log is kept.
        /// </summary>
        public Playtest.TunnelCounts Tunnelled
        {
            get
            {
                Playtest.TunnelCounts counts = _tunnel;
                counts.Heard = _rules != null && _rules.tunnelHeard;
                counts.HeapOwnPaint = (_rules != null && !_rules.heapTakesGround) || _heapPaint == HeapPaint.None || !(Footing is LandFooting);
                return counts;
            }
        }
        public AmbusherBody Body { get; private set; }
        public AmbusherBrain Brain { get; private set; }
        /// <summary>Where its strike comes from, for the visor (UI/WindupCues): its head.</summary>
        public Vector3 WindupPoint => HeadPoint();
        /// <summary>
        /// A strike at one of the camps' soldiers is no warning to the player until its jaws could reach them too
        /// (<see cref="WarningAim"/>): the visor shows only one at them (its sounds always play).
        /// </summary>
        public WindupStage Windup => isActiveAndEnabled && Alive && _aim.AtPlayer ? _windup.Stage : WindupStage.None;
        public float WindupProgress => _windup.Progress;
        /// <summary>Its strike is over too soon to step out of part-way, so it always threatens.</summary>
        public bool Threatens => true;
        readonly WindupTrack _windup = new WindupTrack();
        public bool Alive => Body != null && Body.Alive;
        public event System.Action<Ambusher> Died;

        static readonly List<Ambusher> Everyone = new List<Ambusher>();
        public static IReadOnlyList<Ambusher> All => Everyone;
        public static void ResetStatics()
        {
            Everyone.Clear();
            _tunnelVoice = null;
        }

        const string CoilSound = Windups.AmbusherWarning, AimSound = Windups.AmbusherAim, StrikeSound = "creature.ambusher.strike", RiseSound = "creature.ambusher.rise";

        // Its tunnelling, heard (Ralph loop pass 16, TunnelSound): one looping sound for every worm, on whichever tunnelling
        // worm is nearest the listener; this one's level, eased, and how far it was from the listener when last heard.
        static Ambusher _tunnelVoice;
        double _tunnelLevel;
        float _tunnelFrom;
        // The level it is heading for (TunnelSound.Target), which a worm taking the sound from it reads.
        double _tunnelTarget;
        // For the playtest log: a run after the player is under way and the player has looked its way in it; a run ended
        // with it coming up at them, and the strike that follows is still to be counted; its counts.
        bool _tunnelRun, _tunnelFaced, _strikeAfterRun;
        Playtest.TunnelCounts _tunnel;

        AmbusherRules _rules;
        readonly AmbusherAnimator _animator = new AmbusherAnimator();
        readonly AmbusherPose _pose = new AmbusherPose();
        readonly Transform[] _node = new Transform[AmbusherLayout.Nodes];
        readonly Transform[] _jaw = new Transform[AmbusherLayout.Jaws];
        readonly Transform[] _feeler = new Transform[AmbusherLayout.Feelers];
        readonly List<Collider> _colliders = new List<Collider>();
        readonly List<MeshRenderer> _drawn = new List<MeshRenderer>();
        readonly MeshRenderer[] _nodeDrawn = new MeshRenderer[AmbusherLayout.Nodes];
        bool _lookedForWalker;
        Transform _rim;
        // The heap takes the colour of the ground under it (HeapLook): the paint it is drawn with, its renderer, the block
        // its tint goes in, and where (in the world's space) and when the ground under it was last looked at.
        HeapPaint _heapPaint;
        MeshRenderer _rimDrawn;
        MaterialPropertyBlock _rimTint;
        Vector3 _rimTintAt;
        float _rimTintTime;
        bool _rimTinted;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        Vector3 _home, _playerWas;
        bool _playerKnown, _clearLine, _clearAbove, _solid = true, _felt, _hostile, _blocked, _cannotCome;
        // How the player was last dragged (world, metres a second), said again while the game is paused so the hold holds.
        Vector3 _dragging;
        float _nextLook;
        AmbusherMode _lastMode = AmbusherMode.Lurk;
        Material _material;
        FpsController _walker;

        /// <summary>Makes an Ambusher with the mouth of its burrow at a place. Null if its model is not in the game.</summary>
        public static Ambusher Create(Vector3 position, Quaternion rotation, Transform parent, CreatureConfig config, string name = null)
        {
            if (ModelLibrary.Find(AmbusherLayout.Model) == null)
            {
                Debug.LogWarning("Orbital Ante: the Ambusher's model (Resources/Models/" + AmbusherLayout.Model + ") is missing, so none was made.");
                return null;
            }
            var go = new GameObject(name ?? AmbusherLayout.Model);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var ambusher = go.AddComponent<Ambusher>();
            ambusher.Build(config != null ? config.ambusher : new AmbusherRules());
            return ambusher;
        }

        void Build(AmbusherRules rules)
        {
            _rules = rules;
            Body = new AmbusherBody(rules.hp);
            Brain = new AmbusherBrain(rules);
            // It feels the camps' soldiers from the mouth of its burrow, to their feet, as its brain feels the player, and on a
            // world only those standing where it could come up and strike them.
            _camp.Ear = _ear;
            _camp.ByFeet = true;
            _camp.HeardIn = CanComeTo;
            // Kept in its parent's space, so it stays true if the world is moved under it.
            _home = transform.parent != null ? transform.parent.InverseTransformPoint(transform.position) : transform.position;
            // Not every creature looks for the player on the same frame.
            _nextLook = Time.time + (Everyone.Count % 8) / 32f;
            _material = ModelLibrary.MaterialFor(AmbusherLayout.Model);

            // Its hitboxes move with it every frame: a kinematic body tells the physics so.
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            for (int i = 0; i < AmbusherLayout.Nodes; i++)
            {
                bool head = i == 0;
                // The node itself is never scaled, so wounds and colliders on it keep their shape; its mesh is drawn at its modelled size.
                var node = new GameObject(head ? "Head" : "Body " + (i - 1));
                // On the creatures' layer, which the camps' fire sees as well as the player's (Ralph loop pass 15).
                node.layer = Layers.Creature;
                node.transform.SetParent(transform, false);
                _node[i] = node.transform;
                Transform mesh = Mesh(head ? AmbusherLayout.HeadPiece : AmbusherLayout.PieceOf(i - 1), node.transform);
                _nodeDrawn[i] = mesh.GetComponent<MeshRenderer>();
                var box = node.AddComponent<BoxCollider>();
                if (head)
                {
                    box.center = new Vector3(0f, 0f, ((float)AmbusherLayout.HeadLength - (float)AmbusherLayout.Spacing) * 0.5f);
                    box.size = new Vector3((float)AmbusherLayout.HeadHalfWidth * 2f, (float)AmbusherLayout.HeadHalfHeight * 2f, (float)AmbusherLayout.HeadLength);
                    Tag(node, AmbusherPiece.Head, 0);
                }
                else
                {
                    float w = (float)AmbusherLayout.Scale(i - 1);
                    box.size = new Vector3((float)AmbusherLayout.SegHalfWidth * 2f * w, (float)AmbusherLayout.SegHalfHeight * 2f * w, (float)AmbusherLayout.Spacing);
                    Tag(node, AmbusherPiece.Seg, i - 1);
                }
                _colliders.Add(box);
            }
            for (int side = 0; side < AmbusherLayout.Jaws; side++)
            {
                // The left jaw is the right one rolled half a turn by the pose: nothing is mirrored.
                Transform jaw = Mesh(AmbusherLayout.JawPiece, transform);
                jaw.name = side == AmbusherLayout.RightSide ? "Right jaw" : "Left jaw";
                var box = jaw.gameObject.AddComponent<BoxCollider>();
                // Thicker than the jaw is drawn, so one can be shot off on purpose.
                box.center = new Vector3(-0.06f, 0f, (float)AmbusherLayout.JawLength * 0.5f);
                box.size = new Vector3(0.24f, 0.14f, (float)AmbusherLayout.JawLength);
                Tag(jaw.gameObject, AmbusherPiece.Jaw, side);
                _jaw[side] = jaw;
                _colliders.Add(box);
            }
            for (int feeler = 0; feeler < AmbusherLayout.Feelers; feeler++)
            {
                Transform piece = Mesh(AmbusherLayout.FeelerPiece, transform);
                piece.name = "Feeler " + feeler;
                var capsule = piece.gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 2;
                capsule.radius = 0.055f;
                capsule.height = (float)AmbusherLayout.FeelerLength;
                capsule.center = new Vector3(0f, 0.05f, (float)AmbusherLayout.FeelerLength * 0.5f);
                Tag(piece.gameObject, AmbusherPiece.Feeler, feeler);
                _feeler[feeler] = piece;
                _colliders.Add(capsule);
            }
            // The ring of ground round its hole is only drawn.
            foreach (MeshRenderer renderer in GetComponentsInChildren<MeshRenderer>()) _drawn.Add(renderer);
            _rim = Mesh(AmbusherLayout.RimPiece, transform, false);
            _rimDrawn = _rim.GetComponent<MeshRenderer>();
            _heapPaint = PaintOf(_material);
            ModelDetail.Attach(gameObject, AmbusherLayout.Model, CreatureDetail.RangeOf(AmbusherLayout.Model), true);
            Everyone.Add(this);
            Pose(0.0001f, new AmbusherOrders(), new AmbusherSenses(), false);
        }

        Transform Mesh(string piece, Transform parent, bool hitbox = true)
        {
            var go = new GameObject(piece);
            go.layer = hitbox ? Layers.Creature : Layers.Gib;
            go.transform.SetParent(parent, false);
            UnityEngine.Mesh shape = ModelLibrary.PartMesh(AmbusherLayout.Model, piece);
            // An old model file has no piece of this name: say so, or the body would be hittable and not drawn.
            if (shape == null) Debug.LogWarning("The " + AmbusherLayout.Model + " model has no piece called " + piece + ". Build the model again (tools/blender/build_creatures.py).");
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

        void Tag(GameObject go, AmbusherPiece piece, int index)
        {
            var part = go.AddComponent<AmbusherPart>();
            part.Owner = this;
            part.Piece = piece;
            part.Index = index;
        }

        void OnEnable() => CampFight.Join(this);

        void OnDisable()
        {
            CampFight.Leave(this);
            // Put away or killed while it tunnels: its sound stops with it.
            QuietTunnel();
            // Put away with a soldier in its jaws: they go free (their hold lapses by itself).
            EndHold(Playtest.HoldEnd.Gone, false);
        }
        void OnDestroy() => Everyone.Remove(this);

        /// <summary>
        /// Wholly under the ground from the start, nothing of it drawn or hittable: how it is woken on a world, so it is
        /// never seen to appear; it comes up out of its burrow (the ground swells first) once it has settled.
        /// </summary>
        public void StartUnder()
        {
            Brain.StartUnder();
            // The heap over its hole swells up from the flat ground, never shown at full size the first frame.
            _animator.StartUnder(_pose);
            Solid(false);
            Mound();
        }

        static Vector3 V(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        static Quaternion Q(QuatD q) => new Quaternion((float)q.X, (float)q.Y, (float)q.Z, (float)q.W);
        static Vec3d D(Vector3 v) => new Vec3d(v.x, v.y, v.z);

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (!Alive) return;
            if (GameSession.Paused)
            {
                // Paused in its jaws: still held the moment the game goes on (a hold lapses the first frame it is not said).
                // A soldier's hold is kept by game time, which stands still while paused.
                if (Brain.Holding && ReferenceEquals(_held, null) && _dragging != Vector3.zero && CombatWorld.PlayerPresent && !CombatWorld.EnemiesHoldFire) Drag(CombatWorld.PlayerEye, _dragging);
                return;
            }
            // A long frame is taken as a short one, so a strike is never over between two frames.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            Transform parent = transform.parent;
            Vector3 home = parent != null ? parent.TransformPoint(_home) : _home;
            Vector3 up = transform.up;
            LandFooting land = Footing as LandFooting;
            var senses = new AmbusherSenses { Home = D(transform.InverseTransformPoint(home)), ClearAbove = _clearAbove, Noise = CombatWorld.PlayerHeardFrom, Blocked = _blocked };
            Transform eye = CombatWorld.PlayerPresent ? CombatWorld.PlayerEye : null;
            bool hostile = eye != null && !CombatWorld.EnemiesHoldFire;
            _hostile = hostile;
            // The player's boots: their eye less the height it stands at (a few centimetres lying flat), down the world's
            // up out on one.
            Vector3 feet = hostile ? eye.position - (land != null ? land.Up(eye.position) : up) * CombatWorld.PlayerEyeHeight : Vector3.zero;
            if (hostile)
            {
                senses.Hostile = true;
                senses.Player = D(transform.InverseTransformPoint(feet));
                // How the player is moving, so it can strike, and come up, where they are going. Measured in its parent's
                // space (on a world, the world's), so the world being moved under the player is not taken for a dash.
                Vector3 held = parent != null ? parent.InverseTransformPoint(feet) : feet;
                if (_playerKnown)
                {
                    Vector3 went = held - _playerWas;
                    if (parent != null) went = parent.TransformVector(went);
                    senses.PlayerVelocity = D(transform.InverseTransformDirection(went / dt));
                }
                _playerWas = held;
                _playerKnown = true;
            }
            else
            {
                _playerKnown = false;
            }
            bool striking = Brain.Mode == AmbusherMode.Strike;
            // Four looks a second, never on the frame its camp side looks about it for soldiers (a frame later instead: the
            // two each judge places by the sand's sums, Ralph loop pass 15's Deck review); and the line to the player every
            // frame of a strike, which is over in a few.
            bool clock = Time.time >= _nextLook && !(hostile && _camp.LooksNow(Time.time));
            bool look = clock || striking;
            Vector3 mouth = transform.position + up * 0.5f;
            if (look) _clearLine = hostile && !Physics.Linecast(mouth, feet + up * 1.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (clock)
            {
                _nextLook = Time.time + 0.25f;
                // On a world: whether the player stands where it could never come up and strike them.
                _cannotCome = hostile && land != null && CannotCome(land, feet, home);
            }
            // Under the ground (every frame, it travels fast): is there ground here to come up through?
            if (Brain.Buried) _clearAbove = ClearAbove(land, up);
            senses.ClearLine = _clearLine;

            // The player's own sums, before a soldier can take their place in its senses (Ralph loop pass 15): whether it
            // feels them at all, and whether it follows them.
            double playerAcross = hostile ? new Vec3d(senses.Player.X, 0, senses.Player.Z).Magnitude : double.PositiveInfinity;
            _felt = hostile && senses.Player.Magnitude < AmbusherBrain.FeelRange(_rules, Body, senses.Noise);
            bool followsPlayer = hostile && playerAcross < AmbusherBrain.HuntRange(_rules, Body, senses.Noise);

            // Whom it is after (Ralph loop pass 15, the camps' rules of pass 10): whoever hurt it last, while it feels where
            // they are; out on a world the nearest it feels, a soldier walking or firing or the player it follows (the nearest
            // steps win, as the Blind stalker's nearest sound); else the player, as before. Never changed while it rears,
            // strikes or holds. The player right at its hole is whom it is after, whatever hold or grudge.
            MannequinCombat person = null;
            if (hostile)
            {
                _ear.Hearing = _rules.huntRange * Body.FeelShare;
                _ear.SoldierNoise = SoldierNoise;
                _ear.ShotNoise = ShotNoise;
                _ear.LoudFor = ShotLoudFor;
                _ear.Memory = AmbusherBrain.LoseAfter;
                _ear.Close = _rules.closeRange;
                person = _camp.Think(this, transform.position, (float)AmbusherBrain.HuntRange(_rules, Body, SoldierNoise), Brain.Answering || _held != null,
                                     followsPlayer, Vector3.Distance(transform.position, feet), land != null, land != null, Time.time, playerAcross < _rules.closeRange);
            }
            // Back from the soldiers: a wait or a rise it began for one is not the player's.
            if (_camp.LeftPeople) Brain.Calm();
            if (person != null)
            {
                // Its senses are on the soldier now: where their feet are, how they walk, as loud as their steps or their shot
                // (silent while it only remembers them: it goes on to where it last felt them, as for the player).
                Vector3 theirs = CampFight.FeetOf(person);
                senses.Hostile = true;
                senses.Player = D(transform.InverseTransformPoint(theirs));
                senses.PlayerVelocity = D(transform.InverseTransformDirection(person.Stepping));
                senses.Noise = _camp.SeesPerson ? _ear.Loudness(Time.time - person.LastShotAt, person.Gait) : 0.0;
                if (look || !ReferenceEquals(person, _personLooked))
                {
                    _personLooked = person;
                    _personClear = !Physics.Linecast(mouth, theirs + up * 1.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                }
                senses.ClearLine = _personClear;
                _personAt = parent != null ? parent.InverseTransformPoint(theirs) : theirs;
            }
            else if (!ReferenceEquals(person, null))
            {
                // The soldier it is after was put away with their camp while it rears, strikes or holds (Ralph loop pass 15's
                // Unity review): it goes on, silent, at where they last stood, and a hold lets go (Hold); never on the player.
                senses.Hostile = true;
                senses.Player = D(transform.InverseTransformPoint(parent != null ? parent.TransformPoint(_personAt) : _personAt));
                senses.PlayerVelocity = default;
                senses.Noise = 0.0;
                senses.ClearLine = _personClear;
            }

            AmbusherOrders orders = Brain.Think(Body, senses, dt);
            if (orders.Mode != _lastMode)
            {
                Vector3 at = transform.position + up * 0.3f;
                // The strike and the rise are heard, in its own sounds (never another creature's or an enemy's).
                if (orders.Mode == AmbusherMode.Strike) Audio.AudioDirector.Play(StrikeSound, at);
                if (orders.Mode == AmbusherMode.Rise) Audio.AudioDirector.Play(RiseSound, at);
                // Up from tunnelling while the sand's edge refused its steps: as near as it could come.
                if (orders.Mode == AmbusherMode.Rise && _lastMode == AmbusherMode.Tunnel && _blocked) EdgeStops++;
                // Going back under at a soldier with nobody taken (a miss, a duck, a wait or a warning that came to nothing):
                // one more go at the camps for nothing; enough of them and it gives the camps up for a while.
                if (orders.Mode == AmbusherMode.Withdraw && _lastMode != AmbusherMode.Hold && !ReferenceEquals(person, null)
                    && _rest.WentUnder(Time.time, CampFight.Rules)) Rested(false);
                StrikeAfterRun(orders.Mode);
                _lastMode = orders.Mode;
            }
            // A hold on a soldier its brain ended by itself (hurt, its time up, they were taken out of its reach).
            if (!ReferenceEquals(_held, null) && orders.Mode != AmbusherMode.Hold)
                EndHold(Brain.LetGoBy == AmbusherLetGo.Hurt ? Playtest.HoldEnd.Hurt : Brain.LetGoBy == AmbusherLetGo.Time ? Playtest.HoldEnd.TimeUp : Playtest.HoldEnd.Gone);
            // Its warning is heard and seen (UI/WindupCues) until the strike is over: its own wind-up as it rears, and its
            // mark (the jaws flying wide) the very frame it takes aim. One at a soldier is heard, and put on the visor only once
            // its jaws could reach the player where they stand.
            WindupChange change = _windup.Step(Windups.Ambusher(orders));
            bool reaches = hostile && !_camp.AfterPlayer && _windup.Stage != WindupStage.None && JawsReach(orders, feet);
            _aim.Step(_windup.Stage, _camp.AfterPlayer, reaches);
            WindupTell.Tell(this, change, CoilSound, AimSound, transform.position + up * 0.3f, _aim);
            Move(orders, dt, land, out bool refused, out Vector3 moved);
            _blocked = refused;
            HearTunnel(orders, moved, dt, eye, hostile);
            bool feltQuarry = senses.Hostile && senses.Player.Magnitude < AmbusherBrain.FeelRange(_rules, Body, senses.Noise);
            if (land != null) Watch(hostile, feet, refused, moved, dt);
            Solid(!Brain.Buried);
            Pose(dt, orders, senses, feltQuarry);
            // Out of the ground it moves fast: its hitboxes must be where it is drawn when a shot is traced. Rearing and
            // striking always; coming up or lying spent only with the player near enough to be shooting at it (far off on a
            // world the ground has no colliders, so its line to them always reads clear).
            bool near = hostile && (feet - transform.position).sqrMagnitude < SyncWithin * SyncWithin;
            if (_solid && (orders.Mode == AmbusherMode.Coil || orders.Mode == AmbusherMode.Strike || orders.Mode == AmbusherMode.Hold
                           || (_clearLine && near && orders.Mode != AmbusherMode.Lurk))) Physics.SyncTransforms();
            _dragging = Vector3.zero;
            // Its jaws close: on whoever stands in them, soldiers too (Ralph loop pass 15).
            if (orders.Landed) Land(orders, eye, hostile, feet, person);
            if (orders.Holding) Hold(orders, eye, hostile, person);
        }

        /// <summary>
        /// Its tunnelling heard (Ralph loop pass 16, <see cref="TunnelSound"/>): the one looping sound goes to the tunnelling
        /// worm nearest the listener, its level following how far this one really moved this frame (refused at the edge of
        /// its sand, it still grinds); then the playtest log's count of its runs after the player.
        /// </summary>
        void HearTunnel(in AmbusherOrders orders, Vector3 moved, float dt, Transform eye, bool hostile)
        {
            bool tunnelling = orders.Mode == AmbusherMode.Tunnel && _rules.tunnelHeard;
            _tunnelTarget = TunnelSound.Target(tunnelling, moved.magnitude / dt, _rules.tunnelPace);
            _tunnelLevel = TunnelSound.Ease(_tunnelLevel, _tunnelTarget, dt, TunnelSound.FadeOutFor(orders.Mode));
            if (Playtest.PlaytestHooks.Log != null) CountTunnelRun(orders, eye, hostile);
            if (_tunnelLevel <= 0.0)
            {
                QuietTunnel();
                return;
            }
            Audio.AudioDirector audio = Audio.AudioDirector.Instance;
            if (audio == null) return;
            _tunnelFrom = Vector3.Distance(transform.position, audio.ListenerAt);
            if (!ReferenceEquals(_tunnelVoice, this))
            {
                Ambusher holder = _tunnelVoice;
                bool sounding = holder != null && holder._tunnelLevel > 0.0;
                if (!TunnelSound.Takes(_tunnelFrom, _tunnelLevel, _tunnelTarget,
                        sounding ? holder._tunnelFrom : 0.0, sounding ? holder._tunnelLevel : 0.0, sounding ? holder._tunnelTarget : 0.0)) return;
                _tunnelVoice = this;
            }
            audio.SetLoop(TunnelSound.Event, (float)_tunnelLevel, 0.05f, transform);
            audio.SetLoopPitch(TunnelSound.Event, (float)TunnelSound.Pitch(_tunnelLevel));
        }

        /// <summary>Its tunnelling sound stops, if this worm has it: it fades out over <see cref="TunnelSound.FadeOut"/>.</summary>
        void QuietTunnel()
        {
            _tunnelLevel = 0.0;
            if (!ReferenceEquals(_tunnelVoice, this)) return;
            _tunnelVoice = null;
            Audio.AudioDirector audio = Audio.AudioDirector.Instance;
            if (audio != null) audio.SetLoop(TunnelSound.Event, 0f, (float)TunnelSound.FadeOut);
        }

        /// <summary>
        /// For the playtest log (Ralph loop pass 16; its design review): a run is the stretch it tunnels after the player.
        /// It counts as faced the moment the player looks its way along the ground (<see cref="TunnelSound.Faces"/>), so a
        /// run still under way when the log is written is counted too. A run ends with it coming up at them (a strike may
        /// follow, <see cref="StrikeAfterRun"/>) or with them lost (they left its sand, it gave them up).
        /// </summary>
        void CountTunnelRun(in AmbusherOrders orders, Transform eye, bool hostile)
        {
            bool after = orders.Mode == AmbusherMode.Tunnel && Brain.AfterPlayer && _camp.AfterPlayer;
            if (after && !_tunnelRun)
            {
                _tunnelRun = true;
                _tunnelFaced = false;
                _tunnel.Runs++;
            }
            else if (!after && _tunnelRun)
            {
                _tunnelRun = false;
                if (orders.Mode == AmbusherMode.Rise && Brain.AfterPlayer && _camp.AfterPlayer)
                {
                    _tunnel.CameUp++;
                    _strikeAfterRun = true;
                }
            }
            if (!_tunnelRun || _tunnelFaced || !hostile || eye == null) return;
            Vector3 look = transform.InverseTransformDirection(eye.forward), from = transform.InverseTransformPoint(eye.position);
            if (TunnelSound.Faces(look.x, look.z, -from.x, -from.z))
            {
                _tunnelFaced = true;
                _tunnel.Faced++;
            }
        }

        /// <summary>
        /// For the playtest log: a run that ended with it coming up at the player is followed by its strike, counted where
        /// the strike lands (<c>Land</c>: bit or missed). Told each change of mode, before <c>_lastMode</c> moves on: going
        /// back down without striking (its warning called off, or it could not come up) counts as neither.
        /// </summary>
        void StrikeAfterRun(AmbusherMode now)
        {
            if (_strikeAfterRun && _lastMode != AmbusherMode.Strike
                && (now == AmbusherMode.Withdraw || now == AmbusherMode.Under || now == AmbusherMode.Tunnel || now == AmbusherMode.Lurk))
                _strikeAfterRun = false;
        }

        /// <summary>
        /// Its jaws close (the step its strike lands): a soldier it struck at that its brain judged in its jaws takes the
        /// jaws' blow on the piece they closed on (<see cref="CampFightRules.jaws"/>) and, if it can hold, is held by that
        /// piece; everyone else of the camps standing in them is bitten too, never through a wall; and the player is bitten as
        /// always when it struck at them, or, striking at a soldier, if their feet are in its jaws as well. Only one is held.
        /// </summary>
        void Land(in AmbusherOrders orders, Transform eye, bool hostile, Vector3 feet, MannequinCombat person)
        {
            Vector3 up = transform.up, jaws = transform.position + transform.forward * (float)(orders.Out + AmbusherBrain.GripGap) + up * JawsUp;
            Vector3 from = HeadPoint();
            bool tookSoldier = CampFight.Fighter(person) && orders.Bite > 0.0;
            if (tookSoldier)
            {
                // Pulled toward its hole as the jaws close, then held by the piece they closed on.
                bool bitten = CampFight.StrikePerson(this, _camp, person, jaws, from, transform.position - jaws, CampFight.Rules.jaws, out int piece);
                if (bitten && orders.Mode == AmbusherMode.Hold && CampFight.Fighter(person) && piece >= 0 && person.Owner.Model.OnBody((BodyPartId)piece))
                {
                    _held = person;
                    _heldPiece = piece;
                    if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.SoldierHeld(this, person.OnItsWay);
                }
                // Its brain took hold, but there is nothing to hold (a wall between, or the piece came off at once): it lets go.
                else if (orders.Mode == AmbusherMode.Hold) Brain.LetGo();
            }
            CampFight.StrikeAt(this, _camp, jaws, from, CampFight.Rules.jaws, _rules.biteRadius, tookSoldier ? person : null);
            if (!hostile) return;
            float bite = ReferenceEquals(person, null) ? (float)orders.Bite
                : _clearLine && Brain.BiteHits(D(transform.InverseTransformPoint(feet)), orders.Out) ? _rules.biteDamage * (float)Body.BiteShare : 0f;
            if (bite > 0f) Bite(eye, bite, true);
            // The playtest log: the strike after a run that ended with it coming up at the player bit them or missed.
            if (_strikeAfterRun && ReferenceEquals(person, null))
            {
                if (bite > 0f) _tunnel.Bit++;
                else _tunnel.Missed++;
                _strikeAfterRun = false;
            }
        }

        /// <summary>
        /// While it holds on: the player is dragged and bitten in beats, as always. A soldier is kept off their feet, dragged to
        /// its hole and chewed on each beat on the piece it closed on (<see cref="CampFightRules.chew"/>); when that piece comes
        /// off, or they are out of the fight, it lets go.
        /// </summary>
        void Hold(in AmbusherOrders orders, Transform eye, bool hostile, MannequinCombat person)
        {
            Vector3 pull = transform.TransformDirection(V(orders.Pull));
            // By reference (Ralph loop pass 15's Unity review): a soldier put away with their camp while held is a destroyed
            // object that reads as null, and their hold must end, never pass to the player.
            if (ReferenceEquals(_held, null))
            {
                // A hold with no soldier taken (its jaws closed on nobody it could hold, or on someone since put away): it lets go.
                if (!ReferenceEquals(person, null))
                {
                    Brain.LetGo();
                    return;
                }
                // The player in its jaws, as always.
                if (!hostile) return;
                if (orders.Bite > 0.0) Bite(eye, (float)orders.Bite, false);
                _dragging = pull;
                Drag(eye, pull);
                return;
            }
            if (!ReferenceEquals(_held, person) || !CampFight.Fighter(_held))
            {
                Brain.LetGo();
                EndHold(Playtest.HoldEnd.Gone);
                return;
            }
            _held.HeldByCreature(pull);
            if (orders.Bite > 0.0) CampFight.Chew(this, _camp, _held, _heldPiece, HeadPoint(), CampFight.Rules.chew);
            if (CampFight.Fighter(_held) && _held.Owner.Model.OnBody((BodyPartId)_heldPiece)) return;
            // The piece it held came off (a leg below the knee): it lets go, and the soldier is down to crawling.
            Brain.LetGo();
            EndHold(CampFight.Fighter(_held) ? Playtest.HoldEnd.PieceOff : Playtest.HoldEnd.Gone);
        }

        /// <summary>
        /// Its hold on a soldier is over (the playtest log counts how), and with it, however it ended, it gives the camps up
        /// for a while (<see cref="CampRest"/>; not when it is put away or dies, <paramref name="rest"/> false).
        /// </summary>
        void EndHold(Playtest.HoldEnd how, bool rest = true)
        {
            if (ReferenceEquals(_held, null)) return;
            // Free at once: no longer dragged (a hold lapses by itself only after Unity's longest frame).
            if (_held != null) _held.LetGoByCreature();
            _held = null;
            _heldPiece = -1;
            if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.HoldOnSoldierEnded(this, how);
            if (!rest) return;
            _rest.HoldEnded(Time.time, CampFight.Rules);
            Rested(true);
        }

        /// <summary>Its rest from the camps began (<see cref="CampRest"/>): its camp side gives them up until it ends.</summary>
        void Rested(bool afterHold)
        {
            _camp.RestUntil = (float)_rest.Until;
            if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.CampRest(this, afterHold, CampFight.Rules.campRestSeconds);
        }

        /// <summary>How high over the ground its jaws close (metres): round a standing person's shins.</summary>
        const float JawsUp = 0.3f;

        /// <summary>
        /// Where its jaws will close (<see cref="AmbusherOrders.JawsAhead"/> along its heading) could reach the player's feet
        /// where they stand, by its bite's own reach and <see cref="WarningAim.Margin"/>: for the visor, while it strikes at
        /// one of the camps' soldiers.
        /// </summary>
        bool JawsReach(in AmbusherOrders orders, Vector3 feet)
        {
            Vector3 up = transform.up, at = transform.position + transform.forward * (float)orders.JawsAhead;
            Vector3 apart = feet - at;
            float high = Vector3.Dot(apart, up);
            return WarningAim.BiteReaches((apart - up * high).magnitude, high, _rules.biteRadius, AmbusherBrain.TooHigh, AmbusherBrain.TooHigh);
        }

        /// <summary>How near the player must be (metres) for its hitboxes to be kept in step every frame while it comes up or lies spent.</summary>
        const float SyncWithin = 30f;

        /// <summary>Wholly under the ground it cannot be hit, and its hitboxes cost nothing.</summary>
        void Solid(bool solid)
        {
            if (solid == _solid) return;
            _solid = solid;
            for (int i = 0; i < _colliders.Count; i++)
                if (_colliders[i] != null) _colliders[i].enabled = solid;
            // Nor is any of it drawn down there.
            for (int i = 0; i < _drawn.Count; i++)
                if (_drawn[i] != null) _drawn[i].enabled = solid;
        }

        Vector3 HeadPoint() => _node[0] != null ? _node[0].position : transform.position;

        void Bite(Transform eye, float damage, bool first)
        {
            Vector3 from = HeadPoint(), chest = eye.position - transform.up * 0.35f;
            if (first) Audio.AudioDirector.Play("gore.splat", chest, 0.6f, 0.9f);
            PlayerHealth player = CombatWorld.Player;
            Vector3 way = chest - from;
            if (player != null) player.TakeDamage(damage, way.sqrMagnitude > 0.0001f ? way.normalized : transform.forward, StrikeWords.Burrow);
        }

        /// <summary>Whoever it holds goes where it drags them; they can still look round and shoot.</summary>
        void Drag(Transform eye, Vector3 velocity)
        {
            if (_walker == null && !_lookedForWalker)
            {
                _walker = eye.GetComponentInParent<FpsController>();
                _lookedForWalker = true;
            }
            if (_walker != null)
            {
                _walker.Carry(velocity);
                return;
            }
            // Out on a world: the suit, on foot (Carry does nothing to someone driving or aboard, who is let go of when out of reach).
            OrbitalAnte.Ship.Astronaut suit = OrbitalAnte.Ship.Astronaut.Current;
            if (suit != null) suit.Carry(velocity);
        }

        /// <summary>
        /// It only ever moves under the ground, where nothing is in its way. In the practice range it keeps to the level it
        /// is on. On a world it keeps to the built ground under it and only to its sand: a step out of the dunes (or into the
        /// water, or a cave's mouth) is refused, and the edge of the sand is where it stops (<paramref name="refused"/>).
        /// </summary>
        void Move(in AmbusherOrders orders, float dt, LandFooting land, out bool refused, out Vector3 moved)
        {
            refused = false;
            moved = Vector3.zero;
            Vector3 up = transform.up;
            if (orders.TurnRate != 0.0) transform.rotation = Quaternion.AngleAxis((float)orders.TurnRate * Mathf.Rad2Deg * dt, up) * transform.rotation;
            Vector3 local = V(orders.Velocity) * dt;
            if (local.sqrMagnitude > 0f)
            {
                Vector3 step = transform.TransformDirection(local);
                step -= up * Vector3.Dot(step, up);
                if (land == null)
                {
                    transform.position += step;
                    moved = step;
                }
                else
                {
                    Vector3 from = transform.position, to = land.OnTheGround(from + step);
                    if (InSand(land, to))
                    {
                        transform.position = to;
                        moved = to - from;
                    }
                    else refused = true;
                }
            }
            // On a world: back onto the ground under it (a tile is built again finer as the player comes near) and lying
            // along it over the length of its strike, so its body and its strike follow a dune's slope.
            if (land != null) CreatureGround.Keep(land, transform, (float)_rules.strikeRange * 0.5f, 0.8f, Mathf.Atan(Mathf.Max(0f, Steepest)), dt);
        }

        /// <summary>
        /// Out on a world, whether a point on the ground is its sand (<see cref="Burrow"/>; anywhere, with none), above the
        /// water and clear of a cave's mouth.
        /// </summary>
        bool InSand(LandFooting land, Vector3 onTheGround)
        {
            if (land.World == null) return false;
            Vec3d inBody = D(land.World.InverseTransformPoint(onTheGround));
            double r = inBody.Magnitude;
            if (r < 1e-6) return false;
            if (Burrow != null && !Burrow.Sandy(inBody / r)) return false;
            return land.AboveWater(onTheGround) >= LandFooting.DryMargin && !land.AtACave(onTheGround);
        }

        /// <summary>
        /// Under the ground: is there ground here to come up through, with nothing solid standing on it? People and creatures
        /// do not count; it comes up under them gladly. In the practice range, by the colliders as it always was. On a world,
        /// by the terrain's own sums: its sand, no steeper than it can lie along over its strike, and nothing standing a
        /// metre up (a rock, a tree, a crate), looked for clear of the ground's own collider on any slope it comes up on.
        /// </summary>
        bool ClearAbove(LandFooting land, Vector3 up)
        {
            Vector3 at = transform.position;
            if (land == null)
                return !Physics.CheckSphere(at + up * 0.75f, 0.55f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(at + up * 0.3f, -up, 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (!InSand(land, at)) return false;
            Vector3 radial = land.Up(at), f = Vector3.ProjectOnPlane(transform.forward, radial).normalized, r = Vector3.Cross(radial, f);
            float run = (float)_rules.strikeRange * 0.5f, most = Mathf.Max(0f, Steepest) * run;
            for (int k = 0; k < 4; k++)
            {
                Vector3 way = (k & 1) == 0 ? f : r;
                Vector3 there = land.OnTheGround(at + way * (k < 2 ? run : -run));
                if (Mathf.Abs(Vector3.Dot(there - at, radial)) > most) return false;
            }
            return !Physics.CheckSphere(at + radial * 1.0f, 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Out on a world, whether it could answer the player, for its pay (<see cref="BurrowReach"/>): how far off they are
        /// along the ground and above it, whether it was refused a step (the edge of its sand), whether it gained on them,
        /// and whether they stand where it could never come up and strike them (looked at four times a second).
        /// </summary>
        void Watch(bool hostile, Vector3 feet, bool refused, Vector3 moved, float dt)
        {
            float across = 0f, rise = 0f, gained = 0f;
            if (hostile)
            {
                Vector3 up = transform.up, to = feet - transform.position;
                rise = Vector3.Dot(to, up);
                Vector3 flat = to - up * rise;
                across = flat.magnitude;
                gained = across > 1e-3f ? Vector3.Dot(moved, flat / across) : 0f;
            }
            // After a soldier (Ralph loop pass 15), its fight says nothing of the player: what was judged is kept, and a player
            // where it could never come up and strike them is out of its reach at once.
            if (hostile && !_camp.AfterPlayer) _reach.Busy(_cannotCome, across, rise, AmbusherBrain.TooHigh, Steepest);
            else _reach.Step(hostile, Body.CanBite, Hunting, Brain.Answering, refused, _cannotCome, across, rise, gained, _rules.strikeRange, AmbusherBrain.TooHigh, dt);
        }

        /// <summary>
        /// Whether the player stands where it could never come up and strike them (<see cref="BurrowGround.CannotCome"/>):
        /// further from its hole than it goes and strikes, or with none of its sand within its strike of the ground under them.
        /// </summary>
        bool CannotCome(LandFooting land, Vector3 feet, Vector3 home)
        {
            // Up on something (a rock, a crate, the rover) or held up on the jets, higher than its strike rises: out of its
            // reach while they stay there. A jump's arc never counts.
            OrbitalAnte.Ship.Astronaut suit = OrbitalAnte.Ship.Astronaut.Current;
            bool standing = suit != null && suit.Mode == OrbitalAnte.Ship.AstronautMode.Outside && !suit.Airborne;
            return CannotCome(land, feet, home, CombatWorld.PlayerOnJets, standing, BurrowGround.MostLooks, out _, out _);
        }

        /// <summary>Someone with their boots here, held up on jets or standing (on the ground or up on something), out of its strike.</summary>
        /// <param name="mostLooks">Looks at the sand it may take (<see cref="BurrowGround.SandWithin(Vec3d,double,int,out int,out bool)"/>).</param>
        /// <param name="looks">Looks it took.</param>
        /// <param name="sure">False when it ran out of looks before it knew: the answer is then "cannot come" and is not kept.</param>
        bool CannotCome(LandFooting land, Vector3 feet, Vector3 home, bool onJets, bool standing, int mostLooks, out int looks, out bool sure)
        {
            looks = 0;
            sure = true;
            if (land.World == null) return false;
            Vector3 radial = land.Up(feet);
            float fromHome = Vector3.ProjectOnPlane(feet - home, radial).magnitude;
            double rear = AmbusherBrain.RearRange(_rules);
            if (BurrowGround.HeldBack(fromHome, _rules.roamRadius, rear)) return true;
            Vector3 ground = land.OnTheGround(feet);
            if (BurrowGround.Perched(Vector3.Dot(feet - ground, radial), onJets, standing)) return true;
            return Burrow != null && Burrow.CannotCome(D(land.World.InverseTransformPoint(ground)), fromHome, _rules.roamRadius, rear, mostLooks, out looks, out sure);
        }

        /// <summary>
        /// Whether one of the camps' soldiers with their boots here stands where it could come up and strike them (Ralph loop
        /// pass 15): the player's own test (<see cref="CannotCome"/>), a soldier taken as standing on whatever is under them
        /// and never on jets. Only such a soldier is felt (<see cref="CampSide.HeardIn"/>), as only a soldier in the Blind
        /// stalker's cave is heard: a squad on the rock beside its sand, or on its sand further off than it ever goes, never
        /// draws it, and their shots never turn it on them, so it is never held in a fight it could only lose while they fire
        /// at it from where it cannot come (pass 15: in the model it came up at its edge, was shot, ducked and came up again
        /// for as long as they stood there). Anywhere in the practice range. Someone further off than it ever goes is a sum;
        /// a place off its sand is kept (<see cref="_places"/>); the looks a frame are shared (<see cref="LooksAFrame"/>).
        /// </summary>
        bool CanComeTo(Vector3 feet)
        {
            if (!(Footing is LandFooting land) || land.World == null) return true;
            Transform parent = transform.parent;
            Vector3 home = parent != null ? parent.TransformPoint(_home) : _home;
            if (BurrowGround.HeldBack(Vector3.ProjectOnPlane(feet - home, land.Up(feet)).magnitude, _rules.roamRadius, AmbusherBrain.RearRange(_rules)))
                return false;
            Vector3 at = land.World.InverseTransformPoint(feet);
            for (int i = 0; i < _placesKept; i++)
                if ((_places[i].At - at).sqrMagnitude < PlaceWithin * PlaceWithin) return _places[i].Can;
            if (_lookedOn != Time.frameCount) { _lookedOn = Time.frameCount; _looked = 0; }
            bool can, sure;
            int looks;
            using (ReachMarker.Auto())
                can = !CannotCome(land, feet, home, onJets: false, standing: true, Mathf.Max(1, LooksAFrame - _looked), out looks, out sure);
            _looked += looks;
            if (!sure) return false;
            if (looks > 1)
            {
                _places[_nextPlace] = new JudgedPlace { At = at, Can = can };
                _nextPlace = (_nextPlace + 1) % _places.Length;
                if (_placesKept < _places.Length) _placesKept++;
            }
            return can;
        }

        /// <param name="feels">It feels whoever it is after (the player, or a soldier): its feelers rise and follow them.</param>
        void Pose(float dt, in AmbusherOrders orders, in AmbusherSenses senses, bool feels)
        {
            var input = new AmbusherAnimInput { Mode = orders.Mode, T = orders.T, Out = orders.Out, Feels = feels, Player = senses.Player, Slack = orders.Slack };
            _animator.Update(Body, input, dt, _pose);
            Mound();
            // Wholly under the ground nothing of it is drawn or can be hit: its pieces are left where they are.
            if (Brain.Buried && !_solid) return;
            for (int i = 0; i < AmbusherLayout.Nodes; i++)
            {
                if (_node[i] == null) continue;
                _node[i].SetLocalPositionAndRotation(V(_pose.NodePosition[i]), Q(_pose.NodeRotation[i]));
                // What is down the burrow is not drawn.
                bool shown = _pose.NodePosition[i].Y > -0.3;
                if (_nodeDrawn[i] != null && _nodeDrawn[i].enabled != shown) _nodeDrawn[i].enabled = shown;
            }
            for (int side = 0; side < AmbusherLayout.Jaws; side++)
                if (_jaw[side] != null) _jaw[side].SetLocalPositionAndRotation(V(_pose.JawPosition[side]), Q(_pose.JawRotation[side]));
            for (int feeler = 0; feeler < AmbusherLayout.Feelers; feeler++)
                if (_feeler[feeler] != null) _feeler[feeler].SetLocalPositionAndRotation(V(_pose.FeelerPosition[feeler]), Q(_pose.FeelerRotation[feeler]));
        }

        void Mound()
        {
            if (_rim != null)
            {
                // The ring of ground sinks flat when it has gone, swells as it comes up, and runs low while it tunnels.
                float mound = Mathf.Clamp01((float)_pose.Mound);
                bool shown = mound > 0.02f;
                if (_rim.gameObject.activeSelf != shown) _rim.gameObject.SetActive(shown);
                if (shown)
                {
                    _rim.localScale = new Vector3(0.75f + 0.25f * mound, mound, 0.75f + 0.25f * mound);
                    TintHeap();
                }
            }
        }

        /// <summary>
        /// Which paint the heap is drawn with (<see cref="HeapLook"/>): the game's model shader with its pictures or
        /// without, the game's ground shader (Shine at 0), or a shader of someone else's. Only in linear colour: the
        /// paint's numbers are linear light, and in a project set to gamma colour the tint would turn the heap near white.
        /// </summary>
        static HeapPaint PaintOf(Material material)
        {
            if (material == null || material.shader == null || QualitySettings.activeColorSpace != ColorSpace.Linear) return HeapPaint.None;
            string name = material.shader.name;
            if (name == "OrbitalAnte/Model") return material.IsKeywordEnabled(OrbitalAnte.Planets.PlanetMaterials.TexturedKeyword) ? HeapPaint.Pictures : HeapPaint.Corners;
            return name == "OrbitalAnte/Terrain" ? HeapPaint.Corners : HeapPaint.None;
        }

        /// <summary>
        /// Out on a world, the heap takes the colour of the ground under it (<see cref="HeapLook"/>), looked at again as it
        /// moves and now and then while it lies still; in the practice range (no world's ground to take the colour of), or drawn with a shader of someone else's,
        /// it keeps its paint, and so it does with the dial <see cref="AmbusherRules.heapTakesGround"/> off (to compare on
        /// the Deck; turned off while a heap is tinted, the tint is taken off). Called the frames it shows, before it is
        /// drawn, so it is never seen in its paint first.
        /// </summary>
        void TintHeap()
        {
            if (_rimDrawn == null) return;
            if (_rules != null && !_rules.heapTakesGround)
            {
                if (_rimTinted)
                {
                    _rimDrawn.SetPropertyBlock(null);
                    _rimTinted = false;
                }
                return;
            }
            if (_heapPaint == HeapPaint.None || !(Footing is LandFooting land)) return;
            Vector3 at = _rim.position;
            // Kept in the world's space, so a re-centre of the solar system is not taken for the heap moving.
            Vector3 held = land.Hold(at);
            float now = Time.time;
            if (!HeapLook.LookAgain(_rimTinted, (held - _rimTintAt).magnitude, now - _rimTintTime)) return;
            float r, g, b;
            using (TintMarker.Auto())
            {
                if (!land.GroundColour(at, out float gr, out float gg, out float gb)) return;
                HeapLook.Tint(gr, gg, gb, _heapPaint, out r, out g, out b);
            }
            if (_rimTint == null) _rimTint = new MaterialPropertyBlock();
            // A multiplier worked out in linear colour: SetVector hands it over as it is (SetColor would take it for sRGB
            // and turn it linear again in a linear project).
            _rimTint.SetVector(BaseColorId, new Vector4(r, g, b, 1f));
            _rimDrawn.SetPropertyBlock(_rimTint);
            _rimTinted = true;
            _rimTintAt = held;
            _rimTintTime = now;
        }

        // ------------------------------------------------------------------ being hit

        public HitOutcome TakeHit(AmbusherPart part, in HitInfo hit)
        {
            var outcome = new HitOutcome { Hit = true };
            // Under the ground, and until its head is out of it again, nothing reaches it.
            if (!Alive || Brain.Buried || (Brain.Mode == AmbusherMode.Rise && _pose.NodePosition[0].Y < 0.0)) return outcome;
            outcome.Enemy = true;
            outcome.Target = this;
            _hurtSinceWoke = true;
            // A soldier's bullet turns it on that soldier; the player's, on the player (CampSide, Ralph loop pass 15).
            _camp.HurtBy(hit.By, Time.time);
            AmbusherHit result;
            switch (part.Piece)
            {
                case AmbusherPiece.Jaw:
                    result = Body.HitJaw(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Ambusher jaw";
                    if (result.JawLost >= 0)
                    {
                        LoseJaw(result.JawLost, hit.Direction);
                        // A jaw gone calls off a warning and lets go of whoever it holds.
                        if (Brain.Flinch(Body)) _animator.Flinch(new Vec3d(Random.Range(-2f, 2f), 0, -3.0));
                    }
                    outcome.Severed = result.JawLost >= 0;
                    break;
                case AmbusherPiece.Feeler:
                    result = Body.HitFeeler(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Ambusher feeler";
                    if (result.FeelerLost >= 0) LoseFeeler(result.FeelerLost, hit.Direction);
                    outcome.Severed = result.FeelerLost >= 0;
                    break;
                case AmbusherPiece.Seg:
                    result = Body.HitSeg(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Ambusher body";
                    outcome.Severed = result.CutAt >= 0;
                    break;
                default:
                    result = Body.HitHead(hit.Damage);
                    outcome.Label = "Ambusher head";
                    break;
            }
            bool killed = result.Killed;
            // Where it landed, for the hit marker: the body rings gold, the head only knocks, and a jaw is plain while it
            // holds (it is shot off to break a hold) and a weapon gone once it breaks (WhereToShoot). Read before the
            // one-hit-kill line below, which starts the shared result afresh.
            outcome.Zone = WhereToShoot.Ambusher(part.Piece, part.Piece == AmbusherPiece.Jaw && result.JawLost >= 0);
            // A one-hit-kill gun kills wherever it lands, after the struck piece has taken its hit.
            if (hit.Lethal && !killed) killed = Body.HitHead(0, lethal: true).Killed;
            bool armour = outcome.Zone == HitZone.Armour;
            if (!killed) Brain.Hurt(hit.Damage, Body);
            // Hurt by the player, it is after them for its pay a while yet, wherever it goes meanwhile.
            if (hit.By == null) _reach.Hurt();
            Vector3 push = transform.InverseTransformDirection(hit.Direction);
            _animator.Flinch(new Vec3d(push.x, 0, push.z) * (outcome.Severed ? 1.5 : 0.5));
            GoreFx gore = GoreFx.Instance;
            // Its head is armour and says so: no blood, a dull knock. Its body and its jaws bleed, like every other jaw.
            if (armour && !killed) Audio.AudioDirector.Play("impact.armor", hit.Point, 0.7f, 0.85f);
            else if (gore != null) gore.Burst(hit.Point, -hit.Direction, outcome.Severed ? 16 : 8, outcome.Severed ? 6f : 4.5f);
            if (killed)
            {
                outcome.Killed = true;
                // Killed by a soldier's bullet: still the player's kill if they hurt it lately (Tasks.TaskDirector).
                CampFight.Died(this, hit);
                Burst(hit);
            }
            // Hitstop and shake only when something came off or it died, as for people (Part B: on a limb popping): a hit
            // that takes nothing off is 0, or every shot on a creature froze the game for 50 ms (pass 7).
            outcome.Juice = outcome.Killed ? 1f : outcome.Severed ? 0.6f : 0f;
            return outcome;
        }

        Transform LooseParent => CombatWorld.DropParent != null ? CombatWorld.DropParent : transform.parent;

        void LoseJaw(int side, Vector3 direction)
        {
            Transform jaw = _jaw[side];
            if (jaw == null) return;
            _jaw[side] = null;
            Transform head = _node[0];
            float s = (float)AmbusherLayout.Sign(side);
            Vector3 up = transform.up, outward = head != null ? head.TransformDirection(new Vector3(s, 0f, 0.3f).normalized) : up;
            // The wound on the head, looking out along where the jaw was, and on the jaw, looking back.
            if (head != null) Wound(head, V(AmbusherLayout.HingeOf(side)), Quaternion.LookRotation(new Vector3(s * 0.5f, 0f, 1f), Vector3.up), (float)AmbusherLayout.JawThick * 1.3f);
            WalkerChunk chunk = Throw(jaw, "Ambusher jaw", 3f, direction * 3f + outward * Random.Range(3f, 5f) + up * Random.Range(3f, 5f));
            Wound(jaw, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), (float)AmbusherLayout.JawThick * 1.3f);
            Pop(chunk.transform.position, outward, 14, "gore.pop.medium");
        }

        void LoseFeeler(int index, Vector3 direction)
        {
            Transform feeler = _feeler[index];
            if (feeler == null) return;
            _feeler[index] = null;
            Vector3 up = transform.up;
            WalkerChunk chunk = Throw(feeler, "Ambusher feeler", 0.6f, direction * 3f + feeler.forward * Random.Range(2f, 4f) + up * Random.Range(2f, 4f));
            Wound(feeler, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), (float)AmbusherLayout.FeelerRadius * 1.6f);
            Pop(chunk.transform.position, feeler.forward, 5, "gore.pop.small");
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
            Forget(piece);
            Loosen(piece, chunk.transform);
            chunk.Body.linearVelocity = velocity;
            chunk.Body.angularVelocity = Random.onUnitSphere * Random.Range(3f, 8f);
            return chunk;
        }

        /// <summary>A piece that has left is no longer switched off and on with the animal.</summary>
        void Forget(Transform piece)
        {
            foreach (Collider collider in piece.GetComponents<Collider>()) _colliders.Remove(collider);
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>())
            {
                _drawn.Remove(renderer);
                renderer.enabled = true;
            }
        }

        static void Loosen(Transform piece, Transform chunk, bool solid = true)
        {
            foreach (Collider collider in piece.GetComponents<Collider>())
            {
                // What only rides along has its collider switched off before it is moved, so the physics never takes
                // it up; what is thrown has it switched on, in case it was under the ground a moment ago.
                collider.enabled = solid;
            }
            piece.SetParent(chunk, true);
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Gib;
            var part = piece.GetComponent<AmbusherPart>();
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
            Mesh mesh = ModelLibrary.PartMesh(AmbusherLayout.Model, AmbusherLayout.Stump);
            if (mesh == null) return;
            var go = new GameObject("Wound");
            go.layer = on.gameObject.layer;
            go.transform.SetParent(on, false);
            go.transform.SetLocalPositionAndRotation(at, facing);
            go.transform.localScale = Vector3.one * (size / (float)AmbusherLayout.StumpRadius);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            Quiet(renderer);
            // A wound on a piece still part of the animal goes under the ground with it.
            if (on.IsChildOf(transform)) { _drawn.Add(renderer); renderer.enabled = _solid; }
        }

        /// <summary>
        /// It dies: whatever is out of the ground comes apart at every joint, and what was inside comes out. What is
        /// still down the burrow stays there. Shot through, the two ends at the cut show the wound.
        /// </summary>
        void Burst(in HitInfo hit)
        {
            // A soldier in its jaws goes free with it.
            EndHold(Playtest.HoldEnd.Gone, false);
            Vector3 up = transform.up;
            int cut = Body.CutAt;
            Vector3 middle = cut >= 0 && _node[cut + 1] != null ? _node[cut + 1].position : HeadPoint();
            if (Vector3.Dot(middle - transform.position, up) < 0.1f) middle = transform.position + up * 0.3f;
            float cutWide = (float)AmbusherLayout.SegHalfWidth * 0.62f;
            for (int i = 0; i < AmbusherLayout.Nodes; i++)
            {
                Transform node = _node[i];
                if (node == null) continue;
                _node[i] = null;
                // Under the ground: it stays there.
                if (Vector3.Dot(node.position - transform.position, up) < 0.02f) continue;
                Vector3 away = node.position - middle;
                away = away.sqrMagnitude > 0.0001f ? away.normalized : up;
                Vector3 velocity = away * Random.Range(1.5f, 4f) + node.right * Random.Range(-3f, 3f) + up * Random.Range(3f, 6.5f) + hit.Direction * 2f;
                WalkerChunk chunk = Throw(node, i == 0 ? "Ambusher head" : "Ambusher body", i == 0 ? 7f : 5f, velocity);
                if (cut >= 0 && i == cut + 1)
                {
                    // The length that was shot through shows the wound at both its ends.
                    Wound(node, new Vector3(0f, 0f, (float)(AmbusherLayout.Spacing * 0.5 + AmbusherLayout.WoundOutFront)), Quaternion.identity, cutWide);
                    Wound(node, new Vector3(0f, 0f, -(float)(AmbusherLayout.Spacing * 0.5 + AmbusherLayout.WoundOutBack)), Quaternion.Euler(0f, 180f, 0f), cutWide);
                }
                if (i != 0) continue;
                for (int side = 0; side < AmbusherLayout.Jaws; side++)
                {
                    if (_jaw[side] != null) Loosen(_jaw[side], chunk.transform, false);
                    _jaw[side] = null;
                }
                for (int feeler = 0; feeler < AmbusherLayout.Feelers; feeler++)
                {
                    if (_feeler[feeler] != null) Loosen(_feeler[feeler], chunk.transform, false);
                    _feeler[feeler] = null;
                }
            }
            for (int k = 0; k < AmbusherLayout.Meat.Length; k++)
            {
                Mesh mesh = ModelLibrary.PartMesh(AmbusherLayout.Model, AmbusherLayout.Meat[k]);
                if (mesh == null) continue;
                WalkerChunk chunk = WalkerChunk.Make("Ambusher meat", middle + Random.insideUnitSphere * 0.1f + up * 0.15f, Random.rotation, LooseParent, 3f, _rules.pieceLife, _rules.maxLoosePieces);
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
                gore.Burst(middle, up, 45, 9f);
                gore.Burst(middle, hit.Direction, 25, 7f);
            }
            Audio.AudioDirector.Play("gore.pop.torso", middle, 1f, 0.85f);
            // The ring of ground stays where it was for as long as the pieces lie: with the world, out on one, which turns
            // and moves under the player (nothing on it may hang from the spawner, which never moves).
            if (_rim != null && _rim.gameObject.activeSelf)
            {
                _rim.SetParent(Footing is LandFooting && transform.parent != null ? transform.parent : LooseParent, true);
                Destroy(_rim.gameObject, _rules.pieceLife);
                _rim = null;
            }
            ModelDetail.LetGo(gameObject);
            Died?.Invoke(this);
            Everyone.Remove(this);
            Destroy(gameObject);
        }
    }
}
