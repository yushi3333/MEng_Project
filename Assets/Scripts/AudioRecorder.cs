using UnityEngine;

public class AudioRecorder : MonoBehaviour
{
    public AudioClip recordedClip;

    public void StartRecording()
    {
        recordedClip = Microphone.Start(null, false, 5, 44100);
    }

    public void StopAndSave()
    {
        Microphone.End(null);
        SavWav.Save("input", recordedClip); 
    }
}
