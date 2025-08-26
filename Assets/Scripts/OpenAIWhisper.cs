using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class OpenAIWhisper : MonoBehaviour
{
    [System.Serializable]
    public class WhisperResponse
    {
        public string text;
    }

    public IEnumerator Transcribe(string filePath, string apiKey, System.Action<string> onResult)
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError("❌ Recording file not found: " + filePath);
            onResult?.Invoke("");
            yield break;
        }

        byte[] audioData = File.ReadAllBytes(filePath);

        WWWForm form = new WWWForm();
        form.AddBinaryData("file", audioData, "input.wav", "audio/wav");
        form.AddField("model", "whisper-1");

        UnityWebRequest request = UnityWebRequest.Post("https://api.openai.com/v1/audio/transcriptions", form);
        request.SetRequestHeader("Authorization", $"Bearer {apiKey}");

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            WhisperResponse response = JsonUtility.FromJson<WhisperResponse>(request.downloadHandler.text);
            onResult?.Invoke(response.text);
        }
        else
        {
            Debug.LogError("❌ Whisper API request failed: " + request.error);
            Debug.LogError("Details: " + request.downloadHandler.text);
            onResult?.Invoke("");
        }
    }
}
