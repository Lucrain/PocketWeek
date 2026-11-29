// One thing the player spent money on this week, e.g. bubble tea, $4, Food & Drinks, a want.
// Plain C# class. GameManager keeps a list of these for the "let go" screen.
public class SpendItem
{
    private string icon;
    private int amount;
    private string category;
    private bool isWant;

    public SpendItem(string icon, int amount, string category, bool isWant)
    {
        this.icon = icon;
        this.amount = amount;
        this.category = category;
        this.isWant = isWant;
    }

    public string GetIcon() { return icon; }
    public int GetAmount() { return amount; }
    public string GetCategory() { return category; }
    public bool GetIsWant() { return isWant; }
}
