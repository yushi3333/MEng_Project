using UnityEngine;
using System.Collections;

public class RealTimeAudioPlayer : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioSource audioSource;
    public float volume = 1.0f;
    public bool autoPlay = true;
    
    // 状态
    private bool isPlaying = false;
    private AudioClip currentClip = null;
    
    // 事件
    public event System.Action OnPlaybackStarted;
    public event System.Action OnPlaybackCompleted;
    public event System.Action OnPlaybackError;
    
    private void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        audioSource.volume = volume;
        audioSource.playOnAwake = false;
    }
    
    /// <summary>
    /// 播放音频数据
    /// </summary>
    public void PlayAudio(byte[] audioData, string format = "pcm16")
    {
        if (audioData == null || audioData.Length == 0)
        {
            Debug.LogWarning("⚠️ No audio data to play");
            return;
        }
        
        StartCoroutine(PlayAudioCoroutine(audioData, format));
    }
    
    /// <summary>
    /// 播放音频协程
    /// </summary>
    private IEnumerator PlayAudioCoroutine(byte[] audioData, string format)
    {
        // 停止当前播放
        if (isPlaying)
        {
            audioSource.Stop();
            isPlaying = false;
        }
        
        // 创建音频片段
        AudioClip audioClip = CreateAudioClipFromBytes(audioData, format);
        
        if (audioClip == null)
        {
            Debug.LogError("❌ Failed to create audio clip");
            OnPlaybackError?.Invoke();
            yield break;
        }
        
        // 设置音频源
        audioSource.clip = audioClip;
        audioSource.volume = volume;
        
        // 播放音频
        audioSource.Play();
        isPlaying = true;
        currentClip = audioClip;
        
        OnPlaybackStarted?.Invoke();
        Debug.Log($"🎵 Playing audio: {audioClip.length:F2}s, {audioClip.channels} channels, {audioClip.frequency}Hz");
        
        // 等待播放完成
        yield return StartCoroutine(AudioPlaybackCoroutine());
    }
    
    /// <summary>
    /// 音频播放协程
    /// </summary>
    private IEnumerator AudioPlaybackCoroutine()
    {
        if (currentClip == null) yield break;
        
        float startTime = Time.time;
        float maxWaitTime = currentClip.length + 2f; // 额外等待2秒
        
        while (isPlaying && audioSource.isPlaying)
        {
            // 检查是否播放完成
            if (audioSource.time >= currentClip.length)
            {
                break;
            }
            
            // 检查是否超时
            if (Time.time - startTime > maxWaitTime)
            {
                Debug.LogWarning("⚠️ Audio playback timeout, forcing stop");
                break;
            }
            
            yield return null;
        }
        
        // 停止播放
        audioSource.Stop();
        isPlaying = false;
        
        OnPlaybackCompleted?.Invoke();
        Debug.Log("✅ Audio playback completed");
        
        // 清理资源
        if (currentClip != null)
        {
            DestroyImmediate(currentClip);
            currentClip = null;
        }
    }
    
    /// <summary>
    /// 从字节数组创建音频片段
    /// </summary>
    private AudioClip CreateAudioClipFromBytes(byte[] audioData, string format)
    {
        switch (format.ToLower())
        {
            case "pcm16":
                return CreatePCM16AudioClip(audioData);
            case "wav":
                return CreateWAVAudioClip(audioData);
            case "mp3":
                return CreateMP3AudioClip(audioData);
            case "ogg":
                return CreateOGGAudioClip(audioData);
            default:
                Debug.LogWarning($"⚠️ Unknown audio format: {format}, attempting PCM16");
                return CreatePCM16AudioClip(audioData);
        }
    }
    
    /// <summary>
    /// 创建PCM16音频片段
    /// </summary>
    private AudioClip CreatePCM16AudioClip(byte[] audioData)
    {
        if (audioData == null || audioData.Length == 0)
        {
            Debug.LogError("❌ Audio data is null or empty");
            return null;
        }
        
        if (audioData.Length % 2 != 0)
        {
            Debug.LogWarning("⚠️ PCM16 data length is odd, trimming last byte");
            byte[] trimmedData = new byte[audioData.Length - 1];
            System.Array.Copy(audioData, trimmedData, trimmedData.Length);
            audioData = trimmedData;
        }
        
        int sampleCount = audioData.Length / 2;
        float[] samples = new float[sampleCount];
        
        for (int i = 0; i < sampleCount; i++)
        {
            int byteIndex = i * 2;
            
            if (byteIndex + 1 < audioData.Length)
            {
                // 小端序字节序
                short pcmSample = (short)((audioData[byteIndex + 1] << 8) | audioData[byteIndex]);
                samples[i] = pcmSample / 32768f; // 转换为[-1, 1]范围
            }
        }
        
        AudioClip audioClip = AudioClip.Create("PCM16_Audio", sampleCount, 1, 16000, false);
        audioClip.SetData(samples, 0);
        
        Debug.Log($"✅ PCM16 audio clip created: {sampleCount} samples, 16kHz, mono");
        return audioClip;
    }
    
    /// <summary>
    /// 创建WAV音频片段（简化版本）
    /// </summary>
    private AudioClip CreateWAVAudioClip(byte[] audioData)
    {
        Debug.LogWarning("⚠️ WAV format not fully implemented, attempting PCM16 conversion");
        // 这里可以添加完整的WAV解析逻辑
        return CreatePCM16AudioClip(audioData);
    }
    
    /// <summary>
    /// 创建MP3音频片段（需要插件支持）
    /// </summary>
    private AudioClip CreateMP3AudioClip(byte[] audioData)
    {
        Debug.LogWarning("⚠️ MP3 format requires additional plugin support");
        // 这里可以集成MP3解码插件
        return null;
    }
    
    /// <summary>
    /// 创建OGG音频片段（需要插件支持）
    /// </summary>
    private AudioClip CreateOGGAudioClip(byte[] audioData)
    {
        Debug.LogWarning("⚠️ OGG format requires additional plugin support");
        // 这里可以集成OGG解码插件
        return null;
    }
    
    /// <summary>
    /// 停止播放
    /// </summary>
    public void StopPlayback()
    {
        if (isPlaying)
        {
            audioSource.Stop();
            isPlaying = false;
            OnPlaybackCompleted?.Invoke();
        }
    }
    
    /// <summary>
    /// 设置音量
    /// </summary>
    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);
        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }
    
    /// <summary>
    /// 检查是否正在播放
    /// </summary>
    public bool IsPlaying => isPlaying;
    
    /// <summary>
    /// 获取当前播放时间
    /// </summary>
    public float CurrentTime => audioSource != null ? audioSource.time : 0f;
    
    /// <summary>
    /// 获取音频总长度
    /// </summary>
    public float TotalLength => currentClip != null ? currentClip.length : 0f;
}

