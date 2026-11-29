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
    [SerializeField] private TMP_Text[] labels;           // one label per category, same order as slices
    [SerializeField] private PlayableDirector director;
    [SerializeField] private float tabDistance = 14f;     // how far each slice sticks out from the centre
    [SerializeField] private float labelDistance = 440f;  // how far each label sits from the centre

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
            labels[i].text = "";
        }
        totalText.text = "";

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

        // Put each category's name and amount beside its own slice.
        float startAngle = 0f;
        for (int i = 0; i < amounts.Count; i++)
        {
            float share = (float)amounts[i] / runningTotal;
            float middleAngle = startAngle + share * 180f;

            TMP_Text label = labels[categoryIndexes[i]];
            label.text = CardData.Categories[categoryIndexes[i]].ToUpper() + "\n$" + amounts[i];
            label.rectTransform.anchoredPosition = PointOnCircle(middleAngle, labelDistance);

            startAngle = startAngle + share * 360f;
        }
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

            // Push the slice out a little along its middle, so it sticks out like a tab.
            float middleAngle = startAngle + share * 180f;
            slice.rectTransform.anchoredPosition = PointOnCircle(middleAngle, tabDistance);

            startAngle = startAngle + share * 360f;
        }
    }

    // A point on a circle around the pie centre. Angle 0 is the top, going clockwise.
    private Vector2 PointOnCircle(float angle, float distance)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians) * distance, Mathf.Cos(radians) * distance);
    }
}
