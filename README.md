# Medical Assistant VR Application

An intelligent medical assistant application based on Meta Quest VR headsets, using OpenAI API to provide real-time voice interaction and medical information consultation.

## 🚀 Features

- **Real-time Voice Interaction**: Supports voice input and output, providing natural conversation experience
- **AI Medical Assistant**: Based on OpenAI GPT model, provides medical information consultation
- **VR Gesture Control**: Supports Meta Quest gesture recognition and interaction
- **Multi-language Support**: Supports Chinese and English voice recognition
- **Chat History**: Saves conversation history between users and assistants
- **Real-time Transcription**: Uses OpenAI Whisper for speech-to-text conversion

## 🛠️ Technical Architecture

### Core Components
- **SmartRecorder**: Intelligent recording system with voice detection and recording capabilities
- **OpenAIWhisper**: Speech-to-text service
- **TextToSpeech**: Text-to-speech service
- **OpenAIStreamedAssistant**: Streaming AI conversation service
- **ChatUIManager**: Chat interface management
- **MedicalAssistant**: Main business logic controller

### Technology Stack
- **Unity 2022.3 LTS**: Game engine
- **Meta XR SDK**: VR development framework
- **OpenAI API**: AI services
- **C#**: Programming language
- **XR Interaction Toolkit**: VR interaction toolkit

## 📱 Supported Platforms

- Meta Quest 2/3/Pro
- Meta Quest Pro
- VR headsets supporting OpenXR

## 🚀 Quick Start

### Requirements
- Unity 2022.3 LTS or higher
- Meta XR SDK
- OpenAI API key

### Installation Steps

1. **Clone the project**
   ```bash
   git clone https://github.com/yourusername/medical-assistant-vr.git
   cd medical-assistant-vr
   ```

2. **Open Unity Hub**
   - Add project
   - Select project folder

3. **Configure API Key**
   - Set your OpenAI API key in the `MedicalAssistant` script
   - Ensure network connection is working

4. **Build and Deploy**
   - Select Android platform
   - Build APK file
   - Install to Meta Quest device

## 🔧 Configuration

### API Configuration
Configure in `MedicalAssistant.cs`:
```csharp
public string apiKey = "your-openai-api-key";
```

### Recording Settings
Adjust in `SmartRecorder.cs`:
- Sample Rate: 44100 Hz
- Recording Duration: 30 seconds
- Minimum Recording Time: 0.5 seconds

## 📖 Usage Instructions

1. **Launch Application**: Start the app in VR
2. **Begin Conversation**: Hold the record button and start speaking
3. **Release Button**: Stop recording and wait for AI response
4. **View History**: Check conversation records in the chat interface

## 🏗️ Project Structure

```
Assets/
├── Scripts/
│   ├── assistants/          # AI assistant related scripts
│   ├── Chats/              # Chat system scripts
│   ├── SmartRecorder.cs    # Recording system
│   └── ...
├── Prefabs/                # Prefabs
├── Scenes/                 # Scene files
└── Materials/              # Material files
```

## 🤝 Contributing

Welcome to submit Issues and Pull Requests!

1. Fork the project
2. Create a feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details

## ⚠️ Disclaimer

This application only provides medical information consultation and does not constitute medical diagnosis or treatment advice. Please consult professional medical personnel for accurate medical advice.

## 📞 Contact

- Project Homepage: [GitHub Repository](https://github.com/yourusername/medical-assistant-vr)
- Issue Feedback: [Issues](https://github.com/yourusername/medical-assistant-vr/issues)

## 🙏 Acknowledgments

- OpenAI for providing AI services
- Meta for providing VR development tools
- Unity game engine
- All contributors and users

---

⭐ If this project helps you, please give us a star!
