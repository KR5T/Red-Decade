using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using StarterAssets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    public static bool IsPlayerDead { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsPlayerDead = false;
    }

    public static void ResetDeathFlag()
    {
        IsPlayerDead = false;
    }

    public int health = 100;
    public CinemachineVirtualCamera deathVirtualCamera;
    public CinemachineImpulseSource impulseSource;
    public Transform weaponCamera;
    public GameObject canvases, gameOverCanvas;
    public RectMask2D healthBar;

    DirectionalDamageVignette damageVignette;
    Image healthContrastBg;

    void Awake()
    {
        IsPlayerDead = false;
    }

    void Start()
    {
        if (canvases != null)
        {
            healthBar = canvases.GetComponentInChildren<RectMask2D>();
            Transform hbFull = canvases.transform.Find("Live Canvas/HealthBarFull")
                ?? (healthBar != null && healthBar.transform.parent != null
                    ? healthBar.transform.parent.Find("HealthBarFull")
                    : null);
            if (hbFull != null)
            {
                Transform existingBg = hbFull.Find("HealthContrastBG");
                if (existingBg == null)
                {
                    GameObject bgGo = new GameObject("HealthContrastBG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    bgGo.transform.SetParent(hbFull, false);
                    bgGo.transform.SetAsFirstSibling();

                    RectTransform bgRt = bgGo.GetComponent<RectTransform>();
                    bgRt.anchorMin = Vector2.zero;
                    bgRt.anchorMax = Vector2.one;
                    bgRt.offsetMin = new Vector2(-12f, -12f);
                    bgRt.offsetMax = new Vector2(12f, 12f);

                    healthContrastBg = bgGo.GetComponent<Image>();
                    healthContrastBg.color = new Color(0f, 0f, 0f, 0.65f);
                    healthContrastBg.raycastTarget = false;
                    healthContrastBg.enabled = GameSettings.HighContrastHUD;
                }
                else
                {
                    healthContrastBg = existingBg.GetComponent<Image>();
                }
            }
        }
        damageVignette = DirectionalDamageVignette.GetOrCreate();
    }

    void Update()
    {
        if (healthContrastBg != null)
        {
            healthContrastBg.enabled = GameSettings.HighContrastHUD;
        }
    }

    public void TakeDamage(int damageTaken)
    {
        TakeDamage(damageTaken, null);
    }

    public void TakeDamage(int damageTaken, Vector3? damageSourcePosition)
    {
        if (IsPlayerDead || health <= 0) return;

        int scaledDamage = Mathf.Max(1, Mathf.RoundToInt(damageTaken * GameSettings.EnemyDamageMultiplier));
        health = Mathf.Max(0, health - scaledDamage);

        GameAudio.Play(health <= 0 ? "SFX_Player_Death" : "SFX_Player_Hurt", 1f, health <= 0 ? null : "PLAYER HURT");

        float shake = GameSettings.ScreenShakeMultiplier;
        if (impulseSource != null && shake > 0f)
        {
            impulseSource.GenerateImpulse(shake);
        }

        if (healthBar != null)
        {
            var pad = healthBar.padding;
            pad.w -= scaledDamage * 2.61f;
            healthBar.padding = pad;
        }

        if (health > 0)
        {
            if (damageVignette == null)
            {
                damageVignette = DirectionalDamageVignette.GetOrCreate();
            }
            if (damageVignette != null)
            {
                Transform camT = Camera.main != null ? Camera.main.transform : transform;
                damageVignette.ShowDamage(damageSourcePosition, transform, camT);
            }
            return;
        }

        // Player died
        IsPlayerDead = true;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        GameAudio.SetBulletTimeAudio(false);
        PauseMenuController.ForceCloseIfOpen();

        if (damageVignette != null)
        {
            damageVignette.ClearImmediate();
        }

        if (weaponCamera != null)
        {
            weaponCamera.parent = null;
        }
        if (deathVirtualCamera != null)
        {
            deathVirtualCamera.Priority = 11;
        }
        if (canvases != null)
        {
            canvases.SetActive(false);
        }
        if (gameOverCanvas != null)
        {
            EnsureGameOverBackdrop(gameOverCanvas);
            gameOverCanvas.SetActive(true);
        }

        StarterAssetsInputs starterAssetsInputs = FindFirstObjectByType<StarterAssetsInputs>();
        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.SetCursorState(false);
            starterAssetsInputs.look = Vector2.zero;
            starterAssetsInputs.shoot = false;
            starterAssetsInputs.zoom = false;
            starterAssetsInputs.slash = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        Destroy(this.gameObject);
    }

    static void EnsureGameOverBackdrop(GameObject gameOverRoot)
    {
        if (gameOverRoot.transform.Find("GameOverBackdrop") != null) return;

        GameObject backdrop = new GameObject("GameOverBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        backdrop.transform.SetParent(gameOverRoot.transform, false);
        backdrop.transform.SetAsFirstSibling();

        RectTransform rt = backdrop.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = backdrop.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.85f);
        img.raycastTarget = false;
    }
}
