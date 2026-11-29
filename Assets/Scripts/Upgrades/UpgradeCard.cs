using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// One of the 3 cards. UpgradeScreen builds these automatically.
// Handles the pop-in animation and growing a bit when the mouse is over it.
public class UpgradeCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image background;
    public Outline outline;
    public Image iconImage;
    public TMP_Text tagText;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public Button button;
    public CanvasGroup canvasGroup;   // fades the whole card (used for locked cards)
    public TMP_Text hotkeyText;       // "[1]" in the corner: the key that picks this card

    const float PopDuration = 0.35f;
    const float HoverScale = 1.08f;

    float baseScale = 1f;
    float appearDelay;
    float appearTimer;
    bool appearing;
    bool hovered;
    bool locked;   // a locked card can't be clicked

    public void Setup(UpgradeData upgrade, UpgradeScreen screen, string tag, float delay, float scale)
    {
        iconImage.sprite = upgrade.icon;
        iconImage.color = upgrade.iconColor;
        iconImage.enabled = upgrade.icon != null;
        iconImage.preserveAspect = true;

        tagText.text = tag;
        tagText.gameObject.SetActive(!string.IsNullOrEmpty(tag));
        titleText.text = upgrade.upgradeName;
        descriptionText.text = upgrade.GetDescription();

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => screen.Pick(upgrade));

        locked = false;
        canvasGroup.alpha = 1f;
        StartPopIn(delay, scale);
    }

    // A faded card that can't be picked, e.g. "Unlocks at level 5"
    public void SetupLocked(string message, float delay)
    {
        iconImage.enabled = false;
        tagText.gameObject.SetActive(false);
        titleText.text = "LOCKED";
        descriptionText.text = message;
        button.onClick.RemoveAllListeners();

        locked = true;
        canvasGroup.alpha = 0.4f;
        StartPopIn(delay, 1f);
    }

    // Start invisible, then pop in after "delay" seconds
    void StartPopIn(float delay, float scale)
    {
        baseScale = scale;
        appearDelay = delay;
        appearTimer = 0f;
        appearing = true;
        hovered = false;
        button.interactable = false;   // no accidental clicks while it's appearing
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        // The game is frozen (timeScale 0) while choosing, so use unscaled time
        float dt = Time.unscaledDeltaTime;

        if (appearing)
        {
            appearTimer += dt;
            float t = (appearTimer - appearDelay) / PopDuration;
            if (t <= 0f) { transform.localScale = Vector3.zero; return; }
            if (t >= 1f)
            {
                appearing = false;
                button.interactable = !locked;
                transform.localScale = Vector3.one * baseScale;
                return;
            }
            transform.localScale = Vector3.one * (EaseOutBack(t) * baseScale);
            return;
        }

        float target = baseScale * (hovered && !locked ? HoverScale : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target, 1f - Mathf.Exp(-15f * dt));
    }

    // Shows which number key picks this card. Empty = no key.
    public void SetHotkey(string label)
    {
        hotkeyText.text = label;
        hotkeyText.gameObject.SetActive(!string.IsNullOrEmpty(label) && !locked);
    }

    // Picks this card as if it was clicked. Does nothing while it's still popping in or locked.
    public bool PressFromKeyboard()
    {
        if (!gameObject.activeInHierarchy || !button.interactable) return false;
        button.onClick.Invoke();
        return true;
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; }

    // Overshoots a little then settles, for a bouncy pop
    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
