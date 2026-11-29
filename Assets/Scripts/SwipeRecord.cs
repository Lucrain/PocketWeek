// The data sent to AWS after each swipe. One record = one row in DynamoDB.
// [System.Serializable] lets JsonUtility turn it into JSON text.
// The fields are public only because JsonUtility needs them to be.
[System.Serializable]
public class SwipeRecord
{
    public string sessionId;
    public string cardId;
    public string category;
    public bool isWant;
    public string choice;       // "left" or "right"
    public int amount;          // money change from this swipe
    public int money;           // stats after the swipe
    public int mood;
    public int health;
    public int wantsSpent;
    public bool askedForHelp;
    public bool usedShield;     // took money from savings with a Streak Shield
    public float decisionTime;  // seconds from the card showing to the swipe
    public int runNumber;
    public bool isEnd;
}
