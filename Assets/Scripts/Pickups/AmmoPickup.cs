using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AmmoPickup : Pickup
{
    public int ammoAmount = 100;
    public int magazineCount = 1;
    public float respawnTime = 25f;

    bool isAvailable = true;
    Collider[] cachedColliders;
    Renderer[] cachedRenderers;

    void Awake()
    {
        cachedColliders = GetComponentsInChildren<Collider>(true);
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
    }

    protected override bool OnPickup(ActiveWeapon activeWeapon)
    {
        if (!isAvailable || !activeWeapon.CanPickupMagazine()) return false;
        activeWeapon.AddMagazine(Mathf.Max(1, magazineCount));
        return true;
    }

    protected override void OnConsumed()
    {
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        isAvailable = false;
        SetPickupVisible(false);

        yield return new WaitForSeconds(Mathf.Max(1f, respawnTime));

        SetPickupVisible(true);
        isAvailable = true;
    }

    void SetPickupVisible(bool visible)
    {
        if (cachedColliders != null)
        {
            for (int i = 0; i < cachedColliders.Length; i++)
            {
                if (cachedColliders[i] != null) cachedColliders[i].enabled = visible;
            }
        }
        if (cachedRenderers != null)
        {
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                if (cachedRenderers[i] != null) cachedRenderers[i].enabled = visible;
            }
        }
    }
}
