using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShooterGame
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource musicSource;
        private AudioSource sfxSource;

        private AudioClip menuMusicClip;
        private AudioClip battleMusicClip;
        private AudioClip pistolSfx;
        private AudioClip rifleSfx;
        private AudioClip shotgunSfx;
        private AudioClip hitmarkerSfx;
        private AudioClip coinSfx;
        private AudioClip enemyHitSfx;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("AudioManager");
            go.AddComponent<AudioManager>();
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

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = 0.42f;
            musicSource.ignoreListenerPause = true;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.volume = 0.75f;

            LoadOrGenerateClips();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            SyncVolume();
            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.OnSettingsChanged += SyncVolume;
            }
            PlayMusicForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.OnSettingsChanged -= SyncVolume;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayMusicForScene(scene.name);
        }

        private void SyncVolume()
        {
            float vol = GameSettingsManager.Instance != null ? GameSettingsManager.Instance.MasterVolume : 1.0f;
            AudioListener.volume = vol;
        }

        private void LoadOrGenerateClips()
        {
            menuMusicClip = Resources.Load<AudioClip>("Audio/MenuMusic");
            if (menuMusicClip == null) menuMusicClip = CreateAmbientLoopClip("MenuAmbient", 55f, 82.4f, 6.0f, false);

            battleMusicClip = Resources.Load<AudioClip>("Audio/BattleMusic");
            if (battleMusicClip == null) battleMusicClip = CreateAmbientLoopClip("BattleAmbient", 49f, 73.4f, 4.0f, true);

            pistolSfx = CreateGunshotClip("PistolShot", 0.11f, 380f);
            rifleSfx = CreateGunshotClip("RifleShot", 0.13f, 240f);
            shotgunSfx = CreateGunshotClip("ShotgunShot", 0.22f, 150f);
            hitmarkerSfx = CreateHitmarkerClip();
            coinSfx = CreateCoinClip();
            enemyHitSfx = CreateEnemyAttackClip();
        }

        public void PlayMusicForScene(string sceneName)
        {
            AudioClip target = sceneName == "GameMap" ? battleMusicClip : menuMusicClip;
            if (target == null) return;
            if (musicSource.clip == target && musicSource.isPlaying) return;
            musicSource.clip = target;
            musicSource.Play();
        }

        public void PlayGunshot(string weaponId)
        {
            if (sfxSource == null) return;
            AudioClip clip = rifleSfx;
            if (weaponId == "pistol_r" || weaponId == "m1911" || weaponId == "uzi") clip = pistolSfx;
            else if (weaponId == "shotgun_p" || weaponId == "launcher_g" || weaponId == "benelli") clip = shotgunSfx;
            sfxSource.pitch = Random.Range(0.94f, 1.06f);
            sfxSource.PlayOneShot(clip, 0.72f);
        }

        public void PlayHitmarker()
        {
            if (sfxSource == null || hitmarkerSfx == null) return;
            sfxSource.pitch = Random.Range(0.98f, 1.05f);
            sfxSource.PlayOneShot(hitmarkerSfx, 0.85f);
        }

        public void PlayCoinPickup()
        {
            if (sfxSource == null || coinSfx == null) return;
            sfxSource.pitch = Random.Range(0.96f, 1.06f);
            sfxSource.PlayOneShot(coinSfx, 0.7f);
        }

        public void PlayEnemyAttack()
        {
            if (sfxSource == null || enemyHitSfx == null) return;
            sfxSource.pitch = Random.Range(0.88f, 1.05f);
            sfxSource.PlayOneShot(enemyHitSfx, 0.65f);
        }

        private AudioClip CreateAmbientLoopClip(string clipName, float freqA, float freqB, float duration, bool pulse)
        {
            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = 0.5f + 0.5f * Mathf.Sin((t / duration) * Mathf.PI * 2f - Mathf.PI * 0.5f);
                float wave = Mathf.Sin(2f * Mathf.PI * freqA * t) * 0.45f
                           + Mathf.Sin(2f * Mathf.PI * freqB * t) * 0.30f
                           + Mathf.Sin(2f * Mathf.PI * (freqA * 1.5f) * t) * 0.15f;
                if (pulse)
                {
                    float beat = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 1.0f * t));
                    wave *= beat;
                }
                data[i] = wave * (0.14f + 0.08f * env);
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateGunshotClip(string clipName, float duration, float punchFreq)
        {
            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(clipName.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float decay = Mathf.Exp(-t * (28f / duration * 0.12f));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thump = Mathf.Sin(2f * Mathf.PI * punchFreq * Mathf.Exp(-t * 14f) * t);
                data[i] = Mathf.Clamp((noise * 0.65f + thump * 0.55f) * decay * 0.7f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateHitmarkerClip()
        {
            const int sampleRate = 22050;
            float duration = 0.055f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 65f);
                float tone = Mathf.Sin(2f * Mathf.PI * 1550f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 2300f * t) * 0.4f;
                data[i] = tone * env * 0.65f;
            }

            AudioClip clip = AudioClip.Create("HitmarkerSfx", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateCoinClip()
        {
            const int sampleRate = 22050;
            float duration = 0.18f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float freq = t < 0.07f ? 987.77f : 1318.51f;
                float env = Mathf.Exp(-t * 16f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            }

            AudioClip clip = AudioClip.Create("CoinSfx", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateEnemyAttackClip()
        {
            const int sampleRate = 22050;
            float duration = 0.16f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 18f);
                float growl = Mathf.Sin(2f * Mathf.PI * (120f - t * 280f) * t);
                data[i] = growl * env * 0.6f;
            }

            AudioClip clip = AudioClip.Create("EnemyAttackSfx", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
