using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controls the in-game Pause Menu toggled with the Escape key,
/// inheriting all Options tab and setting logic from MainMenuController.
/// Works standalone with zero external gameplay package dependencies.
/// </summary>
public class PauseMenuController : MainMenuController
{
    [Header("Pause Menu")]
    public string mainMenuSceneName = "MainMenu";
    public GameObject pauseMenuPanel;

    [Header("Pause Events (Optional)")]
    public UnityEvent onGamePaused;
    public UnityEvent onGameResumed;

    public static bool IsPaused { get; private set; }
    private static PauseMenuController activeInstance;

    protected override bool CanChangeDifficulty => false;

    private bool isPaused = false;
    private float prePauseTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsPaused = false;
        activeInstance = null;
    }

    public static void ForceCloseIfOpen()
    {
        IsPaused = false;
        if (activeInstance == null) return;
        activeInstance.isPaused = false;
        if (activeInstance.pauseMenuPanel != null) activeInstance.pauseMenuPanel.SetActive(false);
        if (activeInstance.optionsPanel != null) activeInstance.optionsPanel.SetActive(false);
    }

    // Optional reflection cache if StarterAssetsInputs exists in target project
    private Component cachedStarterInputs;
    private FieldInfo fiCursorInputForLook;
    private FieldInfo fiCursorLocked;
    private FieldInfo fiLook;
    private FieldInfo fiShoot;
    private FieldInfo fiZoom;
    private FieldInfo fiSlash;
    private MethodInfo miSetCursorState;

    protected override void Start()
    {
        activeInstance = this;
        isPaused = false;
        IsPaused = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        CacheOptionalStarterAssetsInputs();

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);

        SetGameplayCursor(true);

        EnsureBrightnessSlider();
        LoadAllSettings();
        RegisterToggleListeners();
        RegisterButtonClickSounds();
        LockDifficultyInPauseMenu();
    }

    void LockDifficultyInPauseMenu()
    {
        if (difficultyButtons == null || difficultyButtons.Length == 0 || difficultyButtons[0] == null) return;

        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            if (difficultyButtons[i] != null)
            {
                difficultyButtons[i].interactable = false;
            }
        }

        Transform rowTf = difficultyButtons[0].transform.parent;
        if (rowTf == null || rowTf.Find("DifficultyLockOverlay") != null) return;

        GameObject overlayGo = new GameObject("DifficultyLockOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlayGo.transform.SetParent(rowTf, false);
        overlayGo.transform.SetAsLastSibling();

        RectTransform rt = overlayGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(-70f, 0f);
        rt.sizeDelta = new Vector2(332f, 44f);

        Image img = overlayGo.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.90f);
        img.raycastTarget = true;

        GameObject textGo = new GameObject("LockText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(overlayGo.transform, false);

        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(6f, 2f);
        textRt.offsetMax = new Vector2(-6f, -2f);

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI refTmp = difficultyButtons[0].GetComponentInChildren<TextMeshProUGUI>(true);
        if (refTmp != null && refTmp.font != null)
        {
            tmp.font = refTmp.font;
        }
        tmp.text = "ONLY CHANGEABLE IN MAIN MENU";
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 11f;
        tmp.fontSizeMax = 18f;
        tmp.fontSize = 16f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.95f, 0.95f, 0.95f, 1f);
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
    }

    void Update()
    {
        if (PlayerHealth.IsPlayerDead || LevelManager.IsLevelDone) return;
        if (!WasEscapePressedThisFrame()) return;

        if (optionsPanel != null && optionsPanel.activeSelf)
        {
            OnOptionsBackClicked();
        }
        else if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    private static bool WasEscapePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    public void PauseGame()
    {
        if (PlayerHealth.IsPlayerDead || LevelManager.IsLevelDone) return;

        isPaused = true;
        IsPaused = true;
        prePauseTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        Time.fixedDeltaTime = 0.02f;

        SetGameplayCursor(false);

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
        if (optionsPanel != null) optionsPanel.SetActive(false);

        onGamePaused?.Invoke();
    }

    public void ResumeGame()
    {
        isPaused = false;
        IsPaused = false;

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);

        Time.timeScale = prePauseTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        SetGameplayCursor(true);

        onGameResumed?.Invoke();
    }

    public override void OnOptionsClicked()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
            ShowTab(0);
        }
    }

    public override void OnOptionsBackClicked()
    {
        SaveAllSettings();
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
    }

    public void OnMainMenuClicked()
    {
        SaveAllSettings();
        isPaused = false;
        IsPaused = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        SetGameplayCursor(false);
        if (!string.IsNullOrEmpty(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void CacheOptionalStarterAssetsInputs()
    {
        Type starterType = Type.GetType("StarterAssets.StarterAssetsInputs, Assembly-CSharp");
        if (starterType == null)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                starterType = asm.GetType("StarterAssets.StarterAssetsInputs");
                if (starterType != null) break;
            }
        }
        if (starterType == null) return;

        cachedStarterInputs = FindObjectOfType(starterType) as Component;
        fiCursorInputForLook = starterType.GetField("cursorInputForLook");
        fiCursorLocked = starterType.GetField("cursorLocked");
        fiLook = starterType.GetField("look");
        fiShoot = starterType.GetField("shoot");
        fiZoom = starterType.GetField("zoom");
        fiSlash = starterType.GetField("slash");
        miSetCursorState = starterType.GetMethod("SetCursorState");
    }

    private void SetGameplayCursor(bool gameplayActive)
    {
        if (cachedStarterInputs != null)
        {
            fiCursorInputForLook?.SetValue(cachedStarterInputs, gameplayActive);
            fiCursorLocked?.SetValue(cachedStarterInputs, gameplayActive);
            miSetCursorState?.Invoke(cachedStarterInputs, new object[] { gameplayActive });

            if (!gameplayActive)
            {
                fiLook?.SetValue(cachedStarterInputs, Vector2.zero);
                fiShoot?.SetValue(cachedStarterInputs, false);
                fiZoom?.SetValue(cachedStarterInputs, false);
                fiSlash?.SetValue(cachedStarterInputs, false);
            }
        }

        Cursor.lockState = gameplayActive ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !gameplayActive;
    }

    void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
        IsPaused = false;
        if (isPaused)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
    }
}
