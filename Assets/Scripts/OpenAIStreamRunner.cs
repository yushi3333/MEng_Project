using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class OpenAIStreamRunner : MonoBehaviour
{
    public async void RunAssistantStream(string apiKey, string threadId, string assistantId, Action<string> onChunk)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        client.DefaultRequestHeaders.Add("OpenAI-Beta", "assistants=v2");

        var body = new
        {
            assistant_id = assistantId,
            stream = true
        };
        var json = JsonUtility.ToJson(body);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.openai.com/v1/threads/{threadId}/runs")
        {
            Content = content
        };

        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();

                if (!string.IsNullOrWhiteSpace(line) && line.StartsWith("data:"))
                {
                    string jsonLine = line.Substring("data:".Length).Trim();
                    if (jsonLine == "[DONE]") break;

                    // TODO: parse and extract streamed assistant content
                    Debug.Log("📥 Streamed Chunk: " + jsonLine);
                    onChunk?.Invoke(jsonLine);  // send back to Unity main thread (if needed)
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Streaming error: " + ex.Message);
        }
    }
}
