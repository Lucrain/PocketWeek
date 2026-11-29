using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The card on screen. It shows one CardData and tells GameManager which way the player chose.
// For now the player picks with the arrow keys (or A/D). Dragging comes later.
public class Card : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text cardText;
    [SerializeField] private TMP_Text leftChoiceText;
    [SerializeField] private TMP_Text rightChoiceText;

    [Header("Art")]
    [SerializeField] private Image cardImage;
    [SerializeField] private Image iconImage;
    [SerializeField] private Sprite normalCardSprite;
    [SerializeField] private Sprite helpCardSprite;
    [SerializeField] private Sprite[] iconSprites; // all Item_ sprites, matched by name

    private CardData data;
    private bool canChoose;

    public void Show(CardData newData)
    {
        data = newData;
        dayText.text = data.GetDay().ToUpper();
        cardText.text = data.GetText();
        leftChoiceText.text = data.GetChoiceText(false);
        rightChoiceText.text = data.GetChoiceText(true);

        // The help card has its own purple card art.
        if (data.GetCardType() == "help")
        {
            cardImage.sprite = helpCardSprite;
        }
        else
        {
            cardImage.sprite = normalCardSprite;
        }

        iconImage.sprite = FindIcon(data.GetIcon());
        canChoose = true;
    }

    // Stops input, e.g. while the end screens are showing.
    public void Hide()
    {
        canChoose = false;
    }

    private void Update()
    {
        if (!canChoose || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
        {
            Choose(false);
        }
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
        {
            Choose(true);
        }
    }

    private void Choose(bool pickedRight)
    {
        canChoose = false; // one choice per card
        GameManager.Instance.OnCardChosen(pickedRight);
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
        Debug.LogWarning("Card: no sprite called " + spriteName);
        return null;
    }
}
