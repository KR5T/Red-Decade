using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkeletonWeapon : MonoBehaviour
{
    public Transform transformObj;
    public GameObject bulletPrefab;
    public Collider weaponCollider;
    public ParticleSystem muzzleFlash;
    public int damage = 30;
    public float meleeHitCooldown = 0.45f;
    float lastMeleeHitTime = -10f;
    PlayerHealth player;
    Skeleton ownerSkeleton;

    void Start()
    {
        player = FindFirstObjectByType<PlayerHealth>();
        ownerSkeleton = GetComponentInParent<Skeleton>();
    }

    public void SkeletonShoot()
    {
        if (!player || !bulletPrefab || !transformObj) return;

        // Re-verify line of sight right at fire frame so enemies never shoot through walls or across floors.
        if (ownerSkeleton != null && (!ownerSkeleton.HasLineOfSight() || !ownerSkeleton.HasLineOfSight(transformObj.position)))
        {
            return;
        }

        if (muzzleFlash != null && GameSettings.MuzzleFlash)
        {
            muzzleFlash.Play();
        }

        Vector3 bulletPosition = transformObj.position;
        Vector3 targetPos = ownerSkeleton != null
            ? ownerSkeleton.GetPlayerAimPoint()
            : (player.transform.position + Vector3.up * 1.1f);

        Bullet newBullet = Instantiate(bulletPrefab, bulletPosition, transformObj.rotation).GetComponent<Bullet>();
        newBullet.transform.LookAt(targetPos);
        newBullet.Init(damage, transform.root);
    }

    public void EnableCollider()
    {
        if (weaponCollider == null) return;
        weaponCollider.enabled = true;
    }

    public void DisableCollider()
    {
        if (weaponCollider == null) return;
        weaponCollider.enabled = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (weaponCollider == null || !weaponCollider.enabled) return;
        if (other.isTrigger) return;
        if (Time.time - lastMeleeHitTime < meleeHitCooldown) return;

        PlayerHealth hitPlayer = other.GetComponent<PlayerHealth>();
        if (hitPlayer != null)
        {
            lastMeleeHitTime = Time.time;
            GameAudio.PlayRandom("SFX_Enemy_Melee_", 3, 0.8f, "MELEE HIT");
            hitPlayer.TakeDamage(damage, transform.root.position);
        }
    }
}
