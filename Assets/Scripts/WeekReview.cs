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
    // One of each per category, in the same order as CardData.Categories.
    // Slices and tabs are Images set to Filled, Radial 360, starting at the top, clockwise.
    [SerializeField] private Image[] slices;               // the patterned slice
    [SerializeField] private Image[] tabs;                 // the outer ring that makes the slice stick out
    [SerializeField] private RectTransform[] labelBoxes;   // name tag + amount tag beside each slice
    [SerializeField] private TMP_Text[] labelNames;
    [SerializeField] private TMP_Text[] labelAmounts;
    [SerializeField] private GameObject totalBadge;        // "$47 SPENT" in the middle
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private PlayableDirector director;
    [SerializeField] private float labelDistance = 400f;   // how far each label sits from the centre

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
            tabs[i].enabled = false;
            labelBoxes[i].gameObject.SetActive(false);
        }
        totalBadge.SetActive(false);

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

    // Called by the "ShowTotal" Signal at the end of the Timeline: everything appears at once.
    public void ShowTotal()
    {
        // If there were more categories than AddSlice Signals, add the rest now.
        while (slicesShown < amounts.Count)
        {
            AddSlice();
        }

        totalBadge.SetActive(true);
        totalText.text = "$" + runningTotal;

        // Put each category's name and amount beside its own slice.
        float startAngle = 0f;
        for (int i = 0; i < amounts.Count; i++)
        {
            int c = categoryIndexes[i];
            float share = (float)amounts[i] / runningTotal;
            float middleAngle = startAngle + share * 180f;

            labelBoxes[c].gameObject.SetActive(true);
            // Labels sit on an oval (not a circle), so top and bottom labels stay on the 16:9 screen.
            Vector2 labelPosition = PointOnCircle(middleAngle, labelDistance);
            labelPosition.y = labelPosition.y * 0.7f;
            labelBoxes[c].anchoredPosition = labelPosition;
            labelNames[c].text = CardData.Categories[c].ToUpper();
            labelAmounts[c].text = "$" + amounts[i];

            startAngle = startAngle + share * 360f;
        }
    }

    // Each slice (and its tab ring) fills its share of the pie and starts where the one before it ended.
    private void RedrawSlices()
    {
        float startAngle = 0f;
        for (int i = 0; i < slicesShown; i++)
        {
            int c = categoryIndexes[i];
            float share = (float)amounts[i] / runningTotal;
            Quaternion rotation = Quaternion.Euler(0f, 0f, -startAngle); // minus = clockwise

            slices[c].enabled = true;
            slices[c].fillAmount = share;
            slices[c].rectTransform.localRotation = rotation;

            tabs[c].enabled = true;
            tabs[c].fillAmount = share;
            tabs[c].rectTransform.localRotation = rotation;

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
