using UnityEngine;

/// <summary>
/// Centralized read-only bridge over PlayerPrefs keys written by MainMenuController.
/// </summary>
public static class GameSettings
{
    public static float MasterVolume => Mathf.Clamp01(PlayerPrefs.GetFloat("MasterVolume", 1f));
    public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", 0.8f));
    public static float SFXVolume => Mathf.Clamp01(PlayerPrefs.GetFloat("SFXVolume", 0.9f));
    public static bool BulletTimePitch => PlayerPrefs.GetInt("BulletTimePitch", 1) == 1;
    public static bool PickupSFX => PlayerPrefs.GetInt("PickupSFX", 1) == 1;

    public static float FieldOfView => Mathf.Clamp(PlayerPrefs.GetFloat("FieldOfView", 90f), 60f, 110f);
    public static float ScreenBrightness => Mathf.Clamp(PlayerPrefs.GetFloat("ScreenBrightness", 1.0f), 0.5f, 1.5f);
    public static bool Fullscreen => PlayerPrefs.GetInt("Fullscreen", 1) == 1;

    public static float GetVerticalFOV(Camera cam)
    {
        float aspect = (cam != null && cam.aspect > 0.1f) ? cam.aspect : (16f / 9f);
        return Camera.HorizontalToVerticalFieldOfView(FieldOfView, aspect);
    }

    public static float ScreenShake => Mathf.Clamp01(PlayerPrefs.GetFloat("ScreenShake", 1f));
    public static bool DisableScreenShake => PlayerPrefs.GetInt("DisableScreenShake", 0) == 1;
    public static bool ReducedEffects => PlayerPrefs.GetInt("ReducedEffects", 0) == 1;

    public static float ScreenShakeMultiplier =>
        DisableScreenShake ? 0f : ScreenShake * (ReducedEffects ? 0.35f : 1f);

    public static bool MuzzleFlash => PlayerPrefs.GetInt("MuzzleFlash", 1) == 1;

    // 0: Easy, 1: Normal, 2: Hard
    public static int Difficulty => PlayerPrefs.GetInt("Difficulty", 1);

    public static float EnemyDamageMultiplier
    {
        get
        {
            switch (Difficulty)
            {
                case 0: return 0.65f;
                case 2: return 1.25f;
                default: return 1f;
            }
        }
    }

    public static float EnemyHealthMultiplier
    {
        get
        {
            switch (Difficulty)
            {
                case 0: return 0.75f;
                case 2: return 1.20f;
                default: return 1f;
            }
        }
    }

    public static bool DamageVignette => PlayerPrefs.GetInt("DamageVignette", 1) == 1;
    public static bool BulletTimeFilter => PlayerPrefs.GetInt("BulletTimeFilter", 1) == 1;
    public static float MouseSensitivity => Mathf.Clamp(PlayerPrefs.GetFloat("MouseSensitivity", 1.5f), 0.2f, 5f);
    public static bool HighContrastHUD => PlayerPrefs.GetInt("HighContrastHUD", 0) == 1;
    public static bool VisualSoundCues => PlayerPrefs.GetInt("VisualSoundCues", 0) == 1;
    public static bool AutoReload => PlayerPrefs.GetInt("AutoReload", 1) == 1;

    const string CheckpointKey = "CheckpointScene";

    public static string CheckpointScene => PlayerPrefs.GetString(CheckpointKey, string.Empty);
    public static bool HasCheckpoint => !string.IsNullOrEmpty(CheckpointScene);

    public static void SaveCheckpoint(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        PlayerPrefs.SetString(CheckpointKey, sceneName);
        PlayerPrefs.Save();
    }

    public static void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey(CheckpointKey);
        PlayerPrefs.Save();
    }

    public static void ResetAllSettings(bool includeDifficulty = true)
    {
        string[] keys =
        {
            "MasterVolume",
            "MusicVolume",
            "SFXVolume",
            "BulletTimePitch",
            "PickupSFX",
            "Fullscreen",
            "FieldOfView",
            "ScreenShake",
            "ScreenBrightness",
            "MuzzleFlash",
            "DamageVignette",
            "BulletTimeFilter",
            "MouseSensitivity",
            "ReducedEffects",
            "HighContrastHUD",
            "DisableScreenShake",
            "VisualSoundCues",
            "AutoReload"
        };

        for (int i = 0; i < keys.Length; i++)
        {
            PlayerPrefs.DeleteKey(keys[i]);
        }

        if (includeDifficulty)
        {
            PlayerPrefs.DeleteKey("Difficulty");
        }
    }
}
