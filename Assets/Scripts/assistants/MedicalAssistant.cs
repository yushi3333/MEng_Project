using UnityEngine;
using System;
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using System.Reflection;
using UnityEngine.Networking;


public class MedicalAssistant : MonoBehaviour
{
    public string apiKey;

    public Animator assistantAnimator;
    public SmartRecorder smartRecorder;
    public OpenAIWhisper whisper;
    public TextToSpeech tts;
    public AudioPlayer audioPlayer;
    public OpenAIStreamedAssistant streamedAssistant;
    public ChatLogger chatLogger;
    public ChatUIManager chatUIManager;

    public string username;
    private string conversationHistory = "";


    private string rolePrompt = "You are a helpful medical assistant who explains health topics clearly and kindly. Don't give diagnoses or prescribe medicine.";


    public void StartInteraction()
    {

        StartCoroutine(SetUpAndStart());
        //StartCoroutine(MainFlow());
    }
    private IEnumerator SetUpAndStart()
    {
        yield return StartCoroutine(LoadConversationHistory());

        yield return StartCoroutine(MainFlow());

    }
    private void Awake()
    {
        username = PlayerPrefs.GetString("username", "UnknownUser");
        Debug.Log(username);
    }

    private IEnumerator MainFlow()
    {
        yield return StartCoroutine(RecordAndProcessInput());
    }

    private IEnumerator RecordAndProcessInput()
    {
        // Start recording
        string filePath = smartRecorder.StartRecording("input");
        if (string.IsNullOrEmpty(filePath))
        {
            Debug.LogWarning("Failed to start recording");
            yield break;
        }

        // Wait for user to speak (you can add detection logic here, such as volume detection or wait for specific time)
        yield return new WaitForSeconds(5f); // Wait 5 seconds, you can adjust as needed

        // Stop recording
        string savedPath;
        bool success = smartRecorder.StopRecording(out savedPath);
        
        if (!success || string.IsNullOrEmpty(savedPath))
        {
            Debug.LogWarning("record failed");
            yield break;
        }

        // Process recording result
        yield return StartCoroutine(whisper.Transcribe(savedPath, apiKey, (question) =>
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                Debug.LogWarning("empty transcription");
                return;
            }

            Debug.Log("User question: " + question);
            string userQuestion = question;
            string fullResponse = "";
            string screenFullResponse = "";
            StringBuilder sb = new();
            bool hasStartedTalking = false;
            string lastPlayed = "";
            assistantAnimator.SetBool("isTalking", true);
            
            // Immediately display user's question
            if (chatUIManager != null)
            {
                chatUIManager.AddMessage("User", userQuestion, Color.red);
            }
            
            string promptWithHistory = rolePrompt + "\n\n" + $"The user's name is {username}. Here are some recent history:\n" + conversationHistory;
            streamedAssistant.AskStreamedChatAPI(question, promptWithHistory, chunk =>
            {
                string text = chunk?.Trim();
                string screenResponse = chunk;
                if (string.IsNullOrWhiteSpace(text))
                    return;
                sb.Append(text);
                fullResponse += text;
                screenFullResponse += screenResponse;
                if (text.EndsWith(".") || text.EndsWith("!") || text.EndsWith("?"))
                {
                    string sentence = sb.ToString().Trim();
                    sb.Clear();
                    if (sentence == lastPlayed)
                        return;
                    lastPlayed = sentence;
                    Debug.Log("完整句子: " + sentence);

                    hasStartedTalking = true;
                    assistantAnimator.SetBool("isTalking", true);
                    Debug.Log("isTalking = true");


                    tts.StreamAndPlay(sentence, "medical", apiKey, () =>
                    {
                        assistantAnimator.SetBool("isTalking", false);
                    });
                }

            }, () =>
            {
                string remain = sb.ToString().Trim();
                if (!string.IsNullOrWhiteSpace(remain) && remain != lastPlayed)
                {

                    hasStartedTalking = true;
                    assistantAnimator.SetBool("isTalking", true);
                    Debug.Log("isTalking = true");


                    tts.StreamAndPlay(remain, "medical", apiKey, () =>
                    {
                        assistantAnimator.SetBool("isTalking", false);
                    });
                }

                StartCoroutine(WaitUntilAudioFinished(() =>
                {
                    assistantAnimator.SetBool("isTalking", false);
                    Debug.Log("All speech done. isTalking = false");
                    Debug.Log($"Logging Chat: Q='{userQuestion}' A='{screenFullResponse}'");
                    chatLogger.LogChat(username, userQuestion, fullResponse);
                    
                    // Use referenced chatUIManager to display messages
                    if (chatUIManager != null)
                    {
                        chatUIManager.AddMessage("User", userQuestion, Color.red);
                        chatUIManager.AddMessage("Assistant", screenFullResponse, Color.black);
                    }
                }));
            });
        }));
    }

    IEnumerator LoadConversationHistory()
    {
        string url = $"https://metaquestprojectbackend.onrender.com/api/history/{username}";
        using UnityWebRequest req = UnityWebRequest.Get(url);
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning("Falied to load history: " + req.error);
            yield break;
        }
        var json = req.downloadHandler.text;
        var wrapper = JsonConvert.DeserializeObject<ChatListWrapper>(json);
        StringBuilder sb = new StringBuilder();

        foreach (var chat in wrapper.data)
        {
            sb.AppendLine($"User: {chat.userText}");
            sb.AppendLine($"Assistant: {chat.assistantText}");

        }
        conversationHistory = sb.ToString();
    }

    [Serializable]
    public class ChatListWrapper
    {
        public ChatEntry[] data;
    }
    [Serializable]
    public class ChatEntry
    {
        public string userText;
        public string assistantText;
    }

    IEnumerator WaitUntilAudioFinished(Action onComplete)
    {
        while (audioPlayer.GetPendingCount() > 0)
            yield return null;
        onComplete?.Invoke();
    }

    // Methods provided for HoldToRecord script
    public void StartRecording()
    {
        StartCoroutine(RecordAndProcessInput());
    }

    public void StopRecording()
    {
        // Stop recording and process results
        if (smartRecorder != null)
        {
            string savedPath;
            bool success = smartRecorder.StopRecording(out savedPath);
            
            if (success && !string.IsNullOrEmpty(savedPath))
            {
                // Process recording results
                StartCoroutine(whisper.Transcribe(savedPath, apiKey, (question) =>
                {
                    if (string.IsNullOrWhiteSpace(question))
                    {
                        Debug.LogWarning("empty transcription");
                        return;
                    }

                    Debug.Log("User question: " + question);
                    string userQuestion = question;
                    string fullResponse = "";
                    string screenFullResponse = "";
                    StringBuilder sb = new();
                    bool hasStartedTalking = false;
                    string lastPlayed = "";
                    assistantAnimator.SetBool("isTalking", true);
                    
                    // 立即显示用户的问题
                    if (chatUIManager != null)
                    {
                        chatUIManager.AddMessage("User", userQuestion, Color.red);
                    }
                    
                    string promptWithHistory = rolePrompt + "\n\n" + $"The user's name is {username}. Here are some recent history:\n" + conversationHistory;
                    streamedAssistant.AskStreamedChatAPI(question, promptWithHistory, chunk =>
                    {
                        string text = chunk?.Trim();
                        string screenResponse = chunk;
                        if (string.IsNullOrWhiteSpace(text))
                            return;
                        sb.Append(text);
                        fullResponse += text;
                        screenFullResponse += screenResponse;
                        if (text.EndsWith(".") || text.EndsWith("!") || text.EndsWith("?"))
                        {
                            string sentence = sb.ToString().Trim();
                            sb.Clear();
                            if (sentence == lastPlayed)
                                return;
                            lastPlayed = sentence;
                            Debug.Log("Complete sentence: " + sentence);

                            hasStartedTalking = true;
                            assistantAnimator.SetBool("isTalking", true);
                            Debug.Log("isTalking = true");

                            tts.StreamAndPlay(sentence, "medical", apiKey, () =>
                            {
                                assistantAnimator.SetBool("isTalking", false);
                            });
                        }

                    }, () =>
                    {
                        string remain = sb.ToString().Trim();
                        if (!string.IsNullOrWhiteSpace(remain) && remain != lastPlayed)
                        {
                            hasStartedTalking = true;
                            assistantAnimator.SetBool("isTalking", true);
                            Debug.Log("isTalking = true");

                            tts.StreamAndPlay(remain, "medical", apiKey, () =>
                            {
                                assistantAnimator.SetBool("isTalking", false);
                            });
                        }

                        StartCoroutine(WaitUntilAudioFinished(() =>
                        {
                            assistantAnimator.SetBool("isTalking", false);
                            Debug.Log("All speech done. isTalking = false");
                            Debug.Log($"Logging Chat: Q='{userQuestion}' A='{screenFullResponse}'");
                            chatLogger.LogChat(username, userQuestion, fullResponse);
                            
                            // 使用引用的 chatUIManager 显示消息
                            if (chatUIManager != null)
                            {
                                chatUIManager.AddMessage("User", userQuestion, Color.red);
                                chatUIManager.AddMessage("Assistant", screenFullResponse, Color.black);
                            }
                        }));
                    });
                }));
            }
        }
    }
}


