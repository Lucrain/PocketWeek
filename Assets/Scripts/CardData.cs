// One row of the card sheet (cards.csv or the Google Sheet).
// Plain C# class: it only stores data, it does not show anything on screen.
public class CardData
{
    // The 7 spending categories, the same ones the real-life app uses.
    public static readonly string[] Categories =
    {
        "Food & Drinks", "Transport", "Phone & Bills", "Entertainment", "School & CCA", "Health", "Savings"
    };

    private string id;
    private string day;
    private string category;
    private string type;      // "choice", "deficit" or "help"
    private string text;
    private string leftText;
    private string rightText;
    private int leftMoney;
    private int leftMood;
    private int leftHealth;
    private int rightMoney;
    private int rightMood;
    private int rightHealth;
    private bool isWant;
    private string trigger;   // empty, "LowHealth", "LowMoney", "StatAtZero" or "After:cardId:L/R"
    private int chance;       // 0 to 100, how likely the card is to show when its trigger is met
    private string followUp;  // id of the card that comes next (for the full game)
    private string icon;      // item sticker name, e.g. "tea" uses the sprite Item_tea
    private int withdraw;     // money taken from savings with a Streak Shield (right choice only)
    private string title;     // big heading on the card, e.g. "BIRTHDAY KBBQ"
    private string itemName;  // short name on the let go screen, e.g. "KBBQ dinner"

    // Builds a card from one line of the CSV, already split into columns.
    // The column order must match the header row of cards.csv.
    public CardData(string[] columns)
    {
        id = columns[0];
        day = columns[1];
        category = columns[2];
        type = columns[3];
        text = columns[4];
        leftText = columns[5];
        rightText = columns[6];
        leftMoney = ReadNumber(columns[7], 0);
        leftMood = ReadNumber(columns[8], 0);
        leftHealth = ReadNumber(columns[9], 0);
        rightMoney = ReadNumber(columns[10], 0);
        rightMood = ReadNumber(columns[11], 0);
        rightHealth = ReadNumber(columns[12], 0);
        isWant = columns[13] == "yes";
        trigger = columns[14];
        chance = ReadNumber(columns[15], 100);
        followUp = columns[16];
        icon = columns[17];
        withdraw = ReadNumber(columns[18], 0);
        title = columns[19];
        itemName = columns[20];
    }

    public string GetId() { return id; }
    public string GetDay() { return day; }
    public string GetCategory() { return category; }
    public string GetCardType() { return type; }
    public string GetText() { return text; }
    public bool GetIsWant() { return isWant; }
    public string GetTrigger() { return trigger; }
    public int GetChance() { return chance; }
    public string GetFollowUp() { return followUp; }
    public string GetIcon() { return icon; }
    public string GetTitle() { return title; }
    public string GetItemName() { return itemName; }

    // Only the right choice can use a Streak Shield, so the left choice never withdraws.
    public int GetWithdraw(bool pickedRight)
    {
        if (pickedRight) { return withdraw; }
        return 0;
    }

    // pickedRight is true for a right swipe, false for a left swipe.
    public string GetChoiceText(bool pickedRight)
    {
        if (pickedRight) { return rightText; }
        return leftText;
    }

    public int GetMoneyChange(bool pickedRight)
    {
        if (pickedRight) { return rightMoney; }
        return leftMoney;
    }

    public int GetMoodChange(bool pickedRight)
    {
        if (pickedRight) { return rightMood; }
        return leftMood;
    }

    public int GetHealthChange(bool pickedRight)
    {
        if (pickedRight) { return rightHealth; }
        return leftHealth;
    }

    // Turns a CSV cell into a number. An empty or bad cell gives the default value.
    private int ReadNumber(string cell, int defaultValue)
    {
        int number;
        if (int.TryParse(cell, out number))
        {
            return number;
        }
        return defaultValue;
    }
}
