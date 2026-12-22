using UnityEngine;
using UnityEngine.Rendering;

// Skybox rengini bir gradyan boyunca yavaşça döndürür (kızıl → mor → pembe → lacivert → kızıl).
// Ortam ışığını da aynı renge ayarlar, böylece sahne gökyüzüyle birlikte renk değiştirir.
public class SkyColorCycler : MonoBehaviour
{
    [Tooltip("Gökyüzünün sırayla geçeceği renkler. İlk ve son renk aynı olmalı ki döngü kesintisiz olsun.")]
    [SerializeField] Gradient skyGradient = DefaultGradient();

    [Tooltip("Tüm renklerden geçip başa dönme süresi (saniye).")]
    [SerializeField, Min(1f)] float cycleDuration = 20f;

    [Tooltip("Açıksa zaman yavaşlatma (Q) gökyüzünü etkilemez.")]
    [SerializeField] bool useUnscaledTime = false;

    [Tooltip("Ortam ışığının gökyüzü rengine göre parlaklığı. 1 = önceki skybox aydınlatmasıyla aynı.")]
    [SerializeField, Range(0f, 3f)] float ambientMultiplier = 1f;

    static readonly int TintId = Shader.PropertyToID("_Tint");

    Material originalSky;
    Material runtimeSky;
    AmbientMode originalAmbientMode;
    Color originalAmbientLight;

    void Awake()
    {
        originalSky = RenderSettings.skybox;
        if (originalSky == null || !originalSky.HasProperty(TintId))
        {
            Debug.LogWarning("SkyColorCycler: Skybox materyali yok ya da _Tint özelliği yok, devre dışı.", this);
            enabled = false;
            return;
        }

        // Asıl materyal dosyası değişmesin diye kopyası boyanır
        runtimeSky = new Material(originalSky);
        RenderSettings.skybox = runtimeSky;

        // Skybox'tan gelen ortam ışığı çalışırken kendiliğinden güncellenmez, bu yüzden düz renge geçilir
        originalAmbientMode = RenderSettings.ambientMode;
        originalAmbientLight = RenderSettings.ambientLight;
        RenderSettings.ambientMode = AmbientMode.Flat;
    }

    void Update()
    {
        float time = useUnscaledTime ? Time.unscaledTime : Time.time;
        float t = Mathf.Repeat(time / cycleDuration, 1f);
        Color skyColor = skyGradient.Evaluate(t);

        runtimeSky.SetColor(TintId, skyColor);
        RenderSettings.ambientLight = skyColor * ambientMultiplier;
    }

    void OnDestroy()
    {
        if (runtimeSky == null) return;
        RenderSettings.skybox = originalSky;
        RenderSettings.ambientMode = originalAmbientMode;
        RenderSettings.ambientLight = originalAmbientLight;
        Destroy(runtimeSky);
    }

    static Gradient DefaultGradient()
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.226f, 0.022f, 0.022f), 0f),    // kızıl (mevcut Crimson Sky)
                new GradientColorKey(new Color(0.150f, 0.020f, 0.280f), 0.25f), // mor
                new GradientColorKey(new Color(0.340f, 0.040f, 0.240f), 0.5f),  // pembe
                new GradientColorKey(new Color(0.020f, 0.030f, 0.180f), 0.75f), // lacivert
                new GradientColorKey(new Color(0.226f, 0.022f, 0.022f), 1f),    // tekrar kızıl
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return gradient;
    }
}
