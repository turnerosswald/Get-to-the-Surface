using System.Collections.Generic;
using UnityEngine;

// Tiny procedural sound kit, so the climb has feedback without needing audio files.
// Swap any of these for real recordings later: GtsSfx.Play(myClip) works with any AudioClip.
public static class GtsSfx
{
    private const int Rate = 22050;
    private static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private static AudioSource source;

    public static float Volume = 0.55f;

    private static AudioSource Source
    {
        get
        {
            if (source == null)
            {
                var go = new GameObject("GTS Sfx");
                Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            return source;
        }
    }

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        Source.pitch = pitch;
        Source.PlayOneShot(clip, volume * Volume);
    }

    public static void Jump(float power01) => Play(Get("jump", () => Sweep(0.12f, 260f, 620f, 0.5f, square: true)), 0.5f, 0.9f + power01 * 0.4f);
    public static void Land(float hard01) => Play(Get("land", () => Noise(0.09f, 0.9f, lowpass: 0.15f)), 0.25f + hard01 * 0.6f, 1.1f - hard01 * 0.4f);
    public static void ChargeTick(float t01) => Play(Get("tick", () => Sweep(0.03f, 500f, 520f, 0.4f, square: true)), 0.15f, 0.8f + t01 * 0.9f);
    public static void MagnetOut() => Play(Get("magout", () => Sweep(0.22f, 300f, 1100f, 0.45f, wobble: 30f)), 0.45f);
    public static void MagnetPull() => Play(Get("magpull", () => Sweep(0.28f, 1200f, 220f, 0.5f, wobble: 45f)), 0.55f);
    public static void Snap() => Play(Get("snap", () => Sweep(0.05f, 900f, 1400f, 0.35f, square: true)), 0.3f);
    public static void Splash() => Play(Get("splash", () => Noise(0.25f, 0.8f, lowpass: 0.35f)), 0.4f);
    public static void Checkpoint() => Play(Get("chk", () => Arp(new[] { 523f, 659f, 784f, 1046f }, 0.07f)), 0.45f);
    public static void Secret() => Play(Get("secret", () => Arp(new[] { 392f, 523f, 659f, 784f, 988f, 1175f }, 0.08f)), 0.5f);
    public static void Hurt() => Play(Get("hurt", () => Sweep(0.25f, 400f, 90f, 0.5f, square: true)), 0.5f);
    public static void Bounce() => Play(Get("bounce", () => Sweep(0.16f, 200f, 900f, 0.5f)), 0.5f);
    public static void Crumble() => Play(Get("crumble", () => Noise(0.3f, 0.6f, lowpass: 0.08f)), 0.35f);
    public static void Whoosh() => Play(Get("whoosh", () => Noise(0.6f, 0.5f, lowpass: 0.04f)), 0.6f);
    public static void Denied() => Play(Get("denied", () => Sweep(0.12f, 220f, 160f, 0.45f, square: true)), 0.4f);
    public static void Sizzle() => Play(Get("sizzle", () => Noise(0.35f, 0.5f, lowpass: 0.6f)), 0.25f, Random.Range(0.8f, 1.2f));
    public static AudioClip ChargeHumClip() => Get("hum", () => Hum());
    public static void Blip(float pitch, int voice) => Play(Get("voice" + voice, () => VoiceClip(voice)), 0.35f, pitch * Random.Range(0.94f, 1.06f));

    // seamless loop: base tone + fifth + a little shimmer, for the charge-up
    private static AudioClip Hum()
    {
        int n = Rate;   // 1 s, 110 Hz fits exactly, so it loops cleanly
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            d[i] = (Mathf.Sin(2 * Mathf.PI * 110f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 165f * t) * 0.25f +
                    Mathf.Sin(2 * Mathf.PI * 440f * t) * 0.08f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 6f * t))) * 0.5f;
        }
        return Make("hum", d);
    }

    private static AudioClip Get(string key, System.Func<AudioClip> make)
    {
        if (!cache.TryGetValue(key, out AudioClip clip) || clip == null)
        {
            clip = make();
            cache[key] = clip;
        }
        return clip;
    }

    private static AudioClip Make(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float Env(float t, float len)
    {
        float a = Mathf.Clamp01(t / 0.008f);
        float r = Mathf.Clamp01((len - t) / (len * 0.6f));
        return a * r;
    }

    private static AudioClip Sweep(float len, float f0, float f1, float amp, bool square = false, float wobble = 0f)
    {
        int n = Mathf.CeilToInt(len * Rate);
        var d = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float k = t / len;
            float f = Mathf.Lerp(f0, f1, k) + wobble * Mathf.Sin(t * 60f);
            phase += 2 * Mathf.PI * f / Rate;
            float s = (float)System.Math.Sin(phase);
            if (square) s = s >= 0 ? 0.6f : -0.6f;
            d[i] = s * amp * Env(t, len);
        }
        return Make("sweep", d);
    }

    private static AudioClip Noise(float len, float amp, float lowpass)
    {
        int n = Mathf.CeilToInt(len * Rate);
        var d = new float[n];
        float y = 0f;
        var rng = new System.Random(7);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float x = (float)(rng.NextDouble() * 2 - 1);
            y += (x - y) * lowpass;
            d[i] = y * amp * 3f * Env(t, len);
        }
        return Make("noise", d);
    }

    private static AudioClip Arp(float[] notes, float step)
    {
        float len = notes.Length * step + 0.15f;
        int n = Mathf.CeilToInt(len * Rate);
        var d = new float[n];
        for (int k = 0; k < notes.Length; k++)
        {
            int start = Mathf.FloorToInt(k * step * Rate);
            int count = Mathf.FloorToInt((step + 0.15f) * Rate);
            for (int i = 0; i < count && start + i < n; i++)
            {
                float t = i / (float)Rate;
                float s = Mathf.Sin(2 * Mathf.PI * notes[k] * t) * 0.35f + Mathf.Sin(4 * Mathf.PI * notes[k] * t) * 0.1f;
                d[start + i] += s * Env(t, step + 0.15f);
            }
        }
        return Make("arp", d);
    }

    // Animal Crossing style "voice": a short vowel-ish blip. voice picks the timbre.
    private static AudioClip VoiceClip(int voice)
    {
        float len = 0.06f;
        int n = Mathf.CeilToInt(len * Rate);
        var d = new float[n];
        float baseF = 220f;
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            phase += 2 * Mathf.PI * baseF / Rate;
            float s;
            switch (voice % 4)
            {
                case 0: s = (float)System.Math.Sin(phase) + 0.5f * (float)System.Math.Sin(phase * 2.01); break;     // soft
                case 1: s = System.Math.Sin(phase) >= 0 ? 0.7f : -0.7f; break;                                       // square, gruff
                case 2: s = (float)(2.0 * (phase / (2 * System.Math.PI) % 1.0) - 1.0) * 0.8f; break;                 // saw, nasal
                default: s = (float)System.Math.Sin(phase + 2.5 * System.Math.Sin(phase * 3)); break;               // fm, bubbly
            }
            d[i] = s * 0.35f * Env(t, len);
        }
        return Make("voice", d);
    }
}
