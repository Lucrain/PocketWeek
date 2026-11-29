using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// Loads the cards. First it tries the published Google Sheet CSV.
// If that fails (no Wi-Fi, no link yet), it uses Resources/cards.csv instead.
public class CardDeck : MonoBehaviour
{
    // Google Sheet: File > Share > Publish to web > CSV, then paste the link here in the Inspector.
    [SerializeField] private string sheetUrl = "";
    [SerializeField] private float timeoutSeconds = 5f;

    private List<CardData> cards = new List<CardData>();

    public int GetCount()
    {
        return cards.Count;
    }

    public CardData GetCard(int index)
    {
        return cards[index];
    }

    // Returns the position of the first card with this type, or -1 if there is none.
    public int FindIndexOfType(string cardType)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].GetCardType() == cardType)
            {
                return i;
            }
        }
        return -1;
    }

    // GameManager runs this with "yield return", so it waits until the cards are ready.
    public IEnumerator LoadCards()
    {
        string csvText = "";

        if (sheetUrl != "")
        {
            UnityWebRequest request = UnityWebRequest.Get(sheetUrl);
            request.timeout = (int)timeoutSeconds;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                csvText = request.downloadHandler.text;
                Debug.Log("CardDeck: loaded cards from the Google Sheet.");
            }
            else
            {
                Debug.LogWarning("CardDeck: Google Sheet failed (" + request.error + "), using the local CSV.");
            }
            request.Dispose();
        }

        if (csvText == "")
        {
            TextAsset localFile = Resources.Load<TextAsset>("cards");
            csvText = localFile.text;
            Debug.Log("CardDeck: loaded cards from Resources/cards.csv.");
        }

        ReadCsv(csvText);
    }

    // Splits the CSV into lines, then each line into columns, and makes one CardData per line.
    // Card text must not contain commas, because a comma starts a new column.
    private void ReadCsv(string csvText)
    {
        cards.Clear();
        string[] lines = csvText.Split('\n');

        // Start at 1 to skip the header row.
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line == "")
            {
                continue;
            }

            string[] columns = line.Split(',');
            if (columns.Length < 18)
            {
                Debug.LogWarning("CardDeck: line " + i + " has too few columns, skipped.");
                continue;
            }

            cards.Add(new CardData(columns));
        }

        Debug.Log("CardDeck: " + cards.Count + " cards ready.");
    }
}
