using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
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

    private bool isPaused = false;
    private float prePauseTimeScale = 1f;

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
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        CacheOptionalStarterAssetsInputs();

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);

        SetGameplayCursor(true);

        LoadAllSettings();
        RegisterToggleListeners();
    }

    void Update()
    {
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
        isPaused = true;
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
        if (isPaused)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
    }
}
