using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// One card. Same columns as the Google Sheet.
// cardType: 0 = event card (any swipe continues), 1 = choice card.
// Right swipe = true choice, left swipe = false choice.
[System.Serializable]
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
    public string leftText;
    public int leftMood;
    public int leftMoney;
    public string rightItem;   // what you bought, shown on the let go screen
    public string leftItem;
}

// JsonUtility can't read a list on its own, so the cards sit inside this class.
[System.Serializable]
public class CardList
{
    public CardData[] cards;
}

// Holds the cards and decides which card comes next.
public class CardDeck : MonoBehaviour
{
    // The Google Sheet as CSV. Change a mood or money number there and press Play.
    [SerializeField] private string sheetUrl = "https://docs.google.com/spreadsheets/d/1NLg818hQQd9OpDek1-K8_-wDftCvfEkDKnMUrbj2CNk/export?format=csv";

    private CardData[] cards;

    // 1. Read the cards from Resources/cards.json straight away, so the game never waits.
    // 2. Download the Google Sheet in the background and use its mood and money numbers.
    private void Awake()
    {
        TextAsset file = Resources.Load<TextAsset>("cards");
        if (file == null)
        {
            Debug.LogError("Resources/cards.json is missing");
            return;
        }
        cards = JsonUtility.FromJson<CardList>(file.text).cards;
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
                Debug.LogWarning("Google Sheet not reached, using cards.json only: " + request.error);
                yield break;
            }

            // Sheet columns: cardID, cardName, cardType, cardDescription, cardChoiceT, statMood, statMoney, cardChoiceF, statMood, statMoney
            // (keep commas out of the description, or the columns shift)
            string[] lines = request.downloadHandler.text.Split('\n');
            for (int i = 2; i < lines.Length; i++)   // skip the 2 header rows
            {
                string[] cell = lines[i].Trim().Split(',');
                int id;
                if (cell.Length < 10 || !int.TryParse(cell[0], out id)) continue;

                CardData card = GetCard(id);
                if (card == null) continue;
                int.TryParse(cell[5], out card.rightMood);
                int.TryParse(cell[6], out card.rightMoney);
                int.TryParse(cell[8], out card.leftMood);
                int.TryParse(cell[9], out card.leftMoney);
                Debug.Log("Google Sheet updated card " + id);
            }
        }
    }

    public CardData GetCard(int id)
    {
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i].cardID == id) return cards[i];
        }
        return null;
    }

    // The scripted school day. right = true when the player swiped right.
    public int GetNextCardID(int id, bool right)
    {
        // Morning and recess: everyone gets these in order.
        if (id == 200) return 201;
        else if (id == 201) return 202;
        else if (id == 202) return 203;
        else if (id == 203) return 204;

        // After school: McDonald's with friends, or go home.
        else if (id == 204 && right) return 210;
        else if (id == 204 && !right) return 220;

        // Branch 1: McDonald's > arcade > bubble tea
        else if (id == 210) return 211;
        else if (id == 211) return 299;

        // Branch 2: home > fever > (home meds: got worse) > clinic
        else if (id == 220) return 221;
        else if (id == 221 && right) return 223;
        else if (id == 221 && !right) return 222;
        else if (id == 222) return 223;
        else if (id == 223) return 299;

        return -1; // -1 = the day is over
    }
}
