using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The card on screen. It shows one CardData and tells GameManager which way the player chose.
// The player drags the card left or right (or uses the arrow keys / A and D).
// IDragHandler and IEndDragHandler let Unity's EventSystem call OnDrag and OnEndDrag.
public class Card : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [Header("Swipe")]
    [SerializeField] private float swipeDistance = 300f; // canvas pixels to drag before a choice counts
    [SerializeField] private float maxTilt = 12f;        // degrees the card leans at full swipe

    [Header("Text")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text titleText;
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
    private RectTransform rectTransform;
    private Vector2 startPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        startPosition = rectTransform.anchoredPosition;
    }

    public void Show(CardData newData)
    {
        data = newData;
        dayText.text = data.GetDay().ToUpper();
        titleText.text = data.GetTitle();
        cardText.text = data.GetText();
        leftChoiceText.text = data.GetChoiceText(false).ToUpper();   // the chip art already has the arrows
        rightChoiceText.text = data.GetChoiceText(true).ToUpper();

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
        ResetPosition();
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

    public void OnDrag(PointerEventData eventData)
    {
        if (!canChoose)
        {
            return;
        }

        float dragX = GetDragX(eventData);

        // Move and tilt the card with the pointer.
        rectTransform.anchoredPosition = startPosition + new Vector2(dragX, 0f);
        float tilt = Mathf.Clamp(dragX / swipeDistance, -1f, 1f) * -maxTilt;
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);

        // Past half way, preview the choice on the stat bars.
        if (dragX > swipeDistance / 2f)
        {
            GameManager.Instance.PreviewChoice(true);
        }
        else if (dragX < -swipeDistance / 2f)
        {
            GameManager.Instance.PreviewChoice(false);
        }
        else
        {
            GameManager.Instance.CancelPreview();
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!canChoose)
        {
            return;
        }

        float dragX = GetDragX(eventData);
        if (dragX > swipeDistance)
        {
            Choose(true);
        }
        else if (dragX < -swipeDistance)
        {
            Choose(false);
        }
        else
        {
            // Not far enough: the card goes back to the middle.
            ResetPosition();
            GameManager.Instance.CancelPreview();
        }
    }

    // How far the pointer has moved sideways since the drag started, in canvas pixels.
    private float GetDragX(PointerEventData eventData)
    {
        RectTransform parent = (RectTransform)rectTransform.parent;
        Vector2 pressPoint;
        Vector2 currentPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.pressPosition, eventData.pressEventCamera, out pressPoint);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out currentPoint);
        return currentPoint.x - pressPoint.x;
    }

    private void ResetPosition()
    {
        rectTransform.anchoredPosition = startPosition;
        rectTransform.localRotation = Quaternion.identity;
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
