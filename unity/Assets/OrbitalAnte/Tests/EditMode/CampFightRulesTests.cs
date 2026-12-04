using System;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Dismemberment;
using OrbitalAnte.Tasks;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// When the creatures and the camps meet (Ralph loop pass 10, gap 12): a creature's strike lands on a soldier by the
    /// same reach as on the player and takes them apart by the people's own rules; a creature goes after whoever hurt it
    /// last, and otherwise the nearest it can see; a squad turns its guns on a creature only while it is after them or
    /// has just struck one of them; and a creature the player hurt that a soldier finishes is still the player's kill.
    /// </summary>
    public class CampFightRulesTests
    {
        const int N = BodyLayout.Count;

        // Default hit points of a soldier's pieces (MannequinConfig): head 90, torso 240, upper arm 60, forearm 45,
        // hand 30, thigh 68, shin 50, foot 30.
        static float[] SoldierHp()
        {
            var hp = new float[N];
            for (int i = 0; i < N; i++)
            {
                switch ((BodyPartId)i)
                {
                    case BodyPartId.Head: hp[i] = 90f; break;
                    case BodyPartId.Torso: hp[i] = 240f; break;
                    case BodyPartId.LeftUpperArm: case BodyPartId.RightUpperArm: hp[i] = 60f; break;
                    case BodyPartId.LeftForearm: case BodyPartId.RightForearm: hp[i] = 45f; break;
                    case BodyPartId.LeftHand: case BodyPartId.RightHand: hp[i] = 30f; break;
                    case BodyPartId.LeftThigh: case BodyPartId.RightThigh: hp[i] = 68f; break;
                    case BodyPartId.LeftShin: case BodyPartId.RightShin: hp[i] = 50f; break;
                    default: hp[i] = 30f; break;
                }
            }
            return hp;
        }

        static double[] Far()
        {
            var d = new double[N];
            for (int i = 0; i < N; i++) d[i] = 5.0;
            return d;
        }

        static bool[] OnBody(BodyModel body)
        {
            var on = new bool[N];
            for (int i = 0; i < N; i++) on[i] = body.OnBody((BodyPartId)i);
            return on;
        }

        /// <summary>
        /// What the Unity side does with a blow (Creatures/CampFight): the piece it lands on first, then the rest from the
        /// trunk outward, skipping pieces already off the body; a cut only on the piece it lands on.
        /// </summary>
        static int Deliver(BodyModel body, float[] damage, int landed, bool sever)
        {
            var order = new int[N];
            int n = PersonBlows.Order(damage, landed, order), detached = 0;
            for (int k = 0; k < n; k++)
            {
                var id = (BodyPartId)order[k];
                if (!body.OnBody(id)) continue;
                DamageResult result = sever && order[k] == landed ? body.ApplySever(id, damage[order[k]]) : body.ApplyDamage(id, damage[order[k]]);
                detached += result.Detachments.Count;
            }
            return detached;
        }

        // The lowest point of each piece above the feet for a soldier standing at the ordinary size (BodySkeleton).
        static double[] StandingLowest()
        {
            var low = new double[N];
            for (int i = 0; i < N; i++)
            {
                switch ((BodyPartId)i)
                {
                    case BodyPartId.Head: low[i] = 1.5; break;
                    case BodyPartId.Torso: low[i] = 0.95; break;
                    case BodyPartId.LeftUpperArm: case BodyPartId.RightUpperArm: low[i] = 1.1; break;
                    case BodyPartId.LeftForearm: case BodyPartId.RightForearm: low[i] = 0.85; break;
                    case BodyPartId.LeftHand: case BodyPartId.RightHand: low[i] = 0.7; break;
                    case BodyPartId.LeftThigh: case BodyPartId.RightThigh: low[i] = 0.5; break;
                    case BodyPartId.LeftShin: case BodyPartId.RightShin: low[i] = 0.09; break;
                    default: low[i] = 0.0; break;
                }
            }
            return low;
        }

        // ------------------------------------------------------------------ blows on a person

        [Test]
        public void AClaw_CutsOffTheArmOrLegPieceItLandsOn_AndClipsWhatIsNear()
        {
            var r = new CampFightRules();
            var body = new BodyModel(SoldierHp());
            double[] d = Far();
            d[(int)BodyPartId.RightForearm] = 0.0;
            d[(int)BodyPartId.RightHand] = 0.3;
            d[(int)BodyPartId.RightUpperArm] = 0.35;
            d[(int)BodyPartId.Torso] = 0.6;
            var damage = new float[N];
            int landed = PersonBlows.Spread(r.claw, d, OnBody(body), damage, out bool sever);
            Assert.AreEqual((int)BodyPartId.RightForearm, landed);
            Assert.IsTrue(sever, "the claw cuts an arm piece off whatever it has left");
            Assert.AreEqual(r.claw.damage, damage[landed]);
            Assert.AreEqual(r.claw.damage * r.claw.splash, damage[(int)BodyPartId.RightUpperArm], 1e-4, "near pieces take a share");
            Assert.AreEqual(r.claw.damage * r.claw.splash, damage[(int)BodyPartId.Torso], 1e-4);
            Assert.AreEqual(0f, damage[(int)BodyPartId.Head], "out of its reach");
            Assert.Greater(Deliver(body, damage, landed, sever), 0);
            Assert.IsFalse(body.OnBody(BodyPartId.RightForearm), "the forearm is off");
            Assert.IsFalse(body.OnBody(BodyPartId.RightHand), "and the hand went with it as one chain, never struck again loose");
            Assert.IsTrue(body.OnBody(BodyPartId.RightUpperArm), "a share is no cut");
            Assert.IsTrue(body.Alive);
        }

        [Test]
        public void AClawToTheChest_NeverCuts_LeavesASoldierArmed_AndTwoTakeItOutOfTheFight()
        {
            var r = new CampFightRules();
            var body = new BodyModel(SoldierHp());
            // A soldier holding its rifle: the forearms and hands are close in front of its chest (pass 10's design review).
            double[] d = Far();
            d[(int)BodyPartId.Torso] = 0.0;
            d[(int)BodyPartId.LeftForearm] = 0.2;
            d[(int)BodyPartId.RightForearm] = 0.25;
            d[(int)BodyPartId.LeftUpperArm] = 0.3;
            d[(int)BodyPartId.RightUpperArm] = 0.3;
            d[(int)BodyPartId.LeftHand] = 0.45;
            d[(int)BodyPartId.RightHand] = 0.5;
            d[(int)BodyPartId.Head] = 0.5;
            var damage = new float[N];
            int landed = PersonBlows.Spread(r.claw, d, OnBody(body), damage, out bool sever);
            Assert.AreEqual((int)BodyPartId.Torso, landed);
            Assert.IsFalse(sever, "the torso is never cut, only hurt");
            Assert.AreEqual(0, Deliver(body, damage, landed, sever), "one claw to the chest takes nothing off");
            Assert.IsTrue(body.Alive);
            foreach (BodyPartId arm in new[] { BodyPartId.LeftForearm, BodyPartId.RightForearm, BodyPartId.LeftHand, BodyPartId.RightHand })
                Assert.IsTrue(body.OnBody(arm), arm + ": a soldier struck once still holds its gun, and can shoot back");

            damage = new float[N];
            landed = PersonBlows.Spread(r.claw, d, OnBody(body), damage, out sever);
            Deliver(body, damage, landed, sever);
            Assert.IsFalse(body.OnBody(BodyPartId.Torso), "two to the chest and the torso gives way");
            Assert.AreEqual(MovementState.HeadOnly, body.State, "out of the fight: a head on its own");
            Assert.IsTrue(body.Alive, "only the head going kills (Part B, Milestone 1)");
        }

        [Test]
        public void NothingLeftOnTheBody_IsNothingStruck()
        {
            var r = new CampFightRules();
            var damage = new float[N];
            for (int i = 0; i < N; i++) damage[i] = 7f;
            Assert.AreEqual(-1, PersonBlows.Spread(r.claw, Far(), new bool[N], damage, out bool sever));
            Assert.IsFalse(sever);
            for (int i = 0; i < N; i++) Assert.AreEqual(0f, damage[i]);
            Assert.AreEqual(0, PersonBlows.Order(damage, -1, new int[N]));
        }

        [Test]
        public void ARoll_TakesTheLegs_AtTheThigh_AsOneChainEach_AndLeavesTheRest()
        {
            var r = new CampFightRules();
            var body = new BodyModel(SoldierHp());
            var damage = new float[N];
            int struck = PersonBlows.Rolled(r.roll, StandingLowest(), OnBody(body), damage);
            Assert.AreEqual(6, struck, "both thighs, shins and feet; never the hands hanging at the hip");
            Assert.AreEqual(0f, damage[(int)BodyPartId.LeftHand]);
            Assert.AreEqual(0f, damage[(int)BodyPartId.Torso]);
            int chains = Deliver(body, damage, -1, false);
            Assert.AreEqual(2, chains, "each leg comes off whole at the thigh: two pieces, not six");
            Assert.IsTrue(body.Alive);
            Assert.AreEqual(MovementState.Crawl, body.State, "down on its arms: a roll takes a soldier's legs");
        }

        [Test]
        public void AScreamClose_BurstsAHead_AtItsPerchItDoesNot_AndOutsideItsConeNothing()
        {
            var r = new CampFightRules();
            var scream = new ScreamerRules();
            var body = new ScreamerBody();
            int beats = (int)Math.Round(scream.screamSeconds / scream.pulseSeconds);
            double head = 90.0;
            double Whole(double metres) => beats * PersonBlows.ScreamBeat(r.scream, ScreamerBrain.DamageRate(scream, body, new Vec3d(0, 0, metres)), scream.pulseSeconds);
            Assert.Greater(Whole(3.0), head, "close in, a whole scream bursts a head");
            Assert.Less(Whole(scream.perchRange), head, "from where it perches, it takes two: time for a squad to answer");
            Assert.AreEqual(0.0, PersonBlows.ScreamBeat(r.scream, ScreamerBrain.DamageRate(scream, body, new Vec3d(5, 0, 1)), scream.pulseSeconds), "out of its cone");
            Assert.AreEqual(0f, PersonBlows.ScreamBeat(r.scream, -4.0, scream.pulseSeconds), "never a heal");
        }

        [Test]
        public void TheDials_AreSane()
        {
            var r = new CampFightRules();
            Assert.Greater(r.soldierShotShare, 0f);
            Assert.LessOrEqual(r.soldierShotShare, 1f, "a squad's bullet never does more to a creature than the player's");
            Assert.IsTrue(r.claw.sever && r.bite.sever, "claws and jaws cut");
            Assert.IsFalse(r.roll.sever || r.butt.sever || r.scream.sever, "a ball, a head and a sound do not");
            Assert.Greater(r.grudgeSeconds, r.holdSeconds);
            Assert.Greater(r.noticeRange, 0f);
            Assert.GreaterOrEqual(r.holdSeconds, 2.4f, "longer than a Strider takes to turn half round, or it would strike nobody");
            Assert.Greater(r.nearerBy, 0f, "a soldier must be clearly nearer than the player to draw it");
            Assert.Less(r.claw.damage * r.claw.splash, 30f, "a claw's share never takes a hand: a soldier struck once can still shoot back");
            Assert.That(r.answerSeconds, Is.InRange(2f, 8f), "a soldier the player hurts answers them a while");
            Assert.Greater(r.answerUnlessWithin, 0f);
            Assert.Greater(r.nearFight, r.noticeRange, "a fight with the camps near the player is a fight for the whole game");
            Assert.Greater(r.scream.downSeconds, 0f, "a scream floors a soldier once");
            foreach (PersonBlow blow in new[] { r.claw, r.bite, r.roll, r.butt, r.scream })
            {
                Assert.GreaterOrEqual(blow.damage, 0f);
                Assert.That(blow.splash, Is.InRange(0f, 1f));
                Assert.That(blow.downSeconds, Is.InRange(0f, 3f), "knocked down, never out of the fight for long");
            }
        }

        // ------------------------------------------------------------------ whom a creature is after

        static QuarryView Nobody(double now) => new QuarryView { Now = now, PlayerDistance = 20, SeesPlayer = true };

        [Test]
        public void WithNobodyAbout_ItIsAfterThePlayer_AsBefore()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            Assert.AreEqual(QuarryKind.Player, q.Kind);
            Assert.IsFalse(q.Step(Nobody(0), r), "nothing changed");
            Assert.IsFalse(q.Step(Nobody(30), r));
            Assert.AreEqual(QuarryKind.Player, q.Kind);
            Assert.AreEqual(0, q.PersonId);
        }

        [Test]
        public void ASoldiersShot_TurnsItOnThatSoldier_ForItsGrudge_ThenItComesBackToThePlayer()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            q.HurtByPerson(1.0);
            QuarryView v = Nobody(1.1);
            v.HurterId = 7;
            v.HurterValid = true;
            v.CurrentValid = true;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Person, q.Kind);
            Assert.AreEqual(7, q.PersonId);
            Assert.IsTrue(q.ByHurt);
            v.Now = 1.0 + r.grudgeSeconds;
            Assert.IsFalse(q.Step(v, r), "for its grudge");
            v.Now = 1.0 + r.grudgeSeconds + 0.1;
            Assert.IsTrue(q.Step(v, r), "then back to the player (the practice range: it never picks a soldier by nearness)");
            Assert.AreEqual(QuarryKind.Player, q.Kind);
        }

        [Test]
        public void AWholeSquadShootingIt_KeepsItOnTheSoldierItWentFor_UntilThatOneIsGone()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            q.HurtByPerson(1.0);
            QuarryView v = Nobody(1.0);
            v.HurterId = 4;
            v.HurterValid = true;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(4, q.PersonId);
            // The rest of the squad opens up: a new hurter every few tenths of a second.
            for (int shot = 1; shot <= 10; shot++)
            {
                q.HurtByPerson(1.0 + shot * 0.3);
                v.Now = 1.0 + shot * 0.3;
                v.HurterId = 5 + shot % 3;
                v.CurrentValid = true;
                Assert.IsFalse(q.Step(v, r), "shot " + shot + " turned it");
                Assert.AreEqual(4, q.PersonId);
            }
            // The one it went for falls (or gets out of its sight): the last to hurt it is next.
            v.Now = 4.2;
            v.CurrentValid = false;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Person, q.Kind);
            Assert.AreEqual(v.HurterId, q.PersonId);
            Assert.IsTrue(q.ByHurt);
            // And the player's shot still draws it away from any of them, once it has had its hold on that one.
            q.HurtByPlayer(4.3);
            v.Now = 4.3;
            v.CurrentValid = true;
            Assert.IsFalse(q.Step(v, r), "it has only just turned on that soldier");
            v.Now = 4.2 + r.holdSeconds + 0.01;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Player, q.Kind);
        }

        [Test]
        public void ThePlayersHurt_AlwaysDrawsItBack()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            q.HurtByPerson(1.0);
            QuarryView v = Nobody(1.0);
            v.HurterId = 3;
            v.HurterValid = true;
            v.CurrentValid = true;
            q.Step(v, r);
            Assert.AreEqual(QuarryKind.Person, q.Kind);
            q.HurtByPlayer(2.0);
            v.Now = 2.0;
            Assert.IsFalse(q.Step(v, r), "not in the same breath it turned on the soldier");
            v.Now = 1.0 + r.holdSeconds;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Player, q.Kind, "the player can always pull it off a soldier with a shot");
            q.HurtByPerson(v.Now + 0.5);
            v.Now += 0.5;
            Assert.IsFalse(q.Step(v, r), "a soldier's shot straight after does not turn it back yet");
            v.Now = 1.0 + 2.0 * r.holdSeconds + 0.01;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Person, q.Kind, "and after its hold a soldier's later shot pulls it back: whoever hurt it last");
        }

        [Test]
        public void ThePlayerAndASquadTradingShotsOnIt_TurnItAtMostOnceAHold()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            QuarryView v = Nobody(0);
            v.HurterId = 3;
            v.HurterValid = true;
            v.CurrentValid = true;
            int turns = 0;
            // Ten seconds of both sides firing on it, one shot each a tenth of a second apart, stepped at 60 frames a second.
            for (int frame = 0; frame < 600; frame++)
            {
                double now = frame / 60.0;
                if (frame % 12 == 0) q.HurtByPlayer(now);
                if (frame % 12 == 6) q.HurtByPerson(now);
                v.Now = now;
                if (q.Step(v, r)) turns++;
            }
            Assert.LessOrEqual(turns, (int)Math.Ceiling(10.0 / r.holdSeconds) + 1, "it would never close on anyone");
            Assert.GreaterOrEqual(turns, 2, "both sides still draw it in turn");
        }

        [Test]
        public void ItNeverChangesWhomItIsAfter_InTheMiddleOfAStrike()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            q.HurtByPerson(0.0);
            QuarryView v = Nobody(0.1);
            v.HurterId = 4;
            v.HurterValid = true;
            v.Striking = true;
            Assert.IsFalse(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Player, q.Kind, "the claw already raised at the player comes down on the player");
            v.Striking = false;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Person, q.Kind);
        }

        [Test]
        public void AHurterGoneOrOutOfSight_IsLetGo()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            q.HurtByPerson(0.0);
            QuarryView v = Nobody(0.1);
            v.HurterId = 4;
            v.HurterValid = true;
            v.CurrentValid = true;
            q.Step(v, r);
            Assert.AreEqual(4, q.PersonId);
            v.Now = 0.5;
            v.HurterValid = false;
            v.CurrentValid = false;
            Assert.IsTrue(q.Step(v, r), "dead, or a head on its own");
            Assert.AreEqual(QuarryKind.Player, q.Kind);
        }

        [Test]
        public void OnAWorld_ItGoesForASoldierNearerThanThePlayer_WithinItsNotice()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            QuarryView v = Nobody(0);
            v.Notices = true;
            v.NearestId = 5;
            v.NearestDistance = 10;
            v.SeesPlayer = true;
            v.PlayerDistance = 20;
            v.CurrentValid = true;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(5, q.PersonId);
            Assert.IsFalse(q.ByHurt);

            q.Reset();
            v.PlayerDistance = 8;
            Assert.IsFalse(q.Step(v, r), "the player is nearer: the player it is");
            Assert.AreEqual(QuarryKind.Player, q.Kind);
            v.PlayerDistance = v.NearestDistance + r.nearerBy - 0.1;
            Assert.IsFalse(q.Step(v, r), "a soldier only a little nearer than the player does not draw it: no flip-flop between them");
            v.PlayerDistance = v.NearestDistance + r.nearerBy;
            Assert.IsTrue(q.Step(v, r), "clearly nearer, it does");
            Assert.AreEqual(5, q.PersonId);
            v.Now = r.holdSeconds + 0.01;
            v.PlayerDistance = v.NearestDistance + 0.5;
            Assert.IsFalse(q.Step(v, r), "the one it went for is kept while it is no further than the player");
            Assert.AreEqual(5, q.PersonId);
            v.Now += 0.1;
            v.PlayerDistance = v.NearestDistance - 0.5;
            Assert.IsTrue(q.Step(v, r), "once the player is nearer, the player");
            Assert.AreEqual(QuarryKind.Player, q.Kind);

            q.Reset();
            v.Now = 0;
            v.PlayerDistance = 8;

            v.SeesPlayer = false;
            Assert.IsTrue(q.Step(v, r), "a player it cannot see is no rival");
            Assert.AreEqual(5, q.PersonId);

            q.Reset();
            v.NearestDistance = r.noticeRange + 0.5;
            Assert.IsFalse(q.Step(v, r), "beyond its notice");
            v.NearestDistance = 10;
            v.Notices = false;
            Assert.IsFalse(q.Step(v, r), "the practice range: only a hurt turns it");
        }

        [Test]
        public void OneChosenByNearness_IsKeptForItsHold_UnlessItCanNoLongerBeGoneAfter()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            QuarryView v = Nobody(0);
            v.Notices = true;
            v.SeesPlayer = false;
            v.NearestId = 5;
            v.NearestDistance = 10;
            v.CurrentValid = true;
            q.Step(v, r);
            Assert.AreEqual(5, q.PersonId);
            v.Now = r.holdSeconds * 0.5;
            v.NearestId = 6;
            v.NearestDistance = 6;
            Assert.IsFalse(q.Step(v, r), "a nearer one does not turn it straight away");
            Assert.AreEqual(5, q.PersonId);
            v.Now = r.holdSeconds + 0.01;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(6, q.PersonId, "after its hold, the nearest");

            v.Now += 0.1;
            v.NearestId = 9;
            v.NearestDistance = 4;
            v.CurrentValid = false;
            Assert.IsTrue(q.Step(v, r), "the one it chose fell: the next at once");
            Assert.AreEqual(9, q.PersonId);
        }

        [Test]
        public void LeavingTheSoldiers_ItsBrainKeepsOnlyTheAlertThePlayersOwnHitGaveIt()
        {
            var walker = new WalkerBrain(WalkerLayout.Strider, new WalkerRules(), 1);
            walker.Alert();
            walker.Calm(double.PositiveInfinity);
            Assert.IsFalse(walker.Alerted, "never hurt by the player: a soldier's bullet told it nothing of where they are");
            walker.Alert();
            walker.Calm(WalkerBrain.AlertSeconds - 2.0);
            Assert.IsTrue(walker.Alerted, "the player hurt it lately: what that told it stays");
            walker.Calm(WalkerBrain.AlertSeconds + 0.1);
            Assert.IsFalse(walker.Alerted);
            walker.Calm(0.0);
            Assert.IsFalse(walker.Alerted, "calming never alerts it");

            var roller = new RollerBrain(new RollerRules(), 1);
            roller.Alert();
            roller.Calm(double.PositiveInfinity);
            Assert.IsFalse(roller.Alerted);
            roller.Alert();
            roller.Calm(RollerBrain.AlertSeconds - 1.0);
            Assert.IsTrue(roller.Alerted);

            var screamer = new ScreamerBrain(new ScreamerRules(), 1);
            screamer.Alert();
            screamer.Calm(double.PositiveInfinity);
            Assert.IsFalse(screamer.Alerted);
            screamer.Alert();
            screamer.Calm(ScreamerBrain.AlertSeconds - 1.0);
            Assert.IsTrue(screamer.Alerted);
        }

        [Test]
        public void Reset_PutsItBackOnThePlayer_WithNoGrudges()
        {
            var r = new CampFightRules();
            var q = new Quarry();
            q.HurtByPerson(0);
            QuarryView v = Nobody(0);
            v.HurterId = 2;
            v.HurterValid = true;
            q.Step(v, r);
            q.Reset();
            Assert.AreEqual(QuarryKind.Player, q.Kind);
            Assert.AreEqual(double.NegativeInfinity, q.PersonHurtAt);
            Assert.IsFalse(q.Step(v, r), "no grudge left: the old hurt is forgotten");
        }

        // ------------------------------------------------------------------ by ear (Ralph loop pass 13: the Blind stalker)

        [Test]
        public void ToItsEars_ASoldiersShot_IsThePlayersOwnShot_AsLoudAndAsLong_ThenTheyAreAsLoudAsASoldier()
        {
            var stances = new Spacewalk.StanceRules();
            var caves = new CaveFieldRules();
            var rules = new StalkerRules();
            var body = new StalkerBody(rules.hp);
            var ear = new CampEar
            {
                Hearing = StalkerBrain.HearRange(rules, body, 1.0), SoldierNoise = caves.soldierNoise, ShotNoise = stances.shotHeard,
                LoudFor = stances.shotLoudFor, Memory = caves.soldierMemory,
            };
            // A soldier who has just fired is as loud as the player who has just fired, for as long.
            float playersShot = Spacewalk.StanceState.HeardFrom(Spacewalk.Stance.Stand, false, false, false, true, stances);
            Assert.AreEqual(playersShot, ear.Loudness(0.0), 1e-6);
            Assert.AreEqual(playersShot, ear.Loudness(stances.shotLoudFor), 1e-6, "heard as long as the player's own shot");
            Assert.AreEqual(caves.soldierNoise, ear.Loudness(stances.shotLoudFor + 0.01), 1e-6, "then as loud as a soldier between shots");
            Assert.AreEqual(caves.soldierNoise, ear.Loudness(1000.0), 1e-6, "one who never fired");
            Assert.AreEqual(caves.soldierNoise, ear.Loudness(-0.5), 1e-6, "a shot not yet fired is not heard");
            Assert.Greater(playersShot, caves.soldierNoise, "a shot carries further than a soldier going about the fight");
            Assert.GreaterOrEqual(caves.soldierNoise, rules.loud, "a soldier it goes after brings it at a run, as a shot does");

            // Heard from exactly as far as its brain hears the player fire, and no further.
            double shotRange = StalkerBrain.HearRange(rules, body, playersShot);
            Assert.AreEqual(shotRange, ear.Reach, 1e-9);
            Assert.IsTrue(ear.InEarshot(shotRange - 0.01, 0.2));
            Assert.IsFalse(ear.InEarshot(shotRange, 0.2), "strictly within, as its brain asks");
            Assert.IsFalse(ear.InEarshot(shotRange - 0.01, stances.shotLoudFor + 0.1), "once the shot is no longer heard, only as near as a soldier is heard");
            Assert.IsTrue(ear.InEarshot(StalkerBrain.HearRange(rules, body, caves.soldierNoise) - 0.01, 100.0));

            // A gill shot off: it hears soldiers less far, as it hears the player.
            body.HitGill(0, 1000.0);
            Assert.Less(body.HearShare, 1.0);
            ear.Hearing = StalkerBrain.HearRange(rules, body, 1.0);
            Assert.AreEqual(StalkerBrain.HearRange(rules, body, playersShot), ear.Reach, 1e-9);

            // It goes on after the one it is after while it hears them, and for its memory after it last did.
            Assert.IsTrue(ear.StillAfter(true, 1000.0));
            Assert.IsTrue(ear.StillAfter(false, caves.soldierMemory));
            Assert.IsFalse(ear.StillAfter(false, caves.soldierMemory + 0.01));
            Assert.IsFalse(ear.StillAfter(false, -1.0), "never heard is not remembered");
            // A squad's pause between bursts (the soldiers' own dial is held to this by CampFightWiringTests) is well inside it.
            Assert.Greater(caves.soldierMemory, 1.3f + stances.shotLoudFor, "a pause in a squad's fire never loses it the gunfight");
            Assert.Less(caves.soldierMemory, 12f, "a gunfight that has ended lets it go soon");
        }

        [Test]
        public void ByEar_TheNearestSoundWins_ASoldierItHearsFiring_OrThePlayerItHears()
        {
            var r = new CampFightRules();
            var ear = new CampEar { Hearing = 20.0 };
            Assert.AreEqual(40.0, ear.Reach, 1e-9);
            var q = new Quarry();
            QuarryView v = Nobody(0);
            v.Notices = true;
            v.NoticeRange = ear.Reach;
            v.CurrentValid = true;
            // A soldier firing 30 m off, well past the sight's notice range but inside what it hears of a shot; the player quiet.
            v.NearestId = 5;
            v.NearestDistance = 30;
            v.SeesPlayer = false;
            v.PlayerDistance = 12;
            Assert.Greater(v.NearestDistance, r.noticeRange);
            Assert.IsTrue(q.Step(v, r), "a gunfight it hears, and the player silent: the gunfight");
            Assert.AreEqual(5, q.PersonId);
            Assert.IsFalse(q.ByHurt, "it went for them by ear, not for a hurt");

            q.Reset();
            v.SeesPlayer = true;
            Assert.IsFalse(q.Step(v, r), "it hears the player, nearer: the player it is");
            Assert.AreEqual(QuarryKind.Player, q.Kind);
            v.PlayerDistance = v.NearestDistance + r.nearerBy;
            Assert.IsTrue(q.Step(v, r), "the gunfight clearly nearer than the player it hears: the gunfight");

            // Kept while no further than the player it hears; the player nearer, back to them (after the hold).
            v.Now = r.holdSeconds + 0.01;
            v.PlayerDistance = v.NearestDistance + 0.5;
            Assert.IsFalse(q.Step(v, r));
            Assert.AreEqual(5, q.PersonId);
            v.Now += 0.1;
            v.PlayerDistance = v.NearestDistance - 0.5;
            Assert.IsTrue(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Player, q.Kind);

            // Past what it hears of a shot, never.
            q.Reset();
            v.Now = 0;
            v.SeesPlayer = false;
            v.NearestDistance = ear.Reach + 0.5;
            Assert.IsFalse(q.Step(v, r));
            // With no notice range given, a creature that sees keeps its sight's: the same soldier at 30 m is not noticed.
            v.NoticeRange = 0.0;
            v.NearestDistance = 30;
            Assert.IsFalse(q.Step(v, r), "by eye only within noticeRange, as before");
            v.NearestDistance = r.noticeRange - 1;
            Assert.IsTrue(q.Step(v, r));
        }

        [Test]
        public void ThePlayerTouchingIt_IsWhomItIsAfter_WhateverItsHoldOrGrudge_ButNeverInTheMiddleOfAStrike()
        {
            // Pass 13's design review: someone against its body is whom it is after. The hold (one turn every 4 s) and the
            // grudge (8 s after a soldier's hurt) are for choosing between sounds and shooters, never for walking past someone
            // it is touching.
            var r = new CampFightRules();
            var q = new Quarry();
            QuarryView v = Nobody(0);
            v.Notices = true;
            v.NoticeRange = 40.0;
            v.CurrentValid = true;
            v.NearestId = 5;
            v.NearestDistance = 25;
            v.SeesPlayer = false;
            v.PlayerDistance = 30;
            Assert.IsTrue(q.Step(v, r), "a gunfight it hears");
            Assert.AreEqual(5, q.PersonId);

            // Half a second later, on its way, the player standing still in its path: inside the hold.
            v.Now = 0.5;
            v.SeesPlayer = true;
            v.PlayerDistance = 1.0;
            Assert.IsFalse(q.Step(v, r), "the rule before: its hold kept the gunfight, and it walked on past them");
            v.PlayerFelt = true;
            Assert.IsTrue(q.Step(v, r), "touching it: the player");
            Assert.AreEqual(QuarryKind.Player, q.Kind);
            Assert.IsFalse(q.ByHurt);
            Assert.AreEqual(0.5, q.ChosenAt, 1e-9, "a turn like any other: the hold now keeps the player");
            // They step back out of its touch, and keep quiet: its hold keeps it on them.
            v.Now = 0.6;
            v.PlayerFelt = false;
            v.SeesPlayer = false;
            v.PlayerDistance = 2.0;
            Assert.IsFalse(q.Step(v, r));
            Assert.AreEqual(QuarryKind.Player, q.Kind);

            // A soldier who shot it a moment ago: its grudge, and the player then against it.
            q.Reset();
            q.HurtByPerson(1.0);
            v = Nobody(1.0);
            v.HurterId = 7;
            v.HurterValid = true;
            v.CurrentValid = true;
            Assert.IsTrue(q.Step(v, r));
            Assert.IsTrue(q.ByHurt);
            v.Now = 1.5;
            v.PlayerDistance = 1.0;
            Assert.IsFalse(q.Step(v, r), "the rule before: its grudge held");
            v.PlayerFelt = true;
            Assert.IsTrue(q.Step(v, r), "touching it beats the grudge");
            Assert.AreEqual(QuarryKind.Player, q.Kind);
            Assert.IsFalse(q.ByHurt, "it is after the player for the touch, not for a hurt");

            // But never in the middle of a strike: the jaws already opening on the soldier shut on the soldier.
            q.Reset();
            q.HurtByPerson(2.0);
            v = Nobody(2.0);
            v.HurterId = 7;
            v.HurterValid = true;
            v.CurrentValid = true;
            Assert.IsTrue(q.Step(v, r));
            v.Now = 2.2;
            v.Striking = true;
            v.PlayerFelt = true;
            Assert.IsFalse(q.Step(v, r));
            Assert.AreEqual(7, q.PersonId);
            v.Striking = false;
            Assert.IsTrue(q.Step(v, r), "the strike over, the player still against it");

            // After the player already, for their own hurt: the touch changes nothing, and keeps the grudge as it was.
            q.Reset();
            q.HurtByPlayer(3.0);
            v = Nobody(3.0);
            Assert.IsFalse(q.Step(v, r));
            Assert.IsTrue(q.ByHurt);
            v.PlayerFelt = true;
            Assert.IsFalse(q.Step(v, r));
            Assert.IsTrue(q.ByHurt);
        }

        [Test]
        public void ALure_IsATurnByEarToASoldier_WithThePlayerInItsEarsAMomentAgo_AndItsLineShowsOnlyNearAndWithTheTips()
        {
            // What the playtest log counts as a lure, and what names the rule once over the crosshair (pass 13's design review).
            Assert.IsTrue(CampEar.Lured(true, true, false, 0.0));
            Assert.IsTrue(CampEar.Lured(true, true, false, CampEar.LureWindow));
            Assert.IsFalse(CampEar.Lured(true, true, false, CampEar.LureWindow + 0.01), "the player long gone from its ears: it was lying still");
            Assert.IsFalse(CampEar.Lured(true, true, false, -1.0), "never heard");
            Assert.IsFalse(CampEar.Lured(true, true, true, 0.0), "a soldier who shot it: its grudge, not a lure");
            Assert.IsFalse(CampEar.Lured(false, true, false, 0.0), "a creature that sees picks the nearest: not by ear");
            Assert.IsFalse(CampEar.Lured(true, false, false, 0.0), "back to the player");
            Assert.Less(CampEar.LureWindow, new CampFightRules().grudgeSeconds, "a moment, not the whole of a hunt");

            Assert.IsTrue(LureLine.Shows(true, LureLine.Within));
            Assert.IsFalse(LureLine.Shows(true, LureLine.Within + 0.1), "too far off to have heard or seen it go");
            Assert.IsFalse(LureLine.Shows(false, 1.0), "only with the new-player tips on");
            Assert.LessOrEqual(LureLine.Words.Length, 44, "no longer than an aim line");
            Assert.AreEqual(LureLine.Words.ToUpperInvariant(), LureLine.Words, "in the aim lines' capitals");
            StringAssert.DoesNotContain("%", LureLine.Words);
            Assert.IsNull(WhereToShoot.Line(LureLine.Key), "its key is no creature's kind");
        }

        // ------------------------------------------------------------------ by feel (Ralph loop pass 15: the Ambusher)

        /// <summary>What the Ambusher's camp side feels with, as <c>Ambusher.Update</c> sets it.</summary>
        static CampEar FeltBy(AmbusherRules rules, AmbusherBody body, Spacewalk.StanceRules stances) => new CampEar
        {
            Feet = true, Hearing = rules.huntRange * body.FeelShare, SoldierNoise = stances.walkHeard, ShotNoise = stances.shotHeard,
            LoudFor = stances.shotLoudFor, Memory = AmbusherBrain.LoseAfter, Close = rules.closeRange,
        };

        [Test]
        public void ToItsFeel_ASoldierWalkingIsThePlayerWalking_AShotIsThePlayersShot_AndOneStandingStillIsFeltOnlyAtItsHole()
        {
            var rules = new AmbusherRules();
            var body = new AmbusherBody(rules.hp);
            var stances = new Spacewalk.StanceRules();
            CampEar ear = FeltBy(rules, body, stances);
            float walk = Spacewalk.StanceState.HeardFrom(Spacewalk.Stance.Stand, true, false, false, false, stances);
            float shot = Spacewalk.StanceState.HeardFrom(Spacewalk.Stance.Stand, false, false, false, true, stances);
            float still = Spacewalk.StanceState.HeardFrom(Spacewalk.Stance.Stand, false, false, false, false, stances);

            // A soldier walking (or running: the player's run is their walk to it) is followed from exactly as far as its brain
            // follows the player walking, strictly within.
            double walkRange = AmbusherBrain.HuntRange(rules, body, walk);
            Assert.AreEqual(walk, ear.Loudness(1000.0, Gait.Walking), 1e-6);
            Assert.IsTrue(ear.InEarshot(walkRange - 0.01, 1000.0, Gait.Walking));
            Assert.IsFalse(ear.InEarshot(walkRange, 1000.0, Gait.Walking));
            // One off their feet for good (crawling on their arms with a leg gone, wriggling, a head on its own) is left alone,
            // moving or not, firing or not, however near (pass 15's squad model: losing the shin ends the story).
            Assert.IsTrue(ear.LeavesAlone(Gait.Down));
            Assert.IsFalse(ear.LeavesAlone(Gait.Walking));
            Assert.IsFalse(ear.LeavesAlone(Gait.Still));
            foreach (double since in new[] { -1.0, 0.0, 0.2, stances.shotLoudFor, 1000.0 })
            {
                Assert.AreEqual(0.0, ear.Loudness(since, Gait.Down), 1e-12, "never as loud as anything");
                Assert.IsFalse(ear.Noticeable(since, Gait.Down), "never picked out");
                foreach (double d in new[] { 0.0, 0.1, rules.closeRange - 0.01, 5.0, 20.0 })
                    Assert.IsFalse(ear.InEarshot(d, since, Gait.Down), d + " m, " + since + " s since a shot: never felt, even at its hole");
            }
            // One who has just fired, as far as the player's shot, for as long, walking or not.
            double shotRange = AmbusherBrain.HuntRange(rules, body, shot);
            Assert.AreEqual(shot, ear.Loudness(0.0, Gait.Still), 1e-6);
            Assert.AreEqual(shot, ear.Loudness(stances.shotLoudFor, Gait.Walking), 1e-6, "a shot is louder than steps");
            Assert.IsTrue(ear.InEarshot(shotRange - 0.01, 0.2, Gait.Still));
            Assert.IsFalse(ear.InEarshot(shotRange, 0.2, Gait.Still));
            Assert.AreEqual(shotRange, ear.Reach, 1e-9, "nothing of the camps is felt further than a shot");
            Assert.IsFalse(ear.InEarshot(walkRange - 0.01, stances.shotLoudFor + 0.1, Gait.Still), "once the shot is spent, a soldier standing still is silent");
            // One standing still, as the player standing still: felt only right at the mouth of its hole.
            Assert.AreEqual(0.0, still, "the suit's own figure: keeping still is silent");
            Assert.AreEqual(0.0, ear.Loudness(1000.0, Gait.Still), 1e-9);
            Assert.AreEqual(rules.closeRange, AmbusherBrain.HuntRange(rules, body, still), 1e-9);
            Assert.IsTrue(ear.InEarshot(rules.closeRange - 0.01, 1000.0, Gait.Still));
            Assert.IsFalse(ear.InEarshot(rules.closeRange + 0.01, 1000.0, Gait.Still));
            // A still soldier is still looked at (to be felt at its hole); one who never fired and stands still, only so.
            Assert.IsTrue(ear.Noticeable(1000.0, Gait.Still));
            Assert.IsTrue(ear.Noticeable(1000.0, Gait.Walking));

            // A feeler shot off: it feels soldiers less far, exactly as it feels the player.
            body.HitFeeler(0, 1000.0, true);
            Assert.Less(body.FeelShare, 1.0);
            ear = FeltBy(rules, body, stances);
            Assert.IsTrue(ear.InEarshot(AmbusherBrain.HuntRange(rules, body, walk) - 0.01, 1000.0, Gait.Walking));
            Assert.IsFalse(ear.InEarshot(AmbusherBrain.HuntRange(rules, body, walk), 1000.0, Gait.Walking));
            Assert.AreEqual(AmbusherBrain.HuntRange(rules, body, shot), ear.Reach, 1e-9);

            // It goes on after one it felt for as long as it goes on after the player it no longer feels.
            Assert.IsTrue(ear.StillAfter(false, AmbusherBrain.LoseAfter));
            Assert.IsFalse(ear.StillAfter(false, AmbusherBrain.LoseAfter + 0.01));
        }

        [Test]
        public void ByEar_NothingChanged_WalkingOrCrawlingIsNothingToTheStalker_AndAQuietSoldierIsPassedOver()
        {
            // Pass 15 taught the ear to feel steps; an ear that hears (the Blind stalker's) answers exactly as in pass 13, and
            // hears a soldier off their feet as any other.
            var ear = new CampEar { Hearing = 20.0, SoldierNoise = 1.5, ShotNoise = 2.0, LoudFor = 1.5, Memory = 6.0 };
            Assert.IsFalse(ear.Feet);
            Assert.AreEqual(0.0, ear.Close);
            Assert.AreEqual(40.0, ear.Reach, 1e-9);
            Assert.IsFalse(ear.LeavesAlone(Gait.Down), "by ear nobody is left alone");
            foreach (double since in new[] { -1.0, 0.0, 0.7, 1.5, 1.51, 100.0 })
            {
                foreach (Gait walking in new[] { Gait.Still, Gait.Walking, Gait.Down })
                {
                    Assert.AreEqual(ear.FiredLately(since), ear.Noticeable(since, walking), since + " " + walking + ": only one who fired lately");
                    Assert.AreEqual(ear.Loudness(since), ear.Loudness(since, walking), 1e-12);
                    foreach (double d in new[] { 0.5, 10.0, 29.9, 30.0, 39.9, 40.0 })
                        Assert.AreEqual(ear.InEarshot(d, since), ear.InEarshot(d, since, walking), d + " m");
                }
            }
            Assert.AreEqual(2.0, ear.Loudness(0.0), 1e-12);
            Assert.AreEqual(1.5, ear.Loudness(1.51), 1e-12, "between shots, as loud as a soldier");
        }

        [Test]
        public void TheAmbushersJaws_HoldASoldierByTheShin_AndItsChewTakesItOff_OnTheThirdBeat_NeverWithTheBite()
        {
            var r = new CampFightRules();
            var worm = new AmbusherRules();
            var body = new BodyModel(SoldierHp());
            // Its jaws close round a standing soldier's shins, 0.3 m up (Ambusher.JawsUp): the shin they close on is the piece
            // it holds; the other shin, the feet and the knee are near.
            double[] d = Far();
            d[(int)BodyPartId.RightShin] = 0.0;
            d[(int)BodyPartId.LeftShin] = 0.2;
            d[(int)BodyPartId.RightFoot] = 0.21;
            d[(int)BodyPartId.RightThigh] = 0.2;
            d[(int)BodyPartId.LeftFoot] = 0.3;
            d[(int)BodyPartId.RightHand] = 0.42;
            var damage = new float[N];
            int landed = PersonBlows.Spread(r.jaws, d, OnBody(body), damage, out bool sever);
            Assert.AreEqual((int)BodyPartId.RightShin, landed);
            Assert.IsFalse(sever, "jaws hold what they close on; they never cut it off at once");
            Assert.AreEqual(0, Deliver(body, damage, landed, sever), "the bite takes nothing off");
            Assert.Less(r.jaws.damage * r.jaws.splash, 30f, "a share never takes off a hand hanging at the hip: a bite never disarms");
            Assert.Greater(r.jaws.shove, 0f, "the bite knocks them down (and the hold keeps them down)");

            // Held: its chew lands on the piece it holds, each beat of the hold (AmbusherRules.holdBeat), and on nothing else.
            Assert.AreEqual(0f, r.chew.splash);
            Assert.IsFalse(r.chew.sever);
            Assert.AreEqual(0f, r.chew.shove, "a chew is no knock: they are held down already");
            int beats = 0, fullHold = 0;
            for (double held = worm.holdBeat; held < worm.holdSeconds; held += worm.holdBeat) fullHold++;
            while (body.OnBody(BodyPartId.RightShin) && beats < fullHold)
            {
                beats++;
                var chew = new float[N];
                chew[landed] = r.chew.damage;
                Deliver(body, chew, landed, false);
            }
            Assert.AreEqual(3, beats, "the shin comes off on the third beat of a hold nobody breaks");
            Assert.Less(3, fullHold, "with time to spare in a whole hold");
            Assert.IsFalse(body.OnBody(BodyPartId.RightFoot), "the foot goes with it as one chain");
            Assert.IsTrue(body.OnBody(BodyPartId.RightThigh));
            Assert.IsTrue(body.OnBody(BodyPartId.RightHand), "still armed");
            Assert.IsTrue(body.Alive, "a hold never kills a soldier it holds by the leg");
            Assert.AreEqual(MovementState.Crawl, body.State, "down to crawling, as any soldier who has lost a leg (never a hop)");

            // A squad freeing them first (its brain lets go at letGoDamage): the leg is kept if they do it within two beats.
            var freed = new BodyModel(SoldierHp());
            damage = new float[N];
            landed = PersonBlows.Spread(r.jaws, d, OnBody(freed), damage, out sever);
            Deliver(freed, damage, landed, sever);
            for (int beat = 0; beat < 2; beat++)
            {
                var chew = new float[N];
                chew[landed] = r.chew.damage;
                Deliver(freed, chew, landed, false);
            }
            Assert.IsTrue(freed.OnBody(BodyPartId.RightShin), "freed after two beats, they walk away on both legs");
        }

        /// <summary>
        /// Pass 15's squad model: the Ambusher gives the camps up for <see cref="CampFightRules.campRestSeconds"/> after its hold
        /// on a soldier ends, and after <see cref="CampFightRules.campGoes"/> goes at soldiers that took nobody; a go while it
        /// rests is not counted and never makes the rest longer; a hold starts the count again.
        /// </summary>
        [Test]
        public void TheWorm_GivesTheCampsUpForTwentySeconds_AfterAHold_OrAfterEightGoesThatTookNobody()
        {
            var rules = new CampFightRules();
            Assert.AreEqual(20f, rules.campRestSeconds);
            Assert.AreEqual(8, rules.campGoes);
            var rest = new CampRest();
            Assert.IsFalse(rest.Resting(0.0), "never rested to start with");
            // Seven goes for nothing: no rest; the eighth begins one.
            for (int i = 1; i < rules.campGoes; i++)
            {
                Assert.IsFalse(rest.WentUnder(i, rules), "go " + i);
                Assert.AreEqual(i, rest.Goes);
                Assert.IsFalse(rest.Resting(i));
            }
            Assert.IsTrue(rest.WentUnder(10.0, rules), "the eighth go");
            Assert.AreEqual(0, rest.Goes, "the count starts again");
            Assert.AreEqual(30.0, rest.Until, 1e-9);
            Assert.IsTrue(rest.Resting(10.0));
            Assert.IsTrue(rest.Resting(29.99));
            Assert.IsFalse(rest.Resting(30.0), "over after twenty seconds");
            // A go while it rests is no go at the camps: not counted, and the rest no longer.
            Assert.IsFalse(rest.WentUnder(15.0, rules));
            Assert.AreEqual(0, rest.Goes);
            Assert.AreEqual(30.0, rest.Until, 1e-9);
            // After it, goes count afresh.
            Assert.IsFalse(rest.WentUnder(31.0, rules));
            Assert.AreEqual(1, rest.Goes);
            // A hold ended, however it ended: a rest at once, and the count starts again.
            rest.HoldEnded(40.0, rules);
            Assert.AreEqual(0, rest.Goes);
            Assert.IsTrue(rest.Resting(59.99));
            Assert.IsFalse(rest.Resting(60.0));
            Assert.AreEqual(2, rest.Rests);
            // Dials out of range are kept sane: no goes is one go, a negative rest none.
            var odd = new CampFightRules { campGoes = 0, campRestSeconds = -5f };
            var other = new CampRest();
            Assert.IsTrue(other.WentUnder(1.0, odd), "one go is the least");
            Assert.IsFalse(other.Resting(1.0), "no rest at all");
        }

        // ------------------------------------------------------------------ the squads' side

        [Test]
        public void ASquadTurnsOnACreature_OnlyWhileItIsAfterThem_OrHasJustStruckOne()
        {
            var r = new CampFightRules();
            Assert.IsTrue(SquadFoes.TurnsOn(true, -1, true, 20, 46, r), "after them");
            Assert.IsFalse(SquadFoes.TurnsOn(true, -1, false, 20, 46, r), "but only one it can see");
            Assert.IsFalse(SquadFoes.TurnsOn(true, -1, true, 50, 46, r), "within its own range");
            Assert.IsTrue(SquadFoes.TurnsOn(false, 0, true, 20, 46, r), "struck one of them");
            Assert.IsTrue(SquadFoes.TurnsOn(false, r.struckSeconds, true, 20, 46, r));
            Assert.IsFalse(SquadFoes.TurnsOn(false, r.struckSeconds + 0.01, true, 20, 46, r), "and goes back to the player after");
            Assert.IsFalse(SquadFoes.TurnsOn(false, -1, true, 5, 46, r), "a creature minding its own business is let be");
        }

        [Test]
        public void ASoldierThePlayerHurts_AnswersThem_UnlessTheCreatureAfterItIsUponIt()
        {
            var r = new CampFightRules();
            Assert.IsTrue(SquadFoes.AnswersPlayer(0.0, false, 20, r), "hurt by the player: it leaves the creature for them");
            Assert.IsTrue(SquadFoes.AnswersPlayer(r.answerSeconds, true, r.answerUnlessWithin + 0.5, r), "even with the creature after it, while it is not close");
            Assert.IsFalse(SquadFoes.AnswersPlayer(r.answerSeconds + 0.01, false, 20, r), "for a while; then back to the creature, if it still calls for it");
            Assert.IsFalse(SquadFoes.AnswersPlayer(1.0, true, r.answerUnlessWithin, r), "the creature after this very soldier and close: the nearer danger");
            Assert.IsTrue(SquadFoes.AnswersPlayer(1.0, false, 2.0, r), "close, but after a squadmate: it answers");
            Assert.IsFalse(SquadFoes.AnswersPlayer(-1.0, false, 20, r), "never hurt by the player: nothing to answer");
        }

        [Test]
        public void OutOnAWorld_ACampFightHappensOnlyOnTheSolidGroundRoundThePlayer()
        {
            Assert.IsTrue(CampFightRules.InPlay(false, 1000, 90), "the practice range: everywhere");
            Assert.IsTrue(CampFightRules.InPlay(true, 80, 90), "within the solid ground, less its edge (as a soldier's reach for the player)");
            Assert.IsFalse(CampFightRules.InPlay(true, 80.5, 90), "past it, where enemies would stand on nothing and shoot through hills");
            Assert.IsFalse(CampFightRules.InPlay(true, 1, 5), "no solid ground, no fight");
        }

        // ------------------------------------------------------------------ a warning at a soldier, and the player

        [Test]
        public void AWarningAtASoldier_IsTheirs_UntilItsStrikeCouldReachThePlayer_ThenThePlayersUntilItIsOver()
        {
            var aim = new WarningAim();
            Assert.IsTrue(aim.AtPlayer, "nothing yet: the player's, as before");
            aim.Step(WindupStage.Winding, false, false);
            Assert.IsFalse(aim.AtPlayer, "begun at a soldier, with the player out of its way: not on the visor");
            Assert.IsFalse(aim.TurnedOnPlayer);
            aim.Step(WindupStage.Winding, false, false);
            Assert.IsFalse(aim.AtPlayer);
            aim.Step(WindupStage.Aimed, false, true);
            Assert.IsTrue(aim.AtPlayer, "the player stepped where its strike would reach them");
            Assert.IsTrue(aim.TurnedOnPlayer, "told once, as it turns");
            aim.Step(WindupStage.Striking, false, false);
            Assert.IsTrue(aim.AtPlayer, "and the player's until it is over, wherever they go");
            Assert.IsFalse(aim.TurnedOnPlayer, "never told twice");
            aim.Step(WindupStage.None, false, false);
            Assert.IsTrue(aim.AtPlayer, "its end is told where its start was told");
            aim.Step(WindupStage.Winding, false, false);
            Assert.IsFalse(aim.AtPlayer, "a new warning is judged afresh");
            aim.Step(WindupStage.None, false, false);
            aim.Step(WindupStage.Winding, true, false);
            Assert.IsTrue(aim.AtPlayer, "after the player: theirs from the start");
            Assert.IsFalse(aim.TurnedOnPlayer, "told as it begins, as every warning at the player is");
            aim.Step(WindupStage.Aimed, false, false);
            Assert.IsTrue(aim.AtPlayer, "turning to a soldier half way through never takes it off the visor");
        }

        [Test]
        public void WhetherAStrikeAtASoldierCouldReachThePlayer_IsItsOwnReach_WithAMetreToSpare()
        {
            Assert.IsTrue(WarningAim.ClawReaches(2.0, 2.0));
            Assert.IsTrue(WarningAim.ClawReaches(2.0 + WarningAim.Margin, 2.0), "a metre to spare: a half step is no way round the arc");
            Assert.IsFalse(WarningAim.ClawReaches(2.0 + WarningAim.Margin + 0.01, 2.0));
            // A lunge: along its line, and no higher or lower than it reaches.
            Assert.IsTrue(WarningAim.BiteReaches(1.5, 0.0, 1.5, 0.9, 2.2));
            Assert.IsFalse(WarningAim.BiteReaches(1.5 + WarningAim.Margin + 0.1, 0.0, 1.5, 0.9, 2.2), "beyond its lunge");
            Assert.IsFalse(WarningAim.BiteReaches(1.0, 0.9 + WarningAim.Margin + 0.1, 1.5, 0.9, 2.2), "on a ledge over it");
            Assert.IsFalse(WarningAim.BiteReaches(1.0, -2.2 - WarningAim.Margin - 0.1, 1.5, 0.9, 2.2), "down a drop below it");
            // A scream: a cone from its mouth.
            Assert.IsTrue(WarningAim.ConeReaches(0, 0, 10, 16, 0.42), "straight ahead");
            Assert.IsTrue(WarningAim.ConeReaches(Math.Tan(0.42) * 10 + 0.5, 0, 10, 16, 0.42), "a metre of give at its edge");
            Assert.IsFalse(WarningAim.ConeReaches(8, 0, 8, 16, 0.42), "well to the side");
            Assert.IsFalse(WarningAim.ConeReaches(0, 0, -5, 16, 0.42), "behind it");
            Assert.IsFalse(WarningAim.ConeReaches(0, 0, 16 + WarningAim.Margin + 0.1, 16, 0.42), "past its range");
            Assert.IsFalse(WarningAim.ConeReaches(0, 0, 5, 0, 0.42), "one with no drums left reaches nobody");
        }

        [Test]
        public void WhileItCurlsUp_ARollAimedAtASoldier_ThreatensWhatIsInItsLine_AsFarAsItWillRoll()
        {
            var rules = new RollerRules();
            var body = new RollerBody();
            var brain = new RollerBrain(rules, 3);
            Assert.IsFalse(brain.LineReaches(new Vec3d(0, 0, 2)), "not while it walks");
            var senses = new RollerSenses { SeesPlayer = true, Player = new Vec3d(0, 0, 10), Home = Vec3d.Zero };
            for (int i = 0; i < 1200 && brain.Mode != RollerMode.Wind; i++) brain.Think(body, senses, 1.0 / 60.0);
            Assert.AreEqual(RollerMode.Wind, brain.Mode, "it never curled up");
            brain.Think(body, senses, 1.0 / 60.0);
            double side = rules.hitRadius + RollerBrain.InTheWayMargin;
            Assert.IsTrue(brain.LineReaches(new Vec3d(0, 0, 5)), "between it and the one it aims at");
            Assert.IsTrue(brain.LineReaches(new Vec3d(side - 0.1, 0, 5)), "a step off its line is still in its way");
            Assert.IsTrue(brain.LineReaches(new Vec3d(0, 0, 10 + rules.overshoot)), "and past them, as far as it will roll");
            Assert.IsFalse(brain.LineReaches(new Vec3d(0, 0, 10 + rules.overshoot + rules.hitRadius + 0.5)), "beyond where it stops");
            Assert.IsFalse(brain.LineReaches(new Vec3d(side + 0.1, 0, 5)), "off to the side");
            Assert.IsFalse(brain.LineReaches(new Vec3d(0, 0, -rules.hitRadius - 0.5)), "behind it");
            Assert.IsFalse(brain.LineReaches(new Vec3d(0, 4.0, 5)), "well above it");
        }

        [Test]
        public void AKillSomeoneElseFinishes_IsThePlayers_OnlyIfTheyReallyHurtItLately_AndSaysSo()
        {
            Assert.IsTrue(TaskRules.KillIsYours(0f));
            Assert.IsTrue(TaskRules.KillIsYours(TaskRules.AssistSeconds));
            Assert.IsFalse(TaskRules.KillIsYours(TaskRules.AssistSeconds + 0.01f));
            Assert.IsFalse(TaskRules.KillIsYours(-1f), "a hit stamped after now is a stale clock, not a hit");
            Assert.AreEqual(10f, TaskRules.AssistSeconds, "one round, then hiding while a squad finishes it, is not an assist (pass 10's design review)");
            Assert.AreEqual("ASSIST", TaskRules.AssistLabel, "named as what it is, never KILL");
        }
    }
}
