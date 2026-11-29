using UnityEngine;

// The player's stats for one week. A plain C# class, made with "new Player()".
public class Player
{
    private int mood = 70;
    private int money = 50;
    private int health = 60;

    public int GetMood() { return mood; }
    public int GetMoney() { return money; }
    public int GetHealth() { return health; }

    // Use a negative number to take away, e.g. AddMoney(-25).
    public void AddMood(int amount) { mood = Mathf.Clamp(mood + amount, 0, 100); }
    public void AddMoney(int amount) { money = Mathf.Max(money + amount, 0); }
    public void AddHealth(int amount) { health = Mathf.Clamp(health + amount, 0, 100); }

    public bool HasStatAtZero()
    {
        return mood == 0 || money == 0 || health == 0;
    }
}
