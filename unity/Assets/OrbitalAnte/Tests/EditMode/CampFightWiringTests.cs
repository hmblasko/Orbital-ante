using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Unity side of the camps' fight with the creatures (Ralph loop pass 10; the Blind stalker of the caves joined it in
    /// pass 11, the Cave hunter in pass 12, the Ambusher of the sand in pass 15), held by reading the game's code: it needs the
    /// engine to run, so its promises are checked where they are written. A soldier's bullet stops at one of the seven and
    /// says who fired it; nothing a soldier or a creature does to the other is the player's hit; a
    /// warning at a soldier is heard, and put on the visor only once its strike could reach the player; a squad busy with
    /// a creature still answers the player and still announces a heavy shot; a creature a soldier kills is still heard by
    /// whoever pays for it, as an assist.
    /// </summary>
    public class CampFightWiringTests
    {
        const StringComparison Ordinal = StringComparison.Ordinal;
        /// <summary>Every creature class: the walkers (the Strider and the Sprinter) and the seven others.</summary>
        static readonly string[] CreatureClasses = { "Walker", "Roller", "Screamer", "Hunter", "Stalker", "Ambusher", "Maw", "Biter" };
        /// <summary>
        /// The creatures that fight the camps: the four of the land, the caves' two, the Blind stalker (pass 11) and the Cave
        /// hunter (pass 12), and the Ambusher of the sand (pass 15).
        /// </summary>
        static readonly string[] CampFoes = { "Walker", "Roller", "Screamer", "Stalker", "Hunter", "Ambusher" };
        /// <summary>The rest, which take no part in it: soldiers' bullets pass through them, as before.</summary>
        static readonly string[] Others = { "Maw", "Biter" };

        /// <summary>
        /// How each camp foe's brain is told where the player is, and the guard that keeps it to the player's own hit: the
        /// land's are alerted; the Blind stalker is told where its hurt came from (it cannot see, so it is the place it goes to).
        /// The Ambusher's brain is never told a place by a hit (null here): it goes after whoever its senses hold, and those are
        /// the soldier's while its camp side is after one (<see cref="TheAmbusher_FeelsSoldiersSteps_AndItsJawsAndHoldLandOnThem"/>).
        /// </summary>
        static (string call, string guarded)? TellsWhereThePlayerIs(string kind) => kind == "Ambusher" ? null
            : kind == "Stalker"
            ? (@"Brain\.Hurt\(", @"if \(byPlayer && hostile\) Brain\.Hurt\(")
            : (@"Brain\.Alert\(\);", @"if \((hit\.By == null|byPlayer)\) Brain\.Alert\(\);");

        /// <summary>
        /// Where a camp foe says the music and the fight are for the player: the others' <c>AwareOfPlayer</c> starts with it;
        /// the Ambusher's is its <c>Hunting</c> (in reach), which holds it.
        /// </summary>
        static string AwareOfThePlayer(string kind) => kind == "Ambusher"
            ? @"public bool Hunting => Alive && _hostile && Body\.CanBite && _camp\.AfterPlayer"
            : @"public bool AwareOfPlayer => Alive && _camp\.AfterPlayer";

        /// <summary>
        /// How each camp foe is calmed back to the player as it leaves the soldiers: the others keep only the alert the
        /// player's own hit gave them; the Ambusher was never told a place, so it only forgets a wait or a rise begun for one.
        /// </summary>
        static string CalmedForThePlayer(string kind) => kind == "Ambusher"
            ? "if (_camp.LeftPeople) Brain.Calm();"
            : "if (_camp.LeftPeople) Brain.Calm(Time.time - _camp.PlayerHurtAt);";

        [Test]
        public void SoldiersBullets_StopAtTheCreatures_ButNeverAtEachOther()
        {
            string layers = Read("Core", "Layers.cs");
            string enemy = LineWith(layers, "public const int EnemyShootMask");
            StringAssert.Contains("(1 << Creature)", enemy, "a creature in the line of fire takes the bullet");
            StringAssert.DoesNotContain("Hitbox", enemy, "soldiers never shoot each other");
            StringAssert.Contains("(1 << Creature)", LineWith(layers, "public const int ShootMask"), "the player's bullets still hit creatures");
            StringAssert.DoesNotContain("Creature", LineWith(layers, "public const int WorldMask"), "nothing stands on a creature's hitbox or hides behind it");
            StringAssert.Contains("Physics.IgnoreLayerCollision(Creature, i, true);", layers, "nothing collides with a creature's hitboxes");
            foreach (string kind in CampFoes)
            {
                string text = Read("Creatures", kind + ".cs");
                StringAssert.DoesNotContain("Layers.Hitbox", text, kind + ": its hitboxes are on Layers.Creature, never the people's layer");
                StringAssert.Contains("Layers.Creature", text, kind);
            }
            foreach (string kind in Others)
            {
                string text = Read("Creatures", kind + ".cs");
                StringAssert.Contains("Layers.Hitbox", text, kind + ": no part in the camps' fight, so soldiers' bullets pass through it as before");
                StringAssert.DoesNotContain("Layers.Creature", text, kind);
            }
            // A stray hitbox on the creatures' layer that is not one of the four is never hurt by a soldier.
            StringAssert.Contains("GetComponentInParent<Creatures.ICampFoe>() != null", Body(Read("Weapons", "Ballistics.cs"), "public static ShotResult FireFromEnemy("));
        }

        [Test]
        public void ASoldiersBullet_SaysWhoFiredIt_AndNothingBetweenSoldiersAndCreatures_IsThePlayersHit()
        {
            string ballistics = Read("Weapons", "Ballistics.cs");
            string enemy = Body(ballistics, "public static ShotResult FireFromEnemy(");
            StringAssert.Contains("By = shooter,", enemy);
            StringAssert.DoesNotContain("RaisePlayerHit", enemy, "no marker, no ding, no pay, no gun ladder, no Focus");
            foreach (Match m in Regex.Matches(Read("AI", "MannequinCombat.cs"), @"Ballistics\.FireFromEnemy\(([^;]*)\);"))
                StringAssert.EndsWith(", this)", m.Groups[1].Value + ")", "every enemy shot names its shooter: " + m.Value);

            string camp = Read("Creatures", "CampFight.cs");
            StringAssert.DoesNotContain("RaisePlayerHit", camp, "a creature's blow on a soldier is never the player's hit");
            StringAssert.Contains("By = by,", camp, "a blow on a soldier says which creature dealt it");
            StringAssert.Contains("Who dealt it: null for the player", Read("Core", "Hit.cs"));
        }

        [Test]
        public void ACreaturesKnock_NeverGivesThePlayerAway()
        {
            string knock = Body(Read("AI", "MannequinCombat.Beasts.cs"), "public void KnockedByCreature(");
            StringAssert.DoesNotContain("Noticed", knock);
            StringAssert.Contains("KnockDown(shove, seconds, friction, false);", knock);
            StringAssert.Contains("if (byPlayer) Noticed();", Read("AI", "MannequinCombat.cs"), "a melee knock by the player still tells it where they are");
        }

        [Test]
        public void AWarningAtASoldier_IsHeard_AndPutOnTheVisor_OnlyOnceItsStrikeCouldReachThePlayer()
        {
            string tell = Read("Creatures", "IWindup.cs");
            int sound = tell.IndexOf("AudioDirector.Play(warnSound, at);", Ordinal);
            int gate = tell.IndexOf("if (aim != null && !aim.AtPlayer) return;", Ordinal);
            int raise = tell.IndexOf("CombatWorld.RaiseCreatureWindup(who);", Ordinal);
            int log = tell.IndexOf("Playtest.PlaytestHooks.Warning(who, change);", Ordinal);
            Assert.GreaterOrEqual(sound, 0);
            Assert.Greater(gate, sound, "its sounds play whoever it is aimed at");
            Assert.Greater(raise, gate, "the visor's arc and the fight hold are for warnings at the player");
            Assert.Greater(log, gate, "the playtest log counts warnings at the player");
            foreach (string kind in CampFoes)
            {
                string text = Read("Creatures", kind + ".cs");
                StringAssert.IsMatch(@"public sealed class " + kind + @"\b[^{]*\bICampFoe\b", text, kind);
                StringAssert.Contains("_aim.AtPlayer ? _windup.Stage : WindupStage.None", text, kind + ": no amber arc for a warning at a soldier that cannot reach the player");
                StringAssert.Contains("_aim.Step(_windup.Stage, _camp.AfterPlayer, reaches);", text, kind + ": judged every frame by its own reach");
                StringAssert.IsMatch(@"WindupTell\.Tell\([^;]*_aim\);", text, kind);
                StringAssert.IsMatch(AwareOfThePlayer(kind), text, kind + ": the music and the fight are for a creature after the player");
                StringAssert.Contains("_camp.HurtBy(hit.By, Time.time);", text, kind + ": it goes after whoever hurt it");
                StringAssert.Contains(CalmedForThePlayer(kind), text, kind + ": a soldier's bullet never tells it where the player is");
                (string call, string guarded)? tells = TellsWhereThePlayerIs(kind);
                if (tells.HasValue)
                {
                    (string call, string guarded) = tells.Value;
                    int alerts = Regex.Matches(text, call).Count;
                    Assert.Greater(alerts, 0, kind);
                    Assert.AreEqual(alerts, Regex.Matches(text, guarded).Count, kind + ": only the player's own hit tells it where the player is");
                }
                else
                {
                    StringAssert.DoesNotContain("Brain.Alert(", text, kind + ": no hit gives its brain a place");
                    StringAssert.Contains("public void Hurt(double damage, AmbusherBody body)", Read("Creatures", kind + "Brain.cs"), kind + ": its hurt carries no place");
                }
                StringAssert.Contains("_reach.Busy(", text, kind + ": a fight with a soldier keeps what it was judged, and a tower over it pays nothing");
                StringAssert.Contains("CampFight.Join(this)", text, kind);
                StringAssert.Contains("CampFight.Leave(this)", text, kind);
            }
        }

        [Test]
        public void ASquadBusyWithACreature_StillAnswersThePlayer_AndStillAnnouncesAHeavyShot()
        {
            string combat = Read("AI", "MannequinCombat.cs");
            string beasts = Read("AI", "MannequinCombat.Beasts.cs");
            StringAssert.Contains("_owner.Struck += OnStruck;", combat);
            StringAssert.Contains("_owner.Struck -= OnStruck;", combat);
            StringAssert.Contains("if (hit.By == null) _playerHurtMeAt = Time.time;", beasts, "only the player's hit is one to answer");
            string pick = Body(beasts, "ICampFoe PickBeast(");
            StringAssert.Contains("SquadFoes.AnswersPlayer(", pick, "a soldier the player hurts leaves the creature for them");
            StringAssert.Contains("CampFight.InPlayAt(", pick, "out on a world, only on the solid ground round the player");
            // Part A: a heavy single shot must be announced, at a creature too (its round stops at the player first).
            StringAssert.Contains("else if (now >= _nextTriggerAt && _cfg.aimTell > 0f && !_telling)", combat);
            StringAssert.Contains("_tellLine.SetPosition(1, AimPoint);", combat, "the line shows where the shot will really go");
            // Every blow on soldiers reads where the bodies stand this frame.
            StringAssert.Contains("Physics.SyncTransforms();", Body(Read("Creatures", "CampFight.cs"), "public static int StrikeAt("));
        }

        [Test]
        public void ACreatureASoldierKills_IsStillHeardByWhoeverPaysForIt()
        {
            foreach (string kind in CampFoes)
            {
                string text = Read("Creatures", kind + ".cs");
                int died = text.IndexOf("CampFight.Died(this, hit);", Ordinal);
                Assert.GreaterOrEqual(died, 0, kind + ": its kill branch tells the camps' fight");
                int burst = text.IndexOf("Burst(", died, Ordinal);
                Assert.Greater(burst, died, kind + ": before its burst puts it away");
                Assert.Less(burst - died, 120, kind + ": in the same kill branch");
            }
            string director = Read("Tasks", "TaskDirector.cs");
            StringAssert.Contains("Creatures.CampFight.KilledByOthers += OnCreatureKilledByOthers;", director);
            StringAssert.Contains("Creatures.CampFight.KilledByOthers -= OnCreatureKilledByOthers;", director);
            string pay = Body(director, "void OnCreatureKilledByOthers(");
            StringAssert.Contains("TaskRules.KillIsYours(Now - hit.At)", pay, "only the player's kill within the assist time");
            StringAssert.Contains("creature.InReach", pay, "and only one it could have answered, as for a kill of their own");
            StringAssert.Contains("TaskRules.AssistLabel", pay, "said as an assist, with no feats");
            StringAssert.Contains("if (outcome.Zone != HitZone.Armour)", Body(director, "void OnCreatureHit("), "a glance off its armour is no share in the kill");
            StringAssert.Contains("if (!hit.Beat)", Body(director, "void OnEnemyDown("), "a soldier someone else finished is an assist too");
            StringAssert.Contains("CampFight.ResetStatics()", Read("Core", "GameBootstrap.cs"), "the list of creatures and the event are cleared with a run");
        }

        [Test]
        public void InItsCave_TheStalkerHearsSoldiersFire_AsLoudAsThePlayersShot_AndNothingElseHearsThem()
        {
            // Ralph loop pass 13: its camp side has an ear only in its cave; the practice range keeps the old rule.
            string stalker = Read("Creatures", "Stalker.cs");
            StringAssert.Contains("_camp.Ear = inCave ? _ear : null;", stalker);
            StringAssert.Contains("_camp.HeardIn = inCave ? InItsAir : null;", stalker);
            StringAssert.Contains("CaveStep.InCave(cave.Network, Held(cave, feet))", Body(stalker, "bool InItsAir("), "only soldiers in its cave's air");
            string update = Body(stalker, "void Update()");
            StringAssert.Contains("Brain.Hears(Body, senses)", update, "whether it hears the player is its brain's own sum, whomever it is after");
            StringAssert.Contains("inCave, inCave, Time.time, Brain.Feels(Body, senses))", update,
                                  "it picks a soldier out by ear only in its cave, and says when the player touches it");
            StringAssert.Contains("_ear.Memory = SoldierMemory;", update);
            StringAssert.Contains("senses.Noise = !inCave ? SoldierNoise : _camp.SeesPerson ? _ear.Loudness(Time.time - person.LastShotAt) : 0.0;", update,
                                  "a soldier it is after is as loud as a shot while it is heard, and silent while only remembered");
            int think = update.IndexOf("_camp.Think(", Ordinal), senses = update.IndexOf("StalkerSenses senses = Senses(", Ordinal);
            Assert.Greater(think, senses, "it asks whether it hears the player of the player's own senses, before they are the soldier's");

            // A soldier's shot is stamped before the round flies, so a creature it hurts judges the hurt as a shot.
            string combat = Read("AI", "MannequinCombat.cs");
            int stamp = combat.IndexOf("LastShotAt = now;", Ordinal), fire = combat.IndexOf("Ballistics.FireFromEnemy(", Ordinal);
            Assert.GreaterOrEqual(stamp, 0);
            Assert.Greater(fire, stamp);
            Assert.Less(fire - stamp, 300, "in the same shot");

            // The cave's stalker hears a soldier's shot by the suit's own figures for the player's shot: one dial for both.
            string caves = Read("Creatures", "CaveCreatures.cs");
            StringAssert.Contains("Spacewalk.SuitConfig.Load().stances", caves);
            StringAssert.Contains("stalker.ShotNoise = stances.shotHeard;", caves);
            StringAssert.Contains("stalker.ShotLoudFor = stances.shotLoudFor;", caves);
            StringAssert.Contains("stalker.SoldierMemory = rules.soldierMemory;", caves);

            // The camp side by ear: it picks out only soldiers it hears firing, in its cave's air, with no look.
            string camp = Read("Creatures", "CampFight.cs");
            string listen = Body(camp, "void Listen(");
            // A quiet soldier is passed over with no sum: by ear, one who has not fired lately (Noticeable is FiredLately for
            // an ear, CampFightRulesTests; pass 15 added feeling steps, which only the Ambusher's camp side does).
            StringAssert.Contains("Ear.Noticeable(since, gait)", listen);
            StringAssert.Contains("Gait gait = Ear.Feet ? c.Gait : Gait.Still;", listen, "how they move counts only for one that feels steps");
            StringAssert.Contains("Ear.StillAfter(heard, now - _personHeardAt)", listen);
            StringAssert.Contains("Hears(c, d, since, gait)", listen);
            StringAssert.Contains("ReferenceEquals(_person, _hurter) ? _hurterValid : Hears(_person, eye, now)", listen, "one sum for one who is both (the Deck review)");
            StringAssert.DoesNotContain("Clear(", listen, "no line of sight: it hears through the rock between rooms");
            StringAssert.Contains("HeardIn(CampFight.FeetOf(c))", camp);
            StringAssert.Contains("NoticeRange = Ear != null ? Ear.Reach : 0.0", camp);
            string hurtBy = Body(camp, "public void HurtBy(");
            StringAssert.Contains("Ear != null ? Hears(c, _eye, now) : Within(c, _eye, _sight)", hurtBy, "one who just shot it is judged by ear at once");
            StringAssert.Contains("if (c != _hurter || Ear != null)", hurtBy, "by ear every shot is judged at once, the same shooter's too (the Unity review)");
            StringAssert.Contains("Ear != null && !Ear.Feet, lured, Ear != null && Ear.Feet);", Body(camp, "public MannequinCombat Think(Component who, Vector3 eye, float sightRange, bool striking, bool seesPlayer, float playerDistance, bool onWorld,"),
                                  "the playtest log counts a turn to a soldier it heard fire (or felt walk, pass 15), and whether it was a lure");

            // Every other creature keeps its eyes, but the Ambusher, which feels steps through the ground (pass 15).
            foreach (string kind in CampFoes)
                if (kind != "Stalker" && kind != "Ambusher") StringAssert.DoesNotContain(".Ear =", Read("Creatures", kind + ".cs"), kind + " sees: it has no ear");
            StringAssert.Contains("_ear = new CampEar();", stalker, "the stalker's ear hears: it never feels steps");
            StringAssert.DoesNotContain("Feet = true", stalker);
            StringAssert.DoesNotContain("ByFeet", stalker, "and it measures soldiers to their chest, as before");

            // Its memory outlasts a squad's longest pause between bursts and the shot heard before it.
            Match pause = Regex.Match(Read("Dismemberment", "MannequinConfig.cs"), @"burstPause = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)");
            Assert.IsTrue(pause.Success, "the soldiers' pause between bursts");
            double longest = double.Parse(pause.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.Greater(new Creatures.CaveFieldRules().soldierMemory, longest + new Spacewalk.StanceRules().shotLoudFor);
        }

        [Test]
        public void ItsClickIsOnlyForThePlayer_ThePlayersTouchReachesItsCampSide_AndALureNamesTheRuleOnce()
        {
            // Ralph loop pass 13's three reviews, wired into the game.
            string stalker = Read("Creatures", "Stalker.cs");
            string update = Body(stalker, "void Update()");
            // The click is the player's tell: after a soldier its gills kick silently (the design and Unity reviews).
            string click = LineWith(update, "else if (orders.Took && orders.Mode != StalkerMode.Still");
            StringAssert.Contains("_camp.AfterPlayer", click);
            StringAssert.Contains("ClickSound", click);
            Assert.AreEqual(1, Regex.Matches(stalker, @"Play\(ClickSound").Count, "one place it clicks");

            string camp = Read("Creatures", "CampFight.cs");
            string think = Body(camp, "public MannequinCombat Think(Component who, Vector3 eye, float sightRange, bool striking, bool seesPlayer, float playerDistance, bool onWorld,");
            // The touch beats every hold and grudge (the design review): handed to the rules as it is.
            StringAssert.Contains("PlayerFelt = feelsPlayer,", think);
            // A turn held back never lands on a shot it no longer hears (the Unity review): between looks the candidate is
            // let go once their shot is no longer heard.
            StringAssert.Contains("!StillNoticed(_nearest, eye, now)", think);
            // By ear, still noticed is still the shot heard, with no sum of where they are (pass 15 kept it so).
            StringAssert.Contains("if (!Ear.Feet) return Ear.FiredLately(since);", Body(camp, "bool StillNoticed("));
            // A lure: by ear, with the player in its ears a moment ago; it raises the line's event and the log's count.
            StringAssert.Contains("if (AfterPlayer && seesPlayer) _playerSensedAt = now;", think);
            StringAssert.Contains("CampEar.Lured(true, !AfterPlayer, _quarry.ByHurt, now - _playerSensedAt)", think);
            // The line names a lure by feel too (pass 15's design review: the Ambusher's rule is the stalker's, the nearest
            // sound, steps or shots), so the turn is never a hidden rule.
            StringAssert.Contains("if (lured) CombatWorld.RaiseCreatureLured(playerDistance);", think);
            int sensed = think.IndexOf("_playerSensedAt = now;", Ordinal), step = think.IndexOf("_quarry.Step(view", Ordinal);
            Assert.Less(sensed, step, "the player in its ears is stamped before the turn is made");
            // Its looks by ear are measured on their own (the Deck review).
            StringAssert.Contains("new ProfilerMarker(\"OA.Cave.Ear\")", camp);
            StringAssert.Contains("using ((Ear.Feet ? FeelMarker : EarMarker).Auto()) Listen(eye, notices, now);", Body(camp, "void Look("));
            // And a look by feel on its own (pass 15's Deck review).
            StringAssert.Contains("new ProfilerMarker(\"OA.Sand.Feel\")", camp);

            // The line names the rule over the crosshair, with the aim lines' limits and memory; never a save mid-fight.
            string marker = Read("UI", "HitMarker.cs");
            StringAssert.Contains("CombatWorld.CreatureLured += OnLured;", marker);
            StringAssert.Contains("CombatWorld.CreatureLured -= OnLured;", marker);
            string onLured = Body(marker, "void OnLured(");
            StringAssert.Contains("LureLine.Shows(FeelSettings.GuideTips, playerDistance)", onLured);
            StringAssert.Contains("Lines.Tell(LureLine.Key, Time.unscaledTime)", onLured);
            StringAssert.Contains("PlayerPrefs.SetString(AimKey, Lines.Store());", onLured);
            StringAssert.Contains("_aim.text = LureLine.Words;", onLured);
            StringAssert.Contains("PlaytestHooks.LureLine()", onLured);
            StringAssert.DoesNotContain("PlayerPrefs.Save", marker);
            // The event is long-lived, like the sighting's: a world's reset leaves its listener alone.
            string world = Read("AI", "CombatWorld.cs");
            StringAssert.Contains("public static event Action<float> CreatureLured;", world);
            StringAssert.DoesNotContain("CreatureLured", Body(world, "public static void Reset()"));
        }

        [Test]
        public void TheAmbusher_FeelsSoldiersSteps_AndItsJawsAndHoldLandOnThem()
        {
            // Ralph loop pass 15: the Ambusher of the sand takes part in the camps' fight by pass 10's rules, read by feel.
            string worm = Read("Creatures", "Ambusher.cs");
            StringAssert.Contains("readonly CampEar _ear = new CampEar { Feet = true };", worm, "it feels steps and shots through the ground");
            string build = Body(worm, "void Build(");
            StringAssert.Contains("_camp.Ear = _ear;", build);
            StringAssert.Contains("_camp.ByFeet = true;", build, "measured to their feet, as its brain measures the player");
            // On a world it feels only a soldier it could come up and strike: the player's own test, standing, never on jets,
            // and anywhere in the practice range (AmbusherAndTheCampsTests: one firing from the rock beside its sand is never
            // gone after).
            StringAssert.Contains("_camp.HeardIn = CanComeTo;", build);
            string canCome = Body(worm, "bool CanComeTo(");
            StringAssert.Contains("if (!(Footing is LandFooting land) || land.World == null) return true;", canCome);
            StringAssert.Contains("can = !CannotCome(land, feet, home, onJets: false, standing: true, Mathf.Max(1, LooksAFrame - _looked), out looks, out sure);", canCome);
            StringAssert.Contains("return CannotCome(land, feet, home, CombatWorld.PlayerOnJets, standing, BurrowGround.MostLooks, out _, out _);",
                                  Body(worm, "bool CannotCome(LandFooting land, Vector3 feet, Vector3 home)"), "the player and a soldier are judged by the same sums");
            // The Deck review: someone further off than it ever goes is a sum and takes no place in its memory; a place off its
            // sand is kept for as long as it lives (its sand and hole never change), and only one that took the rings; the
            // looks a frame are shared by every worm, and a place left unjudged is not felt, and is never kept.
            Assert.Less(canCome.IndexOf("BurrowGround.HeldBack(", Ordinal), canCome.IndexOf("for (int i = 0; i < _placesKept; i++)", Ordinal), "the sum before the memory");
            Assert.Less(canCome.IndexOf("for (int i = 0; i < _placesKept; i++)", Ordinal), canCome.IndexOf("using (ReachMarker.Auto())", Ordinal), "the memory before the sums");
            StringAssert.Contains("if (_lookedOn != Time.frameCount) { _lookedOn = Time.frameCount; _looked = 0; }", canCome);
            StringAssert.Contains("if (!sure) return false;", canCome);
            StringAssert.Contains("if (looks > 1)", canCome);
            Assert.Less(canCome.IndexOf("if (!sure) return false;", Ordinal), canCome.IndexOf("_places[_nextPlace] =", Ordinal), "an unsure answer is never kept");
            StringAssert.Contains("const int LooksAFrame = 2 * BurrowGround.MostLooks;", worm);
            StringAssert.Contains("static int _lookedOn = -1, _looked;", worm, "between every worm");
            StringAssert.Contains("readonly JudgedPlace[] _places = new JudgedPlace[16];", worm);
            StringAssert.DoesNotContain("Until", Body(worm, "struct JudgedPlace"), "no expiry");
            StringAssert.Contains("new ProfilerMarker(\"OA.Sand.Reach\")", worm);
            // Its own look at the player's reach never falls on the frame its camp side looks (the hunter's rule), and runs on
            // its quarter-second clock only, not every frame of a strike.
            string look = Body(worm, "void Update()");
            StringAssert.Contains("bool clock = Time.time >= _nextLook && !(hostile && _camp.LooksNow(Time.time));", look);
            int clock = look.IndexOf("if (clock)", Ordinal);
            Assert.Greater(clock, 0);
            Assert.Greater(look.IndexOf("_cannotCome = hostile && land != null && CannotCome(land, feet, home);", Ordinal), clock, "the sand's sums on the clock only");
            // Every shot that hurts it is judged by feel at once, so a soldier it could never come to never turns it by a grudge.
            string camp = Read("Creatures", "CampFight.cs");
            StringAssert.Contains("=> Ear.InEarshot(distance, sinceShot, gait) && (HeardIn == null || HeardIn(CampFight.FeetOf(c)));", camp);
            StringAssert.Contains("if (c != _hurter || Ear != null) _hurterValid = InPlay && now >= RestUntil && (Ear != null ? Hears(c, _eye, now) : Within(c, _eye, _sight));", camp,
                                  "and a soldier's hurt never turns it while it rests from the camps");
            string update = Body(worm, "void Update()");
            // Its feel of a soldier is its feel of the player: the same range, cut by its feelers lost, the same memory.
            StringAssert.Contains("_ear.Hearing = _rules.huntRange * Body.FeelShare;", update);
            StringAssert.Contains("_ear.Memory = AmbusherBrain.LoseAfter;", update);
            StringAssert.Contains("_ear.Close = _rules.closeRange;", update, "anyone right at its hole is felt, standing or not");
            // Whom it is after never changes while it rears, strikes or holds; the player right at its hole beats every grudge.
            StringAssert.Contains("Brain.Answering || _held != null", update);
            StringAssert.Contains("playerAcross < _rules.closeRange);", update);
            int felt = update.IndexOf("_felt = hostile &&", Ordinal), think = update.IndexOf("_camp.Think(", Ordinal);
            int swap = update.IndexOf("senses.Player = D(transform.InverseTransformPoint(theirs));", Ordinal);
            Assert.Greater(think, felt, "whether it feels the player is its own sum of the player's senses, before a soldier takes their place");
            Assert.Greater(swap, think, "its senses are the soldier's only once the camp side has said so");
            StringAssert.Contains("senses.Noise = _camp.SeesPerson ? _ear.Loudness(Time.time - person.LastShotAt, person.Gait) : 0.0;", update,
                                  "as loud as their steps or their shot while it feels them, silent while it only remembers them");
            StringAssert.DoesNotContain("CrawlNoise", worm, "a soldier off their feet is left alone, not felt as a crawl (pass 15's squad model)");
            // A soldier put away with their camp in the middle of its strike or hold (the Unity review): their last place,
            // silent, never the player's senses in their place.
            int gone = update.IndexOf("else if (!ReferenceEquals(person, null))", Ordinal);
            Assert.Greater(gone, update.IndexOf("if (person != null)", Ordinal));
            StringAssert.Contains("senses.Player = D(transform.InverseTransformPoint(parent != null ? parent.TransformPoint(_personAt) : _personAt));", update.Substring(gone));
            StringAssert.Contains("_personAt = parent != null ? parent.InverseTransformPoint(theirs) : theirs;", update);
            StringAssert.Contains("if (orders.Landed) Land(orders, eye, hostile, feet, person);", update);
            StringAssert.Contains("if (orders.Holding) Hold(orders, eye, hostile, person);", update);

            // Its jaws land on whoever stands in them (pass 10's strike, never through a wall), the one it took held by the
            // piece they closed on; nobody else in them is taken twice.
            string land = Body(worm, "void Land(");
            StringAssert.Contains("bool tookSoldier = CampFight.Fighter(person) && orders.Bite > 0.0;", land, "never a soldier put away or fallen");
            StringAssert.Contains("float bite = ReferenceEquals(person, null) ? (float)orders.Bite", land,
                                  "striking at a soldier, even one since put away, the player is bitten only from where they stand");
            StringAssert.Contains("CampFight.StrikePerson(this, _camp, person, jaws, from, transform.position - jaws, CampFight.Rules.jaws, out int piece);", land);
            StringAssert.Contains("CampFight.StrikeAt(this, _camp, jaws, from, CampFight.Rules.jaws, _rules.biteRadius, tookSoldier ? person : null);", land);
            StringAssert.Contains("person.Owner.Model.OnBody((BodyPartId)piece)", land, "held by a piece still on them");
            StringAssert.Contains("Brain.BiteHits(", land, "the player in its jaws while it strikes at a soldier is bitten, by its own reach");
            // A soldier held is kept down, dragged and chewed on that piece, and let go of once it comes off or they are gone.
            string hold = Body(worm, "void Hold(");
            StringAssert.Contains("_held.HeldByCreature(pull);", hold);
            // By reference, so a soldier put away while held ends the hold and never hands it to the player (the Unity review).
            StringAssert.Contains("if (ReferenceEquals(_held, null))", hold);
            StringAssert.Contains("if (!ReferenceEquals(person, null))", hold);
            StringAssert.Contains("if (!ReferenceEquals(_held, person) || !CampFight.Fighter(_held))", hold);
            string endHold = Body(worm, "void EndHold(");
            StringAssert.Contains("if (ReferenceEquals(_held, null)) return;", endHold);
            StringAssert.Contains("if (_held != null) _held.LetGoByCreature();", endHold, "free at once, not dragged on");
            StringAssert.Contains("if (!ReferenceEquals(_held, null) && orders.Mode != AmbusherMode.Hold)", update);
            StringAssert.Contains("CampFight.Chew(this, _camp, _held, _heldPiece, HeadPoint(), CampFight.Rules.chew);", hold);
            StringAssert.Contains("Brain.LetGo();", hold);
            StringAssert.Contains("EndHold(Playtest.HoldEnd.Gone, false);", Body(worm, "void OnDisable()"), "a hold ends when it is put away, with no rest");
            StringAssert.Contains("EndHold(Playtest.HoldEnd.Gone, false);", Body(worm, "void Burst("), "and when it dies");
            // Wholly under the ground a soldier has nothing to aim at: the point is under its hole, which no line reaches.
            string aimPoint = Body(worm, "public Vector3 AimPoint");
            StringAssert.Contains("Brain.Buried", aimPoint);
            // Out of it from the line its hits are refused by (both reviews): waiting at its hole, its head is shown. Rising,
            // the sand breaking over its head is seen just over the ground (pass 15's squad model), and nothing deeper is.
            StringAssert.Contains("if (Brain.Mode == AmbusherMode.Rise && _pose.NodePosition[0].Y < ShownAbove)", aimPoint);
            StringAssert.Contains("return AmbusherLayout.SandBreaks(_pose.NodePosition[0].Y) ? transform.position + up * SandBreakAt : transform.position - up;", aimPoint);
            Assert.IsTrue(Creatures.AmbusherLayout.SandBreaks(-Creatures.AmbusherLayout.HeadHalfHeight + 0.01), "the top of its head at the ground");
            Assert.IsFalse(Creatures.AmbusherLayout.SandBreaks(-Creatures.AmbusherLayout.HeadHalfHeight - 0.01), "deeper, nothing shows");
            StringAssert.Contains("const float SandBreakAt = 0.1f;", worm, "over the ground, where a soldier's line of sight can reach");
            StringAssert.Contains("const double ShownAbove = 0.0;", worm);
            StringAssert.Contains("(Brain.Mode == AmbusherMode.Rise && _pose.NodePosition[0].Y < 0.0)", Body(worm, "public HitOutcome TakeHit("),
                                  "the same line: a soldier sees the sand break, but nothing reaches it until its head is out");
            // It gives the camps up for a while (pass 15's squad model, CampRest): after a hold on a soldier ends, however it
            // ends, and after its goes at soldiers that took nobody; the camp side then feels none of them.
            StringAssert.Contains("_rest.HoldEnded(Time.time, CampFight.Rules);", endHold);
            Assert.Less(endHold.IndexOf("if (!rest) return;", Ordinal), endHold.IndexOf("_rest.HoldEnded(", Ordinal), "never for a worm put away or dead");
            StringAssert.Contains("_camp.RestUntil = (float)_rest.Until;", Body(worm, "void Rested("));
            StringAssert.Contains("Playtest.PlaytestHooks.CampRest(this, afterHold, CampFight.Rules.campRestSeconds);", Body(worm, "void Rested("));
            StringAssert.Contains("if (orders.Mode == AmbusherMode.Withdraw && _lastMode != AmbusherMode.Hold && !ReferenceEquals(person, null)", update,
                                  "going back under at a soldier, not after a hold");
            StringAssert.Contains("&& _rest.WentUnder(Time.time, CampFight.Rules)) Rested(false);", update);
            Assert.Less(update.IndexOf("_rest.WentUnder(", Ordinal), update.IndexOf("_lastMode = orders.Mode;", Ordinal), "judged against the mode it was in");
            StringAssert.Contains("if (!InPlay || now < RestUntil)", Body(camp, "public MannequinCombat Think(Component who, Vector3 eye, float sightRange, bool striking, bool seesPlayer, float playerDistance, bool onWorld"),
                                  "resting, it notices no soldier and lets go of the one it was after");
            StringAssert.Contains("public bool LooksNow(float now) => InPlay && now >= RestUntil && now >= _nextLook;", camp, "and spends no looks on them");
            // A fight with a soldier keeps its pay judgement, and someone it cannot come to is out of its reach at once.
            StringAssert.Contains("if (hostile && !_camp.AfterPlayer) _reach.Busy(_cannotCome,", Body(worm, "void Watch("));

            // A soldier's steps and shots are the player's own figures: one dial for both.
            string landWake = Read("Creatures", "LandCreatures.cs");
            StringAssert.Contains("ambusher.SoldierNoise = stances.walkHeard;", landWake);
            StringAssert.Contains("ambusher.ShotNoise = stances.shotHeard;", landWake);
            StringAssert.Contains("ambusher.ShotLoudFor = stances.shotLoudFor;", landWake);
            StringAssert.DoesNotContain("CrawlNoise", landWake);

            // The rule tests' copy of a soldier's shin (AmbusherAndTheCampsTests) and of their walking pace.
            string config = Read("Dismemberment", "MannequinConfig.cs");
            StringAssert.Contains("public float shinHp = 50f;", config);
            StringAssert.Contains("public float walkSpeed = 2.0f;", config);

            // Held in its jaws a soldier cannot walk or shoot, and being held never gives the player away.
            string beasts = Read("AI", "MannequinCombat.Beasts.cs");
            string held = Body(beasts, "public void HeldByCreature(");
            StringAssert.Contains("KnockDown(Vector3.zero, HeldFor, CampFight.Rules.shoveFriction, false);", held);
            StringAssert.Contains("_loco.Drag(drag);", held);
            StringAssert.DoesNotContain("Noticed", held);
            StringAssert.Contains("_loco.CurrentSpeed > WalkingLeast", beasts, "walking is felt as the player's walk");
            StringAssert.Contains("public Gait Gait => _owner != null && _owner.State != MovementState.Intact && _owner.State != MovementState.OneLeg ? Gait.Down", beasts,
                                  "off their feet for good, moving or not, is left alone (pass 15's squad model)");
            StringAssert.Contains(": Walking ? Gait.Walking : Gait.Still;", beasts);
            // A hold's lapse outlasts Unity's longest frame (the Unity review), and the creature letting go ends the drag at once.
            StringAssert.Contains("static float HeldFor => Mathf.Max(0.15f, Time.maximumDeltaTime + 0.05f);", beasts);
            StringAssert.Contains("_loco.StopDrag();", Body(beasts, "public void LetGoByCreature("));
            string slide = Read("Dismemberment", "MannequinLocomotion.cs");
            StringAssert.Contains("public void Drag(Vector3 velocity)", slide);
            StringAssert.Contains("static float DragLapse => Mathf.Max(0.1f, Time.maximumDeltaTime + 0.05f);", slide);
            StringAssert.Contains("public void StopDrag() => _dragUntil = -1f;", slide);
            // A chew lands on the piece it holds, through the soldier's own rules, and is never the player's hit.
            string chew = Body(camp, "public static bool Chew(");
            StringAssert.Contains("Damage[piece] = Math.Max(0f, blow.damage);", chew, "only the piece it holds");
            StringAssert.Contains("Deliver(by, side, c, piece, false, blow, at - from, at, false);", chew, "never a knock: they are held down already");
            StringAssert.Contains("m.ApplyHit(part, hit);", Body(camp, "static void Deliver("), "through the soldier's own rules");
        }

        // ------------------------------------------------------------------ reading the code

        static string Read(string folder, string file) => File.ReadAllText(Path.Combine(RuntimeFolder(), folder, file));

        static string LineWith(string text, string start)
        {
            int at = text.IndexOf(start, Ordinal);
            Assert.GreaterOrEqual(at, 0, start);
            int end = text.IndexOf('\n', at);
            return end < 0 ? text.Substring(at) : text.Substring(at, end - at);
        }

        /// <summary>A method's text, from its signature to the closing brace at its own indent.</summary>
        static string Body(string text, string signature)
        {
            int at = text.IndexOf(signature, Ordinal);
            Assert.GreaterOrEqual(at, 0, signature);
            int lineStart = text.LastIndexOf('\n', at) + 1;
            string indent = text.Substring(lineStart, at - lineStart);
            int end = text.IndexOf("\n" + indent + "}", at, Ordinal);
            Assert.Greater(end, at, signature + ": its closing brace");
            return text.Substring(at, end - at);
        }

        static string RuntimeFolder()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 10 && dir != null; i++)
            {
                foreach (string candidate in new[] { Path.Combine(dir, "Assets", "OrbitalAnte", "Scripts", "Runtime"), Path.Combine(dir, "unity", "Assets", "OrbitalAnte", "Scripts", "Runtime") })
                    if (Directory.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "OrbitalAnte", "Scripts", "Runtime");
        }
    }
}
