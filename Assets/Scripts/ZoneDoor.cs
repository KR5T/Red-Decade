using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bolgedeki (zoneMin-zoneMax kutusu, dunya koordinati) tum dusmanlar olunce kapi acilir.
/// Kapi openOffset kadar kayarak acilir.
/// </summary>
public class ZoneDoor : MonoBehaviour
{
    public Vector3 zoneMin;
    public Vector3 zoneMax;
    public Vector3 openOffset = new Vector3(0f, 4f, 0f);
    public float openSpeed = 2.5f;
    public AudioClip openSound;
    public bool deactivateWhenOpen = true;

    readonly List<EnemyHealth> zoneEnemies = new List<EnemyHealth>();
    bool captured, opened;
    Vector3 closedPos, openPos;

    IEnumerator Start()
    {
        closedPos = transform.position;
        openPos = closedPos + openOffset;
        yield return null;
        yield return new WaitForSeconds(0.3f);
        Bounds b = new Bounds();
        b.SetMinMax(zoneMin, zoneMax);
        foreach (var e in EnemyHealth.All)
            if (e != null && b.Contains(e.transform.position)) zoneEnemies.Add(e);
        captured = true;
    }

    void Update()
    {
        if (!captured || opened) return;
        zoneEnemies.RemoveAll(e => e == null);
        if (zoneEnemies.Count == 0)
        {
            opened = true;
            StartCoroutine(Open());
        }
    }

    IEnumerator Open()
    {
        if (openSound) AudioSource.PlayClipAtPoint(openSound, transform.position);
        while ((transform.position - openPos).sqrMagnitude > 0.0004f)
        {
            transform.position = Vector3.MoveTowards(transform.position, openPos, openSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = openPos;
        RuntimeNavMesh nav = RuntimeNavMesh.Instance;
        if (deactivateWhenOpen) gameObject.SetActive(false);
        if (nav != null) nav.Rebake();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube((zoneMin + zoneMax) * 0.5f, zoneMax - zoneMin);
    }
}
