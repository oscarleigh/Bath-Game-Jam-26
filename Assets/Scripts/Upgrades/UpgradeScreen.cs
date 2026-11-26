using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using TMPro;

// The "pick 1 of 3 upgrades" screen.
// It creates itself when the game starts and stays on top of every scene,
// so you don't need to put it in any scene.
//
// TO ADD/CHANGE UPGRADES: edit or add assets in  Assets/Resources/Upgrades
// (right-click > Create > Upgrades > Upgrade). Every asset in that folder can show up.
public class UpgradeScreen : MonoBehaviour
{
    public static UpgradeScreen Instance { get; private set; }

    const int CardCount = 3;

    List<UpgradeData> allUpgrades;
    GameObject panel;
    UpgradeCard[] cards = new UpgradeCard[CardCount];
    Action onPicked;

    // Clears the old screen from the last play session (Domain Reload is off in this project)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (Instance == null) new GameObject("UpgradeScreen").AddComponent<UpgradeScreen>();
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        allUpgrades = new List<UpgradeData>(Resources.LoadAll<UpgradeData>("Upgrades"));
        BuildUI();
        panel.SetActive(false);
    }

    void Update()
    {
        // Testing shortcut: press U in the editor to open the screen any time
        if (Application.isEditor && Keyboard.current != null &&
            Keyboard.current.uKey.wasPressedThisFrame && !panel.activeSelf)
        {
            Show(null);
        }
    }

    // GameManager calls this when a world ends
    public void Show(Action whenPicked)
    {
        if (allUpgrades.Count == 0)
        {
            Debug.LogWarning("No upgrades found in Assets/Resources/Upgrades");
            whenPicked?.Invoke();
            return;
        }

        onPicked = whenPicked;

        // Pick random upgrades with no repeats
        List<UpgradeData> pool = new List<UpgradeData>(allUpgrades);
        for (int i = 0; i < CardCount; i++)
        {
            if (pool.Count == 0) { cards[i].gameObject.SetActive(false); continue; }

            int index = UnityEngine.Random.Range(0, pool.Count);
            cards[i].gameObject.SetActive(true);
            cards[i].Setup(pool[index], this);
            pool.RemoveAt(index);
        }

        MakeSureEventSystemExists();
        Time.timeScale = 0f;     // freeze the game while choosing
        panel.SetActive(true);
    }

    public void Pick(UpgradeData upgrade)
    {
        upgrade.Apply();
        upgrade.ApplyToLivePlayer();
        panel.SetActive(false);
        Time.timeScale = 1f;
        onPicked?.Invoke();
    }

    // Buttons need an EventSystem to be clickable. Not every scene has one.
    void MakeSureEventSystemExists()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    // ---------- Builds the screen. Change sizes/colours here. ----------

    void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;   // on top of everything

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Dark background over the whole screen
        RectTransform panelRect = NewRect("Panel", transform);
        Stretch(panelRect);
        panelRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
        panel = panelRect.gameObject;

        TMP_Text heading = NewText("Heading", panelRect, "Choose an upgrade", 64);
        heading.fontStyle = FontStyles.Bold;
        RectTransform headingRect = heading.rectTransform;
        headingRect.anchorMin = headingRect.anchorMax = new Vector2(0.5f, 1f);
        headingRect.sizeDelta = new Vector2(1200, 100);
        headingRect.anchoredPosition = new Vector2(0, -150);

        // Row that lines the cards up side by side
        RectTransform row = NewRect("Cards", panelRect);
        row.sizeDelta = new Vector2(1500, 520);
        row.anchoredPosition = new Vector2(0, -40);
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 60;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        for (int i = 0; i < CardCount; i++) cards[i] = BuildCard(row, i);
    }

    UpgradeCard BuildCard(Transform parent, int number)
    {
        RectTransform rect = NewRect("Card " + (number + 1), parent);
        rect.sizeDelta = new Vector2(380, 500);

        Image background = rect.gameObject.AddComponent<Image>();
        background.color = Color.white;   // the button colours below tint this

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.18f, 0.18f, 0.24f);
        colors.highlightedColor = new Color(0.32f, 0.32f, 0.45f);
        colors.pressedColor = new Color(0.12f, 0.12f, 0.16f);
        colors.selectedColor = colors.normalColor;
        button.colors = colors;

        // Picture
        RectTransform iconRect = NewRect("Icon", rect);
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.sizeDelta = new Vector2(240, 240);
        iconRect.anchoredPosition = new Vector2(0, -150);
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.raycastTarget = false;

        // Name
        TMP_Text title = NewText("Title", rect, "", 40);
        title.fontStyle = FontStyles.Bold;
        title.rectTransform.sizeDelta = new Vector2(340, 60);
        title.rectTransform.anchoredPosition = new Vector2(0, -70);

        // What it does
        TMP_Text description = NewText("Description", rect, "", 32);
        description.color = new Color(1f, 0.85f, 0.3f);
        description.rectTransform.sizeDelta = new Vector2(340, 120);
        description.rectTransform.anchoredPosition = new Vector2(0, -170);

        UpgradeCard card = rect.gameObject.AddComponent<UpgradeCard>();
        card.iconImage = icon;
        card.titleText = title;
        card.descriptionText = description;
        card.button = button;
        return card;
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
