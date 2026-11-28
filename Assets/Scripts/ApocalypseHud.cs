using UnityEngine;
using UnityEngine.UI;
using TMPro;

// On-screen messages for apocalypse mode:
//   - a big flashing "APOCALYPSE" warning when the survival timer runs out
//   - the boss's name and health bar across the top of the screen
//
// Like the upgrade screen, it creates itself when the game starts and stays
// on top of every scene, so you don't need to put it in any scene.
public class ApocalypseHud : MonoBehaviour
{
    public static ApocalypseHud Instance { get; private set; }

    // ---- Change these to restyle ----
    const float BannerSeconds = 3.5f;
    static readonly Color Red = new Color(0.95f, 0.15f, 0.2f);
    static readonly Color BarBack = new Color(0.1f, 0.02f, 0.04f, 0.85f);

    // Banner
    GameObject banner;
    TMP_Text bannerTitle;
    CanvasGroup bannerFader;
    float bannerShownTime;

    // Boss bar
    GameObject bossBar;
    TMP_Text bossNameText;
    RectTransform bossFill;
    Health trackedBoss;

    bool subscribed;

    // Clears the old one from the last play session (Domain Reload is off in this project)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOldInstance() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAutomatically()
    {
        if (Instance == null) new GameObject("ApocalypseHud").AddComponent<ApocalypseHud>();
    }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildUI();
        banner.SetActive(false);
        bossBar.SetActive(false);
    }

    void Update()
    {
        // Sign up for GameManager's announcements (once it exists)
        if (!subscribed && GameManager.Instance != null)
        {
            GameManager.Instance.ApocalypseStarted += ShowBanner;
            GameManager.Instance.WorldEntered += HideAll;
            GameManager.Instance.PlayerDied += HideAll;
            subscribed = true;
        }

        UpdateBanner();
        UpdateBossBar();
    }

    void OnDestroy()
    {
        if (subscribed && GameManager.Instance != null)
        {
            GameManager.Instance.ApocalypseStarted -= ShowBanner;
            GameManager.Instance.WorldEntered -= HideAll;
            GameManager.Instance.PlayerDied -= HideAll;
        }
    }

    // ---------- Banner ----------

    void ShowBanner(int worldIndex)
    {
        bannerShownTime = Time.time;
        banner.SetActive(true);
    }

    void UpdateBanner()
    {
        if (!banner.activeSelf) return;

        float t = Time.time - bannerShownTime;
        if (t >= BannerSeconds) { banner.SetActive(false); return; }

        // Pulse the title, then fade everything out over the last second
        float pulse = (Mathf.Sin(t * 10f) + 1f) * 0.5f;
        bannerTitle.rectTransform.localScale = Vector3.one * (1f + pulse * 0.08f);
        bannerTitle.color = Color.Lerp(Red, Color.white, pulse * 0.3f);
        bannerFader.alpha = Mathf.Clamp01(BannerSeconds - t);
    }

    // ---------- Boss bar ----------

    // BossController calls this when the boss appears
    public void ShowBoss(Health boss, string bossName)
    {
        trackedBoss = boss;
        bossNameText.text = bossName;
        bossBar.SetActive(true);
        UpdateBossBar();
    }

    void UpdateBossBar()
    {
        if (!bossBar.activeSelf) return;

        // The boss is gone (killed, or we left the world): hide the bar
        if (trackedBoss == null || trackedBoss.IsDead)
        {
            bossBar.SetActive(false);
            return;
        }

        // Stretch the red fill from the left edge to the health fraction
        float fraction = Mathf.Clamp01((float)trackedBoss.CurrentHealth / trackedBoss.maxHealth);
        bossFill.anchorMax = new Vector2(fraction, 1f);
    }

    void HideAll() { banner.SetActive(false); bossBar.SetActive(false); trackedBoss = null; }
    void HideAll(int worldIndex) => HideAll();

    // ---------- Builds the UI. Change sizes here. ----------

    void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;   // under the upgrade (100) and game over (110) screens

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // --- Banner, in the middle of the screen ---
        RectTransform bannerRect = NewRect("Banner", transform);
        bannerRect.sizeDelta = new Vector2(1600, 300);
        bannerRect.anchoredPosition = new Vector2(0, 150);
        bannerFader = bannerRect.gameObject.AddComponent<CanvasGroup>();
        banner = bannerRect.gameObject;

        // Dark band across the whole screen behind the text, so it's readable over a crowd
        RectTransform band = NewRect("Band", bannerRect);
        band.sizeDelta = new Vector2(4000, 300);
        Image bandImage = band.gameObject.AddComponent<Image>();
        bandImage.color = new Color(0f, 0f, 0f, 0.55f);
        bandImage.raycastTarget = false;

        bannerTitle = NewText("Title", bannerRect, "APOCALYPSE", 150);
        bannerTitle.fontStyle = FontStyles.Bold;
        bannerTitle.rectTransform.sizeDelta = new Vector2(1600, 180);
        bannerTitle.rectTransform.anchoredPosition = new Vector2(0, 40);

        TMP_Text sub = NewText("Subtitle", bannerRect, "Enemies grow stronger every minute. Kill the boss for a LEGENDARY upgrade!", 40);
        sub.rectTransform.sizeDelta = new Vector2(1600, 60);
        sub.rectTransform.anchoredPosition = new Vector2(0, -80);

        // --- Boss bar, across the top ---
        RectTransform barRoot = NewRect("BossBar", transform);
        barRoot.anchorMin = barRoot.anchorMax = new Vector2(0.5f, 1f);
        barRoot.sizeDelta = new Vector2(1000, 90);
        barRoot.anchoredPosition = new Vector2(0, -70);
        bossBar = barRoot.gameObject;

        bossNameText = NewText("Name", barRoot, "", 36);
        bossNameText.fontStyle = FontStyles.Bold;
        bossNameText.rectTransform.sizeDelta = new Vector2(1000, 44);
        bossNameText.rectTransform.anchoredPosition = new Vector2(0, 22);

        RectTransform back = NewRect("Back", barRoot);
        back.sizeDelta = new Vector2(1000, 30);
        back.anchoredPosition = new Vector2(0, -20);
        back.gameObject.AddComponent<Image>().color = BarBack;
        Outline outline = back.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        outline.effectDistance = new Vector2(3, -3);

        bossFill = NewRect("Fill", back);
        bossFill.anchorMin = Vector2.zero;
        bossFill.anchorMax = Vector2.one;
        bossFill.offsetMin = new Vector2(3, 3);    // small inset so the dark edge shows
        bossFill.offsetMax = new Vector2(-3, -3);
        bossFill.gameObject.AddComponent<Image>().color = Red;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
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
