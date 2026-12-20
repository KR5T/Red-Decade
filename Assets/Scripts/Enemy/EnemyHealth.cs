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
    const string HIT_STRING = "Hit";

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
    }

    public void TakeDamage(int damageTaken)
    {
        if(animator)
            animator.Play(HIT_STRING, 0, 0f);
        health -= damageTaken;
        if (health > 0) GameAudio.PlayRandom("SFX_Enemy_Hit_", 3, 0.8f);
        if(skeleton)
            StartCoroutine(StunCoroutine());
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
        if (blowUpClip && Camera.main) AudioSource.PlayClipAtPoint(blowUpClip, Camera.main.transform.position);
        GameAudio.Play("SFX_Enemy_Death");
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
