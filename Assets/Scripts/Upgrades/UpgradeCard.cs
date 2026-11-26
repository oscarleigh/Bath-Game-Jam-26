using UnityEngine;
using UnityEngine.UI;
using TMPro;

// One of the 3 cards. UpgradeScreen builds these automatically.
public class UpgradeCard : MonoBehaviour
{
    public Image iconImage;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public Button button;

    public void Setup(UpgradeData upgrade, UpgradeScreen screen)
    {
        iconImage.sprite = upgrade.icon;
        iconImage.color = upgrade.iconColor;
        iconImage.enabled = upgrade.icon != null;
        iconImage.preserveAspect = true;

        titleText.text = upgrade.upgradeName;
        descriptionText.text = upgrade.GetDescription();

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => screen.Pick(upgrade));
    }
}
