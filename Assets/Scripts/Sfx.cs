using UnityEngine;

/// Ήχοι που φτιάχνονται από κώδικα (δεν χρειάζονται αρχεία ήχου).
public static class Sfx
{
    static AudioSource _source;
    static AudioClip _alert, _win, _lose, _click;

    static AudioSource Source
    {
        get
        {
            if (_source == null)
            {
                var go = new GameObject("Sfx");
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.spatialBlend = 0f;
            }
            return _source;
        }
    }

    static AudioClip Tones(float noteSeconds, float volume, params float[] freqs)
    {
        const int rate = 44100;
        int n = (int)(rate * noteSeconds);
        var data = new float[n * freqs.Length];
        for (int k = 0; k < freqs.Length; k++)
        {
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = 1f - i / (float)n;               // σβήνει σταδιακά
                data[k * n + i] = Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * env * volume;
            }
        }
        var clip = AudioClip.Create("sfx", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(ref AudioClip clip, float noteSeconds, float volume, params float[] freqs)
    {
        if (clip == null) clip = Tones(noteSeconds, volume, freqs);
        Source.PlayOneShot(clip);
    }

    public static void StopAll()
    {
        if (_source != null) _source.Stop();   // σταματά όποιον ήχο παίζει αυτή τη στιγμή
    }

    public static void Alert() { Play(ref _alert, 0.12f, 0.6f, 900f, 600f, 900f, 600f); }
    public static void Win()   { Play(ref _win, 0.15f, 0.5f, 523f, 659f, 784f, 1046f); }
    public static void Lose()  { Play(ref _lose, 0.25f, 0.5f, 400f, 300f, 200f); }
    public static void Click() { Play(ref _click, 0.05f, 0.4f, 700f); }
}
