using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// One card: one row of the card sheet.
// cardType: 0 = event card (any swipe continues), 1 = choice card.
// Right swipe = the "right" columns, left swipe = the "left" columns.
public class CardData
{
    public int cardID;
    public string cardName;
    public int cardType;
    public string time;
    public string category;
    public string icon;
    public string cardDescription;

    public string rightText;
    public int rightMood;
    public int rightMoney;
    public string rightItem;   // what you bought, shown on the let go screen
    public int nextIfRight;    // the card that comes next, -1 = end of the day

    public string leftText;
    public int leftMood;
    public int leftMoney;
    public string leftItem;
    public int nextIfLeft;
}

// Reads all the cards from the card sheet (CSV).
// The game starts with the copy in Resources/cards.csv, then downloads the
// Google Sheet and uses that instead, so the sheet can change the game without a new build.
public class CardDeck : MonoBehaviour
{
    [SerializeField] private string sheetUrl = "https://docs.google.com/spreadsheets/d/1zb0WFn_H2a1lsjG6ll-NcnVUmiPPcVrlAAYT9hytmik/export?format=csv";

    private List<CardData> cards = new List<CardData>();

    private void Awake()
    {
        TextAsset file = Resources.Load<TextAsset>("cards");
        if (file == null)
        {
            Debug.LogError("Resources/cards.csv is missing");
            return;
        }
        cards = ReadCsv(file.text);
        StartCoroutine(DownloadSheet());
    }

    private IEnumerator DownloadSheet()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(sheetUrl))
        {
            request.timeout = 5;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("Google Sheet not reached, using the local cards.csv: " + request.error);
                yield break;
            }

            List<CardData> sheetCards = ReadCsv(request.downloadHandler.text);
            if (sheetCards.Count > 0)
            {
                cards = sheetCards;
                Debug.Log("Loaded " + cards.Count + " cards from the Google Sheet");
            }
        }
    }

    // One card per line, columns in the same order as the header row.
    // Keep commas out of the text cells, or the columns shift.
    private List<CardData> ReadCsv(string csv)
    {
        List<CardData> list = new List<CardData>();
        string[] lines = csv.Split('\n');

        for (int i = 1; i < lines.Length; i++)   // line 0 is the header
        {
            string[] cell = lines[i].Trim().Split(',');
            int id;
            if (cell.Length < 17 || !int.TryParse(cell[0], out id)) continue;

            CardData card = new CardData();
            card.cardID = id;
            card.cardName = cell[1];
            card.cardType = ToInt(cell[2]);
            card.time = cell[3];
            card.category = cell[4];
            card.icon = cell[5];
            card.cardDescription = cell[6];
            card.rightText = cell[7];
            card.rightMood = ToInt(cell[8]);
            card.rightMoney = ToInt(cell[9]);
            card.rightItem = cell[10];
            card.nextIfRight = ToInt(cell[11]);
            card.leftText = cell[12];
            card.leftMood = ToInt(cell[13]);
            card.leftMoney = ToInt(cell[14]);
            card.leftItem = cell[15];
            card.nextIfLeft = ToInt(cell[16]);
            list.Add(card);
        }
        return list;
    }

    // An empty or bad cell counts as 0.
    private int ToInt(string text)
    {
        int number;
        int.TryParse(text, out number);
        return number;
    }

    // The day starts with the first row of the sheet.
    public int GetFirstCardID()
    {
        return cards[0].cardID;
    }

    public CardData GetCard(int id)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].cardID == id) return cards[i];
        }
        return null;
    }

    // The branching comes from the sheet's nextIfRight and nextIfLeft columns.
    public int GetNextCardID(int id, bool right)
    {
        CardData card = GetCard(id);
        if (card == null) return -1;
        return right ? card.nextIfRight : card.nextIfLeft;
    }
}
