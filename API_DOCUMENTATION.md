# 医疗助手项目 API 接口文档

## 概述

本文档详细描述了医疗助手项目中使用的所有API接口，包括OpenAI API、后端服务API以及内部模块接口。

## OpenAI API 集成

### 1. OpenAI Whisper API (语音识别)

#### 接口信息
- **基础URL**: `https://api.openai.com/v1/audio/transcriptions`
- **方法**: `POST`
- **认证**: Bearer Token
- **内容类型**: `multipart/form-data`

#### 请求参数
```json
{
  "file": "audio_file.wav",        // 音频文件 (WAV, MP3, MP4, M4A, MPEG, MPGA, WEBM)
  "model": "whisper-1",           // 模型名称
  "response_format": "json",      // 响应格式
  "temperature": 0,               // 温度参数 (0-1)
  "language": "zh",              // 语言代码 (可选)
  "prompt": "医疗相关对话"        // 提示词 (可选)
}
```

#### 响应格式
```json
{
  "text": "用户说的问题内容"
}
```

#### 实现代码
```csharp
public IEnumerator Transcribe(string filePath, string apiKey, Action<string> onResult)
{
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
        Debug.LogError("Whisper API 请求失败: " + request.error);
        onResult?.Invoke("");
    }
}
```

### 2. OpenAI TTS API (语音合成)

#### 接口信息
- **基础URL**: `https://api.openai.com/v1/audio/speech`
- **方法**: `POST`
- **认证**: Bearer Token
- **内容类型**: `application/json`

#### 请求参数
```json
{
  "model": "tts-1",              // 模型名称
  "input": "要合成的文本内容",     // 输入文本
  "voice": "fable",              // 语音风格
  "response_format": "mp3",      // 输出格式
  "speed": 1.0                   // 语速 (0.25-4.0)
}
```

#### 语音风格选项
| 风格 | 描述 | 适用场景 |
|------|------|----------|
| `alloy` | 中性、专业 | 通用对话、技术支持 |
| `echo` | 清晰、友好 | 客服、教育 |
| `fable` | 温暖、亲切 | 医疗健康、心理咨询 |
| `onyx` | 深沉、权威 | 新闻播报、正式场合 |
| `nova` | 年轻、活力 | 娱乐、游戏 |
| `shimmer` | 柔和、优雅 | 情感对话、艺术 |

#### 实现代码
```csharp
public IEnumerator Generate(string text, string filename, string apiKey, string voice, Action onComplete = null)
{
    string json = JsonUtility.ToJson(new TTSRequest
    {
        model = "tts-1",
        input = text,
        voice = voice,
        response_format = "mp3"
    });
    
    byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
    
    UnityWebRequest request = new UnityWebRequest(TTS_URL, "POST");
    request.uploadHandler = new UploadHandlerRaw(bodyRaw);
    request.downloadHandler = new DownloadHandlerBuffer();
    request.SetRequestHeader("Authorization", $"Bearer {apiKey}");
    request.SetRequestHeader("Content-Type", "application/json");
    
    yield return request.SendWebRequest();
    
    if (request.result == UnityWebRequest.Result.Success)
    {
        byte[] audioData = request.downloadHandler.data;
        string fullPath = Path.Combine(Application.persistentDataPath, filename);
        File.WriteAllBytes(fullPath, audioData);
        onComplete?.Invoke();
    }
}
```

### 3. OpenAI Assistants API (AI对话)

#### 接口信息
- **基础URL**: `https://api.openai.com/v1/assistants`
- **方法**: `POST`
- **认证**: Bearer Token
- **内容类型**: `application/json`

#### 3.1 创建对话线程
```http
POST /v1/threads
Authorization: Bearer {api_key}
OpenAI-Beta: assistants=v2
Content-Type: application/json

{}
```

#### 响应格式
```json
{
  "id": "thread_abc123",
  "object": "thread",
  "created_at": 1699127695,
  "metadata": {}
}
```

#### 3.2 添加用户消息
```http
POST /v1/threads/{thread_id}/messages
Authorization: Bearer {api_key}
OpenAI-Beta: assistants=v2
Content-Type: application/json

{
  "role": "user",
  "content": "用户的问题内容"
}
```

#### 3.3 运行助手
```http
POST /v1/threads/{thread_id}/runs
Authorization: Bearer {api_key}
OpenAI-Beta: assistants=v2
Content-Type: application/json

{
  "assistant_id": "asst_abc123",
  "stream": true
}
```

#### 3.4 流式响应处理
```csharp
private async Task RunAssistantWithStream(string threadId, string assistantId, string apiKey, Action<string> onChunk, Action onComplete)
{
    using var client = new HttpClient();
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    client.DefaultRequestHeaders.Add("OpenAI-Beta", "assistants=v2");
    
    var runJson = $"{{\"assistant_id\": \"{assistantId}\", \"stream\": true}}";
    var content = new StringContent(runJson, Encoding.UTF8, "application/json");
    
    var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.openai.com/v1/threads/{threadId}/runs") { Content = content };
    using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    
    if (!response.IsSuccessStatusCode) return;
    
    using var stream = await response.Content.ReadAsStreamAsync();
    using var reader = new StreamReader(stream);
    
    string line;
    while ((line = await reader.ReadLineAsync()) != null)
    {
        if (line.StartsWith("data: "))
        {
            string data = line.Substring(6);
            if (data == "[DONE]")
            {
                onComplete?.Invoke();
                break;
            }
            
            try
            {
                var jsonData = JsonConvert.DeserializeObject<dynamic>(data);
                if (jsonData?.data?[0]?.content?[0]?.text?.value != null)
                {
                    string text = jsonData.data[0].content[0].text.value;
                    onChunk?.Invoke(text);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("解析流式响应失败: " + ex.Message);
            }
        }
    }
}
```

## 后端服务 API

### 1. 用户认证 API

#### 1.1 用户登录
```http
POST /api/auth/login
Content-Type: application/json

{
  "username": "用户名",
  "password": "密码"
}
```

#### 响应格式
```json
{
  "success": true,
  "token": "jwt_token_here",
  "user": {
    "id": "user_123",
    "username": "用户名",
    "role": "user"
  }
}
```

#### 1.2 用户注册
```http
POST /api/auth/register
Content-Type: application/json

{
  "username": "新用户名",
  "password": "密码",
  "email": "邮箱地址"
}
```

### 2. 对话历史 API

#### 2.1 获取对话历史
```http
GET /api/history/{username}
Authorization: Bearer {token}
```

#### 响应格式
```json
{
  "success": true,
  "data": [
    {
      "id": "chat_123",
      "userText": "用户问题",
      "assistantText": "AI回复",
      "timestamp": "2024-01-01T12:00:00Z",
      "classification": "medical"
    }
  ]
}
```

#### 2.2 保存对话记录
```http
POST /api/history
Authorization: Bearer {token}
Content-Type: application/json

{
  "username": "用户名",
  "userText": "用户问题",
  "assistantText": "AI回复",
  "classification": "medical"
}
```

### 3. 系统配置 API

#### 3.1 获取系统配置
```http
GET /api/config
Authorization: Bearer {token}
```

#### 响应格式
```json
{
  "audio": {
    "sampleRate": 44100,
    "minDuration": 0.5,
    "maxDuration": 30.0
  },
  "ai": {
    "defaultModel": "gpt-4",
    "maxTokens": 1000,
    "temperature": 0.7
  },
  "security": {
    "sessionTimeout": 3600,
    "rateLimit": 100
  }
}
```

## 内部模块接口

### 1. 语音录制接口

#### SmartRecorder 接口
```csharp
public interface ISmartRecorder
{
    /// <summary>
    /// 开始录音
    /// </summary>
    /// <param name="fileName">文件名</param>
    /// <returns>录音文件路径</returns>
    string StartRecording(string fileName);
    
    /// <summary>
    /// 停止录音
    /// </summary>
    /// <param name="savedPath">保存的文件路径</param>
    /// <returns>是否成功保存</returns>
    bool StopRecording(out string savedPath);
    
    /// <summary>
    /// 是否正在录音
    /// </summary>
    bool IsRecording { get; }
}
```

#### 实现类
```csharp
public class SmartRecorder : MonoBehaviour, ISmartRecorder
{
    private AudioClip recordingClip;
    private int sampleRate = 44100;
    private string microphoneDevice = null;
    private bool isRecording = false;
    private float startTime;
    private string currentFilePath;
    
    public bool IsRecording => isRecording;
    
    public string StartRecording(string fileName)
    {
        if (isRecording) return null;
        
        isRecording = true;
        startTime = Time.time;
        recordingClip = Microphone.Start(microphoneDevice, false, 30, sampleRate);
        currentFilePath = Application.persistentDataPath + "/" + fileName + ".wav";
        
        return currentFilePath;
    }
    
    public bool StopRecording(out string savedPath)
    {
        if (!isRecording)
        {
            savedPath = null;
            return false;
        }
        
        isRecording = false;
        Microphone.End(microphoneDevice);
        
        float elapsed = Time.time - startTime;
        if (elapsed >= 0.5f)
        {
            SavWav.Save(Path.GetFileNameWithoutExtension(currentFilePath), recordingClip);
            savedPath = currentFilePath;
            return true;
        }
        
        savedPath = null;
        return false;
    }
}
```

### 2. 音频播放接口

#### AudioPlayer 接口
```csharp
public interface IAudioPlayer
{
    /// <summary>
    /// 播放音频文件
    /// </summary>
    /// <param name="filename">文件名</param>
    /// <param name="onComplete">播放完成回调</param>
    void Play(string filename, Action onComplete = null);
    
    /// <summary>
    /// 获取待播放队列数量
    /// </summary>
    /// <returns>队列中的音频数量</returns>
    int GetPendingCount();
    
    /// <summary>
    /// 停止当前播放
    /// </summary>
    void Stop();
    
    /// <summary>
    /// 设置音量
    /// </summary>
    /// <param name="volume">音量值 (0-1)</param>
    void SetVolume(float volume);
}
```

### 3. AI助手接口

#### OpenAIStreamedAssistant 接口
```csharp
public interface IAIAssistant
{
    /// <summary>
    /// 流式对话接口
    /// </summary>
    /// <param name="userMessage">用户消息</param>
    /// <param name="classification">分类</param>
    /// <param name="onChunk">文本块回调</param>
    /// <param name="onComplete">完成回调</param>
    void AskStreamed(string userMessage, string classification, Action<string> onChunk, Action onComplete);
    
    /// <summary>
    /// 设置API密钥
    /// </summary>
    /// <param name="apiKey">OpenAI API密钥</param>
    void SetApiKey(string apiKey);
    
    /// <summary>
    /// 设置助手ID
    /// </summary>
    /// <param name="assistantId">助手ID</param>
    void SetAssistantId(string assistantId);
}
```

## 错误处理

### 1. 错误码定义

```csharp
public enum ErrorCode
{
    // 成功
    Success = 0,
    
    // 网络错误 (1000-1999)
    NetworkError = 1000,
    Timeout = 1001,
    ConnectionFailed = 1002,
    
    // API错误 (2000-2999)
    ApiKeyInvalid = 2000,
    RateLimitExceeded = 2001,
    QuotaExceeded = 2002,
    ModelNotFound = 2003,
    
    // 音频错误 (3000-3999)
    AudioFileNotFound = 3000,
    AudioFormatNotSupported = 3001,
    RecordingFailed = 3002,
    PlaybackFailed = 3003,
    
    // 系统错误 (4000-4999)
    InternalError = 4000,
    ConfigurationError = 4001,
    PermissionDenied = 4002
}
```

### 2. 错误响应格式

```json
{
  "success": false,
  "error": {
    "code": 2000,
    "message": "API密钥无效",
    "details": "请检查API密钥是否正确设置"
  },
  "timestamp": "2024-01-01T12:00:00Z"
}
```

### 3. 错误处理实现

```csharp
public class ErrorHandler
{
    public static void HandleError(ErrorCode errorCode, string message = null)
    {
        string errorMessage = message ?? GetErrorMessage(errorCode);
        
        switch (errorCode)
        {
            case ErrorCode.NetworkError:
                Debug.LogWarning($"网络错误: {errorMessage}");
                // 显示网络错误提示
                break;
                
            case ErrorCode.ApiKeyInvalid:
                Debug.LogError($"API错误: {errorMessage}");
                // 提示用户检查API配置
                break;
                
            case ErrorCode.AudioFileNotFound:
                Debug.LogError($"音频错误: {errorMessage}");
                // 提示用户重新录音
                break;
                
            default:
                Debug.LogError($"系统错误: {errorMessage}");
                break;
        }
    }
    
    private static string GetErrorMessage(ErrorCode errorCode)
    {
        return errorCode switch
        {
            ErrorCode.NetworkError => "网络连接失败，请检查网络设置",
            ErrorCode.Timeout => "请求超时，请稍后重试",
            ErrorCode.ApiKeyInvalid => "API密钥无效，请检查配置",
            ErrorCode.RateLimitExceeded => "请求频率过高，请稍后重试",
            ErrorCode.AudioFileNotFound => "音频文件未找到",
            ErrorCode.AudioFormatNotSupported => "不支持的音频格式",
            _ => "未知错误"
        };
    }
}
```

## 配置管理

### 1. 配置文件结构

```json
{
  "openai": {
    "apiKey": "your-api-key-here",
    "assistantId": "asst_abc123",
    "model": "gpt-4",
    "maxTokens": 1000,
    "temperature": 0.7
  },
  "audio": {
    "sampleRate": 44100,
    "minDuration": 0.5,
    "maxDuration": 30.0,
    "voice": "fable"
  },
  "backend": {
    "baseUrl": "https://metaquestprojectbackend.onrender.com",
    "timeout": 30,
    "retryCount": 3
  },
  "security": {
    "sessionTimeout": 3600,
    "encryptApiKey": true
  }
}
```

### 2. 配置加载接口

```csharp
public interface IConfigurationManager
{
    /// <summary>
    /// 加载配置文件
    /// </summary>
    /// <param name="configPath">配置文件路径</param>
    /// <returns>是否加载成功</returns>
    bool LoadConfiguration(string configPath);
    
    /// <summary>
    /// 获取配置值
    /// </summary>
    /// <typeparam name="T">配置值类型</typeparam>
    /// <param name="key">配置键</param>
    /// <param name="defaultValue">默认值</param>
    /// <returns>配置值</returns>
    T GetValue<T>(string key, T defaultValue = default);
    
    /// <summary>
    /// 设置配置值
    /// </summary>
    /// <typeparam name="T">配置值类型</typeparam>
    /// <param name="key">配置键</param>
    /// <param name="value">配置值</param>
    void SetValue<T>(string key, T value);
    
    /// <summary>
    /// 保存配置到文件
    /// </summary>
    /// <param name="configPath">配置文件路径</param>
    /// <returns>是否保存成功</returns>
    bool SaveConfiguration(string configPath);
}
```

## 性能监控

### 1. API性能指标

```csharp
public class ApiPerformanceMonitor
{
    private Dictionary<string, List<float>> responseTimes = new();
    private Dictionary<string, int> requestCounts = new();
    private Dictionary<string, int> errorCounts = new();
    
    /// <summary>
    /// 记录API请求
    /// </summary>
    /// <param name="apiName">API名称</param>
    /// <param name="responseTime">响应时间</param>
    /// <param name="isSuccess">是否成功</param>
    public void RecordApiCall(string apiName, float responseTime, bool isSuccess)
    {
        if (!responseTimes.ContainsKey(apiName))
        {
            responseTimes[apiName] = new List<float>();
            requestCounts[apiName] = 0;
            errorCounts[apiName] = 0;
        }
        
        responseTimes[apiName].Add(responseTime);
        requestCounts[apiName]++;
        
        if (!isSuccess)
        {
            errorCounts[apiName]++;
        }
    }
    
    /// <summary>
    /// 获取API性能报告
    /// </summary>
    /// <returns>性能报告</returns>
    public Dictionary<string, object> GetPerformanceReport()
    {
        var report = new Dictionary<string, object>();
        
        foreach (var apiName in responseTimes.Keys)
        {
            var times = responseTimes[apiName];
            var avgTime = times.Average();
            var maxTime = times.Max();
            var minTime = times.Min();
            
            report[apiName] = new
            {
                TotalRequests = requestCounts[apiName],
                ErrorCount = errorCounts[apiName],
                SuccessRate = (float)(requestCounts[apiName] - errorCounts[apiName]) / requestCounts[apiName],
                AverageResponseTime = avgTime,
                MaxResponseTime = maxTime,
                MinResponseTime = minTime
            };
        }
        
        return report;
    }
}
```

## 安全考虑

### 1. API密钥管理

```csharp
public class ApiKeyManager
{
    private const string ENCRYPTION_KEY = "your-encryption-key";
    
    /// <summary>
    /// 加密API密钥
    /// </summary>
    /// <param name="apiKey">原始API密钥</param>
    /// <returns>加密后的密钥</returns>
    public string EncryptApiKey(string apiKey)
    {
        // 实现AES加密
        byte[] keyBytes = Encoding.UTF8.GetBytes(ENCRYPTION_KEY);
        using (var aes = Aes.Create())
        {
            aes.Key = keyBytes;
            aes.IV = new byte[16];
            
            using (var encryptor = aes.CreateEncryptor())
            using (var ms = new MemoryStream())
            {
                using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                using (var sw = new StreamWriter(cs))
                {
                    sw.Write(apiKey);
                }
                return Convert.ToBase64String(ms.ToArray());
            }
        }
    }
    
    /// <summary>
    /// 解密API密钥
    /// </summary>
    /// <param name="encryptedKey">加密后的密钥</param>
    /// <returns>原始API密钥</returns>
    public string DecryptApiKey(string encryptedKey)
    {
        // 实现AES解密
        byte[] keyBytes = Encoding.UTF8.GetBytes(ENCRYPTION_KEY);
        byte[] encryptedBytes = Convert.FromBase64String(encryptedKey);
        
        using (var aes = Aes.Create())
        {
            aes.Key = keyBytes;
            aes.IV = new byte[16];
            
            using (var decryptor = aes.CreateDecryptor())
            using (var ms = new MemoryStream(encryptedBytes))
            using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
            using (var sr = new StreamReader(cs))
            {
                return sr.ReadToEnd();
            }
        }
    }
}
```

### 2. 请求频率限制

```csharp
public class RateLimiter
{
    private Dictionary<string, Queue<DateTime>> requestHistory = new();
    private readonly int maxRequests;
    private readonly TimeSpan timeWindow;
    
    public RateLimiter(int maxRequests, TimeSpan timeWindow)
    {
        this.maxRequests = maxRequests;
        this.timeWindow = timeWindow;
    }
    
    /// <summary>
    /// 检查是否允许请求
    /// </summary>
    /// <param name="identifier">请求标识符</param>
    /// <returns>是否允许请求</returns>
    public bool AllowRequest(string identifier)
    {
        var now = DateTime.UtcNow;
        
        if (!requestHistory.ContainsKey(identifier))
        {
            requestHistory[identifier] = new Queue<DateTime>();
        }
        
        var queue = requestHistory[identifier];
        
        // 移除过期的请求记录
        while (queue.Count > 0 && now - queue.Peek() > timeWindow)
        {
            queue.Dequeue();
        }
        
        // 检查是否超过限制
        if (queue.Count >= maxRequests)
        {
            return false;
        }
        
        // 记录当前请求
        queue.Enqueue(now);
        return true;
    }
}
```

## 总结

本文档详细描述了医疗助手项目的所有API接口，包括：

1. **OpenAI API集成**: Whisper、TTS、Assistants API的完整实现
2. **后端服务API**: 用户认证、对话历史、系统配置等接口
3. **内部模块接口**: 语音录制、音频播放、AI助手等核心接口
4. **错误处理**: 统一的错误码定义和处理机制
5. **配置管理**: 灵活的配置加载和管理系统
6. **性能监控**: API性能指标收集和分析
7. **安全考虑**: API密钥加密、请求频率限制等安全措施

这些接口设计遵循了RESTful API设计原则，提供了完整的错误处理、性能监控和安全保护，为项目的稳定运行和后续扩展奠定了坚实基础。
