using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.IO;
using Newtonsoft.Json;

public class TextToSpeech : MonoBehaviour
{
    public string baseURL = "https://api.openai.com/v1";
    public AudioPlayer audioPlayer;


    public IEnumerator Generate(string text, string filename, string apiKey, string voice, Action onComplete = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            Debug.LogError("❌ TTS input text is empty!");
            yield break;
        }


        string json = JsonUtility.ToJson(new TTSRequest
        {
            model = "tts-1",
            input = text,
            voice = voice,
            response_format = "mp3"
        });



        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

        UnityWebRequest request = new UnityWebRequest($"{baseURL}/audio/speech", "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            
            string errorMsg = request.downloadHandler.text;
            Debug.LogError("TTS request failed: " + request.error + "\nDetailed response: " + errorMsg);

        }
        else
        {
            byte[] audioData = request.downloadHandler.data;

            // Save to persistentDataPath
            string fullPath = Path.Combine(Application.persistentDataPath, filename);
            File.WriteAllBytes(fullPath, audioData);
            Debug.Log("TTS synthesis completed: " + fullPath);

            //onComplete?.Invoke();
            if (File.Exists(fullPath))
            {
                onComplete?.Invoke();
            }
            else
            {
                Debug.LogError("TTS write failed");
            }
        }
    }
    public void StreamAndPlay(string text, string classification, string apiKey , Action onComplete = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            Debug.LogWarning("❗Skip empty chunk");
            return;
        }

        string filename = $"chunk_{DateTime.Now.Ticks}.mp3";
        string voice = classification switch
        {
            "medical" => "fable",
            "router" => "alloy",
            "computer" => "echo",
            "emotional" => "shimmer",
            _ => "alloy"
        };

        StartCoroutine(Generate(text, filename, apiKey, voice, () =>
        {
            string fullPath = Path.Combine(Application.persistentDataPath, filename);
            Debug.Log("Playing audio: " + filename);
            audioPlayer.Play(filename);
            
            // Automatically clean up MP3 file after playback
            StartCoroutine(WaitUntilPlaybackFinishedAndCleanup(filename, fullPath, onComplete));
        }));
    }
    private IEnumerator WaitUntilPlaybackFinished(Action onComplete)
    {
        yield return new WaitUntil(() => audioPlayer.audioSource != null && !audioPlayer.audioSource.isPlaying);
        onComplete?.Invoke();
    }
    
    /// <summary>
            /// Wait for playback to complete and clean up MP3 file
    /// </summary>
    private IEnumerator WaitUntilPlaybackFinishedAndCleanup(string filename, string fullPath, Action onComplete)
    {
        // Wait for playback to complete
        yield return new WaitUntil(() => audioPlayer.audioSource != null && !audioPlayer.audioSource.isPlaying);
        
        // Clean up MP3 file after playback
        yield return new WaitForSeconds(0.5f); // Extra wait to ensure playback is completely finished
        
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                Debug.Log($"🗑️ Cleaned up MP3 file: {filename}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"⚠️ Failed to cleanup MP3 file {filename}: {ex.Message}");
        }
        
        // Call completion callback
        onComplete?.Invoke();
    }




    [Serializable]
    private class TTSRequest
    {
        public string model;
        public string input;
        public string voice;
        public string response_format;
    }
}
