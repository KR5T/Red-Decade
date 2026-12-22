using System.Collections;
using UnityEngine;

// Olen dusmanin o anki pozunun kopyasini yere devirir, altinda kan golu buyutur, sonra yok eder.
// Kopyada collider ve script yoktur; dusman sayaci ve kapilar etkilenmez.
public class DeathScene : MonoBehaviour
{
    const float FallTime = 0.55f;
    const float LieTime = 5f;
    const float SinkTime = 1.5f;
    const float PoolSize = 1.6f;

    static Material poolMaterial;

    Transform body;
    Transform pool;
    Vector3 fallAxis;
    GameObject blood;

    public static void Spawn(GameObject enemy, GameObject bloodPrefab)
    {
        // tabut gibi iskeletsiz nesnelerde ceset olusturma
        if (enemy.GetComponentInChildren<SkinnedMeshRenderer>() == null) return;

        Vector3 feet = enemy.transform.position;
        RaycastHit hit;
        foreach (var c in enemy.GetComponentsInChildren<Collider>()) c.enabled = false;
        if (Physics.Raycast(feet + Vector3.up, Vector3.down, out hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            feet = hit.point;

        var root = new GameObject("DeathScene").AddComponent<DeathScene>();
        root.transform.position = feet;
        root.blood = bloodPrefab;

        root.body = new GameObject("Body").transform;
        root.body.SetParent(root.transform, false);

        foreach (var smr in enemy.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.enabled || smr.sharedMesh == null) continue;
            var mesh = new Mesh();
            // useScale=false: olcek mesh'e dahil gelir, parcaya ayrica olcek verilmez
            smr.BakeMesh(mesh, false);
            root.AddPart(mesh, smr.transform, Vector3.one, smr.sharedMaterials);
        }
        foreach (var mr in enemy.GetComponentsInChildren<MeshRenderer>())
        {
            var filter = mr.GetComponent<MeshFilter>();
            if (!mr.enabled || filter == null || filter.sharedMesh == null) continue;
            root.AddPart(filter.sharedMesh, mr.transform, mr.transform.lossyScale, mr.sharedMaterials);
        }

        // oyuncunun tersine dogru devril
        Vector3 away = -enemy.transform.forward;
        if (Camera.main != null) away = feet - Camera.main.transform.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
        root.fallAxis = Vector3.Cross(Vector3.up, away.normalized);

        root.StartCoroutine(root.Run(away.normalized));
    }

    void AddPart(Mesh mesh, Transform source, Vector3 scale, Material[] materials)
    {
        var part = new GameObject(source.name);
        part.transform.SetPositionAndRotation(source.position, source.rotation);
        part.transform.localScale = scale;
        part.transform.SetParent(body, true);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterials = materials;
    }

    IEnumerator Run(Vector3 away)
    {
        bool showBlood = !GameSettings.ReducedEffects;
        if (showBlood)
        {
            SpawnBlood(1.3f);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            pool = disc.transform;
            pool.SetParent(transform, false);
            pool.localPosition = away * 0.8f + Vector3.up * 0.015f;
            pool.localScale = new Vector3(0.1f, 0.005f, 0.1f);
            if (poolMaterial == null)
            {
                poolMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                poolMaterial.color = new Color(0.22f, 0.005f, 0.005f);
                poolMaterial.SetFloat("_Smoothness", 0.75f);
            }
            disc.GetComponent<MeshRenderer>().sharedMaterial = poolMaterial;
        }

        for (float t = 0f; t < FallTime; t += Time.deltaTime)
        {
            float k = t / FallTime;
            Fall(k * k);
            yield return null;
        }
        Fall(1f);
        if (showBlood) SpawnBlood(0.2f);

        for (float t = 0f; t < LieTime; t += Time.deltaTime)
        {
            if (pool != null)
            {
                float d = Mathf.Lerp(0.1f, PoolSize, Mathf.Clamp01(t / 2.5f));
                pool.localScale = new Vector3(d, 0.005f, d * 0.8f);
            }
            yield return null;
        }

        for (float t = 0f; t < SinkTime; t += Time.deltaTime)
        {
            transform.position += Vector3.down * (0.5f * Time.deltaTime / SinkTime);
            yield return null;
        }
        Destroy(gameObject);
    }

    void Fall(float k)
    {
        body.localRotation = Quaternion.AngleAxis(88f * k, fallAxis);
        body.localPosition = Vector3.up * (0.18f * k);
    }

    void SpawnBlood(float height)
    {
        if (blood != null) Instantiate(blood, body.position + body.up * height, Quaternion.identity);
    }

    void OnDestroy()
    {
        // BakeMesh ile uretilen mesh'leri birak
        foreach (var filter in GetComponentsInChildren<MeshFilter>())
            if (filter.sharedMesh != null && string.IsNullOrEmpty(filter.sharedMesh.name)) Destroy(filter.sharedMesh);
    }
}
