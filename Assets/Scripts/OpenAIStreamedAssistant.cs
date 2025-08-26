using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using UnityEngine;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;


public class OpenAIStreamedAssistant : MonoBehaviour
{
    public string apiKey;
    public string baseURL = "https://api.openai.com/v1";
    /*
    
    public string assistantId;
    

    public async void AskStreamed(string userMessage, string classification, Action<string> onChunk, Action onComplete)
    {
        string threadId = await CreateThread();
        if (threadId == null)
        {
            Debug.LogError("Failed to create thread.");
            return;
        }

        bool messageOk = await AddUserMessage(threadId, userMessage);
        if (!messageOk)
        {
            Debug.LogError("Failed to add message.");
            return;
        }
        await RunAssistantWithStream(threadId, assistantId, apiKey, onChunk, onComplete);
    }
    public async void AskStreamed(string userMessage,  Action<string> onChunk, Action onComplete)
    {
        string threadId = await CreateThread();
        if (threadId == null)
        {
            Debug.LogError("Failed to create thread.");
            return;
        }

        bool messageOk = await AddUserMessage(threadId, userMessage);
        if (!messageOk)
        {
            Debug.LogError("Failed to add message.");
            return;
        }
        await RunAssistantWithStream(threadId, assistantId, apiKey, onChunk, onComplete);
    }

    private async Task<string> CreateThread()
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        client.DefaultRequestHeaders.Add("OpenAI-Beta", "assistants=v2");

        var response = await client.PostAsync("https://api.openai.com/v1/threads", new StringContent("{}", Encoding.UTF8, "application/json"));
        string json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Debug.LogError("Thread creation failed:\n" + json);
            return null;
        }

        var root = JsonUtility.FromJson<ThreadResponse>(json);
        return root.id;
    }

    private async Task<bool> AddUserMessage(string threadId, string content)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        client.DefaultRequestHeaders.Add("OpenAI-Beta", "assistants=v2");

        var messageJson = $"{{\"role\": \"user\", \"content\": \"{content}\"}}";
        var response = await client.PostAsync($"https://api.openai.com/v1/threads/{threadId}/messages", new StringContent(messageJson, Encoding.UTF8, "application/json"));
        return response.IsSuccessStatusCode;
    }

    private async Task RunAssistantWithStream(string threadId, string assistantId, string apiKey, Action<string> onChunk, Action onComplete)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        client.DefaultRequestHeaders.Add("OpenAI-Beta", "assistants=v2");

        var runJson = $"{{\"assistant_id\": \"{assistantId}\", \"stream\": true}}";
        var content = new StringContent(runJson, Encoding.UTF8, "application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.openai.com/v1/threads/{threadId}/runs") { Content = content };
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode)
        {
            Debug.LogError("Run request failed:\n" + await response.Content.ReadAsStringAsync());
            return;
        }

        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();

            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:")) continue;

            var jsonLine = line.Substring("data:".Length).Trim();
            Debug.Log("原始 jsonLine: " + jsonLine);

            if (jsonLine.Equals("[DONE]", StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("收到 [DONE]，完成本次 stream");
                break;
            }


            try
            {
                var chunk = ExtractTextChunk(jsonLine);
                if (!string.IsNullOrEmpty(chunk))
                    Debug.Log("收到 Chunk: " + chunk);
                    onChunk?.Invoke(chunk);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Failed to parse stream chunk: " + e.Message);
            }
        }
        onComplete?.Invoke();
    }

    private string ExtractTextChunk(string json)
    {
        try
        {
            var obj = JObject.Parse(json);
            return obj["delta"]?["content"]?.ToString();
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to parse chunk: " + ex.Message + "\nJSON:\n" + json);
            return null;
        }
    }



    [Serializable]
    private class ThreadResponse { public string id; }
    */
    public async void AskStreamedChatAPI(string userMessage, string rolePrompt, Action<string> onChunk, Action onComplete)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var chatRequest = new
        {
            model = "gpt-4o", 
            stream = true,
            messages = new object[]
            {
                new { role = "system", content = rolePrompt },
                new { role = "user", content = userMessage }
            }
        };

        var json = JsonConvert.SerializeObject(chatRequest);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, $"{baseURL}/chat/completions")
        {
            Content = content
        };

        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode)
        {
            Debug.LogError("Chat API request failed: " + await response.Content.ReadAsStringAsync());
            return;
        }

        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:")) continue;

            var jsonLine = line.Substring("data:".Length).Trim();

            if (jsonLine.Equals("[DONE]", StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("[DONE] 收到，结束 stream");
                break;
            }

            try
            {
                var obj = JObject.Parse(jsonLine);
                var delta = obj["choices"]?[0]?["delta"]?["content"]?.ToString();
                if (!string.IsNullOrEmpty(delta))
                {
                    Debug.Log("Chunk: " + delta);
                    onChunk?.Invoke(delta);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Failed to parse chunk: " + ex.Message);
            }
        }

        onComplete?.Invoke();
    }
}
