using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class ChatLogger : MonoBehaviour
{
    public void LogChat(string username, string userText, string assistantText)
    {
        StartCoroutine(SendToServer(username, userText, assistantText));
    }

    IEnumerator SendToServer(string username,string userText, string assistantText)
    {
        string json = JsonUtility.ToJson(new ChatData {username = username, userText = userText, assistantText = assistantText });
        UnityWebRequest req = new UnityWebRequest("https://metaquestprojectbackend.onrender.com/api/chat", "POST");
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
            Debug.LogError("Failed to log chat: " + req.error);
        else
            Debug.Log("Chat logged.");
    }

    [System.Serializable]
    public class ChatData
    {
        public string username;
        public string userText;
        public string assistantText;
    }
}
