using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The always-on display while playing:
//   - XP bar across the very top, with your level
//   - health bar (top left)
//   - world number and name, timer and escape status (top right)
//
// Like the other screens, it creates itself when the game starts and stays on
// top of every scene, so you don't need to put it in any scene. It only shows
// while there's a Player in a world.
public class GameHud : MonoBehaviour
{
    public static GameHud Instance { get; private set; }

    // ---- Change these to restyle ----
    static readonly Color HealthRed = new Color(0.9f, 0.18f, 0.22f);
    static readonly Color HealthLow = new Color(1f, 0.55f, 0.1f);   // flashes this colour under 25%
    static readonly Color XpBlue = new Color(0.35f, 0.75f, 1f);     // matches the small XP gems
    static readonly Color BarBack = new Color(0f, 0f, 0f, 0.6f);
    static readonly Color ApocalypseRed = new Color(1f, 0.3f, 0.3f);
    static readonly Color ReadyGreen = new Color(0.5f, 1f, 0.55f);

    GameObject root;
    RectTransform healthFill, xpFill;
    Image healthFillImage;
    TMP_Text healthText, levelText, worldText, worldNameText, timerText, escapeText, dashText;

    // Clears the old one from the last play session (Domain Reload is off in this project)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (Instance == null) new GameObject("GameHud").AddComponent<GameHud>();
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUI();
        root.SetActive(false);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        PlayerHealth player = gm != null && gm.CurrentPlayer != null ? gm.CurrentPlayer.GetComponent<PlayerHealth>() : null;

        // No Player = we're in the menu (or loading): hide everything
        root.SetActive(player != null);
        if (player == null) return;

        UpdateHealth(player);
        UpdateXp();
        UpdateWorldInfo(gm);
    }

    void UpdateHealth(PlayerHealth player)
    {
        float fraction = player.maxHealth > 0 ? Mathf.Clamp01((float)player.CurrentHealth / player.maxHealth) : 0f;
        SetFill(healthFill, fraction);
        healthText.text = $"{Mathf.Max(0, player.CurrentHealth)} / {player.maxHealth}";

        // Low health: the bar flashes orange (unscaledTime so it still flashes when paused)
        bool low = fraction < 0.25f && !player.IsDead;
        healthFillImage.color = low && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.5f ? HealthLow : HealthRed;
    }

    void UpdateXp()
    {
        PlayerStats stats = PlayerStats.Instance;
        if (stats == null) return;
        SetFill(xpFill, (float)stats.Xp / Mathf.Max(1, stats.XpToNextLevel));
        levelText.text = $"LV {stats.Level}";
    }

    void UpdateWorldInfo(GameManager gm)
    {
        // The final arena: no world number, timer or escape, just the goal
        if (gm.InFinalArena)
        {
            worldText.text = "FINAL BOSS";
            worldNameText.text = "Final Arena";
            timerText.text = "DEFEAT KEVIN TO WIN";
            timerText.color = ApocalypseRed;
            EnemySpawner arenaSpawner = EnemySpawner.Current;
            float kevinIn = arenaSpawner != null ? arenaSpawner.BossSecondsLeft : -1f;
            if (kevinIn > 0f) timerText.text += $"\n<size=70%>KEVIN ARRIVES IN {Mathf.CeilToInt(kevinIn)}</size>";
            escapeText.text = "";
            return;
        }

        worldText.text = $"WORLD {gm.CurrentWorldIndex + 1} / {gm.WorldCount}";
        worldNameText.text = NiceName(gm.CurrentWorldName);

        // Timer: counts DOWN to apocalypse, then counts UP how long you've lasted in it
        if (gm.Phase == WorldPhase.Apocalypse)
        {
            timerText.text = $"APOCALYPSE  {Clock(gm.ApocalypseTime)}";
            timerText.color = ApocalypseRed;
        }
        else
        {
            timerText.text = $"SURVIVE  {Clock(gm.SurvivalTimeRemaining)}";
            timerText.color = Color.white;
        }
        if (gm.WorldCleared) timerText.text += "\n<size=70%>BOSS DEFEATED</size>";
        else
        {
            // Boss countdown (red), until the boss appears
            EnemySpawner spawner = EnemySpawner.Current;
            float bossIn = spawner != null ? spawner.BossSecondsLeft : -1f;
            if (bossIn > 0f) timerText.text += $"\n<size=70%><color=#FF6666>BOSS IN {Clock(bossIn)}</color></size>";
        }

        // Escape: ready (green) or counting down
        if (gm.EscapeCooldownRemaining > 0f)
        {
            escapeText.text = $"Escape in {Clock(gm.EscapeCooldownRemaining)}";
            escapeText.color = new Color(1f, 1f, 1f, 0.6f);
        }
        else
        {
            escapeText.text = gm.IsFinalWorld ? "[SPACE] Escape to the FINAL BOSS" : "[SPACE] Escape";
            escapeText.color = ReadyGreen;
        }

        // Dash (only once you have the Dash upgrade): ready (green) or counting down
        PlayerMovementScript movement = gm.CurrentPlayer != null ? gm.CurrentPlayer.GetComponent<PlayerMovementScript>() : null;
        dashText.gameObject.SetActive(RunStats.hasDash && movement != null);
        if (dashText.gameObject.activeSelf)
        {
            float wait = movement.DashCooldownRemaining;
            dashText.text = wait > 0f ? $"Dash in {Mathf.CeilToInt(wait)}s" : "[SHIFT] Dash";
            dashText.color = wait > 0f ? new Color(1f, 1f, 1f, 0.6f) : ReadyGreen;
        }
    }

    // Turns a scene name into something readable: "BrainrotWorld" -> "Brainrot World",
    // "World3" -> "World 3". (Adds a space before each capital letter or number.)
    static string NiceName(string sceneName)
    {
        var result = new System.Text.StringBuilder();
        for (int i = 0; i < sceneName.Length; i++)
        {
            char c = sceneName[i];
            bool startsNewWord = i > 0 && (char.IsUpper(c) || (char.IsDigit(c) && !char.IsDigit(sceneName[i - 1])));
            if (startsNewWord) result.Append(' ');
            result.Append(c);
        }
        return result.ToString();
    }

    // 75.4 seconds -> "1:15"
    static string Clock(float seconds)
    {
        int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return $"{total / 60}:{total % 60:00}";
    }

    // Stretches a bar's fill from the left edge to the given fraction (0 to 1)
    static void SetFill(RectTransform fill, float fraction)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
    }

    // ---------- Builds the UI. Change sizes and positions here. ----------

    void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;   // under the apocalypse banner (50) and every menu

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform rootRect = NewRect("Hud", transform);
        Stretch(rootRect);
        root = rootRect.gameObject;

        // --- XP bar: full width, along the very top edge ---
        RectTransform xpBack = NewRect("XpBar", rootRect);
        xpBack.anchorMin = new Vector2(0f, 1f);
        xpBack.anchorMax = new Vector2(1f, 1f);
        xpBack.pivot = new Vector2(0.5f, 1f);
        xpBack.sizeDelta = new Vector2(0f, 16f);
        xpBack.anchoredPosition = Vector2.zero;
        xpBack.gameObject.AddComponent<Image>().color = BarBack;
        xpFill = NewFill(xpBack, XpBlue, 0f);

        // --- Top left: level + health bar ---
        levelText = NewText("Level", rootRect, "LV 1", 40, TextAlignmentOptions.Left);
        Corner(levelText.rectTransform, new Vector2(0f, 1f), new Vector2(160, 50), new Vector2(30, -32));

        RectTransform healthBack = NewRect("HealthBar", rootRect);
        Corner(healthBack, new Vector2(0f, 1f), new Vector2(420, 34), new Vector2(30, -88));
        healthBack.gameObject.AddComponent<Image>().color = BarBack;
        healthFill = NewFill(healthBack, HealthRed, 3f);
        healthFillImage = healthFill.GetComponent<Image>();
        healthText = NewText("HealthText", healthBack, "", 26, TextAlignmentOptions.Center);
        Stretch(healthText.rectTransform);

        // --- Top right: world, timer, escape ---
        worldText = NewText("World", rootRect, "", 40, TextAlignmentOptions.Right);
        Corner(worldText.rectTransform, new Vector2(1f, 1f), new Vector2(500, 50), new Vector2(-30, -32));

        worldNameText = NewText("WorldName", rootRect, "", 32, TextAlignmentOptions.Right);
        worldNameText.color = new Color(1f, 0.85f, 0.3f);   // gold, so it stands out from the numbers
        Corner(worldNameText.rectTransform, new Vector2(1f, 1f), new Vector2(500, 44), new Vector2(-30, -80));

        timerText = NewText("Timer", rootRect, "", 36, TextAlignmentOptions.TopRight);
        Corner(timerText.rectTransform, new Vector2(1f, 1f), new Vector2(500, 90), new Vector2(-30, -128));

        escapeText = NewText("Escape", rootRect, "", 30, TextAlignmentOptions.Right);
        Corner(escapeText.rectTransform, new Vector2(1f, 1f), new Vector2(500, 44), new Vector2(-30, -218));

        dashText = NewText("Dash", rootRect, "", 30, TextAlignmentOptions.Right);
        Corner(dashText.rectTransform, new Vector2(1f, 1f), new Vector2(500, 44), new Vector2(-30, -262));
    }

    // A coloured bar inside a background, inset by "inset" pixels
    static RectTransform NewFill(RectTransform parent, Color color, float inset)
    {
        RectTransform fill = NewRect("Fill", parent);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = new Vector2(inset, inset);
        fill.offsetMax = new Vector2(-inset, -inset);
        Image image = fill.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return fill;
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

    // Pins a rect to a corner of the screen. corner (0,1) = top left, (1,1) = top right.
    // position is measured from that corner to the rect's own matching corner.
    static void Corner(RectTransform rect, Vector2 corner, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = corner;
        rect.pivot = corner;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        return t;
    }
}
