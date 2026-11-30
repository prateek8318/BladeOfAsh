using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class EnemySave
{
    public int type;
    public bool elite;
    public float hp;      // fraction of max health
    public Vector3 pos;
}

// Everything needed to put the player back exactly where they were.
[Serializable]
public class SaveData
{
    public const int Latest = 2;        // 2: the realms became larger
    public int version = Latest;
    public string stage = "intro";      // intro | run | victory | camp
    public int hero, map, wave, quest, questMask;
    public bool questStarted;
    public Vector3 pos; public float yaw;
    public float health = -1f, rage; public int weapon;
    public int shards; public int[] upgrades = new int[Upgrades.Count];
    public int score, kills; public float time;
    public float bonusHealth, bonusDamage; public int chests;
    public bool fighting, inZone, bossArena;
    public float missionT, hold; public Vector3 holdPos;
    public List<EnemySave> enemies = new List<EnemySave>();
    public List<int> pending = new List<int>();
    public List<string> found = new List<string>();
    public int[] bond = new int[3];     // trust with Kael, Ysra, Gorrun
    public int romance;                 // how often the hero spoke from the heart
    public bool together;               // the confession was made and answered
}

// One local JSON save (story mode only), written to a temp file first so a crash can't corrupt it.
public static class SaveGame
{
    public static SaveData Current;   // the story being played (null in menus, training and free battle)

    // Automated tests use their own file and never touch the player's save.
    static string PathFor(string name) => Path.Combine(Application.persistentDataPath, (AutoTest.Enabled ? "autotest_" : "") + name);
    static string Main => PathFor("save.json");
    static string Backup => PathFor("save_previous.json");

    public static SaveData Peek()
    {
        var d = Read(Main);
        if (d != null) return d;
        if (AutoTest.Enabled) return null;
        // a story started before this version only stored its chapter
        int ch = PlayerPrefs.GetInt("boa_story_chapter", 0);
        if (ch <= 0 || ch >= MapDef.All.Length) return null;
        return new SaveData { map = ch, hero = Mathf.Clamp(PlayerPrefs.GetInt("boa_story_hero", 0), 0, HeroDef.All.Length - 1) };
    }

    static SaveData Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (d == null || d.map < 0 || d.map >= MapDef.All.Length || d.hero < 0 || d.hero >= HeroDef.All.Length) return null;
            d.wave = Mathf.Clamp(d.wave, 0, MapDef.All[d.map].waves.Length - 1);
            if (d.bond == null || d.bond.Length != 3) d.bond = new int[3];
            return d;
        }
        catch (Exception e) { Debug.LogWarning("[Save] could not read the save: " + e.Message); return null; }
    }

    // A new story keeps the old one as save_previous.json.
    public static void Begin(int hero)
    {
        try { if (File.Exists(Main)) File.Copy(Main, Backup, true); }
        catch (Exception e) { Debug.LogWarning("[Save] backup failed: " + e.Message); }
        ClearLegacy();
        Current = new SaveData { hero = hero };
        Write();
    }

    public static void Write()
    {
        if (Current == null) return;
        try
        {
            string tmp = Main + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Current));
            if (File.Exists(Main)) File.Delete(Main);
            File.Move(tmp, Main);
        }
        catch (Exception e) { Debug.LogWarning("[Save] could not write the save: " + e.Message); }
    }

    // The story is finished.
    public static void Finish()
    {
        Current = null;
        ClearLegacy();
        try { if (File.Exists(Main)) { File.Copy(Main, Backup, true); File.Delete(Main); } }
        catch (Exception e) { Debug.LogWarning("[Save] could not clear the save: " + e.Message); }
    }

    static void ClearLegacy()
    {
        if (AutoTest.Enabled) return;
        PlayerPrefs.DeleteKey("boa_story_chapter"); PlayerPrefs.DeleteKey("boa_story_hero"); PlayerPrefs.Save();
    }

    public static bool IsFound(string id) => Current != null && Current.found.Contains(id);
    public static void MarkFound(string id) { if (Current != null && !Current.found.Contains(id)) Current.found.Add(id); }
}
