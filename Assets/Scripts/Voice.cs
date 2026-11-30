using System.Collections.Generic;
using UnityEngine;

// Voice-over playback. Every spoken line is pre-rendered at build time (Editor/VoiceForge.cs) into
// Resources/VO/<key>.wav; at runtime each speaker gets a "performance": pitch (deeper, slower gods),
// reverb space and echo, so the same text-to-speech engine sounds like different beings.
public static class Voice
{
    public class Profile
    {
        public string id;
        public string[] ttsVoices;   // first installed voice wins (premium/enhanced voices listed first)
        public int rate;             // words per minute for the TTS engine
        public float pitch = 1f;     // runtime playback pitch (also slows delivery)
        public AudioReverbPreset reverb = AudioReverbPreset.Off;
        public float echo;           // 0 = none, else echo delay in ms
        public float volume = 1f;
    }

    static readonly string[] MaleLead = { "Jamie (Premium)", "Oliver (Enhanced)", "Daniel (Enhanced)", "Daniel" };
    static readonly string[] MaleAlt = { "Arthur (Enhanced)", "Malcolm (Enhanced)", "Daniel (Enhanced)", "Daniel" };
    static readonly string[] FemaleLead = { "Serena (Premium)", "Kate (Enhanced)", "Moira (Enhanced)", "Moira" };
    static readonly string[] FemaleAlt = { "Stephanie (Enhanced)", "Karen (Enhanced)", "Karen", "Samantha" };
    static readonly string[] FemaleSoft = { "Fiona (Enhanced)", "Tessa (Enhanced)", "Tessa", "Samantha" };

    public static readonly Profile[] Profiles =
    {
        new Profile { id = "NARRATOR", ttsVoices = MaleLead, rate = 148, pitch = 0.9f, reverb = AudioReverbPreset.Livingroom },
        new Profile { id = "KAEL",     ttsVoices = MaleLead, rate = 158, pitch = 0.82f, reverb = AudioReverbPreset.Room },
        new Profile { id = "YSRA",     ttsVoices = FemaleLead, rate = 162, pitch = 0.96f, reverb = AudioReverbPreset.Room },
        new Profile { id = "GORRUN",   ttsVoices = MaleAlt, rate = 140, pitch = 0.7f, reverb = AudioReverbPreset.Room, volume = 1.1f },
        new Profile { id = "EMBER",    ttsVoices = FemaleSoft, rate = 150, pitch = 1.02f, reverb = AudioReverbPreset.Hallway, echo = 90f, volume = 0.9f },
        new Profile { id = "VORTHAK",  ttsVoices = MaleAlt, rate = 128, pitch = 0.6f, reverb = AudioReverbPreset.Cave, echo = 140f, volume = 1.2f },
        new Profile { id = "SKALDRA",  ttsVoices = FemaleAlt, rate = 136, pitch = 0.8f, reverb = AudioReverbPreset.Hangar, echo = 180f },
        new Profile { id = "OZREK",    ttsVoices = MaleLead, rate = 132, pitch = 0.58f, reverb = AudioReverbPreset.Mountains, echo = 220f, volume = 1.2f },
        new Profile { id = "MORVAIN",  ttsVoices = MaleAlt, rate = 142, pitch = 0.74f, reverb = AudioReverbPreset.Auditorium, echo = 120f },
        new Profile { id = "AURELION", ttsVoices = MaleLead, rate = 126, pitch = 0.55f, reverb = AudioReverbPreset.Concerthall, echo = 260f, volume = 1.25f },
        new Profile { id = "BRUTE",    ttsVoices = MaleAlt, rate = 130, pitch = 0.62f, reverb = AudioReverbPreset.Arena, echo = 0f, volume = 1.15f }, // champions, wardens, heralds
    };

    // Speaker names that appear in the scripts but share a performance.
    static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
    {
        { "GHARROK", "BRUTE" }, { "WARDEN", "BRUTE" }, { "HERALD", "BRUTE" }, { "THE WARDEN", "BRUTE" }, { "KEEPER", "BRUTE" }, { "SENTINEL", "BRUTE" },
        { "MEMORY", "NARRATOR" },
    };

    public static Profile For(string speaker)
    {
        if (speaker == null) return Profiles[0];
        string s = speaker.ToUpperInvariant();
        if (Alias.TryGetValue(s, out var a)) s = a;
        foreach (var p in Profiles) if (p.id == s) return p;
        return Profiles[Profiles.Length - 1];
    }

    // Stable file key for a line (FNV-1a, so editor and runtime agree without a lookup table).
    public static string Key(string speaker, string text)
    {
        unchecked
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in For(speaker).id + "|" + Clean(text)) { h ^= c; h *= 1099511628211UL; }
            return "vo_" + h.ToString("x16");
        }
    }

    // Text as it should be spoken (no layout characters).
    public static string Clean(string text) =>
        text.Replace("\n\n", " ").Replace("\n", " ").Replace("—", ", ").Replace("·", ",").Replace("  ", " ").Trim();

    // ---------------------------------------------------------------- playback
    static GameObject host;
    static readonly Dictionary<string, AudioSource> sources = new Dictionary<string, AudioSource>();
    static AudioSource playing;
    public static float Volume = 1f;

    static AudioSource SourceFor(Profile p)
    {
        if (host == null) { host = new GameObject("Voice"); Object.DontDestroyOnLoad(host); sources.Clear(); }
        if (sources.TryGetValue(p.id, out var s) && s != null) return s;
        var go = new GameObject("VO_" + p.id);
        go.transform.SetParent(host.transform, false);
        s = go.AddComponent<AudioSource>();
        s.playOnAwake = false; s.spatialBlend = 0f; s.priority = 0;
        if (p.echo > 0f) { var e = go.AddComponent<AudioEchoFilter>(); e.delay = p.echo; e.decayRatio = 0.28f; e.wetMix = 0.32f; e.dryMix = 1f; }
        if (p.reverb != AudioReverbPreset.Off) { var r = go.AddComponent<AudioReverbFilter>(); r.reverbPreset = p.reverb; }
        sources[p.id] = s;
        return s;
    }

    static readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
    public static AudioClip Clip(string speaker, string text)
    {
        string k = Key(speaker, text);
        if (!clipCache.TryGetValue(k, out var c)) clipCache[k] = c = Resources.Load<AudioClip>("VO/" + k);
        return c;
    }

    // Plays the line; returns how long it lasts in seconds (0 if no recording exists).
    public static float Speak(string speaker, string text)
    {
        var clip = Clip(speaker, text);
        if (AutoTest.Enabled) Debug.Log($"[Voice] {speaker}: {(clip != null ? clip.length.ToString("F1") + "s" : "(no recording)")} {text}");
        if (clip == null) return 0f;
        Stop();
        var p = For(speaker);
        var s = SourceFor(p);
        s.pitch = p.pitch;
        s.volume = Mathf.Clamp01(p.volume * Volume);
        s.clip = clip;
        s.Play();
        playing = s;
        return clip.length / Mathf.Max(0.1f, p.pitch) + (p.echo > 0 ? p.echo / 1000f : 0f);
    }

    public static bool IsSpeaking => playing != null && playing.isPlaying;

    public static void Stop()
    {
        if (playing != null) playing.Stop();
        playing = null;
    }
}
