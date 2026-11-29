// Holds the player's three stats for one What If week.
// This is a plain C# class (not a MonoBehaviour), so it is made with "new Player(...)".
public class Player
{
    private const int MaxStat = 100;

    private int mood;
    private int money;
    private int health;
    private int wantsSpent; // money spent on wants this week, used by the help card

    public Player(int startMood, int startMoney, int startHealth)
    {
        mood = startMood;
        money = startMoney;
        health = startHealth;
        wantsSpent = 0;
    }

    public int GetMood()
    {
        return mood;
    }

    public int GetMoney()
    {
        return money;
    }

    public int GetHealth()
    {
        return health;
    }

    public int GetWantsSpent()
    {
        return wantsSpent;
    }

    public void AddMood(int amount)
    {
        mood = ClampStat(mood + amount);
    }

    public void SubtractMood(int amount)
    {
        mood = ClampStat(mood - amount);
    }

    public void AddMoney(int amount)
    {
        money = money + amount;
    }

    public void SubtractMoney(int amount)
    {
        money = money - amount;
        if (money < 0)
        {
            money = 0;
        }
    }

    public void AddHealth(int amount)
    {
        health = ClampStat(health + amount);
    }

    public void SubtractHealth(int amount)
    {
        health = ClampStat(health - amount);
    }

    public void AddWantsSpent(int amount)
    {
        wantsSpent = wantsSpent + amount;
    }

    // True if any stat has run out. GameManager uses this to send the player to the help card.
    public bool HasStatAtZero()
    {
        return mood <= 0 || money <= 0 || health <= 0;
    }

    // Keeps Mood and Health between 0 and 100. Money has no top limit.
    private int ClampStat(int value)
    {
        if (value < 0)
        {
            return 0;
        }
        if (value > MaxStat)
        {
            return MaxStat;
        }
        return value;
    }
}
