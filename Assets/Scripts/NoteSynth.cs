using UnityEngine;

// Builds the Bard's sounds in code: Karplus-Strong plucked strings and simple drums.
public static class NoteSynth
{
    private static readonly float[] Pentatonic = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f };

    public static float LanePitch(int lane) => Pentatonic[lane % Pentatonic.Length];

    public static AudioClip Pluck(float frequency, float seconds, float decay, int seed)
    {
        int rate = AudioSettings.outputSampleRate;
        int length = Mathf.CeilToInt(rate * seconds);
        int period = Mathf.Max(2, Mathf.RoundToInt(rate / frequency));
        var random = new System.Random(seed);
        float[] ring = new float[period];
        for (int i = 0; i < period; i++) ring[i] = (float)(random.NextDouble() * 2.0 - 1.0);

        float[] data = new float[length];
        for (int i = 0; i < length; i++)
        {
            int j = i % period;
            float sample = ring[j];
            ring[j] = (sample + ring[(j + 1) % period]) * 0.5f * decay;
            data[i] = sample * FadeOut(i, length);
        }
        return Create("Pluck " + frequency.ToString("0"), data, rate);
    }

    public static AudioClip Drum(float startHz, float endHz, float seconds, float noise, int seed)
    {
        int rate = AudioSettings.outputSampleRate;
        int length = Mathf.CeilToInt(rate * seconds);
        var random = new System.Random(seed);
        float[] data = new float[length];
        double phase = 0.0;
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / rate;
            float hz = endHz + (startHz - endHz) * Mathf.Exp(-t * 30f);
            phase += 2.0 * Mathf.PI * hz / rate;
            float tone = Mathf.Sin((float)phase) * (1f - noise);
            float hiss = (float)(random.NextDouble() * 2.0 - 1.0) * noise;
            data[i] = (tone + hiss) * Mathf.Exp(-t * 6f / seconds) * FadeOut(i, length);
        }
        return Create("Drum " + startHz.ToString("0"), data, rate);
    }

    private static float FadeOut(int index, int length)
    {
        float tail = length * 0.1f;
        return Mathf.Clamp01((length - index) / tail);
    }

    private static AudioClip Create(string name, float[] data, int rate)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
