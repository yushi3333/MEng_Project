# 医疗助手项目技术架构详细文档

## 系统架构概览

### 1. 整体架构图

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│                                Unity 应用层                                      │
├─────────────────────────────────────────────────────────────────────────────────┤
│  UI层                                                                           │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌─────────────┐              │
│  │LoginRegister│ │MedicalScene │ │ChatUIManager│ │HoldToRecord │              │
│  └─────────────┘ └─────────────┘ └─────────────┘ └─────────────┘              │
├─────────────────────────────────────────────────────────────────────────────────┤
│  业务逻辑层                                                                     │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌─────────────┐              │
│  │MedicalAssis│ │OpenAIStream │ │OpenAIRouter │ │ChatLogger   │              │
│  │    tant    │ │  Assistant  │ │             │ │             │              │
│  └─────────────┘ └─────────────┘ └─────────────┘ └─────────────┘              │
├─────────────────────────────────────────────────────────────────────────────────┤
│  语音处理层                                                                     │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌─────────────┐              │
│  │SmartRecorder│ │OpenAIWhisper│ │TextToSpeech │ │AudioPlayer  │              │
│  └─────────────┘ └─────────────┘ └─────────────┘ └─────────────┘              │
├─────────────────────────────────────────────────────────────────────────────────┤
│  基础设施层                                                                     │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌─────────────┐              │
│  │SavWav      │ │AudioRecorder│ │UnityWebReq  │ │PlayerPrefs  │              │
│  └─────────────┘ └─────────────┘ └─────────────┘ └─────────────┘              │
├─────────────────────────────────────────────────────────────────────────────────┤
│  外部服务层                                                                     │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌─────────────┐              │
│  │OpenAI GPT  │ │OpenAI Whisper│ │OpenAI TTS  │ │Backend API  │              │
│  │   API      │ │     API      │ │   API      │ │             │              │
│  └─────────────┘ └─────────────┘ └─────────────┘ └─────────────┘              │
└─────────────────────────────────────────────────────────────────────────────────┘
```

### 2. 模块依赖关系图

```mermaid
graph TD
    A[MedicalAssistant] --> B[SmartRecorder]
    A --> C[OpenAIWhisper]
    A --> D[TextToSpeech]
    A --> E[AudioPlayer]
    A --> F[OpenAIStreamedAssistant]
    A --> G[ChatLogger]
    
    B --> H[SavWav]
    B --> I[Unity Microphone]
    
    C --> J[OpenAI Whisper API]
    
    D --> K[OpenAI TTS API]
    D --> E
    
    E --> L[Unity AudioSource]
    
    F --> M[OpenAI Assistants API]
    
    G --> N[Backend API]
    
    O[HoldToRecord] --> A
    P[ChatUIManager] --> A
```

## 核心模块详细设计

### 1. MedicalAssistant 核心控制器

#### 类图
```mermaid
classDiagram
    class MedicalAssistant {
        +string apiKey
        +Animator assistantAnimator
        +SmartRecorder smartRecorder
        +OpenAIWhisper whisper
        +TextToSpeech tts
        +AudioPlayer audioPlayer
        +OpenAIStreamedAssistant streamedAssistant
        +ChatLogger chatLogger
        +string username
        -string conversationHistory
        -string rolePrompt
        -bool isPressing
        -string currentFilePath
        
        +StartInteraction()
        +OnPressStart()
        +OnPressRelease()
        -HandleTranscription()
        -LoadConversationHistory()
        -WaitUntilAudioFinished()
        -CleanupRecordingFiles()
        +CleanupAllAudioFiles()
    }
    
    MedicalAssistant --> SmartRecorder
    MedicalAssistant --> OpenAIWhisper
    MedicalAssistant --> TextToSpeech
    MedicalAssistant --> AudioPlayer
    MedicalAssistant --> OpenAIStreamedAssistant
    MedicalAssistant --> ChatLogger
```

#### 状态机图
```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Recording : OnPressStart
    Recording --> Processing : OnPressRelease
    Processing --> Speaking : AI Response
    Speaking --> Idle : Audio Complete
    Speaking --> Speaking : Next Chunk
```

### 2. 语音处理模块架构

#### 语音录制流程
```mermaid
sequenceDiagram
    participant User
    participant HoldToRecord
    participant MedicalAssistant
    participant SmartRecorder
    participant SavWav
    
    User->>HoldToRecord: Press Down
    HoldToRecord->>MedicalAssistant: OnPressStart()
    MedicalAssistant->>SmartRecorder: StartRecording()
    SmartRecorder->>SmartRecorder: Microphone.Start()
    
    User->>HoldToRecord: Release
    HoldToRecord->>MedicalAssistant: OnPressRelease()
    MedicalAssistant->>SmartRecorder: StopRecording()
    SmartRecorder->>SavWav: Save()
    SavWav-->>SmartRecorder: File Path
    SmartRecorder-->>MedicalAssistant: Success + Path
```

#### 语音识别和合成流程
```mermaid
sequenceDiagram
    participant MedicalAssistant
    participant OpenAIWhisper
    participant OpenAI API
    participant OpenAIStreamedAssistant
    participant TextToSpeech
    participant AudioPlayer
    
    MedicalAssistant->>OpenAIWhisper: Transcribe()
    OpenAIWhisper->>OpenAI API: Whisper Request
    OpenAI API-->>OpenAIWhisper: Text Result
    OpenAIWhisper-->>MedicalAssistant: Transcription
    
    MedicalAssistant->>OpenAIStreamedAssistant: AskStreamedChatAPI()
    OpenAIStreamedAssistant->>OpenAI API: GPT Request
    OpenAI API-->>OpenAIStreamedAssistant: Stream Response
    
    loop For each chunk
        OpenAIStreamedAssistant-->>MedicalAssistant: Text Chunk
        MedicalAssistant->>TextToSpeech: StreamAndPlay()
        TextToSpeech->>OpenAI API: TTS Request
        OpenAI API-->>TextToSpeech: Audio Data
        TextToSpeech->>AudioPlayer: Play()
    end
```

### 3. AI对话模块设计

#### OpenAIStreamedAssistant 类图
```mermaid
classDiagram
    class OpenAIStreamedAssistant {
        +string apiKey
        +string assistantId
        
        +AskStreamed(userMessage, classification, onChunk, onComplete)
        +AskStreamed(userMessage, onChunk, onComplete)
        -CreateThread()
        -AddUserMessage(threadId, userMessage)
        -RunAssistantWithStream(threadId, assistantId, apiKey, onChunk, onComplete)
    }
    
    class ThreadResponse {
        +string id
    }
    
    class RunResponse {
        +string id
        +string status
    }
    
    OpenAIStreamedAssistant --> ThreadResponse
    OpenAIStreamedAssistant --> RunResponse
```

#### 流式处理状态图
```mermaid
stateDiagram-v2
    [*] --> CreatingThread
    CreatingThread --> AddingMessage : Thread Created
    AddingMessage --> RunningAssistant : Message Added
    RunningAssistant --> Streaming : Assistant Started
    Streaming --> Completed : All Chunks Processed
    Streaming --> Streaming : Next Chunk
    Completed --> [*]
```

### 4. 数据流架构

#### 数据流图
```mermaid
graph LR
    A[用户语音输入] --> B[音频录制]
    B --> C[WAV文件保存]
    C --> D[Whisper API]
    D --> E[文本转录]
    E --> F[GPT处理]
    F --> G[流式响应]
    G --> H[TTS合成]
    H --> I[音频播放]
    I --> J[文件清理]
    J --> K[历史记录]
```

#### 数据存储架构
```
┌─────────────────────────────────────────────────────────────────┐
│                        数据存储层                               │
├─────────────────────────────────────────────────────────────────┤
│  本地存储                    │  云端存储                        │
│  ┌─────────────────────┐    │  ┌─────────────────────────┐    │
│  │ PlayerPrefs         │    │  │ 用户认证信息             │    │
│  │ - username          │    │  │ - 用户ID                 │    │
│  │ - session data      │    │  │ - 权限级别               │    │
│  └─────────────────────┘    │  └─────────────────────────┘    │
│  ┌─────────────────────┐    │  ┌─────────────────────────┐    │
│  │ 临时音频文件         │    │  │ 对话历史记录             │    │
│  │ - user_input.wav    │    │  │ - 用户问题               │    │
│  │ - chunk_*.mp3       │    │  │ - AI回复                 │    │
│  └─────────────────────┘    │  │ - 时间戳                 │    │
│  ┌─────────────────────┐    │  └─────────────────────────┘    │
│  │ 应用配置             │    │  ┌─────────────────────────┐    │
│  │ - API配置            │    │  │ 系统配置                 │    │
│  │ - 用户偏好           │    │  │ - 功能开关               │    │
│  └─────────────────────┘    │  │ - 性能参数               │    │
└─────────────────────────────────────────────────────────────────┘
```

## 系统交互流程

### 1. 完整用户交互流程

```mermaid
flowchart TD
    A[用户启动应用] --> B[登录/注册]
    B --> C[进入主界面]
    C --> D[按下录音按钮]
    D --> E[开始录音]
    E --> F[用户说话]
    F --> G[松开按钮]
    G --> H[停止录音]
    H --> I[保存音频文件]
    I --> J[调用Whisper API]
    J --> K[语音转文字]
    K --> L[调用GPT API]
    L --> M[AI生成回复]
    M --> N[流式TTS合成]
    N --> O[音频播放]
    O --> P[清理临时文件]
    P --> Q[记录对话历史]
    Q --> R[等待下次交互]
    R --> D
```

### 2. 错误处理流程

```mermaid
flowchart TD
    A[操作开始] --> B{检查前置条件}
    B -->|失败| C[记录错误日志]
    B -->|成功| D[执行操作]
    D --> E{操作结果}
    E -->|成功| F[继续后续流程]
    E -->|失败| G[错误分类]
    G --> H{错误类型}
    H -->|网络错误| I[重试机制]
    H -->|API错误| J[用户提示]
    H -->|系统错误| K[降级处理]
    I --> L{重试次数}
    L -->|未超限| D
    L -->|超限| M[失败处理]
    J --> M
    K --> M
    M --> N[记录错误]
    N --> O[用户友好提示]
```

## 性能优化策略

### 1. 内存管理策略

```mermaid
graph TD
    A[音频文件生成] --> B[内存分配]
    B --> C[音频播放]
    C --> D{播放完成?}
    D -->|否| C
    D -->|是| E[释放内存]
    E --> F[删除文件]
    F --> G[清理引用]
    G --> H[GC优化]
```

### 2. 网络请求优化

```mermaid
graph LR
    A[请求开始] --> B[连接池检查]
    B --> C{可用连接?}
    C -->|是| D[复用连接]
    C -->|否| E[创建新连接]
    D --> F[发送请求]
    E --> F
    F --> G[响应处理]
    G --> H[连接归还]
```

## 安全架构设计

### 1. 安全层次图

```
┌─────────────────────────────────────────────────────────────────┐
│                        应用安全层                               │
├─────────────────────────────────────────────────────────────────┤
│  用户认证层                                                      │
│  ┌─────────────────────┐ ┌─────────────────────────────────┐  │
│  │ 用户名/密码验证      │ │ 会话管理                        │  │
│  │ 权限级别控制         │ │ Token验证                       │  │
│  └─────────────────────┘ └─────────────────────────────────┘  │
├─────────────────────────────────────────────────────────────────┤
│  数据传输层                                                      │
│  ┌─────────────────────┐ ┌─────────────────────────────────┐  │
│  │ HTTPS加密传输        │ │ API密钥管理                     │  │
│  │ 请求签名验证         │ │ 频率限制                        │  │
│  └─────────────────────┘ └─────────────────────────────────┘  │
├─────────────────────────────────────────────────────────────────┤
│  数据存储层                                                      │
│  ┌─────────────────────┐ ┌─────────────────────────────────┐  │
│  │ 本地数据加密         │ │ 云端数据保护                     │  │
│  │ 敏感信息脱敏         │ │ 访问权限控制                     │  │
│  └─────────────────────┘ └─────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

### 2. 权限控制矩阵

| 功能模块 | 匿名用户 | 普通用户 | 高级用户 | 管理员 |
|---------|---------|---------|---------|--------|
| 语音识别 | ❌ | ✅ | ✅ | ✅ |
| AI对话 | ❌ | ✅ | ✅ | ✅ |
| 历史记录 | ❌ | ✅ | ✅ | ✅ |
| 系统配置 | ❌ | ❌ | ✅ | ✅ |
| 用户管理 | ❌ | ❌ | ❌ | ✅ |

## 扩展性设计

### 1. 插件架构

```mermaid
graph TD
    A[核心系统] --> B[插件接口]
    B --> C[语音识别插件]
    B --> D[TTS插件]
    B --> E[AI模型插件]
    B --> F[存储插件]
    
    C --> G[Whisper]
    C --> H[Azure Speech]
    C --> I[Google Speech]
    
    D --> J[OpenAI TTS]
    D --> K[Azure TTS]
    D --> L[Google TTS]
    
    E --> M[GPT-4]
    E --> N[Claude]
    E --> O[Gemini]
```

### 2. 配置管理架构

```yaml
# 系统配置结构
system:
  audio:
    sample_rate: 44100
    min_duration: 0.5
    max_duration: 30.0
    supported_formats: ["wav", "mp3"]
  
  ai:
    default_model: "gpt-4"
    max_tokens: 1000
    temperature: 0.7
    timeout: 30
  
  security:
    api_key_encryption: true
    request_rate_limit: 100
    session_timeout: 3600
  
  storage:
    local_cache_size: "100MB"
    cloud_sync: true
    backup_frequency: "daily"
```

## 部署架构

### 1. 部署拓扑图

```mermaid
graph TB
    subgraph "客户端层"
        A[Meta Quest VR]
        B[Windows Desktop]
        C[macOS Desktop]
    end
    
    subgraph "网络层"
        D[CDN]
        E[负载均衡器]
    end
    
    subgraph "应用层"
        F[Unity应用]
        G[Web服务]
    end
    
    subgraph "服务层"
        H[OpenAI API]
        I[后端服务]
        J[数据库]
    end
    
    A --> D
    B --> D
    C --> D
    D --> E
    E --> F
    E --> G
    F --> H
    F --> I
    G --> I
    I --> J
```

### 2. 环境配置

```bash
# 开发环境
UNITY_VERSION=2022.3.0f1
API_BASE_URL=https://api.openai.com
BACKEND_URL=http://localhost:3000
DEBUG_MODE=true

# 生产环境
UNITY_VERSION=2022.3.0f1
API_BASE_URL=https://api.openai.com
BACKEND_URL=https://metaquestprojectbackend.onrender.com
DEBUG_MODE=false
```

## 监控和日志

### 1. 监控指标

```mermaid
graph LR
    A[系统监控] --> B[性能指标]
    A --> C[业务指标]
    A --> D[安全指标]
    
    B --> E[响应时间]
    B --> F[内存使用]
    B --> G[CPU使用率]
    
    C --> H[用户活跃度]
    C --> I[对话成功率]
    C --> J[API调用量]
    
    D --> K[异常登录]
    D --> L[API滥用]
    D --> M[数据泄露]
```

### 2. 日志级别

```csharp
public enum LogLevel
{
    Debug,      // 调试信息
    Info,       // 一般信息
    Warning,    // 警告信息
    Error,      // 错误信息
    Critical    // 严重错误
}

// 日志记录策略
public class LoggingStrategy
{
    public void Log(LogLevel level, string message, Exception ex = null)
    {
        switch (level)
        {
            case LogLevel.Debug:
                if (Debug.isDebugBuild) Debug.Log(message);
                break;
            case LogLevel.Info:
                Debug.Log(message);
                break;
            case LogLevel.Warning:
                Debug.LogWarning(message);
                break;
            case LogLevel.Error:
                Debug.LogError(message);
                if (ex != null) Debug.LogException(ex);
                break;
            case LogLevel.Critical:
                Debug.LogError($"[CRITICAL] {message}");
                // 发送紧急通知
                break;
        }
    }
}
```

## 总结

这个技术架构文档详细描述了医疗助手项目的系统设计、模块关系、数据流程和扩展策略。通过模块化设计、异步处理、流式交互等技术手段，系统实现了高性能、高可用、高扩展性的架构目标。

关键设计亮点：
1. **分层架构**: 清晰的层次结构，便于维护和扩展
2. **模块化设计**: 功能模块独立，支持插件式扩展
3. **异步处理**: 大量使用协程和异步操作，提升用户体验
4. **流式处理**: 实时响应，减少等待时间
5. **安全设计**: 多层次安全防护，保护用户数据和系统安全
6. **性能优化**: 内存管理、网络优化、缓存策略等

这个架构为AI语音助手类应用提供了一个优秀的参考实现，值得在类似项目中借鉴和应用。

