using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

// Runs the week: title > cards > week review > let go (if over budget) > peel reward > end.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private const int Budget = 50;

    [Header("Parts")]
    [SerializeField] private CardDeck deck;
    [SerializeField] private Card card;
    [SerializeField] private WeekReview review;

    [Header("Panels")]
    [SerializeField] private GameObject titlePanel, gamePanel, reviewPanel, letGoPanel, rewardPanel, endPanel;

    [Header("Stat bars")]
    [SerializeField] private Image moodFill, moneyFill, healthFill;
    [SerializeField] private TMP_Text moodText, moneyText, healthText, endText;

    [Header("Animation")]
    [SerializeField] private PlayableDirector swipeDirector, peelDirector;
    [SerializeField] private PlayableAsset swipeLeft, swipeRight;
    [SerializeField] private CinemachineImpulseSource screenShake;

    private Player player;
    private List<CardData> cards;
    private int cardIndex;
    private bool pickedRight;
    private string runId;
    private int runNumber;
    private bool usedShield;
    private List<string> choices = new List<string>(); // e.g. "sick:L"
    private List<Spend> spends = new List<Spend>();

    private void Awake()
    {
        Instance = this;
        swipeDirector.stopped += OnSwipeFinished; // when the swipe Timeline ends, show the next card
    }

    private void Start()
    {
        ShowPanel(titlePanel);
    }

    // Start and Try again buttons.
    public void StartWeek()
    {
        StartCoroutine(BeginWeek());
    }

    private IEnumerator BeginWeek()
    {
        if (cards == null)
        {
            yield return deck.LoadCards();
            cards = deck.GetCards();
        }

        player = new Player();
        runNumber++;
        runId = System.Guid.NewGuid().ToString();
        cardIndex = -1;
        usedShield = false;
        choices.Clear();
        spends.Clear();

        MetricEvent start = NewMetric("run_start");
        start.isRetry = runNumber > 1;
        MetricsSender.Instance.Send(start);

        ShowPanel(gamePanel);
        ShowStats();
        NextCard();
    }

    private void NextCard()
    {
        cardIndex++;

        // Skip a card that only follows a certain choice, e.g. "Got worse" only after home meds.
        while (cardIndex < cards.Count && cards[cardIndex].onlyAfter != "" && !choices.Contains(cards[cardIndex].onlyAfter))
        {
            cardIndex++;
        }

        if (cardIndex >= cards.Count || player.HasStatAtZero())
        {
            EndWeek();
            return;
        }

        card.Show(cards[cardIndex]);
        if (cards[cardIndex].onlyAfter != "") screenShake.GenerateImpulse(); // the What If card lands hard
    }

    // Called by Card. Plays the swipe Timeline; its Signal calls ApplyChoice.
    public void ChooseCard(bool right)
    {
        pickedRight = right;
        swipeDirector.playableAsset = right ? swipeRight : swipeLeft;
        swipeDirector.Play();
    }

    // Called by the "ApplyChoice" Signal on the swipe Timelines.
    public void ApplyChoice()
    {
        CardData c = cards[cardIndex];
        int money = pickedRight ? c.rightMoney : c.leftMoney;

        // A Streak Shield takes money out of savings first.
        if (pickedRight && c.withdraw > 0)
        {
            player.AddMoney(c.withdraw);
            usedShield = true;
        }

        player.AddMoney(money);
        player.AddMood(pickedRight ? c.rightMood : c.leftMood);
        player.AddHealth(pickedRight ? c.rightHealth : c.leftHealth);
        choices.Add(c.id + (pickedRight ? ":R" : ":L"));

        // Remember what was bought for the pie and the let go screen (free items too).
        if (money < 0 || pickedRight)
        {
            Spend s = new Spend();
            s.name = c.itemName;
            s.icon = c.icon;
            s.category = c.category;
            s.amount = -money;
            spends.Add(s);
        }

        ShowStats();

        MetricEvent e = NewMetric("choice");
        e.cardId = c.id;
        e.choice = pickedRight ? "right" : "left";
        e.category = money < 0 ? c.category : "";
        e.amount = -money;
        MetricsSender.Instance.Send(e);
    }

    private void OnSwipeFinished(PlayableDirector director)
    {
        NextCard();
    }

    // While dragging: the bars show what the choice would do.
    public void PreviewChoice(bool right)
    {
        CardData c = cards[cardIndex];
        int money = right ? c.rightMoney + c.withdraw : c.leftMoney;
        moodFill.fillAmount = (player.GetMood() + (right ? c.rightMood : c.leftMood)) / 100f;
        moneyFill.fillAmount = (player.GetMoney() + money) / (float)Budget;
        healthFill.fillAmount = (player.GetHealth() + (right ? c.rightHealth : c.leftHealth)) / 100f;
    }

    public void CancelPreview()
    {
        ShowStats();
    }

    private void ShowStats()
    {
        moodFill.fillAmount = player.GetMood() / 100f;
        moneyFill.fillAmount = player.GetMoney() / (float)Budget;
        healthFill.fillAmount = player.GetHealth() / 100f;
        moodText.text = "MOOD " + player.GetMood();
        moneyText.text = "MONEY $" + player.GetMoney();
        healthText.text = "HEALTH " + player.GetHealth();
    }

    // ---------- End of the week ----------

    private void EndWeek()
    {
        ShowPanel(reviewPanel);
        review.PlayPie(spends);
    }

    // Next button on the pie.
    public void AfterReview()
    {
        int spent = 0;
        for (int i = 0; i < spends.Count; i++) spent += spends[i].amount;

        if (spent > Budget)
        {
            ShowPanel(letGoPanel);
            review.ShowLetGo(Budget);
        }
        else
        {
            ShowReward();
        }
    }

    // Next button on the let go screen. A stat at 0 means no Shield: straight to the end.
    public void ShowReward()
    {
        if (player.HasStatAtZero())
        {
            ShowEndScreen();
            return;
        }
        ShowPanel(rewardPanel);
        peelDirector.time = 0;
        peelDirector.Evaluate(); // puts the PEEL! sticker back on
    }

    // Button on the PEEL! sticker.
    public void Peel()
    {
        peelDirector.Play();
    }

    // Next button on the reward.
    public void ShowEndScreen()
    {
        ShowPanel(endPanel);
        if (player.HasStatAtZero()) endText.text = "A stat hit 0. Which choice could you change?";
        else endText.text = "You made it to Sunday with $" + player.GetMoney() + " left.";

        MetricEvent end = NewMetric("run_end");
        end.usedShield = usedShield;
        end.itemsLetGo = review.GetItemsLetGo();
        MetricsSender.Instance.Send(end);
    }

    // ---------- Helpers ----------

    // A new metric with the fields every event shares.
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
