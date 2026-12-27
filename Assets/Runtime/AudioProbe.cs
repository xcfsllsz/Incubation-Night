using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Only instantiated by -rehearse -soundcheck. The input is this camera's
// AudioListener mix. Neither the microphone nor desktop audio is accessed.
public sealed class AudioProbe : MonoBehaviour
{
    const int Channels = 2;
    readonly short[] pcm = new short[Channels * 96000 * 90];
    volatile int frames;
    public int Frames => frames;

    static short Pcm(float value) =>
        (short)(value >= 1 ? 32767 : value <= -1 ? -32768 : value * 32767);

    void OnAudioFilterRead(float[] buffer, int channels)
    {
        // The audio thread only publishes fully written stereo frames.
        int write = frames * Channels;
        for (int i = 0; i < buffer.Length && write < pcm.Length; i += channels)
        {
            pcm[write++] = Pcm(buffer[i]);
            pcm[write++] = Pcm(buffer[channels > 1 ? i + 1 : i]);
        }
        frames = write / Channels;
        Array.Clear(buffer, 0, buffer.Length);
    }

    public int Save(string path)
    {
        int length = frames * Channels;
        int rate = AudioSettings.outputSampleRate;
        if (length == pcm.Length) Debug.LogError("Mix capture overflow");
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write(0x46464952); w.Write(36 + length * 2); w.Write(0x45564157);
            w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)Channels);
            w.Write(rate); w.Write(rate * Channels * 2); w.Write((short)(Channels * 2)); w.Write((short)16);
            w.Write(0x61746164); w.Write(length * 2);
            for (int i = 0; i < length; ++i) w.Write(pcm[i]);
        }
        return length / Channels;
    }
}

public partial class RainGame
{
    // Track actual clips on the gameplay thread. The WAV's sample clock can
    // drift from wall time, particularly when running in a hidden window.
    IEnumerator MixMarkers(AudioProbe probe)
    {
        AudioClip previous = null;
        while (true)
        {
            var current = speech.clip;
            if (current && previous != current)
                TraceRehearsal($"MIX CUE {current.name} frame={probe.Frames} rate={current.frequency} samples={current.samples}");
            previous = current;
            yield return null;
        }
    }

    IEnumerator CheckMix()
    {
        var probe = eye.gameObject.AddComponent<AudioProbe>();
        yield return null;
        chapter = 1;
        night = inWard = true;
        master = .85f;
        dialogueGain = 1;
        var monitor = StartCoroutine(MixMarkers(probe));
        LogCheck($"MIX BEGIN frame={probe.Frames}");
        Soundscape(true);
        yield return Sec(1.6f);
        yield return Talk("n101");
        yield return Talk("n103");
        yield return Sec(.75f);
        // Record the same permission dialogue, timing, ambience attenuation
        // and lock sound as the playable route, without loading a patient file.
        if (!alternate)
        {
            chapter = 7;
            inWard = false;
            inVault = true;
            yield return Sec(.9f);
            LogCheck($"AUDIO ARCHIVE START frame={probe.Frames}");
            yield return Sec(.45f);
            yield return AskPermission(false);
            if (withdraw) { FinishTest(2); yield break; }
            yield return SignPermission();
            LogCheck($"AUDIO ARCHIVE END frame={probe.Frames}");
            CloseReview();
        }
        chapter = 8;
        LogCheck($"MIX BLACK frame={probe.Frames}");
        yield return BlackCall();
        StopCoroutine(monitor);
        int frames = probe.Save(Path.Combine(proofFolder, "Mix.wav"));
        LogCheck($"MIX END frame={frames}");
        yield return TestDone();
    }
}
