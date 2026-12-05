using System.Collections.Generic;
using OrbitalAnte.AI;
using OrbitalAnte.Core;
using OrbitalAnte.Dismemberment;
using OrbitalAnte.Gore;
using OrbitalAnte.Look;
using OrbitalAnte.Player;
using UnityEngine;

namespace OrbitalAnte.Creatures
{
    /// <summary>One hitbox of a Roller: its head, a segment's soft body, a plate, the tail fan or a leg.</summary>
    public sealed class RollerPart : MonoBehaviour, IHittable
    {
        [System.NonSerialized] public Roller Owner;
        [System.NonSerialized] public RollerPiece Piece;
        /// <summary>Which segment (0 to 6) or which leg (0 to 13).</summary>
        [System.NonSerialized] public int Index;

        public HitOutcome Hit(in HitInfo hit) => Owner != null ? Owner.TakeHit(this, hit) : new HitOutcome { Hit = true };

        public string DescribeForDebug()
        {
            if (Owner == null) return "Creature piece";
            RollerBody body = Owner.Body;
            switch (Piece)
            {
                case RollerPiece.Head: return "Roller head " + Mathf.CeilToInt((float)body.Head);
                case RollerPiece.Soft: return "Roller soft body " + Mathf.CeilToInt((float)body.Soft);
                case RollerPiece.Plate: return "Roller plate " + Mathf.CeilToInt((float)body.PlateHp(Index));
                case RollerPiece.Tail: return "Roller tail " + Mathf.CeilToInt((float)body.TailHp);
                default: return "Roller leg " + Mathf.CeilToInt((float)body.LegHp(Index));
            }
        }
    }

    /// <summary>
    /// The Roller in the world: an alien from the giant isopod (Matthew, 17 Nov 2026). The rules are plain C#
    /// (<see cref="RollerBody"/>, <see cref="RollerAnimator"/>, <see cref="RollerBrain"/>); this turns them into
    /// objects.
    ///
    /// - Its head, seven segments, seven plates, tail and fourteen legs are each an object and a hitbox. Plates, legs
    ///   and the tail come off as loose pieces (<see cref="WalkerChunk"/>, shared with the walkers) and leave a wound.
    /// - It is not a physics object while alive: its brain moves it over the ground, walking or as a ball. "Up" is its
    ///   own transform's up, never +Y.
    /// - It dies only when its soft body or its head gives way; then it bursts into its segments.
    /// </summary>
    public sealed class Roller : MonoBehaviour, IWindup, ICreature, ICampFoe
    {
        /// <summary>Who pays for it, given by whatever woke it; null in the practice range.</summary>
        public CreatureCredit Credit { get; set; }
        /// <summary>Its kind, its model's name, for the aim line (<see cref="WhereToShoot"/>).</summary>
        public string Kind => "Roller";
        /// <summary>
        /// Whether it could answer the player: in the practice range always; on a world, until it has been kept from them
        /// a while (on a ledge it cannot climb, beyond the sea's edge: <see cref="LandReach"/>), so a kill from there pays nothing.
        /// </summary>
        public bool InReach => !(Footing is LandFooting) || _reach.InReach;
        readonly LandReach _reach = new LandReach();
        public RollerBody Body { get; private set; }
        public RollerBrain Brain { get; private set; }
        /// <summary>Where its strike comes from, for the visor (UI/WindupCues): the middle of the ball.</summary>
        public Vector3 WindupPoint => Middle();
        /// <summary>
        /// A roll at one of the camps' soldiers is no warning to the player until the player stands in its line
        /// (<see cref="WarningAim"/>, <see cref="RollerBrain.LineReaches"/>): the visor shows only one at them (its sounds always play).
        /// </summary>
        public WindupStage Windup => isActiveAndEnabled && Alive && _aim.AtPlayer ? _windup.Stage : WindupStage.None;
        public float WindupProgress => _windup.Progress;
        /// <summary>While it rolls: still coming the player's way (<see cref="RollerBrain.RollReaches"/>), and it has not hit them already.</summary>
        public bool Threatens => _threatens;
        readonly WindupTrack _windup = new WindupTrack();
        bool _threatens = true;
        public bool Alive => Body != null && Body.Alive;
        /// <summary>
        /// True while it sees the player or, hurt, still knows where they are, and can still hurt them: for the music and
        /// the readout, as a creature after them (one with too few plates to roll, making off, is not).
        /// </summary>
        public bool AwareOfPlayer => Alive && _camp.AfterPlayer && (_sees || Brain != null && Brain.Alerted) && Body.CanRoll;
        /// <summary>Whom it is after, the player or one of the camps' soldiers, and whom its strike last landed on (Ralph loop pass 10).</summary>
        public CampSide Camp => _camp;
        readonly CampSide _camp = new CampSide();
        /// <summary>Whether the warning under way is one at the player (it is after them, or they stand in its line).</summary>
        readonly WarningAim _aim = new WarningAim();
        /// <summary>Where a soldier aims at it: the middle of its body, or of the ball.</summary>
        public Vector3 AimPoint => Middle();
        /// <summary>The soldiers this roll has gone over already: once a roll each, as for the player.</summary>
        readonly List<MannequinCombat> _rolledOver = new List<MannequinCombat>(4);
        public event System.Action<Roller> Died;

        /// <summary>
        /// What it stands on: flat ground in the practice range (the old rule), a world's own ground out there
        /// (<see cref="LandFooting"/>, given by <see cref="LandCreatures"/>), which it lies along on a slope.
        /// </summary>
        public Footing Footing { get; set; } = Footing.Flat;
        /// <summary>The steepest ground it walks over on a world, and rolls over as a ball (rise over run); the practice range is flat.</summary>
        public float Steepest { get; set; } = 0.6f;
        public float RollSteepest { get; set; } = 0.45f;
        /// <summary>The most it leans to lie along a slope, radians from upright.</summary>
        const float LeanMost = 0.6f;

        static readonly List<Roller> Everyone = new List<Roller>();
        public static IReadOnlyList<Roller> All => Everyone;
        public static void ResetStatics() => Everyone.Clear();

        RollerRules _rules;
        readonly RollerAnimator _animator = new RollerAnimator();
        readonly RollerPose _pose = new RollerPose();
        readonly Transform[] _link = new Transform[RollerLayout.Links];
        readonly Transform[] _plate = new Transform[RollerLayout.Segs];
        readonly Transform[] _leg = new Transform[RollerLayout.Legs];
        /// <summary>Where it started, in its parent's space, so it holds on a world that turns and is moved under the player.</summary>
        Vector3 _home;
        bool _blocked, _stopped, _sees, _hitThisRoll;
        float _nextLook;
        RollerMode _lastMode = RollerMode.Walk;
        Material _material;

        /// <summary>Makes a Roller standing at a place. Null if its model is not in the game.</summary>
        public static Roller Create(Vector3 position, Quaternion rotation, Transform parent, CreatureConfig config, int seed, string name = null)
        {
            if (ModelLibrary.Find(RollerLayout.Model) == null)
            {
                Debug.LogWarning("Orbital Ante: the Roller's model (Resources/Models/" + RollerLayout.Model + ") is missing, so none was made.");
                return null;
            }
            var go = new GameObject(name ?? RollerLayout.Model);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var roller = go.AddComponent<Roller>();
            roller.Build(config != null ? config.roller : new RollerRules(), seed);
            return roller;
        }

        void Build(RollerRules rules, int seed)
        {
            _rules = rules;
            Body = new RollerBody(rules.hp);
            Brain = new RollerBrain(rules, seed);
            _home = transform.parent != null ? transform.parent.InverseTransformPoint(transform.position) : transform.position;
            // Not every creature looks for the player on the same frame.
            _nextLook = Time.time + (seed & 0xff) / 1024f;
            _material = ModelLibrary.MaterialFor(RollerLayout.Model);

            // Its hitboxes move with it every frame: a kinematic body tells the physics so.
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            for (int i = 0; i < RollerLayout.Links; i++)
            {
                bool head = i == RollerLayout.HeadLink, tail = i == RollerLayout.TailLink;
                float w = (float)RollerLayout.Scale(i), length = (float)RollerLayout.Length(i);
                // The link itself is never scaled, so wounds and colliders on it keep their shape; its mesh is.
                var link = new GameObject(head ? "Head" : tail ? "Tail" : "Segment " + (i - 1));
                link.layer = Layers.Creature;
                link.transform.SetParent(transform, false);
                _link[i] = link.transform;
                Transform mesh = Mesh(head ? RollerLayout.HeadPiece : tail ? RollerLayout.TailPiece : RollerLayout.SegPiece, link.transform);
                mesh.localScale = new Vector3(w, w, 1f);
                var box = link.AddComponent<BoxCollider>();
                if (head)
                {
                    box.center = new Vector3(0f, 0.04f, 0f);
                    box.size = new Vector3((float)RollerLayout.HeadHalfWidth * 2f, 0.40f, length);
                    Tag(link, RollerPiece.Head, 0);
                }
                else if (tail)
                {
                    box.center = new Vector3(0f, 0.05f, 0f);
                    box.size = new Vector3((float)RollerLayout.TailHalfWidth * 1.8f, 0.26f, length);
                    Tag(link, RollerPiece.Tail, 0);
                }
                else
                {
                    // The soft body: narrower and lower than the plate over it, so from above and from the side the
                    // plate is what is hit, and on its back the soft body is.
                    float top = (float)RollerLayout.BackHeight * 0.45f * w, bottom = (float)RollerLayout.BellyDepth * w;
                    box.center = new Vector3(0f, (top - bottom) * 0.5f, 0f);
                    box.size = new Vector3((float)RollerLayout.SegHalfWidth * 1.8f * w, top + bottom, length);
                    Tag(link, RollerPiece.Soft, i - 1);

                    Transform plate = Mesh(RollerLayout.PlatePiece, transform);
                    plate.name = "Plate " + (i - 1);
                    plate.localScale = new Vector3(w, w, 1f);
                    // An arch as three boxes (in the plate's own size): the roof and the two skirts.
                    float back = -(float)RollerLayout.PlateOverlap * 0.5f, deep = length + (float)RollerLayout.PlateOverlap;
                    float half = (float)RollerLayout.PlateHalfWidth, high = (float)RollerLayout.BackHeight;
                    AddBox(plate.gameObject, new Vector3(0f, high * 0.72f, back), new Vector3(half * 1.7f, high * 0.6f, deep));
                    float skirt = (float)RollerLayout.PlateSkirt, side = high * 0.45f + skirt;
                    AddBox(plate.gameObject, new Vector3(half * 0.88f, side * 0.5f - skirt, back), new Vector3(half * 0.24f, side, deep));
                    AddBox(plate.gameObject, new Vector3(-half * 0.88f, side * 0.5f - skirt, back), new Vector3(half * 0.24f, side, deep));
                    Tag(plate.gameObject, RollerPiece.Plate, i - 1);
                    _plate[i - 1] = plate;
                }
            }
            for (int leg = 0; leg < RollerLayout.Legs; leg++)
            {
                Transform piece = Mesh(RollerLayout.LegPiece, transform);
                piece.name = "Leg " + leg;
                // A leg is the same either side (its upper side is turned outward by the pose) and the same size on
                // every segment, so nothing is mirrored or scaled.
                var capsule = piece.gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 2;
                capsule.radius = 0.075f;
                capsule.height = (float)RollerLayout.LegLength + 0.075f;
                capsule.center = new Vector3(0f, 0f, (float)RollerLayout.LegLength * 0.5f);
                Tag(piece.gameObject, RollerPiece.Leg, leg);
                _leg[leg] = piece;
            }
            ModelDetail.Attach(gameObject, RollerLayout.Model, CreatureDetail.RangeOf(RollerLayout.Model), true);
            Everyone.Add(this);
            Pose(0.0001f, new RollerOrders(), Vector3.zero);
        }

        Transform Mesh(string piece, Transform parent)
        {
            var go = new GameObject(piece);
            go.layer = Layers.Creature;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ModelLibrary.PartMesh(RollerLayout.Model, piece);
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

        static void AddBox(GameObject on, Vector3 centre, Vector3 size)
        {
            var box = on.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        void Tag(GameObject go, RollerPiece piece, int index)
        {
            var part = go.AddComponent<RollerPart>();
            part.Owner = this;
            part.Piece = piece;
            part.Index = index;
        }

        void OnDestroy() => Everyone.Remove(this);
        void OnEnable() => CampFight.Join(this);
        void OnDisable() => CampFight.Leave(this);

        static Vector3 V(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        static Quaternion Q(QuatD q) => new Quaternion((float)q.X, (float)q.Y, (float)q.Z, (float)q.W);
        static Vec3d D(Vector3 v) => new Vec3d(v.x, v.y, v.z);

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (!Alive || GameSession.Paused) return;
            // A long frame is taken as a short one, so a ball never steps past thin cover or past the player.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            Vector3 home = transform.parent != null ? transform.parent.TransformPoint(_home) : _home;
            var senses = new RollerSenses { Blocked = _blocked, Stopped = _stopped, Home = D(transform.InverseTransformPoint(home)) };
            Transform eye = CombatWorld.PlayerPresent ? CombatWorld.PlayerEye : null;
            Vector3 up = transform.up;
            bool hostile = eye != null && !CombatWorld.EnemiesHoldFire;
            if (hostile)
            {
                if (Time.time >= _nextLook)
                {
                    // Four looks a second: near enough, and nothing solid between it and the player.
                    _nextLook = Time.time + 0.25f;
                    Vector3 from = Middle();
                    _sees = Vector3.Distance(from, eye.position) < _rules.sightRange * CombatWorld.PlayerSeenFrom
                            && !Physics.Linecast(from, eye.position, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                }
            }
            else
            {
                _sees = false;
            }
            // Whom it is after (Ralph loop pass 10): whoever hurt it last, else out on a world a soldier of the camps
            // nearer than the player, else the player, as before. Never changed in the middle of a curl, a roll or a butt.
            MannequinCombat person = hostile
                ? _camp.Think(this, Middle(), _rules.sightRange, _windup.Stage != WindupStage.None || Brain.Mode == RollerMode.Butt, _sees, Vector3.Distance(Middle(), eye.position), Footing is LandFooting, Time.time)
                : null;
            // Back from the soldiers: their bullets told its brain where they were, never where the player is.
            if (_camp.LeftPeople) Brain.Calm(Time.time - _camp.PlayerHurtAt);
            if (person != null)
            {
                senses.Player = D(transform.InverseTransformPoint(CampFight.FeetOf(person)));
                senses.SeesPlayer = _camp.SeesPerson;
            }
            else if (hostile)
            {
                senses.Player = D(transform.InverseTransformPoint(eye.position - up * 1.6f));
                senses.SeesPlayer = _sees;
            }

            RollerOrders orders = Brain.Think(Body, senses, dt);
            if (orders.Mode != _lastMode)
            {
                if (orders.Mode == RollerMode.Wind)
                {
                    _hitThisRoll = false;
                    _threatens = true;
                    _rolledOver.Clear();
                }
                else if (orders.Mode == RollerMode.Open && Brain.Crashed)
                {
                    Audio.AudioDirector.Play("impact.armor", Middle(), 1f, 0.45f);
                    _animator.Flinch(new Vec3d(0, 1.5, -2.5));
                }
                _lastMode = orders.Mode;
            }
            // Its warning is heard and seen (UI/WindupCues) until the roll is over: its own wind-up as it starts to curl,
            // and its mark the very frame it snaps shut and takes aim.
            WindupChange change = _windup.Step(Windups.Roller(orders));
            // One at a soldier becomes one at the player the moment they stand in the line it will roll along.
            bool reaches = hostile && !_camp.AfterPlayer && _windup.Stage != WindupStage.None
                           && Brain.LineReaches(D(transform.InverseTransformPoint(eye.position - up * 1.6f)));
            _aim.Step(_windup.Stage, _camp.AfterPlayer, reaches);
            WindupTell.Tell(this, change, Windups.RollerWarning, Windups.RollerAim, Middle(), _aim);
            Vector3 before = transform.position;
            Move(orders, dt);
            // On a world: back on the ground under it, lying along it (a ball or flat), upright round the world.
            CreatureGround.Keep(Footing, transform, (float)RollerLayout.TotalLength * 0.5f, (float)RollerLayout.PlateHalfWidth, LeanMost, dt);
            // Posed by the way it really went, not the way it was told to: a ball that was stopped does not spin on the spot.
            Vector3 moved = transform.position - before;
            Pose(dt, orders, transform.InverseTransformDirection(moved) / dt);
            if (Footing is LandFooting) Watch(eye, moved, _blocked || _stopped, dt);
            if (orders.Mode == RollerMode.Roll)
            {
                // A fast ball's hitboxes must be where it is drawn when the player's shot is traced this frame.
                Physics.SyncTransforms();
                // The ball goes over any soldier in its way too, whomever it was aimed at (Ralph loop pass 10).
                if (hostile) RollOverPeople(up);
                Vec3d feet = eye != null ? D(transform.InverseTransformPoint(eye.position - up * 1.6f)) : Vec3d.Zero;
                if (!_hitThisRoll && eye != null && !CombatWorld.EnemiesHoldFire && Brain.RollHits(feet)) Hurt(eye, _rules.rollDamage, true);
                // Once it has hit them, or they are out of its line, the arc on the visor dims: the dodge worked.
                _threatens = !_hitThisRoll && eye != null && Brain.RollReaches(feet);
            }
            if (orders.Landed && hostile)
            {
                // A butt reaches a little past its head, straight ahead: any soldier there as well as the player.
                ButtPeople(up);
                Vector3 feet = transform.InverseTransformPoint(eye.position - up * 1.6f);
                if (feet.z > 0f && feet.z < _rules.buttRange + 0.4f && Mathf.Abs(feet.x) < 0.9f && feet.y < 1.2f && feet.y > -1.5f) Hurt(eye, _rules.buttDamage, false);
            }
        }

        Vector3 Middle() => transform.TransformPoint(V(_pose.Centre));

        /// <summary>Every soldier of the camps under the ball this frame, once a roll each (<see cref="RollerBrain.RollHits"/>, as for the player).</summary>
        void RollOverPeople(Vector3 up)
        {
            IReadOnlyList<MannequinCombat> all = MannequinCombat.All;
            for (int k = all.Count - 1; k >= 0; k--)
            {
                if (k >= all.Count) continue;
                MannequinCombat c = all[k];
                if (!CampFight.Fighter(c) || _rolledOver.Contains(c)) continue;
                if (!Brain.RollHits(D(transform.InverseTransformPoint(CampFight.FeetOf(c))))) continue;
                // Once a roll whatever it answers: a wall between the ball and them is judged once, not every frame it is over them.
                _rolledOver.Add(c);
                CampFight.RollOver(this, _camp, c, Middle(), up, transform.forward, CampFight.Rules.roll);
            }
        }

        /// <summary>Every soldier of the camps where the butt lands, by the same reach as the player's (a little past its head, straight ahead).</summary>
        void ButtPeople(Vector3 up)
        {
            // Every soldier's hitboxes where they are drawn this frame: once a butt.
            Physics.SyncTransforms();
            IReadOnlyList<MannequinCombat> all = MannequinCombat.All;
            for (int k = all.Count - 1; k >= 0; k--)
            {
                if (k >= all.Count) continue;
                MannequinCombat c = all[k];
                if (!CampFight.Fighter(c)) continue;
                Vector3 feet = transform.InverseTransformPoint(CampFight.FeetOf(c));
                if (!(feet.z > 0f && feet.z < _rules.buttRange + 0.4f && Mathf.Abs(feet.x) < 0.9f && feet.y < 1.2f && feet.y > -1.5f)) continue;
                // It lands at its head's height: on the legs of someone standing.
                CampFight.StrikePerson(this, _camp, c, CampFight.FeetOf(c) + up * 0.5f, Middle(), transform.forward, CampFight.Rules.butt);
            }
        }

        void Hurt(Transform eye, float damage, bool roll)
        {
            Vector3 from = Middle(), chest = eye.position - transform.up * 0.35f;
            // Never through a wall.
            if (Physics.Linecast(from, chest, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (roll) _hitThisRoll = true;
            Audio.AudioDirector.Play("gore.splat", chest, 0.5f, roll ? 0.55f : 0.8f);
            PlayerHealth player = CombatWorld.Player;
            if (player != null) player.TakeDamage(damage, (chest - from).normalized, roll ? StrikeWords.Roll : StrikeWords.Butt);
        }

        /// <summary>Whether it is kept from the player (on a world): how far off they are along the ground and above it, whether its step was refused, and whether it gained on them.</summary>
        void Watch(Transform eye, Vector3 moved, bool refused, float dt)
        {
            if (eye == null)
            {
                _reach.Reset();
                return;
            }
            Vector3 up = transform.up, to = eye.position - up * 1.6f - transform.position;
            float rise = Vector3.Dot(to, up);
            Vector3 flat = to - up * rise;
            float across = flat.magnitude;
            float gained = across > 1e-3f ? Vector3.Dot(moved, flat / across) : 0f;
            // After a soldier, its steps say nothing about the player: its judgement is kept, and a player high above it
            // (a tower over a fight below) is out of its reach. A ball reaches as far as it charges from.
            if (!_camp.AfterPlayer) _reach.Busy(across, rise, 2.0, Steepest);
            else _reach.Step(AwareOfPlayer, refused, across, rise, gained, _rules.chargeTo, 2.0, dt);
        }

        void Move(in RollerOrders orders, float dt)
        {
            Vector3 up = transform.up;
            if (orders.TurnRate != 0.0) transform.rotation = Quaternion.AngleAxis((float)orders.TurnRate * Mathf.Rad2Deg * dt, up) * transform.rotation;
            Vector3 step = transform.TransformDirection(V(orders.Velocity)) * dt;
            _blocked = false;
            _stopped = false;
            if (step.sqrMagnitude <= 0f) return;
            Vector3 to = transform.position + step;
            // A ball is stopped by anything its own size; on foot, by anything in front of its head. Both checks are
            // kept clear of the ground it is on.
            bool ball = orders.Mode == RollerMode.Roll;
            float radius = ball ? (float)RollerLayout.BallRadius * 0.8f : 0.3f;
            float height = ball ? (float)RollerLayout.BallRadius : 0.5f;
            float ahead = ball ? 0.25f : (float)RollerLayout.TotalLength * 0.5f * Mathf.Sign((float)orders.Velocity.Z);
            if (Physics.CheckSphere(CreatureGround.Above(Footing, to + transform.forward * ahead, up, height), radius, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                _blocked = true;
                return;
            }
            // Stay on the ground where it is going (a step too high or too steep is a wall to it; a ball rolls up less than
            // it walks). Ground a ball cannot roll over (too steep, the water's edge) ends its roll as any roll ends; only
            // something solid is a crash.
            StepResult went = CreatureGround.Step(Footing, transform.position, ref to, up, ball ? RollSteepest : Steepest);
            if (went != StepResult.Taken)
            {
                if (ball && went == StepResult.Ground) _stopped = true;
                else _blocked = true;
                return;
            }
            transform.position = to;
        }

        void Pose(float dt, in RollerOrders orders, Vector3 velocity)
        {
            var input = new RollerAnimInput { Velocity = new Vec3d(velocity.x, 0, velocity.z), TurnRate = orders.TurnRate, Mode = orders.Mode, T = orders.T };
            _animator.Update(Body, input, dt, _pose);
            for (int i = 0; i < RollerLayout.Links; i++)
            {
                if (_link[i] == null) continue;
                Vector3 p = V(_pose.LinkPosition[i]);
                Quaternion q = Q(_pose.LinkRotation[i]);
                _link[i].SetLocalPositionAndRotation(p, q);
                if (i >= 1 && i <= RollerLayout.Segs && _plate[i - 1] != null) _plate[i - 1].SetLocalPositionAndRotation(p, q);
            }
            for (int leg = 0; leg < RollerLayout.Legs; leg++)
                if (_leg[leg] != null) _leg[leg].SetLocalPositionAndRotation(V(_pose.LegPosition[leg]), Q(_pose.LegRotation[leg]));
        }

        // ------------------------------------------------------------------ being hit

        public HitOutcome TakeHit(RollerPart part, in HitInfo hit)
        {
            var outcome = new HitOutcome { Hit = true };
            if (!Alive) return outcome;
            outcome.Enemy = true;
            outcome.Target = this;
            RollerHit result;
            bool couldRoll = Body.CanRoll;
            switch (part.Piece)
            {
                case RollerPiece.Leg:
                    result = Body.HitLeg(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Roller leg";
                    break;
                case RollerPiece.Plate:
                    result = Body.HitPlate(part.Index, hit.Damage, hit.Sever);
                    outcome.Label = "Roller plate";
                    break;
                case RollerPiece.Tail:
                    result = Body.HitTail(hit.Damage, hit.Sever);
                    outcome.Label = "Roller tail";
                    break;
                case RollerPiece.Head:
                    result = Body.HitBody(false, hit.Damage, hit.Lethal);
                    outcome.Label = "Roller head";
                    break;
                default:
                    result = Body.HitBody(true, hit.Damage, hit.Lethal);
                    outcome.Label = "Roller soft body";
                    break;
            }
            for (int i = 0; i < result.Losses.Count; i++) Detach(result.Losses[i], hit.Direction);
            outcome.Severed = result.Losses.Count > 0;
            // A one-hit-kill gun kills wherever it lands, after the struck piece has taken its hit.
            if (hit.Lethal && !result.Killed) result = Body.HitBody(true, 0, lethal: true);
            // Where it landed, for the hit marker: plates, tail and head knock until they break; the soft body rings gold;
            // the plate that leaves it too few to close into a ball takes its charge away (WhereToShoot).
            outcome.Zone = WhereToShoot.Roller(part.Piece, outcome.Severed, couldRoll && Body.Alive && !Body.CanRoll);
            bool armour = outcome.Zone == HitZone.Armour;
            // A soldier's bullet turns it on that soldier; the player's, on the player (CampSide). Only the player's hit
            // tells its brain where they are.
            if (hit.By == null) Brain.Alert();
            _camp.HurtBy(hit.By, Time.time);
            Vector3 push = transform.InverseTransformDirection(hit.Direction);
            _animator.Flinch(new Vec3d(push.x, 0.4, push.z) * (outcome.Severed ? 1.5 : 0.35));
            GoreFx gore = GoreFx.Instance;
            // Armour says it is armour: no blood, a dull knock, until it breaks. Everything else bleeds.
            if (armour && !result.Killed) Audio.AudioDirector.Play("impact.armor", hit.Point, 0.7f, 0.6f);
            else if (gore != null) gore.Burst(hit.Point, -hit.Direction, outcome.Severed ? 16 : 4, outcome.Severed ? 6f : 3f);
            if (result.Killed)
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

        void Detach(in RollerLoss loss, Vector3 direction)
        {
            Vector3 up = transform.up;
            if (loss.Kind == RollerLossKind.Leg)
            {
                Transform leg = _leg[loss.Index];
                if (leg == null) return;
                _leg[loss.Index] = null;
                int seg = RollerLayout.SegOf(loss.Index);
                Vector3 hip = V(RollerLayout.HipOf(loss.Index));
                Vector3 outward = _link[seg + 1].TransformDirection(new Vector3((float)RollerLayout.Sign(loss.Index), -0.5f, 0f).normalized);
                // The wound on the body, looking out along where the leg was, and on the leg, looking back.
                Wound(_link[seg + 1], hip, Quaternion.LookRotation(new Vector3((float)RollerLayout.Sign(loss.Index), -0.6f, 0f), Vector3.up), (float)RollerLayout.LegRadius * 1.3f);
                WalkerChunk chunk = Throw(leg, "Roller leg", 2f, direction * 3f + outward * Random.Range(3f, 5f) + up * Random.Range(2f, 4f));
                Wound(leg, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), (float)RollerLayout.LegRadius * 1.3f);
                Pop(chunk.transform.position, outward, 10);
            }
            else if (loss.Kind == RollerLossKind.Plate)
            {
                Transform plate = _plate[loss.Index];
                if (plate == null) return;
                _plate[loss.Index] = null;
                Vector3 off = plate.up;
                Throw(plate, "Roller plate", 6f, direction * 2f + off * Random.Range(4f, 7f) + up * 2f);
                Audio.AudioDirector.Play("impact.armor", plate.position, 1f, 0.8f);
                Pop(plate.position, off, 8);
            }
            else
            {
                Transform tail = _link[RollerLayout.TailLink];
                if (tail == null) return;
                _link[RollerLayout.TailLink] = null;
                Transform last = _link[RollerLayout.TailLink - 1];
                Vector3 back = -last.forward;
                Wound(last, new Vector3(0f, 0f, -(float)RollerLayout.SegLength * 0.5f), Quaternion.Euler(0f, 180f, 0f), 0.16f);
                Throw(tail, "Roller tail", 5f, direction * 2f + back * Random.Range(3f, 5f) + up * Random.Range(3f, 5f));
                Pop(tail.position, back, 14);
            }
        }

        void Pop(Vector3 at, Vector3 way, int drops)
        {
            GoreFx gore = GoreFx.Instance;
            if (gore != null) gore.Burst(at, way, drops, 5f);
            Audio.AudioDirector.Play("gore.pop.small", at, 0.9f, Random.Range(0.75f, 0.95f));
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
            piece.SetParent(chunk, true);
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Gib;
            var part = piece.GetComponent<RollerPart>();
            if (part != null)
            {
                // Destroy waits for the end of the frame; a second pellet this frame must not find the animal through it.
                part.Owner = null;
                Destroy(part);
            }
            GibManager gibs = GibManager.Instance;
            foreach (Collider collider in piece.GetComponents<Collider>())
            {
                if (!solid) collider.enabled = false;
                else if (gibs != null) collider.sharedMaterial = gibs.BouncyMaterial;
            }
        }

        void Wound(Transform on, Vector3 at, Quaternion facing, float size)
        {
            Mesh mesh = ModelLibrary.PartMesh(RollerLayout.Model, RollerLayout.Stump);
            if (mesh == null) return;
            var go = new GameObject("Wound");
            go.layer = on.gameObject.layer;
            go.transform.SetParent(on, false);
            go.transform.SetLocalPositionAndRotation(at, facing);
            go.transform.localScale = Vector3.one * (size / (float)RollerLayout.StumpRadius);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Quiet(go.AddComponent<MeshRenderer>());
        }

        /// <summary>
        /// It dies: it comes apart at every joint. Each segment goes its own way with its legs still on; the head,
        /// the tail and every other plate are thrown clear, and what was inside comes out.
        /// </summary>
        void Burst(in HitInfo hit)
        {
            Vector3 up = transform.up, middle = Middle();
            for (int i = 0; i < RollerLayout.Links; i++)
            {
                Transform link = _link[i];
                if (link == null) continue;
                Vector3 away = (link.position - middle);
                away = away.sqrMagnitude > 0.0001f ? away.normalized : up;
                if (i >= 1 && i <= RollerLayout.Segs)
                {
                    int seg = i - 1;
                    Transform plate = _plate[seg];
                    // Every other plate flies off by itself; the rest stay on their segments.
                    if (plate != null && seg % 2 == 0) Throw(plate, "Roller plate", 6f, plate.up * Random.Range(5f, 8f) + away * 2f + hit.Direction * 1.5f);
                    WalkerChunk chunk = Throw(link, "Roller segment", 7f, away * Random.Range(3f, 6f) + up * Random.Range(3f, 6f) + hit.Direction * 2f);
                    // What rides on a loose segment is only drawn: the segment's own box is all the physics has to carry.
                    if (plate != null && seg % 2 == 1) Loosen(plate, chunk.transform, false);
                    for (int side = 0; side < 2; side++)
                    {
                        Transform leg = _leg[RollerLayout.Leg(seg, side)];
                        if (leg != null) Loosen(leg, chunk.transform, false);
                    }
                }
                else
                {
                    Throw(link, i == RollerLayout.HeadLink ? "Roller head" : "Roller tail", 6f, away * Random.Range(4f, 7f) + up * Random.Range(4f, 7f) + hit.Direction * 2f);
                }
            }
            for (int k = 0; k < RollerLayout.Meat.Length; k++)
            {
                Mesh mesh = ModelLibrary.PartMesh(RollerLayout.Model, RollerLayout.Meat[k]);
                if (mesh == null) continue;
                WalkerChunk chunk = WalkerChunk.Make("Roller meat", middle + Random.insideUnitSphere * 0.2f, Random.rotation, LooseParent, 4f, _rules.pieceLife, _rules.maxLoosePieces);
                chunk.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                Quiet(chunk.gameObject.AddComponent<MeshRenderer>());
                var ball = chunk.gameObject.AddComponent<SphereCollider>();
                ball.radius = 0.11f;
                chunk.Body.linearVelocity = (Random.onUnitSphere + up).normalized * Random.Range(4f, 8f);
                chunk.Body.angularVelocity = Random.onUnitSphere * 8f;
            }
            GoreFx gore = GoreFx.Instance;
            if (gore != null)
            {
                gore.Burst(middle, up, 60, 9f);
                gore.Burst(middle, hit.Direction, 30, 7f);
            }
            Audio.AudioDirector.Play("gore.pop.torso", middle, 1f, 0.75f);
            ModelDetail.LetGo(gameObject);
            Died?.Invoke(this);
            Everyone.Remove(this);
            Destroy(gameObject);
        }
    }
}
