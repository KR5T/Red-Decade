using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PrefabSpawner : MonoBehaviour
{
    // Dusman spawn eden spawner'larin kalan toplam spawn sayisi (LevelManager icin)
    public static int PendingFiniteSpawns;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { PendingFiniteSpawns = 0; }

    public GameObject spawnPrefab;
    public int spawnCount = 3;
    public float spawnTime = 3f;
    [Tooltip("0 = sinirsiz (pickup'lar icin). 0'dan buyukse bu spawner toplam bu kadar obje uretir ve durur.")]
    public int totalSpawnLimit = 0;

    int totalSpawned = 0;
    PlayerHealth player;

    List<GameObject> spawnedObjects = new List<GameObject>();

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        if (totalSpawnLimit > 0) PendingFiniteSpawns += totalSpawnLimit;
        StartCoroutine(SpawnPrefabRoutine());
    }

    void OnDestroy()
    {
        if (totalSpawnLimit > 0) PendingFiniteSpawns -= Mathf.Max(0, totalSpawnLimit - totalSpawned);
    }

    IEnumerator SpawnPrefabRoutine()
    {
        while (player)
        {
            yield return new WaitForSeconds(spawnTime);

            //obj => obj == null -->take obj and if it's null then return true
            spawnedObjects.RemoveAll(obj => obj == null); 

            if (totalSpawnLimit > 0 && totalSpawned >= totalSpawnLimit) yield break;
            
            if (spawnPrefab && spawnedObjects.Count < spawnCount)
            {
                GameObject obj = Instantiate(spawnPrefab, transform.position, Quaternion.identity);
                spawnedObjects.Add(obj);
                if (totalSpawnLimit > 0)
                {
                    totalSpawned++;
                    PendingFiniteSpawns--;
                }
            }
        }
    }
}
