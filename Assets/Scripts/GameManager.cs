using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

// Runs one What If week: title > 7 cards > end screen.
// It owns the Player, asks CardDeck for cards, and tells MetricsSender about each swipe.
public class GameManager : MonoBehaviour
{
    // Singleton: one GameManager for the whole game, reached with GameManager.Instance.
    public static GameManager Instance;

    private const int StartMood = 70;
    private const int StartMoney = 50;
    private const int StartHealth = 60;
    private const int HelpBonus = 30;        // money from the teacher if wants stayed low
    private const int HelpWantsLimit = 10;   // wants spent must be this or less to get the bonus

    [Header("Parts")]
    [SerializeField] private CardDeck deck;
    [SerializeField] private Card cardView;

    [Header("Panels")]
    [SerializeField] private GameObject titlePanel;
    [SerializeField] private GameObject gamePanel;
    [SerializeField] private GameObject reviewPanel;
    [SerializeField] private GameObject letGoPanel;
    [SerializeField] private GameObject rewardPanel;
    [SerializeField] private GameObject endPanel;

    [Header("UI")]
    [SerializeField] private StatBars statBars;
    [SerializeField] private WeekReview weekReview;
    [SerializeField] private LetGo letGo;
    [SerializeField] private PeelReward peelReward;
    [SerializeField] private TMP_Text endText;

    [Header("Animation")]
    [SerializeField] private PlayableDirector swipeDirector;    // plays the swipe Timelines
    [SerializeField] private PlayableAsset swipeLeftTimeline;
    [SerializeField] private PlayableAsset swipeRightTimeline;
    [SerializeField] private CinemachineImpulseSource screenShake;

    private Player player;
    private bool cardsLoaded;
    private int cardIndex;
    private float cardShownTime;
    private string sessionId;
    private int runNumber;
    private bool askedForHelp;
    private bool usedShield;           // true once the player used a Streak Shield this week
    private string helpMessage;
    private bool pendingRight;         // the choice waiting for the swipe Timeline's Signal
    private float pendingDecisionTime;
    private List<string> choicesMade = new List<string>();                         // e.g. "sick:L"
    private Dictionary<string, int> spendByCategory = new Dictionary<string, int>(); // for the week review pie
    private List<SpendItem> spends = new List<SpendItem>();                          // for the let go screen

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // When a swipe Timeline finishes, show the next card.
        swipeDirector.stopped += OnSwipeFinished;
    }

    private void Start()
    {
        // A short random id so the dashboard can group the swipes of one player.
        sessionId = System.Guid.NewGuid().ToString().Substring(0, 4);
        runNumber = 0;
        ShowPanel(titlePanel);
    }

    // Called by the Start button on the title panel.
    public void StartWeek()
    {
        StartCoroutine(BeginWeek());
    }

    // Called by the Try again button on the end panel.
    public void TryAgain()
    {
        StartCoroutine(BeginWeek());
    }

    private IEnumerator BeginWeek()
    {
        if (!cardsLoaded)
        {
            yield return deck.LoadCards();
            cardsLoaded = true;
        }

        player = new Player(StartMood, StartMoney, StartHealth);
        runNumber = runNumber + 1;
        cardIndex = -1;
        askedForHelp = false;
        usedShield = false;
        helpMessage = "";
        choicesMade.Clear();
        spendByCategory.Clear();
        spends.Clear();

        ShowPanel(gamePanel);
        statBars.ShowStats(player);
        ShowNextCard();
    }

    private void ShowNextCard()
    {
        cardIndex = cardIndex + 1;

        // Skip cards whose trigger is not met, e.g. "Got worse" only follows home meds.
        while (cardIndex < deck.GetCount() && !ShouldShowCard(deck.GetCard(cardIndex)))
        {
            cardIndex = cardIndex + 1;
        }

        if (cardIndex >= deck.GetCount())
        {
            EndWeek();
            return;
        }

        CardData card = deck.GetCard(cardIndex);
        cardView.Show(card);
        cardShownTime = Time.time;

        // A deficit card ("Got worse") lands with a screen shake.
        if (card.GetCardType() == "deficit")
        {
            screenShake.GenerateImpulse();
        }
    }

    // Called by Card when the player picks left or right.
    // It plays the swipe Timeline. The Timeline's Signal then calls ApplyPendingChoice.
    public void OnCardChosen(bool pickedRight)
    {
        pendingRight = pickedRight;
        pendingDecisionTime = Time.time - cardShownTime;

        if (pickedRight)
        {
            swipeDirector.playableAsset = swipeRightTimeline;
        }
        else
        {
            swipeDirector.playableAsset = swipeLeftTimeline;
        }
        swipeDirector.Play();
    }

    // Called by the "ApplyChoice" Signal on the swipe Timelines (set up in the Signal Receiver).
    public void ApplyPendingChoice()
    {
        CardData card = deck.GetCard(cardIndex);

        int moneyChange = ApplyChoice(card, pendingRight);
        statBars.ShowStats(player);

        string side = "L";
        if (pendingRight)
        {
            side = "R";
        }
        choicesMade.Add(card.GetId() + ":" + side);

        SendSwipe(card, pendingRight, moneyChange, pendingDecisionTime);

        // If a stat hits 0, jump straight to the help card (unless this was the help card).
        if (player.HasStatAtZero() && card.GetCardType() != "help")
        {
            int helpIndex = deck.FindIndexOfType("help");
            if (helpIndex != -1)
            {
                cardIndex = helpIndex - 1; // ShowNextCard adds 1
            }
        }
    }

    // The swipe Timeline has finished, so the card is off screen.
    private void OnSwipeFinished(PlayableDirector director)
    {
        ShowNextCard();
    }

    // Changes the player's stats for this choice. Returns the money change, for the metrics.
    private int ApplyChoice(CardData card, bool pickedRight)
    {
        int moneyChange = WorkOutMoneyChange(card, pickedRight);

        // The help card: the teacher helps in a way that fits how the week went.
        if (card.GetCardType() == "help" && pickedRight)
        {
            askedForHelp = true;
            if (moneyChange > 0)
            {
                helpMessage = "Your teacher helps with $" + HelpBonus + ".";
            }
            else
            {
                helpMessage = "Let's plan your budget together.";
            }
        }

        // A Streak Shield takes money out of savings first, so the player can pay.
        int withdraw = card.GetWithdraw(pickedRight);
        if (withdraw > 0)
        {
            player.AddMoney(withdraw);
            usedShield = true;
        }

        if (moneyChange > 0)
        {
            player.AddMoney(moneyChange);
        }
        else if (moneyChange < 0)
        {
            int spent = -moneyChange;
            player.SubtractMoney(spent);
            AddCategorySpend(card.GetCategory(), spent);
            spends.Add(new SpendItem(card.GetItemName(), card.GetIcon(), spent, card.GetCategory(), card.GetIsWant()));
            if (card.GetIsWant())
            {
                player.AddWantsSpent(spent);
            }
        }
        else if (pickedRight && card.GetItemName() != "")
        {
            // A free item (like the FAS lunch) still shows on the let go screen as FREE.
            spends.Add(new SpendItem(card.GetItemName(), card.GetIcon(), 0, card.GetCategory(), card.GetIsWant()));
        }

        int moodChange = card.GetMoodChange(pickedRight);
        if (moodChange > 0)
        {
            player.AddMood(moodChange);
        }
        else if (moodChange < 0)
        {
            player.SubtractMood(-moodChange);
        }

        int healthChange = card.GetHealthChange(pickedRight);
        if (healthChange > 0)
        {
            player.AddHealth(healthChange);
        }
        else if (healthChange < 0)
        {
            player.SubtractHealth(-healthChange);
        }

        return moneyChange;
    }

    // The money a choice gives or costs. Only the help card is special:
    // the teacher gives $30 if wants stayed low, otherwise no money (a budget plan instead).
    private int WorkOutMoneyChange(CardData card, bool pickedRight)
    {
        if (card.GetCardType() == "help" && pickedRight)
        {
            if (player.GetWantsSpent() <= HelpWantsLimit)
            {
                return HelpBonus;
            }
            return 0;
        }
        return card.GetMoneyChange(pickedRight);
    }

    // Called by Card while it is dragged far enough to one side.
    public void PreviewChoice(bool pickedRight)
    {
        CardData card = deck.GetCard(cardIndex);
        int moodChange = card.GetMoodChange(pickedRight);
        int moneyChange = WorkOutMoneyChange(card, pickedRight) + card.GetWithdraw(pickedRight);
        int healthChange = card.GetHealthChange(pickedRight);
        statBars.ShowPreview(player, moodChange, moneyChange, healthChange);
    }

    // Called by Card when it goes back to the middle.
    public void CancelPreview()
    {
        statBars.ShowStats(player);
    }

    // Checks the card's Trigger and Chance columns.
    private bool ShouldShowCard(CardData card)
    {
        string trigger = card.GetTrigger();
        bool triggerMet;

        if (trigger == "")
        {
            triggerMet = true;
        }
        else if (trigger == "LowHealth")
        {
            triggerMet = player.GetHealth() < 40;
        }
        else if (trigger == "LowMoney")
        {
            triggerMet = player.GetMoney() < 15;
        }
        else if (trigger == "StatAtZero")
        {
            // The help card: only shows when a stat runs out.
            triggerMet = player.HasStatAtZero();
        }
        else if (trigger.StartsWith("After:"))
        {
            // "After:sick:L" means: only if the player chose left on the "sick" card.
            string neededChoice = trigger.Substring("After:".Length);
            triggerMet = choicesMade.Contains(neededChoice);
        }
        else
        {
            Debug.LogWarning("GameManager: unknown trigger " + trigger);
            triggerMet = true;
        }

        if (!triggerMet)
        {
            return false;
        }

        // Chance is 0 to 100. The demo sheet uses 100, so the card always shows.
        return Random.Range(0, 100) < card.GetChance();
    }

    private void EndWeek()
    {
        cardView.Hide();

        // One last record so the dashboard knows the week is over.
        SwipeRecord record = MakeRecord();
        record.cardId = "end";
        record.isEnd = true;
        MetricsSender.Instance.Send(record);

        // The end screens in order: week review > let go (only if over budget) > peel reward > end.
        ShowPanel(reviewPanel);
        weekReview.Play(spendByCategory);
    }

    // Called by the Next button on the review panel.
    public void AfterReview()
    {
        int totalSpent = 0;
        for (int i = 0; i < spends.Count; i++)
        {
            totalSpent = totalSpent + spends[i].GetAmount();
        }

        if (totalSpent > StartMoney)
        {
            ShowPanel(letGoPanel);
            letGo.Show(spends, StartMoney);
        }
        else
        {
            ShowReward();
        }
    }

    // Called by AfterReview, or by the Next button on the let go panel.
    public void ShowReward()
    {
        ShowPanel(rewardPanel);
        peelReward.Show();
    }

    // Called by the Next button on the reward panel.
    public void ShowEndScreen()
    {
        ShowPanel(endPanel);

        bool finishedWeek = !player.HasStatAtZero();
        if (finishedWeek)
        {
            endText.text = "You made it to Sunday with $" + player.GetMoney() + " left.\n" + helpMessage;
        }
        else
        {
            endText.text = "A stat hit 0. Which choice could you change?\n" + helpMessage;
        }
    }

    private void SendSwipe(CardData card, bool pickedRight, int moneyChange, float decisionTime)
    {
        SwipeRecord record = MakeRecord();
        record.cardId = card.GetId();
        record.category = card.GetCategory();
        record.isWant = card.GetIsWant();
        record.amount = moneyChange;
        record.decisionTime = decisionTime;
        if (pickedRight)
        {
            record.choice = "right";
        }
        else
        {
            record.choice = "left";
        }
        MetricsSender.Instance.Send(record);
    }

    // Fills in the fields every record shares.
    private SwipeRecord MakeRecord()
    {
        SwipeRecord record = new SwipeRecord();
        record.sessionId = sessionId;
        record.runNumber = runNumber;
        record.money = player.GetMoney();
        record.mood = player.GetMood();
        record.health = player.GetHealth();
        record.wantsSpent = player.GetWantsSpent();
        record.askedForHelp = askedForHelp;
        record.usedShield = usedShield;
        return record;
    }

    private void AddCategorySpend(string category, int amount)
    {
        if (spendByCategory.ContainsKey(category))
        {
            spendByCategory[category] = spendByCategory[category] + amount;
        }
        else
        {
            spendByCategory[category] = amount;
        }
    }

    // Turns on one panel and turns off the others.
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
