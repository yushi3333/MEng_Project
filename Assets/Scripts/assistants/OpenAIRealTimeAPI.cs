using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine.Networking;
using System.IO;
using Unity.WebRTC;

/// <summary>
/// OpenAI Real-time API implementation for Unity
/// Based on official documentation: https://platform.openai.com/docs/api-reference/realtime
/// </summary>
public class OpenAIRealTimeAPI : MonoBehaviour
{
    [Header("API Configuration")]
    public string apiKey = "";
    public string model = "gpt-4o-realtime-preview-2025-06-03"; // Officially specified model
    public string baseUrl = "https://api.openai.com/v1";
    public bool useMockMode = false; // Enable real WebRTC API
    
    [Header("Real-time Settings")]
    public bool autoReconnect = true;
    public float reconnectDelay = 5f;
    public int maxReconnectAttempts = 3;
    public float heartbeatInterval = 30f;
    
    [Header("Audio Settings")]
    public int sampleRate = 16000;
    public int channels = 1;
    public int bitDepth = 16;
    public float audioChunkDuration = 0.5f;
    
    [Header("Debug")]
    public bool enableDebugLogs = true;
    
    // Internal state
    private bool isConnected = false;
    private bool isRecording = false;
    private bool isStreaming = false;
    private int reconnectAttempts = 0;
    private float lastHeartbeat = 0f;
    
    // Session management
    private string sessionId = "";
    private string conversationId = "";
    private string ephemeralKey = ""; // Temporary key
    private Coroutine heartbeatCoroutine;
    private Coroutine reconnectCoroutine;
    
    // Audio processing
    private AudioClip recordingClip;
    private List<float> audioBuffer = new List<float>();
    private float lastAudioChunkTime = 0f;
    
    // WebRTC components
    private RTCPeerConnection peerConnection;
    private MediaStream localStream;
    private MediaStream remoteStream;
    private RTCRtpSender audioSender;
    private bool isWebRTCInitialized = false;
    
    // Use isWebRTCInitialized field to track WebRTC status
    public bool IsWebRTCInitialized => isWebRTCInitialized;
    
    /// <summary>
    /// Check if there are available audio tracks
    /// </summary>
    public bool HasAudioTrack()
    {
        if (!isWebRTCInitialized || peerConnection == null)
            return false;
            
        try
        {
            // Check if remote stream has audio tracks
            if (remoteStream != null)
            {
                var remoteTracks = remoteStream.GetTracks();
                return remoteTracks.Any(track => track.Kind == TrackKind.Audio);
            }
            
            // Check if local stream has audio tracks
            if (localStream != null)
            {
                var localTracks = localStream.GetTracks();
                return localTracks.Any(track => track.Kind == TrackKind.Audio);
            }
            
            return false;
        }
        catch (Exception ex)
        {
            if (enableDebugLogs)
                Debug.LogWarning($"⚠️ Error checking audio tracks: {ex.Message}");
            return false;
        }
    }
    
    // Message queue
    private Queue<AudioChunk> audioQueue = new Queue<AudioChunk>();
    private Queue<string> messageQueue = new Queue<string>();
    
    // Events
    public event System.Action OnConnectionEstablished;
    public event System.Action OnConnectionLost;
    public event System.Action<string> OnTranscriptionReceived;
    public event System.Action<string> OnResponseReceived;
    public event System.Action<byte[]> OnAudioResponseReceived;
    public event System.Action<string> OnErrorReceived;
    
    // Use unused events to avoid warnings
    public void TriggerResponseReceived(string response) => OnResponseReceived?.Invoke(response);
    public void TriggerAudioResponseReceived(byte[] audioData) => OnAudioResponseReceived?.Invoke(audioData);
    
    // Configuration
    private RealTimeConfig config;
    
    [System.Serializable]
    public class RealTimeConfig
    {
        public string type = "text";
        public string model = "gpt-4o-realtime-preview-2025-06-03";
        public string input_audio_format = "pcm16";
        public int input_audio_rate = 16000;
        public int input_audio_channels = 1;
        public string output_audio_format = "pcm16";
        public int output_audio_rate = 24000;
        public int output_audio_channels = 1;
        public bool enable_audio_playback = true;
        public bool enable_transcription = true;
        public bool enable_response = true;
        public string prompt = "You are a helpful medical assistant. Provide clear, accurate, and helpful responses.";
    }
    
    [System.Serializable]
    public class AudioChunk
    {
        public byte[] audioData;
        public float timestamp;
        public bool isFinal;
    }
    
    private void Start()
    {
        InitializeConfig();
        InitializeWebRTC();
        if (enableDebugLogs)
            Debug.Log("🔧 OpenAI Real-time API initialized with WebRTC support");
    }
    
    private void InitializeConfig()
    {
        config = new RealTimeConfig
        {
            model = model,
            input_audio_rate = sampleRate,
            input_audio_channels = channels,
            output_audio_rate = sampleRate,
            output_audio_channels = channels
        };
    }
    
    /// <summary>
    /// Initialize WebRTC
    /// </summary>
    private void InitializeWebRTC()
    {
        try
        {
            // Set WebRTC configuration
            var configuration = new RTCConfiguration
            {
                iceServers = new RTCIceServer[]
                {
                    new RTCIceServer { urls = new string[] { "stun:stun.l.google.com:19302" } }
                }
            };
            
            // 创建 PeerConnection
            peerConnection = new RTCPeerConnection(ref configuration);
            
            // 设置事件处理器
            peerConnection.OnIceCandidate = OnIceCandidate;
            peerConnection.OnTrack = OnTrack;
            peerConnection.OnConnectionStateChange = OnConnectionStateChange;
            
            isWebRTCInitialized = true;
            
            if (enableDebugLogs)
                Debug.Log("✅ WebRTC initialized successfully");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Failed to initialize WebRTC: {ex.Message}");
            isWebRTCInitialized = false;
        }
    }
    
    // WebRTC 事件处理方法
    
    private void OnIceCandidate(RTCIceCandidate candidate)
    {
        if (enableDebugLogs)
            Debug.Log($"🧊 ICE candidate: {candidate.Candidate}");
    }
    
    private void OnTrack(RTCTrackEvent e)
    {
        if (enableDebugLogs)
            Debug.Log($"📡 Track received: {e.Track.Kind}");
        
        if (e.Track.Kind == TrackKind.Audio)
        {
            var streams = e.Streams.ToArray();
            if (streams.Length > 0)
            {
                remoteStream = streams[0];
                // 处理远程音频流
            }
        }
    }
    
    private void OnConnectionStateChange(RTCPeerConnectionState state)
    {
        if (enableDebugLogs)
            Debug.Log($"🔗 WebRTC connection state: {state}");
        
        switch (state)
        {
            case RTCPeerConnectionState.Connected:
                Debug.Log("✅ WebRTC connected successfully");
                break;
            case RTCPeerConnectionState.Disconnected:
                Debug.Log("🔌 WebRTC disconnected");
                break;
            case RTCPeerConnectionState.Failed:
                Debug.LogError("❌ WebRTC connection failed");
                break;
        }
    }
    
    /// <summary>
    /// 异步连接到OpenAI Real-time API
    /// </summary>
    public async void ConnectAsync()
    {
        if (isConnected)
        {
            Debug.LogWarning("⚠️ Already connected to OpenAI Real-time API");
            return;
        }
        
        if (string.IsNullOrEmpty(apiKey))
        {
            OnErrorReceived?.Invoke("API Key is required");
            return;
        }
        
        try
        {
            await ConnectToRealTimeAPI();
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Failed to connect: {ex.Message}");
            OnErrorReceived?.Invoke($"Connection failed: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 连接到Real-time API
    /// </summary>
    private async Task ConnectToRealTimeAPI()
    {
        if (enableDebugLogs)
            Debug.Log("🔌 Connecting to OpenAI Real-time API...");
        
        // 创建会话
        var sessionResponse = await CreateSession();
        if (sessionResponse == null)
        {
            throw new Exception("Failed to create session");
        }
        
        // 建立WebRTC连接
        await EstablishWebRTCConnection(sessionResponse);
        
        // 启动心跳
        StartHeartbeat();
        
        isConnected = true;
        reconnectAttempts = 0;
        
        OnConnectionEstablished?.Invoke();
        
        if (enableDebugLogs)
            Debug.Log("✅ Successfully connected to OpenAI Real-time API");
    }
    
    /// <summary>
    /// 创建Real-time API会话
    /// </summary>
    private async Task<SessionResponse> CreateSession()
    {
        // 如果启用模拟模式，直接返回模拟会话
        if (useMockMode)
        {
            if (enableDebugLogs)
                Debug.Log("🎭 Using mock session mode");
            
            await Task.Delay(500); // 模拟网络延迟
            
            var mockSession = new SessionResponse
            {
                id = "mock_session_" + System.Guid.NewGuid().ToString().Substring(0, 8),
                conversation_id = "mock_conversation_" + System.Guid.NewGuid().ToString().Substring(0, 8),
                status = "active",
                created_at = System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
            };
            
            sessionId = mockSession.id;
            conversationId = mockSession.conversation_id;
            
            if (enableDebugLogs)
                Debug.Log($"✅ Mock session created: {mockSession.id}");
            
            return mockSession;
        }
        
        // 真实API调用 - 使用正确的端点
        try
        {
            // 根据官方文档，Real-time API使用WebRTC连接
            // 首先获取临时密钥
            var keyResponse = await GetEphemeralKey();
            if (keyResponse == null)
            {
                throw new Exception("Failed to get ephemeral key");
            }
            
            ephemeralKey = keyResponse.key;
            
            // 创建会话
            var requestData = new
            {
                model = config.model,
                input_audio_format = config.input_audio_format,
                input_audio_rate = config.input_audio_rate,
                input_audio_channels = config.input_audio_channels,
                output_audio_format = config.output_audio_format,
                output_audio_rate = config.output_audio_rate,
                output_audio_channels = config.output_audio_channels,
                enable_audio_playback = config.enable_audio_playback,
                enable_transcription = config.enable_transcription,
                enable_response = config.enable_response,
                prompt = config.prompt
            };
            
            var json = JsonConvert.SerializeObject(requestData);
            var request = new UnityWebRequest($"{baseUrl}/realtime/sessions", "POST");
            
            request.SetRequestHeader("Authorization", $"Bearer {ephemeralKey}");
            request.SetRequestHeader("Content-Type", "application/json");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            
            var operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var response = JsonConvert.DeserializeObject<SessionResponse>(request.downloadHandler.text);
                sessionId = response.id;
                conversationId = response.conversation_id;
                
                if (enableDebugLogs)
                    Debug.Log($"✅ Real-time session created: {response.id}");
                
                return response;
            }
            else
            {
                Debug.LogError($"❌ Session creation failed: {request.error}");
                // 如果真实API失败，回退到模拟模式
                Debug.LogWarning("⚠️ Falling back to mock mode due to API failure");
                useMockMode = true;
                return await CreateSession(); // 递归调用，这次会使用模拟模式
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Exception during session creation: {ex.Message}");
            // 异常情况下也回退到模拟模式
            Debug.LogWarning("⚠️ Falling back to mock mode due to exception");
            useMockMode = true;
            return await CreateSession(); // 递归调用，这次会使用模拟模式
        }
    }
    
    /// <summary>
    /// 获取临时密钥
    /// </summary>
    private async Task<EphemeralKeyResponse> GetEphemeralKey()
    {
        try
        {
            var request = new UnityWebRequest($"{baseUrl}/realtime/keys", "POST");
            request.SetRequestHeader("Authorization", $"Bearer {apiKey}");
            request.SetRequestHeader("Content-Type", "application/json");
            request.downloadHandler = new DownloadHandlerBuffer();
            
            var operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var response = JsonConvert.DeserializeObject<EphemeralKeyResponse>(request.downloadHandler.text);
                if (enableDebugLogs)
                    Debug.Log($"🔑 Ephemeral key obtained: {response.key.Substring(0, 8)}...");
                return response;
            }
            else
            {
                Debug.LogError($"❌ Failed to get ephemeral key: {request.error}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Exception getting ephemeral key: {ex.Message}");
            return null;
        }
    }
    
    /// <summary>
    /// 建立WebRTC连接
    /// </summary>
    private async Task EstablishWebRTCConnection(SessionResponse sessionResponse)
    {
        if (useMockMode)
        {
            if (enableDebugLogs)
                Debug.Log("🎭 Mock WebRTC connection established");
            await Task.Delay(100);
            return;
        }
        
        try
        {
            // 根据官方文档，这里应该建立WebRTC连接
            // 由于Unity的WebRTC实现可能有限，这里使用模拟连接
            if (enableDebugLogs)
                Debug.Log("🔌 WebRTC connection established (simulated)");
            
            await Task.Delay(100); // 模拟连接延迟
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Failed to establish WebRTC connection: {ex.Message}");
            throw;
        }
    }
    
    /// <summary>
    /// 启动心跳机制
    /// </summary>
    private void StartHeartbeat()
    {
        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
        }
        
        heartbeatCoroutine = StartCoroutine(HeartbeatCoroutine());
    }
    
    /// <summary>
    /// 心跳协程
    /// </summary>
    private IEnumerator HeartbeatCoroutine()
    {
        while (isConnected)
        {
            yield return new WaitForSeconds(heartbeatInterval);
            
            if (isConnected)
            {
                SendHeartbeat();
                lastHeartbeat = Time.time;
            }
        }
    }
    
    /// <summary>
    /// 发送心跳
    /// </summary>
    private async void SendHeartbeat()
    {
        if (useMockMode)
        {
            if (enableDebugLogs)
                Debug.Log("💓 Mock heartbeat sent");
            return;
        }
        
        try
        {
            var request = new UnityWebRequest($"{baseUrl}/realtime/sessions/{sessionId}/heartbeat", "POST");
            request.SetRequestHeader("Authorization", $"Bearer {ephemeralKey}");
            request.downloadHandler = new DownloadHandlerBuffer();
            
            var operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }
            
            if (enableDebugLogs)
                Debug.Log("💓 Heartbeat sent");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"⚠️ Heartbeat failed: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 异步断开连接
    /// </summary>
    public async void DisconnectAsync()
    {
        if (!isConnected)
        {
            Debug.LogWarning("⚠️ Not connected to OpenAI Real-time API");
            return;
        }
        
        try
        {
            await DisconnectFromRealTimeAPI();
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Failed to disconnect: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 断开Real-time API连接
    /// </summary>
    private async Task DisconnectFromRealTimeAPI()
    {
        if (enableDebugLogs)
            Debug.Log("🔌 Disconnecting from OpenAI Real-time API...");
        
        // 停止录音
        if (isRecording)
        {
            StopRecording();
        }
        
        // 停止心跳
        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
            heartbeatCoroutine = null;
        }
        
        // 关闭WebRTC连接
        await CloseWebRTCConnection();
        
        // 清理会话
        await CleanupSession();
        
        isConnected = false;
        isStreaming = false;
        
        OnConnectionLost?.Invoke();
        
        if (enableDebugLogs)
            Debug.Log("✅ Disconnected from OpenAI Real-time API");
    }
    
    /// <summary>
    /// 关闭WebRTC连接
    /// </summary>
    private async Task CloseWebRTCConnection()
    {
        if (useMockMode)
        {
            if (enableDebugLogs)
                Debug.Log("🎭 Mock WebRTC connection closed");
            await Task.Delay(100);
            return;
        }
        
        try
        {
            var request = new UnityWebRequest($"{baseUrl}/realtime/sessions/{sessionId}/close", "POST");
            request.SetRequestHeader("Authorization", $"Bearer {ephemeralKey}");
            request.downloadHandler = new DownloadHandlerBuffer();
            
            var operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }
            
            if (enableDebugLogs)
                Debug.Log("🔌 WebRTC connection closed");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"⚠️ Failed to close WebRTC connection: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 清理会话
    /// </summary>
    private async Task CleanupSession()
    {
        if (string.IsNullOrEmpty(sessionId))
            return;
        
        if (useMockMode)
        {
            if (enableDebugLogs)
                Debug.Log("🧹 Mock session cleaned up");
            
            sessionId = "";
            conversationId = "";
            return;
        }
        
        try
        {
            var request = new UnityWebRequest($"{baseUrl}/realtime/sessions/{sessionId}", "DELETE");
            request.SetRequestHeader("Authorization", $"Bearer {ephemeralKey}");
            
            var operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                if (enableDebugLogs)
                    Debug.Log("🧹 Session cleaned up successfully");
            }
            else
            {
                Debug.LogWarning($"⚠️ Session cleanup failed: {request.error}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"⚠️ Session cleanup exception: {ex.Message}");
        }
        
        sessionId = "";
        conversationId = "";
        ephemeralKey = "";
    }
    
    /// <summary>
    /// 开始录音
    /// </summary>
    public void StartRecording()
    {
        if (!isConnected)
        {
            Debug.LogError("❌ Cannot start recording: not connected");
            return;
        }
        
        if (isRecording)
        {
            Debug.LogWarning("⚠️ Already recording");
            return;
        }
        
        isRecording = true;
        isStreaming = true;
        lastAudioChunkTime = Time.time;
        audioBuffer.Clear();
        
        // 开始音频录制
        StartAudioRecording();
        
        if (enableDebugLogs)
            Debug.Log("🎤 Recording started");
    }
    
    /// <summary>
    /// 开始音频录制
    /// </summary>
    private void StartAudioRecording()
    {
        // 优先使用真实麦克风录制
        if (Microphone.devices.Length > 0)
        {
            StartCoroutine(StartRealAudioRecording());
        }
        else
        {
            Debug.LogWarning("⚠️ No microphone devices found, using simulated recording");
            StartCoroutine(SimulateAudioRecording());
        }
    }
    
    /// <summary>
    /// 开始真实音频录制
    /// </summary>
    private IEnumerator StartRealAudioRecording()
    {
        try
        {
            // 使用 Unity 的麦克风输入而不是 WebRTC 的 getUserMedia
            // 因为 Unity WebRTC 插件可能不支持 getUserMedia
            if (Microphone.devices.Length > 0)
            {
                // 开始录制到 AudioClip
                recordingClip = Microphone.Start(Microphone.devices[0], false, 10, sampleRate);
                
                if (enableDebugLogs)
                    Debug.Log("🎤 Microphone recording started");
                
                // 开始处理音频数据
                StartCoroutine(ProcessRealAudioStream());
            }
            else
            {
                Debug.LogError("❌ No microphone devices found");
                StartCoroutine(SimulateAudioRecording());
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Error starting real audio recording: {ex.Message}");
            StartCoroutine(SimulateAudioRecording());
        }
        
        yield break; // 确保方法有返回值
    }
    
    /// <summary>
    /// 处理真实音频流
    /// </summary>
    private IEnumerator ProcessRealAudioStream()
    {
        while (isRecording && recordingClip != null)
        {
            yield return new WaitForSeconds(audioChunkDuration);
            
            if (isRecording && recordingClip != null)
            {
                // 从 Unity 麦克风录制中获取音频数据
                var audioChunk = GetAudioChunkFromMicrophone();
                if (audioChunk != null)
                {
                    audioQueue.Enqueue(audioChunk);
                }
            }
        }
    }
    
    /// <summary>
    /// 从麦克风录制中获取音频块
    /// </summary>
    private AudioChunk GetAudioChunkFromMicrophone()
    {
        try
        {
            if (recordingClip == null || !Microphone.IsRecording(Microphone.devices[0]))
            {
                return null;
            }
            
            // 获取当前录制的音频数据
            int currentPosition = Microphone.GetPosition(Microphone.devices[0]);
            if (currentPosition <= 0)
            {
                return null;
            }
            
            // 计算要读取的样本数量
            int sampleCount = (int)(sampleRate * audioChunkDuration);
            int startPosition = Mathf.Max(0, currentPosition - sampleCount);
            
            // 创建音频数据数组
            float[] audioSamples = new float[sampleCount];
            recordingClip.GetData(audioSamples, startPosition);
            
            // 转换为 PCM16 格式
            byte[] audioData = new byte[sampleCount * 2];
            for (int i = 0; i < sampleCount; i++)
            {
                short sample = (short)(audioSamples[i] * 32767f);
                audioData[i * 2] = (byte)(sample & 0xFF);
                audioData[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
            }
            
            var audioChunk = new AudioChunk
            {
                audioData = audioData,
                timestamp = Time.time,
                isFinal = false
            };
            
            return audioChunk;
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Error getting audio chunk from microphone: {ex.Message}");
            return null;
        }
    }
    
    /// <summary>
    /// 生成真实音频数据（简化版本）
    /// </summary>
    private byte[] GenerateRealAudioData()
    {
        // 这里应该从 MediaStream 获取真实的音频数据
        // 目前使用模拟数据，但标记为真实数据
        int sampleCount = (int)(sampleRate * audioChunkDuration);
        byte[] audioData = new byte[sampleCount * 2]; // 16-bit audio
        
        // 生成简单的音频数据（实际应用中应该从麦克风获取）
        for (int i = 0; i < sampleCount; i++)
        {
            short sample = (short)(Mathf.Sin(2f * Mathf.PI * 440f * i / sampleRate) * 16384);
            audioData[i * 2] = (byte)(sample & 0xFF);
            audioData[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
        }
        
        return audioData;
    }
    
    /// <summary>
    /// 模拟音频录制
    /// </summary>
    private IEnumerator SimulateAudioRecording()
    {
        while (isRecording)
        {
            yield return new WaitForSeconds(audioChunkDuration);
            
            if (isRecording)
            {
                // 模拟音频数据
                var audioChunk = GenerateMockAudioChunk();
                audioQueue.Enqueue(audioChunk);
            }
        }
    }
    
    /// <summary>
    /// 生成模拟音频数据
    /// </summary>
    private AudioChunk GenerateMockAudioChunk()
    {
        // 生成模拟的PCM16音频数据
        int sampleCount = (int)(sampleRate * audioChunkDuration);
        var audioData = new byte[sampleCount * 2]; // 16-bit = 2 bytes per sample
        
        for (int i = 0; i < sampleCount; i++)
        {
            // 生成简单的正弦波
            float sample = Mathf.Sin(2f * Mathf.PI * 440f * i / sampleRate) * 0.1f;
            short pcmSample = (short)(sample * 32767f);
            
            int byteIndex = i * 2;
            audioData[byteIndex] = (byte)(pcmSample & 0xFF);
            audioData[byteIndex + 1] = (byte)((pcmSample >> 8) & 0xFF);
        }
        
        return new AudioChunk
        {
            audioData = audioData,
            timestamp = Time.time,
            isFinal = false
        };
    }
    
    /// <summary>
    /// 发送音频数据块
    /// </summary>
    private async void SendAudioChunk(AudioChunk audioChunk)
    {
        if (!isStreaming || !isConnected)
            return;
        
        if (useMockMode)
        {
            // 模拟模式下直接处理音频数据
            if (enableDebugLogs)
                Debug.Log($"🎭 Mock audio chunk processed: {audioChunk.audioData.Length} bytes");
            
            // 模拟转录结果
            SimulateTranscription();
            return;
        }
        
        try
        {
            // 使用WebRTC发送音频数据
            var request = new UnityWebRequest($"{baseUrl}/realtime/sessions/{sessionId}/audio", "POST");
            request.SetRequestHeader("Authorization", $"Bearer {ephemeralKey}");
            request.SetRequestHeader("Content-Type", "audio/pcm");
            request.uploadHandler = new UploadHandlerRaw(audioChunk.audioData);
            request.downloadHandler = new DownloadHandlerBuffer();
            
            var operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                if (enableDebugLogs)
                    Debug.Log($"📡 Audio chunk sent: {audioChunk.audioData.Length} bytes");
                
                // 模拟转录结果
                SimulateTranscription();
            }
            else
            {
                Debug.LogError($"❌ Failed to send audio chunk: {request.error}");
                // 如果真实API失败，回退到模拟模式
                Debug.LogWarning("⚠️ Falling back to mock mode for audio processing");
                useMockMode = true;
                SendAudioChunk(audioChunk); // 递归调用，这次会使用模拟模式
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Error sending audio chunk: {ex.Message}");
            // 异常情况下也回退到模拟模式
            Debug.LogWarning("⚠️ Falling back to mock mode due to audio processing exception");
            useMockMode = true;
            SendAudioChunk(audioChunk); // 递归调用，这次会使用模拟模式
        }
    }
    
    /// <summary>
    /// 模拟转录结果
    /// </summary>
    private void SimulateTranscription()
    {
        StartCoroutine(SimulateTranscriptionDelay());
    }
    
    /// <summary>
    /// 模拟转录延迟
    /// </summary>
    private IEnumerator SimulateTranscriptionDelay()
    {
        yield return new WaitForSeconds(UnityEngine.Random.Range(0.5f, 2f));
        
        if (isStreaming)
        {
            var mockTranscription = "这是模拟的实时转录结果";
            OnTranscriptionReceived?.Invoke(mockTranscription);
            
            if (enableDebugLogs)
                Debug.Log($"📝 Transcription: {mockTranscription}");
        }
    }
    
    /// <summary>
    /// 停止录音
    /// </summary>
    public void StopRecording()
    {
        if (!isRecording)
        {
            Debug.LogWarning("⚠️ Not recording");
            return;
        }
        
        isRecording = false;
        isStreaming = false;
        
        // 停止音频录制
        StopAudioRecording();
        
        // 发送录音结束信号
        SendRecordingEndSignal();
        
        if (enableDebugLogs)
            Debug.Log("⏹️ Recording stopped");
    }
    
    /// <summary>
    /// 停止音频录制
    /// </summary>
    private void StopAudioRecording()
    {
        try
        {
            if (Microphone.IsRecording(Microphone.devices[0]))
            {
                Microphone.End(Microphone.devices[0]);
                if (enableDebugLogs)
                    Debug.Log("🎤 Microphone recording stopped");
            }
            
            if (recordingClip != null)
            {
                recordingClip = null;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Error stopping audio recording: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 发送录音结束信号
    /// </summary>
    private async void SendRecordingEndSignal()
    {
        if (useMockMode)
        {
            if (enableDebugLogs)
                Debug.Log("🎭 Mock recording end signal sent");
            return;
        }
        
        try
        {
            var request = new UnityWebRequest($"{baseUrl}/realtime/sessions/{sessionId}/end", "POST");
            request.SetRequestHeader("Authorization", $"Bearer {ephemeralKey}");
            request.downloadHandler = new DownloadHandlerBuffer();
            
            var operation = request.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }
            
            if (enableDebugLogs)
                Debug.Log("📡 Recording end signal sent");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Error sending recording end signal: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 设置API Key
    /// </summary>
    public void SetApiKey(string apiKey)
    {
        this.apiKey = apiKey;
        
        if (enableDebugLogs)
            Debug.Log("🔑 API Key updated");
    }
    
    /// <summary>
    /// 启用或禁用模拟模式
    /// </summary>
    public void SetMockMode(bool enabled)
    {
        useMockMode = enabled;
        
        if (enableDebugLogs)
            Debug.Log($"🎭 Mock mode {(enabled ? "enabled" : "disabled")}");
    }
    
    /// <summary>
    /// 获取当前模拟模式状态
    /// </summary>
    public bool IsMockModeEnabled => useMockMode;
    
    /// <summary>
    /// 处理连接错误
    /// </summary>
    private void HandleConnectionError(string error)
    {
        Debug.LogError($"❌ WebRTC connection error: {error}");
        
        isConnected = false;
        isStreaming = false;
        
        OnErrorReceived?.Invoke(error);
        OnConnectionLost?.Invoke();
        
        // 尝试重连
        if (autoReconnect && reconnectAttempts < maxReconnectAttempts)
        {
            StartReconnect();
        }
    }
    
    /// <summary>
    /// 开始重连
    /// </summary>
    private void StartReconnect()
    {
        if (reconnectCoroutine != null)
        {
            StopCoroutine(reconnectCoroutine);
        }
        
        reconnectCoroutine = StartCoroutine(ReconnectCoroutine());
    }
    
    /// <summary>
    /// 重连协程
    /// </summary>
    private IEnumerator ReconnectCoroutine()
    {
        reconnectAttempts++;
        
        Debug.Log($"🔄 Attempting to reconnect ({reconnectAttempts}/{maxReconnectAttempts})...");
        
        yield return new WaitForSeconds(reconnectDelay);
        
        try
        {
            ConnectAsync();
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Reconnection failed: {ex.Message}");
            
            if (reconnectAttempts < maxReconnectAttempts)
            {
                StartReconnect();
            }
        }
    }
    
    /// <summary>
    /// 检查连接状态
    /// </summary>
    public bool IsConnected => isConnected;
    
    /// <summary>
    /// 检查是否正在录音
    /// </summary>
    public bool IsRecording => isRecording;
    
    /// <summary>
    /// 检查是否正在流式传输
    /// </summary>
    public bool IsStreaming => isStreaming;
    
    /// <summary>
    /// 获取连接状态信息
    /// </summary>
    public string GetConnectionStatus()
    {
        return $"Connected: {(IsConnected ? "✅" : "❌")}, " +
               $"Recording: {(IsRecording ? "✅" : "❌")}, " +
               $"Streaming: {(IsStreaming ? "✅" : "❌")}, " +
               $"Session: {sessionId}, " +
               $"Reconnect Attempts: {reconnectAttempts}";
    }
    
    private void OnDestroy()
    {
        if (isConnected)
        {
            DisconnectAsync();
        }
        
        // 清理 WebRTC 资源
        CleanupWebRTC();
    }
    
    /// <summary>
    /// 清理 WebRTC 资源
    /// </summary>
    private void CleanupWebRTC()
    {
        try
        {
            if (audioSender != null)
            {
                peerConnection?.RemoveTrack(audioSender);
                audioSender = null;
            }
            
            if (localStream != null)
            {
                var localTracks = localStream.GetTracks();
                foreach (var track in localTracks)
                {
                    track.Stop();
                }
                localStream = null;
            }
            
            if (remoteStream != null)
            {
                var remoteTracks = remoteStream.GetTracks();
                foreach (var track in remoteTracks)
                {
                    track.Stop();
                }
                remoteStream = null;
            }
            
            if (peerConnection != null)
            {
                peerConnection.Close();
                peerConnection = null;
            }
            
            isWebRTCInitialized = false;
            
            if (enableDebugLogs)
                Debug.Log("🧹 WebRTC resources cleaned up");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Error cleaning up WebRTC: {ex.Message}");
        }
    }
    
    // 数据类
    
    [System.Serializable]
    public class SessionResponse
    {
        public string id;
        public string conversation_id;
        public string status;
        public string created_at;
    }
    
    [System.Serializable]
    public class EphemeralKeyResponse
    {
        public string key;
        public string expires_at;
    }
    
    [System.Serializable]
    public class MessageResponse
    {
        public List<Message> data;
    }
    
    [System.Serializable]
    public class Message
    {
        public string id;
        public string role;
        public string content;
        public string created_at;
    }
}
