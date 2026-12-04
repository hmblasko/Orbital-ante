using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalAnte.Look
{
    /// <summary>
    /// Runtime picture finish. URP is reached by name so a missing pipeline setting is reported without
    /// preventing the game from starting. Look edits reuse the same profile and effects.
    /// </summary>
    public sealed class PostFx : MonoBehaviour
    {
        const string CoreAssembly = "Unity.RenderPipelines.Core.Runtime";
        const string UrpAssembly = "Unity.RenderPipelines.Universal.Runtime";
        const float SettingsInterval = 0.25f;

        public static PostFx Instance { get; private set; }

        /// <summary>
        /// The visor's colour filter over the world (white for none): set by the suit display while a visor from the
        /// Locker is worn in the open (Ralph loop pass 4). Applied only when it changes; the on-screen displays are
        /// drawn after the picture finish, so they are never tinted.
        /// </summary>
        public static Color VisorTint = Color.white;
        Color _visorApplied = Color.white;
        // The colour filter's own setter, found once (a visor's fade writes it a dozen times): no reflection or boxing per write.
        Action<Color> _setFilter;
        public string Status { get; private set; } = "not built";
        public readonly List<string> Missing = new List<string>();

        LookConfig _config;
        ScriptableObject _profile;
        Behaviour _volume;
        Type _cameraDataType;
        object _bloom, _tone, _grade, _balance, _split, _vignette;
        RenderPipelineAsset _pipeline, _observedPipeline;
        MemberOverride _pipelineHdr, _pipelineSamples;
        readonly Dictionary<Camera, CameraState> _prepared = new Dictionary<Camera, CameraState>();
        readonly List<Camera> _retired = new List<Camera>();
        Camera[] _cameras = new Camera[8];
        FinishSettings _lastApplied;
        bool _hasApplied, _active;
        int _missingReported;
        float _nextSettingsCheck;

        public static void ResetStatics()
        {
            // Release asset settings before a replacement captures them, including with domain reload off.
            if (Instance != null) Instance.enabled = false;
            Instance = null;
            VisorTint = Color.white;
        }

        public static PostFx Ensure(GameObject host, LookConfig config)
        {
            if (Instance != null && Instance.gameObject == host) return Instance;
            if (Instance != null) Instance.enabled = false;
            Instance = host.AddComponent<PostFx>();
            Instance._config = config;
            Instance.RefreshSettings();
            return Instance;
        }

        FinishSettings ReadSettings() => new FinishSettings(_config.finish, _config.bloom, _config.bloomThreshold,
            (int)_config.toneMapping, _config.exposure, _config.contrast, _config.saturation, _config.warmth,
            _config.splitTone, _config.vignette, (int)_config.edgeSmoothing);

        void RefreshSettings()
        {
            if (_config == null) return;
            _nextSettingsCheck = Time.unscaledTime + SettingsInterval;
            FinishSettings settings = ReadSettings();
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            if (_hasApplied && settings.Equals(_lastApplied) && pipeline == _observedPipeline) return;
            _lastApplied = settings;
            _observedPipeline = pipeline;
            _hasApplied = true;
            try { Apply(settings, pipeline); }
            catch (Exception e)
            {
                ReleaseSettings();
                Status = "failed: " + e.Message;
                Debug.LogWarning("Orbital Ante: the picture finish could not be set up, so the picture is drawn without it. " + e);
            }
        }

        bool BuildObjects()
        {
            if (_profile != null && _volume != null) return true;
            Type volumeType = Type.GetType("UnityEngine.Rendering.Volume, " + CoreAssembly);
            Type profileType = Type.GetType("UnityEngine.Rendering.VolumeProfile, " + CoreAssembly);
            _cameraDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, " + UrpAssembly);
            if (volumeType == null || profileType == null || _cameraDataType == null)
            {
                Status = "render pipeline parts not found";
                return false;
            }
            if (_profile == null)
            {
                _profile = ScriptableObject.CreateInstance(profileType);
                _profile.name = "OA_Look (runtime)";
                _profile.hideFlags = HideFlags.DontSave;
                // Keep one of each component, including effects that start at zero. Their active flags
                // preserve the original thresholds and let later edits update them in place.
                _bloom = Add("Bloom");
                _tone = Add("Tonemapping");
                _grade = Add("ColorAdjustments");
                BindFilter();
                _balance = Add("WhiteBalance");
                _split = Add("SplitToning");
                _vignette = Add("Vignette");
            }
            if (_volume == null)
            {
                _volume = (Behaviour)gameObject.AddComponent(volumeType);
                _volume.enabled = false;
                SetMember(_volume, "isGlobal", true);
                SetMember(_volume, "priority", 10f);
                SetMember(_volume, "sharedProfile", _profile);
            }
            return true;
        }

        void Apply(FinishSettings settings, RenderPipelineAsset pipeline)
        {
            if (!settings.Finish)
            {
                ReleaseSettings();
                Status = "switched off (Look asset)";
                return;
            }
            if (pipeline == null)
            {
                ReleaseSettings();
                Status = "no render pipeline (run Orbital Ante > Set Up Project)";
                return;
            }
            if (!BuildObjects()) { ReleaseSettings(); return; }
            if (_pipeline != pipeline)
            {
                _pipelineHdr?.Restore();
                _pipelineSamples?.Restore();
                _pipeline = pipeline;
                _pipelineHdr = new MemberOverride(this, pipeline, "supportsHDR");
                _pipelineSamples = new MemberOverride(this, pipeline, "msaaSampleCount");
            }
            _pipelineHdr.Set(true);
            int samples = settings.EdgeSmoothing == (int)EdgeSmoothing.Multisample4 ? 4
                : settings.EdgeSmoothing == (int)EdgeSmoothing.Multisample2 ? 2 : 1;
            _pipelineSamples.Set(samples);

            SetMember(_bloom, "active", settings.Bloom > 0.001f);
            SetParameter(_bloom, "threshold", settings.BloomThreshold);
            SetParameter(_bloom, "intensity", settings.Bloom);
            SetParameter(_bloom, "scatter", 0.72f);
            SetParameter(_bloom, "highQualityFiltering", false);
            SetParameter(_bloom, "downscale", "Half");
            SetParameter(_bloom, "maxIterations", 4);

            SetMember(_tone, "active", settings.ToneMapping != (int)ToneMapping.None);
            SetParameter(_tone, "mode", settings.ToneMapping == (int)ToneMapping.Filmic ? "ACES" : "Neutral");
            SetMember(_grade, "active", true);
            SetParameter(_grade, "postExposure", settings.Exposure);
            SetParameter(_grade, "contrast", settings.Contrast);
            SetParameter(_grade, "saturation", settings.Saturation);
            SetParameter(_grade, "colorFilter", _visorApplied);
            SetMember(_balance, "active", Mathf.Abs(settings.Warmth) > 0.01f);
            SetParameter(_balance, "temperature", settings.Warmth);
            SetMember(_split, "active", settings.SplitTone > 0.001f);
            SetParameter(_split, "shadows", Color.Lerp(Color.grey, new Color(0.38f, 0.5f, 0.62f), settings.SplitTone));
            SetParameter(_split, "highlights", Color.Lerp(Color.grey, new Color(0.6f, 0.52f, 0.4f), settings.SplitTone));
            SetParameter(_split, "balance", 0f);
            SetMember(_vignette, "active", settings.Vignette > 0.001f);
            SetParameter(_vignette, "intensity", settings.Vignette);
            SetParameter(_vignette, "smoothness", 0.45f);

            _active = true;
            _volume.enabled = true;
            foreach (var pair in _prepared) if (pair.Key != null) ApplyCamera(pair.Value);
            Status = Missing.Count == 0 ? "on" : "on, but missing: " + string.Join(", ", Missing);
            // Told once per new missing name, not on every live edit of the Look asset.
            if (Missing.Count > _missingReported)
            {
                _missingReported = Missing.Count;
                Debug.LogWarning("Orbital Ante: some picture finish settings were not found in this version of the render pipeline: " + string.Join(", ", Missing));
            }
        }

        void LateUpdate()
        {
            if (_config == null) return;
            if (Time.unscaledTime >= _nextSettingsCheck) RefreshSettings();
            if (!_active) return;
            if (VisorTint != _visorApplied)
            {
                _visorApplied = VisorTint;
                // Apply has already marked the filter as overridden; only its colour changes here.
                if (_setFilter != null) _setFilter(_visorApplied);
                else SetParameter(_grade, "colorFilter", _visorApplied);
            }
            // Existing camera discovery stays before drawing; unchanged settings only compare a value
            // struct four times per second, with no reflection, boxing or collection creation.
            if (Camera.allCamerasCount > _cameras.Length) _cameras = new Camera[Camera.allCamerasCount * 2];
            int count = Camera.GetAllCameras(_cameras);
            for (int i = 0; i < count; i++)
            {
                Camera cam = _cameras[i];
                if (!_prepared.ContainsKey(cam)) Prepare(cam);
                _cameras[i] = null;
            }
            if (_prepared.Count > 32)
            {
                _retired.Clear();
                foreach (var pair in _prepared) if (pair.Key == null) _retired.Add(pair.Key);
                for (int i = 0; i < _retired.Count; i++) _prepared.Remove(_retired[i]);
                _retired.Clear();
            }
        }

        CameraState GetCamera(Camera cam)
        {
            if (!_prepared.TryGetValue(cam, out CameraState state))
            {
                state = new CameraState(this, cam);
                _prepared.Add(cam, state);
            }
            return state;
        }

        /// <summary>Tells one camera to draw the finish. Existing cockpit opt-outs remain in force.</summary>
        public void Prepare(Camera cam)
        {
            if (cam == null) return;
            CameraState state = GetCamera(cam);
            if (_active) ApplyCamera(state);
        }

        void ApplyCamera(CameraState state)
        {
            try
            {
                state.Prepare(_cameraDataType);
                state.Hdr.Set(true);
                state.Msaa.Set(true);
                state.Post.Set(state.Finish);
                state.StopNaN.Set(true);
                state.Dithering.Set(true);
                if (_lastApplied.EdgeSmoothing == (int)EdgeSmoothing.Fast)
                    state.Antialiasing.Set("FastApproximateAntialiasing");
                else state.Antialiasing.Restore();
                if (state.ControlShadows) state.Shadows.Set(state.Finish);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Orbital Ante: could not switch the picture finish on for camera '" + state.Camera.name + "': " + e.Message);
            }
        }

        // ------------------------------------------------------------------ the scene's copies (the heat shimmer)

        RenderPipelineAsset _copiesPipeline;
        string _copiesProblem;
        float _copiesCheckAt;

        /// <summary>
        /// Asks one camera for URP's copies of the scene's colour and depth, which the heat shimmer reads
        /// (<paramref name="on"/>), or gives the request back. Null when the copies can be had as the shimmer needs them;
        /// otherwise why not, in words for the F3 readout (and then nothing is asked). The request belongs to the caller:
        /// switching the picture finish off never takes it back. Call it once as a camera starts to show the shimmer and
        /// as it stops, not every frame (a call that changes something boxes a value or two).
        /// </summary>
        public string SceneCopies(Camera cam, bool on)
        {
            if (cam == null) return "no camera";
            string problem = on ? SceneCopiesProblem() : null;
            if (_cameraDataType == null)
                _cameraDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, " + UrpAssembly);
            if (_cameraDataType == null) return "render pipeline parts not found";
            CameraState state = GetCamera(cam);
            try
            {
                state.Prepare(_cameraDataType);
                if (on && problem == null)
                {
                    // Both or neither: a camera with only one copy, or none, would hand the shimmer another camera's
                    // picture, or nothing, to bend (a missing name in a later URP lands here, not on the screen).
                    bool colour = state.Colour.Set("On");
                    bool depth = state.Depth.Set("On");
                    if (!colour || !depth)
                    {
                        state.Colour.Restore();
                        state.Depth.Restore();
                        return "the camera could not be asked for the scene's copies (URP's requiresColorOption or requiresDepthOption)";
                    }
                }
                else
                {
                    state.Colour.Restore();
                    state.Depth.Restore();
                }
            }
            catch (Exception e)
            {
                return "could not ask the camera for copies: " + e.Message;
            }
            return problem;
        }

        /// <summary>
        /// Why the pipeline cannot give the shimmer what it needs, or null: a full-size copy of the scene's colour (a
        /// half-size one would blur the whole bent picture) and a copy of its depth made before see-through things are
        /// drawn. <c>ProjectSetup</c> saves both into the pipeline; this checks a machine that was not set up. Looked
        /// at again every two seconds, by name, so nothing is boxed in between.
        /// </summary>
        public string SceneCopiesProblem()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline == _copiesPipeline && Time.unscaledTime < _copiesCheckAt) return _copiesProblem;
            _copiesPipeline = pipeline;
            _copiesCheckAt = Time.unscaledTime + 2f;
            _copiesProblem = ReadCopiesProblem(pipeline);
            return _copiesProblem;
        }

        static string ReadCopiesProblem(RenderPipelineAsset pipeline)
        {
            if (pipeline == null) return "no render pipeline (run Orbital Ante > Set Up Project)";
            try
            {
                PropertyInfo downsampling = FindProperty(pipeline.GetType(), "opaqueDownsampling");
                object down = downsampling != null ? downsampling.GetValue(pipeline) : null;
                if (down != null && down.ToString() != "None")
                    return "the pipeline makes its copy of the scene smaller (Opaque Downsampling " + down + "): run Orbital Ante > Set Up Project";
                FieldInfo list = pipeline.GetType().GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo index = pipeline.GetType().GetField("m_DefaultRendererIndex", BindingFlags.NonPublic | BindingFlags.Instance);
                if (list != null && list.GetValue(pipeline) is Array renderers && renderers.Length > 0)
                {
                    int i = index != null && index.GetValue(pipeline) is int n && n >= 0 && n < renderers.Length ? n : 0;
                    object renderer = renderers.GetValue(i);
                    PropertyInfo mode = renderer != null ? FindProperty(renderer.GetType(), "copyDepthMode") : null;
                    object depthMode = mode != null ? mode.GetValue(renderer) : null;
                    if (depthMode != null && depthMode.ToString() == "AfterTransparents")
                        return "the renderer copies the depth after see-through things (Depth Texture Mode): run Orbital Ante > Set Up Project";
                }
            }
            catch (Exception e)
            {
                return "could not read the pipeline: " + e.Message;
            }
            return null;
        }

        /// <summary>Records the cockpit's full-screen/PIP choice even while the master finish is off.</summary>
        public void SetFinish(Camera cam, bool on)
        {
            if (cam == null) return;
            CameraState state = GetCamera(cam);
            state.Finish = on;
            state.ControlShadows = true;
            if (_active) ApplyCamera(state);
            else if (_cameraDataType != null)
            {
                // With the picture finish off, the little camera screen must still not draw the Sun's shadows again.
                try
                {
                    state.Prepare(_cameraDataType);
                    state.Shadows.Set(on);
                }
                catch (Exception) { }
            }
        }

        void ReleaseSettings()
        {
            _active = false;
            if (_volume != null) _volume.enabled = false;
            foreach (var pair in _prepared) pair.Value.Restore();
            _pipelineHdr?.Restore();
            _pipelineSamples?.Restore();
            _pipeline = null;
            _pipelineHdr = _pipelineSamples = null;
        }

        void OnEnable() { _hasApplied = false; _nextSettingsCheck = 0f; }
        void OnDisable() { ReleaseSettings(); _hasApplied = false; }

        void OnDestroy()
        {
            ReleaseSettings();
            if (_volume != null) Destroy(_volume);
            if (_profile != null)
            {
                FieldInfo list = _profile.GetType().GetField("components", BindingFlags.Public | BindingFlags.Instance);
                if (list != null && list.GetValue(_profile) is System.Collections.IEnumerable components)
                    foreach (object component in components)
                        if (component is UnityEngine.Object o && o != null) Destroy(o);
                Destroy(_profile);
            }
            if (Instance == this) Instance = null;
        }

        sealed class CameraState
        {
            readonly PostFx _owner;
            Component _data;
            public readonly Camera Camera;
            public readonly MemberOverride Hdr, Msaa;
            public MemberOverride Post, StopNaN, Dithering, Antialiasing, Shadows;
            /// <summary>The heat shimmer's request for the scene's colour and depth copies. Its own: <see cref="Restore"/> leaves it.</summary>
            public MemberOverride Colour, Depth;
            public bool Finish = true, ControlShadows;
            public CameraState(PostFx owner, Camera camera)
            {
                _owner = owner; Camera = camera;
                Hdr = new MemberOverride(owner, camera, "allowHDR");
                Msaa = new MemberOverride(owner, camera, "allowMSAA");
            }
            public void Prepare(Type type)
            {
                if (_data != null) return;
                _data = Camera.GetComponent(type);
                if (_data == null) _data = Camera.gameObject.AddComponent(type);
                Post = new MemberOverride(_owner, _data, "renderPostProcessing");
                StopNaN = new MemberOverride(_owner, _data, "stopNaN");
                Dithering = new MemberOverride(_owner, _data, "dithering");
                Antialiasing = new MemberOverride(_owner, _data, "antialiasing");
                Shadows = new MemberOverride(_owner, _data, "renderShadows");
                Colour = new MemberOverride(_owner, _data, "requiresColorOption");
                Depth = new MemberOverride(_owner, _data, "requiresDepthOption");
            }
            public void Restore()
            {
                Hdr.Restore(); Msaa.Restore(); Post?.Restore(); StopNaN?.Restore();
                Dithering?.Restore(); Antialiasing?.Restore(); Shadows?.Restore();
            }
        }

        /// <summary>Own only values we actually changed; do not overwrite a later edit by another system.</summary>
        sealed class MemberOverride
        {
            readonly PostFx _owner;
            readonly object _target;
            readonly PropertyInfo _property;
            readonly FieldInfo _field;
            readonly string _name;
            object _before, _written;
            // The last value asked for and what it became, so asking for the same one again parses nothing.
            object _askedFor, _asked;
            bool _changed;
            public MemberOverride(PostFx owner, object target, string name)
            {
                _owner = owner; _target = target; _name = target.GetType().Name + "." + name;
                _property = FindProperty(target.GetType(), name);
                if (_property == null) _field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
                if (_property == null && _field == null) owner.RecordMissing(_name);
            }
            bool Alive => !(_target is UnityEngine.Object o) || o != null;
            object Read() => _property != null ? _property.GetValue(_target) : _field.GetValue(_target);
            void Write(object value)
            {
                if (_property != null) _property.SetValue(_target, value);
                else _field.SetValue(_target, value);
            }
            /// <summary>Sets the member to <paramref name="value"/>; false when it is not there or would not take it.</summary>
            public bool Set(object value)
            {
                if (!Alive || (_property == null && _field == null)) return false;
                try
                {
                    if (!ReferenceEquals(value, _askedFor) || _askedFor == null)
                    {
                        _asked = Convert(value, _property != null ? _property.PropertyType : _field.FieldType);
                        _askedFor = value;
                    }
                    object wanted = _asked;
                    object current = Read();
                    if (Equals(current, wanted)) return true;
                    object before = _changed ? _before : current;
                    Write(wanted);
                    _before = before; _written = wanted; _changed = true;
                    return true;
                }
                catch (Exception)
                {
                    _owner.RecordMissing(_name);
                    return false;
                }
            }
            public void Restore()
            {
                if (!_changed) return;
                try { if (Alive && Equals(Read(), _written)) Write(_before); }
                catch (Exception) { _owner.RecordMissing(_name); }
                _changed = false; _before = _written = null;
            }
        }

        void RecordMissing(string name)
        {
            if (!Missing.Contains(name)) Missing.Add(name);
        }

        // ------------------------------------------------------------------ reaching the pipeline by name

        object Add(string component)
        {
            Type type = Type.GetType("UnityEngine.Rendering.Universal." + component + ", " + UrpAssembly);
            if (type == null)
            {
                RecordMissing(component);
                return null;
            }
            MethodInfo add = _profile.GetType().GetMethod("Add", new[] { typeof(Type), typeof(bool) });
            if (add == null)
            {
                RecordMissing("VolumeProfile.Add");
                return null;
            }
            return add.Invoke(_profile, new object[] { type, false });
        }

        /// <summary>Finds the colour filter's setter on the grade, for <see cref="VisorTint"/>. Left null if this URP has none.</summary>
        void BindFilter()
        {
            _setFilter = null;
            if (_grade == null) return;
            try
            {
                FieldInfo field = _grade.GetType().GetField("colorFilter", BindingFlags.Public | BindingFlags.Instance);
                object parameter = field != null ? field.GetValue(_grade) : null;
                PropertyInfo value = parameter != null ? FindProperty(parameter.GetType(), "value") : null;
                MethodInfo set = value != null && value.PropertyType == typeof(Color) ? value.GetSetMethod() : null;
                if (set != null) _setFilter = (Action<Color>)Delegate.CreateDelegate(typeof(Action<Color>), parameter, set);
            }
            catch (Exception)
            {
                _setFilter = null;
            }
        }

        /// <summary>Sets one dial of an effect and marks it as "use my value, not the default".</summary>
        void SetParameter(object component, string name, object value)
        {
            if (component == null) return;
            FieldInfo field = component.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            object parameter = field != null ? field.GetValue(component) : null;
            if (parameter == null)
            {
                RecordMissing(component.GetType().Name + "." + name);
                return;
            }
            PropertyInfo valueProperty = FindProperty(parameter.GetType(), "value");
            PropertyInfo overrideProperty = FindProperty(parameter.GetType(), "overrideState");
            if (valueProperty == null || overrideProperty == null)
            {
                RecordMissing(component.GetType().Name + "." + name);
                return;
            }
            try
            {
                valueProperty.SetValue(parameter, Convert(value, valueProperty.PropertyType));
                overrideProperty.SetValue(parameter, true);
            }
            catch (Exception)
            {
                RecordMissing(component.GetType().Name + "." + name);
            }
        }

        /// <summary>Sets a plain setting (a field or a property) on a pipeline object.</summary>
        void SetMember(object target, string name, object value)
        {
            if (target == null) return;
            try
            {
                Type type = target.GetType();
                PropertyInfo property = FindProperty(type, name);
                if (property != null && property.CanWrite)
                {
                    property.SetValue(target, Convert(value, property.PropertyType));
                    return;
                }
                FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(target, Convert(value, field.FieldType));
                    return;
                }
                RecordMissing(type.Name + "." + name);
            }
            catch (Exception)
            {
                RecordMissing(target.GetType().Name + "." + name);
            }
        }

        // A property redefined in a more specific class would otherwise be reported as "found twice".
        static PropertyInfo FindProperty(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (p != null) return p;
            }
            return null;
        }

        static object Convert(object value, Type wanted)
        {
            if (value == null || wanted.IsInstanceOfType(value)) return value;
            if (wanted.IsEnum) return value is string text ? Enum.Parse(wanted, text) : Enum.ToObject(wanted, value);
            return System.Convert.ChangeType(value, wanted);
        }
    }
}
