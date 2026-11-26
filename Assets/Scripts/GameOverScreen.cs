using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

// The "GAME OVER" screen shown when the Player dies.
//   Restart   = a brand new run from World 1 (all upgrades, weapons and health reset)
//   Main Menu = back to the title screen
//
// Like the upgrade screen, it creates itself when the game starts and stays
// on top of every scene, so you don't need to put it in any scene.
// GameManager.OnPlayerDied() is what makes it appear.
public class GameOverScreen : MonoBehaviour
{
    public static GameOverScreen Instance { get; private set; }

    // ---- Change these to restyle ----
    const float DelayBeforeShowing = 1.2f; // seconds to watch the moment of death before the screen appears
    const float FadeInTime = 0.4f;
    static readonly Color DeathRed = new Color(0.9f, 0.2f, 0.25f);
    static readonly Color Background = new Color(0.08f, 0f, 0.02f, 0.85f);
    static readonly Color ButtonNormal = new Color(0.22f, 0.12f, 0.14f);
    static readonly Color ButtonHover = new Color(0.5f, 0.15f, 0.2f);

    GameObject panel;
    CanvasGroup fader;   // fades the whole screen in
    TMP_Text statsText;
    float shownTime;

    // Clears the old screen from the last play session (Domain Reload is off in this project)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (Instance == null) new GameObject("GameOverScreen").AddComponent<GameOverScreen>();
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildUI();
        panel.SetActive(false);
    }

    public bool IsShowing => panel.activeSelf;

    // GameManager calls this when the Player dies
    public void Show()
    {
        StopAllCoroutines();
        StartCoroutine(ShowAfterDelay());
    }

    // A coroutine is a method that can pause part-way ("yield") and carry on later.
    // Here it waits a moment, then shows the screen.
    IEnumerator ShowAfterDelay()
    {
        // "Realtime" so it still counts if the game is paused
        yield return new WaitForSecondsRealtime(DelayBeforeShowing);

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            int minutes = Mathf.FloorToInt(gm.RunTime / 60f);
            int seconds = Mathf.FloorToInt(gm.RunTime % 60f);
            statsText.text = $"You reached World {gm.CurrentWorldIndex + 1} of {gm.WorldCount}\n" +
                             $"Survived {minutes}:{seconds:00}";
        }

        MakeSureEventSystemExists();
        Time.timeScale = 0f;  // freeze everything behind the screen
        shownTime = Time.unscaledTime;
        fader.alpha = 0f;
        panel.SetActive(true);
    }

    void Update()
    {
        if (!panel.activeSelf) return;
        // Fade in. unscaledTime keeps ticking while the game is frozen.
        fader.alpha = Mathf.Clamp01((Time.unscaledTime - shownTime) / FadeInTime);
    }

    public void Restart()
    {
        Hide();
        GameManager.Instance.StartGame(); // resets upgrades, weapons, health and loads World 1
    }

    public void GoToMainMenu()
    {
        Hide();
        GameManager.Instance.ReturnToMenu();
    }

    void Hide()
    {
        StopAllCoroutines();
        panel.SetActive(false);
        Time.timeScale = 1f;
    }

    // Buttons need an EventSystem to be clickable. Not every scene has one.
    void MakeSureEventSystemExists()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    // ---------- Builds the screen. Change sizes here. ----------

    void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;   // above the upgrade screen (100)

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Dark red tint over the whole screen
        RectTransform panelRect = NewRect("Panel", transform);
        Stretch(panelRect);
        panelRect.gameObject.AddComponent<Image>().color = Background;
        fader = panelRect.gameObject.AddComponent<CanvasGroup>();
        panel = panelRect.gameObject;

        TMP_Text title = NewText("Title", panelRect, "GAME OVER", 130);
        title.fontStyle = FontStyles.Bold;
        title.color = DeathRed;
        Place(title.rectTransform, new Vector2(1400, 170), 230);

        statsText = NewText("Stats", panelRect, "", 44);
        statsText.color = new Color(1f, 1f, 1f, 0.85f);
        Place(statsText.rectTransform, new Vector2(1200, 140), 50);

        Button restart = NewButton("Restart", panelRect, "Restart", -130);
        restart.onClick.AddListener(Restart);

        Button menu = NewButton("Main Menu", panelRect, "Main Menu", -260);
        menu.onClick.AddListener(GoToMainMenu);
    }

    Button NewButton(string name, Transform parent, string label, float y)
    {
        RectTransform rect = NewRect(name, parent);
        Place(rect, new Vector2(460, 100), y);

        Image background = rect.gameObject.AddComponent<Image>();
        background.color = Color.white;   // the button colours tint this

        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = DeathRed;
        outline.effectDistance = new Vector2(4, -4);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonNormal;
        colors.highlightedColor = ButtonHover;
        colors.selectedColor = ButtonNormal;
        colors.pressedColor = DeathRed;
        button.colors = colors;

        TMP_Text text = NewText("Label", rect, label, 46);
        text.fontStyle = FontStyles.Bold;
        Stretch(text.rectTransform);
        return button;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // Places a child by its centre, measured up from the middle of the screen
    static void Place(RectTransform rect, Vector2 size, float y)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0, y);
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size)
    {
        TextMeshProUGUI t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }
}
