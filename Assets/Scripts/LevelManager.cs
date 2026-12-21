using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Completes the level once all enemies are eliminated and renders English TMP HUD elements
/// using the game's UI font (321impact SDF):
/// - Top-center "ENEMIES LEFT: X" counter
/// - 10-second fading "KILL ALL ENEMIES" objective directly beneath the counter
/// - Optional Visual Audio Cues toast (accessibility setting)
/// - Styled Level Completed / Red Asylum Cleared end screens
/// </summary>
public class LevelManager : MonoBehaviour
{
    public static bool IsLevelDone { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsLevelDone = false;
    }

    public string nextSceneName = "";
    public bool isFinalLevel = false;
    public float delayBeforeNext = 2.5f;
    public bool showEnemyCounter = true;
    public TMP_FontAsset uiFont;

    [Header("Objective Banner Timing")]
    public float objectiveFadeIn = 1.2f;
    public float objectiveHold = 7.6f;
    public float objectiveFadeOut = 1.2f;

    bool levelDone;
    bool started;
    int totalAtStart;

    Canvas hudCanvas;
    GraphicRaycaster hudRaycaster;
    TMP_FontAsset resolvedFont;

    GameObject counterRoot;
    Image counterContrastBg;
    TextMeshProUGUI counterText;

    GameObject objectiveRoot;
    CanvasGroup objectiveCanvasGroup;
    TextMeshProUGUI objectiveText;
    Coroutine objectiveCoroutine;

    GameObject cueRoot;
    CanvasGroup cueCanvasGroup;
    TextMeshProUGUI cueText;
    Coroutine cueCoroutine;

    GameObject endScreenRoot;
    readonly List<Material> runtimeMaterials = new List<Material>();

    static readonly Color MenuRed = new Color(0.95f, 0.15f, 0.15f, 1f);
    static readonly Color MenuDark = new Color(0.14f, 0.14f, 0.14f, 0.95f);

    int Remaining => EnemyHealth.All.Count + Mathf.Max(0, PrefabSpawner.PendingFiniteSpawns);

    void Awake()
    {
        IsLevelDone = false;
    }

    void OnEnable()
    {
        GameAudio.SoundCueTriggered += OnVisualSoundCue;
    }

    void OnDisable()
    {
        GameAudio.SoundCueTriggered -= OnVisualSoundCue;
    }

    IEnumerator Start()
    {
        FixWorldTextOcclusion();
        ApplyDifficultyPopulation();
        yield return null;
        resolvedFont = ResolveUIFont();
        BuildHUD();

        // Wait briefly so all scene enemies and finite spawners register themselves
        yield return new WaitForSeconds(0.5f);
        totalAtStart = EnemyHealth.All.Count + PrefabSpawner.PendingFiniteSpawns;
        started = true;

        if (showEnemyCounter && totalAtStart > 0 && counterRoot != null)
        {
            counterRoot.SetActive(true);
            counterText.text = "ENEMIES LEFT: " + Remaining;
        }

        if (totalAtStart > 0 && !PlayerHealth.IsPlayerDead && objectiveRoot != null)
        {
            objectiveCoroutine = StartCoroutine(ObjectiveFadeRoutine());
        }
    }

    struct SpawnSlot
    {
        public Vector3 position;
        public bool isRanged;

        public SpawnSlot(Vector3 position, bool isRanged)
        {
            this.position = position;
            this.isRanged = isRanged;
        }
    }

    void ApplyDifficultyPopulation()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        int diff = GameSettings.Difficulty; // 0: Easy, 1: Normal, 2: Hard

        int targetCount;
        SpawnSlot[] extraSlots;

        if (sceneName == "Level1")
        {
            targetCount = diff == 0 ? 8 : (diff == 2 ? 25 : 16);
            extraSlots = new[]
            {
                new SpawnSlot(new Vector3(-25.6f, 0f,  25.8f), true),
                new SpawnSlot(new Vector3( 22.3f, 0f,   1.9f), true),
                new SpawnSlot(new Vector3(-25.6f, 0f, -22.0f), false),
                new SpawnSlot(new Vector3(-13.6f, 0f,  25.8f), true),
                new SpawnSlot(new Vector3( 10.3f, 0f,  25.8f), false),
                new SpawnSlot(new Vector3(-25.6f, 0f,  13.9f), true),
                new SpawnSlot(new Vector3( 22.3f, 0f,  13.9f), true),
                new SpawnSlot(new Vector3(-25.6f, 0f, -10.0f), false),
                new SpawnSlot(new Vector3( 22.3f, 0f, -10.0f), true),
                new SpawnSlot(new Vector3(-13.6f, 0f, -22.0f), true),
                new SpawnSlot(new Vector3( 10.3f, 0f, -22.0f), false),
                new SpawnSlot(new Vector3( -1.7f, 0f,  19.8f), true),
                new SpawnSlot(new Vector3( -1.7f, 0f, -15.5f), false),
                new SpawnSlot(new Vector3(-15.5f, 0f,   1.9f), true),
                new SpawnSlot(new Vector3( 14.5f, 0f,   1.9f), false),
                new SpawnSlot(new Vector3(-25.6f, 0f,  19.8f), false),
                new SpawnSlot(new Vector3( 22.3f, 0f,  19.8f), true),
                new SpawnSlot(new Vector3(-25.6f, 0f, -16.0f), true),
                new SpawnSlot(new Vector3( 16.3f, 0f, -22.0f), true),
                new SpawnSlot(new Vector3(  6.8f, 8.2f, 16.5f), false),
            };
        }
        else if (sceneName == "Level2")
        {
            targetCount = diff == 0 ? 15 : (diff == 2 ? 38 : 23);
            extraSlots = new[]
            {
                // Normal (+6 -> 23)
                new SpawnSlot(new Vector3(-12f,  0.0f,  -2.0f), true),  // Courtyard
                new SpawnSlot(new Vector3( -9f,  0.0f,  13.5f), false), // F0 Room W2
                new SpawnSlot(new Vector3( -9f,  4.5f,  13.5f), true),  // F1 Room W2
                new SpawnSlot(new Vector3( 12f,  4.5f,  21.0f), false), // F1 Corridor E
                new SpawnSlot(new Vector3(  9f,  9.0f,  13.5f), false), // F2 Room E2
                new SpawnSlot(new Vector3(  6f, 13.5f,  24.0f), true),  // Roof NE
                // Hard (+15 more -> 38)
                new SpawnSlot(new Vector3( 12f,  0.0f,  -2.0f), true),  // Courtyard
                new SpawnSlot(new Vector3(-16f,  0.0f,  -5.0f), false), // Courtyard
                new SpawnSlot(new Vector3( 16f,  0.0f,  -5.0f), false), // Courtyard
                new SpawnSlot(new Vector3(  9f,  0.0f,  13.5f), true),  // F0 Room E2
                new SpawnSlot(new Vector3(  0f,  0.0f,  14.0f), true),  // F0 Center Lobby
                new SpawnSlot(new Vector3( 10f,  0.0f,  21.0f), false), // F0 Corridor E
                new SpawnSlot(new Vector3(-15f,  4.5f,  13.5f), false), // F1 Room W1
                new SpawnSlot(new Vector3(  3f,  4.5f,  12.0f), true),  // F1 Room C-E
                new SpawnSlot(new Vector3(-11f,  4.5f,  21.0f), true),  // F1 Corridor W
                new SpawnSlot(new Vector3( -9f,  9.0f,  13.5f), false), // F2 Room W2
                new SpawnSlot(new Vector3(  3f,  9.0f,  13.5f), true),  // F2 Room C-E
                new SpawnSlot(new Vector3(-14f,  9.0f,  21.0f), false), // F2 Corridor W
                new SpawnSlot(new Vector3(-15f, 13.5f,  21.5f), true),  // Roof W
                new SpawnSlot(new Vector3( 15f, 13.5f,  21.5f), false), // Roof E
                new SpawnSlot(new Vector3(  0f, 13.5f,  12.5f), false), // Roof S
            };
        }
        else
        {
            return;
        }

        List<EnemyHealth> existing = new List<EnemyHealth>(EnemyHealth.All);
        existing.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy);
        if (existing.Count == 0) return;

        // If scene has more enemies than target (e.g., Level 2 Easy: 17 -> 15), trim excess from 4-enemy floors.
        if (existing.Count > targetCount)
        {
            int toRemove = existing.Count - targetCount;
            if (sceneName == "Level2")
            {
                RemoveOneFromPredicate(existing, ref toRemove, e => Mathf.Abs(e.transform.position.y - 9.0f) < 1.5f);
                RemoveOneFromPredicate(existing, ref toRemove, e => e.transform.position.y > 12.0f);
            }
            for (int i = existing.Count - 1; i >= 0 && toRemove > 0; i--)
            {
                EnemyHealth victim = existing[i];
                existing.RemoveAt(i);
                toRemove--;
                if (victim != null)
                {
                    victim.gameObject.SetActive(false);
                    Destroy(victim.gameObject);
                }
            }
            return;
        }

        int needed = targetCount - existing.Count;
        if (needed <= 0) return;

        EnemyHealth rangedTemplate = null;
        EnemyHealth meleeTemplate = null;
        for (int i = 0; i < existing.Count; i++)
        {
            EnemyHealth eh = existing[i];
            SkeletonWeapon sw = eh.GetComponentInChildren<SkeletonWeapon>(true);
            bool isRanged = sw != null && sw.bulletPrefab != null;
            if (isRanged && rangedTemplate == null) rangedTemplate = eh;
            if (!isRanged && meleeTemplate == null) meleeTemplate = eh;
        }
        if (rangedTemplate == null) rangedTemplate = existing[0];
        if (meleeTemplate == null) meleeTemplate = existing[0];

        Transform parent = existing[0].transform.parent;
        List<Vector3> occupied = new List<Vector3>(targetCount);
        for (int i = 0; i < existing.Count; i++)
        {
            occupied.Add(existing[i].transform.position);
        }

        for (int i = 0; i < needed && i < extraSlots.Length; i++)
        {
            SpawnSlot slot = extraSlots[i];
            EnemyHealth template = slot.isRanged ? rangedTemplate : meleeTemplate;
            Vector3 spawnPos;
            if (!TryFindValidSpawnPosition(slot.position, occupied, out spawnPos))
            {
                spawnPos = slot.position;
            }
            SpawnEnemyFromTemplate(template, spawnPos, parent);
            occupied.Add(spawnPos);
        }
    }

    static void RemoveOneFromPredicate(List<EnemyHealth> list, ref int toRemove, System.Predicate<EnemyHealth> match)
    {
        if (toRemove <= 0) return;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] != null && match(list[i]))
            {
                EnemyHealth victim = list[i];
                list.RemoveAt(i);
                toRemove--;
                victim.gameObject.SetActive(false);
                Destroy(victim.gameObject);
                return;
            }
        }
    }

    static bool TryFindValidSpawnPosition(Vector3 desired, List<Vector3> occupied, out Vector3 validPos)
    {
        List<Vector3> candidates = new List<Vector3>(17) { desired };
        float[] radii = { 2.0f, 3.5f };
        for (int r = 0; r < radii.Length; r++)
        {
            float rad = radii[r];
            for (int a = 0; a < 8; a++)
            {
                float angle = a * (Mathf.PI * 0.25f);
                candidates.Add(desired + new Vector3(Mathf.Cos(angle) * rad, 0f, Mathf.Sin(angle) * rad));
            }
        }

        bool hasFallback = false;
        Vector3 bestFallback = desired;
        float bestFallbackMinDist = -1f;

        for (int i = 0; i < candidates.Count; i++)
        {
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(candidates[i], out hit, 3.5f, NavMesh.AllAreas)) continue;
            if (Mathf.Abs(hit.position.y - desired.y) > 1.5f) continue;

            float minSameFloorDist = float.MaxValue;
            int nearbyClusterCount = 0;
            for (int j = 0; j < occupied.Count; j++)
            {
                if (Mathf.Abs(occupied[j].y - hit.position.y) >= 2.0f) continue;
                float dist = Vector3.Distance(occupied[j], hit.position);
                if (dist < minSameFloorDist) minSameFloorDist = dist;
                if (dist <= 6.5f) nearbyClusterCount++;
            }

            if (minSameFloorDist >= 2.6f && nearbyClusterCount < 3)
            {
                validPos = hit.position;
                return true;
            }

            if (minSameFloorDist > bestFallbackMinDist)
            {
                bestFallbackMinDist = minSameFloorDist;
                bestFallback = hit.position;
                hasFallback = true;
            }
        }

        validPos = hasFallback ? bestFallback : desired;
        return hasFallback;
    }

    static void SpawnEnemyFromTemplate(EnemyHealth template, Vector3 pos, Transform parent)
    {
        if (template == null) return;
        GameObject go = Instantiate(template.gameObject, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
        EnemyHealth eh = go.GetComponent<EnemyHealth>();
        if (eh != null)
        {
            eh.SetBaseHealth(template.BaseHealth);
        }
        Skeleton sk = go.GetComponent<Skeleton>();
        if (sk != null)
        {
            sk.isAggro = false;
            sk.isStunned = false;
        }
        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = false;
            go.transform.position = pos;
            agent.enabled = true;
            agent.Warp(pos);
        }
    }

    void FixWorldTextOcclusion()
    {
        Shader occludedShader = Resources.Load<Shader>("WorldTextOccluded");
        if (occludedShader == null)
        {
            occludedShader = Shader.Find("Custom/WorldTextOccluded");
        }
        if (occludedShader == null) return;

        foreach (TextMesh tm in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
        {
            if (tm == null) continue;
            MeshRenderer mr = tm.GetComponent<MeshRenderer>();
            if (mr == null) continue;

            Texture fontTex = (tm.font != null && tm.font.material != null)
                ? tm.font.material.mainTexture
                : (mr.sharedMaterial != null ? mr.sharedMaterial.mainTexture : null);

            if (fontTex == null) continue;

            Material mat = new Material(occludedShader);
            mat.mainTexture = fontTex;
            mat.color = Color.white;
            mr.sharedMaterial = mat;
            runtimeMaterials.Add(mat);
        }
    }

    TMP_FontAsset ResolveUIFont()
    {
        if (uiFont != null) return uiFont;

        ActiveWeapon activeWeapon = FindFirstObjectByType<ActiveWeapon>();
        if (activeWeapon != null && activeWeapon.ammoText != null && activeWeapon.ammoText.font != null)
        {
            return activeWeapon.ammoText.font;
        }

        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (t != null && t.font != null && t.font.name.Contains("321impact"))
            {
                return t.font;
            }
        }

        return TMP_Settings.defaultFontAsset;
    }

    void BuildHUD()
    {
        GameObject canvasGo = new GameObject("LevelHUDCanvas");
        canvasGo.transform.SetParent(transform, false);

        hudCanvas = canvasGo.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 40;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        hudRaycaster = canvasGo.AddComponent<GraphicRaycaster>();
        hudRaycaster.enabled = false;

        // 1) Top-center enemy counter
        counterRoot = new GameObject("EnemyCounter", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        counterRoot.transform.SetParent(canvasGo.transform, false);
        RectTransform counterRt = counterRoot.GetComponent<RectTransform>();
        counterRt.anchorMin = new Vector2(0.5f, 1f);
        counterRt.anchorMax = new Vector2(0.5f, 1f);
        counterRt.pivot = new Vector2(0.5f, 1f);
        counterRt.anchoredPosition = new Vector2(0f, -18f);
        counterRt.sizeDelta = new Vector2(360f, 40f);

        counterContrastBg = counterRoot.GetComponent<Image>();
        counterContrastBg.color = new Color(0f, 0f, 0f, 0.65f);
        counterContrastBg.raycastTarget = false;
        counterContrastBg.enabled = GameSettings.HighContrastHUD;

        counterText = CreateTMP(counterRoot.transform, "CounterText", "", 28f, Color.white, TextAlignmentOptions.Center);
        counterText.outlineWidth = 0.18f;
        counterText.outlineColor = new Color32(0, 0, 0, 220);
        StretchFull(counterText.rectTransform);
        counterRoot.SetActive(false);

        // 2) Objective banner positioned 28px below the enemy counter (66pt, fade in/hold/fade out = 10s)
        objectiveRoot = new GameObject("ObjectiveBanner", typeof(RectTransform), typeof(CanvasGroup));
        objectiveRoot.transform.SetParent(canvasGo.transform, false);
        RectTransform objRt = objectiveRoot.GetComponent<RectTransform>();
        objRt.anchorMin = new Vector2(0.5f, 1f);
        objRt.anchorMax = new Vector2(0.5f, 1f);
        objRt.pivot = new Vector2(0.5f, 1f);
        objRt.anchoredPosition = new Vector2(0f, -86f);
        objRt.sizeDelta = new Vector2(1200f, 96f);

        objectiveCanvasGroup = objectiveRoot.GetComponent<CanvasGroup>();
        objectiveCanvasGroup.alpha = 0f;
        objectiveCanvasGroup.blocksRaycasts = false;
        objectiveCanvasGroup.interactable = false;

        objectiveText = CreateTMP(objectiveRoot.transform, "ObjectiveText", "KILL ALL ENEMIES", 66f, MenuRed, TextAlignmentOptions.Center);
        objectiveText.outlineWidth = 0.20f;
        objectiveText.outlineColor = new Color32(0, 0, 0, 230);
        StretchFull(objectiveText.rectTransform);
        objectiveRoot.SetActive(false);

        // 3) Optional visual audio cue indicator (bottom-center, driven by Accessibility setting)
        cueRoot = new GameObject("VisualAudioCue", typeof(RectTransform), typeof(CanvasGroup), typeof(CanvasRenderer), typeof(Image));
        cueRoot.transform.SetParent(canvasGo.transform, false);
        RectTransform cueRt = cueRoot.GetComponent<RectTransform>();
        cueRt.anchorMin = new Vector2(0.5f, 0f);
        cueRt.anchorMax = new Vector2(0.5f, 0f);
        cueRt.pivot = new Vector2(0.5f, 0f);
        cueRt.anchoredPosition = new Vector2(0f, 90f);
        cueRt.sizeDelta = new Vector2(280f, 36f);

        Image cueBg = cueRoot.GetComponent<Image>();
        cueBg.color = new Color(0f, 0f, 0f, 0.55f);
        cueBg.raycastTarget = false;

        cueCanvasGroup = cueRoot.GetComponent<CanvasGroup>();
        cueCanvasGroup.alpha = 0f;
        cueCanvasGroup.blocksRaycasts = false;
        cueCanvasGroup.interactable = false;

        cueText = CreateTMP(cueRoot.transform, "CueText", "", 20f, Color.white, TextAlignmentOptions.Center);
        cueText.outlineWidth = 0.16f;
        cueText.outlineColor = new Color32(0, 0, 0, 220);
        StretchFull(cueText.rectTransform);
        cueRoot.SetActive(false);
    }

    TextMeshProUGUI CreateTMP(Transform parent, string objName, string text, float fontSize, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (resolvedFont != null) tmp.font = resolvedFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    IEnumerator ObjectiveFadeRoutine()
    {
        objectiveRoot.SetActive(true);
        objectiveCanvasGroup.alpha = 0f;

        float t = 0f;
        float fadeIn = Mathf.Max(0.05f, objectiveFadeIn);
        while (t < fadeIn)
        {
            if (PlayerHealth.IsPlayerDead || levelDone) { objectiveRoot.SetActive(false); yield break; }
            t += Time.deltaTime;
            objectiveCanvasGroup.alpha = Mathf.Clamp01(t / fadeIn);
            yield return null;
        }
        objectiveCanvasGroup.alpha = 1f;

        t = 0f;
        float hold = Mathf.Max(0f, objectiveHold);
        while (t < hold)
        {
            if (PlayerHealth.IsPlayerDead || levelDone) { objectiveRoot.SetActive(false); yield break; }
            t += Time.deltaTime;
            yield return null;
        }

        t = 0f;
        float fadeOut = Mathf.Max(0.05f, objectiveFadeOut);
        while (t < fadeOut)
        {
            if (PlayerHealth.IsPlayerDead || levelDone) { objectiveRoot.SetActive(false); yield break; }
            t += Time.deltaTime;
            objectiveCanvasGroup.alpha = 1f - Mathf.Clamp01(t / fadeOut);
            yield return null;
        }

        objectiveCanvasGroup.alpha = 0f;
        objectiveRoot.SetActive(false);
        objectiveCoroutine = null;
    }

    void OnVisualSoundCue(string cue)
    {
        if (!GameSettings.VisualSoundCues || cueRoot == null || PlayerHealth.IsPlayerDead || levelDone) return;
        if (cueCoroutine != null) StopCoroutine(cueCoroutine);
        cueCoroutine = StartCoroutine(VisualCueRoutine(cue));
    }

    IEnumerator VisualCueRoutine(string cue)
    {
        cueText.text = "[" + cue + "]";
        cueRoot.SetActive(true);
        cueCanvasGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(1.0f);

        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            cueCanvasGroup.alpha = 1f - Mathf.Clamp01(t / 0.25f);
            yield return null;
        }

        cueCanvasGroup.alpha = 0f;
        cueRoot.SetActive(false);
        cueCoroutine = null;
    }

    void Update()
    {
        if (!started || levelDone) return;

        if (counterContrastBg != null)
        {
            counterContrastBg.enabled = GameSettings.HighContrastHUD;
        }

        if (PlayerHealth.IsPlayerDead)
        {
            if (counterRoot != null) counterRoot.SetActive(false);
            if (objectiveRoot != null) objectiveRoot.SetActive(false);
            if (cueRoot != null) cueRoot.SetActive(false);
            return;
        }

        if (showEnemyCounter && totalAtStart > 0 && counterText != null)
        {
            counterText.text = "ENEMIES LEFT: " + Remaining;
        }

        if (totalAtStart <= 0) return;
        if (Remaining > 0) return;
        if (FindAnyObjectByType<PlayerHealth>() == null) return;

        levelDone = true;
        IsLevelDone = true;
        PauseMenuController.ForceCloseIfOpen();
        GameAudio.SetBulletTimeAudio(false);

        if (counterRoot != null) counterRoot.SetActive(false);
        if (objectiveCoroutine != null) StopCoroutine(objectiveCoroutine);
        if (objectiveRoot != null) objectiveRoot.SetActive(false);
        if (cueRoot != null) cueRoot.SetActive(false);

        bool isEnding = isFinalLevel || string.IsNullOrEmpty(nextSceneName);
        if (!isEnding)
        {
            GameSettings.SaveCheckpoint(nextSceneName);
        }
        else
        {
            GameSettings.ClearCheckpoint();
        }
        ShowEndScreen(isEnding);

        if (!isEnding)
        {
            StartCoroutine(LoadNext());
        }
        else
        {
            StarterAssetsInputs starterInputs = FindFirstObjectByType<StarterAssetsInputs>();
            if (starterInputs != null)
            {
                starterInputs.SetCursorState(false);
                starterInputs.look = Vector2.zero;
                starterInputs.shoot = false;
                starterInputs.zoom = false;
                starterInputs.slash = false;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }

    void ShowEndScreen(bool isEnding)
    {
        if (endScreenRoot != null || hudCanvas == null) return;

        endScreenRoot = new GameObject("EndScreen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        endScreenRoot.transform.SetParent(hudCanvas.transform, false);
        StretchFull(endScreenRoot.GetComponent<RectTransform>());

        Image bg = endScreenRoot.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.85f);
        bg.raycastTarget = isEnding;

        TextMeshProUGUI title = CreateTMP(
            endScreenRoot.transform,
            "TitleText",
            isEnding ? "RED ASYLUM CLEARED" : "LEVEL COMPLETED",
            72f,
            MenuRed,
            TextAlignmentOptions.Center);
        title.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        title.rectTransform.anchoredPosition = new Vector2(0f, isEnding ? 120f : 35f);
        title.rectTransform.sizeDelta = new Vector2(1200f, 110f);

        TextMeshProUGUI sub = CreateTMP(
            endScreenRoot.transform,
            "SubtitleText",
            isEnding ? "All enemies eliminated!" : "Loading next level...",
            30f,
            Color.white,
            TextAlignmentOptions.Center);
        sub.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        sub.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        sub.rectTransform.anchoredPosition = new Vector2(0f, isEnding ? 30f : -40f);
        sub.rectTransform.sizeDelta = new Vector2(800f, 50f);

        if (isEnding)
        {
            hudRaycaster.enabled = true;

            CreateEndButton(endScreenRoot.transform, "Btn_PlayAgain", "PLAY AGAIN", new Vector2(0f, -85f), () =>
            {
                GameAudio.PlayUI("SFX_UI_Click", 0.8f);
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
                PlayerHealth.ResetDeathFlag();
                IsLevelDone = false;
                SceneManager.LoadScene(0);
            });

            CreateEndButton(endScreenRoot.transform, "Btn_Quit", "QUIT", new Vector2(0f, -185f), () =>
            {
                GameAudio.PlayUI("SFX_UI_Click", 0.8f);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
        }
    }

    void CreateEndButton(Transform parent, string objName, string label, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnGo = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(parent, false);

        RectTransform rt = btnGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(360f, 74f);

        Image img = btnGo.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;

        TextMeshProUGUI txt = CreateTMP(btnGo.transform, "Label", label, 48f, MenuRed, TextAlignmentOptions.Center);
        StretchFull(txt.rectTransform);

        Button btn = btnGo.GetComponent<Button>();
        btn.transition = Selectable.Transition.ColorTint;
        btn.targetGraphic = txt;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.72f, 0.72f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.selectedColor = Color.white;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);
    }

    IEnumerator LoadNext()
    {
        yield return new WaitForSeconds(delayBeforeNext);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        IsLevelDone = false;
        SceneManager.LoadScene(nextSceneName);
    }

    void OnDestroy()
    {
        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                Destroy(runtimeMaterials[i]);
            }
        }
        runtimeMaterials.Clear();

        if (IsLevelDone && levelDone)
        {
            IsLevelDone = false;
        }
    }
}
