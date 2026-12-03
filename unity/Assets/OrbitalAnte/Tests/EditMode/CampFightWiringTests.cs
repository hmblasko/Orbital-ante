using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// The Unity side of the camps' fight with the creatures (Ralph loop pass 10; the Blind stalker of the caves joined it in
    /// pass 11, the Cave hunter in pass 12), held by reading the game's code: it needs the engine to run, so its promises are
    /// checked where they are written. A soldier's bullet stops at one of the six and says who fired it; nothing a soldier or a creature does to the other is the player's hit; a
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
        /// The creatures that fight the camps: the four of the land, and the caves' two, the Blind stalker (pass 11) and the
        /// Cave hunter (pass 12).
        /// </summary>
        static readonly string[] CampFoes = { "Walker", "Roller", "Screamer", "Stalker", "Hunter" };
        /// <summary>The rest, which take no part in it: soldiers' bullets pass through them, as before.</summary>
        static readonly string[] Others = { "Ambusher", "Maw", "Biter" };

        /// <summary>
        /// How each camp foe's brain is told where the player is, and the guard that keeps it to the player's own hit: the
        /// land's are alerted; the Blind stalker is told where its hurt came from (it cannot see, so it is the place it goes to).
        /// </summary>
        static (string call, string guarded) TellsWhereThePlayerIs(string kind) => kind == "Stalker"
            ? (@"Brain\.Hurt\(", @"if \(byPlayer && hostile\) Brain\.Hurt\(")
            : (@"Brain\.Alert\(\);", @"if \((hit\.By == null|byPlayer)\) Brain\.Alert\(\);");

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
                StringAssert.IsMatch(@"public bool AwareOfPlayer => Alive && _camp\.AfterPlayer", text, kind + ": the music and the fight are for a creature after the player");
                StringAssert.Contains("_camp.HurtBy(hit.By, Time.time);", text, kind + ": it goes after whoever hurt it");
                StringAssert.Contains("if (_camp.LeftPeople) Brain.Calm(Time.time - _camp.PlayerHurtAt);", text, kind + ": a soldier's bullet never tells it where the player is");
                (string call, string guarded) = TellsWhereThePlayerIs(kind);
                int alerts = Regex.Matches(text, call).Count;
                Assert.Greater(alerts, 0, kind);
                Assert.AreEqual(alerts, Regex.Matches(text, guarded).Count, kind + ": only the player's own hit tells it where the player is");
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
            StringAssert.Contains("Ear.FiredLately(since)", listen);
            StringAssert.Contains("Ear.StillAfter(heard, now - _personHeardAt)", listen);
            StringAssert.Contains("Hears(c, d, since)", listen);
            StringAssert.Contains("ReferenceEquals(_person, _hurter) ? _hurterValid : Hears(_person, eye, now)", listen, "one sum for one who is both (the Deck review)");
            StringAssert.DoesNotContain("Clear(", listen, "no line of sight: it hears through the rock between rooms");
            StringAssert.Contains("HeardIn(CampFight.FeetOf(c))", camp);
            StringAssert.Contains("NoticeRange = Ear != null ? Ear.Reach : 0.0", camp);
            string hurtBy = Body(camp, "public void HurtBy(");
            StringAssert.Contains("Ear != null ? Hears(c, _eye, now) : Within(c, _eye, _sight)", hurtBy, "one who just shot it is judged by ear at once");
            StringAssert.Contains("if (c != _hurter || Ear != null)", hurtBy, "by ear every shot is judged at once, the same shooter's too (the Unity review)");
            StringAssert.Contains("Ear != null, lured);", Body(camp, "public MannequinCombat Think(Component who, Vector3 eye, float sightRange, bool striking, bool seesPlayer, float playerDistance, bool onWorld,"),
                                  "the playtest log counts a turn to a soldier it heard fire, and whether it was a lure");

            // Every other creature keeps its eyes.
            foreach (string kind in CampFoes)
                if (kind != "Stalker") StringAssert.DoesNotContain(".Ear =", Read("Creatures", kind + ".cs"), kind + " sees: it has no ear");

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
            StringAssert.Contains("!Ear.FiredLately(now - _nearest.LastShotAt)", think);
            // A lure: by ear, with the player in its ears a moment ago; it raises the line's event and the log's count.
            StringAssert.Contains("if (AfterPlayer && seesPlayer) _playerSensedAt = now;", think);
            StringAssert.Contains("CampEar.Lured(true, !AfterPlayer, _quarry.ByHurt, now - _playerSensedAt)", think);
            StringAssert.Contains("if (lured) CombatWorld.RaiseCreatureLured(playerDistance);", think);
            int sensed = think.IndexOf("_playerSensedAt = now;", Ordinal), step = think.IndexOf("_quarry.Step(view", Ordinal);
            Assert.Less(sensed, step, "the player in its ears is stamped before the turn is made");
            // Its looks by ear are measured on their own (the Deck review).
            StringAssert.Contains("new ProfilerMarker(\"OA.Cave.Ear\")", camp);
            StringAssert.Contains("using (EarMarker.Auto()) Listen(eye, notices, now);", Body(camp, "void Look("));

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
