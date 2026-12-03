using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;
using OrbitalAnte.Planets;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Blind stalker hears the camps' soldiers fire (Ralph loop pass 13, gap 12; pass 11's design review: so a player
    /// can plan to lure it into a camp), on the real cave networks. A soldier's shot in the cave's air is as loud to it as
    /// the player's own; it goes for the nearest sound it hears, finds its way to a gunfight along the passages and its
    /// jaws shut on the soldier it finds; it goes on to where it last heard a gunfight that pauses; a player it hears
    /// nearer keeps it; and a gunfight over its roof, outside its cave, is never heard. Whom it goes for is worked out as
    /// the game's <c>Stalker.Update</c> and <c>CampSide</c> do it by ear (<see cref="CaveWorld"/>'s soldiers).
    /// </summary>
    public partial class CaveCreatureTests
    {
        /// <summary>A soldier in a gunfight: a burst of 0.6 s every 2.5 s, longer pauses than a squad of four leaves.</summary>
        static bool Bursting(double t) => t % 2.5 < 0.6;

        /// <summary>
        /// A short gunfight: two of those bursts and over (0 to 0.6 s and 2.5 to 3.1 s). The game's soldiers fire only at what
        /// they see (pass 13's Unity review): the player gone from their sight, the shooting stops.
        /// </summary>
        static bool TwoBursts(double t) => t >= 0.0 && t < 3.1 && Bursting(t);

        /// <summary>A lone marksman: one shot every 3.5 s (210 frames), so between shots nothing is heard of them for 2 s.</summary>
        static bool Marksman(int frame) => frame % 210 == 0;

        /// <summary>Somewhere over its lair and out of the cave (in the rock or over the ground): where nothing is heard or followed.</summary>
        static bool OverTheRoof(CaveNetwork net, Vec3d floor, double least, out Vec3d at)
        {
            for (double up = least; up <= least + 20.0; up += 2.0)
            {
                at = floor.Normalized * (floor.Magnitude + up);
                if (!CaveStep.InCave(net, at) && CaveStep.FootOf(net, at, 1.2) != CaveFoot.OnFloor) return true;
            }
            at = Vec3d.Zero;
            return false;
        }

        /// <summary>Its hearing where it lies: whether a soldier there would be heard firing, with a margin.</summary>
        static bool HeardFrom(CaveWorld w, Vec3d at, Soldier s) => Vec3d.Distance(at + at.Normalized * 0.3, s.Chest) < w.Ear.Hearing * w.Ear.ShotNoise * 0.95;

        [Test]
        public void ASoldierFiringInItsCave_DrawsItFromItsLair_AndItsJawsShutOnThem_ButNeverFromOverItsRoof()
        {
            int tried = 0, bit = 0, roofs = 0, silent = 0;
            var log = new StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                // The player: quiet, over its lair and out of the cave, near enough for the camps' fight.
                if (!OverTheRoof(net, start, 25.0, out Vec3d player)) continue;
                for (int room = 0; room < net.Chambers.Count; room++)
                {
                    if (room == lair || !net.FeetAt(net.Chambers[room].Floor, out Vec3d feet, 3.0)) continue;
                    var soldier = new Soldier { Id = 1, Feet = feet };
                    var w = new CaveWorld(net, start, net.Chambers[lair].Long, player) { Noise = 0.0 };
                    w.Ear.Hearing = StalkerBrain.HearRange(w.Rules, w.Body, 1.0);
                    if (!HeardFrom(w, start, soldier) || !CaveStep.InCave(net, feet)) continue;
                    w.Soldiers.Add(soldier);
                    tried++;
                    double t = 0, turnedAt = -1;
                    for (; t < 60.0 && soldier.Bitten == 0; t += Dt)
                    {
                        if (Bursting(w.Time)) soldier.LastShot = w.Time;
                        w.Step();
                        if (turnedAt < 0 && w.Person == soldier) turnedAt = t;
                    }
                    string line = $"{what}: lair {lair} to room {room}, {Vec3d.Distance(start, feet):0.0} m: "
                                  + (soldier.Bitten > 0 ? $"turned at {turnedAt:0.00} s, bit them at {t:0.0} s" : $"NOT BITTEN, {Vec3d.Distance(w.At, feet):0.0} m off ({w.Brain.Mode})")
                                  + $", turns {w.TurnsToSoldiers} to them and {w.TurnsBack} back, {w.Refusals} of {w.Steps} steps refused";
                    log.AppendLine(line);
                    Assert.IsFalse(w.InRock, line + ": it stood in the rock.");
                    Assert.AreEqual(0, w.PlayerBitten, line + ": the player was nowhere near.");
                    Assert.GreaterOrEqual(turnedAt, 0.0, line + ": it never went for the gunfight.");
                    Assert.Less(turnedAt, 0.3, line + ": the first look by ear (four a second) should pick the gunfight out.");
                    if (soldier.Bitten > 0) bit++;
                    // While it went for them it never went back to the player it could not hear.
                    Assert.AreEqual(0, w.TurnsBack, line + ": a gunfight that pauses lost it.");
                    // Its click is the player's tell: going for the soldiers its gills kick silently (pass 13's design review).
                    Assert.AreEqual(0, w.Clicks, line + ": it clicked while it went for a soldier.");
                    silent += w.SilentTakes;
                    // Nobody was in its ears before the gunfight: no lure.
                    Assert.AreEqual(0, w.Lures, line + ": counted as a lure though it never heard the player.");
                }

                // The same gunfight over its roof, outside its cave: never heard, however near.
                if (!OverTheRoof(net, start, 8.0, out Vec3d above)) continue;
                var roof = new Soldier { Id = 2, Feet = above };
                var quiet = new CaveWorld(net, start, net.Chambers[lair].Long, player) { Noise = 0.0 };
                quiet.Ear.Hearing = StalkerBrain.HearRange(quiet.Rules, quiet.Body, 1.0);
                if (!HeardFrom(quiet, start, roof)) continue;
                quiet.Soldiers.Add(roof);
                roofs++;
                for (double t = 0; t < 10.0; t += Dt)
                {
                    roof.LastShot = quiet.Time;
                    quiet.Step();
                    Assert.AreEqual(StalkerMode.Still, quiet.Brain.Mode, what + ": it heard a gunfight over its roof, outside its cave.");
                }
                Assert.AreEqual(0, quiet.TurnsToSoldiers, what);
            }
            TestContext.Out.Write(log.ToString());
            TestContext.Out.WriteLine($"{bit} of {tried} gunfights bitten; {roofs} over a roof never heard");
            Assert.Greater(tried, 15, "Too few rooms within its hearing of a shot.");
            Assert.AreEqual(tried, bit, "It must find its way to a gunfight it hears and bite the soldier there.\n" + log);
            Assert.Greater(roofs, 5, "Too few roofs tried.");
            Assert.Greater(silent, tried, "It takes new places as it goes, about one a second: silently.");
        }

        [Test]
        public void AShortGunfight_TwoBurstsAndOver_StillDrawsItToTheSoldiers_EvenFromWhereItCannotHearThemBetweenShots()
        {
            // The game's soldiers fire only at what they see (pass 13's Unity review): a gunfight is often two bursts and over.
            // It goes on to where it last heard them (CampEar.Memory), hears them going about the fight once within earshot of
            // that, and bites; from past where it hears a soldier between shots, only its memory carries it.
            int tried = 0, bit = 0, beyond = 0;
            double latest = 0.0;
            var log = new StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                if (!OverTheRoof(net, start, 25.0, out Vec3d player)) continue;
                for (int room = 0; room < net.Chambers.Count; room++)
                {
                    if (room == lair || !net.FeetAt(net.Chambers[room].Floor, out Vec3d feet, 3.0)) continue;
                    var soldier = new Soldier { Id = 1, Feet = feet };
                    var w = new CaveWorld(net, start, net.Chambers[lair].Long, player) { Noise = 0.0 };
                    w.Ear.Hearing = StalkerBrain.HearRange(w.Rules, w.Body, 1.0);
                    if (!HeardFrom(w, start, soldier) || !CaveStep.InCave(net, feet)) continue;
                    w.Soldiers.Add(soldier);
                    tried++;
                    double apart = Vec3d.Distance(start + start.Normalized * 0.3, soldier.Chest);
                    bool far = apart >= w.Ear.Hearing * w.Ear.SoldierNoise;
                    if (far) beyond++;
                    double t = 0;
                    for (; t < 40.0 && soldier.Bitten == 0; t += Dt)
                    {
                        if (TwoBursts(w.Time)) soldier.LastShot = w.Time;
                        w.Step();
                    }
                    string line = $"{what}: lair {lair} to room {room}, {apart:0.0} m{(far ? " (past where it hears them between shots)" : "")}: "
                                  + (soldier.Bitten > 0 ? $"bit them at {t:0.0} s" : $"NOT BITTEN, {Vec3d.Distance(w.At, feet):0.0} m off ({w.Brain.Mode})")
                                  + $", turns {w.TurnsToSoldiers} to them and {w.TurnsBack} back";
                    log.AppendLine(line);
                    Assert.IsFalse(w.InRock, line + ": it stood in the rock.");
                    Assert.AreEqual(0, w.PlayerBitten, line);
                    Assert.AreEqual(0, w.Clicks, line + ": it clicked while it went for a soldier.");
                    if (soldier.Bitten > 0)
                    {
                        bit++;
                        latest = Math.Max(latest, t);
                    }
                }
            }
            TestContext.Out.Write(log.ToString());
            TestContext.Out.WriteLine($"{bit} of {tried} short gunfights bitten ({beyond} from past where it hears a soldier between shots), the last at {latest:0.0} s");
            Assert.Greater(tried, 15, "Too few rooms within its hearing of a shot.");
            Assert.Greater(beyond, 3, "Too few gunfights from past where it hears a soldier between shots: its memory is what carries it there.");
            Assert.AreEqual(tried, bit, "Two bursts must be enough to bring it to the soldiers.\n" + log);
        }

        [Test]
        public void APlayerStandingStillInItsWayToAGunfight_IsFeltAndBitten_ThoughItHasOnlyJustTurnedOnTheSoldiers()
        {
            // Pass 13's design review: the player touching it is whom it is after, whatever its hold (it turned on the
            // soldiers 2.5 s before) or grudge. Each case is run three times: its way to the gunfight with nobody in it; the
            // player standing still and silent where it was 2.5 s in; and the same without the touch rule, the hold alone,
            // where it walks on past someone against its body. So the test tells the two rules apart.
            const int At = 150;   // frames: 2.5 s, inside its hold of 4 s
            int tried = 0, bitten = 0, passedWithout = 0;
            var log = new StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                if (!OverTheRoof(net, start, 25.0, out Vec3d roof)) continue;
                for (int room = 0; room < net.Chambers.Count; room++)
                {
                    if (room == lair || !net.FeetAt(net.Chambers[room].Floor, out Vec3d feet, 3.0)) continue;
                    var first = new CaveWorld(net, start, net.Chambers[lair].Long, roof) { Noise = 0.0 };
                    first.Ear.Hearing = StalkerBrain.HearRange(first.Rules, first.Body, 1.0);
                    var lone = new Soldier { Id = 1, Feet = feet };
                    if (!HeardFrom(first, start, lone) || !CaveStep.InCave(net, feet)) continue;
                    first.Soldiers.Add(lone);
                    Vec3d onItsWay = Vec3d.Zero;
                    double t = 0;
                    for (int frame = 0; t < 60.0 && lone.Bitten == 0; t += Dt, frame++)
                    {
                        if (Bursting(first.Time)) lone.LastShot = first.Time;
                        first.Step();
                        if (frame == At) onItsWay = first.At;
                    }
                    // Only where 2.5 s in it is well on its way and still well short of the soldiers.
                    if (lone.Bitten == 0 || t < At * Dt + 1.0 || Vec3d.Distance(onItsWay, start) < 4.0 || Vec3d.Distance(onItsWay, feet) < 6.0) continue;
                    if (!net.FeetAt(onItsWay, out Vec3d stand, 3.0) || !CaveStep.InCave(net, stand)) continue;
                    tried++;

                    int Run(bool touch, out Soldier soldier, out CaveWorld w, out double when)
                    {
                        soldier = new Soldier { Id = 1, Feet = feet };
                        w = new CaveWorld(net, start, net.Chambers[lair].Long, stand) { Noise = 0.0, Touch = touch };
                        w.Ear.Hearing = StalkerBrain.HearRange(w.Rules, w.Body, 1.0);
                        w.Soldiers.Add(soldier);
                        when = 0;
                        for (; when < 30.0 && soldier.Bitten == 0 && w.PlayerBitten == 0; when += Dt)
                        {
                            if (Bursting(w.Time)) soldier.LastShot = w.Time;
                            w.Step();
                        }
                        return w.PlayerBitten;
                    }

                    int withTouch = Run(true, out Soldier s1, out CaveWorld w1, out double t1);
                    int without = Run(false, out Soldier s2, out CaveWorld w2, out double t2);
                    string line = $"{what}: lair {lair} to room {room}, the player {Vec3d.Distance(stand, start):0.0} m along: "
                                  + (withTouch > 0 ? $"bit the player at {t1:0.0} s" : s1.Bitten > 0 ? $"WALKED PAST TO THE SOLDIERS ({t1:0.0} s)" : $"neither, {w1.Brain.Mode}")
                                  + $", turns back {w1.TurnsBack}, clicks {w1.Clicks}; the hold alone: "
                                  + (without > 0 ? $"bit the player at {t2:0.0} s" : s2.Bitten > 0 ? $"walked past and bit the soldier at {t2:0.0} s" : $"neither, {w2.Brain.Mode}");
                    log.AppendLine(line);
                    Assert.IsFalse(w1.InRock, line);
                    Assert.AreEqual(0, s1.Bitten, line + ": it walked on past the player against its body.\n" + log);
                    if (withTouch > 0) bitten++;
                    Assert.GreaterOrEqual(w1.TurnsBack, 1, line + ": the touch turned it from the soldiers");
                    if (without == 0 && s2.Bitten > 0) passedWithout++;
                }
            }
            TestContext.Out.Write(log.ToString());
            TestContext.Out.WriteLine($"{bitten} of {tried} players in its way felt and bitten; with the hold alone {passedWithout} walked past");
            Assert.Greater(tried, 10, "Too few gunfights with room on its way to stand in.");
            Assert.AreEqual(tried, bitten, "Someone touching it is whom it is after.\n" + log);
            Assert.AreEqual(tried, passedWithout, "The test must tell the touch rule from the hold alone.\n" + log);
        }

        [Test]
        public void ALoneMarksmanItHearsOnlyNowAndThen_IsGoneOnTo_WhereItLastHeardThem()
        {
            // One shot every 3.5 s: between shots a marksman too far to be heard going about the fight is not heard at all.
            // It goes on to where it last heard them (CampEar.Memory) and is never lost between shots.
            int tried = 0, bit = 0, far = 0;
            var log = new StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(Seeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                if (!OverTheRoof(net, start, 25.0, out Vec3d player)) continue;
                for (int room = 0; room < net.Chambers.Count; room++)
                {
                    if (room == lair || !net.FeetAt(net.Chambers[room].Floor, out Vec3d feet, 3.0)) continue;
                    var soldier = new Soldier { Id = 1, Feet = feet };
                    var w = new CaveWorld(net, start, net.Chambers[lair].Long, player) { Noise = 0.0 };
                    w.Ear.Hearing = StalkerBrain.HearRange(w.Rules, w.Body, 1.0);
                    if (!HeardFrom(w, start, soldier) || !CaveStep.InCave(net, feet)) continue;
                    // Only those it cannot hear going about the fight from its lair: the ones its memory is for.
                    double apart = Vec3d.Distance(start + start.Normalized * 0.3, soldier.Chest);
                    if (apart < w.Ear.Hearing * w.Ear.SoldierNoise) continue;
                    far++;
                    w.Soldiers.Add(soldier);
                    tried++;
                    double t = 0;
                    for (int frame = 0; t < 60.0 && soldier.Bitten == 0; t += Dt, frame++)
                    {
                        if (Marksman(frame)) soldier.LastShot = w.Time;
                        w.Step();
                    }
                    log.AppendLine($"{what}: lair {lair} to room {room}, {apart:0.0} m: "
                                   + (soldier.Bitten > 0 ? $"bit them at {t:0.0} s" : $"NOT BITTEN, {Vec3d.Distance(w.At, feet):0.0} m off ({w.Brain.Mode})")
                                   + $", turns {w.TurnsToSoldiers} to them and {w.TurnsBack} back");
                    if (soldier.Bitten > 0) bit++;
                    Assert.AreEqual(1, w.TurnsToSoldiers, what + ": it lost them between shots and had to find them again.\n" + log);
                    Assert.AreEqual(0, w.TurnsBack, what + ": it lost them between shots.\n" + log);
                }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(far, 5, "Too few marksmen past where it hears a soldier going about the fight.");
            Assert.AreEqual(tried, bit, "It must go on to where it last heard a marksman, and bite them.\n" + log);
        }

        [Test]
        public void HuntingThePlayer_WhoGoesQuiet_ItGoesForTheGunfightItHears_AndBitesASoldier_NotThem()
        {
            // The lure: the player is heard in the room next to its lair and it comes for them; they go quiet as a squad's
            // gunfight starts in another room off its lair. It goes for the gunfight, not the player's last place.
            int tried = 0, lured = 0, outOfEarshot = 0;
            double latest = 0.0;
            var log = new StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(ChaseSeeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                var next = new List<int>();
                foreach (CaveTunnel tunnel in net.Tunnels)
                {
                    if (tunnel.Shaft || tunnel.Entrance) continue;
                    int other = tunnel.From == lair ? tunnel.To : tunnel.To == lair ? tunnel.From : -1;
                    if (other >= 0 && !next.Contains(other)) next.Add(other);
                }
                foreach (int p in next)
                    foreach (int c in next)
                    {
                        if (p == c || !net.FeetAt(net.Chambers[p].Floor, out Vec3d player, 3.0) || !net.FeetAt(net.Chambers[c].Floor, out Vec3d feet, 3.0)) continue;
                        // The player far enough off that it is still on its way when they go quiet.
                        if (Vec3d.Distance(start, player) < 20.0) continue;
                        var soldier = new Soldier { Id = 1, Feet = feet };
                        var w = new CaveWorld(net, start, net.Chambers[lair].Long, player) { Noise = 2.0 };
                        w.Ear.Hearing = StalkerBrain.HearRange(w.Rules, w.Body, 1.0);
                        if (!HeardFrom(w, start, soldier) || !CaveStep.InCave(net, feet)) continue;
                        // Heard where it lies, as a shot is.
                        if (Vec3d.Distance(start, player) > w.Ear.Hearing * 2.0 * 0.95) continue;
                        w.Soldiers.Add(soldier);
                        double t = 0;
                        bool hunted = false, judged = false, inEarshot = false;
                        int clicksBefore = -1;
                        for (; t < 60.0 && soldier.Bitten == 0 && w.PlayerBitten == 0; t += Dt)
                        {
                            if (t >= 1.5)
                            {
                                // The player goes quiet; the gunfight starts, if it is in earshot of where the animal has got to
                                // (coming for the player it may have gone out of earshot of a room behind it: then nothing lures
                                // it, and it goes on to where it last heard them, as it always has). Two bursts and over: the
                                // soldiers lost sight of the player (pass 13's Unity review).
                                if (!judged)
                                {
                                    judged = true;
                                    inEarshot = HeardFrom(w, w.At, soldier);
                                    if (!inEarshot) break;
                                }
                                w.Noise = 0.0;
                                if (TwoBursts(w.Time - 1.5)) soldier.LastShot = w.Time;
                            }
                            w.Step();
                            if (t < 1.5 && w.Brain.Mode != StalkerMode.Still) hunted = true;
                            if (clicksBefore < 0 && w.Person != null) clicksBefore = w.Clicks;
                        }
                        string line = $"{what}: lair {lair}, player in room {p} ({Vec3d.Distance(start, player):0.0} m), gunfight in room {c} ({Vec3d.Distance(start, feet):0.0} m): "
                                      + (!inEarshot ? "out of its earshot by then" : soldier.Bitten > 0 ? $"bit a soldier at {t:0.0} s" : w.PlayerBitten > 0 ? $"BIT THE PLAYER at {t:0.0} s" : $"neither, {w.Brain.Mode}");
                        log.AppendLine(line);
                        Assert.IsTrue(hunted, line + ": it never came for the player.");
                        if (!inEarshot)
                        {
                            outOfEarshot++;
                            continue;
                        }
                        tried++;
                        Assert.AreEqual(0, w.PlayerBitten, line + "\n" + log);
                        if (soldier.Bitten > 0)
                        {
                            lured++;
                            latest = Math.Max(latest, t);
                        }
                        // As the game counts it (CampEar.Lured): a turn by ear made with the player in its ears a moment ago.
                        Assert.AreEqual(1, w.Lures, line + ": a lure, counted once.");
                        // It clicked as it came for the player; going for the soldiers its gills kicked silently.
                        Assert.Greater(clicksBefore, 0, line + ": no click while it came for the player.");
                        Assert.AreEqual(clicksBefore, w.Clicks, line + ": it clicked while it went for the soldiers.");
                    }
            }
            TestContext.Out.Write(log.ToString());
            TestContext.Out.WriteLine($"{lured} of {tried} lured, the last bite at {latest:0.0} s; {outOfEarshot} gunfights out of its earshot by the time they began");
            Assert.Greater(tried, 8, "Too few lairs with two rooms next door.");
            Assert.AreEqual(tried, lured, "Lured, it must go for the gunfight and bite a soldier.\n" + log);
        }

        [Test]
        public void APlayerItHearsNearerThanTheGunfight_KeepsIt()
        {
            // The nearest sound wins: the player shooting in the room next to its lair, a squad firing in a room behind it.
            int tried = 0, kept = 0;
            var log = new StringBuilder();
            foreach ((string what, CaveNetwork net, int seed) in AllNetworks(ChaseSeeds))
            {
                int lair = CaveField.PickRoom(net, seed);
                if (lair < 0 || !net.FeetAt(net.Chambers[lair].Floor, out Vec3d start, 3.0)) continue;
                var next = new List<int>();
                foreach (CaveTunnel tunnel in net.Tunnels)
                {
                    if (tunnel.Shaft || tunnel.Entrance) continue;
                    int other = tunnel.From == lair ? tunnel.To : tunnel.To == lair ? tunnel.From : -1;
                    if (other >= 0 && !next.Contains(other)) next.Add(other);
                }
                foreach (int p in next)
                    foreach (int c in next)
                    {
                        if (p == c || !net.FeetAt(net.Chambers[p].Floor, out Vec3d player, 3.0) || !net.FeetAt(net.Chambers[c].Floor, out Vec3d feet, 3.0)) continue;
                        // The gunfight behind it as it goes to the player, and further off than they are.
                        Vec3d toPlayer = player - start, toFight = feet - start;
                        if (Vec3d.Dot(toPlayer, toFight) > 0.0 || toFight.Magnitude < toPlayer.Magnitude + 2.0) continue;
                        var soldier = new Soldier { Id = 1, Feet = feet };
                        var w = new CaveWorld(net, start, net.Chambers[lair].Long, player) { Noise = Math.Max(2.0, toPlayer.Magnitude / 15.0) };
                        w.Ear.Hearing = StalkerBrain.HearRange(w.Rules, w.Body, 1.0);
                        if (!HeardFrom(w, start, soldier) || !CaveStep.InCave(net, feet)) continue;
                        w.Soldiers.Add(soldier);
                        tried++;
                        double t = 0;
                        for (; t < 40.0 && soldier.Bitten == 0 && w.PlayerBitten == 0; t += Dt)
                        {
                            if (Bursting(w.Time)) soldier.LastShot = w.Time;
                            w.Step();
                        }
                        string line = $"{what}: lair {lair}, player in room {p} ({toPlayer.Magnitude:0.0} m), gunfight in room {c} ({toFight.Magnitude:0.0} m): "
                                      + (w.PlayerBitten > 0 ? $"bit the player at {t:0.0} s" : soldier.Bitten > 0 ? $"BIT A SOLDIER at {t:0.0} s" : $"neither, {w.Brain.Mode}")
                                      + $", turns to the soldiers {w.TurnsToSoldiers}";
                        log.AppendLine(line);
                        Assert.AreEqual(0, w.TurnsToSoldiers, line + ": a gunfight further off than a player it hears turned it.\n" + log);
                        if (w.PlayerBitten > 0) kept++;
                    }
            }
            TestContext.Out.Write(log.ToString());
            Assert.Greater(tried, 4, "Too few lairs with a room on either side.");
            Assert.AreEqual(tried, kept, "A player it hears nearer must keep it, and be bitten.\n" + log);
        }

        [Test]
        public void WhetherItHearsThePlayer_ForWhomItGoesFor_IsItsBrainsOwnSum()
        {
            // Asked of the player's own senses whomever it is after (Stalker.Update), it must answer as its think would.
            var rules = new StalkerRules();
            var random = new SeededRandom(1313);
            CaveNetwork net = null;
            foreach (var entry in AllNetworks(Seeds))
            {
                net = entry.net;
                break;
            }
            Assert.IsNotNull(net);
            Assert.IsTrue(net.FeetAt(net.Chambers[0].Floor, out Vec3d floor, 3.0));
            var ground = new CaveWorld(net, floor, net.Chambers[0].Long, floor);
            int heard = 0, notHeard = 0;
            for (int gills = 2; gills >= 0; gills--)
                foreach (bool routed in new[] { false, true })
                    for (int i = 0; i < 300; i++)
                    {
                        var body = new StalkerBody(rules.hp);
                        for (int g = 0; g < 2 - gills; g++) body.HitGill(g, 1000.0);
                        var brain = new StalkerBrain(rules) { Ground = routed ? ground : null };
                        var senses = new StalkerSenses
                        {
                            Hostile = random.NextDouble() > 0.1,
                            Player = new Vec3d((random.NextDouble() - 0.5) * 60.0, (random.NextDouble() - 0.5) * 12.0, (random.NextDouble() - 0.5) * 60.0),
                            Noise = random.NextDouble() * 2.5, North = Vec3d.Forward,
                        };
                        bool hears = brain.Hears(body, senses);
                        Assert.AreEqual(brain.Think(body, senses, Dt).Aware, hears, $"gills {gills}, routed {routed}, {senses.Player}, noise {senses.Noise:0.00}");
                        if (hears) heard++;
                        else notHeard++;
                    }
            Assert.Greater(heard, 100);
            Assert.Greater(notHeard, 100);
            Assert.IsFalse(new StalkerBrain(rules).Hears(new StalkerBody(rules.hp), new StalkerSenses { Hostile = false, Player = new Vec3d(0, 0, 1), Noise = 3 }), "nobody to hear");
        }
    }
}
