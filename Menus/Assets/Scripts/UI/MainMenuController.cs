using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    public string gameSceneName = "";

    [Header("Panels")]
    public GameObject mainButtonsPanel;
    public GameObject optionsPanel;

    [Header("Options Tabs")]
    public GameObject[] tabPanels; // 0: Gameplay, 1: Video, 2: Audio, 3: Controls, 4: Accessibility
    public Image[] tabButtonImages;
    public Sprite tabNormalSprite;
    public Sprite tabActiveSprite;

    [Header("Audio Settings")]
    public Slider masterVolumeSlider;
    public TextMeshProUGUI masterVolumeText;
    public Slider musicVolumeSlider;
    public TextMeshProUGUI musicVolumeText;
    public Slider sfxVolumeSlider;
    public TextMeshProUGUI sfxVolumeText;
    public Toggle bulletTimePitchToggle;
    public Toggle pickupSFXToggle;

    [Header("Video Settings")]
    public Toggle fullscreenToggle;
    public Slider fovSlider;
    public TextMeshProUGUI fovText;
    public Slider screenShakeSlider;
    public TextMeshProUGUI screenShakeText;
    public Toggle muzzleFlashToggle;

    [Header("Gameplay Settings")]
    public Button[] difficultyButtons; // 0: Easy, 1: Normal, 2: Hard
    public Toggle damageVignetteToggle;
    public Toggle bulletTimeFilterToggle;

    [Header("Controls Settings")]
    public Slider mouseSensitivitySlider;
    public TextMeshProUGUI mouseSensitivityText;

    [Header("Accessibility Settings")]
    public Toggle reducedEffectsToggle;
    public Toggle highContrastHUDToggle;
    public Toggle disableScreenShakeToggle;
    public Toggle visualSoundCuesToggle;
    public Toggle autoReloadToggle;

    private int currentDifficulty = 1; // 0: Kolay, 1: Normal, 2: Zor

    protected virtual void Start()
    {
        // Ensure cursor is visible and free
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);

        LoadAllSettings();
        RegisterToggleListeners();
    }

    protected void RegisterToggleListeners()
    {
        if (bulletTimePitchToggle != null) bulletTimePitchToggle.onValueChanged.AddListener(SetBulletTimePitch);
        if (pickupSFXToggle != null) pickupSFXToggle.onValueChanged.AddListener(SetPickupSFX);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        if (muzzleFlashToggle != null) muzzleFlashToggle.onValueChanged.AddListener(SetMuzzleFlash);
        if (damageVignetteToggle != null) damageVignetteToggle.onValueChanged.AddListener(SetDamageVignette);
        if (bulletTimeFilterToggle != null) bulletTimeFilterToggle.onValueChanged.AddListener(SetBulletTimeFilter);
        if (reducedEffectsToggle != null) reducedEffectsToggle.onValueChanged.AddListener(SetReducedEffects);
        if (highContrastHUDToggle != null) highContrastHUDToggle.onValueChanged.AddListener(SetHighContrastHUD);
        if (disableScreenShakeToggle != null) disableScreenShakeToggle.onValueChanged.AddListener(SetDisableScreenShake);
        if (visualSoundCuesToggle != null) visualSoundCuesToggle.onValueChanged.AddListener(SetVisualSoundCues);
        if (autoReloadToggle != null) autoReloadToggle.onValueChanged.AddListener(SetAutoReload);
    }

    public void LoadAllSettings()
    {
        // Audio
        float masterVol = PlayerPrefs.GetFloat("MasterVolume", 1.0f);
        if (masterVolumeSlider != null) { masterVolumeSlider.value = masterVol; SetMasterVolume(masterVol); }

        float musicVol = PlayerPrefs.GetFloat("MusicVolume", 0.8f);
        if (musicVolumeSlider != null) { musicVolumeSlider.value = musicVol; SetMusicVolume(musicVol); }

        float sfxVol = PlayerPrefs.GetFloat("SFXVolume", 0.9f);
        if (sfxVolumeSlider != null) { sfxVolumeSlider.value = sfxVol; SetSFXVolume(sfxVol); }

        if (bulletTimePitchToggle != null) bulletTimePitchToggle.isOn = PlayerPrefs.GetInt("BulletTimePitch", 1) == 1;
        if (pickupSFXToggle != null) pickupSFXToggle.isOn = PlayerPrefs.GetInt("PickupSFX", 1) == 1;

        // Video
        if (fullscreenToggle != null) fullscreenToggle.isOn = Screen.fullScreen;

        float fov = PlayerPrefs.GetFloat("FieldOfView", 90f);
        if (fovSlider != null) { fovSlider.value = fov; SetFOV(fov); }

        float shake = PlayerPrefs.GetFloat("ScreenShake", 1.0f);
        if (screenShakeSlider != null) { screenShakeSlider.value = shake; SetScreenShake(shake); }

        if (muzzleFlashToggle != null) muzzleFlashToggle.isOn = PlayerPrefs.GetInt("MuzzleFlash", 1) == 1;

        // Gameplay
        currentDifficulty = PlayerPrefs.GetInt("Difficulty", 1);
        SetDifficulty(currentDifficulty);

        if (damageVignetteToggle != null) damageVignetteToggle.isOn = PlayerPrefs.GetInt("DamageVignette", 1) == 1;
        if (bulletTimeFilterToggle != null) bulletTimeFilterToggle.isOn = PlayerPrefs.GetInt("BulletTimeFilter", 1) == 1;

        // Controls
        float sens = PlayerPrefs.GetFloat("MouseSensitivity", 1.5f);
        if (mouseSensitivitySlider != null) { mouseSensitivitySlider.value = sens; SetMouseSensitivity(sens); }

        // Accessibility
        if (reducedEffectsToggle != null) reducedEffectsToggle.isOn = PlayerPrefs.GetInt("ReducedEffects", 0) == 1;
        if (highContrastHUDToggle != null) highContrastHUDToggle.isOn = PlayerPrefs.GetInt("HighContrastHUD", 0) == 1;
        if (disableScreenShakeToggle != null) disableScreenShakeToggle.isOn = PlayerPrefs.GetInt("DisableScreenShake", 0) == 1;
        if (visualSoundCuesToggle != null) visualSoundCuesToggle.isOn = PlayerPrefs.GetInt("VisualSoundCues", 0) == 1;
        if (autoReloadToggle != null) autoReloadToggle.isOn = PlayerPrefs.GetInt("AutoReload", 1) == 1;
    }

    #region Main Menu Actions
    public void OnNewGameClicked()
    {
        // TODO: Ana proje sahne yonlendirmesini buraya veya Inspector OnClick olayina baglayin.
        if (!string.IsNullOrEmpty(gameSceneName)) SceneManager.LoadScene(gameSceneName);
    }

    public void OnContinueClicked()
    {
        // TODO: Kayitli oyuna devam etme sahne yonlendirmesini buraya veya Inspector OnClick olayina baglayin.
        if (!string.IsNullOrEmpty(gameSceneName)) SceneManager.LoadScene(gameSceneName);
    }

    public virtual void OnOptionsClicked()
    {
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
            ShowTab(0); // Open on first tab (Gameplay)
        }
    }

    public virtual void OnOptionsBackClicked()
    {
        SaveAllSettings();
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
    }

    public void OnQuitGameClicked()
    {
        Debug.Log("[MainMenu] Quit Game requested");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    #endregion

    #region Tab Navigation
    public void ShowTab(int tabIndex)
    {
        if (tabPanels == null) return;
        for (int i = 0; i < tabPanels.Length; i++)
        {
            if (tabPanels[i] != null)
            {
                tabPanels[i].SetActive(i == tabIndex);
            }
        }

        // Update tab button visual state
        if (tabButtonImages != null)
        {
            for (int i = 0; i < tabButtonImages.Length; i++)
            {
                if (tabButtonImages[i] != null)
                {
                    bool isActive = (i == tabIndex);
                    if (tabActiveSprite != null && tabNormalSprite != null)
                    {
                        tabButtonImages[i].sprite = isActive ? tabActiveSprite : tabNormalSprite;
                    }
                    tabButtonImages[i].color = isActive
                        ? new Color(0.902f, 0.149f, 0.129f, 1f)
                        : new Color(0.22f, 0.22f, 0.22f, 1f);
                }
            }
        }
    }
    #endregion

    #region Audio Settings
    public void SetMasterVolume(float vol)
    {
        AudioListener.volume = vol;
        PlayerPrefs.SetFloat("MasterVolume", vol);
        if (masterVolumeText != null) masterVolumeText.text = Mathf.RoundToInt(vol * 100f) + "%";
    }

    public void SetMusicVolume(float vol)
    {
        PlayerPrefs.SetFloat("MusicVolume", vol);
        if (musicVolumeText != null) musicVolumeText.text = Mathf.RoundToInt(vol * 100f) + "%";
    }

    public void SetSFXVolume(float vol)
    {
        PlayerPrefs.SetFloat("SFXVolume", vol);
        if (sfxVolumeText != null) sfxVolumeText.text = Mathf.RoundToInt(vol * 100f) + "%";
    }

    public void SetBulletTimePitch(bool enabled)
    {
        PlayerPrefs.SetInt("BulletTimePitch", enabled ? 1 : 0);
    }

    public void SetPickupSFX(bool enabled)
    {
        PlayerPrefs.SetInt("PickupSFX", enabled ? 1 : 0);
    }
    #endregion

    #region Video Settings
    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt("Fullscreen", isFullscreen ? 1 : 0);
    }

    public void SetFOV(float fov)
    {
        PlayerPrefs.SetFloat("FieldOfView", fov);
        if (fovText != null) fovText.text = Mathf.RoundToInt(fov) + "°";
    }

    public void SetScreenShake(float shake)
    {
        PlayerPrefs.SetFloat("ScreenShake", shake);
        if (screenShakeText != null) screenShakeText.text = Mathf.RoundToInt(shake * 100f) + "%";
    }

    public void SetMuzzleFlash(bool enabled)
    {
        PlayerPrefs.SetInt("MuzzleFlash", enabled ? 1 : 0);
    }
    #endregion

    #region Gameplay Settings
    public void SetDifficulty(int diffIndex)
    {
        currentDifficulty = diffIndex;
        PlayerPrefs.SetInt("Difficulty", currentDifficulty);

        if (difficultyButtons != null)
        {
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                if (difficultyButtons[i] != null)
                {
                    var img = difficultyButtons[i].GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = (i == currentDifficulty) ? new Color(0.9f, 0.15f, 0.13f, 1f) : new Color(0.2f, 0.2f, 0.25f, 1f);
                    }
                }
            }
        }
    }

    public void SetDamageVignette(bool enabled)
    {
        PlayerPrefs.SetInt("DamageVignette", enabled ? 1 : 0);
    }

    public void SetBulletTimeFilter(bool enabled)
    {
        PlayerPrefs.SetInt("BulletTimeFilter", enabled ? 1 : 0);
    }
    #endregion

    #region Controls Settings
    public void SetMouseSensitivity(float sens)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", sens);
        if (mouseSensitivityText != null) mouseSensitivityText.text = sens.ToString("F1");
    }
    #endregion

    #region Accessibility Settings
    public void SetReducedEffects(bool enabled)
    {
        PlayerPrefs.SetInt("ReducedEffects", enabled ? 1 : 0);
        if (enabled)
        {
            if (screenShakeSlider != null) { screenShakeSlider.value = 0.2f; SetScreenShake(0.2f); }
            if (muzzleFlashToggle != null) muzzleFlashToggle.isOn = false;
        }
    }

    public void SetHighContrastHUD(bool enabled)
    {
        PlayerPrefs.SetInt("HighContrastHUD", enabled ? 1 : 0);
    }

    public void SetDisableScreenShake(bool disabled)
    {
        PlayerPrefs.SetInt("DisableScreenShake", disabled ? 1 : 0);
        if (disabled && screenShakeSlider != null)
        {
            screenShakeSlider.value = 0f;
            SetScreenShake(0f);
        }
    }

    public void SetVisualSoundCues(bool enabled)
    {
        PlayerPrefs.SetInt("VisualSoundCues", enabled ? 1 : 0);
    }

    public void SetAutoReload(bool enabled)
    {
        PlayerPrefs.SetInt("AutoReload", enabled ? 1 : 0);
    }
    #endregion

    public void ResetToDefaults()
    {
        PlayerPrefs.DeleteAll();
        LoadAllSettings();
        Debug.Log("[MainMenu] All settings reset to defaults.");
    }

    public void SaveAllSettings()
    {
        PlayerPrefs.Save();
        Debug.Log("[MainMenu] All settings saved to PlayerPrefs.");
    }
}
