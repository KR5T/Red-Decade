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
    public Slider brightnessSlider;
    public TextMeshProUGUI brightnessText;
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

    protected virtual bool CanChangeDifficulty => true;

    private int currentDifficulty = 1; // 0: Easy, 1: Normal, 2: Hard
    private readonly HashSet<Button> registeredClickButtons = new HashSet<Button>();
    private Button continueButton;
    private TextMeshProUGUI continueButtonText;

    protected virtual void Start()
    {
        // Ensure cursor is visible and free
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);

        EnsureBrightnessSlider();
        LoadAllSettings();
        RegisterToggleListeners();
        RegisterButtonClickSounds();
        RefreshContinueButton();
    }

    protected void RefreshContinueButton()
    {
        if (mainButtonsPanel == null || !CanChangeDifficulty) return;

        if (continueButton == null)
        {
            Button[] buttons = mainButtonsPanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].name.IndexOf("Continue", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continueButton = buttons[i];
                    continueButtonText = continueButton.GetComponentInChildren<TextMeshProUGUI>(true);
                    break;
                }
            }
        }

        if (continueButton == null) return;

        bool hasCheckpoint = GameSettings.HasCheckpoint;
        continueButton.interactable = hasCheckpoint;
        if (continueButtonText != null)
        {
            continueButtonText.color = hasCheckpoint
                ? new Color(0.95f, 0.15f, 0.15f, 1f)
                : new Color(0.45f, 0.45f, 0.45f, 0.85f);
        }
    }

    protected void RegisterButtonClickSounds()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button b = buttons[i];
            if (b != null && registeredClickButtons.Add(b))
            {
                b.onClick.AddListener(PlayButtonClickSFX);
            }
        }
    }

    protected void PlayButtonClickSFX()
    {
        GameAudio.PlayUI("SFX_UI_Click", 0.8f);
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

    protected void EnsureBrightnessSlider()
    {
        if (brightnessSlider != null || screenShakeSlider == null || screenShakeSlider.transform.parent == null) return;

        Transform rowTemplate = screenShakeSlider.transform.parent;
        Transform videoPanel = rowTemplate.parent;
        if (videoPanel == null) return;

        Transform existing = videoPanel.Find("Sli_Brightness");
        GameObject row = existing != null ? existing.gameObject : Instantiate(rowTemplate.gameObject, videoPanel);
        row.name = "Sli_Brightness";
        row.transform.localScale = Vector3.one;

        RectTransform rt = row.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -110f);
        }

        Transform labelTf = row.transform.Find("Label");
        if (labelTf != null)
        {
            TextMeshProUGUI labelTmp = labelTf.GetComponent<TextMeshProUGUI>();
            if (labelTmp != null) labelTmp.text = "SCREEN BRIGHTNESS";
        }

        Transform valueTf = row.transform.Find("ValueText");
        if (valueTf != null)
        {
            brightnessText = valueTf.GetComponent<TextMeshProUGUI>();
        }

        brightnessSlider = row.GetComponentInChildren<Slider>(true);
        if (brightnessSlider != null)
        {
            // Wipe cloned persistent Inspector listeners (e.g. SetScreenShake) before binding brightness.
            brightnessSlider.onValueChanged = new Slider.SliderEvent();
            brightnessSlider.minValue = 0.5f;
            brightnessSlider.maxValue = 1.5f;
            brightnessSlider.wholeNumbers = false;
            brightnessSlider.onValueChanged.AddListener(SetBrightness);
        }
    }

    public void LoadAllSettings()
    {
        // Audio
        float masterVol = GameSettings.MasterVolume;
        if (masterVolumeSlider != null) { masterVolumeSlider.SetValueWithoutNotify(masterVol); SetMasterVolume(masterVol); }

        float musicVol = GameSettings.MusicVolume;
        if (musicVolumeSlider != null) { musicVolumeSlider.SetValueWithoutNotify(musicVol); SetMusicVolume(musicVol); }

        float sfxVol = GameSettings.SFXVolume;
        if (sfxVolumeSlider != null) { sfxVolumeSlider.SetValueWithoutNotify(sfxVol); SetSFXVolume(sfxVol); }

        if (bulletTimePitchToggle != null) bulletTimePitchToggle.SetIsOnWithoutNotify(GameSettings.BulletTimePitch);
        if (pickupSFXToggle != null) pickupSFXToggle.SetIsOnWithoutNotify(GameSettings.PickupSFX);

        // Video
        bool fs = GameSettings.Fullscreen;
        Screen.fullScreen = fs;
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(fs);

        float fov = GameSettings.FieldOfView;
        if (fovSlider != null) { fovSlider.SetValueWithoutNotify(fov); SetFOV(fov); }

        float shake = GameSettings.ScreenShake;
        if (screenShakeSlider != null) { screenShakeSlider.SetValueWithoutNotify(shake); SetScreenShake(shake); }

        float brightness = GameSettings.ScreenBrightness;
        if (brightnessSlider != null)
        {
            brightnessSlider.SetValueWithoutNotify(brightness);
            SetBrightness(brightness);
        }

        if (muzzleFlashToggle != null) muzzleFlashToggle.SetIsOnWithoutNotify(GameSettings.MuzzleFlash);

        // Gameplay
        currentDifficulty = GameSettings.Difficulty;
        UpdateDifficultyVisuals();

        if (damageVignetteToggle != null) damageVignetteToggle.SetIsOnWithoutNotify(GameSettings.DamageVignette);
        if (bulletTimeFilterToggle != null) bulletTimeFilterToggle.SetIsOnWithoutNotify(GameSettings.BulletTimeFilter);

        // Controls
        float sens = GameSettings.MouseSensitivity;
        if (mouseSensitivitySlider != null) { mouseSensitivitySlider.SetValueWithoutNotify(sens); SetMouseSensitivity(sens); }

        // Accessibility
        if (reducedEffectsToggle != null) reducedEffectsToggle.SetIsOnWithoutNotify(GameSettings.ReducedEffects);
        if (highContrastHUDToggle != null) highContrastHUDToggle.SetIsOnWithoutNotify(GameSettings.HighContrastHUD);
        if (disableScreenShakeToggle != null) disableScreenShakeToggle.SetIsOnWithoutNotify(GameSettings.DisableScreenShake);
        if (visualSoundCuesToggle != null) visualSoundCuesToggle.SetIsOnWithoutNotify(GameSettings.VisualSoundCues);
        if (autoReloadToggle != null) autoReloadToggle.SetIsOnWithoutNotify(GameSettings.AutoReload);
    }

    #region Main Menu Actions
    public void OnNewGameClicked()
    {
        GameSettings.ClearCheckpoint();
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        PlayerHealth.ResetDeathFlag();
        if (string.IsNullOrEmpty(gameSceneName)) return;
        DiaryIntro.Show(() => SceneManager.LoadScene(gameSceneName));
    }

    public void OnContinueClicked()
    {
        if (!GameSettings.HasCheckpoint) return;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        PlayerHealth.ResetDeathFlag();
        SceneManager.LoadScene(GameSettings.CheckpointScene);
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

    public void SetBrightness(float brightness)
    {
        brightness = Mathf.Clamp(brightness, 0.5f, 1.5f);
        PlayerPrefs.SetFloat("ScreenBrightness", brightness);
        if (brightnessText != null) brightnessText.text = Mathf.RoundToInt(brightness * 100f) + "%";
        GameAudio.ApplyBrightnessNow();
    }

    public void SetMuzzleFlash(bool enabled)
    {
        PlayerPrefs.SetInt("MuzzleFlash", enabled ? 1 : 0);
    }
    #endregion

    #region Gameplay Settings
    public virtual void SetDifficulty(int diffIndex)
    {
        if (!CanChangeDifficulty)
        {
            UpdateDifficultyVisuals();
            return;
        }
        currentDifficulty = Mathf.Clamp(diffIndex, 0, 2);
        PlayerPrefs.SetInt("Difficulty", currentDifficulty);
        UpdateDifficultyVisuals();
    }

    protected void UpdateDifficultyVisuals()
    {
        if (difficultyButtons == null) return;
        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            if (difficultyButtons[i] != null)
            {
                var img = difficultyButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = (i == currentDifficulty)
                        ? new Color(0.9f, 0.15f, 0.13f, 1f)
                        : new Color(0.2f, 0.2f, 0.25f, 1f);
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
        GameAudio.ApplyBrightnessNow();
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
    }

    public void SetHighContrastHUD(bool enabled)
    {
        PlayerPrefs.SetInt("HighContrastHUD", enabled ? 1 : 0);
    }

    public void SetDisableScreenShake(bool disabled)
    {
        PlayerPrefs.SetInt("DisableScreenShake", disabled ? 1 : 0);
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
        GameSettings.ResetAllSettings(CanChangeDifficulty);
        LoadAllSettings();
        SaveAllSettings();
        Debug.Log("[MainMenu] All settings reset to defaults.");
    }

    public void SaveAllSettings()
    {
        PlayerPrefs.Save();
        Debug.Log("[MainMenu] All settings saved to PlayerPrefs.");
    }
}
