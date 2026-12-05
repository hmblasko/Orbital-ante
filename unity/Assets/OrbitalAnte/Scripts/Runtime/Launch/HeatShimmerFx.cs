using OrbitalAnte.Cockpit;
using OrbitalAnte.Core;
using OrbitalAnte.Look;
using OrbitalAnte.Planets;
using OrbitalAnte.Space;
using UnityEngine;
using UnityEngine.Rendering;
using P3 = OrbitalAnte.Ship.P3;

namespace OrbitalAnte.Launch
{
    /// <summary>
    /// Draws the heat shimmer (<see cref="HeatShimmer"/>'s rules, OA_Shimmer.shader) over the ground under the engines,
    /// for the camera that fills the screen: the pilot's own eyes, or a pole camera whose picture fills the view (never the
    /// landing camera, which must stay clear for setting down). The hot air is a round column about the spot under the
    /// engines, drawn from inside as the first see-through thing. Only while it shows is that one camera asked for URP's
    /// copies of the scene's colour and depth; every other camera skips it (<see cref="OnBeginCamera"/>).
    ///
    /// It is drawn for that camera only while the hot air could move a pixel of its picture by half a pixel or more
    /// (<see cref="HeatShimmer.MostPixels"/>, judged ten times a second and at once for a new camera), and the camera is
    /// asked for the copies once as it starts to show it, never again until it hides. As the run starts it is drawn
    /// twice at no strength for the pilot's eyes (<see cref="WarmUp"/>), so the first lift-off makes no shader or copy.
    ///
    /// Lives on the ship beside <see cref="LaunchFx"/>, and works in LateUpdate, after the launch effects have looked
    /// below this frame and the dash has chosen its camera.
    /// </summary>
    public sealed class HeatShimmerFx : MonoBehaviour
    {
        /// <summary>What the shimmer is doing, in words, for the F3 readout.</summary>
        public static string Status { get; private set; } = "no ship";
        /// <summary>The shimmer of the ship in play (for the playtest log), or null.</summary>
        public static HeatShimmerFx Current { get; private set; }

        public HeatShimmer Shimmer { get; private set; }
        /// <summary>The camera it is drawn for this frame, or null while it is not drawn.</summary>
        public Camera DrawnFor { get; private set; }
        /// <summary>True while it is drawn for a ship's camera filling the view rather than the pilot's own eyes.</summary>
        public bool ForShipCamera { get; private set; }
        /// <summary>The name of the world whose ground the hot spot is on, or empty.</summary>
        public string WorldName { get; private set; } = "";
        /// <summary>The most the hot air could move a pixel of the picture it was last judged for (<see cref="HeatShimmer.MostPixels"/>).</summary>
        public float MostPixels { get; private set; }
        /// <summary>True when this showing began with the engines lighting on the ground (a lift-off or a hop), false for a landing or a hover.</summary>
        public bool FromTheGround { get; private set; }
        /// <summary>Whether the camera shook (pause > Feel) as this showing began.</summary>
        public bool ShakeOn { get; private set; }
        /// <summary>True on the frames it is drawn at no strength before the first lift-off (<see cref="WarmUp"/>).</summary>
        public bool Warming { get; private set; }

        /// <summary>Frames it is drawn at no strength for the pilot's eyes as the run starts, before any lift-off.</summary>
        public const int WarmFrames = 2;
        /// <summary>Seconds between judgements of how far it could move a pixel (a new camera is judged at once).</summary>
        public const float JudgeEvery = 0.1f;

        /// <summary>Sides of the column's mesh. The shader works out the true round column; this only has to cover it.</summary>
        const int Sides = 24;

        static readonly int SpotId = Shader.PropertyToID("_ShimSpot");
        static readonly int UpId = Shader.PropertyToID("_ShimUp");
        static readonly int ShapeId = Shader.PropertyToID("_ShimShape");
        static readonly int BoundId = Shader.PropertyToID("_ShimBound");
        static readonly int CabinId = Shader.PropertyToID("_ShimCabin");
        static readonly int FlowId = Shader.PropertyToID("_ShimFlow");

        LaunchFx _launch;
        Material _material;
        Mesh _mesh;
        GameObject _column;
        MeshRenderer _renderer;
        bool _built, _noShader;
        Camera _copiesFor, _refusedFor, _judgedFor;
        float _judgeAgainAt;
        int _warmLeft = WarmFrames;
        string _copiesProblem, _saidProblem, _refusedWords;
        Transform _spotBody;
        Vector3 _spotLocal;
        bool _hasSpot;

        public static void ResetStatics()
        {
            Status = "no ship";
            Current = null;
        }

        public static HeatShimmerFx Attach(LaunchFx launch)
        {
            var fx = launch.gameObject.AddComponent<HeatShimmerFx>();
            fx._launch = launch;
            fx.Shimmer = new HeatShimmer(launch.Config != null ? launch.Config.shimmer : null);
            return fx;
        }

        void OnEnable()
        {
            Current = this;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            Hide("switched off");
            if (Current == this) Current = null;
        }

        void LateUpdate()
        {
            if (_launch == null || _launch.Model == null || _launch.Ship == null || Shimmer == null) return;
            ShimmerRules rules = Shimmer.Rules;
            float heat = _launch.Model.Shimmer;
            // The player's setting is read only while there is heat about (it is not free to read every frame).
            bool playerOn = (heat <= 0f && Shimmer.Heat <= 0f) || FeelSettings.HeatShimmer;
            float target = rules.on && playerOn && !_noShader ? heat : 0f;
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                Shimmer.Tick(dt, target);
                if (Shimmer.JustShown) Began();
                Follow(dt, target);
            }

            if (WarmUp(rules)) return;
            if (!rules.on) { Hide("off (Launch asset)"); return; }
            if (!playerOn) { Hide("off (pause > Feel)"); return; }
            if (!Shimmer.Showing || !_hasSpot) { Hide(_noShader ? NoShader : "waiting (no engine heating the ground in air)"); return; }

            Camera cam = Target(rules, out bool shipCamera, out string why);
            if (cam == null) { Hide(why); return; }
            if (!Build()) { Hide(NoShader); return; }
            ShimmerUniforms u = Numbers(cam);
            if (!Sees(cam, u)) { Hide(shipCamera ? "not drawn: too faint to see on this camera" : "not drawn: too faint to see from here"); return; }
            string problem = Copies(cam);
            if (problem != null)
            {
                // The words are made only when the reason changes, not every frame; the camera is not asked again until
                // it changes or the shimmer shows again.
                if (!ReferenceEquals(problem, _saidProblem))
                {
                    _saidProblem = problem;
                    _refusedWords = "refused: " + problem;
                }
                HideColumn(_refusedWords);
                return;
            }

            Place(u);
            DrawnFor = cam;
            ForShipCamera = shipCamera;
            if (!_column.activeSelf) _column.SetActive(true);
            Status = shipCamera ? "showing for a pole camera" : "showing for your eyes";
        }

        /// <summary>
        /// It began to show: its ripples start at a place of their own (Unity's random: this is only how the air looks, so
        /// no two lift-offs ripple alike, not even after a restart from the same pad), it is judged at once, and the
        /// playtest log is told how it began.
        /// </summary>
        void Began()
        {
            Shimmer.Scatter(Random.value, Random.value);
            _judgeAgainAt = 0f;
            FromTheGround = _launch.Model.State == EngineState.Igniting;
            ShakeOn = FeelSettings.CameraShake;
        }

        const string NoShader = "no shader (simple shaders, or OA_Shimmer cannot be used here)";

        /// <summary>The hot spot follows the ground under the engines while they heat it, in the ground's own space, and stays where it was left while the air cools.</summary>
        void Follow(float dt, float target)
        {
            CelestialBody ground = GroundBody();
            Transform body = ground != null ? ground.transform : null;
            if (body != _spotBody)
            {
                _spotBody = body;
                _hasSpot = false;
                WorldName = ground != null && ground.Spec != null ? ground.Spec.displayName ?? "" : "";
            }
            if (body == null) return;
            if (!Shimmer.Showing && Shimmer.Heat <= 0f) _hasSpot = false;
            if (!Shimmer.Heating(target) || !_launch.GroundKnown) return;
            Vector3 here = body.InverseTransformPoint(_launch.GroundPoint);
            _spotLocal = _hasSpot ? Vector3.Lerp(_spotLocal, here, Shimmer.FollowShare(dt)) : here;
            _hasSpot = true;
        }

        CelestialBody GroundBody()
        {
            SolarSystem system = _launch.Ship.Flight != null ? _launch.Ship.Flight.System : null;
            if (system == null || system.Bodies == null || system.Frame == null) return null;
            int anchor = system.Frame.Anchor;
            if (anchor < 0 || anchor >= system.Bodies.Length) return null;
            return system.Bodies[anchor];
        }

        /// <summary>The camera filling the screen that the shimmer is drawn for, or null and why not.</summary>
        Camera Target(ShimmerRules rules, out bool shipCamera, out string why)
        {
            shipCamera = false;
            why = null;
            if (CockpitDash.WatchingScreen)
            {
                Camera full = CockpitDash.FullScreen;
                if (CockpitDash.FullScreenIsLanding) { why = "not drawn: the landing camera fills the view"; return null; }
                if (!rules.onPoleCameras) { why = "not drawn on the pole cameras (Launch asset)"; return null; }
                if (full == null || !full.isActiveAndEnabled) { why = "not drawn: no camera"; return null; }
                shipCamera = true;
                return full;
            }
            Camera eye = _launch.Ship.Flight != null ? _launch.Ship.Flight.Eye : null;
            if (eye == null || !eye.isActiveAndEnabled) { why = "not drawn: no camera"; return null; }
            return eye;
        }

        /// <summary>
        /// Asks the camera for the scene's copies once, as it starts to show the shimmer: the pipeline is looked at then,
        /// and nothing is asked or boxed again while it shows. A refusal is kept for that camera, without asking again,
        /// until the camera changes or the shimmer hides.
        /// </summary>
        string Copies(Camera cam)
        {
            PostFx post = PostFx.Instance;
            if (post == null) return "the picture finish is not running";
            if (cam == _copiesFor) return null;
            if (cam == _refusedFor) return _copiesProblem;
            Release();
            string problem = post.SceneCopies(cam, true);
            if (problem != null)
            {
                _refusedFor = cam;
                _copiesProblem = problem;
                return problem;
            }
            _copiesFor = cam;
            return null;
        }

        void Release()
        {
            if (_copiesFor != null && PostFx.Instance != null) PostFx.Instance.SceneCopies(_copiesFor, false);
            _copiesFor = null;
        }

        /// <summary>Stops drawing it and gives the camera's copies back; a camera that refused is asked again when it next shows.</summary>
        void Hide(string words)
        {
            HideColumn(words);
            if (_copiesFor != null) Release();
            _refusedFor = null;
            _copiesProblem = null;
        }

        void HideColumn(string words)
        {
            DrawnFor = null;
            ForShipCamera = false;
            Warming = false;
            if (_column != null && _column.activeSelf) _column.SetActive(false);
            Status = words;
        }

        /// <summary>This frame's numbers for the shader, for this camera's eye (from outside the cabin the bend's most is held back).</summary>
        ShimmerUniforms Numbers(Camera cam)
        {
            Transform ship = _launch.transform;
            Vector3 spot = _spotBody.TransformPoint(_spotLocal);
            Vector3 up = spot - _spotBody.position;
            up = up.sqrMagnitude > 1e-6f ? up.normalized : ship.up;
            Vector3 bells = ship.TransformPoint(0f, OrbitalAnte.Ship.ShipLayout.EngineExitY, 0f);
            Vector3 cabin = ship.TransformPoint(HeatShimmer.CabinMiddle.X, HeatShimmer.CabinMiddle.Y, HeatShimmer.CabinMiddle.Z);
            return Shimmer.Uniforms(ToP3(spot), ToP3(up), ToP3(bells), ToP3(cabin), ToP3(cam.transform.position));
        }

        /// <summary>
        /// Whether this camera sees it: the most it could move a pixel of the camera's picture (<see cref="HeatShimmer.MostPixels"/>),
        /// worked out ten times a second and at once for a new camera, and judged with <see cref="HeatShimmer.Judge"/>.
        /// </summary>
        bool Sees(Camera cam, in ShimmerUniforms u)
        {
            bool newCamera = cam != _judgedFor;
            if (newCamera || Time.unscaledTime >= _judgeAgainAt)
            {
                _judgedFor = cam;
                _judgeAgainAt = Time.unscaledTime + JudgeEvery;
                Transform t = cam.transform, ship = _launch.transform;
                // From the seat, lines that end on the cabin's floor are left out (only the glass looks out).
                float downmost = HeatShimmer.Downmost(ToP3(ship.InverseTransformPoint(t.position)));
                MostPixels = HeatShimmer.MostPixels(u, ToP3(t.position), ToP3(t.forward), ToP3(t.right), ToP3(t.up),
                    cam.fieldOfView, cam.aspect, cam.nearClipPlane, cam.pixelHeight, ToP3(ship.up), downmost);
                Shimmer.Judge(MostPixels, newCamera);
            }
            return Shimmer.Seen;
        }

        /// <summary>Stands the column on the spot and hands the shader this frame's numbers.</summary>
        void Place(in ShimmerUniforms u)
        {
            _material.SetVector(SpotId, new Vector4(u.SpotX, u.SpotY, u.SpotZ, u.Strength));
            _material.SetVector(UpId, new Vector4(u.UpX, u.UpY, u.UpZ, u.Bells));
            _material.SetVector(ShapeId, new Vector4(u.InvSpread2, u.InvLayer, u.InvCore2, u.CoreHeat));
            _material.SetVector(BoundId, new Vector4(u.BoundRadius, u.BoundHeight, u.CabinReach2, u.InvHotPath));
            _material.SetVector(CabinId, new Vector4(u.CabinX, u.CabinY, u.CabinZ, u.MostAngle));
            _material.SetVector(FlowId, new Vector4(u.InvEddy, u.InvFine, u.Scroll, u.FineScroll));

            Transform t = _column.transform;
            var up = new Vector3(u.UpX, u.UpY, u.UpZ);
            t.SetPositionAndRotation(new Vector3(u.SpotX, u.SpotY, u.SpotZ), Quaternion.FromToRotation(Vector3.up, up));
            t.localScale = new Vector3(u.BoundRadius, u.BoundHeight, u.BoundRadius);
        }

        /// <summary>
        /// As the run starts, before any lift-off, it is drawn <see cref="WarmFrames"/> times at no strength for the
        /// pilot's eyes with the copies asked for, so the shader's program, URP's copy passes and their pictures are
        /// first made then, on the pad, and not on the frame the engines light (every pixel leaves at once: no
        /// strength). Skipped when it is switched off, cannot be drawn, or is already showing. True while it warms.
        /// </summary>
        bool WarmUp(ShimmerRules rules)
        {
            if (_warmLeft <= 0) return false;
            if (!rules.on || _noShader || Shimmer.Showing || !FeelSettings.HeatShimmer)
            {
                _warmLeft = 0;
                return false;
            }
            Camera eye = _launch.Ship.Flight != null ? _launch.Ship.Flight.Eye : null;
            if (eye == null || !eye.isActiveAndEnabled) return false;
            if (!Build())
            {
                _warmLeft = 0;
                return false;
            }
            if (Copies(eye) != null)
            {
                _warmLeft = 0;
                Hide("refused: " + _copiesProblem);
                return false;
            }
            // A small column about the eye, so the camera draws it; with no strength every pixel of it leaves at once.
            Transform at = eye.transform;
            _material.SetVector(SpotId, new Vector4(at.position.x, at.position.y - 1f, at.position.z, 0f));
            Transform t = _column.transform;
            t.SetPositionAndRotation(at.position - at.up, at.rotation);
            t.localScale = new Vector3(2f, 2f, 2f);
            DrawnFor = eye;
            ForShipCamera = false;
            Warming = true;
            if (!_column.activeSelf) _column.SetActive(true);
            Status = "warming up for the first lift-off";
            _warmLeft--;
            return true;
        }

        static P3 ToP3(Vector3 v) => new P3(v.x, v.y, v.z);

        /// <summary>Only the camera it is drawn for draws it: the dash's little screen, the scene view and the rest skip it.</summary>
        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (_renderer == null) return;
            bool draw = DrawnFor != null && cam == DrawnFor;
            if (_renderer.forceRenderingOff == draw) _renderer.forceRenderingOff = !draw;
        }

        /// <summary>Makes the column the first time it is needed. False when the shader cannot be used here (then never again).</summary>
        bool Build()
        {
            if (_built) return _material != null;
            _built = true;
            _material = PlanetMaterials.Shimmer();
            if (_material == null)
            {
                _noShader = true;
                return false;
            }
            _mesh = ColumnMesh(Sides);
            _column = new GameObject("HeatShimmer");
            _column.layer = Layers.Default;
            _column.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _column.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderer.allowOcclusionWhenDynamic = false;
            _renderer.forceRenderingOff = true;
            _column.SetActive(false);
            return true;
        }

        /// <summary>The column's mesh, from <see cref="HeatShimmer.Column"/>'s corners and triangles.</summary>
        static Mesh ColumnMesh(int sides)
        {
            HeatShimmer.Column(sides, out P3[] corners, out int[] triangles);
            var vertices = new Vector3[corners.Length];
            for (int i = 0; i < corners.Length; i++) vertices[i] = new Vector3(corners[i].X, corners[i].Y, corners[i].Z);
            var mesh = new Mesh { name = "HeatShimmerColumn" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            Release();
            if (_column != null) Destroy(_column);
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
            if (Current == this) Current = null;
            Status = "no ship";
        }
    }
}
