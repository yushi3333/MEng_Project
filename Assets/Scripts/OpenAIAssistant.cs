using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using System;
using System.Collections.Generic;
using SimpleJSON;

public class OpenAIAssistant : MonoBehaviour
{
    [Serializable]
    public class ThreadResponse { public string id; }
    [Serializable]
    public class RunResponse { public string id; public string status; }

    public IEnumerator CreateThread(string apikey, Action<string> onCreated)
    {
        string createThreadUrl = "https://api.openai.com/v1/threads";
        UnityWebRequest threadRequest = new UnityWebRequest(createThreadUrl, "POST");
        
        threadRequest.SetRequestHeader("Authorization", $"Bearer {apikey}");

        threadRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        threadRequest.downloadHandler = new DownloadHandlerBuffer();
        threadRequest.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{}"));
        threadRequest.SetRequestHeader("Content-Type", "application/json");

        yield return threadRequest.SendWebRequest();

        if (threadRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("create thread failed: " + threadRequest.error);
            onCreated?.Invoke(null);
            yield break;
        }

        var threadId = JsonUtility.FromJson<ThreadResponse>(threadRequest.downloadHandler.text).id;
        onCreated?.Invoke(threadId);

    }
    public IEnumerator AskInThread(string threadId, string userQuestion, string assistantId, string apiKey, Action<string> onReply)
    {
        // Step 1: 添加用户消息
        string messageUrl = $"https://api.openai.com/v1/threads/{threadId}/messages";
        string messageJson = $"{{\"role\":\"user\",\"content\":\"{userQuestion}\"}}";

        UnityWebRequest messageRequest = new UnityWebRequest(messageUrl, "POST");
        messageRequest.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(messageJson));
        messageRequest.downloadHandler = new DownloadHandlerBuffer();
        messageRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        messageRequest.SetRequestHeader("Content-Type", "application/json");
        messageRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        yield return messageRequest.SendWebRequest();

        if (messageRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("添加消息失败: " + messageRequest.error);
            onReply?.Invoke("Error: Message sending failed.");
            yield break;
        }

        // Step 2: Create run
        string runUrl = $"https://api.openai.com/v1/threads/{threadId}/runs";
        string runJson = $"{{\"assistant_id\":\"{assistantId}\"}}";

        UnityWebRequest runRequest = new UnityWebRequest(runUrl, "POST");
        runRequest.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(runJson));
        runRequest.downloadHandler = new DownloadHandlerBuffer();
        runRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        runRequest.SetRequestHeader("Content-Type", "application/json");
        runRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        yield return runRequest.SendWebRequest();

        if (runRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("创建 run 失败: " + runRequest.error);
            onReply?.Invoke("Error: Assistant run failed.");
            yield break;
        }

        string runId = JsonUtility.FromJson<RunResponse>(runRequest.downloadHandler.text).id;

        // Step 3: Wait for run to complete
        string runStatusUrl = $"https://api.openai.com/v1/threads/{threadId}/runs/{runId}";
        while (true)
        {
            yield return new WaitForSeconds(1.5f);
            UnityWebRequest statusRequest = UnityWebRequest.Get(runStatusUrl);
            statusRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
            statusRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");

            yield return statusRequest.SendWebRequest();

            if (statusRequest.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("获取运行状态失败: " + statusRequest.error);
                onReply?.Invoke("Error: Failed to get run status.");
                yield break;
            }

            var statusJson = statusRequest.downloadHandler.text;
            var status = JsonUtility.FromJson<RunResponse>(statusJson).status;

            if (status == "completed") break;
            if (status == "failed" || status == "cancelled" || status == "expired")
            {
                Debug.LogError("Assistant 执行失败: " + status);
                onReply?.Invoke("Error: Assistant execution failed.");
                yield break;
            }
        }

        // Step 4: Get Assistant reply
        string messageFetchUrl = $"https://api.openai.com/v1/threads/{threadId}/messages";
        UnityWebRequest fetchRequest = UnityWebRequest.Get(messageFetchUrl);
        fetchRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        fetchRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        yield return fetchRequest.SendWebRequest();

        string fullJson = fetchRequest.downloadHandler.text;
        string reply = ExtractLastMessageContent(fullJson);
        onReply?.Invoke(reply);
    }


    public IEnumerator Ask(string userQuestion, string assistantId, string apiKey, Action<string> onReply)
    {
        // Step 1: Create thread
        string createThreadUrl = "https://api.openai.com/v1/threads";
        UnityWebRequest threadRequest = new UnityWebRequest(createThreadUrl, "POST");
        threadRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        threadRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");

        threadRequest.downloadHandler = new DownloadHandlerBuffer();
        threadRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));
        threadRequest.SetRequestHeader("Content-Type", "application/json");
        yield return threadRequest.SendWebRequest();

        if (threadRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("创建 thread 失败: " + threadRequest.error);
            onReply?.Invoke("Error: Unable to start conversation.");
            yield break;
        }

        string threadId = JsonUtility.FromJson<ThreadResponse>(threadRequest.downloadHandler.text).id;

        // Step 2: Add user message
        string messageUrl = $"https://api.openai.com/v1/threads/{threadId}/messages";
        string messageJson = $"{{\"role\":\"user\",\"content\":\"{userQuestion}\"}}";

        UnityWebRequest messageRequest = new UnityWebRequest(messageUrl, "POST");
        messageRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(messageJson));
        messageRequest.downloadHandler = new DownloadHandlerBuffer();
        messageRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        messageRequest.SetRequestHeader("Content-Type", "application/json");
        messageRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");  
        yield return messageRequest.SendWebRequest();

        if (messageRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("添加消息失败: " + messageRequest.error);
            Debug.Log("OpenAI原始响应: " + messageRequest.downloadHandler.text);
            onReply?.Invoke("Error: Message sending failed.");
            yield break;
        }


        // Step 3: 创建 run
        string runUrl = $"https://api.openai.com/v1/threads/{threadId}/runs";
        string runJson = $"{{\"assistant_id\":\"{assistantId}\"}}";

        // 构造请求，设置为 POST
        UnityWebRequest runRequest = new UnityWebRequest(runUrl, "POST");

        // 设置上传的 JSON 数据
        runRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(runJson));
        runRequest.downloadHandler = new DownloadHandlerBuffer();

        // Add request headers
        runRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        runRequest.SetRequestHeader("Content-Type", "application/json");
        runRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");

        // Send request
        yield return runRequest.SendWebRequest();

        if (runRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("创建 run 失败: " + runRequest.error);
            onReply?.Invoke("Error: Assistant run failed.");
            yield break;
        }

        string runId = JsonUtility.FromJson<RunResponse>(runRequest.downloadHandler.text).id;

        string runStatusUrl = $"https://api.openai.com/v1/threads/{threadId}/runs/{runId}";
        Debug.Log("runStatusUrl: " + runStatusUrl);
        while (true)
        {
            yield return new WaitForSeconds(1.5f);

            UnityWebRequest statusRequest = UnityWebRequest.Get(runStatusUrl);
            statusRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");

            statusRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");

            yield return statusRequest.SendWebRequest();

            if (statusRequest.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("获取运行状态失败: " + statusRequest.error);
                onReply?.Invoke("Error: Failed to get run status.");
                yield break;
            }

            var statusJson = statusRequest.downloadHandler.text;
            var root = JSON.Parse(statusJson);
            string status = root["status"];
            Debug.Log("当前 Assistant status: " + status);

            if (status == "completed") break;
            if (status == "failed" || status == "cancelled" || status == "expired")
            {
                Debug.LogError("Assistant run 执行失败: " + status);
                onReply?.Invoke("Error: Assistant execution failed.");
                yield break;
            }
        }

        // Step 5: Get reply content
        string messageFetchUrl = $"https://api.openai.com/v1/threads/{threadId}/messages";
        UnityWebRequest fetchRequest = UnityWebRequest.Get(messageFetchUrl);
        fetchRequest.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        fetchRequest.SetRequestHeader("OpenAI-Beta", "assistants=v2");
        yield return fetchRequest.SendWebRequest();
        if (fetchRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("获取消息失败: " + fetchRequest.error);
            onReply?.Invoke("Error: Failed to fetch messages.");
            yield break;
        }

        string fullJson = fetchRequest.downloadHandler.text;
        Debug.Log("Assistant response JSON format: " + fullJson);
        

        string reply = ExtractLastMessageContent(fullJson);
        Debug.Log("Assistant reply: " + reply);
        onReply?.Invoke(reply);
    }

    private string ExtractLastMessageContent(string json)
    {
        try
        {
            var root = JSON.Parse(json);
            var dataArray = root["data"].AsArray;

            foreach (JSONNode item in dataArray)
            {
                if (item["role"] == "assistant")
                {
                    var contentArray = item["content"].AsArray;
                    foreach (JSONNode content in contentArray)
                    {
                        string type = content["type"];
                        if (type == "text")
                        {
                            var textNode = content["text"];
                            if (textNode != null && textNode.HasKey("value"))
                            {
                                return textNode["value"];
                            }
                        }
                        else
                        {
                            Debug.LogWarning("⚠Assistant returned type is not text, but: " + type);
                        }
                    }
                }
            }

            Debug.LogWarning("⚠Assistant 回复未找到 text 内容，原始 JSON：\n" + json);
        }
        catch (Exception ex)
        {
            Debug.LogError("🟥 解析 Assistant 回复失败: " + ex.Message + "\n原始 JSON：\n" + json);
        }

        return "Assistant didn't return text content.";
    }

}
