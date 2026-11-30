using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Runs one school day: title > cards > money review > let go (if over budget) > peel reward > end.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private const int DailyBudget = 10;

    [Header("Parts")]
    [SerializeField] private CardDeck deck;
    [SerializeField] private Card card;
    [SerializeField] private WeekReview review;

    [Header("Panels")]
    [SerializeField] private GameObject titlePanel, gamePanel, reviewPanel, letGoPanel, rewardPanel, endPanel;

    [Header("Stat bars")]
    [SerializeField] private Image moodFill, moneyFill;
    [SerializeField] private Image moodPreview, moneyPreview;   // sit behind the fills
    [SerializeField] private Sprite gainSprite, lossSprite;
    [SerializeField] private TMP_Text moodText, moneyText, endText;
    [SerializeField] private TMP_Text moodChange, moneyChange;   // the "+2" next to each bar while dragging

    [Header("Peel reward")]
    [SerializeField] private RectTransform peelSticker;
    [SerializeField] private GameObject rewardNext;

    private Player player;
    private CardData currentCard;
    private string runId;
    private int runNumber;
    private List<Spend> spends = new List<Spend>();

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        ShowPanel(titlePanel);
    }

    // Try again button: back to the title screen.
    public void GoHome()
    {
        ShowPanel(titlePanel);
    }

    // Start button.
    public void StartDay()
    {
        player = new Player();
        runNumber++;
        runId = System.Guid.NewGuid().ToString();
        spends.Clear();

        MetricEvent start = NewMetric("run_start");
        start.isRetry = runNumber > 1;
        MetricsSender.Instance.Send(start);

        ShowPanel(gamePanel);
        ShowStats();
        ShowCard(deck.GetFirstCardID());
    }

    private void ShowCard(int id)
    {
        currentCard = deck.GetCard(id);
        card.Show(currentCard);
    }

    // Called by Card as soon as the player swipes.
    public void ApplyChoice(bool right)
    {
        int money = right ? currentCard.rightMoney : currentCard.leftMoney;
        int mood = right ? currentCard.rightMood : currentCard.leftMood;
        player.AddMoney(money);
        player.AddMood(mood);
        ShowStats();

        // Remember what was bought, for the pie and the let go screen.
        if (money < 0)
        {
            Spend s = new Spend();
            s.name = right ? currentCard.rightItem : currentCard.leftItem;
            s.icon = currentCard.icon;
            s.category = currentCard.category;
            s.amount = -money;
            spends.Add(s);
        }

        MetricEvent e = NewMetric("choice");
        e.cardId = currentCard.cardName;   // readable on the dashboard, e.g. "RECESS"
        e.choice = right ? "right" : "left";
        e.category = money < 0 ? currentCard.category : "";
        e.amount = money < 0 ? -money : 0;
        MetricsSender.Instance.Send(e);
    }

    // Called by Card when it has flown off screen.
    public void CardFinished(bool right)
    {
        int next = deck.GetNextCardID(currentCard.cardID, right);

        if (next == -1 || player.IsOut())
        {
            ShowPanel(reviewPanel);
            review.PlayPie(spends);
        }
        else
        {
            ShowCard(next);
        }
    }

    // While dragging, the bars show what the choice would do.
    public void PreviewChoice(bool right)
    {
        int money = right ? currentCard.rightMoney : currentCard.leftMoney;
        int mood = right ? currentCard.rightMood : currentCard.leftMood;
        ShowPreview(moneyFill, moneyPreview, player.GetMoney(), money, 50f);
        ShowPreview(moodFill, moodPreview, player.GetMood(), mood, 100f);
        ShowChange(moneyChange, money, "$");
        ShowChange(moodChange, mood, "");
    }

    // Shows how much a choice adds or takes, e.g. "+3" in green or "-$5" in red.
    private void ShowChange(TMP_Text label, int change, string unit)
    {
        label.gameObject.SetActive(change != 0);
        if (change > 0)
        {
            label.text = "+" + unit + change;
            label.color = new Color(0.31f, 0.85f, 0.61f);
        }
        else
        {
            label.text = "-" + unit + (-change);
            label.color = new Color(1f, 0.35f, 0.43f);
        }
    }

    public void CancelPreview()
    {
        ShowStats();
    }

    // Highlights the part of a bar that would change.
    // Gain: a glow shows past the end of the fill. Loss: the fill shrinks and red stripes show what's lost.
    private void ShowPreview(Image fill, Image preview, int value, int change, float max)
    {
        preview.gameObject.SetActive(change != 0);
        if (change > 0)
        {
            preview.sprite = gainSprite;
            preview.fillAmount = (value + change) / max;
        }
        else if (change < 0)
        {
            preview.sprite = lossSprite;
            preview.fillAmount = value / max;
            fill.fillAmount = (value + change) / max;
        }
    }

    private void ShowStats()
    {
        moneyPreview.gameObject.SetActive(false);
        moodPreview.gameObject.SetActive(false);
        moneyChange.gameObject.SetActive(false);
        moodChange.gameObject.SetActive(false);
        moneyFill.fillAmount = player.GetMoney() / 50f;
        moodFill.fillAmount = player.GetMood() / 100f;
        moneyText.text = "$" + player.GetMoney();
        moodText.text = player.GetMood().ToString();
    }

    // ---------- After the last card ----------

    // Next button on the pie.
    public void AfterReview()
    {
        if (review.GetTotal() > DailyBudget)
        {
            ShowPanel(letGoPanel);
            review.ShowLetGo(DailyBudget);
        }
        else
        {
            ShowReward();
        }
    }

    // Next button on the let go screen. No Shield if a stat ran out.
    public void ShowReward()
    {
        if (player.IsOut())
        {
            ShowEndScreen();
            return;
        }
        ShowPanel(rewardPanel);
        peelSticker.anchoredPosition = Vector2.zero;
        peelSticker.localRotation = Quaternion.identity;
        rewardNext.SetActive(false);
    }

    // Button on the PEEL! sticker.
    public void Peel()
    {
        StartCoroutine(PeelAway());
    }

    // The sticker slides up and right while it tilts, then the Next button shows.
    private IEnumerator PeelAway()
    {
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime * 2;
            peelSticker.anchoredPosition = Vector2.Lerp(Vector2.zero, new Vector2(1300, 900), t);
            peelSticker.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(0, -60, t));
            yield return null;
        }
        rewardNext.SetActive(true);
    }

    // Next button on the reward.
    public void ShowEndScreen()
    {
        ShowPanel(endPanel);
        if (player.IsOut()) endText.text = "You ran out. Which choice could you change?";
        else endText.text = "Day done! You have $" + player.GetMoney() + " left for the week.";

        MetricEvent end = NewMetric("run_end");
        end.usedShield = !player.IsOut();
        end.itemsLetGo = review.GetItemsLetGo();
        MetricsSender.Instance.Send(end);
    }

    // ---------- Helpers ----------

    private MetricEvent NewMetric(string eventType)
    {
        MetricEvent e = new MetricEvent();
        e.runId = runId;
        e.eventType = eventType;
        return e;
    }

    private void ShowPanel(GameObject panel)
    {
        titlePanel.SetActive(panel == titlePanel);
        gamePanel.SetActive(panel == gamePanel);
        reviewPanel.SetActive(panel == reviewPanel);
        letGoPanel.SetActive(panel == letGoPanel);
        rewardPanel.SetActive(panel == rewardPanel);
        endPanel.SetActive(panel == endPanel);
    }
}
