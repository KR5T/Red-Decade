using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float bulletSpeed = 6f;
    public GameObject hitParticleEffect, bloodEffect;
    AudioSource audi;
    Rigidbody rigby;
    int damage;
    Vector3 originPosition;
    Transform shooterRoot;

    void Awake()
    {
        rigby = GetComponent<Rigidbody>();
        audi = GetComponent<AudioSource>();
    }

    void Start()
    {
        originPosition = transform.position;
        rigby.velocity = transform.forward * bulletSpeed;
        if (audi != null)
        {
            audi.pitch = GameAudio.CurrentSfxPitch;
            audi.volume = GameSettings.SFXVolume * 0.8f;
            audi.Play();
        }
        GameAudio.NotifyVisualCue("GUNSHOT");
    }

    public void Init(int damage, Transform shooterRoot = null)
    {
        this.damage = damage;
        this.shooterRoot = shooterRoot;
    }

    void OnTriggerEnter(Collider other)
    {
        if (shooterRoot != null && other.transform.root == shooterRoot) return;

        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (other.isTrigger && playerHealth == null) return;

        if (hitParticleEffect != null && (!GameSettings.ReducedEffects || playerHealth != null))
        {
            Instantiate(hitParticleEffect, transform.position, Quaternion.identity);
        }

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage, originPosition);
            if (bloodEffect != null && !GameSettings.ReducedEffects)
            {
                Instantiate(bloodEffect, transform.position, Quaternion.identity);
            }
        }

        Destroy(this.gameObject);
    }
}
