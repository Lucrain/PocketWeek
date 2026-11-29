using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// One row of the card sheet.
public struct CardData
{
    public string id, day, category, title, text, leftText, rightText, icon, itemName, onlyAfter;
    public int leftMoney, leftMood, leftHealth, rightMoney, rightMood, rightHealth, withdraw;
    public bool isWant;
}

// Loads the cards from the published Google Sheet (CSV).
// If there is no link or no internet, it uses Resources/cards.csv instead.
public class CardDeck : MonoBehaviour
{
    [SerializeField] private string sheetUrl = ""; // Google Sheet > File > Share > Publish to web > CSV

    private List<CardData> cards = new List<CardData>();

    public List<CardData> GetCards() { return cards; }

    public IEnumerator LoadCards()
    {
        string csv = "";

        if (sheetUrl != "")
        {
            UnityWebRequest request = UnityWebRequest.Get(sheetUrl);
            request.timeout = 5;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                csv = request.downloadHandler.text;
                Debug.Log("Cards loaded from the Google Sheet");
            }
            else
            {
                Debug.LogWarning("Google Sheet failed, using the local CSV: " + request.error);
            }
        }

        if (csv == "")
        {
            csv = Resources.Load<TextAsset>("cards").text;
        }

        // One line per card, skip the header. Card text must not contain commas.
        cards.Clear();
        string[] lines = csv.Split('\n');
        for (int i = 1; i < lines.Length; i++)
        {
            string[] c = lines[i].Trim().Split(',');
            if (c.Length < 18) continue;

            CardData card = new CardData();
            card.id = c[0];
            card.day = c[1];
            card.category = c[2];
            card.title = c[3];
            card.text = c[4];
            card.leftText = c[5];
            card.rightText = c[6];
            card.leftMoney = int.Parse(c[7]);
            card.leftMood = int.Parse(c[8]);
            card.leftHealth = int.Parse(c[9]);
            card.rightMoney = int.Parse(c[10]);
            card.rightMood = int.Parse(c[11]);
            card.rightHealth = int.Parse(c[12]);
            card.isWant = c[13] == "yes";
            card.icon = c[14];
            card.itemName = c[15];
            card.withdraw = int.Parse(c[16]);
            card.onlyAfter = c[17];
            cards.Add(card);
        }
    }
}
