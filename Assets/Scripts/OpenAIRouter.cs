using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using System;
using SimpleJSON;
public class OpenAIRouter : MonoBehaviour
{
    [Serializable]
    public class ThreadResponse { public string id; }
    [Serializable]
    public class RunResponse { public string id; public string status; }

    public IEnumerator Classify(string userQuestion, string routerAssistantId, string apiKey, Action<string> onResult)
    {
        string createThreadUrl = "https://api.openai.com/v1/threads";
        UnityWebRequest threadRequest = new UnityWebRequest(createThreadUrl, "POST");
        threadRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));
        threadRequest.downloadHandler = new DownloadHandlerBuffer();
        threadRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        threadRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        threadRequest.SetRequestHeader("Content-Type", "application/json");
        yield return threadRequest.SendWebRequest();

        if (threadRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Failed to create Thread: " + threadRequest.error);
            onResult?.Invoke("unknown");
            yield break;
        }

        string threadId = JsonUtility.FromJson<ThreadResponse>(threadRequest.downloadHandler.text).id;

        string addMessageUrl = $"https://api.openai.com/v1/threads/{threadId}/messages";
        string messageJson = $"{{\"role\":\"user\",\"content\":\"{userQuestion}\"}}";

        UnityWebRequest messageRequest = new UnityWebRequest(addMessageUrl, "POST");
        messageRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(messageJson));
        messageRequest.downloadHandler = new DownloadHandlerBuffer();
        messageRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        messageRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        messageRequest.SetRequestHeader("Content-Type", "application/json");
        yield return messageRequest.SendWebRequest();

        if (messageRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Failed to add message: " + messageRequest.error);
            onResult?.Invoke("unknown");
            yield break;
        }

        string runUrl = $"https://api.openai.com/v1/threads/{threadId}/runs";
        string runJson = $"{{\"assistant_id\":\"{routerAssistantId}\"}}";
        Debug.Log("Router Assistant Id: " + routerAssistantId);
        UnityWebRequest runRequest = new UnityWebRequest(runUrl, "POST");
        runRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(runJson));
        runRequest.downloadHandler = new DownloadHandlerBuffer();
        
        runRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        runRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        runRequest.SetRequestHeader("Content-Type", "application/json");

        yield return runRequest.SendWebRequest();

        if (runRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Failed to create Run: " + runRequest.error);
            onResult?.Invoke("unknown");
            yield break;
        }

        string runId = JsonUtility.FromJson<RunResponse>(runRequest.downloadHandler.text).id;

        string runStatusUrl = $"https://api.openai.com/v1/threads/{threadId}/runs/{runId}";
        while (true)
        {
            UnityWebRequest statusRequest = UnityWebRequest.Get(runStatusUrl);
            statusRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
            statusRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
            yield return new WaitForSeconds(1.5f);
            yield return statusRequest.SendWebRequest();

            string statusJson = statusRequest.downloadHandler.text;
            var status = JsonUtility.FromJson<RunResponse>(statusJson).status;
            if (status == "completed") break;
            if (status == "failed" || status == "cancelled" || status == "expired")
            {
                Debug.LogError("Run status failed: " + status);
                onResult?.Invoke("unknown");
                yield break;
            }
        }

        string messagesUrl = $"https://api.openai.com/v1/threads/{threadId}/messages";
        UnityWebRequest msgRequest = UnityWebRequest.Get(messagesUrl);
        msgRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        msgRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        yield return msgRequest.SendWebRequest();
        string fullText = msgRequest.downloadHandler.text;
        Debug.Log("Router Assistant 原始回复：" + fullText);
        string result = ExtractLastMessageContent(fullText);
        Debug.Log("Router Assistant 回复： " +  result);
        onResult?.Invoke(result.Trim().ToLower());
    }

    private string ExtractLastMessageContent(string json)
    {
        var root = JSON.Parse(json);
        var dataArray = root["data"];

        foreach (JSONNode item in dataArray.AsArray)
        {
            if (item["role"] == "assistant")
            {
                var contentArray = item["content"].AsArray;
                foreach (JSONNode content in contentArray)
                {
                    if (content["type"] == "text")
                    {
                        return content["text"]["value"];
                    }
                }
            }
        }

        return "unknown";
    }



}
