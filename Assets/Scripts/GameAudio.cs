using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu ayarlarini (PlayerPrefs) oyuna uygular ve yeni sesleri calar.
// Kendini otomatik kurar; sahneye eklemek gerekmez.
public class GameAudio : MonoBehaviour
{
    static GameAudio instance;
    AudioSource music;
    FirstPersonController fpc;
    CharacterController cc;
    float baseRotation = -1f;
    float stepTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    public static float SfxVolume { get { return PlayerPrefs.GetFloat("SFXVolume", 0.9f); } }
    public static float MusicVolume { get { return PlayerPrefs.GetFloat("MusicVolume", 0.8f); } }

    // Resources/NewSound altindaki sesi kamera konumunda calar.
    public static void Play(string clipName, float volume = 1f)
    {
        var clip = Resources.Load<AudioClip>("NewSound/" + clipName);
        if (clip == null || Camera.main == null) return;
        AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, volume * SfxVolume);
    }

    public static void PlayRandom(string prefix, int count, float volume = 1f)
    {
        Play(prefix + Random.Range(1, count + 1).ToString("00"), volume);
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.spatialBlend = 0f;
        music.clip = Resources.Load<AudioClip>("NewSound/BGM_City_Ambience");
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        fpc = null; cc = null; baseRotation = -1f;
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        bool inLevel = scene.name.StartsWith("Level");
        if (inLevel && music.clip != null) { music.volume = MusicVolume * 0.5f; if (!music.isPlaying) music.Play(); }
        else music.Stop();
    }

    void Update()
    {
        if (music.isPlaying) music.volume = MusicVolume * 0.5f;

        if (fpc == null)
        {
            fpc = FindFirstObjectByType<FirstPersonController>();
            if (fpc == null) return;
            cc = fpc.GetComponent<CharacterController>();
            baseRotation = fpc.RotationSpeed;
        }

        // Fare hassasiyeti: menudeki varsayilan 1.5 = oyunun kendi hizi
        fpc.RotationChange(baseRotation * PlayerPrefs.GetFloat("MouseSensitivity", 1.5f) / 1.5f);

        // Ayak sesleri
        if (cc != null && cc.isGrounded && Time.timeScale > 0f)
        {
            float speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;
            if (speed > 0.5f)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    PlayRandom("SFX_Player_Footstep_", 4, 0.5f);
                    stepTimer = speed > 4.5f ? 0.3f : 0.45f;
                }
            }
            else stepTimer = 0f;
        }
    }
}
