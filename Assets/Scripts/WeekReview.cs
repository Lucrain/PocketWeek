using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UI;

// One thing bought this week, e.g. KBBQ dinner, $25.
public struct Spend
{
    public string name, icon, category;
    public int amount;
}

// The two screens after the last card:
// 1. The pie ("Your week in money"), built up by Signals on its Timeline.
// 2. The let go screen: drag items into the bin until you are back under budget.
public class WeekReview : MonoBehaviour
{
    public static readonly string[] Categories = { "Food & Drinks", "Phone & Bills", "Health" };

    [Header("Pie (one of each per category)")]
    [SerializeField] private Image[] slices;
    [SerializeField] private Image[] tabs;
    [SerializeField] private GameObject[] labels;
    [SerializeField] private TMP_Text[] labelAmounts;
    [SerializeField] private GameObject totalBadge;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private PlayableDirector pieDirector;

    [Header("Let go")]
    [SerializeField] private Image[] categoryRows;
    [SerializeField] private TMP_Text[] categoryAmounts;
    [SerializeField] private Sprite rowClosed, rowOpen;
    [SerializeField] private GameObject itemsPanel;
    [SerializeField] private TMP_Text panelHeader;
    [SerializeField] private RectTransform[] itemRows;
    [SerializeField] private Image[] itemIcons;
    [SerializeField] private TMP_Text[] itemNames, itemAmounts;
    [SerializeField] private Sprite[] icons;
    [SerializeField] private RectTransform bin;
    [SerializeField] private TMP_Text letGoTotal;
    [SerializeField] private GameObject budgetBack, letGoNext;

    private List<Spend> spends;
    private int[] categoryTotals = new int[3];
    private int slicesShown;
    private int budget;
    private int openCategory;
    private int[] rowSpend = new int[4];        // which spend each item row shows
    private Vector2[] rowStart = new Vector2[4];
    private int dragging = -1;                   // the row being dragged, -1 = none
    private int itemsLetGo;

    public int GetItemsLetGo() { return itemsLetGo; }

    private void Awake()
    {
        for (int i = 0; i < itemRows.Length; i++) rowStart[i] = itemRows[i].anchoredPosition;
    }

    // ---------- Pie ----------

    public void PlayPie(List<Spend> weekSpends)
    {
        spends = weekSpends;
        itemsLetGo = 0;
        CountCategories();
        for (int c = 0; c < 3; c++)
        {
            slices[c].enabled = false;
            tabs[c].enabled = false;
            labels[c].SetActive(false);
        }
        totalBadge.SetActive(false);
        slicesShown = 0;
        pieDirector.Play();
    }

    // Called by the "AddSlice" Signal: the next category shoots in and every slice re-divides.
    public void AddSlice()
    {
        while (slicesShown < 3 && categoryTotals[slicesShown] == 0) slicesShown++; // skip empty ones
        if (slicesShown < 3) slicesShown++;
        DrawPie();
    }

    // Called by the "ShowTotal" Signal: everything else appears at once.
    public void ShowTotal()
    {
        slicesShown = 3;
        DrawPie();
        totalBadge.SetActive(true);
        totalText.text = "$" + (categoryTotals[0] + categoryTotals[1] + categoryTotals[2]);
        for (int c = 0; c < 3; c++)
        {
            labels[c].SetActive(categoryTotals[c] > 0);
            labelAmounts[c].text = "$" + categoryTotals[c];
        }
    }

    // Each slice is a Filled Radial 360 image. Its size is its share of the running total.
    private void DrawPie()
    {
        int runningTotal = 0;
        for (int c = 0; c < slicesShown; c++) runningTotal += categoryTotals[c];

        float angle = 0;
        for (int c = 0; c < slicesShown; c++)
        {
            if (categoryTotals[c] == 0) continue;
            float share = (float)categoryTotals[c] / runningTotal;
            slices[c].enabled = true;
            tabs[c].enabled = true;
            slices[c].fillAmount = share;
            tabs[c].fillAmount = share;
            slices[c].transform.localRotation = Quaternion.Euler(0, 0, -angle);
            tabs[c].transform.localRotation = Quaternion.Euler(0, 0, -angle);
            angle += share * 360;
        }
    }

    private void CountCategories()
    {
        for (int c = 0; c < 3; c++) categoryTotals[c] = 0;
        for (int i = 0; i < spends.Count; i++)
        {
            int c = System.Array.IndexOf(Categories, spends[i].category);
            if (c >= 0) categoryTotals[c] += spends[i].amount;
        }
    }

    // ---------- Let go ----------

    public void ShowLetGo(int weekBudget)
    {
        budget = weekBudget;
        openCategory = -1;
        itemsPanel.SetActive(false);
        budgetBack.SetActive(false);
        letGoNext.SetActive(false);
        RefreshLetGo();
    }

    // Called by a category row's button (0 = Food & Drinks, 1 = Phone & Bills, 2 = Health).
    public void ShowCategory(int c)
    {
        openCategory = c;
        itemsPanel.SetActive(true);
        panelHeader.text = Categories[c].ToUpper() + " · THIS WEEK";

        int row = 0;
        for (int i = 0; i < spends.Count; i++)
        {
            if (spends[i].category != Categories[c] || row >= itemRows.Length) continue;
            rowSpend[row] = i;
            itemNames[row].text = spends[i].name;
            itemAmounts[row].text = spends[i].amount == 0 ? "FREE" : "$" + spends[i].amount;
            for (int k = 0; k < icons.Length; k++)
            {
                if (icons[k].name == "Item_" + spends[i].icon) itemIcons[row].sprite = icons[k];
            }
            row++;
        }
        for (int r = 0; r < itemRows.Length; r++)
        {
            itemRows[r].gameObject.SetActive(r < row);
            itemRows[r].anchoredPosition = rowStart[r];
        }
        RefreshLetGo();
    }

    private void RefreshLetGo()
    {
        CountCategories();
        int total = categoryTotals[0] + categoryTotals[1] + categoryTotals[2];
        for (int c = 0; c < 3; c++)
        {
            categoryAmounts[c].text = "$" + categoryTotals[c];
            categoryRows[c].sprite = c == openCategory ? rowOpen : rowClosed;
        }

        letGoTotal.text = "$" + total;
        letGoTotal.color = total > budget ? new Color(0.91f, 0.19f, 0.42f) : new Color(0.05f, 0.55f, 0.36f); // pink or green
        budgetBack.SetActive(total <= budget);
        letGoNext.SetActive(total <= budget);
    }

    // Drag an item row with the mouse. Drop it on the bin to let it go.
    private void Update()
    {
        if (!itemsPanel.activeInHierarchy || Mouse.current == null) return;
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
            if (RectTransformUtility.RectangleContainsScreenPoint(bin, mouse, Camera.main))
            {
                LetGoOfRow(dragging);
            }
            else
            {
                itemRows[dragging].anchoredPosition = rowStart[dragging];
            }
            dragging = -1;
        }
    }

    // Removes the item on row r, then rebuilds the rows without it.
    public void LetGoOfRow(int r)
    {
        spends.RemoveAt(rowSpend[r]);
        itemsLetGo++;
        ShowCategory(openCategory);
    }
}
