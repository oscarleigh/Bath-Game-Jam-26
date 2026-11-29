using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using TMPro;

// Press Esc (or P) while playing to pause. Shows Resume, Restart and Main Menu,
// and a reminder of the controls. Press Esc / P again to carry on.
//
// Like the other screens, it creates itself when the game starts and stays on
// top of every scene, so you don't need to put it in any scene.
public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }

    // ---- Change these to restyle ----
    static readonly Color Background = new Color(0.02f, 0.03f, 0.08f, 0.8f);
    static readonly Color Accent = new Color(0.55f, 0.75f, 1f);
    static readonly Color ButtonNormal = new Color(0.14f, 0.16f, 0.26f);
    static readonly Color ButtonHover = new Color(0.25f, 0.32f, 0.55f);

    GameObject panel;
    TMP_Text musicButtonText;   // "Music: 3/5" / "Music: Off"
    TMP_Text soundButtonText;   // "Sound: 3/5" / "Sound: Off"
    public bool IsPaused => panel != null && panel.activeSelf;

    // Clears the old one from the last play session (Domain Reload is off in this project)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (Instance == null) new GameObject("PauseMenu").AddComponent<PauseMenu>();
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUI();
        panel.SetActive(false);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (!keyboard.escapeKey.wasPressedThisFrame && !keyboard.pKey.wasPressedThisFrame) return;

        if (IsPaused) Resume();
        else if (GameManager.Instance != null && GameManager.Instance.IsGameplayActive) Pause();
        // (Otherwise ignore it: you can't pause in the menu, while choosing an upgrade, or once dead)
    }

    public void Pause()
    {
        MakeSureEventSystemExists();
        Time.timeScale = 0f;   // freezes movement, enemies, bullets and timers
        UpdateMusicLabel();
        UpdateSoundLabel();
        panel.SetActive(true);
    }

    // The - and + volume buttons. louder = true for +, false for -.
    public void ChangeMusic(bool louder)
    {
        if (MusicManager.Instance == null) return;
        if (louder) MusicManager.Instance.Louder(); else MusicManager.Instance.Quieter();
        UpdateMusicLabel();
    }

    public void ChangeSound(bool louder)
    {
        if (SoundManager.Instance == null) return;
        if (louder) SoundManager.Instance.Louder(); else SoundManager.Instance.Quieter();
        UpdateSoundLabel();
        SoundManager.Play(Sound.XpPickup);   // a quick blip so you can hear the new level
    }

    void UpdateSoundLabel()
    {
        if (SoundManager.Instance != null) soundButtonText.text = SoundManager.Instance.ButtonLabel;
    }

    void UpdateMusicLabel()
    {
        if (MusicManager.Instance != null) musicButtonText.text = MusicManager.Instance.ButtonLabel;
    }

    public void Resume()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void Restart()
    {
        Resume();
        GameManager.Instance.StartGame();   // brand new run from World 1
    }

    public void GoToMainMenu()
    {
        Resume();
        GameManager.Instance.ReturnToMenu();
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
        canvas.sortingOrder = 105;   // above the upgrade screen (100), below game over (110)

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        RectTransform panelRect = NewRect("Panel", transform);
        Stretch(panelRect);
        panelRect.gameObject.AddComponent<Image>().color = Background;
        panel = panelRect.gameObject;

        TMP_Text title = NewText("Title", panelRect, "PAUSED", 120);
        title.fontStyle = FontStyles.Bold;
        title.color = Accent;
        Place(title.rectTransform, new Vector2(1200, 150), 300);

        NewButton("Resume", panelRect, "Resume", 120).onClick.AddListener(Resume);
        NewButton("Restart", panelRect, "Restart Run", 0).onClick.AddListener(Restart);
        NewButton("Main Menu", panelRect, "Main Menu", -120).onClick.AddListener(GoToMainMenu);
        // Music and Sound side by side
        musicButtonText = VolumeControl("Music", panelRect, -245, -240, ChangeMusic);
        soundButtonText = VolumeControl("Sound", panelRect, 245, -240, ChangeSound);

        TMP_Text controls = NewText("Controls", panelRect,
            "<b>WASD</b> move     <b>IJKL</b> attack     <b>SPACE</b> escape to the next world     <b>ESC</b> resume", 32);
        controls.color = new Color(1f, 1f, 1f, 0.75f);
        Place(controls.rectTransform, new Vector2(1700, 60), -360);
    }

    // A volume control: [-]  Music: 3/5  [+], centred at (x, y). Returns the middle text.
    TMP_Text VolumeControl(string name, Transform parent, float x, float y, System.Action<bool> change)
    {
        Button quieter = NewButton(name + " Quieter", parent, "-", y);
        RectTransform q = (RectTransform)quieter.transform;
        q.sizeDelta = new Vector2(95, 95);
        q.anchoredPosition = new Vector2(x - 182, y);
        quieter.onClick.AddListener(() => change(false));

        Button louder = NewButton(name + " Louder", parent, "+", y);
        RectTransform l = (RectTransform)louder.transform;
        l.sizeDelta = new Vector2(95, 95);
        l.anchoredPosition = new Vector2(x + 182, y);
        louder.onClick.AddListener(() => change(true));

        TMP_Text label = NewText(name + " Level", parent, name, 40);
        label.fontStyle = FontStyles.Bold;
        Place(label.rectTransform, new Vector2(260, 95), y);
        label.rectTransform.anchoredPosition = new Vector2(x, y);
        return label;
    }

    Button NewButton(string name, Transform parent, string label, float y)
    {
        RectTransform rect = NewRect(name, parent);
        Place(rect, new Vector2(460, 95), y);

        Image background = rect.gameObject.AddComponent<Image>();
        background.color = Color.white;   // the button colours tint this

        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = Accent;
        outline.effectDistance = new Vector2(3, -3);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonNormal;
        colors.highlightedColor = ButtonHover;
        colors.selectedColor = ButtonNormal;
        colors.pressedColor = Accent;
        button.colors = colors;

        TMP_Text text = NewText("Label", rect, label, 44);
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
