using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    // Sahnedeki canli dusmanlarin listesi (LevelManager ve ZoneDoor kullanir)
    public static readonly List<EnemyHealth> All = new List<EnemyHealth>();
    public static event Action<EnemyHealth> Died;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        All.Clear();
        Died = null;
    }

    public Animator animator;
    public GameObject deathVFX;
    public int health = 100;
    public float deathPositionY = 1f;
    public AudioClip  blowUpClip;
    Skeleton skeleton;
    SkeletonWeapon skeletonWeapon;
    int baseHealth;
    bool healthScaled;
    const string HIT_STRING = "Hit";

    public int BaseHealth => baseHealth > 0 ? baseHealth : health;

    void Awake()
    {
        if (baseHealth <= 0) baseHealth = health;
    }

    public void SetBaseHealth(int hp)
    {
        baseHealth = Mathf.Max(1, hp);
        health = baseHealth;
        healthScaled = false;
    }

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Start()
    {
        skeleton = GetComponent<Skeleton>();
        skeletonWeapon = GetComponent<SkeletonWeapon>();
        if (!healthScaled)
        {
            if (baseHealth <= 0) baseHealth = health;
            health = Mathf.Max(1, Mathf.RoundToInt(baseHealth * GameSettings.EnemyHealthMultiplier));
            healthScaled = true;
        }
    }

    public void TakeDamage(int damageTaken)
    {
        if (skeletonWeapon != null)
        {
            skeletonWeapon.DisableCollider();
        }
        if(animator)
            animator.Play(HIT_STRING, 0, 0f);
        health -= damageTaken;
        if (health > 0) GameAudio.PlayRandomDelayed("SFX_Enemy_Hit_", 3, 0.045f, 1.15f);
        if (skeleton)
        {
            skeleton.isAggro = true;
            StartCoroutine(StunCoroutine());
        }
        if(health <= 0)       
        {
            SelfDestruct();
        }      
    }

    public void SelfDestruct()
    {
        Vector3 damagePosition = transform.position;
        damagePosition.y = transform.position.y + deathPositionY;
        if (deathVFX) Instantiate(deathVFX, damagePosition, Quaternion.identity);
        DeathScene.Spawn(gameObject, deathVFX);
        if (blowUpClip != null)
        {
            GameAudio.PlayClip(blowUpClip, 1f, "EXPLOSION");
        }
        else
        {
            GameAudio.PlayDelayed("SFX_Enemy_Death", 0.05f, 1.15f);
        }
        All.Remove(this);
        if (Died != null) Died(this);
        Destroy(this.gameObject);
    }

    IEnumerator StunCoroutine()
    {
        skeleton.isStunned = true;
        yield return new WaitForSeconds(.75f);
        skeleton.isStunned = false;
    }
}
