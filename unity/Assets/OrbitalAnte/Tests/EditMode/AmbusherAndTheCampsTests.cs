using System;
using System.Collections.Generic;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Planets;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Ambusher and the camps (Ralph loop pass 15; pass 14's design review, finding 4): it feels a soldier's steps and
    /// shots as it feels the player's, goes for the nearest steps it feels by pass 10's rules, and its jaws and its hold land
    /// on a soldier as on the player. Run on its real brain, the camps' real rules and the real sand of the worlds.
    /// </summary>
    public partial class AmbusherInTheSandTests
    {
        // ------------------------------------------------------------------ its brain, with a soldier in its jaws

        [Test]
        public void ItsBrain_LetsGoWhenTold_SaysWhyEachHoldEnded_AndSaysWhereItsJawsWillClose()
        {
            var rules = new AmbusherRules();
            var someone = new Vec3d(0, 0, 3.0);

            // Told to let go (the piece it held came off): it goes down its hole, and says it was told.
            var body = new AmbusherBody(rules.hp);
            var brain = new AmbusherBrain(rules);
            Assert.AreEqual(AmbusherLetGo.None, brain.LetGoBy);
            Assert.IsFalse(brain.LetGo(), "holding nobody, nothing to let go of");
            Assert.AreEqual(0.55, brain.Think(body, Felt(someone), Dt).JawsAhead, 1e-9, "lying in wait, its jaws are at its mouth");
            AmbusherOrders coil = UntilMode(brain, body, Felt(someone), AmbusherMode.Coil);
            Assert.AreEqual(someone.Z, coil.JawsAhead, 0.05, "rearing, where its jaws will close: on them");
            UntilMode(brain, body, Felt(someone), AmbusherMode.Hold);
            Assert.IsTrue(brain.Holding);
            Assert.AreEqual(AmbusherLetGo.None, brain.LetGoBy, "while it holds");
            Assert.IsTrue(brain.LetGo());
            Assert.AreEqual(AmbusherMode.Withdraw, brain.Mode);
            Assert.AreEqual(AmbusherLetGo.Told, brain.LetGoBy);
            Assert.IsFalse(brain.LetGo(), "once");

            // Its time up.
            brain = new AmbusherBrain(rules);
            UntilMode(brain, body, Felt(someone), AmbusherMode.Hold);
            UntilMode(brain, body, Felt(someone), AmbusherMode.Withdraw);
            Assert.AreEqual(AmbusherLetGo.Time, brain.LetGoBy);

            // Hurt enough by the squad's fire.
            brain = new AmbusherBrain(rules);
            UntilMode(brain, body, Felt(someone), AmbusherMode.Hold);
            brain.Hurt(rules.letGoDamage, body);
            brain.Think(body, Felt(someone), Dt);
            Assert.AreEqual(AmbusherMode.Withdraw, brain.Mode);
            Assert.AreEqual(AmbusherLetGo.Hurt, brain.LetGoBy);

            // A jaw shot off.
            brain = new AmbusherBrain(rules);
            UntilMode(brain, body, Felt(someone), AmbusherMode.Hold);
            body.HitJaw(0, 1000.0, true);
            Assert.IsTrue(brain.Flinch(body));
            Assert.AreEqual(AmbusherLetGo.Hurt, brain.LetGoBy);

            // Taken out of its reach (a soldier dragged clear by nobody, the player on their jets).
            body = new AmbusherBody(rules.hp);
            brain = new AmbusherBrain(rules);
            UntilMode(brain, body, Felt(someone), AmbusherMode.Hold);
            brain.Think(body, Felt(new Vec3d(0, 0, rules.strikeRange + 4.0)), Dt);
            Assert.AreEqual(AmbusherLetGo.Away, brain.LetGoBy);
        }

        [Test]
        public void BackFromASoldier_AWaitItSpentFeelingThem_IsNotCountedAgainstThePlayer()
        {
            // Lying in wait it goes after someone it follows but cannot reach once restSeconds have passed. A wait spent on a
            // soldier is forgotten as it turns back to the player (Calm), as the other creatures keep only the player's own.
            var rules = new AmbusherRules();
            var body = new AmbusherBody(rules.hp);
            var outOfReach = new Vec3d(0, 0, AmbusherBrain.RearRange(rules) + 3.0);
            var calmed = new AmbusherBrain(rules);
            var kept = new AmbusherBrain(rules);
            for (double t = 0; t < rules.restSeconds - 0.5; t += Dt)
            {
                calmed.Think(body, Felt(outOfReach), Dt);
                kept.Think(body, Felt(outOfReach), Dt);
            }
            calmed.Calm();
            for (double t = 0; t < 1.0; t += Dt)
            {
                calmed.Think(body, Felt(outOfReach), Dt);
                kept.Think(body, Felt(outOfReach), Dt);
            }
            Assert.AreEqual(AmbusherMode.Lurk, calmed.Mode, "the wait starts again for the player");
            Assert.AreNotEqual(AmbusherMode.Lurk, kept.Mode, "without it, the soldier's wait would have sent it after the player");
        }

        // ------------------------------------------------------------------ its pay, while it fights a soldier

        [Test]
        public void ItsPay_WhileItFightsASoldier_KeepsWhatWasJudged_AndAPlayerItCannotComeToIsOutAtOnce()
        {
            var rules = new AmbusherRules();
            var reach = new BurrowReach();
            // After the player in its sand, answering them: in reach.
            reach.Step(true, true, true, true, false, false, 3.0, 0.0, 0.0, rules.strikeRange, AmbusherBrain.TooHigh, Dt);
            Assert.IsTrue(reach.InReach);
            // It turns on a soldier: while the player stands where it could come up and strike them, what was judged is kept.
            reach.Busy(false, 6.0, 0.0, AmbusherBrain.TooHigh, 0.5);
            Assert.IsTrue(reach.InReach);
            // The player climbs onto the rock off its sand, or onto something over it: out of its reach at once, with no
            // kept seconds counted (it is after the soldier, so it is never kept from the player).
            reach.Busy(true, 6.0, 0.0, AmbusherBrain.TooHigh, 0.5);
            Assert.IsFalse(reach.InReach, "a kill from there beside its fight with a squad pays nothing");
            Assert.AreEqual(0.0, reach.KeptFor, 1e-9);
            // Or stands higher above it than it could tunnel up and strike.
            reach.Busy(false, 2.0, 3.0, AmbusherBrain.TooHigh, 0.5);
            Assert.IsFalse(reach.InReach);
            // Back after the player, in its sand again: judged afresh.
            reach.Step(true, true, true, true, false, false, 3.0, 0.0, 0.0, rules.strikeRange, AmbusherBrain.TooHigh, Dt);
            Assert.IsTrue(reach.InReach);
        }

        // ------------------------------------------------------------------ on the real sand, with a soldier

        /// <summary>
        /// Soldiers walking into its sand on the real worlds (a squad sent to look for the player walks in at this pace,
        /// <c>MannequinConfig.walkSpeed</c>), from every side, wherever the sand round the burrow ends: it feels their steps
        /// exactly as far as it follows the player walking, tunnels to them under its sand and never out of it, comes up where
        /// they are going, and takes most of them: holds them, hauls them to its hole, chews the shin it holds until it comes
        /// off (on the third beat) and lets go. Some walk on out of its sand before it can come up in their way.
        /// </summary>
        [Test]
        public void SoldiersWalkingIntoItsSand_AreFeltAsFarAsThePlayerWalking_TunnelledTo_AndHeldUntilTheShinItHoldsComesOff()
        {
            var rules = new LandFieldRules();
            int walked = 0, taken = 0, worlds = 0, laterOffTheSand = 0;
            var seen = new HashSet<string>();
            foreach (Site site in Sites(rules, 8, 0.0))
            {
                if (seen.Add(site.World)) worlds++;
                foreach (double aside in new[] { 1.5, 3.5 })
                {
                    for (int k = 0; k < 8; k++)
                    {
                        site.Bearing = k * Math.PI / 4 + site.Seed % 7 * 0.1;
                        var worm = new CampWorm(site, aside);
                        worm.Settle(3.0);
                        worm.SoldierWalks(-30.0, SoldierWalk);
                        worm.RunUntil(40.0, w => w.LetGoOf > 0);
                        walked++;
                        string where = site + " way " + k + " aside " + aside + ": " + worm.Story();
                        Assert.IsFalse(worm.LeftTheSand, where + ": it went out of its sand");
                        Assert.Greater(worm.FeltFrom, 0.0, where + ": it went for the soldier");
                        Assert.LessOrEqual(worm.FeltFrom, worm.WalkFollowedFrom, where + ": never further than it follows the player walking");
                        // As soon as a look falls within it where it could come up and strike them: on the rock beside its sand
                        // further than it rears from, they are not felt yet (Ambusher.CanComeTo).
                        Assert.AreEqual(worm.ReachableFrom, worm.FeltFrom, 1e-9, where + ": at the first look that could pick them out");
                        if (worm.FeltFrom < worm.WalkFollowedFrom - SoldierWalk * (CampLook + Dt) - 0.05) laterOffTheSand++;
                        if (worm.HeldAt < 0.0)
                        {
                            TestContext.Out.WriteLine("walked on: " + where);
                            continue;
                        }
                        taken++;
                        Assert.AreEqual(1, worm.LetGoOf, where + ": it let go of them");
                        Assert.AreEqual(3, worm.Beats, where + ": the shin came off on the third beat");
                        Assert.AreEqual(AmbusherLetGo.Told, worm.Brain.LetGoBy, where + ": let go when the piece it held came off");
                        // Hauled in to the mouth of its hole (AmbusherRules.holdAt), never pushed away from it.
                        if (worm.HeldFrom > worm.Rules.holdAt + 0.5) Assert.Less(worm.HeldTo, worm.HeldFrom - 0.5, where + ": dragged toward its hole");
                        Assert.LessOrEqual(worm.HeldTo, Math.Max(worm.HeldFrom, worm.Rules.holdAt) + 1e-6, where);
                    }
                }
            }
            TestContext.Out.WriteLine($"{taken} of {walked} soldiers taken, on {worlds} worlds; {laterOffTheSand} felt later than it follows the player walking, walking in over ground it cannot come to");
            Assert.GreaterOrEqual(worlds, 3, "burrows were found on the real worlds with sand");
            Assert.GreaterOrEqual(taken * 4, walked * 3, "most soldiers who walk into its sand are taken");
        }

        /// <summary>
        /// Soldiers who answer it as pass 10's soldiers answer every creature once it is up and after them (stand and shoot it;
        /// step back once within 4.5 m, then stand and shoot again), every round of theirs hitting it while it is out of the
        /// ground: it comes up 3.2 m short of someone standing still (<see cref="AmbusherRules.ambushOff"/>), they step back
        /// past where it rears from (<see cref="AmbusherBrain.RearRange"/>), and each hit while it waits or rises makes it duck
        /// and come up nearer (<see cref="AmbusherBrain.Hurt"/>). It keeps after them under its sand and never out of it, and
        /// lets go of one who steps off it; no fight goes on and on. In the model it takes none of them, and a lone soldier's
        /// rounds kill it within a minute (Ralph loop pass 15's finding: an ambusher, it takes soldiers who walk into its sand
        /// unaware, as it takes such a player, and loses to those who keep their distance and shoot, as it loses to such a
        /// player; whether that reads well in a squad's fight is for the Deck, whose playtest log counts its holds on soldiers).
        /// </summary>
        [Test]
        public void SoldiersWhoStepBackAndShoot_KeepOutOfItsReach_AndItKeepsAfterThemInItsSand_UntilTheyKillItOrLeaveIt()
        {
            var rules = new LandFieldRules();
            int walked = 0, taken = 0, backOffs = 0, killed = 0, hits = 0, leftIt = 0, gaveUp = 0;
            foreach (Site site in Sites(rules, 8, 0.0))
            {
                for (int k = 0; k < 8; k++)
                {
                    site.Bearing = k * Math.PI / 4 + site.Seed % 7 * 0.1;
                    var worm = new CampWorm(site, 2.5) { SoldierAnswers = true };
                    worm.Settle(3.0);
                    worm.SoldierWalks(-30.0, SoldierWalk);
                    worm.RunUntil(60.0, w => w.HeldAt >= 0.0 || w.Killed || w.GaveUp);
                    walked++;
                    backOffs += worm.BackOffs;
                    hits += worm.Hits;
                    string where = site + " way " + k + ": " + worm.Story() + ", stepped back " + worm.BackOffs + ", hit " + worm.Hits
                                   + (worm.Killed ? ", killed" : "") + (worm.GaveUp ? ", gave them up" : "");
                    TestContext.Out.WriteLine(where);
                    Assert.IsFalse(worm.LeftTheSand, where + ": never out of its sand");
                    Assert.Greater(worm.FeltFrom, 0.0, where + ": it went for them");
                    if (worm.HeldAt >= 0.0) taken++;
                    else if (worm.Killed) killed++;
                    else if (worm.GaveUp) gaveUp++;
                    else
                    {
                        // None of these: they stepped where it could never come up and strike them, and it let them go.
                        Assert.IsFalse(worm.AfterTheSoldier, where + ": a fight that ends no other way ends with it no longer after them");
                        leftIt++;
                    }
                }
            }
            TestContext.Out.WriteLine($"{taken} of {walked} taken, {killed} killed, {gaveUp} given up after its goes took nobody, {leftIt} stepped off its sand and were let go; "
                                      + $"{backOffs} steps back, {hits} hits");
            Assert.AreEqual(walked, taken + killed + gaveUp + leftIt);
            Assert.AreEqual(0, leftIt + taken + killed + gaveUp - walked);
        }

        /// <summary>
        /// A soldier standing still in its sand is as silent as the player standing still: never felt but right at the mouth
        /// of its hole, and it never comes for them. Once they fire (at the player, at anything) it feels the shot as far as
        /// the player's, goes for them and takes them.
        /// </summary>
        [Test]
        public void ASoldierStandingStill_IsNeverFelt_ButOnceTheyFire_ItComesForThem()
        {
            var rules = new LandFieldRules();
            int tried = 0;
            foreach (Site site in Sites(rules, 4, 10.0))
            {
                var worm = new CampWorm(site);
                worm.Settle(3.0);
                worm.SoldierStands(6.0);
                worm.Run(12.0);
                string where = site + " " + worm.Story();
                Assert.AreEqual(-1.0, worm.FeltFrom, where + ": a soldier keeping still is never felt");
                Assert.AreEqual(-1.0, worm.StruckAt, where);
                worm.SoldierFiresEvery(0.6);
                bool taken = worm.RunUntil(20.0, w => w.HeldAt >= 0.0);
                where = site + " " + worm.Story();
                TestContext.Out.WriteLine(where);
                Assert.Greater(worm.FeltFrom, 0.0, where + ": the shot is felt");
                Assert.IsTrue(taken, where + ": and it comes for them");
                tried++;
            }
            Assert.GreaterOrEqual(tried, 2);
        }

        /// <summary>
        /// The nearest steps win, as the Blind stalker's nearest sound (pass 13): a squad walking into its sand just after the
        /// player stopped still a few metres from its hole lures it off the player (the playtest log counts it as a lure); the
        /// player walking in its sand keeps it on them unless a soldier is <see cref="CampFightRules.nearerBy"/> nearer.
        /// </summary>
        [Test]
        public void TheNearestStepsWin_ASquadWalkingIn_LuresItOffAPlayerKeepingStill_ButNotOffOneWalkingNearer()
        {
            var rules = new LandFieldRules();
            int tried = 0;
            foreach (Site site in Sites(rules, 4, 10.0))
            {
                // The player walks up in its sand to 5 m from its hole and stops still; a soldier walks in.
                var worm = new CampWorm(site);
                worm.Settle(3.0);
                worm.PlayerAt(5.0, still: false);
                worm.Run(1.0);
                worm.PlayerKeepsStill();
                worm.SoldierWalks(-30.0, SoldierWalk);
                worm.RunUntil(20.0, w => w.FeltFrom > 0.0);
                string where = site + " " + worm.Story();
                Assert.Greater(worm.FeltFrom, 0.0, where + ": the walking soldier, not the player keeping still");
                Assert.IsTrue(worm.Lured, where + ": a lure: the player was in its feel a moment ago");

                // The player walking in its sand, 5 m off: it keeps to them while the soldier is no nearer by nearerBy.
                worm = new CampWorm(site);
                worm.PlayerAt(5.0, still: false);
                worm.Settle(3.0);
                worm.SoldierWalks(-30.0, SoldierWalk);
                worm.RunUntil(30.0, w => w.SoldierAcross < 5.0 - new CampFightRules().nearerBy);
                where = site + " " + worm.Story();
                Assert.AreEqual(-1.0, worm.FeltFrom, where + ": the player walking nearer keeps it");
                tried++;
            }
            Assert.GreaterOrEqual(tried, 2);
        }

        /// <summary>
        /// It goes only after a soldier it could come up and strike (Ralph loop pass 15, <c>Ambusher.CanComeTo</c>): one firing
        /// from the rock beside its sand, further from its sand than it rears from, is loud enough to be felt and is never gone
        /// after (it stays at the mouth of its hole), so a squad there is never drawn into a fight it could only lose; one firing
        /// from the rock just past the end of its sand is gone after, under its sand and never out of it, and struck from its edge.
        /// </summary>
        [Test]
        public void ASoldierFiringFromWhereItCouldNeverComeUp_IsNeverGoneAfter_ButOneJustOffItsSandIs()
        {
            var rules = new LandFieldRules();
            int tried = 0, struck = 0;
            foreach ((Site site, double near, double far) in EdgeSites(rules, 8))
            {
                var worm = new CampWorm(site, 0.0);
                worm.Settle(3.0);
                worm.SoldierStands(far);
                worm.SoldierFiresEvery(0.6);
                string where = $"{site} far {far:0.0} m";
                Assert.IsTrue(worm.SoldiersShotLoudEnough, where + ": their shot is loud enough to be felt there");
                worm.Run(20.0);
                where += ": " + worm.Story();
                TestContext.Out.WriteLine(where);
                Assert.AreEqual(-1.0, worm.FeltFrom, where + ": never gone after");
                Assert.Greater(worm.OutOfReachLooks, 0, where + ": loud enough, but where it could never come up and strike them");
                Assert.Less(worm.X * worm.X + worm.Z * worm.Z, 0.01, where + ": it stays at its hole");

                worm = new CampWorm(site, 0.0);
                worm.Settle(3.0);
                worm.SoldierStands(near);
                worm.SoldierFiresEvery(0.6);
                bool hit = worm.RunUntil(30.0, w => w.StruckAt >= 0.0);
                where = $"{site} near {near:0.0} m: {worm.Story()}";
                TestContext.Out.WriteLine(where);
                Assert.Greater(worm.FeltFrom, 0.0, where + ": gone after");
                Assert.IsFalse(worm.LeftTheSand, where + ": never out of its sand");
                if (hit) struck++;
                tried++;
            }
            TestContext.Out.WriteLine($"{struck} of {tried} soldiers just off its sand struck from its edge");
            Assert.GreaterOrEqual(tried, 4, "burrows with an edge to their sand were found");
            Assert.GreaterOrEqual(struck * 2, tried, "most soldiers just off its sand are struck from its edge");
        }

        /// <summary>
        /// Pass 15's Deck review: judging a soldier's place costs the sand's sums, one look under their feet on its sand and at
        /// most <see cref="BurrowGround.MostLooks"/> off it, and a limit on the looks stops the sums short and says so, so a
        /// caller that shares looks between worms a frame (<c>Ambusher.LooksAFrame</c>) never keeps an answer it is not sure of.
        /// On the real sand: the answer with every look is the answer the sums always gave.
        /// </summary>
        [Test]
        public void TheSandsSums_AreOneLookOnItsSand_AtMostThirtyThreeOffIt_AndALimitStopsThemShort_Unsure()
        {
            var rules = new LandFieldRules();
            var worm = new AmbusherRules();
            double rear = AmbusherBrain.RearRange(worm);
            Assert.AreEqual(1 + 2 * BurrowGround.LooksARing, BurrowGround.MostLooks);
            Assert.AreEqual(33, BurrowGround.MostLooks);
            int sites = 0;
            foreach ((Site site, double near, double far) in EdgeSites(rules, 6))
            {
                sites++;
                string where = site.ToString();
                // On its sand: one look, sure, whatever the limit.
                site.Along(0.5, 0.0, out double ox, out double oz);
                Vec3d on = site.Direction(ox, oz) * site.LocalRadius;
                Assert.IsTrue(site.Ground.SandWithin(on, rear, BurrowGround.MostLooks, out int looks, out bool sure), where);
                Assert.AreEqual(1, looks, where + ": one look on its sand");
                Assert.IsTrue(sure);
                Assert.IsTrue(site.Ground.SandWithin(on, rear, 1, out looks, out sure), where + ": a limit of one still judges someone on its sand");
                Assert.IsTrue(sure);

                // Off it, with none of its sand within its rear range: every look, sure; a limit stops the sums short, unsure.
                site.Along(far, 0.0, out double fx, out double fz);
                Vec3d off = site.Direction(fx, fz) * site.LocalRadius;
                Assert.IsFalse(site.Ground.SandWithin(off, rear, BurrowGround.MostLooks, out looks, out sure), where);
                Assert.AreEqual(BurrowGround.MostLooks, looks, where + ": all thirty-three");
                Assert.IsTrue(sure, where + ": with every look, sure");
                foreach (int limit in new[] { 1, 2, 10, 32 })
                {
                    Assert.IsFalse(site.Ground.SandWithin(off, rear, limit, out looks, out sure), where + " limit " + limit);
                    Assert.AreEqual(limit, looks, where + ": stopped at the limit");
                    Assert.IsFalse(sure, where + ": stopped short, unsure");
                }
                Assert.IsTrue(site.Ground.CannotCome(off, far, worm.roamRadius, rear, 1, out looks, out sure));
                Assert.IsFalse(sure, "an unsure 'cannot come' is said to be unsure");

                // Just off it, with its sand on a ring: more than one look, sure, and exactly that many looks are enough.
                site.Along(near, 0.0, out double nx, out double nz);
                Vec3d just = site.Direction(nx, nz) * site.LocalRadius;
                Assert.IsTrue(site.Ground.SandWithin(just, rear, BurrowGround.MostLooks, out int found, out sure), where);
                Assert.Greater(found, 1, where + ": found on a ring");
                Assert.IsTrue(sure);
                Assert.IsTrue(site.Ground.SandWithin(just, rear, found, out looks, out sure), where + ": as many looks as it took are enough");
                Assert.AreEqual(found, looks);
                Assert.IsTrue(sure);
                Assert.IsFalse(site.Ground.SandWithin(just, rear, found - 1, out _, out sure), where + ": one fewer is not");
                Assert.IsFalse(sure);

                // Beyond where it ever goes: no looks at all.
                Assert.IsTrue(site.Ground.CannotCome(on, worm.roamRadius + rear + 0.1, worm.roamRadius, rear, BurrowGround.MostLooks, out looks, out sure));
                Assert.AreEqual(0, looks);
                Assert.IsTrue(sure);

                // Everywhere round the burrow, the answer with every look is the sums' plain answer.
                for (double x = -30.0; x <= 30.0; x += 2.5)
                {
                    for (double z = -30.0; z <= 30.0; z += 2.5)
                    {
                        Vec3d feet = site.Direction(x, z) * site.LocalRadius;
                        Assert.AreEqual(site.Ground.SandWithin(feet, rear), site.Ground.SandWithin(feet, rear, BurrowGround.MostLooks, out looks, out sure), where);
                        Assert.IsTrue(sure);
                        Assert.That(looks, Is.InRange(1, BurrowGround.MostLooks));
                    }
                }
            }
            Assert.GreaterOrEqual(sites, 4, "burrows with an edge to their sand were found");
        }

        /// <summary>
        /// Pass 14's design review, the shared cap of two: in the game a worm lying in wait after nobody gives its place among
        /// the land creatures awake to a lived-in haunt nearer the player (<see cref="LandField.GivesWay"/>), asked only when
        /// the places are full, and only once a worm there is idle, so a full slot with nobody to give way costs nothing more.
        /// </summary>
        [Test]
        public void TheGame_GivesAWormsPlaceToAHauntNearer_OnlyWhileItLiesInWaitAfterNobody()
        {
            string land = Read("Creatures", "LandCreatures.cs");
            string think = Body(land, "void Think()");
            int idle = think.IndexOf("if (full && !AnyIdle(body)) return;", Ordinal), loop = think.IndexOf("for (int h = 0; h < w.Haunts.Count; h++)", Ordinal);
            Assert.Greater(idle, 0, "a full slot asks first whether any worm there lies in wait");
            Assert.Greater(loop, idle, "before it looks through the haunts");
            int giveWay = think.IndexOf("int idle = GiveWay(body, here, at, Mathf.Sqrt(nearest), rules);", Ordinal);
            int putAway = think.IndexOf("PutAway(idle);", Ordinal), wake = think.IndexOf("Wake(w, surface, body, best);", Ordinal);
            Assert.Greater(giveWay, loop, "measured against the nearest haunt to wake");
            Assert.Greater(putAway, giveWay);
            Assert.Greater(wake, putAway, "its place is free before the nearer haunt is woken");
            string give = Body(land, "int GiveWay(");
            StringAssert.Contains("!(l.Who is Ambusher worm) || worm == null || !worm.Idle", give, "only a worm lying in wait after nobody");
            StringAssert.Contains("LandField.GivesWay(rules, distance, nearer, fromLook, outOfSight)", give);
            StringAssert.Contains("LandField.OutOfSightFor(view != null ? LandField.CornerAngle(view.fieldOfView, view.aspect) : 0.0)", give,
                                  "out of sight on the screen they have, the rover's widening too (the design review)");
            StringAssert.Contains("Vector3.Angle(eye.forward, its - eye.position)", give, "measured from where the player looks");
            StringAssert.Contains("was.Awake[l.Haunt] = false;", Body(land, "void PutAway("), "woken again when the player comes back near it");

            string worm = Read("Creatures", "Ambusher.cs");
            string idleWhen = LineWith(worm, "public bool Idle =>");
            StringAssert.Contains("Brain.Mode == AmbusherMode.Lurk && !_felt && _camp.Person == null && _held == null", idleWhen,
                                  "waiting at its hole, feeling nobody, after no soldier, holding nobody");
            StringAssert.Contains("&& !_hurtSinceWoke", idleWhen, "never hurt since it woke (the design review: put away hurt, it would come back whole)");
            string hit = Body(worm, "public HitOutcome TakeHit(");
            Assert.Greater(hit.IndexOf("_hurtSinceWoke = true;", Ordinal), hit.IndexOf("Brain.Buried", Ordinal), "only a hit that reached it");
            StringAssert.DoesNotContain("_hurtSinceWoke = false", worm, "nothing clears it while it lives");
        }

        // ------------------------------------------------------------------ the harness

        /// <summary>How fast a soldier walks (<c>MannequinConfig.walkSpeed</c>; a squad sent to look walks in at it).</summary>
        const double SoldierWalk = 2.0;
        /// <summary>How often its camp side looks about it for soldiers (<c>CampSide.LookEvery</c>).</summary>
        const double CampLook = 0.25;
        /// <summary>A soldier's shin (<c>MannequinConfig.shinHp</c>, held to this by <c>CampFightWiringTests</c>).</summary>
        const double ShinHp = 50.0;
        /// <summary>What a soldier's rifle round does to it: <see cref="CampFightRules.soldierShotShare"/> of the rifle's torso damage (<c>WeaponData.torsoDamage</c> 34).</summary>
        static readonly double SoldierShot = new CampFightRules().soldierShotShare * 34.0;

        /// <summary>A burrow on a real world, and a straight way through it (passing <see cref="Aside"/> from its hole) with sand all along it near the hole.</summary>
        sealed class Site
        {
            public string World;
            public int Seed;
            public PlanetTerrain Terrain;
            public BurrowGround Ground;
            public Vec3d Burrow, East, North;
            public double LocalRadius, Bearing;

            public Vec3d Direction(double x, double z) => (Burrow + (East * x + North * z) * (1.0 / LocalRadius)).Normalized;
            public bool Sandy(double x, double z) => Ground.Sandy(Direction(x, z));
            /// <summary>A place this far along the way, and this far to its side.</summary>
            public void Along(double along, double aside, out double x, out double z)
            {
                double c = Math.Cos(Bearing), s = Math.Sin(Bearing);
                x = c * along - s * aside;
                z = s * along + c * aside;
            }
            public override string ToString() => World + " " + Seed;
        }

        /// <summary>The soldier's way passes this far from the hole (metres): never straight over it.</summary>
        const double Aside = 1.5;

        /// <summary>
        /// Burrows on the real worlds with sand all along a way through them for <paramref name="sandFor"/> metres either side
        /// (0: any way, the first).
        /// </summary>
        static IEnumerable<Site> Sites(LandFieldRules rules, int most, double sandFor)
        {
            int found = 0, each = Math.Max(1, (most + SandWorlds.Length - 1) / SandWorlds.Length);
            foreach (string id in SandWorlds)
            {
                int here = 0;
                foreach (int seed in Seeds)
                {
                    if (here >= each) break;
                    PlanetTerrain terrain = Terrain(id, seed);
                    var ground = new BurrowGround(terrain, rules.sandAtLeast);
                    foreach (LandHaunt burrow in BurrowField.Find(rules, new SeededRandom(seed), terrain, Vec3d.Zero, null, null))
                    {
                        Vec3d d = burrow.Direction;
                        Vec3d east = Vec3d.Cross(Math.Abs(d.Y) < 0.9 ? Vec3d.Up : Vec3d.Right, d).Normalized, north = Vec3d.Cross(d, east);
                        var site = new Site { World = id, Seed = seed, Terrain = terrain, Ground = ground, Burrow = d, East = east, North = north,
                                              LocalRadius = terrain.Radius + terrain.Height(d), Bearing = double.NaN };
                        for (int k = 0; k < 16 && double.IsNaN(site.Bearing); k++)
                        {
                            site.Bearing = k * Math.PI / 8;
                            for (double s = -sandFor; s <= sandFor && sandFor > 0.0; s += 0.5)
                            {
                                site.Along(s, Aside, out double x, out double z);
                                if (site.Sandy(x, z)) continue;
                                site.Bearing = double.NaN;
                                break;
                            }
                        }
                        if (double.IsNaN(site.Bearing)) continue;
                        yield return site;
                        if (++found >= most) yield break;
                        if (++here >= each) break;
                    }
                }
            }
        }

        /// <summary>
        /// Burrows whose sand ends along a straight way out from the hole, within where it roams, with a place further along
        /// that way where none of its sand is within its rear range of the feet but which is within where it roams and rears
        /// from (far), and a place on the rock 1.5 m past the end of the sand (near). One way a burrow.
        /// </summary>
        static IEnumerable<(Site site, double near, double far)> EdgeSites(LandFieldRules rules, int most)
        {
            var worm = new AmbusherRules();
            double rear = AmbusherBrain.RearRange(worm), furthest = worm.roamRadius + rear - 1.0;
            int found = 0;
            foreach (string id in SandWorlds)
            {
                foreach (int seed in Seeds)
                {
                    PlanetTerrain terrain = Terrain(id, seed);
                    var ground = new BurrowGround(terrain, rules.sandAtLeast);
                    foreach (LandHaunt burrow in BurrowField.Find(rules, new SeededRandom(seed), terrain, Vec3d.Zero, null, null))
                    {
                        Vec3d d = burrow.Direction;
                        Vec3d east = Vec3d.Cross(Math.Abs(d.Y) < 0.9 ? Vec3d.Up : Vec3d.Right, d).Normalized, north = Vec3d.Cross(d, east);
                        var site = new Site { World = id, Seed = seed, Terrain = terrain, Ground = ground, Burrow = d, East = east, North = north,
                                              LocalRadius = terrain.Radius + terrain.Height(d) };
                        for (int k = 0; k < 16; k++)
                        {
                            site.Bearing = k * Math.PI / 8;
                            double edge = -1.0;
                            for (double s = 0.0; s < furthest - rear; s += 0.25)
                            {
                                site.Along(s, 0.0, out double x, out double z);
                                if (site.Sandy(x, z)) continue;
                                edge = s;
                                break;
                            }
                            if (edge < 0.0) continue;
                            double near = edge + 1.5;
                            site.Along(near, 0.0, out double nx, out double nz);
                            if (site.Sandy(nx, nz) || !ground.SandWithin(site.Direction(nx, nz) * site.LocalRadius, rear)) continue;
                            double far = -1.0;
                            for (double s = near; s <= furthest; s += 0.25)
                            {
                                site.Along(s, 0.0, out double x, out double z);
                                if (ground.SandWithin(site.Direction(x, z) * site.LocalRadius, rear)) continue;
                                far = s;
                                break;
                            }
                            if (far < 0.0) continue;
                            yield return (site, near, far);
                            if (++found >= most) yield break;
                            break;
                        }
                    }
                }
            }
        }

        static AmbusherSenses Felt(Vec3d at) => new AmbusherSenses { Hostile = true, Player = at, Noise = 1.0, ClearLine = true, ClearAbove = true };

        static AmbusherOrders UntilMode(AmbusherBrain brain, AmbusherBody body, AmbusherSenses senses, AmbusherMode mode)
        {
            for (double t = 0; t < 20.0; t += Dt)
            {
                AmbusherOrders orders = brain.Think(body, senses, Dt);
                if (orders.Mode == mode) return orders;
            }
            Assert.Fail("never came to " + mode);
            return default;
        }

        /// <summary>
        /// The worm on a world's real sand with one of the camps' soldiers about (and the player, when placed), run as the game
        /// runs it (<c>Ambusher.Update</c>): its camp side feels with a <see cref="CampEar"/> set as the game sets it, looks
        /// four times a second, picks whom it is after by pass 10's <see cref="Quarry"/>, and while that is the soldier its
        /// brain's senses are theirs. A step under the ground out of the sand is refused. A soldier its jaws close on is held
        /// by the shin (<see cref="CampFightRules.jaws"/>), dragged by its pull and chewed each beat
        /// (<see cref="CampFightRules.chew"/>, the shin's own hit points), and let go of when it comes off.
        /// </summary>
        sealed class CampWorm
        {
            public readonly AmbusherRules Rules = new AmbusherRules();
            public readonly AmbusherBody Body;
            public readonly AmbusherBrain Brain;
            readonly CampFightRules _camp = new CampFightRules();
            readonly CampEar _ear;
            readonly Quarry _quarry = new Quarry();
            readonly Site _site;
            readonly Spacewalk.StanceRules _stances = new Spacewalk.StanceRules();
            public double X, Z, Heading, Time;
            public bool Refused, LeftTheSand;
            public readonly List<AmbusherMode> Modes = new List<AmbusherMode> { AmbusherMode.Under };

            // The soldier.
            bool _soldier;
            double _sx, _sz, _vx, _vz, _lastShot = -1000.0, _fireEvery;
            bool _held, _legOff;
            double _shin;
            /// <summary>Its rest from the camps, as <c>Ambusher</c> keeps one (<see cref="CampRest"/>).</summary>
            readonly CampRest _rest = new CampRest();
            /// <summary>It gave the camps up for a while after its goes at the soldier took nobody.</summary>
            public bool GaveUp;
            // The player.
            bool _player, _playerStill;
            double _px, _pz;

            // The camp side's look.
            double _nextLook, _personHeardAt = -1000.0, _playerSensedAt = -1000.0;
            bool _currentValid, _seesPerson, _nearest;
            double _nearestDistance = double.MaxValue;

            /// <summary>How far the soldier was when it first went for them (-1: never).</summary>
            public double FeltFrom = -1.0;
            /// <summary>How far the soldier was at the first look that could pick them out: loud enough, and where it could come to them (-1: never).</summary>
            public double ReachableFrom = -1.0;
            /// <summary>Looks at which the soldier was loud enough to be felt but stood where it could never come up and strike them.</summary>
            public int OutOfReachLooks;
            /// <summary>Shots of the soldier's that hit it while it was out of the ground, and whether they killed it.</summary>
            public int Hits;
            public bool Killed;
            public double StruckAt = -1.0, HeldAt = -1.0, HeldFrom, HeldTo = double.MaxValue;
            public int Beats, LetGoOf;
            public bool Lured;
            /// <summary>How far its brain follows the player walking (metres): the soldier walking must be felt no further.</summary>
            public double WalkFollowedFrom => AmbusherBrain.HuntRange(Rules, Body, _stances.walkHeard);

            readonly double _aside;

            public CampWorm(Site site, double aside = Aside)
            {
                _site = site;
                _aside = aside;
                Body = new AmbusherBody(Rules.hp);
                Brain = new AmbusherBrain(Rules);
                Brain.StartUnder();
                _ear = new CampEar
                {
                    Feet = true, Hearing = Rules.huntRange * Body.FeelShare, SoldierNoise = _stances.walkHeard, ShotNoise = _stances.shotHeard,
                    LoudFor = _stances.shotLoudFor, Memory = AmbusherBrain.LoseAfter, Close = Rules.closeRange,
                };
            }

            public void SoldierWalks(double from, double pace)
            {
                _soldier = true;
                _site.Along(from, _aside, out _sx, out _sz);
                _vx = Math.Cos(_site.Bearing) * pace;
                _vz = Math.Sin(_site.Bearing) * pace;
            }

            public void SoldierStands(double along)
            {
                _soldier = true;
                _site.Along(along, _aside, out _sx, out _sz);
                _vx = _vz = 0.0;
            }

            public void SoldierFiresEvery(double seconds) => _fireEvery = seconds;

            /// <summary>
            /// The soldier answers it as soldiers do (<c>MannequinCombat.ThinkBeast</c>): once it is out of the ground and after
            /// them, they stop and shoot it, and within 4.5 m step back from it for 1.1 s (turning round first, so about 1.5 m),
            /// then stand and shoot at least 2.5 s before stepping back again.
            /// </summary>
            public bool SoldierAnswers;
            double _backOffUntil = -1000.0, _nextBackOff = -1000.0, _backX, _backZ, _backFrom;
            public int BackOffs;

            public void PlayerKeepsStill() => _playerStill = true;

            public void PlayerAt(double along, bool still)
            {
                _player = true;
                _playerStill = still;
                _site.Along(along, -Aside, out _px, out _pz);
            }

            public double SoldierAcross => Math.Sqrt((_sx - X) * (_sx - X) + (_sz - Z) * (_sz - Z));
            double PlayerAcross => Math.Sqrt((_px - X) * (_px - X) + (_pz - Z) * (_pz - Z));
            bool Walking => _soldier && !_held && _vx * _vx + _vz * _vz > 0.4 * 0.4;
            /// <summary><c>MannequinCombat.Gait</c>: off their feet for good once the shin is off, else walking or still.</summary>
            Gait SoldierGait => _legOff ? Gait.Down : Walking ? Gait.Walking : Gait.Still;
            bool AfterSoldier => _quarry.Kind == QuarryKind.Person;

            /// <summary>Nobody about yet: it settles under its burrow as a world wakes it.</summary>
            public void Settle(double seconds)
            {
                bool soldier = _soldier, player = _player;
                _soldier = _player = false;
                Run(seconds);
                _soldier = soldier;
                _player = player;
            }

            public void Run(double seconds) => RunUntil(seconds, _ => false);

            public bool RunUntil(double seconds, Func<CampWorm, bool> done)
            {
                for (double t = 0; t < seconds; t += Dt)
                {
                    Step(Dt);
                    if (done(this)) return true;
                }
                return false;
            }

            Vec3d Local(double x, double z)
            {
                double dx = x - X, dz = z - Z, s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(dx * c - dz * s, 0, dx * s + dz * c);
            }

            Vec3d LocalWay(double x, double z)
            {
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(x * c - z * s, 0, x * s + z * c);
            }

            void Step(double dt)
            {
                if (_soldier && !_held && SoldierAnswers && AfterSoldier && !Brain.Buried)
                {
                    // It is up and after them: they stop, and fight it.
                    double ax = _sx - X, az = _sz - Z, apart = Math.Sqrt(ax * ax + az * az);
                    if (Time >= _nextBackOff && apart < 4.5 && apart > 0.1)
                    {
                        _backOffUntil = Time + 1.1;
                        _nextBackOff = Time + 1.1 + 2.5;
                        _backX = ax / apart;
                        _backZ = az / apart;
                        _backFrom = Time;
                        BackOffs++;
                    }
                    double pace = Time < _backOffUntil ? (Time - _backFrom < 0.5 ? 0.5 : SoldierWalk) : 0.0;
                    _vx = _backX * pace;
                    _vz = _backZ * pace;
                    if (Time >= _backOffUntil) _vx = _vz = 0.0;
                    _fireEvery = 0.35;
                }
                bool fired = false;
                if (_soldier && !_held)
                {
                    _sx += _vx * dt;
                    _sz += _vz * dt;
                    if (_fireEvery > 0.0 && Time - _lastShot >= _fireEvery)
                    {
                        _lastShot = Time;
                        fired = true;
                    }
                }
                // A soldier fighting it hits it while it is out of the ground (Ambusher.TakeHit refuses hits under the ground
                // and until its head is out): a soldier's share of a rifle's torso damage on a length behind its head, and its
                // brain hurt, so it ducks under and comes up nearer them (AmbusherBrain.Hurt).
                if (fired && SoldierAnswers && AfterSoldier && Body.Alive && Showing)
                {
                    Hits++;
                    AmbusherHit hit = Body.HitSeg(1, SoldierShot);
                    if (hit.Killed) Killed = true;
                    else Brain.Hurt(SoldierShot, Body);
                }
                double since = Time - _lastShot;
                Gait walking = SoldierGait;
                double across = SoldierAcross;

                // Its camp side (CampSide.Think with an ear): looks four times a second; between looks a soldier picked out
                // is kept only while still felt; resting from the camps, it feels none of them.
                bool striking = Brain.Answering || _held;
                if (_rest.Resting(Time))
                {
                    _currentValid = _seesPerson = _nearest = false;
                    _nearestDistance = double.MaxValue;
                }
                else if (Time >= _nextLook)
                {
                    _nextLook = Time + CampLook;
                    // Felt only where it could come up and strike them (Ambusher.CanComeTo, CampSide.HeardIn).
                    bool loud = _soldier && _ear.InEarshot(across, since, walking);
                    bool heard = loud && SoldierInReach();
                    if (loud && !heard) OutOfReachLooks++;
                    if (AfterSoldier && heard) _personHeardAt = Time;
                    _currentValid = AfterSoldier && _ear.StillAfter(heard, Time - _personHeardAt);
                    _seesPerson = AfterSoldier && heard;
                    _nearest = _soldier && _ear.Noticeable(since, walking) && across <= _ear.Reach && heard;
                    _nearestDistance = _nearest ? across : double.MaxValue;
                    if (_nearest && ReachableFrom < 0.0) ReachableFrom = across;
                }
                else if (_nearest && !AfterSoldier && !_ear.InEarshot(across, since, walking))
                {
                    _nearest = false;
                    _nearestDistance = double.MaxValue;
                }
                double playerAcross = _player ? PlayerAcross : double.PositiveInfinity;
                double playerNoise = _player && !_playerStill ? _stances.walkHeard : _stances.stillHeard;
                bool followsPlayer = _player && playerAcross < AmbusherBrain.HuntRange(Rules, Body, playerNoise);
                if (!AfterSoldier && followsPlayer) _playerSensedAt = Time;
                var view = new QuarryView
                {
                    Now = Time, Striking = striking, NearestId = _nearest ? 1 : 0, NearestDistance = _nearestDistance,
                    SeesPlayer = followsPlayer, PlayerDistance = playerAcross, CurrentValid = _currentValid, Notices = true,
                    NoticeRange = _ear.Reach, PlayerFelt = _player && playerAcross < Rules.closeRange,
                };
                bool wasSoldier = AfterSoldier;
                if (_quarry.Step(view, _camp))
                {
                    if (AfterSoldier)
                    {
                        if (FeltFrom < 0.0) FeltFrom = across;
                        _personHeardAt = Time;
                        _seesPerson = true;
                        _currentValid = true;
                        if (CampEar.Lured(true, true, _quarry.ByHurt, Time - _playerSensedAt)) Lured = true;
                    }
                    else if (wasSoldier) Brain.Calm();
                }

                // Its senses: the soldier's while it is after them, else the player's.
                var senses = new AmbusherSenses { ClearLine = true, ClearAbove = _site.Sandy(X, Z), Home = Local(0, 0), Blocked = Refused };
                if (AfterSoldier)
                {
                    senses.Hostile = true;
                    senses.Player = Local(_sx, _sz);
                    senses.PlayerVelocity = _held ? Vec3d.Zero : LocalWay(_vx, _vz);
                    senses.Noise = _seesPerson ? _ear.Loudness(since, walking) : 0.0;
                }
                else if (_player)
                {
                    senses.Hostile = true;
                    senses.Player = Local(_px, _pz);
                    senses.Noise = playerNoise;
                }

                AmbusherOrders orders = Brain.Think(Body, senses, dt);
                _lastOrders = orders;
                Heading += orders.TurnRate * dt;
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                double mx = (orders.Velocity.X * c + orders.Velocity.Z * s) * dt, mz = (-orders.Velocity.X * s + orders.Velocity.Z * c) * dt;
                Refused = false;
                if (mx != 0 || mz != 0)
                {
                    if (_site.Sandy(X + mx, Z + mz))
                    {
                        X += mx;
                        Z += mz;
                    }
                    else Refused = true;
                }
                if (!_site.Sandy(X, Z)) LeftTheSand = true;

                // Its jaws (Ambusher.Land): the soldier its brain judged in them is taken by the piece they closed on.
                if (orders.Landed && AfterSoldier && orders.Bite > 0.0)
                {
                    StruckAt = Time;
                    if (orders.Mode == AmbusherMode.Hold)
                    {
                        _held = true;
                        HeldAt = Time;
                        HeldFrom = across;
                        _shin = ShinHp - _camp.jaws.damage;
                    }
                }
                // Its hold (Ambusher.Hold): dragged by its pull, chewed each beat; the shin off, it lets go. Over when its brain
                // has left the hold (Ambusher.Update; the frame its jaws land is the first of the hold).
                if (_held)
                {
                    if (orders.Mode == AmbusherMode.Hold)
                    {
                        _sx += (orders.Pull.X * c + orders.Pull.Z * s) * dt;
                        _sz += (-orders.Pull.X * s + orders.Pull.Z * c) * dt;
                        HeldTo = Math.Min(HeldTo, SoldierAcross);
                        if (orders.Bite > 0.0 && !orders.Landed)
                        {
                            Beats++;
                            _shin -= _camp.chew.damage;
                            if (_shin <= 0.0)
                            {
                                Brain.LetGo();
                                _held = false;
                                _legOff = true;
                                _vx = _vz = 0.0;
                                LetGoOf++;
                                _rest.HoldEnded(Time, _camp);
                            }
                        }
                    }
                    else
                    {
                        _held = false;
                        LetGoOf++;
                        _rest.HoldEnded(Time, _camp);
                    }
                }
                if (orders.Mode != Modes[Modes.Count - 1])
                {
                    // Going back under at the soldier with nobody taken: one more go at the camps for nothing (Ambusher.Update).
                    if (orders.Mode == AmbusherMode.Withdraw && Modes[Modes.Count - 1] != AmbusherMode.Hold && AfterSoldier && _rest.WentUnder(Time, _camp)) GaveUp = true;
                    Modes.Add(orders.Mode);
                }
                Time += dt;
            }

            AmbusherOrders _lastOrders;
            /// <summary>Out of the ground with its head out: not under, not tunnelling, past the first half of a rise.</summary>
            bool Showing => !Brain.Buried && !(Brain.Mode == AmbusherMode.Rise && _lastOrders.T < 0.5);

            /// <summary>
            /// The soldier stands where it could come up and strike them (<c>Ambusher.CanComeTo</c>: the player's own test,
            /// <see cref="BurrowGround.CannotCome"/>, with the soldier standing on the ground).
            /// </summary>
            bool SoldierInReach()
                => !_site.Ground.CannotCome(_site.Direction(_sx, _sz) * _site.LocalRadius, Math.Sqrt(_sx * _sx + _sz * _sz), Rules.roamRadius, AmbusherBrain.RearRange(Rules));

            /// <summary>Whom it is after is the soldier (pass 10's <see cref="Quarry"/>).</summary>
            public bool AfterTheSoldier => AfterSoldier;

            /// <summary>The soldier's shot as loud as it is to it, at how far off they are now: whether it would be felt, wherever they stand.</summary>
            public bool SoldiersShotLoudEnough => _ear.InEarshot(SoldierAcross, 0.0, Gait.Still);

            public string Story() => $"felt from {FeltFrom:0.0} m, struck {StruckAt:0.0} s, held {HeldAt:0.0} s from {HeldFrom:0.0} m to {HeldTo:0.0} m, "
                                     + $"{Beats} beats; {string.Join(" > ", Modes)}";
        }
    }
}
