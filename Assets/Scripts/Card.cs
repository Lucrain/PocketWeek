using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The card on screen. Drag it left or right (or press the arrow keys) to choose.
// IDragHandler and IEndDragHandler make Unity call OnDrag and OnEndDrag.
public class Card : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [SerializeField] private TMP_Text dayText, titleText, bodyText, leftText, rightText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Sprite[] icons;         // Item_ sprites, found by name
    [SerializeField] private float swipeDistance = 300f;

    private RectTransform rect;
    private Vector2 startPosition;
    private bool canChoose;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        startPosition = rect.anchoredPosition;
    }

    public void Show(CardData card)
    {
        dayText.text = card.day.ToUpper();
        titleText.text = card.title;
        bodyText.text = card.text;
        leftText.text = card.leftText.ToUpper();
        rightText.text = card.rightText.ToUpper();

        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i].name == "Item_" + card.icon) iconImage.sprite = icons[i];
        }

        rect.anchoredPosition = startPosition;
        rect.localRotation = Quaternion.identity;
        canChoose = true;
    }

    private void Update()
    {
        if (!canChoose || Keyboard.current == null) return;
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame) Choose(false);
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame) Choose(true);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!canChoose) return;

        // Move and tilt the card with the mouse.
        // The canvas is 1080 tall, so this turns screen pixels into canvas pixels.
        float dragX = (eventData.position.x - eventData.pressPosition.x) * 1080f / Screen.height;
        rect.anchoredPosition = startPosition + new Vector2(dragX, 0);
        rect.localRotation = Quaternion.Euler(0, 0, -dragX / 30f);

        // Past half way, show what this choice would do to the stat bars.
        if (dragX > swipeDistance / 2) GameManager.Instance.PreviewChoice(true);
        else if (dragX < -swipeDistance / 2) GameManager.Instance.PreviewChoice(false);
        else GameManager.Instance.CancelPreview();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!canChoose) return;

        float dragX = rect.anchoredPosition.x - startPosition.x;
        if (dragX > swipeDistance) Choose(true);
        else if (dragX < -swipeDistance) Choose(false);
        else
        {
            // Not far enough: snap back to the middle.
            rect.anchoredPosition = startPosition;
            rect.localRotation = Quaternion.identity;
            GameManager.Instance.CancelPreview();
        }
    }

    private void Choose(bool right)
    {
        canChoose = false;
        GameManager.Instance.ChooseCard(right);
    }
}
