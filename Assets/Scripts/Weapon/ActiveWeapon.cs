using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using StarterAssets;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class ActiveWeapon : MonoBehaviour
{
    public WeaponSO startingWeaponSO;
    public WeaponSO currentWeaponSO;
    Animator animator;
    StarterAssetsInputs inputs;
    FirstPersonController controller;
    Weapon activeWeapon;
    public GameObject zoomCroos, crossHair, ammoIcon; 
    public TMP_Text ammoText;
    private int comboIndex = 0;
    private bool isSlowMotion;
    
    const string SHOOT_STRING = "Shoot";
    const string PICKUP_STRING = "Pickup";
    float currentTime = 0f;
    float trueFOV = 40f;
    int currentAmmo;

    void Awake()
    {
        inputs = GetComponentInParent<StarterAssetsInputs>();
        controller = GetComponentInParent<FirstPersonController>();
        animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        currentWeaponSO = startingWeaponSO;
        activeWeapon = GetComponentInChildren<Weapon>();
        activeWeapon.SetWeaponSO(currentWeaponSO);
        HandleAmmo(currentWeaponSO.magazineSize);
    }

    void Update()
    {
        currentTime += Time.deltaTime;
        TimeSlower();
        HandleShoot();
        HandleZoom();
        HandleSlash();
    }

    void HandleShoot()
    {
        if(currentWeaponSO.currentState == WeaponSO.PlayerState.Gun && !ammoIcon.activeSelf){ammoIcon.SetActive(true);} 
        if (!inputs.shoot || currentWeaponSO.currentState != WeaponSO.PlayerState.Gun) return; 
        
        if(currentTime>=currentWeaponSO.FireRate && currentAmmo > 0){
            currentTime = 0f;
            activeWeapon.Shoot(currentWeaponSO);
            HandleAmmo(-1);
            // if(animator == null)
            //     Awake();
            animator.Play(SHOOT_STRING, 0, 0f);
            activeWeapon.PlayWeaponSound(currentWeaponSO.shootClip);
        }
        if(!currentWeaponSO.IsAutomatic)
            inputs.shoot = false;
    }

    [Header("Katana Combo")]
    [SerializeField] float comboResetTime = 0.8f;   // bu kadar vurulmazsa kombo sağ vuruştan başlar
    [SerializeField] float slashBufferTime = 0.2f;  // bekleme süresindeki tık bu kadar süre hatırlanır
    [SerializeField] float slashBlendTime = 0.05f;  // vuruşlar arası geçiş süresi (kısa = anlık tepki)
    static readonly int RIGHT_SLASH_STATE = Animator.StringToHash("Katana Slash");
    static readonly int LEFT_SLASH_STATE = Animator.StringToHash("Katana Left Slash");
    float lastSlashTime;
    float slashBufferedAt = -1f;

    public void HandleSlash()
    {
        if (currentWeaponSO.currentState != WeaponSO.PlayerState.Melee) return;
        if (ammoIcon.activeSelf) ammoIcon.SetActive(false);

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
        animator.CrossFadeInFixedTime(comboIndex == 0 ? RIGHT_SLASH_STATE : LEFT_SLASH_STATE, slashBlendTime, 0, 0f);
        activeWeapon.PlayWeaponSound(currentWeaponSO.shootClip);
        comboIndex = 1 - comboIndex;
    }

    public void HandleAmmo(int amount)
    {
        currentAmmo += amount;

        if(currentAmmo > currentWeaponSO.magazineSize)
        {
            currentAmmo = currentWeaponSO.magazineSize;
        }
        
        ammoText.text = currentAmmo.ToString();
    }

    public void SwitchWeapon(WeaponSO weaponSO)
    {
        if (activeWeapon)
        {
            Destroy(activeWeapon.gameObject);
        }
        Weapon newWeapon = Instantiate(weaponSO.weaponPrefab, transform).GetComponentInChildren<Weapon>();
        activeWeapon = newWeapon;
        this.currentWeaponSO = weaponSO;
        HandleAmmo(currentWeaponSO.magazineSize);

        activeWeapon.SetWeaponSO(weaponSO);

        animator = activeWeapon.GetComponentInChildren<Animator>();
        animator.Play(PICKUP_STRING);
    }

    public CinemachineVirtualCamera virtualCamera;
    public Camera weaponCamera;
    public float zoomInValue = .3f, zoomOutValue = 1f;

    public void HandleZoom()
    {
        if (!currentWeaponSO.canZoom)
        {
            crossHair.SetActive(true);
            return;
        }
        else 
            crossHair.SetActive(false);
            
        if (inputs.zoom)
        {
            virtualCamera.m_Lens.FieldOfView = currentWeaponSO.zoomAmount;
            weaponCamera.fieldOfView = currentWeaponSO.zoomAmount;
            zoomCroos.SetActive(true);
            controller.RotationChange(zoomInValue);
        }
        else
        {
            virtualCamera.m_Lens.FieldOfView = trueFOV;
            weaponCamera.fieldOfView = trueFOV;
            zoomCroos.SetActive(false);
            controller.RotationChange(zoomOutValue);
        }
    }  

    void TimeSlower()
    {
        if (Input.GetKeyDown(KeyCode.Q) && !isSlowMotion)
        {
            StartCoroutine(TimeSlowerCoroutine());
        }
    }

    IEnumerator TimeSlowerCoroutine()
    {
        isSlowMotion = true;

        Time.timeScale = 0.5f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        yield return new WaitForSecondsRealtime(1f);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        isSlowMotion = false;
    }
}
