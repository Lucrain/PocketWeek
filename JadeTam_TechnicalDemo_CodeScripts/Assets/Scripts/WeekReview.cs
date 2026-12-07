using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// One thing bought today, e.g. "Join them $6", Food & Drinks.
public struct Spend
{
    public string name, icon, category;
    public int amount;
}

// The two screens after the last card:
// 1. The pie ("Your day in money"): each category shoots in and every slice re-divides.
// 2. Let go: drag items into the bin until you are back under budget.
public class WeekReview : MonoBehaviour
{
    public static readonly string[] Categories = { "Food & Drinks", "Transport", "Entertainment & Social", "Health" };

    [Header("Pie (one of each per category)")]
    [SerializeField] private Image[] slices;
    [SerializeField] private Image[] tabs;
    [SerializeField] private GameObject[] labels;
    [SerializeField] private TMP_Text[] labelAmounts;
    [SerializeField] private GameObject totalBadge, pieNext;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private float secondsPerSlice = 0.3f;

    [Header("Let go")]
    [SerializeField] private RectTransform[] itemRows;   // one row per thing bought
    [SerializeField] private Image[] itemIcons;
    [SerializeField] private TMP_Text[] itemNames, itemAmounts;
    [SerializeField] private Sprite[] icons;
    [SerializeField] private RectTransform bin;
    [SerializeField] private TMP_Text letGoTotal;
    [SerializeField] private GameObject budgetBack, letGoNext;

    private List<Spend> spends;
    private int[] categoryTotals = new int[4];
    private int budget;
    private int itemsLetGo;
    private Vector2[] rowStart = new Vector2[6];
    private int dragging = -1;                   // the row being dragged, -1 = none

    public int GetItemsLetGo() { return itemsLetGo; }

    public int GetTotal()
    {
        return categoryTotals[0] + categoryTotals[1] + categoryTotals[2] + categoryTotals[3];
    }

    private void Awake()
    {
        for (int i = 0; i < itemRows.Length; i++) rowStart[i] = itemRows[i].anchoredPosition;
    }

    // ---------- Pie ----------

    public void PlayPie(List<Spend> daySpends)
    {
        spends = daySpends;
        itemsLetGo = 0;
        CountCategories();

        for (int c = 0; c < Categories.Length; c++)
        {
            slices[c].enabled = false;
            tabs[c].enabled = false;
            labels[c].SetActive(false);
        }
        totalBadge.SetActive(false);
        pieNext.SetActive(false);
        StartCoroutine(BuildPie());
    }

    // Adds one category at a time, then shows the total, labels and Next together.
    private IEnumerator BuildPie()
    {
        for (int shown = 1; shown <= Categories.Length; shown++)
        {
            if (categoryTotals[shown - 1] == 0) continue;
            DrawPie(shown);
            yield return new WaitForSeconds(secondsPerSlice);
        }

        DrawPie(Categories.Length);
        totalBadge.SetActive(true);
        totalText.text = "$" + GetTotal();
        for (int c = 0; c < Categories.Length; c++)
        {
            labels[c].SetActive(categoryTotals[c] > 0);
            labelAmounts[c].text = "$" + categoryTotals[c];
        }
        pieNext.SetActive(true);
    }

    // Draws the first "shown" categories. Each slice is a Filled Radial 360 image
    // sized by its share of the running total, starting where the last one ended.
    private void DrawPie(int shown)
    {
        int runningTotal = 0;
        for (int c = 0; c < shown; c++) runningTotal += categoryTotals[c];
        if (runningTotal == 0) return;

        float angle = 0;
        for (int c = 0; c < shown; c++)
        {
            if (categoryTotals[c] == 0) continue;
            float share = (float)categoryTotals[c] / runningTotal;
            slices[c].enabled = true;
            tabs[c].enabled = true;
            slices[c].fillAmount = share;
            tabs[c].fillAmount = share;
            // The tab is a child of its slice, so turning the slice turns the tab with it.
            slices[c].transform.localRotation = Quaternion.Euler(0, 0, -angle);
            angle += share * 360;
        }
    }

    private void CountCategories()
    {
        for (int c = 0; c < Categories.Length; c++) categoryTotals[c] = 0;
        for (int i = 0; i < spends.Count; i++)
        {
            int c = System.Array.IndexOf(Categories, spends[i].category);
            if (c >= 0) categoryTotals[c] += spends[i].amount;
        }
    }

    // ---------- Let go ----------

    public void ShowLetGo(int dayBudget)
    {
        budget = dayBudget;
        RefreshLetGo();
    }

    // Removes the item on row r, then redraws the list without it.
    public void LetGoOfRow(int r)
    {
        spends.RemoveAt(r);
        itemsLetGo++;
        RefreshLetGo();
    }

    // One row per thing bought today, with its icon and price.
    private void RefreshLetGo()
    {
        for (int r = 0; r < itemRows.Length; r++)
        {
            bool used = r < spends.Count;
            itemRows[r].gameObject.SetActive(used);
            itemRows[r].anchoredPosition = rowStart[r];
            if (!used) continue;

            itemNames[r].text = spends[r].name;
            itemAmounts[r].text = "$" + spends[r].amount;
            itemIcons[r].sprite = FindIcon(spends[r].icon);
            itemIcons[r].enabled = itemIcons[r].sprite != null;
        }

        CountCategories();
        bool underBudget = GetTotal() <= budget;
        letGoTotal.text = "$" + GetTotal();
        letGoTotal.color = underBudget ? new Color(0.05f, 0.55f, 0.36f) : new Color(0.91f, 0.19f, 0.42f); // green or pink
        budgetBack.SetActive(underBudget);
        letGoNext.SetActive(underBudget);
    }

    // Drag an item row with the mouse. Drop it on the bin to let it go.
    private void Update()
    {
        if (bin == null || !bin.gameObject.activeInHierarchy || Mouse.current == null) return;
        Vector2 mouse = Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            for (int r = 0; r < itemRows.Length; r++)
            {
                if (itemRows[r].gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(itemRows[r], mouse, Camera.main)) dragging = r;
            }
        }
        if (dragging < 0) return;

        if (Mouse.current.leftButton.isPressed)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)itemRows[dragging].parent, mouse, Camera.main, out local);
            itemRows[dragging].anchoredPosition = local;
        }
        else
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(bin, mouse, Camera.main)) LetGoOfRow(dragging);
            else itemRows[dragging].anchoredPosition = rowStart[dragging];
            dragging = -1;
        }
    }

    private Sprite FindIcon(string iconName)
    {
        for (int k = 0; k < icons.Length; k++)
        {
            if (icons[k].name == "Item_" + iconName) return icons[k];
        }
        return null;
    }
}
