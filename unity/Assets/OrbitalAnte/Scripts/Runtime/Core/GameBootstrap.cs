using OrbitalAnte.Arena;
using OrbitalAnte.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace OrbitalAnte.Core
{
    /// <summary>
    /// Starts the game. One of these lives in the scene (the setup tool puts it there); if a scene has none,
    /// one is created automatically, so pressing Play in any scene works.
    ///
    /// It owns the menus and builds or tears down the world. Restart and "quit to menu" rebuild the world in
    /// place rather than reloading a scene.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        Transform _uiRoot;
        MainMenu _mainMenu;
        PauseMenu _pauseMenu;
        Hud _hud;
        Camera _menuCamera;
        AudioListener _menuListener;
        GameObject _world;
        TestArena _arena;
        Space.SolarSystemWorld _space;
        TimeFx _timeFx;
        Combat.DeepBreathFx _deepBreath;
        Combat.GunLadderFx _gunLadder;
        Tasks.AnteLoop _anteLoop;
        Combat.RunPerksFx _runPerks;
        Tasks.RunGuideFx _guide;
        Perf.PerfMonitor _perf;
        double _unsavedSeconds;
        Audio.AudioDemoSequence _audioShowcase;
        Items.EnvelopeDirector _envelopes;
        CollectionPage _collection;

        public TestArena Arena => _arena;
        public Space.SolarSystemWorld Space => _space;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Unity can keep static values between Play sessions; start clean every time.
            Instance = null;
            GameSession.ResetStatics();
            OrbitalAnte.Ship.PlayerBurstFx.ResetStatics();
            CombatEvents.ResetStatics();
            Hud.ResetStatics();
            HitMarker.ResetStatics();
            Audio.AudioDirector.ResetStatics();
            Audio.AudioDemoSequence.ResetStatics();
            Audio.AudioDebugPanel.ResetStatics();
            Dismemberment.Mannequin.ResetStatics();
            Dismemberment.GibManager.ResetStatics();
            Gore.GoreFx.ResetStatics();
            Weapons.Weapon.ResetStatics();
            Weapons.WeaponFx.ResetStatics();
            AI.CombatWorld.Reset();
            Content.ContentDatabase.ResetStatics();
            Save.SaveSystem.ResetStatics();
            Perf.PerfMonitor.ResetStatics();
            OrbitalAnte.Space.SolarSystem.ResetStatics();
            OrbitalAnte.Space.CelestialBody.ResetStatics();
            Planets.PlanetWorld.ResetStatics();
            Planets.PlanetJobs.ResetStatics();
            Planets.PlanetMaterials.ResetStatics();
            Planets.PlanetSurface.ResetStatics();
            Planets.FeatureMeshes.ResetStatics();
            OrbitalAnte.Ship.ShipConfig.ResetStatics();
            OrbitalAnte.Ship.ShipMeshes.ResetStatics();
            OrbitalAnte.Look.LookConfig.ResetStatics();
            OrbitalAnte.Look.PostFx.ResetStatics();
            OrbitalAnte.Look.ModelLibrary.ResetStatics();
            OrbitalAnte.Look.ModelDetail.ResetStatics();
            OrbitalAnte.Launch.LaunchConfig.ResetStatics();
            OrbitalAnte.Launch.HeatShimmerFx.ResetStatics();
            OrbitalAnte.Cockpit.CockpitConfig.ResetStatics();
            OrbitalAnte.Spacewalk.SuitConfig.ResetStatics();
            OrbitalAnte.Enemies.EnemyConfig.ResetStatics();
            OrbitalAnte.Bases.PlanetBases.ResetStatics();
            OrbitalAnte.Combat.DeepBreathConfig.ResetStatics();
            OrbitalAnte.Combat.DeepBreathFx.ResetStatics();
            OrbitalAnte.Combat.GunLadderConfig.ResetStatics();
            OrbitalAnte.Melee.MeleeConfig.ResetStatics();
            OrbitalAnte.Melee.MeleeItem.ResetStatics();
            OrbitalAnte.Combat.GunLadderFx.ResetStatics();
            OrbitalAnte.Rover.RoverConfig.ResetStatics();
            OrbitalAnte.Creatures.CreatureConfig.ResetStatics();
            OrbitalAnte.Creatures.Walker.ResetStatics();
            OrbitalAnte.Creatures.Roller.ResetStatics();
            OrbitalAnte.Creatures.Hunter.ResetStatics();
            OrbitalAnte.Creatures.Screamer.ResetStatics();
            OrbitalAnte.Creatures.Stalker.ResetStatics();
            OrbitalAnte.Creatures.Ambusher.ResetStatics();
            OrbitalAnte.Creatures.Maw.ResetStatics();
            OrbitalAnte.Creatures.Biter.ResetStatics();
            OrbitalAnte.Creatures.ScreamRings.ResetStatics();
            OrbitalAnte.Creatures.WalkerChunk.ResetStatics();
            OrbitalAnte.Creatures.CampFight.ResetStatics();
            AI.MannequinCombat.ResetStatics();
            OrbitalAnte.Ship.Astronaut.ResetStatics();
            OrbitalAnte.Items.EnvelopeDirector.ResetStatics();
            OrbitalAnte.Enemies.EnemySpawner.ResetStatics();
            WorldOffers.ResetStatics();
            OrbitalAnte.Tasks.TaskConfig.ResetStatics();
            OrbitalAnte.Tasks.AnteLoop.ResetStatics();
            Combat.RunEffects.ResetStatics();
            Combat.RunPerksFx.ResetStatics();
            OrbitalAnte.Tasks.TaskDirector.ResetStatics();
            Playtest.PlaytestHooks.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureExists()
        {
            if (Instance != null) return;
            // Automated tests build their own little worlds and do not want the whole game on top.
            if (SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;
            if (FindAnyObjectByType<GameBootstrap>() != null) return;
            new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Perf.PerformanceBudget.Load().Apply();
            Layers.Configure();
            GameInput.Initialize();
            Save.SaveSystem.Load();
            Content.ContentDatabase.Load();
            _perf = gameObject.AddComponent<Perf.PerfMonitor>();
            SilenceSceneLeftovers();
            // Sound before menus, so the first button already has its click.
            Audio.AudioDirector.Create(transform);
            gameObject.AddComponent<Audio.GameAudioHooks>();
            gameObject.AddComponent<Audio.AudioDebugPanel>();
            BuildUi();
            _timeFx = gameObject.AddComponent<TimeFx>();
            // Deep Breath lives here, not on a player, so it works the same wherever the on-foot controls are
            // live: the combat arena, walking the cabin, and outside the ship in the solar system.
            _deepBreath = gameObject.AddComponent<Combat.DeepBreathFx>();
            // The gun ladder lives here too, so kills count wherever you fight and the ladder ends with the run.
            _gunLadder = gameObject.AddComponent<Combat.GunLadderFx>();
            // The ante loop too: its timer, score and the card between antes outlive any one world.
            _anteLoop = gameObject.AddComponent<Tasks.AnteLoop>();
            // The perks that answer kills (heals, rounds back, double ladder kills), next to the ladder they feed.
            _runPerks = gameObject.AddComponent<Combat.RunPerksFx>();
            // The playtest log (Ralph loop pass 9): what each run was like, written to a file for counting playtests.
            // The editor and development builds only; a release build has no recorder, so every hook returns at once.
            if (Playtest.PlaytestHooks.Allowed) gameObject.AddComponent<Playtest.PlaytestRecorder>();
            _anteLoop.Menu = _pauseMenu;
            _anteLoop.Envelopes = _envelopes;
            _pauseMenu.CanEndAnte = _anteLoop.CanEndAnte;
            _pauseMenu.EndAnte = _anteLoop.EndAnteNow;
            _pauseMenu.StartNextAnte = _anteLoop.StartNextAnte;
            // The goal card, the clock waiting for liftoff, first-run tips and the "left to score here" line.
            _guide = gameObject.AddComponent<Tasks.RunGuideFx>();
            _guide.Loop = _anteLoop;
            _guide.Menu = _pauseMenu;
            _guide.Envelopes = _envelopes;
            // Bloom, tone mapping, colour grade and smoothed edges, for every camera the game makes.
            OrbitalAnte.Look.PostFx.Ensure(gameObject, OrbitalAnte.Look.LookConfig.Load());

            GameSession.PauseChanged += OnPauseChanged;
            ShowMainMenu();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                GameSession.PauseChanged -= OnPauseChanged;
                Instance = null;
            }
        }

        /// <summary>
        /// A scene made with Unity's default template has its own camera and light. The game builds its own,
        /// so anything already in the scene is switched off to avoid doubles.
        /// </summary>
        void SilenceSceneLeftovers()
        {
            foreach (Camera cam in OrbitalAnte.Core.SceneQuery.All<Camera>()) cam.gameObject.SetActive(false);
            foreach (Light light in OrbitalAnte.Core.SceneQuery.All<Light>()) light.gameObject.SetActive(false);
            foreach (AudioListener listener in OrbitalAnte.Core.SceneQuery.All<AudioListener>()) listener.enabled = false;
            foreach (EventSystem es in OrbitalAnte.Core.SceneQuery.All<EventSystem>()) es.gameObject.SetActive(false);
        }

        void BuildUi()
        {
            _uiRoot = new GameObject("UI").transform;
            _uiRoot.SetParent(transform, false);

            // Event system wired to our own UI actions, so menus work with mouse, keyboard and controller.
            var esGo = new GameObject("EventSystem");
            esGo.transform.SetParent(_uiRoot, false);
            esGo.AddComponent<EventSystem>();
            var module = esGo.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = GameInput.Asset;
            module.move = InputActionReference.Create(GameInput.UiNavigate);
            module.submit = InputActionReference.Create(GameInput.UiSubmit);
            module.cancel = InputActionReference.Create(GameInput.UiCancel);
            module.point = InputActionReference.Create(GameInput.UiPoint);
            module.leftClick = InputActionReference.Create(GameInput.UiClick);
            module.scrollWheel = InputActionReference.Create(GameInput.UiScroll);
            GameInput.UI.Enable();

            // A plain camera so the title screen has a backdrop.
            var camGo = new GameObject("MenuCamera");
            camGo.transform.SetParent(transform, false);
            _menuCamera = camGo.AddComponent<Camera>();
            _menuCamera.clearFlags = CameraClearFlags.SolidColor;
            _menuCamera.backgroundColor = new Color(0.07f, 0.06f, 0.10f);
            _menuCamera.cullingMask = 0;
            _menuListener = camGo.AddComponent<AudioListener>();

            var hudGo = new GameObject("HudController");
            hudGo.transform.SetParent(_uiRoot, false);
            _hud = hudGo.AddComponent<Hud>();
            _hud.Build(_uiRoot);

            var menuGo = new GameObject("MainMenuController");
            menuGo.transform.SetParent(_uiRoot, false);
            _mainMenu = menuGo.AddComponent<MainMenu>();
            _mainMenu.Build(_uiRoot);
            _mainMenu.PlayRequested = scenario => StartRun(GameSession.NewRandomSeed(), scenario);
            _mainMenu.ReplayRequested = StartRun;
            _mainMenu.QuitRequested = QuitToDesktop;

            // Envelopes: one sealed at every run start, opened after Ante 9; the collection keeps the prizes.
            _envelopes = gameObject.AddComponent<Items.EnvelopeDirector>();
            _envelopes.Build(_uiRoot);
            var collectionGo = new GameObject("CollectionController");
            collectionGo.transform.SetParent(_uiRoot, false);
            _collection = collectionGo.AddComponent<CollectionPage>();
            _collection.Build(_uiRoot);
            _collection.BackRequested = () =>
            {
                _collection.SetVisible(false);
                _mainMenu.SetVisible(true);
            };
            _mainMenu.CollectionRequested = () =>
            {
                _mainMenu.SetVisible(false);
                _collection.SetVisible(true);
            };

            var showcaseGo = new GameObject("AudioShowcaseController");
            showcaseGo.transform.SetParent(_uiRoot, false);
            _audioShowcase = showcaseGo.AddComponent<Audio.AudioDemoSequence>();
            _audioShowcase.Build(_uiRoot);
            _mainMenu.AudioShowcaseRequested = () =>
            {
                if (_audioShowcase.Begin(() => _mainMenu.SetVisible(true))) _mainMenu.SetVisible(false);
            };

            var pauseGo = new GameObject("PauseMenuController");
            pauseGo.transform.SetParent(_uiRoot, false);
            _pauseMenu = pauseGo.AddComponent<PauseMenu>();
            _pauseMenu.Build(_uiRoot);
            _pauseMenu.RestartRequested = sameSeed => { _restarting = true; StartRun(sameSeed ? GameSession.Seed : GameSession.NewRandomSeed()); };
            _pauseMenu.QuitToMenuRequested = ShowMainMenu;
            _pauseMenu.QuitToDesktopRequested = QuitToDesktop;
            OrbitalAnte.Ship.Astronaut.OnDeath = cause =>
            {
                // The playtest log ends with the death page's own words.
                Playtest.PlaytestHooks.Died(cause);
                // A death ends the ante run too; the death page says what happened.
                if (_anteLoop != null) _anteLoop.PlayerDied();
                _pauseMenu.ShowDeath(cause, _anteLoop != null ? _anteLoop.RecapAndRecord() : null);
            };
        }

        // ------------------------------------------------------------------ state changes

        public void ShowMainMenu()
        {
            Playtest.PlaytestHooks.End(Playtest.RunEnd.Left, "back to the title screen");
            bool wasPlaying = _world != null;
            DestroyWorld();
            if (wasPlaying)
            {
                BankPlayTime();
                Save.SaveSystem.Save();
            }
            GameSession.SetPaused(false);
            GameSession.SetMode(GameMode.MainMenu);
            GameInput.Play.Disable();

            _menuCamera.gameObject.SetActive(true);
            _menuListener.enabled = true;
            _hud.SetVisible(false);
            if (_collection != null) _collection.SetVisible(false);
            _mainMenu.SetVisible(true);
            SetCursorLocked(false);
        }

        /// <summary>Restarts in the same test world.</summary>
        /// <summary>Set for the one run a restart from the death page or pause menu starts (the envelope is not shown again).</summary>
        bool _restarting;

        public void StartRun(int seed) => StartRun(seed, GameSession.Scenario);

        /// <summary>Tears down whatever is running and starts a fresh run from a seed.</summary>
        public void StartRun(int seed, Scenario scenario)
        {
            Playtest.PlaytestHooks.End(Playtest.RunEnd.Left, _restarting ? "restarted" : "a new run started");
            DestroyWorld();
            if (_audioShowcase != null) _audioShowcase.Stop();
            GameInput.Play.Disable();
            GameSession.SetScenario(scenario);
            GameInput.SetFlying(scenario == Scenario.SolarSystem);
            GameSession.SetSeed(seed);
            GameSession.SetPaused(false);

            Save.SaveData save = Save.SaveSystem.Data;
            save.hasLastSeed = true;
            save.lastSeed = seed;
            save.lastScenario = (int)scenario;
            save.runsStarted++;
            // Number this run's envelope before the save is written, so a number is never handed out twice.
            if (_envelopes != null) _envelopes.RunStarted(_restarting);
            _restarting = false;
            BankPlayTime();
            Save.SaveSystem.Save();
            // What the Locker has in use is read afresh for each world (its skins the first time a gun is held).
            Items.LockerLook.NewWorld();

            // The menu camera and its listener go off first, so there is only ever one audio listener.
            _menuListener.enabled = false;
            _menuCamera.gameObject.SetActive(false);
            _mainMenu.SetVisible(false);
            if (_collection != null) _collection.SetVisible(false);

            _world = new GameObject("World");
            if (scenario == Scenario.SolarSystem)
            {
                _space = _world.AddComponent<Space.SolarSystemWorld>();
                _space.Build(seed);
                // The ante loop and its tasks: points toward each ante's target, and the things in the world that pay them.
                if (_anteLoop != null) _anteLoop.BeginRun(seed);
                if (_anteLoop != null && _anteLoop.Run != null)
                {
                    var tasks = _world.AddComponent<Tasks.TaskDirector>();
                    tasks.Init(_space, _anteLoop);
                    if (_space.Map != null) _space.Map.TasksLeft = tasks.TasksLeftOn;
                    if (_space.Map != null) _space.Map.ContractBody = () => Tasks.AnteLoop.ContractBody;
                    if (_guide != null) _guide.BeginRun(_space, tasks);
                }
                _hud.SetArenaMode(false);
                _hud.ExtraDebug = _space.DescribeForDebug;
                Ship.Astronaut astronaut = _space.Astronaut;
                if (astronaut != null)
                {
                    // The run's build (perks, attributes, hazard) acts on this player only.
                    Combat.RunEffects.Attach(astronaut.Armour, () => astronaut.Stances.Current != Spacewalk.Stance.Stand, astronaut.SuitTanks,
                        _space.Dash != null ? _space.Dash.Supplies : null);
                    if (_runPerks != null) _runPerks.Weapons = astronaut.Weapons;
                    // The suit can only be shot outside; its cracks and arcs belong to the view out of the helmet.
                    _hud.WatchHurt(astronaut.Armour, astronaut.Eye != null ? astronaut.Eye.transform : null,
                        () => astronaut.InTheOpen && !Cockpit.CockpitDash.WatchingScreen);
                }
            }
            else
            {
                _arena = _world.AddComponent<TestArena>();
                _arena.Build(seed);
                _hud.SetArenaMode(true);
                _hud.Weapons = _arena.Weapons;
                _hud.Health = _arena.Health;
                _hud.WatchHurt(_arena.Health, _arena.PlayerCamera != null ? _arena.PlayerCamera.transform : null);
            }
            _hud.SetVisible(true);

            GameSession.SetMode(GameMode.Playing);
            // The run-start envelope turns the controls on when it is closed.
            if (_envelopes == null || !_envelopes.Showing) GameInput.Play.Enable();
            SetCursorLocked(true);
            Playtest.PlaytestHooks.RunBegan(scenario, seed);
        }

        void DestroyWorld()
        {
            // Before the ante run ends, so the log keeps the ante reached and the score (a hook above names how it ended).
            Playtest.PlaytestHooks.End(Playtest.RunEnd.Left, null);
            if (_timeFx != null) _timeFx.Clear();
            // Every run starts with a full breath.
            if (_deepBreath != null) _deepBreath.ResetForNewRun();
            // ...and with the first gun of the ladder.
            if (_gunLadder != null) _gunLadder.ResetForNewRun();
            // A run ending before Ante 9 loses its sealed envelope.
            if (_envelopes != null) _envelopes.RunEnded();
            if (_anteLoop != null) _anteLoop.EndRun();
            if (_guide != null) _guide.EndRun();
            Combat.RunEffects.Clear();
            if (_runPerks != null) { _runPerks.ResetForNewRun(); _runPerks.Weapons = null; }
            if (_world == null) return;
            if (_perf != null) _perf.LogAndReset("seed " + GameSession.Seed);
            // Destroy is delayed to the end of the frame, so switch the old world off right now as well.
            _world.SetActive(false);
            Destroy(_world);
            _world = null;
            _arena = null;
            _space = null;
            if (_hud != null)
            {
                _hud.ExtraDebug = null;
                _hud.Weapons = null;
                _hud.Health = null;
                _hud.WatchHurt(null, null);
            }
        }

        void Update()
        {
            if (GameSession.Mode == GameMode.Playing && !GameSession.Paused) _unsavedSeconds += Time.unscaledDeltaTime;
        }

        /// <summary>Moves time played since the last save into the save data.</summary>
        void BankPlayTime()
        {
            Save.SaveSystem.Data.secondsPlayed += _unsavedSeconds;
            _unsavedSeconds = 0;
        }

        void OnApplicationQuit()
        {
            Playtest.PlaytestHooks.End(Playtest.RunEnd.Closed, "the game closed");
            if (_perf != null && _world != null) _perf.LogAndReset("seed " + GameSession.Seed);
            BankPlayTime();
            Save.SaveSystem.Save();
        }

        void OnPauseChanged(bool paused)
        {
            // Full drawing rate again whenever play goes on (the pause menu halves it on its plain pages).
            if (!paused) Perf.PerformanceBudget.Load().ApplyPaused(false);
            if (GameSession.Mode != GameMode.Playing) return;
            if (paused) GameInput.Play.Disable();
            else GameInput.Play.Enable();
            SetCursorLocked(!paused);
        }

        void OnApplicationFocus(bool focused)
        {
            // Coming back to the window while playing: take the mouse again.
            if (focused && GameSession.Mode == GameMode.Playing && !GameSession.Paused) SetCursorLocked(true);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void QuitToDesktop()
        {
            Playtest.PlaytestHooks.End(Playtest.RunEnd.Closed, "quit to desktop");
            // The run's records are saved on the way out.
            if (_anteLoop != null) _anteLoop.EndRun();
            GameSession.SetPaused(false);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
