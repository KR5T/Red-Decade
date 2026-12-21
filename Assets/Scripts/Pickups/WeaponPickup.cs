using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponPickup : Pickup
{
    public WeaponSO weaponSO;

    protected override bool OnPickup(ActiveWeapon activeWeapon)
    {
        if (weaponSO == null) return false;
        activeWeapon.SwitchWeapon(weaponSO);
        return true;
    }
}
