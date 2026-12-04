using System;
using System.Collections.Generic;
using OrbitalAnte.AI;
using OrbitalAnte.Core;
using OrbitalAnte.Dismemberment;
using OrbitalAnte.Gore;
using OrbitalAnte.Planets;
using Unity.Profiling;
using UnityEngine;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// A creature the camps' soldiers can fight (Ralph loop pass 10): the Strider, the Sprinter, the Roller and the
    /// Screamer, the four that live on the worlds' ground beside the camps; the two of the cave networks: the Blind
    /// stalker (pass 11), which goes after one that hurts it and, since pass 13, one it hears firing in its cave, and the
    /// Cave hunter (pass 12), which sees them as the land's creatures do; and since pass 15 the Ambusher in its sand, which
    /// feels their steps and their shots as it feels the player's.
    /// </summary>
    public interface ICampFoe
    {
        bool Alive { get; }
        /// <summary>Where a soldier aims at it: the middle of its body, on the ground or in the air.</summary>
        Vector3 AimPoint { get; }
        /// <summary>Its side of the fight: whom it is after and whom its strike last landed on.</summary>
        CampSide Camp { get; }
    }

    /// <summary>
    /// The Unity side of the camps' fight with the creatures (Ralph loop pass 10, gap 12; the rules are
    /// <see cref="CampFightRules"/>, <see cref="PersonBlows"/>, <see cref="Quarry"/> and <see cref="SquadFoes"/>):
    ///
    /// - A creature's strike lands on whoever stands in it, soldiers as well as the player, by the same reach and never
    ///   through a wall. A soldier is taken apart by the people's own rules (a piece at no hit points comes off with
    ///   everything beyond it, and only the head going kills) and knocked down; the player is never given away by it.
    /// - Soldiers' bullets stop at a creature (its hitboxes are on <see cref="Layers.Creature"/>, which enemy fire sees)
    ///   and hurt it (<c>Weapons.Ballistics.FireFromEnemy</c>); the hit says who fired it (<see cref="HitInfo.By"/>).
    /// - Each foe's <see cref="CampSide"/> says whom it is after; soldiers ask <see cref="SquadFoes.TurnsOn"/>
    ///   (<c>AI/MannequinCombat.Beasts.cs</c>).
    /// - A creature finished by someone else's hand is told to <see cref="KilledByOthers"/>; whoever pays for it decides
    ///   whether it is still the player's (<c>Tasks.TaskRules.KillIsYours</c>).
    /// </summary>
    public static class CampFight
    {
        static readonly List<ICampFoe> Foes = new List<ICampFoe>();
        static CampFightRules _rules;
        static float _solidRange = -1f;

        // Scratch for one blow at a time: strikes come from the creatures' Update, on the main thread.
        static readonly double[] Distance = new double[BodyLayout.Count];
        static readonly double[] Lowest = new double[BodyLayout.Count];
        static readonly bool[] OnBody = new bool[BodyLayout.Count];
        static readonly float[] Damage = new float[BodyLayout.Count];
        static readonly int[] Order = new int[BodyLayout.Count];

        /// <summary>Every creature awake that the soldiers can fight. Never changed by callers.</summary>
        public static IReadOnlyList<ICampFoe> All => Foes;

        public static CampFightRules Rules
        {
            get
            {
                if (_rules == null) _rules = CreatureConfig.Load().camps ?? new CampFightRules();
                return _rules;
            }
        }

        /// <summary>How far round the player the ground of a world is solid (<see cref="PlanetData"/>): the fight keeps inside it, less 10 m.</summary>
        public static float SolidRange
        {
            get
            {
                if (_solidRange < 0f)
                {
                    PlanetData data = PlanetData.Load();
                    _solidRange = data != null ? data.settings.solidGroundRange : 90f;
                }
                return _solidRange;
            }
        }

        /// <summary>
        /// Somewhere a soldier out on a world may fight a creature from: within the solid ground round the player
        /// (<see cref="CampFightRules.InPlay"/>). False with no player about.
        /// </summary>
        public static bool InPlayAt(Vector3 at)
        {
            Transform eye = CombatWorld.PlayerPresent ? CombatWorld.PlayerEye : null;
            return eye != null && CampFightRules.InPlay(true, Vector3.Distance(at, eye.position), SolidRange);
        }

        /// <summary>
        /// A creature died to someone else's hand (a soldier's bullet): whoever pays for creatures hears it, and pays the
        /// player if their own hit on it was recent enough (<c>Tasks.TaskDirector</c>).
        /// </summary>
        public static event Action<ICreature> KilledByOthers;

        public static void Join(ICampFoe foe)
        {
            if (foe != null && !Foes.Contains(foe)) Foes.Add(foe);
        }

        public static void Leave(ICampFoe foe) => Foes.Remove(foe);

        public static void ResetStatics()
        {
            Foes.Clear();
            _rules = null;
            _solidRange = -1f;
            KilledByOthers = null;
        }

        /// <summary>Called by a creature on its killing hit: tells <see cref="KilledByOthers"/> when the hand was not the player's.</summary>
        public static void Died(ICreature who, in HitInfo hit)
        {
            if (who == null || hit.By == null) return;
            KilledByOthers?.Invoke(who);
            if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.CreatureKilledByPerson(who as Component);
        }

        // ------------------------------------------------------------------ the soldiers

        /// <summary>A soldier still in the fight: alive, with a body to fight with (a head on its own is not).</summary>
        public static bool Fighter(MannequinCombat c)
        {
            if (c == null || !c.isActiveAndEnabled) return false;
            Mannequin m = c.Owner;
            return m != null && m.Alive && m.State != MovementState.HeadOnly;
        }

        public static Vector3 FeetOf(MannequinCombat c) => c.Owner.transform.position;

        /// <summary>The middle of a soldier's body (its torso, or its head when the torso is gone).</summary>
        public static Vector3 ChestOf(MannequinCombat c)
        {
            Mannequin m = c.Owner;
            if (m.Model != null && m.Model.OnBody(BodyPartId.Torso)) return Middle(m.Part(BodyPartId.Torso), m);
            return HeadOf(c);
        }

        public static Vector3 HeadOf(MannequinCombat c)
        {
            Mannequin m = c.Owner;
            BodyPart head = m.Part(BodyPartId.Head);
            return head != null ? Middle(head, m) : m.transform.position + m.Up * 1.6f;
        }

        static Vector3 Middle(BodyPart part, Mannequin m)
        {
            if (part == null) return m.transform.position + m.Up * 1.1f;
            return part.Hitbox != null ? part.Hitbox.bounds.center : part.transform.position;
        }

        /// <summary>Nothing solid between two points (the ground, rocks, buildings; never a body).</summary>
        public static bool ClearLine(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------ strikes landing on soldiers

        /// <summary>
        /// A claw, a bite or a butt landing at <paramref name="at"/>: every soldier with a piece within
        /// <paramref name="reach"/> of it, in plain sight of <paramref name="from"/> (the creature's body), takes the blow,
        /// whoever it was aimed at. Answers how many it struck.
        /// </summary>
        public static int StrikeAt(Component by, CampSide side, Vector3 at, Vector3 from, in PersonBlow blow, float reach)
            => StrikeAt(by, side, at, from, blow, reach, null);

        /// <summary>
        /// As above, passing over <paramref name="except"/>: one the caller has struck already with this very blow (Ralph loop
        /// pass 15: the soldier the Ambusher's jaws closed on, whom its brain judged and who is held).
        /// </summary>
        public static int StrikeAt(Component by, CampSide side, Vector3 at, Vector3 from, in PersonBlow blow, float reach, MannequinCombat except)
        {
            if (CombatWorld.EnemiesHoldFire) return 0;
            // Every soldier's hitboxes where they are drawn this frame (a running soldier moves a step between physics
            // steps): once a blow, which lands a few times a minute.
            Physics.SyncTransforms();
            int struck = 0;
            IReadOnlyList<MannequinCombat> all = MannequinCombat.All;
            for (int k = all.Count - 1; k >= 0; k--)
            {
                // Backward: a soldier killed here leaves the list as its body is put away.
                if (k >= all.Count) continue;
                MannequinCombat c = all[k];
                if (!Fighter(c) || ReferenceEquals(c, except)) continue;
                Mannequin m = c.Owner;
                // Nothing of a person is further than this from their middle (a hand held out, at their size).
                Vector3 middle = ChestOf(c);
                float near = reach + 1.3f * Mathf.Max(0.5f, m.transform.lossyScale.y);
                if ((middle - at).sqrMagnitude > near * near) continue;
                for (int i = 0; i < BodyLayout.Count; i++)
                {
                    var id = (BodyPartId)i;
                    BodyPart part = m.Part(id);
                    Collider box = part != null ? part.Hitbox : null;
                    OnBody[i] = box != null && box.enabled && m.Model.OnBody(id);
                    Distance[i] = OnBody[i] ? Vector3.Distance(box.ClosestPoint(at), at) : double.NaN;
                }
                int landed = PersonBlows.Spread(blow, Distance, OnBody, Damage, out bool sever);
                if (landed < 0 || Distance[landed] > reach) continue;
                // Never through a wall.
                if (!ClearLine(from, middle)) continue;
                Deliver(by, side, c, landed, sever, blow, middle - from, at, true);
                struck++;
            }
            return struck;
        }

        /// <summary>
        /// The Roller's ball going over a soldier the caller found in its way: every piece lower than the blow's reach above
        /// their feet takes it (their legs). Never through a wall. True if it struck them.
        /// </summary>
        public static bool RollOver(Component by, CampSide side, MannequinCombat c, Vector3 from, Vector3 up, Vector3 along, in PersonBlow blow)
        {
            if (CombatWorld.EnemiesHoldFire || !Fighter(c)) return false;
            Mannequin m = c.Owner;
            Vector3 feet = FeetOf(c), middle = ChestOf(c);
            if (!ClearLine(from, middle)) return false;
            // A point far below the feet: the nearest point of each piece to it is that piece's lowest.
            Vector3 below = feet - up * 10f;
            for (int i = 0; i < BodyLayout.Count; i++)
            {
                var id = (BodyPartId)i;
                BodyPart part = m.Part(id);
                Collider box = part != null ? part.Hitbox : null;
                OnBody[i] = box != null && box.enabled && m.Model.OnBody(id);
                Lowest[i] = OnBody[i] ? Vector3.Dot(box.ClosestPoint(below) - feet, up) : double.NaN;
            }
            if (PersonBlows.Rolled(blow, Lowest, OnBody, Damage) == 0) return false;
            Deliver(by, side, c, -1, false, blow, along, feet + up * 0.3f, true);
            return true;
        }

        /// <summary>A butt or a bite the caller has judged to reach one soldier: the piece nearest <paramref name="at"/> takes it.</summary>
        public static bool StrikePerson(Component by, CampSide side, MannequinCombat c, Vector3 at, Vector3 from, Vector3 along, in PersonBlow blow)
            => StrikePerson(by, side, c, at, from, along, blow, out _);

        /// <summary>
        /// As above, saying which piece it landed on (<see cref="BodyPartId"/> as a number; -1 when it did not land): the piece
        /// the Ambusher's jaws close on is the one it holds (Ralph loop pass 15).
        /// </summary>
        public static bool StrikePerson(Component by, CampSide side, MannequinCombat c, Vector3 at, Vector3 from, Vector3 along, in PersonBlow blow, out int landedOn)
        {
            landedOn = -1;
            if (CombatWorld.EnemiesHoldFire || !Fighter(c)) return false;
            Mannequin m = c.Owner;
            Vector3 middle = ChestOf(c);
            if (!ClearLine(from, middle)) return false;
            for (int i = 0; i < BodyLayout.Count; i++)
            {
                var id = (BodyPartId)i;
                BodyPart part = m.Part(id);
                Collider box = part != null ? part.Hitbox : null;
                OnBody[i] = box != null && box.enabled && m.Model.OnBody(id);
                Distance[i] = OnBody[i] ? Vector3.Distance(box.ClosestPoint(at), at) : double.NaN;
            }
            int landed = PersonBlows.Spread(blow, Distance, OnBody, Damage, out bool sever);
            if (landed < 0) return false;
            landedOn = landed;
            Deliver(by, side, c, landed, sever, blow, along, at, true);
            return true;
        }

        /// <summary>
        /// One beat of a hold (Ralph loop pass 15: the Ambusher's on a soldier): the piece it holds takes the blow and nothing
        /// else does, with no knock (the hold keeps them down). False when that piece is no longer on the body (it came off,
        /// and with it the hold) or the soldier is out of the fight.
        /// </summary>
        public static bool Chew(Component by, CampSide side, MannequinCombat c, int piece, Vector3 from, in PersonBlow blow)
        {
            if (CombatWorld.EnemiesHoldFire || !Fighter(c) || piece < 0 || piece >= BodyLayout.Count) return false;
            Mannequin m = c.Owner;
            var id = (BodyPartId)piece;
            BodyPart part = m.Part(id);
            if (part == null || !m.Model.OnBody(id)) return false;
            Array.Clear(Damage, 0, Damage.Length);
            Damage[piece] = Math.Max(0f, blow.damage);
            Vector3 at = Middle(part, m);
            Deliver(by, side, c, piece, false, blow, at - from, at, false);
            // A little blood each beat, so a held soldier reads as being chewed.
            GoreFx gore = GoreFx.Instance;
            if (gore != null) gore.Burst(at, (from - at).sqrMagnitude > 1e-6f ? (from - at).normalized : m.Up, 4, 2.5f);
            return true;
        }

        /// <summary>
        /// One beat of a scream on a soldier the caller found in its cone, in range and in plain sight
        /// (<see cref="ScreamerBrain.DamageRate"/> at their chest): their head takes it. The first beat of a scream that
        /// reaches them (<paramref name="knock"/>) floors them; after that they may shoot back or get out of its way.
        /// </summary>
        public static void ScreamBeat(Component by, CampSide side, MannequinCombat c, double rate, float pulseSeconds, Vector3 from, bool knock)
        {
            if (CombatWorld.EnemiesHoldFire || !Fighter(c)) return;
            PersonBlow blow = Rules.scream;
            float hurt = PersonBlows.ScreamBeat(blow, rate, pulseSeconds);
            if (hurt <= 0f) return;
            Array.Clear(Damage, 0, Damage.Length);
            Damage[(int)BodyPartId.Head] = hurt;
            Vector3 head = HeadOf(c);
            Deliver(by, side, c, (int)BodyPartId.Head, false, blow, head - from, head, knock);
        }

        /// <summary>
        /// Hands a blow's damage (in <see cref="Damage"/>) to the pieces in <see cref="PersonBlows.Order"/>, skipping any
        /// already off the body, through the soldier's own <see cref="Mannequin.ApplyHit"/>: pieces come off, gibs fly,
        /// the gun drops with its hand, and only the head going kills. Then it is knocked down (when <paramref name="knock"/>),
        /// and the creature remembers it.
        /// </summary>
        static void Deliver(Component by, CampSide side, MannequinCombat c, int landed, bool sever, in PersonBlow blow, Vector3 along, Vector3 at, bool knock)
        {
            Mannequin m = c.Owner;
            Vector3 direction = along.sqrMagnitude > 1e-6f ? along.normalized : m.transform.forward;
            int n = PersonBlows.Order(Damage, landed, Order), off = 0;
            bool killed = false, struck = false;
            for (int k = 0; k < n && m.Alive; k++)
            {
                int i = Order[k];
                var id = (BodyPartId)i;
                if (!m.Model.OnBody(id)) continue;
                BodyPart part = m.Part(id);
                if (part == null) continue;
                var hit = new HitInfo
                {
                    Damage = Damage[i],
                    Point = Middle(part, m),
                    Direction = direction,
                    Normal = -direction,
                    Sever = sever && i == landed,
                    By = by,
                };
                HitOutcome outcome = m.ApplyHit(part, hit);
                struck = true;
                if (outcome.Severed) off++;
                killed |= outcome.Killed;
            }
            if (!struck) return;
            // Blood where it lands; a scream's beat only bleeds when it bursts something.
            GoreFx gore = GoreFx.Instance;
            if (gore != null && (blow.shove > 0f || off > 0 || killed)) gore.Burst(at, -direction, off > 0 || killed ? 16 : 6, off > 0 ? 5f : 3f);
            if (m.Alive && knock) c.KnockedByCreature(direction * blow.shove, blow.downSeconds, Rules.shoveFriction);
            side?.Struck(c, Time.time);
            if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.StruckPerson(by, off, killed);
        }
    }

    /// <summary>
    /// One creature's side of the camps' fight (Ralph loop pass 10; the cave's Blind stalker since pass 11): the Unity side
    /// of its <see cref="Quarry"/>. Four times a second it looks for the soldiers about it; it remembers who hurt it last
    /// and whom its strike last landed on, and says whom to go after: a soldier, or (null) the player, as before.
    /// </summary>
    public sealed class CampSide
    {
        /// <summary>Seconds between looks about it.</summary>
        public const float LookEvery = 0.25f;
        /// <summary>The nearest this many in its notice are looked at, nearest first, until one is in plain sight.</summary>
        public const int MostLooked = 3;

        /// <summary>Spreads the creatures' looks over the frames of a quarter second, so several woken together never look on the same frame.</summary>
        static int _made;

        /// <summary>A look by ear (Ralph loop pass 13's Deck review): the soldiers it hears and the sums of its cave's shape.</summary>
        static readonly ProfilerMarker EarMarker = new ProfilerMarker("OA.Cave.Ear");
        /// <summary>A look by feel (Ralph loop pass 15's Deck review): the soldiers the Ambusher feels and the sums of its sand.</summary>
        static readonly ProfilerMarker FeelMarker = new ProfilerMarker("OA.Sand.Feel");

        readonly Quarry _quarry = new Quarry();
        readonly float _firstLookAfter = (_made++ % 8) * (LookEvery / 8f);
        MannequinCombat _person, _hurter, _nearest;
        // When it last went after the player with them in its senses (for a lure, CampEar.Lured).
        float _nearestDistance, _nextLook = -1f, _sight, _personHeardAt = -1000f, _playerSensedAt = -1000f;
        Vector3 _eye;
        bool _seesPerson, _hurterValid, _currentValid;
        readonly MannequinCombat[] _near = new MannequinCombat[MostLooked];
        readonly float[] _nearDistance = new float[MostLooked];

        /// <summary>The soldier it is after now, or null: then it is after the player, as before.</summary>
        public MannequinCombat Person => _quarry.Kind == QuarryKind.Person ? _person : null;
        public bool AfterPlayer => _quarry.Kind == QuarryKind.Player;
        /// <summary>It turned to the one it is after because they hurt it (not for being nearest).</summary>
        public bool ByHurt => _quarry.ByHurt;
        /// <summary>It sees the soldier it is after (four looks a second); by ear (<see cref="Ear"/>), it hears them.</summary>
        public bool SeesPerson => _seesPerson;
        /// <summary>
        /// True the frame it turned from a soldier back to the player: its brain keeps only the alert the player's own hit
        /// gave it (<c>WalkerBrain.Calm</c> and the others), since a soldier's bullet never tells it where the player is.
        /// </summary>
        public bool LeftPeople { get; private set; }
        /// <summary>When the player last hurt it (Time.time; negative infinity for never).</summary>
        public double PlayerHurtAt => _quarry.PlayerHurtAt;
        /// <summary>
        /// The soldier its strike last landed on, and when (Time.time). Only the last: a squad it struck before another
        /// squad is no longer "struck lately" once it strikes the other.
        /// </summary>
        public MannequinCombat LastStruck { get; private set; }
        public float LastStruckAt { get; private set; } = -1000f;
        /// <summary>It is out on a world (not the practice range).</summary>
        public bool OnWorld { get; private set; }
        /// <summary>
        /// Whether it can see from one point to another, for the soldiers it looks for and the one it is after: nothing solid
        /// between (<see cref="CampFight.ClearLine"/>) when null. A cave creature that sees (Ralph loop pass 12: the Cave
        /// hunter) adds its network's own rock, which stands whether or not the walls near it have been built yet, and so
        /// never sees out of its cave.
        /// </summary>
        public Func<Vector3, Vector3, bool> Sight;
        /// <summary>
        /// For a creature that hunts by ear (Ralph loop pass 13: the Blind stalker in its cave), what it hears of the camps'
        /// soldiers: it picks out the nearest one it hears firing, and goes after one only while it hears them
        /// (<see cref="CampEar"/>), never by a look. Null for one that sees: then <see cref="Sight"/> and the sight range rule.
        /// </summary>
        public CampEar Ear;
        /// <summary>With <see cref="Ear"/>: whether someone whose boots are here is in the air it hears in (its cave's). Null: anywhere.</summary>
        public Func<Vector3, bool> HeardIn;
        /// <summary>
        /// Soldiers are measured to their feet, not their chest (Ralph loop pass 15: the Ambusher feels steps on the ground from
        /// the mouth of its burrow, and its brain measures the player to their feet). False: to the middle of their body.
        /// </summary>
        public bool ByFeet;
        /// <summary>
        /// It may fight the camps where it is: in the practice range always, on a world only within the solid ground round
        /// the player (<see cref="CampFightRules.InPlay"/>). Past it, it is after the player as before and no soldier turns on it.
        /// </summary>
        public bool InPlay { get; private set; } = true;
        /// <summary>
        /// Until this time (Time.time) it has given the camps up (Ralph loop pass 15: the Ambusher's rest, <see cref="CampRest"/>):
        /// as past the solid ground, it notices no soldier, goes after none, spends no looks on them, and a soldier's hurt does
        /// not turn it. The player counts as ever.
        /// </summary>
        public float RestUntil { get; set; } = float.NegativeInfinity;

        /// <summary>
        /// Whether it will look about it for soldiers on this frame's think (judged by the last frame's reach): a creature
        /// with costly looks of its own puts them off a frame then, so the two never pile up on one frame (Ralph loop pass 12's
        /// Deck review, the Cave hunter's sight through the rock).
        /// </summary>
        public bool LooksNow(float now) => InPlay && now >= RestUntil && now >= _nextLook;

        /// <summary>A hit on it that hurt it: <paramref name="by"/> null is the player's; a soldier's says which soldier.</summary>
        public void HurtBy(Component by, float now)
        {
            if (by == null) _quarry.HurtByPlayer(now);
            else if (by is MannequinCombat c)
            {
                // A new shooter is judged at once, not at the next look: never taken for one in range a moment because the
                // one before it was. By ear every shot is judged at once (pass 13's Unity review): a soldier it could not hear
                // at the last look is heard the moment their shot hurts it.
                if (c != _hurter || Ear != null) _hurterValid = InPlay && now >= RestUntil && (Ear != null ? Hears(c, _eye, now) : Within(c, _eye, _sight));
                _hurter = c;
                _quarry.HurtByPerson(now);
            }
        }

        public void Struck(MannequinCombat c, float now)
        {
            LastStruck = c;
            LastStruckAt = now;
        }

        /// <summary>
        /// Works out whom it is after this frame and answers the soldier, or null for the player. Called every frame it is
        /// awake and the fight is on.
        /// </summary>
        /// <param name="eye">Where it looks from.</param>
        /// <param name="striking">A strike of its own is under way (it never changes whom it is after then).</param>
        /// <param name="seesPlayer">Its own look at the player (for one that hunts by ear, <see cref="Ear"/>, whether it hears them now), and how far off they are.</param>
        /// <param name="notices">It may go for a soldier nobody set it on: out on a world, never in the practice range.</param>
        public MannequinCombat Think(Component who, Vector3 eye, float sightRange, bool striking, bool seesPlayer, float playerDistance, bool notices, float now)
            => Think(who, eye, sightRange, striking, seesPlayer, playerDistance, notices, notices, now);

        /// <summary>
        /// As above, with whether it is out on a world apart from whether it may go for a soldier nobody set it on:
        /// <paramref name="onWorld"/> keeps the fight to the solid ground round the player, <paramref name="notices"/> says
        /// whether it may pick a soldier out itself. The Blind stalker cannot see: in the practice range it only answers
        /// whoever hurt it, and <paramref name="sightRange"/> is how far it can tell where a soldier is (its hearing); in its
        /// cave it picks out soldiers it hears firing, and goes after one only while it hears them (<see cref="Ear"/>, Ralph
        /// loop pass 13), and <paramref name="seesPlayer"/> is whether it hears the player. <paramref name="feelsPlayer"/>: the
        /// player is touching it (only a creature that feels says so), which beats every hold and grudge (pass 13's design
        /// review).
        /// </summary>
        public MannequinCombat Think(Component who, Vector3 eye, float sightRange, bool striking, bool seesPlayer, float playerDistance, bool onWorld, bool notices, float now,
                                     bool feelsPlayer = false)
        {
            _eye = eye;
            if (AfterPlayer && seesPlayer) _playerSensedAt = now;
            _sight = sightRange;
            OnWorld = onWorld;
            InPlay = CampFightRules.InPlay(onWorld, playerDistance, CampFight.SolidRange);
            // A soldier who has fallen, or been put away with their camp, is let go at once, not at the next look.
            if (!ReferenceEquals(_person, null) && !CampFight.Fighter(_person))
            {
                _currentValid = false;
                _seesPerson = false;
            }
            if (!ReferenceEquals(_hurter, null) && !CampFight.Fighter(_hurter)) _hurterValid = false;
            if (!ReferenceEquals(_nearest, null) && !CampFight.Fighter(_nearest)) _nearest = null;
            if (!InPlay || now < RestUntil)
            {
                // Out past the solid ground, or resting from the camps: nobody of the camps is in its reach, and it spends no
                // looks on them.
                _hurterValid = false;
                _currentValid = false;
                _seesPerson = false;
                _nearest = null;
            }
            else if (now >= _nextLook)
            {
                _nextLook = now + (_nextLook < 0f ? _firstLookAfter : LookEvery);
                Look(eye, sightRange, notices, now);
            }
            else if (Ear != null && !ReferenceEquals(_nearest, null) && !ReferenceEquals(_nearest, _person) && !StillNoticed(_nearest, eye, now))
            {
                // Between looks by ear, a new soldier is picked only while their shot is still heard (pass 13's Unity review):
                // a turn held back by a hold or a strike never lands on a shot it no longer hears. The one it is after stays
                // the nearest it knows of, as the look would have found. By feel, while their steps or shot are still felt.
                _nearest = _currentValid ? _person : null;
                _nearestDistance = _nearest != null ? Vector3.Distance(eye, Mark(_nearest)) : float.MaxValue;
                if (_nearestDistance > (float)Ear.Reach) _nearest = null;
            }
            var view = new QuarryView
            {
                Now = now,
                Striking = striking,
                HurterId = _hurter != null ? _hurter.CampId : 0,
                HurterValid = _hurterValid,
                NearestId = _nearest != null ? _nearest.CampId : 0,
                NearestDistance = _nearestDistance,
                SeesPlayer = seesPlayer,
                PlayerDistance = playerDistance,
                CurrentValid = _currentValid,
                Notices = notices && InPlay,
                // By ear it notices as far as it hears a soldier fire; the look has passed over anyone it does not hear.
                NoticeRange = Ear != null ? Ear.Reach : 0.0,
                PlayerFelt = feelsPlayer,
            };
            bool wasPerson = _quarry.Kind == QuarryKind.Person;
            bool changed = _quarry.Step(view, CampFight.Rules);
            LeftPeople = changed && wasPerson && AfterPlayer;
            if (_quarry.Kind == QuarryKind.Player) _person = null;
            else if (changed)
            {
                int id = _quarry.PersonId;
                if (_hurter != null && _hurter.CampId == id) _person = _hurter;
                else if (_nearest != null && _nearest.CampId == id) _person = _nearest;
                _currentValid = true;
                // Found by a clear look or by ear, or the one who just shot it: it knows where they are.
                _seesPerson = true;
                _personHeardAt = now;
            }
            if (changed)
            {
                // Lured off the player by a gunfight it heard (pass 13's design review): the rule is named once, over the
                // crosshair, if the player is near enough to have seen it go, and the playtest log counts it. A creature that
                // feels steps (pass 15) is lured the same way, by a squad walking into its sand or firing at its edge, and the
                // same line names it (pass 15's design review: its rule is the stalker's, the nearest sound, steps or shots).
                bool lured = Ear != null && CampEar.Lured(true, !AfterPlayer, _quarry.ByHurt, now - _playerSensedAt);
                if (lured) CombatWorld.RaiseCreatureLured(playerDistance);
                if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.CampTurn(who, !AfterPlayer, _quarry.ByHurt, Ear != null && !Ear.Feet, lured, Ear != null && Ear.Feet);
            }
            return Person;
        }

        void Look(Vector3 eye, float sightRange, bool notices, float now)
        {
            _nearest = null;
            _nearestDistance = float.MaxValue;
            if (Ear != null)
            {
                using ((Ear.Feet ? FeelMarker : EarMarker).Auto()) Listen(eye, notices, now);
                return;
            }
            _hurterValid = Within(_hurter, eye, sightRange);
            _currentValid = _person != null && Within(_person, eye, sightRange);
            _seesPerson = _currentValid && Clear(eye, CampFight.HeadOf(_person));
            if (!notices) return;
            float notice = CampFight.Rules.noticeRange;
            int count = 0;
            IReadOnlyList<MannequinCombat> all = MannequinCombat.All;
            for (int k = 0; k < all.Count; k++)
            {
                MannequinCombat c = all[k];
                if (!CampFight.Fighter(c)) continue;
                float d = Vector3.Distance(eye, CampFight.ChestOf(c));
                if (d > notice) continue;
                // Kept in order, nearest first, at most MostLooked.
                int at = count < MostLooked ? count : MostLooked;
                while (at > 0 && _nearDistance[at - 1] > d)
                {
                    if (at < MostLooked)
                    {
                        _near[at] = _near[at - 1];
                        _nearDistance[at] = _nearDistance[at - 1];
                    }
                    at--;
                }
                if (at >= MostLooked) continue;
                _near[at] = c;
                _nearDistance[at] = d;
                if (count < MostLooked) count++;
            }
            for (int i = 0; i < count; i++)
            {
                if (_nearest == null && Clear(eye, CampFight.HeadOf(_near[i])))
                {
                    _nearest = _near[i];
                    _nearestDistance = _nearDistance[i];
                }
                _near[i] = null;
            }
        }

        /// <summary>
        /// A look by ear (Ralph loop pass 13, <see cref="CampEar"/>). It can go after the one who hurt it while it hears
        /// them; the one it is after while it hears them, and for the ear's <see cref="CampEar.Memory"/> after it last did
        /// (to where it last heard them). It notices the nearest soldier it hears who fired within the ear's
        /// <see cref="CampEar.LoudFor"/>, and the one it is after counts while it still goes after them. No line of sight: it
        /// hears in the round, through the rock between rooms, as it hears the player; only in the air it hears in.
        /// </summary>
        void Listen(Vector3 eye, bool notices, float now)
        {
            _hurterValid = Hears(_hurter, eye, now);
            // The one it is after is often the one who hurt it: one sum, not two (the Deck review).
            bool heard = ReferenceEquals(_person, _hurter) ? _hurterValid : Hears(_person, eye, now);
            if (heard) _personHeardAt = now;
            _currentValid = CampFight.Fighter(_person) && Ear.StillAfter(heard, now - _personHeardAt);
            // What its brain is told of them: where they are while it hears them, nothing while it only remembers them.
            _seesPerson = heard;
            if (!notices) return;
            float reach = (float)Ear.Reach;
            IReadOnlyList<MannequinCombat> all = MannequinCombat.All;
            for (int k = 0; k < all.Count; k++)
            {
                MannequinCombat c = all[k];
                if (!CampFight.Fighter(c)) continue;
                bool current = c == _person;
                float since = now - c.LastShotAt;
                Gait gait = Ear.Feet ? c.Gait : Gait.Still;
                // A quiet soldier is passed over with no sum, unless it is the one it still goes after (by feel, one moving
                // is not quiet; pass 15).
                if (current ? !_currentValid : !Ear.Noticeable(since, gait)) continue;
                float d = Vector3.Distance(eye, Mark(c));
                if (d > reach || d >= _nearestDistance) continue;
                // Anyone else must be heard: in earshot of their shot, and in the air it hears in (the costly question, a sum
                // of the cave's shape, asked last and of the nearest so far only).
                if (!current && !(ReferenceEquals(c, _hurter) ? _hurterValid : Hears(c, d, since, gait))) continue;
                _nearest = c;
                _nearestDistance = d;
            }
        }

        /// <summary>By ear: it hears this soldier now (alive and fighting, in earshot at how loud they are now, in the air it hears in). By feel, it feels them.</summary>
        bool Hears(MannequinCombat c, Vector3 eye, float now)
            => CampFight.Fighter(c) && Hears(c, Vector3.Distance(eye, Mark(c)), now - c.LastShotAt, Ear.Feet ? c.Gait : Gait.Still);

        bool Hears(MannequinCombat c, float distance, float sinceShot, Gait gait)
            => Ear.InEarshot(distance, sinceShot, gait) && (HeardIn == null || HeardIn(CampFight.FeetOf(c)));

        /// <summary>
        /// Between looks, whether a soldier picked out is still noticed: by ear, while their shot is heard (no sum of where
        /// they are); by feel (Ralph loop pass 15), while their steps or shot are felt where they are now.
        /// </summary>
        bool StillNoticed(MannequinCombat c, Vector3 eye, float now)
        {
            float since = now - c.LastShotAt;
            if (!Ear.Feet) return Ear.FiredLately(since);
            return CampFight.Fighter(c) && Ear.InEarshot(Vector3.Distance(eye, Mark(c)), since, c.Gait);
        }

        /// <summary>Where a soldier is measured to: their feet for one that feels steps (<see cref="ByFeet"/>), else the middle of their body.</summary>
        Vector3 Mark(MannequinCombat c) => ByFeet ? CampFight.FeetOf(c) : CampFight.ChestOf(c);

        static bool Within(MannequinCombat c, Vector3 eye, float range) => CampFight.Fighter(c) && (CampFight.ChestOf(c) - eye).sqrMagnitude <= range * range;

        bool Clear(Vector3 eye, Vector3 at) => Sight != null ? Sight(eye, at) : CampFight.ClearLine(eye, at);
    }
}
