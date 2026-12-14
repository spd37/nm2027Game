using UnityEngine;

/// 8-bit arcade μουσική που φτιάχνεται από κώδικα και παίζει σε συνεχόμενο loop.
/// Συνεχίζει να παίζει ανάμεσα στις σκηνές (DontDestroyOnLoad).
public static class Music
{
    const int Rate = 22050;
    const float Bpm = 150f;

    static AudioSource _source;

    // Συγχορδίες (MIDI), η πρώτη νότα είναι η ρίζα: Am, F, C, G
    static readonly int[][] Chords =
    {
        new[] { 57, 60, 64 },
        new[] { 53, 57, 60 },
        new[] { 60, 64, 67 },
        new[] { 55, 59, 62 },
    };
    static readonly int[] Progression = { 0, 1, 2, 3, 0, 1, 3, 3 };

    // Μελωδία: 8 όγδοα ανά μέτρο, 0 = παύση
    static readonly int[][] Melody =
    {
        new[] { 81, 0, 76, 0, 72, 76, 81, 0 },
        new[] { 77, 0, 72, 0, 69, 72, 77, 0 },
        new[] { 79, 0, 76, 0, 72, 76, 79, 0 },
        new[] { 79, 0, 74, 0, 71, 74, 79, 0 },
        new[] { 81, 81, 76, 0, 72, 76, 81, 84 },
        new[] { 84, 81, 77, 0, 72, 77, 81, 0 },
        new[] { 83, 79, 74, 0, 71, 74, 79, 0 },
        new[] { 79, 0, 81, 0, 83, 0, 86, 0 },
    };

    public static void Play()
    {
        if (_source == null)
        {
            var go = new GameObject("Music");
            Object.DontDestroyOnLoad(go);
            _source = go.AddComponent<AudioSource>();
            _source.clip = Build();
            _source.loop = true;
            _source.volume = 0.3f;
            _source.spatialBlend = 0f;
        }
        if (!_source.isPlaying) _source.Play();
    }

    public static void Stop()
    {
        if (_source != null) _source.Stop();
    }

    // ------------------------------------------------------------ synthesis
    static AudioClip Build()
    {
        int eighth = (int)(Rate * 60f / Bpm / 2f);
        int bars = Melody.Length;
        var data = new float[eighth * 8 * bars];
        var rng = new System.Random(7);

        for (int bar = 0; bar < bars; bar++)
        {
            var chord = Chords[Progression[bar]];
            for (int s = 0; s < 8; s++)
            {
                int start = (bar * 8 + s) * eighth;

                // Μελωδία (square 50%)
                int m = Melody[bar][s];
                if (m > 0) Note(data, start, eighth, Freq(m), 0.17f, false, 0.5f);

                // Μπάσο (triangle)
                int bass = chord[0] - 12 + (s % 4 == 2 ? 12 : 0);
                Note(data, start, eighth, Freq(bass), 0.22f, true, 0f);

                // Arpeggio (pulse 25%), 2 νότες ανά όγδοο
                for (int a = 0; a < 2; a++)
                {
                    int note = chord[(s * 2 + a) % 3] + 12;
                    Note(data, start + a * (eighth / 2), eighth / 2, Freq(note), 0.07f, false, 0.25f);
                }

                // Hi-hat (θόρυβος) στα off-beats
                if (s % 2 == 1) Noise(data, start, eighth / 3, 0.06f, rng);
            }
        }

        var clip = AudioClip.Create("8bit_loop", data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Freq(int midi)
    {
        return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }

    static void Note(float[] data, int start, int len, float freq, float vol, bool triangle, float duty)
    {
        int attack = Mathf.Min(110, len / 4);
        for (int i = 0; i < len && start + i < data.Length; i++)
        {
            float phase = freq * i / Rate;
            float frac = phase - Mathf.Floor(phase);
            float wave = triangle ? (2f * Mathf.Abs(2f * frac - 1f) - 1f) : (frac < duty ? 1f : -1f);

            float env = Mathf.Min(1f, i / (float)attack) * (1f - 0.5f * i / len);
            float release = 1f - Mathf.Clamp01((i - len * 0.85f) / (len * 0.15f));
            data[start + i] += wave * vol * env * release;
        }
    }

    static void Noise(float[] data, int start, int len, float vol, System.Random rng)
    {
        for (int i = 0; i < len && start + i < data.Length; i++)
        {
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);
            data[start + i] += n * vol * (1f - i / (float)len);
        }
    }
}
