using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// New Game'e basilinca hikayeyi gunluk sayfalari olarak gosterir, bitince oyunu baslatir.
// Ileri: buton, Space ya da Enter. Atla: buton ya da Esc.
public class DiaryIntro : MonoBehaviour
{
    static readonly string[] Titles =
    {
        "RED DECADE — PROLOGUE",
        "CHAPTER I — KEÇİÖREN",
        "CHAPTER II — SİNCAN AMATEM"
    };

    static readonly string[] Pages =
    {
        "Bir zamanlar Ankara'nın Keçiören sokaklarında görev yapan bir dedektiftim. Bu şehrin adalete ihtiyacı olduğuna inanırdım.\n\n" +
        "Ama yanılmışım.\n\n" +
        "Joker adında bir mafya lideri ve adamları, bölgeyi kendi suç imparatorluklarına dönüştürmüştü. Polisler, yöneticiler ve güvendiğim insanlar bile bu düzenin bir parçasıydı.\n\n" +
        "Gerçeği ortaya çıkarmaya çok yaklaşmıştım. Fakat en güvendiğim insanlar bana ihanet etti. Beni ölüme terk ettiler.\n\n" +
        "Hayatta kaldım.\n\n" +
        "Artık bir dedektif değilim. Rozetimi, geçmişimi ve adalete olan inancımı kaybettim. Geçmişimden geriye yalnızca katanam ve cevaplanmamış sorular kaldı.",

        "Keçiören'in sokaklarına geri döndüğümde hiçbir şeyin değişmediğini gördüm. Joker'in adamları hâlâ sokakları kontrol ediyordu.\n\n" +
        "Geçmişimin izlerini takip ederken örgütün Sincan'daki AMATEM binasıyla bağlantılı olduğunu öğrendim.\n\n" +
        "Bütün cevaplar orada saklıydı.",

        "Hastane artık eski işlevini yitirmişti. Joker ve arkasındaki gizli örgüt, burayı kendi merkezlerine dönüştürmüştü.\n\n" +
        "Sessiz koridorlar, karanlık odalar ve yıllardır saklanan sırlar...\n\n" +
        "Buraya geçmişimde yaşananların gerçeğini öğrenmek için geldim. Ancak öğrendiğim her şey, beni eskiden olduğum insandan biraz daha uzaklaştırdı.\n\n" +
        "Bu şehir benim adımı unuttu.\n\n" +
        "Ben ise geçmişimi unutmadım."
    };

    static readonly Color Ink = new Color(0.16f, 0.09f, 0.06f, 1f);
    static readonly Color RedInk = new Color(0.5f, 0.03f, 0.03f, 1f);

    static DiaryIntro open;

    Action finished;
    int page;
    Text title, body, number, nextLabel;
    Font font;
    Texture2D paper;

    public static void Show(Action onFinished)
    {
        if (open != null) return;
        open = new GameObject("DiaryIntro").AddComponent<DiaryIntro>();
        open.finished = onFinished;
        open.Build();
    }

    void Build()
    {
        // el yazisi gorunumlu Windows fontu; yoksa Arial
        font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe Print", "Ink Free", "Segoe Script", "Arial" }, 32);

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        gameObject.AddComponent<GraphicRaycaster>();

        var dim = Box("Dim", transform, new Color(0f, 0f, 0f, 0.92f));
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.sizeDelta = Vector2.zero;

        var cover = Box("Cover", transform, new Color(0.22f, 0.03f, 0.03f, 1f));
        cover.rectTransform.sizeDelta = new Vector2(960, 1040);

        var sheet = new GameObject("Paper", typeof(RectTransform)).AddComponent<RawImage>();
        sheet.transform.SetParent(transform, false);
        paper = MakePaper(512, 560);
        sheet.texture = paper;
        sheet.rectTransform.sizeDelta = new Vector2(900, 990);

        title = Label("Title", sheet.transform, 40, RedInk, TextAnchor.MiddleCenter, new Vector2(0, 420), new Vector2(800, 80));
        body = Label("Body", sheet.transform, 30, Ink, TextAnchor.UpperLeft, new Vector2(30, -5), new Vector2(720, 730));
        body.resizeTextForBestFit = true;
        body.resizeTextMinSize = 18;
        body.resizeTextMaxSize = 30;
        number = Label("Number", sheet.transform, 22, Ink, TextAnchor.MiddleCenter, new Vector2(0, -430), new Vector2(200, 50));

        nextLabel = MakeButton(sheet.transform, new Vector2(300, -430), "Devam", Next);
        MakeButton(sheet.transform, new Vector2(-300, -430), "Atla", Finish);

        ShowPage();
    }

    void ShowPage()
    {
        title.text = Titles[page];
        body.text = Pages[page];
        number.text = (page + 1) + " / " + Pages.Length;
        nextLabel.text = page == Pages.Length - 1 ? "Başla" : "Devam";
    }

    void Next()
    {
        if (page >= Pages.Length - 1) { Finish(); return; }
        page++;
        ShowPage();
    }

    void Finish()
    {
        var done = finished;
        finished = null;
        open = null;
        Destroy(gameObject);
        if (done != null) done();
    }

    void Update()
    {
        bool next = false, skip = false;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            next = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            skip = k.escapeKey.wasPressedThisFrame;
        }
#else
        next = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        skip = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (skip) Finish();
        else if (next) Next();
    }

    void OnDestroy()
    {
        if (paper != null) Destroy(paper);
        if (open == this) open = null;
    }

    static Image Box(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    Text Label(string name, Transform parent, int size, Color color, TextAnchor anchor, Vector2 position, Vector2 area)
    {
        var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = anchor;
        text.raycastTarget = false;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = area;
        return text;
    }

    Text MakeButton(Transform parent, Vector2 position, string caption, UnityEngine.Events.UnityAction action)
    {
        var image = Box(caption, parent, new Color(0.35f, 0.04f, 0.04f, 1f));
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = new Vector2(180, 62);
        var button = image.gameObject.AddComponent<Button>();
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None; // Enter iki kez tetiklemesin
        button.navigation = navigation;
        button.onClick.AddListener(action);
        var label = Label("Text", image.transform, 28, new Color(0.96f, 0.9f, 0.8f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(180, 62));
        label.text = caption;
        return label;
    }

    // eskimis defter kagidi: leke, kenar kararmasi ve satir cizgileri
    static Texture2D MakePaper(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[w * h];
        var baseColor = new Color(0.87f, 0.80f, 0.65f);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float stain = Mathf.PerlinNoise(x * 0.012f, y * 0.012f);
                float grain = Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
                float edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                float shade = 0.9f + stain * 0.16f + (grain - 0.5f) * 0.07f - Mathf.Clamp01(1f - edge / 45f) * 0.28f;
                Color c = baseColor * shade;
                if (y % 24 == 0 && y > 60 && y < h - 70) c = Color.Lerp(c, new Color(0.35f, 0.3f, 0.45f), 0.14f);
                if (x == 40) c = Color.Lerp(c, new Color(0.6f, 0.15f, 0.12f), 0.35f);
                pixels[y * w + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
