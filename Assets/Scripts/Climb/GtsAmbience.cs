using UnityEngine;

// Background soundscape that follows the camera through the layers: lava rumble, cave drips,
// rushing water, the ocean, forest birds, high wind, and the hum of space. All generated in code
// (replace any band's clip with a recording in the Inspector if you like).
public class GtsAmbience : MonoBehaviour
{
    [System.Serializable]
    public class Band
    {
        public string name;
        public float minY, maxY;          // world units (camera height)
        [Range(0f, 1f)] public float volume = 0.5f;
        public AudioClip clip;            // optional: overrides the generated sound
        [HideInInspector] public AudioSource src;
    }

    [Tooltip("-1 = pick bands by camera height. Otherwise always play this band (title / rocket scenes).")]
    public int fixedBand = -1;
    public float blend = 3f;

    public Band[] bands =
    {
        new Band { name = "lava",   minY = -10f, maxY = 46f,  volume = 0.55f },
        new Band { name = "caves",  minY = 46f,  maxY = 73f,  volume = 0.45f },
        new Band { name = "ruins",  minY = 73f,  maxY = 98f,  volume = 0.45f },
        new Band { name = "ice",    minY = 98f,  maxY = 125f, volume = 0.45f },
        new Band { name = "ocean",  minY = 125f, maxY = 156f, volume = 0.5f },
        new Band { name = "forest", minY = 156f, maxY = 182f, volume = 0.45f },
        new Band { name = "wind",   minY = 182f, maxY = 214f, volume = 0.45f },
        new Band { name = "space",  minY = 214f, maxY = 400f, volume = 0.4f },
    };

    private const int Rate = 22050;

    private void Start()
    {
        foreach (Band b in bands)
        {
            b.src = gameObject.AddComponent<AudioSource>();
            b.src.clip = b.clip != null ? b.clip : Generate(b.name);
            b.src.loop = true;
            b.src.playOnAwake = false;
            b.src.volume = 0f;
            b.src.spatialBlend = 0f;
            b.src.Play();
            b.src.time = Random.Range(0f, b.src.clip.length * 0.9f);
        }
    }

    private void Update()
    {
        Camera cam = Camera.main;
        float y = cam != null ? cam.transform.position.y : 0f;
        for (int i = 0; i < bands.Length; i++)
        {
            Band b = bands[i];
            if (b.src == null) continue;
            float w;
            if (fixedBand >= 0) w = i == fixedBand ? 1f : 0f;
            else w = Mathf.Clamp01(Mathf.Min((y - b.minY) / blend + 0.5f, (b.maxY - y) / blend + 0.5f));
            float target = w * b.volume * GtsSettings.AmbienceVolume;
            b.src.volume = Mathf.MoveTowards(b.src.volume, target, Time.unscaledDeltaTime * 0.6f);
        }
    }

    // ------------------------------------------------------------------ generated loops
    private static AudioClip Generate(string name)
    {
        var rng = new System.Random(name.GetHashCode());
        float seconds = name == "forest" ? 8f : 6f;
        int n = Mathf.CeilToInt(seconds * Rate);
        var d = new float[n];
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float white = (float)(rng.NextDouble() * 2 - 1);
            switch (name)
            {
                case "lava":
                    lp += (white - lp) * 0.02f;
                    d[i] = lp * 2.2f + Mathf.Sin(2 * Mathf.PI * 41f * t) * 0.12f * (0.6f + 0.4f * Mathf.Sin(t * 1.3f));
                    break;
                case "ocean":
                    lp += (white - lp) * 0.05f;
                    d[i] = lp * 1.6f * (0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * t / seconds * 2f));
                    break;
                case "wind":
                    lp += (white - lp) * 0.03f;
                    lp2 += (lp - lp2) * 0.5f;
                    d[i] = lp2 * 2.4f * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(2 * Mathf.PI * t / seconds * 1.5f)));
                    break;
                case "space":
                    d[i] = (Mathf.Sin(2 * Mathf.PI * 55f * t) * 0.18f + Mathf.Sin(2 * Mathf.PI * 82.5f * t) * 0.1f) *
                           (0.8f + 0.2f * Mathf.Sin(2 * Mathf.PI * t / seconds));
                    break;
                case "forest":
                    lp += (white - lp) * 0.02f;
                    d[i] = lp * 0.8f;
                    break;
                case "ice":
                    lp += (white - lp) * 0.04f;
                    d[i] = lp * 1.2f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * t / seconds));
                    break;
                default: // caves, ruins: quiet room tone
                    lp += (white - lp) * 0.015f;
                    d[i] = lp * 1.2f;
                    break;
            }
        }
        // sparse events on top
        if (name == "caves" || name == "ruins" || name == "ice") AddPlinks(d, rng, name == "ice" ? 5 : 8, name == "ruins" ? 600f : 1200f);
        if (name == "forest") AddChirps(d, rng, 7);
        if (name == "ocean") AddPlinks(d, rng, 10, 500f);
        if (name == "lava") AddPops(d, rng, 12);
        float[] loop = Seam(d);
        var clip = AudioClip.Create("amb_" + name, loop.Length, 1, Rate, false);
        clip.SetData(loop, 0);
        return clip;
    }

    private static void AddPlinks(float[] d, System.Random rng, int count, float baseF)
    {
        for (int k = 0; k < count; k++)
        {
            int start = rng.Next(0, d.Length - Rate / 2);
            float f = baseF * (0.8f + (float)rng.NextDouble() * 0.6f);
            for (int i = 0; i < Rate / 4 && start + i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[start + i] += Mathf.Sin(2 * Mathf.PI * f * t * (1f + t * 2f)) * Mathf.Exp(-t * 18f) * 0.25f;
            }
        }
    }

    private static void AddChirps(float[] d, System.Random rng, int count)
    {
        for (int k = 0; k < count; k++)
        {
            int start = rng.Next(0, d.Length - Rate / 2);
            float f0 = 2200f + (float)rng.NextDouble() * 1500f;
            int notes = 2 + rng.Next(0, 3);
            for (int m = 0; m < notes; m++)
            {
                int s0 = start + m * Rate / 12;
                for (int i = 0; i < Rate / 16 && s0 + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[s0 + i] += Mathf.Sin(2 * Mathf.PI * (f0 + 2000f * t) * t) * Mathf.Sin(Mathf.PI * i / (Rate / 16f)) * 0.12f;
                }
            }
        }
    }

    private static void AddPops(float[] d, System.Random rng, int count)
    {
        for (int k = 0; k < count; k++)
        {
            int start = rng.Next(0, d.Length - Rate / 4);
            for (int i = 0; i < Rate / 10 && start + i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[start + i] += Mathf.Sin(2 * Mathf.PI * (180f - 900f * t) * t) * Mathf.Exp(-t * 30f) * 0.35f;
            }
        }
    }

    // crossfade the end into the start so the loop has no click
    private static float[] Seam(float[] d)
    {
        int f = Rate / 4;
        var o = new float[d.Length - f];
        System.Array.Copy(d, o, o.Length);
        for (int i = 0; i < f; i++)
        {
            float k = i / (float)f;
            o[i] = d[i] * k + d[d.Length - f + i] * (1f - k);
        }
        return o;
    }
}
