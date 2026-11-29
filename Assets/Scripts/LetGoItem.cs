using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One item sticker on the "let go" screen. The player drags it into the trash bin.
// If it is let go over the bin, it tells LetGo. If not, it goes back to its place.
public class LetGoItem : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text amountText;

    private LetGo owner;
    private SpendItem item;
    private RectTransform rectTransform;
    private Vector2 startPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        startPosition = rectTransform.anchoredPosition;
    }

    // Called by LetGo to show one spend in this slot.
    public void Setup(LetGo newOwner, SpendItem newItem, Sprite icon)
    {
        gameObject.SetActive(true); // turning it on first runs Awake the first time
        owner = newOwner;
        item = newItem;
        iconImage.sprite = icon;
        amountText.text = "$" + item.GetAmount();
        rectTransform.anchoredPosition = startPosition;
    }

    public SpendItem GetItem()
    {
        return item;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Follow the pointer.
        RectTransform parent = (RectTransform)rectTransform.parent;
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out localPoint);
        rectTransform.anchoredPosition = localPoint;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (owner.IsOverBin(eventData.position, eventData.pressEventCamera))
        {
            owner.LetGoOf(this);
        }
        else
        {
            rectTransform.anchoredPosition = startPosition; // back to its place
        }
    }
}
