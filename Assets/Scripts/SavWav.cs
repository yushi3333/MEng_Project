using UnityEngine;
using System.IO;
using System;

public static class SavWav
{
    public static bool Save(string filename, AudioClip clip)
    {
        string filepath = Path.Combine(Application.persistentDataPath, filename + ".wav");
        Directory.CreateDirectory(Path.GetDirectoryName(filepath));

        using (FileStream fileStream = new FileStream(filepath, FileMode.Create))
        {
            try
            {
                WriteWavFileHeader(fileStream, clip);
                WriteWavData(fileStream, clip);
                Debug.Log("WAV file saved: " + filepath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("Failed to save WAV: " + ex.Message);
                return false;
            }
        }
    }

    private static void WriteWavFileHeader(FileStream stream, AudioClip clip)
    {
        int sampleCount = clip.samples * clip.channels;
        int byteRate = clip.frequency * clip.channels * 2;

        byte[] header = new byte[44];
        int fileSize = sampleCount * 2 + 36;

        System.Text.Encoding.ASCII.GetBytes("RIFF").CopyTo(header, 0);
        BitConverter.GetBytes(fileSize).CopyTo(header, 4);
        System.Text.Encoding.ASCII.GetBytes("WAVE").CopyTo(header, 8);
        System.Text.Encoding.ASCII.GetBytes("fmt ").CopyTo(header, 12);
        BitConverter.GetBytes(16).CopyTo(header, 16); // Subchunk1Size
        BitConverter.GetBytes((short)1).CopyTo(header, 20); // PCM
        BitConverter.GetBytes((short)clip.channels).CopyTo(header, 22);
        BitConverter.GetBytes(clip.frequency).CopyTo(header, 24);
        BitConverter.GetBytes(byteRate).CopyTo(header, 28);
        BitConverter.GetBytes((short)(clip.channels * 2)).CopyTo(header, 32); // block align
        BitConverter.GetBytes((short)16).CopyTo(header, 34); // bits per sample
        System.Text.Encoding.ASCII.GetBytes("data").CopyTo(header, 36);
        BitConverter.GetBytes(sampleCount * 2).CopyTo(header, 40);

        stream.Write(header, 0, 44);
    }

    private static void WriteWavData(FileStream stream, AudioClip clip)
    {
        float[] samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);

        byte[] data = new byte[samples.Length * 2];
        int offset = 0;

        foreach (var sample in samples)
        {
            short intSample = (short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue);
            BitConverter.GetBytes(intSample).CopyTo(data, offset);
            offset += 2;
        }

        stream.Write(data, 0, data.Length);
    }
}
