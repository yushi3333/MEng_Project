using System.IO;
using UnityEngine;

public class SmartRecorder : MonoBehaviour
{
    private AudioClip recordingClip;
    private int sampleRate = 44100;
    private string microphoneDevice = null;
    private bool isRecording = false;
    private float startTime;
    private string currentFilePath;

    public string StartRecording(string fileName)
    {
        if (isRecording) return null;

        isRecording = true;
        startTime = Time.time;
        recordingClip = Microphone.Start(microphoneDevice, false, 30, sampleRate);
        currentFilePath = Application.persistentDataPath + "/" + fileName + ".wav";
        Debug.Log("Recording started...");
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
            Debug.Log("Recording saved to: " + currentFilePath);
            savedPath = currentFilePath;
            return true;
        }

        Debug.LogWarning("Recording time too short, not saved");
        savedPath = null;
        return false;
    }
}
