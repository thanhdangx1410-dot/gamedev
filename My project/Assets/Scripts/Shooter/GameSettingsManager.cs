using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShooterGame
{
    public class GameSettingsManager : MonoBehaviour
    {
        private const string PrefsVolumeKey = "Settings_MasterVolume";
        private const string PrefsSensitivityKey = "Settings_MouseSensitivity";
        private const string PrefsBrightnessKey = "Settings_BrightnessFog";
        private const string PrefsDifficultyKey = "Settings_Difficulty";

        public static GameSettingsManager Instance { get; private set; }

        public float MasterVolume { get; private set; } = 1.0f;
        public float MouseSensitivity { get; private set; } = 1.5f;
        public float BrightnessFog { get; private set; } = 0.5f;
        public int Difficulty { get; private set; } = 1;

        public event Action OnSettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("GameSettingsManager");
            go.AddComponent<GameSettingsManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadSettings();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplySceneVisualSettings();
        }

        public void LoadSettings()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefsVolumeKey, 1.0f));
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefsSensitivityKey, 1.5f), 0.5f, 5.0f);
            BrightnessFog = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefsBrightnessKey, 0.5f));
            Difficulty = Mathf.Clamp(PlayerPrefs.GetInt(PrefsDifficultyKey, 1), 0, 2);
            ApplyAll();
        }

        public void SetMasterVolume(float val)
        {
            MasterVolume = Mathf.Clamp01(val);
            PlayerPrefs.SetFloat(PrefsVolumeKey, MasterVolume);
            PlayerPrefs.Save();
            AudioListener.volume = MasterVolume;
            OnSettingsChanged?.Invoke();
        }

        public void SetMouseSensitivity(float val)
        {
            MouseSensitivity = Mathf.Clamp(val, 0.5f, 5.0f);
            PlayerPrefs.SetFloat(PrefsSensitivityKey, MouseSensitivity);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public void SetBrightnessFog(float val)
        {
            BrightnessFog = Mathf.Clamp01(val);
            PlayerPrefs.SetFloat(PrefsBrightnessKey, BrightnessFog);
            PlayerPrefs.Save();
            ApplySceneVisualSettings();
            OnSettingsChanged?.Invoke();
        }

        public void SetDifficulty(int level)
        {
            Difficulty = Mathf.Clamp(level, 0, 2);
            PlayerPrefs.SetInt(PrefsDifficultyKey, Difficulty);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public void ResetToDefaults()
        {
            MasterVolume = 1.0f;
            MouseSensitivity = 1.5f;
            BrightnessFog = 0.5f;
            Difficulty = 1;

            PlayerPrefs.SetFloat(PrefsVolumeKey, MasterVolume);
            PlayerPrefs.SetFloat(PrefsSensitivityKey, MouseSensitivity);
            PlayerPrefs.SetFloat(PrefsBrightnessKey, BrightnessFog);
            PlayerPrefs.SetInt(PrefsDifficultyKey, Difficulty);
            PlayerPrefs.Save();

            ApplyAll();
            OnSettingsChanged?.Invoke();
        }

        public void ApplyAll()
        {
            AudioListener.volume = MasterVolume;
            ApplySceneVisualSettings();
        }

        public void ApplySceneVisualSettings()
        {
            if (SceneManager.GetActiveScene().name != "GameMap") return;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Mathf.Lerp(0.038f, 0.012f, BrightnessFog);

            float ambient = Mathf.Lerp(0.04f, 0.24f, BrightnessFog);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.6f, 1.8f, BrightnessFog);
            RenderSettings.ambientLight = new Color(ambient * 0.7f, ambient * 0.85f, ambient * 1.25f, 1f);

            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    lights[i].intensity = Mathf.Lerp(0.22f, 0.72f, BrightnessFog);
                    break;
                }
            }
        }

        public float GetEnemyStatMultiplier()
        {
            if (Difficulty == 0) return 0.75f;
            if (Difficulty == 2) return 1.35f;
            return 1.0f;
        }

        public float GetSpawnInterval()
        {
            if (Difficulty == 0) return 6.5f;
            if (Difficulty == 2) return 3.8f;
            return 5.0f;
        }
    }
}
