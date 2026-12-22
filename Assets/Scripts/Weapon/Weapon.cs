using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;

public class Weapon : MonoBehaviour
{
    public ParticleSystem particle; 
    public Collider damageCollider;
    CinemachineImpulseSource impulseSource;
    AudioSource audi;
    private HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>(); //--> for prevent the spam damage

    void Awake()
    {
        impulseSource = GetComponent<CinemachineImpulseSource>();
        audi = GetComponent<AudioSource>();
    }

    void Start()
    {
        if(damageCollider != null)
            damageCollider.enabled = false;
    }

    public void Shoot(WeaponSO weaponSO)
    {
        float shake = GameSettings.ScreenShakeMultiplier;
        if (impulseSource != null && shake > 0f)
        {
            impulseSource.GenerateImpulse(shake);
        }
        if (particle != null && GameSettings.MuzzleFlash)
        {
            particle.Play();
        }

        int mask = ~((1 << 2) | (1 << 3) | (1 << 7));
        RaycastHit[] hits = Physics.RaycastAll(Camera.main.transform.position, Camera.main.transform.forward, 500f, mask, QueryTriggerInteraction.Collide);
        if (hits.Length > 0)
        {
            float closestDist = float.MaxValue;
            int closestIndex = -1;
            EnemyHealth closestEnemy = null;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;

                EnemyHealth candidateEnemy = col.GetComponentInParent<EnemyHealth>();
                if (col.isTrigger && candidateEnemy == null) continue;

                if (hits[i].distance < closestDist)
                {
                    closestDist = hits[i].distance;
                    closestIndex = i;
                    closestEnemy = candidateEnemy;
                }
            }

            if (closestIndex >= 0)
            {
                if (weaponSO.hitParticle != null && (!GameSettings.ReducedEffects || closestEnemy != null))
                {
                    Instantiate(weaponSO.hitParticle, hits[closestIndex].point, Quaternion.identity);
                }

                if (closestEnemy != null)
                {
                    closestEnemy.TakeDamage(weaponSO.Damage);
                }
            }
        }
    }

    public void EnableDamage()
    {
        if(damageCollider == null) return;
        hitEnemies.Clear(); // --> now you can hit this enemy again
        damageCollider.enabled = true;
    }

    public void DisableDamage()
    {
        if(damageCollider == null) return;
        damageCollider.enabled = false;
    }

    private WeaponSO currentWeaponSO;

    public void SetWeaponSO(WeaponSO weaponSO) //--> Set Method
    {
        currentWeaponSO = weaponSO;
    }

    public void PlayWeaponSound(AudioClip audioClip)
    {
        if (audioClip == null || audi == null) return;
        audi.pitch = GameAudio.CurrentSfxPitch;
        audi.PlayOneShot(audioClip, GameSettings.SFXVolume);
    }

    void OnTriggerEnter(Collider other)
    {
        if (currentWeaponSO == null) return;
        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        
        if (enemy != null && !hitEnemies.Contains(enemy)) //--> has this enemy hit before?
        {
            hitEnemies.Add(enemy);
            enemy.TakeDamage(currentWeaponSO.Damage);
        }
    }
}
