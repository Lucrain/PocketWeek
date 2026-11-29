using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One item row on the "let go" screen, e.g. "KBBQ dinner  $25". The player drags it into the bin.
// If it is let go over the bin, it tells LetGo. If not, it goes back to its place.
public class LetGoItem : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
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

    // Called by LetGo to show one spend in this row.
    public void Setup(LetGo newOwner, SpendItem newItem, Sprite icon)
    {
        gameObject.SetActive(true); // turning it on first runs Awake the first time
        owner = newOwner;
        item = newItem;
        iconImage.sprite = icon;
        nameText.text = item.GetName();
        if (item.GetAmount() == 0)
        {
            amountText.text = "FREE";
        }
        else
        {
            amountText.text = "$" + item.GetAmount();
        }
        rectTransform.anchoredPosition = startPosition;
        rectTransform.localRotation = Quaternion.identity;
    }

    public SpendItem GetItem()
    {
        return item;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Follow the pointer, tilted a little like it's being picked up.
        RectTransform parent = (RectTransform)rectTransform.parent;
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out localPoint);
        rectTransform.anchoredPosition = localPoint;
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (owner.IsOverBin(eventData.position, eventData.pressEventCamera))
        {
            owner.LetGoOf(this);
        }
        else
        {
            // Not on the bin: back to its place.
            rectTransform.anchoredPosition = startPosition;
            rectTransform.localRotation = Quaternion.identity;
        }
    }
}
