using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "What could you have let go of?" Only shown when the week went over budget.
// The player taps a category to see its items, then drags items into the bin
// until the total is back under the budget.
public class LetGo : MonoBehaviour
{
    [SerializeField] private Button[] categoryButtons;   // one per category, same order as CardData.Categories
    [SerializeField] private TMP_Text[] categoryLabels;  // the text on each button
    [SerializeField] private LetGoItem[] itemSlots;      // fixed slots for the open category's items
    [SerializeField] private RectTransform bin;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private TMP_Text doneText;          // "That's your budget back."
    [SerializeField] private GameObject nextButton;
    [SerializeField] private Sprite[] iconSprites;       // all Item_ sprites, matched by name

    private List<SpendItem> spends = new List<SpendItem>(); // items not let go of yet
    private int budget;
    private int total;

    // Called by GameManager after the week review, only if the player went over budget.
    public void Show(List<SpendItem> weekSpends, int weekBudget)
    {
        spends.Clear();
        total = 0;
        for (int i = 0; i < weekSpends.Count; i++)
        {
            spends.Add(weekSpends[i]);
            total = total + weekSpends[i].GetAmount();
        }
        budget = weekBudget;

        doneText.text = "";
        nextButton.SetActive(false);
        HideItems();
        RefreshCategories();
        RefreshTotal();
    }

    // Called by a category button. The int is the category's index in CardData.Categories.
    public void ShowCategory(int categoryIndex)
    {
        HideItems();
        string category = CardData.Categories[categoryIndex];
        int slot = 0;
        for (int i = 0; i < spends.Count; i++)
        {
            if (spends[i].GetCategory() == category && slot < itemSlots.Length)
            {
                itemSlots[slot].Setup(this, spends[i], FindIcon(spends[i].GetIcon()));
                slot = slot + 1;
            }
        }
    }

    // Called by LetGoItem to check if it was dropped on the bin.
    public bool IsOverBin(Vector2 screenPoint, Camera eventCamera)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(bin, screenPoint, eventCamera);
    }

    // Called by LetGoItem when it is dropped on the bin.
    public void LetGoOf(LetGoItem itemSlot)
    {
        SpendItem item = itemSlot.GetItem();
        spends.Remove(item);
        total = total - item.GetAmount();
        itemSlot.gameObject.SetActive(false);

        RefreshCategories();
        RefreshTotal();

        if (total <= budget)
        {
            doneText.text = "That's your budget back.";
            nextButton.SetActive(true);
        }
    }

    // Shows each category that still has spending, with its amount.
    private void RefreshCategories()
    {
        for (int c = 0; c < CardData.Categories.Length; c++)
        {
            int categoryTotal = 0;
            for (int i = 0; i < spends.Count; i++)
            {
                if (spends[i].GetCategory() == CardData.Categories[c])
                {
                    categoryTotal = categoryTotal + spends[i].GetAmount();
                }
            }

            categoryButtons[c].gameObject.SetActive(categoryTotal > 0);
            categoryLabels[c].text = CardData.Categories[c].ToUpper() + "   $" + categoryTotal;
        }
    }

    private void RefreshTotal()
    {
        totalText.text = "$" + total + " / $" + budget;
    }

    private void HideItems()
    {
        for (int i = 0; i < itemSlots.Length; i++)
        {
            itemSlots[i].gameObject.SetActive(false);
        }
    }

    // Finds the sprite called "Item_" + iconName, e.g. "Item_tea".
    private Sprite FindIcon(string iconName)
    {
        string spriteName = "Item_" + iconName;
        for (int i = 0; i < iconSprites.Length; i++)
        {
            if (iconSprites[i].name == spriteName)
            {
                return iconSprites[i];
            }
        }
        return null;
    }
}
