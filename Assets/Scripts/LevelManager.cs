using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sahnedeki tum dusmanlar olunce seviyeyi bitirir.
/// nextSceneName doluysa o sahneye gecer, isFinalLevel ise oyun bitti ekrani gosterir.
/// </summary>
public class LevelManager : MonoBehaviour
{
    public string nextSceneName = "";
    public bool isFinalLevel = false;
    public float delayBeforeNext = 2.5f;
    public bool showEnemyCounter = true;

    bool levelDone;
    int totalAtStart;
    GUIStyle big, small, btn;

    IEnumerator Start()
    {
        // butun spawner/dusmanlar kendini kaydetsin diye biraz bekle
        yield return null;
        yield return new WaitForSeconds(0.5f);
        totalAtStart = EnemyHealth.All.Count + PrefabSpawner.PendingFiniteSpawns;
        enabled = true;
        started = true;
    }
    bool started;

    int Remaining { get { return EnemyHealth.All.Count + Mathf.Max(0, PrefabSpawner.PendingFiniteSpawns); } }

    void Update()
    {
        if (!started || levelDone) return;
        if (totalAtStart <= 0) return; // sahnede hic dusman yoksa bitirme
        if (Remaining > 0) return;
        if (FindAnyObjectByType<PlayerHealth>() == null) return; // oyuncu olduyse

        levelDone = true;
        if (!string.IsNullOrEmpty(nextSceneName) && !isFinalLevel)
            StartCoroutine(LoadNext());
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    IEnumerator LoadNext()
    {
        yield return new WaitForSeconds(delayBeforeNext);
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    void InitStyles()
    {
        if (big != null) return;
        big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 54, fontStyle = FontStyle.Bold };
        big.normal.textColor = new Color(0.9f, 0.1f, 0.1f);
        small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
        small.normal.textColor = Color.white;
        btn = new GUIStyle(GUI.skin.button) { fontSize = 22 };
    }

    void OnGUI()
    {
        InitStyles();
        if (!levelDone)
        {
            if (showEnemyCounter && started && totalAtStart > 0)
                GUI.Label(new Rect(Screen.width / 2f - 150, 8, 300, 30), "Kalan dusman: " + Remaining, small);
            return;
        }

        if (isFinalLevel || string.IsNullOrEmpty(nextSceneName))
        {
            GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 90), "RED ASYLUM TEMIZLENDI", big);
            GUI.Label(new Rect(0, Screen.height * 0.25f + 90, Screen.width, 40), "Oyun bitti, tebrikler!", small);
            if (GUI.Button(new Rect(Screen.width / 2f - 120, Screen.height * 0.25f + 150, 240, 50), "Bastan Oyna", btn))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(0);
            }
            if (GUI.Button(new Rect(Screen.width / 2f - 120, Screen.height * 0.25f + 210, 240, 50), "Cikis", btn))
                Application.Quit();
        }
        else
        {
            GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 90), "BOLUM TAMAMLANDI", big);
            GUI.Label(new Rect(0, Screen.height * 0.3f + 90, Screen.width, 40), "Sonraki bolum yukleniyor...", small);
        }
    }
}
