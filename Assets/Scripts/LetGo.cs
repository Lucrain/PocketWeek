using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "What could you have let go of?" Only shown when the week went over budget.
// The player taps a category row to open its items, then drags items into the bin
// until the total is back under the budget.
public class LetGo : MonoBehaviour
{
    [Header("Category rows (one per category, same order as CardData.Categories)")]
    [SerializeField] private Image[] categoryRows;
    [SerializeField] private TMP_Text[] categoryNames;
    [SerializeField] private TMP_Text[] categoryAmounts;
    [SerializeField] private Sprite closedRowSprite;
    [SerializeField] private Sprite openRowSprite;

    [Header("Items panel")]
    [SerializeField] private GameObject itemsPanel;
    [SerializeField] private TMP_Text panelHeader;
    [SerializeField] private LetGoItem[] itemRows;     // fixed rows for the open category's items
    [SerializeField] private Sprite[] iconSprites;     // all Item_ sprites, matched by name

    [Header("Bin and totals")]
    [SerializeField] private RectTransform bin;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private TMP_Text budgetText;
    [SerializeField] private Color overBudgetColor;
    [SerializeField] private Color underBudgetColor;
    [SerializeField] private GameObject budgetBackBanner;
    [SerializeField] private GameObject nextButton;

    private List<SpendItem> spends = new List<SpendItem>(); // items not let go of yet
    private int budget;
    private int total;
    private int openCategory;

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
        openCategory = -1;

        budgetBackBanner.SetActive(false);
        nextButton.SetActive(false);
        itemsPanel.SetActive(false);
        RefreshCategories();
        RefreshTotal();
    }

    // Called by a category row's button. The int is the category's index in CardData.Categories.
    public void ShowCategory(int categoryIndex)
    {
        openCategory = categoryIndex;
        RefreshCategories();

        string category = CardData.Categories[categoryIndex];
        itemsPanel.SetActive(true);
        panelHeader.text = category.ToUpper() + " · THIS WEEK";

        for (int i = 0; i < itemRows.Length; i++)
        {
            itemRows[i].gameObject.SetActive(false);
        }

        int row = 0;
        for (int i = 0; i < spends.Count; i++)
        {
            if (spends[i].GetCategory() == category && row < itemRows.Length)
            {
                itemRows[row].Setup(this, spends[i], FindIcon(spends[i].GetIcon()));
                row = row + 1;
            }
        }
    }

    // Called by LetGoItem to check if it was dropped on the bin.
    public bool IsOverBin(Vector2 screenPoint, Camera eventCamera)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(bin, screenPoint, eventCamera);
    }

    // Called by LetGoItem when it is dropped on the bin.
    public void LetGoOf(LetGoItem itemRow)
    {
        SpendItem item = itemRow.GetItem();
        spends.Remove(item);
        total = total - item.GetAmount();
        itemRow.gameObject.SetActive(false);

        RefreshCategories();
        RefreshTotal();

        if (total <= budget)
        {
            budgetBackBanner.SetActive(true);
            nextButton.SetActive(true);
        }
    }

    // Shows each category that still has items, with its amount. The open one is sunflower yellow.
    private void RefreshCategories()
    {
        for (int c = 0; c < CardData.Categories.Length; c++)
        {
            int categoryTotal = 0;
            int itemCount = 0;
            for (int i = 0; i < spends.Count; i++)
            {
                if (spends[i].GetCategory() == CardData.Categories[c])
                {
                    categoryTotal = categoryTotal + spends[i].GetAmount();
                    itemCount = itemCount + 1;
                }
            }

            categoryRows[c].gameObject.SetActive(itemCount > 0);
            categoryNames[c].text = CardData.Categories[c].ToUpper();
            categoryAmounts[c].text = "$" + categoryTotal;

            if (c == openCategory)
            {
                categoryRows[c].sprite = openRowSprite;
            }
            else
            {
                categoryRows[c].sprite = closedRowSprite;
            }
        }
    }

    // Pink while over budget, green once back under.
    private void RefreshTotal()
    {
        totalText.text = "$" + total;
        budgetText.text = "/ $" + budget;
        if (total > budget)
        {
            totalText.color = overBudgetColor;
        }
        else
        {
            totalText.color = underBudgetColor;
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
