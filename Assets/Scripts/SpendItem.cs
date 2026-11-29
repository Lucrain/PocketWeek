// One thing the player spent money on this week, e.g. bubble tea, $4, a want.
// Plain C# class. GameManager keeps a list of these for the reflection table.
public class SpendItem
{
    private string icon;
    private int amount;
    private bool isWant;

    public SpendItem(string icon, int amount, bool isWant)
    {
        this.icon = icon;
        this.amount = amount;
        this.isWant = isWant;
    }

    public string GetIcon() { return icon; }
    public int GetAmount() { return amount; }
    public bool GetIsWant() { return isWant; }
}
