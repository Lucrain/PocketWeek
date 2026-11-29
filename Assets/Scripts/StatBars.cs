using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The three stat bars at the bottom of the screen.
// Each bar is an Image set to Filled, so fillAmount 0 = empty and 1 = full.
// While the player drags a card, the preview images show what the choice would change.
public class StatBars : MonoBehaviour
{
    private const float MaxMood = 100f;
    private const float MaxMoney = 50f;   // the week's budget fills the money bar
    private const float MaxHealth = 100f;

    [Header("Fills")]
    [SerializeField] private Image moodFill;
    [SerializeField] private Image moneyFill;
    [SerializeField] private Image healthFill;

    [Header("Previews (shown while dragging)")]
    [SerializeField] private Image moodPreview;
    [SerializeField] private Image moneyPreview;
    [SerializeField] private Image healthPreview;
    [SerializeField] private Sprite gainSprite;
    [SerializeField] private Sprite lossSprite;

    [Header("Numbers")]
    [SerializeField] private TMP_Text moodText;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text healthText;

    // Shows the player's real stats and hides any preview.
    public void ShowStats(Player player)
    {
        moodFill.fillAmount = player.GetMood() / MaxMood;
        moneyFill.fillAmount = player.GetMoney() / MaxMoney;
        healthFill.fillAmount = player.GetHealth() / MaxHealth;

        moodText.text = "MOOD " + player.GetMood();
        moneyText.text = "MONEY $" + player.GetMoney();
        healthText.text = "HEALTH " + player.GetHealth();

        ClearPreview();
    }

    // Shows the change a choice would make, before the player lets go.
    public void ShowPreview(Player player, int moodChange, int moneyChange, int healthChange)
    {
        ShowOnePreview(moodPreview, moodFill, player.GetMood(), moodChange, MaxMood);
        ShowOnePreview(moneyPreview, moneyFill, player.GetMoney(), moneyChange, MaxMoney);
        ShowOnePreview(healthPreview, healthFill, player.GetHealth(), healthChange, MaxHealth);
    }

    private void ClearPreview()
    {
        moodPreview.enabled = false;
        moneyPreview.enabled = false;
        healthPreview.enabled = false;
    }

    // Each preview sits just behind its fill in the Hierarchy.
    // A gain shows a dotted ghost past the end of the fill.
    // A loss shrinks the fill, so red stripes show where the stat would drop.
    // To cancel a preview, call ShowStats again.
    private void ShowOnePreview(Image preview, Image fill, int value, int change, float max)
    {
        if (change == 0)
        {
            preview.enabled = false;
            return;
        }

        preview.enabled = true;
        if (change > 0)
        {
            preview.sprite = gainSprite;
            preview.fillAmount = Mathf.Clamp01((value + change) / max);
        }
        else
        {
            preview.sprite = lossSprite;
            preview.fillAmount = Mathf.Clamp01(value / max);
            fill.fillAmount = Mathf.Clamp01((value + change) / max);
        }
    }
}
