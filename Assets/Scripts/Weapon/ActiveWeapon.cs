using System.Collections;
using Cinemachine;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ActiveWeapon : MonoBehaviour
{
    public static float ZoomSensitivityMultiplier { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        ZoomSensitivityMultiplier = 1f;
    }

    public WeaponSO startingWeaponSO;
    public WeaponSO katanaWeaponSO;
    public WeaponSO currentWeaponSO;

    public GameObject zoomCroos, crossHair, ammoIcon;
    public TMP_Text ammoText;

    public CinemachineVirtualCamera virtualCamera;
    public Camera weaponCamera;
    public float zoomInValue = 0.3f, zoomOutValue = 1f;

    Animator animator;
    StarterAssetsInputs inputs;
    FirstPersonController controller;
    Weapon activeWeapon;

    // 2-slot loadout: Slot 1 = Katana (always available), Slot 2 = 1 active firearm
    WeaponSO equippedGunSO;
    int activeSlot = 1;
    int gunCurrentAmmo;
    int reserveMagazines;
    bool isReloading;
    Coroutine reloadCoroutine;
    float dryFireTimer;

    // HUD elements created at runtime alongside existing AmmoIcon
    TMP_Text magText;
    Image magIcon;
    Sprite runtimeMagSprite;
    Image ammoContrastBg;
    bool hudLayoutAdjusted;

    int comboIndex = 0;
    int lastKatanaStateHash = 0;
    bool isSlowMotion;
    float currentTime = 0f;
    const float WeaponCameraDefaultFOV = 40f;
    const float BulletTimeWorldScale = 0.5f;
    const float BulletTimePlayerMultiplier = 1.5f; // 0.5 * 1.5 = 0.75x real-time speed
    float PlayerDeltaTime => Time.deltaTime * (isSlowMotion ? BulletTimePlayerMultiplier : 1f);

    static readonly int IDLE_HASH = Animator.StringToHash("Idle");
    static readonly int PICKUP_HASH = Animator.StringToHash("Pickup");
    static readonly int KATANA_SLASH_HASH = Animator.StringToHash("Katana Slash");
    static readonly int KATANA_LEFT_SLASH_HASH = Animator.StringToHash("Katana Left Slash");

    const string SHOOT_STRING = "Shoot";
    const string PICKUP_STRING = "Pickup";

    void Awake()
    {
        inputs = GetComponentInParent<StarterAssetsInputs>();
        controller = GetComponentInParent<FirstPersonController>();
        ZoomSensitivityMultiplier = 1f;
    }

    void Start()
    {
        if (katanaWeaponSO == null && startingWeaponSO != null && startingWeaponSO.currentState == WeaponSO.PlayerState.Melee)
        {
            katanaWeaponSO = startingWeaponSO;
        }
        else if (startingWeaponSO != null && startingWeaponSO.currentState == WeaponSO.PlayerState.Gun && equippedGunSO == null)
        {
            equippedGunSO = startingWeaponSO;
            gunCurrentAmmo = equippedGunSO.magazineSize;
        }

        // Grab currently active weapon child (ignoring inactive placeholders in Player.prefab)
        activeWeapon = GetComponentInChildren<Weapon>(false);
        if (activeWeapon != null)
        {
            animator = activeWeapon.GetComponentInChildren<Animator>();
        }

        // Clean up any inactive duplicate weapon children under Active Weapon
        foreach (Weapon w in GetComponentsInChildren<Weapon>(true))
        {
            if (w != null && w != activeWeapon)
            {
                Destroy(w.gameObject);
            }
        }

        currentWeaponSO = katanaWeaponSO != null ? katanaWeaponSO : startingWeaponSO;
        activeSlot = (currentWeaponSO != null && currentWeaponSO.currentState == WeaponSO.PlayerState.Gun) ? 2 : 1;
        lastKatanaStateHash = 0;
        currentTime = currentWeaponSO != null ? currentWeaponSO.FireRate : 0f;

        if (activeWeapon != null && currentWeaponSO != null)
        {
            activeWeapon.SetWeaponSO(currentWeaponSO);
        }

        SetupRuntimeHUD();
        UpdateAmmoHUD();
        ApplyBaseFOV();
    }

    void SetupRuntimeHUD()
    {
        if (ammoIcon != null && ammoText != null)
        {
            // Shift AmmoIcon slightly left once so [MagIcon] [MagCount] fits inside the right screen edge.
            RectTransform ammoIconRt = ammoIcon.GetComponent<RectTransform>();
            if (!hudLayoutAdjusted && ammoIconRt != null)
            {
                ammoIconRt.anchoredPosition += new Vector2(-56f, 0f);
                hudLayoutAdjusted = true;
            }

            // Tighten and scale primary ammo count; Y=-10.5 compensates for 321impact SDF upward CapLine bias.
            ammoText.fontSize = 68f;
            ammoText.alignment = TextAlignmentOptions.Right;
            RectTransform ammoTextRt = ammoText.rectTransform;
            if (ammoTextRt != null)
            {
                ammoTextRt.anchorMin = new Vector2(0f, 0.5f);
                ammoTextRt.anchorMax = new Vector2(0f, 0.5f);
                ammoTextRt.pivot = new Vector2(1f, 0.5f);
                ammoTextRt.anchoredPosition = new Vector2(120.5f, -10.5f);
                ammoTextRt.sizeDelta = new Vector2(110f, 90f);
            }

            // High-contrast dark backing framing [AmmoCount] [Bullet] [MagIcon] [MagCount].
            Transform existingBg = ammoIcon.transform.Find("AmmoContrastBG");
            if (existingBg == null)
            {
                GameObject bgGo = new GameObject("AmmoContrastBG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                bgGo.transform.SetParent(ammoIcon.transform, false);
                bgGo.transform.SetAsFirstSibling();

                RectTransform bgRt = bgGo.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = new Vector2(28f, -4f);
                bgRt.offsetMax = new Vector2(44f, 4f);

                ammoContrastBg = bgGo.GetComponent<Image>();
                ammoContrastBg.color = new Color(0f, 0f, 0f, 0.65f);
                ammoContrastBg.raycastTarget = false;
                ammoContrastBg.enabled = GameSettings.HighContrastHUD;
            }
            else
            {
                ammoContrastBg = existingBg.GetComponent<Image>();
            }

            // Reserve magazine silhouette at exact 65% of bullet height (56.5px), bottom-aligned at y = -42.38.
            Transform existingMagIcon = ammoIcon.transform.Find("ReserveMagIcon");
            if (existingMagIcon == null)
            {
                GameObject magIconGo = new GameObject("ReserveMagIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                magIconGo.transform.SetParent(ammoIcon.transform, false);

                RectTransform iconRt = magIconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(1f, 0.5f);
                iconRt.anchorMax = new Vector2(1f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0f);
                iconRt.anchoredPosition = new Vector2(-37.30f, -42.38f);
                iconRt.sizeDelta = new Vector2(20.26f, 56.5f);

                magIcon = magIconGo.GetComponent<Image>();
                magIcon.preserveAspect = false;
                magIcon.color = Color.white;
                magIcon.raycastTarget = false;

                Texture2D magTex = Resources.Load<Texture2D>("HUD_MagazineIcon");
                if (magTex != null)
                {
                    runtimeMagSprite = Sprite.Create(
                        magTex,
                        new Rect(0f, 0f, magTex.width, magTex.height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                    magIcon.sprite = runtimeMagSprite;
                }
            }
            else
            {
                magIcon = existingMagIcon.GetComponent<Image>();
            }

            // Reserve magazine numeric count 10px right of magazine; Y=-20.93 centers visually with 321impact SDF bias.
            Transform existingMag = ammoIcon.transform.Find("ReserveMagText");
            if (existingMag == null)
            {
                GameObject magGo = new GameObject("ReserveMagText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                magGo.transform.SetParent(ammoIcon.transform, false);

                RectTransform magRt = magGo.GetComponent<RectTransform>();
                magRt.anchorMin = new Vector2(1f, 0.5f);
                magRt.anchorMax = new Vector2(1f, 0.5f);
                magRt.pivot = new Vector2(0f, 0.5f);
                magRt.anchoredPosition = new Vector2(-7.05f, -20.93f);
                magRt.sizeDelta = new Vector2(64f, 56.5f);

                TextMeshProUGUI tmp = magGo.GetComponent<TextMeshProUGUI>();
                if (ammoText.font != null)
                {
                    tmp.font = ammoText.font;
                }
                tmp.fontSize = 40f;
                tmp.alignment = TextAlignmentOptions.Left;
                tmp.color = Color.white;
                tmp.outlineWidth = 0.18f;
                tmp.outlineColor = new Color32(0, 0, 0, 220);
                tmp.enableWordWrapping = false;
                tmp.raycastTarget = false;
                magText = tmp;
            }
            else
            {
                magText = existingMag.GetComponent<TMP_Text>();
            }
        }
    }

    void Update()
    {
        if (PlayerHealth.IsPlayerDead || PauseMenuController.IsPaused || LevelManager.IsLevelDone) return;
        if (currentWeaponSO == null) return;

        currentTime += PlayerDeltaTime;
        if (dryFireTimer > 0f) dryFireTimer -= Time.unscaledDeltaTime;

        if (ammoContrastBg != null)
        {
            ammoContrastBg.enabled = GameSettings.HighContrastHUD;
        }

        HandleWeaponSlotKeys();
        HandleReloadKey();
        TimeSlower();
        HandleShoot();
        HandleZoom();
        HandleSlash();
    }

    void HandleWeaponSlotKeys()
    {
        bool press1 = Input.GetKeyDown(KeyCode.Alpha1);
        bool press2 = Input.GetKeyDown(KeyCode.Alpha2);
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) press1 = true;
            if (Keyboard.current.digit2Key.wasPressedThisFrame) press2 = true;
        }
#endif
        if (press1 && activeSlot != 1 && katanaWeaponSO != null)
        {
            EquipSlot(1);
        }
        else if (press2 && activeSlot != 2 && equippedGunSO != null)
        {
            EquipSlot(2);
        }
    }

    void HandleReloadKey()
    {
        bool pressR = Input.GetKeyDown(KeyCode.R);
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            pressR = true;
        }
#endif
        if (pressR && activeSlot == 2 && !isReloading && equippedGunSO != null && equippedGunSO.canReload)
        {
            if (gunCurrentAmmo < equippedGunSO.magazineSize && reserveMagazines > 0)
            {
                StartReload();
            }
        }
    }

    void HandleShoot()
    {
        if (currentWeaponSO.currentState != WeaponSO.PlayerState.Gun) return;
        if (!inputs.shoot) return;

        if (isReloading)
        {
            if (!currentWeaponSO.IsAutomatic) inputs.shoot = false;
            return;
        }

        if (gunCurrentAmmo <= 0)
        {
            if (reserveMagazines > 0 && GameSettings.AutoReload)
            {
                StartReload();
            }
            else if (dryFireTimer <= 0f)
            {
                GameAudio.Play("SFX_Weapon_DryFire", 0.85f, "EMPTY CLIP");
                dryFireTimer = 0.28f;
            }
            if (!currentWeaponSO.IsAutomatic) inputs.shoot = false;
            return;
        }

        if (currentTime >= currentWeaponSO.FireRate)
        {
            currentTime = 0f;
            if (activeWeapon != null)
            {
                activeWeapon.Shoot(currentWeaponSO);
                activeWeapon.PlayWeaponSound(currentWeaponSO.shootClip);
            }
            gunCurrentAmmo = Mathf.Max(0, gunCurrentAmmo - 1);
            UpdateAmmoHUD();
            if (animator != null)
            {
                animator.Play(SHOOT_STRING, 0, 0f);
            }

            if (gunCurrentAmmo == 0 && reserveMagazines > 0 && GameSettings.AutoReload)
            {
                StartReload();
            }
        }

        if (!currentWeaponSO.IsAutomatic)
        {
            inputs.shoot = false;
        }
    }

    void LateUpdate()
    {
        if (PlayerHealth.IsPlayerDead || PauseMenuController.IsPaused || LevelManager.IsLevelDone) return;
        MonitorKatanaSwingAudio();
    }

    void MonitorKatanaSwingAudio()
    {
        if (animator == null || activeWeapon == null || currentWeaponSO == null || currentWeaponSO.currentState != WeaponSO.PlayerState.Melee)
        {
            lastKatanaStateHash = 0;
            return;
        }

        AnimatorStateInfo activeInfo = animator.IsInTransition(0)
            ? animator.GetNextAnimatorStateInfo(0)
            : animator.GetCurrentAnimatorStateInfo(0);
        int stateHash = activeInfo.shortNameHash;

        if (stateHash != lastKatanaStateHash)
        {
            lastKatanaStateHash = stateHash;
            if (stateHash == KATANA_SLASH_HASH || stateHash == KATANA_LEFT_SLASH_HASH)
            {
                activeWeapon.PlayWeaponSound(currentWeaponSO.shootClip);
            }
        }
    }

    [Header("Katana Combo")]
    [SerializeField] float comboResetTime = 0.8f;   // bu kadar vurulmazsa kombo sağ vuruştan başlar
    [SerializeField] float slashBufferTime = 0.2f;  // bekleme süresindeki tık bu kadar süre hatırlanır
    [SerializeField] float slashBlendTime = 0.05f;  // vuruşlar arası geçiş süresi (kısa = anlık tepki)
    float lastSlashTime;
    float slashBufferedAt = -1f;

    public void HandleSlash()
    {
        if (currentWeaponSO == null || currentWeaponSO.currentState != WeaponSO.PlayerState.Melee) return;

        if (animator == null || activeWeapon == null)
        {
            inputs.slash = false;
            return;
        }

        // Katana cekme animasyonu surerken tiklari yok say
        bool drawing = animator.GetCurrentAnimatorStateInfo(0).shortNameHash == PICKUP_HASH
            || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == PICKUP_HASH);
        if (drawing)
        {
            inputs.slash = false;
            slashBufferedAt = -1f;
            return;
        }

        // Tıkı tüket ama hemen unutma: bekleme süresi bitince kısa bir süre içinde çalışsın
        if (inputs.slash)
        {
            inputs.slash = false;
            slashBufferedAt = Time.time;
        }
        if (slashBufferedAt < 0f || Time.time - slashBufferedAt > slashBufferTime) return;
        if (currentTime < currentWeaponSO.FireRate) return;

        slashBufferedAt = -1f;
        currentTime = 0f;

        if (Time.time - lastSlashTime > comboResetTime) comboIndex = 0;
        lastSlashTime = Time.time;

        // Önceki vuruşun hasar collider'ını kapat; yeni vuruşun EnableDamage'i tekrar açınca
        // aynı düşmana ikinci kez OnTriggerEnter düşsün (kombo her vuruşta hasar versin)
        activeWeapon.DisableDamage();

        // Trigger yerine doğrudan geçiş: o an hangi animasyonda olursa olsun anında başlar
        animator.CrossFadeInFixedTime(comboIndex == 0 ? KATANA_SLASH_HASH : KATANA_LEFT_SLASH_HASH, slashBlendTime, 0, 0f);
        lastKatanaStateHash = 0; // sesi LateUpdate'teki MonitorKatanaSwingAudio calar
        comboIndex = 1 - comboIndex;
    }

    void StartReload()
    {
        if (isReloading || activeSlot != 2 || equippedGunSO == null || reserveMagazines <= 0) return;
        reloadCoroutine = StartCoroutine(ReloadRoutine());
    }

    IEnumerator ReloadRoutine()
    {
        isReloading = true;
        ResetZoom();
        WeaponSO gunBeingReloaded = equippedGunSO;

        if (animator != null)
        {
            animator.SetTrigger("Reload");
        }
        if (activeWeapon != null)
        {
            activeWeapon.PlayWeaponSound(gunBeingReloaded.reloadClip);
        }

        float duration = Mathf.Max(0.2f, gunBeingReloaded.reloadDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (activeSlot != 2 || equippedGunSO != gunBeingReloaded || PlayerHealth.IsPlayerDead)
            {
                isReloading = false;
                reloadCoroutine = null;
                yield break;
            }
            elapsed += PlayerDeltaTime;
            yield return null;
        }

        if (activeSlot == 2 && equippedGunSO == gunBeingReloaded && reserveMagazines > 0)
        {
            reserveMagazines--;
            gunCurrentAmmo = gunBeingReloaded.magazineSize;
            UpdateAmmoHUD();
        }

        isReloading = false;
        reloadCoroutine = null;
    }

    void CancelReload()
    {
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }
        isReloading = false;
    }

    public bool CanPickupMagazine()
    {
        return equippedGunSO != null;
    }

    public void AddMagazine(int count = 1)
    {
        if (equippedGunSO == null || count <= 0) return;
        reserveMagazines += count;
        UpdateAmmoHUD();
        if (GameSettings.PickupSFX)
        {
            GameAudio.Play("SFX_Weapon_Equip", 0.75f);
        }
    }

    public void HandleAmmo(int amount)
    {
        if (equippedGunSO == null) return;
        gunCurrentAmmo = Mathf.Clamp(gunCurrentAmmo + amount, 0, equippedGunSO.magazineSize);
        UpdateAmmoHUD();
    }

    void UpdateAmmoHUD()
    {
        bool showGunHUD = currentWeaponSO != null && currentWeaponSO.currentState == WeaponSO.PlayerState.Gun;
        if (ammoIcon != null && ammoIcon.activeSelf != showGunHUD)
        {
            ammoIcon.SetActive(showGunHUD);
        }
        if (ammoText != null)
        {
            ammoText.text = showGunHUD ? gunCurrentAmmo.ToString() : string.Empty;
        }
        if (magText != null)
        {
            magText.text = showGunHUD ? reserveMagazines.ToString() : string.Empty;
        }
        if (magIcon != null)
        {
            magIcon.enabled = showGunHUD && magIcon.sprite != null;
        }
    }

    public void SwitchWeapon(WeaponSO weaponSO)
    {
        if (weaponSO == null) return;

        if (weaponSO.currentState == WeaponSO.PlayerState.Melee)
        {
            katanaWeaponSO = weaponSO;
            EquipSlot(1, true);
            if (GameSettings.PickupSFX)
            {
                GameAudio.Play("SFX_Weapon_Equip", 0.85f);
            }
            return;
        }

        // Firearm pickup: replace Slot 2 and discard reserve magazines when switching to a different gun
        if (equippedGunSO != weaponSO)
        {
            equippedGunSO = weaponSO;
            gunCurrentAmmo = weaponSO.magazineSize;
            reserveMagazines = 0;
        }
        else
        {
            gunCurrentAmmo = weaponSO.magazineSize;
        }

        EquipSlot(2, true);
        if (GameSettings.PickupSFX)
        {
            GameAudio.Play("SFX_Weapon_Equip", 0.85f);
        }
    }

    void EquipSlot(int slot, bool forceReequip = false)
    {
        if (!forceReequip && slot == activeSlot) return;

        WeaponSO targetSO = (slot == 1) ? katanaWeaponSO : equippedGunSO;
        if (targetSO == null || targetSO.weaponPrefab == null) return;

        CancelReload();
        ResetZoom();
        if (inputs != null)
        {
            inputs.shoot = false;
            inputs.slash = false;
            inputs.zoom = false;
        }

        if (activeWeapon != null)
        {
            activeWeapon.gameObject.SetActive(false);
            Destroy(activeWeapon.gameObject);
        }

        GameObject spawned = Instantiate(targetSO.weaponPrefab, transform);
        activeWeapon = spawned.GetComponentInChildren<Weapon>();
        currentWeaponSO = targetSO;
        activeSlot = slot;
        comboIndex = 0;
        lastKatanaStateHash = 0;
        currentTime = targetSO.FireRate;

        if (activeWeapon != null)
        {
            activeWeapon.SetWeaponSO(targetSO);
            animator = activeWeapon.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.speed = isSlowMotion ? BulletTimePlayerMultiplier : 1f;
                animator.Play(PICKUP_STRING);
            }
        }
        else
        {
            animator = null;
        }

        if (!forceReequip)
        {
            if (targetSO.currentState == WeaponSO.PlayerState.Melee)
            {
                GameAudio.PlayClip(targetSO.shootClip, 0.85f);
            }
            else
            {
                GameAudio.Play("SFX_Weapon_Equip", 0.7f);
            }
        }

        UpdateAmmoHUD();
    }

    public void HandleZoom()
    {
        if (!currentWeaponSO.canZoom || isReloading)
        {
            if (crossHair != null && !crossHair.activeSelf) crossHair.SetActive(true);
            if (zoomCroos != null && zoomCroos.activeSelf) zoomCroos.SetActive(false);
            ApplyBaseFOV();
            ZoomSensitivityMultiplier = 1f;
            return;
        }

        if (crossHair != null && crossHair.activeSelf) crossHair.SetActive(false);

        if (inputs.zoom)
        {
            if (virtualCamera != null) virtualCamera.m_Lens.FieldOfView = currentWeaponSO.zoomAmount;
            if (weaponCamera != null) weaponCamera.fieldOfView = currentWeaponSO.zoomAmount;
            if (zoomCroos != null) zoomCroos.SetActive(true);
            ZoomSensitivityMultiplier = zoomInValue;
        }
        else
        {
            ApplyBaseFOV();
            if (zoomCroos != null) zoomCroos.SetActive(false);
            ZoomSensitivityMultiplier = 1f;
        }
    }

    void ApplyBaseFOV()
    {
        if (virtualCamera != null)
        {
            virtualCamera.m_Lens.FieldOfView = GameSettings.GetVerticalFOV(Camera.main);
        }
        if (weaponCamera != null)
        {
            weaponCamera.fieldOfView = WeaponCameraDefaultFOV;
        }
    }

    void ResetZoom()
    {
        ZoomSensitivityMultiplier = 1f;
        if (zoomCroos != null) zoomCroos.SetActive(false);
        if (crossHair != null) crossHair.SetActive(true);
        ApplyBaseFOV();
    }

    void TimeSlower()
    {
        bool pressQ = Input.GetKeyDown(KeyCode.Q);
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            pressQ = true;
        }
#endif
        if (pressQ && !isSlowMotion)
        {
            StartCoroutine(TimeSlowerCoroutine());
        }
    }

    void ApplyPlayerBulletTimeSpeed(bool active)
    {
        float mult = active ? BulletTimePlayerMultiplier : 1f;
        if (controller != null) controller.SetLocalTimeScale(mult);
        if (animator != null) animator.speed = mult;
    }

    IEnumerator TimeSlowerCoroutine()
    {
        isSlowMotion = true;
        GameAudio.Play("SFX_BulletTime_Enter", 0.9f, "BULLET TIME");
        GameAudio.SetBulletTimeAudio(true);
        ApplyPlayerBulletTimeSpeed(true);

        if (!PauseMenuController.IsPaused)
        {
            Time.timeScale = BulletTimeWorldScale;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
        }

        float elapsed = 0f;
        while (elapsed < 1f)
        {
            if (PlayerHealth.IsPlayerDead || LevelManager.IsLevelDone) break;
            if (!PauseMenuController.IsPaused)
            {
                elapsed += Time.unscaledDeltaTime;
            }
            yield return null;
        }

        if (!PauseMenuController.IsPaused)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        ApplyPlayerBulletTimeSpeed(false);
        isSlowMotion = false;
        GameAudio.SetBulletTimeAudio(false);

        if (!PlayerHealth.IsPlayerDead)
        {
            GameAudio.Play("SFX_BulletTime_Exit", 0.9f);
        }
    }

    void OnDestroy()
    {
        if (runtimeMagSprite != null)
        {
            Destroy(runtimeMagSprite);
            runtimeMagSprite = null;
        }
        ZoomSensitivityMultiplier = 1f;
        if (isSlowMotion)
        {
            ApplyPlayerBulletTimeSpeed(false);
            GameAudio.SetBulletTimeAudio(false);
            if (!PauseMenuController.IsPaused)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }
    }
}
