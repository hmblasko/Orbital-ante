using System;
using OrbitalAnte.Dismemberment;

namespace OrbitalAnte.Creatures
{
    /// <summary>
    /// When the creatures and the camps meet (Ralph loop pass 10, gap 12): the dials, on the CreatureConfig asset
    /// (<c>camps</c>). Plain C#. Most creature fights on a world bring a camp's squad to the sound (pass 8's design
    /// review), so the two sides now notice each other, by rules a player can learn:
    ///
    /// - A creature's strike lands on whoever stands in it: soldiers as well as the player, by the same reach, never
    ///   through a wall. What it does to a person is <see cref="PersonBlows"/>.
    /// - A soldier's bullet stops at a creature and hurts it (<see cref="soldierShotShare"/> of the gun's torso damage).
    /// - A creature goes after whoever hurt it last, for <see cref="grudgeSeconds"/> after each hurt; when nobody has
    ///   lately, after the nearest it can see: the player, or out on a world a soldier within <see cref="noticeRange"/>
    ///   (<see cref="Quarry"/>). A soldier it went for because they shot it is kept while it can go after them, whoever
    ///   else of their squad shoots it; it turns at most once every <see cref="holdSeconds"/>, and never in the middle of
    ///   a strike.
    /// - Soldiers turn their guns on a creature that is after them or their squad, or that struck one of them within
    ///   <see cref="struckSeconds"/> (<see cref="SquadFoes.TurnsOn"/>), and go back to the player once it is not; one the
    ///   player has just hurt answers the player first (<see cref="SquadFoes.AnswersPlayer"/>).
    /// - A warning at a soldier is one at the player too as soon as its strike could reach them (<see cref="WarningAim"/>).
    /// - Out on a world all of it happens only near the player, where the ground is solid (<see cref="InPlay"/>).
    /// - A creature that hunts by ear (Ralph loop pass 13: the Blind stalker in its cave) notices a soldier by their shots,
    ///   not by sight, and goes after one only while it hears them (<see cref="CampEar"/>).
    /// - One that feels footsteps (Ralph loop pass 15: the Ambusher in its sand) notices a soldier by their steps and their
    ///   shots, as it feels the player's (<see cref="CampEar.Feet"/>), and takes one in its jaws as it takes the player
    ///   (<see cref="jaws"/>, <see cref="chew"/>).
    /// </summary>
    [Serializable]
    public sealed class CampFightRules
    {
        /// <summary>Seconds a creature stays after whoever hurt it, counted from each hurt (a soldier's shot or the player's).</summary>
        public float grudgeSeconds = 8f;
        /// <summary>
        /// Out on a world, a creature that nobody has hurt lately goes for a soldier it can see this near, when the soldier
        /// is nearer than the player (metres). The practice range keeps the old rule: only a hurt turns it.
        /// </summary>
        public float noticeRange = 14f;
        /// <summary>
        /// The least seconds between two turns of a creature while the one it is after can still be gone after: one it chose
        /// by nearness is kept this long before someone nearer takes its place, and the player and a squad trading shots on
        /// it turn it no more often, so it always has time to close and strike. Longer than the slowest half turn (a Strider
        /// turns half way round in 2.4 s and strikes only within 0.45 rad of its mark): at 2 s, the player and a squad
        /// shooting from either side would turn it back and forth for ever, striking neither (pass 10's design review).
        /// </summary>
        public float holdSeconds = 4f;
        /// <summary>
        /// A soldier is chosen for being nearest only when they are at least this much nearer than the player (metres); one
        /// it is after already is kept while they are no further than the player. So two at much the same distance never
        /// turn it to and fro.
        /// </summary>
        public float nearerBy = 3f;
        /// <summary>Seconds a squad keeps fighting a creature after its strike landed on one of them.</summary>
        public float struckSeconds = 8f;
        /// <summary>
        /// Share of a gun's torso damage that a soldier's bullet does to a creature. Low, because a squad fires far more
        /// than the player and never at the weak place: a Strider should last long enough under a squad's fire to land a
        /// few claws (a first guess for the Deck). At 0.3 four Troopers took a Strider's belly or lid in 4 to 8 s, zero to
        /// two claws; at 0.2, 6 to 12 s and two or three (pass 10's design review, worked out from the dials).
        /// </summary>
        public float soldierShotShare = 0.2f;
        /// <summary>
        /// Seconds a soldier the player has just hurt turns from any creature to answer the player (Part B: once spotted the
        /// player is hunted; a soldier shot while it fights an animal must not stand there and take it).
        /// </summary>
        public float answerSeconds = 4f;
        /// <summary>...unless a creature after that very soldier is this near (metres along the ground): then it is the nearer danger.</summary>
        public float answerUnlessWithin = 8f;
        /// <summary>
        /// A creature fighting the camps this near the player (metres; about a Strider's sight) is a fight for the whole
        /// game: tips, banners and the restless camps wait, and the music holds its tension (<c>LandCreatures.FightNear</c>).
        /// </summary>
        public float nearFight = 46f;
        /// <summary>How fast a knocked-down soldier's slide slows (metres a second each second), as for a melee knock.</summary>
        public float shoveFriction = 6f;

        /// <summary>
        /// The Strider's claw: cuts off the arm or leg piece it lands on; 120 to a torso or head; 20% (24) to every other
        /// piece within 0.8 m. Under a hand's 30 and a forearm's 45, so a claw to the chest leaves the arms that hold the gun
        /// in a rifle's pose (0.2 to 0.5 m from the chest) on: an arm comes off only where the claw lands (at 40% every claw
        /// to the chest took both forearms, pass 10's design review).
        /// </summary>
        public PersonBlow claw = new PersonBlow { damage = 120f, splash = 0.2f, radius = 0.8f, sever = true, shove = 4f, downSeconds = 1.2f };
        /// <summary>The Sprinter's lunge: cuts off the arm or leg piece it lands on (it bites low, so mostly a leg); 80 to a torso or head; 35% to the pieces within 0.6 m.</summary>
        public PersonBlow bite = new PersonBlow { damage = 80f, splash = 0.35f, radius = 0.6f, sever = true, shove = 2.5f, downSeconds = 0.8f };
        /// <summary>The Roller's roll: every piece lower than <see cref="PersonBlow.radius"/> above the feet (the legs) takes the damage: it takes their legs.</summary>
        public PersonBlow roll = new PersonBlow { damage = 70f, splash = 0f, radius = 0.62f, sever = false, shove = 7f, downSeconds = 1.5f };
        /// <summary>The Roller's butt: a shove and a knock to the piece nearest its head.</summary>
        public PersonBlow butt = new PersonBlow { damage = 30f, splash = 0.3f, radius = 0.7f, sever = false, shove = 5f, downSeconds = 1.0f };
        /// <summary>
        /// The Screamer's scream: each beat, the head takes <see cref="PersonBlow.damage"/> times what the beat does to the
        /// player's armour there; the first beat of each scream that reaches a soldier floors them for
        /// <see cref="PersonBlow.downSeconds"/>, and then they may shoot back or get out of its way, as the player can (a knock
        /// on every beat pinned a squad down for the whole scream, pass 10's design review). Close in, a whole scream
        /// bursts a head.
        /// </summary>
        public PersonBlow scream = new PersonBlow { damage = 3f, splash = 0f, radius = 0f, sever = false, shove = 0f, downSeconds = 0.8f };
        /// <summary>
        /// The Ambusher's jaws closing (Ralph loop pass 15): 20 to the piece they close on, which low along the ground is a
        /// shin (50) or a foot (30); 30% (6) to every other piece within 0.45 m (the other leg). No cut: it seizes. The one it
        /// struck at is then held (<see cref="chew"/>); anyone else in its jaws is only bitten and knocked off their feet.
        /// </summary>
        public PersonBlow jaws = new PersonBlow { damage = 20f, splash = 0.3f, radius = 0.45f, sever = false, shove = 1f, downSeconds = 0.8f };
        /// <summary>
        /// Each beat of the Ambusher's hold on a soldier (every <c>AmbusherRules.holdBeat</c>, 0.5 s): the piece it holds takes
        /// this much and nothing else does. A shin it closed on comes off on the third beat (20 + 3 x 10 = 50), 1.5 s into the
        /// hold, and with it the hold: a soldier taken by the leg loses it below the knee, as Part B's shot-off leg drops them,
        /// unless their squad's fire makes it let go first (<c>AmbusherRules.letGoDamage</c>, 40: six of a rifle's rounds at
        /// a fifth of their damage).
        /// </summary>
        public PersonBlow chew = new PersonBlow { damage = 10f, splash = 0f, radius = 0f, sever = false, shove = 0f, downSeconds = 0f };
        /// <summary>
        /// Seconds the Ambusher gives the camps up for (Ralph loop pass 15's squad model, <see cref="CampRest"/>): after its hold
        /// on a soldier ends, however it ends, and after <see cref="campGoes"/> goes at soldiers that took nobody. Meanwhile it
        /// feels no soldier and lies in wait for the player alone. In the squad model (never a playtest) a lone soldier was then
        /// taken on its first ambush about half the time and a squad of three lost a man in about a third of its fights, with
        /// no fight over 45 s; without it, the first figure was four in five, the second nearly nine in ten, and a lone
        /// soldier's fight often went past a minute.
        /// </summary>
        public float campRestSeconds = 20f;
        /// <summary>Goes at the camps' soldiers that took nobody (each time it goes back under at one) before the Ambusher gives the camps up for <see cref="campRestSeconds"/>.</summary>
        public int campGoes = 8;

        /// <summary>
        /// Out on a world, the camps' fight with a creature happens only this near the player (metres): past it the ground is
        /// not solid, so shots and sight lines would pass through hills and the pieces would sink (the same limit as a
        /// soldier's reach for the player, <c>EnemySpawner</c>: the solid ground's range less 10 m).
        /// </summary>
        public static bool InPlay(bool onWorld, double playerDistance, double solidRange)
            => !onWorld || playerDistance <= Math.Max(0.0, solidRange - 10.0);
    }

    /// <summary>What one strike does to a person (one of the camps' soldiers). Plain numbers; <see cref="PersonBlows"/> spreads it over the body.</summary>
    [Serializable]
    public struct PersonBlow
    {
        /// <summary>Damage to the piece it lands on (for a roll, every piece under the ball; for a scream beat, a factor, see <see cref="CampFightRules.scream"/>).</summary>
        public float damage;
        /// <summary>Share of <see cref="damage"/> to every other piece within <see cref="radius"/> of where it lands.</summary>
        public float splash;
        /// <summary>Metres from where it lands (for a roll, how high above the feet the ball reaches).</summary>
        public float radius;
        /// <summary>An arm or leg piece it lands on comes off whatever hit points it has left (<see cref="BodyModel.ApplySever"/>).</summary>
        public bool sever;
        /// <summary>Metres a second the person is shoved along the blow.</summary>
        public float shove;
        /// <summary>Seconds knocked off their feet (no shooting, no walking).</summary>
        public float downSeconds;
    }

    /// <summary>
    /// How a creature's strike spreads over a person's fourteen pieces (<see cref="BodyLayout"/> order). The game's own
    /// rules for people do the rest: a piece at no hit points comes off with everything beyond it, a lost torso bursts the
    /// body, and only the head going kills.
    /// </summary>
    public static class PersonBlows
    {
        /// <summary>Whether a piece is an arm or a leg piece, which a cut takes off.</summary>
        public static bool IsLimb(BodyPartId id) => id != BodyPartId.Head && id != BodyPartId.Torso;

        /// <summary>
        /// A claw, a bite or a butt that reaches a person (the caller has judged the reach and that no wall is between):
        /// the piece nearest where it lands takes <see cref="PersonBlow.damage"/>, cut off if the blow cuts and it is an
        /// arm or leg piece, and every other piece still on the body within <see cref="PersonBlow.radius"/> of where it
        /// lands takes <see cref="PersonBlow.splash"/> of it. Answers the piece it lands on, or -1 when none is on the body.
        /// </summary>
        /// <param name="distance">Metres from where it lands to each piece.</param>
        /// <param name="onBody">Whether each piece is still on the body.</param>
        /// <param name="damage">Filled with the damage each piece takes (0 where it misses).</param>
        public static int Spread(in PersonBlow blow, double[] distance, bool[] onBody, float[] damage, out bool sever)
        {
            sever = false;
            int nearest = -1;
            for (int i = 0; i < damage.Length; i++)
            {
                damage[i] = 0f;
                if (i >= distance.Length || i >= onBody.Length || !onBody[i] || double.IsNaN(distance[i])) continue;
                if (nearest < 0 || distance[i] < distance[nearest]) nearest = i;
            }
            if (nearest < 0) return -1;
            damage[nearest] = Math.Max(0f, blow.damage);
            sever = blow.sever && IsLimb((BodyPartId)nearest);
            float share = Math.Max(0f, blow.damage * blow.splash);
            if (share <= 0f) return nearest;
            for (int i = 0; i < damage.Length && i < distance.Length && i < onBody.Length; i++)
                if (i != nearest && onBody[i] && distance[i] <= blow.radius) damage[i] = share;
            return nearest;
        }

        /// <summary>
        /// The ball of a roll going over a person: every piece still on the body whose lowest point is less than
        /// <see cref="PersonBlow.radius"/> above their feet takes the blow (their legs). Answers how many pieces it struck.
        /// </summary>
        /// <param name="lowest">Metres from the feet up to each piece's lowest point.</param>
        public static int Rolled(in PersonBlow blow, double[] lowest, bool[] onBody, float[] damage)
        {
            int struck = 0;
            for (int i = 0; i < damage.Length; i++)
            {
                damage[i] = 0f;
                if (i >= lowest.Length || i >= onBody.Length || !onBody[i] || double.IsNaN(lowest[i])) continue;
                if (lowest[i] >= blow.radius) continue;
                damage[i] = Math.Max(0f, blow.damage);
                struck++;
            }
            return struck;
        }

        /// <summary>
        /// The order a blow's damage is handed to the pieces: the piece it lands on first, then the rest from the trunk
        /// outward (<see cref="BodyPartId"/> order: an upper arm before its forearm, a thigh before its shin). The caller
        /// skips a piece that is no longer on the body by its turn, so a leg taken at the thigh comes off whole, as one
        /// chain, and its shin and foot are not struck again as loose pieces. Answers how many pieces are in the order.
        /// </summary>
        /// <param name="landed">The piece it lands on (<see cref="Spread"/>'s answer), or -1 for none (a roll).</param>
        public static int Order(float[] damage, int landed, int[] order)
        {
            int n = 0;
            if (landed >= 0 && landed < damage.Length && damage[landed] > 0f && n < order.Length) order[n++] = landed;
            for (int i = 0; i < damage.Length && n < order.Length; i++)
                if (i != landed && damage[i] > 0f) order[n++] = i;
            return n;
        }

        /// <summary>One beat of a scream on a person in its cone: what their head takes.</summary>
        /// <param name="ratePerSecond">What the scream does each second to the player's armour at that place (<see cref="ScreamerBrain.DamageRate"/>).</param>
        public static float ScreamBeat(in PersonBlow blow, double ratePerSecond, double pulseSeconds)
            => (float)Math.Max(0.0, ratePerSecond * pulseSeconds * blow.damage);
    }

    /// <summary>Whom a creature is after.</summary>
    public enum QuarryKind : byte { Player, Person }

    /// <summary>What a creature knows this frame, for <see cref="Quarry.Step"/>. People are numbered by the Unity side (never 0).</summary>
    public struct QuarryView
    {
        public double Now;
        /// <summary>A strike is under way (its wind-up, its aim or the blow): it never changes whom it is after then.</summary>
        public bool Striking;
        /// <summary>The last person who hurt it (0 for nobody), and whether it can still go after them (alive, still able to fight, within its sight range).</summary>
        public int HurterId;
        public bool HurterValid;
        /// <summary>The nearest person it can see (0 for nobody) and how far (metres).</summary>
        public int NearestId;
        public double NearestDistance;
        /// <summary>Whether it sees the player now, and how far off they are (metres).</summary>
        public bool SeesPlayer;
        public double PlayerDistance;
        /// <summary>The person it is after now can still be gone after (false when it is after the player).</summary>
        public bool CurrentValid;
        /// <summary>It may go for a person nobody set it on (out on a world; never in the practice range).</summary>
        public bool Notices;
        /// <summary>
        /// How far it may notice someone (metres): 0 is <see cref="CampFightRules.noticeRange"/>, its sight. A creature that
        /// hunts by ear gives the furthest it hears a soldier (<see cref="CampEar.Reach"/>; Ralph loop pass 13), having already
        /// passed over anyone it does not hear.
        /// </summary>
        public double NoticeRange;
        /// <summary>
        /// The player is touching it: within the distance it feels exactly (the Blind stalker's <c>senseRange</c>; only a
        /// creature that feels says so). Touch beats every hold and grudge (pass 13's design review).
        /// </summary>
        public bool PlayerFelt;
    }

    /// <summary>
    /// Whom one creature is after: the player, or a person. Plain C#; each creature that fights the camps keeps one.
    ///
    /// 0. A player it feels against its body (<see cref="QuarryView.PlayerFelt"/>), whatever any hold or grudge says (Ralph
    ///    loop pass 13's design review): brushing past the Blind stalker on its way to a gunfight is never a coin flip on
    ///    a timer the player cannot see. "Keep out of its way to the guns" is the rule.
    /// 1. Whoever hurt it last, for <see cref="CampFightRules.grudgeSeconds"/> after each hurt, while it can still go
    ///    after them. The player's hurt and a soldier's count the same, so the player can always draw it back. A soldier
    ///    it went for because they hurt it is kept while it can still go after them, however many of their squad shoot it
    ///    meanwhile (every bullet of a squad would otherwise turn it from one to the next, and it would never close on any).
    /// 2. It never turns more often than once every <see cref="CampFightRules.holdSeconds"/> while the one it is after can
    ///    still be gone after: the player and a squad trading shots on it turn it at most that often, so it always has
    ///    time to close and strike; and one it chose by nearness is kept that long, so two at much the same distance do
    ///    not turn it back and forth.
    /// 3. Otherwise, where it may, the nearest person it can see within <see cref="CampFightRules.noticeRange"/> when
    ///    they are at least <see cref="CampFightRules.nearerBy"/> nearer than the player (one it is after already is kept
    ///    while no further than the player); else the player, as before. A creature that hunts by ear "sees" the nearest
    ///    soldier it hears firing, as far as it hears a shot, and "sees" the player when it hears them (Ralph loop pass 13,
    ///    <see cref="CampEar"/>): the nearest sound wins.
    ///
    /// Nothing changes while a strike is under way. With nobody about, it is always after the player: the old rule.
    /// </summary>
    public sealed class Quarry
    {
        public QuarryKind Kind { get; private set; } = QuarryKind.Player;
        /// <summary>The person it is after (0 when it is after the player).</summary>
        public int PersonId { get; private set; }
        /// <summary>It chose this one because they hurt it.</summary>
        public bool ByHurt { get; private set; }
        public double ChosenAt { get; private set; } = double.NegativeInfinity;
        public double PlayerHurtAt { get; private set; } = double.NegativeInfinity;
        public double PersonHurtAt { get; private set; } = double.NegativeInfinity;

        public void HurtByPlayer(double now) => PlayerHurtAt = now;
        public void HurtByPerson(double now) => PersonHurtAt = now;

        /// <summary>Back to after the player, as it was made (a creature put away and woken again).</summary>
        public void Reset()
        {
            Kind = QuarryKind.Player;
            PersonId = 0;
            ByHurt = false;
            ChosenAt = double.NegativeInfinity;
            PlayerHurtAt = double.NegativeInfinity;
            PersonHurtAt = double.NegativeInfinity;
        }

        /// <summary>Works out whom it is after now. True when that changed this frame.</summary>
        public bool Step(in QuarryView v, CampFightRules r)
        {
            if (v.Striking) return false;
            // Touch beats everything but a strike under way.
            if (v.PlayerFelt) return Set(QuarryKind.Player, 0, Kind == QuarryKind.Player && ByHurt, v.Now);
            bool currentHolds = Kind == QuarryKind.Player || v.CurrentValid;
            bool settled = currentHolds && v.Now - ChosenAt < r.holdSeconds;
            double last = Math.Max(PlayerHurtAt, PersonHurtAt);
            if (v.Now - last <= r.grudgeSeconds)
            {
                if (PlayerHurtAt >= PersonHurtAt)
                {
                    // Already after the player: this only marks it as a grudge.
                    if (Kind == QuarryKind.Player || !settled) return Set(QuarryKind.Player, 0, true, v.Now);
                    return false;
                }
                if (Kind == QuarryKind.Person && ByHurt && v.CurrentValid) return false;
                if (settled) return false;
                if (v.HurterValid && v.HurterId != 0) return Set(QuarryKind.Person, v.HurterId, true, v.Now);
            }
            if (!ByHurt && settled) return false;
            // A new one must be clearly nearer than the player; the one it is after already only no further.
            bool keeping = Kind == QuarryKind.Person && !ByHurt && v.NearestId == PersonId;
            bool nearer = keeping ? v.NearestDistance <= v.PlayerDistance : v.NearestDistance + Math.Max(0f, r.nearerBy) <= v.PlayerDistance;
            double notice = v.NoticeRange > 0.0 ? v.NoticeRange : r.noticeRange;
            if (v.Notices && v.NearestId != 0 && v.NearestDistance <= notice && (!v.SeesPlayer || nearer))
                return Set(QuarryKind.Person, v.NearestId, false, v.Now);
            return Set(QuarryKind.Player, 0, false, v.Now);
        }

        bool Set(QuarryKind kind, int person, bool byHurt, double now)
        {
            bool changed = kind != Kind || person != PersonId;
            if (changed) ChosenAt = now;
            Kind = kind;
            PersonId = person;
            ByHurt = byHurt;
            return changed;
        }
    }

    /// <summary>How a soldier is moving, to something that feels steps through the ground (Ralph loop pass 15).</summary>
    public enum Gait : byte
    {
        /// <summary>On their feet and standing, knocked down or held: silent between shots, as the player keeping still.</summary>
        Still,
        /// <summary>On their feet and moving, walking or running: the player's walk.</summary>
        Walking,
        /// <summary>
        /// Off their feet for good, moving or not: crawling on their arms or wriggling with a leg gone, or a head on its own
        /// (pass 15's squad model). Something that hunts what walks leaves them alone, shots and all
        /// (<see cref="CampEar.LeavesAlone"/>): a soldier who lost a leg in its jaws is done with, never fought to the end.
        /// </summary>
        Down,
    }

    /// <summary>
    /// What a creature that hunts by ear makes of the camps' soldiers (Ralph loop pass 13, gap 12: the Blind stalker, so a
    /// player can plan to lure it into a camp). Plain C#; one per creature, its <see cref="Hearing"/> set each frame.
    ///
    /// - A soldier's shot is as loud to it as the player's own and heard as long (the suit's <c>StanceRules.shotHeard</c>
    ///   and <c>shotLoudFor</c>, given by whatever woke it): a gunfight in its cave is a sound it goes to, from as far as it
    ///   would hear the player fire. Between shots a soldier is as loud as <see cref="SoldierNoise"/> (they move and fight;
    ///   they do not sneak).
    /// - It hears only soldiers in the air it hears in (its cave's), in the round and through the rock between rooms, as it
    ///   hears the player.
    /// - It may pick out (<see cref="Quarry"/>'s rule 3) the nearest soldier it hears who fired within
    ///   <see cref="LoudFor"/>. It goes on after a soldier (one it picked or one who hurt it) while it hears them, and for
    ///   <see cref="Memory"/> after it last did, to where it last heard them, as it goes on to where it last heard the
    ///   player: a squad's pause between bursts or a marksman's between shots never loses it the gunfight.
    /// - Between a soldier and the player, rule 3 decides with "sees" read as "hears": the nearest sound, a new soldier only
    ///   when at least <see cref="CampFightRules.nearerBy"/> nearer than a player it hears, and always one it hears over a
    ///   player it does not. So a player who starts a gunfight and goes quiet leaves it the guns.
    /// - A creature that feels footsteps through the ground (Ralph loop pass 15: the Ambusher in its sand, <see cref="Feet"/>)
    ///   reads the same rules with "hears" as "feels": a soldier walking is as loud to it as the player walking, one standing
    ///   still is silent unless within <see cref="Close"/>, and a shot is a shot. So a squad that walks into its sand is felt
    ///   as the player is, and a squad standing to shoot it is felt by its shots. One off their feet for good
    ///   (<see cref="Gait.Down"/>) is not felt at all (<see cref="LeavesAlone"/>).
    /// </summary>
    public sealed class CampEar
    {
        /// <summary>Metres it hears a noise of 1 from: its hearing now (a gill shot off hears less).</summary>
        public double Hearing;
        /// <summary>How loud a soldier is between shots (<see cref="CaveFieldRules.soldierNoise"/>).</summary>
        public double SoldierNoise = 1.5;
        /// <summary>How loud a shot is, the player's own figure (the suit's <c>StanceRules.shotHeard</c>).</summary>
        public double ShotNoise = 2.0;
        /// <summary>Seconds a shot stays heard, the player's own figure (the suit's <c>StanceRules.shotLoudFor</c>).</summary>
        public double LoudFor = 1.5;
        /// <summary>Seconds it goes on after a soldier it has stopped hearing (<see cref="CaveFieldRules.soldierMemory"/>).</summary>
        public double Memory = 6.0;
        /// <summary>
        /// It feels footsteps through the ground rather than hearing (Ralph loop pass 15: the Ambusher): a soldier is as loud
        /// as <see cref="SoldierNoise"/> only while they walk (the player's walk), silent standing still, and a shot is
        /// <see cref="ShotNoise"/> as ever. False (by ear, the Blind stalker): <see cref="SoldierNoise"/> walking or not.
        /// </summary>
        public bool Feet;
        /// <summary>With <see cref="Feet"/>: anyone this near (metres) is felt however still they stand (the Ambusher's <c>closeRange</c>).</summary>
        public double Close;

        /// <summary>
        /// By feel (<see cref="Feet"/>), a soldier off their feet for good (<see cref="Gait.Down"/>) is left alone: never felt,
        /// however near, walking or firing (Ralph loop pass 15's squad model: a soldier who lost a shin in its jaws and crawled
        /// on, or shot at it from the ground, kept it coming up at them over and over, a fight with no end). The player is
        /// never left alone this way. By ear nothing is (the Blind stalker hears a crawling soldier as any other).
        /// </summary>
        public bool LeavesAlone(Gait gait) => Feet && gait == Gait.Down;

        /// <summary>They fired within <see cref="LoudFor"/> (<paramref name="sinceShot"/> seconds ago; negative is never).</summary>
        public bool FiredLately(double sinceShot) => sinceShot >= 0.0 && sinceShot <= LoudFor;

        /// <summary>How loud a soldier is to it now: a shot's loudness while it is heard, else a soldier's.</summary>
        public double Loudness(double sinceShot) => Loudness(sinceShot, Gait.Walking);

        /// <summary>
        /// How loud a soldier is to it now: a shot's loudness while it is heard, else a soldier's; by feel
        /// (<see cref="Feet"/>), between shots as loud as their <paramref name="gait"/>: <see cref="SoldierNoise"/> walking,
        /// nothing standing still, and nothing at all, shots too, off their feet for good (<see cref="LeavesAlone"/>).
        /// </summary>
        public double Loudness(double sinceShot, Gait gait)
        {
            if (LeavesAlone(gait)) return 0.0;
            double between = !Feet || gait == Gait.Walking ? SoldierNoise : 0.0;
            return FiredLately(sinceShot) ? Math.Max(between, ShotNoise) : between;
        }

        /// <summary>The furthest it hears (or feels) any soldier: how far it may notice one (<see cref="QuarryView.NoticeRange"/>).</summary>
        public double Reach => Math.Max(Math.Max(0.0, Close), Math.Max(0.0, Hearing) * Math.Max(0.0, Math.Max(SoldierNoise, ShotNoise)));

        /// <summary>
        /// Near enough to hear at how loud they are now, by its brain's own sum (strictly within, as
        /// <c>StalkerBrain.HearRange</c> is asked). Whether they are in the air it hears in is asked apart: it is the costly part.
        /// </summary>
        public bool InEarshot(double distance, double sinceShot) => InEarshot(distance, sinceShot, Gait.Walking);

        /// <summary>
        /// As above, for a soldier moving as they are (<paramref name="gait"/>): by feel (<see cref="Feet"/>) one standing still
        /// and not firing is felt only within <see cref="Close"/>, as its brain feels the player
        /// (<c>AmbusherBrain.FeelRange</c>: at least its close range, else its range times the noise), and one off their feet
        /// for good never (<see cref="LeavesAlone"/>).
        /// </summary>
        public bool InEarshot(double distance, double sinceShot, Gait gait)
            => !LeavesAlone(gait) && distance < Math.Max(Math.Max(0.0, Close), Math.Max(0.0, Hearing) * Loudness(sinceShot, gait));

        /// <summary>
        /// Whether a soldier (other than the one it is after) may be picked out at all, before any sum of distance: by ear,
        /// only one who fired within <see cref="LoudFor"/>; by feel also one who is moving, and anyone at all when it feels
        /// the very near (<see cref="Close"/>), who is then picked out only within it (<see cref="InEarshot(double,double,Gait)"/>),
        /// but never one off their feet for good (<see cref="LeavesAlone"/>).
        /// </summary>
        public bool Noticeable(double sinceShot, Gait gait)
            => !LeavesAlone(gait) && (FiredLately(sinceShot) || Feet && (gait != Gait.Still || Close > 0.0));

        /// <summary>
        /// It still goes after the soldier it is after: it hears them now, or last heard them <paramref name="sinceHeard"/>
        /// seconds ago, within <see cref="Memory"/>. Only the one it is after is remembered; anyone else must be heard firing.
        /// </summary>
        public bool StillAfter(bool heardNow, double sinceHeard) => heardNow || sinceHeard >= 0.0 && sinceHeard <= Memory;

        /// <summary>Seconds since it last had the player in its ears for a turn to a soldier by ear to be a lure (<see cref="Lured"/>).</summary>
        public const double LureWindow = 5.0;

        /// <summary>
        /// A turn to a soldier is a lure (pass 13's design review: what the playtest counts, and what names the rule once): by
        /// ear, not because they hurt it, and within <see cref="LureWindow"/> of having the player in its ears. A turn made
        /// lying still with nobody about is not one.
        /// </summary>
        public static bool Lured(bool byEar, bool toPerson, bool byHurt, double sincePlayerHeard)
            => byEar && toPerson && !byHurt && sincePlayerHeard >= 0.0 && sincePlayerHeard <= LureWindow;
    }

    /// <summary>
    /// When the Ambusher gives the camps up for a while (Ralph loop pass 15's squad model, a model of the game's own soldiers
    /// on the real sand, never a playtest: without it the worm took a lone soldier on its first ambush four times in five, a
    /// squad of three lost a man in nearly nine fights in ten, and a soldier it could not take kept it coming up at them for
    /// over a minute). Plain C#; one per worm.
    /// After its hold on a soldier ends, however it ends, it rests <see cref="CampFightRules.campRestSeconds"/>; and after
    /// <see cref="CampFightRules.campGoes"/> goes at soldiers that took nobody (each time it goes back under at one), it rests
    /// as long. While it rests it feels no soldier (<c>CampSide.RestUntil</c>) and lies in wait for the player alone, so one
    /// bite is the price of walking into its sand, never a squad's end, and no squad's fight with it drags on. The player is
    /// never rested from: anything the player does to it is felt as ever.
    /// </summary>
    public sealed class CampRest
    {
        /// <summary>Game time its rest ends: before it, it feels no soldier (negative infinity: it never rested).</summary>
        public double Until { get; private set; } = double.NegativeInfinity;
        /// <summary>Goes at soldiers that took nobody since it last rested or held one.</summary>
        public int Goes { get; private set; }
        /// <summary>Rests it has begun (for the playtest log).</summary>
        public int Rests { get; private set; }

        public bool Resting(double now) => now < Until;

        /// <summary>Its hold on a soldier ended (the shin came off, the squad's fire made it let go, its time was up): it rests.</summary>
        public void HoldEnded(double now, CampFightRules rules)
        {
            Goes = 0;
            Begin(now, rules);
        }

        /// <summary>
        /// It went back under at a soldier with nobody taken (after a miss, a duck, or a wait or a warning that came to
        /// nothing). True when that was its last go before a rest, which then begins. Never counted while it rests.
        /// </summary>
        public bool WentUnder(double now, CampFightRules rules)
        {
            if (Resting(now)) return false;
            if (++Goes < Math.Max(1, rules.campGoes)) return false;
            Goes = 0;
            Begin(now, rules);
            return true;
        }

        void Begin(double now, CampFightRules rules)
        {
            Until = now + Math.Max(0.0, rules.campRestSeconds);
            Rests++;
        }
    }

    /// <summary>
    /// The one line that names the Blind stalker's rule after the player has seen it go (Ralph loop pass 13's design
    /// review): it is hard to see a blind animal choose a sound in the dark. Shown over the crosshair in the aim lines'
    /// place, with their limits (<see cref="AimLines"/>: twice ever, 40 s apart from any line, only with the new-player
    /// tips on, remembered), when a stalker is lured off the player (<see cref="CampEar.Lured"/>) while they are within
    /// <see cref="Within"/>. The player finds the rule first; the words confirm it.
    /// </summary>
    public static class LureLine
    {
        /// <summary>Its entry among the aim lines' memory (never a creature's kind).</summary>
        public const string Key = "lure";
        public const string Words = "IT GOES FOR THE NEAREST SOUND · THEIRS TOO";
        /// <summary>Metres: near enough to have heard or seen it go.</summary>
        public const double Within = 40.0;

        public static bool Shows(bool tipsOn, double playerDistance) => tipsOn && playerDistance <= Within;
    }

    /// <summary>The soldiers' side: when a soldier turns its gun from the player to a creature.</summary>
    public static class SquadFoes
    {
        /// <summary>
        /// A soldier turns its gun on a creature that is after it or its squad, or whose strike landed on one of them
        /// within <see cref="CampFightRules.struckSeconds"/>, when it can see it within its own engage range.
        /// </summary>
        public static bool TurnsOn(bool afterUs, double sinceStruckUs, bool seen, double distance, double engageRange, CampFightRules r)
            => (afterUs || (sinceStruckUs >= 0.0 && sinceStruckUs <= r.struckSeconds)) && seen && distance <= engageRange;

        /// <summary>
        /// A soldier the player hurt <paramref name="sincePlayerHurtMe"/> seconds ago leaves this creature alone and answers
        /// the player, for <see cref="CampFightRules.answerSeconds"/>: unless the creature is after this very soldier and
        /// within <see cref="CampFightRules.answerUnlessWithin"/> of them along the ground, the nearer danger. So the player
        /// can never shoot a squad busy with an animal without an answer (pass 10's design review).
        /// </summary>
        public static bool AnswersPlayer(double sincePlayerHurtMe, bool afterMe, double distance, CampFightRules r)
            => sincePlayerHurtMe >= 0.0 && sincePlayerHurtMe <= r.answerSeconds && !(afterMe && distance <= r.answerUnlessWithin);
    }

    /// <summary>
    /// Whether a creature's warning is one at the player (pass 10's design review): it is while the creature is after the
    /// player; and a warning at one of the camps' soldiers becomes one the moment its strike could reach the player too
    /// (<see cref="ClawReaches"/>, <see cref="BiteReaches"/>, the Roller's line, the Screamer's cone), and stays one until it
    /// is over. From then on the visor shows it and the fight, the music and the playtest log take it as a warning at the
    /// player, so no strike that can hurt the player comes without its arc. One creature's, kept from frame to frame. Plain C#.
    /// </summary>
    public sealed class WarningAim
    {
        /// <summary>Metres past a strike's own reach that still count as in its way, for the warning only (the hurt keeps the exact reach).</summary>
        public const double Margin = 1.0;

        WindupStage _was = WindupStage.None;

        /// <summary>The warning under way (or the last one, between warnings) is one at the player.</summary>
        public bool AtPlayer { get; private set; } = true;

        /// <summary>True on the one frame a warning at a soldier became one at the player: the visor is told now, as if it had just begun.</summary>
        public bool TurnedOnPlayer { get; private set; }

        /// <param name="stage">The warning's stage this frame (after this frame's step).</param>
        /// <param name="afterPlayer">The creature is after the player.</param>
        /// <param name="reachesPlayer">Its strike could reach the player where they stand now (only asked while it is after someone else).</param>
        public void Step(WindupStage stage, bool afterPlayer, bool reachesPlayer)
        {
            TurnedOnPlayer = false;
            bool began = _was == WindupStage.None && stage != WindupStage.None;
            _was = stage;
            // Between warnings nothing is shown; the frame one ends is still told where it was told, so whoever was told
            // of its start hears of its end.
            if (stage == WindupStage.None) return;
            // A warning that begins is judged afresh: whom it is after may have changed the very frame it began.
            if (began)
            {
                AtPlayer = afterPlayer || reachesPlayer;
                return;
            }
            if (AtPlayer || !(afterPlayer || reachesPlayer)) return;
            AtPlayer = true;
            TurnedOnPlayer = true;
        }

        /// <summary>A claw landing <paramref name="distance"/> from the player's chest: within its reach and the margin.</summary>
        public static bool ClawReaches(double distance, double reach) => distance <= reach + Margin;

        /// <summary>
        /// A low bite landing <paramref name="along"/> metres from the player's feet along the ground, with them
        /// <paramref name="high"/> above where it lands (negative: below): within its reach and the margin, and no further
        /// above or below than it bites (<paramref name="above"/>, <paramref name="below"/>) and the margin.
        /// </summary>
        public static bool BiteReaches(double along, double high, double reach, double above, double below)
            => along <= reach + Margin && high <= above + Margin && high >= -below - Margin;

        /// <summary>
        /// A scream's round cone (<paramref name="range"/>, <paramref name="halfAngle"/> radians either side of ahead)
        /// reaching someone whose chest is at (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>) from its
        /// mouth in its own axes (z ahead): within its range and the margin, and inside the cone widened by the margin to
        /// each side. Anything solid in between is not asked: the arc dims on a beat that misses (<c>Threatens</c>).
        /// </summary>
        public static bool ConeReaches(double x, double y, double z, double range, double halfAngle)
        {
            if (range <= 0.0 || x * x + y * y + z * z > (range + Margin) * (range + Margin)) return false;
            double aside = Math.Max(0.0, Math.Sqrt(x * x + y * y) - Margin);
            return Math.Atan2(aside, z) <= halfAngle;
        }
    }
}
