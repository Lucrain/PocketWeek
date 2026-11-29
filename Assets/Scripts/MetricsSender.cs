using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// Sends one SwipeRecord to AWS (API Gateway > Lambda > DynamoDB) after each swipe.
// If the send fails, the game keeps going. A failed record is only logged.
public class MetricsSender : MonoBehaviour
{
    // Singleton: one MetricsSender for the whole game, reached with MetricsSender.Instance.
    public static MetricsSender Instance;

    // TODO: paste the API Gateway invoke URL here in the Inspector, e.g. https://xxxx.execute-api.ap-southeast-1.amazonaws.com/swipe
    [SerializeField] private string endpointUrl = "";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void Send(SwipeRecord record)
    {
        string json = JsonUtility.ToJson(record);

        if (endpointUrl == "")
        {
            Debug.Log("MetricsSender (no endpoint yet): " + json);
            return;
        }

        StartCoroutine(Post(json));
    }

    private IEnumerator Post(string json)
    {
        UnityWebRequest request = new UnityWebRequest(endpointUrl, "POST");
        byte[] body = System.Text.Encoding.UTF8.GetBytes(json);
        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 5;

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning("MetricsSender: send failed (" + request.error + "). The game carries on.");
        }
        request.Dispose();
    }
}
