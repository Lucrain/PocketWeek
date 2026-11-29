using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The card on screen. Drag it left or right (or press the arrow keys).
// After a choice it flies off screen with a simple Lerp, then tells GameManager.
public class Card : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [SerializeField] private TMP_Text timeText, titleText, bodyText, leftText, rightText;
    [SerializeField] private GameObject leftChip, rightChip, swipeHint;
    [SerializeField] private Image iconImage;
    [SerializeField] private Sprite[] icons;   // Item_ sprites, found by name
    [SerializeField] private float swipeDistance = 300f;
    [SerializeField] private float flySpeed = 6f;

    private RectTransform rect;
    private Vector2 startPosition;
    private bool canChoose;
    private bool flying;
    private bool choseRight;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        startPosition = rect.anchoredPosition;
    }

    public void Show(CardData card)
    {
        timeText.text = card.time;
        titleText.text = card.cardName;
        bodyText.text = card.cardDescription;

        // Event cards have no choices: hide the chips and show "swipe to continue".
        bool isChoice = card.cardType == 1;
        leftChip.SetActive(isChoice);
        rightChip.SetActive(isChoice);
        swipeHint.SetActive(!isChoice);
        leftText.text = card.leftText.ToUpper();
        rightText.text = card.rightText.ToUpper();

        iconImage.enabled = false;
        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i].name == "Item_" + card.icon)
            {
                iconImage.sprite = icons[i];
                iconImage.enabled = true;
            }
        }

        ResetCard();
        flying = false;
        canChoose = true;
    }

    private void Update()
    {
        if (flying)
        {
            // Move a bit closer to the off-screen point every frame.
            Vector2 target = startPosition + new Vector2(choseRight ? 1500 : -1500, -100);
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, target, flySpeed * Time.deltaTime);
            if (Vector2.Distance(rect.anchoredPosition, target) < 100)
            {
                flying = false;
                GameManager.Instance.CardFinished(choseRight);
            }
            return;
        }

        if (!canChoose || Keyboard.current == null) return;
        if (Keyboard.current.leftArrowKey.wasPressedThisFrame) Choose(false);
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame) Choose(true);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!canChoose) return;

        // The canvas is 1080 tall, so this turns screen pixels into canvas pixels.
        float dragX = (eventData.position.x - eventData.pressPosition.x) * 1080f / Screen.height;
        rect.anchoredPosition = startPosition + new Vector2(dragX, 0);
        rect.localRotation = Quaternion.Euler(0, 0, -dragX / 30f);

        // The chip on the side you drag toward grows, up to 20% bigger at full swipe.
        float pull = Mathf.Clamp01(Mathf.Abs(dragX) / swipeDistance);
        leftChip.transform.localScale = Vector3.one * (dragX < 0 ? Mathf.Lerp(1f, 1.2f, pull) : 1f);
        rightChip.transform.localScale = Vector3.one * (dragX > 0 ? Mathf.Lerp(1f, 1.2f, pull) : 1f);

        // Past half way, the stat bars show what this choice would do.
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
            ResetCard();
            GameManager.Instance.CancelPreview();
        }
    }

    // Back to the middle, straight, with both chips at normal size.
    private void ResetCard()
    {
        rect.anchoredPosition = startPosition;
        rect.localRotation = Quaternion.identity;
        leftChip.transform.localScale = Vector3.one;
        rightChip.transform.localScale = Vector3.one;
    }

    public void Choose(bool right)
    {
        if (!canChoose) return;
        canChoose = false;
        choseRight = right;
        GameManager.Instance.ApplyChoice(right);  // stats change as the card flies away
        flying = true;
    }
}
