using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Pickup : MonoBehaviour
{
    const string PLAYER_STRING = "Player";
    public float rotationSpeed = 100f;
    protected Weapon weapon;

    void Update()
    {
        transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(PLAYER_STRING)) return;

        weapon = other.GetComponentInChildren<Weapon>();
        ActiveWeapon activeWeapon = other.GetComponentInChildren<ActiveWeapon>();
        if (activeWeapon == null) return;

        if (OnPickup(activeWeapon))
        {
            OnConsumed();
        }
    }

    protected abstract bool OnPickup(ActiveWeapon activeWeapon);

    protected virtual void OnConsumed()
    {
        Destroy(this.gameObject);
    }
}
