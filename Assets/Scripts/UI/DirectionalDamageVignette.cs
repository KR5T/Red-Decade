using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Subtle directional red edge/corner damage vignette driven by world-space hit direction.
/// Auto-creates a non-blocking overlay Canvas with 8 procedural sector textures
/// (4 cardinal edges + 4 diagonal corners) so diagonal hits smoothly light both adjoining edges.
/// </summary>
public class DirectionalDamageVignette : MonoBehaviour
{
    const int TextureSize = 128;
    const float FadeInSpeed = 18f;
    const float DecaySpeed = 2.1f;

    static readonly Color VignetteColor = new Color(0.80f, 0.04f, 0.04f, 1f);

    static readonly Vector2[] SectorDirs =
    {
        new Vector2(0f, 1f),                 // Top (front)
        new Vector2(1f, 1f).normalized,      // Top-Right
        new Vector2(1f, 0f),                 // Right
        new Vector2(1f, -1f).normalized,     // Bottom-Right
        new Vector2(0f, -1f),                // Bottom (back)
        new Vector2(-1f, -1f).normalized,    // Bottom-Left
        new Vector2(-1f, 0f),                // Left
        new Vector2(-1f, 1f).normalized      // Top-Left
    };

    static DirectionalDamageVignette instance;

    readonly RawImage[] sectorImages = new RawImage[8];
    readonly Texture2D[] sectorTextures = new Texture2D[8];
    readonly float[] currentIntensity = new float[8];
    readonly float[] peakIntensity = new float[8];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    public static DirectionalDamageVignette GetOrCreate()
    {
        if (instance != null) return instance;
        GameObject go = new GameObject("DirectionalDamageVignette");
        instance = go.AddComponent<DirectionalDamageVignette>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        for (int i = 0; i < SectorDirs.Length; i++)
        {
            Texture2D tex = BuildSectorTexture(SectorDirs[i]);
            sectorTextures[i] = tex;

            GameObject child = new GameObject("VignetteSector_" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            child.transform.SetParent(transform, false);

            RectTransform rt = child.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            RawImage img = child.GetComponent<RawImage>();
            img.texture = tex;
            img.color = new Color(VignetteColor.r, VignetteColor.g, VignetteColor.b, 0f);
            img.raycastTarget = false;
            sectorImages[i] = img;
        }
    }

    static Texture2D BuildSectorTexture(Vector2 sectorDir)
    {
        Texture2D tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            float v = (y / (float)(TextureSize - 1)) * 2f - 1f;
            for (int x = 0; x < TextureSize; x++)
            {
                float u = (x / (float)(TextureSize - 1)) * 2f - 1f;

                float edgeDist = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                float edgeMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.70f, 1.0f, edgeDist));

                Vector2 p = new Vector2(u, v);
                float len = p.magnitude;
                float align = 0f;
                if (len > 0.001f)
                {
                    float dot = Mathf.Max(0f, Vector2.Dot(p / len, sectorDir));
                    align = Mathf.Pow(dot, 3.0f);
                }

                float alpha = edgeMask * align;
                byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, aByte);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    public void ShowDamage(Vector3? sourceWorldPos, Transform playerTransform, Transform cameraTransform)
    {
        if (!GameSettings.DamageVignette) return;

        if (!sourceWorldPos.HasValue || playerTransform == null || cameraTransform == null)
        {
            for (int i = 0; i < SectorDirs.Length; i++)
            {
                peakIntensity[i] = Mathf.Max(peakIntensity[i], 0.45f);
            }
            return;
        }

        Vector3 toSource = sourceWorldPos.Value - playerTransform.position;
        toSource.y = 0f;
        if (toSource.sqrMagnitude < 0.0001f)
        {
            for (int i = 0; i < SectorDirs.Length; i++)
            {
                peakIntensity[i] = Mathf.Max(peakIntensity[i], 0.45f);
            }
            return;
        }
        toSource.Normalize();

        Vector3 camForward = cameraTransform.forward;
        camForward.y = 0f;
        if (camForward.sqrMagnitude < 0.0001f) camForward = playerTransform.forward;
        camForward.y = 0f;
        camForward.Normalize();

        Vector3 camRight = Vector3.Cross(Vector3.up, camForward).normalized;

        Vector2 hitDir = new Vector2(Vector3.Dot(toSource, camRight), Vector3.Dot(toSource, camForward));
        if (hitDir.sqrMagnitude < 0.0001f) return;
        hitDir.Normalize();

        for (int i = 0; i < SectorDirs.Length; i++)
        {
            float w = Mathf.Pow(Mathf.Max(0f, Vector2.Dot(hitDir, SectorDirs[i])), 2.4f);
            if (w > 0.01f)
            {
                peakIntensity[i] = Mathf.Max(peakIntensity[i], w);
            }
        }
    }

    public void ClearImmediate()
    {
        for (int i = 0; i < SectorDirs.Length; i++)
        {
            currentIntensity[i] = 0f;
            peakIntensity[i] = 0f;
            if (sectorImages[i] != null)
            {
                Color c = sectorImages[i].color;
                c.a = 0f;
                sectorImages[i].color = c;
            }
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float maxAlpha = GameSettings.ReducedEffects ? 0.16f : 0.30f;

        if (!GameSettings.DamageVignette)
        {
            ClearImmediate();
            return;
        }

        for (int i = 0; i < SectorDirs.Length; i++)
        {
            if (peakIntensity[i] > currentIntensity[i])
            {
                currentIntensity[i] = Mathf.MoveTowards(currentIntensity[i], peakIntensity[i], FadeInSpeed * dt);
                if (Mathf.Approximately(currentIntensity[i], peakIntensity[i]))
                {
                    peakIntensity[i] = 0f;
                }
            }
            else if (currentIntensity[i] > 0f)
            {
                currentIntensity[i] = Mathf.MoveTowards(currentIntensity[i], 0f, DecaySpeed * dt);
            }

            if (sectorImages[i] != null)
            {
                Color c = sectorImages[i].color;
                c.a = currentIntensity[i] * maxAlpha;
                sectorImages[i].color = c;
            }
        }
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        for (int i = 0; i < sectorTextures.Length; i++)
        {
            if (sectorTextures[i] != null) Destroy(sectorTextures[i]);
        }
    }
}
