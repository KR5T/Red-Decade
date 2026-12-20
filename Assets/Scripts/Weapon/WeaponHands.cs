using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Silahlarin yaninda oyuncunun ellerini gosterir (Deagle, Uzi, AWP, Katana).
/// Sahneye/prefab'a eklemek gerekmez: oyun basladiginda kendini otomatik kurar.
/// Eller, silahin mesh'ine child olarak baglanir; boylece silah animasyonlariyla (ates, reload, kesme) birlikte hareket eder.
/// NOT: Eller Blender'da sifirdan modellendi (Tools/make_hands.py -> Assets/Resources/WeaponHands/*.fbx).
/// Boyut ve konum, silahin mesh sinirlarindan otomatik hesaplanir.
/// </summary>
public class WeaponHands : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // Ilk sahne MainMenu olabilir; her sahne yuklenisinde (Level1, Level2) tekrar kur.
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        Create();
    }

    static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Create();
    }

    static void Create()
    {
        if (FindFirstObjectByType<WeaponHands>() != null) return;
        new GameObject("Weapon Hands (auto)").AddComponent<WeaponHands>();
    }

    static readonly Color SkinColor = new Color(0.72f, 0.58f, 0.52f, 1f);
    static readonly Color SleeveColor = new Color(0.10f, 0.11f, 0.13f, 1f);

    // ince ayar (kamera uzayi, metre)
    public float handScale = 1f;
    public float gripX, gripY, gripZ, foreX, foreY, foreZ;
    public float katanaGripX, katanaGripZ, katanaRightY = 0.20f, katanaLeftY = 0.36f;

    ActiveWeapon activeWeapon;
    Weapon lastWeapon;
    Coroutine building;
    Transform handsRoot;

    void Update()
    {
        if (activeWeapon == null)
        {
            activeWeapon = FindFirstObjectByType<ActiveWeapon>();
            if (activeWeapon == null) return;
        }

        Weapon w = activeWeapon.GetComponentInChildren<Weapon>();
        if (w == lastWeapon) return;
        lastWeapon = w;
        if (building != null) StopCoroutine(building);
        if (handsRoot != null) Destroy(handsRoot.gameObject);
        handsRoot = null;
        if (w != null) building = StartCoroutine(BuildWhenSettled(w));
    }

    IEnumerator BuildWhenSettled(Weapon w)
    {
        // silah "alma" animasyonu bitsin diye bekle (pozisyon sabitlenene kadar, en fazla 2 sn)
        Vector3 last = w.transform.position;
        Quaternion lastRot = w.transform.rotation;
        int stable = 0;
        float t = 0f;
        // en az 1.2 sn ve 15 ardisik sabit kare (konum VE donus); en fazla 4 sn
        while (t < 4f && (t < 1.2f || stable < 15))
        {
            yield return null;
            if (w == null) yield break;
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Vector3 p = w.transform.position;
            Quaternion q = w.transform.rotation;
            bool still = (p - last).sqrMagnitude < 1e-7f && Quaternion.Angle(q, lastRot) < 0.05f;
            stable = still ? stable + 1 : 0;
            last = p; lastRot = q;
        }
        if (w == null) yield break;
        Build(w);
    }

    // ---------------------------------------------------------------- kurulum
    void Build(Weapon w)
    {
        Renderer gun = null;
        float best = 0f;
        foreach (var r in w.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponentInParent<WeaponHandsMarker>() != null) continue;
            float rs = r.bounds.size.sqrMagnitude;
            if (rs > best) { best = rs; gun = r; }
        }
        if (gun == null) return;

        Camera cam = activeWeapon.weaponCamera != null ? activeWeapon.weaponCamera : Camera.main;
        if (cam == null) return;
        Transform cT = cam.transform;

        // silahin kamera uzayindaki kutusu
        Vector3 c, e;
        bool local = true;
        var skr = gun as SkinnedMeshRenderer;
        var mfl = gun.GetComponent<MeshFilter>();
        if (skr != null) { c = skr.localBounds.center; e = skr.localBounds.extents; }
        else if (mfl != null && mfl.sharedMesh != null) { c = mfl.sharedMesh.bounds.center; e = mfl.sharedMesh.bounds.extents; }
        else { c = gun.bounds.center; e = gun.bounds.extents; local = false; }
        Vector3 cMin = Vector3.one * float.MaxValue, cMax = Vector3.one * float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 world = local ? gun.transform.TransformPoint(corner) : corner;
            Vector3 cs = cT.InverseTransformPoint(world);
            cMin = Vector3.Min(cMin, cs); cMax = Vector3.Max(cMax, cs);
        }
        Vector3 size = cMax - cMin;
        Vector3 center = (cMin + cMax) * 0.5f;

        string n = (w.name + " " + w.transform.root.name + " " + (activeWeapon.currentWeaponSO != null ? activeWeapon.currentWeaponSO.name : "")).ToLowerInvariant();
        bool katana = n.Contains("katana") || n.Contains("sword") || n.Contains("blade");
        bool awp = n.Contains("awp") || n.Contains("sniper");
        bool uzi = n.Contains("uzi");

        // eller gercek boyutta (metre) modellendi; silahlar da yaklasik gercek olcekte oldugu icin 1 kullanilir
        float s = handScale;

        var root = new GameObject("Hands").transform;
        root.gameObject.AddComponent<WeaponHandsMarker>();
        handsRoot = root;
        root.SetParent(cT, false);
        root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity; root.localScale = Vector3.one;

        Material skin = MakeMaterial(gun, SkinColor);
        Material sleeve = MakeMaterial(gun, SleeveColor);

        // Konumlar, silahlarin bosta (idle) durusunda olculen kamera-uzayi sinirlarinin oranlari olarak verilir.
        if (katana)
        {
            // sap (tsuka) bicagin altinda: sag el ustte, sol el altta (iki elle tutus)
            // Sap, bicaktan ayri bir mesh ("katana"; bicak "katana blade"). Eller dogrudan sap mesh'ine gore konur.
            Renderer handle = null; float hBest = 0f;
            foreach (var r in w.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.GetComponentInParent<WeaponHandsMarker>() != null) continue;
                if (r.name.ToLowerInvariant().Contains("blade")) continue;
                float rs = r.bounds.size.sqrMagnitude;
                if (rs > hBest) { hBest = rs; handle = r; }
            }
            if (handle != null)
            {
                Vector3 hMin, hMax;
                CameraBounds(handle, cT, out hMin, out hMax);
                Vector3 hc = (hMin + hMax) * 0.5f; Vector3 hs = hMax - hMin;
                float hx = hc.x + katanaGripX, hz = hc.z + katanaGripZ;
                PlaceHand(root, "Hand_R_Grip", "RightHand", new Vector3(hx, hMin.y + 0.70f * hs.y, hz), s, skin, sleeve);
                PlaceHand(root, "Hand_L_Grip", "LeftHand", new Vector3(hx, hMin.y + 0.22f * hs.y, hz), s, skin, sleeve);
            }
            else
            {
                float hx = center.x + katanaGripX, hz = center.z + katanaGripZ;
                PlaceHand(root, "Hand_R_Grip", "RightHand", new Vector3(hx, cMin.y - katanaRightY * size.y, hz), s, skin, sleeve);
                PlaceHand(root, "Hand_L_Grip", "LeftHand", new Vector3(hx, cMin.y - katanaLeftY * size.y, hz), s, skin, sleeve);
            }
        }
        else
        {
            float gx = center.x, gy, gz, fy, fz;
            if (uzi) { gy = cMin.y + 0.29f * size.y; gz = cMin.z + 0.375f * size.z; fy = cMin.y + 0.72f * size.y; fz = cMin.z + 0.75f * size.z; }
            else if (awp) { gy = cMin.y + 0.36f * size.y; gz = cMin.z + 0.22f * size.z; fy = cMin.y + 0.45f * size.y; fz = cMin.z + 0.65f * size.z; }
            else { gy = cMin.y + 0.58f * size.y; gz = cMin.z + 0.27f * size.z; fy = 0f; fz = 0f; }
            PlaceHand(root, "Hand_R_Trigger", "RightHand", new Vector3(gx + gripX, gy + gripY, gz + gripZ), s, skin, sleeve);
            if (uzi || awp)
                PlaceHand(root, "Hand_L_Support", "LeftHand", new Vector3(gx + foreX, fy + foreY, fz + foreZ), s, skin, sleeve);
        }

        // eller silahin mesh'ine baglanir -> silah animasyonunu takip eder; katman silahla ayni (weapon camera)
        root.SetParent(gun.transform, true);
        SetLayerRecursive(root.gameObject, gun.gameObject.layer);
    }

    // Renderer'in kamera uzayindaki sinir kutusu (8 koseden)
    static void CameraBounds(Renderer r, Transform cT, out Vector3 bMin, out Vector3 bMax)
    {
        Vector3 c, e; bool local = true;
        var sk = r as SkinnedMeshRenderer;
        var mf = r.GetComponent<MeshFilter>();
        if (sk != null) { c = sk.localBounds.center; e = sk.localBounds.extents; }
        else if (mf != null && mf.sharedMesh != null) { c = mf.sharedMesh.bounds.center; e = mf.sharedMesh.bounds.extents; }
        else { c = r.bounds.center; e = r.bounds.extents; local = false; }
        bMin = Vector3.one * float.MaxValue; bMax = Vector3.one * float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 world = local ? r.transform.TransformPoint(corner) : corner;
            Vector3 cs = cT.InverseTransformPoint(world);
            bMin = Vector3.Min(bMin, cs); bMax = Vector3.Max(bMax, cs);
        }
    }

    Material MakeMaterial(Renderer from, Color col)
    {
        Material m = new Material(from.sharedMaterial.shader);
        m.DisableKeyword("_EMISSION");
        m.DisableKeyword("_NORMALMAP");
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
        return m;
    }

    // ---------------------------------------------------------------- el
    // Blender'da uretilen el modelleri (Assets/Resources/WeaponHands/*.fbx), gercek boyutta (metre).
    // pos: kamera uzayinda sap/kavrama ekseni konumu, s: gercek boyuta oran.
    void PlaceHand(Transform parent, string resName, string objName, Vector3 pos, float s, Material skin, Material sleeve)
    {
        var prefab = Resources.Load<GameObject>("WeaponHands/" + resName);
        if (prefab == null) { Debug.LogWarning("WeaponHands: model bulunamadi: " + resName); return; }

        GameObject g = Instantiate(prefab, parent, false);
        g.name = objName;
        g.transform.localPosition = pos;
        // Blender->Unity FBX aktariminda model 180 derece Y donuk gelir (parmaklar ileri bakmali)
        g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        g.transform.localScale = Vector3.one * s;

        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = (mats[i] != null && mats[i].name.ToLowerInvariant().Contains("sleeve")) ? sleeve : skin;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    static void SetLayerRecursive(GameObject g, int layer)
    {
        g.layer = layer;
        foreach (Transform t in g.transform) SetLayerRecursive(t.gameObject, layer);
    }
}

/// <summary>Elleri silah renderer taramasindan ayirt etmek icin isaret.</summary>
public class WeaponHandsMarker : MonoBehaviour { }
