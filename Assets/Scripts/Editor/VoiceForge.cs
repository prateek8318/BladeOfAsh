using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Renders every line of the script (missions, boss taunts, narrated story pages) to
// Assets/Resources/VO/<key>.wav with the macOS speech engine, using the best installed voice
// for each speaker's profile (premium/enhanced voices are picked automatically once installed).
// Lines that already have a file are skipped; files no longer referenced are deleted.
// The runtime (Voice.cs) adds pitch, reverb and echo on top.
public static class VoiceForge
{
    const string Dir = "Assets/Resources/VO";
    const string Say = "/usr/bin/say";

    // How some names should be pronounced by the speech engine (display text is unchanged).
    static readonly (string, string)[] Phonetic =
    {
        ("Ysra", "Izra"), ("YSRA", "Izra"), ("Kael", "Kale"), ("Aurelion", "Aw-REEL-ee-on"), ("Skaldra", "Skall-dra"),
        ("Vorthak", "Vor-thack"), ("Ozrek", "Oz-reck"), ("Morvain", "Mor-vane"), ("Gharrok", "Gar-rock"),
        ("Ashenreach", "Ashen-reach"), ("ASHENREACH", "Ashen-reach"), ("Emberhold", "Ember-hold"),
    };

    [MenuItem("Blade of Ash/Regenerate Voice Over")]
    public static void Regenerate()
    {
        if (Directory.Exists(Dir)) foreach (var f in Directory.GetFiles(Dir, "*.wav")) { File.Delete(f); File.Delete(f + ".meta"); }
        Generate();
    }

    public static void Generate()
    {
        if (Application.platform != RuntimePlatform.OSXEditor || !File.Exists(Say)) { Debug.LogWarning("[VoiceForge] macOS 'say' not available - voice-over skipped (subtitles still work)."); return; }
        Directory.CreateDirectory(Dir);

        var installed = InstalledVoices();
        var lines = AllLines();
        var wanted = new HashSet<string>();
        var jobs = new List<(string path, string voice, int rate, string text)>();
        foreach (var (speaker, text) in lines)
        {
            string key = Voice.Key(speaker, text);
            if (!wanted.Add(key)) continue;
            string path = $"{Dir}/{key}.wav";
            if (File.Exists(path)) continue;
            var p = Voice.For(speaker);
            string v = p.ttsVoices.FirstOrDefault(installed.Contains) ?? "Daniel";
            jobs.Add((path, v, p.rate, Spoken(text)));
        }

        // drop recordings of lines that were rewritten or removed
        int pruned = 0;
        foreach (var f in Directory.GetFiles(Dir, "*.wav"))
            if (!wanted.Contains(Path.GetFileNameWithoutExtension(f))) { File.Delete(f); File.Delete(f + ".meta"); pruned++; }

        Debug.Log($"[VoiceForge] {wanted.Count} lines, {jobs.Count} to record, {pruned} stale removed");
        string tmp = Path.Combine(Path.GetTempPath(), "bladeofash_vo");
        Directory.CreateDirectory(tmp);
        const int parallel = 6;
        for (int i = 0; i < jobs.Count; i += parallel)
        {
            var running = new List<Process>();
            for (int j = i; j < Mathf.Min(i + parallel, jobs.Count); j++)
            {
                var job = jobs[j];
                string txt = Path.Combine(tmp, $"{j}.txt");
                File.WriteAllText(txt, job.text);
                var psi = new ProcessStartInfo(Say,
                    $"-v \"{job.voice}\" -r {job.rate} -o \"{Path.GetFullPath(job.path)}\" --file-format=WAVE --data-format=LEI16@22050 -f \"{txt}\"")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
                running.Add(Process.Start(psi));
            }
            foreach (var pr in running) { pr.WaitForExit(60000); if (pr.ExitCode != 0) Debug.LogWarning("[VoiceForge] say failed: " + pr.StandardError.ReadToEnd()); }
            EditorUtility.DisplayProgressBar("Blade of Ash", "Recording voice-over", (float)i / Mathf.Max(1, jobs.Count));
        }
        EditorUtility.ClearProgressBar();

        AssetDatabase.Refresh();
        foreach (var j in jobs)
        {
            if (!(AssetImporter.GetAtPath(j.path) is AudioImporter ai)) continue;
            ai.forceToMono = true;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }
    }

    // Every (speaker, text) pair the game can speak.
    public static List<(string, string)> AllLines()
    {
        var list = new List<(string, string)>();
        string[] heroes = HeroDef.All.Select(h => h.title.Split(' ')[0].ToUpper()).ToArray();
        void Line(string raw)
        {
            int bar = raw.IndexOf('|');
            if (bar <= 0) return;
            string sp = raw.Substring(0, bar), tx = raw.Substring(bar + 1);
            if (sp == "HERO") foreach (var h in heroes) list.Add((h, tx));
            else list.Add((sp, tx));
        }
        foreach (var chapter in Missions.All)
            foreach (var m in chapter) { foreach (var l in m.intro) Line(l); foreach (var l in m.outro) Line(l); }
        foreach (var realm in Quests.All)
            foreach (var q in realm)
            {
                foreach (var l in q.intro) Line(l);
                foreach (var l in q.memories) Line("MEMORY|" + l);
                foreach (var l in q.outro) Line(l);
            }
        foreach (var b in Campfire.AllBeats())
        {
            foreach (var l in b.lines) Line(l);
            foreach (var c in b.choices) { Line("HERO|" + c.say); foreach (var l in c.reply) Line(l); }
        }
        foreach (var l in BossDefs.Taunt) Line(l);
        foreach (var l in BossDefs.LastWords) Line(l);

        foreach (var l in Story.Opening) Line("NARRATOR|" + l);

        var pages = new List<StoryPage>();
        for (int h = 0; h < HeroDef.All.Length; h++) { pages.AddRange(Story.Prologue(h)); pages.AddRange(Story.Ending(h)); foreach (Story.Bond b in System.Enum.GetValues(typeof(Story.Bond))) pages.Add(Story.BondPage(h, b)); }
        for (int m = 0; m < 6; m++) { pages.Add(Story.ChapterIntro(m)); pages.Add(Story.ChapterOutro(m)); }
        foreach (var p in pages) list.Add(("NARRATOR", p.body));
        return list;
    }

    static string Spoken(string text)
    {
        string t = Voice.Clean(text);
        foreach (var (a, b) in Phonetic) t = Regex.Replace(t, $@"\b{a}\b", b);
        t = t.Replace("THE END", "").Replace("...", " [[slnc 350]] ");
        if (t.Trim().Length == 0 || t.Trim() == "[[slnc 350]]") t = "[[slnc 600]]";
        return t;
    }

    static HashSet<string> InstalledVoices()
    {
        var set = new HashSet<string>();
        try
        {
            var p = Process.Start(new ProcessStartInfo(Say, "-v ?") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            string all = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            foreach (var line in all.Split('\n'))
            {
                var m = Regex.Match(line, @"^(.+?)\s{2,}[a-z]{2,3}_[A-Za-z0-9]+");
                if (m.Success) set.Add(m.Groups[1].Value.Trim());
            }
        }
        catch (System.Exception e) { Debug.LogWarning("[VoiceForge] could not list voices: " + e.Message); }
        return set;
    }
}
