using System.Collections.Generic;
using UnityEngine;

/// Kodla üretilen çizgi film sesleri. Assets/Resources/Sesler/<Tür adı>* dosyası konursa (ör. Punch1.wav) o çalınır.
public static class Sfx
{
    public enum Kind { Punch, Kick, Heavy, Block, Whoosh, Boing, Ding, Bell, Slide, Splat, Squeak, Knockout, Combo, Pop,
        J0, J1, J2, J3, J4, J5, J6, J7, J8, J9, J10, J11, J12, J13, J14, J15, J16, J17, J18, J19, Boom, Zap, Fire, Win, Tap, EggCrack, EggOpen, Count, Crowd }

    static readonly Dictionary<Kind, AudioClip[]> clips = new Dictionary<Kind, AudioClip[]>();
    static readonly Dictionary<Kind, float> last = new Dictionary<Kind, float>();
    static AudioSource[] pool;
    static int next;
    const int Rate = 32000;

    static float Volume(Kind k)
    {
        switch (k)
        {
            case Kind.Heavy: return .95f;
            case Kind.Punch: case Kind.Kick: return .85f;
            case Kind.Knockout: return .5f;
            case Kind.Boom: return .8f;
            case Kind.Zap: case Kind.Fire: return .6f;
            case Kind.Win: return .75f;
            case Kind.Tap: return .4f;
            case Kind.Whoosh: return .22f;
            case Kind.EggCrack: case Kind.EggOpen: return .8f;
            case Kind.Count: return .6f;
            case Kind.Crowd: return .45f;
            case Kind.Squeak: case Kind.Slide: return .2f;
            default: return .32f;
        }
    }

    public static void Setup(GameObject host)
    {
        pool = new AudioSource[16];
        for (int i = 0; i < pool.Length; i++) { pool[i] = host.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
        clips.Clear(); last.Clear();

        // Bonk: tahta blok + kısa "tok"
        Add(Kind.Punch, Bonk(520f), Bonk(440f), Bonk(610f), Pop(300f, 90f));
        // Tekme: şaplak
        Add(Kind.Kick, Slap(.11f, 900f), Slap(.13f, 700f), Slap(.1f, 1200f));
        // Koca vuruş: bas "BOM" + zil gibi metal tencere
        Add(Kind.Heavy, Boom(480f), Boom(390f), Boom(560f));
        Add(Kind.Block, Clip(.14f, (t, p) => (Sin(260f, t) + Sin(391f, t) * .6f) * .6f * D(p, 9f)), Bonk(300f));
        Add(Kind.Whoosh, Clip(.16f, (t, p) => N() * .5f * Mathf.Sin(p * Mathf.PI)));
        Add(Kind.Boing, Spring(170f, 12f), Spring(230f, 14f), Spring(140f, 9f));
        Add(Kind.Ding, Clip(.5f, (t, p) => (Sin(1568f, t) + Sin(3140f, t) * .4f) * .5f * D(p, 5f)));
        Add(Kind.Bell, Clip(1.1f, (t, p) => (Sin(880f, t) + Sin(1245f, t) * .6f + Sin(2210f, t) * .3f) * .4f * D(p, 4f)));
        // Kayma düdüğü: aşağı
        Add(Kind.Slide, Whistle(.75f, 1500f, 320f), Whistle(.6f, 1800f, 500f));
        Add(Kind.Splat, Clip(.3f, (t, p) => (N() * .5f + Sin(220f + 500f * p, t) * .5f) * D(p, 6f) * (.6f + .4f * Mathf.Sin(t * 190f))));
        Add(Kind.Squeak, Whistle(.12f, 900f, 1700f), Whistle(.14f, 1600f, 1000f));
        // Nakavt: yukarı düdük + ksilofon inişi
        Add(Kind.Knockout, Knockout());
        Add(Kind.Combo, Arp(new[] { 660f, 880f, 1100f, 1320f }, .07f));
        Add(Kind.Pop, Pop(420f, 900f), Pop(520f, 1100f));
        Add(Kind.Boom, Boom(300f));

        // Her karakterin kendi kısa melodisi (nota: yarım ton, dalga: 0 sinüs 1 kare 2 testere)
        int[][] tunes =
        {
            new[] { 0, 4, 7, 12, 7, 12 }, new[] { 0, 3, 7, 8, 7, 3, 0 }, new[] { 12, 12, 0, 12, 0 }, new[] { 0, 0, 0, 7, 0, 7 }, new[] { 0, 1, 4, 5, 4, 1, 0 }, new[] { 12, 7, 9, 4, 5 },
            new[] { 0, 7, 12, 19, 24 }, new[] { 0, 0, 3, 0, 5, 3 }, new[] { 24, 22, 19, 17, 24 }, new[] { 0, 5, 3, 7, 5, 10 }, new[] { 0, 12, 3, 12, 7, 12, 10 }, new[] { 7, 7, 7, 14 },
            new[] { 0, -5, 0, -5, -12 }, new[] { 14, 12, 14, 12, 9, 7 }, new[] { 0, 1, 5, 6, 8, 6 }, new[] { 0, 4, 7, 4, 7, 12, 16 },
            new[] { 0, 3, 5, 6, 5, 3, 0, 12 }, new[] { 7, 7, 4, 7, 12 }, new[] { 12, 15, 11, 14, 10, 13, 24 }, new[] { 0, 7, 0, 7, 12, 12 },
        };
        for (int j = 0; j < tunes.Length; j++)
        {
            var n = tunes[j]; int wave = j % 3; float root = j == 12 ? 110f : j == 8 ? 330f : 220f, step = j == 3 || j == 12 ? .12f : .085f;
            Add(Kind.J0 + j, Clip(step * n.Length + .3f, (t, p) =>
            {
                int k = Mathf.Min((int)(t / step), n.Length - 1);
                float u = t - k * step, hz = root * Mathf.Pow(2f, n[k] / 12f), ph = hz * t % 1f;
                float w = wave == 0 ? Mathf.Sin(ph * 6.283f) : wave == 1 ? (ph < .5f ? .55f : -.55f) : ph * 1.1f - .55f;
                return w * Mathf.Exp(-u * (k == n.Length - 1 ? 7f : 12f)) * .7f;
            }));
        }

        foreach (Kind k in System.Enum.GetValues(typeof(Kind)))
        {
            var found = new List<AudioClip>();
            foreach (var c in Resources.LoadAll<AudioClip>("Sesler")) if (c.name.StartsWith(k.ToString())) found.Add(c);
            if (found.Count > 0) clips[k] = found.ToArray();
        }
    }

    public static void Play(Kind k, Vector3 pos, float volume = 1f, float pitch = 1f)
    {
        if (pool == null || !clips.TryGetValue(k, out var set)) return;
        float gap = k == Kind.Whoosh ? .12f : .05f;
        if (last.TryGetValue(k, out float t) && Time.unscaledTime - t < gap && Time.unscaledTime >= t) return;
        last[k] = Time.unscaledTime;
        NetGame.Sound(k, pos, volume, pitch);
        var s = pool[next++ % pool.Length];
        if (s == null) return;
        s.pitch = k == Kind.Bell || k == Kind.Knockout || k == Kind.Boom || k == Kind.Win || k == Kind.Count || k == Kind.EggOpen || k >= Kind.J0 && k <= Kind.J19 ? pitch : Random.Range(.93f, 1.08f) * pitch;
        s.panStereo = Mathf.Clamp(pos.x / 12f, -.6f, .6f);
        s.PlayOneShot(set[Random.Range(0, set.Length)], Volume(k) * volume);
    }

    /// Karakterin melodisi (-1: dalış).
    /// Karakter melodileri kapatıldı (kodla üretilen bip sesleri): yalnız dalışta hışırtı kalır.
    public static void Jingle(int who, Vector3 pos) { if (who < 0) Play(Kind.Whoosh, pos, 1f); }

    static void Add(Kind k, params AudioClip[] c) => clips[k] = c;

    static AudioClip Bonk(float hz) => Clip(.2f, (t, p) =>
        Sin(hz, t) * D(p, 11f) * .8f + Sin(hz * 2.42f, t) * D(p, 20f) * .4f + Sin(125f * Mathf.Exp(-t * 9f) + 45f, t) * D(p, 5f) * 1.1f + N() * D(p, 32f) * .9f);

    static AudioClip Slap(float len, float tone) => Clip(len, (t, p) => N() * D(p, 8f) * .9f + Sin(tone, t) * D(p, 16f) * .3f + Sin(130f, t) * D(p, 6f) * .5f);

    static AudioClip Boom(float pan) => Clip(.75f, (t, p) =>
        Sin(120f * Mathf.Exp(-t * 5f) + 38f, t) * D(p, 5f) + N() * D(p, 40f) * .9f
        + (Sin(pan, t) + Sin(pan * 1.51f, t) * .7f + Sin(pan * 2.74f, t) * .5f) * D(p, 7f) * .28f); // tencere tınısı

    static AudioClip Spring(float hz, float wob) => Clip(.7f, (t, p) =>
        Mathf.Sin(2f * Mathf.PI * hz * t * (1f + .25f * p) + 8f * D(p, 1.5f) * Mathf.Sin(2f * Mathf.PI * wob * t)) * .7f * D(p, 3.2f));

    static AudioClip Whistle(float len, float from, float to) => Sweep(len, p => Mathf.Lerp(from, to, p) * (1f + .015f * Mathf.Sin(p * 60f)), p => .5f * Mathf.Sin(Mathf.Min(1f, p * 12f) * 1.57f) * (1f - p * p));

    static AudioClip Pop(float from, float to) => Sweep(.09f, p => Mathf.Lerp(from, to, p), p => .8f * D(p, 4f));

    static AudioClip Arp(float[] notes, float step) => Clip(step * notes.Length + .25f, (t, p) =>
    {
        float v = 0f;
        for (int i = 0; i < notes.Length; i++)
        {
            float u = t - i * step;
            if (u > 0f) v += (Sin(notes[i], u) + Sin(notes[i] * 4f, u) * .25f) * Mathf.Exp(-u * 14f);
        }
        return v * .5f;
    });

    static AudioClip Knockout()
    {
        float[] notes = { 1320f, 1175f, 988f, 880f, 740f, 660f, 494f };
        float phase = 0f;
        return Clip(1.5f, (t, p) =>
        {
            float v = 0f;
            if (t < .5f)
            {
                float hz = Mathf.Lerp(500f, 1900f, t / .5f);
                phase += 2f * Mathf.PI * hz / Rate;
                v += Mathf.Sin(phase) * .35f;
            }
            for (int i = 0; i < notes.Length; i++)
            {
                float u = t - .5f - i * .075f;
                if (u > 0f) v += (Sin(notes[i], u) + Sin(notes[i] * 3.9f, u) * .3f) * Mathf.Exp(-u * 13f) * .5f;
            }
            float b = t - 1.08f;
            if (b > 0f) v += Sin(90f * Mathf.Exp(-b * 4f) + 35f, b) * Mathf.Exp(-b * 7f);
            return v;
        });
    }

    static AudioClip Sweep(float len, System.Func<float, float> hz, System.Func<float, float> amp)
    {
        float phase = 0f;
        return Clip(len, (t, p) => { phase += 2f * Mathf.PI * hz(p) / Rate; return Mathf.Sin(phase) * amp(p); });
    }

    static AudioClip Clip(float seconds, System.Func<float, float, float> f)
    {
        int n = (int)(seconds * Rate);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float edge = Mathf.Min(1f, (n - i) / 200f); // sonda çıtlama olmasın
            d[i] = Mathf.Clamp(f(i / (float)Rate, i / (float)n), -1f, 1f) * edge;
        }
        var c = AudioClip.Create("sfx", n, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }

    static float N() => Random.Range(-1f, 1f);
    static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
    static float D(float p, float k) => Mathf.Exp(-p * k);
}


