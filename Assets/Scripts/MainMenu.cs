using System.Collections;
using System.Collections.Generic;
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
        "Survive each world, beat its boss, and escape through all 5 worlds. Then beat KEVIN in the final arena to win.\n\n" +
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
        "<size=150%><b>Portal Panic</b></size>\n\n" +
        "Made for the BCCS 2026 game jam\n\n" +
        "with love from the kevins\n" +
        "Oscar, Sam, Matt & Imogen";

    // ---- Colours (same style as the pause menu) ----
    static readonly Color Accent = new Color(0.55f, 0.75f, 1f);
    static readonly Color ButtonNormal = new Color(0.14f, 0.16f, 0.26f);
    static readonly Color ButtonHover = new Color(0.25f, 0.32f, 0.55f);

    GameObject howToPlayPage, aboutPage;

    // ---- Intro comic (shown after pressing Play) ----
    [Tooltip("Seconds between comic panels appearing.")]
    public float comicSecondsPerPanel = 1.2f;
    RectTransform menuRoot;
    bool comicPlaying;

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

        menuRoot = root;

        // The logo fills the whole screen behind everything (Assets/Resources/Menu/logo).
        // It has the game's name on it, so the buttons sit underneath it.
        AddLogoBackground(root);

        // Play, How to Play, About and Quit in a row under the logo
        MenuButton("Play", root, -540).onClick.AddListener(PlayIntroComic);
        MenuButton("How to Play", root, -180).onClick.AddListener(() => ShowPage(howToPlayPage));
        MenuButton("About", root, 180).onClick.AddListener(() => ShowPage(aboutPage));
        MenuButton("Quit", root, 540).onClick.AddListener(Quit);

        // Music and Sound volume, side by side under the buttons (the same controls as the pause menu)
        TMP_Text musicText = VolumeControl("Music", root, -245, -430);
        musicText.text = MusicManager.Instance != null ? MusicManager.Instance.ButtonLabel : "Music";
        TMP_Text soundText = VolumeControl("Sound", root, 245, -430);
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

    const float MenuRowY = -300f;   // height of the row of menu buttons (0 = middle of the screen)

    // One of the four main buttons in the row under the logo, x across from the middle
    Button MenuButton(string label, RectTransform parent, float x)
    {
        Button button = NewButton(label, parent, label, MenuRowY);
        RectTransform rect = (RectTransform)button.transform;
        rect.sizeDelta = new Vector2(330f, 100f);
        rect.anchoredPosition = new Vector2(x, MenuRowY);
        return button;
    }

    // The logo as a full-screen background. It's scaled to cover the whole
    // screen (cropping the edges if the screen's shape is different), so there
    // are never black bars.
    void AddLogoBackground(RectTransform parent)
    {
        Sprite logo = Resources.Load<Sprite>("Menu/logo");
        if (logo == null) return;

        RectTransform rect = NewRect("Logo", parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1920f, 1080f);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = logo;
        image.raycastTarget = false;
        AspectRatioFitter fit = rect.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = logo.rect.width / logo.rect.height;
    }

    // ---------- Intro comic ----------
    // Play shows the intro comic first: the panels appear one at a time, every
    // couple of seconds. Click anywhere to show them all at once. Once they're all
    // shown, the GO button starts the run.
    //
    // The panels are Assets/Resources/Comic/intro_panel_1, 2, 3... Each one is the
    // whole comic page with only that panel visible, so they line up when stacked.
    // To change the comic, replace those pictures (same names, same page size).
    void PlayIntroComic()
    {
        if (comicPlaying) return;

        var panels = new List<Sprite>();
        for (int i = 1; ; i++)
        {
            Sprite panel = Resources.Load<Sprite>("Comic/intro_panel_" + i);
            if (panel == null) break;
            panels.Add(panel);
        }
        if (panels.Count == 0) { OnStartButtonPressed(); return; }   // no comic: straight into the game

        comicPlaying = true;
        StartCoroutine(ShowComic(panels));
    }

    IEnumerator ShowComic(List<Sprite> panels)
    {
        // A very dark purple page over the whole menu, behind the panels.
        // It's also a big button: clicking it shows every panel straight away.
        RectTransform page = NewRect("IntroComic", menuRoot);
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        page.offsetMin = page.offsetMax = Vector2.zero;
        Image pageImage = page.gameObject.AddComponent<Image>();
        pageImage.color = new Color(0.07f, 0.02f, 0.1f);   // very dark purple
        Button skip = page.gameObject.AddComponent<Button>();
        skip.transition = Selectable.Transition.None;
        bool skipped = false;
        skip.onClick.AddListener(() => skipped = true);

        // One stretched layer per panel, all hidden to start with. preserveAspect
        // keeps the page's shape, and every layer is the same size, so they line up.
        var layers = new List<Image>();
        foreach (Sprite panel in panels)
        {
            RectTransform rect = NewRect(panel.name, page);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image layer = rect.gameObject.AddComponent<Image>();
            layer.sprite = panel;
            layer.preserveAspect = true;
            layer.raycastTarget = false;   // clicks go through to the page (skip)
            layer.color = new Color(1f, 1f, 1f, 0f);
            layers.Add(layer);
        }

        TMP_Text hint = NewText("Hint", page, "Click to skip", 30);
        hint.color = new Color(0.85f, 0.8f, 0.95f);   // light, to read on the dark page
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        hint.rectTransform.sizeDelta = new Vector2(600, 50);
        hint.rectTransform.anchoredPosition = new Vector2(0f, 40f);

        // Reveal the panels one by one, each fading in quickly
        for (int i = 0; i < layers.Count && !skipped; i++)
        {
            float t = 0f;
            while (t < comicSecondsPerPanel && !skipped)
            {
                t += Time.unscaledDeltaTime;
                layers[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.3f));
                yield return null;
            }
        }
        foreach (Image layer in layers) layer.color = Color.white;   // skipped: show them all

        // All shown: swap the hint for the GO button
        Destroy(hint.gameObject);
        skip.interactable = false;
        Button go = NewButton("Go", page, "GO!", 0);
        RectTransform goRect = (RectTransform)go.transform;
        goRect.anchorMin = goRect.anchorMax = new Vector2(0.5f, 0f);
        goRect.sizeDelta = new Vector2(300f, 70f);   // smaller than the menu buttons, to fit under the comic
        goRect.anchoredPosition = new Vector2(0f, 55f);

        // Green, so it stands out as the way forward
        ColorBlock goColors = go.colors;
        goColors.normalColor = new Color(0.15f, 0.6f, 0.22f);
        goColors.highlightedColor = new Color(0.25f, 0.8f, 0.32f);
        goColors.selectedColor = goColors.normalColor;
        goColors.pressedColor = new Color(0.1f, 0.45f, 0.15f);
        go.colors = goColors;
        Outline goOutline = go.GetComponent<Outline>();
        if (goOutline != null) goOutline.effectColor = new Color(0.55f, 1f, 0.6f);
        go.onClick.AddListener(() =>
        {
            go.interactable = false;   // no double start
            OnStartButtonPressed();
        });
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
