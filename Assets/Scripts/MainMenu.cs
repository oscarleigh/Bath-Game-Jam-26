using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// The main menu: Play, How to Play, About and Quit.
//
// The buttons and the How to Play / About pages are built in code when the menu
// opens (like the pause menu), so the MainMenu scene only needs this script on
// a GameObject. The old Start button in the scene is hidden.
//
// To change the wording of How to Play or About, edit the text boxes on this
// component in the MainMenu scene (Inspector), or the defaults below.
public class MainMenu : MonoBehaviour
{
    [TextArea(8, 30)]
    public string howToPlayText =
        "<b>GOAL</b>\n" +
        "Survive each world, beat its boss, and escape through all 5 worlds to win.\n\n" +
        "<b>CONTROLS</b>\n" +
        "<b>WASD</b>  move\n" +
        "<b>IJKL</b>  attack in that direction\n" +
        "<b>SPACE</b>  escape to the next world (60 second cooldown)\n" +
        "<b>ESC</b> / <b>P</b>  pause\n\n" +
        "<b>HOW A WORLD WORKS</b>\n" +
        "- Kill enemies for XP gems. Level up to pick an upgrade.\n" +
        "- Every 5th level and every boss give a LEGENDARY upgrade, plus a full heal.\n" +
        "- The boss arrives at 3:30. At 5:00 the APOCALYPSE starts and enemies get much stronger every minute.\n" +
        "- Escaping gives no reward, so try to beat the boss first!";

    [TextArea(5, 20)]
    public string aboutText =
        "<size=150%><b>[game name]</b></size>\n\n" +
        "Made for the BCCS 2026 game jam\n\n" +
        "with love from the kevins\n" +
        "Oscar, Sam, Matt & Imogen";

    // ---- Colours (same style as the pause menu) ----
    static readonly Color Accent = new Color(0.55f, 0.75f, 1f);
    static readonly Color ButtonNormal = new Color(0.14f, 0.16f, 0.26f);
    static readonly Color ButtonHover = new Color(0.25f, 0.32f, 0.55f);

    GameObject howToPlayPage, aboutPage;

    // The Play button calls this (the old scene button did too)
    public void OnStartButtonPressed() => GameManager.Instance.StartGame();

    void Start()
    {
        // Hide the old Start button in this scene: the new buttons below replace it.
        // (Only this scene's buttons: the pause and game over menus have buttons too.)
        foreach (Button old in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (old.gameObject.scene == gameObject.scene) old.gameObject.SetActive(false);

        BuildMenu();
    }

    void Update()
    {
        // Esc closes an open page
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ClosePages();
    }

    void ShowPage(GameObject page)
    {
        ClosePages();
        page.SetActive(true);
    }

    void ClosePages()
    {
        if (howToPlayPage != null) howToPlayPage.SetActive(false);
        if (aboutPage != null) aboutPage.SetActive(false);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // in the Editor, stop Play mode instead
#else
        Application.Quit();
#endif
    }

    // ---------- Builds the menu. Change sizes and positions here. ----------

    void BuildMenu()
    {
        GameObject canvasObject = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
        RectTransform root = (RectTransform)canvasObject.transform;

        NewButton("Play", root, "Play", 210).onClick.AddListener(OnStartButtonPressed);
        NewButton("How to Play", root, "How to Play", 70).onClick.AddListener(() => ShowPage(howToPlayPage));
        NewButton("About", root, "About", -70).onClick.AddListener(() => ShowPage(aboutPage));
        NewButton("Quit", root, "Quit", -210).onClick.AddListener(Quit);

        // Music and Sound volume, side by side under Quit (the same controls as the pause menu)
        TMP_Text musicText = VolumeControl("Music", root, -245, -350);
        musicText.text = MusicManager.Instance != null ? MusicManager.Instance.ButtonLabel : "Music";
        TMP_Text soundText = VolumeControl("Sound", root, 245, -350);
        soundText.text = SoundManager.Instance != null ? SoundManager.Instance.ButtonLabel : "Sound";

        howToPlayPage = NewPage("HowToPlayPage", root, "HOW TO PLAY", howToPlayText, TextAlignmentOptions.TopLeft);
        aboutPage = NewPage("AboutPage", root, "ABOUT", aboutText, TextAlignmentOptions.Top);
        AddTeamPhotos(aboutPage.transform);
    }

    // A full-screen page with a title, some text and a Back button. Starts hidden.
    // The team photos in a row under the About text, left to right:
    // Assets/Resources/AboutPhotos/team_photo_1 to team_photo_4.
    // To change a photo, replace that file (keep the name). To add one, add team_photo_5 and so on.
    void AddTeamPhotos(Transform page)
    {
        const float photoHeight = 300f;
        const float gap = 40f;

        // Load team_photo_1, 2, 3... until one is missing
        var photos = new System.Collections.Generic.List<Sprite>();
        for (int i = 1; ; i++)
        {
            Sprite photo = Resources.Load<Sprite>("AboutPhotos/team_photo_" + i);
            if (photo == null) break;
            photos.Add(photo);
        }
        if (photos.Count == 0) return;

        // Each photo keeps its own shape (same height, width to match)
        float[] widths = new float[photos.Count];
        float totalWidth = gap * (photos.Count - 1);
        for (int i = 0; i < photos.Count; i++)
        {
            widths[i] = photoHeight * photos[i].rect.width / photos[i].rect.height;
            totalWidth += widths[i];
        }

        // Line them up, centred, in the empty space between the text and the Back button
        float x = -totalWidth / 2f;
        for (int i = 0; i < photos.Count; i++)
        {
            RectTransform rect = NewRect("TeamPhoto" + (i + 1), page);
            Place(rect, new Vector2(widths[i], photoHeight), -160);
            rect.anchoredPosition = new Vector2(x + widths[i] / 2f, -160);
            x += widths[i] + gap;

            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = photos[i];
            image.preserveAspect = true;
            image.raycastTarget = false;

            Outline outline = rect.gameObject.AddComponent<Outline>();   // thin frame, like the buttons
            outline.effectColor = Accent;
            outline.effectDistance = new Vector2(3, -3);
        }
    }

    // align: how the body text lines up (TopLeft for How to Play, Top = centred for About)
    GameObject NewPage(string name, RectTransform parent, string title, string body, TextAlignmentOptions align)
    {
        RectTransform page = NewRect(name, parent);
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        page.offsetMin = page.offsetMax = Vector2.zero;
        page.gameObject.AddComponent<Image>().color = Color.black;   // solid black: hides the menu completely and blocks its clicks

        TMP_Text heading = NewText("Title", page, title, 80);
        heading.fontStyle = FontStyles.Bold;
        heading.color = Accent;
        Place(heading.rectTransform, new Vector2(1400, 110), 400);

        TMP_Text text = NewText("Body", page, body, 36);
        text.alignment = align;
        Place(text.rectTransform, new Vector2(1400, 600), 10);

        NewButton("Back", page, "Back", -400).onClick.AddListener(ClosePages);

        page.gameObject.SetActive(false);
        return page.gameObject;
    }

    // A volume control: [-]  Music: 3/5  [+], centred at (x, y). name is "Music" or "Sound".
    TMP_Text VolumeControl(string name, RectTransform parent, float x, float y)
    {
        TMP_Text label = NewText(name + " Level", parent, name, 40);
        label.fontStyle = FontStyles.Bold;
        Place(label.rectTransform, new Vector2(260, 105), y);
        label.rectTransform.anchoredPosition = new Vector2(x, y);

        Button quieter = NewButton(name + " Quieter", parent, "-", y);
        quieter.GetComponent<RectTransform>().sizeDelta = new Vector2(100, 100);
        quieter.GetComponent<RectTransform>().anchoredPosition = new Vector2(x - 182, y);
        quieter.onClick.AddListener(() => ChangeVolume(name, false, label));

        Button louder = NewButton(name + " Louder", parent, "+", y);
        louder.GetComponent<RectTransform>().sizeDelta = new Vector2(100, 100);
        louder.GetComponent<RectTransform>().anchoredPosition = new Vector2(x + 182, y);
        louder.onClick.AddListener(() => ChangeVolume(name, true, label));
        return label;
    }

    void ChangeVolume(string name, bool louder, TMP_Text label)
    {
        if (name == "Music" && MusicManager.Instance != null)
        {
            if (louder) MusicManager.Instance.Louder(); else MusicManager.Instance.Quieter();
            label.text = MusicManager.Instance.ButtonLabel;
        }
        else if (name == "Sound" && SoundManager.Instance != null)
        {
            if (louder) SoundManager.Instance.Louder(); else SoundManager.Instance.Quieter();
            label.text = SoundManager.Instance.ButtonLabel;
            SoundManager.Play(Sound.XpPickup);   // a quick blip so you can hear the new level
        }
    }

    Button NewButton(string name, RectTransform parent, string label, float y)
    {
        RectTransform rect = NewRect(name, parent);
        Place(rect, new Vector2(460, 105), y);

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

        TMP_Text text = NewText("Label", rect, label, 48);
        text.fontStyle = FontStyles.Bold;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        return button;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Centres a rect horizontally, y pixels above (or below) the middle of the screen
    static void Place(RectTransform rect, Vector2 size, float y)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0f, y);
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
