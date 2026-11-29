using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

// "Your week in money": a pie that builds up one category at a time.
// The WeekReview Timeline has "AddSlice" Signals and one "ShowTotal" Signal.
// Each AddSlice adds the next category to a running total, then every slice is re-divided by that total.
public class WeekReview : MonoBehaviour
{
    // One slice per category, in the same order as CardData.Categories.
    // Each slice is an Image set to Filled, Radial 360, starting at the top, clockwise.
    [SerializeField] private Image[] slices;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private TMP_Text legendText;
    [SerializeField] private PlayableDirector director;

    private List<int> categoryIndexes = new List<int>(); // which categories were spent on
    private List<int> amounts = new List<int>();         // how much, same order
    private int slicesShown;
    private int runningTotal;

    // Called by GameManager when the week ends.
    public void Play(Dictionary<string, int> spendByCategory)
    {
        categoryIndexes.Clear();
        amounts.Clear();
        slicesShown = 0;
        runningTotal = 0;

        // Keep only the categories with spending, in the fixed category order.
        for (int i = 0; i < CardData.Categories.Length; i++)
        {
            string category = CardData.Categories[i];
            if (spendByCategory.ContainsKey(category))
            {
                categoryIndexes.Add(i);
                amounts.Add(spendByCategory[category]);
            }
        }

        for (int i = 0; i < slices.Length; i++)
        {
            slices[i].enabled = false;
        }
        totalText.text = "";
        legendText.text = "";

        director.Play();
    }

    // Called by each "AddSlice" Signal. Extra Signals do nothing once every category is shown.
    public void AddSlice()
    {
        if (slicesShown >= amounts.Count)
        {
            return;
        }

        runningTotal = runningTotal + amounts[slicesShown];
        slicesShown = slicesShown + 1;
        RedrawSlices();
    }

    // Called by the "ShowTotal" Signal at the end of the Timeline.
    public void ShowTotal()
    {
        // If there were more categories than AddSlice Signals, add the rest now.
        while (slicesShown < amounts.Count)
        {
            AddSlice();
        }

        totalText.text = "$" + runningTotal;

        string legend = "";
        for (int i = 0; i < amounts.Count; i++)
        {
            legend = legend + CardData.Categories[categoryIndexes[i]].ToUpper() + "   $" + amounts[i] + "\n";
        }
        legendText.text = legend;
    }

    // Each slice fills its share of the pie and starts where the slice before it ended.
    private void RedrawSlices()
    {
        float startAngle = 0f;
        for (int i = 0; i < slicesShown; i++)
        {
            Image slice = slices[categoryIndexes[i]];
            float share = (float)amounts[i] / runningTotal;

            slice.enabled = true;
            slice.fillAmount = share;
            slice.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -startAngle); // minus = clockwise

            startAngle = startAngle + share * 360f;
        }
    }
}
