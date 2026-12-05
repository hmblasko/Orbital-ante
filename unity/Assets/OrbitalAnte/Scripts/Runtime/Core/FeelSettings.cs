using UnityEngine;

namespace OrbitalAnte.Core
{
    /// <summary>
    /// Player-facing comfort toggles for game feel, changed from the pause menu and remembered between sessions.
    /// </summary>
    public static class FeelSettings
    {
        const string HitstopKey = "oa.feel.hitstop";
        const string ShakeKey = "oa.feel.shake";
        const string SlowMoKey = "oa.feel.headshotSlowMo";
        const string TipsKey = "oa.feel.guideTips";
        const string AimAssistKey = "oa.feel.aimAssist";
        const string ShimmerKey = "oa.feel.shimmer";

        /// <summary>Controller aim assist (the sticks slow a little over an enemy). On until the player turns it off.</summary>
        public static bool AimAssist
        {
            get => PlayerPrefs.GetInt(AimAssistKey, 1) != 0;
            set => Set(AimAssistKey, value);
        }

        public static bool Hitstop
        {
            get => PlayerPrefs.GetInt(HitstopKey, 1) != 0;
            set => Set(HitstopKey, value);
        }

        public static bool CameraShake
        {
            get => PlayerPrefs.GetInt(ShakeKey, 1) != 0;
            set => Set(ShakeKey, value);
        }

        /// <summary>The heat shimmer over the ground at a lift-off or a landing (Launch/HeatShimmerFx). On until the player turns it off.</summary>
        public static bool HeatShimmer
        {
            get => PlayerPrefs.GetInt(ShimmerKey, 1) != 0;
            set => Set(ShimmerKey, value);
        }

        public static bool HeadshotSlowMo
        {
            get => PlayerPrefs.GetInt(SlowMoKey, 1) != 0;
            set => Set(SlowMoKey, value);
        }

        /// <summary>The one-time tips and first-run goal card (Tasks/RunGuideFx). On until the player turns them off.</summary>
        public static bool GuideTips
        {
            get => PlayerPrefs.GetInt(TipsKey, 1) != 0;
            set => Set(TipsKey, value);
        }

        static void Set(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
