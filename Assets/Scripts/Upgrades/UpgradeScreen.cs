using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using TMPro;

// The "pick 1 of 3 upgrades" screen, in two flavours: small and LARGE.
// It creates itself when the game starts and stays on top of every scene,
// so you don't need to put it in any scene.
//
// TO ADD/CHANGE UPGRADES: edit or add assets in
//   Assets/Resources/Upgrades        (small upgrades)
//   Assets/Resources/LargeUpgrades   (large upgrades: new weapons + evolutions)
// (right-click > Create > Upgrades > Upgrade). Every asset in those folders can show up.
public class UpgradeScreen : MonoBehaviour
{
    public static UpgradeScreen Instance { get; private set; }

    const int CardCount = 3;

    // Small screens: the right-hand card is locked until the Player reaches this level
    const int ThirdCardLevel = 5;

    // Small screens: chance that the middle or right card is an all-weapons
    // upgrade (Rage, Fast Hands) instead of one for a single weapon. 0.2 = 20%.
    const float AllWeaponsChance = 0.2f;

    // ---- Colours (change these to restyle) ----
    static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
    static readonly Color SmallBackground = new Color(0f, 0f, 0f, 0.8f);
    static readonly Color LargeBackground = new Color(0.1f, 0.02f, 0.18f, 0.92f);

    // Ultra cards: deep crimson with a hot red-orange outline and tag
    static readonly Color UltraAccent = new Color(1f, 0.35f, 0.2f);
    static readonly Color UltraCard = new Color(0.4f, 0.04f, 0.06f);
    static readonly Color UltraCardHover = new Color(0.62f, 0.1f, 0.1f);
    static readonly Color UltraCardPressed = new Color(0.8f, 0.4f, 0.15f);

    List<UpgradeData> smallUpgrades;
    List<UpgradeData> largeUpgrades;

    Image panelImage;
    TMP_Text heading;
    TMP_Text subheading;
    TMP_Text healNote;   // "+ FULL HEAL" line on legendary screens
    RectTransform rays;
    Image flash;
    List<UpgradeCard> cards = new List<UpgradeCard>(); // 3 normally; the B/N test screens add more
    RectTransform cardRow;       // the grid the cards sit in
    GridLayoutGroup cardGrid;

    // Card size and gaps in the grid
    static readonly Vector2 CardSize = new Vector2(380, 520);
    static readonly Vector2 CardGap = new Vector2(70, 40);

    GameObject panel;
    Button skipButton;
    Action onPicked;
    bool showingLarge;
    float shownTime;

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

        smallUpgrades = new List<UpgradeData>(Resources.LoadAll<UpgradeData>("Upgrades"));
        largeUpgrades = new List<UpgradeData>(Resources.LoadAll<UpgradeData>("LargeUpgrades"));
        BuildUI();
        panel.SetActive(false);
    }

    void Update()
    {
        // Testing shortcuts in the editor: U = small upgrade, Y = large upgrade,
        // B = EVERY small upgrade available right now, N = every large one
        if (Application.isEditor && Keyboard.current != null && !panel.activeSelf)
        {
            if (Keyboard.current.uKey.wasPressedThisFrame) Show(null, false);
            else if (Keyboard.current.yKey.wasPressedThisFrame) Show(null, true);
            else if (Keyboard.current.bKey.wasPressedThisFrame) ShowAll(false);
            else if (Keyboard.current.nKey.wasPressedThisFrame) ShowAll(true);
        }

        if (!panel.activeSelf) return;

        float t = Time.unscaledTime - shownTime;
        if (!skipButton.interactable && t >= SkipDelay) skipButton.interactable = true;

        // Screen flash fades out
        if (flash.gameObject.activeSelf)
        {
            float a = 1f - t / 0.6f;
            if (a <= 0f) flash.gameObject.SetActive(false);
            else flash.color = new Color(1f, 0.95f, 0.8f, a);
        }

        if (showingLarge)
        {
            // Spinning rays behind the cards
            rays.localRotation = Quaternion.Euler(0, 0, t * 12f);

            // Pulsing gold title
            float pulse = (Mathf.Sin(t * 4f) + 1f) * 0.5f;
            heading.rectTransform.localScale = Vector3.one * (1f + pulse * 0.06f);
            heading.color = Color.Lerp(Gold, Color.white, pulse * 0.5f);
        }

        HandleHotkeys();
    }

    // [1] [2] [3] pick a card (number row or numpad), [X] skips.
    // Cards ignore keys until they've finished popping in, so a key held down
    // when the screen opens can't pick something by accident.
    void HandleHotkeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        Key[] numberKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        Key[] numpadKeys = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        List<UpgradeCard> visible = VisibleCards();
        for (int i = 0; i < visible.Count && i < numberKeys.Length; i++)
        {
            if (keyboard[numberKeys[i]].wasPressedThisFrame || keyboard[numpadKeys[i]].wasPressedThisFrame)
            {
                visible[i].PressFromKeyboard();
                return;
            }
        }

        if (keyboard[SkipKey].wasPressedThisFrame && skipButton.interactable) Skip();
    }

    const Key SkipKey = Key.X;
    const float SkipDelay = 0.5f;   // seconds before Skip works, so it isn't pressed by accident

    // The cards on screen, left to right (hidden ones left out)
    List<UpgradeCard> VisibleCards()
    {
        List<UpgradeCard> visible = new List<UpgradeCard>();
        foreach (UpgradeCard card in cards)
            if (card.gameObject.activeSelf) visible.Add(card);
        return visible;
    }

    // Labels each visible card with the number key that picks it
    void LabelHotkeys()
    {
        List<UpgradeCard> visible = VisibleCards();
        for (int i = 0; i < visible.Count; i++)
            visible[i].SetHotkey(i < 9 ? "[" + (i + 1) + "]" : "");
    }

    public bool IsShowing => panel != null && panel.activeSelf;

    // Screens asked for while one is already open wait here, then show in order
    // (e.g. the boss dies while you're choosing a level-up upgrade)
    readonly Queue<(Action whenPicked, bool large, string title, string subtitle)> waiting = new Queue<(Action, bool, string, string)>();

    // PlayerStats calls this on level up, GameManager when a boss dies.
    // large = the epic version (boss reward).
    // title = optional heading, e.g. "LEVEL 3!" (leave out for the normal one).
    // subtitle = optional line under the heading, explaining why you got this screen.
    public void Show(Action whenPicked, bool large = false, string title = null, string subtitle = null)
    {
        // The run is won (Kevin is dead): no more upgrades, just carry on to the victory screen
        if (GameManager.Instance != null && GameManager.Instance.RunOver)
        {
            whenPicked?.Invoke();
            return;
        }

        if (IsShowing)
        {
            waiting.Enqueue((whenPicked, large, title, subtitle));
            return;
        }

        List<UpgradeData> pool = Available(large ? largeUpgrades : smallUpgrades);

        // Nothing large left to offer (you've got everything)? Give a small one instead.
        if (large && pool.Count == 0)
        {
            large = false;
            pool = Available(smallUpgrades);
        }

        if (pool.Count == 0)
        {
            Debug.LogWarning("No upgrades available. Add some in Assets/Resources/Upgrades");
            whenPicked?.Invoke();
            return;
        }

        onPicked = whenPicked;
        showingLarge = large;
        shownTime = Time.unscaledTime;
        ApplyStyle(large);
        subheading.text = large ? "Choose your power" : "Choose an upgrade";
        if (!string.IsNullOrEmpty(title))
        {
            heading.text = title;
            subheading.gameObject.SetActive(true); // "Choose an upgrade" under the custom title
        }
        if (!string.IsNullOrEmpty(subtitle))
        {
            subheading.text = subtitle;
            subheading.gameObject.SetActive(true);
        }

        UseCardLayout(CardCount);
        if (large) SetUpLargeCards(pool);
        else SetUpSmallCards(pool);
        LabelHotkeys();
        skipButton.interactable = false;   // turned on after SkipDelay (see Update)

        MakeSureEventSystemExists();
        Time.timeScale = 0f;     // freeze the game while choosing
        panel.SetActive(true);
    }

    public void Pick(UpgradeData upgrade)
    {
        upgrade.Apply();
        upgrade.ApplyToLivePlayer();

        // Every legendary upgrade also heals the Player to full, for free
        if (showingLarge) FullHeal();
        Close();
    }

    /// Closes the screen without taking an upgrade (the Skip button / X key).
    /// The game carries on exactly as if an upgrade had been picked, just without one.
    public void Skip()
    {
        if (!IsShowing) return;
        Close();
    }

    // Hides the screen, unfreezes the game, and moves on (next queued screen, if any)
    void Close()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        onPicked?.Invoke();

        // Another screen was waiting? Show it now.
        if (waiting.Count > 0)
        {
            var next = waiting.Dequeue();
            Show(next.whenPicked, next.large, next.title, next.subtitle);
        }
    }

    /// Testing only (B and N keys): shows EVERY upgrade that could be offered right
    /// now, small or large, so you can check them all. Picking one works as normal.
    public void ShowAll(bool large)
    {
        if (IsShowing) return;

        List<UpgradeData> pool = Available(large ? largeUpgrades : smallUpgrades);
        if (pool.Count == 0)
        {
            Debug.Log($"No {(large ? "large" : "small")} upgrades available right now.");
            return;
        }

        onPicked = null;
        showingLarge = large;
        shownTime = Time.unscaledTime;

        // Make sure there's a card for every upgrade
        while (cards.Count < pool.Count) cards.Add(BuildCard(cardRow, cards.Count));
        ApplyStyle(large);
        heading.text = large ? "ALL LARGE UPGRADES" : "ALL SMALL UPGRADES";
        subheading.text = $"Test screen: {pool.Count} available right now. Pick one to take it.";
        subheading.gameObject.SetActive(true);
        flash.gameObject.SetActive(false);

        UseCardLayout(pool.Count);
        for (int i = 0; i < cards.Count; i++)
        {
            bool used = i < pool.Count;
            cards[i].gameObject.SetActive(used);
            if (used) cards[i].Setup(pool[i], this, large ? TagFor(pool[i]) : "", i * 0.02f, 1f);
            if (used && pool[i].isUltra) StyleAsUltra(cards[i]);
        }
        LabelHotkeys();
        skipButton.interactable = false;

        MakeSureEventSystemExists();
        Time.timeScale = 0f;
        panel.SetActive(true);
    }

    // Lines up "count" cards: one row of up to 7, more rows if needed, shrunk to fit the screen.
    // Hides any spare cards. Normal screens use 3 cards at full size.
    void UseCardLayout(int count)
    {
        for (int i = count; i < cards.Count; i++) cards[i].gameObject.SetActive(false);

        int columns = Mathf.Clamp(count, 1, 7);
        int rows = Mathf.CeilToInt(count / (float)columns);
        cardGrid.constraintCount = columns;

        Vector2 size = new Vector2(
            columns * CardSize.x + (columns - 1) * CardGap.x,
            rows * CardSize.y + (rows - 1) * CardGap.y);
        cardRow.sizeDelta = size;

        // Shrink the whole grid if it's bigger than the space under the heading
        float scale = Mathf.Min(1f, 1700f / size.x, 740f / size.y);
        cardRow.localScale = Vector3.one * scale;
    }

    // Large screens: 3 random legendary upgrades, no repeats.
    // At least one of them is always a NEW WEAPON, as long as there's a weapon
    // you don't own yet. It goes in a random slot so it isn't always on the left.
    void SetUpLargeCards(List<UpgradeData> pool)
    {
        UpgradeData[] picks = new UpgradeData[CardCount];

        // First, the guaranteed new weapon
        List<UpgradeData> newWeapons = pool.FindAll(u => u.type == UpgradeType.UnlockAttack);
        if (newWeapons.Count > 0)
        {
            UpgradeData weapon = TakeRandom(newWeapons);
            pool.Remove(weapon);
            picks[UnityEngine.Random.Range(0, CardCount)] = weapon;
        }

        // Then fill the other slots with anything (which could be more new weapons)
        for (int i = 0; i < CardCount; i++)
        {
            if (picks[i] == null && pool.Count > 0) picks[i] = TakeRandom(pool);
        }

        for (int i = 0; i < CardCount; i++)
        {
            if (picks[i] == null) { cards[i].gameObject.SetActive(false); continue; }

            cards[i].gameObject.SetActive(true);
            cards[i].Setup(picks[i], this, TagFor(picks[i]), 0.35f + i * 0.18f, 1.08f);
            if (picks[i].isUltra) StyleAsUltra(cards[i]);
        }
    }

    // Small screens: the left card is a Player upgrade (health, speed, healing),
    // the other two are weapon upgrades. Each of those has a 20% chance to boost
    // every weapon (Rage, Fast Hands), otherwise it's for one weapon.
    // The right card is locked until level 5.
    void SetUpSmallCards(List<UpgradeData> pool)
    {
        // Sort what's on offer into the two kinds
        List<UpgradeData> playerUpgrades = new List<UpgradeData>();
        List<UpgradeData> allWeaponsUpgrades = new List<UpgradeData>();
        List<UpgradeData> oneWeaponUpgrades = new List<UpgradeData>();
        foreach (UpgradeData upgrade in pool)
        {
            if (upgrade.IsPlayerUpgrade) playerUpgrades.Add(upgrade);
            else if (upgrade.IsAllWeaponsUpgrade) allWeaponsUpgrades.Add(upgrade);
            else oneWeaponUpgrades.Add(upgrade);
        }

        // No PlayerStats means testing a world without Boot: show all three cards
        int level = PlayerStats.Instance != null ? PlayerStats.Instance.Level : ThirdCardLevel;

        for (int i = 0; i < CardCount; i++)
        {
            float delay = i * 0.06f;
            cards[i].gameObject.SetActive(true);

            // The last card: locked until the Player is high enough level
            if (i == CardCount - 1 && level < ThirdCardLevel)
            {
                cards[i].SetupLocked($"Unlocks at level {ThirdCardLevel}", delay);
                continue;
            }

            // Which lists to try, best first. If a list has run out, the next one is used.
            List<UpgradeData>[] tryInOrder;
            if (i == 0)
                tryInOrder = new[] { playerUpgrades, oneWeaponUpgrades, allWeaponsUpgrades };
            else if (UnityEngine.Random.value < AllWeaponsChance)
                tryInOrder = new[] { allWeaponsUpgrades, oneWeaponUpgrades, playerUpgrades };
            else
                tryInOrder = new[] { oneWeaponUpgrades, allWeaponsUpgrades, playerUpgrades };

            List<UpgradeData> from = null;
            foreach (List<UpgradeData> list in tryInOrder)
                if (list.Count > 0) { from = list; break; }
            if (from == null) { cards[i].gameObject.SetActive(false); continue; }

            cards[i].Setup(TakeRandom(from), this, "", delay, 1f);
        }
    }

    // Removes a random upgrade from a list and returns it (so it can't come up twice)
    static UpgradeData TakeRandom(List<UpgradeData> list)
    {
        int index = UnityEngine.Random.Range(0, list.Count);
        UpgradeData upgrade = list[index];
        list.RemoveAt(index);
        return upgrade;
    }

    // Heals the Player back to max health (the free bonus on every legendary screen)
    static void FullHeal()
    {
        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
        if (player == null || player.IsDead) return;
        player.Heal(player.maxHealth);
        SoundManager.Play(Sound.HealthPickup);
    }

    /// Closes the screen without giving an upgrade, and forgets any screens that
    /// were waiting their turn. GameManager calls this when the Player dies and
    /// whenever a world or the menu loads, so an upgrade screen can never be left
    /// stuck on top of the game over screen or carried into a new run.
    public void CloseWithoutPicking()
    {
        waiting.Clear();
        onPicked = null;
        if (!panel.activeSelf) return;

        panel.SetActive(false);
        Time.timeScale = 1f; // the screen froze the game: unfreeze it
    }

    static List<UpgradeData> Available(List<UpgradeData> all)
    {
        List<UpgradeData> result = new List<UpgradeData>();
        foreach (UpgradeData upgrade in all)
        {
            if (upgrade != null && upgrade.IsAvailable()) result.Add(upgrade);
        }
        return result;
    }

    // The little label at the top of a large card
    static string TagFor(UpgradeData upgrade)
    {
        if (upgrade.isUltra) return "ULTRA";
        if (upgrade.type == UpgradeType.UnlockAttack) return "NEW WEAPON";
        if (upgrade.onlyOnce) return "EVOLUTION";
        return "POWER";
    }

    void ApplyStyle(bool large)
    {
        panelImage.color = large ? LargeBackground : SmallBackground;

        heading.text = large ? "LEGENDARY UPGRADE" : "Choose an upgrade";
        heading.fontSize = large ? 84 : 64;
        heading.color = large ? Gold : Color.white;
        heading.rectTransform.localScale = Vector3.one;

        subheading.gameObject.SetActive(large);
        healNote.gameObject.SetActive(large);
        rays.gameObject.SetActive(large);
        flash.gameObject.SetActive(large);

        foreach (UpgradeCard card in cards)
        {
            card.outline.enabled = large;
            card.outline.effectColor = Gold;   // undo any ultra styling from last time
            card.tagText.color = Gold;
            ColorBlock colors = card.button.colors;
            colors.normalColor = large ? new Color(0.25f, 0.1f, 0.35f) : new Color(0.18f, 0.18f, 0.24f);
            colors.highlightedColor = large ? new Color(0.45f, 0.25f, 0.55f) : new Color(0.32f, 0.32f, 0.45f);
            colors.pressedColor = large ? new Color(0.6f, 0.45f, 0.2f) : new Color(0.12f, 0.12f, 0.16f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = colors.normalColor;   // no grey flash while popping in
            card.button.colors = colors;
        }
    }

    // Gives one card the ultra look (after ApplyStyle has set the normal colours)
    static void StyleAsUltra(UpgradeCard card)
    {
        card.outline.enabled = true;
        card.outline.effectColor = UltraAccent;
        card.tagText.color = UltraAccent;

        ColorBlock colors = card.button.colors;
        colors.normalColor = UltraCard;
        colors.highlightedColor = UltraCardHover;
        colors.pressedColor = UltraCardPressed;
        colors.selectedColor = UltraCard;
        colors.disabledColor = UltraCard;
        card.button.colors = colors;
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
        canvas.sortingOrder = 100;   // on top of everything

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Dark background over the whole screen
        RectTransform panelRect = NewRect("Panel", transform);
        Stretch(panelRect);
        panelImage = panelRect.gameObject.AddComponent<Image>();
        panel = panelRect.gameObject;

        // Sunburst rays (large only)
        rays = NewRect("Rays", panelRect);
        rays.anchoredPosition = new Vector2(0, -40);
        for (int i = 0; i < 12; i++)
        {
            RectTransform ray = NewRect("Ray", rays);
            ray.sizeDelta = new Vector2(70, 2600);
            ray.localRotation = Quaternion.Euler(0, 0, i * 15f);
            Image rayImage = ray.gameObject.AddComponent<Image>();
            rayImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.07f);
            rayImage.raycastTarget = false;
        }

        heading = NewText("Heading", panelRect, "", 64);
        heading.fontStyle = FontStyles.Bold;
        RectTransform headingRect = heading.rectTransform;
        headingRect.anchorMin = headingRect.anchorMax = new Vector2(0.5f, 1f);
        headingRect.sizeDelta = new Vector2(1400, 110);
        headingRect.anchoredPosition = new Vector2(0, -130);

        subheading = NewText("Subheading", panelRect, "Choose your power", 36);
        subheading.color = new Color(1f, 1f, 1f, 0.8f);
        RectTransform subRect = subheading.rectTransform;
        subRect.anchorMin = subRect.anchorMax = new Vector2(0.5f, 1f);
        subRect.sizeDelta = new Vector2(1200, 60);
        subRect.anchoredPosition = new Vector2(0, -205);

        // Under the cards on legendary screens: tells the Player about the free full heal
        healNote = NewText("HealNote", panelRect, "+ FULL HEAL: every legendary upgrade restores all your HP!", 42);
        healNote.color = new Color(0.45f, 1f, 0.5f);   // healing green
        healNote.fontStyle = FontStyles.Bold;
        RectTransform healRect = healNote.rectTransform;
        healRect.anchorMin = healRect.anchorMax = new Vector2(0.5f, 0f);   // bottom middle of the screen
        healRect.sizeDelta = new Vector2(1500, 60);
        healRect.anchoredPosition = new Vector2(0, 90);

        // Grid that lines the cards up side by side (and in rows on the B/N test screens)
        cardRow = NewRect("Cards", panelRect);
        cardRow.anchoredPosition = new Vector2(0, -60);
        cardGrid = cardRow.gameObject.AddComponent<GridLayoutGroup>();
        cardGrid.cellSize = CardSize;
        cardGrid.spacing = CardGap;
        cardGrid.childAlignment = TextAnchor.MiddleCenter;
        cardGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;

        for (int i = 0; i < CardCount; i++) cards.Add(BuildCard(cardRow, i));
        UseCardLayout(CardCount);

        // Skip button, bottom-right corner
        RectTransform skipRect = NewRect("Skip", panelRect);
        skipRect.anchorMin = skipRect.anchorMax = new Vector2(1f, 0f);
        skipRect.sizeDelta = new Vector2(260, 80);
        skipRect.anchoredPosition = new Vector2(-170, 80);
        // Invisible background: you only see the text, but the whole area is still clickable
        Image skipBackground = skipRect.gameObject.AddComponent<Image>();
        skipBackground.color = new Color(0f, 0f, 0f, 0f);
        TMP_Text skipText = NewText("Label", skipRect, "Skip  [X]", 34);
        Stretch(skipText.rectTransform);
        skipButton = skipRect.gameObject.AddComponent<Button>();
        skipButton.targetGraphic = skipText;   // hover/press/disabled colour the text instead
        ColorBlock skipColors = skipButton.colors;
        skipColors.normalColor = new Color(1f, 1f, 1f, 0.8f);
        skipColors.highlightedColor = Gold;
        skipColors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        skipColors.selectedColor = skipColors.normalColor;
        skipColors.disabledColor = new Color(1f, 1f, 1f, 0.3f);
        skipButton.colors = skipColors;
        skipButton.onClick.AddListener(Skip);

        // White flash over everything (large only)
        RectTransform flashRect = NewRect("Flash", panelRect);
        Stretch(flashRect);
        flash = flashRect.gameObject.AddComponent<Image>();
        flash.raycastTarget = false;
    }

    UpgradeCard BuildCard(Transform parent, int number)
    {
        RectTransform rect = NewRect("Card " + (number + 1), parent);
        rect.sizeDelta = new Vector2(380, 520);

        Image background = rect.gameObject.AddComponent<Image>();
        background.color = Color.white;   // the button colours tint this

        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = Gold;
        outline.effectDistance = new Vector2(6, -6);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        // Lets a locked card fade the whole card at once
        CanvasGroup canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();

        // Label at the top (NEW WEAPON / EVOLUTION), large only
        TMP_Text tag = NewText("Tag", rect, "", 26);
        tag.fontStyle = FontStyles.Bold;
        tag.color = Gold;
        TopAnchor(tag.rectTransform, new Vector2(340, 40), -32);

        // Picture
        RectTransform iconRect = NewRect("Icon", rect);
        TopAnchor(iconRect, new Vector2(240, 240), -175);
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.raycastTarget = false;

        // Name
        TMP_Text title = NewText("Title", rect, "", 40);
        title.fontStyle = FontStyles.Bold;
        TopAnchor(title.rectTransform, new Vector2(350, 60), -340);

        // What it does
        TMP_Text description = NewText("Description", rect, "", 30);
        description.color = new Color(1f, 0.85f, 0.3f);
        TopAnchor(description.rectTransform, new Vector2(340, 120), -435);

        // Hotkey number in the top-left corner, e.g. [1]
        TMP_Text hotkey = NewText("Hotkey", rect, "", 30);
        hotkey.color = new Color(1f, 1f, 1f, 0.6f);
        hotkey.fontStyle = FontStyles.Bold;
        RectTransform hotkeyRect = hotkey.rectTransform;
        hotkeyRect.anchorMin = hotkeyRect.anchorMax = new Vector2(0f, 1f);
        hotkeyRect.sizeDelta = new Vector2(70, 50);
        hotkeyRect.anchoredPosition = new Vector2(42, -32);

        UpgradeCard card = rect.gameObject.AddComponent<UpgradeCard>();
        card.hotkeyText = hotkey;
        card.background = background;
        card.outline = outline;
        card.iconImage = icon;
        card.tagText = tag;
        card.titleText = title;
        card.descriptionText = description;
        card.button = button;
        card.canvasGroup = canvasGroup;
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

    // Places a child by its centre, measured down from the top of its parent
    static void TopAnchor(RectTransform rect, Vector2 size, float y)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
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
