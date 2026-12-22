using System;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Applies menu settings (PlayerPrefs via GameSettings) and plays game audio cleanly.
// Auto-bootstraps once; does not need to be placed in scenes.
public class GameAudio : MonoBehaviour
{
    static GameAudio instance;
    static readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();

    public static event Action<string> SoundCueTriggered;
    public static float CurrentSfxPitch { get; private set; } = 1f;
    public static bool IsBulletTimeActive { get; private set; }

    AudioSource music;
    AudioSource sfxSource;
    AudioSource uiSource;
    FirstPersonController fpc;
    CharacterController cc;
    float baseRotation = -1f;
    float stepTimer;
    Volume sceneVolume;
    ColorAdjustments sceneColorAdjustments;
    bool hasSceneLighting;
    float basePostExposure;
    float baseAmbientIntensity;
    Color baseAmbientLight;
    AmbientMode baseAmbientMode;
    float lastAppliedBrightness = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        clipCache.Clear();
        SoundCueTriggered = null;
        CurrentSfxPitch = 1f;
        IsBulletTimeActive = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    static GameAudio EnsureInstance()
    {
        if (instance == null)
        {
            Bootstrap();
        }
        return instance;
    }

    public static float SfxVolume => GameSettings.SFXVolume;
    public static float MusicVolume => GameSettings.MusicVolume;

    public static AudioClip LoadClip(string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return null;
        if (clipCache.TryGetValue(clipName, out AudioClip cached) && cached != null)
        {
            return cached;
        }
        AudioClip clip = Resources.Load<AudioClip>("NewSound/" + clipName);
        if (clip != null)
        {
            clipCache[clipName] = clip;
        }
        return clip;
    }

    public static void NotifyVisualCue(string visualCue)
    {
        if (!string.IsNullOrEmpty(visualCue) && GameSettings.VisualSoundCues)
        {
            SoundCueTriggered?.Invoke(visualCue);
        }
    }

    // Plays a clip from Resources/NewSound using the 2D SFX AudioSource.
    public static void Play(string clipName, float volume = 1f, string visualCue = null)
    {
        AudioClip clip = LoadClip(clipName);
        if (clip == null) return;
        GameAudio inst = EnsureInstance();
        if (inst != null && inst.sfxSource != null)
        {
            inst.sfxSource.PlayOneShot(clip, volume * GameSettings.SFXVolume);
        }
        NotifyVisualCue(visualCue);
    }

    // Plays a UI clip that ignores listener pause and bullet-time pitch.
    public static void PlayUI(string clipName, float volume = 1f)
    {
        AudioClip clip = LoadClip(clipName);
        if (clip == null) return;
        GameAudio inst = EnsureInstance();
        if (inst != null && inst.uiSource != null)
        {
            inst.uiSource.PlayOneShot(clip, volume * GameSettings.SFXVolume);
        }
    }

    // Plays an external AudioClip through the centralized SFX channel.
    public static void PlayClip(AudioClip clip, float volume = 1f, string visualCue = null)
    {
        if (clip == null) return;
        GameAudio inst = EnsureInstance();
        if (inst != null && inst.sfxSource != null)
        {
            inst.sfxSource.PlayOneShot(clip, volume * GameSettings.SFXVolume);
        }
        NotifyVisualCue(visualCue);
    }

    public static void PlayRandom(string prefix, int count, float volume = 1f, string visualCue = null)
    {
        Play(prefix + UnityEngine.Random.Range(1, count + 1).ToString("00"), volume, visualCue);
    }

    public static void PlayDelayed(string clipName, float delaySeconds, float volume = 1f, string visualCue = null)
    {
        if (delaySeconds <= 0f)
        {
            Play(clipName, volume, visualCue);
            return;
        }
        GameAudio inst = EnsureInstance();
        if (inst != null)
        {
            inst.StartCoroutine(inst.PlayDelayedRoutine(clipName, delaySeconds, volume, visualCue));
        }
    }

    public static void PlayRandomDelayed(string prefix, int count, float delaySeconds, float volume = 1f, string visualCue = null)
    {
        PlayDelayed(prefix + UnityEngine.Random.Range(1, count + 1).ToString("00"), delaySeconds, volume, visualCue);
    }

    System.Collections.IEnumerator PlayDelayedRoutine(string clipName, float delaySeconds, float volume, string visualCue)
    {
        yield return new WaitForSecondsRealtime(delaySeconds);
        Play(clipName, volume, visualCue);
    }

    public static void ApplyBrightnessNow()
    {
        GameAudio inst = instance;
        if (inst != null)
        {
            inst.ApplyBrightness(true);
        }
    }

    public static void SetBulletTimeAudio(bool active)
    {
        IsBulletTimeActive = active;
        GameAudio inst = instance;
        bool pitchEnabled = active && GameSettings.BulletTimePitch;
        float musicPitch = pitchEnabled ? 0.65f : 1f;
        float sfxPitch = pitchEnabled ? 0.72f : 1f;
        CurrentSfxPitch = sfxPitch;

        if (inst != null)
        {
            if (inst.music != null) inst.music.pitch = musicPitch;
            if (inst.sfxSource != null) inst.sfxSource.pitch = sfxPitch;
            inst.ApplyBrightness(true);
        }
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.spatialBlend = 0f;
        music.playOnAwake = false;
        music.clip = LoadClip("BGM_City_Ambience");

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.playOnAwake = false;

        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.loop = false;
        uiSource.spatialBlend = 0f;
        uiSource.playOnAwake = false;
        uiSource.ignoreListenerPause = true;
        uiSource.pitch = 1f;

        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        fpc = null;
        cc = null;
        baseRotation = -1f;
        stepTimer = 0f;
        SetBulletTimeAudio(false);

        AudioListener.volume = GameSettings.MasterVolume;
        bool inLevel = scene.name.StartsWith("Level");
        if (inLevel && music.clip != null)
        {
            music.volume = GameSettings.MusicVolume * 0.5f;
            if (!music.isPlaying) music.Play();
        }
        else
        {
            music.Stop();
        }

        CaptureSceneLighting();
        ApplyBrightness(true);
    }

    void CaptureSceneLighting()
    {
        sceneVolume = null;
        sceneColorAdjustments = null;
        hasSceneLighting = true;
        baseAmbientMode = RenderSettings.ambientMode;
        baseAmbientIntensity = RenderSettings.ambientIntensity;
        baseAmbientLight = RenderSettings.ambientLight;
        lastAppliedBrightness = -1f;

        Volume[] volumes = FindObjectsOfType<Volume>();
        Volume fallback = null;
        for (int i = 0; i < volumes.Length; i++)
        {
            Volume v = volumes[i];
            if (v == null || v.sharedProfile == null) continue;
            if (v.isGlobal)
            {
                sceneVolume = v;
                break;
            }
            if (fallback == null) fallback = v;
        }
        if (sceneVolume == null) sceneVolume = fallback;

        if (sceneVolume != null)
        {
            VolumeProfile runtimeProfile = sceneVolume.profile;
            if (runtimeProfile != null)
            {
                if (!runtimeProfile.TryGet(out sceneColorAdjustments))
                {
                    sceneColorAdjustments = runtimeProfile.Add<ColorAdjustments>(false);
                    basePostExposure = 0f;
                }
                else
                {
                    basePostExposure = sceneColorAdjustments.postExposure.overrideState
                        ? sceneColorAdjustments.postExposure.value
                        : 0f;
                }
            }
        }
    }

    void ApplyBrightness(bool force = false)
    {
        if (!hasSceneLighting) return;
        float b = GameSettings.ScreenBrightness;
        if (IsBulletTimeActive && GameSettings.BulletTimeFilter)
        {
            int currentPercent = Mathf.RoundToInt(b * 100f);
            int dimmedPercent = (currentPercent * 35) / 100; // exact floor: 100 -> 35, 150 -> 52, 50 -> 17
            b = dimmedPercent / 100f;
        }
        if (!force && Mathf.Approximately(b, lastAppliedBrightness)) return;
        lastAppliedBrightness = b;

        if (sceneColorAdjustments != null)
        {
            sceneColorAdjustments.active = true;
            sceneColorAdjustments.postExposure.overrideState = true;
            sceneColorAdjustments.postExposure.value = basePostExposure + (b - 1.0f) * 1.6f;
        }

        float ambientFactor = 1.10f * b;
        if (baseAmbientMode == AmbientMode.Flat)
        {
            Color scaled = baseAmbientLight * ambientFactor;
            scaled.a = baseAmbientLight.a;
            RenderSettings.ambientLight = scaled;
        }
        else
        {
            RenderSettings.ambientIntensity = baseAmbientIntensity * ambientFactor;
        }
    }

    void Update()
    {
        AudioListener.volume = GameSettings.MasterVolume;
        if (music != null && music.isPlaying)
        {
            music.volume = GameSettings.MusicVolume * 0.5f;
        }
        ApplyBrightness();

        if (fpc == null)
        {
            fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc == null) return;
            cc = fpc.GetComponent<CharacterController>();
            baseRotation = fpc.RotationSpeed;
        }

        // Mouse sensitivity: default 1.5 equals base rotation speed, scaled cleanly by zoom multiplier.
        float sensMultiplier = GameSettings.MouseSensitivity / 1.5f;
        fpc.RotationChange(baseRotation * sensMultiplier * ActiveWeapon.ZoomSensitivityMultiplier);

        // Footsteps
        if (!PlayerHealth.IsPlayerDead && !PauseMenuController.IsPaused && cc != null && cc.isGrounded && Time.timeScale > 0f)
        {
            float playerScale = IsBulletTimeActive ? 1.5f : 1f;
            float speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude / playerScale;
            if (speed > 0.5f)
            {
                stepTimer -= Time.deltaTime * playerScale;
                if (stepTimer <= 0f)
                {
                    PlayRandom("SFX_Player_Footstep_", 4, 0.5f);
                    stepTimer = speed > 4.5f ? 0.3f : 0.45f;
                }
            }
            else
            {
                stepTimer = 0f;
            }
        }
    }
}
