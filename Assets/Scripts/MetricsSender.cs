using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// One event sent to AWS. JsonUtility needs public fields.
[System.Serializable]
public class MetricEvent
{
    public string playerId;    // same for this computer every time (saved in PlayerPrefs)
    public string runId;       // new for every week played
    public string eventType;   // "run_start", "choice" or "run_end"
    public bool isRetry;       // run_start: is this a Try again?
    public string cardId;      // choice: which card
    public string choice;      // choice: "left" or "right"
    public string category;    // choice: e.g. "Food & Drinks", or "" if nothing was spent
    public int amount;         // choice: money spent
    public bool askedHelp;     // run_end
    public bool usedShield;    // run_end
    public int itemsLetGo;     // run_end
}

// Sends each MetricEvent to AWS (API Gateway > Lambda > DynamoDB).
// If the send fails, the game keeps going.
public class MetricsSender : MonoBehaviour
{
    public static MetricsSender Instance;

    public string endpointUrl = ""; // the API Gateway URL

    private string playerId;

    private void Awake()
    {
        Instance = this;

        // Make an anonymous player id once and keep it on this computer.
        playerId = PlayerPrefs.GetString("playerId", "");
        if (playerId == "")
        {
            playerId = System.Guid.NewGuid().ToString();
            PlayerPrefs.SetString("playerId", playerId);
        }
    }

    public void Send(MetricEvent e)
    {
        e.playerId = playerId;
        string json = JsonUtility.ToJson(e);
        Debug.Log("Metric: " + json);
        if (endpointUrl != "")
        {
            StartCoroutine(Post(json));
        }
    }

    private IEnumerator Post(string json)
    {
        UnityWebRequest request = UnityWebRequest.Post(endpointUrl, json, "application/json");
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning("Metric not sent: " + request.error);
        }
    }
}
