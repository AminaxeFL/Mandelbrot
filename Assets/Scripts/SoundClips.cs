using UnityEngine;

public static class SoundClips
{
    const int SampleRate = 44100;

    static AudioClip shot;
    static AudioClip step;
    static AudioClip death;

    public static AudioClip GetShot()
    {
        if (shot) return shot;

        float[] data = new float[SampleRate / 3];
        float noise = 0f;
        float phase = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 16f);
            noise = Mathf.Lerp(noise, Noise(i), 0.35f);
            float freq = Mathf.Lerp(135f, 48f, Mathf.Clamp01(t * 12f));
            phase += freq / SampleRate;
            float thump = Mathf.Sin(phase * Mathf.PI * 2f);
            float crack = Noise(i * 3 + 7) * Mathf.Exp(-t * 60f);
            data[i] = (noise * 0.7f + thump * 0.55f + crack * 0.5f) * env * 0.7f;
        }

        shot = Build("Shot", data);
        return shot;
    }

    public static AudioClip GetStep()
    {
        if (step) return step;

        float[] data = new float[SampleRate * 12 / 100];
        float noise = 0f;
        float phase = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 35f);
            noise = Mathf.Lerp(noise, Noise(i), 0.2f);
            float freq = Mathf.Lerp(110f, 55f, t / 0.12f);
            phase += freq / SampleRate;
            float thump = Mathf.Sin(phase * Mathf.PI * 2f);
            data[i] = (noise * 0.5f + thump * 0.6f) * env * 0.7f;
        }

        step = Build("Step", data);
        return step;
    }

    public static AudioClip GetDeath()
    {
        if (death) return death;

        float[] data = new float[SampleRate / 2];
        float duration = data.Length / (float)SampleRate;
        float noise = 0f;
        float phase = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)SampleRate;
            float k = t / duration;
            float env = Mathf.Exp(-t * 5f) * (1f - k);
            noise = Mathf.Lerp(noise, Noise(i), 0.25f);
            float freq = Mathf.Lerp(520f, 70f, k);
            phase += freq / SampleRate;
            float tone = Mathf.Sin(phase * Mathf.PI * 2f);
            data[i] = (tone * 0.55f + noise * 0.45f) * env * 0.7f;
        }

        death = Build("Death", data);
        return death;
    }

    static AudioClip Build(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Noise(int i)
    {
        float value = Mathf.Sin(i * 12.9898f) * 43758.5453f;
        return (value - Mathf.Floor(value)) * 2f - 1f;
    }
}
