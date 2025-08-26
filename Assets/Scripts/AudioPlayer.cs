using UnityEngine;
using System.Collections;
using UnityEngine.Networking;
using System.IO;
using System;
using System.Collections.Generic;

public class AudioPlayer : MonoBehaviour
{
    public AudioSource audioSource;
    


    private Queue<(string, Action)> audioQueue = new();
    private Queue<(AudioClip, Action)> clipQueue = new();
    private bool isPlaying = false;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                Debug.LogError("AudioSource not found, please manually bind or add component in Inspector");
            }
        }
    }


    public void Play(string filename, Action onComplete = null)
    {
        string filePath = Path.Combine(Application.persistentDataPath, filename);
        if (!File.Exists(filePath))
        {
            Debug.LogError("❌ Audio file not found: " + filePath);
            return;
        }

        audioQueue.Enqueue((filePath, onComplete));
        if (!isPlaying)
        {
            StartCoroutine(ProcessQueue());
        }
    }

    /// <summary>
    /// Play AudioClip directly (for real-time audio)
    /// </summary>
    public void PlayClip(AudioClip clip, Action onComplete = null)
    {
        Debug.Log($"🎮 PlayClip called - Clip: {clip != null}, Length: {clip?.length:F2}s, Samples: {clip?.samples}");
        
        if (clip == null)
        {
            Debug.LogError("❌ AudioClip is null");
            onComplete?.Invoke();
            return;
        }

        if (clip.length <= 0)
        {
            Debug.LogError($"❌ AudioClip has invalid length: {clip.length}");
            onComplete?.Invoke();
            return;
        }

        Debug.Log($"🎵 Adding clip to queue - Queue size: {clipQueue.Count}, IsPlaying: {isPlaying}");
        clipQueue.Enqueue((clip, onComplete));
        
        if (!isPlaying)
        {
            Debug.Log($"🚀 Starting ProcessQueue coroutine");
            StartCoroutine(ProcessQueue());
        }
        else
        {
            Debug.Log($"⏳ Queue is already processing");
        }
    }

    private IEnumerator ProcessQueue()
    {
        isPlaying = true;

        while (audioQueue.Count > 0 || clipQueue.Count > 0)
        {
            // Process file-based audio first
            if (audioQueue.Count > 0)
            {
                var (path, callback) = audioQueue.Dequeue();
                string url = "file://" + path;
                //Debug.Log("Preparing to load audio: " + url);

                using UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(url, GetAudioType(path));
                yield return www.SendWebRequest();

                if (www.result != UnityWebRequest.Result.Success)
                {
                    
                    callback?.Invoke();
                    continue;
                }

                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                if (clip == null || clip.length < 0.5f)
                {
                    Debug.LogError("clip loaded as null");
                    callback?.Invoke();
                    continue;
                }

                audioSource.clip = null; // 清除旧 clip
                audioSource.clip = clip;
                audioSource.Play();
                //Debug.Log("Playing audio...");
                yield return new WaitForSeconds(clip.length);

                callback?.Invoke();
            }
            
            // Process direct AudioClip playback
            if (clipQueue.Count > 0)
            {
                //Debug.Log($"🎵 Processing clipQueue - Count: {clipQueue.Count}");
                var (clip, callback) = clipQueue.Dequeue();
                
                //Debug.Log($"🔊 Dequeued clip - Valid: {clip != null}, Length: {clip?.length:F2}s");
                
                if (clip != null && clip.length > 0)
                {
                    //Debug.Log($"🎮 Setting AudioSource clip and playing...");
                    
                    // Check if AudioSource is still valid
                    if (audioSource == null)
                    {
                        Debug.LogError("❌ AudioSource is null!");
                        callback?.Invoke();
                        continue;
                    }
                    
                    // Check if GameObject is still active
                    if (gameObject == null || !gameObject.activeInHierarchy)
                    {
                        Debug.LogError("❌ GameObject is null or inactive!");
                        callback?.Invoke();
                        continue;
                    }
                    
                    audioSource.clip = null; // 清除旧 clip
                    audioSource.clip = clip;
                    
                    if (audioSource.enabled && gameObject.activeInHierarchy)
                    {
                        bool playSuccess = false;
                        try
                        {
                            audioSource.Play();
                            //Debug.Log($"✅ Playing real-time audio: {clip.length}s - AudioSource enabled: {audioSource.enabled}");
                            playSuccess = true;
                        }
                        catch (Exception playEx)
                        {
                            Debug.LogError($"❌ Error during audio playback: {playEx.Message}");
                        }
                        
                        if (playSuccess)
                        {
                            yield return new WaitForSeconds(clip.length);
                            Debug.Log($"✅ Real-time audio playback completed");
                        }
                    }
                    else
                    {
                        Debug.LogError($"❌ AudioSource disabled or GameObject inactive!");
                    }
                }
                else
                {
                    Debug.LogError($"❌ Invalid clip - Null: {clip == null}, Length: {clip?.length}");
                }

                callback?.Invoke();
            }
        }

        isPlaying = false;
    }
    public int GetPendingCount()
    {
        return audioQueue.Count + clipQueue.Count;
    }


    private AudioType GetAudioType(string path)
    {
        string extension = Path.GetExtension(path).ToLower();
        return extension switch
        {
            ".mp3" => AudioType.MPEG,
            ".wav" => AudioType.WAV,
            _ => AudioType.UNKNOWN
        };
    }
}
