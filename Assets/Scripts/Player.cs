using UnityEngine;

// The player's two stats. A plain C# class, made with "new Player()".
public class Player
{
    private int mood = 50;
    private int money = 50;   // the week's budget

    public int GetMood() { return mood; }
    public int GetMoney() { return money; }

    // Use a negative number to take away, e.g. AddMoney(-5).
    public void AddMood(int amount) { mood = Mathf.Clamp(mood + amount, 0, 100); }
    public void AddMoney(int amount) { money = Mathf.Max(money + amount, 0); }

    public bool IsOut()
    {
        return mood == 0 || money == 0;
    }
}
