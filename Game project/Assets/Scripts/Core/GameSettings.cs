using System;
using UnityEngine;

namespace LastLight.Core
{

    public static class GameSettings
    {
        private const string PrefMasterVolume = "LL_MasterVolume";
        private const string PrefSensitivity = "LL_MouseSensitivity";
        private const string PrefFieldOfView = "LL_FieldOfView";
        private const string PrefInvertY = "LL_InvertY";
        private const string PrefQualityIndex = "LL_QualityIndex";
        private const string PrefFullscreen = "LL_Fullscreen";

        public static event Action OnSettingsChanged;

        public static float MasterVolume { get; private set; } = 1f;
        public static float MouseSensitivity { get; private set; } = 180f;
        public static float FieldOfView { get; private set; } = 65f;
        public static bool InvertY { get; private set; } = false;
        public static int QualityIndex { get; private set; } = 1;
        public static bool IsFullscreen { get; private set; } = true;

        private static bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnBoot()
        {
            initialized = false;
            EnsureLoaded();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnSettingsChanged = null;
            initialized = false;
        }

        public static void EnsureLoaded()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, 1f));
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefSensitivity, 180f), 60f, 360f);
            FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(PrefFieldOfView, 65f), 55f, 95f);
            InvertY = PlayerPrefs.GetInt(PrefInvertY, 0) == 1;

            int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
            int defaultQ = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, maxQ);
            QualityIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefQualityIndex, defaultQ), 0, maxQ);
            IsFullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;

            ApplyAll();
        }

        public static void SetMasterVolume(float volume)
        {
            EnsureLoaded();
            MasterVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefMasterVolume, MasterVolume);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void SetMouseSensitivity(float sensitivity)
        {
            EnsureLoaded();
            MouseSensitivity = Mathf.Clamp(sensitivity, 60f, 360f);
            PlayerPrefs.SetFloat(PrefSensitivity, MouseSensitivity);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void SetFieldOfView(float fov)
        {
            EnsureLoaded();
            FieldOfView = Mathf.Clamp(fov, 55f, 95f);
            PlayerPrefs.SetFloat(PrefFieldOfView, FieldOfView);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void SetInvertY(bool invert)
        {
            EnsureLoaded();
            InvertY = invert;
            PlayerPrefs.SetInt(PrefInvertY, invert ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void SetQualityIndex(int index)
        {
            EnsureLoaded();
            int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
            QualityIndex = Mathf.Clamp(index, 0, maxQ);
            PlayerPrefs.SetInt(PrefQualityIndex, QualityIndex);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void SetFullscreen(bool fullscreen)
        {
            EnsureLoaded();
            IsFullscreen = fullscreen;
            PlayerPrefs.SetInt(PrefFullscreen, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void ResetToDefaults()
        {
            initialized = true;
            MasterVolume = 1f;
            MouseSensitivity = 180f;
            FieldOfView = 65f;
            InvertY = false;
            int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
            QualityIndex = Mathf.Min(1, maxQ);
            IsFullscreen = true;

            PlayerPrefs.SetFloat(PrefMasterVolume, MasterVolume);
            PlayerPrefs.SetFloat(PrefSensitivity, MouseSensitivity);
            PlayerPrefs.SetFloat(PrefFieldOfView, FieldOfView);
            PlayerPrefs.SetInt(PrefInvertY, 0);
            PlayerPrefs.SetInt(PrefQualityIndex, QualityIndex);
            PlayerPrefs.SetInt(PrefFullscreen, 1);
            PlayerPrefs.Save();

            ApplyAll();
        }

        public static void ApplyAll()
        {
            AudioListener.volume = MasterVolume;

            if (QualitySettings.names != null && QualitySettings.names.Length > 0 &&
                QualitySettings.GetQualityLevel() != QualityIndex)
            {
                QualitySettings.SetQualityLevel(Mathf.Clamp(QualityIndex, 0, QualitySettings.names.Length - 1), true);
            }

            if (Screen.fullScreen != IsFullscreen)
            {
                Screen.fullScreen = IsFullscreen;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null && !Mathf.Approximately(mainCam.fieldOfView, FieldOfView))
            {
                mainCam.fieldOfView = FieldOfView;
            }

            OnSettingsChanged?.Invoke();
        }
    }
}
