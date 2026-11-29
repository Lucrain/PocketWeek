using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

// The reflection table: what you spent on needs, then on wants, then "Which could you let go of?"
// Timeline tracks can only point at fixed objects, so the table has fixed item slots.
// This script fills the slots with this week's item stickers and hides the unused ones,
// then the Reflection Timeline drops the slots in and its Signals show each total.
public class Reflection : MonoBehaviour
{
    [SerializeField] private Image[] needSlots;
    [SerializeField] private Image[] wantSlots;
    [SerializeField] private TMP_Text needsTotalText;
    [SerializeField] private TMP_Text wantsTotalText;
    [SerializeField] private Sprite[] iconSprites; // all Item_ sprites, matched by name
    [SerializeField] private PlayableDirector director;

    private int needsTotal;
    private int wantsTotal;

    // Called by GameManager after the week review.
    public void Play(List<SpendItem> spends)
    {
        needsTotal = 0;
        wantsTotal = 0;
        int needCount = 0;
        int wantCount = 0;

        for (int i = 0; i < spends.Count; i++)
        {
            SpendItem item = spends[i];
            if (item.GetIsWant())
            {
                wantsTotal = wantsTotal + item.GetAmount();
                if (wantCount < wantSlots.Length)
                {
                    wantSlots[wantCount].sprite = FindIcon(item.GetIcon());
                    wantCount = wantCount + 1;
                }
            }
            else
            {
                needsTotal = needsTotal + item.GetAmount();
                if (needCount < needSlots.Length)
                {
                    needSlots[needCount].sprite = FindIcon(item.GetIcon());
                    needCount = needCount + 1;
                }
            }
        }

        // Hide the slots this week did not use.
        for (int i = 0; i < needSlots.Length; i++)
        {
            needSlots[i].enabled = i < needCount;
        }
        for (int i = 0; i < wantSlots.Length; i++)
        {
            wantSlots[i].enabled = i < wantCount;
        }

        needsTotalText.text = "";
        wantsTotalText.text = "";
        director.Play();
    }

    // Called by the "ShowNeedsTotal" Signal.
    public void ShowNeedsTotal()
    {
        needsTotalText.text = "NEEDS  $" + needsTotal;
    }

    // Called by the "ShowWantsTotal" Signal.
    public void ShowWantsTotal()
    {
        wantsTotalText.text = "WANTS  $" + wantsTotal;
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
