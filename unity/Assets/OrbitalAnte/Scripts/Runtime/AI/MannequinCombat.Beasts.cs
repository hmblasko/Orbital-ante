using System.Collections.Generic;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Dismemberment;
using UnityEngine;

namespace OrbitalAnte.AI
{
    /// <summary>
    /// A creature in the fight (Ralph loop pass 10, gap 12: the camps and the creatures notice each other; the rules are
    /// <c>Creatures/CampFightRules.cs</c>). An armed soldier turns its gun on a creature that is after it or its squad,
    /// or whose strike landed on one of them lately, while it can see it within its own range
    /// (<see cref="SquadFoes.TurnsOn"/>), and goes back to the player once it is not. Out on a world only within the
    /// solid ground round the player, the soldier and the creature both (<see cref="CampFightRules.InPlay"/>).
    ///
    /// Against a creature it stands and shoots, stepping back once when one comes within a claw's reach; it takes no
    /// cover, sends nobody round the side and waits for no squad turn (those are the fight with the player). A heavy
    /// single shot still shows its aim line, to the creature: its round stops at whatever it meets first, the player too,
    /// so standing between a squad and a creature is standing in the line of fire. While it fights one it does not look
    /// for the player, so a creature can draw a squad off; its squad still remembers where the player was. But the player
    /// is always answered: a soldier the player hurts leaves the creature for <see cref="CampFightRules.answerSeconds"/>,
    /// unless the creature is after that very soldier and close (<see cref="SquadFoes.AnswersPlayer"/>).
    /// </summary>
    public sealed partial class MannequinCombat
    {
        static readonly List<MannequinCombat> Everyone = new List<MannequinCombat>(64);
        static int _lastCampId;

        /// <summary>Every armed or unarmed character's fighting side that is switched on (living or not). Never changed by callers.</summary>
        public static IReadOnlyList<MannequinCombat> All => Everyone;

        /// <summary>A number for this one in the creatures' rules (<see cref="Quarry"/>), never 0.</summary>
        public int CampId { get; private set; }
        /// <summary>
        /// When it last fired (Time.time; long ago for never). A creature that hunts by ear hears a soldier's shot as long and
        /// from as far as the player's own (Ralph loop pass 13, <see cref="CampEar"/>), so a gunfight in its cave draws it.
        /// </summary>
        public float LastShotAt { get; private set; } = -1000f;
        public Mannequin Owner => _owner;

        public static void ResetStatics()
        {
            Everyone.Clear();
            _lastCampId = 0;
        }

        void OnEnable()
        {
            if (CampId == 0) CampId = ++_lastCampId;
            Everyone.Add(this);
        }

        void OnDisable() => Everyone.Remove(this);

        /// <summary>Seconds it keeps fighting a creature it has just lost sight of (behind a rock a moment) before going back to the player.</summary>
        const float BeastMemory = 1.5f;
        /// <summary>Within this (metres along the ground, at its own size) it steps back from a creature, and for this long; then it stands and shoots at least <see cref="BackOffRest"/>.</summary>
        const float BackOffInside = 4.5f, BackOffSeconds = 1.1f, BackOffRest = 2.5f;

        ICampFoe _beast;
        bool _seesBeast;
        float _beastSeenAt = -1000f, _backOffUntil = -1000f, _nextBackOff = -1000f, _playerHurtMeAt = -1000f;
        Vector3 _beastSeenWhere;

        /// <summary>A hit on its body: the player's (<see cref="HitInfo.By"/> null) is remembered, so it answers them.</summary>
        void OnStruck(Mannequin who, BodyPartId part, HitInfo hit, bool detached)
        {
            if (hit.By == null) _playerHurtMeAt = Time.time;
        }

        /// <summary>The creature it has turned its gun on, or null: then the player is its foe, as before.</summary>
        public ICampFoe Beast => _beast;

        /// <summary>
        /// The creature it fights is still there: alive and not destroyed. Asked every frame, because a creature killed or
        /// put away between two thinks is destroyed at once, and a reference held as an interface is never null to Unity's
        /// test (reading its place then would throw).
        /// </summary>
        bool BeastThere => _beast is Object o && o != null && _beast.Alive;

        /// <summary>Where it aims: at the creature it fights (where it last saw it, once it is gone), or at the player.</summary>
        Vector3 AimPoint => _beast != null ? (_seesBeast && BeastThere ? _beast.AimPoint : _beastSeenWhere) : PlayerAimPoint;

        /// <summary>
        /// Knocked off its feet by a creature's blow: as a melee knock, but nothing in it gives the player away (a melee
        /// knock tells it where the player is). A blow with no shove on one already down only keeps it down (a scream's beats).
        /// </summary>
        public void KnockedByCreature(Vector3 shove, float seconds, float friction)
        {
            if (_owner == null || !_owner.Alive) return;
            if (KnockedDown && shove.sqrMagnitude < 0.01f)
            {
                _downUntil = Mathf.Max(_downUntil, Time.time + Mathf.Max(0.1f, seconds));
                _thinkTimer = Mathf.Max(_thinkTimer, _downUntil - Time.time + 0.02f);
                return;
            }
            KnockDown(shove, seconds, friction, false);
        }

        /// <summary>
        /// How fast its own feet carry it along the ground (world space, metres a second): nothing while it stands, is
        /// knocked down or is held (Ralph loop pass 15: a creature that feels footsteps feels these, and leads its strike by
        /// them). The pace it is walking at, not how the world moved under it.
        /// </summary>
        public Vector3 Stepping => _loco != null && !KnockedDown && _owner != null && _owner.Alive ? transform.forward * _loco.CurrentSpeed : Vector3.zero;

        /// <summary>It is walking or running (<see cref="Stepping"/> over <see cref="WalkingLeast"/>): a creature that feels footsteps feels it, as the player's walk.</summary>
        public bool Walking => _loco != null && !KnockedDown && _owner != null && _owner.Alive && _loco.CurrentSpeed > WalkingLeast;

        /// <summary>
        /// How it moves, to a creature that feels footsteps (Ralph loop pass 15): off its feet for good (crawling, wriggling or
        /// a head on its own, moving or not; the squad model: such a soldier is left alone, <see cref="CampEar.LeavesAlone"/>),
        /// else walking, or still while it stands, is knocked down or is held.
        /// </summary>
        public Gait Gait => _owner != null && _owner.State != MovementState.Intact && _owner.State != MovementState.OneLeg ? Gait.Down
            : Walking ? Gait.Walking : Gait.Still;

        /// <summary>Metres a second under which a soldier is standing, not walking (as the Blind stalker's measure of the arena's player).</summary>
        const float WalkingLeast = 0.4f;

        /// <summary>
        /// Seconds a <see cref="HeldByCreature"/> keeps it down once said: it is said every frame, and lapses soon after the
        /// last. Never shorter than Unity's longest frame and a little more (Ralph loop pass 15's Unity review: nothing orders
        /// its think after the creature's, so a frame longer than the lapse let it think itself free for a frame, and the next
        /// hold knocked it down again with a stumble). The creature lets go at once with <see cref="LetGoByCreature"/>.
        /// </summary>
        static float HeldFor => Mathf.Max(0.15f, Time.maximumDeltaTime + 0.05f);

        /// <summary>
        /// Held in a creature's jaws (Ralph loop pass 15: the Ambusher's hold): kept off its feet (no walking, no shooting)
        /// and dragged along the ground at <paramref name="drag"/> while it is said, every frame; it lapses about the first
        /// frame it is not, and it gets up (or crawls, with a leg gone). Nothing in it gives the player away. Its squad, seeing
        /// the creature after one of them, turns on it (<see cref="SquadFoes.TurnsOn"/>), and their fire is what frees it.
        /// </summary>
        public void HeldByCreature(Vector3 drag)
        {
            if (_owner == null || !_owner.Alive) return;
            if (!KnockedDown) KnockDown(Vector3.zero, HeldFor, CampFight.Rules.shoveFriction, false);
            _downUntil = Mathf.Max(_downUntil, Time.time + HeldFor);
            if (_loco != null) _loco.Drag(drag);
        }

        /// <summary>
        /// The creature let go (its hold ended, whatever ended it): no longer dragged from this frame. It is up again as the
        /// hold's lapse runs out, a moment later, as any knock down ends.
        /// </summary>
        public void LetGoByCreature()
        {
            if (_loco != null) _loco.StopDrag();
        }

        /// <summary>
        /// Picks a creature to fight, if one calls for it, and fights it. True while it does; false hands the think back to
        /// the fight with the player.
        /// </summary>
        bool ThinkBeast(MovementState state, float now)
        {
            ICampFoe foe = PickBeast(now, out bool sees);
            if (foe == null)
            {
                if (_beast != null) LetBeastGo();
                return false;
            }
            if (foe != _beast)
            {
                _beast = foe;
                // Never an instant shot: a beat to turn and aim, as at the player.
                _reactAt = now + ReactionTime;
                _seesPlayer = false;
                _telling = false;
                ShowTell(false);
                if (_hasCover || _flanking) DropCover();
                SetHeardBeat(false, null);
                _backOffUntil = -1000f;
            }
            _seesBeast = sees;
            if (sees)
            {
                _beastSeenAt = now;
                _beastSeenWhere = foe.AimPoint;
            }
            _loco.Tactical = _cfg.tacticalHunch;
            _loco.LookAt = null;
            bool onFeet = state == MovementState.Intact || state == MovementState.OneLeg;
            Vector3 up = transform.up;
            Vector3 flat = Vector3.ProjectOnPlane(_beastSeenWhere - transform.position, up);
            float size = Size;
            // A creature within a claw's reach: one quick step back (it is slower than a creature, so it never only runs).
            if (onFeet && now >= _nextBackOff && flat.magnitude < BackOffInside * size && flat.sqrMagnitude > 0.01f)
            {
                _backOffUntil = now + BackOffSeconds;
                _nextBackOff = now + BackOffSeconds + BackOffRest;
                _loco.Destination = transform.position - flat.normalized * (4f * size);
            }
            if (onFeet && now < _backOffUntil)
            {
                _loco.FacePoint = null;
                _loco.Hurry = true;
                return true;
            }
            _loco.Destination = null;
            _loco.Hurry = false;
            _loco.FacePoint = _beastSeenWhere;
            return true;
        }

        /// <summary>
        /// The nearest creature that calls for this one's gun: after it or its squad, or its strike landed on one of them
        /// lately, in sight within its range. One it has just lost sight of is kept a moment.
        /// </summary>
        ICampFoe PickBeast(float now, out bool sees)
        {
            sees = false;
            IReadOnlyList<ICampFoe> foes = CampFight.All;
            if (foes.Count == 0) return null;
            CampFightRules rules = CampFight.Rules;
            Vector3 head = HeadPosition;
            float range = _cfg.engageRange, best = float.MaxValue;
            // Out on a world it fights a creature only from inside the solid ground round the player.
            bool inPlay = CampFight.InPlayAt(head);
            // The player hurt it lately: it answers them, unless a creature after it is upon it.
            double sincePlayer = now - _playerHurtMeAt;
            bool answering = sincePlayer <= rules.answerSeconds;
            Vector3 up = transform.up;
            ICampFoe pick = null;
            for (int i = 0; i < foes.Count; i++)
            {
                ICampFoe foe = foes[i];
                if (foe == null || !foe.Alive) continue;
                CampSide side = foe.Camp;
                if (!side.InPlay || (side.OnWorld && !inPlay)) continue;
                MannequinCombat after = side.Person;
                bool afterUs = after == this || (after != null && Squad != null && after.Squad == Squad);
                MannequinCombat struck = side.LastStruck;
                double since = struck != null && (struck == this || (Squad != null && struck.Squad == Squad)) ? now - side.LastStruckAt : -1.0;
                // Nothing to do with this squad: never a ray for it.
                if (!afterUs && !(since >= 0.0 && since <= rules.struckSeconds)) continue;
                Vector3 at = foe.AimPoint;
                if (answering && SquadFoes.AnswersPlayer(sincePlayer, after == this, Vector3.ProjectOnPlane(at - transform.position, up).magnitude, rules)) continue;
                float distance = Vector3.Distance(head, at);
                if (distance > range || distance >= best) continue;
                bool seen = ClearSight(head, at);
                // Out of sight a moment, the one it was fighting is still its foe; it holds its fire.
                bool held = !seen && foe == _beast && now - _beastSeenAt <= BeastMemory;
                if (!SquadFoes.TurnsOn(afterUs, since, seen || held, distance, range, rules)) continue;
                pick = foe;
                best = distance;
                sees = seen;
            }
            return pick;
        }

        /// <summary>The creature is dealt with (dead, gone, or no longer after them), or the player hurt it: back to the player.</summary>
        void LetBeastGo()
        {
            if (Playtest.PlaytestHooks.Log != null) Playtest.PlaytestHooks.SoldierLeftCreature(this);
            _beast = null;
            _seesBeast = false;
            // A fresh beat before a shot at the player, as on any sighting.
            _seesPlayer = false;
            _backOffUntil = -1000f;
            if (_loco == null) return;
            _loco.FacePoint = null;
            _loco.Destination = null;
            _loco.Hurry = false;
        }
    }
}
