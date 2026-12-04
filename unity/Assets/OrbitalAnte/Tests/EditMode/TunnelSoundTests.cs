using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using OrbitalAnte.Audio;
using OrbitalAnte.Core;
using OrbitalAnte.Creatures;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Ambusher heard coming (Ralph loop pass 16): its tunnelling sound's rules (<see cref="TunnelSound"/>), run on the
    /// worm's real brain, and how the worm and the audio wire them.
    /// </summary>
    public class TunnelSoundTests
    {
        const double Dt = 1.0 / 60.0;

        /// <summary>
        /// A flat stretch of ground: the worm's real brain, a player, and the sound's level fed as the game feeds it (the
        /// move the worm really made this frame). A step under the ground past <see cref="WallAt"/> from home is refused,
        /// as the edge of its sand refuses it on a world.
        /// </summary>
        sealed class Run
        {
            public readonly AmbusherRules Rules = new AmbusherRules();
            public readonly AmbusherBody Body;
            public readonly AmbusherBrain Brain;
            public double X, Z, Heading, PlayerX, PlayerZ, PlayerVX, PlayerVZ, Time, Level, BiggestStep;
            /// <summary>The biggest change of level in one frame while it comes up (its quicker fade out, <see cref="TunnelSound.RiseFadeOut"/>).</summary>
            public double BiggestRiseStep;
            public double WallAt = double.PositiveInfinity;
            public bool Refused;
            public AmbusherOrders Last;
            /// <summary>When it first tunnelled, and when it first came up after that (-1 until then).</summary>
            public double TunnelFrom = -1, RoseAt = -1;
            /// <summary>The quietest level heard from <see cref="TunnelSound.FadeIn"/> after it began tunnelling until it came up.</summary>
            public double QuietestWhileTunnelling = double.PositiveInfinity;
            /// <summary>The loudest level heard while it was not tunnelling and not fading out of it.</summary>
            public double LoudestOtherwise;
            /// <summary>Its level a tenth of a second after it began to come up (-1 until then).</summary>
            public double LevelAfterRise = -1;
            public readonly List<AmbusherMode> Modes = new List<AmbusherMode>();
            double _lastTunnel = double.NegativeInfinity;

            public Run()
            {
                Body = new AmbusherBody(Rules.hp);
                Brain = new AmbusherBrain(Rules);
            }

            Vec3d Local(double x, double z)
            {
                double dx = x - X, dz = z - Z, s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(dx * c - dz * s, 0, dx * s + dz * c);
            }

            Vec3d Turned(double x, double z)
            {
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                return new Vec3d(x * c - z * s, 0, x * s + z * c);
            }

            public void Step()
            {
                var senses = new AmbusherSenses
                {
                    Hostile = true,
                    Player = Local(PlayerX, PlayerZ),
                    PlayerVelocity = Turned(PlayerVX, PlayerVZ),
                    Noise = 1.0,
                    ClearLine = true,
                    ClearAbove = true,
                    Home = Local(0, 0),
                    Blocked = Refused,
                };
                AmbusherOrders orders = Brain.Think(Body, senses, Dt);
                Heading += orders.TurnRate * Dt;
                double s = Math.Sin(Heading), c = Math.Cos(Heading);
                double mx = (orders.Velocity.X * c + orders.Velocity.Z * s) * Dt, mz = (-orders.Velocity.X * s + orders.Velocity.Z * c) * Dt;
                Refused = false;
                if ((mx != 0 || mz != 0) && Math.Sqrt((X + mx) * (X + mx) + (Z + mz) * (Z + mz)) > WallAt)
                {
                    Refused = true;
                    mx = mz = 0;
                }
                X += mx;
                Z += mz;
                PlayerX += PlayerVX * Dt;
                PlayerZ += PlayerVZ * Dt;
                // As Ambusher.HearTunnel: the level heads for what its mode and its real move this frame say.
                bool tunnelling = orders.Mode == AmbusherMode.Tunnel;
                double was = Level;
                Level = TunnelSound.Ease(Level, TunnelSound.Target(tunnelling, Math.Sqrt(mx * mx + mz * mz) / Dt, Rules.tunnelPace), Dt,
                    TunnelSound.FadeOutFor(orders.Mode));
                if (orders.Mode == AmbusherMode.Rise && TunnelFrom >= 0 && RoseAt >= 0 && LevelAfterRise < 0 && Time + Dt - RoseAt >= 0.1 - 1e-9)
                    LevelAfterRise = Level;
                if (orders.Mode == AmbusherMode.Rise) BiggestRiseStep = Math.Max(BiggestRiseStep, Math.Abs(Level - was));
                else BiggestStep = Math.Max(BiggestStep, Math.Abs(Level - was));
                Time += Dt;
                if (tunnelling)
                {
                    if (TunnelFrom < 0) TunnelFrom = Time;
                    _lastTunnel = Time;
                    if (RoseAt < 0 && Time - TunnelFrom >= TunnelSound.FadeIn) QuietestWhileTunnelling = Math.Min(QuietestWhileTunnelling, Level);
                }
                else if (Time - _lastTunnel > TunnelSound.FadeOut + 1e-9) LoudestOtherwise = Math.Max(LoudestOtherwise, Level);
                if (orders.Mode == AmbusherMode.Rise && TunnelFrom >= 0 && RoseAt < 0) RoseAt = Time;
                if (Modes.Count == 0 || Modes[Modes.Count - 1] != orders.Mode) Modes.Add(orders.Mode);
                Last = orders;
            }

            public bool RunUntil(Func<Run, bool> done, double seconds)
            {
                for (double t = 0; t < seconds; t += Dt)
                {
                    Step();
                    if (done(this)) return true;
                }
                return false;
            }
        }

        [Test]
        public void ItIsHeardTheWholeWayItTunnelsAfterSomeone_AndOnlyThen()
        {
            // Someone standing 15 m off: it waits, goes under, tunnels to them and comes up short of them.
            var run = new Run { PlayerZ = 15.0 };
            Assert.IsTrue(run.RunUntil(r => r.RoseAt >= 0, 20.0), "it tunnelled to them and came up");
            run.RunUntil(r => false, 3.0);
            CollectionAssert.IsSubsetOf(new[] { AmbusherMode.Lurk, AmbusherMode.Under, AmbusherMode.Tunnel, AmbusherMode.Rise }, run.Modes);
            Assert.AreEqual(0.0, run.LoudestOtherwise, 1e-9, "silent lying in wait, waiting under the ground and once it is up");
            Assert.Greater(run.QuietestWhileTunnelling, 0.9, "at full pace it is near full level all the way");
            Assert.GreaterOrEqual(run.RoseAt - run.TunnelFrom, 2.0, "heard for a good while before it comes up: it is heard coming");
        }

        [Test]
        public void ItGivesWayToItsRise_SoTheHeaveIsHeardClear()
        {
            // Ralph loop pass 16's design review: louder now, the grind must not cover the rise's own heave, its tell.
            var run = new Run { PlayerZ = 15.0 };
            Assert.IsTrue(run.RunUntil(r => r.LevelAfterRise >= 0, 20.0), "it came up");
            Assert.Less(run.LevelAfterRise, 0.25, "under a quarter (-12 dB) a tenth of a second into its rise");
            Assert.Less(TunnelSound.RiseFadeOut, TunnelSound.FadeOut);
            Assert.AreEqual(TunnelSound.FadeOut, TunnelSound.FadeOutFor(AmbusherMode.Tunnel));
            Assert.AreEqual(TunnelSound.RiseFadeOut, TunnelSound.FadeOutFor(AmbusherMode.Rise));
        }

        [Test]
        public void ItIsHeardComingAtSomeoneOnTheMove_Too()
        {
            // Someone walking steadily past, out of its reach: it comes up ahead of them.
            var run = new Run { PlayerX = -20.0, PlayerZ = 8.0, PlayerVX = 2.5 };
            Assert.IsTrue(run.RunUntil(r => r.RoseAt >= 0, 20.0));
            run.RunUntil(r => false, 2.0);
            Assert.Greater(run.QuietestWhileTunnelling, TunnelSound.Least - 1e-9, "never quieter than a worm held still under the ground");
            Assert.AreEqual(0.0, run.LoudestOtherwise, 1e-9);
            Assert.GreaterOrEqual(run.RoseAt - run.TunnelFrom, 1.0);
        }

        [Test]
        public void HeldAtTheEdgeOfItsSand_ItStillGrinds_Quieter()
        {
            // Its sand ends 6 m from home; someone stands 15 m off, off its sand. It tunnels to the edge, is refused, and comes
            // up there after a moment: the sound never drops out while it is held.
            var run = new Run { PlayerZ = 15.0, WallAt = 6.0 };
            bool held = false;
            double quietestHeld = double.PositiveInfinity;
            Assert.IsTrue(run.RunUntil(r =>
            {
                if (r.Refused && r.Last.Mode == AmbusherMode.Tunnel)
                {
                    held = true;
                    quietestHeld = Math.Min(quietestHeld, r.Level);
                }
                return r.RoseAt >= 0;
            }, 20.0));
            Assert.IsTrue(held, "it was held at the edge");
            Assert.GreaterOrEqual(quietestHeld, TunnelSound.Least - 1e-9, "held, it still grinds");
            Assert.Less(quietestHeld, 1.0, "quieter than on the move");
        }

        [Test]
        public void ItNeverClicksOnOrOff()
        {
            var run = new Run { PlayerZ = 15.0 };
            run.RunUntil(r => r.RoseAt >= 0, 20.0);
            run.RunUntil(r => false, 2.0);
            Assert.LessOrEqual(run.BiggestStep, Dt / TunnelSound.FadeIn + 1e-9, "one frame's change is never more than its fade allows");
            // As it comes up it fades out quicker, so its heave is heard clear (pass 16's design review), but still over a
            // tenth of a second and more, never in the few milliseconds of a click.
            Assert.Greater(run.BiggestRiseStep, 0.0, "it was heard fading out as it came up");
            Assert.LessOrEqual(run.BiggestRiseStep, Dt / TunnelSound.RiseFadeOut + 1e-9);
            Assert.GreaterOrEqual(TunnelSound.RiseFadeOut, 0.1);
            double rising = 1.0, took = 0.0;
            while (rising > 0.0) { rising = TunnelSound.Ease(rising, 0.0, Dt, TunnelSound.FadeOutFor(AmbusherMode.Rise)); took += Dt; }
            Assert.AreEqual(TunnelSound.RiseFadeOut, took, Dt * 1.01);
            // From full level to nothing takes its whole fade out, and from nothing to full its whole fade in.
            double level = 1.0, t = 0.0;
            while (level > 0.0) { level = TunnelSound.Ease(level, 0.0, Dt); t += Dt; }
            Assert.AreEqual(TunnelSound.FadeOut, t, Dt * 1.01);
            level = 0.0;
            t = 0.0;
            while (level < 1.0) { level = TunnelSound.Ease(level, 1.0, Dt); t += Dt; }
            Assert.AreEqual(TunnelSound.FadeIn, t, Dt * 1.01);
            Assert.AreEqual(0.5, TunnelSound.Ease(0.5, 1.0, 0.0), "no time, no change");
        }

        [Test]
        public void ItsLevelAndPitch_FollowHowFastTheHeapMoves()
        {
            const double pace = 4.2;
            Assert.AreEqual(0.0, TunnelSound.Target(false, pace, pace), "nothing unless it tunnels");
            Assert.AreEqual(TunnelSound.Least, TunnelSound.Target(true, 0.0, pace), 1e-12);
            Assert.AreEqual(1.0, TunnelSound.Target(true, pace, pace), 1e-12);
            Assert.AreEqual(1.0, TunnelSound.Target(true, pace * 3.0, pace), 1e-12, "never over full");
            Assert.AreEqual(TunnelSound.Least, TunnelSound.Target(true, 2.0, 0.0), 1e-12, "a pace of nothing is still");
            double last = -1.0, lastPitch = 0.0;
            for (double speed = 0.0; speed <= pace; speed += 0.1)
            {
                double level = TunnelSound.Target(true, speed, pace), pitch = TunnelSound.Pitch(level);
                Assert.GreaterOrEqual(level, last);
                Assert.GreaterOrEqual(pitch, lastPitch);
                last = level;
                lastPitch = pitch;
            }
            Assert.AreEqual(TunnelSound.PitchStill, TunnelSound.Pitch(0.0), 1e-12, "fading out, it keeps the pitch it had still");
            Assert.AreEqual(TunnelSound.PitchFull, TunnelSound.Pitch(1.0), 1e-12);
            Assert.LessOrEqual(TunnelSound.PitchFull - TunnelSound.PitchStill, 0.2, "a little higher, never a different sound");
        }

        /// <summary>
        /// Two worms and the one sound, as each worm's Update asks in turn: each eases its own level toward its own target,
        /// and takes the sound by <see cref="TunnelSound.Takes"/>. Returns the level heard each frame (the holder's).
        /// </summary>
        static List<double> TwoWorms(Func<int, double> fromA, Func<int, double> fromB, Func<int, double> targetA, Func<int, double> targetB,
            int frames, out int switches, out int lastHolder)
        {
            var heard = new List<double>();
            double[] level = new double[2], target = new double[2], from = new double[2];
            int holder = -1;
            switches = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                from[0] = fromA(frame);
                from[1] = fromB(frame);
                target[0] = targetA(frame);
                target[1] = targetB(frame);
                for (int me = 0; me < 2; me++)
                {
                    level[me] = TunnelSound.Ease(level[me], target[me], Dt);
                    if (level[me] <= 0.0)
                    {
                        if (holder == me) holder = -1;
                        continue;
                    }
                    if (holder == me) continue;
                    bool sounding = holder >= 0 && level[holder] > 0.0;
                    if (!TunnelSound.Takes(from[me], level[me], target[me], sounding ? from[holder] : 0.0, sounding ? level[holder] : 0.0,
                            sounding ? target[holder] : 0.0)) continue;
                    if (holder >= 0) switches++;
                    holder = me;
                }
                heard.Add(holder >= 0 ? level[holder] : 0.0);
            }
            lastHolder = holder;
            return heard;
        }

        [Test]
        public void OneSoundGoesToTheNearestWorm_AndNeverFlicksBetweenTwoThatPass()
        {
            // Worm A tunnels 10 m from the listener; worm B comes past from 20 m to 4 m and away again, both at full pace and
            // a little unsteady (±0.9 m).
            var rng = new Random(7);
            var a = new double[602];
            var b = new double[602];
            for (int f = 0; f < a.Length; f++)
            {
                a[f] = 10.0 + (rng.NextDouble() - 0.5) * 1.8;
                b[f] = 4.0 + 16.0 * Math.Abs(1.0 - f / 300.0) + (rng.NextDouble() - 0.5) * 1.8;
            }
            List<double> heard = TwoWorms(f => a[f], f => b[f], f => 1.0, f => 1.0, 601, out int switches, out int holder);
            Assert.AreEqual(0, holder, "back with the nearer one");
            Assert.AreEqual(2, switches, "once over to it and once back, never back and forth");
            for (int f = 30; f < heard.Count; f++) Assert.AreEqual(1.0, heard[f], 1e-9, "the grind never dips as it changes worm (frame " + f + ")");
            // The rule itself.
            Assert.IsTrue(TunnelSound.Takes(50.0, 0.1, 1.0, 0.0, 0.0, 0.0), "with nobody heard, any tunnelling worm takes it");
            Assert.IsFalse(TunnelSound.Takes(5.0, 0.3, 0.0, 9.0, 0.5, 1.0), "a worm that has stopped never takes it");
            Assert.IsFalse(TunnelSound.Takes(9.0, 1.0, 1.0, 10.0, 1.0, 1.0), "a metre nearer is not enough");
            Assert.IsTrue(TunnelSound.Takes(7.9, 1.0, 1.0, 10.0, 1.0, 1.0));
            Assert.IsFalse(TunnelSound.Takes(4.0, 0.07, 1.0, 10.0, 1.0, 1.0), "never while still fading in under the one heard");
            Assert.IsTrue(TunnelSound.Takes(4.0, TunnelSound.Least, TunnelSound.Least, 10.0, 1.0, 1.0),
                "a nearer worm that has settled at its own level takes it, slower or not");
            Assert.IsTrue(TunnelSound.Takes(30.0, 0.6, 1.0, 10.0, 0.6, 0.0), "from one that stopped, as soon as its fade-in meets that one's fade-out");
            Assert.IsFalse(TunnelSound.Takes(30.0, 0.5, 1.0, 10.0, 0.6, 0.0));
        }

        [Test]
        public void TheGrindNeverDropsOut_AsANearerWormStarts_OrTheOneHeardStops()
        {
            // B starts tunnelling 4 m off while A is heard at full from 10 m: B takes it only once its own fade-in has come up
            // to A's level (Ralph loop pass 16's Unity review: it used to take it on its first frame, at a fifteenth of full).
            List<double> heard = TwoWorms(f => 10.0, f => 4.0, f => 1.0, f => f >= 60 ? 1.0 : 0.0, 200, out int switches, out int holder);
            Assert.AreEqual(1, holder);
            Assert.AreEqual(1, switches);
            for (int f = 30; f < heard.Count; f++) Assert.AreEqual(1.0, heard[f], 1e-9, "frame " + f);
            // A, heard at full from 10 m, stops; B tunnels at full 30 m off: the sound goes over to B as A fades, never to nothing.
            heard = TwoWorms(f => 10.0, f => 30.0, f => f < 100 ? 1.0 : 0.0, f => 1.0, 200, out switches, out holder);
            Assert.AreEqual(1, holder, "the worm still tunnelling has it");
            double least = 1.0;
            for (int f = 100; f < heard.Count; f++) least = Math.Min(least, heard[f]);
            Assert.Greater(least, 0.9, "it never drops out between them");
            // A nearer worm held still at its sand's edge takes it once settled, at its own level: it is the nearer one.
            heard = TwoWorms(f => 10.0, f => 4.0, f => 1.0, f => f >= 60 ? TunnelSound.Least : 0.0, 200, out switches, out holder);
            Assert.AreEqual(1, holder);
            Assert.AreEqual(TunnelSound.Least, heard[heard.Count - 1], 1e-9);
            for (int f = 30; f < heard.Count; f++) Assert.GreaterOrEqual(heard[f], TunnelSound.Least - 1e-9, "never under the nearer worm's own level");
        }

        [Test]
        public void TheLogsFaced_IsALookItsWay_AlongTheGround()
        {
            Assert.IsTrue(TunnelSound.Faces(0, 1, 0, 12), "straight at it");
            Assert.IsTrue(TunnelSound.Faces(0, 1, Math.Tan(29.0 * Math.PI / 180.0) * 10.0, 10.0));
            Assert.IsFalse(TunnelSound.Faces(0, 1, Math.Tan(31.0 * Math.PI / 180.0) * 10.0, 10.0));
            Assert.IsFalse(TunnelSound.Faces(0, 1, 0, -10), "behind them");
            Assert.IsFalse(TunnelSound.Faces(0, 1, 0, TunnelSound.FacedRange + 1.0), "too far off to count");
            Assert.IsFalse(TunnelSound.Faces(0, 0, 0, 5), "looking straight up or down is not along the ground");
            Assert.Greater(TunnelSound.FacedRange, new AmbusherRules().huntRange, "it counts from further than the worm follows anyone");
        }

        // ------------------------------------------------------------------ the wiring

        [Test]
        public void TheWorm_PlaysItsTunnelling_FromWhatItReallyMoved_AndStopsItWhenItGoes()
        {
            string code = Read("Creatures", "Ambusher.cs");
            StringAssert.Contains("HearTunnel(orders, moved, dt, eye, hostile);", code, "every frame, after its move");
            StringAssert.Contains("TunnelSound.Target(tunnelling, moved.magnitude / dt, _rules.tunnelPace)", code, "from the move it really made");
            StringAssert.Contains("bool tunnelling = orders.Mode == AmbusherMode.Tunnel && _rules.tunnelHeard;", code, "the dial turns it off for the comparison");
            StringAssert.Contains("audio.SetLoop(TunnelSound.Event, (float)_tunnelLevel, 0.05f, transform);", code, "placed on the worm");
            StringAssert.Contains("audio.SetLoopPitch(TunnelSound.Event, (float)TunnelSound.Pitch(_tunnelLevel));", code);
            StringAssert.Contains("audio.SetLoop(TunnelSound.Event, 0f, (float)TunnelSound.FadeOut);", code, "faded out when it stops");
            // In the practice range its move was never counted: the sound would never have risen over its least.
            StringAssert.Contains("transform.position += step;\n                    moved = step;", code.Replace("\r\n", "\n"));
            // Put away, or killed (destroyed), while it tunnels: OnDisable quiets it.
            int disable = code.IndexOf("void OnDisable()", StringComparison.Ordinal);
            Assert.Greater(disable, 0);
            StringAssert.Contains("QuietTunnel();", code.Substring(disable, 400));
            int reset = code.IndexOf("public static void ResetStatics()", StringComparison.Ordinal);
            Assert.Greater(reset, 0);
            StringAssert.Contains("_tunnelVoice = null;", code.Substring(reset, 200), "a new world forgets who had the sound");
            StringAssert.Contains("if (Playtest.PlaytestHooks.Log != null) CountTunnelRun(orders, eye, hostile);", code, "counted only while the log is kept");
        }

        [Test]
        public void AWorldLoop_FallsToSilenceAtItsFarDistance_AndFadesOutWhereItWas()
        {
            // Ralph loop pass 16's reviews: a loop kept Unity's own roll-off, which stops falling at the far distance (a worm
            // tunnelling after a soldier 150 m off was still heard), and a fade-out asked for with no place jumped into the
            // player's head (a worm put away while it tunnelled; a Screamer's scream ending).
            Assert.IsTrue(MixMath.LoopKeepsPlace(false, 0f), "a fade-out with no place keeps the place it had");
            Assert.IsFalse(MixMath.LoopKeepsPlace(true, 0f), "a fade-out on something follows it");
            Assert.IsFalse(MixMath.LoopKeepsPlace(false, 0.5f), "a sound in the head stays in the head");
            Assert.IsFalse(MixMath.LoopKeepsPlace(true, 1f));
            string code = Read("Audio", "AudioDirector.cs").Replace("\r\n", "\n");
            int set = code.IndexOf("public void SetLoop(", StringComparison.Ordinal);
            Assert.Greater(set, 0);
            string setLoop = code.Substring(set, code.IndexOf("public readonly ThrusterMix Thrusters", StringComparison.Ordinal) - set);
            StringAssert.Contains("l.Source.rolloffMode = AudioRolloffMode.Custom;", setLoop);
            StringAssert.Contains("l.Source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Rolloff(def.MinDist, def.MaxDist));", setLoop,
                "the one-shots' fall to true silence at the far distance");
            StringAssert.Contains("if (!MixMath.LoopKeepsPlace(follow != null, level))", setLoop);
            Assert.AreEqual(1, Count(setLoop, "l.Follow = follow;"), "the place is set only where the rule says");
        }

        [Test]
        public void TheWorm_CountsAFaceWhenItHappens_AndTheStrikeAfterARun_WhereItLands()
        {
            // Ralph loop pass 16's reviews: a face was counted only as a run ended, so a run still under way when the log was
            // written never counted; whether its tunnelling was heard was never written; and nothing said what came of a run.
            string worm = Read("Creatures", "Ambusher.cs").Replace("\r\n", "\n");
            int at = worm.IndexOf("void CountTunnelRun(", StringComparison.Ordinal);
            string count = worm.Substring(at, worm.IndexOf("void StrikeAfterRun(", StringComparison.Ordinal) - at);
            StringAssert.Contains("_tunnelFaced = true;\n                _tunnel.Faced++;", count, "a face is counted as it happens");
            StringAssert.DoesNotContain("if (_tunnelFaced)", count, "never only as the run ends");
            StringAssert.Contains("_tunnel.CameUp++;", count);
            StringAssert.Contains("counts.Heard = _rules != null && _rules.tunnelHeard;", worm, "the dial the protocol turns is written with the counts");
            at = worm.IndexOf("void Land(", StringComparison.Ordinal);
            string land = worm.Substring(at, worm.IndexOf("void Hold(", StringComparison.Ordinal) - at);
            StringAssert.Contains("if (bite > 0f) _tunnel.Bit++;", land, "bit: its strike after a run bit the player");
            StringAssert.Contains("else _tunnel.Missed++;", land, "missed: it struck and did not");
            StringAssert.Contains("StrikeAfterRun(orders.Mode);\n                _lastMode = orders.Mode;", worm, "told each change of mode before the last mode moves on");
            string recorder = Read("Playtest", "PlaytestRecorder.cs");
            Assert.AreEqual(3, Count(recorder, ".Tunnelled)"), "written as it is put away, as the log ends and as it is killed");
        }

        static int Count(string text, string part)
        {
            int n = 0;
            for (int i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + part.Length, StringComparison.Ordinal)) n++;
            return n;
        }

        [Test]
        public void TheTunnellingSound_IsOneLoopingVoice_HeardFromWhereItStartsAfterSomeone()
        {
            AudioManifest manifest = Manifest();
            Assert.IsTrue(manifest.Events.TryGetValue(TunnelSound.Event, out AudioEventDef def), TunnelSound.Event);
            Assert.IsTrue(def.Loop, "a loop for as long as it tunnels");
            Assert.AreEqual(1, def.MaxVoices, "one sound however many worms tunnel");
            Assert.AreEqual(VacuumPolicy.Air, def.Vacuum);
            Assert.Greater(def.Spatial, 0.99f, "heard from where it is");
            Assert.GreaterOrEqual(def.MaxDist, new AmbusherRules().huntRange * 2f, "heard from where it starts after someone, and well beyond");
        }

        static AudioManifest Manifest()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string rel in new[] { Path.Combine("Assets", "OrbitalAnte", "Resources", "Audio"), Path.Combine("unity", "Assets", "OrbitalAnte", "Resources", "Audio") })
                {
                    string p = Path.Combine(dir, rel, "audio_manifest.json");
                    if (File.Exists(p)) return AudioManifest.Parse(File.ReadAllText(p));
                }
                dir = Path.GetDirectoryName(dir);
            }
            Assert.Ignore("The audio manifest was not found from here.");
            return null;
        }

        static string Read(string folder, string file)
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string candidate in new[] { Path.Combine(dir, "Assets", "OrbitalAnte", "Scripts", "Runtime"), Path.Combine(dir, "unity", "Assets", "OrbitalAnte", "Scripts", "Runtime") })
                    if (Directory.Exists(candidate)) return File.ReadAllText(Path.Combine(candidate, folder, file));
                dir = Path.GetDirectoryName(dir);
            }
            return File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Scripts", "Runtime", folder, file));
        }
    }
}
